using System.Collections.Generic;

// New cards from the Hubris design pass (Docs/Design/HubrisContent.md §9), and the tokens and companions the drafts
// name. Drafts: text and borrowed paintings only, no effect yet (see DraftContent.cs).

// ---- Turn-trigger doublers (C30, C31, C33, C34): each makes one timing happen one more time ----

public class Eosphorus : DraftFollower, IRareCard
{
    public Eosphorus() : base("Eosphorus", 2, FollowerType.Divine, 1, 3,
        "Your start-of-turn effects happen one more time", "Helios", IconType.Sundial) { }
}

public class Hesperus : DraftFollower, IRareCard
{
    public Hesperus() : base("Hesperus", 2, FollowerType.Divine, 1, 3,
        "Your end-of-turn effects happen one more time", "Endymion", IconType.Sundial) { }
}

// Goddess of childbirth: everything that enters happens twice.
public class Eileithyia : DraftFollower, IRareCard
{
    public Eileithyia() : base("Eileithyia", 2, FollowerType.Divine, 1, 3,
        "Your On Enter effects happen one more time", "Atalanta", IconType.Horn) { }
}

public class Persephone : DraftFollower, IRareCard
{
    public Persephone() : base("Persephone", 2, FollowerType.Divine, 1, 3,
        "Your On Death effects happen one more time", "Phantasma", IconType.Skull) { }
}

// ---- Multipliers (C10-C12): built. OneMore.Extra counts them live from the row ----

public class Triptolemus : BuiltFollower, IOneMoreOffering
{
    public OfferingType OneMoreOf => OfferingType.Crop;

    public Triptolemus() : base("Triptolemus", 2, FollowerType.Mortal, 1, 3,
        "Followers that enter a row on your turn make one more Crop", "Chariot", IconType.Star)
    {
        inherentValue = MultiplierValue;
    }

    /// <summary>The AI's extra value on a multiplier in a row (Follower.GetUtility), so it protects its own and kills the player's.</summary>
    public const int MultiplierValue = 3;
}

// Renamed from Orpheus, who is the player.
public class Thamyris : BuiltFollower, IOneMoreOffering
{
    public OfferingType OneMoreOf => OfferingType.Scroll;

    public Thamyris() : base("Thamyris", 2, FollowerType.Mortal, 1, 3,
        "Your spells make one more Scroll", "Patroclus", IconType.Star)
    {
        inherentValue = Triptolemus.MultiplierValue;
    }
}

public class Thanatos : BuiltFollower, IOneMoreOffering
{
    public OfferingType OneMoreOf => OfferingType.Bone;

    public Thanatos() : base("Thanatos", 2, FollowerType.Divine, 1, 3,
        "Followers that die on your turn make one more Bone", "Keres", IconType.Star)
    {
        inherentValue = Triptolemus.MultiplierValue;
    }
}

// ---- Health as a cost (C1-C8, C29): built, except Prometheus (he waits for his event) ----

/// <summary>
/// Paying life. The source is always the player, never the card: a follower that is the source of a loss would count as
/// dealing that damage (On Damage, On Draw Blood, Life Siphon). A lethal payment takes a heartstring, like any lethal loss.
/// </summary>
public static class LifeCost
{
    public static void Pay(Player owner, int life) =>
        owner.GameState.ActionHandler.AddAction(new ChangePlayerHealthAction(owner, owner, -life));

    public static void Heal(Player owner, int life) =>
        owner.GameState.ActionHandler.AddAction(new ChangePlayerHealthAction(owner, owner, life));
}

public class BloodOath : BuiltSpell
{
    const int life = 2;

    public BloodOath() : base("Blood Oath", 0, "Lose 2 life. Draw a card", "StygianPact") { }

    public override void Play(ITarget target)
    {
        base.Play(target);
        LifeCost.Pay(Owner, life);
        Owner.GameState.ActionHandler.AddAction(new DrawCardAction(Owner, Owner, 1));
    }
}

