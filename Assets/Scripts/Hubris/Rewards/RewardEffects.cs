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

/// <summary>Standing rites: a god's rituals cast for free as the fight starts (B26; later B4, B9, B12, B23, B29, B32, B47).</summary>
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
            }
            PlayRitualAction cast = new PlayRitualAction(ritual, target) { SourceEffect = source };
            owner.GameState.ActionHandler.AddAction(cast);
        }
    }
}

// ============================================================================== Anathemas (T1, T3, T4, T8-T10) ===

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
