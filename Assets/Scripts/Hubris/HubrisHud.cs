using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Hubris counter and the Ire's tint (see HubrisRules and Docs/Hubris.md). The counter is a black-glaze dish with an
/// ox skull (the Greek emblem of sacrifice) and a ring cut into one segment per offering up to the line. Each segment
/// fills in its offering's colour as rituals spend it, the skull brightens with them, hovering or aiming a ritual
/// previews what it would add, and the whole dish blazes when a ritual would cross the line. In a god fight the god's
/// sigil takes the skull's place. No text on it: hovering it says what it is (a text popup).
///
/// Prefab: Resources/Hubris/HubrisHUD (an overlay canvas that never takes clicks), top left, clear of the altars' popups.
/// It isn't in GameScene (it loads the first time Hubris is on), so the scene is untouched. Layout, colours and copy are on the prefab; code only fills in the count.
/// </summary>
public class HubrisHud : MonoBehaviour
{
    const string PrefabPath = "Hubris/HubrisHUD";

    public static HubrisHud Instance { get; private set; }

    [Header("Counter")]
    [SerializeField] CanvasGroup counterGroup;
    [SerializeField] RectTransform counter;
    [Tooltip("One segment of the ring (a radially filled Image); copied once per offering up to the line.")]
    [SerializeField] Image markTemplate;
    [Tooltip("The segments' parent, the size of the dish.")]
    [SerializeField] RectTransform marks;
    [SerializeField] Image skull;
    [Tooltip("The god who came down, in the skull's place")]
    [SerializeField] RawImage sigil;
    [SerializeField] Image glow;
    [Tooltip("Degrees between two segments (less when there are many)")]
    [SerializeField] float segmentGap = 5f;
    [Tooltip("Lines longer than this get a wider gap after every fifth segment, so they can be counted.")]
    [SerializeField] int groupFrom = 11;
    [SerializeField] float groupGap = 7f;

    [Header("Mark colours")]
    [SerializeField] Color emptyMark = new Color(0.17f, 0.145f, 0.125f);
    [SerializeField] Color bloodMark = new Color(0.78f, 0.2f, 0.23f);
    [SerializeField] Color boneMark = new Color(0.85f, 0.83f, 0.8f);
    [SerializeField] Color cropMark = new Color(0.31f, 0.6f, 0.36f);
    [SerializeField] Color scrollMark = new Color(0.31f, 0.53f, 0.75f);
    [Tooltip("Strength of the marks a hovered or aimed ritual would fill.")]
    [SerializeField, Range(0f, 1f)] float previewAlpha = 0.6f;
    [SerializeField] Color skullIdle = new Color(0.42f, 0.38f, 0.33f);
    [SerializeField] Color skullLit = new Color(0.93f, 0.88f, 0.78f);
    [SerializeField] Color crossingColor = new Color(1f, 0.9f, 0.62f);

    [Header("Popup copy (on hover)")]
    [Tooltip("{0} is the line")]
    [SerializeField] string idleStatus = "Spend {0} offerings on rituals in one turn";
    [Tooltip("Added below once some are spent. {0} so far")]
    [SerializeField] string progressStatus = "{0} so far";
    [Tooltip("Added below when a god has been fed this run. {0} their names")]
    [SerializeField] string satedStatus = "Already sated: {0}";
    [SerializeField] string ireStatus = "{0} comes when your turn ends";
    [SerializeField] string godFightStatus = "{0} has come down";
    [SerializeField] string inactiveStatus = "No Hecatomb in this fight";
    [Tooltip("Strength of the marks in a fight without Hecatombs (they still show what rituals took).")]
    [SerializeField, Range(0f, 1f)] float inactiveAlpha = 0.45f;