// The sacrificial knife.
public class Machaira : BuiltSpell
{
    const int life = 2;
    const int damage = 3;

    public Machaira() : base("Machaira", 0, "Lose 2 life. Deal 3 damage to a Follower", "Vengeance")
    {
        HasTargets = true;
    }

    public override List<ITarget> GetTargets() => new List<ITarget>(ITarget.GetAllFollowers(Owner));

    public override void Play(ITarget target)
    {
        base.Play(target);
        LifeCost.Pay(Owner, life);
        Owner.GameState.ActionHandler.AddAction(new DealDamageAction(Owner, target, damage));
    }
}

// Odysseus's blood-filled trench, where the shades came to drink.
public class Nekyia : BuiltSpell
{
    const int life = 3;
    const int shades = 2;

    public Nekyia() : base("Nekyia", 1, "Lose 3 life. Summon two Shades", "Haunt", () => new Shade()) { }

    public override void Play(ITarget target)
    {
        base.Play(target);
        LifeCost.Pay(Owner, life);
        for (int i = 0; i < shades; i++)
        {
            Shade shade = new Shade();
            shade.Init(Owner);
            Owner.GameState.ActionHandler.AddAction(new SummonFollowerAction(shade));
        }
    }
}

public class Ichor : BuiltSpell
{
    const int life = 4;
    const int stats = 3;

    public Ichor() : base("Ichor", 1, "Lose 4 life. Give a Follower +3/+3", "LastingGift")
    {
        HasTargets = true;
    }

    public override List<ITarget> GetTargets() => new List<ITarget>(ITarget.GetAllFollowers(Owner));

    public override void Play(ITarget target)
    {
        base.Play(target);
        LifeCost.Pay(Owner, life);
        Owner.GameState.ActionHandler.AddAction(new ChangeStatsAction(target, stats, stats));
    }
}

public class Strix : BuiltFollower
{
    public Strix() : base("Strix", 1, FollowerType.Monster, 2, 2,
        "Start of your turn: Lose 1 life and this gains +1/+1", "Siren", IconType.Sundial)
    {
        inherentValue = 2;
    }

    public override void DoStartOfMyTurnEffects()
    {
        base.DoStartOfMyTurnEffects();
        if (!Alive) return;
        LifeCost.Pay(Owner, 1);
        Owner.GameState.ActionHandler.AddAction(new ChangeStatsAction(this, 1, 1));
    }
}

public class Korybant : BuiltFollower
{
    public Korybant() : base("Korybant", 2, FollowerType.Mortal, 2, 3,
        "Whenever you lose life on your turn, this gains +1 Attack", "Sarpedon", IconType.Blood)
    {
        inherentValue = 1;
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef onLoss = new CustomEffectDef(EffectTarget.Self);
        onLoss.ApplyInstanceAction = (def, follower, offset) =>
        {
            ChangeStatsInstance gain = new ChangeStatsInstance(def, follower, offset, 0, EffectTrigger.OnOwnerLosesLife);
            gain.Init(1, 0);
            def.EffectInstances.Add(gain);
        };
        InnateEffects.Add(onLoss);
    }
}

// The eagle eats, the liver regrows. Only from his event, never the shop. Still a draft.
public class Prometheus : DraftFollower
{
    public Prometheus() : base("Prometheus", 3, FollowerType.Divine, 2, 6,
        "Start of your turn: Lose 3 life\nEnd of your turn: Gain 3 life", "Chiron", IconType.Sundial) { }
}

// 24 Dec 2026, Stefan: heals her neighbours (the draft gained 2 life).
public class Hygieia : BuiltFollower
{
    public Hygieia() : base("Hygieia", 2, FollowerType.Divine, 1, 4,
        "End of your turn: Heal adjacent Followers to full health", "Asclepius", IconType.Sundial)
    {
        inherentValue = 2;
        AffectsAdjacent = true;
    }

