using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ViewBattleRow : MonoBehaviour
{
    [Tooltip("Old flat drop highlight; only used when no LaneEdge is assigned.")]
    public SpriteRenderer Highlight;

    [Tooltip("The lane's carved edge. Its bevel glows while a playable follower is held (drop target).")]
    public LaneEdge LaneEdge;
    public bool isHuman = false;

    private LayerMask zoneLayer = 128; // only layer 7

    public BattleRow BattleRow;

    public List<ViewFollower> Followers = new List<ViewFollower>();

    public Transform UnitHolderTransform;

    public float MaxSpacing = 1;
    public float CardWidth = 0;
    public float HandWidth = 0;
    public float CardY = 0;
    public float CardZ = 0;
    public float CardZOffset = 1;

    [Tooltip("How far a follower hover popup sits below the card, in world units.")]
    public float FollowerPopupLower = 2f;

    [Tooltip("Extra space between the card and a hover popup shown to its left or right, in world units.")]
    public float FollowerPopupSideGap = 2f;


    public void Setup(BattleRow battleRow)
    {
        BattleRow = battleRow;
    }

    public void Clear()
    {
        if (PopupScreenHandler.Instance != null)
        {
            Transform referenceAnchor = PopupScreenHandler.Instance.FollowerReferenceAnchor;
            if (referenceAnchor != null && IsOwnPopupAnchor(referenceAnchor))
                PopupScreenHandler.Instance.HideFollowerReferencedCard(referenceAnchor);
        }

        List<ViewFollower> followersCopy = new List<ViewFollower>(Followers);
        foreach (ViewFollower viewFollower in followersCopy)
        {
            View.Instance.RemoveCard(viewFollower.Card.ID);
        }

        Followers.Clear();

        PopupScreenHandler.Instance?.HideImagePopup(GetPopupSlot());
    }


    // Update is called once per frame
    void Update()
    {
        if (!isHuman) return;

        // The lane is a drop target while a playable follower is held and there's room for it.
        bool canDrop = View.Instance.SelectionHandler.TryGetHeldFollower(out ViewFollower viewFollower)
            && viewFollower != null && viewFollower.Follower != null && viewFollower.Follower.CanPlay()
            && Followers.Count < Player.MaxFollowerCount;

        if (LaneEdge != null)
        {
            LaneEdge.SetHighlight(canDrop, canDrop && IsMouseOverThis());
            if (Highlight != null)
                Highlight.enabled = false;
        }
        else if (Highlight != null)
        {
            Highlight.enabled = canDrop;
        }
    }

    public void UpdateRow()
    {
        RefreshPositions();
    }

    List<float> slotCenterLocalX = new List<float>();

    float GetTotalWidth(int cardCount)
    {
        if (cardCount <= 0) return 0f;
        return (cardCount * CardWidth) + ((cardCount - 1) * MaxSpacing);
    }

    Camera GetRowCamera()
    {
        if (ScreenHandler.Instance != null
            && ScreenHandler.Instance.TryGetScreen(ScreenName.Game, out Screen gameScreen)
            && gameScreen.Camera != null
            && gameScreen.Camera.isActiveAndEnabled)
            return gameScreen.Camera;

        return Camera.main;
    }

    bool TryGetMouseLocalXOnUnitHolder(out float localX)
    {
        localX = 0f;
        Camera camera = GetRowCamera();
        if (camera == null || UnitHolderTransform == null)
            return false;

        Vector3 planePoint = UnitHolderTransform.TransformPoint(new Vector3(0f, CardY, CardZ));
        Vector3 planeNormal = UnitHolderTransform.forward;
        if (Vector3.Dot(planeNormal, camera.transform.position - planePoint) > 0f)
            planeNormal = -planeNormal;

        Plane dragPlane = new Plane(planeNormal, planePoint);
        Ray ray = camera.ScreenPointToRay(PointerInput.Position);
        if (!dragPlane.Raycast(ray, out float distance))
            return false;

        localX = UnitHolderTransform.InverseTransformPoint(ray.GetPoint(distance)).x;
        return true;
    }

    int GetInsertionIndexFromMouseLocalX(float mouseLocalX)
    {
        int index = 0;
        for (int i = 0; i < slotCenterLocalX.Count; i++)
        {
            if (mouseLocalX < slotCenterLocalX[i])
                break;
            index++;
        }
        return index;
    }

    private void RefreshPositions()
    {
        if (BattleRow.Owner == null) return;

        HideOwnFollowerPopup();

        int cardCount = Followers.Count;
        if (cardCount == 0) return;

        slotCenterLocalX.Clear();

        float totalWidth = GetTotalWidth(cardCount);
        float X = CardWidth / 2 - totalWidth / 2;
        for (int i = 0; i < Followers.Count; i++)
        {
            ViewFollower viewFollower = Followers[i];
            viewFollower.transform.SetParent(UnitHolderTransform);
            Vector3 newPos = new Vector3(X, CardY, CardZ - CardZOffset * i);

            viewFollower.transform.localPosition = newPos;
            viewFollower.transform.localRotation = Quaternion.identity;
            View.ApplyCombatCardScale(viewFollower.transform);
            slotCenterLocalX.Add(newPos.x);

            X += CardWidth + MaxSpacing;

            // Determine if a card is highlighted, and what the highlight means (Docs/StyleGuide.md, "Interaction states")
            bool highlighted = false;
            HighlightState state = HighlightState.Ready;

            if ((!isHuman && BattleRow.Owner.IsMyTurn) || !View.Instance.IsInteractible) highlighted = false; //  || AnimationHandler.IsAnimating
            else if (isHuman && !BattleRow.Owner.IsMyTurn) highlighted = false;
            else if (View.Instance.SelectionHandler.AttackingFollower == viewFollower) { highlighted = true; state = HighlightState.Selected; } // If it's attacking
            else if (View.Instance.SelectionHandler.AttackableTargets.Contains(viewFollower.Follower)) { highlighted = true; state = HighlightState.Target; } // If it's a potential attack target
            else if (isHuman && !View.Instance.SelectionHandler.IsSelectingTarget() && viewFollower.Follower.CanAttack()) { highlighted = true; state = HighlightState.Ready; } // nothing's held and it can attack
            else if (View.Instance.SelectionHandler.IsSelectingTarget() && View.Instance.SelectionHandler.CurrentTargets.Contains(viewFollower.Follower)) { highlighted = true; state = HighlightState.Target; } // is a potential target of a spell
            else if (View.Instance.SelectionHandler.SelectedRitual != null && View.Instance.SelectionHandler.PotentialRitualTargets.Contains(viewFollower.Follower)) { highlighted = true; state = HighlightState.Target; } // Is a potential target of a ritual

            viewFollower.SetHighlight(highlighted, state);

            // Hover popups stay hidden while placing a follower, choosing an attack or ritual target, or aiming a spell.
            if (!View.Instance.SelectionHandler.IsHoldingFollower() &&
                View.Instance.SelectionHandler.AttackingFollower == null &&
                View.Instance.SelectionHandler.SelectedRitual == null &&
                !View.Instance.SelectionHandler.IsAimingSpell() &&
                View.Instance.SelectionHandler.IsHoveringOverThisCard(viewFollower))
            {
                PopupScreenHandler.Instance?.ShowCardPopup(
                    viewFollower.Follower,
                    viewFollower.transform,
                    PopupPosition.Right,
                    GetPopupSlot(),
                    null,
                    FollowerPopupLower,
                    FollowerPopupSideGap);
                PopupScreenHandler.Instance?.ShowFollowerReferencedCard(
                    viewFollower.Follower,
                    viewFollower.transform,
                    GetPopupSlot());
            }
        }
        

        if (!View.Instance.SelectionHandler.IsHoldingPlayableFollower() || !IsMouseOverThis() || !isHuman || Followers.Count >= Player.MaxFollowerCount)
        {
            return;
        }

        if (!TryGetMouseLocalXOnUnitHolder(out float mouseLocalX))
            return;

        int heldCardIndex = GetInsertionIndexFromMouseLocalX(mouseLocalX);

        cardCount++;
        totalWidth = GetTotalWidth(cardCount);
        X = CardWidth / 2 - totalWidth / 2;
        for (int i = 0; i < Followers.Count; i++)
        {
            if (i == heldCardIndex)
                X += CardWidth + MaxSpacing;

            ViewFollower viewFollower = Followers[i];
            Vector3 newPos = new Vector3(X, CardY, CardZ - CardZOffset * i);

            viewFollower.transform.localPosition = newPos;
            viewFollower.transform.localRotation = Quaternion.identity;
            View.ApplyCombatCardScale(viewFollower.transform);

            X += CardWidth + MaxSpacing;
        }
    }

    public bool IsMouseOverThis()
    {
        Camera camera = GetRowCamera();
        if (camera == null)
            return false;

        Ray ray = camera.ScreenPointToRay(PointerInput.Position);
        if (Physics.Raycast(ray, out RaycastHit hitData, 1000, zoneLayer))
        {
            if (hitData.collider.gameObject == gameObject)
            {
                return true;
            }
        }
        return false;
    }

    PopupSlot GetPopupSlot()
    {
        return isHuman ? PopupSlot.One : PopupSlot.Two;
    }

    // Follower hovers are refreshed every frame. Only clear a popup this row is showing,
    // so a buff icon's card popup in the same slot is left alone.
    void HideOwnFollowerPopup()
    {
        if (PopupScreenHandler.Instance == null)
            return;

        PopupSlot slot = GetPopupSlot();
        Transform anchor = PopupScreenHandler.Instance.GetImageAnchor(slot);
        if (anchor != null && IsOwnPopupAnchor(anchor))
            PopupScreenHandler.Instance.HideImagePopup(slot);

        Transform referenceAnchor = PopupScreenHandler.Instance.FollowerReferenceAnchor;
        if (referenceAnchor != null && IsOwnPopupAnchor(referenceAnchor))
            PopupScreenHandler.Instance.HideFollowerReferencedCard(referenceAnchor);
    }

    bool IsOwnPopupAnchor(Transform anchor)
    {
        if (anchor == transform || anchor.IsChildOf(transform))
            return true;

        for (int i = 0; i < Followers.Count; i++)
        {
            if (Followers[i] != null && Followers[i].transform == anchor)
                return true;
        }

        return false;
    }

    public int GetPlacementIndex()
    {
        int cardCount = Followers.Count;
        if (cardCount == 0) return 0;

        slotCenterLocalX.Clear();

        float totalWidth = GetTotalWidth(cardCount);
        float X = CardWidth / 2 - totalWidth / 2;
        for (int i = 0; i < Followers.Count; i++)
        {
            Vector3 newPos = new Vector3(X, CardY, CardZ - CardZOffset * i);
            slotCenterLocalX.Add(newPos.x);
            X += CardWidth + MaxSpacing;
        }

        if (!TryGetMouseLocalXOnUnitHolder(out float mouseLocalX))
            return Followers.Count;

        return GetInsertionIndexFromMouseLocalX(mouseLocalX);
    }

    public void AddFollower(ViewFollower viewFollower, int index)
    {
        if (index == -1) index = Followers.Count;

        if (index > Followers.Count) return;

        viewFollower.OnClick = FollowerInPlayClicked;
        viewFollower.transform.SetParent(UnitHolderTransform);
        viewFollower.transform.localRotation = Quaternion.identity;
        View.ApplyCombatCardScale(viewFollower.transform);
        Followers.Insert(index, viewFollower);
        
        // Hide ViewOfferingCost when follower enters battle row
        viewFollower.SetCostShown(false);
    }

    public void TryRemoveFollower(ViewFollower viewFollower)
    {
        List<ViewFollower> followers = new List<ViewFollower>(Followers);
        foreach (ViewFollower follower in followers)
        {
            if (follower.Follower.ID == viewFollower.Follower.ID)
            {
                Followers.Remove(viewFollower);
                RefreshPositions();
                return;
            }
        }
    }
    public void FollowerInPlayClicked(ViewTarget viewTarget)
    {
        ViewEventHandler.Instance.FireViewTargetInPlayClicked(viewTarget);
    }
    public void HighlightTargets(List<ITarget> targets)
    {
        foreach (ViewFollower follower in Followers)
        {
            if (targets.Contains(follower.Follower)) follower.SetHighlight(true, HighlightState.Target);
            else follower.SetHighlight(false);
        }
    }

    public ViewFollower GetViewFollowerByID(int targetID)
    {
        foreach (ViewFollower follower in Followers)
        {
            if (follower.Follower.ID == targetID)
            {
                return follower;
            }
        }
        return null;
    }

    public Vector3 GetPotentialFollowerPosition(int index = -1)
    {
        if (index == -1) index = Followers.Count;

        float battleRowOffset = transform.position.z;
        Vector3 position = transform.position;
        int cardCount = Followers.Count + 1;

        float totalWidth = GetTotalWidth(cardCount);
        float X = CardWidth / 2 - totalWidth / 2;
        for (int i = 0; i < cardCount; i++)
        {
            if (i == index)
                return position + new Vector3(X, CardY, CardZ - CardZOffset * i);

            X += CardWidth + MaxSpacing;
        }

        return position;
    }
}
