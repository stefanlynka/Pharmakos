using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The run that just ended, on the Success and Game Over screens: the painting of whoever was beaten (or won), and the
/// deck, rituals, trinkets and best numbers of the run. The layout is the RunRecap prefab; this only fills it in when the
/// screen it sits on opens. Everything it shows is already kept for the run, so nothing extra is saved.
/// </summary>
public class RunRecap : MonoBehaviour
{
    [Tooltip("On the Success screen: the enemy shown is the one you beat, not the one who beat you.")]
    public bool Won;

    [Header("The painting")]
    public RawImage Painting;
    public TMP_Text EnemyPrefix;
    public TMP_Text EnemyName;
    public string WonOver = "You overcame";
    public string LostTo = "You fell to";
    [Tooltip("The painting comes up out of the dark, settling from this scale to its own size.")]
    public float PaintingStartScale = 1.07f;
    public float PaintingSeconds = 2.4f;

    [Header("The run")]
    public RectTransform Panel;
    public TMP_Text Where;
    [Tooltip("{0} = the floor")]
    public string FloorFormat = "Floor {0}";
    [Tooltip("In the order of the Descents (First, Second, Third). A run without a Descent shows only its floor.")]
    public string[] DescentNames = { "The First Descent", "The Second Descent", "The Third Descent" };

    [Header("Numbers (a row hides when there's nothing to say)")]
    public TMP_Text CardsValue;
    public GameObject HecatombsStat;
    public TMP_Text HecatombsValue;
    public GameObject BestTurnStat;
    public TMP_Text BestTurnValue;
    public GameObject TributeStat;
    public TMP_Text TributeValue;

    [Header("What you carried")]
    public GridLayoutGroup DeckGrid;
    public CompendiumCardTile DeckTile;
    public Color FollowerEdge = new Color(0.184f, 0.420f, 0.227f, 1f); // Crop
    public Color SpellEdge = new Color(0.180f, 0.361f, 0.541f, 1f);    // Scroll
    public GameObject RitualsSection;
    public TMP_Text Rituals;
    [Tooltip("{0} = the god, {1} = what the ritual does")]
    public string RitualFormat = "<color=#D9B45A>{0}</color>  {1}";
    public GameObject TrinketsSection;
    public GridLayoutGroup TrinketGrid;
    public Image TrinketIcon;

    [Header("Dealing the cards")]
    public float DealDelay = 0.7f;
    public float DealInterval = 0.04f;
    public float DealFade = 0.25f;

    Screen screen;
    bool wasActive;
    float shownFor;
    readonly List<CanvasGroup> dealt = new List<CanvasGroup>();
    readonly List<GameObject> made = new List<GameObject>();

    void Awake()
    {
        screen = GetComponentInParent<Screen>();
        DeckTile.gameObject.SetActive(false);
        TrinketIcon.gameObject.SetActive(false);
    }

    void Update()
    {
        if (screen == null) return;
        if (screen.IsActive && !wasActive)
        {
            Fill();
            shownFor = 0f;
        }
        wasActive = screen.IsActive;
        if (!wasActive) return;

        shownFor += Time.unscaledDeltaTime;
        Animate();
    }