    public override void DoEndOfMyTurnEffects()
    {
        base.DoEndOfMyTurnEffects();
        if (!Alive) return;
        foreach (Follower neighbour in Owner.BattleRow.GetAdjacentFollowers(this))
        {
            int missing = neighbour.MaxHealth - neighbour.CurrentHealth;
            if (neighbour.CurrentHealth > 0 && missing > 0)
                Owner.GameState.ActionHandler.AddAction(new HealAction(neighbour, this, missing));
        }
    }
}

public class BloodDebt : BuiltSpell
{
    const int life = 3;
    const int repaid = 6;

    public BloodDebt() : base("Blood Debt", 1, "Lose 3 life. At the start of your next turn, gain 6 life", "PriceOfRenewal") { }

    public override void Play(ITarget target)
    {
        base.Play(target);
        LifeCost.Pay(Owner, life);
        Owner.StartOfTurnActions.Add(new DelayedGameAction(new ChangePlayerHealthAction(Owner, Owner, repaid)));
    }
}

// ---- Pop-off pieces for Crop, Scroll and Bone (C14-C17; C13 Aeacus's Prayer was cut) ----

public class SibyllineLeaves : DraftSpell
{
    public SibyllineLeaves() : base("Sibylline Leaves", 1, "Add 3 Heralds to your hand", "Scry", () => new Herald()) { }
}

public class Echo : DraftSpell
{
    public Echo() : base("Echo", 0,
        "Add a copy of the last spell you cast this turn (not an Echo) to your hand. It costs 0 Gold", "Reflection") { }
}

// The arrows of Iliad book 1.
public class ApollosPlague : DraftSpell
{
    public ApollosPlague() : base("Apollo's Plague", 2,
        "Deal 1 damage to all Followers. Repeat while any Follower died", "CreateFilth") { }
}

public class PyreOfPatroclus : DraftSpell
{
    public PyreOfPatroclus() : base("Pyre of Patroclus", 1,
        "Sacrifice all your Followers with 2 or less Attack. Draw a card for each", "FirstFlame") { }
}

// ---- Discard (C23, C32) ----

// Built. With Hecate Minor she can refill the hand she watched go.
public class SibylOfCumae : BuiltFollower
{
    /// <summary>Its "5 times a turn"; on the card so state copies keep it.</summary>
    public PerTurnCap Cap;

    public SibylOfCumae() : base("Sibyl of Cumae", 2, FollowerType.Mortal, 1, 4,
        "When you discard a card, draw a card (5 times a turn)", "OracleOfDelphi", IconType.Star)
    {
        inherentValue = 2;
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef onDiscard = new CustomEffectDef(EffectTarget.Self);
        onDiscard.ApplyInstanceAction = (def, follower, offset) =>
        {
            SibylInstance draw = new SibylInstance(def, follower, offset, 0, EffectTrigger.OnOwnerDiscards);
            draw.Init(1);
            def.EffectInstances.Add(draw);
        };
        InnateEffects.Add(onDiscard);
    }
}

public class SibylInstance : DrawCardsInstance
{
    public SibylInstance(FollowerEffect def, Follower affectedFollower, int offsetFromOwner = 0, int effectNum = 0,
        EffectTrigger effectTrigger = EffectTrigger.None) : base(def, affectedFollower, offsetFromOwner, effectNum, effectTrigger) { }

    public override void Trigger(ITarget target = null, int amount = 0)
    {
        if (!(AffectedFollower is SibylOfCumae sibyl) || !sibyl.Alive) return;
        if (!sibyl.Cap.TryUse(sibyl.Owner.GameState)) return;
        base.Trigger(target, amount);
    }
}

// She unpicked her weaving every night to keep the suitors waiting. Her suitors are Peltasts. Built.
public class Penelope : BuiltFollower
{
    /// <summary>Its "5 times a turn"; on the card so state copies keep it.</summary>
    public PerTurnCap Cap;

