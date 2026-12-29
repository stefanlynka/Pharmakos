using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

/// <summary>
/// The main menu: an altar top seen from the priest's side, HECATOMB carved into it and a card-shaped groove in the
/// middle. The options are <see cref="MenuCard"/>s held in a hand along the bottom. Pressing or dragging a card lights
/// the groove; dropping it there (or just clicking it) lays it in the groove, where it burns and its action runs.
/// Abandon Run asks first, with the card waiting in the groove. New Run burns, and then the altar slides back off the stair
/// where the Descent is chosen (<see cref="DescentStair"/>).
///
/// The altar is a 3D area of its own (3DAreas/MainMenuArea), rendered by <see cref="AltarCamera"/>, an overlay camera in
/// the Main Camera's stack (before the UI camera) that this component switches on while the Start screen is up (and
/// while Options is open over it). The cards are children of <see cref="Hand"/>, laid out in sibling order; which of
/// them show depends on the run save (Continue + Abandon with a save, New Run without).
/// </summary>
public class MainMenuAltar : MonoBehaviour
{
    [Header("Scene")]
    public Screen StartScreen;
    public Camera AltarCamera;
    public AltarGroove Groove;
    [Tooltip("Cards fan out in this transform's local XY (a child of the camera, so the hand stays framed).")]
    public Transform Hand;
    [Tooltip("Asks before Abandon Run burns.")]
    public ConfirmDialog Dialog;
    [Tooltip("Choosing a Descent, once New Run has burned: the stair under this altar. Skipped while Descents are off (ActSettings).")]
    public DescentStair DescentStair;
    [Tooltip("The words a Descent opens with, after it's chosen on the stair. Without a stair, its plaques choose the Descent too.")]
    public DescentMenu DescentMenu;

    [Header("Abandon prompt")]
    public string AbandonTitle = "Abandon Run?";
    [TextArea(2, 4)] public string AbandonBody = "Your saved run will be lost for good.";
    public string AbandonConfirmLabel = "Abandon";

    [Header("First run prompt")]
    [Tooltip("A player who has never fought anyone is offered the tutorial when they burn New Run. Escape takes the card back.")]
    public bool OfferTutorialOnFirstRun = true;
    public string FirstRunTitle = "New to Hecatomb?";
    [TextArea(2, 4)] public string FirstRunBody = "The tutorial teaches the game as you play. You can find it on this menu at any time.";
    public string FirstRunTutorialLabel = "Tutorial";
    public string FirstRunSkipLabel = "New Run";

    [Header("Tutorial over a saved run")]
    [Tooltip("The tutorial is a run of its own and takes the save's place, so burning Tutorial with a run to continue asks first.")]
    public string ReplaceRunTitle = "Start the Tutorial?";
    [TextArea(2, 4)] public string ReplaceRunBody = "It will replace your saved run for good.";
    public string ReplaceRunConfirmLabel = "Tutorial";

    [Header("Hand")]
    [Tooltip("Distance between neighbouring cards' centres.")]
    public float CardSpacing = 5.4f;
    [Tooltip("Rotation per card away from the middle, in degrees.")]
    public float FanAngle = 3.5f;
    [Tooltip("How far cards drop per (cards from the middle)^2, so the hand curves.")]
    public float FanArc = 0.22f;
    [Tooltip("How far a card nearer the right sits toward the camera, so overlaps draw in order.")]
    public float FanDepthStep = 0.06f;
    public float HoverLift = 2.0f;
    [Tooltip("While a card is dragged out of the hand, the rest of the hand dips this far so the card passes over it.")]
    public float HandDip = 3f;
    public float HoverScale = 1.1f;
    [Tooltip("How fast cards ease toward where they belong (higher = snappier).")]
    public float MoveSmoothing = 12f;
    [Tooltip("Cards deal in from this far below their place, one after another.")]
    public float DealDrop = 10f;
    public float DealStagger = 0.08f;
    [Tooltip("Played when the pointer moves onto a card (the same Bump combat plays on a legal target).")]
    public AudioClip HoverSound;
    [Range(0f, 1f)] public float HoverVolume = 1f;

