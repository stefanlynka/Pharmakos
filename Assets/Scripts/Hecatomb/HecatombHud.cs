using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Hecatomb counter and the Ire's tint (prototype; see HecatombRules and Docs/Hecatomb.md). A frieze of bucrania
/// (ox skulls, the Greek emblem of sacrifice), one per offering up to the line: each fills in its offering's colour as
/// rituals spend it, hovering or aiming a ritual previews what it would add, and the line's last skull blazes when a
/// ritual would cross it. While a god's Ire looms the screen's edges glow in that god's colour.
///
/// Prefab: Resources/Hecatomb/HecatombHUD (an overlay canvas that never takes clicks). It isn't in GameScene: the
/// prototype loads it the first time it's switched on, so the shipping scene is untouched. Layout, colours and copy are
/// on the prefab; code only fills in the count.
/// </summary>
public class HecatombHud : MonoBehaviour
{
    const string PrefabPath = "Hecatomb/HecatombHUD";

    public static HecatombHud Instance { get; private set; }

    [Header("Counter")]
    [SerializeField] CanvasGroup counterGroup;
    [SerializeField] RectTransform counter;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text countText;
    [SerializeField] TMP_Text statusText;
    [SerializeField] RectTransform marks;
    [Tooltip("One bucranium; copied once per offering up to the line.")]
    [SerializeField] Image markTemplate;
    [SerializeField] float maxMarksWidth = 400f;
    [SerializeField] float maxMarkSize = 30f;
    [SerializeField] float markSpacing = 3f;

    [Header("Mark colours")]
    [SerializeField] Color emptyMark = new Color(0.91f, 0.86f, 0.76f, 0.18f);
    [SerializeField] Color bloodMark = new Color(0.78f, 0.2f, 0.23f);
    [SerializeField] Color boneMark = new Color(0.85f, 0.83f, 0.8f);
    [SerializeField] Color cropMark = new Color(0.31f, 0.6f, 0.36f);
    [SerializeField] Color scrollMark = new Color(0.31f, 0.53f, 0.75f);
    [Tooltip("Strength of the marks a hovered or aimed ritual would fill.")]
    [SerializeField, Range(0f, 1f)] float previewAlpha = 0.5f;
    [SerializeField] Color countColor = new Color(0.85f, 0.71f, 0.35f);
    [SerializeField] Color crossingColor = new Color(1f, 0.9f, 0.62f);

    [Header("Copy")]
    [SerializeField] string idleStatus = "Spend {0} offerings on rituals in one turn";
    [SerializeField] string progressStatus = "{0} more this turn";
    [SerializeField] string previewStatus = "{0}: +{1}";
    [SerializeField] string crossingStatus = "{0}: HECATOMB. {1} will come";
    [SerializeField] string satedStatus = "{0} is sated: it won't count";
    [SerializeField] string ireStatus = "{0}'s Ire. {0} comes when your turn ends";
    [SerializeField] string descendingStatus = "{0} descends";
    [SerializeField] string godFightStatus = "{0} has come down";
    [SerializeField] string inactiveStatus = "No Hecatomb in this fight";

    [Header("Ire")]
    [Tooltip("The screen's edges, darkened toward the angry god's colour while its Ire looms.")]
    [SerializeField] Image ireTint;
    [Tooltip("How much of the god's light is in the darkened edge (0 = black).")]
    [SerializeField, Range(0f, 1f)] float ireBrightness = 0.14f;
    [SerializeField, Range(0f, 1f)] float ireAlpha = 0.8f;
    [SerializeField, Range(0f, 1f)] float irePulse = 0.3f;
    [SerializeField] float irePulseSpeed = 1.2f;
    [Tooltip("At the HECATOMB and as the god comes down, the edge closes in: near black (below Ire Brightness) and nearly opaque, so the burning portrait is the brightest thing on screen.")]
    [SerializeField, Range(0f, 1f)] float flareBrightness = 0.04f;

    readonly List<Image> markImages = new List<Image>();
    int builtLine = -1;
    bool ireShown;
    /// <summary>The god's arrival has played (the rules move on before the animations do).</summary>
    bool godShown = true;
    /// <summary>The god's strike has played and its reveal hasn't yet.</summary>
    bool descending;
    Color ireColour = Color.white;
    float flare;
    float punch;