    public Penelope() : base("Penelope", 2, FollowerType.Mortal, 1, 4,
        "When you discard a card, summon a 1/1 Peltast (5 times a turn)", "Reverie", IconType.Star, null,
        () => new Peltast())
    {
        inherentValue = 2;
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef onDiscard = new CustomEffectDef(EffectTarget.Self);
        onDiscard.ApplyInstanceAction = (def, follower, offset) =>
            def.EffectInstances.Add(new PenelopeInstance(def, follower, offset, 0, EffectTrigger.OnOwnerDiscards));
        InnateEffects.Add(onDiscard);
    }
}

public class PenelopeInstance : SummonPeltastInstance
{
    public PenelopeInstance(FollowerEffect def, Follower affectedFollower, int offsetFromOwner = 0, int effectNum = 0,
        EffectTrigger effectTrigger = EffectTrigger.None) : base(def, affectedFollower, offsetFromOwner, effectNum, effectTrigger)
    {
        SummonPositionOffset = 1;
    }

    public override void Trigger(ITarget target = null, int amount = 0)
    {
        if (!(AffectedFollower is Penelope penelope) || !penelope.Alive) return;
        if (!penelope.Cap.TryUse(penelope.Owner.GameState)) return;
        base.Trigger(target, amount);
    }
}

// ---- Ripens (C24-C26): better for each turn it stays in your hand ----

public class AgedWine : DraftSpell
{
    public AgedWine() : base("Aged Wine", 0, "Gain 1 Gold\nRipens: +1 Gold", "MacabreFestivities") { }
}

// Persephone ate its seeds in the underworld, and that bound her to it.
public class Pomegranate : DraftSpell
{
    public Pomegranate() : base("Pomegranate", 0, "Summon a Doomed\nRipens: one more Doomed", "Restoration",
        () => new Doomed()) { }
}

public class SealedProphecy : DraftSpell
{
    public SealedProphecy() : base("Sealed Prophecy", 1, "Draw a card\nRipens: +1 card", "PropheticDraught") { }
}

// ---- Banking (C27) ----

// The storage jar; Pandora's "box" was one. Fills evenly: one of each kind in turn, skipping kinds you've run out of.
public class Pithos : DraftFollower
{
    public Pithos() : base("Pithos", 1, FollowerType.Object, 0, 4,
        "Immobile\nEnd of your turn: Store your unspent offerings, evenly, up to 8\nOn Death: Whoever's turn it is gains them",
        "TrojanHorse", IconType.Sundial, new[] { StaticEffect.Immobile }) { }
}

// ---- Tokens and companions the drafts name ----

public class Hound : DraftFollower
{
    public Hound() : base("Hound", 0, FollowerType.Beast, 1, 1, "Sprint", "Boar", IconType.Bolt,
        new[] { StaticEffect.Sprint }) { }
}

// Ares's sons, Fear and Terror (blessing B10).
public class Phobos : DraftFollower
{
    public Phobos() : base("Phobos", 0, FollowerType.Divine, 2, 1, "Sprint\nOn Death: Your opponent loses 2 life", "Fury",
        IconType.Skull, new[] { StaticEffect.Sprint }) { }
}

public class Deimos : DraftFollower
{
    public Deimos() : base("Deimos", 0, FollowerType.Divine, 2, 1, "Sprint\nOn Death: Your opponent loses 2 life", "Erinyes",
        IconType.Skull, new[] { StaticEffect.Sprint }) { }
}

// Hephaestus's bronze giant (blessing B28).
public class Talos : DraftFollower
{
    public Talos() : base("Talos", 0, FollowerType.Object, 2, 6, "Taunt\nWhen you cast a spell on Talos, it gains +2 Attack",
        "Cyclops", IconType.Scroll, new[] { StaticEffect.Taunt }) { }
}