    /// <summary>Fills everything in from the run as it stands. Safe with no run at all (every part just stays empty).</summary>
    public void Fill()
    {
        foreach (GameObject item in made)
            Destroy(item);
        made.Clear();
        dealt.Clear();

        Controller controller = Controller.Instance;
        ProgressionHandler progression = controller != null ? controller.ProgressionHandler : null;
        PlayerDetails details = controller != null ? controller.HumanPlayerDetails : null;

        FillEnemy(progression);
        FillWhere(progression);

        List<Card> deck = details != null && details.DeckBlueprint.TryGetValue(0, out List<Card> cards) ? cards : new List<Card>();
        List<Sprite> trinkets = TrinketIcons(details);
        TrinketsSection.SetActive(trinkets.Count > 0);
        FillRituals(details);
        CardsValue.text = deck.Count.ToString();
        SetStat(HecatombsStat, HecatombsValue, HubrisRules.Enabled ? HubrisRules.Crossings : 0);
        SetStat(BestTurnStat, BestTurnValue, HubrisRules.Enabled ? HubrisRules.BestTurnThisRun : 0);
        SetStat(TributeStat, TributeValue, controller != null ? controller.SacrificedFollowers.Count : 0);

        // The grids fit themselves to the room the rest of the plaque leaves them.
        LayoutRebuilder.ForceRebuildLayoutImmediate(Panel);
        FillDeck(deck);
        FillTrinkets(trinkets);
        Animate();
    }

    void FillEnemy(ProgressionHandler progression)
    {
        string name = "", portrait = "";
        ProgressionHandler.DeckName enemy = progression != null ? progression.CurrentEnemy : ProgressionHandler.DeckName.None;
        if (HubrisRules.GodFight && !string.IsNullOrEmpty(HubrisRules.CurrentGod))
        {
            // A god came down in the middle of the fight and took the enemy's place.
            name = HubrisRules.DisplayName(HubrisRules.CurrentGod);
            portrait = HubrisRules.CurrentGod;
        }
        else if (BossPhases.InSecondPhase)
        {
            name = "The Unseen";
            portrait = "Unseen";
        }
        else if (enemy != ProgressionHandler.DeckName.None)
        {
            name = progression.GetFightDisplayName(enemy);
            portrait = PortraitOf(progression, enemy);
        }

        Texture2D texture = portrait != "" ? Resources.Load<Texture2D>("Images/Portraits/" + portrait) : null;
        Painting.texture = texture;
        Painting.enabled = texture != null;
        EnemyName.text = name;
        EnemyPrefix.text = name == "" ? "" : Won ? WonOver : LostTo;
    }

    static string PortraitOf(ProgressionHandler progression, ProgressionHandler.DeckName enemy)
    {
        if (progression.DetailsByDeckName.TryGetValue(enemy, out PlayerDetails own) && !string.IsNullOrEmpty(own.PortraitName))
            return own.PortraitName;
        return progression.DetailsByDeckName.TryGetValue(progression.GetPresentedDeck(enemy), out PlayerDetails presented)
            ? presented.PortraitName : "";
    }

    void FillWhere(ProgressionHandler progression)
    {
        int floor = progression != null ? Mathf.Max(1, progression.CurrentLevel) : 1;
        string text = string.Format(FloorFormat, floor);
        int descent = (int)Descents.ThisRun - 1;
        if (descent >= 0 && descent < DescentNames.Length)
            text = DescentNames[descent] + "  ·  " + text;
        Where.text = text;
    }

    static void SetStat(GameObject stat, TMP_Text value, int number)
    {
        stat.SetActive(number > 0);
        value.text = number.ToString();
    }

