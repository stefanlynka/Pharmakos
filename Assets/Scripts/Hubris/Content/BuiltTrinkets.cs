using UnityEngine;

// Built trinkets from the Hubris design pass (Docs/Design/HubrisContent.md). Real behaviour, borrowed icons. Nothing puts
// them into a run until a pool lists them. Keep class names: saves store trinkets by class name.

/// <summary>A built Hubris trinket with a borrowed icon (a Resources path).</summary>
public abstract class BuiltTrinket<T> : Trinket<T>, IHubrisContent where T : StaticPlayerEffect
{
    readonly string iconPath;

    protected BuiltTrinket(string name, string description, string iconPath)
    {
        Name = name;
        Description = description;
        this.iconPath = iconPath;
        AvailableAsStartingTrinket = false;
    }

    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        PlayerEffectDescriptionData data = base.GetDescriptionData();
        if (data.Icon == null) data.Icon = Resources.Load<Sprite>(iconPath);
        return data;
    }
}

// ---- The discard trinkets (K1-K3) ----

/// <summary>A discard trinket's effect: <see cref="OnDiscard"/> for each card its owner discards, 5x each turn.</summary>
public abstract class DiscardTrinketEffect : HubrisRewardEffect
{
    PerTurnCap cap;
    protected override PerTurnCap? TurnCap => cap;

    protected DiscardTrinketEffect(Player owner) : base(owner) { }
    protected override void Subscribe() => State.CardDiscarded += OnCardDiscarded;
    protected override void Unsubscribe() => State.CardDiscarded -= OnCardDiscarded;

    void OnCardDiscarded(Player player, Card card)
    {
        if (player == Owner && cap.TryUse(State))
            OnDiscard();
    }

    protected abstract void OnDiscard();
}

// K1. The river that washes memory away.
public class WatersOfLetheTrinket : BuiltTrinket<WatersOfLetheTrinketEffectDef>
{
    public const string Text = "When you discard a card, gain 1 Scroll (5x per turn)";

    public WatersOfLetheTrinket() : base("Waters of Lethe", Text, DraftIcons.Lethe) { RepeatTrinket = false; }
}

public class WatersOfLetheTrinketEffectDef : DiscardTrinketEffect
{
    public WatersOfLetheTrinketEffectDef(Player owner) : base(owner) { }
    protected override void OnDiscard() => Gain(OfferingType.Scroll, 1);
    protected override string GetDescription() => WatersOfLetheTrinket.Text;
}

// K2.
public class HecatesTorchTrinket : BuiltTrinket<HecatesTorchTrinketEffectDef>
{
    public const string Text = "When you discard a card, deal 1 damage to a random enemy (5x per turn)";

    public HecatesTorchTrinket() : base("Hecate's Torch", Text, DraftIcons.Torch) { RepeatTrinket = false; }
}

public class HecatesTorchTrinketEffectDef : DiscardTrinketEffect
{
    public HecatesTorchTrinketEffectDef(Player owner) : base(owner) { }
    protected override void OnDiscard() => Queue(new DealDamageAction(Owner, RandomEnemy(), 1));
    protected override string GetDescription() => HecatesTorchTrinket.Text;
}

// K3. Food left at the crossroads.
public class CrossroadsOfferingTrinket : BuiltTrinket<CrossroadsOfferingTrinketEffectDef>
{
    public const string Text = "For each card you discard this turn, gain 1 Gold next turn (5x per turn)";

    public CrossroadsOfferingTrinket() : base("Crossroads Offering", Text, DraftIcons.Crossroads) { RepeatTrinket = false; }
}

public class CrossroadsOfferingTrinketEffectDef : DiscardTrinketEffect
{
    public CrossroadsOfferingTrinketEffectDef(Player owner) : base(owner) { }

    protected override void OnDiscard()
    {
        CreateOfferingAction gold = new CreateOfferingAction(Owner, OfferingType.Gold, 1, Owner.ITargetID, Owner.ITargetID)
        {
            SourceEffect = this
        };
        Owner.StartOfTurnActions.Add(new DelayedGameAction(gold));
    }

