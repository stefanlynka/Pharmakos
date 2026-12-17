using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Hubris counter and the Ire's tint (see HubrisRules and Docs/Hubris.md). One mark per offering up to the line:
/// each fills in its offering's colour as rituals spend it, hovering or aiming a ritual previews what it would add, and
/// the line's last mark blazes when a ritual would cross it. Short lines are a frieze of bucrania (ox skulls, the Greek
/// emblem of sacrifice); longer ones are rows of pips in fives. While a god's Ire looms the screen's edges darken toward
/// that god's colour. Under the count: the best turn this fight and this run (for finding where the line belongs).
///
/// Prefab: Resources/Hubris/HubrisHUD (an overlay canvas that never takes clicks), on the board's right, clear of the
/// altars' popups. It isn't in GameScene (it loads the first time Hubris is on), so the scene is untouched. Layout,
/// colours and copy are on the prefab; code only fills in the count.
/// </summary>
public class HubrisHud : MonoBehaviour
{
    const string PrefabPath = "Hubris/HubrisHUD";

    public static HubrisHud Instance { get; private set; }

    [Header("Counter")]
    [SerializeField] CanvasGroup counterGroup;
    [SerializeField] RectTransform counter;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text countText;
    [SerializeField] TMP_Text statusText;
    [Tooltip("The best turn this fight and this run (optional).")]
    [SerializeField] TMP_Text bestText;
    [Tooltip("The marks fill this rect's width and height.")]
    [SerializeField] RectTransform marks;
    [Tooltip("One bucranium; copied once per offering up to the line.")]
    [SerializeField] Image markTemplate;
    [SerializeField] float maxMarkSize = 30f;
    [SerializeField] float markSpacing = 3f;
    [Tooltip("Lines longer than this are drawn as pips (rows of small bars in fives) instead of bucrania.")]
    [SerializeField] int maxSkulls = 15;
    [Tooltip("Most pips in one row.")]
    [SerializeField] int pipsPerRow = 25;
    [SerializeField] float pipSpacing = 2f;
    [Tooltip("The gap after every fifth pip.")]
    [SerializeField] float pipGroupGap = 6f;
    [SerializeField] float pipRowGap = 4f;
    [Tooltip("Pip sprite (empty: a plain bar).")]
    [SerializeField] Sprite pipSprite;
    [Tooltip("Empty pips are solid bars, so they read much brighter than an empty skull: their Empty Mark alpha is scaled by this.")]
    [SerializeField, Range(0f, 1f)] float emptyPipAlpha = 0.35f;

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
    [Tooltip("{0} best turn this fight, {1} this run.")]
    [SerializeField] string bestStatus = "Best turn  {0} this fight  ·  {1} this run";
    [Tooltip("Strength of the marks in a fight without Hecatombs (they still show what rituals took).")]
    [SerializeField, Range(0f, 1f)] float inactiveAlpha = 0.45f;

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
    bool pipMode;
    bool ireShown;
    /// <summary>The god's arrival has played (the rules move on before the animations do).</summary>
    bool godShown = true;
    /// <summary>The HECATOMB moment has played and the god hasn't arrived yet (animation time, not rules time).</summary>
    public bool IreShown => ireShown;
    /// <summary>False from the HECATOMB moment until the god's arrival has played.</summary>
    public bool GodShown => godShown;
    /// <summary>The god's strike has played and its reveal hasn't yet.</summary>
    bool descending;
    Color ireColour = Color.white;
    float flare;
    float punch;

