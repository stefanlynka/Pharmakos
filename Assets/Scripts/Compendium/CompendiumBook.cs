using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The compendium's table of contents: its chapters in order (Assets/Resources/Content/Compendium).
/// Pages are looked up by their <see cref="CompendiumPage.Id"/>.
/// </summary>
[CreateAssetMenu(menuName = "Hecatomb/Compendium Book", fileName = "CompendiumBook")]
public class CompendiumBook : ScriptableObject
{
    public List<CompendiumChapter> Chapters = new List<CompendiumChapter>();

    public bool TryFind(string pageId, out int chapterIndex, out int pageIndex)
    {
        chapterIndex = -1;
        pageIndex = -1;
        if (string.IsNullOrEmpty(pageId)) return false;

        for (int c = 0; c < Chapters.Count; c++)
        {
            CompendiumChapter chapter = Chapters[c];
            if (chapter == null) continue;
            for (int p = 0; p < chapter.Pages.Count; p++)
            {
                if (chapter.Pages[p].Id == pageId)
                {
                    chapterIndex = c;
                    pageIndex = p;
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>Every page id, in book order (for inspector pickers and validation).</summary>
    public IEnumerable<string> AllPageIds()
    {
        foreach (CompendiumChapter chapter in Chapters)
        {
            if (chapter == null) continue;
            foreach (CompendiumPage page in chapter.Pages)
                yield return page.Id;
        }
    }

    static CompendiumBook instance;

    /// <summary>The book at Resources/Content/Compendium/CompendiumBook.</summary>
    public static CompendiumBook Instance
    {
        get
        {
            if (instance == null) instance = Resources.Load<CompendiumBook>("Content/Compendium/CompendiumBook");
            return instance;
        }
    }
}
