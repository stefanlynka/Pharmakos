using System;
using System.Collections.Generic;
using UnityEngine;

// What each boss of the launch content push does that nobody else does (Docs/Design/StoryAndActs.md, section 3). A rule
// is a trinket the boss starts with, so it sits in the buff row from the first turn. Nothing strikes on a boss's first
// turn, and a rule that picks one of the player's Followers marks it on the board for the whole turn before (RuleMarks).

/// <summary>A rule that picks out the player's Followers: the board marks them on the player's turn (<see cref="RuleMarks"/>).</summary>
public interface IMarksFollowers
{
    /// <summary>The Followers the rule would take if the player's turn ended now. Pure model code.</summary>
    void Marked(List<Follower> into);
    Sprite MarkSprite { get; }
}

/// <summary>A boss's rule as the trinket it starts with. Boss-only: excluded from the Library (LibrarySettings).</summary>
public abstract class BossRuleTrinket<T> : Trinket<T>, IActContent where T : GodEffect
{
    readonly string iconName, borrowedIcon;

    protected BossRuleTrinket(string name, string description, string iconName, string borrowedIcon)
    {
        Name = name;
        Description = description;
        this.iconName = iconName;
        this.borrowedIcon = "Images/Icons/Trinkets/" + borrowedIcon;
        AvailableAsStartingTrinket = false;
    }

    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        PlayerEffectDescriptionData data = base.GetDescriptionData();
        data.Icon = GodEffect.Icon(iconName, borrowedIcon);
        return data;
    }
}

public static class BossRules
{
    /// <summary>A fresh copy of a follower with 1 Health, belonging to this player and ready to summon.</summary>
    public static Follower WithOneHealth(Follower follower, Player owner)
    {
        Follower copy = (Follower)follower.MakeBaseCopy();
        copy.Init(owner);
        copy.SetBaseStats(copy.BaseAttack, 1);
        copy.CurrentHealth = 1;
        return copy;
    }
}

// ============================================================================================ the Serpent ===

/// <summary>The opening scene as a rule: someone steps in the way of the bite, every turn.</summary>
public class TheBiteTrinket : BossRuleTrinket<TheBiteEffectDef>
{
    public TheBiteTrinket() : base("The Bite",
        "At the start of the Serpent's turn, it bites for 2, and 1 more each turn. Your Follower with the most Health steps in the way. If you have none, it bites you",
        "TheBite", "RodOfAsclepius") { }
}

public class TheBiteEffectDef : GodEffect, IMarksFollowers
{
    const int FirstBite = 2;

    public TheBiteEffectDef(Player owner) : base(owner) { }

    protected override string IconName => "TheBite";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/RodOfAsclepius";
    protected override bool HasStartOfTurn => true;
    public Sprite MarkSprite => Icon(IconName, BorrowedIcon);

    /// <summary>The bite on its owner's given turn: none on the first.</summary>
    static int BiteOnTurn(int turn) => turn < 2 ? 0 : FirstBite + turn - 2;

    public override void StartOfTurn(bool simulated)
    {
        int bite = BiteOnTurn(Owner.TurnNumber);
        if (bite <= 0) return;
        Player enemy = Owner.GetOtherPlayer();
        ITarget bitten = ActTargeting.MostHealth(enemy);
        Queue(new DealDamageAction(Owner, bitten ?? enemy, bite));
    }

    public void Marked(List<Follower> into)
    {
        if (BiteOnTurn(Owner.TurnNumber + 1) <= 0) return;
        Follower bitten = ActTargeting.MostHealth(Owner.GetOtherPlayer());
        if (bitten != null) into.Add(bitten);
    }

    protected override string GetDescription()
    {
        int next = BiteOnTurn(Owner.TurnNumber + (Owner.IsMyTurn ? 0 : 1));
        string bite = next > 0 ? "it bites for " + next : "it waits, then bites for " + FirstBite;
        return "The Bite: at the start of the Serpent's turn, " + bite + ", and 1 more each turn after. Your Follower with the most Health steps in the way. If you have none, it bites you";
    }
}

