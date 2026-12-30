
using System.Collections.Generic;

// Twist of Fate gifts only enemies get. Enemies have no offerings and no rituals (Player.LoadDetails), and Twist of Fate is
// the one way they grow during a fight, so each gift has to work alone and stack when it comes again.
// Shown in the Library as the enemy's (LibrarySettings.EnemyTrinkets), never handed to the player.

public abstract class EnemyTwistTrinket<T> : Trinket<T> where T : GodEffect
{
    readonly string iconName, borrowedIcon;

    protected EnemyTwistTrinket(string name, string description, string iconName, string borrowedIcon)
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

/// <summary>Some of the owner's Followers have +1 Attack: those already in the row when the gift comes, and each one that joins it later.</summary>
public abstract class KindredEffectDef : GodEffect
{
    // The AI's copies take this over, so a copy's Apply doesn't hand the row its Attack again.
    bool rowBlessed;

    protected KindredEffectDef(Player owner) : base(owner) { }

    protected abstract bool Favours(Follower follower);

    protected override void OnApply()
    {
        if (rowBlessed) return;
        rowBlessed = true;
        foreach (Follower follower in Owner.BattleRow.Followers)
            Bless(follower);
    }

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
        if (follower.Owner == Owner && Favours(follower))
            Queue(new ChangeStatsAction(follower, 1, 0));
    }
}

// ------------------------------------------------------------------------------------------------ the Caves ---

public class EchidnasBroodTrinket : EnemyTwistTrinket<EchidnasBroodEffectDef>
{
    public EchidnasBroodTrinket() : base("Echidna's Brood", "Your Monsters have +1 Attack", "EchidnasBrood", "GaiasBroodBlessing") { }
}

public class EchidnasBroodEffectDef : KindredEffectDef
{
    public EchidnasBroodEffectDef(Player owner) : base(owner) { }
    protected override string IconName => "EchidnasBrood";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/GaiasBroodBlessing";
    protected override bool Favours(Follower follower) => follower.Type == Follower.FollowerType.Monster;
    protected override string GetDescription() => new EchidnasBroodTrinket().Description;
}

// ---------------------------------------------------------------------------------------------------- Aeaea ---

public class CircesWineTrinket : EnemyTwistTrinket<CircesWineEffectDef>
{
    public CircesWineTrinket() : base("Circe's Wine", "Your Beasts have +1 Attack", "CircesWine", "TheEndlessKraterBlessing") { }
}

public class CircesWineEffectDef : KindredEffectDef
{
    public CircesWineEffectDef(Player owner) : base(owner) { }
    protected override string IconName => "CircesWine";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/TheEndlessKraterBlessing";
    protected override bool Favours(Follower follower) => follower.Type == Follower.FollowerType.Beast;
    protected override string GetDescription() => new CircesWineTrinket().Description;
}

// --------------------------------------------------------------------------------------------- the tutorial ---

/// <summary>The gift of the tutorial's Twist of Fate: plain, and visible at once on the row.</summary>
public class FavourOfTheGodsTrinket : EnemyTwistTrinket<FavourOfTheGodsEffectDef>
{
    public FavourOfTheGodsTrinket() : base("Favour of the Gods", "Your Followers have +1 Attack", "FavourOfTheGods", "TheWarCryBlessing") { }
}

public class FavourOfTheGodsEffectDef : KindredEffectDef
{
    public FavourOfTheGodsEffectDef(Player owner) : base(owner) { }
    protected override string IconName => "FavourOfTheGods";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/TheWarCryBlessing";
    protected override bool Favours(Follower follower) => true;
    protected override string GetDescription() => new FavourOfTheGodsTrinket().Description;
}

// -------------------------------------------------------------------------------------------------- Colchis ---

public class SownTeethTrinket : EnemyTwistTrinket<SownTeethEffectDef>
{
    public SownTeethTrinket() : base("Sown Teeth", "At the start of your turn, summon a 1/1 Peltast", "SownTeeth", "TheBite") { }
}

public class SownTeethEffectDef : GodEffect
{
    public SownTeethEffectDef(Player owner) : base(owner) { }
    protected override string IconName => "SownTeeth";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/TheBite";
    protected override bool HasStartOfTurn => true;
    public override void StartOfTurn(bool simulated) => Summon(new Peltast());
    protected override string GetDescription() => new SownTeethTrinket().Description;
}

// -------------------------------------------------------------------------------------- Asphodel, Thanatos ---

public class TheCountlessDeadTrinket : EnemyTwistTrinket<TheCountlessDeadEffectDef>
{
    public TheCountlessDeadTrinket() : base("The Countless Dead", "At the start of your turn, summon a 1/1 Nameless Dead", "TheCountlessDead", "AsphodelBlessing") { }
}