// Hestia's companion (blessing B35).
// Built (token for B35). Its count is a plain int on the card, so the AI's copies (MemberwiseClone) carry it.
public class TheHearth : BuiltFollower
{
    /// <summary>Your turns it has seen start; each start of your turn adds one, then gains that much Crop (1, 2, 3...).</summary>
    public int TurnsAlive;

    public TheHearth() : base("The Hearth", 0, FollowerType.Object, 0, 6,
        "Immobile\nStart of your turn: Gain 1 Crop for each turn this has stayed alive", "Corridor", IconType.Sundial,
        new[] { StaticEffect.Immobile }) { }

    public override void DoStartOfMyTurnEffects()
    {
        base.DoStartOfMyTurnEffects();
        if (!Alive) return;
        TurnsAlive++;
        Owner.GameState.ActionHandler.AddAction(new CreateOfferingAction(Owner, OfferingType.Crop, TurnsAlive, ID, Owner.ITargetID));
    }
}

// Actaeon, turned into a stag by Artemis and torn apart by his own hounds (blessing B43).
public class ActaeonsStag : DraftFollower
{
    public ActaeonsStag() : base("Actaeon's Stag", 0, FollowerType.Beast, 0, 4, "On Death: Summon three 1/1 Hounds with Sprint",
        "GoldenHind", IconType.Skull, null, () => new Hound()) { }
}

// Aphrodite's companion (blessing B13).
// Built (token for B13).
public class Eros : BuiltFollower
{
    public Eros() : base("Eros", 0, FollowerType.Divine, 1, 1, "Archer", "Icarus", IconType.Bow,
        new[] { StaticEffect.RangedAttacker }) { }
}

// Cassiopeia's punishment (anathema T14): every fight starts with Cetus on the enemy's side.
public class Cetus : DraftFollower
{
    public Cetus() : base("Cetus", 0, FollowerType.Monster, 3, 5, "", "Charybdis") { }
}

// The Boulder (Sisyphus's anathema, T1) is built: Hubris/Rewards/RewardActions.cs.

// ---- Third pass (§17, C35-C39): Crop and Bone made on triggers, and the Doomed token ----

// Stefan's token, built: it enters (Crop) and dies at once (Bone), setting off enter and death effects without keeping
// a place. Its On Enter queues its own death, so "when a follower enters" effects see it first.
public class Doomed : BuiltFollower
{
    public Doomed() : base("Doomed", 0, FollowerType.Mortal, 0, 0, "Dies as it enters", "Ataphoi", IconType.Skull) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef dies = new CustomEffectDef(EffectTarget.Self);
        dies.ApplyInstanceAction = (def, follower, offset) =>
            def.EffectInstances.Add(new DiesOnEnterInstance(def, follower, offset, 0, EffectTrigger.OnEnter));
        InnateEffects.Add(dies);
    }

    /// <summary>Summons a Doomed at the end of a player's row (it fails quietly if the row is full).</summary>
    public static void Summon(Player owner, StaticPlayerEffect source = null)
    {
        Doomed doomed = new Doomed();
        doomed.Init(owner);
        SummonFollowerAction summon = new SummonFollowerAction(doomed);
        summon.SourceEffect = source;
        owner.GameState.ActionHandler.AddAction(summon);
    }
}

/// <summary>Doomed's On Enter: it dies.</summary>
public class DiesOnEnterInstance : TriggeredFollowerEffectInstance
{
    public DiesOnEnterInstance(FollowerEffect def, Follower affectedFollower, int offsetFromOwner = 0, int effectNum = 0,
        EffectTrigger effectTrigger = EffectTrigger.None) : base(def, affectedFollower, offsetFromOwner, effectNum, effectTrigger) { }

    public override void Trigger(ITarget target = null, int amount = 0)
    {
        AffectedFollower.Owner.GameState.ActionHandler.AddAction(new KillFollowerAction(AffectedFollower, AffectedFollower));
    }
}

