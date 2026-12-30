using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;

public class Follower : Card, ITarget
{
    // Attack+Health printed on the card. Unchangeable.
    public int BaseAttack;
    public int BaseHealth;
    
    public int MaxHealth;

    public int CurrentAttack;
    public int CurrentHealth;

    protected int inherentValue = 0;
    public int InherentValue { get { return inherentValue; } }

    public Action OnEnter;
    public Action OnDeath;

    public List<FollowerEffect> InnateEffects = new List<FollowerEffect>();
    List<Card> _referencedPreviewCards;
    public Dictionary<StaticEffect, List<FollowerEffectInstance>> StaticEffects = new Dictionary<StaticEffect, List<FollowerEffectInstance>>();
    public SortedSet<TriggeredFollowerEffectInstance> OnEnterEffects = new SortedSet<TriggeredFollowerEffectInstance>();
    public SortedSet<TriggeredFollowerEffectInstance> OnDeathEffects = new SortedSet<TriggeredFollowerEffectInstance>();
    public SortedSet<TriggeredFollowerEffectInstance> OnAttackEffects = new SortedSet<TriggeredFollowerEffectInstance>();
    public SortedSet<TriggeredFollowerEffectInstance> OnAttackedEffects = new SortedSet<TriggeredFollowerEffectInstance>();
    public SortedSet<TriggeredFollowerEffectInstance> OnDamageEffects = new SortedSet<TriggeredFollowerEffectInstance>();
    public SortedSet<TriggeredFollowerEffectInstance> OnDamagedEffects = new SortedSet<TriggeredFollowerEffectInstance>();
    public SortedSet<TriggeredFollowerEffectInstance> OnDrawBloodEffects = new SortedSet<TriggeredFollowerEffectInstance>();
    public SortedSet<TriggeredFollowerEffectInstance> OnKillEffects = new SortedSet<TriggeredFollowerEffectInstance>();
    public SortedSet<TriggeredFollowerEffectInstance> OnTargetedEffects = new SortedSet<TriggeredFollowerEffectInstance>();

    /// <summary>A plain copy of every spell cast on this, by either side, in order (Hephaestus Major returns them).</summary>
    public List<Spell> SpellsCastOnThis = new List<Spell>();

    //public static int IDIndex = 0;
    //public int Index = 0;

    public int BaseAttacksPerTurn = 1;
    public int TimesThisAttackedThisTurn = 0;
    public bool PlayedThisTurn = true;
    public bool SkippedAttack = false;
    public bool HasSprint { get { return StaticEffects.ContainsKey(StaticEffect.Sprint) && StaticEffects[StaticEffect.Sprint].Count > 0; } }
    public int EffectCounter = 0;
    public FollowerType Type = FollowerType.Mortal;
    public bool Alive = true;
    public bool IsClone = false;

    // Reduced to 0 health and waiting for its ResolveDamageAction. Both sides of an attack deal their damage
    // at the same time, so a gain or heal queued before the death resolves (e.g. an OnKill +1/+1) can't save it.
    public bool IsDying { get { return Alive && CurrentHealth <= 0; } }

    public enum FollowerType
    {
        Monster,
        Mortal,
        Beast,
        Divine,
        Object
    }


    public override List<ITarget> GetTargets()
    {
        return new List<ITarget>();
    }

    // Position Explanation:
    // Cards are 1.0 apart. Center = 0.
    // Odd number of Followers:  Center position is 0. Left of that is -1, another one left is -2, etc
    // Even number of Followers: Slightly left of center is -0.5, left of that is -1.5, etc
    public virtual List<ITarget> GetAttackTargets(bool forceCheck = false)
    {
        List<ITarget> targets = new List<ITarget>();
        if (!forceCheck && !CanAttack()) return targets;

        int index = Owner.BattleRow.GetIndexOfFollower(this);
        if (index < 0) return targets;
        float position = -0.5f * (Owner.BattleRow.Followers.Count - 1) + index;

        Player otherPlayer = GameState.GetOtherPlayer(Owner.PlayerID);
        if (otherPlayer == null) return targets;

        if (HasStaticEffect(StaticEffect.RangedAttacker))
        {
            targets = otherPlayer.BattleRow.GetTargetsInRangeOfRangedAttack(position);
        }
        else if (HasStaticEffect(StaticEffect.LowVision))
        {
            targets = otherPlayer.BattleRow.GetTargetsInLowVisionRange(position);
        }
        else
        {
            targets = otherPlayer.BattleRow.GetTargetsInRange(position);
        }


        return targets;
    }
    public float GetPositionInBattleRow()
    {
        int index = Owner.BattleRow.GetIndexOfFollower(this);
        return  -0.5f * (Owner.BattleRow.Followers.Count - 1) + index;
    }

