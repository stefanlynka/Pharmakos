using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The compendium: a full-screen overlay (its own top canvas, above every screen) with the chapters and their pages
/// listed on the left and the open page on the right. It never changes the current screen, so whatever was under it
/// is exactly as it was when it closes; while it's open, <see cref="Controller"/> freezes combat and queued
/// animations (like the map view) and direct-mouse code ignores the pointer (<see cref="BlocksGameInput"/>).
///
/// Opened by the pause menu, the main menu's Compendium card and the ? buttons (<see cref="CompendiumLink"/>),
/// always through <see cref="Controller.OpenCompendium"/>. The layout and every template are in the prefab
/// (Assets/Prefabs/CompendiumScreen.prefab); the text is in the chapter assets under Resources/Content/Compendium.
/// Code only clones the templates for the open page's blocks and the contents list.
/// </summary>
public class CompendiumScreen : MonoBehaviour
{
    public static CompendiumScreen Instance { get; private set; }

    /// <summary>True from Open until Close (including the fade out's first frame).</summary>
    public static bool IsOpen => Instance != null && Instance.open;

    /// <summary>Direct-mouse game code (board, map, menus) must ignore the pointer while this is true.</summary>
    public static bool BlocksGameInput => IsOpen;

    public CompendiumBook Book;

    [Header("Frame")]
    public Canvas Canvas;
    public CanvasGroup Group;
    public float FadeDuration = 0.15f;
    public Button BackButton;
    [Tooltip("Opens the Library; closing the Library comes back to the book.")]
    public Button LibraryButton;

    [Header("Contents")]
    public RectTransform ContentsRoot;
    public CompendiumContentsEntry ChapterEntryTemplate;
    public CompendiumContentsEntry PageEntryTemplate;

    [Header("Page")]
    public TMP_Text ChapterLabel;
    public TMP_Text PageTitle;
    public ScrollRect PageScroll;
    public RectTransform PageContent;
    public Button PreviousButton;
    public Button NextButton;
    public TMP_Text PageNumber;
    [Tooltip("{0} = page number in its chapter, {1} = pages in the chapter.")]
    public string PageNumberFormat = "{0} / {1}";

    [Header("Block Templates")]
    public CompendiumBlockView TextTemplate;
    public CompendiumBlockView HeadingTemplate;
    public CompendiumBlockView ImageTemplate;
    public CompendiumBlockView ImageLeftTemplate;
    public CompendiumBlockView ImageRightTemplate;
    public CompendiumBlockView IconTextTemplate;
    public CompendiumBlockView KeywordTemplate;
    [Tooltip("Enemy pages: the deck as a grid of card tiles.")]
    public CompendiumCardGridView CardGridTemplate;

    [Header("Enemy Pages")]
    public string RitualsHeading = "Rituals";
    public string StartingTrinketsHeading = "Starts With";
    public string TwistHeading = "Twist of Fate";
    public string DeckHeading = "Deck";
    [Tooltip("Shown after anything the enemy only has deeper in the descent.")]
    public string LaterNote = "(deeper in the descent)";
    public string LaterTileNote = "deeper";
    [Tooltip("{0} = how often. Followed by the gifts.")]
    public string TwistIntro = "{0}, the gods favour this foe with a free <b>Twist of Fate</b>, a spell that grants:";
    public string TwistIntroChoice = "{0}, the gods favour this foe with a free <b>Twist of Fate</b>, a spell that grants one of:";
    public string EveryTurn = "Every turn";
    [Tooltip("{0} = turns.")]
    public string EveryTurns = "Every {0} turns";
    [Tooltip("Names for pools 1, 2 and 3 when the interval changes with depth.")]
    public string[] PoolNames = { "early in the descent", "midway", "near the end" };

    [Header("Sound")]
    public AudioClip PageTurnSound;
    [Range(0f, 1f)] public float PageTurnVolume = 0.35f;

    bool open;
    int chapterIndex;
    int pageIndex;
    float targetAlpha;
    System.Action onClosed;

    readonly List<GameObject> contentsEntries = new List<GameObject>();
    readonly List<GameObject> blocks = new List<GameObject>();

    // The page last read this session, so the pause menu reopens where the player left off.
    static string lastPageId;

    void Awake()
    {
        Instance = this;
        if (Book == null) Book = CompendiumBook.Instance;

        foreach (CompendiumBlockView template in AllTemplates())
            if (template != null) template.gameObject.SetActive(false);
        if (ChapterEntryTemplate != null) ChapterEntryTemplate.gameObject.SetActive(false);
        if (PageEntryTemplate != null) PageEntryTemplate.gameObject.SetActive(false);
        HideCardGridTemplate();

        if (BackButton != null) BackButton.onClick.AddListener(Close);
        if (LibraryButton != null) LibraryButton.onClick.AddListener(OpenLibrary);
        if (PreviousButton != null) PreviousButton.onClick.AddListener(() => Step(-1));
        if (NextButton != null) NextButton.onClick.AddListener(() => Step(1));

        targetAlpha = 0f;
        SetShown(false, instant: true);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        lastPageId = null;
    }