    [Header("Dragging")]
    [Tooltip("Height above the altar's top face a dragged card travels at.")]
    public float DragHeight = 2.2f;
    [Tooltip("Pixels a press must move before it counts as a drag.")]
    public float DragThreshold = 10f;
    [Tooltip("Viewport heights over which a dragged card turns from upright (in hand) to lying on the altar.")]
    public Vector2 LayDownRange = new Vector2(0.2f, 0.42f);
    [Tooltip("Tilt in degrees per unit/second the dragged card moves, and the most it tilts.")]
    public float DragTilt = 1.2f;
    public float MaxTilt = 16f;

    [Header("Burning")]
    public float FlyDuration = 0.4f;
    [Tooltip("The card pauses just above the groove, then drops into it.")]
    public float HoverAboveGroove = 1.2f;
    public float DropDuration = 0.16f;
    [Tooltip("From the card catching fire until it crumbles.")]
    public float BurnDuration = 1.1f;
    public float CrumbleDuration = 0.35f;
    [Tooltip("Pause after the card is gone before its action runs.")]
    public float ActionDelay = 0.1f;
    [Tooltip("New Run: the other cards sink out of the frame for this long before the altar slides off the stair.")]
    public float LowerHandDuration = 0.35f;

    const int SortingBase = 100;

    enum CardState { Hidden, InHand, Held, Committed }

    class Slot
    {
        public MenuCard Card;
        public CardState State;
        public float DealAt;
        public Vector3 Scale;
        public SortingGroup Sorting;
    }

    readonly List<Slot> slots = new List<Slot>();
    Slot hovered;
    Slot held;
    bool dragging;
    Vector3 pressScreen;
    Vector3 lastDragPosition;
    Vector3 dragVelocity;
    bool busy;
    bool wasStartActive;
    // Entered while the opening flight (MenuIntro) holds the hand back: deal once it lets go.
    bool dealPending;

    void Awake()
    {
        foreach (Transform child in Hand)
        {
            MenuCard card = child.GetComponent<MenuCard>();
            if (card == null) continue;
            slots.Add(new Slot
            {
                Card = card,
                State = CardState.Hidden,
                Scale = card.transform.localScale,
                Sorting = card.GetComponent<SortingGroup>(),
            });
            card.gameObject.SetActive(false);
        }
        if (AltarCamera != null) AltarCamera.enabled = false;
    }

    bool IsShown()
    {
        if (StartScreen != null && StartScreen.IsActive) return true;
        // Options and the compendium opened from the start menu stay over the altar.
        return Controller.Instance != null
            && (Controller.Instance.OptionsOpenFromStart || Controller.Instance.CompendiumOpenFromStart);
    }

    /// <summary>Re-reads the run save and deals in any card that should now be in the hand.</summary>
    public void Refresh()
    {
        // The opening flight (MenuIntro) holds the hand back until the camera has arrived.
        if (MenuIntro.IsHolding)
        {
            dealPending = true;
            return;
        }
        bool hasSave = RunSave.HasSave();
        float now = Time.unscaledTime;
        int dealt = 0;
        foreach (Slot slot in slots)
        {
            bool visible = IsAvailable(slot.Card.Action, hasSave);
            if (!visible)
            {
                if (slot.State != CardState.Committed) Hide(slot);
                continue;
            }
            if (slot.State == CardState.Hidden || slot.State == CardState.Committed)
            {
                Show(slot, now + dealt * DealStagger);
                dealt++;
            }
        }
        if (dealt > 0) PlaySound(AudioHandler.SoundEffectType.CardDraw);
    }

    static bool IsAvailable(MenuCardAction action, bool hasSave)
    {
        switch (action)
        {
            case MenuCardAction.Continue:
            case MenuCardAction.Abandon:
                return hasSave;
            case MenuCardAction.NewRun:
                return !hasSave;
            default:
                return true;
        }
    }

