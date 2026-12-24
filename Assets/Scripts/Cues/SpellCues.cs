using System;
using System.Collections.Generic;

/// <summary>
/// Every spell's cast cue: its sound (Resources/Audio/SFX/Cues/Cast*.wav) and its VFX. Most spells are cast in the
/// rituals' painted language (Painted: PaintedCastVfx, a stroke set by meaning and a PaintMotion); a few keep a
/// signature effect of their own (the Price Of heartbeat, Roar, Gnaw's bite, Twist of Fate). A spell's own
/// GetPlayVfx / GetThrowStyle (Smite, Lightning, Throw Stone) win over these, and spells
/// whose own VFX already makes a sound have no cast sound here. Spells without an entry play Default.
/// </summary>
public static class SpellCues
{
    public static readonly SpellCueDef Default = new SpellCueDef("CastSpell");

    public static Dictionary<string, SpellCueDef> Build()
    {
        Dictionary<string, SpellCueDef> cues = new Dictionary<string, SpellCueDef>
        {
            // Own VFX with sound already
            { nameof(Smite), new SpellCueDef("") },
            { nameof(Lightning), new SpellCueDef("") },
            { nameof(ThrowStone), new SpellCueDef("") },

            // Summons (their followers' entrances are animated)
            { nameof(DragonTeeth), Painted("CastEarth", "Growth", PaintMotion.Sprout, PaintedCastLanding.Row) },
            { nameof(ReleasePrey), Painted("CastHunt", "Growth", PaintMotion.Dash, PaintedCastLanding.Row) },
            { nameof(CreateFilth), Painted("CastFilth", "Ink", PaintMotion.Petals, PaintedCastLanding.Row) },
            { nameof(EyesInTheDark), Painted("CastEyes", "Ink", PaintMotion.Burst, PaintedCastLanding.Row) },
            { nameof(MacabreFestivities), Painted("CastMacabre", "Ink", PaintMotion.Spiral, PaintedCastLanding.Row) },

            // Damage
            { nameof(Haunt), Painted("CastHaunt", "Ink", PaintMotion.Ash, impact: "ImpactInk") },
            { nameof(FirstFlame), Painted("CastFlame", "Fire", PaintMotion.Embers, impact: "ImpactFire") },
            { nameof(Vengeance), Painted("CastVengeance", "Blood", PaintMotion.Spray, impact: "ImpactBlood") },
            { nameof(RiverStyx), Painted("CastStyx", "Sea", PaintMotion.Wave, PaintedCastLanding.Board) },
            { nameof(Titanomachy), Painted("CastTitans", "Ink", PaintMotion.Burst, PaintedCastLanding.Board) },
            { nameof(Drown), Painted("CastDrown", "Sea", PaintMotion.Wave, strike: false, then: DrownFlurry) },
            { nameof(Gnaw), new SpellCueDef("CastGnaw") { Vfx = (spell, target) => new BiteVfx() } },

            // Buffs and debuffs (their stat changes are animated)
            { nameof(Blessing), Painted("CastBless", "Gold", PaintMotion.Rays) },
            { nameof(Contraption), Painted("CastGears", "Fire", PaintMotion.Sparks) },
            { nameof(Confusion), Painted("CastConfuse", "Ink", PaintMotion.Spiral) },
            { nameof(Talaria), Painted("CastWings", "Gold", PaintMotion.Dash) },
            { nameof(HarpeOfPerseus), Painted("CastBlade", "Blood", PaintMotion.Slash) },
            { nameof(ShieldOfAjax), Painted("CastShield", "Gold", PaintMotion.Ward) },
            { nameof(StygianPact), Painted("CastPact", "Blood", PaintMotion.Ash) },
            { nameof(Reverie), Painted("CastDream", "Growth", PaintMotion.Petals) },
            { nameof(Restoration), Painted("CastRestore", "Growth", PaintMotion.Sprout) },
            { nameof(Reflection), Painted("CastMirror", "Sea", PaintMotion.Ward) },
            { nameof(Roar), new SpellCueDef("CastRoar") { Vfx = (spell, target) => new RoarVfx { Caster = spell.Owner } } },
            { nameof(Panic), Painted("CastPanic", "Ink", PaintMotion.Dash, strike: false, then: () => new FearVfx()) },

            // Cards and offerings
            { nameof(Scry), Painted("CastScry", "Sea", PaintMotion.Spiral, PaintedCastLanding.Card) },
            { nameof(Herald), Painted("CastHerald", "Sea", PaintMotion.Dash, PaintedCastLanding.Card) },
            { nameof(PropheticDraught), Painted("CastDraught", "Blood", PaintMotion.Spiral, PaintedCastLanding.Card) },
            { nameof(FinalRites), Painted("CastRites", "Ink", PaintMotion.Ash, PaintedCastLanding.Card) },
            { nameof(LastingGift), Painted("CastHarvest", "Growth", PaintMotion.Fan) },

            // Life as a cost (Hubris): borrowed sounds, the Blood stroke for what is paid
            { nameof(BloodOath), Painted("CastPact", "Blood", PaintMotion.Ash, PaintedCastLanding.Card) },
            { nameof(Machaira), Painted("CastBlade", "Blood", PaintMotion.Slash, impact: "ImpactBlood") },
            { nameof(Nekyia), Painted("CastHaunt", "Blood", PaintMotion.Spiral, PaintedCastLanding.Row) },
            { nameof(Ichor), Painted("CastBless", "Gold", PaintMotion.Embers) },
            { nameof(BloodDebt), Painted("CastDraught", "Blood", PaintMotion.Spiral, PaintedCastLanding.Card) },

            // The rest of the Hubris spells: borrowed sounds
            { nameof(SibyllineLeaves), Painted("CastHerald", "Sea", PaintMotion.Fan, PaintedCastLanding.Card) },
            { nameof(Echo), Painted("CastMirror", "Sea", PaintMotion.Spiral, PaintedCastLanding.Card) },
            { nameof(ApollosPlague), Painted("CastHaunt", "Ink", PaintMotion.Ash, PaintedCastLanding.Row) },
            { nameof(ArrowsOfSmintheus), new SpellCueDef("CastHaunt")
                {
                    Vfx = (spell, target) => new PaintedCastVfx
                    {
                        StrokeSet = "Gold", Motion = PaintMotion.Rays, Landing = PaintedCastLanding.Row, Strike = false,
                        Then = () => new SmintheusVolleyVfx(spell.Owner.GetOtherPlayer()),
                    },
                } },
            { nameof(PyreOfPatroclus), Painted("CastRites", "Fire", PaintMotion.Embers, PaintedCastLanding.Row) },
            { nameof(AgedWine), Painted("CastDraught", "Blood", PaintMotion.Spiral, PaintedCastLanding.Card) },
            { nameof(Pomegranate), Painted("CastHarvest", "Blood", PaintMotion.Petals, PaintedCastLanding.Row) },
            { nameof(SealedProphecy), Painted("CastScry", "Gold", PaintMotion.Rays, PaintedCastLanding.Card) },
            { nameof(TouchedGold), Painted("CastBless", "Gold", PaintMotion.Rays, PaintedCastLanding.Card) },

            // The Price Of... sacrifices: a heartbeat under every one, a different coda each
            { nameof(PriceOfProfit), Price("CastPriceProfit") },
            { nameof(PriceOfKnowledge), Price("CastPriceKnowledge") },
            { nameof(PriceOfInspiration), Price("CastPriceInspiration") },
            { nameof(PriceOfWealth), Price("CastPriceWealth") },
            { nameof(PriceOfReprisal), Price("CastPriceReprisal") },
            { nameof(PriceOfRenewal), Price("CastPriceRenewal") },
            { nameof(PriceOfLegacy), Price("CastPriceLegacy") },

            // The gods favour the foe
            { nameof(TwistOfFate), new SpellCueDef("CastFate") { Vfx = (spell, target) => new TwistOfFateVfx() } },
        };
        return cues;
    }

