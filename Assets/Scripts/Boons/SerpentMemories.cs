using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What the Serpent Saw's story (Docs/Design/StoryAndActs.md, section 7): the day she died, seen from the grass. While the
/// player carries the boon, each event ends with the next memory. How far it's been told is kept between runs
/// (PlayerPrefs), and it's told once. The words are the developer's to edit: Resources/Content/SerpentMemories.
/// </summary>
[CreateAssetMenu(fileName = "SerpentMemories", menuName = "Hecatomb/Serpent Memories")]
public class SerpentMemories : ScriptableObject
{
    const string ResourcePath = "Content/SerpentMemories";
    const string ToldKey = "Boon.SerpentMemoriesTold";

    [Tooltip("In the order they're told, one after each event.")]
    [TextArea(2, 4)]
    public List<string> Memories = new List<string>();

    public static int Told
    {
        get => PlayerPrefs.GetInt(ToldKey, 0);
        set
        {
            PlayerPrefs.SetInt(ToldKey, value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>The next memory, now told; null without the boon or once they've all been told.</summary>
    public static string TellNext()
    {
        if (!BossBoons.Carrying<WhatTheSerpentSawTrinket>()) return null;
        SerpentMemories asset = Resources.Load<SerpentMemories>(ResourcePath);
        if (asset == null || Told >= asset.Memories.Count) return null;
        return asset.Memories[Told++];
    }
}
