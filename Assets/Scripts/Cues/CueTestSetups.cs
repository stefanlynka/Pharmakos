#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Test chamber benches for the combat cues (trigger flashes, cue sounds, spell casts, projectiles). Dev builds only.
/// In the test chamber, the legend's Setup row loads the next / previous setup (TestChamberControls, Left / Right): the fight is rebuilt with these rows and hands, both
/// players at 60 health and every offering (gold included) at 10. The player always has a Chariot in the middle of
/// their row, so followers played next to it can attack at once (the setup's own followers are ready too).
/// Its Audio row turns every cue and cast sound down / up (AudioHandler.CueVolume and SpellCastVolume, play mode only; copy the
/// values shown on screen into the AudioHandler inspector to keep them).
/// Add a setup by adding an entry to Setups. Card, trinket and buff classes are referenced by type so typos don't compile.
/// </summary>
public static class CueTestSetups
{
    public class Setup
    {
        public string Name;
        public string Hint;
        public Type[] HumanRow = new Type[0];
        public Type[] AiRow = new Type[0];
        public Type[] HumanHand = new Type[0];
        public Type[] AiHand = new Type[0];
        public Type[] HumanTrinkets = new Type[0];
        /// <summary>Lasting buffs (ritual effects) for the human, given before the turn starts.</summary>
        public Func<Player, Player, PlayerEffect[]> HumanBuffs;
        /// <summary>Runs once the turn has started (e.g. the AI casting a spell).</summary>
        public Action<Player, Player> AfterStart;

        // Optional, used by the showcase setups (ShowcaseSetups, the legend's Showcase row); cue benches leave them at their defaults.
        /// <summary>Board to show (a value of View.backgroundNamesByDeckName, e.g. "TheGate"); null keeps the current one.</summary>
        public string Board;
        /// <summary>Ritual class names for the player's two altars; null keeps the current ones.</summary>
        public string MinorRitual, MajorRitual;
        /// <summary>Skip the Chariot the benches put in the middle of the player's row.</summary>
        public bool NoChariot;
        public int HumanHealth = Health, AiHealth = Health;
        /// <summary>Enemy portrait (file name under Resources/Images/Portraits, e.g. "SeasideCliffs"); the chamber's is blank.</summary>
        public string AiPortrait;
        /// <summary>If 0 or more: Blood, Bone, Crop and Scroll set to this and Gold to each player's GoldPerTurn, so the
        /// dials read like a real fight instead of the benches' 10 of everything.</summary>
        public int OfferingAmount = -1;
    }

    const int Health = 60;
    const int Offerings = 10;

    static Type[] T(params Type[] types) => types;