    public List<Follower> GetAllAdjacentFollowers()
    {
        List<Follower> adjacentFollowers = Owner.BattleRow.GetAdjacentFollowers(this);
        float position = GetPositionInBattleRow();
        List<ITarget> enemyTargets = Owner.GetOtherPlayer().BattleRow.GetTargetsInRange(position, true);
        foreach (ITarget target in enemyTargets)
        {
            if (target is Follower follower) adjacentFollowers.Add(follower);
        }
        return adjacentFollowers;
    }

    public Follower GetClosestEnemy()
    {
        int index = Owner.BattleRow.GetIndexOfFollower(this);
        if (index < 0) return null;
        float position = -0.5f * (Owner.BattleRow.Followers.Count - 1) + index;

        List<ITarget> targets = Owner.GetOtherPlayer().BattleRow.GetTargetsInRange(position, true);

        // If there are three targets, choose the middle
        if (targets.Count == 3 && targets[1] is Follower targetFollower)
        {
            return targetFollower;
        }

        List<Follower> followerTargets = new List<Follower>();
        foreach (ITarget target in targets)
        {
            Follower followerTarget = target as Follower;
            if (followerTarget != null) followerTargets.Add(followerTarget);
        }

        // If no targets, return null
        if (followerTargets.Count == 0) return null;

        // If there is only one target, choose it. If there are two targets, choose the left one.
        return followerTargets[0];
    }

    // Each Frenzy stack (one per source: innate, aura, spell, Pan's Flute, Ares' Major ritual) adds an attack
    public int GetAttacksPerTurn()
    {
        if (HasStaticEffect(StaticEffect.Immobile)) return 0;
        return 1 + GetStaticEffectCount(StaticEffect.Frenzy);
    }

    public int GetStaticEffectCount(StaticEffect effect)
    {
        return StaticEffects.TryGetValue(effect, out List<FollowerEffectInstance> instances) ? instances.Count : 0;
    }

    // Only trigger on your turn
    public virtual void DoStartOfMyTurnEffects()
    {
    }

    // Trigger on own and opponent's turn
    public virtual void DoStartOfEachTurnEffects()
    {
    }

    // Only trigger on your turn
    public virtual void DoEndOfMyTurnEffects()
    {
        PlayedThisTurn = false;
    }

    // Trigger on own and opponent's turn
    public virtual void DoEndOfEachTurnEffects()
    {
        RefreshAttacks();
    }

    public void RefreshAttacks()
    {
        TimesThisAttackedThisTurn = 0;
        SkippedAttack = false;
    }

    //public override void Reset()
    //{
    //    CurrentAttack = BaseAttack;
    //    CurrentHealth = MaxHealth;
    //}

    // Called when deep copying
    protected override void HandleCloned(Card original)
    {
        // These are all reference type so they need to be made anew
        StaticEffects = new Dictionary<StaticEffect, List<FollowerEffectInstance>>();
        OnEnterEffects = new SortedSet<TriggeredFollowerEffectInstance>();
        OnDeathEffects = new SortedSet<TriggeredFollowerEffectInstance>();
        OnAttackEffects = new SortedSet<TriggeredFollowerEffectInstance>();
        OnAttackedEffects = new SortedSet<TriggeredFollowerEffectInstance>();
        OnDamageEffects = new SortedSet<TriggeredFollowerEffectInstance>();
        OnDamagedEffects = new SortedSet<TriggeredFollowerEffectInstance>();
        OnDrawBloodEffects = new SortedSet<TriggeredFollowerEffectInstance>();
        OnKillEffects = new SortedSet<TriggeredFollowerEffectInstance>();
        OnTargetedEffects = new SortedSet<TriggeredFollowerEffectInstance>();

        // Its own list, or spells the AI tries in its copies would be recorded on the real follower. The spells
        // themselves are only read (MakeBaseCopy), so they can be shared.
        SpellsCastOnThis = new List<Spell>(SpellsCastOnThis);

        InnateEffects = new List<FollowerEffect>();
        _referencedPreviewCards = null;

        // When cloning a Follower, we clone each EffectDef and apply them all later once all Followers have been cloned
        if (original is Follower followerOriginal)
        {
            foreach (FollowerEffect effectDef in followerOriginal.InnateEffects)
            {
                // Player effects (Major Rituals, trinkets) bind these to themselves and re-add them to followers
                // when the copied effect is applied. A clone would stay bound to the original player effect and act on its game.
                if (effectDef is CustomEffectDef custom && custom.ApplyInstanceAction?.Target is PlayerEffect)
                    continue;

                FollowerEffect clonedEffectDef = effectDef.Clone();
                clonedEffectDef.EffectSource = this;
                InnateEffects.Add(clonedEffectDef);
            }
        }
    }

