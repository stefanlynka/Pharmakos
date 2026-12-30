using System.Collections.Generic;

// New cards from the Hubris design pass (Docs/Design/HubrisContent.md §9), and the tokens and companions the drafts
// name. All built (24 Dec 2026).

// ---- Turn-trigger doublers (C30, C31, C33, C34): each makes one timing happen one more time. They stack ----
// Built. OneMoreTime counts them live from the row; Player.StartTurn / DoEndOfTurnActions, Follower.ApplyOnEnterEffects
// and Player.FollowerDied repeat.

public class Eosphorus : BuiltFollower, IRareCard
{
    public Eosphorus() : base("Eosphorus", 2, FollowerType.Divine, 1, 3,
        "Your start-of-turn effects happen one more time", "Helios", IconType.Sundial)
    {
        inherentValue = Triptolemus.MultiplierValue;
    }
}

public class Hesperus : BuiltFollower, IRareCard
{
    public Hesperus() : base("Hesperus", 2, FollowerType.Divine, 1, 3,
        "Your end-of-turn effects happen one more time", "Endymion", IconType.Sundial)
    {
        inherentValue = Triptolemus.MultiplierValue;
    }
}

// Goddess of childbirth: everything that enters happens twice.
public class Eileithyia : BuiltFollower, IRareCard
{
    public Eileithyia() : base("Eileithyia", 2, FollowerType.Divine, 1, 3,
        "Your On Enter effects happen one more time", "Atalanta", IconType.Horn)
    {
        inherentValue = Triptolemus.MultiplierValue;
    }
}

public class Persephone : BuiltFollower, IRareCard
{
    public Persephone() : base("Persephone", 2, FollowerType.Divine, 1, 3,
        "Your On Death effects happen one more time", "Phantasma", IconType.Skull)
    {
        inherentValue = Triptolemus.MultiplierValue;
    }
}

// ---- Multipliers (C10-C12): built. OneMore.Extra counts them live from the row ----

public class Triptolemus : BuiltFollower, IOneMoreOffering
{
    public OfferingType OneMoreOf => OfferingType.Crop;

    public Triptolemus() : base("Triptolemus", 2, FollowerType.Mortal, 1, 3,
        "Followers that enter on your turn make one more Crop", "Chariot", IconType.Star)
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

// ---- Health as a cost (C1-C8, C29): built ----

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

// The eagle eats, the liver regrows. Only from his event, never the shop.
public class Prometheus : BuiltFollower
{
    const int life = 3;

    public Prometheus() : base("Prometheus", 3, FollowerType.Divine, 2, 6,
        "Start of your turn: Lose 3 life\nEnd of your turn: Gain 3 life", "Chiron", IconType.Sundial)
    {
        inherentValue = 2;
    }

    public override void DoStartOfMyTurnEffects()
    {
        base.DoStartOfMyTurnEffects();
        if (Alive) LifeCost.Pay(Owner, life);
    }

    public override void DoEndOfMyTurnEffects()
    {
        base.DoEndOfMyTurnEffects();
        if (Alive) LifeCost.Heal(Owner, life);
    }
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

public class SibyllineLeaves : BuiltSpell
{
    public SibyllineLeaves() : base("Sibylline Leaves", 1, "Gain 3 Heralds", "Scry", () => new Herald()) { }

    public override void Play(ITarget target)
    {
        base.Play(target);
        for (int i = 0; i < 3; i++)
        {
            Herald herald = new Herald();
            herald.Init(Owner);
            Owner.GameState.ActionHandler.AddAction(new AddCardCopyToHandAction(herald));
        }
    }
}

public class Echo : BuiltSpell
{
    const string Rule = "Gain a free copy of the last spell you cast this turn (not an Echo)";

    public Echo() : base("Echo", 0, Rule, "Reflection") { }

    static System.Type LastSpell(Player player)
    {
        for (int i = player.SpellsCastThisTurn.Count - 1; i >= 0; i--)
            if (player.SpellsCastThisTurn[i] != typeof(Echo)) return player.SpellsCastThisTurn[i];
        return null;
    }

    public override void Play(ITarget target)
    {
        System.Type last = LastSpell(Owner);
        base.Play(target);
        if (last == null) return;
        Spell copy = (Spell)System.Activator.CreateInstance(last);
        copy.Costs = HubrisContent.GoldCost(0);
        copy.Init(Owner);
        Owner.GameState.ActionHandler.AddAction(new AddCardCopyToHandAction(copy));
    }

