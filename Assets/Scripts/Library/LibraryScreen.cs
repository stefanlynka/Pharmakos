using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Library: every card, ritual and trinket, face-up if the player has seen it (<see cref="LibraryRecord"/>) and
/// face-down / veiled if not, with filters. Laid out in <c>Prefabs/LibraryScreen.prefab</c> (instanced under the UI
/// canvas, after the pause screen so it covers it); ContentScrollView renders the grids into its RawImages.
///
/// Opened from the compendium (its Library button) and the pause menu, always through <see cref="Controller.OpenLibrary"/>.
/// It doesn't change the current screen: closing it hands back to whoever opened it. While it's open Controller
/// freezes combat, and Escape closes it.
/// </summary>
public class LibraryScreen : MonoBehaviour
{
    const string RenderTexturePath = "RenderTextures/DeckViewer";

    public static LibraryScreen Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.open;

    enum Tab { Cards, Rituals, Trinkets }

    [Header("References")]
    public Button CardsTab;
    public Button RitualsTab;
    public Button TrinketsTab;
    public Button BackButton;
    public TextMeshProUGUI TitleText;
    public TextMeshProUGUI SubtitleText;
    [Tooltip("Shown over the grid when the filters match nothing.")]
    public TextMeshProUGUI EmptyText;
    [Tooltip("The card grid (the deck viewer's render texture).")]
    public RawImage CardContent;
    [Tooltip("The ritual and trinket grids (a render texture made to fit).")]
    public RawImage SectionContent;
    [Tooltip("Scroll bar beside the card grid.")]
    public Scrollbar CardScrollbar;
    [Tooltip("Scroll bar beside the ritual and trinket grids.")]
    public Scrollbar SectionScrollbar;

    [Header("Card Close-up")]
    [Tooltip("The panel to the right of the card grid (shown on the Cards tab only).")]
    public GameObject DetailPanel;
    [Tooltip("The close-up of the hovered card (a render texture made to fit).")]
    public RawImage DetailContent;
    [Tooltip("Keyword reminders and notes under the close-up.")]
    public TextMeshProUGUI DetailText;
    public ContentScrollSectionLayout DetailLayout = new ContentScrollSectionLayout
    {
        ItemScale = 1f, Columns = 1, ItemMargin = 0f, ViewPaddingX = 0.4f, ViewPaddingY = 0.4f,
    };

    [Header("Filters")]
    public GameObject CardFilters;
    public OptionSelector TypeFilter;
    public OptionSelector CostFilter;
    public OptionSelector KeywordFilter;
    public OptionSelector CardSideFilter;
    public GameObject RitualFilters;
    public OptionSelector GodFilter;
    public OptionSelector AltarFilter;
    public GameObject TrinketFilters;
    public OptionSelector TrinketSideFilter;

    [Header("Look")]
    [Tooltip("The back an undiscovered card shows.")]
    public Material CardBack;
    public ContentScrollSectionLayout RitualLayout = new ContentScrollSectionLayout
    {
        ItemScale = 0.55f, Columns = 6, ItemMargin = 1.5f, ViewPaddingX = 1.5f, ViewPaddingY = 1.5f,
    };
    [Tooltip("UI pixels per world unit in the ritual grid. 0 zooms so the layout's columns fill the grid.")]
    public float RitualPixelsPerUnit = 0f;
    public ContentScrollSectionLayout TrinketLayout = new ContentScrollSectionLayout
    {
        ItemScale = 2.5f, Columns = 5, ItemMargin = 2f, ViewPaddingX = 2f, ViewPaddingY = 2f,
    };
    [Tooltip("UI pixels per world unit in the trinket grid. 0 zooms so the layout's columns fill the grid.")]
    public float TrinketPixelsPerUnit = 0f;

