using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ViewHandHandler : MonoBehaviour
{
    public List<ViewCard> ViewCards = new List<ViewCard>();

    public bool IsHuman = false;

    public float MaxSpacing = 1;
    public float CardWidth = 0;
    public float HandWidth = 0;
    public float CardY = 0;
    public float CardZ = 0;
    public float CardZOffset = 1;

    public Vector3 Scale = new Vector3(1.2f, 1.2f, 1.2f);
    public float HighlightY = 0;
    public float HighlightZ = 0;

    public static Vector3 HighlightScaleVector = new Vector3(2,2,2);

    [Header("Layering (face-up hand)")]
    [Tooltip("Sorting order of the leftmost card's SortingGroup; each card to its right is one higher. Below 0 so a " +
             "held card (order 0) still draws over the hand.")]
    public int RestingSortingOrder = -30;
    [Tooltip("Sorting order of the hovered (raised) card, above everything else at the default order 0.")]
    public int RaisedSortingOrder = 1;

    [Header("Face-down fan (the enemy's hand)")]
    [Tooltip("Show this hand as card backs fanned out from the top of the screen. Cards turn face up as they're played.")]
    public bool FaceDown = false;
    [Tooltip("Card back for this hand. Falls back to the owner's DeckPile back.")]
    public Material BackMaterial;
    public float FanScale = 1f;
    [Tooltip("Furthest the outer cards' centres may be apart (local units); cards bunch up to fit.")]
    public float FanWidth = 17f;
    [Tooltip("Centre-to-centre spacing while there's room.")]
    public float FanMaxStep = 3.4f;
    public float FanDegreesPerCard = 2.5f;
    public float FanMaxDegrees = 10f;
    [Tooltip("How far the outermost cards rise (local units), so the fan curves like a held hand.")]
    public float FanArcLift = 0.6f;
    [Tooltip("Each card sits this much nearer the camera than the one to its left.")]
    public float FanDepthStep = 0.05f;
    [Tooltip("How quickly cards settle into their place in the fan (higher is snappier).")]
    public float FanSmoothing = 14f;

    ViewCard raisedKeywordCard;

    public void UpdateHand()
    {
        //ScaleVector = Scale;
        RefreshPositions();
    }

    public void Clear()
    {
        PopupScreenHandler.Instance?.HideFollowerReferencedCardUnder(transform);

        List<ViewCard> viewCardsCopy = new List<ViewCard>(ViewCards);
        foreach (ViewCard viewCard in viewCardsCopy)
        {
            viewCard.ClearHandLayering();
            View.Instance.RemoveCard(viewCard.Card.ID);
        }

        ViewCards.Clear();
        raisedKeywordCard = null;
        PopupScreenHandler.Instance?.HideHandKeywordReminders(GetPopupSlot());
    }

    public void MoveCardToHand(ViewCard viewCard)
    {
        
        if (viewCard.Card.Owner.IsHuman != IsHuman)
        {
            if (System.Diagnostics.Debugger.IsAttached) System.Diagnostics.Debugger.Break();
            Debug.LogError("Card Added to wrong hand!");
        }
        if (viewCard == null)
        {
            return;
        }
        if (FaceDown)
        {
            // Keep its place on screen and glide into the fan from there.
            viewCard.transform.SetParent(transform, true);
            ViewCards.Add(viewCard);
            // Replaces the deck pile's back a drawn card arrives with: up here, away from the board's lights, the
            // hand uses its own (unlit) back so it reads like the cards' faces do.
            CardBackFace.Attach(viewCard, GetBackMaterial(viewCard.Card.Owner));
            viewCard.SetHighlight(false);
            viewCard.SetDescriptiveMode(false);
            RefreshPositions();
            return;
        }

        viewCard.transform.SetParent(transform, false);
        ViewCards.Add(viewCard);
        if (viewCard.Card.Owner.IsHuman)
        {
            viewCard.OnClick = CardInHandClicked;
        }
        View.ApplyCombatCardScale(viewCard.transform);
        RefreshPositions();
    }

    public void RemoveCard(ViewCard viewCard)
    {
        foreach (ViewCard card in ViewCards)
        {
            if (card.Card.ID == viewCard.Card.ID)
            {
                card.OnClick = null;
                card.ClearHandLayering();
                ViewCards.Remove(card);
                RefreshPositions();
                return;
            }
        }
    }

    public void CardInHandClicked(ViewTarget viewTarget)
    {
        ViewEventHandler.Instance.FireTargetInHandClicked(viewTarget);
    }
    private void RefreshPositions()
    {
        raisedKeywordCard = null;

        int cardCount = ViewCards.Count;
        if (cardCount == 0) return;

        if (FaceDown)
        {
            RefreshFan();
            return;
        }

        float spacing = Mathf.Min(MaxSpacing, (HandWidth - CardWidth * cardCount) / cardCount);

        bool selectingTarget = View.Instance.SelectionHandler.IsSelectingTarget();

        bool skipHighlighting = false;
        if (!IsHuman) skipHighlighting = true;
        else if (selectingTarget) skipHighlighting = true;

        for (int i = 0; i < ViewCards.Count; i++)
        {
            ViewCard viewCard = ViewCards[i];
            Vector3 newPos = new Vector3(CardWidth / 2 + CardWidth * i + spacing * i, CardY, CardZ - CardZOffset * i);
            if (View.Instance.SelectionHandler.IsHoveringOverThisCard(viewCard) && !selectingTarget)
            {
                if (IsHighlightScale(viewCard.transform.localScale))
                    raisedKeywordCard = viewCard;

                viewCard.transform.localScale = HighlightScaleVector;

                newPos.y = HighlightY;
                newPos.z = HighlightZ;

                viewCard.SetDescriptiveMode(true);
            }
            else
            {
                View.ApplyCombatCardScale(viewCard.transform);

                viewCard.SetDescriptiveMode(false);
            }
            viewCard.transform.localPosition = newPos;

            bool canPlay = viewCard.Card.CanPlay();

            // The spell being aimed stays in hand: it glows Selected (its Ready colour, brighter) while you pick a target.
            if (selectingTarget && IsHuman && viewCard == View.Instance.SelectionHandler.HeldCard)
                viewCard.SetHighlight(true, HighlightState.Selected);
            else
                viewCard.SetHighlight(!skipHighlighting && canPlay && View.Instance.IsInteractible);
            viewCard.UpdateCost();
            viewCard.UpdateText();
        }

        UpdateLayering(selectingTarget);
    }

    // Overlapping cards draw strictly left to right (each card over the one before it, glow included), and each card
    // shades the strip of its left neighbour just past its own left edge, where its halo lies over that card, so the
    // neighbour's busy art doesn't show through the translucent glow. A raised (hovered) card draws over everything
    // and casts no shadow, nor does its right neighbour onto it.
    void UpdateLayering(bool selectingTarget)
    {
        for (int i = 0; i < ViewCards.Count; i++)
        {
            ViewCard viewCard = ViewCards[i];
            viewCard.SetHandSortingOrder(IsRaised(viewCard, selectingTarget) ? RaisedSortingOrder : RestingSortingOrder + i);

            CardOverlapShadow shadow = viewCard.OverlapShadow;
            if (shadow == null)
                continue;

            ViewCard below = i > 0 ? ViewCards[i - 1] : null;
            if (below == null || IsRaised(viewCard, selectingTarget) || IsRaised(below, selectingTarget))
            {
                shadow.Hide();
                continue;
            }

            // Card-local units of this card (both cards share the hand's resting scale).
            float scale = viewCard.transform.localScale.x;
            float centreGap = (viewCard.transform.localPosition.x - below.transform.localPosition.x) / Mathf.Max(scale, 0.0001f);
            shadow.Show(2f * shadow.CardHalfWidth - centreGap);
        }
    }

    bool IsRaised(ViewCard viewCard, bool selectingTarget)
    {
        return !selectingTarget && View.Instance.SelectionHandler.IsHoveringOverThisCard(viewCard);
    }

    public Vector3 GetPotentialCardPosition(int index = -1)
    {
        if (index == -1) index = ViewCards.Count;

        if (FaceDown)
        {
            GetFanPose(index, Mathf.Max(ViewCards.Count + 1, index + 1), out Vector3 fanPosition, out _);
            return transform.TransformPoint(fanPosition);
        }

        int cardCount = ViewCards.Count + 1;
        if (index >= cardCount)
        {
            cardCount = index + 1;
        }

        float spacing = Mathf.Min(MaxSpacing, (HandWidth - CardWidth * cardCount) / cardCount);

        Vector3 newPos = transform.position + new Vector3(CardWidth / 2 + CardWidth * index + spacing * index, CardY, CardZ - CardZOffset * index);
        return newPos;
    }

    // The enemy's hand: card backs hanging from the top of the screen, fanned like a held hand seen from across the
    // table. Cards ease into place, so one arriving (or leaving) slides the rest over.
    void RefreshFan()
    {
        float blend = 1f - Mathf.Exp(-FanSmoothing * Time.deltaTime);
        Vector3 scale = Vector3.one * FanScale;
        for (int i = 0; i < ViewCards.Count; i++)
        {
            ViewCard viewCard = ViewCards[i];
            GetFanPose(i, ViewCards.Count, out Vector3 position, out Quaternion rotation);
            Transform card = viewCard.transform;
            card.localPosition = Vector3.Lerp(card.localPosition, position, blend);
            card.localRotation = Quaternion.Slerp(card.localRotation, rotation, blend);
            card.localScale = Vector3.Lerp(card.localScale, scale, blend);
            viewCard.SetHighlight(false);
        }
    }

    /// <summary>Card <paramref name="index"/>'s resting place in a fan of <paramref name="count"/> (hand-local).</summary>
    public void GetFanPose(int index, int count, out Vector3 position, out Quaternion rotation)
    {
        float middle = (count - 1) * 0.5f;
        float step = count > 1 ? Mathf.Min(FanMaxStep, FanWidth / (count - 1)) : 0f;
        float offset = index - middle;
        // Held from above: cards right of centre lean their bottoms right (anticlockwise as we see them).
        float angle = Mathf.Clamp(offset * FanDegreesPerCard, -FanMaxDegrees, FanMaxDegrees);
        float lift = FanMaxDegrees > 0f ? FanArcLift * Mathf.Pow(angle / FanMaxDegrees, 2f) : 0f;
        position = new Vector3(offset * step, lift, -FanDepthStep * index);
        // Turned over (the back faces the camera), then leaned.
        rotation = Quaternion.Euler(0f, 0f, angle) * Quaternion.Euler(0f, 180f, 0f);
    }

    /// <summary>How far a face-down card's lean is from upright (degrees), from its hand-local rotation.</summary>
    public static float FanLean(Quaternion localRotation)
    {
        return Mathf.DeltaAngle(0f, (localRotation * Quaternion.Euler(0f, 180f, 0f)).eulerAngles.z);
    }

    Material GetBackMaterial(Player owner)
    {
        if (BackMaterial != null)
            return BackMaterial;
        DeckPile pile = DeckPile.For(owner);
        return pile != null ? pile.BackMaterial : null;
    }

    public ViewCard GetViewCardByITargetID(int targetID)
    {
        foreach (ViewCard viewCard in ViewCards)
        {
            if (viewCard.Card.ID == targetID)
            {
                return viewCard;
            }
        }
        return null;
    }

    public void UpdateKeywordReminders()
    {
        PopupSlot slot = GetPopupSlot();
        if (raisedKeywordCard != null && raisedKeywordCard.Card != null)
        {
            PopupScreenHandler.Instance?.ShowHandKeywordReminders(raisedKeywordCard.Card, raisedKeywordCard.transform, slot);
            if (raisedKeywordCard.Card is Follower follower)
                PopupScreenHandler.Instance?.ShowFollowerReferencedCard(follower, raisedKeywordCard.transform, slot);
            else
                PopupScreenHandler.Instance?.HideFollowerReferencedCardUnder(transform);
            return;
        }

        PopupScreenHandler.Instance?.HideHandKeywordReminders(slot);
        PopupScreenHandler.Instance?.HideFollowerReferencedCardUnder(transform);
    }

    static bool IsHighlightScale(Vector3 scale)
    {
        return Mathf.Approximately(scale.x, HighlightScaleVector.x)
            && Mathf.Approximately(scale.y, HighlightScaleVector.y)
            && Mathf.Approximately(scale.z, HighlightScaleVector.z);
    }

    PopupSlot GetPopupSlot()
    {
        return IsHuman ? PopupSlot.One : PopupSlot.Two;
    }
}