    public static readonly Setup[] Setups =
    {
        new Setup
        {
            Name = "Painted spells",
            Hint = "Spells are cast in the rituals' painted language (PaintedCastVfx; the three Spells benches have the rest). Shield of Ajax (gold ward), Talaria (gold dash), Harpe of Perseus (blood slash), Restoration (growth sprouting) on a follower; Scry (sea spiral on the card); Titanomachy last (ink burst on the board: Cyclops and Agamemnon have 3+ Attack, so it clears the board).",
            HumanRow = T(typeof(Hoplite), typeof(Peltast), typeof(Hoplite)),
            HumanHand = T(typeof(ShieldOfAjax), typeof(Talaria), typeof(HarpeOfPerseus), typeof(Restoration), typeof(Scry), typeof(Titanomachy)),
            AiRow = T(typeof(Hoplite), typeof(Cyclops), typeof(Agamemnon), typeof(Hoplite)),
        },
        new Setup
        {
            Name = "Deaths and gold",
            Hint = "Lightning the enemy row: Sheep (own On Death gold), Charon (gold when a neighbour dies), Keres (+2 when a neighbour dies), Trojan Horse and Phantasma (summon on death). Attack with Pyrrhus: kill gold, Typhon lets it attack again.",
            HumanRow = T(typeof(Pyrrhus), typeof(Typhon), typeof(Hoplite)),
            HumanHand = T(typeof(Lightning), typeof(Smite), typeof(ThrowStone), typeof(Vengeance), typeof(Haunt)),
            AiRow = T(typeof(Sheep), typeof(Charon), typeof(Sheep), typeof(Keres), typeof(TrojanHorse), typeof(Phantasma)),
        },
        new Setup
        {
            Name = "Reactions and projectiles",
            Hint = "Attack Siren (water), Chimera (fire) and Menelaus (summons). Kill anything: Erinyes throws ink at you. Rat weakens what it hits; Agamemnon summons when it attacks; Pan and Odysseus draw. End turn: Gorgon turns your attackers to stone.",
            HumanRow = T(typeof(Rat), typeof(Agamemnon), typeof(Hoplite), typeof(Pan), typeof(Odysseus)),
            HumanHand = T(typeof(FirstFlame), typeof(Haunt), typeof(Smite), typeof(Diomedes)),
            AiRow = T(typeof(Siren), typeof(Chimera), typeof(Menelaus), typeof(Erinyes), typeof(Gorgon)),
        },
        new Setup
        {
            Name = "Allies",
            Hint = "Attack with Maenad's and Sarpedon's neighbours (buffs), Lamia (Life Siphon). Play Hippolyta (On Enter buff), Shade (draw), Endymion (summons), Calchas or Medea next to an attacker that kills. Melpomene adds Blessing when a neighbour dies. Prey costs its owner life when it dies.",
            HumanRow = T(typeof(Maenad), typeof(Sarpedon), typeof(Lamia), typeof(Melpomene)),
            HumanHand = T(typeof(Hippolyta), typeof(Shade), typeof(Endymion), typeof(Calchas), typeof(Medea)),
            AiRow = T(typeof(Peltast), typeof(Prey1), typeof(Peltast), typeof(Hoplite)),
        },
        new Setup
        {
            Name = "Turn effects and delayed rewards",
            Hint = "Play followers next to Oracle (gold next turn) and Cassandra (card next turn). Smite the Hydra. End turn: Helios, Scylla, Charybdis, Hydra and Minotaur act at the start and end of the enemy's turn; Oracle's gold flies in on yours.",
            HumanRow = T(typeof(Hoplite), typeof(OracleOfDelphi), typeof(Cassandra), typeof(Hoplite)),
            HumanHand = T(typeof(Peltast), typeof(Hoplite), typeof(Smite)),
            AiRow = T(typeof(Scylla), typeof(Hydra), typeof(Hoplite), typeof(Minotaur), typeof(Hoplite), typeof(Charybdis), typeof(Helios)),
        },
        new Setup
        {
            Name = "Spells: blessings and curses",
            Hint = "Every buff and debuff spell. Target Nereid (grows when you cast) or Asclepius' neighbours (you gain life).",
            HumanRow = T(typeof(Nereid), typeof(Asclepius), typeof(Hoplite)),
            HumanHand = T(typeof(Blessing), typeof(Contraption), typeof(Confusion), typeof(Talaria), typeof(HarpeOfPerseus),
                typeof(ShieldOfAjax), typeof(StygianPact), typeof(Reverie), typeof(Restoration), typeof(Reflection)),
            AiRow = T(typeof(Hoplite), typeof(Hoplite)),
        },
        new Setup
        {
            Name = "Spells: cards, summons and offerings",
            Hint = "Every card-draw, summoning and offering spell.",
            HumanRow = T(typeof(Hoplite)),
            HumanHand = T(typeof(Scry), typeof(Herald), typeof(PropheticDraught), typeof(FinalRites), typeof(LastingGift),
                typeof(MacabreFestivities), typeof(DragonTeeth), typeof(ReleasePrey), typeof(CreateFilth), typeof(EyesInTheDark)),
            AiRow = T(typeof(Hoplite)),
        },
        new Setup
        {
            Name = "Spells: wrath",
            Hint = "Damage and destruction spells, plus Gnaw, Roar and Panic.",
            HumanRow = T(typeof(Hoplite), typeof(Hoplite)),
            HumanHand = T(typeof(Drown), typeof(RiverStyx), typeof(Titanomachy), typeof(Gnaw), typeof(Roar), typeof(Panic),
                typeof(Lightning), typeof(Vengeance), typeof(FirstFlame), typeof(Haunt)),
            AiRow = T(typeof(Cyclops), typeof(Hoplite), typeof(Agamemnon), typeof(Menelaus)),
        },
        new Setup
        {
            Name = "Life as a cost",
            Hint = "The Hubris life-cost cards. Every time you lose life on your turn, Korybant gains 1 Attack and Cadmus summons an Ekdromos (5 times a turn). End turn: Strix takes 1 life and grows, Hygieia heals her neighbours, Blood Debt repays 6.",
            HumanRow = T(typeof(Korybant), typeof(Cadmus)),
            HumanHand = T(typeof(BloodOath), typeof(Machaira), typeof(Ichor), typeof(BloodDebt), typeof(Nekyia),
                typeof(AcolyteOfHera), typeof(Strix), typeof(Hygieia)),
            AiRow = T(typeof(Hoplite), typeof(Hoplite)),
        },
        new Setup
        {
            Name = "Discarding",
            Hint = "The Hubris discard set. Pick Hecate on the Rituals row: Minor discards your hand and redraws it. Each discard: Sibyl draws, Penelope summons a Peltast, Waters of Lethe makes Scroll, Hecate's Torch burns a random enemy, Crossroads banks Gold (5 times a turn each).",
            HumanRow = T(typeof(SibylOfCumae), typeof(Penelope)),
            HumanHand = T(typeof(AcolyteOfHecate), typeof(Hoplite), typeof(Sheep), typeof(BloodOath), typeof(Smite)),
            HumanTrinkets = T(typeof(WatersOfLetheTrinket), typeof(HecatesTorchTrinket), typeof(CrossroadsOfferingTrinket),
                typeof(KeysOfHadesBlessing)),
            AiRow = T(typeof(Hoplite), typeof(Hoplite)),
        },
        new Setup
        {
            Name = "One more time",
            Hint = "The doublers. Eosphorus: start of turn (Strix, Castalian Spring, Amalthea's Horn). Hesperus: end of turn (Hygieia). Eileithyia: On Enter, Persephone: On Death (play or lose an Acolyte).",
            HumanRow = T(typeof(Eosphorus), typeof(Hesperus), typeof(Hygieia), typeof(Strix)),
            HumanHand = T(typeof(Eileithyia), typeof(Persephone), typeof(AcolyteOfDemeter), typeof(AcolyteOfApollo), typeof(BloodOath)),
            HumanTrinkets = T(typeof(CastalianSpringTrinket), typeof(AmaltheasHornTrinket)),
            AiRow = T(typeof(Hoplite), typeof(Hoplite)),
        },
        new Setup
        {
            Name = "Ripening and hoarding",
            Hint = "Keep the wine, the pomegranate and the prophecy in hand: they get better each turn. The Pithos fills with offerings you didn't spend. Echo copies your last spell. The Plague repeats while anything dies.",
            HumanRow = T(typeof(Pithos), typeof(Adonis), typeof(Moros), typeof(Peltast)),
            HumanHand = T(typeof(AgedWine), typeof(Pomegranate), typeof(SealedProphecy), typeof(Echo), typeof(ApollosPlague), typeof(PyreOfPatroclus)),
            AiRow = T(typeof(Peltast), typeof(Peltast), typeof(Hoplite)),
        },
        new Setup
        {
            Name = "Companions",
            Hint = "Blessings that start with a follower in your row, and Cetus against you. Talos grows with each spell you cast on him; the Stag bursts into Hounds; Phobos and Deimos cost the opponent 2 life each.",
            HumanHand = T(typeof(Contraption), typeof(Talaria), typeof(Panic), typeof(PriceOfProfit), typeof(Toxotes)),
            HumanTrinkets = T(typeof(TalosBlessing), typeof(PhobosAndDeimosBlessing), typeof(ActaeonsStagBlessing), typeof(TheSilverBowBlessing), typeof(CassiopeiaAnathema)),
            AiRow = T(typeof(Hoplite)),
        },
        new Setup
        {
            Name = "Anathemas",
            Hint = "The punishments at the start of your turn: a card out of reach, one turned to gold, a webbed follower, the falling rock, the stag hunt.",
            HumanRow = T(typeof(Hoplite), typeof(Peltast), typeof(Hoplite), typeof(Myrmidon)),
            HumanHand = T(typeof(Smite), typeof(Contraption), typeof(Hoplite)),
            HumanTrinkets = T(typeof(TantalusAnathema), typeof(MidasAnathema), typeof(ArachneAnathema), typeof(PhlegyasAnathema), typeof(ActaeonAnathema)),
            AiRow = T(typeof(Hoplite)),
        },
        new Setup
        {
            Name = "The Price Of...",
            Hint = "All seven sacrifices (heartbeat, then each one's own coda). Tunic of Nessus burns a random enemy and Medea's Potion copies the sacrifice to your hand.",
            HumanRow = T(typeof(Hoplite), typeof(Peltast), typeof(Sheep), typeof(Satyr), typeof(Agamemnon), typeof(Hoplite)),
            HumanHand = T(typeof(PriceOfProfit), typeof(PriceOfKnowledge), typeof(PriceOfInspiration), typeof(PriceOfWealth),
                typeof(PriceOfReprisal), typeof(PriceOfRenewal), typeof(PriceOfLegacy)),
            HumanTrinkets = T(typeof(TunicOfNessusTrinket), typeof(MedeasPotionTrinket)),
            AiRow = T(typeof(Hoplite), typeof(Hoplite), typeof(Hoplite)),
        },
        new Setup
        {
            Name = "Boss spells",
            Hint = "Cast Roar, Gnaw and Panic yourself, then end turn: the enemy has them too and casts them at you.",
            HumanRow = T(typeof(Hoplite), typeof(Hoplite), typeof(Hoplite)),
            HumanHand = T(typeof(Roar), typeof(Gnaw), typeof(Panic)),
            AiRow = T(typeof(Hoplite), typeof(Hoplite), typeof(Hoplite)),
            AiHand = T(typeof(Roar), typeof(Gnaw), typeof(Panic)),
        },
        new Setup
        {
            Name = "Twist of Fate",
            Hint = "The enemy casts Twist of Fate as this loads. Press Left then Right on the Setup row to see it again.",
            HumanRow = T(typeof(Hoplite), typeof(Hoplite)),
            AiRow = T(typeof(Hoplite), typeof(Hoplite)),
            AfterStart = CastTwistOfFate,
        },
        new Setup
        {
            Name = "Trinkets and ritual buffs",
            Hint = "Use a ritual (free here): Golden Fleece gold, Lyre draws, Vial heals, Trumpet summons. Reverie changes your life: Hera's blood. Attack straight ahead: Cyclops' Eye. Play a follower: Hermes' Sandals, Demeter. Play Cyclops (5+): Hydra's Scale. Discard a card: Strings of Fate. Sacrifice: Poseidon's Drown. Creaking Open and Pandora's Box (a random spell) act at the start of each of your turns, including as this loads.",
            HumanRow = T(typeof(Hoplite), typeof(Hoplite)),
            HumanHand = T(typeof(Reverie), typeof(Hoplite), typeof(Cyclops), typeof(PriceOfProfit), typeof(Herald)),
            HumanTrinkets = T(typeof(GoldenFleeceTuftTrinket), typeof(LyreOfApolloTrinket), typeof(VialOfAmbrosiaTrinket),
                typeof(PeltastTrumpetTrinket), typeof(CyclopsEyeTrinket), typeof(HermesSandalsTrinket), typeof(HydrasScaleTrinket),
                typeof(CreakingOpenTrinket), typeof(PandorasBoxTrinket), typeof(StringsOfFateTrinket)),
            HumanBuffs = (human, ai) => new PlayerEffect[]
            {
                new HeraMajorEffectDef(human, human),
                new DemeterMajorEffectDef(human, human, 0, 0),
                new HermesMajorEffectDef(human, human),
                new PoseidonMajorEffectDef(human, human),
            },
            AiRow = T(typeof(Hoplite), typeof(Hoplite), typeof(Hoplite)),
        },
    };

