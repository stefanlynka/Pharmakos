using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ViewBuff : MonoBehaviour
{
    public GameObject ParentObject;
    public GameObject SummaryObject;
    public TextMeshPro SummaryText;
    public SpriteRenderer Icon;
    public GameObject HighlightObject;
    public CardHighlightEffect HighlightEffect;

    public GameObject MultiplierObject;
    public TextMeshPro MultiplierText;

    [Tooltip("Which side of this buff the hover summary popup appears on.")]
    public PopupPosition SummaryPosition = PopupPosition.Above;

    private Action<ViewBuff> OnClick;

    public StaticPlayerEffect PlayerEffect;

    private bool isHighlighted = false;
    private int amount = 0;
    private bool summaryForced = false;
    private bool countsUses = false;
    private string summaryDescription = string.Empty;
    private string trinketName;
    private Card hoverCard;
    private PopupSlot hoverPopupSlot = PopupSlot.One;

    /// <param name="inFight">It belongs to a player in the fight, so a limited effect says how many uses are left this turn.</param>
    public void SetBuffData(StaticPlayerEffect playerEffect, PlayerEffectDescriptionData descriptionData, bool inFight = false)
    {
        PlayerEffect = playerEffect;
        countsUses = inFight && playerEffect != null;
        LibraryRecord.NoteEffect(playerEffect);
        Icon.sprite = descriptionData.Icon;
        summaryDescription = descriptionData.Description;
        hoverCard = descriptionData.HoverCard;
        trinketName = descriptionData.Title ?? (playerEffect != null ? Trinket.NameOf(playerEffect) : null);

        if (SummaryText != null)
            SummaryText.text = summaryDescription;

        SetAmount(1);

        SetHighlight(false);
    }
    public void SetOnClick(Action<ViewBuff> onClick)
    {
        OnClick = onClick;
    }

    public void SetVisible(bool value)
    {
        ParentObject.SetActive(value);
    }

    public void SetSummaryShown(bool value)
    {
        if (summaryForced)
            return;

        if (value)
            ShowHoverSummary();
        else
            HideHoverSummary();
    }

    public void SetSummaryForced(bool value)
    {
        summaryForced = value;

        if (summaryForced)
            HideHoverSummary();

        if (SummaryObject != null)
            SummaryObject.SetActive(value);
    }

    void OnMouseEnter()
    {
        // Physics hover ignores whatever screen is on top; PopupScreenHandler keeps the popup hidden while
        // this trinket is covered (HoverGate) and shows it if the pointer is still here when the cover goes.
        if (summaryForced)
            return;

        ShowHoverSummary();
    }

    void OnMouseExit()
    {
        if (summaryForced)
            return;

        HideHoverSummary();
    }

    void ShowHoverSummary()
    {
        string summaryDescription = countsUses ? PlayerEffect.WithUsesLeft(this.summaryDescription) : this.summaryDescription;
        if (hoverCard != null)
        {
            PopupScreenHandler.Instance?.ShowCardPopup(hoverCard, transform, SummaryPosition, hoverPopupSlot, reminderText: summaryDescription);
            return;
        }

        if (string.IsNullOrEmpty(summaryDescription))
            return;

        PopupScreenHandler.Instance?.ShowTextPopup(GameFonts.TrinketText(trinketName, summaryDescription), transform, SummaryPosition, showKeywordReminders: true);
    }

    void HideHoverSummary()
    {
        if (hoverCard != null)
        {
            PopupScreenHandler.Instance?.HideImagePopup(hoverPopupSlot);
            return;
        }

        PopupScreenHandler.Instance?.HideTextPopup(transform);
    }

    private void OnMouseDown()
    {
        if (!HoverGate.CanHoverWorld || InputGuard.IsBlocked)
            return;

        if (OnClick != null)
        {
            OnClick.Invoke(this);
        }
    }

    void Awake()
    {
        EnsureHighlight();
        SetHighlight(false);
    }

    public void SetHighlight(bool value)
    {
        isHighlighted = value;
        EnsureHighlight();

        if (HighlightEffect != null)
            HighlightEffect.SetActive(value);
        else if (HighlightObject != null)
            HighlightObject.SetActive(value);
    }

    /// <summary>The trinket or buff acted: votive-gold strokes chase round its puck, and/or its glow flares
    /// (HighlightPalette.TriggerFlash, the same switch as a follower's trigger flash).</summary>
    public void FlareHighlight()
    {
        HighlightPalette palette = HighlightPalette.Instance;
        TriggerFlashStyle style = palette != null ? palette.TriggerFlash : TriggerFlashStyle.Paint;
        if (style != TriggerFlashStyle.Glow)
            PaintFlare();
        if (style == TriggerFlashStyle.Paint)
            return;
        EnsureHighlight();
        if (HighlightEffect != null)
            HighlightEffect.Flare();
    }

    void PaintFlare()
    {
        // The puck's own size (TrinketBase sizes the model from the art), else the art's
        TrinketBase trinketBase = GetComponentInChildren<TrinketBase>();
        Renderer puck = trinketBase != null ? trinketBase.GetComponent<Renderer>() : null;
        Bounds bounds = puck != null ? puck.bounds : Icon != null ? Icon.bounds : new Bounds(transform.position, Vector3.one);
        TriggerFlash.PaintRound(transform, bounds.center, Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.08f);
    }

    // The glow preset (Choice) is assigned on the prefab's CardHighlightEffect.
    void EnsureHighlight()
    {
        if (HighlightEffect == null)
            HighlightEffect = GetComponent<CardHighlightEffect>();

        if (HighlightObject != null && !HighlightObject.activeSelf)
            HighlightObject.SetActive(true);
    }
    public bool IsHighlighted()
    {
        return isHighlighted;
    }

    public bool IsBuffCompatible(StaticPlayerEffect newEffect)
    {
        return PlayerEffect.GetType() == newEffect.GetType() 
            && PlayerEffect.Owner == newEffect.Owner
            && PlayerEffect.TargetPlayer == newEffect.TargetPlayer;
    }

    public void SetAmount(int newAmount)
    {
        amount = newAmount;

        MultiplierObject.SetActive(amount > 1);
        MultiplierText.text = "X" + amount.ToString();
    }
    public void IncreaseAmount()
    {
        SetAmount(amount+1);
    }

    void OnDisable()
    {
        HideHoverSummary();
    }
}
