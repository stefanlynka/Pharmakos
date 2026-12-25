using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The Throne's second fight (Docs/Design/StoryAndActs.md): when the Throne falls, the turn ends, its row is swept away
/// and the Unseen stands up in its place, in the same fight. Works the way a Hecatomb's god arrives (HubrisRules): the
/// enemy's death is held, and the arrival is queued as a turn ends, followed by a fresh EndTurnAction.
/// </summary>
public static class BossPhases
{
    const int BroughtAtOnce = 3;

    static bool armed;      // this fight has a second phase still to come
    static bool fallen;     // the Throne is down; the Unseen comes as this turn ends
    static bool underway;   // it's arriving

    /// <summary>While this is true the enemy's death doesn't end the fight (Controller's death checks).</summary>
    public static bool HoldsEnemyDeath => fallen || underway;

    /// <summary>The Unseen has taken the Throne's place in this fight.</summary>
    public static bool InSecondPhase { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => armed = fallen = underway = InSecondPhase = false;

    /// <summary>Controller.LoadLevel, once the enemy is loaded.</summary>
    public static void OnFightStart(ProgressionHandler.DeckName enemy)
    {
        ResetStatics();
        armed = enemy == ProgressionHandler.DeckName.Throne && ActSettings.Get().BossesOn;
    }

    /// <summary>Player.ChangeHealth on the live enemy: on the player's turn, the Throne's fall ends the turn at once.</summary>
    public static void OnEnemyHealthChanged(Player enemy)
    {
        if (!armed || fallen || enemy.Health > 0 || enemy.GameState == null || enemy.GameState.IsSimulated) return;
        armed = false;
        fallen = true;
        if (enemy.GameState.Human.IsMyTurn && enemy.GameState.Human.Health > 0)
            Controller.Instance.TryEndTurn();
    }

    /// <summary>
    /// EndTurnAction, as either side's turn ends. If the Throne has fallen, queues the Unseen's arrival and a fresh
    /// EndTurnAction, and returns true: the caller then stops without ending the turn.
    /// </summary>
    public static bool TryQueueArrival(Player endingTurn, bool simulated)
    {
        if (simulated || !fallen || endingTurn.GameState.Human.Health <= 0) return false;
        GameState state = endingTurn.GameState;
        fallen = false;
        underway = true;

        state.ActionHandler.AddAction(new ThroneFallsAction());
        if (state.AI.BattleRow.Followers.Count > 0)
            state.ActionHandler.AddAction(new GodSweepAction(state.AI.BattleRow.Followers));
        state.ActionHandler.AddAction(new UnseenRisesAction(state.AI, endingTurn));
        return true;
    }

    public static void OnArrivalDone()
    {
        underway = false;
        InSecondPhase = true;
        if (!Controller.Instance.IsTestChamber) EncounterRecord.Note(ProgressionHandler.DeckName.Unseen); // its Compendium page
    }

    /// <summary>
    /// The Unseen: who it brings (the strongest of what you gave up this run, or the nameless dead if you gave nothing),
    /// the rest of your tributes in the order its rule will raise them, and its deck.
    /// </summary>
    public static PlayerDetails Unseen(out List<Type> stillToCome)
    {
        var given = new List<Follower>(Controller.Instance.SacrificedFollowers);
        given.Sort((a, b) =>
        {
            int cost = b.Costs[OfferingType.Gold].CompareTo(a.Costs[OfferingType.Gold]);
            return cost != 0 ? cost : (b.BaseAttack + b.BaseHealth).CompareTo(a.BaseAttack + a.BaseHealth);
        });

        PlayerDetails details = Controller.Instance.ProgressionHandler.DetailsByDeckName[ProgressionHandler.DeckName.Unseen];
        details.BaseHealth = ActSettings.Get().UnseenHealth;

        var row = new List<Follower>();
        for (int i = 0; i < BroughtAtOnce; i++)
            row.Add(i < given.Count ? (Follower)given[i].MakeBaseCopy() : new NamelessDead());
        details.StartingBattleRow[ProgressionHandler.BossPoolNumber] = row;

        stillToCome = new List<Type>();
        for (int i = BroughtAtOnce; i < given.Count; i++) stillToCome.Add(given[i].GetType());
        return details;
    }
}

/// <summary>The Throne is down. Changes nothing itself: its animation darkens the board and puts out the portrait.</summary>
public class ThroneFallsAction : GameAction
{
    public override GameAction DeepCopy(Player newOwner) => (ThroneFallsAction)MemberwiseClone();

    public override List<AnimationAction> GetAnimationActions() => new List<AnimationAction> { new ThroneFallsAnimation(this) };

    public override void LogAction() => Debug.LogWarning("ThroneFallsAction");
}

/// <summary>The Unseen takes the Throne's place (see GodArrivesAction, whose steps these are) and the turn that was ending ends.</summary>
public class UnseenRisesAction : GameAction
{
    Player enemy;
    Player endingTurn;
    List<Card> removedHand = new List<Card>();