    /// <summary>The setup the next test chamber fight loads instead of the deck's own start (-1: none yet).</summary>
    public static int Current = -1;
    /// <summary>True when the showcase list (ShowcaseSetups, the Showcase row) is the one being stepped through instead of the benches.</summary>
    public static bool ShowcaseMode;
    static Setup[] List => ShowcaseMode ? ShowcaseSetups.Setups : Setups;
    /// <summary>A setup built elsewhere (ShortsScript's stage lines) that the next load uses instead of the lists; Step clears it.</summary>
    public static Setup Override;
    public static Setup Active => Override ?? (Current >= 0 && Current < List.Length ? List[Current] : null);

    public static void Step(int step, bool showcase = false)
    {
        Override = null;
        if (showcase != ShowcaseMode)
        {
            ShowcaseMode = showcase;
            Current = -1;
        }

        Current = Current < 0
            ? (step > 0 ? 0 : List.Length - 1)
            : ((Current + step) % List.Length + List.Length) % List.Length;
    }

    /// <summary>No setup: the next fight loads its enemy's own deck and row.</summary>
    public static void Off()
    {
        Override = null;
        Current = -1;
    }

    /// <summary>Fills the rows, hands, trinkets and buffs. Called by Controller.LoadLevel before the turn starts.</summary>
    public static void Apply(Player human, Player ai)
    {
        Setup setup = Active;
        if (setup == null)
            return;

        human.Health = setup.HumanHealth;
        ai.Health = setup.AiHealth;
        // Health is capped at StartingHealth; keep the cap at least as high as the staged health.
        human.StartingHealth = Mathf.Max(human.StartingHealth, setup.HumanHealth);
        ai.StartingHealth = Mathf.Max(ai.StartingHealth, setup.AiHealth);

        var humanDelayed = new HashSet<DelayedGameAction>(human.StartOfTurnActions);
        var aiDelayed = new HashSet<DelayedGameAction>(ai.StartOfTurnActions);

        List<Type> row = new List<Type>(setup.HumanRow);
        if (!setup.NoChariot)
            row.Insert(row.Count / 2, typeof(Chariot));
        Summon(human, row);
        Summon(ai, new List<Type>(setup.AiRow));

        AddToHand(human, setup.HumanHand);
        AddToHand(ai, setup.AiHand);

        // Staging the rows sets off "when a follower enters" rewards (Oracle, Cassandra); don't pay them out at load.
        human.StartOfTurnActions.RemoveAll(action => !humanDelayed.Contains(action));
        ai.StartOfTurnActions.RemoveAll(action => !aiDelayed.Contains(action));

        foreach (Type type in setup.HumanTrinkets)
            ((Trinket)Activator.CreateInstance(type)).ApplyEffect(human);
        if (setup.HumanBuffs != null)
        {
            foreach (PlayerEffect effect in setup.HumanBuffs(human, ai))
                human.AddPlayerEffect(effect);
        }
    }

