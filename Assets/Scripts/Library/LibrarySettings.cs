using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What the Library lists (Resources/Content/Library/LibrarySettings). Every card, ritual and trinket class is listed
/// automatically, so a new one appears without editing this; use the lists here to leave one out or to mark it as an
/// enemy's (the "Enemy" filter). Entries are class names.
/// </summary>
[CreateAssetMenu(menuName = "Hecatomb/Library Settings", fileName = "LibrarySettings")]
public class LibrarySettings : ScriptableObject
{
    [Header("Cards")]
    [Tooltip("Card classes never listed (dev tools, tests).")]
    public List<string> ExcludedCards = new List<string> { "DevKill" };
    [Tooltip("Card classes only enemies use. Shown under the Enemy filter.")]
    public List<string> EnemyCards = new List<string>();
    [Tooltip("Tokens and companions: card classes that other cards or effects summon or create, never put in a deck "
        + "directly. Never listed under Yours, even as Hubris drafts.")]
    public List<string> TokenCards = new List<string>();

    [Header("Rituals")]
    public List<string> ExcludedRituals = new List<string> { "MuseMinor" };
    public List<string> EnemyRituals = new List<string>();

    [Header("Trinkets")]
    public List<string> ExcludedTrinkets = new List<string>();
    public List<string> EnemyTrinkets = new List<string>();

    [Header("Dev")]
    [Tooltip("Editor only: every card, ritual and trinket in the Library and every enemy page in the compendium "
        + "shows as discovered. The saved record is untouched and keeps counting what you really see. Builds "
        + "(development and release) always use the real record. Ctrl+Shift+F10 hides it for the session to see the "
        + "undiscovered look; Ctrl+Shift+F9 brings it back.")]
    public bool RevealAllInEditor = true;

    static LibrarySettings instance;

    public static LibrarySettings Instance
    {
        get
        {
            if (instance == null) instance = Resources.Load<LibrarySettings>("Content/Library/LibrarySettings");
            if (instance == null) instance = CreateInstance<LibrarySettings>();
            return instance;
        }
    }

    public bool IsExcluded(LibraryRecord.Kind kind, string className)
    {
        switch (kind)
        {
            case LibraryRecord.Kind.Card: return ExcludedCards.Contains(className);
            case LibraryRecord.Kind.Ritual: return ExcludedRituals.Contains(className);
            default: return ExcludedTrinkets.Contains(className);
        }
    }

    public bool IsToken(string cardClassName) => TokenCards.Contains(cardClassName);

    public bool IsEnemy(LibraryRecord.Kind kind, string className)
    {
        switch (kind)
        {
            case LibraryRecord.Kind.Card: return EnemyCards.Contains(className);
            case LibraryRecord.Kind.Ritual: return EnemyRituals.Contains(className);
            default: return EnemyTrinkets.Contains(className);
        }
    }
}