    /// <summary>
    /// Opens the compendium at <paramref name="pageId"/> (or, with none, at the page last read, else the first page).
    /// <paramref name="closed"/> runs once when it closes. Use <see cref="Controller.OpenCompendium"/> from gameplay
    /// code, which also handles the main menu.
    /// </summary>
    public void Open(string pageId = null, System.Action closed = null)
    {
        if (Book == null || Book.Chapters.Count == 0)
        {
            Debug.LogWarning("Compendium: no book assigned.");
            closed?.Invoke();
            return;
        }

        onClosed = closed;
        if (!TryFindVisible(string.IsNullOrEmpty(pageId) ? lastPageId : pageId, out int c, out int p))
        {
            if (!string.IsNullOrEmpty(pageId) && !Book.TryFind(pageId, out _, out _))
                Debug.LogWarning("Compendium: no page with id \"" + pageId + "\".");
            c = 0;
            p = 0;
        }

        open = true;
        SetShown(true, instant: false);
        ShowPage(c, p, playSound: false);
    }

    public void Close()
    {
        if (!open) return;
        open = false;
        SetShown(false, instant: false);

        System.Action closed = onClosed;
        onClosed = null;
        closed?.Invoke();
    }

    /// <summary>
    /// Swaps the book for the Library. The book's close callback is held back (so, over the main menu, the menu
    /// doesn't come back underneath), and the book reopens at the same page when the Library closes.
    /// </summary>
    public void OpenLibrary()
    {
        if (!open || Controller.Instance == null) return;
        if (LibraryScreen.IsOpen)
        {
            // Opened from the Library's ?: the Library is already underneath.
            Close();
            return;
        }
        System.Action closed = onClosed;
        string page = lastPageId;
        onClosed = null;
        open = false;
        SetShown(false, instant: true);
        Controller.Instance.OpenLibrary(() => Open(page, closed));
    }

    public void ShowPage(string pageId)
    {
        if (Book != null && TryFindVisible(pageId, out int c, out int p))
            ShowPage(c, p, playSound: true);
        else
            Debug.LogWarning("Compendium: no page with id \"" + pageId + "\".");
    }

    // ---- hidden pages (enemies not met yet) ----

    static bool IsVisible(CompendiumPage page) =>
        page != null && (string.IsNullOrEmpty(page.RequiresEncounter) || EncounterRecord.IsSeen(page.RequiresEncounter));

    List<int> VisiblePages(int chapter)
    {
        var result = new List<int>();
        CompendiumChapter ch = chapter >= 0 && chapter < Book.Chapters.Count ? Book.Chapters[chapter] : null;
        if (ch == null) return result;
        for (int i = 0; i < ch.Pages.Count; i++)
            if (IsVisible(ch.Pages[i])) result.Add(i);
        return result;
    }

    // A hidden page resolves to the first visible page of its chapter.
    bool TryFindVisible(string pageId, out int c, out int p)
    {
        if (!Book.TryFind(pageId, out c, out p)) return false;
        if (IsVisible(Book.Chapters[c].Pages[p])) return true;
        List<int> visible = VisiblePages(c);
        if (visible.Count == 0) return false;
        p = visible[0];
        return true;
    }

    void Update()
    {
        if (Group != null)
        {
            Group.alpha = Mathf.MoveTowards(Group.alpha, targetAlpha, Time.unscaledDeltaTime / Mathf.Max(0.01f, FadeDuration));
            if (Canvas != null) Canvas.enabled = Group.alpha > 0f || open;
        }

        if (!open) return;
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Step(-1);
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Step(1);
    }

    void SetShown(bool shown, bool instant)
    {
        targetAlpha = shown ? 1f : 0f;
        if (Group != null)
        {
            Group.interactable = shown;
            Group.blocksRaycasts = shown;
            if (instant) Group.alpha = targetAlpha;
        }
        if (Canvas != null && (shown || instant)) Canvas.enabled = shown;
    }

    /// <summary>Moves through the book by <paramref name="direction"/> pages, crossing into the next or previous chapter.</summary>
    void Step(int direction)
    {
        if (TryStep(direction, out int c, out int p))
            ShowPage(c, p, playSound: true);
    }