    /// <summary>After the turn has started: offerings and health shown, then anything the setup does on its own.</summary>
    public static void AfterStart(Player human, Player ai)
    {
        Setup setup = Active;
        if (setup == null)
            return;

        foreach (Player player in new[] { human, ai })
        {
            foreach (OfferingType type in new[] { OfferingType.Gold, OfferingType.Blood, OfferingType.Bone, OfferingType.Crop, OfferingType.Scroll })
                player.Offerings[type] = setup.OfferingAmount >= 0 ? setup.OfferingAmount : Offerings;
            if (setup.OfferingAmount >= 0)
                player.Offerings[OfferingType.Gold] = player == human ? player.GoldPerTurn : 0; // the enemy's comes with its turn

            ViewPlayer view = View.Instance.GetViewPlayer(player);
            if (view == null)
                continue;
            view.SetHealth(player == human ? setup.HumanHealth : setup.AiHealth);
            if (view.ViewResources != null)
                view.ViewResources.SyncToPlayerState();
        }

        LoadRitual(human, setup.MinorRitual, 0);
        LoadRitual(human, setup.MajorRitual, 1);
        if (!string.IsNullOrEmpty(setup.Board))
            View.Instance.ShowBoard(setup.Board);
        if (!string.IsNullOrEmpty(setup.AiPortrait))
        {
            ViewPlayerPortrait portrait = View.Instance.GetViewPlayer(ai)?.ViewPlayerPortrait;
            Sprite sprite = Resources.Load<Sprite>("Images/Portraits/" + setup.AiPortrait);
            if (portrait != null && portrait.PortraitRenderer != null && sprite != null)
                portrait.PortraitRenderer.sprite = sprite;
        }

        setup.AfterStart?.Invoke(human, ai);
        Debug.Log((ShowcaseMode ? "Showcase " : "Cue setup ") + (Current + 1) + "/" + List.Length + ": " + setup.Name + ". " + setup.Hint);
    }