// Killed, mourned, back every spring.
public class Adonis : DraftFollower
{
    public Adonis() : base("Adonis", 2, FollowerType.Mortal, 1, 3,
        "When another of your Followers dies on your turn, summon a 1/1 Peltast (5 times a turn)", "Podalirius",
        IconType.Skull, null, () => new Peltast()) { }
}

// The Fate who cuts the thread. Built.
public class Atropos : BuiltFollower
{
    /// <summary>Its "5 times a turn"; on the card so state copies keep it.</summary>
    public PerTurnCap Cap;

    public Atropos() : base("Atropos", 2, FollowerType.Divine, 1, 4,
        "When you cast a spell, summon a Doomed (5 times a turn)", "Melpomene", IconType.Scroll, null,
        () => new Doomed()) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef onSpell = new CustomEffectDef(EffectTarget.Self);
        onSpell.ApplyInstanceAction = (def, follower, offset) =>
            def.EffectInstances.Add(new AtroposInstance(def, follower, offset, 0, EffectTrigger.OnAnySpellCast));
        InnateEffects.Add(onSpell);
    }
}

public class AtroposInstance : TriggeredFollowerEffectInstance
{
    public AtroposInstance(FollowerEffect def, Follower affectedFollower, int offsetFromOwner = 0, int effectNum = 0,
        EffectTrigger effectTrigger = EffectTrigger.None) : base(def, affectedFollower, offsetFromOwner, effectNum, effectTrigger) { }

    public override void Trigger(ITarget target = null, int amount = 0)
    {
        if (!(AffectedFollower is Atropos atropos) || !atropos.Alive) return;
        if (!atropos.Cap.TryUse(atropos.Owner.GameState)) return;
        Doomed.Summon(atropos.Owner);
    }
}

// He sowed the dragon's teeth. Built.
public class Cadmus : BuiltFollower
{
    /// <summary>Its "5 times a turn"; on the card so state copies keep it.</summary>
    public PerTurnCap Cap;

    public Cadmus() : base("Cadmus", 2, FollowerType.Mortal, 1, 4,
        "When you lose life on your turn, summon an Ekdromos (5 times a turn)", "Menelaus", IconType.Star, null,
        () => new Ekdromos())
    {
        inherentValue = 2;
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef onLoss = new CustomEffectDef(EffectTarget.Self);
        onLoss.ApplyInstanceAction = (def, follower, offset) =>
            def.EffectInstances.Add(new CadmusInstance(def, follower, offset, 0, EffectTrigger.OnOwnerLosesLife));
        InnateEffects.Add(onLoss);
    }
}

public class CadmusInstance : SummonFollowerInstance
{
    public CadmusInstance(FollowerEffect def, Follower affectedFollower, int offsetFromOwner = 0, int effectNum = 0,
        EffectTrigger effectTrigger = EffectTrigger.None) : base(def, affectedFollower, offsetFromOwner, effectNum, effectTrigger)
    {
        Init(typeof(Ekdromos), 1);
    }

    public override void Trigger(ITarget target = null, int amount = 0)
    {
        if (!(AffectedFollower is Cadmus cadmus) || !cadmus.Alive) return;
        if (!cadmus.Cap.TryUse(cadmus.Owner.GameState)) return;
        base.Trigger(target, amount);
    }
}

// Doom itself, a son of Night.
public class Moros : DraftFollower
{
    public Moros() : base("Moros", 2, FollowerType.Divine, 1, 4,
        "When your opponent loses life on your turn, summon a Doomed (5 times a turn)", "Charon", IconType.Skull, null,
        () => new Doomed()) { }
}

// The common grave of the war dead. Dragon Teeth's twin. Built.
public class Polyandrion : BuiltSpell
{
    public Polyandrion() : base("Polyandrion", 1, "Summon 3 Doomed", "RiverStyx", () => new Doomed()) { }

    public override void Play(ITarget target)
    {
        base.Play(target);
        for (int i = 0; i < 3; i++)
            Doomed.Summon(Owner);
    }
}
