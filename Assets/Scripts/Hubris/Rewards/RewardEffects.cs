using System.Collections.Generic;

// The effects behind the built favours, blessings and anathemas (trinkets in Hubris/Content/HubrisRewards.cs).
// Design: Docs/Design/HubrisContent.md §4 (favours), §5 (blessings), §6 (anathemas). Model code only: these run in the AI's
// deep copies too, so no Unity calls, and randomness from GameState.RNG.

// =========================================================================================== Favours (F1-F4) ===

/// <summary>"One more" of an offering each time the base rule makes it (Player.OfferingBonus). Stacks with itself.</summary>
public abstract class FavourEffect : HubrisRewardEffect
{
    protected FavourEffect(Player owner) : base(owner) { }
    protected abstract OfferingType Offering { get; }

    protected override void OnApply() => Owner.OfferingBonus[Offering]++;
    protected override void OnUnapply() => Owner.OfferingBonus[Offering]--;
}

public class CropFavourEffectDef : FavourEffect
{
    public CropFavourEffectDef(Player owner) : base(owner) { }
    protected override OfferingType Offering => OfferingType.Crop;
}

public class ScrollFavourEffectDef : FavourEffect
{
    public ScrollFavourEffectDef(Player owner) : base(owner) { }
    protected override OfferingType Offering => OfferingType.Scroll;
}

public class BoneFavourEffectDef : FavourEffect
{
    public BoneFavourEffectDef(Player owner) : base(owner) { }
    protected override OfferingType Offering => OfferingType.Bone;
}

public class BloodFavourEffectDef : FavourEffect
{
    public BloodFavourEffectDef(Player owner) : base(owner) { }
    protected override OfferingType Offering => OfferingType.Blood;
}

// ======================================================================================= Blessings: Zeus ===

/// <summary>B1 Keraunos: when you cast a spell, deal 1 damage to a random enemy.</summary>
public class KeraunosEffectDef : HubrisRewardEffect
{
    public KeraunosEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.SpellPlayed += OnSpell;
    protected override void Unsubscribe() => State.SpellPlayed -= OnSpell;

    void OnSpell(Spell spell)
    {
        if (spell.Owner != Owner)
            return;
        Queue(new DealDamageAction(Owner, RandomEnemy(), 1));
    }
}

/// <summary>B2 Aetos Dios: each fight starts with an Eagle of Zeus in your row; whenever you use a ritual, it gains +1 Attack (5 times a turn).</summary>
public class AetosDiosEffectDef : HubrisRewardEffect
{
    int eagleID = -1;
    PerTurnCap cap;

    public AetosDiosEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.RitualUsed += OnRitual;
    protected override void Unsubscribe() => State.RitualUsed -= OnRitual;

    // At the first turn, not as the trinket applies: the eagle lands after the fight banner, at the right end of the row.
    public override void OnFirstTurn()
    {
        EagleOfZeus eagle = new EagleOfZeus();
        eagle.Init(Owner);
        eagleID = eagle.GetID();
        Queue(new SummonFollowerAction(eagle, -1, createCrops: false));
    }

    void OnRitual(Ritual ritual)
    {
        if (ritual.Owner != Owner)
            return;
        Follower eagle = OwnFollower(eagleID);
        if (eagle != null && eagle.CurrentHealth > 0 && cap.TryUse(State))
            Queue(new ChangeStatsAction(eagle, 1, 0));
    }
}

/// <summary>B3 The Four Winds: the first time each turn you've made all four offerings, gain 1 of each.</summary>
public class TheFourWindsEffectDef : HubrisRewardEffect
{
    int madeTurn = -1;
    int made; // a bit per offering made this turn
    int givenTurn = -1;

    public TheFourWindsEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.OfferingMade += OnOffering;
    protected override void Unsubscribe() => State.OfferingMade -= OnOffering;

    static int Bit(OfferingType type)
    {
        switch (type)
        {
            case OfferingType.Blood: return 1;
            case OfferingType.Bone: return 2;
            case OfferingType.Crop: return 4;
            case OfferingType.Scroll: return 8;
            default: return 0;
        }
    }

    void OnOffering(Player player, OfferingType type, int amount)
    {
        if (player != Owner || !Owner.IsMyTurn || Bit(type) == 0)
            return;
        int turn = State.TurnIndex;
        if (madeTurn != turn)
        {
            madeTurn = turn;
            made = 0;
        }
        made |= Bit(type);
        if (made != 15 || givenTurn == turn)
            return;

        givenTurn = turn;
        Gain(OfferingType.Blood, 1);
        Gain(OfferingType.Bone, 1);
        Gain(OfferingType.Crop, 1);
        Gain(OfferingType.Scroll, 1);
    }
}

// ================================================================================== Blessings: Aphrodite ===

/// <summary>
/// B13 Eros: when a follower (either side's) runs away with another or switches sides, summon a 1/1 Eros (Archer) in
/// your row. One Eros per elopement, not one per follower that left.
/// </summary>
public class ErosEffectDef : HubrisRewardEffect
{
    public ErosEffectDef(Player owner) : base(owner) { }

    protected override void Subscribe()
    {
        State.FollowerEloped += OnEloped;
        State.FollowerSwitchedSides += OnSwitched;
    }

    protected override void Unsubscribe()
    {
        State.FollowerEloped -= OnEloped;
        State.FollowerSwitchedSides -= OnSwitched;
    }

