using System;
using TMPro;
using UnityEngine;

public class ViewCard : ViewTarget
{
    public SpriteRenderer ArtRenderer;
    public ViewOfferingCost ViewOfferingCost;
    public TextMeshPro NameText;
    public TextMeshPro NameTextWithoutCost;

    public Card Card;

    public SpriteRenderer Highlight;
    public CardHighlightEffect CardHighlightEffect;
    [SerializeField] MeshHighlightSettings highlightSettings;
    [Tooltip("Shadow this card casts on the hand card it overlaps. Driven by ViewHandHandler; off everywhere else.")]
    public CardOverlapShadow OverlapShadow;

    UnityEngine.Rendering.SortingGroup sortingGroup;
    int authoredSortingOrder;

    /// <summary>
    /// Sorting order for the whole card (its root SortingGroup) while it sits in the hand, where overlapping cards must
    /// draw strictly left to right. Same-order groups sort by distance from the camera, which right of centre puts the
    /// card underneath last, over the top card's glow.
    /// </summary>
    public void SetHandSortingOrder(int order)
    {
        if (!TryGetSortingGroup(out UnityEngine.Rendering.SortingGroup group))
            return;
        if (group.sortingOrder != order)
            group.sortingOrder = order;
    }

    /// <summary>Undoes the hand's layering (sorting order, overlap shadow) when the card leaves the hand.</summary>
    public void ClearHandLayering()
    {
        if (TryGetSortingGroup(out UnityEngine.Rendering.SortingGroup group))
            group.sortingOrder = authoredSortingOrder;
        if (OverlapShadow != null)
            OverlapShadow.Hide();
    }

    bool TryGetSortingGroup(out UnityEngine.Rendering.SortingGroup group)
    {
        if (sortingGroup == null)
        {
            sortingGroup = GetComponent<UnityEngine.Rendering.SortingGroup>();
            if (sortingGroup != null)
                authoredSortingOrder = sortingGroup.sortingOrder;
        }
        group = sortingGroup;
        return group != null;
    }

    public GameObject CardHolder;
    public BoxCollider CardCollider;

    public GameObject FullTextBox;

    public RectTransform NameTextTransform;

    protected bool inDescriptiveMode = false;
    protected bool isCostShown = true;
    bool isHighlightActive;
    bool hasAppliedHighlightSettings;

    MaterialPropertyBlock artPropertyBlock;

    public bool IsInDescriptiveMode => inDescriptiveMode;
    public bool IsCostShown => isCostShown;

    // Every card shown face-up counts as seen for the Library, except an enemy's card drawn into its face-down hand
    // (MoveCardAnimation notes it when it's revealed).
    static void NoteSeenInLibrary(Card card)
    {
        if (card == null) return;
        Player owner = card.Owner;
        if (owner != null && !owner.IsHuman && owner.Hand != null && owner.Hand.Contains(card)) return;
        LibraryRecord.NoteCard(card);
    }

    public virtual void Load(Card cardData, Action<ViewTarget> onClick = null)
    {
        EnsureCardHighlight();
        CleanupNameText();
        Card = cardData;
        NoteSeenInLibrary(cardData);
        ViewOfferingCost.Load(Card.GetCosts());

        SetCostShown(true);

        ArtRenderer.sprite = CardHandler.GetSprite(cardData);
        SetNameText(cardData.GetName());

        OnClick = onClick;

        CardCollider.enabled = true;
        GetComponent<CardViewRaycastTarget>()?.SetActiveCard(this);

        SetDescriptiveMode(false);
    }

    /// <summary>Ready highlight (the card's offering colour). Use the overload for Selected / Target / Choice.</summary>
    public void SetHighlight(bool highlight)
    {
        SetHighlight(highlight, HighlightState.Ready);
    }

    public void SetHighlight(bool highlight, HighlightState state)
    {
        EnsureCardHighlight();

        if (highlight)
            ApplyHighlightState(state);

        if (isHighlightActive == highlight)
            return;

        isHighlightActive = highlight;

        if (CardHighlightEffect != null)
            CardHighlightEffect.SetActive(highlight);
    }

    public HighlightState CurrentHighlightState => appliedState;

    HighlightState appliedState;

    void ApplyHighlightState(HighlightState state)
    {
        if (CardHighlightEffect == null)
            return;

        HighlightPalette palette = HighlightPalette.Instance;
        MeshHighlightSettings preset = palette != null ? palette.For(state, Card is Follower) : null;
        if (preset == null)
            preset = highlightSettings;

        // Compare with what the effect is actually playing: Load paths (ApplyHighlightSettings) switch it too.
        if (preset != null && preset != CardHighlightEffect.LivePreset)
            CardHighlightEffect.UsePreset(preset);

        CardHighlightEffect.IntensityScale = state == HighlightState.Selected && palette != null ? palette.SelectedIntensity : 1f;
        CardHighlightEffect.WideRim = state == HighlightState.Target || state == HighlightState.Choice;
        appliedState = state;
    }

