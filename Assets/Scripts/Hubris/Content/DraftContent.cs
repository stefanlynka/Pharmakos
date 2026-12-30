using System.Collections.Generic;
using UnityEngine;

// Draft content from the Hubris design pass (Docs/Design/HubrisContent.md): cards, rituals and trinkets that exist so
// the Library can show them, with their text, cost and a borrowed picture, but no effect yet. Nothing puts them into a
// run: card, ritual and trinket pools are explicit lists, and these are in none of them. When one is built, give it its
// real behaviour and drop the Draft base (keep the class name: saves store content by class name).

/// <summary>
/// Content from the Hubris design pass, built or not. The Library lists it only in builds where Hubris can be on
/// (<see cref="HubrisContent.ShownInThisBuild"/>), and its Side/Altar filters can show it alone.
/// </summary>
public interface IHubrisContent { }

/// <summary>Hubris content with no effect yet: the Library notes it as a draft.</summary>
public interface IDraftContent : IHubrisContent { }

/// <summary>Cards a draft names (the Smite an Acolyte of Zeus makes), for the Library's "See also" and hover popups.</summary>
public interface IReferencesCards
{
    void AddReferencedCards(List<Card> cards);
}

public static class HubrisContent
{
    /// <summary>
    /// Whether the Library lists Hubris content: the editor and development builds, or a release build with Hubris
    /// ticked on for it (<see cref="HubrisSettings.InReleaseBuilds"/>), or the demo. Main thread only (loads the settings asset).
    /// </summary>
    public static bool ShownInThisBuild => Debug.isDebugBuild || HubrisSettings.Get().OnInThisBuild;

    public static Dictionary<OfferingType, int> GoldCost(int gold) => new Dictionary<OfferingType, int>()
    {
        { OfferingType.Gold, gold },
        { OfferingType.Blood, 0 },
        { OfferingType.Bone, 0 },
        { OfferingType.Crop, 0 },
        { OfferingType.Scroll, 0 },
    };
}

/// <summary>A follower with its stats, text and keywords (so the Library shows their reminders), and no effect.</summary>
public abstract class DraftFollower : Follower, IDraftContent, IPlaceholderArt, IReferencesCards
{
    readonly StaticEffect[] keywords;
    readonly System.Func<Card>[] references;

    public string PlaceholderArt { get; }

    protected DraftFollower(string name, int gold, FollowerType type, int attack, int health, string text, string art,
        IconType icon = IconType.None, StaticEffect[] keywords = null, params System.Func<Card>[] references) : base()
    {
        Costs = HubrisContent.GoldCost(gold);
        OverrideName = name;
        Type = type;
        SetBaseStats(attack, health);
        Text = text;
        Icon = icon;
        PlaceholderArt = art;
        this.keywords = keywords;
        this.references = references;
        SetupInnateEffects();
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        if (keywords == null) return;
        foreach (StaticEffect keyword in keywords)
            InnateEffects.Add(new StaticEffectDef(EffectTarget.Self, keyword));
    }

    public void AddReferencedCards(List<Card> cards)
    {
        if (references == null) return;
        foreach (System.Func<Card> make in references) cards.Add(make());
    }
}

/// <summary>
/// A built Hubris follower: real behaviour, its painting still borrowed. Each card adds its effects in
/// <see cref="Follower.SetupInnateEffects"/> after calling base. Not a draft, so the Library treats it as Hubris content
/// without the draft note; nothing puts it into a run until a pool lists it.
/// </summary>
public abstract class BuiltFollower : Follower, IHubrisContent, IPlaceholderArt, IReferencesCards
{
    readonly StaticEffect[] keywords;
    readonly System.Func<Card>[] references;

    public string PlaceholderArt { get; }