    bool TryStep(int direction, out int c, out int p)
    {
        List<int> visible = VisiblePages(chapterIndex);
        int at = visible.IndexOf(pageIndex) + direction;
        c = chapterIndex;
        while (true)
        {
            if (at >= 0 && at < visible.Count)
            {
                p = visible[at];
                return true;
            }
            c += direction;
            if (c < 0 || c >= Book.Chapters.Count)
            {
                p = -1;
                return false;
            }
            visible = VisiblePages(c);
            at = direction > 0 ? 0 : visible.Count - 1;
        }
    }

    void ShowPage(int c, int p, bool playSound)
    {
        CompendiumChapter chapter = Book.Chapters[c];
        if (chapter == null || p < 0 || p >= chapter.Pages.Count) return;

        bool changed = c != chapterIndex || p != pageIndex;
        chapterIndex = c;
        pageIndex = p;
        CompendiumPage page = chapter.Pages[p];
        lastPageId = page.Id;

        if (ChapterLabel != null) ChapterLabel.text = chapter.Title;
        if (PageTitle != null) PageTitle.text = page.Title;
        List<int> visiblePages = VisiblePages(c);
        if (PageNumber != null) PageNumber.text = string.Format(PageNumberFormat, visiblePages.IndexOf(p) + 1, visiblePages.Count);
        if (PreviousButton != null) PreviousButton.interactable = !IsFirstPage();
        if (NextButton != null) NextButton.interactable = !IsLastPage();

        RebuildContents();
        RebuildBlocks(page);

        if (playSound && changed && PageTurnSound != null && View.Instance != null && View.Instance.AudioHandler != null)
            View.Instance.AudioHandler.PlayOneShot(PageTurnSound, PageTurnVolume);
    }

    bool IsFirstPage() => !TryStep(-1, out _, out _);

    bool IsLastPage() => !TryStep(1, out _, out _);

    void RebuildContents()
    {
        foreach (GameObject entry in contentsEntries) Destroy(entry);
        contentsEntries.Clear();
        if (ContentsRoot == null || ChapterEntryTemplate == null) return;

        for (int c = 0; c < Book.Chapters.Count; c++)
        {
            CompendiumChapter chapter = Book.Chapters[c];
            List<int> visible = VisiblePages(c);
            if (chapter == null || visible.Count == 0) continue;

            int chapterCopy = c;
            int firstPage = visible[0];
            bool currentChapter = c == chapterIndex;
            CompendiumContentsEntry chapterEntry = Instantiate(ChapterEntryTemplate, ContentsRoot);
            chapterEntry.gameObject.SetActive(true);
            chapterEntry.Set(chapter.Title, currentChapter, () => ShowPage(chapterCopy, firstPage, playSound: true));
            contentsEntries.Add(chapterEntry.gameObject);

            // Only the open chapter lists its pages (a chapter with one page needs no sub-list).
            if (!currentChapter || PageEntryTemplate == null || visible.Count < 2) continue;
            foreach (int p in visible)
            {
                int pageCopy = p;
                CompendiumContentsEntry pageEntry = Instantiate(PageEntryTemplate, ContentsRoot);
                pageEntry.gameObject.SetActive(true);
                pageEntry.Set(chapter.Pages[p].Title, p == pageIndex, () => ShowPage(chapterCopy, pageCopy, playSound: true));
                contentsEntries.Add(pageEntry.gameObject);
            }
        }
    }

    void RebuildBlocks(CompendiumPage page)
    {
        foreach (GameObject block in blocks) Destroy(block);
        blocks.Clear();

        foreach (CompendiumBlock block in page.Blocks)
        {
            if (block.Type == CompendiumBlockType.Keywords)
            {
                foreach (CompendiumKeywords.Entry keyword in CompendiumKeywords.Entries())
                    AddBlock(KeywordTemplate, view => view.SetKeyword(keyword.Name, keyword.Description));
                continue;
            }
            if (block.Type == CompendiumBlockType.Encounter)
            {
                AddEncounter(block);
                continue;
            }

            CompendiumBlockView template = TemplateFor(block.Type);
            AddBlock(template, view => view.Set(block));
        }

        if (PageScroll != null)
        {
            Canvas.ForceUpdateCanvases();
            PageScroll.verticalNormalizedPosition = 1f;
            PageScroll.velocity = Vector2.zero;
        }
    }