// ============================================================================================== Argus ===

/// <summary>He sees every card.</summary>
public class HundredEyesTrinket : BossRuleTrinket<HundredEyesEffectDef>
{
    public HundredEyesTrinket() : base("A Hundred Eyes",
        "Every 3rd card you play, Argus summons an Eye (1/2, Archer)", "HundredEyes", "ArgussEyesBlessing") { }
}

public class HundredEyesEffectDef : GodEffect
{
    const int CardsPerEye = 3;
    int seen; // cards since the last Eye

    public HundredEyesEffectDef(Player owner) : base(owner) { }

    protected override string IconName => "HundredEyes";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/ArgussEyesBlessing";

    protected override void Subscribe()
    {
        State.SpellPlayed += OnSpell;
        State.FollowerPlayed += OnFollower;
    }

    protected override void Unsubscribe()
    {
        State.SpellPlayed -= OnSpell;
        State.FollowerPlayed -= OnFollower;
    }

    void OnSpell(Spell spell) => Saw(spell.Owner);
    void OnFollower(Follower follower) => Saw(follower.Owner);

    void Saw(Player player)
    {
        if (player == null || player == Owner) return;
        seen++;
        if (seen < CardsPerEye) return;
        seen = 0;
        Summon(new EyeOfArgus());
    }

    protected override string GetDescription()
    {
        int left = CardsPerEye - seen;
        return "A Hundred Eyes: every 3rd card you play, Argus summons an Eye (1/2, Archer). " + (left == 1 ? "The next card opens one" : left + " cards until the next");
    }
}

// ============================================================================================ the Judges ===

/// <summary>What was it all worth, against theirs?</summary>
public class TheScalesTrinket : BossRuleTrinket<TheScalesEffectDef>
{
    public TheScalesTrinket() : base("The Scales",
        "At the start of the Judges' turn, if you have more Followers than they do, your rightmost Follower is destroyed", "TheScales", "TityosAnathema") { }
}

public class TheScalesEffectDef : GodEffect, IMarksFollowers
{
    public TheScalesEffectDef(Player owner) : base(owner) { }

    protected override string IconName => "TheScales";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/TityosAnathema";
    protected override bool HasStartOfTurn => true;
    public Sprite MarkSprite => Icon(IconName, BorrowedIcon);

    Follower Condemned()
    {
        List<Follower> row = Owner.GetOtherPlayer().BattleRow.Followers;
        return row.Count > Owner.BattleRow.Followers.Count ? row[row.Count - 1] : null;
    }

    public override void StartOfTurn(bool simulated)
    {
        Follower condemned = Owner.TurnNumber > 1 ? Condemned() : null;
        if (condemned != null) Queue(new KillFollowerAction(Owner, condemned));
    }

    public void Marked(List<Follower> into)
    {
        Follower condemned = Owner.TurnNumber > 0 ? Condemned() : null;
        if (condemned != null) into.Add(condemned);
    }

    protected override string GetDescription() =>
        "The Scales: at the start of the Judges' turn (not their first), if you have more Followers than they do, your rightmost Follower is destroyed";
}

// =============================================================================================== Thanatos ===

/// <summary>Nobody sits on the throne, so Death can't keep anyone. Not even his own.</summary>
public class NoSwayTrinket : BossRuleTrinket<NoSwayEffectDef>
{
    public NoSwayTrinket() : base("No Sway",
        "The first time each of Thanatos's Followers dies, it wakes at the end of the turn with 1 Health", "NoSway", "AsphodelBlessing") { }
}

public class NoSwayEffectDef : GodEffect
{
    // Replaced, never changed in place: the AI's copies share them until one of them writes.
    List<Type> sleeping = new List<Type>();
    HashSet<int> woken = new HashSet<int>();

    public NoSwayEffectDef(Player owner) : base(owner) { }

    protected override string IconName => "NoSway";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/AsphodelBlessing";

    protected override void Subscribe()
    {
        State.FollowerDies += OnDeath;
        State.TurnEnding += OnTurnEnding;
    }