    [Header("Ire")]
    [Tooltip("The screen's edges, darkened toward the angry god's colour while its Ire looms.")]
    [SerializeField] Image ireTint;
    [Tooltip("How much of the god's light is in the darkened edge (0 = black).")]
    [SerializeField, Range(0f, 1f)] float ireBrightness = 0.035f;
    [SerializeField, Range(0f, 1f)] float ireAlpha = 0.8f;
    [SerializeField, Range(0f, 1f)] float irePulse = 0.3f;
    [SerializeField] float irePulseSpeed = 1.2f;
    [Tooltip("At the HECATOMB and as the god comes down, the edge closes in: near black (below Ire Brightness) and nearly opaque, so the burning portrait is the brightest thing on screen.")]
    [SerializeField, Range(0f, 1f)] float flareBrightness = 0.04f;

    readonly List<Image> markImages = new List<Image>();
    readonly List<float> markFlash = new List<float>();
    int builtLine = -1;
    int litBefore;
    string sigilGod;
    string popupText;
    bool ireShown;
    /// <summary>The god's arrival has played (the rules move on before the animations do).</summary>
    bool godShown = true;
    /// <summary>False from the HECATOMB moment until the god's arrival has played.</summary>
    public bool GodShown => godShown;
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
        ErisApple.Ensure();
        GodStage.Ensure();
    }

    /// <summary>The dish, for the tutorial's spotlight (null while it isn't showing).</summary>
    public static RectTransform Dish => Instance != null && Instance.isActiveAndEnabled ? Instance.counter : null;

    public static void OnHecatomb(string fedGod, string rival)
    {
        TutorialDirector.OnHecatomb();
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
        Instance.ireColour = HubrisRules.ColourOf(god);
        Instance.flare = 1f;
    }

    public static void OnGodArrived(string god)
    {
        if (Instance == null) return;
        Instance.ireShown = false;
        Instance.godShown = true;
    }

    /// <summary>The god's face on the enemy portrait (HubrisGods.Portrait), size units across (0 = as the enemy's own portrait).</summary>
    public static void DressPortrait(ViewPlayerPortrait portrait, string god, float size = 0f)
    {
        SpriteRenderer renderer = portrait != null ? portrait.PortraitRenderer : null;
        if (renderer == null)
            return;
        if (size <= 0f)
        {
            Sprite reference = renderer.sprite != null ? renderer.sprite : Resources.Load<Sprite>("Images/Portraits/Archiereus");
            size = reference != null ? Mathf.Min(reference.bounds.size.x, reference.bounds.size.y) : 1f;
        }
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

    void OnDisable() => HidePopup();

    void Update()
    {
        // In the tutorial it stays away until the first Hecatomb is on offer (TutorialHecatomb).
        bool lessonAhead = HubrisRules.InTutorialFight && !TutorialHecatomb.Opened;
        bool show = HubrisRules.Enabled && InCombat() && !lessonAhead
            && (HasAltar() || HubrisRules.GodFight || HubrisRules.IrePending);

        if (!HubrisRules.IrePending && !HubrisRules.ArrivalUnderway && godShown)
            ireShown = false;
        if (!HubrisRules.GodFight && !HubrisRules.ArrivalUnderway && !HubrisRules.IrePending)
            godShown = true;

        float dt = Time.unscaledDeltaTime;
        if (counterGroup != null)
            // Never over the fight's title card: it comes up with the board.
            counterGroup.alpha = Mathf.Min(Mathf.MoveTowards(counterGroup.alpha, show ? 1f : 0f, dt * 4f),
                1f - HoverGate.BoardDarkness);

        flare = Mathf.MoveTowards(flare, 0f, dt * 0.8f);
        punch = Mathf.MoveTowards(punch, 0f, dt * 2.5f);
        if (counter != null)
            counter.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(punch * Mathf.PI));

        UpdateIre(show);
        if (show)
            UpdateCounter();
        UpdatePopup(show);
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
        bool crosses = false;
        if (preview != null && (!HubrisRules.Preview(preview, out _, out crosses) || HubrisRules.IsSated(preview.God)))
            preview = null;
        List<OfferingType> previewTypes = preview != null ? PreviewTypes(preview) : null;

        // The rules run ahead of the animations: from the paying click until HECATOMB plays the line is crossed
        // but not yet shown (filled marks, no Ire); from HECATOMB until the god's reveal the Ire shows.
        bool angry = ireShown;
        bool godHere = GodHere;
        bool crossedUnseen = !angry && !godHere
            && (HubrisRules.IrePending || HubrisRules.ArrivalUnderway || HubrisRules.GodFight);

        // A fight without Hecatombs (a boss, Archiereus) still shows what rituals took this turn, faintly.
        bool inactive = Inactive;
        List<OfferingType> filled = inactive ? HubrisRules.SpentOfferings : HubrisRules.CountedOfferings;
        int counted = filled.Count;
        float dt = Time.unscaledDeltaTime;
        float blink = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 6f);
        float slow = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 2.4f);
        Color wrath = Color.Lerp(ireColour, crossingColor, 0.35f);

        for (int i = litBefore; i < counted && i < markFlash.Count; i++)
            markFlash[i] = 1f; // just paid: flares white, then settles into its colour
        litBefore = counted;

        for (int i = 0; i < markImages.Count; i++)
        {
            markFlash[i] = Mathf.MoveTowards(markFlash[i], 0f, dt * 1.8f);
            Color c;
            if (godHere)
                c = emptyMark;
            else if (angry)
                c = wrath * slow;
            else if (crossedUnseen)
                c = i < counted ? MarkColour(filled[i]) : crossingColor;
            else if (i < counted)
                c = inactive ? Color.Lerp(emptyMark, MarkColour(filled[i]), inactiveAlpha) : MarkColour(filled[i]);
            else if (previewTypes != null && i - counted < previewTypes.Count)
                c = Color.Lerp(emptyMark, MarkColour(previewTypes[i - counted]), previewAlpha * (crosses ? blink + 0.3f : 1f));
            else
                c = emptyMark;
            c = Color.Lerp(c, Color.white, markFlash[i] * 0.7f);
            c.a = 1f;
            markImages[i].color = c;
        }

        float fill = line > 0 ? Mathf.Clamp01(counted / (float)line) : 0f;
        Color bone = Color.Lerp(skullIdle, skullLit, fill);
        float glowAlpha = fill * 0.25f;
        Color glowColour = crossingColor;
        if (angry || crossedUnseen)
        {
            bone = Color.Lerp(crossingColor, Color.white, 0.3f);
            glowColour = angry ? wrath : crossingColor;
            glowAlpha = 0.8f * slow;
        }
        else if (crosses)
        {
            bone = Color.Lerp(skullLit, crossingColor, blink);
            glowAlpha = 0.35f + 0.4f * blink;
        }
        else if (inactive)
            bone = skullIdle * 0.8f;
        bone.a = 1f;

        if (skull != null)
        {
            skull.enabled = !godHere;
            skull.color = bone;
            skull.rectTransform.localScale = Vector3.one * (crosses ? 1.06f + 0.05f * blink : 1f);
        }
        if (sigil != null)
        {
            sigil.enabled = godHere;
            if (godHere)
            {
                ShowSigil(HubrisRules.CurrentGod);
                Color god = HubrisRules.ColourOf(HubrisRules.CurrentGod);
                sigil.color = new Color(god.r, god.g, god.b, 0.75f + 0.25f * slow);
                glowColour = god;
                glowAlpha = 0.3f * slow;
            }
        }
        if (glow != null)
        {
            glowColour.a = glowAlpha;
            glow.color = glowColour;
        }
    }

    bool GodHere => HubrisRules.GodFight && godShown;

    bool Inactive => !HubrisRules.ActiveThisFight && !HubrisRules.GodFight && !HubrisRules.IrePending
        && !HubrisRules.ArrivalUnderway && !ireShown;

    void ShowSigil(string god)
    {
        if (sigilGod == god)
            return;
        sigilGod = god;
        RitualTheme theme = Resources.Load<RitualTheme>("Content/RitualThemes/" + god);
        sigil.texture = theme != null ? theme.Sigil : null;
    }

    // ---------------------------------------------------------------------------------------- popup ---
    /// <summary>The dish takes no raycasts (clicks pass through to the board), so its hover is read here.</summary>
    void UpdatePopup(bool show)
    {
        if (!show || counter == null || !HoverGate.CanHoverWorld
            || Vector2.Distance(PointerInput.Position, counter.position) > counter.rect.width * 0.47f * counter.lossyScale.x)
        {
            HidePopup();
            return;
        }
        string text = PopupText();
        if (text == popupText || PopupScreenHandler.Instance == null)
            return;
        popupText = text;
        // Popups place themselves in screen pixels; on this overlay canvas the dish already is
        if (!counter.TryGetComponent(out ScreenRectAnchor anchor))
            anchor = counter.gameObject.AddComponent<ScreenRectAnchor>();
        Vector2 size = counter.rect.size * counter.lossyScale.x;
        anchor.ScreenRect = new Rect((Vector2)counter.position - size * 0.5f, size);
        PopupScreenHandler.Instance.ShowTextPopup(text, counter, PopupPosition.Right);
    }

    void HidePopup()
    {
        if (popupText == null)
            return;
        popupText = null;
        if (PopupScreenHandler.Instance != null)
            PopupScreenHandler.Instance.HideTextPopup(counter);
    }

    string PopupText()
    {
        if (GodHere)
            return string.Format(godFightStatus, HubrisRules.DisplayName(HubrisRules.CurrentGod));
        if (HubrisRules.GodFight || HubrisRules.ArrivalUnderway || HubrisRules.IrePending)
            return string.Format(ireStatus, HubrisRules.DisplayName(HubrisRules.Rival));
        if (Inactive)
            return inactiveStatus;
        string text = string.Format(idleStatus, HubrisRules.Line);
        if (HubrisRules.Count > 0)
            text += "\n" + string.Format(progressStatus, HubrisRules.Count);
        if (HubrisRules.SatedGods.Count > 0)
        {
            var names = new List<string>();
            foreach (string god in HubrisRules.SatedGods)
                names.Add(HubrisRules.DisplayName(god));
            text += "\n" + string.Format(satedStatus, string.Join(", ", names));
        }
        return text;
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
            int paid = ritual.GetCost(type, ritual.Owner);
            for (int i = 0; i < paid; i++)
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
            default: return crossingColor;
        }
    }

    /// <summary>Cuts the ring into one segment per offering, clockwise from the top.</summary>
    void BuildMarks(int line)
    {
        builtLine = line;
        foreach (Image image in markImages)
            if (image != null) Destroy(image.gameObject);
        markImages.Clear();
        markFlash.Clear();
        litBefore = 0;
        if (markTemplate == null || marks == null || line <= 0)
            return;

        float gap = line == 1 ? 0f : Mathf.Min(segmentGap, 360f / line * 0.3f);
        int groups = line >= groupFrom ? Mathf.CeilToInt(line / 5f) : 0;
        float extra = groups > 1 ? Mathf.Max(0f, groupGap - gap) : 0f;
        float span = (360f - gap * line - extra * groups) / line;
        float angle = (gap + extra) * 0.5f;
        for (int i = 0; i < line; i++)
        {
            Image mark = Instantiate(markTemplate, marks);
            mark.gameObject.SetActive(true);
            mark.name = "Mark " + (i + 1);
            mark.fillAmount = span / 360f;
            mark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -angle);
            markImages.Add(mark);
            markFlash.Add(0f);
            angle += span + gap + (groups > 1 && i % 5 == 4 ? extra : 0f);
        }
    }
}
