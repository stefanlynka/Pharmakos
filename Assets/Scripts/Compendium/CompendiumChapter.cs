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

    [Tooltip("Enemy and event pages: the page (and its contents entry) only appears once the player has met this. An enemy's DeckName (Cyclops), or Event: and an event's asset name (Event:Actaeon). Empty = always shown.")]
    public string RequiresEncounter;

    [Tooltip("Which version of the game this page is for. Two pages may share an Id if only one of them ever shows.")]
    public CompendiumWhen When;

    public List<CompendiumBlock> Blocks = new List<CompendiumBlock>();

    /// <summary>In this version of the game, and not about an enemy or event the player hasn't met.</summary>
    public bool IsVisible => When.IsNow() && (string.IsNullOrEmpty(RequiresEncounter) || EncounterRecord.IsSeen(RequiresEncounter));
}

/// <summary>
/// The version of the game a page or a block is written for (ActSettings, HubrisSettings), so one book fits them all.
/// Saved in the chapters as numbers: add at the end.
/// </summary>
public enum CompendiumWhen
{
    Always,
    /// <summary>One road to the Throne: Descents are switched off.</summary>
    WithoutDescents,
    /// <summary>The demo or the full game.</summary>
    WithDescents,
    Demo,
    /// <summary>Descents, and not the demo.</summary>
    FullGame,
    /// <summary>Anything but the demo, whose road never reaches the river.</summary>
    WithStyx,
    WithHubris,
}

public static class CompendiumWhenExtensions
{
    public static bool IsNow(this CompendiumWhen when)
    {
        bool demo = Descents.Demo;
        switch (when)
        {
            case CompendiumWhen.WithoutDescents: return !Descents.On;
            case CompendiumWhen.WithDescents: return Descents.On;
            case CompendiumWhen.Demo: return demo;
            case CompendiumWhen.FullGame: return Descents.On && !demo;
            case CompendiumWhen.WithStyx: return !demo;
            case CompendiumWhen.WithHubris: return HubrisSettings.Get().OnInThisBuild;
            default: return true;
        }
    }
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
    /// <summary>
    /// An event's painted frieze, story and choices with what each gives, read from its EventDefinition. Text = the
    /// event's asset name (e.g. Actaeon).
    /// </summary>
    Event,
}

[Serializable]
public class CompendiumBlock
{
    public CompendiumBlockType Type;

    [Tooltip("Which version of the game this block is for.")]
    public CompendiumWhen When;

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