    void Show(Slot slot, float dealAt)
    {
        slot.State = CardState.InHand;
        slot.DealAt = dealAt;
        MenuCard card = slot.Card;
        card.gameObject.SetActive(true);
        card.Apply();
        card.SetHighlight(false);
        card.transform.localScale = slot.Scale;
        card.Lift = 0f;
        // Start below the hand so it rises into place.
        Pose pose = HandPose(slot, IndexInHand(slot), CountInHand(), 0f);
        card.transform.SetPositionAndRotation(pose.position - Hand.up * DealDrop, pose.rotation);
    }

    /// <summary>Takes the hand back to be dealt again once the opening flight lets go (MenuIntro.Replay).</summary>
    public void HoldHand()
    {
        if (busy) return;
        foreach (Slot slot in slots)
            if (slot.State != CardState.Hidden) Hide(slot);
        dragging = false;
        dealPending = true;
    }

    void Hide(Slot slot)
    {
        slot.State = CardState.Hidden;
        slot.Card.gameObject.SetActive(false);
        if (hovered == slot) hovered = null;
        if (held == slot) held = null;
    }

    void Update()
    {
        bool shown = IsShown();
        // The menu has gone, with the stair still open behind it: everything goes back before it shows again.
        if (!shown && DescentStair != null) DescentStair.ResetNow();
        if (AltarCamera != null && AltarCamera.enabled != shown) AltarCamera.enabled = shown;

        // Keyed on the Start screen itself, not on the altar being shown: the altar stays shown behind Options, so
        // coming back from Options must still unlock the hand.
        bool startActive = StartScreen != null && StartScreen.IsActive;
        bool entered = startActive && !wasStartActive;
        wasStartActive = startActive;
        if (entered)
        {
            // (Re-)entering the menu: everything not burning comes back to hand.
            busy = false;
            held = null;
            dragging = false;
            if (DescentStair != null) DescentStair.ResetNow();
            if (Groove != null) Groove.SetBurning(false);
            foreach (Slot slot in slots)
                if (slot.State == CardState.Committed) slot.State = CardState.Hidden;
            Refresh();
        }
        if (dealPending && !MenuIntro.IsHolding && startActive)
        {
            dealPending = false;
            Refresh();
        }
        if (!shown) return;

        UpdateInput();
#if UNITY_EDITOR
        DebugDown = DebugUp = false;
#endif
        UpdateLayout();
        if (Groove != null) Groove.SetHighlight(held != null && !busy, held != null && dragging && OverGroove(held));
    }

    // ---------------------------------------------------------------- input ---

#if UNITY_EDITOR
    // Editor-only test seam: lets verification code drive the pointer without a real mouse.
    [System.NonSerialized] public Vector3? DebugPointer;
    [System.NonSerialized] public bool DebugDown, DebugUp;
    Vector3 PointerPosition => DebugPointer ?? PointerInput.Position;
    bool PointerDown => DebugDown || PointerInput.GetButtonDown(0);
    bool PointerUp => DebugUp || PointerInput.GetButtonUp(0);
#else
    static Vector3 PointerPosition => PointerInput.Position;
    static bool PointerDown => PointerInput.GetButtonDown(0);
    static bool PointerUp => PointerInput.GetButtonUp(0);
#endif

    bool CanInteract()
    {
        if (busy || InputGuard.IsBlocked || MenuIntro.IsHolding) return false;
        if (StartScreen == null || !StartScreen.IsActive) return false;
        if (ConfirmDialog.Open != null || DescentMenu.Current != null) return false;
        if (Controller.Instance != null && Controller.Instance.GamePaused) return false;
        return true;
    }

    void UpdateInput()
    {
        if (!CanInteract())
        {
            if (held != null && !busy) ReleaseToHand();
            hovered = null;
            return;
        }

        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (held == null)
        {
            Slot previous = hovered;
            hovered = overUI ? null : StillHovering(previous) ? previous : CardUnderPointer();
            if (hovered != null && hovered != previous) PlayHoverSound();
            if (hovered != null && PointerDown)
            {
                held = hovered;
                held.State = CardState.Held;
                dragging = false;
                pressScreen = PointerPosition;
                lastDragPosition = held.Card.transform.position;
                dragVelocity = Vector3.zero;
            }
            return;
        }

        hovered = held;
        if (!dragging && (PointerPosition - pressScreen).magnitude > DragThreshold)
            dragging = true;

        if (PointerUp)
        {
            if (!dragging || OverGroove(held))
                StartCoroutine(Commit(held));
            else
                ReleaseToHand();
        }
    }