    protected override void Unsubscribe()
    {
        State.FollowerDies -= OnDeath;
        State.TurnEnding -= OnTurnEnding;
    }

    void OnDeath(Follower follower)
    {
        if (follower.Owner != Owner || woken.Contains(follower.GetID())) return;
        sleeping = new List<Type>(sleeping) { follower.GetType() };
    }

    void OnTurnEnding(Player player)
    {
        if (sleeping.Count == 0) return;
        List<Type> waking = sleeping;
        sleeping = new List<Type>();
        woken = new HashSet<int>(woken);
        foreach (Type type in waking)
        {
            Follower risen = BossRules.WithOneHealth((Follower)Activator.CreateInstance(type), Owner);
            woken.Add(risen.GetID());
            Queue(new SummonFollowerAction(risen));
        }
    }

    protected override string GetDescription() =>
        "No Sway: the first time each of Thanatos's Followers dies, it wakes at the end of the turn with 1 Health"
        + (sleeping.Count == 0 ? "" : ". " + sleeping.Count + " will wake this turn");
}

// ============================================================================================ the Eidolon ===

/// <summary>It wears the shape of whoever you'd most like to see.</summary>
public class WhatYouLoveTrinket : BossRuleTrinket<WhatYouLoveEffectDef>
{
    public WhatYouLoveTrinket() : base("What You Love",
        "At the start of the Eidolon's turn, it summons a copy of your Follower with the most Attack, with 1 Health", "WhatYouLove", "EchoAnathema") { }
}

public class WhatYouLoveEffectDef : GodEffect, IMarksFollowers
{
    public WhatYouLoveEffectDef(Player owner) : base(owner) { }

    protected override string IconName => "WhatYouLove";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/EchoAnathema";
    protected override bool HasStartOfTurn => true;
    public Sprite MarkSprite => Icon(IconName, BorrowedIcon);

    public override void StartOfTurn(bool simulated)
    {
        Follower loved = ActTargeting.MostAttack(Owner.GetOtherPlayer());
        if (loved != null) Queue(new SummonFollowerAction(BossRules.WithOneHealth(loved, Owner)));
    }

    public void Marked(List<Follower> into)
    {
        Follower loved = ActTargeting.MostAttack(Owner.GetOtherPlayer());
        if (loved != null) into.Add(loved);
    }

    protected override string GetDescription() =>
        "What You Love: at the start of the Eidolon's turn, it summons a copy of your Follower with the most Attack, with 1 Health";
}

// ============================================================================================= the Unseen ===

/// <summary>Someone sits on the throne again, so the dead stay below: yours too.</summary>
public class TheDeadAreMineEffectDef : GodEffect
{
    Type lastDead; // the last of the player's Followers to die since this rule last raised one
    List<Type> givenUp; // the player's tributes still to come, next first; replaced, never changed in place

    public TheDeadAreMineEffectDef(Player owner, List<Type> givenUp) : base(owner)
    {
        this.givenUp = givenUp;
    }

    protected override string IconName => "TheDeadAreMine";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/TheLostReturn";
    protected override bool HasStartOfTurn => true;

    protected override void Subscribe() => State.FollowerDies += OnDeath;
    protected override void Unsubscribe() => State.FollowerDies -= OnDeath;

    void OnDeath(Follower follower)
    {
        if (follower.Owner != Owner) lastDead = follower.GetType();
    }

    public override void StartOfTurn(bool simulated)
    {
        Type rising = lastDead;
        lastDead = null;
        if (rising == null && givenUp.Count > 0)
        {
            rising = givenUp[0];
            givenUp = givenUp.GetRange(1, givenUp.Count - 1);
        }
        if (rising != null) Summon((Follower)Activator.CreateInstance(rising));
    }

    protected override string GetDescription() =>
        "The Dead Are Mine: at the start of the Unseen's turn, the last of your Followers to die rises on its side. If none has, one you gave in tribute does"
        + (givenUp.Count == 0 ? "" : " (" + givenUp.Count + " left)");
}
