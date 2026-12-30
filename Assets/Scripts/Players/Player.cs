using System;
using System.Collections.Generic;
using UnityEngine;

public class Player : ITarget
{
    public static int MaxHandSize = 10;
    public static int MaxFollowerCount = 8;
    public const int MaxHeartStrings = 6;
    public const int StartingHeartStrings = 3;
    /// Deep Copied
    ///
    public PlayerDetails PlayerDetails = new PlayerDetails();

    public List<Card> DeckBlueprint = new List<Card>();
    public List<Card> Deck = new List<Card>();
    public List<Card> Hand = new List<Card>();
    public List<Card> Graveyard = new List<Card>();

    public BattleRow BattleRow = new BattleRow();
    public List<Follower> StartingBattleRow = new List<Follower>();

    public Dictionary<OfferingType, int> Offerings = new Dictionary<OfferingType, int>();
    public Dictionary<OfferingType, int> FollowerCostReductions = new Dictionary<OfferingType, int>();
    /// <summary>
    /// "One more" offering from player effects (the Hubris favours raise it in Apply and lower it in Unapply): added by
    /// <see cref="OneMore.Extra"/> to each offering this player makes. Not copied: a deep copy reapplies the player's
    /// effects, which rebuild it.
    /// </summary>
    public Dictionary<OfferingType, int> OfferingBonus = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 0},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

    public Dictionary<OfferingType, int> RitualCostReductions = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 0},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

    public Dictionary<OfferingType, int> InitialOfferings = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 0},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };
    public Ritual MinorRitual;
    public Ritual MajorRitual;
    // Test chamber only: rituals cost nothing (CanPayForRitual / PayRitualCosts ignore offerings).
    public bool FreeRituals;
    /// <summary>
    /// The most Attack this player's followers can have (0 = no limit): Ossa on Pelion, a Hubris anathema. Set by the
    /// effect's Apply, so a deep copy (which reapplies player effects) rebuilds it; not copied.
    /// </summary>
    public int AttackCap;

    public List<Trinket> Trinkets = new List<Trinket>();

    // For identifying which Player is which
    public int PlayerID = -1;

    // For identifying which ITarget is which
    public int ITargetID = -1;

    public int Health = 20;
    public int StartingHealth = 5;
    /// <summary>Health can't be raised above this (the health the fight started with), so healing at full makes no Blood.</summary>
    public int MaxHealth => StartingHealth;
    public int CurrentHeartStrings = 3;
    public string Name { get { return IsHuman ? "Human" : "AI"; } }
    public bool IsHuman = false;

    public int CardsPerTurn = 5;
    public int GoldPerTurn = 3;
    /// <summary>The most Gold either side can have. Unspent Gold carries over to the next turn, and anything gained past this is lost; a new fight starts from GoldPerTurn.</summary>
    public const int MaxGold = 10;

    public bool DoneWithPlayingCards = false; // For AI only 

    // Twist of Fate system
    public int TurnNumber = 0; // Tracks turn count for TwistOfFate
    public int TwistOfFateInterval = 10;
    /// <summary>No Twist of Fate before this turn of the player's (gods hold theirs back on the turn they arrive).</summary>
    public int TwistOfFateFirstTurn = 1;
    public List<Trinket> TwistOfFateBuffs = new List<Trinket>(); // Available TwistOfFate buffs for this player

    // Delayed Effects
    public List<DelayedGameAction> StartOfTurnActions = new List<DelayedGameAction>();
    public List<DelayedGameAction> EndOfTurnActions = new List<DelayedGameAction>();
    public List<DelayedGameAction> StartOfEveryTurnActions = new List<DelayedGameAction>();
    public List<DelayedGameAction> EndOfEveryTurnActions = new List<DelayedGameAction>();

    // Player Effects (Rituals)
    public List<PlayerEffect> PlayerEffects = new List<PlayerEffect>();

    /// <summary>The spells this player has cast this turn, by class, in order (Muse Major, Echo, some Hubris rewards).</summary>
    public List<Type> SpellsCastThisTurn = new List<Type>();
    /// <summary>Cards still in hand when the last hand was drawn (The Pythia's Tripod pays for them).</summary>
    public int CardsKept;
    /// <summary>A card that can't be played or discarded this turn (Out of Reach, a Hubris anathema), or -1.</summary>
    public int OutOfReachCardID = -1;

    /// Not Deep Copied
    ///
    public GameState GameState {  get; private set; }
    public Action<int> OnHealthChange;
    public Action OnOfferingsChange;
    /// <summary>The next turn's Gold was just added, as this player's turn ended (the counter shows it when that turn starts).</summary>
    public Action<int> OnGoldIncome;
    public Action OnHeartStringsChange;

    public bool IsMyTurn
    {
        get 
        {
            if (GameState == null) return false;
            return GameState.CurrentTeamID == PlayerID; 
        }
    }

    // Set after this turn's summoning sickness clear, until the next turn starts.
    // End-of-turn summons are queued into that window.
    public bool SummoningSicknessCleared;

    public int GetID()
    {
        return ITargetID;
    }
    public string GetName()
    {
        return IsHuman ? "Human" : "AI";
    }

    public Player() { }

    private Player MakeBaseCopy()
    {
        // Get the type of the calling class
        Type callingType = this.GetType();

        // Create a new instance of the calling class
        Player newCard = (Player)Activator.CreateInstance(callingType);
        return newCard;
    }

    public void Init(int playerID)
    {
        GameState.TryAssignID(this);

        PlayerID = playerID;

        TurnNumber = 0; // Reset turn counter at start of fight
        SpellsCastThisTurn.Clear();
        CardsKept = 0;
        OutOfReachCardID = -1;

        Health = StartingHealth;

        if (IsHuman && Controller.Instance != null)
            CurrentHeartStrings = Mathf.Clamp(Controller.Instance.RunHeartStrings, 0, MaxHeartStrings);
        else
            CurrentHeartStrings = 0;

        LoadDeck(DeckBlueprint);

        MinorRitual?.Init(this);
        MajorRitual?.Init(this);

        BattleRow.Init(this);

        Offerings = new Dictionary<OfferingType, int>(InitialOfferings);
        Offerings[OfferingType.Gold] = Mathf.Min(GoldPerTurn, MaxGold);

        FollowerCostReductions = new Dictionary<OfferingType, int>
        {
            { OfferingType.Gold, 0},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

        RitualCostReductions = new Dictionary<OfferingType, int>
        {
            { OfferingType.Gold, 0},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

        RefreshDeck();
        //DrawHand();
    }

    public void LoadDetails(PlayerDetails playerDetails, int pool)
    {
        PlayerDetails = playerDetails;
        if (IsHuman)
            playerDetails.BaseHealth = Controller.Instance.ProgressionHandler.GetPlayerHealth(true);
        StartingHealth = playerDetails.BaseHealth;
        Health = playerDetails.BaseHealth;
        if (!IsHuman && ProgressionHandler.ForceCombatEnemyHealthToOne)
        {
            StartingHealth = 1;
            Health = 1;
        }
        CardsPerTurn = playerDetails.CardsPerTurn;
        GoldPerTurn = playerDetails.GoldPerTurn;


        // Enemies don't use rituals (nor collect the offerings for them). Theirs stay in the details for "become your last
        // enemy" (ProgressionHandler.ApplyBecomeLastEnemy).
        MinorRitual = IsHuman && playerDetails.MinorRituals.TryGetValue(pool, out Ritual minorRitual) && minorRitual != null
            ? minorRitual.MakeBaseCopy()
            : null;
        MajorRitual = IsHuman && playerDetails.MajorRituals.TryGetValue(pool, out Ritual majorRitual) && majorRitual != null
            ? majorRitual.MakeBaseCopy()
            : null;

        Trinkets.Clear();
        if (playerDetails.Trinkets.ContainsKey(pool))
        {
            foreach (Trinket trinket in playerDetails.Trinkets[pool])
            {
                if (!IsHuman && trinket.NeedsRituals) continue; // the Fates copy the player's
                Trinkets.Add(trinket.MakeBaseCopy());
            }
        }

        TwistOfFateBuffs.Clear();
        if (playerDetails.TwistOfFateBuffs.ContainsKey(pool))
        {
            foreach (Trinket trinket in playerDetails.TwistOfFateBuffs[pool])
            {
                TwistOfFateBuffs.Add(trinket.MakeBaseCopy());
            }
        }
        (TwistOfFateFirstTurn, TwistOfFateInterval) = ProgressionHandler.TwistTurns(playerDetails, pool);

        DeckBlueprint.Clear();
        List<Card> deck = playerDetails.DeckBlueprint[pool];
        foreach (Card card in deck)
        {
            DeckBlueprint.Add(card.MakeBaseCopy());
        }

        StartingBattleRow.Clear();
        if (playerDetails.StartingBattleRow.ContainsKey(pool))
        {
            List<Follower> startingBattleRow = playerDetails.StartingBattleRow[pool];
            foreach (Follower follower in startingBattleRow)
            {
                StartingBattleRow.Add(follower.MakeBaseCopy() as Follower);
            }
        }
    }

    public void LoadDeck(List<Card> deck)
    {
        DeckBlueprint = CopyCardList(deck);

        RefreshDeck();
    }

    public void RefreshDeck()
    {
        Deck = CopyCardList(DeckBlueprint);

        foreach (Card card in Deck)
        {
            card.Init(this);
        }

        ShuffleDeck();
    }

    // index: 0:Minor 1:Major
    public void LoadRitual(Ritual ritual, int index)
    {
        if (index == 0)
        {
            MinorRitual = ritual;
            MinorRitual.Init(this);
        }
        else
        {
            MajorRitual = ritual;
            MajorRitual.Init(this);
        }
    }

    public Player DeepCopy(GameState newGameState)
    {
        Player copy = MakeBaseCopy(); // Brand new Player instance

        copy.AttachToGameState(newGameState);

        copy.Health = Health;
        copy.StartingHealth = StartingHealth;
        copy.CurrentHeartStrings = CurrentHeartStrings;
        copy.IsHuman = IsHuman;
        copy.CardsPerTurn = CardsPerTurn;
        copy.GoldPerTurn = GoldPerTurn;

        copy.PlayerID = PlayerID;
        copy.ITargetID = ITargetID;
        copy.GameState.TargetsByID[ITargetID] = copy;

        // Simulated copies only read the blueprint (RefreshDeck copies from it), so they share the real list.
        copy.DeckBlueprint = newGameState.IsSimulated ? DeckBlueprint : CopyCardList(DeckBlueprint);
        copy.Hand = DeepCopyCardList(Hand, copy);
        copy.Deck = DeepCopyCardList(Deck, copy);
        copy.Graveyard = DeepCopyCardList(Graveyard, copy);

        copy.BattleRow = BattleRow.DeepCopy(copy);
        copy.BattleRow.ReapplyAllEffects(); // Can only reapply effects after all followers are copied over

        copy.Offerings = new Dictionary<OfferingType, int>(Offerings);
        copy.FollowerCostReductions = new Dictionary<OfferingType, int>(FollowerCostReductions);
        copy.SummoningSicknessCleared = SummoningSicknessCleared;
        copy.FreeRituals = FreeRituals;
        copy.SpellsCastThisTurn = new List<Type>(SpellsCastThisTurn);
        copy.CardsKept = CardsKept;
        copy.TurnNumber = TurnNumber;
        copy.OutOfReachCardID = OutOfReachCardID;
        copy.MinorRitual = MinorRitual?.DeepCopy(copy);
        copy.MajorRitual = MajorRitual?.DeepCopy(copy);


        return copy;
    }

    public List<Card> CopyCardList(List<Card> cards)
    {
        List<Card> copy = new List<Card>();

        foreach (Card card in cards)
        {
            Card newCard = card.MakeBaseCopy();
            copy.Add(newCard);
        }

        return copy;
    }
    public List<Card> DeepCopyCardList(List<Card> cards, Player newOwner)
    {
        List<Card> copy = new List<Card>();

        foreach (Card card in cards)
        {
            Card newCard = card.DeepCopy(newOwner);
            copy.Add(newCard);
        }

        return copy;
    }

    public void DeepCopyDelayedEffects(Player copy)
    {
        foreach (DelayedGameAction delayedGameAction in StartOfTurnActions)
        {
            DelayedGameAction newCopy = delayedGameAction.DeepCopy(copy);
            if (newCopy != null) copy.StartOfTurnActions.Add(delayedGameAction.DeepCopy(copy));
        }
        foreach (DelayedGameAction delayedGameAction in StartOfEveryTurnActions)
        {
            DelayedGameAction newCopy = delayedGameAction.DeepCopy(copy);
            if (newCopy != null) copy.StartOfEveryTurnActions.Add(newCopy);
        }
        foreach (DelayedGameAction delayedGameAction in EndOfTurnActions)
        {
            DelayedGameAction newCopy = delayedGameAction.DeepCopy(copy);
            if (newCopy != null) copy.EndOfTurnActions.Add(newCopy);
        }
        foreach (DelayedGameAction delayedGameAction in EndOfEveryTurnActions)
        {
            DelayedGameAction newCopy = delayedGameAction.DeepCopy(copy);
            if (newCopy != null) copy.EndOfEveryTurnActions.Add(newCopy);
        }
    }

    public void DeepCopyPlayerEffects(Player copy)
    {
        foreach (PlayerEffect playerEffectDef in PlayerEffects)
        {
            copy.AddPlayerEffect(playerEffectDef.DeepCopy(copy));
        }
    }

    public void AttachToGameState(GameState gameState)
    {
        GameState = gameState;
    }

    public void Clear()
    {
        DeckBlueprint.Clear();
        Deck.Clear();
        Hand.Clear();
        Graveyard.Clear();

        BattleRow.Clear();
        MinorRitual = null;
        MajorRitual = null;

        Offerings = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 0},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };
        FollowerCostReductions = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 0},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

        OnHealthChange = null;
        OnOfferingsChange = null;
        OnGoldIncome = null;
    }

    public virtual void RunUpdate()
    {

    }

    // Setup for this Player. Should only be called by GameState.EndTurn()
    public virtual void StartTurn()
    {
        SummoningSicknessCleared = false;
        Player otherPlayer = GameState.GetOtherPlayer(PlayerID);
        if (otherPlayer != null)
            otherPlayer.SummoningSicknessCleared = false;

        // Each follower's turn effects get a cue scope: if one does something, its card flashes with its sound.
        // Over copies of the rows: an effect can summon (Strix's life loss beside Cadmus) or kill as it resolves.
        SpellsCastThisTurn.Clear();
        int extraTimes = OneMoreTime.Of<Eosphorus>(this);
        for (int time = 0; time <= extraTimes; time++)
        {
            foreach (Follower follower in new List<Follower>(BattleRow.Followers))
            {
                if (!follower.Alive) continue;
                using (GameState.ActionHandler.BeginCue(follower, TriggerCue.StartOfTurn))
                {
                    follower.DoStartOfMyTurnEffects();
                    follower.DoStartOfEachTurnEffects();
                }
            }
        }

        foreach (Follower follower in new List<Follower>(otherPlayer.BattleRow.Followers))
        {
            using (GameState.ActionHandler.BeginCue(follower, TriggerCue.StartOfTurn))
                follower.DoStartOfEachTurnEffects();
        }

        Sickness.OnTurnStart(this);
        DoStartOfTurnPlayerActions(extraTimes);
        DoStartOfEveryTurnPlayerActions();

        otherPlayer.DoStartOfEveryTurnPlayerActions();
    }

    // Cleanup for this Player. Should only be called by GameState.EndTurn()
    public virtual void DoEndOfTurnActions()
    {
        if (!IsMyTurn) return;

        if (IsHuman && !GameState.IsSimulated)
            HubrisRules.OnHumanTurnEnded(this);

        // Before the hand is discarded or refilled (Hubris anathemas: The Rope discards here, so the refill replaces it).
        int extraTimes = OneMoreTime.Of<Hesperus>(this);
        for (int time = 0; time <= extraTimes; time++)
            GameState.FireTurnEnding(this);

        OutOfReachCardID = -1;
        CardsKept = Hand.Count;
        foreach (Card card in Hand)
            (card as IRipens)?.Ripen();
        // Unspent offerings: a Pithos stores what it can, then Hera Minor keeps some of the rest.
        foreach (Follower follower in new List<Follower>(BattleRow.Followers))
            (follower as Pithos)?.StoreUnspent();
        int kept = HeraMinorEffectDef.KeptBy(this);

        // Unspent Gold carries over and the next turn's joins it, up to MaxGold (both sides).
        int savedGold = Mathf.Clamp(Offerings[OfferingType.Gold], 0, MaxGold);
        int goldIncome = Mathf.Min(GoldPerTurn, MaxGold - savedGold);

        if (Controller.BlitzMode)
        {
            // In BlitzMode: Don't discard cards, draw 6 cards, get 4 gold, reset non-gold offerings
            DrawHand();
            Offerings[OfferingType.Gold] = savedGold + goldIncome;
            Offerings[OfferingType.Blood] = Mathf.Min(Offerings[OfferingType.Blood], kept);
            Offerings[OfferingType.Bone] = Mathf.Min(Offerings[OfferingType.Bone], kept);
            Offerings[OfferingType.Crop] = Mathf.Min(Offerings[OfferingType.Crop], kept);
            Offerings[OfferingType.Scroll] = Mathf.Min(Offerings[OfferingType.Scroll], kept);
        }
        else
        {
            // Normal mode: Discard hand, draw normal amount, get normal gold
            DiscardHand();
            DrawHand();
            Offerings[OfferingType.Gold] = savedGold + goldIncome;
        }
        // Resource labels sync when the next turn banner appears (ShowBannerAnimation).
        OnGoldIncome?.Invoke(goldIncome);
        RemoveThisTurnEffects();

        DoEndOfTurnPlayerActions(extraTimes);
        DoEndOfEveryTurnPlayerActions();

        List<Follower> myFollowers = new List<Follower>(BattleRow.Followers);

        for (int time = 0; time <= extraTimes; time++)
        {
            foreach (Follower follower in myFollowers)
            {
                if (follower == null || follower.CurrentHealth <= 0) continue;

                using (GameState.ActionHandler.BeginCue(follower, TriggerCue.EndOfTurn))
                {
                    follower.DoEndOfMyTurnEffects();
                    follower.DoEndOfEachTurnEffects();
                }
            }
        }

        Player otherPlayer = GameState.GetOtherPlayer(PlayerID);
        if (otherPlayer != null)
        {
            List<Follower> theirFollowers = new List<Follower>(otherPlayer.BattleRow.Followers);
            foreach (Follower follower in theirFollowers)
            {
                if (follower == null) continue;
                using (GameState.ActionHandler.BeginCue(follower, TriggerCue.EndOfTurn))
                    follower.DoEndOfEachTurnEffects();
            }
        }

        otherPlayer.DoEndOfEveryTurnPlayerActions();

        // Followers already in play just had PlayedThisTurn cleared. Summons queued by the
        // end-of-turn actions above run after this returns, so mark that window now.
        SummoningSicknessCleared = true;

        GameState.FollowerDeathsThisTurn = 0;
        GameState.TurnIndex++;
    }

    /// <summary>Lasting effects that are over when this turn is (Hera Minor, Dionysus Major).</summary>
    private void RemoveThisTurnEffects()
    {
        List<PlayerEffect> over = PlayerEffects.FindAll(effect => effect is IThisTurnEffect);
        if (over.Count == 0) return;
        foreach (PlayerEffect effect in over)
        {
            effect.Unapply();
            PlayerEffects.Remove(effect);
        }
        if (!GameState.IsSimulated)
            View.Instance.UpdatePlayerBuffs();
    }

    /// <summary>Runs a due delayed action <paramref name="extraTimes"/> more times, each on a copy (an action remembers what it did, for its animation).</summary>
    private void RepeatDelayed(DelayedGameAction delayed, int extraTimes)
    {
        if (!delayed.GameAction.CanRepeat) return;
        for (int i = 0; i < extraTimes; i++)
        {
            GameAction again = delayed.GameAction.DeepCopy(this) ?? delayed.GameAction;
            again.SourceEffect = delayed.GameAction.SourceEffect;
            again.Execute(GameState != null && GameState.IsSimulated);
        }
    }

    private void DoEndOfTurnPlayerActions(int extraTimes)
    {
        List<DelayedGameAction> actions = new List<DelayedGameAction>();
        foreach (DelayedGameAction delayedGameAction in EndOfTurnActions)
        {
            delayedGameAction.TryExecute(GameState != null && GameState.IsSimulated);
            // One-shot end-of-turn actions are all "until end of turn" upkeep; only lasting effects repeat.
            if (!delayedGameAction.LimitedUses) RepeatDelayed(delayedGameAction, extraTimes);
            bool actionShouldPersist = delayedGameAction.HasUsesRemaining();
            if (actionShouldPersist) actions.Add(delayedGameAction);
        }

        EndOfTurnActions = actions;
    }
    private void DoEndOfEveryTurnPlayerActions()
    {
        List<DelayedGameAction> actions = new List<DelayedGameAction>();
        foreach (DelayedGameAction delayedGameAction in EndOfEveryTurnActions)
        {
            delayedGameAction.TryExecute(GameState != null && GameState.IsSimulated);
            bool actionShouldPersist = delayedGameAction.HasUsesRemaining();
            if (actionShouldPersist) actions.Add(delayedGameAction);
        }

        EndOfEveryTurnActions = actions;
    }

    private void DoStartOfTurnPlayerActions(int extraTimes)
    {
        int extraNextTurn = extraTimes + OneMoreTime.NextTurn(this); // one-shots are "next turn" effects
        List<DelayedGameAction> actions = new List<DelayedGameAction>();
        foreach (DelayedGameAction delayedGameAction in StartOfTurnActions)
        {
            delayedGameAction.TryExecute(GameState != null && GameState.IsSimulated);
            RepeatDelayed(delayedGameAction, delayedGameAction.LimitedUses ? extraNextTurn : extraTimes);
            bool actionShouldPersist = delayedGameAction.HasUsesRemaining();
            if (actionShouldPersist) actions.Add(delayedGameAction);
        }

        StartOfTurnActions = actions;
    }
    private void DoStartOfEveryTurnPlayerActions()
    {
        List<DelayedGameAction> actions = new List<DelayedGameAction>();
        foreach (DelayedGameAction delayedGameAction in StartOfEveryTurnActions)
        {
            delayedGameAction.TryExecute(GameState != null && GameState.IsSimulated);
            bool actionShouldPersist = delayedGameAction.HasUsesRemaining();
            if (actionShouldPersist) actions.Add(delayedGameAction);
        }

        StartOfEveryTurnActions = actions;
    }

    public void AddPlayerEffect(PlayerEffect playerEffectDef)
    {
        PlayerEffects.Add(playerEffectDef);
        playerEffectDef.Apply();

        if (!GameState.IsSimulated)
        {
            View.Instance.UpdatePlayerBuffs();
        }
    }


    public void ShuffleDeck()
    {
        for (var i = 0; i < Deck.Count; i++)
        {
            Card temp = Deck[i];
            int randIndex = GameState.RNG.Next(0, Deck.Count);
            Deck[i] = Deck[randIndex];
            Deck[randIndex] = temp;
        }
    }

    public void DrawHand()
    {
        int cardsToDraw = CardsPerTurn;// Controller.BlitzMode ? 6 : CardsPerTurn;
        if (Controller.BlitzMode)
        {
            cardsToDraw = Mathf.Max(0, 6 + MnemosyneEffectDef.ExtraCards(this) - Hand.Count);
        }

        int scriptedDrawCount = TutorialCombatScript.ScriptedDrawCount(this);
        if (scriptedDrawCount > 0)
            cardsToDraw = scriptedDrawCount;
        DrawCardAction action = new DrawCardAction(this, this, cardsToDraw);
        GameState.ActionHandler.AddAction(action);

        //for (int i = 0; i < CardsPerTurn; i++)
        //{
        //    //DrawCard();
        //}
    }
    public Card DrawCard()
    {
        if (Hand.Count >= MaxHandSize)
        {
            return null;
        }

        if (Deck.Count == 0)
        {
            RefreshDeck();

            Graveyard.Clear();
        }

        // If we still don't have any cards, return null
        if (Deck.Count == 0)
        {
            return null;
        }

        Card card = null;
        if (GameState != null && !GameState.IsSimulated)
            card = TutorialCombatScript.TryTake(this, Deck);

        if (card == null)
        {
            card = Deck[0];
            Deck.RemoveAt(0);
        }

        Hand.Add(card);
        //if (!GameState.IsSimulated) View.Instance.DrawCard(card);
        return card;
    }
    public bool AddCardToHand(Card card)
    {
        if (Hand.Count >= MaxHandSize)
        {
            return false;
        }

        Hand.Add(card);

        return true;
    }

    public void DiscardHand()
    {
        for (int i = Hand.Count - 1; i >= 0; i--)
        {
            Card card = Hand[i];
            TryDiscardCard(card);
        }
    }
    public void TryDiscardCard(Card card)
    {
        if (IsOutOfReach(card)) return;
        DiscardCardAction discardAction = new DiscardCardAction(this, this, card);
        GameState.ActionHandler.AddAction(discardAction);
    }
    public bool IsOutOfReach(Card card) => card != null && OutOfReachCardID >= 0 && card.ID == OutOfReachCardID;

    /// <summary>The Last Word (a Hubris anathema): no spell twice in a turn.</summary>
    public bool MayCast(Spell spell) =>
        !SpellsCastThisTurn.Contains(spell.GetType()) || !PlayerEffects.Exists(effect => effect is EchoEffectDef);

    /// <summary>Gaia's Brood: Gold off a follower with this printed cost.</summary>
    public int ExpensiveFollowerDiscount(int gold)
    {
        if (gold < GaiasBroodEffectDef.From) return 0;
        foreach (PlayerEffect effect in PlayerEffects)
            if (effect is GaiasBroodEffectDef) return GaiasBroodEffectDef.Discount;
        return 0;
    }

    /// <summary>What a gain of an offering comes to: doubled this turn by Dionysus Major. Gold isn't an offering.</summary>
    public int MultipliedOffering(OfferingType type, int amount)
    {
        if (amount <= 0 || type == OfferingType.Gold) return amount;
        foreach (PlayerEffect effect in PlayerEffects)
            if (effect is DionysusMajorEffectDef) return amount * 2;
        return amount;
    }

    public void DiscardCard(Card card)
    {
        Hand.Remove(card);
        Graveyard.Add(card);
        GameState?.FireCardDiscarded(this, card);
        //View.Instance.DiscardCard(card);
    }

    public void FollowerDied(Follower follower)
    {
        SortedSet<TriggeredFollowerEffectInstance> triggers = new SortedSet<TriggeredFollowerEffectInstance>(follower.OnDeathEffects);
        TriggeredFollowerEffectInstance.TriggerAllRepeated(triggers, EffectTrigger.OnDeath, OneMoreTime.Of<Persephone>(this));
        BattleRow.RemoveFollower(follower);
    }
    public void PlayCard(Card card)
    {
        card.PayCosts();
        //Hand.Remove(card);
        for (int i = 0; i < Hand.Count; i++)
        {
            Card cardInHand = Hand[i];
            if (cardInHand.ID == card.ID)
            {
                Hand.RemoveAt(i);
                break;
            }
        }
    }

    public void TryPlayFollower(Follower follower, int index)
    {
        GameAction newAction = new PlayFollowerAction(follower, index);
        GameState.ActionHandler.AddAction(newAction);
    }

    public void TryPlaySpell(Spell spell, ITarget target)
    {
        PlayCard(spell);
        spell.PlayRecorded(target);
        //View.Instance.RemoveCard(spell);
    }

    public bool SummonFollower(Follower follower, int index, bool createCrop = true)
    {
        if (BattleRow.Followers.Count >= MaxFollowerCount) return false;

        // Add to BattleRow
        index = Mathf.Min(index, BattleRow.Followers.Count);
        BattleRow.AddFollower(follower, index);

        if (SummoningSicknessCleared)
            follower.PlayedThisTurn = false;

        // Trigger Offerings
        if (createCrop)
        {
            int crop = 1 + OneMore.Extra(GameState.CurrentPlayer, OfferingType.Crop);
            GameAction newAction = new CreateOfferingAction(GameState.CurrentPlayer, OfferingType.Crop, crop, follower.ID, GameState.CurrentPlayer.ITargetID);
            GameState.ActionHandler.AddAction(newAction);
            //if (createCrop) GameState.CurrentPlayer.ChangeOffering(OfferingType.Crop, 1);
        }

        // Apply Follower static effects 
        follower.ApplyInnateEffects();

        // Trigger Effects
        GameState.FireFollowerEnters(follower);

        // Apply one time on enter effects
        follower.ApplyOnEnterEffects();


        return true;
    }

    public void PayCosts(Card card)
    {
        bool isFollower = card is Follower;

        foreach (KeyValuePair<OfferingType, int> cost in card.GetCosts())
        {
            int offeringCost = cost.Value;
            if (isFollower)
            {
                offeringCost = Mathf.Max(0, offeringCost - FollowerCostReductions[cost.Key]); // Handle Apollo Major Ritual cost reductions
                FollowerCostReductions[cost.Key] = 0;
            }

            Offerings[cost.Key] -= cost.Value;
        }
        OnOfferingsChange?.Invoke();
        //View.Instance.UpdateResources(this);
    }

    public bool CanPayForRitual(Ritual ritual)
    {
        if (FreeRituals) return true;

        foreach (KeyValuePair<OfferingType, int> cost in ritual.Costs)
        {
            int offeringCost = ritual.GetCost(cost.Key, this);
            if (Offerings[cost.Key] < offeringCost) return false;
        }

        return true;
    }
    public void PayRitualCosts(Ritual ritual)
    {
        if (FreeRituals) return;

        foreach (KeyValuePair<OfferingType, int> cost in ritual.Costs)
        {
            int offeringCost = ritual.GetCost(cost.Key, this);
            if (Offerings[cost.Key] < offeringCost) return;
            Offerings[cost.Key] -= offeringCost;
        }
        OnOfferingsChange?.Invoke();
    }

    public bool WouldLoseHeartStringInsteadOfLethalDamage(int healthChange)
    {
        return IsHuman && healthChange < 0 && Health + healthChange <= 0 && CurrentHeartStrings > 0;
    }

    public bool TryConsumeHeartStringInsteadOfLethalDamage(ITarget source, int healthChange)
    {
        if (!WouldLoseHeartStringInsteadOfLethalDamage(healthChange)) return false;

        ChangeHeartStringsAction action = new ChangeHeartStringsAction(this, -1, source, interruptAiTurnOnLoss: true);
        GameState.ActionHandler.AddAction(action, true, true);
        return true;
    }


    public void ChangeHeartStrings(int amount, ITarget source = null, bool interruptAiTurnOnLoss = false)
    {
        ChangeHeartStringsAction action = new ChangeHeartStringsAction(this, amount, source, interruptAiTurnOnLoss);
        GameState.ActionHandler.AddAction(action, true, true);
    }


    public void ChangeHealth(ITarget source, int value)
    {
        // Healing stops at MaxHealth (and never lowers health already above it), so only real changes make Blood.
        if (value > 0)
        {
            value = Mathf.Clamp(MaxHealth - Health, 0, value);
            if (value == 0) return;
        }

        if (TryConsumeHeartStringInsteadOfLethalDamage(source, value))
        {
            return;
        }

        // The tutorial's second fight can't be won before its Hecatomb (live game only).
        if (Controller.Instance != null && ReferenceEquals(this, Controller.Instance.Player2))
            value = TutorialHecatomb.LimitEnemyLoss(this, value);

        Health += value;

        Follower sourceFollower = source as Follower;
        if (sourceFollower != null)
        {
            if (value < 0) sourceFollower.ApplyOnDamageEffects(this, -value);

            sourceFollower.ApplyOnDrawBloodEffects(this, -value);
        }
        OnHealthChange?.Invoke(value);
        if (value != 0)
            GameState?.FirePlayerHealthChanged(this, source, value);

        if (value != 0)
        {
            // The fight ends on a killing blow, so don't fly blood tokens out of the dying player.
            bool animateBlood = value > 0 || Health > 0;
            int blood = Mathf.Abs(value) + OneMore.Extra(GameState.CurrentPlayer, OfferingType.Blood);
            GameAction newAction = new CreateOfferingAction(GameState.CurrentPlayer, OfferingType.Blood, blood, ITargetID, GameState.CurrentPlayer.ITargetID, animateBlood);
            GameState.ActionHandler.AddAction(newAction);
        }

        // Copies used by the AI are not the live opponent, so this does not freeze cards during a search.
        if (Controller.Instance != null && ReferenceEquals(this, Controller.Instance.Player2))
        {
            HubrisRules.OnEnemyHealthChanged(this);
            BossPhases.OnEnemyHealthChanged(this);
            if (Health <= 0)
                Controller.Instance.HoldCombatCardsForDefeat();
            else
                Controller.Instance.ReleaseCombatCardHoldIfDefeatNotStarted();
        }
        //GameState.CurrentPlayer.ChangeOffering(OfferingType.Blood, Mathf.Abs(value));
    }

    /// <summary>Enemies only have Gold: the four offerings are the player's alone.</summary>
    public bool Collects(OfferingType offeringType) => IsHuman || offeringType == OfferingType.Gold;

    /// <summary>How much of a gain fits: Gold stops at MaxGold, the four offerings have no limit.</summary>
    public int RoomFor(OfferingType offeringType, int amount) =>
        offeringType == OfferingType.Gold && amount > 0 ? Mathf.Clamp(MaxGold - Offerings[OfferingType.Gold], 0, amount) : amount;

    public void ChangeOffering(OfferingType offeringType, int amount)
    {
        if (!Collects(offeringType)) return;
        amount = RoomFor(offeringType, amount);

        Offerings[offeringType] += amount;

        OnOfferingsChange?.Invoke();
        if (amount > 0)
            GameState?.FireOfferingMade(this, offeringType, amount);
    }

    public List<Card> GetPlayableCards()
    {
        var playableCards = new List<Card>();

        foreach (Card card in Hand)
        {
            Follower follower = card as Follower;
            if (follower != null)
            {
                if (follower.CanPlay())
                {
                    playableCards.Add(follower);
                }
            }

            Spell spell = card as Spell;
            if (spell != null)
            {
                if (spell.CanPlay())
                {
                    playableCards.Add(spell);
                }
            }
        }

        return playableCards;
    }
    public bool DoDecision(PlayerDecision playerDecision)
    {
        PlayFollowerDecision playFollowerDecision = playerDecision as PlayFollowerDecision;
        PlaySpellDecision playSpellDecision = playerDecision as PlaySpellDecision;
        UseRitualDecision useRitualDecision = playerDecision as UseRitualDecision;
        AttackWithFollowerDecision attackWithFollowerDecision = playerDecision as AttackWithFollowerDecision;
        SkipFollowerAttackDecision skipFollowerAttackDecision = playerDecision as SkipFollowerAttackDecision;

        if (playFollowerDecision != null)
        {
            if (!GameState.TargetsByID.TryGetValue(playFollowerDecision.CardID, out ITarget target)) return false;
            Follower follower = target as Follower;
            if (follower == null) return false;
            TryPlayFollower(follower, playFollowerDecision.PlacementIndex);
        }
        else if (playSpellDecision != null)
        {
            if (!GameState.TargetsByID.TryGetValue(playSpellDecision.CardID, out ITarget cardToPlay)) return false;
            Spell spell = cardToPlay as Spell;
            if (spell == null) return false;

            ITarget target = null;
            if (playSpellDecision.TargetID != -1)
            {
                if (!GameState.TargetsByID.TryGetValue(playSpellDecision.TargetID, out target)) return false;
            }
            TryPlaySpell(spell, target);
        }
        else if (useRitualDecision != null)
        {
            if (!GameState.TargetsByID.TryGetValue(useRitualDecision.RitualID, out ITarget ritualToUse)) return false;
            Ritual ritual = ritualToUse as Ritual;
            if (ritual == null) return false;

            ITarget target = null;
            if (useRitualDecision.TargetID != -1)
            {
                if (!GameState.TargetsByID.TryGetValue(useRitualDecision.TargetID, out target)) return false;
            }
            ritual.Play(target);
        }
        else if (attackWithFollowerDecision != null)
        {
            if (!GameState.TargetsByID.TryGetValue(attackWithFollowerDecision.FollowerID, out ITarget attacker)) return false;
            if (!GameState.TargetsByID.TryGetValue(attackWithFollowerDecision.TargetID, out ITarget defender)) return false;
            Follower attackingFollower = attacker as Follower;
            if (attackingFollower == null || defender == null) return false;
            GameAction newAction = new PreAttackWithFollowerAction(attackingFollower, defender);
            GameState.ActionHandler.AddAction(newAction);
            //attackingFollower.AttackTarget(defender);
        }
        else if (skipFollowerAttackDecision != null)
        {
            if (!GameState.TargetsByID.TryGetValue(skipFollowerAttackDecision.FollowerID, out ITarget attacker)) return false;
            Follower attackingFollower = attacker as Follower;
            if (attackingFollower == null) return false;
            GameAction newAction = new SkipFollowerAttackAction(attackingFollower);
            GameState.ActionHandler.AddAction(newAction);

        }

        return true;
    }

    public Player GetOtherPlayer()
    {
        return GameState.GetOtherPlayer(PlayerID);
    }
    public void ApplyTrinketBuffs()
    {
        foreach (Trinket trinket in Trinkets)
        {
            trinket.ApplyEffect(this);
        }
    }
}

