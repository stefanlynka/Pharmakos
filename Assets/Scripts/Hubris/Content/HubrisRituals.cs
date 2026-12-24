using System.Collections.Generic;

// New rituals from the Hubris design pass (Docs/Design/HubrisContent.md §7, R1-R13). Each god keeps its offerings:
// Hestia Crop; Hera Blood, Crop, Scroll; Athena Blood, Scroll; Hephaestus Bone, Scroll; Dionysus Blood, Crop; the Muse
// Scroll; and the new gods Prometheus (Blood, Scroll), Hecate (Bone, Scroll) and Artemis (Blood, Bone, Crop).
// All built (24 Dec 2026), Hubris runs only (HubrisPools). Keep class names: saves store rituals by class name, and the
// god (altar look, invocation, rival) is read from it.

/// <summary>A built Hubris ritual. Targets its owner unless <see cref="GetTargets"/> says otherwise.</summary>
public abstract class BuiltRitual : Ritual, IHubrisContent
{
    protected BuiltRitual(string name, string text, int blood = 0, int bone = 0, int crop = 0, int scroll = 0)
    {
        Name = name;
        Description = text;
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Blood, blood },
            { OfferingType.Bone, bone },
            { OfferingType.Crop, crop },
            { OfferingType.Scroll, scroll },
        };
    }

    public override List<ITarget> GetTargets() => new List<ITarget> { Owner };

    protected void Queue(GameAction action) => Owner.GameState.ActionHandler.AddAction(action);

    protected void AddFreeToHand(Card card)
    {
        card.Costs = HubrisContent.GoldCost(0);
        card.Init(Owner);
        Queue(new AddCardCopyToHandAction(card));
    }
}

// R1, The Common Hearth: the big Crop payoff.
public class HestiaMajor : BuiltRitual
{
    public HestiaMajor() : base("Hestia\nMajor", "Give a Follower +1/+1 for each Follower you have", crop: 6) { }

    public override List<ITarget> GetTargets() => new List<ITarget>(ITarget.GetAllFollowers(Owner));

    public override void ExecuteEffect(ITarget target)
    {
        int count = Owner.BattleRow.Followers.Count;
        if (target is Follower && count > 0) Queue(new ChangeStatsAction(target, count, count));
    }
}

// R2, Hera's Vow: bank a Hecatomb.
public class HeraMinor : BuiltRitual
{
    public const string Text = "Up to 5 of each offering don't disappear at the end of this turn";

    public HeraMinor() : base("Hera\nMinor", Text, blood: 1, crop: 1, scroll: 1) { }

    public override void ExecuteEffect(ITarget target)
    {
        // Twice in a turn keeps no more, so it shows once.
        if (!Owner.PlayerEffects.Exists(effect => effect is HeraMinorEffectDef))
            Owner.AddPlayerEffect(new HeraMinorEffectDef(Owner));
    }
}

/// <summary>Until this turn ends: Player.DoEndOfTurnActions asks <see cref="KeptBy"/> before it empties the offerings.</summary>
public class HeraMinorEffectDef : HubrisRewardEffect, IThisTurnEffect
{
    public const int Kept = 5;

    public HeraMinorEffectDef(Player owner) : base(owner) => SetInfo(HeraMinor.Text, DraftIcons.OwnTrinket + "QueenOfHeavenBlessing");

    public static int KeptBy(Player player) => player.PlayerEffects.Exists(effect => effect is HeraMinorEffectDef) ? Kept : 0;
}

// R3, Pallas's Shield.
public class AthenaMinor : BuiltRitual
{
    public AthenaMinor() : base("Athena\nMinor", "A Follower can't be damaged or destroyed until your next turn",
        blood: 1, scroll: 2) { }

    public override List<ITarget> GetTargets() => new List<ITarget>(ITarget.GetAllFollowers(Owner));

    public override void ExecuteEffect(ITarget target)
    {
        if (!(target is Follower follower)) return;
        Queue(new GiveFollowerStaticEffectAction(follower, StaticEffect.Protected));
        Owner.StartOfTurnActions.Add(new DelayedGameAction(new EndProtectionAction(follower)));
    }
}

