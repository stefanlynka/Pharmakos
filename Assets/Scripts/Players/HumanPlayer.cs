using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class HumanPlayer : Player
{
    public HumanPlayer()
    {
        IsHuman = true;
    }

    public override void StartTurn()
    {
        TurnNumber++;
        base.StartTurn();
        if (Controller.Instance != null
            && Controller.Instance.IsTutorialRun
            && Controller.Instance.CanonGameState != null
            && ReferenceEquals(Controller.Instance.CanonGameState.CurrentPlayer, this))
        {
            EncounterType encounter = TutorialCombatScript.ActiveEncounter;
            // The scripted enemy's turns: a god in its place has prompts of its own.
            if (!HubrisRules.GodFight)
                TutorialDirector.Raise(TutorialTrigger.CombatTurnStarted, encounter, TurnNumber);
            TutorialHecatomb.OnHumanTurnStarted(this);
            TutorialCombatScript.OnBoardChanged();
        }
    }
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
