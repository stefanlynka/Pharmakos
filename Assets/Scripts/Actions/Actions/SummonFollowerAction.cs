using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SummonFollowerAction : GameAction
{
    public Follower Follower;
    public int Index;
    public bool CreateCrops = true;

    // Stats as the follower enters play. A follower that has no card view yet (a copy such as Reflection's)
    // gets its view made with these rather than its printed stats.
    int enteringAttack;
    int enteringHealth;

    public SummonFollowerAction(Follower follower, int index = -1, bool createCrops = true)
    {
        Follower = follower;
        if (index == -1) 
        {
            Index = Follower.Owner.BattleRow.Followers.Count;
        }
        else
        {
            Index = index;
        }

        CreateCrops = createCrops;
    }

    public override void AddPlayHistoryResults(TriggeredEffectPlayHistory record)
    {
        record.AddResult(Follower);
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        SummonFollowerAction copy = (SummonFollowerAction)MemberwiseClone();
        copy.Follower = newOwner.GameState.GetTargetByID<Follower>(Follower.GetID());

        return copy;
    }

    public override void Execute(bool simulated = false, bool successful = true)
    {
        enteringAttack = Follower.CurrentAttack;
        enteringHealth = Follower.CurrentHealth;

        bool success = Follower.Owner.SummonFollower(Follower, Index, CreateCrops);

        if (!simulated && success)
            TutorialCombatScript.OnBoardChanged();

        base.Execute(simulated, success);
    }

    public override List<AnimationAction> GetAnimationActions()
    {
        List<AnimationAction> animationActions = new List<AnimationAction>()
        {
            new MoveCardAnimation(this, Follower, Follower.Owner, GameZone.Hand, Follower.Owner, GameZone.BattleRow, 0.2f, Index)
                .WithNewViewStats(enteringAttack, enteringHealth),
            //new SummonFollowerAnimation(this)
        };
        return animationActions;
    }

    public override void LogAction()
    {
        Debug.LogWarning("SummonFollowerAction: " + Follower.Owner.GetName() + " summons " + Follower.GetName());
    }
}
