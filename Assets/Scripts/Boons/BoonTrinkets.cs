// The boss boons of Docs/Design/StoryAndActs.md, section 7: what beating a boss unlocks, one of which can be brought into
// a run. Each changes the run (the map, rewards, gods, the Styx), never the fight, so their player effects do nothing;
// the run asks BossBoons whether one is carried. Strings of Fate and Gates Beyond are in TrinketList. Saves store
// trinkets by class name: don't rename these.

/// <summary>One of the new boons. The Library leaves these out of a build where boons are off (ActSettings.Boons).</summary>
public interface IBoonContent { }

public abstract class BoonTrinket<T> : Trinket<T>, IBoonContent where T : BoonTrinketEffect
{
    protected BoonTrinket(string name, string text)
    {
        Name = name;
        Description = text;
        RepeatTrinket = false;
        AvailableAsStartingTrinket = false;
    }
}

/// <summary>Shows the boon beside the player's portrait in a fight, and does nothing there.</summary>
public abstract class BoonTrinketEffect : TrinketPlayerEffect
{
    readonly string text;

    protected BoonTrinketEffect(Player owner, string text)
    {
        Owner = owner;
        TargetPlayer = owner;
        this.text = text;
    }

    public override void Apply() { }
    public override void Unapply() { }

    public override PlayerEffect DeepCopy(Player newOwner)
    {
        BoonTrinketEffect copy = (BoonTrinketEffect)MemberwiseClone();
        copy.Owner = newOwner.GameState.GetTargetByID<Player>(Owner.GetID());
        copy.TargetPlayer = newOwner.GameState.GetTargetByID<Player>(TargetPlayer.GetID());
        return copy;
    }

    protected override string GetDescription() => text;
}

/// <summary>The Serpent's. The reach is OverworldMapController's; each event also tells a memory (SerpentMemories).</summary>
public class WhatTheSerpentSawTrinket : BoonTrinket<WhatTheSerpentSawTrinketEffectDef>
{
    public const string Text = "After an event, your next move can reach one hex further to either side";
    public WhatTheSerpentSawTrinket() : base("What the Serpent Saw", Text) { }
}
public class WhatTheSerpentSawTrinketEffectDef : BoonTrinketEffect
{
    public WhatTheSerpentSawTrinketEffectDef(Player owner) : base(owner, WhatTheSerpentSawTrinket.Text) { }
}

/// <summary>Argus's. OverworldMapController decides what waits ahead early; WatchmanLabels shows it.</summary>
public class TheWatchmanTrinket : BoonTrinket<TheWatchmanTrinketEffectDef>
{
    public const string Text = "On the map, you can see which fight or event waits on the hexes ahead";
    public TheWatchmanTrinket() : base("The Watchman", Text) { }
}
public class TheWatchmanTrinketEffectDef : BoonTrinketEffect
{
    public TheWatchmanTrinketEffectDef(Player owner) : base(owner, TheWatchmanTrinket.Text) { }
}

/// <summary>The Judges'. CardGainRewardHandler.</summary>
public class ThreeJudgmentsTrinket : BoonTrinket<ThreeJudgmentsTrinketEffectDef>
{
    public const string Text = "After a fight, take three cards instead of two";
    public ThreeJudgmentsTrinket() : base("Three Judgments", Text) { }
}
public class ThreeJudgmentsTrinketEffectDef : BoonTrinketEffect
{
    public ThreeJudgmentsTrinketEffectDef(Player owner) : base(owner, ThreeJudgmentsTrinket.Text) { }
}

/// <summary>The Eidolon's. Controller.GoToGodReward. Offered only where Hubris is on.</summary>
public class TwoFacesTrinket : BoonTrinket<TwoFacesTrinketEffectDef>
{
    public const string Text = "When you beat a God, take two blessings instead of one, and both anathemas";
    public TwoFacesTrinket() : base("Two Faces", Text) { }
}
public class TwoFacesTrinketEffectDef : BoonTrinketEffect
{
    public TwoFacesTrinketEffectDef(Player owner) : base(owner, TwoFacesTrinket.Text) { }
}

/// <summary>Thanatos's. BossBoons.LeaveBehind.</summary>
public class WhatYouLeaveBehindTrinket : BoonTrinket<WhatYouLeaveBehindTrinketEffectDef>
{
    public const string Text = "Trinkets you're offered but don't take wait at the Styx";
    public WhatYouLeaveBehindTrinket() : base("What You Leave Behind", Text) { }
}
public class WhatYouLeaveBehindTrinketEffectDef : BoonTrinketEffect
{
    public WhatYouLeaveBehindTrinketEffectDef(Player owner) : base(owner, WhatYouLeaveBehindTrinket.Text) { }
}

/// <summary>The Throne's. BossBoons.DrawForTheRoad and ActBosses.</summary>
public class TheRoadNotTakenTrinket : BoonTrinket<TheRoadNotTakenTrinketEffectDef>
{
    public const string Text = "Start with two random boss boons, even ones you haven't unlocked. Their bosses don't appear on the map";
    public TheRoadNotTakenTrinket() : base("The Road Not Taken", Text) { }
}
public class TheRoadNotTakenTrinketEffectDef : BoonTrinketEffect
{
    public TheRoadNotTakenTrinketEffectDef(Player owner) : base(owner, TheRoadNotTakenTrinket.Text) { }
}
