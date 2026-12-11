using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ScreenHandler : MonoBehaviour
{
    public static ScreenHandler Instance;

    public List<Screen> Screens = new List<Screen>();

    public Screen CurrentScreen = null;

    [Header("3D places")]
    [Tooltip("Screens that show a 3D area of their own: the child of 3DAreas holding the screen's Camera. The area is " +
        "switched on when one of its screens is entered and off once none of them is in use (shown, or the place the " +
        "run is on under Pause / Options / Status / the deck viewer), so its lights, colliders and handler never reach " +
        "other screens.")]
    [SerializeField] List<ScreenName> placeScreens = new List<ScreenName>
    {
        ScreenName.StarterBundle,
        ScreenName.StyxTrinketSelect,
        ScreenName.Event,
        ScreenName.Temple,
        ScreenName.RitualRewards,
        ScreenName.Shop,
        ScreenName.Styx,
        ScreenName.CardGainRewards,
        ScreenName.TrinketRewardScreen,
        ScreenName.TrinketUnlock,
    };

    // Each place area and the screens that use it; filled on first use.
    readonly Dictionary<GameObject, List<Screen>> placeAreas = new Dictionary<GameObject, List<Screen>>();
    bool placeAreasFound;

    void Awake()
    {
        AwakeSetup();
    }

    protected virtual void AwakeSetup()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }

        RegisterUnlistedSceneScreens();
        KeepFadeCoverOnTop();
        SetupAll();
        HideAll(true);
        EnablePersistentScreens(true);

        //ShowScreen(ScreenName.Blank, true);

        ShowScreen(ScreenName.Game, true, false);
        //ShowScreen(ScreenName.Start, false, false);
    }

    /// <summary>
    /// Picks up Screen components in the scene that aren't in the serialized list,
    /// so new screens can be added without editing this handler's inspector list.
    /// </summary>
    protected virtual void RegisterUnlistedSceneScreens()
    {
        foreach (Screen screen in FindObjectsOfType<Screen>(true))
        {
            if (!Screens.Contains(screen))
                Screens.Add(screen);
        }
    }

    /// <summary>
    /// The Blank screen is the fade-through-black cover, so it has to draw over every other screen on its
    /// canvas (shop, temple, rewards, popups...). Otherwise those screens sit on top of the black during a
    /// screen change and pop in or linger. Moving Blank to the bottom of its parent in the scene makes
    /// this a no-op at startup; screen changes call it again in case a screen moved itself to the front
    /// (the Library does when it opens).
    /// </summary>
    public void KeepFadeCoverOnTop()
    {
        if (TryGetScreen(ScreenName.Blank, out Screen blank) && blank != null)
            blank.transform.SetAsLastSibling();
    }

    /// <summary>
    /// Ends every screen fade in progress (except <paramref name="except"/>). Used at the midpoint of a
    /// screen change: everything under the black settles at once, so nothing is still half-faded when the
    /// cover lifts.
    /// </summary>
    public void SnapFades(Screen except = null)
    {
        foreach (Screen screen in Screens)
        {
            if (screen != null && screen != except)
                screen.SnapFade();
        }
    }

    protected virtual void SetupAll()
    {
        foreach (Screen screen in Screens)
        {
            screen.Init();
        }
    }

    protected virtual void HideAll(bool instant = false)
    {
        foreach (Screen screen in Screens)
        {
            if (!screen.ManualHide) screen.Exit(instant);
        }
    }

    /// <summary>Enters overlay screens that stay visible across screen changes.</summary>
    protected virtual void EnablePersistentScreens(bool instant = false)
    {
        if (TryGetScreen(ScreenName.Popup, out Screen popup))
            popup.Enter(instant);
    }

    public virtual void ShowScreen(ScreenName name, bool instant = false, bool hideOthers = true, bool hideOthersInstant = false)
    {
        if (TryGetScreen(name, out Screen screen))
        {
            if (hideOthers) HideAll(hideOthersInstant);
            // Before Enter, so the screen's camera and its handler's code run on an active area.
            ActivatePlaceArea(screen);
            screen.Enter(instant);
            CurrentScreen = screen;
        }
        else
        {
            Debug.LogError("Can't find " + name + " screen");
        }
    }

    public virtual void HideScreen(ScreenName name, bool instant = false)
    {
        if (TryGetScreen(name, out Screen screen))
        {
            screen.Exit(instant);
        }
        else
        {
            Debug.LogError("Can't find " + name + " screen");
        }
    }

    public virtual bool TryGetScreen(ScreenName name, out Screen screen)
    {
        foreach (Screen availableScreen in Screens)
        {
            if (availableScreen.Name == name)
            {
                screen = availableScreen;
                return true;
            }
        }

        screen = null;
        return false;
    }

    public bool TryGetCurrentScreen(out Screen screen)
    {
        screen = CurrentScreen;

        return screen != null;
    }

    /// <summary>
    /// Resolves the world camera for projecting 3D anchors into screen space.
    /// Prefers <paramref name="explicitCamera"/>, then the current screen's camera,
    /// then <see cref="MenuSelectionHandler"/> when active, then <see cref="Camera.main"/>.
    /// </summary>
    public Camera ResolveWorldCamera(Camera explicitCamera = null)
    {
        if (explicitCamera != null && explicitCamera.isActiveAndEnabled)
            return explicitCamera;

        if (TryGetCurrentScreen(out Screen screen)
            && screen != null
            && screen.Name != ScreenName.Popup
            && screen.Camera != null
            && screen.Camera.isActiveAndEnabled)
            return screen.Camera;

        if (MenuSelectionHandler.Instance != null && MenuSelectionHandler.Instance.IsActive)
        {
            Camera menuCamera = MenuSelectionHandler.Instance.GetSelectionCamera();
            if (menuCamera != null && menuCamera.isActiveAndEnabled)
                return menuCamera;
        }

        return Camera.main;
    }

    // After every screen's and handler's Update, so a screen entered this frame (and the place the run moved to) counts.
    void LateUpdate()
    {
        SwitchOffUnusedPlaceAreas();
    }

    /// <summary>
    /// Switches off every 3D place area that no screen is using. Areas are only switched on by entering one of their
    /// screens (<see cref="ShowScreen"/>) or by their own handlers, as before.
    /// </summary>
    void SwitchOffUnusedPlaceAreas()
    {
        FindPlaceAreas();
        if (placeAreas.Count == 0) return;

        bool hasPlace = Controller.Instance != null;
        ScreenName place = hasPlace ? Controller.Instance.PlaceScreen : ScreenName.Blank;

        foreach (KeyValuePair<GameObject, List<Screen>> pair in placeAreas)
        {
            GameObject area = pair.Key;
            if (area == null || !area.activeSelf) continue;
            if (IsPlaceAreaInUse(pair.Value, hasPlace, place)) continue;

            // A click handler still aimed through this area's camera would fall back to another camera and click there.
            if (MenuSelectionHandler.Instance != null)
                MenuSelectionHandler.Instance.DeactivateIfCameraIn(area.transform);
            area.SetActive(false);
        }
    }

    static bool IsPlaceAreaInUse(List<Screen> screens, bool hasPlace, ScreenName place)
    {
        foreach (Screen screen in screens)
        {
            if (screen == null) continue;
            // Shown, or the place under an overlay that hid it (Pause, Options, deck viewer, Status).
            if (screen.IsActive || (hasPlace && screen.Name == place))
                return true;
        }
        return false;
    }

    void ActivatePlaceArea(Screen screen)
    {
        FindPlaceAreas();
        foreach (KeyValuePair<GameObject, List<Screen>> pair in placeAreas)
        {
            if (pair.Key != null && !pair.Key.activeSelf && pair.Value.Contains(screen))
                pair.Key.SetActive(true);
        }
    }

    /// <summary>
    /// A place screen's area is the child of a scene root (3DAreas) that holds the screen's Camera. Areas holding a
    /// Screen themselves (the overworld) are left alone: switching them off would take the screen with them.
    /// </summary>
    void FindPlaceAreas()
    {
        if (placeAreasFound) return;
        placeAreasFound = true;

        foreach (Screen screen in Screens)
        {
            if (screen == null || screen.Camera == null || !placeScreens.Contains(screen.Name)) continue;

            Transform area = screen.Camera.transform;
            while (area.parent != null && area.parent.parent != null)
                area = area.parent;
            if (area.parent == null || area.GetComponentInChildren<Screen>(true) != null)
            {
                Debug.LogWarning("ScreenHandler: " + screen.Name + "'s camera is not inside a 3D area of its own; its area is not switched on and off.");
                continue;
            }

            if (!placeAreas.TryGetValue(area.gameObject, out List<Screen> areaScreens))
            {
                areaScreens = new List<Screen>();
                placeAreas.Add(area.gameObject, areaScreens);
            }
            areaScreens.Add(screen);
        }
    }
}


public enum ScreenName
{
    Blank,
    Start,
    Game,
    GameOver,
    Success,
    RitualRewards,
    CardRemovalRewards,
    CardGainRewards,
    Pause,
    StarterBundle,
    Tutorial,
    DeckScreenButton,
    PlayHistoryButton,
    Options,
    TrinketRewardScreen,
    Overworld,
    Event,
    Temple,
    Shop,
    Popup,
    Styx,
    TrinketUnlock,
    StyxTrinketSelect,
    Status,
    StatusButton,
    DeckViewerScreen,
    PlayHistoryScreen,
    NewTutorialScreen,
    SelectableDeckViewerScreen,
    MapButton,
    DeckPileScreen,
    Library,
}