    // ------------------------------------------------------------------------------------- static API ---
    /// <summary>Loads the HUD the first time the prototype is on.</summary>
    public static void Ensure()
    {
        if (Instance != null || !HecatombRules.Enabled)
            return;
        GameObject prefab = Resources.Load<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("HecatombHud: no prefab at Resources/" + PrefabPath);
            return;
        }
        Instantiate(prefab).name = prefab.name;
    }

    public static void OnHecatomb(string fedGod, string rival)
    {
        Ensure();
        if (Instance == null) return;
        Instance.ireShown = true;
        Instance.godShown = false;
        Instance.ireColour = HecatombRules.ColourOf(rival);
        Instance.flare = 1f;
        Instance.punch = 1f;
    }

    public static void OnGodDescends(string god)
    {
        if (Instance == null) return;
        Instance.ireShown = true;
        Instance.godShown = false;
        Instance.descending = true;
        Instance.ireColour = HecatombRules.ColourOf(god);
        Instance.flare = 1f;
    }

    public static void OnGodArrived(string god)
    {
        if (Instance == null) return;
        Instance.ireShown = false;
        Instance.godShown = true;
        Instance.descending = false;
    }

    /// <summary>The god's face on the enemy portrait (HecatombGods.Portrait), the size of the enemy's own portrait.</summary>
    public static void DressPortrait(ViewPlayerPortrait portrait, string god)
    {
        SpriteRenderer renderer = portrait != null ? portrait.PortraitRenderer : null;
        if (renderer == null)
            return;
        Sprite reference = renderer.sprite != null ? renderer.sprite : Resources.Load<Sprite>("Images/Portraits/Archiereus");
        float size = reference != null ? Mathf.Min(reference.bounds.size.x, reference.bounds.size.y) : 1f;
        Sprite face = HecatombGods.Portrait(god, size);
        if (face != null)
            renderer.sprite = face;
    }

    // ----------------------------------------------------------------------------------------- life ---
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (markTemplate != null)
            markTemplate.gameObject.SetActive(false);
        if (ireTint != null)
            ireTint.color = new Color(1f, 1f, 1f, 0f);
        if (counterGroup != null)
            counterGroup.alpha = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        bool show = HecatombRules.Enabled && InCombat();

        if (!HecatombRules.IrePending && !HecatombRules.ArrivalUnderway && godShown)
            ireShown = false;
        if (!HecatombRules.GodFight && !HecatombRules.ArrivalUnderway && !HecatombRules.IrePending)
            godShown = true;

        float dt = Time.unscaledDeltaTime;
        if (counterGroup != null)
            counterGroup.alpha = Mathf.MoveTowards(counterGroup.alpha, show ? 1f : 0f, dt * 4f);

        flare = Mathf.MoveTowards(flare, 0f, dt * 0.8f);
        punch = Mathf.MoveTowards(punch, 0f, dt * 2.5f);
        if (counter != null)
            counter.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(punch * Mathf.PI));

        UpdateIre(show);
        if (show)
            UpdateCounter();
    }

    static bool InCombat()
    {
        Controller controller = Controller.Instance;
        return controller != null && controller.GameRunning && controller.PlaceScreen == ScreenName.Game
            && controller.CanonGameState != null;
    }

    void UpdateIre(bool show)
    {
        if (ireTint == null)
            return;
        float target = 0f;
        if (show && ireShown)
        {
            float pulse = 1f - irePulse * 0.5f * (1f + Mathf.Sin(Time.unscaledTime * irePulseSpeed * Mathf.PI));
            target = Mathf.Lerp(ireAlpha * pulse, 0.95f, flare);
        }
        Color c = Color.Lerp(Color.black, ireColour, Mathf.Lerp(ireBrightness, flareBrightness, flare));
        c.a = Mathf.MoveTowards(ireTint.color.a, target, Time.unscaledDeltaTime * 2f);
        ireTint.color = c;
    }

    // -------------------------------------------------------------------------------------- counter ---
    void UpdateCounter()
    {
        int line = HecatombRules.Line;
        if (line != builtLine)
            BuildMarks(line);

        Ritual preview = PreviewRitual();
        int countAfter = HecatombRules.Count;
        bool crosses = false;
        bool sated = false;
        if (preview != null && HecatombRules.Preview(preview, out countAfter, out crosses))
            sated = HecatombRules.IsSated(preview.God);
        else
            preview = null;

        List<OfferingType> previewTypes = preview != null && !sated ? PreviewTypes(preview) : null;

        // The rules run ahead of the animations: from the paying click until HECATOMB plays the line is crossed
        // but not yet shown (filled marks, no Ire); from HECATOMB until the god's reveal the Ire shows.
        bool angry = ireShown;
        bool godHere = HecatombRules.GodFight && godShown;
        bool crossedUnseen = !angry && !godHere
            && (HecatombRules.IrePending || HecatombRules.ArrivalUnderway || HecatombRules.GodFight);

        int counted = HecatombRules.CountedOfferings.Count;
        float blink = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 6f);
        for (int i = 0; i < markImages.Count; i++)
        {
            Image mark = markImages[i];
            Color c;
            if (godHere)
                c = emptyMark;
            else if (angry)
                c = Color.Lerp(ireColour, crossingColor, 0.5f);
            else if (crossedUnseen)
                c = i < counted ? MarkColour(HecatombRules.CountedOfferings[i]) : crossingColor;
            else if (i < counted)
                c = MarkColour(HecatombRules.CountedOfferings[i]);
            else if (previewTypes != null && i - counted < previewTypes.Count)
            {
                c = MarkColour(previewTypes[i - counted]);
                c.a *= previewAlpha * (crosses ? blink + 0.3f : 1f);
            }
            else
                c = emptyMark;
            mark.color = c;
            bool last = i == markImages.Count - 1;
            mark.rectTransform.localScale = Vector3.one * (last && crosses ? 1.15f + 0.1f * blink : 1f);
        }

        if (countText != null)
        {
            if (angry || godHere)
                countText.text = "";
            else if (crossedUnseen)
                countText.text = Mathf.Max(HecatombRules.Count, line) + " / " + line;
            else if (preview != null && !sated && countAfter > HecatombRules.Count)
                countText.text = HecatombRules.Count + " <size=70%>+" + (countAfter - HecatombRules.Count) + "</size> / " + line;
            else
                countText.text = HecatombRules.Count + " / " + line;
            countText.color = crosses ? Color.Lerp(countColor, crossingColor, blink) : countColor;
        }
        if (statusText != null)
            statusText.text = crossedUnseen ? "" : Status(preview, countAfter, crosses, sated, line, godHere);
    }

    string Status(Ritual preview, int countAfter, bool crosses, bool sated, int line, bool godHere)
    {
        if (godHere)
            return string.Format(godFightStatus, HecatombRules.DisplayName(HecatombRules.CurrentGod));
        if (HecatombRules.GodFight || HecatombRules.ArrivalUnderway || descending)
            return string.Format(descendingStatus, HecatombRules.DisplayName(HecatombRules.Rival));
        if (HecatombRules.IrePending)
            return string.Format(ireStatus, HecatombRules.DisplayName(HecatombRules.Rival));
        if (!HecatombRules.ActiveThisFight)
            return inactiveStatus;
        if (preview != null)
        {
            string god = HecatombRules.DisplayName(preview.God);
            if (sated)
                return string.Format(satedStatus, god);
            if (crosses)
                return string.Format(crossingStatus, god, HecatombRules.DisplayName(HecatombRules.RivalOf(preview.God)));
            return string.Format(previewStatus, god, countAfter - HecatombRules.Count);
        }
        if (HecatombRules.Count == 0)
            return string.Format(idleStatus, line);
        return string.Format(progressStatus, Mathf.Max(0, line - HecatombRules.Count));
    }

    static Ritual PreviewRitual()
    {
        SelectionHandler selection = View.Instance != null ? View.Instance.SelectionHandler : null;
        if (selection == null)
            return null;
        Ritual ritual = null;
        if (selection.SelectedRitual != null)
            ritual = selection.SelectedRitual.Ritual;
        else if (selection.CurrentHover is ViewRitual viewRitual)
            ritual = viewRitual.Ritual;
        if (ritual == null || ritual.Owner == null || !ritual.Owner.IsHuman)
            return null;
        return ritual;
    }

    static List<OfferingType> PreviewTypes(Ritual ritual)
    {
        var types = new List<OfferingType>();
        foreach (OfferingType type in new[] { OfferingType.Blood, OfferingType.Bone, OfferingType.Crop, OfferingType.Scroll })
        {
            if (!ritual.Costs.TryGetValue(type, out int value))
                continue;
            int reduction = ritual.Owner.RitualCostReductions.TryGetValue(type, out int r) ? r : 0;
            for (int i = 0; i < Mathf.Max(0, value - reduction); i++)
                types.Add(type);
        }
        return types;
    }

    Color MarkColour(OfferingType type)
    {
        switch (type)
        {
            case OfferingType.Blood: return bloodMark;
            case OfferingType.Bone: return boneMark;
            case OfferingType.Crop: return cropMark;
            case OfferingType.Scroll: return scrollMark;
            default: return countColor;
        }
    }

    void BuildMarks(int line)
    {
        builtLine = line;
        foreach (Image image in markImages)
            if (image != null) Destroy(image.gameObject);
        markImages.Clear();
        if (markTemplate == null || marks == null || line <= 0)
            return;

        float size = Mathf.Min(maxMarkSize, (maxMarksWidth - markSpacing * (line - 1)) / line);
        for (int i = 0; i < line; i++)
        {
            Image mark = Instantiate(markTemplate, marks);
            mark.gameObject.SetActive(true);
            mark.name = "Mark " + (i + 1);
            RectTransform rect = mark.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = new Vector2(size * 0.5f + i * (size + markSpacing), 0f);
            markImages.Add(mark);
        }
    }
}