    void OnEloped(Follower follower, Follower partner) => SummonEros();
    void OnSwitched(Follower follower) => SummonEros();

    void SummonEros()
    {
        Eros eros = new Eros();
        eros.Init(Owner);
        SummonFollowerAction summon = new SummonFollowerAction(eros);
        summon.SourceEffect = this;
        Queue(summon);
    }
}

/// <summary>B14 Aphrodite's Girdle: when you damage your opponent, gain 1 life.</summary>
public class AphroditesGirdleEffectDef : HubrisRewardEffect
{
    public AphroditesGirdleEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.PlayerHealthChanged += OnHealthChanged;
    protected override void Unsubscribe() => State.PlayerHealthChanged -= OnHealthChanged;

    void OnHealthChanged(Player player, ITarget source, int change)
    {
        if (change >= 0 || player != Owner.GetOtherPlayer() || OwnerOf(source) != Owner)
            return;
        Queue(new ChangePlayerHealthAction(Owner, Owner, 1));
    }
}

/// <summary>
/// B15 The Golden Apple: at the start of your turn, the enemy follower with the highest Attack (ties: the rightmost)
/// attacks its neighbour (one at random if it has two).
/// </summary>
public class TheGoldenAppleEffectDef : HubrisRewardEffect
{
    public TheGoldenAppleEffectDef(Player owner) : base(owner) { }
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated)
    {
        List<Follower> row = Owner.GetOtherPlayer().BattleRow.Followers;
        if (row.Count < 2)
            return;
        Follower apple = ZeusTargeting.Tallest(Owner.GetOtherPlayer());
        if (apple == null || apple.GetCurrentAttack() <= 0)
            return;

        int index = row.IndexOf(apple);
        List<Follower> neighbours = new List<Follower>();
        if (index > 0) neighbours.Add(row[index - 1]);
        if (index < row.Count - 1) neighbours.Add(row[index + 1]);
        if (neighbours.Count == 0)
            return;
        Follower target = neighbours[State.RNG.Next(0, neighbours.Count)];
        Queue(new AttackWithFollowerAction(apple, target));
    }
}

// ===================================================================================== Blessings: Hermes ===

/// <summary>B18 Caduceus: when you discard a card, add a Herald to your hand (5 times a turn).</summary>
public class CaduceusEffectDef : HubrisRewardEffect
{
    PerTurnCap cap;

    public CaduceusEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.CardDiscarded += OnDiscard;
    protected override void Unsubscribe() => State.CardDiscarded -= OnDiscard;

    void OnDiscard(Player player, Card card)
    {
        if (player == Owner && cap.TryUse(State))
            AddToHand(new Herald());
    }
}

/// <summary>B19 The Stolen Cattle: at the start of each fight, add a copy of a random card from your opponent's deck to your hand.</summary>
public class TheStolenCattleEffectDef : HubrisRewardEffect
{
    public TheStolenCattleEffectDef(Player owner) : base(owner) { }

    public override void OnFirstTurn()
    {
        Player enemy = Owner.GetOtherPlayer();
        List<Card> pool = enemy.Deck.Count > 0 ? enemy.Deck : enemy.DeckBlueprint;
        if (pool == null || pool.Count == 0)
            return;
        Card copy = pool[State.RNG.Next(0, pool.Count)].MakeBaseCopy();
        copy.Init(Owner);
        Queue(new AddCardCopyToHandAction(copy));
    }
}

/// <summary>B20 Herald of the Gods: when you use a Hermes ritual, add a Herald to your hand (5 times a turn).</summary>
public class HeraldOfTheGodsEffectDef : HubrisRewardEffect
{
    PerTurnCap cap;

    public HeraldOfTheGodsEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.RitualUsed += OnRitual;
    protected override void Unsubscribe() => State.RitualUsed -= OnRitual;

    void OnRitual(Ritual ritual)
    {
        if (ritual.Owner != Owner || ritual.God != "Hermes")
            return;
        if (cap.TryUse(State))
            AddToHand(new Herald());
    }
}

// ===================================================================================== Blessings: Hecate ===

/// <summary>B45 Torchbearer: when you discard a card, draw a card (5 times a turn).</summary>
public class TorchbearerEffectDef : HubrisRewardEffect
{
    PerTurnCap cap;

    public TorchbearerEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.CardDiscarded += OnDiscard;
    protected override void Unsubscribe() => State.CardDiscarded -= OnDiscard;

    void OnDiscard(Player player, Card card)
    {
        if (player == Owner && cap.TryUse(State))
            Queue(new DrawCardAction(Owner, Owner, 1), true);
    }
}

/// <summary>
/// B46 Keys of Hades: the first follower you discard each turn is summoned instead. It still counts as a discard for
/// everything else that watches them. With a full row it's an ordinary discard and the turn's use is kept.
/// </summary>
public class KeysOfHadesEffectDef : HubrisRewardEffect
{
    int usedTurn = -1;

    public KeysOfHadesEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.CardDiscarded += OnDiscard;
    protected override void Unsubscribe() => State.CardDiscarded -= OnDiscard;

    void OnDiscard(Player player, Card card)
    {
        if (player != Owner || usedTurn == State.TurnIndex || !(card is Follower follower))
            return;
        if (Owner.BattleRow.Followers.Count >= Player.MaxFollowerCount)
            return;
        usedTurn = State.TurnIndex;
        Owner.Graveyard.Remove(card);
        // Run now, not queued: another discard trigger could fill the row first. DiscardCardAction sees the card has left
        // the graveyard and skips its own animation, so the card goes straight from the hand to the row.
        new SummonFollowerAction(follower) { SourceEffect = this }.Execute(State.IsSimulated);
    }
}