    // A spell cast in the rituals' painted language (PaintedCastVfx): its stroke set by meaning (spells all cost Gold),
    // its motion from the shared PaintMotions
    static SpellCueDef Painted(string sound, string set, PaintMotion motion, PaintedCastLanding landing = PaintedCastLanding.Target,
        string impact = null, bool strike = true, Func<VfxEffect> then = null)
    {
        return new SpellCueDef(sound)
        {
            Vfx = (spell, target) => new PaintedCastVfx
            {
                StrokeSet = set, Motion = motion, Landing = landing, ImpactSound = impact, Strike = strike, Then = then,
            },
        };
    }

    static SpellCueDef Price(string sound)
    {
        return new SpellCueDef(sound) { Vfx = (spell, target) => new HeartbeatVfx() };
    }

    static VfxEffect DrownFlurry()
    {
        BrushStrokeFlurryVfx flood = VfxLibrary.WaterFlood();
        flood.SweepDirection = UnityEngine.Vector2.down;
        flood.SweepDuration = 0.35f;
        flood.SweepOutDelay = 0.55f;
        flood.PeakRate = 120f;
        flood.ScaleMin = 0.5f;
        flood.ScaleMax = 0.8f;
        flood.HoldDuration = 0.2f;
        flood.Duration = flood.SweepOutDelay + flood.SweepDuration;
        flood.QueueHold = 0.6f;
        flood.SortingOrder = 400;
        return flood;
    }
}
