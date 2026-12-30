using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameState
{
    public static int starterSeed;
    //
    // Deep copied
    //
    public ActionHandler ActionHandler = new ActionHandler();
    public Player Human;
    public Player AI;
    public int CurrentTeamID = 0; // Human:0   AI:1
    public int HighestTargetID {  get; private set; }
    public Dictionary<int, ITarget> TargetsByID = new Dictionary<int, ITarget>();

    public void FireFollowerEnters(Follower follower) { if (FollowerEnters != null) FollowerEnters(follower); }
    public Action<Follower> FollowerEnters;
    public void FireFollowerDies(Follower follower) { if (FollowerDies != null) FollowerDies(follower); }
    public Action<Follower> FollowerDies;
    // A follower left the board without dying (Aphrodite's elopement): no death triggers, but rows and auras change.
    public void FireFollowerLeaves(Follower follower) { if (FollowerLeaves != null) FollowerLeaves(follower); }
    public Action<Follower> FollowerLeaves;
    public void FireFollowerSacrificed(Follower follower) { if (FollowerSacrificed != null) FollowerSacrificed(follower); }
    public Action<Follower> FollowerSacrificed;
    public void FireFollowerAttacked(Follower attacker) { if (FollowerAttacked != null) FollowerAttacked(attacker); }
    public Action<Follower> FollowerAttacked;
    // A follower is attacked by another (fired as the attack is declared, before On Attacked effects resolve).
    public void FireFollowerIsAttacked(Follower defender, Follower attacker) { if (FollowerIsAttacked != null) FollowerIsAttacked(defender, attacker); }
    public Action<Follower, Follower> FollowerIsAttacked;
    public void FireFollowerHealthChanges(Follower follower, int change) { if (FollowerHealthChanges != null) FollowerHealthChanges(follower); }
    public Action<Follower> FollowerHealthChanges;

    public void FireSpellPlayed(Spell spell) { if (SpellPlayed != null) SpellPlayed(spell); }
    public Action<Spell> SpellPlayed;
    public void FireRitualUsed(Ritual ritual) { if (RitualUsed != null) RitualUsed(ritual); }
    public Action<Ritual> RitualUsed;
    public void FireCardDiscarded(Player player, Card card) { if (CardDiscarded != null) CardDiscarded(player, card); }
    public Action<Player, Card> CardDiscarded;
    // Hubris rewards (Assets/Scripts/Hubris/Rewards): an offering was made (amount > 0), a player's life changed (after the
    // change; source as given to ChangeHealth), a ritual is about to resolve on its target, a follower was played from
    // hand (not summoned), a follower switched sides.
    public void FireOfferingMade(Player player, OfferingType type, int amount) { OfferingMade?.Invoke(player, type, amount); }
    public Action<Player, OfferingType, int> OfferingMade;
    public void FirePlayerHealthChanged(Player player, ITarget source, int change) { PlayerHealthChanged?.Invoke(player, source, change); }
    public Action<Player, ITarget, int> PlayerHealthChanged;
    public void FireRitualCast(Ritual ritual, ITarget target) { RitualCast?.Invoke(ritual, target); }
    public Action<Ritual, ITarget> RitualCast;
    public void FireFollowerPlayed(Follower follower) { FollowerPlayed?.Invoke(follower); }
    public Action<Follower> FollowerPlayed;
    public void FireFollowerSwitchedSides(Follower follower) { FollowerSwitchedSides?.Invoke(follower); }
    public Action<Follower> FollowerSwitchedSides;
    // A follower ran away with another (Aphrodite Minor), after both have left the board.
    public void FireFollowerEloped(Follower follower, Follower partner) { FollowerEloped?.Invoke(follower, partner); }
    public Action<Follower, Follower> FollowerEloped;
    // A player's end of turn begins, before their hand is discarded or refilled and before end-of-turn effects.
    public void FireTurnEnding(Player player) { TurnEnding?.Invoke(player); }
    public Action<Player> TurnEnding;

    // A follower dealt another the damage that brought it to 0 health (before its On Kill effects).
    public void FireFollowerKilled(Follower killer, Follower killed) { FollowerKilled?.Invoke(killer, killed); }
    public Action<Follower, Follower> FollowerKilled;
    // Damage brought a follower to 0 health or less. Source as given to ChangeHealth (a follower, or the player whose spell,
    // ritual or trinket it was); excess is the damage beyond what was needed (0: exactly enough).
    public void FireFollowerDealtLethal(ITarget source, Follower killed, int excess) { FollowerDealtLethal?.Invoke(source, killed, excess); }
    public Action<ITarget, Follower, int> FollowerDealtLethal;
    // A spell's own damage got through to a follower or a player (once per hit).
    public void FireSpellDealtDamage(Spell spell, ITarget target) { SpellDealtDamage?.Invoke(spell, target); }
    public Action<Spell, ITarget> SpellDealtDamage;

    public Follower LastFollowerThatDied = null;
    public int FollowerDeathsThisTurn = 0;
    /// <summary>Counts turns (both players') this fight; per-turn caps ("5 times a turn") compare against it.</summary>
    public int TurnIndex = 0;
    public bool IsSimulated = false;

    public CustomRandom RNG;

    //
    // Not Deep Copied
    //

    public Player CurrentPlayer { get
        {
            return CurrentTeamID == Human.PlayerID ? Human : AI;
        } 
    }

    public GameState()
    {

    }

    public GameState(Player human, Player ai) : this(human, ai, Controller.GetRandomMetaSeed())
    {
    }

    public GameState(Player human, Player ai, int rngSeed)
    {
        Human = human;
        AI = ai;
        CurrentTeamID = 0;

        starterSeed = rngSeed;
        Debug.Log("MetaSeed: " + starterSeed);

        RNG = new CustomRandom(starterSeed);

        //ActionManager.GameState = this;
    }

    // Deep Copy
    public GameState(GameState original, bool simulated)
    {
        ActionHandler = new ActionHandler(simulated);
        IsSimulated = simulated;

        HighestTargetID = original.HighestTargetID;
        CurrentTeamID = original.CurrentTeamID;

        Human = original.Human.DeepCopy(this);
        AI = original.AI.DeepCopy(this);

        // Deep Copy Effects /after/ Deep Copying Players so all targets are added to the GameState
        original.Human.DeepCopyPlayerEffects(Human);
        original.AI.DeepCopyPlayerEffects(AI);

        original.Human.DeepCopyDelayedEffects(Human);
        original.AI.DeepCopyDelayedEffects(AI);

        RNG = new CustomRandom(original.RNG);
        //int oldResult = original.RNG.Next(0, 2);
        //int newResult = RNG.Next(0, 2);

        FollowerDeathsThisTurn = original.FollowerDeathsThisTurn;
        TurnIndex = original.TurnIndex;
        LastFollowerThatDied = original.LastFollowerThatDied;
    }

    public void TryAssignID(ITarget target)
    {
        int ID = HighestTargetID;
        HighestTargetID++;

        if (TargetsByID.ContainsKey(ID))
        {
            Debug.LogError("ID: " + ID + " is already assigned");
            return;
        }

        Card card = target as Card;
        if (card != null) card.ID = ID;

        Player player = target as Player;
        if (player != null) player.ITargetID = ID;

        Ritual ritual = target as Ritual;
        if (ritual != null) ritual.ID = ID;

        TargetsByID[ID] = target;
    }

    public void DoEndOfTurnActions()
    {
        CurrentPlayer.DoEndOfTurnActions();
    }
    public void EndTurn()
    {
        CurrentTeamID = Mathf.Abs(CurrentTeamID - 1);
        CurrentPlayer.StartTurn();
    }

    public Player GetPlayer(int ID)
    {
        return Human.PlayerID == ID ? Human : AI;
    }
    public Player GetOtherPlayer(int ID)
    {
        return Human.PlayerID == ID ? AI : Human;
    }

    public T GetTargetByID<T>(int ID) where T : class, ITarget
    {
        if (!TargetsByID.TryGetValue(ID, out ITarget target))
            return null;

        return target as T;
    }

    public void ResetFrom(GameState original, bool simulated)
    {
        // Reset or reinitialize all fields to match the original GameState
        ActionHandler = new ActionHandler(simulated);
        IsSimulated = simulated;

        HighestTargetID = original.HighestTargetID;
        CurrentTeamID = original.CurrentTeamID;

        // Clear TargetsByID (they're repopulated later)
        TargetsByID.Clear();

        // Deep copy players and their effects/delayed effects
        if (Human == null)
            Human = original.Human.DeepCopy(this);
        else
            Human = original.Human.DeepCopy(this); // If you have a ResetFrom for Player, use it here

        if (AI == null)
            AI = original.AI.DeepCopy(this);
        else
            AI = original.AI.DeepCopy(this);

        // Deep copy effects after players
        original.Human.DeepCopyPlayerEffects(Human);
        original.AI.DeepCopyPlayerEffects(AI);

        original.Human.DeepCopyDelayedEffects(Human);
        original.AI.DeepCopyDelayedEffects(AI);

        RNG.SetSeed(original.RNG.CurrentSeed); // = new CustomRandom(original.RNG);

        FollowerDeathsThisTurn = original.FollowerDeathsThisTurn;
        TurnIndex = original.TurnIndex;
        LastFollowerThatDied = original.LastFollowerThatDied;
    }

    public void Cleanup()
    {
        // Null out references and clear collections to prepare for reuse
        ActionHandler = null;
        Human = null;
        AI = null;
        //RNG = null;
        LastFollowerThatDied = null;

        TargetsByID.Clear();

        FollowerEnters = null;
        FollowerDies = null;
        FollowerLeaves = null;
        FollowerSacrificed = null;
        FollowerAttacked = null;
        FollowerIsAttacked = null;
        SpellPlayed = null;
        RitualUsed = null;
        CardDiscarded = null;
        OfferingMade = null;
        PlayerHealthChanged = null;
        RitualCast = null;
        FollowerPlayed = null;
        FollowerSwitchedSides = null;
        FollowerEloped = null;
        TurnEnding = null;
        FollowerKilled = null;
        FollowerDealtLethal = null;
        SpellDealtDamage = null;
        // Reset other fields as needed
        FollowerDeathsThisTurn = 0;
        TurnIndex = 0;
        CurrentTeamID = 0;
        HighestTargetID = 0;
        IsSimulated = false;
    }
}

public enum GameZone
{
    Deck,
    Hand,
    Discard,
    BattleRow,
    Offscreen,
    PlayZone,
}

public class GameStatePool
{
    private Stack<GameState> pool = new Stack<GameState>();

    public GameState Get(GameState original, bool simulated)
    {
        GameState state;
        if (pool.Count > 0)
        {
            state = pool.Pop();
            state.ResetFrom(original, simulated); // You must implement this
        }
        else
        {
            state = new GameState(original, simulated);
        }
        return state;
    }

    public void Return(GameState state)
    {
        state.Cleanup(); // Clear lists, null references, etc.
        pool.Push(state);
    }
}