    // In a fight, on your turn, it names what it would copy.
    public override string GetText()
    {
        if (Owner == null || !Owner.IsHuman || !Owner.IsMyTurn) return Text;
        System.Type last = LastSpell(Owner);
        return last == null ? Text : Text + " (" + ((Spell)System.Activator.CreateInstance(last)).GetName() + ")";
    }
}

// The arrows of Iliad book 1.
public class ApollosPlague : BuiltSpell
{
    public ApollosPlague() : base("Apollo's Plague", 2,
        "Deal 1 damage to all Followers. Repeat while any Follower died", "CreateFilth") { }

    public override void Play(ITarget target)
    {
        base.Play(target);
        Owner.GameState.ActionHandler.AddAction(new PlagueAction(Owner));
    }
}

/// <summary>
/// Apollo's Plague: a wave of 1 damage to every follower, then again if the wave killed any (deaths its deaths set off
/// count too). It waits behind the damage it queued until no follower is dying before it decides.
/// </summary>
public class PlagueAction : GameAction
{
    const int MaxWaves = 30; // a loop of deaths and summons must end somewhere

    Player owner;
    int wave;
    int deathsBefore = -1;
    int waited;

    public PlagueAction(Player owner)
    {
        this.owner = owner;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        PlagueAction copy = (PlagueAction)MemberwiseClone();
        copy.owner = newOwner.GameState.GetTargetByID<Player>(owner.GetID());
        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        GameState state = owner.GameState;
        List<Follower> all = ITarget.GetAllFollowers(owner);

        if (wave > 0)
        {
            if (waited < 40 && all.Exists(f => !f.Alive || (f.CurrentHealth <= 0 && !f.HasStaticEffect(StaticEffect.Protected))))
            {
                waited++;
                state.ActionHandler.AddAction(this);
                return;
            }
            if (state.FollowerDeathsThisTurn == deathsBefore || wave >= MaxWaves) return;
        }

        wave++;
        waited = 0;
        deathsBefore = state.FollowerDeathsThisTurn;
        foreach (Follower follower in all)
            state.ActionHandler.AddAction(new DealDamageAction(owner, follower, 1) { FromSpell = FromSpell });
        state.ActionHandler.AddAction(this);
        base.Execute(simulated);
    }
}

public class PyreOfPatroclus : BuiltSpell
{
    const int maxAttack = 2;

    public PyreOfPatroclus() : base("Pyre of Patroclus", 1,
        "Sacrifice all your Followers with 2 or less Attack. Draw a card for each", "FirstFlame") { }

    public override void Play(ITarget target)
    {
        base.Play(target);
        List<Follower> burned = Owner.BattleRow.Followers.FindAll(f => f.Alive && f.GetCurrentAttack() <= maxAttack);
        foreach (Follower follower in burned)
            Owner.GameState.ActionHandler.AddAction(new KillFollowerAction(Owner, follower, true));
        if (burned.Count > 0)
            Owner.GameState.ActionHandler.AddAction(new DrawCardAction(Owner, Owner, burned.Count));
    }
}

// ---- Discard (C23, C32) ----

// Built. With Hecate Minor she can refill the hand she watched go.
public class SibylOfCumae : BuiltFollower
{
    /// <summary>Its "5x each turn"; on the card so state copies keep it.</summary>
    public PerTurnCap Cap;
    public override string GetText() => Cap.TextOf(this);

    public SibylOfCumae() : base("Sibyl of Cumae", 2, FollowerType.Mortal, 1, 4,
        "When you discard a card, draw a card (5x per turn)", "OracleOfDelphi", IconType.Star)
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
    /// <summary>Its "5x each turn"; on the card so state copies keep it.</summary>
    public PerTurnCap Cap;
    public override string GetText() => Cap.TextOf(this);

