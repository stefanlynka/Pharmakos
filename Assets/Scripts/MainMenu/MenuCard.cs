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
}

/// <summary>
/// One option on the main-menu altar: a real card frame (a copy of CardView without the gameplay scripts) showing a
/// title, an art piece and a line of flavour text. Title, flavour and art are edited here in the inspector; the
/// card's own text objects are filled from them when it wakes (and in the editor when they change).
/// <see cref="MainMenuAltar"/> lays the cards out, moves them and runs <see cref="Action"/>.
/// </summary>
public class MenuCard : ViewCard
{
    public MenuCardAction Action;
    public string Title = "Title";
    [TextArea(2, 4)] public string Flavour = "";
    public Sprite Art;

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
        if (FlavourText != null && FlavourText.text != Flavour)
            FlavourText.text = Flavour;
        if (ArtRenderer != null && ArtRenderer.sprite != Art)
            ArtRenderer.sprite = Art;
    }
}