// ====================================================================================== Blessings: Hades ===

/// <summary>B24 Charon's Obol: the first time each turn one of your followers dies on your turn, gain 1 Gold.</summary>
public class CharonsObolEffectDef : HubrisRewardEffect
{
    int paidTurn = -1;

    public CharonsObolEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.FollowerDies += OnDeath;
    protected override void Unsubscribe() => State.FollowerDies -= OnDeath;

    void OnDeath(Follower follower)
    {
        if (follower.Owner != Owner || !Owner.IsMyTurn || paidTurn == State.TurnIndex)
            return;
        paidTurn = State.TurnIndex;
        Gain(OfferingType.Gold, 1);
    }
}

/// <summary>B25 Asphodel Meadows: when an enemy follower dies, summon a Doomed (5 times a turn).</summary>
public class AsphodelEffectDef : HubrisRewardEffect
{
    PerTurnCap cap;

    public AsphodelEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.FollowerDies += OnDeath;
    protected override void Unsubscribe() => State.FollowerDies -= OnDeath;

    void OnDeath(Follower follower)
    {
        if (follower.Owner != Owner && cap.TryUse(State))
            Doomed.Summon(Owner, this);
    }
}

/// <summary>
/// B26 Lord of the Dead, a standing rite: your Hades rituals start every fight already cast (free, at the start of your
/// first turn). A ritual that needs a target and has none then (Hades Minor before anything has died) is skipped.
/// </summary>
public class LordOfTheDeadEffectDef : HubrisRewardEffect
{
    public LordOfTheDeadEffectDef(Player owner) : base(owner) { }

    public override void OnFirstTurn() => StandingRite.Cast(this, Owner, "Hades");
}

// ===================================================================================== Blessings: Hestia ===

/// <summary>
/// B35 The Hearth: each fight starts with the Hearth (a 0/6 Immobile Object) in your row. Its Crop is its own start of
/// turn effect (HubrisCards.cs). It lands at the first turn, like Aetos Dios's Eagle, and makes no Crop for entering.
/// </summary>
public class TheHearthEffectDef : HubrisRewardEffect
{
    public TheHearthEffectDef(Player owner) : base(owner) { }

    public override void OnFirstTurn()
    {
        TheHearth hearth = new TheHearth();
        hearth.Init(Owner);
        SummonFollowerAction summon = new SummonFollowerAction(hearth, -1, createCrops: false);
        summon.SourceEffect = this;
        Queue(summon);
    }
}

/// <summary>
/// B36 Shared Meal (it was First Portion; the class keeps that name for saves): when you play a follower from your hand,
/// summon an Ekdromos (5 times a turn). Summoned followers aren't played, so it can't feed itself.
/// </summary>
public class FirstPortionEffectDef : HubrisRewardEffect
{
    PerTurnCap cap;

    public FirstPortionEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.FollowerPlayed += OnPlayed;
    protected override void Unsubscribe() => State.FollowerPlayed -= OnPlayed;

    void OnPlayed(Follower follower)
    {
        if (follower.Owner == Owner && cap.TryUse(State))
            Summon(new Ekdromos());
    }
}

/// <summary>B37 Hearth-Warmth: when you use a ritual on a friendly follower, give its neighbours +1/+1 (5 times a turn).</summary>
public class HearthWarmthEffectDef : HubrisRewardEffect
{
    PerTurnCap cap;

    public HearthWarmthEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.RitualCast += OnRitualCast;
    protected override void Unsubscribe() => State.RitualCast -= OnRitualCast;

    void OnRitualCast(Ritual ritual, ITarget target)
    {
        if (ritual.Owner != Owner || !(target is Follower follower) || follower.Owner != Owner || !cap.TryUse(State))
            return;
        foreach (Follower neighbour in Owner.BattleRow.GetAdjacentFollowers(follower))
            if (neighbour != null && neighbour.CurrentHealth > 0)
                Queue(new ChangeStatsAction(neighbour, 1, 1));
    }
}

// =================================================================================== Blessings: Hera ===

/// <summary>B4 Queen of Heaven, a standing rite: your Hera ritual starts every fight already cast.</summary>
public class QueenOfHeavenEffectDef : HubrisRewardEffect
{
    public QueenOfHeavenEffectDef(Player owner) : base(owner) { }
    public override void OnFirstTurn() => StandingRite.Cast(this, Owner, "Hera");
}

/// <summary>B5 The Milky Way: when you gain life, you gain it again. The second gain is skipped here, so it can't repeat itself.</summary>
public class TheMilkyWayEffectDef : HubrisRewardEffect
{
    int repeating; // second gains queued and not yet seen

    public TheMilkyWayEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.PlayerHealthChanged += OnHealthChanged;
    protected override void Unsubscribe() => State.PlayerHealthChanged -= OnHealthChanged;

    void OnHealthChanged(Player player, ITarget source, int change)
    {
        if (player != Owner || change <= 0)
            return;
        if (repeating > 0)
        {
            repeating--;
            return;
        }
        if (Owner.Health >= Owner.MaxHealth)
            return; // a gain at full life does nothing and would never come back here
        repeating++;
        Queue(new ChangePlayerHealthAction(Owner, Owner, change), true);
    }
}