    // An enemy's generated lists, using the ordinary block templates (and the card grid for its deck).
    // Text is "Name" (portrait, then Caption as a paragraph, then the lists), "Name:portrait" or "Name:lists", so
    // authored blocks (a boss's mechanics) can sit between the two halves.
    void AddEncounter(CompendiumBlock block)
    {
        string[] parts = (block.Text ?? "").Trim().Split(':');
        string part = parts.Length > 1 ? parts[1].Trim().ToLowerInvariant() : "";
        if (!CompendiumEncounter.TryGet(parts[0].Trim(), out CompendiumEncounter.Info info)) return;

        if (part != "lists")
        {
            if (info.Portrait != null)
                AddBlock(ImageTemplate, view => view.Set(new CompendiumBlock
                {
                    Type = CompendiumBlockType.Image, Image = info.Portrait, ImageHeight = block.ImageHeight > 0f ? block.ImageHeight : 300f,
                }));
            if (!string.IsNullOrEmpty(block.Caption))
                AddText(TextTemplate, block.Caption);
        }
        if (part == "portrait") return;

        if (info.Rituals.Count > 0)
        {
            AddText(HeadingTemplate, RitualsHeading);
            foreach (var entry in info.Rituals)
                AddText(TextTemplate, "<b>" + entry.Item.Name.Replace("\n", " ") + ":</b> " + entry.Item.Description + Later(entry.LaterOnly));
        }

        if (info.StartingTrinkets.Count > 0)
        {
            AddText(HeadingTemplate, StartingTrinketsHeading);
            foreach (var entry in info.StartingTrinkets) AddTrinket(entry.Item, entry.LaterOnly);
        }

        if (info.TwistGifts.Count > 0)
        {
            AddText(HeadingTemplate, TwistHeading);
            AddText(TextTemplate, string.Format(info.TwistGifts.Count > 1 ? TwistIntroChoice : TwistIntro, DescribeIntervals(info.TwistIntervals)));
            foreach (var entry in info.TwistGifts) AddTrinket(entry.Item, entry.LaterOnly);
        }

        if (info.Deck.Count > 0 && CardGridTemplate != null && PageContent != null)
        {
            AddText(HeadingTemplate, DeckHeading);
            CompendiumCardGridView grid = Instantiate(CardGridTemplate, PageContent);
            grid.gameObject.SetActive(true);
            var later = new HashSet<Card>(info.Deck.Where(e => e.LaterOnly).Select(e => e.Item));
            grid.Set(info.Deck.Select(e => e.Item), c => later.Contains(c) ? LaterTileNote : null);
            blocks.Add(grid.gameObject);
        }
    }

    string Later(bool laterOnly) => laterOnly ? " <i>" + LaterNote + "</i>" : "";

    void AddText(CompendiumBlockView template, string text) =>
        AddBlock(template, view => view.Set(new CompendiumBlock { Type = CompendiumBlockType.Text, Text = text }));

    void AddTrinket(Trinket trinket, bool laterOnly)
    {
        PlayerEffectDescriptionData data = trinket.GetDescriptionData();
        AddBlock(IconTextTemplate, view => view.Set(new CompendiumBlock
        {
            Type = CompendiumBlockType.IconText,
            Image = data != null ? data.Icon : null,
            Text = "<b>" + trinket.Name + ":</b> " + (data != null ? data.Description : "") + Later(laterOnly),
        }));
    }

    string DescribeIntervals(SortedDictionary<int, int> intervals)
    {
        if (intervals.Count == 0) return EveryTurn;
        if (intervals.Values.Distinct().Count() == 1) return Every(intervals.Values.First());
        var parts = new List<string>();
        foreach (var kv in intervals)
        {
            string when = kv.Key - 1 >= 0 && kv.Key - 1 < PoolNames.Length ? PoolNames[kv.Key - 1] : "";
            string every = Every(kv.Value);
            parts.Add(parts.Count == 0 ? every + " " + when : every.ToLowerInvariant() + " " + when);
        }
        return parts.Count == 1 ? parts[0]
            : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[parts.Count - 1];
    }

    string Every(int turns) => turns <= 1 ? EveryTurn : string.Format(EveryTurns, turns);

    void AddBlock(CompendiumBlockView template, System.Action<CompendiumBlockView> fill)
    {
        if (template == null || PageContent == null) return;
        CompendiumBlockView view = Instantiate(template, PageContent);
        view.gameObject.SetActive(true);
        fill(view);
        blocks.Add(view.gameObject);
    }

    CompendiumBlockView TemplateFor(CompendiumBlockType type)
    {
        switch (type)
        {
            case CompendiumBlockType.Heading: return HeadingTemplate;
            case CompendiumBlockType.Image: return ImageTemplate;
            case CompendiumBlockType.ImageLeft: return ImageLeftTemplate;
            case CompendiumBlockType.ImageRight: return ImageRightTemplate;
            case CompendiumBlockType.IconText: return IconTextTemplate;
            default: return TextTemplate;
        }
    }

    IEnumerable<CompendiumBlockView> AllTemplates()
    {
        yield return TextTemplate;
        yield return HeadingTemplate;
        yield return ImageTemplate;
        yield return ImageLeftTemplate;
        yield return ImageRightTemplate;
        yield return IconTextTemplate;
        yield return KeywordTemplate;
    }

    void HideCardGridTemplate()
    {
        if (CardGridTemplate != null) CardGridTemplate.gameObject.SetActive(false);
    }
}
