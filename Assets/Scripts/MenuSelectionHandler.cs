using System;
using UnityEngine;

/// <summary>
/// Raycast-based click handling for non-combat screens (starter bundle, temple sacrifice, rewards, etc.).
/// Activate while a menu screen is showing; combat uses <see cref="SelectionHandler"/> instead.
/// </summary>
public class MenuSelectionHandler : MonoBehaviour
{
    /// <summary>What a hovered card shows.</summary>
    public enum CardHover
    {
        /// <summary>Only its keyword reminders and any card it names (cards big enough to read where they lie).</summary>
        Reminders,
        /// <summary>The card enlarged, beside it.</summary>
        EnlargedBeside,
        /// <summary>The card enlarged in the top right corner of the screen, as in combat.</summary>
        EnlargedInCorner,
    }

    public static MenuSelectionHandler Instance { get; private set; }

    const int TargetLayerIndex = 6;
    readonly LayerMask targetLayer = 1 << TargetLayerIndex;

    Camera _selectionCamera;
    Func<bool> _blockInput;
    CardHover _cardHover;
    // The last thing clicked, and until when clicking it again does nothing (see HandleMouseInputs).
    ViewTarget _lastClicked;
    float _lastClickedUntil;

    public bool IsActive { get; private set; }
    public ViewTarget CurrentHover { get; private set; }

    // The card whose hover popups (keyword reminders, referenced card) are showing, and where they hang.
    ViewCard _popupCard;
    Transform _popupAnchor;
    bool _popupIsCard;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        enabled = false;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <param name="camera">Camera used for screen-point rays (e.g. altar / event camera). Falls back to Camera.main.</param>
    /// <param name="blockInput">When this returns true, clicks are ignored (e.g. during animations).</param>
    /// <param name="cardHover">What hovering a card shows.</param>
    public void Activate(Camera camera = null, Func<bool> blockInput = null, CardHover cardHover = CardHover.Reminders)
    {
        HideCardPopups();
        IsActive = true;
        _selectionCamera = camera;
        _blockInput = blockInput;
        _cardHover = cardHover;
        _lastClicked = null;
        enabled = true;
    }

    public void Deactivate()
    {
        HideCardPopups();
        IsActive = false;
        _selectionCamera = null;
        _blockInput = null;
        _cardHover = CardHover.Reminders;
        _lastClicked = null;
        CurrentHover = null;
        enabled = false;
    }

    /// <summary>
    /// Deactivates only while still working for <paramref name="camera"/>: a screen tidying up (on disable, or in a
    /// delayed cleanup) must not switch off the selection the next screen has already started.
    /// </summary>
    public void DeactivateFor(Camera camera)
    {
        if (!IsActive) return;
        if (camera != null && _selectionCamera != null && _selectionCamera != camera) return;
        Deactivate();
    }

    /// <summary>Deactivates if the selection camera is inside <paramref name="area"/> (a 3D area being switched off).</summary>
    public void DeactivateIfCameraIn(Transform area)
    {
        if (IsActive && _selectionCamera != null && area != null && _selectionCamera.transform.IsChildOf(area))
            Deactivate();
    }

    void Update()
    {
        if (!IsActive) return;
        UpdateSelections();
    }

    public void UpdateSelections()
    {
        if (!IsActive) return;
        if ((Controller.Instance != null && Controller.Instance.GamePaused)
            || ContentScrollView.BlocksGameInput || CompendiumScreen.BlocksGameInput || TutorialPresenter.BlocksGameInput
            || OverworldMapView.BlocksGameInput)
        {
            CurrentHover = null;
            HideCardPopups();
            return;
        }
        if (GetSelectionCamera() == null) return;

        UpdateTargetUnderMouse();
        // Nothing under a screen change or under UI is hovered (or clicked through).
        if (!HoverGate.CanHoverWorld)
            CurrentHover = null;
        UpdateCardPopups();
        HandleMouseInputs();
    }

