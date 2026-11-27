using System;
using System.Collections.Generic;
using UnityEngine;
using static ProgressionHandler;

/// <summary>
/// Per-track music trims (dB). An asset rather than fields on AudioHandler so edits made in play mode stick:
/// AudioHandler reads it every frame, so changing a value here is heard at once while tuning.
/// Lives at Resources/Content/Audio/MusicLevels.
/// </summary>
[CreateAssetMenu(fileName = "MusicLevels", menuName = "Pharmakos/Music Levels")]
public class MusicLevels : ScriptableObject
{
    [Serializable]
    public class TrackLevel
    {
        public DeckName Track;
        [Tooltip("Trim for this track. At most 0: the music source can't go above full volume.")]
        [Range(MinDecibels, 0f)] public float Decibels;
    }

    public const float MinDecibels = -40f;

    [Tooltip("Trim for the menu track (dB, at most 0). The Tracks mixer group sets the whole music bus.")]
    [Range(MinDecibels, 0f)] public float MenuMusicDecibels = 0f;
    [Tooltip("Per-track trims (dB) that even out the combat tracks' loudness. Tracks not listed play at 0 dB.")]
    public List<TrackLevel> CombatMusicLevels = new List<TrackLevel>();

    public float GetDecibels(DeckName track)
    {
        for (int i = 0; i < CombatMusicLevels.Count; i++)
            if (CombatMusicLevels[i].Track == track)
                return CombatMusicLevels[i].Decibels;
        return 0f;
    }

    /// <summary>Sets a combat track's trim, adding an entry if it has none. Clamped to the allowed range.</summary>
    public void SetDecibels(DeckName track, float decibels)
    {
        decibels = Mathf.Clamp(decibels, MinDecibels, 0f);
        for (int i = 0; i < CombatMusicLevels.Count; i++)
        {
            if (CombatMusicLevels[i].Track == track)
            {
                CombatMusicLevels[i].Decibels = decibels;
                return;
            }
        }
        CombatMusicLevels.Add(new TrackLevel { Track = track, Decibels = decibels });
    }
}