/// <summary>B6 Argus's Eyes: whenever your life changes on your turn, gain 1 Scroll.</summary>
public class ArgussEyesEffectDef : HubrisRewardEffect
{
    public ArgussEyesEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.PlayerHealthChanged += OnHealthChanged;
    protected override void Unsubscribe() => State.PlayerHealthChanged -= OnHealthChanged;

    void OnHealthChanged(Player player, ITarget source, int change)
    {
        if (player == Owner && change != 0 && Owner.IsMyTurn)
            Gain(OfferingType.Scroll, 1);
    }
}

// ================================================================================= Blessings: Athena ===

/// <summary>B7 The Owl's Eyes: spells that cost 0 Gold make one more Scroll (OneMore.ExtraScroll).</summary>
public class TheOwlsEyesEffectDef : HubrisRewardEffect, ISpellScrollBonus
{
    public TheOwlsEyesEffectDef(Player owner) : base(owner) { }
    public bool Applies(Spell spell, ITarget target) => spell.GetCosts()[OfferingType.Gold] == 0;
}

/// <summary>B8 The Olive Branch: the first spell you cast each turn adds a copy of itself to your hand that costs 0 Gold.</summary>
public class TheOliveBranchEffectDef : HubrisRewardEffect
{
    int usedTurn = -1;

    public TheOliveBranchEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.SpellPlayed += OnSpell;
    protected override void Unsubscribe() => State.SpellPlayed -= OnSpell;

    void OnSpell(Spell spell)
    {
        if (spell.Owner != Owner || usedTurn == State.TurnIndex)
            return;
        usedTurn = State.TurnIndex;
        Card copy = spell.MakeBaseCopy();
        copy.Costs = HubrisContent.GoldCost(0);
        AddToHand(copy);
    }
}

/// <summary>B9 Pallas's Counsel, a standing rite: your Athena ritual starts every fight already cast.</summary>
public class PallassCounselEffectDef : HubrisRewardEffect
{
    public PallassCounselEffectDef(Player owner) : base(owner) { }
    public override void OnFirstTurn() => StandingRite.Cast(this, Owner, "Athena");
}

// =================================================================================== Blessings: Ares ===

/// <summary>B10 Phobos and Deimos: each fight starts with both in your row.</summary>
public class PhobosAndDeimosEffectDef : HubrisRewardEffect
{
    public PhobosAndDeimosEffectDef(Player owner) : base(owner) { }
    public override void OnFirstTurn()
    {
        Summon(new Phobos(), createCrops: false);
        Summon(new Deimos(), createCrops: false);
    }
}

/// <summary>B11 Spoils of War: the first time each turn one of your followers kills an enemy follower, gain 1 Gold (the enemy's turn too: it's there on yours).</summary>
public class SpoilsOfWarEffectDef : HubrisRewardEffect
{
    int paidTurn = -1;

    public SpoilsOfWarEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.FollowerKilled += OnKilled;
    protected override void Unsubscribe() => State.FollowerKilled -= OnKilled;

    void OnKilled(Follower killer, Follower killed)
    {
        if (killer.Owner != Owner || killed.Owner == Owner || paidTurn == State.TurnIndex)
            return;
        paidTurn = State.TurnIndex;
        Gain(OfferingType.Gold, 1);
    }
}

/// <summary>B12 The War-Cry, a standing rite: your Ares rituals start every fight already cast.</summary>
public class TheWarCryEffectDef : HubrisRewardEffect
{
    public TheWarCryEffectDef(Player owner) : base(owner) { }
    public override void OnFirstTurn() => StandingRite.Cast(this, Owner, "Ares");
}

// ================================================================================= Blessings: Apollo ===

/// <summary>B16 Laurel of Delphi: your one-shot "next turn" effects happen one more time (OneMoreTime.NextTurn, Player.DoStartOfTurnPlayerActions).</summary>
public class LaurelOfDelphiEffectDef : HubrisRewardEffect
{
    public LaurelOfDelphiEffectDef(Player owner) : base(owner) { }
}

/// <summary>B17 The Pythia's Tripod: at the start of your turn, gain 1 Scroll for each card you kept in hand (Player.CardsKept), up to 5.</summary>
public class ThePythiasTripodEffectDef : HubrisRewardEffect
{
    const int Most = 5;

    public ThePythiasTripodEffectDef(Player owner) : base(owner) { }
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated) => Gain(OfferingType.Scroll, System.Math.Min(Most, Owner.CardsKept));
}

// ================================================================================ Blessings: Demeter ===

/// <summary>B21 Eleusinian Mysteries: when one of your followers dies on your turn, gain 1 Crop.</summary>
public class EleusinianMysteriesEffectDef : HubrisRewardEffect
{
    public EleusinianMysteriesEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.FollowerDies += OnDeath;
    protected override void Unsubscribe() => State.FollowerDies -= OnDeath;

    void OnDeath(Follower follower)
    {
        if (follower.Owner == Owner && Owner.IsMyTurn)
            Gain(OfferingType.Crop, 1);
    }
}

/// <summary>B22 Triptolemus's Chariot: the first follower you play each turn is summoned twice; the copy is 1/1 and lands beside it.</summary>
public class TriptolemussChariotEffectDef : HubrisRewardEffect
{
    int usedTurn = -1;

    public TriptolemussChariotEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.FollowerPlayed += OnPlayed;
    protected override void Unsubscribe() => State.FollowerPlayed -= OnPlayed;