public class PlayerDetails
{
    public bool IsEnemy = true;
    public bool IsFightableEnemy = true;
    public bool IsBoss = false;
    /// <summary>1: the living world. 2: the underworld (see ProgressionHandler.EnemiesForFloor).</summary>
    public int Act = 1;
    public int BaseHealth = 10;
    /// <summary>Multiplies the health a floor gives a regular enemy (the Argonauts trade health for speed).</summary>
    public float HealthScale = 1f;
    public int CardsPerTurn = 5;
    public int GoldPerTurn = 3;
    public string PortraitName = "";
    /// <summary>When set, music uses this deck. Portrait and background use it only when this deck has none of its own. The fight title uses it when <see cref="FightDisplayName"/> is empty.</summary>
    public ProgressionHandler.DeckName PresentationDeck = ProgressionHandler.DeckName.None;
    /// <summary>Fight banner text. Empty uses the presented deck name.</summary>
    public string FightDisplayName = "";

    // DeckBlueprint, Rituals, and more are Keyed on the enemy pool number so fights can scale in difficulty as the game progresses.
    public Dictionary<int, List<Card>> DeckBlueprint = new Dictionary<int, List<Card>>(); // Keyed on Pool
    public Dictionary<int, Ritual> MinorRituals = new Dictionary<int, Ritual>(); 
    public Dictionary<int, Ritual> MajorRituals = new Dictionary<int, Ritual>();
    public Dictionary<int, List<Trinket>> Trinkets = new Dictionary<int, List<Trinket>>();
    public Dictionary<int, List<Trinket>> TwistOfFateBuffs = new Dictionary<int, List<Trinket>>();
    public Dictionary<int, int> TwistOfFateIntervals = new Dictionary<int, int>();
    //public List<Trinket> Trinkets = new List<Trinket>();
    //public Ritual MinorRitual = null;
    //public Ritual MajorRitual = null;
    public List<Card> Rewards = new List<Card>();
    public Dictionary<int, List<Follower>> StartingBattleRow = new Dictionary<int, List<Follower>>(); // Keyed on Pool

    public int Pool = 1; // Only for enemies. Which 

    public Dictionary<OfferingType, int> InitialOfferings = new Dictionary<OfferingType, int>()
        {
            { OfferingType.Gold, 0},
            { OfferingType.Blood, 0},
            { OfferingType.Bone, 0},
            { OfferingType.Crop, 0},
            { OfferingType.Scroll, 0},
        };

    public bool CanSacrificeForHeartstrings = false;

    public PlayerDetails() { }
}