    public bool IsHighlighted()
    {
        return isHighlightActive;
    }

    public void UpdateCost()
    {
        ViewOfferingCost.Load(Card.GetCosts());
    }

    public virtual void UpdateText() { }

    public virtual void SetDescriptiveMode(bool value)
    {
        if (Card == null)
        {
            Debug.LogError("ViewCard: Card is null");
            return;
        }
        if (Card.Text == string.Empty) value = false;

        inDescriptiveMode = value;

        FullTextBox.SetActive(value);
        ApplyArtLayout(value);
    }

    protected virtual CardArtLayoutAsset GetArtLayoutAsset(bool descriptiveMode) => null;

    protected CardArtClipRect GetArtLayoutForMode(bool descriptiveMode)
    {
        CardArtLayoutAsset asset = GetArtLayoutAsset(descriptiveMode);
        return asset != null ? asset.Layout : CardArtClipRect.Full;
    }

    protected void ApplyArtLayout(bool descriptiveMode)
    {
        if (ArtRenderer == null)
            return;

        CardArtClipRect layout = GetArtLayoutForMode(descriptiveMode);
        if (!isCostShown)
            layout.TopLeftCutout = CardArtCornerCutout.None;

        artPropertyBlock ??= new MaterialPropertyBlock();
        CardArtClipUtility.Apply(ArtRenderer, layout, artPropertyBlock);
    }

    public virtual void SetCostShown(bool value)
    {
        EnsureNameTextReferences();
        isCostShown = value;
        ViewOfferingCost.gameObject.SetActive(value);
        SetNameVisibility(value);
        float newWidth = value ? 7.4f : 8.8f;
        NameTextTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, newWidth);
        ApplyArtLayout(inDescriptiveMode);
    }

    protected void ApplyHighlightSettings(MeshHighlightSettings settings)
    {
        if (settings == null)
            return;

        highlightSettings = settings;
        EnsureCardHighlight();
        if (CardHighlightEffect != null)
        {
            CardHighlightEffect.UsePreset(settings);
            hasAppliedHighlightSettings = true;
        }
    }

    void ApplyHighlightSettingsOnce()
    {
        if (hasAppliedHighlightSettings || highlightSettings == null)
            return;

        EnsureCardHighlight();
        if (CardHighlightEffect != null)
        {
            CardHighlightEffect.UsePreset(highlightSettings);
            hasAppliedHighlightSettings = true;
        }
    }

    void SetNameText(string text)
    {
        if (NameText != null)
            NameText.text = text;
        if (NameTextWithoutCost != null)
            NameTextWithoutCost.text = text;
    }

    void SetNameVisibility(bool showTextWithCost)
    {
        if (NameText != null)
            NameText.gameObject.SetActive(showTextWithCost);

        if (NameTextWithoutCost != null)
            NameTextWithoutCost.gameObject.SetActive(!showTextWithCost);
        else if (!showTextWithCost && NameText != null)
            NameText.gameObject.SetActive(true);
    }

    protected void EnsureNameTextReferences()
    {
        if (NameText == null)
            NameText = transform.Find("TextWithCost")?.GetComponent<TextMeshPro>();

        if (NameTextWithoutCost == null)
            NameTextWithoutCost = transform.Find("TextWithoutCost")?.GetComponent<TextMeshPro>();
    }

    protected void CleanupNameText()
    {
        EnsureNameTextReferences();

        if (NameText != null)
        {
            NameText.text = string.Empty;
            NameText.gameObject.SetActive(true);
        }

        if (NameTextWithoutCost != null)
        {
            NameTextWithoutCost.text = string.Empty;
            NameTextWithoutCost.gameObject.SetActive(false);
        }

        isCostShown = true;

        if (NameTextTransform != null)
            NameTextTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 7.4f);

        if (ViewOfferingCost != null)
            ViewOfferingCost.gameObject.SetActive(true);
    }

    void Awake()
    {
        EnsureCardHighlight();
        ApplyHighlightSettingsOnce();
        SetHighlight(false);
    }

    void EnsureCardHighlight()
    {
        if (CardHighlightEffect == null)
            CardHighlightEffect = GetComponent<CardHighlightEffect>();
    }

    [ContextMenu("Test VFX/Fire Brushstrokes")]
    void TestFireBrushStrokes()
    {
        if (!Application.isPlaying) return;
        VfxLibrary.FireBrushStrokes().Play(new VfxContext(null, this), null);
    }

    [ContextMenu("Test VFX/Fire Sacrifice (fire + char)")]
    void TestFireSacrifice()
    {
        if (!Application.isPlaying) return;
        VfxLibrary.FireSacrifice().Play(new VfxContext(null, this), null);
    }
}