public class TheCountlessDeadEffectDef : GodEffect
{
    public TheCountlessDeadEffectDef(Player owner) : base(owner) { }
    protected override string IconName => "TheCountlessDead";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/AsphodelBlessing";
    protected override bool HasStartOfTurn => true;
    public override void StartOfTurn(bool simulated) => Summon(new NamelessDead());
    protected override string GetDescription() => new TheCountlessDeadTrinket().Description;
}

// ---------------------------------------------------------------------------------------------- the Gorgons ---

public class StoneGazeTrinket : EnemyTwistTrinket<StoneGazeEffectDef>
{
    public StoneGazeTrinket() : base("Stone Gaze", "At the start of your turn, the enemy Follower with the most Attack loses 1 Attack", "StoneGaze", "ArgussEyesBlessing") { }
}

public class StoneGazeEffectDef : GodEffect
{
    public StoneGazeEffectDef(Player owner) : base(owner) { }
    protected override string IconName => "StoneGaze";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/ArgussEyesBlessing";
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated)
    {
        Follower strongest = ActTargeting.MostAttack(Owner.GetOtherPlayer());
        if (strongest != null && strongest.GetCurrentAttack() > 0)
            Queue(new ChangeStatsAction(strongest, -1, 0));
    }

    protected override string GetDescription() => new StoneGazeTrinket().Description;
}

// ---------------------------------------------------------------------------------------------------- Lethe ---

public class TheRiverKeepsTrinket : EnemyTwistTrinket<TheRiverKeepsEffectDef>
{
    public TheRiverKeepsTrinket() : base("The River Keeps", "At the start of your turn, gain a copy of a random card from your opponent's deck. It costs 1 less", "TheRiverKeeps", "WatersOfLethe") { }
}

public class TheRiverKeepsEffectDef : GodEffect
{
    public TheRiverKeepsEffectDef(Player owner) : base(owner) { }
    protected override string IconName => "TheRiverKeeps";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/WatersOfLethe";
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated)
    {
        Player opponent = Owner.GetOtherPlayer();
        if (opponent.DeckBlueprint.Count > 0)
            Queue(new StealCardAction(Owner, opponent));
    }

    protected override string GetDescription() => new TheRiverKeepsTrinket().Description;
}

// -------------------------------------------------------------------------------------------- the River of Fire ---

public class TheRiverBurnsTrinket : EnemyTwistTrinket<TheRiverBurnsEffectDef>
{
    public TheRiverBurnsTrinket() : base("The River Burns", "At the start of your turn, deal 1 damage to all enemies", "TheRiverBurns", "FennelStalkBlessing") { }
}

public class TheRiverBurnsEffectDef : GodEffect
{
    public TheRiverBurnsEffectDef(Player owner) : base(owner) { }
    protected override string IconName => "TheRiverBurns";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/FennelStalkBlessing";
    protected override bool HasStartOfTurn => true;

    public override void StartOfTurn(bool simulated)
    {
        Player opponent = Owner.GetOtherPlayer();
        foreach (Follower follower in new List<Follower>(opponent.BattleRow.Followers))
            Queue(new DealDamageAction(Owner, follower, 1));
        Queue(new DealDamageAction(Owner, opponent, 1));
    }

    protected override string GetDescription() => new TheRiverBurnsTrinket().Description;
}

// ----------------------------------------------------------------------------------------------- the Judges ---

public class TheVerdictTrinket : EnemyTwistTrinket<TheVerdictEffectDef>
{
    public TheVerdictTrinket() : base("The Verdict", "At the start of your turn, deal 1 damage to your opponent", "TheVerdict", "ThreeJudgments") { }
}

public class TheVerdictEffectDef : GodEffect
{
    public TheVerdictEffectDef(Player owner) : base(owner) { }
    protected override string IconName => "TheVerdict";
    protected override string BorrowedIcon => "Images/Icons/Trinkets/ThreeJudgments";
    protected override bool HasStartOfTurn => true;
    public override void StartOfTurn(bool simulated) => Queue(new DealDamageAction(Owner, Owner.GetOtherPlayer(), 1));
    protected override string GetDescription() => new TheVerdictTrinket().Description;
}

// ------------------------------------------------------------------------ lasting rituals as gifts (see AresMajorTrinket) ---

/// <summary>Delphi: grants the effect of the ApolloMajor Ritual.</summary>
public class ApolloMajorTrinket : Trinket<ApolloMajorEffectDef>
{
    public ApolloMajorTrinket()
    {
        Name = "Apollo Major";
        Description = "When you play a Spell, your next Follower costs 1 less";
        AvailableAsStartingTrinket = false;
    }
}

/// <summary>The Throne and the Unseen: grants the effect of the HadesMajor Ritual.</summary>
public class HadesMajorTrinket : Trinket<HadesMajorEffectDef>
{
    public HadesMajorTrinket()
    {
        Name = "Hades Major";
        Description = "At the end of each of your turns, summon a copy of the last Follower that died";
        AvailableAsStartingTrinket = false;
    }
}