    void OnPlayed(Follower follower)
    {
        if (follower.Owner != Owner || usedTurn == State.TurnIndex)
            return;
        usedTurn = State.TurnIndex;
        Follower copy = (Follower)follower.MakeBaseCopy();
        copy.SetBaseStats(1, 1);
        copy.Init(Owner);
        int place = Owner.BattleRow.GetIndexOfFollower(follower) + 1;
        Queue(new SummonFollowerAction(copy, place > 0 ? place : -1));
    }
}

/// <summary>B23 The Two Goddesses, a standing rite: your Demeter ritual starts every fight already cast.</summary>
public class TheTwoGoddessesEffectDef : HubrisRewardEffect
{
    public TheTwoGoddessesEffectDef(Player owner) : base(owner) { }
    public override void OnFirstTurn() => StandingRite.Cast(this, Owner, "Demeter");
}

// ============================================================================= Blessings: Hephaestus ===

/// <summary>B27 The Anvil: spells you cast on your own followers make one more Scroll (OneMore.ExtraScroll).</summary>
public class TheAnvilEffectDef : HubrisRewardEffect, ISpellScrollBonus
{
    public TheAnvilEffectDef(Player owner) : base(owner) { }
    public bool Applies(Spell spell, ITarget target) => target is Follower follower && follower.Owner == Owner;
}

/// <summary>B28 Talos: each fight starts with Talos in your row (his own trigger does the rest).</summary>
public class TalosEffectDef : HubrisRewardEffect
{
    public TalosEffectDef(Player owner) : base(owner) { }
    public override void OnFirstTurn() => Summon(new Talos(), createCrops: false);
}

/// <summary>B29 The Forge Fire, a standing rite: your Hephaestus ritual starts every fight already cast.</summary>
public class TheForgeFireEffectDef : HubrisRewardEffect
{
    public TheForgeFireEffectDef(Player owner) : base(owner) { }
    public override void OnFirstTurn() => StandingRite.Cast(this, Owner, "Hephaestus");
}

// =============================================================================== Blessings: Poseidon ===

/// <summary>B30 The Trident: whenever a follower (either side's) dies on your turn, your opponent loses 1 life.</summary>
public class TheTridentEffectDef : HubrisRewardEffect
{
    public TheTridentEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.FollowerDies += OnDeath;
    protected override void Unsubscribe() => State.FollowerDies -= OnDeath;

    void OnDeath(Follower follower)
    {
        if (Owner.IsMyTurn)
            Queue(new ChangePlayerHealthAction(Owner.GetOtherPlayer(), Owner, -1));
    }
}

/// <summary>B31 Low Tide: at the start of your turn, the follower with the lowest Attack on each side is drowned (ties: one at random).</summary>
public class LowTideEffectDef : HubrisRewardEffect
{
    public LowTideEffectDef(Player owner) : base(owner) { }
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated)
    {
        DrownLowest(Owner);
        DrownLowest(Owner.GetOtherPlayer());
    }

    void DrownLowest(Player player)
    {
        List<Follower> lowest = new List<Follower>();
        foreach (Follower follower in player.BattleRow.Followers)
        {
            if (!follower.Alive || follower.CurrentHealth <= 0)
                continue;
            if (lowest.Count > 0 && follower.GetCurrentAttack() < lowest[0].GetCurrentAttack())
                lowest.Clear();
            if (lowest.Count == 0 || follower.GetCurrentAttack() == lowest[0].GetCurrentAttack())
                lowest.Add(follower);
        }
        if (lowest.Count > 0)
            Queue(new KillFollowerAction(Owner, lowest[State.RNG.Next(0, lowest.Count)]));
    }
}

/// <summary>B32 Earth-Shaker, a standing rite: your Poseidon ritual starts every fight already cast.</summary>
public class EarthShakerEffectDef : HubrisRewardEffect
{
    public EarthShakerEffectDef(Player owner) : base(owner) { }
    public override void OnFirstTurn() => StandingRite.Cast(this, Owner, "Poseidon");
}

// =============================================================================== Blessings: Dionysus ===

/// <summary>B33 The Endless Krater: when you sacrifice a follower, gain 2 Crop.</summary>
public class TheEndlessKraterEffectDef : HubrisRewardEffect
{
    public TheEndlessKraterEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.FollowerSacrificed += OnSacrifice;
    protected override void Unsubscribe() => State.FollowerSacrificed -= OnSacrifice;

    void OnSacrifice(Follower follower)
    {
        if (follower.Owner == Owner)
            Gain(OfferingType.Crop, 2);
    }
}

/// <summary>B34 Thyrsus: when you sacrifice a follower, summon a Satyr (5 times a turn).</summary>
public class ThyrsusEffectDef : HubrisRewardEffect
{
    PerTurnCap cap;

    public ThyrsusEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.FollowerSacrificed += OnSacrifice;
    protected override void Unsubscribe() => State.FollowerSacrificed -= OnSacrifice;

    void OnSacrifice(Follower follower)
    {
        if (follower.Owner == Owner && cap.TryUse(State))
            Summon(new Satyr());
    }
}

// =============================================================================== Blessings: the Muse ===

/// <summary>B38 Calliope's Stylus: when you cast your third spell each turn, draw 3 cards.</summary>
public class CalliopesStylusEffectDef : HubrisRewardEffect
{
    public CalliopesStylusEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.SpellPlayed += OnSpell;
    protected override void Unsubscribe() => State.SpellPlayed -= OnSpell;

