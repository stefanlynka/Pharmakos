using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class StarterBundleBucket : MonoBehaviour
{
    public StarterBundle StarterBundle;

    public ViewRitual ViewRitual;
    public Ritual Ritual;

    public List<Card> Cards = new List<Card>();
    public List<CardReward> CardRewards = new List<CardReward>();

    public ViewTarget ViewTarget;
    public CardHighlightEffect CardHighlightEffect;

    public ViewBuff ViewTrinket;

    [Range(0f, 1f)]
    [Tooltip("How strongly this row glows while the pointer is over it and it isn't the chosen one (the chosen row's glow is 1).")]
    public float HoverGlow = 0.35f;
    [Tooltip("Seconds the hover glow takes to fade in or out.")]
    public float HoverFade = 0.12f;

    bool selected;
    float hover;

    void Awake()
    {
        EnsureCardHighlight();
        SetSelected(false);
    }

    public void Load(StarterBundle starterBundle, Action<ViewTarget> cardClicked)
    {
        StarterBundle = starterBundle;

        if (ViewTarget != null)
        {
            ViewTarget.gameObject.SetActive(true);
            ViewTarget.OnClick = cardClicked;
        }

        ViewRitual.Init(starterBundle.Ritual, false);
        EnableRitualHover(cardClicked);

        // The cards keep their colliders so hovering one shows it enlarged; clicking one picks this bundle.
        ViewTarget bucketTarget = ViewTarget;
        for (int i = 0; i < 3; i++)
        {
            CardRewards[i].Load(starterBundle.Cards[i], _ => cardClicked?.Invoke(bucketTarget), true);
        }

        PlayerEffectDescriptionData descriptionData = starterBundle.Trinket.GetDescriptionData();
        ViewTrinket.SetBuffData(starterBundle.Trinket.MyEffect, descriptionData);
        ViewTrinket.SetVisible(true);

        SetSelected(false);
    }

    void EnableRitualHover(Action<ViewTarget> bucketClicked)
    {
        if (ViewRitual == null)
            return;

        ViewRitual.SummaryPosition = PopupPosition.Left;

        BoxCollider collider = ViewRitual.GetComponent<BoxCollider>();
        if (collider != null)
            collider.enabled = true;

        ViewTarget bucket = ViewTarget;
        ViewRitual.OnClick = _ => bucketClicked?.Invoke(bucket);
    }

    public void SetSelected(bool selected)
    {
        this.selected = selected;
        ApplyGlow();
    }

    void OnDisable()
    {
        hover = 0f;
    }

    void Update()
    {
        float target = IsHovered() ? 1f : 0f;
        if (Mathf.Approximately(hover, target))
            return;

        hover = Mathf.MoveTowards(hover, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, HoverFade));
        ApplyGlow();
    }

    /// <summary>The pointer is over the row or any of its pieces: clicking any of them picks this bundle.</summary>
    bool IsHovered()
    {
        ViewTarget over = MenuSelectionHandler.Instance != null ? MenuSelectionHandler.Instance.CurrentHover : null;
        return over != null && (over == ViewTarget || over.transform.IsChildOf(transform));
    }

    void ApplyGlow()
    {
        EnsureCardHighlight();
        if (CardHighlightEffect == null)
            return;

        CardHighlightEffect.IntensityScale = selected ? 1f : hover * HoverGlow;
        CardHighlightEffect.SetActive(selected || hover > 0f);
    }

    // The glow preset (ChoiceLarge) is assigned on the Highlight object in the prefab. Its band is widened in the
    // prefab itself: the glow sprites are scaled up with their 9-slice size scaled down by the same factor.
    void EnsureCardHighlight()
    {
        if (CardHighlightEffect == null)
            CardHighlightEffect = GetComponentInChildren<CardHighlightEffect>(true);
    }
}