    /// <summary>Puts a ritual on one of the player's altars (0 = Minor, 1 = Major), like the test chamber's P key.</summary>
    static void LoadRitual(Player human, string className, int slot)
    {
        if (string.IsNullOrEmpty(className))
            return;
        Type type = typeof(Ritual).Assembly.GetType(className);
        if (type == null)
        {
            Debug.LogError("Showcase: no ritual class " + className);
            return;
        }

        human.LoadRitual((Ritual)Activator.CreateInstance(type), slot);
        ViewPlayer view = View.Instance.Player1;
        if (slot == 0) view.ViewMinorRitual.Init(human.MinorRitual);
        else view.ViewMajorRitual.Init(human.MajorRitual);
    }

    static void Summon(Player owner, List<Type> types)
    {
        foreach (Type type in types)
        {
            if (owner.BattleRow.Followers.Count >= Player.MaxFollowerCount)
                break;
            Follower follower = (Follower)Activator.CreateInstance(type);
            follower.Init(owner);
            owner.GameState.ActionHandler.AddAction(new SummonFollowerAction(follower, owner.BattleRow.Followers.Count, false));
            // Ready to attack, like a fight's starting row.
            follower.PlayedThisTurn = false;
        }
    }

    static void AddToHand(Player owner, Type[] types)
    {
        foreach (Type type in types)
        {
            Card card = (Card)Activator.CreateInstance(type);
            card.Init(owner);
            owner.GameState.ActionHandler.AddAction(new AddCardCopyToHandAction(card));
        }
    }