/// <summary>Pallas's Shield wears off: one stack of Protected goes, and a follower that should have died does now.</summary>
public class EndProtectionAction : GameAction
{
    Follower follower;

    public EndProtectionAction(Follower follower)
    {
        this.follower = follower;
    }

    public override bool CanRepeat => false;

    public override GameAction DeepCopy(Player newOwner)
    {
        EndProtectionAction copy = (EndProtectionAction)MemberwiseClone();
        copy.follower = follower != null ? newOwner.GameState.GetTargetByID<Follower>(follower.GetID()) : null;
        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        if (follower != null && follower.Alive)
        {
            new RemoveFollowerStaticEffectAction(follower, StaticEffect.Protected).Execute(simulated);
            follower.ResolveDamage();
        }
        base.Execute(simulated);
    }
}

// R4, Forge a Tool: Harpe of Perseus, Shield of Ajax, Talaria or Contraption.
public class HephaestusMinor : BuiltRitual
{
    static readonly System.Func<Spell>[] tools =
    {
        () => new HarpeOfPerseus(), () => new ShieldOfAjax(), () => new Talaria(), () => new Contraption(),
    };

    public HephaestusMinor() : base("Hephaestus\nMinor", "Add a random free tool spell to your hand",
        bone: 2, scroll: 1) { }

    public override void ExecuteEffect(ITarget target) =>
        AddFreeToHand(tools[Owner.GameState.RNG.Next(0, tools.Length)]());

    public override void CollectReferencedCards(List<Card> cards)
    {
        foreach (System.Func<Spell> tool in tools)
        {
            Spell spell = tool();
            spell.Costs = HubrisContent.GoldCost(0);
            cards.Add(spell);
        }
    }
}

// R5, The Bacchanal: the go button. Gold isn't an offering; it doesn't stack with itself.
public class DionysusMajor : BuiltRitual
{
    public const string Text = "For the rest of this turn, every offering you make is doubled";

    public DionysusMajor() : base("Dionysus\nMajor", Text, blood: 5, crop: 5) { }

    public override void ExecuteEffect(ITarget target)
    {
        if (!Owner.PlayerEffects.Exists(effect => effect is DionysusMajorEffectDef))
            Owner.AddPlayerEffect(new DionysusMajorEffectDef(Owner));
    }
}

/// <summary>Until this turn ends: Player.MultipliedOffering doubles what offerings are made.</summary>
public class DionysusMajorEffectDef : HubrisRewardEffect, IThisTurnEffect
{
    public DionysusMajorEffectDef(Player owner) : base(owner) => SetInfo(DionysusMajor.Text, DraftIcons.OwnTrinket + "TheEndlessKraterBlessing");
}

// R6, Calliope's Epic.
public class MuseMajor : BuiltRitual
{
    public MuseMajor() : base("Muse\nMajor", "Deal damage to your opponent equal to the number of spells you've cast this turn",
        scroll: 4)
    {
        ReminderText = "Spells cast this turn: [SpellsCastThisTurn]";
    }

    public override void ExecuteEffect(ITarget target)
    {
        int spells = Owner.SpellsCastThisTurn.Count;
        if (spells > 0) Queue(new DealDamageAction(Owner, Owner.GetOtherPlayer(), spells));
    }
}

// R9, Stolen Fire. First Flame: 0 Gold, deal 3 damage, restore 3 life.
public class PrometheusMinor : BuiltRitual
{
    public PrometheusMinor() : base("Prometheus\nMinor", "Lose 2 life. Add a First Flame to your hand", blood: 1, scroll: 1) { }

    public override void ExecuteEffect(ITarget target)
    {
        LifeCost.Pay(Owner, 2);
        AddFreeToHand(new FirstFlame());
    }

    public override void CollectReferencedCards(List<Card> cards) => cards.Add(new FirstFlame());
}