    protected BuiltFollower(string name, int gold, FollowerType type, int attack, int health, string text, string art,
        IconType icon = IconType.None, StaticEffect[] keywords = null, params System.Func<Card>[] references) : base()
    {
        Costs = HubrisContent.GoldCost(gold);
        OverrideName = name;
        Type = type;
        SetBaseStats(attack, health);
        Text = text;
        Icon = icon;
        PlaceholderArt = art;
        this.keywords = keywords;
        this.references = references;
        SetupInnateEffects();
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        if (keywords == null) return;
        foreach (StaticEffect keyword in keywords)
            InnateEffects.Add(new StaticEffectDef(EffectTarget.Self, keyword));
    }

    public void AddReferencedCards(List<Card> cards)
    {
        if (references == null) return;
        foreach (System.Func<Card> make in references) cards.Add(make());
    }
}

/// <summary>A built Hubris spell (see <see cref="BuiltFollower"/>). Override <see cref="Spell.Play"/> and call base first.</summary>
public abstract class BuiltSpell : Spell, IHubrisContent, IPlaceholderArt, IReferencesCards
{
    readonly System.Func<Card>[] references;

    public string PlaceholderArt { get; }

    protected BuiltSpell(string name, int gold, string text, string art, params System.Func<Card>[] references)
    {
        Costs = HubrisContent.GoldCost(gold);
        OverrideName = name;
        Text = text;
        PlaceholderArt = art;
        HasTargets = false;
        this.references = references;
    }

    public void AddReferencedCards(List<Card> cards)
    {
        if (references == null) return;
        foreach (System.Func<Card> make in references) cards.Add(make());
    }
}

/// <summary>
/// "5x each turn": a counter that starts over each turn (<see cref="GameState.TurnIndex"/>). A plain struct, so an
/// effect's MemberwiseClone copy carries it into the AI's state copies.
/// </summary>
public struct PerTurnCap
{
    public const int Times = 5;

    /// <summary>How every card and trinket with this cap words it, at the end of its text.</summary>
    public const string Text = "(5x per turn)";

    int turn;
    int used;

    /// <summary>True (and counts it) if this turn still has a use left.</summary>
    public bool TryUse(GameState gameState, int times = Times)
    {
        if (turn != gameState.TurnIndex)
        {
            turn = gameState.TurnIndex;
            used = 0;
        }
        if (used >= times) return false;
        used++;
        return true;
    }

    /// <summary>Uses spent this turn (the AI's state signature needs it).</summary>
    public int UsedThisTurn(GameState gameState) => turn == gameState.TurnIndex ? used : 0;

    /// <summary>The text with the uses left this turn: "(5x per turn. 4 left)", kept on one line.</summary>
    public string CountedIn(string text, GameState gameState) =>
        text.Replace(Text, "<nobr>(" + Times + "x per turn. " + (Times - UsedThisTurn(gameState)) + " left)</nobr>");

    /// <summary>A follower's own text, counted while it's in a row (in hand and in rewards it has all its uses).</summary>
    public string TextOf(Follower follower)
    {
        Player owner = follower.Owner;
        return owner?.GameState != null && owner.BattleRow != null && owner.BattleRow.Followers.Contains(follower)
            ? CountedIn(follower.Text, owner.GameState)
            : follower.Text;
    }
}

/// <summary>A spell with its cost and text, and no effect.</summary>
public abstract class DraftSpell : Spell, IDraftContent, IPlaceholderArt, IReferencesCards
{
    readonly System.Func<Card>[] references;

    public string PlaceholderArt { get; }

    protected DraftSpell(string name, int gold, string text, string art, params System.Func<Card>[] references)
    {
        Costs = HubrisContent.GoldCost(gold);
        OverrideName = name;
        Text = text;
        PlaceholderArt = art;
        HasTargets = false;
        this.references = references;
    }

    public void AddReferencedCards(List<Card> cards)
    {
        if (references == null) return;
        foreach (System.Func<Card> make in references) cards.Add(make());
    }
}

