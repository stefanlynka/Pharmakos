using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One chapter (tab) of the compendium: a title and its pages, in order. The chapters are listed in
/// <see cref="CompendiumBook"/>. Edit the text here in the inspector; the compendium screen only lays it out.
/// </summary>
[CreateAssetMenu(menuName = "Hecatomb/Compendium Chapter", fileName = "CompendiumChapter")]
public class CompendiumChapter : ScriptableObject
{
    [Tooltip("Shown in the contents list.")]
    public string Title;

    public List<CompendiumPage> Pages = new List<CompendiumPage>();
}

[Serializable]
public class CompendiumPage
{
    [Tooltip("Stable key that ? buttons and text links use to open this page (e.g. \"styx\"). Keep it unique and don't rename it once buttons point at it.")]
    public string Id;

    public string Title;

    [Tooltip("Enemy pages: the page (and its contents entry) only appears once the player has fought this enemy. A DeckName, e.g. Cyclops. Empty = always shown.")]
    public string RequiresEncounter;

    public List<CompendiumBlock> Blocks = new List<CompendiumBlock>();
}

public enum CompendiumBlockType
{
    /// <summary>A paragraph of Alegreya Sans prose (rich text; &lt;link=pageId&gt; makes a link to another page).</summary>
    Text,
    /// <summary>A Cinzel subheading.</summary>
    Heading,
    /// <summary>A framed picture across the page, with an optional caption under it.</summary>
    Image,
    /// <summary>A framed picture on the left with the text beside it.</summary>
    ImageLeft,
    /// <summary>A framed picture on the right with the text beside it.</summary>
    ImageRight,
    /// <summary>A small icon with a line or two of text beside it (offerings, node types...).</summary>
    IconText,
    /// <summary>Every keyword's reminder text, read from the game's keyword list so it never goes out of date.</summary>
    Keywords,
    /// <summary>
    /// An enemy's portrait, rituals, starting trinkets, Twist of Fate and deck, read from its definition in
    /// ProgressionHandler. Text = the enemy's DeckName (e.g. Cyclops), optionally ":portrait" (portrait and Caption only)
    /// or ":lists" (the lists only); Caption = the paragraph under the portrait.
    /// </summary>
    Encounter,
}

[Serializable]
public class CompendiumBlock
{
    public CompendiumBlockType Type;

    [TextArea(3, 14)]
    public string Text;

    [Tooltip("Image, ImageLeft, ImageRight and IconText blocks.")]
    public Sprite Image;

    [Tooltip("Image blocks: a line under the picture.")]
    public string Caption;

    [Tooltip("Image blocks: the picture's height in reference pixels (1080p). 0 = the default for the block type.")]
    public float ImageHeight;

    [Tooltip("Shows the picture without its terracotta frame: for icons with see-through corners.")]
    public bool NoFrame;
}