// R10, Hecate's Supper: food left at the crossroads, an offering thrown away.
// Built.
public class HecateMinor : Ritual, IHubrisContent
{
    public HecateMinor()
    {
        Name = "Hecate\nMinor";
        Description = "Discard your hand, then draw that many cards";
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Blood, 0 },
            { OfferingType.Bone, 1 },
            { OfferingType.Crop, 0 },
            { OfferingType.Scroll, 1 },
        };
    }

    public override List<ITarget> GetTargets() => new List<ITarget> { Owner };

    public override void ExecuteEffect(ITarget target)
    {
        // The hand as it is now: cards drawn by discard triggers on the way (Sibyl of Cumae) stay.
        int count = Owner.Hand.Count;
        if (count == 0) return;
        Owner.DiscardHand();
        Owner.GameState.ActionHandler.AddAction(new DrawCardAction(Owner, Owner, count));
    }
}

// R11, Dark of the Moon. Built (24 Dec 2026: a Doomed, where the draft gave 1 Bone).
public class HecateMajor : Ritual, IHubrisContent
{
    public const string Text = "When you discard a card, summon a Doomed (5 times a turn)";

    public HecateMajor()
    {
        Name = "Hecate\nMajor";
        Description = Text;
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Blood, 0 },
            { OfferingType.Bone, 3 },
            { OfferingType.Crop, 0 },
            { OfferingType.Scroll, 3 },
        };
    }

    public override List<ITarget> GetTargets() => new List<ITarget> { Owner };

    public override void ExecuteEffect(ITarget target)
    {
        if (target is not Player player) return;
        Owner.AddPlayerEffect(new HecateMajorEffectDef(Owner, player));
    }
}

public class HecateMajorEffectDef : StaticPlayerEffect
{
    PerTurnCap cap;

    public HecateMajorEffectDef(Player owner, Player target)
    {
        Owner = owner;
        TargetPlayer = target;
    }

    public override void Apply() => TargetPlayer.GameState.CardDiscarded += OnDiscard;

    public override void Unapply() => TargetPlayer.GameState.CardDiscarded -= OnDiscard;

    void OnDiscard(Player player, Card card)
    {
        if (player != TargetPlayer || !cap.TryUse(TargetPlayer.GameState)) return;
        Doomed.Summon(TargetPlayer, this);
    }

    public override PlayerEffect DeepCopy(Player newOwner)
    {
        HecateMajorEffectDef copy = (HecateMajorEffectDef)MemberwiseClone();
        copy.Owner = newOwner.GameState.GetTargetByID<Player>(Owner.GetID());
        copy.TargetPlayer = newOwner.GameState.GetTargetByID<Player>(TargetPlayer.GetID());
        return copy;
    }

    protected override string GetDescription() => HecateMajor.Text;

    // No disc of its own yet (Images/Icons/Rituals): it borrows Hecate's torch.
    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        PlayerEffectDescriptionData data = base.GetDescriptionData();
        if (data.Icon == null) data.Icon = UnityEngine.Resources.Load<UnityEngine.Sprite>(DraftIcons.OwnTrinket + "TorchbearerBlessing");
        return data;
    }
}

// R12, Loose the Hounds.
public class ArtemisMinor : BuiltRitual
{
    public ArtemisMinor() : base("Artemis\nMinor", "Sacrifice a Follower, then summon a 1/1 Hound with Sprint in its place",
        blood: 1, bone: 1, crop: 1) { }

    public override List<ITarget> GetTargets() => ITarget.GetOwnFollowers(Owner);

    public override void ExecuteEffect(ITarget target)
    {
        if (!(target is Follower follower)) return;
        Queue(new KillFollowerAction(Owner, follower, true));
        Queue(new HoundInItsPlaceAction(Owner, follower));
    }

    public override void CollectReferencedCards(List<Card> cards) => cards.Add(new Hound());
}

/// <summary>
/// Artemis Minor's second half. The sacrifice queues the death, so this waits for the follower to leave the row (a full
/// row needs its place), then summons a Hound where it stood.
/// </summary>
public class HoundInItsPlaceAction : GameAction
{
    Player owner;
    Follower follower;
    int place = -1;
    int waited;