/// <summary>
/// A ritual with its cost and text, and no effect. It can't be used, so one put on a test altar does nothing rather
/// than taking offerings for nothing. Its god (and altar look) comes from the class name, as for every ritual.
/// </summary>
public abstract class DraftRitual : Ritual, IDraftContent
{
    protected DraftRitual(string name, string text, int blood = 0, int bone = 0, int crop = 0, int scroll = 0)
    {
        Name = name;
        Description = text;
        NeedsTargets = false;
        Costs = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Blood, blood },
            { OfferingType.Bone, bone },
            { OfferingType.Crop, crop },
            { OfferingType.Scroll, scroll },
        };
    }

    public override bool CanPlay() => false;
}

/// <summary>What a Hubris trinket is: its group in the Library (trinkets with the player's, then favours, blessings and anathemas).</summary>
public enum DraftTrinketKind { Trinket, Favour, Blessing, Anathema }

/// <summary>
/// A Hubris trinket, draft or built (<see cref="DraftTrinket"/>, <see cref="HubrisTrinket{T}"/>): its Library group and
/// its design-page ID, which orders it within the group.
/// </summary>
public interface IHubrisTrinket : IHubrisContent
{
    DraftTrinketKind Kind { get; }
    string SortKey { get; }
}

/// <summary>
/// A trinket, favour, blessing or anathema with its text and a borrowed icon, and no effect. The Library shows a
/// trinket's description only, so a draft's starts with its name and where it comes from.
/// </summary>
public abstract class DraftTrinket : Trinket<DraftTrinketEffectDef>, IDraftContent, IHubrisTrinket
{
    public DraftTrinketKind Kind { get; }
    /// <summary>The design page's ID (B01, T05...): the Library's order within a group.</summary>
    public string SortKey { get; }
    readonly string iconPath;

    /// <param name="source">The god (blessings) or sinner (anathemas) it belongs to, or null. Shown after its name.</param>
    /// <param name="iconPath">A Resources path to borrow an icon from, e.g. "Images/Icons/Trinkets/LyreOfApollo".</param>
    protected DraftTrinket(DraftTrinketKind kind, string sortKey, string source, string name, string text, string iconPath)
    {
        Kind = kind;
        SortKey = sortKey;
        this.iconPath = iconPath;
        Name = name;
        RepeatTrinket = false;
        AvailableAsStartingTrinket = false;

        // The Library's trinket cells are small: one title line, with the god or sinner in brackets.
        Description = HubrisHeading.For(name, source) + "\n" + text;
    }

    public override PlayerEffectDescriptionData GetDescriptionData()
    {
        // Its own icon (Images/Icons/Trinkets/{class name}, found by the base) once it has one; until then, the borrowed one.
        PlayerEffectDescriptionData data = base.GetDescriptionData();
        if (data.Icon == null) data.Icon = Resources.Load<Sprite>(iconPath);
        return data;
    }
}

/// <summary>The effect every draft trinket shares: none.</summary>
public class DraftTrinketEffectDef : TrinketPlayerEffect
{
    public DraftTrinketEffectDef(Player owner)
    {
        Owner = owner;
        TargetPlayer = owner;
    }

    public override void Apply() { }

    public override void Unapply() { }

    public override PlayerEffect DeepCopy(Player newOwner)
    {
        DraftTrinketEffectDef copy = (DraftTrinketEffectDef)MemberwiseClone();
        copy.Owner = newOwner.GameState.GetTargetByID<Player>(Owner.GetID());
        copy.TargetPlayer = newOwner.GameState.GetTargetByID<Player>(TargetPlayer.GetID());
        return copy;
    }

    protected override string GetDescription() => "A draft: no effect yet";
}

/// <summary>The opening of a favour's, blessing's or anathema's text: its name, and under it, smaller, whose it is.</summary>
public static class HubrisHeading
{
    public static string For(string name, string source)
    {
        string heading = "<b>" + name + "</b>";
        return string.IsNullOrEmpty(source) ? heading
            : heading + "\n<size=80%><i>" + char.ToUpperInvariant(source[0]) + source.Substring(1) + "</i></size>";
    }
}