    public Penelope() : base("Penelope", 2, FollowerType.Mortal, 1, 4,
        "When you discard a card, summon a 1/1 Peltast (5x per turn)", "Reverie", IconType.Star, null,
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

/// <summary>A spell with the Ripens keyword: <see cref="Ripeness"/> goes up as each of your turns ends with it in hand. Its text keeps up.</summary>
public abstract class RipeningSpell : BuiltSpell, IRipens
{
    /// <summary>Turns ripened; a plain int, so the AI's copies carry it. A card back in the deck starts over.</summary>
    public int Ripeness;

    protected RipeningSpell(string name, int gold, string text, string art, params System.Func<Card>[] references)
        : base(name, gold, text, art, references) { }

    public void Ripen() => Ripeness++;
    public override int StateKey => Ripeness;
    protected int Amount => 1 + Ripeness;
    protected abstract string TextFor(int amount);
    public override string GetText() => Ripeness == 0 ? Text : TextFor(Amount);
}

public class AgedWine : RipeningSpell
{
    public AgedWine() : base("Aged Wine", 0, "Gain 1 Gold\nRipens: +1 Gold", "MacabreFestivities") { }

    protected override string TextFor(int amount) => "Gain " + amount + " Gold\nRipens: +1 Gold";

    public override void Play(ITarget target)
    {
        base.Play(target);
        Owner.GameState.ActionHandler.AddAction(new CreateOfferingAction(Owner, OfferingType.Gold, Amount, Owner.ITargetID, Owner.ITargetID));
    }
}

// Persephone ate its seeds in the underworld, and that bound her to it.
public class Pomegranate : RipeningSpell
{
    public Pomegranate() : base("Pomegranate", 0, "Summon a Doomed\nRipens: one more Doomed", "Restoration",
        () => new Doomed()) { }

    protected override string TextFor(int amount) => "Summon " + amount + " Doomed\nRipens: one more Doomed";

    public override void Play(ITarget target)
    {
        base.Play(target);
        for (int i = 0; i < Amount; i++) Doomed.Summon(Owner);
    }
}

public class SealedProphecy : RipeningSpell
{
    public SealedProphecy() : base("Sealed Prophecy", 1, "Draw a card\nRipens: +1 card", "PropheticDraught") { }

    protected override string TextFor(int amount) => "Draw " + amount + " cards\nRipens: +1 card";

    public override void Play(ITarget target)
    {
        base.Play(target);
        Owner.GameState.ActionHandler.AddAction(new DrawCardAction(Owner, Owner, Amount));
    }
}

// ---- Banking (C27) ----

// The storage jar; Pandora's "box" was one. Fills evenly: one of each kind in turn, skipping kinds you've run out of.
public class Pithos : BuiltFollower
{
    public const int Capacity = 8;
    static readonly OfferingType[] kinds = { OfferingType.Blood, OfferingType.Bone, OfferingType.Crop, OfferingType.Scroll };

    // Plain ints, so the AI's copies (MemberwiseClone) carry them.
    int blood, bone, crop, scroll;

    public Pithos() : base("Pithos", 1, FollowerType.Object, 0, 4,
        "Immobile\nEnd of your turn: Store your unspent offerings, up to 8\nOn Death: You gain them",
        "TrojanHorse", IconType.Sundial, new[] { StaticEffect.Immobile })
    {
        inherentValue = 1;
    }

    public int Stored => blood + bone + crop + scroll;
    public override int StateKey => blood + 10 * bone + 100 * crop + 1000 * scroll;

    public int Holds(OfferingType type)
    {
        switch (type)
        {
            case OfferingType.Blood: return blood;
            case OfferingType.Bone: return bone;
            case OfferingType.Crop: return crop;
            case OfferingType.Scroll: return scroll;
            default: return 0;
        }
    }

    void Store(OfferingType type)
    {
        switch (type)
        {
            case OfferingType.Blood: blood++; break;
            case OfferingType.Bone: bone++; break;
            case OfferingType.Crop: crop++; break;
            case OfferingType.Scroll: scroll++; break;
        }
    }

    /// <summary>Player.DoEndOfTurnActions, before unspent offerings are lost: one of each kind in turn, skipping kinds that have run out.</summary>
    public void StoreUnspent()
    {
        if (!Alive || CurrentHealth <= 0) return;
        bool took = true;
        while (took && Stored < Capacity)
        {
            took = false;
            foreach (OfferingType type in kinds)
            {
                if (Stored >= Capacity || Owner.Offerings[type] <= 0) continue;
                Owner.Offerings[type]--;
                Store(type);
                took = true;
            }
        }
    }

    public override string GetText()
    {
        if (Stored == 0) return Text;
        List<string> held = new List<string>();
        foreach (OfferingType type in kinds)
            if (Holds(type) > 0) held.Add(Holds(type) + " " + type);
        // In place of the storing rule, not under it: the full text and a count don't fit the card.
        return "Immobile\nHolds " + string.Join(", ", held) + " (up to " + Capacity + ")\nOn Death: You gain them";
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef breaks = new CustomEffectDef(EffectTarget.Self);
        breaks.ApplyInstanceAction = (def, follower, offset) =>
            def.EffectInstances.Add(new PithosBreaksInstance(def, follower, offset, 0, EffectTrigger.OnDeath));
        InnateEffects.Add(breaks);
    }

    /// <summary>What it held goes to whoever's turn it is.</summary>
    public class PithosBreaksInstance : TriggeredFollowerEffectInstance
    {
        public PithosBreaksInstance(FollowerEffect def, Follower affectedFollower, int offsetFromOwner = 0, int effectNum = 0,
            EffectTrigger effectTrigger = EffectTrigger.None) : base(def, affectedFollower, offsetFromOwner, effectNum, effectTrigger) { }

        public override void Trigger(ITarget target = null, int amount = 0)
        {
            if (!(AffectedFollower is Pithos pithos)) return;
            GameState state = pithos.Owner.GameState;
            foreach (OfferingType type in kinds)
                if (pithos.Holds(type) > 0)
                    state.ActionHandler.AddAction(new CreateOfferingAction(state.Human, type, pithos.Holds(type), pithos.ID, state.Human.ITargetID));
        }
    }
}

// ---- Tokens and companions the drafts name ----

public class Hound : BuiltFollower
{
    public Hound() : base("Hound", 0, FollowerType.Beast, 1, 1, "Sprint", "Boar", IconType.Bolt,
        new[] { StaticEffect.Sprint }) { }
}

// Ares's sons, Fear and Terror (blessing B10).
public class Phobos : BuiltFollower
{
    public Phobos() : base("Phobos", 1, FollowerType.Divine, 2, 1, "Sprint\nOn Death: Your opponent loses 2 life", "Fury",
        IconType.Skull, new[] { StaticEffect.Sprint }) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef terror = new CustomEffectDef(EffectTarget.Self);
        terror.ApplyInstanceAction = (def, follower, offset) =>
        {
            ChangePlayerHealthInstance loss = new ChangePlayerHealthInstance(def, follower, offset, 0, EffectTrigger.OnDeath);
            loss.Init(-2, targetOwner: false);
            def.EffectInstances.Add(loss);
        };
        InnateEffects.Add(terror);
    }
}

public class Deimos : BuiltFollower
{
    public Deimos() : base("Deimos", 1, FollowerType.Divine, 2, 1, "Sprint\nOn Death: Your opponent loses 2 life", "Erinyes",
        IconType.Skull, new[] { StaticEffect.Sprint }) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef terror = new CustomEffectDef(EffectTarget.Self);
        terror.ApplyInstanceAction = (def, follower, offset) =>
        {
            ChangePlayerHealthInstance loss = new ChangePlayerHealthInstance(def, follower, offset, 0, EffectTrigger.OnDeath);
            loss.Init(-2, targetOwner: false);
            def.EffectInstances.Add(loss);
        };
        InnateEffects.Add(terror);
    }
}

// Hephaestus's bronze giant (blessing B28).
public class Talos : BuiltFollower
{
    public Talos() : base("Talos", 0, FollowerType.Object, 2, 6, "Taunt\nWhen you cast a spell on Talos, it gains +2 Attack",
        "Cyclops", IconType.Scroll, new[] { StaticEffect.Taunt }) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef forged = new CustomEffectDef(EffectTarget.Self);
        forged.ApplyInstanceAction = (def, follower, offset) =>
        {
            TalosInstance gain = new TalosInstance(def, follower, offset, 0, EffectTrigger.OnTargeted);
            gain.Init(2, 0);
            def.EffectInstances.Add(gain);
        };
        InnateEffects.Add(forged);
    }

