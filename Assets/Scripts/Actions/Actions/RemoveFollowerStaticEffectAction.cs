using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;

// Not sure it's possible or necessary to do this

public class RemoveFollowerStaticEffectAction : GameAction
{
    //public ITarget Source;
    public ITarget Target;
    public StaticEffect StaticEffectName = StaticEffect.None;

    public RemoveFollowerStaticEffectAction(ITarget target, StaticEffect staticEffectName)
    {
        Target = target;
        StaticEffectName = staticEffectName;
    }

    public override bool CanRepeat => false;

    public override GameAction DeepCopy(Player newOwner)
    {
        RemoveFollowerStaticEffectAction copy = (RemoveFollowerStaticEffectAction)MemberwiseClone();

        if (Target != null) copy.Target = newOwner.GameState.GetTargetByID<ITarget>(Target.GetID());

        return copy;
    }

    public override void Execute(bool simulated = false, bool success = true)
    {
        if (Target is Follower followerTarget)
        {
            // Removes one stack, the most recently given, so a temporary grant (Pan's Flute, Ares' Major
            // ritual) takes back its own stack and leaves the card's innate one.
            for (int i = followerTarget.InnateEffects.Count - 1; i >= 0; i--)
            {
                FollowerEffect followerEffect = followerTarget.InnateEffects[i];
                if (followerEffect is StaticEffectDef staticEffectDef && staticEffectDef.StaticEffectName == StaticEffectName)
                {
                    followerEffect.Unapply();
                    followerTarget.InnateEffects.RemoveAt(i);
                    break;
                }
            }
            //StaticEffectDef newStaticEffectDef = new StaticEffectDef(EffectTarget.Self, StaticEffectName);
            //followerTarget.InnateEffects.Add(newStaticEffectDef);
            //newStaticEffectDef.Apply(followerTarget);
        }

        base.Execute(simulated);
    }

    public override List<AnimationAction> GetAnimationActions()
    {
        List<AnimationAction> animationActions = new List<AnimationAction>()
        {
        };

        return animationActions;
    }

}
