using System.Collections.Generic;
using UnityEngine;

// Poseidon and Aphrodite as Hecatomb gods (Docs/Design/GodFights.md): their rules and Twists of Fate. Their decks are in
// HubrisGods, their own cards (Hippocamp, Triton, Helen, Anteros) in Assets/Scripts/Acts/ActCards.cs.

// ============================================================================================ Poseidon ===

/// <summary>
/// The Tide: a clock you can read. It comes in one step a turn and takes whoever is shorter than it, then goes out. Raise
/// your Followers' Attack, or play the short ones as it goes out.
/// </summary>
public class TheTideEffectDef : GodEffect, IMarksFollowers
{
    public const int High = 4;
    int tide;

    public TheTideEffectDef(Player owner) : base(owner) { }

    protected override string IconName => "TheTide";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/LowTideBlessing";
    protected override bool HasStartOfTurn => true;
    public Sprite MarkSprite => Icon(IconName, BorrowedIcon);

    /// <summary>How high the water stands: Followers with less Attack drown as Poseidon's turn starts.</summary>
    public int Tide => tide;

    public override void StartOfTurn(bool simulated)
    {
        var drowning = new List<Follower>();
        Marked(drowning);
        foreach (Follower follower in drowning)
            Queue(new KillFollowerAction(Owner, follower));
        tide = tide >= High ? 0 : Mathf.Min(High, tide + 1 + CountOn<SpringTideTrinketEffectDef>(Owner));
    }

    public void Marked(List<Follower> into)
    {
        foreach (Follower follower in Owner.GetOtherPlayer().BattleRow.Followers)
            if (follower.GetCurrentAttack() < tide) into.Add(follower);
    }

    protected override string GetDescription() =>
        "The Tide (" + tide + "): at the start of Poseidon's turn, your Followers with less Attack than the Tide drown. It rises by 1 each turn, and goes out after " + High;
}

/// <summary>Spring Tide: Poseidon's only Twist of Fate buff.</summary>
public class SpringTideTrinket : GodTwistTrinket<SpringTideTrinketEffectDef>
{
    public SpringTideTrinket() : base("Spring Tide", "The Tide rises by one more each turn",
        "SpringTide", "Images/Icons/Trinkets/CallOfTheSea") { }
}

public class SpringTideTrinketEffectDef : GodEffect
{
    public SpringTideTrinketEffectDef(Player owner) : base(owner) { }
    protected override string IconName => "SpringTide";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/CallOfTheSea";
    protected override string GetDescription() => "Spring Tide: the Tide rises by one more each turn";
}

// =========================================================================================== Aphrodite ===

/// <summary>
/// Eyes Only for Her: whoever attacked last was looking at her longest. Your order of attacks decides who that is, so end
/// your turn with someone you can spare.
/// </summary>
public class EyesOnlyForHerEffectDef : GodEffect, IMarksFollowers
{
    const int GirdleAttack = 2;
    int lastToAttack = -1; // follower ID

    public EyesOnlyForHerEffectDef(Player owner) : base(owner) { }

    protected override string IconName => "EyesOnlyForHer";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/ErosBlessing";
    protected override bool HasStartOfTurn => true;
    public Sprite MarkSprite => Icon(IconName, BorrowedIcon);

    protected override void Subscribe() => State.FollowerAttacked += OnAttacked;
    protected override void Unsubscribe() => State.FollowerAttacked -= OnAttacked;

    void OnAttacked(Follower attacker)
    {
        if (attacker.Owner != Owner) lastToAttack = attacker.GetID();
    }

    Follower Smitten() => Owner.GetOtherPlayer().BattleRow.Followers.Find(f => f.GetID() == lastToAttack);

    public override void StartOfTurn(bool simulated)
    {
        Follower smitten = Smitten();
        lastToAttack = -1;
        if (smitten == null || Owner.BattleRow.Followers.Count >= Player.MaxFollowerCount) return;
        Queue(new TakeControlOfFollowerAction(Owner, smitten));
        int girdle = GirdleAttack * CountOn<TheGirdleTrinketEffectDef>(Owner);
        if (girdle > 0) Queue(new ChangeStatsAction(smitten, girdle, 0));
    }

    public void Marked(List<Follower> into)
    {
        Follower smitten = Smitten();
        if (smitten != null) into.Add(smitten);
    }

    protected override string GetDescription() =>
        "Eyes Only for Her: at the start of Aphrodite's turn, the last of your Followers to attack goes over to her side. It can't attack that turn";
}

/// <summary>The Girdle: Aphrodite's only Twist of Fate buff.</summary>
public class TheGirdleTrinket : GodTwistTrinket<TheGirdleTrinketEffectDef>
{
    public TheGirdleTrinket() : base("The Girdle", "Followers that go over to Aphrodite gain +2 Attack",
        "TheGirdle", "Images/Icons/Trinkets/AphroditesGirdleBlessing") { }
}

public class TheGirdleTrinketEffectDef : GodEffect
{
    public TheGirdleTrinketEffectDef(Player owner) : base(owner) { }
    protected override string IconName => "TheGirdle";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/AphroditesGirdleBlessing";
    protected override string GetDescription() => "The Girdle: Followers that go over to Aphrodite gain +2 Attack";
}