    /// <summary>Your spells only: On Targeted fires for either side's.</summary>
    public class TalosInstance : ChangeStatsInstance
    {
        public TalosInstance(FollowerEffect def, Follower affectedFollower, int offsetFromOwner = 0, int effectNum = 0,
            EffectTrigger effectTrigger = EffectTrigger.None) : base(def, affectedFollower, offsetFromOwner, effectNum, effectTrigger) { }

        public override void Trigger(ITarget target = null, int amount = 0)
        {
            if (AffectedFollower.Owner.IsMyTurn) base.Trigger(target, amount);
        }
    }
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
public class ActaeonsStag : BuiltFollower
{
    public ActaeonsStag() : base("Actaeon's Stag", 0, FollowerType.Beast, 0, 4, "On Death: Summon three 1/1 Hounds with Sprint",
        "GoldenHind", IconType.Skull, null, () => new Hound()) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        for (int i = 0; i < 3; i++)
        {
            CustomEffectDef pack = new CustomEffectDef(EffectTarget.Self);
            pack.ApplyInstanceAction = (def, follower, offset) =>
            {
                SummonFollowerInstance hound = new SummonFollowerInstance(def, follower, offset, 0, EffectTrigger.OnDeath);
                hound.Init(typeof(Hound));
                def.EffectInstances.Add(hound);
            };
            InnateEffects.Add(pack);
        }
    }
}

// Aphrodite's companion (blessing B13).
// Built (token for B13).
public class Eros : BuiltFollower
{
    public Eros() : base("Eros", 0, FollowerType.Divine, 1, 1, "Archer", "Icarus", IconType.Bow,
        new[] { StaticEffect.RangedAttacker }) { }
}

// Cassiopeia's punishment (anathema T14): every fight starts with Cetus on the enemy's side.
public class Cetus : BuiltFollower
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
public class Adonis : BuiltFollower
{
    /// <summary>Its "5x each turn"; on the card so state copies keep it.</summary>
    public PerTurnCap Cap;
    public override string GetText() => Cap.TextOf(this);

