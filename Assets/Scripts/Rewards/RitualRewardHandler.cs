using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RitualRewardHandler : MonoBehaviour
{
    public Camera RitualRewardCamera;

    [Tooltip("Player slots. Whatever sits here on Continue becomes the player's rituals.")]
    public RitualHolder CurrentTopRitual;
    public RitualHolder CurrentBottomRitual;

    public RitualHolder TopRitualReward;
    public RitualHolder BottomRitualReward;

    [Header("Drag")]
    [Tooltip("How far a picked-up ritual rises along its holder's local Z, in holder units.")]
    [SerializeField] float dragLiftHeight = 2f;
    [Tooltip("How quickly a dragged ritual catches up to the cursor.")]
    [SerializeField] float dragFollowSharpness = 25f;

    [Header("Tribute")]
    [Tooltip("On Continue, the player's rituals that were swapped out burn in tribute (the temple's fire). Seconds until the burning ritual is hidden under the flames.")]
    [SerializeField] float tributeHideDelay = 1.1f;
    [Tooltip("Seconds after Continue before the screen moves on, when a ritual is burning.")]
    [SerializeField] float tributeLeaveDelay = 1.35f;
    [Tooltip("A card is about this wide in its own units; the fire's stroke sizes are tuned for cards, so it is scaled to the ritual by this.")]
    [SerializeField] float cardWidthForFire = 5.4f;

    List<Ritual> possibleRewards = new List<Ritual>();

    ViewRitual draggedRitual;
    RitualHolder dragOrigin;
    Vector3 dragGrabOffset;
    ViewRitual hoveredRitual;
    bool isContinuing;
    Camera activeSelectionCamera;

    // The player's rituals when the screen opened: any that end up outside the player's slots were given in tribute.
    readonly List<Ritual> originalRituals = new List<Ritual>();
    // Renderers and lights hidden by a tribute burn, shown again when the screen is next used
    readonly List<Renderer> burnedRenderers = new List<Renderer>();
    readonly List<Light> burnedLights = new List<Light>();
    readonly List<GameObject> burnAnchors = new List<GameObject>();

    void OnDisable()
    {
        ResetInteraction();
        DeactivateMenuSelection();
    }

    void Update()
    {
        if (isContinuing) return;
        if (Controller.Instance != null && Controller.Instance.GamePaused) return;

        if (draggedRitual != null)
            UpdateDrag();
        else
            UpdateHover();
    }

    public void Load(int levelCompleted, Ritual topRitual, Ritual bottomRitual)
    {
        Load(levelCompleted, topRitual, bottomRitual, null, null);
    }

    public void Load(int levelCompleted, Ritual topRitual, Ritual bottomRitual, Ritual offeredTopReward, Ritual offeredBottomReward)
    {
        isContinuing = false;
        ResetInteraction();
        RestoreBurned();
        originalRituals.Clear();
        if (topRitual != null) originalRituals.Add(topRitual);
        if (bottomRitual != null) originalRituals.Add(bottomRitual);

        CurrentTopRitual.Load(topRitual, RitualPressed);
        CurrentBottomRitual.Load(bottomRitual, RitualPressed);

        ProgressionHandler progression = Controller.Instance.ProgressionHandler;
        progression.MarkRitualSeen(topRitual);
        progression.MarkRitualSeen(bottomRitual);

        if (offeredTopReward != null && offeredBottomReward != null)
        {
            TopRitualReward.Load(offeredTopReward, RitualPressed);
            BottomRitualReward.Load(offeredBottomReward, RitualPressed);
        }
        else
        {
            System.Type type1 = topRitual != null ? topRitual.GetType() : null;
            System.Type type2 = bottomRitual != null ? bottomRitual.GetType() : null;
            possibleRewards = progression.GetPossibleRitualRewards(); //CardHandler.GetPossibleRitualRewards(levelCompleted);
            possibleRewards.RemoveAll(ritual => ritual.GetType() == type1 || ritual.GetType() == type2);

            Ritual first = TakeRandomReward(progression);
            Ritual second = TakeRandomReward(progression);
            TopRitualReward.Load(first, RitualPressed);
            BottomRitualReward.Load(second, RitualPressed);
            offeredTopReward = first;
            offeredBottomReward = second;
        }

        progression.MarkRitualSeen(offeredTopReward);
        progression.MarkRitualSeen(offeredBottomReward);

        ActivateMenuSelection();
    }

    /// <summary>
    /// Picks and removes a random ritual from possibleRewards, preferring ones not yet seen this run.
    /// Falls back to seen rituals when no unseen ones remain, so the screen always offers two.
    /// </summary>
    Ritual TakeRandomReward(ProgressionHandler progression)
    {
        List<int> unseen = new List<int>();
        for (int i = 0; i < possibleRewards.Count; i++)
        {
            if (!progression.HasSeenRitual(possibleRewards[i]))
                unseen.Add(i);
        }

        int index = unseen.Count > 0
            ? unseen[Controller.Instance.MetaRNG.Next(0, unseen.Count)]
            : Controller.Instance.MetaRNG.Next(0, possibleRewards.Count);

        Ritual ritual = possibleRewards[index];
        possibleRewards.RemoveAt(index);
        return ritual;
    }

    void ActivateMenuSelection()
    {
        if (View.Instance?.MenuSelectionHandler == null) return;

        Camera selectionCamera = RitualRewardCamera;
        if (selectionCamera == null)
            selectionCamera = GetComponentInChildren<Camera>(true);
        if (selectionCamera == null
            && ScreenHandler.Instance != null
            && ScreenHandler.Instance.TryGetScreen(ScreenName.RitualRewards, out Screen screen))
            selectionCamera = screen.Camera;

        activeSelectionCamera = selectionCamera;
        View.Instance.MenuSelectionHandler.Activate(selectionCamera, () => isContinuing);
    }

    // Only this screen's selection: the cleanup runs after the next screen may have started its own.
    void DeactivateMenuSelection()
    {
        if (View.Instance?.MenuSelectionHandler != null)
            View.Instance.MenuSelectionHandler.DeactivateFor(activeSelectionCamera);
    }

    public void SetRitualsAndContinue()
    {
        if (isContinuing) return;

        ResetInteraction();
        isContinuing = true;

        Controller.Instance.SetRituals(CurrentTopRitual.ViewRitual.Ritual, CurrentBottomRitual.ViewRitual.Ritual);

        if (BurnTributes())
        {
            // Let the given-up rituals burn before moving on; nothing else on screen may be clicked meanwhile.
            InputGuard.BlockFor(tributeLeaveDelay);
            Sequence burnSequence = new Sequence();
            burnSequence.Add(new Tween(Wait, 0, 1, tributeLeaveDelay));
            burnSequence.Add(new SequenceAction(Leave));
            burnSequence.Start();
        }
        else
            Leave();
    }

    void Leave()
    {
        Controller.Instance.OnOverworldRitualNodeRewardsComplete();

        Sequence moveSequence = new Sequence();
        moveSequence.Add(new Tween(Wait, 0, 1, 0.8f));
        moveSequence.Add(new SequenceAction(Cleanup));
        moveSequence.Start();
    }
    private void Wait(float progress)
    {

    }
    private void Cleanup()
    {
        ResetInteraction();
        DeactivateMenuSelection();
        // Burned rituals stay hidden until the screen is next loaded: the screen may still be fading out here.

        gameObject.SetActive(false);
    }

    /// <summary>
    /// Burns every ritual the player had when the screen opened that now sits outside the player's slots: the temple's
    /// tribute fire. Returns whether anything burns.
    /// </summary>
    bool BurnTributes()
    {
        bool any = false;
        foreach (RitualHolder holder in new[] { TopRitualReward, BottomRitualReward })
        {
            ViewRitual viewRitual = holder != null ? holder.ViewRitual : null;
            if (viewRitual == null || viewRitual.Ritual == null || !originalRituals.Contains(viewRitual.Ritual))
                continue;

            BurnRitual(viewRitual);
            any = true;
        }
        return any;
    }

    void BurnRitual(ViewRitual viewRitual)
    {
        BoxCollider box = viewRitual.GetComponent<BoxCollider>();
        if (box == null) box = viewRitual.GetComponentInChildren<BoxCollider>();
        if (box == null) return;

        // The fire is tuned for a card's size: burn on an anchor scaled so the ritual is card-sized in its units,
        // lying on the ritual's top face (its local -Z is up out of the altar).
        Vector3 size = viewRitual.transform.InverseTransformVector(box.transform.TransformVector(box.size));
        Vector3 center = viewRitual.transform.InverseTransformPoint(box.transform.TransformPoint(box.center));
        float scale = Mathf.Max(0.01f, Mathf.Abs(size.x) / cardWidthForFire);

        GameObject anchor = new GameObject("TributeBurn");
        anchor.layer = viewRitual.gameObject.layer;
        anchor.transform.SetParent(viewRitual.transform, false);
        anchor.transform.localPosition = new Vector3(center.x, center.y, center.z - Mathf.Abs(size.z) * 0.5f);
        anchor.transform.localScale = Vector3.one * scale;
        burnAnchors.Add(anchor);

        BrushStrokeFlurryVfx fire = VfxLibrary.FireBrushStrokes();
        fire.AnchorOverride = anchor.transform;
        fire.AreaSize = new Vector2(Mathf.Abs(size.x), Mathf.Abs(size.y)) / scale;
        fire.Play(new VfxContext(null, viewRitual), null);

        Sequence hide = new Sequence();
        hide.Add(new Tween(Wait, 0, 1, tributeHideDelay));
        hide.Add(new SequenceAction(() => HideRitual(viewRitual, anchor.transform)));
        hide.Start();
    }

    // The ritual burns away under the strokes: hide everything of it but the fire itself.
    void HideRitual(ViewRitual viewRitual, Transform fireAnchor)
    {
        if (viewRitual == null) return;

        foreach (Renderer renderer in viewRitual.GetComponentsInChildren<Renderer>())
        {
            if (!renderer.enabled || (fireAnchor != null && renderer.transform.IsChildOf(fireAnchor))) continue;
            renderer.enabled = false;
            burnedRenderers.Add(renderer);
        }
        foreach (Light light in viewRitual.GetComponentsInChildren<Light>())
        {
            if (!light.enabled || (fireAnchor != null && light.transform.IsChildOf(fireAnchor))) continue;
            light.enabled = false;
            burnedLights.Add(light);
        }
    }

    void RestoreBurned()
    {
        foreach (Renderer renderer in burnedRenderers)
            if (renderer != null) renderer.enabled = true;
        foreach (Light light in burnedLights)
            if (light != null) light.enabled = true;
        foreach (GameObject anchor in burnAnchors)
            if (anchor != null) Destroy(anchor);
        burnedRenderers.Clear();
        burnedLights.Clear();
        burnAnchors.Clear();
    }

    IEnumerable<RitualHolder> Holders()
    {
        yield return CurrentTopRitual;
        yield return CurrentBottomRitual;
        yield return TopRitualReward;
        yield return BottomRitualReward;
    }

    RitualHolder HolderOf(ViewRitual viewRitual)
    {
        if (viewRitual == null) return null;

        foreach (RitualHolder holder in Holders())
        {
            if (holder != null && holder.ViewRitual == viewRitual)
                return holder;
        }
        return null;
    }

    void SetAllGlows(bool active)
    {
        foreach (RitualHolder holder in Holders())
        {
            if (holder != null)
                holder.SetGlow(active);
        }
    }

    void UpdateHover()
    {
        ViewRitual hovered = null;
        if (MenuSelectionHandler.Instance != null && MenuSelectionHandler.Instance.IsActive)
            hovered = MenuSelectionHandler.Instance.CurrentHover as ViewRitual;

        RitualHolder hoveredHolder = HolderOf(hovered);
        if (hoveredHolder == null)
            hovered = null;

        if (hovered != hoveredRitual)
        {
            hoveredRitual = hovered;
            if (hoveredRitual != null)
                PlayHoverSound();
        }

        foreach (RitualHolder holder in Holders())
        {
            if (holder != null)
                holder.SetGlow(holder == hoveredHolder);
        }
    }

    void RitualPressed(ViewTarget target)
    {
        if (isContinuing || draggedRitual != null) return;

        ViewRitual viewRitual = target as ViewRitual;
        RitualHolder holder = HolderOf(viewRitual);
        if (holder == null || viewRitual.Ritual == null) return;

        if (!TryGetDragPoint(holder, out Vector3 point)) return;

        holder.StopSliding();
        draggedRitual = viewRitual;
        dragOrigin = holder;
        hoveredRitual = viewRitual;
        dragGrabOffset = Vector3.ProjectOnPlane(viewRitual.transform.position - point, holder.transform.forward);

        ViewRitual.HoverSummariesSuppressed = true;
        SetAllGlows(true);
    }

    void UpdateDrag()
    {
        if (!PointerInput.GetButton(0))
        {
            EndDrag();
            return;
        }

        if (!TryGetDragPoint(dragOrigin, out Vector3 point)) return;

        Transform dragged = draggedRitual.transform;
        float follow = 1f - Mathf.Exp(-dragFollowSharpness * Time.deltaTime);
        dragged.position = Vector3.Lerp(dragged.position, point + dragGrabOffset, follow);
    }

    void EndDrag()
    {
        RitualHolder target = FindDropTarget(draggedRitual.transform.position);
        if (target != null && target != dragOrigin)
        {
            ViewRitual displaced = target.ViewRitual;
            target.Receive(draggedRitual);
            dragOrigin.Receive(displaced);
            View.Instance?.AudioHandler?.PlayStoneDrag();
        }
        else
            dragOrigin.SlideToRest();

        draggedRitual = null;
        dragOrigin = null;
        ViewRitual.HoverSummariesSuppressed = false;
        SetAllGlows(false);
    }

    RitualHolder FindDropTarget(Vector3 point)
    {
        RitualHolder closest = null;
        float closestDistance = float.MaxValue;

        foreach (RitualHolder holder in Holders())
        {
            if (holder == null || !holder.IsOverOutline(point)) continue;

            float distance = (holder.RestPosition - point).sqrMagnitude;
            if (distance < closestDistance)
            {
                closest = holder;
                closestDistance = distance;
            }
        }
        return closest;
    }

    /// <summary>Where the cursor meets the plane a picked-up ritual floats on, lifted above the holder's rest Z.</summary>
    bool TryGetDragPoint(RitualHolder holder, out Vector3 point)
    {
        point = Vector3.zero;

        Camera camera = MenuSelectionHandler.Instance != null ? MenuSelectionHandler.Instance.GetSelectionCamera() : RitualRewardCamera;
        if (camera == null) return false;

        Vector3 liftedRest = holder.RestPosition + holder.transform.TransformVector(new Vector3(0f, 0f, -dragLiftHeight));
        Plane dragPlane = new Plane(holder.transform.forward, liftedRest);
        Ray ray = camera.ScreenPointToRay(PointerInput.Position);
        if (!dragPlane.Raycast(ray, out float distance)) return false;

        point = ray.GetPoint(distance);
        return true;
    }

    void ResetInteraction()
    {
        if (draggedRitual != null && dragOrigin != null)
            dragOrigin.SnapToRest();

        draggedRitual = null;
        dragOrigin = null;
        hoveredRitual = null;
        ViewRitual.HoverSummariesSuppressed = false;
        SetAllGlows(false);
    }

    void PlayHoverSound()
    {
        if (View.Instance == null || View.Instance.AudioHandler == null) return;

        View.Instance.AudioHandler.PlaySoundEffect(AudioHandler.SoundEffectType.Bump);
    }
}