    void OnSpell(Spell spell)
    {
        // Spell.Play counts the spell before it fires this.
        if (spell.Owner == Owner && Owner.SpellsCastThisTurn.Count == 3)
            Queue(new DrawCardAction(Owner, Owner, 3));
    }
}

/// <summary>B39 Mnemosyne: your hand refills to one more card (Player.DrawHand asks).</summary>
public class MnemosyneEffectDef : HubrisRewardEffect
{
    public MnemosyneEffectDef(Player owner) : base(owner) { }
    public static int ExtraCards(Player player) => player.PlayerEffects.Exists(effect => effect is MnemosyneEffectDef) ? 1 : 0;
}

// =========================================================================== Blessings: the Old Ones ===

/// <summary>B40 Gaia's Brood: your followers that cost 5 or more Gold cost 2 less (Player.ExpensiveFollowerDiscount).</summary>
public class GaiasBroodEffectDef : HubrisRewardEffect
{
    public const int From = 5;
    public const int Discount = 2;

    public GaiasBroodEffectDef(Player owner) : base(owner) { }
}

/// <summary>B41 Titan Blood: Monsters you play have +1/+1 and Sprint.</summary>
public class TitanBloodEffectDef : HubrisRewardEffect
{
    public TitanBloodEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.FollowerPlayed += OnPlayed;
    protected override void Unsubscribe() => State.FollowerPlayed -= OnPlayed;

    void OnPlayed(Follower follower)
    {
        if (follower.Owner != Owner || follower.Type != Follower.FollowerType.Monster)
            return;
        Queue(new ChangeStatsAction(follower, 1, 1));
        Queue(new GiveFollowerStaticEffectAction(follower, StaticEffect.Sprint));
    }
}

// ================================================================================ Blessings: Artemis ===

/// <summary>B42 The Silver Bow: your Archers have +1 Attack, given as each one enters your row or joins your side.</summary>
public class TheSilverBowEffectDef : HubrisRewardEffect
{
    public TheSilverBowEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe()
    {
        State.FollowerEnters += Bless;
        State.FollowerSwitchedSides += Bless;
    }

    protected override void Unsubscribe()
    {
        State.FollowerEnters -= Bless;
        State.FollowerSwitchedSides -= Bless;
    }

    void Bless(Follower follower)
    {
        if (follower.Owner == Owner && follower.HasStaticEffect(StaticEffect.RangedAttacker))
            Queue(new ChangeStatsAction(follower, 1, 0));
    }
}

/// <summary>B43 Actaeon's Stag: each fight starts with it in your row.</summary>
public class ActaeonsStagEffectDef : HubrisRewardEffect
{
    public ActaeonsStagEffectDef(Player owner) : base(owner) { }
    public override void OnFirstTurn() => Summon(new ActaeonsStag(), createCrops: false);
}

// ============================================================================= Blessings: Prometheus ===

/// <summary>B44 Fennel Stalk: when you gain life on your turn, deal 1 damage to a random enemy.</summary>
public class FennelStalkEffectDef : HubrisRewardEffect
{
    public FennelStalkEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.PlayerHealthChanged += OnHealthChanged;
    protected override void Unsubscribe() => State.PlayerHealthChanged -= OnHealthChanged;

    void OnHealthChanged(Player player, ITarget source, int change)
    {
        if (player == Owner && change > 0 && Owner.IsMyTurn)
            Queue(new DealDamageAction(Owner, RandomEnemy(), 1));
    }
}

// ==================================================================================== Blessings: Pan ===

/// <summary>B47 Panic in the Ranks, a standing rite: your Pan ritual starts every fight already cast.</summary>
public class PanicInTheRanksEffectDef : HubrisRewardEffect
{
    public PanicInTheRanksEffectDef(Player owner) : base(owner) { }
    public override void OnFirstTurn() => StandingRite.Cast(this, Owner, "Pan");
}

/// <summary>B48 Echo of the Pipes: your On Attack effects happen one more time (OneMoreTime.OnAttack).</summary>
public class EchoOfThePipesEffectDef : HubrisRewardEffect
{
    public EchoOfThePipesEffectDef(Player owner) : base(owner) { }
}

/// <summary>Standing rites: a god's rituals cast for free as the fight starts (B4, B9, B12, B23, B26, B29, B32, B47). It picks the
/// first target, which is always one of the owner's side; a follower ritual with none of yours to land on is skipped.</summary>
public static class StandingRite
{
    public static void Cast(HubrisRewardEffect source, Player owner, string god)
    {
        foreach (Ritual ritual in new[] { owner.MinorRitual, owner.MajorRitual })
        {
            if (ritual == null || ritual.God != god)
                continue;
            ITarget target = owner;
            if (ritual.NeedsTargets)
            {
                List<ITarget> targets = ritual.GetTargets();
                if (targets == null || targets.Count == 0)
                    continue;
                target = targets[0];
                if (target is Follower follower && follower.Owner != owner)
                    continue;
            }
            PlayRitualAction cast = new PlayRitualAction(ritual, target) { SourceEffect = source };
            owner.GameState.ActionHandler.AddAction(cast);
        }
    }
}

// ================================================================================ Anathemas (T1-T17) ===

/// <summary>T1 The Boulder (Sisyphus): a Boulder is shuffled into your deck each fight; discarding it puts it back on top.</summary>
public class SisyphusEffectDef : HubrisRewardEffect
{
    public SisyphusEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.CardDiscarded += OnDiscard;
    protected override void Unsubscribe() => State.CardDiscarded -= OnDiscard;