    [Header("Text")]
    [Tooltip("{0} = discovered, {1} = total.")]
    public string CardsSubtitle = "{0} of {1} cards discovered";
    public string RitualsSubtitle = "{0} of {1} rituals discovered";
    public string TrinketsSubtitle = "{0} of {1} trinkets discovered";
    public string NoMatches = "Nothing you've found matches these filters.";
    public string UndiscoveredText = "Undiscovered";
    [Tooltip("How strongly an undiscovered ritual's or trinket's text shows, so what you have found stands out.")]
    [Range(0f, 1f)] public float UndiscoveredTextAlpha = 0.4f;
    [Tooltip("Brightness of an undiscovered trinket's blank base.")]
    [Range(0f, 1f)] public float UndiscoveredTrinketBrightness = 0.3f;
    public string AllOption = "All";
    public string AnyOption = "Any";
    public List<string> TypeOptions = new List<string> { "Followers", "Spells" };
    public List<string> CostOptions = new List<string> { "0", "1", "2", "3", "4", "5+" };
    public List<string> SideOptions = new List<string> { "Yours", "Enemy" };
    [TextArea(2, 4)] public string DetailHint = "Hover over a card to look at it closely.";
    [TextArea(2, 4)] public string DetailUndiscovered = "You haven't come across this card yet.";
    public string DetailEnemyNote = "Only your enemies use this card.";
    [Tooltip("{0} = the names of cards this one creates or summons.")]
    public string DetailSeeAlso = "<b>Creates:</b> {0}";
    public List<string> AltarOptions = new List<string> { "Major", "Minor" };
    [Tooltip("Added to the Side and God filters where Hubris content is listed (editor and dev builds): shows it alone.")]
    public string HubrisOption = "Hubris";
    public string DetailDraftNote = "Draft: in the Library to look at; no effect yet.";

    [Header("Tab Colors")]
    public Color TabColor = new Color(0.64f, 0.64f, 0.64f, 1f);
    public Color TabSelectedColor = Color.white;
    [Tooltip("Label on a tab that isn't open: Bone, since Kiln Black can't be read on the darkened clay.")]
    public Color TabLabelColor = new Color(0.91f, 0.863f, 0.761f, 0.7f);
    public Color TabSelectedLabelColor = new Color(0.078f, 0.067f, 0.063f, 1f);

    bool open;
    Screen screen;
    Tab tab;
    Action onClosed;
    List<string> keywordNames;
    List<string> godNames;
    readonly Dictionary<Card, HashSet<string>> keywordsByCard = new Dictionary<Card, HashSet<string>>();
    Card detailCard;
    List<Card> shownCards = new List<Card>();

    static readonly Regex BoldTitle = new Regex(@"<b>(.*?)</b>");

