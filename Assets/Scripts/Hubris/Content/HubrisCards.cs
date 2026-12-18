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

// ---- Health as a cost (C1-C8, C29) ----

public class BloodOath : DraftSpell
{
    public BloodOath() : base("Blood Oath", 0, "Lose 2 life. Draw a card", "StygianPact") { }
}

// The sacrificial knife.
public class Machaira : DraftSpell
{
    public Machaira() : base("Machaira", 0, "Lose 2 life. Deal 3 damage to a Follower", "Vengeance") { }
}

// Odysseus's blood-filled trench, where the shades came to drink.
public class Nekyia : DraftSpell
{
    public Nekyia() : base("Nekyia", 1, "Lose 3 life. Summon two Shades", "Haunt", () => new Shade()) { }
}

public class Ichor : DraftSpell
{
    public Ichor() : base("Ichor", 1, "Lose 4 life. Give a Follower +3/+3", "LastingGift") { }
}

public class Strix : DraftFollower
{
    public Strix() : base("Strix", 1, FollowerType.Monster, 2, 2,
        "Start of your turn: Lose 1 life and this gains +1/+1", "Siren", IconType.Sundial) { }
}

public class Korybant : DraftFollower
{
    public Korybant() : base("Korybant", 2, FollowerType.Mortal, 2, 3,
        "Whenever you lose life on your turn, this gains +1 Attack", "Sarpedon", IconType.Blood) { }
}

// The eagle eats, the liver regrows. Only from his event, never the shop.
public class Prometheus : DraftFollower
{
    public Prometheus() : base("Prometheus", 3, FollowerType.Divine, 2, 6,
        "Start of your turn: Lose 3 life\nEnd of your turn: Gain 3 life", "Chiron", IconType.Sundial) { }
}

public class Hygieia : DraftFollower
{
    public Hygieia() : base("Hygieia", 2, FollowerType.Divine, 1, 4,
        "Start of your turn: Gain 2 life", "Asclepius", IconType.Sundial) { }
}

public class BloodDebt : DraftSpell
{
    public BloodDebt() : base("Blood Debt", 1, "Lose 3 life. At the start of your next turn, gain 6 life", "PriceOfRenewal") { }
}

// ---- Pop-off pieces for Crop, Scroll and Bone (C13-C17) ----

// Zeus turned ants into the Myrmidons.
public class AeacussPrayer : DraftSpell
{
    public AeacussPrayer() : base("Aeacus's Prayer", 1, "Summon a 1/1 Peltast for each Follower you have", "DragonTeeth",
        () => new Peltast()) { }
}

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

public class SibylOfCumae : DraftFollower
{
    public SibylOfCumae() : base("Sibyl of Cumae", 2, FollowerType.Mortal, 1, 4,
        "When you discard a card, draw a card (3 times a turn)", "OracleOfDelphi", IconType.Star) { }
}

// She unpicked her weaving every night to keep the suitors waiting. Her suitors are Peltasts.
public class Penelope : DraftFollower
{
    public Penelope() : base("Penelope", 2, FollowerType.Mortal, 1, 4,
        "When you discard a card, summon a 1/1 Peltast (3 times a turn)", "Reverie", IconType.Star, null,
        () => new Peltast()) { }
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
        "When another of your Followers dies on your turn, summon a 1/1 Peltast (3 times a turn)", "Podalirius",
        IconType.Skull, null, () => new Peltast()) { }
}

// The Fate who cuts the thread. Built.
public class Atropos : BuiltFollower
{
    /// <summary>Its "3 times a turn"; on the card so state copies keep it.</summary>
    public PerTurnCap Cap;

    public Atropos() : base("Atropos", 2, FollowerType.Divine, 1, 4,
        "When you cast a spell, summon a Doomed (3 times a turn)", "Melpomene", IconType.Scroll, null,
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

// He sowed the dragon's teeth.
public class Cadmus : DraftFollower
{
    public Cadmus() : base("Cadmus", 2, FollowerType.Mortal, 1, 4,
        "When you lose life on your turn, summon a 1/1 Peltast (3 times a turn)", "Menelaus", IconType.Star, null,
        () => new Peltast()) { }
}

// Doom itself, a son of Night.
public class Moros : DraftFollower
{
    public Moros() : base("Moros", 2, FollowerType.Divine, 1, 4,
        "When your opponent loses life on your turn, summon a Doomed (3 times a turn)", "Charon", IconType.Skull, null,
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
