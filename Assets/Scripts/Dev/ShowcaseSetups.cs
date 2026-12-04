#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;

/// <summary>
/// Hero moments for trailers and store screenshots, staged in the test chamber from the legend's Showcase row (TestChamberControls; Left / Right).
/// Same format and loader as the cue benches (CueTestSetups, the Setup row), plus a board, the player's two rituals and
/// health. Rituals are free in the test chamber. Pair with CaptureMode (F7 hide UI, F6 slow time, F8 still, F5 push-in).
/// Each Hint says what to do for the shot. Add a moment by adding an entry; card and trinket classes are typed so
/// typos don't compile.
/// </summary>
public static class ShowcaseSetups
{
    static Type[] T(params Type[] types) => types;

    public static readonly CueTestSetups.Setup[] Setups =
    {
        new CueTestSetups.Setup
        {
            Name = "Poseidon's flood",
            Hint = "Use Poseidon's Minor ritual (left altar): every 1-attack follower is destroyed at once. Your row survives.",
            Board = "Cliffs", AiPortrait = "SeasideCliffs", OfferingAmount = 4, MinorRitual = "PoseidonMinor", MajorRitual = "PoseidonMajor", NoChariot = true,
            HumanHealth = 24, AiHealth = 31,
            HumanRow = T(typeof(Achilles), typeof(Hector), typeof(Myrmidon)),
            AiRow = T(typeof(Sheep), typeof(Peltast), typeof(Prey1), typeof(Rat), typeof(Peltast), typeof(Sheep)),
            HumanHand = T(typeof(Lightning), typeof(Smite), typeof(Hoplite)),
        },
        new CueTestSetups.Setup
        {
            Name = "The Old Ones rise",
            Hint = "Use the Old Ones ritual: Typhon and Echidna join your row. Then Zeus' Major (right altar) strikes the Minotaur for 4.",
            Board = "TheGate", AiPortrait = "TheGate", OfferingAmount = 4, MinorRitual = "OldOnesMinor", MajorRitual = "ZeusMajor", NoChariot = true,
            HumanHealth = 18, AiHealth = 27,
            HumanRow = T(typeof(Hoplite), typeof(Thureophoros)),
            AiRow = T(typeof(Cyclops), typeof(Minotaur), typeof(Chimera), typeof(Gorgon)),
            HumanHand = T(typeof(Blessing), typeof(ShieldOfAjax), typeof(Pegasus)),
        },
        new CueTestSetups.Setup
        {
            Name = "Aphrodite's betrayal",
            Hint = "Use Aphrodite's Major ritual on the enemy Typhon: it switches sides. Attack with it next turn.",
            Board = "Troy", AiPortrait = "Troy", OfferingAmount = 4, MinorRitual = "AphroditeMinor", MajorRitual = "AphroditeMajor", NoChariot = true,
            HumanHealth = 22, AiHealth = 30,
            HumanRow = T(typeof(Paris), typeof(Hoplite), typeof(Toxotes)),
            AiRow = T(typeof(Menelaus), typeof(Typhon), typeof(Agamemnon), typeof(Myrmidon)),
            HumanHand = T(typeof(Talaria), typeof(Haunt)),
        },
        new CueTestSetups.Setup
        {
            Name = "Chain of deaths",
            Hint = "Cast Lightning on the enemy row: Sheep, Charon and Keres set each other off and gold flies to the enemy. Then attack with Pyrrhus.",
            Board = "Hunt", AiPortrait = "Hunt", OfferingAmount = 4, MinorRitual = "HadesMinor", MajorRitual = "AresMajor", NoChariot = false,
            HumanHealth = 26, AiHealth = 22,
            HumanRow = T(typeof(Pyrrhus), typeof(Typhon), typeof(Hoplite)),
            AiRow = T(typeof(Sheep), typeof(Charon), typeof(Sheep), typeof(Keres), typeof(TrojanHorse), typeof(Phantasma)),
            HumanHand = T(typeof(Lightning), typeof(Vengeance), typeof(FirstFlame)),
        },
        new CueTestSetups.Setup
        {
            Name = "The Price Of...",
            Hint = "Play the Price Of cards on your own followers: the heartbeat, the sacrifice and each one's coda.",
            Board = "Archiereus", AiPortrait = "Archiereus", OfferingAmount = 4, MinorRitual = "DionysusMinor", MajorRitual = "PoseidonMajor", NoChariot = true,
            HumanHealth = 20, AiHealth = 25,
            HumanRow = T(typeof(Hoplite), typeof(Satyr), typeof(Agamemnon), typeof(Peltast), typeof(Sheep)),
            AiRow = T(typeof(Hoplite), typeof(Cerberus), typeof(Hoplite)),
            HumanHand = T(typeof(PriceOfReprisal), typeof(PriceOfLegacy), typeof(PriceOfKnowledge), typeof(PriceOfRenewal)),
        },
        new CueTestSetups.Setup
        {
            Name = "Clash of heroes",
            Hint = "Both rows full. Attack the Hydra with Achilles, Cerberus into the Minotaur, Hector at the Gorgon.",
            Board = "TheGate", AiPortrait = "TheGate", OfferingAmount = 4, MinorRitual = "AresMinor", MajorRitual = "AresMajor", NoChariot = true,
            HumanHealth = 19, AiHealth = 23,
            HumanRow = T(typeof(Myrmidon), typeof(Achilles), typeof(Cerberus), typeof(Hector), typeof(Atalanta), typeof(Hippeis)),
            AiRow = T(typeof(Cyclops), typeof(Hydra), typeof(Minotaur), typeof(Gorgon), typeof(Chimera), typeof(Siren)),
            HumanHand = T(typeof(HarpeOfPerseus), typeof(Smite), typeof(Roar)),
        },
        new CueTestSetups.Setup
        {
            Name = "Twist of Fate",
            Hint = "The enemy casts Twist of Fate as this loads (gold strike and buff reveal). N then M to see it again.",
            Board = "Fates", AiPortrait = "Fates", OfferingAmount = 4, MinorRitual = "HermesMinor", MajorRitual = "HeraMajor", NoChariot = true,
            HumanHealth = 21, AiHealth = 28,
            HumanRow = T(typeof(Hoplite), typeof(OracleOfDelphi), typeof(Hoplite)),
            AiRow = T(typeof(Hoplite), typeof(Hydra), typeof(Hoplite)),
            AfterStart = CueTestSetups.CastTwistOfFate,
        },
        new CueTestSetups.Setup
        {
            Name = "Hades returns",
            Hint = "Attack Achilles into the Cyclops so both die, then use Hades' Minor ritual: the last follower to die comes back on your side.",
            Board = "Throne", AiPortrait = "Underworld", OfferingAmount = 4, MinorRitual = "HadesMinor", MajorRitual = "HadesMajor", NoChariot = true,
            HumanHealth = 17, AiHealth = 26,
            HumanRow = T(typeof(Achilles), typeof(Shade), typeof(Ataphoi)),
            AiRow = T(typeof(Cyclops), typeof(Erinyes), typeof(Empusa)),
            HumanHand = T(typeof(Haunt), typeof(FinalRites)),
        },
    };
}
#endif