    public Adonis() : base("Adonis", 2, FollowerType.Mortal, 1, 3,
        "When another of your Followers dies on your turn, summon a 1/1 Peltast (5x per turn)", "Podalirius",
        IconType.Skull, null, () => new Peltast())
    {
        inherentValue = 2;
    }

    public override int StateKey => Owner != null ? Cap.UsedThisTurn(Owner.GameState) : 0;

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef onDeath = new CustomEffectDef(EffectTarget.Self);
        onDeath.ApplyInstanceAction = (def, follower, offset) =>
            def.EffectInstances.Add(new AdonisInstance(def, follower, offset, 0, EffectTrigger.OnAnyFollowerDeath) { IgnoreOwnDeath = true });
        InnateEffects.Add(onDeath);
    }
}

public class AdonisInstance : SummonPeltastInstance
{
    public AdonisInstance(FollowerEffect def, Follower affectedFollower, int offsetFromOwner = 0, int effectNum = 0,
        EffectTrigger effectTrigger = EffectTrigger.None) : base(def, affectedFollower, offsetFromOwner, effectNum, effectTrigger)
    {
        SummonPositionOffset = 1;
    }

    public override void Trigger(ITarget target = null, int amount = 0)
    {
        if (!(AffectedFollower is Adonis adonis) || !adonis.Alive || !adonis.Owner.IsMyTurn) return;
        if (!(target is Follower dead) || dead.Owner != adonis.Owner) return;
        if (!adonis.Cap.TryUse(adonis.Owner.GameState)) return;
        base.Trigger(target, amount);
    }
}

// The Fate who cuts the thread. Built.
public class Atropos : BuiltFollower
{
    /// <summary>Its "5x each turn"; on the card so state copies keep it.</summary>
    public PerTurnCap Cap;
    public override string GetText() => Cap.TextOf(this);

    public Atropos() : base("Atropos", 2, FollowerType.Divine, 1, 4,
        "When you cast a spell, summon a Doomed (5x per turn)", "Melpomene", IconType.Scroll, null,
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
    /// <summary>Its "5x each turn"; on the card so state copies keep it.</summary>
    public PerTurnCap Cap;
    public override string GetText() => Cap.TextOf(this);

    public Cadmus() : base("Cadmus", 2, FollowerType.Mortal, 1, 4,
        "When you lose life on your turn, summon an Ekdromos (5x per turn)", "Menelaus", IconType.Star, null,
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
public class Moros : BuiltFollower
{
    /// <summary>Its "5x each turn"; on the card so state copies keep it.</summary>
    public PerTurnCap Cap;
    public override string GetText() => Cap.TextOf(this);

    public Moros() : base("Moros", 2, FollowerType.Divine, 1, 4,
        "When your opponent loses life on your turn, summon a Doomed (5x per turn)", "Charon", IconType.Skull, null,
        () => new Doomed())
    {
        inherentValue = 2;
    }

    public override int StateKey => Owner != null ? Cap.UsedThisTurn(Owner.GameState) : 0;

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef onLoss = new CustomEffectDef(EffectTarget.Self);
        onLoss.ApplyInstanceAction = (def, follower, offset) =>
            def.EffectInstances.Add(new MorosInstance(def, follower, offset, 0, EffectTrigger.OnOpponentLosesLife));
        InnateEffects.Add(onLoss);
    }
}

public class MorosInstance : TriggeredFollowerEffectInstance
{
    public MorosInstance(FollowerEffect def, Follower affectedFollower, int offsetFromOwner = 0, int effectNum = 0,
        EffectTrigger effectTrigger = EffectTrigger.None) : base(def, affectedFollower, offsetFromOwner, effectNum, effectTrigger) { }

    public override void Trigger(ITarget target = null, int amount = 0)
    {
        if (!(AffectedFollower is Moros moros) || !moros.Alive) return;
        if (!moros.Cap.TryUse(moros.Owner.GameState)) return;
        Doomed.Summon(moros.Owner);
    }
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