    void Awake()
    {
        Instance = this;
        if (CardsTab != null) CardsTab.onClick.AddListener(() => ShowTab(Tab.Cards));
        if (RitualsTab != null) RitualsTab.onClick.AddListener(() => ShowTab(Tab.Rituals));
        if (TrinketsTab != null) TrinketsTab.onClick.AddListener(() => ShowTab(Tab.Trinkets));
        if (BackButton != null) BackButton.onClick.AddListener(Close);

        if (CardContent != null)
        {
            RenderTexture texture = Resources.Load<RenderTexture>(RenderTexturePath);
            if (texture != null) CardContent.texture = texture;
        }

        foreach (OptionSelector filter in AllFilters())
            if (filter != null) filter.Changed += _ => Rebuild();

        screen = GetComponent<Screen>();
        if (screen != null)
        {
            screen.InstantEnter = true;
            screen.InstantExit = true;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        // Something else closed the grid or hid this screen (a screen change). Close without handing back to whoever
        // opened us: the game has moved on, so reopening the compendium there would be wrong.
        if (open && (!ContentScrollView.IsActive || (screen != null && !screen.IsActive)))
        {
            onClosed = null;
            Close();
            return;
        }

        // The close-up follows the mouse and stays on the last card hovered.
        if (open && tab == Tab.Cards && !CompendiumScreen.IsOpen)
        {
            Card hovered = ContentScrollView.GetLibraryCardUnderMouse();
            if (hovered != null && hovered != detailCard)
                ShowDetail(hovered);
        }
    }

    void ShowDetail(Card card)
    {
        detailCard = card;
        bool hidden = card != null && !Seen(card);
        using (LibraryRecord.Suppress())
            ContentScrollView.ShowLibraryDetail(card, hidden, CardBack, DetailContent, DetailLayout);
        if (DetailText != null)
            DetailText.text = card == null ? DetailHint : hidden ? DetailUndiscovered : DescribeCard(card);
    }

    // Keyword reminders (as the hover popups show them), cards it creates, and whether it's an enemy's.
    string DescribeCard(Card card)
    {
        var lines = new List<string>();
        var reminders = new List<string>();
        var seenNames = new HashSet<string>();
        try
        {
            StaticEffectReminders.CollectFromText(card.Text, reminders);
            var all = new List<string>(reminders);
            if (card is Follower follower)
            {
                StaticEffectReminders.Collect(follower, reminders);
                all.AddRange(reminders);
            }
            foreach (string reminder in all)
            {
                Match match = Reminder.Match(reminder ?? "");
                if (!match.Success || !seenNames.Add(match.Groups[1].Value)) continue;
                lines.Add("<b>" + match.Groups[1].Value + ":</b> " + match.Groups[2].Value.Trim());
            }

            var referenced = new List<Card>();
            if (card is Follower f) f.CollectReferencedCards(referenced);
            else if (card is IReferencesCards references) references.AddReferencedCards(referenced);
            var names = referenced.Where(c => c != null).Select(c => c.GetName()).Distinct().ToList();
            if (names.Count > 0) lines.Add(string.Format(DetailSeeAlso, string.Join(", ", names)));
        }
        catch (Exception e)
        {
            Debug.LogWarning("Library: describing " + card.GetType().Name + ": " + e.Message);
        }

        if (LibrarySettings.Instance.IsEnemy(LibraryRecord.Kind.Card, card.GetType().Name))
            lines.Add("<i>" + DetailEnemyNote + "</i>");
        if (card is IDraftContent)
            lines.Add("<i>" + DetailDraftNote + "</i>");
        return string.Join("\n", lines);
    }

    static readonly Regex Reminder = new Regex(@"^\s*<b>(.*?)</b>\s*(.*)$", RegexOptions.Singleline);

    /// <summary>Opens the Library; <paramref name="closed"/> runs once when it closes. Use <see cref="Controller.OpenLibrary"/>.</summary>
    public void Open(Action closed = null)
    {
        onClosed = closed;
        SetupFilterOptions();
        open = true;
        // ShowScreen makes it the current screen; the Library sits over whatever was current, so put that back.
        Screen current = ScreenHandler.Instance.CurrentScreen;
        ScreenHandler.Instance.ShowScreen(ScreenName.Library, true, false);
        ScreenHandler.Instance.CurrentScreen = current;
        transform.SetAsLastSibling();
        ShowTab(tab);
    }

    public void Close()
    {
        if (!open) return;
        open = false;
        ScreenHandler.Instance.HideScreen(ScreenName.Library, true);
        if (ContentScrollView.IsActive) ContentScrollView.Hide();

        Action closed = onClosed;
        onClosed = null;
        closed?.Invoke();
    }

    /// <summary>Redraws the open tab (after discoveries change).</summary>
    public void Refresh() => Rebuild();

    void ShowTab(Tab value)
    {
        tab = value;
        Rebuild();
    }

    void SetupFilterOptions()
    {
        if (keywordNames == null)
        {
            keywordNames = CompendiumKeywords.Entries().Select(e => e.Name).ToList();
            godNames = LibraryCatalog.Rituals.Select(r => r.God).Distinct().OrderBy(g => g, StringComparer.Ordinal).ToList();

            SetOptions(TypeFilter, AllOption, TypeOptions);
            SetOptions(CostFilter, AllOption, CostOptions);
            SetOptions(KeywordFilter, AnyOption, keywordNames);
            // Hubris content (listed only where Hubris can be on) gets its own option, after the authored ones.
            IEnumerable<string> hubris = HubrisContent.ShownInThisBuild ? new[] { HubrisOption } : new string[0];
            SetOptions(CardSideFilter, AllOption, SideOptions.Concat(hubris));
            SetOptions(GodFilter, AllOption, godNames.Select(SplitWords).Concat(hubris));
            SetOptions(AltarFilter, AllOption, AltarOptions);
            SetOptions(TrinketSideFilter, AllOption, SideOptions.Concat(hubris));
        }
    }

    static void SetOptions(OptionSelector selector, string first, IEnumerable<string> rest)
    {
        if (selector == null) return;
        var options = new List<string> { first };
        options.AddRange(rest);
        selector.SetOptions(options, Mathf.Clamp(selector.Index, 0, options.Count - 1));
    }

    static string SplitWords(string name) => Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", " ");

    IEnumerable<OptionSelector> AllFilters()
    {
        yield return TypeFilter;
        yield return CostFilter;
        yield return KeywordFilter;
        yield return CardSideFilter;
        yield return GodFilter;
        yield return AltarFilter;
        yield return TrinketSideFilter;
    }

    void Rebuild()
    {
        if (!open) return;

        SetTabColor(CardsTab, tab == Tab.Cards);
        SetTabColor(RitualsTab, tab == Tab.Rituals);
        SetTabColor(TrinketsTab, tab == Tab.Trinkets);
        if (CardFilters != null) CardFilters.SetActive(tab == Tab.Cards);
        if (RitualFilters != null) RitualFilters.SetActive(tab == Tab.Rituals);
        if (TrinketFilters != null) TrinketFilters.SetActive(tab == Tab.Trinkets);
        if (CardContent != null) CardContent.gameObject.SetActive(tab == Tab.Cards);
        if (SectionContent != null) SectionContent.gameObject.SetActive(tab != Tab.Cards);
        if (DetailPanel != null) DetailPanel.SetActive(tab == Tab.Cards);
        if (CardScrollbar != null && tab != Tab.Cards) CardScrollbar.gameObject.SetActive(false);
        if (SectionScrollbar != null && tab == Tab.Cards) SectionScrollbar.gameObject.SetActive(false);

        LibraryRecord.Kind kind = tab == Tab.Cards ? LibraryRecord.Kind.Card
            : tab == Tab.Rituals ? LibraryRecord.Kind.Ritual : LibraryRecord.Kind.Trinket;
        if (SubtitleText != null)
        {
            string format = tab == Tab.Cards ? CardsSubtitle : tab == Tab.Rituals ? RitualsSubtitle : TrinketsSubtitle;
            SubtitleText.text = string.Format(format, LibraryCatalog.SeenCount(kind), LibraryCatalog.Count(kind));
        }

        int shown;
        // Drawing the Library mustn't count as seeing what it shows.
        using (LibraryRecord.Suppress())
        {
            RectTransform cardRegion = CardContent != null ? CardContent.rectTransform : null;
            switch (tab)
            {
                case Tab.Cards:
                {
                    List<Card> cards = LibraryCatalog.Cards.Where(CardMatches).ToList();
                    ContentScrollView.ShowLibraryCards(cards, c => !Seen(c), CardBack, cardRegion);
                    ContentScrollView.BindScrollbar(CardScrollbar, false);
                    shownCards = cards;
                    shown = cards.Count;
                    break;
                }
                case Tab.Rituals:
                {
                    List<Ritual> rituals = LibraryCatalog.Rituals.Where(RitualMatches).ToList();
                    ContentScrollView.ShowCards(new List<Card>(), cardRegion);
                    ContentScrollView.ShowLibraryRituals(rituals, SectionContent, RitualLayout, RitualPixelsPerUnit,
                        r => !LibraryRecord.IsSeen(LibraryRecord.Kind.Ritual, r.GetType().Name), UndiscoveredText, UndiscoveredTextAlpha);
                    ContentScrollView.BindScrollbar(SectionScrollbar, true);
                    shown = rituals.Count;
                    break;
                }
                default:
                {
                    List<Trinket> trinkets = LibraryCatalog.Trinkets.Where(TrinketMatches).ToList();
                    ContentScrollView.ShowCards(new List<Card>(), cardRegion);
                    ContentScrollView.ShowLibraryTrinkets(trinkets, SectionContent, TrinketLayout, TrinketPixelsPerUnit,
                        t => !LibraryRecord.IsSeen(LibraryRecord.Kind.Trinket, t.GetType().Name), UndiscoveredText,
                        UndiscoveredTextAlpha, UndiscoveredTrinketBrightness);
                    ContentScrollView.BindScrollbar(SectionScrollbar, true);
                    shown = trinkets.Count;
                    break;
                }
            }
        }

        if (EmptyText != null)
        {
            EmptyText.text = NoMatches;
            EmptyText.gameObject.SetActive(shown == 0);
        }

        // Keep the close-up if its card is still listed; otherwise show the first card found.
        if (tab == Tab.Cards)
        {
            Card keep = detailCard != null && shownCards.Contains(detailCard) ? detailCard
                : shownCards.FirstOrDefault(Seen) ?? shownCards.FirstOrDefault();
            ShowDetail(keep);
        }
    }

    void SetTabColor(Button button, bool selected)
    {
        ButtonFeedback.PaintTab(button, selected ? TabSelectedColor : TabColor, selected ? TabSelectedLabelColor : TabLabelColor);
    }

    static bool Seen(Card card) => LibraryRecord.IsSeen(LibraryRecord.Kind.Card, card.GetType().Name);

    static int FilterIndex(OptionSelector selector) => selector != null ? selector.Index : 0;

    bool CardMatches(Card card)
    {
        LibrarySettings settings = LibrarySettings.Instance;
        int type = FilterIndex(TypeFilter);
        if (type == 1 && !(card is Follower)) return false;
        if (type == 2 && !(card is Spell)) return false;

        int cost = FilterIndex(CostFilter);
        if (cost > 0)
        {
            int gold = LibraryCatalog.Cost(card);
            int wanted = cost - 1;
            bool last = cost == CostOptions.Count;
            if (last ? gold < wanted : gold != wanted) return false;
        }

        // Yours: cards a run can give you (starting deck and bundles, fight rewards, shop) and Hubris drafts, not tokens.
        int side = FilterIndex(CardSideFilter);
        if (side == 1 && !LibraryCatalog.IsCollectible(card)) return false;
        if (side == 2 && !settings.IsEnemy(LibraryRecord.Kind.Card, card.GetType().Name)) return false;
        if (side == SideOptions.Count + 1 && !(card is IHubrisContent)) return false;

        // A keyword filter lists only cards the player has found: an undiscovered card's keywords stay secret.
        int keyword = FilterIndex(KeywordFilter);
        if (keyword > 0)
        {
            if (!Seen(card)) return false;
            if (!KeywordsOf(card).Contains(keywordNames[keyword - 1])) return false;
        }
        return true;
    }

    HashSet<string> KeywordsOf(Card card)
    {
        if (keywordsByCard.TryGetValue(card, out HashSet<string> keywords)) return keywords;
        keywords = new HashSet<string>();
        var reminders = new List<string>();
        try
        {
            StaticEffectReminders.CollectFromText(card.Text, reminders);
            foreach (string reminder in reminders) AddKeyword(keywords, reminder);
            if (card is Follower follower)
            {
                StaticEffectReminders.Collect(follower, reminders);
                foreach (string reminder in reminders) AddKeyword(keywords, reminder);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Library: keywords of " + card.GetType().Name + ": " + e.Message);
        }
        keywordsByCard[card] = keywords;
        return keywords;
    }

    static void AddKeyword(HashSet<string> keywords, string reminder)
    {
        Match match = BoldTitle.Match(reminder ?? "");
        if (match.Success) keywords.Add(match.Groups[1].Value);
    }

    bool RitualMatches(Ritual ritual)
    {
        int god = FilterIndex(GodFilter);
        if (god == godNames.Count + 1) { if (!(ritual is IHubrisContent)) return false; }
        else if (god > 0 && ritual.God != godNames[god - 1]) return false;
        int altar = FilterIndex(AltarFilter);
        if (altar == 1 && !LibraryCatalog.IsMajor(ritual)) return false;
        if (altar == 2 && LibraryCatalog.IsMajor(ritual)) return false;
        return true;
    }

    bool TrinketMatches(Trinket trinket)
    {
        // Yours: trinkets a run can give you (rewards, shop, starting bundles, Styx unlocks), never Hubris's.
        int side = FilterIndex(TrinketSideFilter);
        if (side == 1 && !LibraryCatalog.IsCollectible(trinket)) return false;
        if (side == 2 && !LibrarySettings.Instance.IsEnemy(LibraryRecord.Kind.Trinket, trinket.GetType().Name)) return false;
        if (side == SideOptions.Count + 1 && !(trinket is IHubrisContent)) return false;
        return true;
    }
}