    protected override string GetDescription() => CrossroadsOfferingTrinket.Text;
}

// K10. The oil flask left at graves. Peltast Trumpet's Bone twin; capped because a Doomed never fills the row, so
// with a cheap ritual and a Crop refund it would otherwise loop forever.
public class LekythosTrinket : BuiltTrinket<LekythosTrinketEffectDef>
{
    public const string Text = "When you use a ritual, summon a Doomed (5x per turn)";

    public LekythosTrinket() : base("Lekythos", Text, DraftIcons.Lekythos) { }
}

public class LekythosTrinketEffectDef : TrinketPlayerEffect
{
    PerTurnCap cap;
    protected override PerTurnCap? TurnCap => cap;

    public LekythosTrinketEffectDef(Player owner)
    {
        Owner = owner;
        TargetPlayer = owner;
    }

    public override void Apply()
    {
        Owner.GameState.RitualUsed += OnRitualUsed;
    }

    public override void Unapply()
    {
        Owner.GameState.RitualUsed -= OnRitualUsed;
    }

    void OnRitualUsed(Ritual ritual)
    {
        if (ritual.Owner != TargetPlayer) return;
        if (!cap.TryUse(TargetPlayer.GameState)) return;
        Doomed.Summon(TargetPlayer, this);
    }

    public override PlayerEffect DeepCopy(Player newOwner)
    {
        LekythosTrinketEffectDef copy = (LekythosTrinketEffectDef)MemberwiseClone();
        copy.Owner = newOwner.GameState.GetTargetByID<Player>(Owner.GetID());
        copy.TargetPlayer = newOwner.GameState.GetTargetByID<Player>(TargetPlayer.GetID());
        return copy;
    }

    protected override string GetDescription() => LekythosTrinket.Text;
}

// ---- Trinkets declared in HubrisRewards.cs (K4-K13) ----

// The cult vessel of many cups: one use of each altar.
public class KernosTrinketEffectDef : HubrisRewardEffect
{
    int turn = -1;
    bool minor, major;

    public KernosTrinketEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.RitualUsed += OnRitual;
    protected override void Unsubscribe() => State.RitualUsed -= OnRitual;

    void OnRitual(Ritual ritual)
    {
        if (ritual.Owner != Owner)
            return;
        if (turn != State.TurnIndex)
        {
            turn = State.TurnIndex;
            minor = major = false;
        }
        bool hadBoth = minor && major;
        if (ritual == Owner.MinorRitual) minor = true;
        if (ritual == Owner.MajorRitual) major = true;
        if (minor && major && !hadBoth)
            Gain(OfferingType.Gold, 2);
    }

    protected override string GetDescription() => new KernosTrinket().Description;
}

// Delphi's spring.
public class CastalianSpringTrinketEffectDef : HubrisRewardEffect
{
    public CastalianSpringTrinketEffectDef(Player owner) : base(owner) { }
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated) => Queue(new ChangePlayerHealthAction(Owner, Owner, 3));

    protected override string GetDescription() => new CastalianSpringTrinket().Description;
}

// The horn of plenty.
public class AmaltheasHornTrinketEffectDef : HubrisRewardEffect
{
    public AmaltheasHornTrinketEffectDef(Player owner) : base(owner) { }
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated) => Summon(new Peltast());

    protected override string GetDescription() => new AmaltheasHornTrinket().Description;
}

// The smoke of a sacrifice.
public class KnisaTrinketEffectDef : HubrisRewardEffect
{
    PerTurnCap cap;
    protected override PerTurnCap? TurnCap => cap;

    public KnisaTrinketEffectDef(Player owner) : base(owner) { }
    protected override void Subscribe() => State.RitualUsed += OnRitual;
    protected override void Unsubscribe() => State.RitualUsed -= OnRitual;

    void OnRitual(Ritual ritual)
    {
        if (ritual.Owner == Owner && cap.TryUse(State))
            Queue(new DealDamageAction(Owner, RandomEnemy(), 1));
    }

    protected override string GetDescription() => new KnisaTrinket().Description;
}
