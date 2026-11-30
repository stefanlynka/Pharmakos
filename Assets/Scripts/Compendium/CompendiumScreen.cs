using System.Collections.Generic;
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
        if (!Book.TryFind(string.IsNullOrEmpty(pageId) ? lastPageId : pageId, out int c, out int p))
        {
            if (!string.IsNullOrEmpty(pageId)) Debug.LogWarning("Compendium: no page with id \"" + pageId + "\".");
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
        if (Book != null && Book.TryFind(pageId, out int c, out int p))
            ShowPage(c, p, playSound: true);
        else
            Debug.LogWarning("Compendium: no page with id \"" + pageId + "\".");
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
        int c = chapterIndex;
        int p = pageIndex + direction;
        while (c >= 0 && c < Book.Chapters.Count)
        {
            CompendiumChapter chapter = Book.Chapters[c];
            int count = chapter != null ? chapter.Pages.Count : 0;
            if (p >= 0 && p < count)
            {
                ShowPage(c, p, playSound: true);
                return;
            }
            c += direction;
            if (c < 0 || c >= Book.Chapters.Count) return;
            CompendiumChapter next = Book.Chapters[c];
            p = direction > 0 ? 0 : (next != null ? next.Pages.Count - 1 : -1);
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
        if (PageNumber != null) PageNumber.text = string.Format(PageNumberFormat, p + 1, chapter.Pages.Count);
        if (PreviousButton != null) PreviousButton.interactable = !IsFirstPage();
        if (NextButton != null) NextButton.interactable = !IsLastPage();

        RebuildContents();
        RebuildBlocks(page);

        if (playSound && changed && PageTurnSound != null && View.Instance != null && View.Instance.AudioHandler != null)
            View.Instance.AudioHandler.PlayOneShot(PageTurnSound, PageTurnVolume);
    }

    bool IsFirstPage()
    {
        if (pageIndex > 0) return false;
        for (int c = chapterIndex - 1; c >= 0; c--)
            if (Book.Chapters[c] != null && Book.Chapters[c].Pages.Count > 0) return false;
        return true;
    }

    bool IsLastPage()
    {
        CompendiumChapter chapter = Book.Chapters[chapterIndex];
        if (pageIndex < chapter.Pages.Count - 1) return false;
        for (int c = chapterIndex + 1; c < Book.Chapters.Count; c++)
            if (Book.Chapters[c] != null && Book.Chapters[c].Pages.Count > 0) return false;
        return true;
    }

    void RebuildContents()
    {
        foreach (GameObject entry in contentsEntries) Destroy(entry);
        contentsEntries.Clear();
        if (ContentsRoot == null || ChapterEntryTemplate == null) return;

        for (int c = 0; c < Book.Chapters.Count; c++)
        {
            CompendiumChapter chapter = Book.Chapters[c];
            if (chapter == null || chapter.Pages.Count == 0) continue;

            int chapterCopy = c;
            bool currentChapter = c == chapterIndex;
            CompendiumContentsEntry chapterEntry = Instantiate(ChapterEntryTemplate, ContentsRoot);
            chapterEntry.gameObject.SetActive(true);
            chapterEntry.Set(chapter.Title, currentChapter, () => ShowPage(chapterCopy, 0, playSound: true));
            contentsEntries.Add(chapterEntry.gameObject);

            // Only the open chapter lists its pages (a chapter with one page needs no sub-list).
            if (!currentChapter || PageEntryTemplate == null || chapter.Pages.Count < 2) continue;
            for (int p = 0; p < chapter.Pages.Count; p++)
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
}
