using System;
using System.Collections.Generic;

[Serializable]
public class MapNodeSave
{
    public int q;
    public int r;
    public int encounter;
    public bool cleared;
    // Added after v1; absent in older saves (null -> nothing decided yet): the enemy or event The Watchman shows here.
    public string waiting;
}

[Serializable]
public class RunSaveData
{
    public const int CurrentVersion = 1;

    public int version = CurrentVersion;
    public int runSeed;
    // Added after v1; absent in older saves (0 = None -> the whole road in one run, as they were).
    public int descent;
    public int metaRngSeed;
    public int heartstrings;
    public List<string> deck = new List<string>();
    public string majorRitual = "";
    public string minorRitual = "";
    public List<string> trinkets = new List<string>();
    public List<string> styxCards = new List<string>();
    public List<string> styxRituals = new List<string>();
    public List<string> styxTrinkets = new List<string>();
    public bool styxHasCrossed;
    public List<string> sacrificedFollowers = new List<string>();
    public List<string> encounteredEvents = new List<string>();
    public int currentLevel;
    public int currentFightNumber;
    public bool hasSetupFirstCombat;
    public string lastFoughtEnemy = "";
    public int lastFoughtPool;
    // Added after v1; absent in older saves (false/"" -> fall back to the enemy's details).
    public bool lastFoughtRitualsRecorded;
    public string lastFoughtMajorRitual = "";
    public string lastFoughtMinorRitual = "";
    public List<string> enemyPool = new List<string>();
    public List<string> bossPool = new List<string>();
    public List<string> trinketPool = new List<string>();
    // Added after v1; absent in older saves (empty -> ritual rewards just start with nothing marked seen).
    public List<string> seenRituals = new List<string>();
    public int currentQ;
    public int currentR;
    // Added after v1; absent in older saves (0 = None -> What the Serpent Saw adds nothing to the next move).
    public int lastStop;
    public List<MapNodeSave> nodes = new List<MapNodeSave>();
    public bool isTutorialRun;
    public List<int> tutorialBeatsPlayed = new List<int>();
    // Added after v1; absent in older saves (0 / empty -> no god has come down, none sated, no best turn yet).
    public int hubrisCrossings;
    public List<string> hubrisSatedGods = new List<string>();
    public int hubrisBestTurn;
    // Added after v1; absent in older saves (empty -> no god beaten, so no god's cards in the shop).
    public List<string> hubrisBeatenGods = new List<string>();
    // Added after v1; absent in older saves (empty -> no trinket was picked as a boss's reward). Some of `trinkets`.
    public List<string> bossGivenTrinkets = new List<string>();
}