    /// <summary>
    /// Menu cards are already in full-text mode, but a hovered follower still gets the same popups as a card
    /// raised in the hand: its keyword reminders and any card it names.
    /// </summary>
    void UpdateCardPopups()
    {
        ViewCard hovered = CardViewRaycastTarget.ResolveViewCard(CurrentHover);
        if (hovered != null && !hovered.gameObject.activeInHierarchy)
            hovered = null;

        if (hovered == _popupCard && (hovered == null || _popupAnchor != null))
            return;

        HideCardPopups();
        if (hovered == null || hovered.Card == null || PopupScreenHandler.Instance == null)
            return;

        Camera camera = GetSelectionCamera();
        if (_cardHover != CardHover.Reminders)
        {
            _popupCard = hovered;
            _popupAnchor = hovered.transform;
            _popupIsCard = true;
            if (_cardHover == CardHover.EnlargedInCorner)
            {
                PopupScreenHandler.Instance.ShowCornerCardPopup(hovered.Card, _popupAnchor, PopupSlot.One, camera);
                return;
            }
            PopupScreenHandler.Instance.ShowCardPopup(hovered.Card, _popupAnchor, PopupPosition.Right, PopupSlot.One, camera);
            if (hovered.Card is Follower shownFollower)
                PopupScreenHandler.Instance.ShowFollowerReferencedCard(shownFollower, _popupAnchor, PopupSlot.One, camera);
            return;
        }

        _popupCard = hovered;
        _popupAnchor = hovered.transform;
        PopupScreenHandler.Instance.ShowHandKeywordReminders(hovered.Card, _popupAnchor, PopupSlot.One, camera);
        if (hovered.Card is Follower follower)
            PopupScreenHandler.Instance.ShowFollowerReferencedCard(follower, _popupAnchor, PopupSlot.One, camera);
    }

    void HideCardPopups()
    {
        if (_popupCard is null && _popupAnchor is null)
            return;

        if (PopupScreenHandler.Instance != null)
        {
            if (_popupIsCard)
                PopupScreenHandler.Instance.HideImagePopup(PopupSlot.One);
            PopupScreenHandler.Instance.HideHandKeywordReminders(PopupSlot.One);
            if (_popupAnchor != null)
                PopupScreenHandler.Instance.HideFollowerReferencedCard(_popupAnchor);
            else
                PopupScreenHandler.Instance.HideOrphanedFollowerReferencedCard();
        }

        _popupCard = null;
        _popupAnchor = null;
        _popupIsCard = false;
    }

    void UpdateTargetUnderMouse()
    {
        CurrentHover = null;

        Camera camera = GetSelectionCamera();
        if (camera == null) return;

        Physics.SyncTransforms();

        Ray ray = camera.ScreenPointToRay(PointerInput.Position);
        if (!Physics.Raycast(ray, out RaycastHit hitData, 1000f, targetLayer))
            return;

        GameObject hitObject = hitData.collider.gameObject;
        ViewTarget hitTarget = null;
        if (hitObject.TryGetComponent(out CardViewRaycastTarget cardViewTarget))
            hitTarget = cardViewTarget;
        else if (hitObject.TryGetComponent(out ViewTarget viewTarget))
            hitTarget = viewTarget;
        else if (hitObject.GetComponentInParent<CardViewRaycastTarget>() is CardViewRaycastTarget parentProxy)
            hitTarget = parentProxy;
        else if (hitObject.GetComponentInParent<ViewTarget>() is ViewTarget parentTarget)
            hitTarget = parentTarget;

        ViewCard viewCard = CardViewRaycastTarget.ResolveViewCard(hitTarget);
        CurrentHover = viewCard != null ? viewCard : hitTarget;
    }

    void HandleMouseInputs()
    {
        if (_blockInput != null && _blockInput()) return;
        if (!PointerInput.GetButtonDown(0)) return;
        if (InputGuard.IsBlocked) return;

        if (CurrentHover == null) return;

        // An accidental double click must not act twice on one thing (pick a card and drop it again), but a quick click
        // on something else is always meant, so only the same target is guarded.
        if (CurrentHover == _lastClicked && Time.unscaledTime < _lastClickedUntil) return;
        _lastClicked = CurrentHover;
        _lastClickedUntil = Time.unscaledTime + InputGuard.ClickBlockDuration;
        CurrentHover.OnClick?.Invoke(CurrentHover);
    }

    /// <summary>Camera used for menu screen-point rays; falls back to <see cref="Camera.main"/>.</summary>
    public Camera GetSelectionCamera()
    {
        if (_selectionCamera != null && _selectionCamera.isActiveAndEnabled)
            return _selectionCamera;

        if (ScreenHandler.Instance != null
            && ScreenHandler.Instance.TryGetCurrentScreen(out Screen screen)
            && screen != null
            && screen.Camera != null
            && screen.Camera.isActiveAndEnabled)
            return screen.Camera;

        Camera main = Camera.main;
        if (main != null && main.isActiveAndEnabled)
            return main;

        return null;
    }
}
