using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// One answer to "may the mouse hover this right now?", for hover popups and world hover.
///
/// The 3D board, shop, temple and menus are hovered with physics raycasts, which nothing on screen
/// blocks, and the popup layer draws above most screens. So without this a card, ritual or trinket hidden
/// under another screen, the fade through black or the fight-intro darkness still shows its popup.
///
/// Hover is off when:
/// <list type="bullet">
/// <item>a screen change is under way (<see cref="ScreenChanging"/>: requested, covering, or revealing);</item>
/// <item>for 3D (world) things: the board is darkened, the fight has just been won, the game is paused, or a full-screen view is open
/// over the world (deck viewers, compendium, map view, tutorial cover), or the pointer is over any UI
/// that takes clicks;</item>
/// <item>for UI things (popups anchored inside a screen, like the deck viewer): the topmost UI under the
/// pointer belongs to a different screen.</item>
/// </list>
/// <see cref="PopupScreenHandler"/> checks this every frame for whatever its popups are anchored to, and
/// hides them until hover is allowed again; the combat and menu selection handlers use
/// <see cref="CanHoverWorld"/> so nothing under a cover reacts to the mouse at all.
/// </summary>
public static class HoverGate
{
    /// <summary>A cover more opaque than this blocks hover.</summary>
    public const float CoverThreshold = 0.05f;

    static readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
    static readonly List<GameObject> pointerHits = new List<GameObject>();
    static int pointerHitsFrame = -1;
    static Vector2 pointerHitsPosition;

    /// <summary>True from the moment a screen change is requested until the new screen is fully revealed.</summary>
    public static bool ScreenChanging => InputGuard.IsTransitioning || CoverAlpha > CoverThreshold;

    /// <summary>How opaque the fade-through-black cover is right now (0 when no screen change is showing).</summary>
    public static float CoverAlpha
    {
        get
        {
            if (ScreenHandler.Instance == null
                || !ScreenHandler.Instance.TryGetScreen(ScreenName.Blank, out Screen blank)
                || blank == null
                || blank.UIHolder == null)
                return 0f;

            return blank.UIHolder.alpha;
        }
    }

    /// <summary>
    /// How dark the combat board is (the fight-intro darkness), counting the combat screen's own fade, so a
    /// darkness left set while another screen is up doesn't count.
    /// </summary>
    public static float BoardDarkness
    {
        get
        {
            View view = View.Instance;
            if (view == null || view.DarknessHandler == null || view.DarknessHandler.Image == null)
                return 0f;

            UnityEngine.UI.Image image = view.DarknessHandler.Image;
            if (!image.isActiveAndEnabled)
                return 0f;

            float alpha = image.color.a;
            if (ScreenHandler.Instance != null
                && ScreenHandler.Instance.TryGetScreen(ScreenName.Game, out Screen game)
                && game != null
                && game.UIHolder != null)
                alpha *= game.IsActive ? game.UIHolder.alpha : 0f;

            return alpha;
        }
    }

    /// <summary>Something covers the 3D world (the board, shop, temple, menus) as a whole.</summary>
    public static bool WorldCovered =>
        ScreenChanging
        || BoardDarkness > CoverThreshold
        || (Controller.Instance != null && (Controller.Instance.GamePaused || Controller.Instance.FightWonEnding))
        || ContentScrollView.BlocksGameInput
        || CompendiumScreen.BlocksGameInput
        || OverworldMapView.BlocksGameInput
        || TutorialPresenter.BlocksGameInput;

    /// <summary>The mouse may hover 3D things right now: nothing covers the world and the pointer isn't on UI.</summary>
    public static bool CanHoverWorld => CanHoverWorldAt(PointerInput.Position);

    /// <summary><see cref="CanHoverWorld"/> for a pointer at <paramref name="pointer"/> (screen pixels).</summary>
    public static bool CanHoverWorldAt(Vector2 pointer) => !WorldCovered && TopUIAt(pointer) == null;

    /// <summary>A popup anchored to <paramref name="anchor"/> may show right now.</summary>
    public static bool AllowsPopupFor(Transform anchor) => AllowsPopupFor(anchor, PointerInput.Position);

    /// <summary><see cref="AllowsPopupFor(Transform)"/> for a pointer at <paramref name="pointer"/> (screen pixels).</summary>
    public static bool AllowsPopupFor(Transform anchor, Vector2 pointer)
    {
        if (ScreenChanging)
            return false;
        if (anchor == null)
            return true;

        // Items drawn into a RawImage (deck viewer, play history) hang from a screen-rect anchor that names the
        // UI they are drawn on; judge them as part of that UI.
        if (anchor.TryGetComponent(out ScreenRectAnchor rectAnchor))
            return rectAnchor.Surface == null || IsTopmostUI(rectAnchor.Surface, pointer);

        if (IsUI(anchor))
            return IsTopmostUI(anchor, pointer);

        return CanHoverWorldAt(pointer);
    }

    static bool IsUI(Transform target)
    {
        Canvas canvas = target.GetComponentInParent<Canvas>();
        return canvas != null && canvas.renderMode != RenderMode.WorldSpace;
    }

    /// <summary>
    /// A UI element belongs to its screen; it is covered when the topmost UI under the pointer is part of
    /// something else.
    /// </summary>
    static bool IsTopmostUI(Transform uiElement, Vector2 pointer)
    {
        GameObject top = TopUIAt(pointer);
        if (top == null)
            return true;

        Screen screen = uiElement.GetComponentInParent<Screen>();
        if (screen != null)
            return top.GetComponentInParent<Screen>() == screen;

        Canvas canvas = uiElement.GetComponentInParent<Canvas>();
        return canvas != null && top.transform.IsChildOf(canvas.rootCanvas.transform);
    }

    /// <summary>
    /// The topmost UI object under the pointer that takes raycasts, or null. Ignores the popups themselves and
    /// <see cref="InputGuard"/>'s click blocker (screen changes are handled by <see cref="ScreenChanging"/>, and a
    /// 0.35 s click lock shouldn't hide popups).
    /// </summary>
    public static GameObject TopUIUnderPointer() => TopUIAt(PointerInput.Position);

    /// <summary><see cref="TopUIUnderPointer"/> for a pointer at <paramref name="pointer"/> (screen pixels).</summary>
    public static GameObject TopUIAt(Vector2 pointer)
    {
        if (pointerHitsFrame != Time.frameCount || pointerHitsPosition != pointer)
            RefreshPointerHits(pointer);

        return pointerHits.Count > 0 ? pointerHits[0] : null;
    }

    static void RefreshPointerHits(Vector2 pointer)
    {
        pointerHitsFrame = Time.frameCount;
        pointerHitsPosition = pointer;
        pointerHits.Clear();

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            return;

        raycastResults.Clear();
        eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = pointer }, raycastResults);

        Transform popups = PopupScreenHandler.Instance != null ? PopupScreenHandler.Instance.transform : null;
        for (int i = 0; i < raycastResults.Count; i++)
        {
            GameObject hit = raycastResults[i].gameObject;
            if (hit == null)
                continue;
            if (popups != null && hit.transform.IsChildOf(popups))
                continue;
            if (hit.GetComponentInParent<InputGuardBlocker>() != null)
                continue;

            pointerHits.Add(hit);
        }
        raycastResults.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        pointerHits.Clear();
        raycastResults.Clear();
        pointerHitsFrame = -1;
    }
}