    void ReleaseToHand()
    {
        if (held != null && held.State == CardState.Held) held.State = CardState.InHand;
        held = null;
        dragging = false;
    }

    Slot CardUnderPointer()
    {
        if (AltarCamera == null) return null;
        Ray ray = AltarCamera.ScreenPointToRay(PointerPosition);
        RaycastHit[] hits = Physics.RaycastAll(ray, AltarCamera.farClipPlane);
        Slot best = null;
        float bestDistance = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            MenuCard card = hit.collider.GetComponentInParent<MenuCard>();
            if (card == null) continue;
            Slot slot = slots.Find(s => s.Card == card);
            if (slot == null || slot.State != CardState.InHand) continue;
            if (hit.distance < bestDistance)
            {
                bestDistance = hit.distance;
                best = slot;
            }
        }
        return best;
    }

    /// <summary>
    /// A hovered card stays hovered while the pointer is over it or over the space it rose out of. Otherwise a
    /// pointer near its bottom edge loses it as it lifts, it drops back under the pointer, lifts again... and jitters.
    /// </summary>
    bool StillHovering(Slot slot)
    {
        if (slot == null || slot.State != CardState.InHand || AltarCamera == null) return false;
        Ray ray = AltarCamera.ScreenPointToRay(PointerPosition);
        // Moving the ray up by the lift is the same as testing the card moved back down to where it rests.
        Vector3 drop = Hand.up * (slot.Card.Lift * HoverLift * Hand.lossyScale.y);
        Ray rested = new Ray(ray.origin + drop, ray.direction);
        float range = AltarCamera.farClipPlane;
        foreach (Collider collider in slot.Card.GetComponentsInChildren<Collider>())
        {
            if (collider.Raycast(ray, out _, range) || collider.Raycast(rested, out _, range))
                return true;
        }
        return false;
    }

    bool OverGroove(Slot slot)
    {
        return Groove != null && slot != null && Groove.Contains(slot.Card.transform.position);
    }

    // ---------------------------------------------------------------- layout ---

    int CountInHand()
    {
        int count = 0;
        foreach (Slot slot in slots)
            if (slot.State == CardState.InHand || slot.State == CardState.Held) count++;
        return count;
    }

    int IndexInHand(Slot target)
    {
        int index = 0;
        foreach (Slot slot in slots)
        {
            if (slot == target) return index;
            if (slot.State == CardState.InHand || slot.State == CardState.Held) index++;
        }
        return index;
    }

    Pose HandPose(Slot slot, int index, int count, float lift)
    {
        float offset = index - (count - 1) * 0.5f;
        Vector3 local = new Vector3(offset * CardSpacing, -FanArc * offset * offset + lift, -FanDepthStep * index);
        Quaternion rotation = Hand.rotation * Quaternion.Euler(0f, 0f, -offset * FanAngle * (1f - Mathf.Clamp01(lift)));
        return new Pose(Hand.TransformPoint(local), rotation);
    }

    void UpdateLayout()
    {
        float dt = Time.unscaledDeltaTime;
        float blend = 1f - Mathf.Exp(-MoveSmoothing * dt);
        int count = CountInHand();
        int index = 0;
        foreach (Slot slot in slots)
        {
            if (slot.State != CardState.InHand && slot.State != CardState.Held) continue;
            int i = index++;
            MenuCard card = slot.Card;
            Transform t = card.transform;
            bool raised = slot == hovered || slot == held;
            card.Lift = Mathf.MoveTowards(card.Lift, raised ? 1f : 0f, dt * 8f);

            if (slot.Sorting != null)
                slot.Sorting.sortingOrder = SortingBase + i * 10 + (raised ? 500 : 0);

            if (slot == held && dragging)
            {
                FollowPointer(slot, dt, blend);
                continue;
            }

            Pose pose = HandPose(slot, i, count, card.Lift * HoverLift);
            if (held != null && dragging && slot != held)
                pose.position -= Hand.up * HandDip * Hand.lossyScale.y;
            if (Time.unscaledTime < slot.DealAt)
                pose.position -= Hand.up * DealDrop;
            t.position = Vector3.Lerp(t.position, pose.position, blend);
            t.rotation = Quaternion.Slerp(t.rotation, pose.rotation, blend);
            t.localScale = Vector3.Lerp(t.localScale, slot.Scale * Mathf.Lerp(1f, HoverScale, card.Lift), blend);
        }
    }

    void FollowPointer(Slot slot, float dt, float blend)
    {
        Transform t = slot.Card.transform;
        Transform altar = Groove.transform;
        Plane plane = new Plane(-altar.forward, altar.position - altar.forward * DragHeight);
        Ray ray = AltarCamera.ScreenPointToRay(PointerPosition);
        if (!plane.Raycast(ray, out float enter)) return;

        Vector3 target = ray.GetPoint(enter);
        float viewportY = AltarCamera.ScreenToViewportPoint(PointerPosition).y;
        float lay = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LayDownRange.x, LayDownRange.y, viewportY));

        // Nearer the hand the card stays upright and on the hand's plane; out over the altar it lies down.
        Plane handPlane = new Plane(-Hand.forward, Hand.position);
        if (handPlane.Raycast(ray, out float handEnter))
            target = Vector3.Lerp(ray.GetPoint(handEnter), target, lay);

        Vector3 previous = t.position;
        t.position = Vector3.Lerp(t.position, target, Mathf.Max(blend, 0.5f));
        if (dt > 0f)
            dragVelocity = Vector3.Lerp(dragVelocity, (t.position - previous) / dt, 1f - Mathf.Exp(-10f * dt));

        Vector3 localVelocity = altar.InverseTransformDirection(dragVelocity);
        Quaternion tilt = Quaternion.Euler(
            Mathf.Clamp(localVelocity.y * DragTilt, -MaxTilt, MaxTilt),
            Mathf.Clamp(-localVelocity.x * DragTilt, -MaxTilt, MaxTilt), 0f);
        Quaternion upright = Hand.rotation;
        Quaternion flat = altar.rotation;
        t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Slerp(upright, flat, lay) * tilt, blend);
        t.localScale = Vector3.Lerp(t.localScale, Vector3.Lerp(slot.Scale * HoverScale, AltarScale(slot), lay), blend);
    }

    /// <summary>
    /// Local scale of a card out on the altar: its true size (the hand may be scaled down), times the groove's
    /// CardScale so it fits the groove.
    /// </summary>
    Vector3 AltarScale(Slot slot)
    {
        float handScale = Hand.lossyScale.x / transform.lossyScale.x;
        Vector3 scale = handScale > 0f ? slot.Scale / handScale : slot.Scale;
        return Groove != null ? scale * Groove.CardScale : scale;
    }

    // ---------------------------------------------------------------- burning ---

    IEnumerator Commit(Slot slot)
    {
        busy = true;
        held = null;
        dragging = false;
        hovered = null;
        slot.State = CardState.Committed;
        MenuCard card = slot.Card;
        Transform t = card.transform;
        if (slot.Sorting != null) slot.Sorting.sortingOrder = SortingBase + 900;
        Groove.SetHighlight(true, true);
        PlaySound(AudioHandler.SoundEffectType.Whoosh);

        // Fly to just above the groove, then drop into it.
        Vector3 seat = Groove.SeatPosition;
        Quaternion seatRotation = Groove.SeatRotation;
        Vector3 above = seat - Groove.transform.forward * HoverAboveGroove;
        yield return Move(t, above, seatRotation, AltarScale(slot), FlyDuration, EaseOutCubic);
        yield return Move(t, seat, seatRotation, AltarScale(slot), DropDuration, EaseInQuad);
        PlaySound(AudioHandler.SoundEffectType.Bump);

        MenuCardAction action = card.Action;
        bool abandoning = action == MenuCardAction.Abandon;
        bool replacingRun = action == MenuCardAction.Tutorial && RunSave.HasSave();
        bool offerTutorial = action == MenuCardAction.NewRun && OfferTutorialOnFirstRun && !EncounterRecord.AnyFought;
        if ((abandoning || replacingRun || offerTutorial) && Dialog != null)
        {
            MenuCardAction? answer = null;
            if (abandoning)
                Dialog.Show(AbandonTitle, AbandonBody, AbandonConfirmLabel, () => answer = MenuCardAction.Abandon);
            else if (replacingRun)
                Dialog.Show(ReplaceRunTitle, ReplaceRunBody, ReplaceRunConfirmLabel, () => answer = MenuCardAction.Tutorial);
            else
                Dialog.Show(FirstRunTitle, FirstRunBody, FirstRunTutorialLabel, () => answer = MenuCardAction.Tutorial,
                    FirstRunSkipLabel, () => answer = MenuCardAction.NewRun);
            while (answer == null && ConfirmDialog.Open == Dialog)
                yield return null;
            if (answer.HasValue)
                action = answer.Value;
            else
            {
                // Cancelled: the card goes back to the hand.
                slot.State = CardState.InHand;
                busy = false;
                yield break;
            }
        }

        Descent descent = Descent.None;
        bool chooses = action == MenuCardAction.NewRun && Descents.On;
        if (chooses && DescentStair == null && DescentMenu != null)
        {
            DescentMenu.Show(chosen => descent = chosen);
            while (descent == Descent.None && DescentMenu.Current == DescentMenu)
                yield return null;
            if (descent == Descent.None)
            {
                slot.State = CardState.InHand;
                busy = false;
                yield break;
            }
        }

        // Burn.
        Groove.SetHighlight(false, false);
        Groove.SetBurning(true);
        VfxContext context = new VfxContext(null, card) { Field = transform };
        VfxLibrary.FireSacrifice().Play(context, null);
        yield return Wait(BurnDuration);

        // Crumble into the groove: embers fly up, soot spreads over the stone, and the charred card sinks away.
        PlayAshes(context);
        Vector3 startScale = t.localScale;
        Vector3 sunk = seat + Groove.transform.forward * (Groove.Depth - Groove.SeatDepth);
        float elapsed = 0f;
        while (elapsed < CrumbleDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = EaseInQuad(Mathf.Clamp01(elapsed / CrumbleDuration));
            t.localScale = Vector3.Lerp(startScale, new Vector3(startScale.x * 0.92f, startScale.y * 0.92f, startScale.z * 0.1f), k);
            t.position = Vector3.Lerp(seat, sunk, k);
            yield return null;
        }
        card.gameObject.SetActive(false);
        Groove.SetBurning(false);
        yield return Wait(ActionDelay);

        if (chooses && DescentStair != null)
        {
            yield return LowerHand();
            yield return DescentStair.Choose(chosen => descent = chosen);
            if (descent == Descent.None)
            {
                // Back up from the stair: the whole hand is dealt again.
                slot.State = CardState.Hidden;
                busy = false;
                Refresh();
                yield break;
            }
            bool reading = DescentMenu != null && DescentMenu.ShowOpening(descent, () => reading = false);
            while (reading) yield return null;
        }

        Run(action, descent);
    }

    static readonly Color EmberColor = new Color(1f, 0.55f, 0.2f, 1f);
    static readonly Color EmberEndColor = new Color(0.85f, 0.18f, 0.05f, 0f);
    static readonly Color SootColor = new Color(0.10f, 0.09f, 0.08f, 0.85f);
    static readonly Color SootEndColor = new Color(0.05f, 0.04f, 0.04f, 0f);

    // Just above the altar's top face (this area's local -Z is up out of the stone).
    static readonly Vector3 AshesOffset = new Vector3(0f, 0f, -0.6f);

    static void PlayAshes(VfxContext context)
    {
        new ParticleBurstVfx
        {
            Count = 60,
            LifetimeMin = 0.6f,
            LifetimeMax = 1.5f,
            SpeedMin = 1f,
            SpeedMax = 3.5f,
            SizeMin = 0.12f,
            SizeMax = 0.3f,
            StartColor = EmberColor,
            EndColor = EmberEndColor,
            EmitRadius = 2.6f,
            Drag = 1.5f,
            Gravity = -0.5f,
            QueueHold = 0f,
            // VfxEffect lifts toward Camera.main (the board camera, far below this area): lift off the stone instead.
            LiftTowardCamera = 0f,
            Offset = AshesOffset,
        }.Play(context, null);
        new ParticleBurstVfx
        {
            Count = 30,
            LifetimeMin = 0.8f,
            LifetimeMax = 1.6f,
            SpeedMin = 1f,
            SpeedMax = 3f,
            SizeMin = 0.5f,
            SizeMax = 1.1f,
            StartColor = SootColor,
            EndColor = SootEndColor,
            EmitRadius = 2.2f,
            Drag = 2.5f,
            Gravity = -0.3f,
            QueueHold = 0f,
            // VfxEffect lifts toward Camera.main (the board camera, far below this area): lift off the stone instead.
            LiftTowardCamera = 0f,
            Offset = AshesOffset,
        }.Play(context, null);
    }

    void Run(MenuCardAction action, Descent descent)
    {
        Controller controller = Controller.Instance;
        if (controller == null) { busy = false; return; }

        switch (action)
        {
            case MenuCardAction.Continue:
                controller.ContinueRun();
                break;
            case MenuCardAction.NewRun:
                controller.GoToStarterBundleScreen(descent);
                break;
            case MenuCardAction.Tutorial:
                controller.LoadTutorialNew();
                break;
            case MenuCardAction.Options:
                controller.GoToOptions();
                break;
            case MenuCardAction.Compendium:
                controller.OpenCompendium();
                break;
            case MenuCardAction.Quit:
                controller.QuitGame();
                break;
            case MenuCardAction.Abandon:
                controller.AbandonRun();
                busy = false;
                Refresh();
                return;
        }
        // Screen changes hand control back when the menu shows again (see Update). If nothing changed (e.g. the save
        // failed to load and we're still here), let the player carry on.
        StartCoroutine(UnlockIfStillHere());
    }

    IEnumerator UnlockIfStillHere()
    {
        yield return Wait(Screen.ScreenChangeDuration * 2f + 0.5f);
        if (busy && StartScreen != null && StartScreen.IsActive && !InputGuard.IsBlocked)
        {
            busy = false;
            Refresh();
        }
    }

    /// <summary>The rest of the hand sinks out of the frame, to be dealt again when the altar is back.</summary>
    IEnumerator LowerHand()
    {
        foreach (Slot slot in slots)
            if (slot.State == CardState.InHand) slot.DealAt = float.MaxValue;
        yield return Wait(LowerHandDuration);
        foreach (Slot slot in slots)
            if (slot.State == CardState.InHand) Hide(slot);
    }

    IEnumerator Move(Transform t, Vector3 position, Quaternion rotation, Vector3 scale, float duration, System.Func<float, float> ease)
    {
        Vector3 p0 = t.position;
        Quaternion r0 = t.rotation;
        Vector3 s0 = t.localScale;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = ease(Mathf.Clamp01(elapsed / duration));
            t.SetPositionAndRotation(Vector3.LerpUnclamped(p0, position, k), Quaternion.SlerpUnclamped(r0, rotation, k));
            t.localScale = Vector3.LerpUnclamped(s0, scale, k);
            yield return null;
        }
        t.SetPositionAndRotation(position, rotation);
        t.localScale = scale;
    }

    static IEnumerator Wait(float seconds)
    {
        float end = Time.unscaledTime + seconds;
        while (Time.unscaledTime < end) yield return null;
    }

    static float EaseOutCubic(float x) { float r = 1f - x; return 1f - r * r * r; }
    static float EaseInQuad(float x) { return x * x; }

    void PlayHoverSound()
    {
        if (HoverSound != null && View.Instance != null && View.Instance.AudioHandler != null)
            View.Instance.AudioHandler.PlayHover(HoverSound, HoverVolume);
    }

    static void PlaySound(AudioHandler.SoundEffectType type)
    {
        if (View.Instance != null && View.Instance.AudioHandler != null)
            View.Instance.AudioHandler.PlaySoundEffect(type);
    }
}