    public HoundInItsPlaceAction(Player owner, Follower follower)
    {
        this.owner = owner;
        this.follower = follower;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        HoundInItsPlaceAction copy = (HoundInItsPlaceAction)MemberwiseClone();
        copy.owner = newOwner.GameState.GetTargetByID<Player>(owner.GetID());
        copy.follower = newOwner.GameState.GetTargetByID<Follower>(follower.GetID());
        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        int index = follower != null ? owner.BattleRow.GetIndexOfFollower(follower) : -1;
        if (index >= 0) place = index;
        if (index >= 0 && waited < 5)
        {
            waited++;
            owner.GameState.ActionHandler.AddAction(this);
            return;
        }
        Hound hound = new Hound();
        hound.Init(owner);
        owner.GameState.ActionHandler.AddAction(new SummonFollowerAction(hound, place) { SourceEffect = SourceEffect });
        base.Execute(simulated);
    }
}

// R13, Mistress of Beasts (Potnia Theron): a chain inside one turn, each Hound's kill making the next.
public class ArtemisMajor : BuiltRitual
{
    public const string Text = "When one of your Beasts kills an enemy, summon a 1/1 Hound with Sprint";

    public ArtemisMajor() : base("Artemis\nMajor", Text, blood: 2, bone: 2, crop: 3) { }

    public override void ExecuteEffect(ITarget target) => Owner.AddPlayerEffect(new ArtemisMajorEffectDef(Owner));

    public override void CollectReferencedCards(List<Card> cards) => cards.Add(new Hound());
}

public class ArtemisMajorEffectDef : HubrisRewardEffect
{
    public ArtemisMajorEffectDef(Player owner) : base(owner) => SetInfo(ArtemisMajor.Text, DraftIcons.Artemis);
    protected override void Subscribe() => State.FollowerKilled += OnKilled;
    protected override void Unsubscribe() => State.FollowerKilled -= OnKilled;

    void OnKilled(Follower killer, Follower killed)
    {
        if (killer.Owner != Owner || killed.Owner == Owner || killer.Type != Follower.FollowerType.Beast) return;
        Hound hound = new Hound();
        hound.Init(Owner);
        int place = Owner.BattleRow.GetIndexOfFollower(killer) + 1;
        Queue(new SummonFollowerAction(hound, place > 0 ? place : -1));
    }
}

// Third pass (§17, R14-R15): Pan, sharing Dionysus's offerings (Blood, Crop). Rival: Apollo (the music contest).
// Built (first Hubris slice).
public class PanMinor : Ritual, IHubrisContent
{
    public PanMinor()
    {
        Name = "Pan\nMinor";
        Description = "Add a Panic to your hand";
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Blood, 1 },
            { OfferingType.Bone, 0 },
            { OfferingType.Crop, 1 },
            { OfferingType.Scroll, 0 },
        };
    }

    public override List<ITarget> GetTargets() => new List<ITarget> { Owner };

    public override void ExecuteEffect(ITarget target)
    {
        Panic panic = new Panic();
        panic.Init(Owner);
        Owner.GameState.ActionHandler.AddAction(new AddCardCopyToHandAction(panic), true);
    }
}

// Panic Fear (panikon deima): the attack deck's engine.
public class PanMajor : BuiltRitual
{
    public const string Text = "At the start of your turn, add two Panics to your hand";

    public PanMajor() : base("Pan\nMajor", Text, blood: 3, crop: 3) { }

    public override void ExecuteEffect(ITarget target) => Owner.AddPlayerEffect(new PanMajorEffectDef(Owner));

    public override void CollectReferencedCards(List<Card> cards) => cards.Add(new Panic());
}

public class PanMajorEffectDef : HubrisRewardEffect
{
    public PanMajorEffectDef(Player owner) : base(owner) => SetInfo(PanMajor.Text, DraftIcons.Dionysus);
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated)
    {
        AddToHand(new Panic());
        AddToHand(new Panic());
    }

    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        PlayerEffectDescriptionData data = base.GetDescriptionData();
        data.HoverCard = new Panic();
        return data;
    }
}