    // ------------------------------------------------------------------------------------- static API ---
    /// <summary>Loads the HUD the first time Hubris is on.</summary>
    public static void Ensure()
    {
        if (Instance != null || !HubrisRules.Enabled)
            return;
        GameObject prefab = Resources.Load<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("HubrisHud: no prefab at Resources/" + PrefabPath);
            return;
        }
        Instantiate(prefab).name = prefab.name;
        ZeusStormMarker.Ensure();
    }

    public static void OnHecatomb(string fedGod, string rival)
    {
        Ensure();
        if (Instance == null) return;
        Instance.ireShown = true;
        Instance.godShown = false;
        Instance.ireColour = HubrisRules.ColourOf(rival);
        Instance.flare = 1f;
        Instance.punch = 1f;
    }

    public static void OnGodDescends(string god)
    {
        if (Instance == null) return;
        Instance.ireShown = true;
        Instance.godShown = false;
        Instance.descending = true;
        Instance.ireColour = HubrisRules.ColourOf(god);
        Instance.flare = 1f;
    }

    public static void OnGodArrived(string god)
    {
        if (Instance == null) return;
        Instance.ireShown = false;
        Instance.godShown = true;
        Instance.descending = false;
    }

    /// <summary>The god's face on the enemy portrait (HubrisGods.Portrait), the size of the enemy's own portrait.</summary>
    public static void DressPortrait(ViewPlayerPortrait portrait, string god)
    {
        SpriteRenderer renderer = portrait != null ? portrait.PortraitRenderer : null;
        if (renderer == null)
            return;
        Sprite reference = renderer.sprite != null ? renderer.sprite : Resources.Load<Sprite>("Images/Portraits/Archiereus");
        float size = reference != null ? Mathf.Min(reference.bounds.size.x, reference.bounds.size.y) : 1f;
        Sprite face = HubrisGods.Portrait(god, size);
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
        bool show = HubrisRules.Enabled && InCombat() && (HasAltar() || HubrisRules.GodFight || HubrisRules.IrePending);

        if (!HubrisRules.IrePending && !HubrisRules.ArrivalUnderway && godShown)
            ireShown = false;
        if (!HubrisRules.GodFight && !HubrisRules.ArrivalUnderway && !HubrisRules.IrePending)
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

    /// <summary>The counter means nothing until the player has a ritual (a fresh run starts with none).</summary>
    static bool HasAltar()
    {
        Player human = Controller.Instance != null ? Controller.Instance.Player1 : null;
        return human != null && (human.MinorRitual != null || human.MajorRitual != null);
    }

    public static bool InCombat()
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
        int line = HubrisRules.Line;
        if (line != builtLine)
            BuildMarks(line);

        Ritual preview = PreviewRitual();
        int countAfter = HubrisRules.Count;
        bool crosses = false;
        bool sated = false;
        if (preview != null && HubrisRules.Preview(preview, out countAfter, out crosses))
            sated = HubrisRules.IsSated(preview.God);
        else
            preview = null;

        List<OfferingType> previewTypes = preview != null && !sated ? PreviewTypes(preview) : null;

        // The rules run ahead of the animations: from the paying click until HECATOMB plays the line is crossed
        // but not yet shown (filled marks, no Ire); from HECATOMB until the god's reveal the Ire shows.
        bool angry = ireShown;
        bool godHere = HubrisRules.GodFight && godShown;
        bool crossedUnseen = !angry && !godHere
            && (HubrisRules.IrePending || HubrisRules.ArrivalUnderway || HubrisRules.GodFight);

        // A fight without Hecatombs (a boss, the tutorial) still shows what rituals took this turn, faintly.
        bool inactive = !HubrisRules.ActiveThisFight && !HubrisRules.GodFight && !HubrisRules.IrePending
            && !HubrisRules.ArrivalUnderway && !angry;
        List<OfferingType> filled = inactive ? HubrisRules.SpentOfferings : HubrisRules.CountedOfferings;
        int counted = filled.Count;
        float blink = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 6f);
        Color empty = emptyMark;
        if (pipMode)
            empty.a *= emptyPipAlpha;
        for (int i = 0; i < markImages.Count; i++)
        {
            Image mark = markImages[i];
            Color c;
            if (godHere)
                c = empty;
            else if (angry)
                c = Color.Lerp(ireColour, crossingColor, 0.5f);
            else if (crossedUnseen)
                c = i < counted ? MarkColour(filled[i]) : crossingColor;
            else if (inactive)
            {
                c = i < counted ? MarkColour(filled[i]) : empty;
                if (i < counted)
                    c.a *= inactiveAlpha;
            }
            else if (i < counted)
                c = MarkColour(filled[i]);
            else if (previewTypes != null && i - counted < previewTypes.Count)
            {
                c = MarkColour(previewTypes[i - counted]);
                c.a *= previewAlpha * (crosses ? blink + 0.3f : 1f);
            }
            else
                c = empty;
            mark.color = c;
            bool last = i == markImages.Count - 1;
            mark.rectTransform.localScale = Vector3.one * (last && crosses ? 1.15f + 0.1f * blink : 1f);
        }

        if (countText != null)
        {
            if (angry || godHere)
                countText.text = "";
            else if (inactive)
                countText.text = HubrisRules.SpentThisTurn + " / " + line;
            else if (crossedUnseen)
                countText.text = Mathf.Max(HubrisRules.Count, line) + " / " + line;
            else if (preview != null && !sated && countAfter > HubrisRules.Count)
                countText.text = HubrisRules.Count + " <size=70%>+" + (countAfter - HubrisRules.Count) + "</size> / " + line;
            else
                countText.text = HubrisRules.Count + " / " + line;
            countText.color = crosses ? Color.Lerp(countColor, crossingColor, blink) : countColor;
        }
        if (statusText != null)
            statusText.text = crossedUnseen ? "" : Status(preview, countAfter, crosses, sated, line, godHere);
        if (bestText != null)
            bestText.text = angry || godHere ? "" : string.Format(bestStatus, HubrisRules.BestTurnThisFight, HubrisRules.BestTurnThisRun);
    }

    string Status(Ritual preview, int countAfter, bool crosses, bool sated, int line, bool godHere)
    {
        if (godHere)
            return string.Format(godFightStatus, HubrisRules.DisplayName(HubrisRules.CurrentGod));
        if (HubrisRules.GodFight || HubrisRules.ArrivalUnderway || descending)
            return string.Format(descendingStatus, HubrisRules.DisplayName(HubrisRules.Rival));
        if (HubrisRules.IrePending)
            return string.Format(ireStatus, HubrisRules.DisplayName(HubrisRules.Rival));
        if (!HubrisRules.ActiveThisFight)
            return inactiveStatus;
        if (preview != null)
        {
            string god = HubrisRules.DisplayName(preview.God);
            if (sated)
                return string.Format(satedStatus, god);
            if (crosses)
                return string.Format(crossingStatus, god, HubrisRules.DisplayName(HubrisRules.RivalOf(preview.God)));
            return string.Format(previewStatus, god, countAfter - HubrisRules.Count);
        }
        if (HubrisRules.Count == 0)
            return string.Format(idleStatus, line);
        return string.Format(progressStatus, Mathf.Max(0, line - HubrisRules.Count));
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

        float width = marks.rect.width;
        float height = marks.rect.height;
        bool pips = line > maxSkulls;
        pipMode = pips;
        int rows = pips ? Mathf.CeilToInt(line / (float)Mathf.Max(1, pipsPerRow)) : 1;
        int perRow = Mathf.CeilToInt(line / (float)rows);
        int groups = pips ? Mathf.CeilToInt(perRow / 5f) : 1;

        float markWidth, markHeight;
        if (pips)
        {
            float gaps = pipSpacing * (perRow - 1) + (pipGroupGap - pipSpacing) * (groups - 1);
            markWidth = Mathf.Min(maxMarkSize * 0.5f, (width - gaps) / perRow);
            markHeight = Mathf.Min(maxMarkSize * 0.8f, (height - pipRowGap * (rows - 1)) / rows);
        }
        else
        {
            markWidth = markHeight = Mathf.Min(maxMarkSize, (width - markSpacing * (line - 1)) / line, height);
        }
        float rowsHeight = rows * markHeight + (rows - 1) * pipRowGap;

        for (int i = 0; i < line; i++)
        {
            int row = i / perRow;
            int column = i % perRow;
            Image mark = Instantiate(markTemplate, marks);
            mark.gameObject.SetActive(true);
            mark.name = "Mark " + (i + 1);
            if (pips)
            {
                mark.sprite = pipSprite;
                mark.preserveAspect = false;
            }
            RectTransform rect = mark.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(markWidth, markHeight);
            float x = pips
                ? markWidth * 0.5f + column * (markWidth + pipSpacing) + (column / 5) * (pipGroupGap - pipSpacing)
                : markWidth * 0.5f + i * (markWidth + markSpacing);
            float y = rowsHeight * 0.5f - markHeight * 0.5f - row * (markHeight + pipRowGap);
            rect.anchoredPosition = new Vector2(x, y);
            markImages.Add(mark);
        }
    }
}
