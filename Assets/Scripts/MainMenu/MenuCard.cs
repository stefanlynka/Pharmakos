using UnityEngine;

/// <summary>What a main-menu card does once it has burned in the altar's groove.</summary>
public enum MenuCardAction
{
    Continue,
    NewRun,
    Abandon,
    Tutorial,
    Options,
    Quit,
    Compendium,
}

/// <summary>
/// One option on the main-menu altar: a real card frame (a copy of CardView without the gameplay scripts) showing a
/// title over its art (optionally a line of flavour text under it). Title, flavour and art are edited here in the inspector; the
/// card's own text objects are filled from them when it wakes (and in the editor when they change).
/// <see cref="MainMenuAltar"/> lays the cards out, moves them and runs <see cref="Action"/>.
/// </summary>
public class MenuCard : ViewCard
{
    public MenuCardAction Action;
    public string Title = "Title";
    [Tooltip("Optional line of text under the art. Left empty, the text box is hidden and the art fills the card.")]
    [TextArea(2, 4)] public string Flavour = "";
    public Sprite Art;
    [Tooltip("How much of the art shows without flavour text (FollowerLayouts/Full: everything below the title).")]
    public CardArtLayoutAsset ArtLayout;
    [Tooltip("How much of the art shows above flavour text (FollowerLayouts/Descriptive).")]
    public CardArtLayoutAsset ArtLayoutWithText;

    [Tooltip("The flavour text object (the spell text box of the card frame).")]
    public TMPro.TextMeshPro FlavourText;

    // Layout state, owned by MainMenuAltar.
    [System.NonSerialized] public Vector3 Velocity;
    [System.NonSerialized] public float Lift;

    void Start()
    {
        Apply();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        // TMP can't be touched from inside OnValidate; apply on the next editor tick.
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null) Apply();
        };
    }
#endif

    /// <summary>Pushes Title / Flavour / Art onto the card frame.</summary>
    [ContextMenu("Apply")]
    public void Apply()
    {
        EnsureNameTextReferences();
        if (NameTextWithoutCost != null && NameTextWithoutCost.text != Title)
            NameTextWithoutCost.text = Title;
        if (NameText != null && NameText.gameObject.activeSelf)
            NameText.gameObject.SetActive(false);
        if (NameTextWithoutCost != null && !NameTextWithoutCost.gameObject.activeSelf)
            NameTextWithoutCost.gameObject.SetActive(true);
        if (ViewOfferingCost != null && ViewOfferingCost.gameObject.activeSelf)
            ViewOfferingCost.gameObject.SetActive(false);
        bool hasFlavour = !string.IsNullOrEmpty(Flavour);
        if (FlavourText != null)
        {
            if (FlavourText.text != Flavour)
                FlavourText.text = Flavour;
            if (FlavourText.gameObject.activeSelf != hasFlavour)
                FlavourText.gameObject.SetActive(hasFlavour);
        }
        if (ArtRenderer != null && ArtRenderer.sprite != Art)
            ArtRenderer.sprite = Art;
        isCostShown = false; // no cost on a menu card, so no notch cut out of the art for one
        ApplyArtLayout(hasFlavour);
    }

    protected override CardArtLayoutAsset GetArtLayoutAsset(bool withFlavour) => withFlavour ? ArtLayoutWithText : ArtLayout;
}