    // ---------------------------------------------------------------------------------------- the deck ---
    void FillDeck(List<Card> deck)
    {
        // One tile per different card, the dearest first; copies are counted on the tile.
        var kinds = new List<Card>();
        var copies = new Dictionary<System.Type, int>();
        foreach (Card card in deck)
        {
            if (card == null) continue;
            if (!copies.ContainsKey(card.GetType())) kinds.Add(card);
            copies.TryGetValue(card.GetType(), out int count);
            copies[card.GetType()] = count + 1;
        }
        kinds.Sort((a, b) =>
        {
            int byCost = LibraryCatalog.Cost(b).CompareTo(LibraryCatalog.Cost(a));
            return byCost != 0 ? byCost : string.CompareOrdinal(a.GetName(), b.GetName());
        });

        FitCells(DeckGrid, kinds.Count);
        foreach (Card card in kinds)
        {
            CompendiumCardTile tile = Instantiate(DeckTile, DeckGrid.transform);
            tile.gameObject.SetActive(true);
            made.Add(tile.gameObject);
            dealt.Add(tile.GetComponent<CanvasGroup>());
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)DeckGrid.transform); // the art is cropped to the tile's size
        for (int i = 0; i < kinds.Count; i++)
        {
            int count = copies[kinds[i].GetType()];
            made[i].GetComponent<CompendiumCardTile>().Set(kinds[i], kinds[i] is Follower ? FollowerEdge : SpellEdge,
                count > 1 ? "×" + count : null);
        }
    }

    static readonly Dictionary<GridLayoutGroup, Vector2> authoredCells = new Dictionary<GridLayoutGroup, Vector2>();

    /// <summary>The largest cells (up to the authored size) that fit this many in the grid's own rect, in rows of the same length.</summary>
    static void FitCells(GridLayoutGroup grid, int count)
    {
        if (!authoredCells.TryGetValue(grid, out Vector2 full))
            authoredCells[grid] = full = grid.cellSize;
        Rect area = ((RectTransform)grid.transform).rect;
        float best = 0f;
        for (int rows = 1; rows <= Mathf.Max(1, count); rows++)
        {
            int columns = Mathf.Max(1, Mathf.CeilToInt(count / (float)rows));
            float wide = (area.width - (columns - 1) * grid.spacing.x) / (columns * full.x);
            float high = (area.height - (rows - 1) * grid.spacing.y) / (rows * full.y);
            float scale = Mathf.Min(1f, wide, high);
            if (scale <= best) continue;
            best = scale;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
        }
        grid.cellSize = full * Mathf.Max(0.2f, best);
    }

    void FillRituals(PlayerDetails details)
    {
        var names = new List<string>();
        AddRitual(names, details != null ? details.MajorRituals : null);
        AddRitual(names, details != null ? details.MinorRituals : null);
        RitualsSection.SetActive(names.Count > 0);
        Rituals.text = string.Join("\n", names);
    }

    void AddRitual(List<string> names, Dictionary<int, Ritual> rituals)
    {
        if (rituals != null && rituals.TryGetValue(0, out Ritual ritual) && ritual != null)
            names.Add(string.Format(RitualFormat, HubrisRules.DisplayName(ritual.God), ritual.Description.Replace("\n", ". ")));
    }

    static List<Sprite> TrinketIcons(PlayerDetails details)
    {
        List<Trinket> trinkets = details != null && details.Trinkets.TryGetValue(0, out List<Trinket> held) ? held : new List<Trinket>();
        var icons = new List<Sprite>();
        foreach (Trinket trinket in trinkets)
        {
            Sprite icon = trinket != null ? trinket.GetDescriptionData().Icon : null;
            if (icon != null) icons.Add(icon);
        }
        return icons;
    }

    void FillTrinkets(List<Sprite> icons)
    {
        FitCells(TrinketGrid, icons.Count);
        foreach (Sprite icon in icons)
        {
            Image image = Instantiate(TrinketIcon, TrinketGrid.transform);
            image.sprite = icon;
            image.gameObject.SetActive(true);
            made.Add(image.gameObject);
            dealt.Add(image.GetComponent<CanvasGroup>());
        }
    }

    // --------------------------------------------------------------------------------------- the reveal ---
    void Animate()
    {
        float p = Mathf.Clamp01(shownFor / Mathf.Max(0.01f, PaintingSeconds));
        p = 1f - (1f - p) * (1f - p);
        Painting.color = Color.Lerp(Color.black, Color.white, p);
        Painting.rectTransform.localScale = Vector3.one * Mathf.Lerp(PaintingStartScale, 1f, p);

        for (int i = 0; i < dealt.Count; i++)
            if (dealt[i] != null)
                dealt[i].alpha = Mathf.Clamp01((shownFor - DealDelay - i * DealInterval) / Mathf.Max(0.01f, DealFade));
    }
}