    public override void OnFightStart()
    {
        TheBoulder boulder = new TheBoulder();
        boulder.Init(Owner);
        Queue(new PutCardOnDeckAction(boulder, PutCardOnDeckAction.Anywhere));
    }

    void OnDiscard(Player player, Card card)
    {
        if (player == Owner && card is TheBoulder)
            Queue(new PutCardOnDeckAction(card, PutCardOnDeckAction.Top));
    }
}

/// <summary>T3 The Wheel (Ixion): at the start of your turn, your leftmost follower moves to the right end and takes 1 damage.</summary>
public class IxionEffectDef : HubrisRewardEffect
{
    public IxionEffectDef(Player owner) : base(owner) { }
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated)
    {
        List<Follower> row = Owner.BattleRow.Followers;
        if (row.Count == 0)
            return;
        Follower leftmost = row[0];
        if (row.Count > 1)
            Queue(new WheelTurnAction(leftmost));
        Queue(new DealDamageAction(Owner, leftmost, 1));
    }
}

/// <summary>T4 The Vultures (Tityos): at the start of your turn, lose 2 life.</summary>
public class TityosEffectDef : HubrisRewardEffect
{
    public TityosEffectDef(Player owner) : base(owner) { }
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated) => Queue(new ChangePlayerHealthAction(Owner, Owner, -2));
}

/// <summary>
/// T8 The Rope (Ocnus): at the end of your turn, discard a random card from your hand. It happens before the hand is
/// refilled (GameState.TurnEnding), so the refill replaces it: the rope eats what you kept, not next turn's hand.
/// </summary>
public class OcnusEffectDef : HubrisRewardEffect
{
    public OcnusEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.TurnEnding += OnTurnEnding;
    protected override void Unsubscribe() => State.TurnEnding -= OnTurnEnding;

    void OnTurnEnding(Player player)
    {
        if (player != Owner || Owner.Hand.Count == 0)
            return;
        Card card = Owner.Hand[State.RNG.Next(0, Owner.Hand.Count)];
        // Run now, not queued: the refill counts the hand as soon as this returns.
        DiscardCardAction discard = new DiscardCardAction(Owner, Owner, card) { SourceEffect = this };
        discard.Execute(State.IsSimulated);
    }
}

/// <summary>T9 Ossa on Pelion (the Aloadae): your followers can't have more than 6 Attack (Player.AttackCap).</summary>
public class AloadaeEffectDef : HubrisRewardEffect
{
    public const int Cap = 6;

    public AloadaeEffectDef(Player owner) : base(owner) { }
    protected override void OnApply() => Owner.AttackCap = Owner.AttackCap > 0 ? System.Math.Min(Owner.AttackCap, Cap) : Cap;
    protected override void OnUnapply() => Owner.AttackCap = 0;
}

/// <summary>T10 The Devoured (Cronus): at the end of your turn, the last follower you played this turn is sacrificed.</summary>
public class CronusEffectDef : HubrisRewardEffect
{
    int lastPlayedID = -1;
    int lastPlayedTurn = -1;

    public CronusEffectDef(Player owner) : base(owner) { }

    protected override void Subscribe()
    {
        State.FollowerPlayed += OnPlayed;
        State.TurnEnding += OnTurnEnding;
    }

    protected override void Unsubscribe()
    {
        State.FollowerPlayed -= OnPlayed;
        State.TurnEnding -= OnTurnEnding;
    }

    void OnPlayed(Follower follower)
    {
        if (follower.Owner != Owner)
            return;
        lastPlayedID = follower.GetID();
        lastPlayedTurn = State.TurnIndex;
    }

    void OnTurnEnding(Player player)
    {
        if (player != Owner || lastPlayedTurn != State.TurnIndex)
            return;
        Follower devoured = OwnFollower(lastPlayedID);
        lastPlayedID = -1;
        if (devoured != null && devoured.CurrentHealth > 0)
            Queue(new KillFollowerAction(Owner, devoured, sacrifice: true));
    }
}

/// <summary>T2 Out of Reach (Tantalus): at the start of your turn, your most or least expensive card in hand (at random) can't be played or discarded this turn (Player.OutOfReachCardID).</summary>
public class TantalusEffectDef : HubrisRewardEffect
{
    public TantalusEffectDef(Player owner) : base(owner) { }
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated)
    {
        if (Owner.Hand.Count == 0)
            return;
        bool most = State.RNG.Next(0, 2) == 0;
        List<Card> picks = new List<Card>();
        foreach (Card card in Owner.Hand)
        {
            int difference = picks.Count == 0 ? 0 : card.GetCosts()[OfferingType.Gold] - picks[0].GetCosts()[OfferingType.Gold];
            if (most ? difference > 0 : difference < 0)
                picks.Clear();
            if (picks.Count == 0 || difference == 0)
                picks.Add(card);
        }
        Owner.OutOfReachCardID = picks[State.RNG.Next(0, picks.Count)].GetID();
        MarkTriggered();
    }
}

/// <summary>T6 False Thunder (Salmoneus): when you damage your opponent or their followers with a spell, you take 1 damage. Once per spell, however many it hits.</summary>
public class SalmoneusEffectDef : HubrisRewardEffect
{
    int lastSpellID = -1;
    int lastCast = -1; // which cast of the turn it was: a Boulder can be cast twice