    // This assumes all InnateEffects are not yet applied
    public virtual void ReapplyEffects()
    {
        //SetupInnateEffects();
        ApplyInnateEffects();
    }

    // Each card overrides this and adds its its Innate Effects after this clears them
    public virtual void SetupInnateEffects()
    {
        //InnateEffects.Clear(); // Let's try not cleaning up InnateEffects for cloning purposes.
    }

    // Cards this follower names, such as the Sheep Endymion summons. Shown beside the hover popup.
    public void CollectReferencedCards(List<Card> cards)
    {
        if (cards == null)
            return;

        if (_referencedPreviewCards == null)
        {
            List<Card> built = new List<Card>();
            BuildReferencedPreviewCards(built);
            _referencedPreviewCards = built;
        }

        for (int i = 0; i < _referencedPreviewCards.Count; i++)
            cards.Add(_referencedPreviewCards[i]);
    }

    void BuildReferencedPreviewCards(List<Card> cards)
    {
        // Draft content names its cards directly: it has no effects to read them from.
        if (this is IReferencesCards references)
        {
            references.AddReferencedCards(cards);
            return;
        }

        if (InnateEffects == null)
            return;

        for (int i = 0; i < InnateEffects.Count; i++)
            CollectReferencedInstances(InnateEffects[i] != null ? InnateEffects[i].EffectInstances : null, cards);

        if (cards.Count > 0)
            return;

        Follower dummy = null;
        FollowerEffectInstance.SuppressRegistration = true;
        try
        {
            for (int i = 0; i < InnateEffects.Count; i++)
            {
                if (InnateEffects[i] is not CustomEffectDef custom || custom.ApplyInstanceAction == null)
                    continue;

                if (custom.Clone() is not CustomEffectDef cloned || cloned.ApplyInstanceAction == null)
                    continue;

                if (dummy == null)
                    dummy = new Follower();

                try
                {
                    cloned.ApplyInstanceAction(cloned, dummy, 0);
                    CollectReferencedInstances(cloned.EffectInstances, cards);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }
        finally
        {
            FollowerEffectInstance.SuppressRegistration = false;
        }
    }

    static void CollectReferencedInstances(List<FollowerEffectInstance> instances, List<Card> cards)
    {
        if (instances == null)
            return;

        for (int i = 0; i < instances.Count; i++)
        {
            switch (instances[i])
            {
                case SummonFollowerInstance summon:
                    AddPreviewType(cards, summon.SummonedFollowerType);
                    break;
                case SummonPeltastInstance:
                    AddPreviewType(cards, typeof(Peltast));
                    break;
                case AddCardCopyToHandInstance addCard:
                    AddPreview(cards, addCard.CardToCopy);
                    break;
            }
        }
    }

    static void AddPreviewType(List<Card> cards, Type type)
    {
        if (type == null || type.IsAbstract || !typeof(Card).IsAssignableFrom(type))
            return;

        try
        {
            AddPreview(cards, Activator.CreateInstance(type) as Card);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    static void AddPreview(List<Card> cards, Card card)
    {
        if (card == null)
            return;

        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null && cards[i].GetType() == card.GetType() && SamePreviewCosts(cards[i], card))
                return;
        }

        Card preview = (Card)card.Clone();
        if (card.Costs != null)
            preview.Costs = new Dictionary<OfferingType, int>(card.Costs);
        cards.Add(preview);
    }

    static bool SamePreviewCosts(Card a, Card b)
    {
        if (a.Costs == null || b.Costs == null)
            return a.Costs == b.Costs;

        if (a.Costs.Count != b.Costs.Count)
            return false;

        foreach (KeyValuePair<OfferingType, int> cost in a.Costs)
        {
            if (!b.Costs.TryGetValue(cost.Key, out int amount) || amount != cost.Value)
                return false;
        }

        return true;
    }

    // Should be called only once when a follower is summoned (Or when re-applying effects)
    // Applies a follower's innate effects that affect itself or its neighbours
    public void ApplyInnateEffects()
    {
        foreach (FollowerEffect innateEffect in InnateEffects)
        {
            innateEffect.Apply(this);
        }
    }

    public void ApplyOnEnterEffects()
    {
        TriggeredFollowerEffectInstance.TriggerAllRepeated(new List<TriggeredFollowerEffectInstance>(OnEnterEffects), EffectTrigger.OnEnter, OneMoreTime.Of<Eileithyia>(Owner));
    }

    public bool HasStaticEffect(StaticEffect effect)
    {
        return StaticEffects.ContainsKey(effect) && StaticEffects[effect].Count > 0;
    }

    public void SetBaseStats(int attack, int health)
    {
        BaseAttack = attack;
        BaseHealth = health;

        CurrentAttack = attack;

        MaxHealth = health;
        CurrentHealth = health;
    }

    public virtual int GetCurrentAttack()
    {
        return CapAttack(CurrentAttack);
    }

    /// <summary>Ossa on Pelion (a Hubris anathema): the owner's <see cref="Player.AttackCap"/>, if any. Overrides of GetCurrentAttack should pass their result through this; the card view shows its text through it too.</summary>
    public int CapAttack(int attack)
    {
        int cap = Owner != null ? Owner.AttackCap : 0;
        return cap > 0 ? Mathf.Min(attack, cap) : attack;
    }

    public virtual int GetUtility()
    {
        int utility = 0;
        utility += GetCurrentAttack();
        utility += CurrentHealth;
        utility += InherentValue;

        return utility;
    }

    public void ChangeStats(int attackChange, int healthChange)
    {
        CurrentAttack += attackChange;
        CurrentAttack = Mathf.Max(CurrentAttack, 0);

        MaxHealth += healthChange;
        CurrentHealth += healthChange;

        if (healthChange != 0) ResolveDamage();

        ApplyOnChanged();
    }

    public void SetStats(int newAttack, int newHealth)
    {
        CurrentAttack = newAttack;
        CurrentHealth = newHealth;
    }

    public virtual void ChangeHealth(ITarget source, int value)
    {
        // Reduce damage by Shield amount
        if (value < 0 && StaticEffects.ContainsKey(StaticEffect.Shield))
        {
            value = Mathf.Min(0, value + StaticEffects[StaticEffect.Shield].Count);
        }
        if (value < 0 && HasStaticEffect(StaticEffect.Protected)) value = 0;
        int healthBefore = CurrentHealth;
        CurrentHealth += value;
        if (healthBefore > 0 && CurrentHealth <= 0) GameState?.FireFollowerDealtLethal(source, this, -CurrentHealth);

        Follower sourceFollower = source as Follower;
        if (sourceFollower != null)
        {
            if (value < 0)
            {
                sourceFollower.ApplyOnDamageEffects(this, -value);

                if (CurrentHealth <= 0) sourceFollower.ApplyOnKillEffects(this);
            }
        }

        ApplyOnDamagedEffects(source, -value);

        //ResolveDamage();

        ApplyOnChanged();
    }

    public virtual void Heal(int value)
    {
        CurrentHealth = Math.Min(CurrentHealth + value, MaxHealth);

        ApplyOnChanged();
    }

    public virtual void ResolveDamage()
    {
        if (CurrentHealth <= 0) Die();
    }

    public virtual void Die(bool sacrificed = false)
    {
        if (!Alive) return;
        // Pallas's Shield (Athena Minor): nothing destroys it but its owner's own sacrifice.
        if (!sacrificed && HasStaticEffect(StaticEffect.Protected)) return;

        Alive = false;
        GameAction newAction = new FollowerDeathAction(this);
        GameState.ActionHandler.AddAction(newAction);
    }

    public void RemoveEffects()
    {
        foreach (FollowerEffect followerEffect in InnateEffects)
        {
            followerEffect.Unapply();
        }

        InnateEffects.Clear();
    }

    public void ApplyOnDamageEffects(ITarget target, int amount)
    {
        SortedSet<TriggeredFollowerEffectInstance> triggers = new SortedSet<TriggeredFollowerEffectInstance>(OnDamageEffects);
        TriggeredFollowerEffectInstance.TriggerAll(triggers, EffectTrigger.OnDamage, target, amount);
    }

    public void ApplyOnDamagedEffects(ITarget damageSource, int amount)
    {
        List<TriggeredFollowerEffectInstance> onDamagedEffects = new List<TriggeredFollowerEffectInstance>(OnDamagedEffects);
        TriggeredFollowerEffectInstance.TriggerAll(onDamagedEffects, EffectTrigger.OnDamaged, damageSource, amount);
    }

    public void ApplyOnKillEffects(ITarget target)
    {
        if (target is Follower killed) GameState?.FireFollowerKilled(this, killed);
        List<TriggeredFollowerEffectInstance> onKillEffects = new List<TriggeredFollowerEffectInstance>(OnKillEffects);
        TriggeredFollowerEffectInstance.TriggerAll(onKillEffects, EffectTrigger.OnKill, target);
    }

    public void ApplyOnDrawBloodEffects(ITarget target, int amount)
    {
        List<TriggeredFollowerEffectInstance> onDrawBloodEffects = new List<TriggeredFollowerEffectInstance>(OnDrawBloodEffects);
        TriggeredFollowerEffectInstance.TriggerAll(onDrawBloodEffects, EffectTrigger.OnDrawBlood, target, amount);
    }
    //public void ApplyOnKillEffects(ITarget source)
    //{
    //    Follower followerSource = source as Follower;
    //    if (followerSource != null)
    //    {
    //        foreach (TriggeredEffectInstance effect in followerSource.OnKillEffects)
    //        {
    //            effect.Trigger(this);
    //        }
    //    }
    //}

    public override bool CanPlay()
    {
        if (Owner == null || Owner.BattleRow.Followers.Count >= Player.MaxFollowerCount) return false;

        return base.CanPlay();
    }

    public bool CanAttack()
    {
        return (TimesThisAttackedThisTurn < GetAttacksPerTurn()) && (!PlayedThisTurn || HasStaticEffect(StaticEffect.Sprint)) && !SkippedAttack;
    }

    // Return true if attack happened
    public void AttackTarget(ITarget target)
    {
        TimesThisAttackedThisTurn++;
        // On Attack / On Attacked reactions resolve before the attack's own entry; hold them until it arrives.
        PlayHistoryHandler.For(GameState)?.ExpectEntry();

        Owner.GameState.FireFollowerAttacked(this);

        ApplyOnAttackEffects(target);

        Follower defendingFollower = target as Follower;
        Player defendingPlayer = target as Player;

        if (defendingFollower != null)
        {
            Owner.GameState.FireFollowerIsAttacked(defendingFollower, this);
            defendingFollower.ApplyOnAttackedEffects(this);

            if (CurrentHealth > 0 && defendingFollower.CurrentHealth > 0)
            {
                GameAction newAction = new AttackWithFollowerAction(this, defendingFollower);
                Owner.GameState.ActionHandler.AddAction(newAction);

                //AttackFollower(defendingFollower);
                
                return;
            }
        }
        else if (defendingPlayer != null && CurrentHealth > 0 && defendingPlayer.Health > 0)
        {
            GameAction newAction = new AttackWithFollowerAction(this, defendingPlayer);
            Owner.GameState.ActionHandler.AddAction(newAction);

            //AttackPlayer(defendingPlayer);
            
            return;
        }

        return;
    }
    public void ApplyOnAttackEffects(ITarget target)
    {
        List<TriggeredFollowerEffectInstance> attackEffects = new List<TriggeredFollowerEffectInstance>(OnAttackEffects);
        TriggeredFollowerEffectInstance.TriggerAllRepeated(attackEffects, EffectTrigger.OnAttack, OneMoreTime.OnAttack(Owner), target);
    }
    public void ApplyOnAttackedEffects(ITarget attacker)
    {
        List<TriggeredFollowerEffectInstance> attackedEffects = new List<TriggeredFollowerEffectInstance>(OnAttackedEffects);
        TriggeredFollowerEffectInstance.TriggerAll(attackedEffects, EffectTrigger.OnAttacked, attacker);
    }
    
    public void AttackFollower(Follower defender)
    {
        int defenderAttack = defender.GetCurrentAttack();
        int attackerAttack = GetCurrentAttack();

        Follower rightOfTarget = null;
        if (HasStaticEffect(StaticEffect.Cleave))
        {
            Follower leftOfTarget = null;
            int targetIndex = defender.Owner.BattleRow.GetIndexOfFollower(defender);
            if (targetIndex > 0)
            {
                leftOfTarget = defender.Owner.BattleRow.Followers[targetIndex - 1];
            }
            if (targetIndex < defender.Owner.BattleRow.Followers.Count - 1)
            {
                rightOfTarget = defender.Owner.BattleRow.Followers[targetIndex + 1];
            }

            if (leftOfTarget != null)
            {
                DealDamageAction damageLeft = new DealDamageAction(this, leftOfTarget, attackerAttack) { IsCombatDamage = true };
                defender.GameState.ActionHandler.AddAction(damageLeft);
            }
        }

        if (!HasStaticEffect(StaticEffect.RangedAttacker) && !HasStaticEffect(StaticEffect.Unstoppable))
        {
            DealDamageAction damageAttackerAction = new DealDamageAction(defender, this, defenderAttack) { IsCombatDamage = true };
            defender.GameState.ActionHandler.AddAction(damageAttackerAction);
        }
        DealDamageAction damageDefenderAction = new DealDamageAction(this, defender, attackerAttack) { IsCombatDamage = true };
        defender.GameState.ActionHandler.AddAction(damageDefenderAction);

        if (rightOfTarget != null)
        {
            DealDamageAction damageRight = new DealDamageAction(this, rightOfTarget, attackerAttack) { IsCombatDamage = true };
            defender.GameState.ActionHandler.AddAction(damageRight);
        }

        //ResolveDamageAction resolveDamageDefenderAction = new ResolveDamageAction(defender);
        //defender.GameState.ActionHandler.AddAction(resolveDamageDefenderAction);

        //ResolveDamageAction resolveDamageAttackerAction = new ResolveDamageAction(this);
        //defender.GameState.ActionHandler.AddAction(resolveDamageAttackerAction);
    }

    public void AttackPlayer(Player player)
    {
        DealDamageAction damageAction = new DealDamageAction(this, player, GetCurrentAttack()) { IsCombatDamage = true };
        GameState.ActionHandler.AddAction(damageAction);

        //player.ChangeHealth(this, -GetCurrentAttack());
    }

    public void ApplyOnChanged()
    {
        if (GameState.IsSimulated) return;

        OnChange?.Invoke();
    }

    public void ApplyOnTargetedEffects(Spell spell)
    {
        SortedSet<TriggeredFollowerEffectInstance> onTargetdEffects = new SortedSet<TriggeredFollowerEffectInstance>(OnTargetedEffects);
        TriggeredFollowerEffectInstance.TriggerAll(onTargetdEffects, EffectTrigger.OnTargeted);

        SpellsCastOnThis.Add(spell.MakeBaseCopy() as Spell);
    }

    public override Dictionary<OfferingType, int> GetCosts()
    {
        if (Owner == null) return Costs;

        Dictionary<OfferingType, int> reducedCosts = new Dictionary<OfferingType, int>();
        foreach (KeyValuePair<OfferingType, int> kvp in Costs)
        {
            int reduction = Owner.FollowerCostReductions[kvp.Key];
            if (kvp.Key == OfferingType.Gold) reduction += Owner.ExpensiveFollowerDiscount(kvp.Value);
            reducedCosts[kvp.Key] = Mathf.Max(0, kvp.Value - reduction);
        }

        return reducedCosts;
    }
    public int GetEffectCounter()
    {
        EffectCounter++;
        return EffectCounter;
    }
}