    public static void CastTwistOfFate(Player human, Player ai)
    {
        ai.TwistOfFateBuffs.Clear();
        ai.TwistOfFateBuffs.Add(new CyclopsEyeTrinket());
        ai.TwistOfFateBuffs.Add(new PansFluteTrinket());
        ai.TwistOfFateBuffs.Add(new CreakingOpenTrinket());

        TwistOfFate twist = new TwistOfFate();
        twist.Init(ai);
        ai.Hand.Add(twist);
        ai.TryPlaySpell(twist, ai);
    }

    // ------------------------------------------------------------------------------------------- volume ---
    const float VolumeStep = 0.8f;

    /// <summary>Scales AudioHandler.CueVolume and SpellCastVolume together (step &gt; 0 louder).</summary>
    public static void StepVolume(int step)
    {
        AudioHandler audio = View.Instance != null ? View.Instance.AudioHandler : null;
        if (audio == null)
            return;

        float factor = step > 0 ? 1f / VolumeStep : VolumeStep;
        audio.CueVolume = Mathf.Clamp(audio.CueVolume * factor, 0.02f, 2f);
        audio.SpellCastVolume = Mathf.Clamp(audio.SpellCastVolume * factor, 0.02f, 2f);
        CuePlayer.Play(CueLibrary.Gold);
        Debug.Log("Cue volume " + audio.CueVolume.ToString("0.00") + ", spell cast volume " + audio.SpellCastVolume.ToString("0.00"));
    }
}
#endif