    public SalmoneusEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.SpellDealtDamage += OnSpellDamage;
    protected override void Unsubscribe() => State.SpellDealtDamage -= OnSpellDamage;

    void OnSpellDamage(Spell spell, ITarget target)
    {
        if (spell.Owner != Owner || OwnerOf(target) != Owner.GetOtherPlayer())
            return;
        int cast = State.TurnIndex * 1000 + Owner.SpellsCastThisTurn.Count;
        if (lastSpellID == spell.GetID() && lastCast == cast)
            return;
        lastSpellID = spell.GetID();
        lastCast = cast;
        Queue(new DealDamageAction(Owner, Owner, 1));
    }
}

/// <summary>T7 The Hanging Rock (Phlegyas): at the start of your turn, the follower in the middle of your row (the left one of two) takes 2 damage.</summary>
public class PhlegyasEffectDef : HubrisRewardEffect
{
    public PhlegyasEffectDef(Player owner) : base(owner) { }
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated)
    {
        List<Follower> row = Owner.BattleRow.Followers;
        if (row.Count > 0)
            Queue(new DealDamageAction(Owner, row[(row.Count - 1) / 2], 2));
    }
}

/// <summary>T11 The Web (Arachne): at the start of your turn, a random follower of yours can't attack this turn. Its attack comes back as every follower's does, when the turn ends.</summary>
public class ArachneEffectDef : HubrisRewardEffect
{
    public ArachneEffectDef(Player owner) : base(owner) { }
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated)
    {
        List<Follower> row = Owner.BattleRow.Followers;
        if (row.Count > 0)
            Queue(new SkipFollowerAttackAction(row[State.RNG.Next(0, row.Count)]));
    }
}

/// <summary>T12 The Arrows (Niobe): at the end of your turn, if you have 5 or more followers, your strongest (highest Attack, ties to the rightmost) is sacrificed.</summary>
public class NiobeEffectDef : HubrisRewardEffect
{
    const int Boast = 5;

    public NiobeEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.TurnEnding += OnTurnEnding;
    protected override void Unsubscribe() => State.TurnEnding -= OnTurnEnding;

    void OnTurnEnding(Player player)
    {
        if (player != Owner || Owner.BattleRow.Followers.Count < Boast)
            return;
        Follower strongest = ZeusTargeting.Tallest(Owner);
        if (strongest != null && strongest.Alive)
            Queue(new KillFollowerAction(Owner, strongest, sacrifice: true));
    }
}

/// <summary>T13 Endless Hunger (Erysichthon): at the end of your turn, if no follower entered your row this turn, lose 4 life.</summary>
public class ErysichthonEffectDef : HubrisRewardEffect
{
    int lastSummonTurn = -1;

    public ErysichthonEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe()
    {
        State.FollowerEnters += OnEnters;
        State.TurnEnding += OnTurnEnding;
    }

    protected override void Unsubscribe()
    {
        State.FollowerEnters -= OnEnters;
        State.TurnEnding -= OnTurnEnding;
    }

    void OnEnters(Follower follower)
    {
        if (follower.Owner == Owner)
            lastSummonTurn = State.TurnIndex;
    }

    void OnTurnEnding(Player player)
    {
        if (player == Owner && lastSummonTurn != State.TurnIndex)
            Queue(new ChangePlayerHealthAction(Owner, Owner, -4));
    }
}

/// <summary>T14 Cetus (Cassiopeia): every fight starts with a 3/5 Cetus on the enemy's side.</summary>
public class CassiopeiaEffectDef : HubrisRewardEffect
{
    public CassiopeiaEffectDef(Player owner) : base(owner) { }
    public override void OnFirstTurn()
    {
        Cetus cetus = new Cetus();
        cetus.Init(Owner.GetOtherPlayer());
        Queue(new SummonFollowerAction(cetus, -1, createCrops: false));
    }
}

/// <summary>T15 The Last Word (Echo): you can't cast the same spell twice in a turn (Player.MayCast).</summary>
public class EchoEffectDef : HubrisRewardEffect
{
    public EchoEffectDef(Player owner) : base(owner) { }
}

/// <summary>T16 The Golden Touch (Midas): at the start of your turn, a random card in your hand becomes a TouchedGold for the rest of the fight.</summary>
public class MidasEffectDef : HubrisRewardEffect
{
    public MidasEffectDef(Player owner) : base(owner) { }
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated)
    {
        List<Card> plain = Owner.Hand.FindAll(card => !(card is TouchedGold));
        if (plain.Count > 0)
            Queue(new TurnToGoldAction(plain[State.RNG.Next(0, plain.Count)]));
    }
}

/// <summary>T17 The Stag (Actaeon): at the start of your turn, the followers beside a random follower of yours attack it. The hunt doesn't use up their attack for the turn.</summary>
public class ActaeonEffectDef : HubrisRewardEffect
{
    public ActaeonEffectDef(Player owner) : base(owner) { }
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated)
    {
        List<Follower> row = Owner.BattleRow.Followers;
        if (row.Count < 2)
            return;
        Follower stag = row[State.RNG.Next(0, row.Count)];
        foreach (Follower hunter in Owner.BattleRow.GetAdjacentFollowers(stag))
        {
            if (hunter == null || hunter.GetCurrentAttack() <= 0)
                continue;
            Queue(new AttackWithFollowerAction(hunter, stag));
            Queue(new RefreshFollowerAttackAction(hunter, Owner, 1));
        }
    }
}