    public UnseenRisesAction(Player enemy, Player endingTurn)
    {
        this.enemy = enemy;
        this.endingTurn = endingTurn;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        UnseenRisesAction copy = (UnseenRisesAction)MemberwiseClone();
        copy.enemy = newOwner.GameState.GetTargetByID<Player>(enemy.GetID());
        copy.endingTurn = newOwner.GameState.GetTargetByID<Player>(endingTurn.GetID());
        copy.removedHand = new List<Card>();
        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        PlayerDetails details = BossPhases.Unseen(out List<Type> stillToCome);
        HubrisGods.DressAs(enemy, details, ProgressionHandler.BossPoolNumber, new TheDeadAreMineEffectDef(enemy, stillToCome),
            out List<Follower> entering, out removedHand);
        BossPhases.OnArrivalDone();

        // This action's animation (the new face, altars and health) goes in the queue before what follows.
        base.Execute(simulated);

        ActionHandler handler = enemy.GameState.ActionHandler;
        for (int i = 0; i < entering.Count; i++)
        {
            Follower follower = entering[i];
            follower.Init(enemy);
            handler.AddAction(new SummonFollowerAction(follower, i, false));
            follower.PlayedThisTurn = false;
        }
        enemy.DrawHand();
        handler.AddAction(new EndTurnAction(endingTurn));
    }

    public override List<AnimationAction> GetAnimationActions()
    {
        var animations = new List<AnimationAction>();
        if (removedHand.Count > 0)
        {
            var discards = new List<AnimationAction>();
            foreach (Card card in removedHand) discards.Add(new RemoveCardAnimation(this, card));
            animations.Add(new TogetherAnimation(this, discards, 0.1f));
        }
        animations.Add(new UnseenRisesAnimation(this, enemy));
        return animations;
    }

    public override void LogAction() => Debug.LogWarning("UnseenRisesAction");
}

/// <summary>The board goes dark, the Throne's picture goes out, and the banner says it's empty no longer.</summary>
public class ThroneFallsAnimation : AnimationAction
{
    public const float Dark = 0.75f;

    public ThroneFallsAnimation(GameAction gameAction) : base(gameAction) { }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);
        // The killing blow held the board's cards for a defeat that isn't coming.
        Controller.Instance.ReleaseCombatCardHoldIfDefeatNotStarted();

        SpriteRenderer portrait = UnseenRisesAnimation.PortraitOf(Controller.Instance.CanonGameState.AI);
        HubrisSounds.Relents();
        ScreenShakeHandler.Shake(1f, 0.8f);
        float from = HubrisBanner.Darkness;
        Sequence sequence = new Sequence();
        sequence.Add(new Tween(p =>
        {
            HubrisBanner.SetDarkness(Mathf.Lerp(from, Dark, p));
            if (portrait != null) portrait.color = Color.Lerp(Color.white, Color.black, p);
        }, 0, 1, 1.1f));
        sequence.Add(new Tween(_ => { }, 0, 1, 0.5f));
        sequence.Add(new SequenceAction(CallCallback));
        sequence.Start();
    }

    protected override void Log() => Debug.LogWarning("ThroneFallsAnimation");
}

/// <summary>Out of the dark: the Unseen's face, name, health, altars and rule.</summary>
public class UnseenRisesAnimation : AnimationAction
{
    readonly Player enemy;
    readonly int health;

    public UnseenRisesAnimation(GameAction gameAction, Player enemy) : base(gameAction)
    {
        this.enemy = enemy;
        health = enemy.Health;
    }

    public static SpriteRenderer PortraitOf(Player player)
    {
        ViewPlayer view = View.Instance.GetViewPlayer(player);
        return view != null && view.ViewPlayerPortrait != null ? view.ViewPlayerPortrait.PortraitRenderer : null;
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);
        ViewPlayer view = View.Instance.GetViewPlayer(enemy);
        SpriteRenderer portrait = PortraitOf(enemy);
        if (view != null)
        {
            HubrisHud.DressPortrait(view.ViewPlayerPortrait, "Unseen");
            view.SetHealth(health);
            view.SetHeartStrings(0, Player.MaxHeartStrings);
            view.ViewMinorRitual.Init(enemy.MinorRitual);
            view.ViewMajorRitual.Init(enemy.MajorRitual);
            View.Instance.UpdateResources(enemy);
        }

        // The face comes up out of the black first, while the board is still dark; then the name.
        Sequence face = new Sequence();
        face.Add(new Tween(p =>
        {
            if (portrait != null) portrait.color = Color.Lerp(Color.black, Color.white, p);
        }, 0, 1, 0.9f));
        face.Add(new SequenceAction(() =>
        {
            View.Instance.UpdatePlayerBuffs();
            HubrisSounds.Land("Unseen");
            HubrisSounds.Arrived();
            ScreenShakeHandler.Shake(1.4f, 0.7f);
            string title = Controller.Instance.ProgressionHandler.DetailsByDeckName[ProgressionHandler.DeckName.Unseen].FightDisplayName;
            HubrisBanner.Show(title, ThroneFallsAnimation.Dark, 1.4f, null, CallCallback, HubrisBanner.Middle);
        }));
        face.Start();
    }

    protected override void Log() => Debug.LogWarning("UnseenRisesAnimation");
}
