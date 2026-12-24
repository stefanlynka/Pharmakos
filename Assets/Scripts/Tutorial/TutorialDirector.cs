using UnityEngine;

public static class TutorialDirector
{
    public static void Reset()
    {
        TutorialScript.Reset();
        TutorialCombatScript.Reset();
        TutorialPresenter presenter = TutorialPresenter.Ensure();
        if (presenter != null)
            presenter.ResetRun();
    }

    /// <summary>HECATOMB is about to play: a prompt still up or waiting would sit on top of it.</summary>
    public static void OnHecatomb()
    {
        if (Controller.Instance != null && Controller.Instance.IsTutorialRun && TutorialPresenter.Instance != null)
            TutorialPresenter.Instance.ResetRun();
    }

    public static void Raise(TutorialTrigger trigger, EncounterType encounter = EncounterType.None, int arg = -1)
    {
        if (Controller.Instance == null || !Controller.Instance.IsTutorialRun)
            return;

        // From a Hecatomb until its god has come down, the board is theirs: these come next turn instead.
        if ((HubrisRules.IrePending || HubrisRules.ArrivalUnderway)
            && (trigger == TutorialTrigger.RitualReady || trigger == TutorialTrigger.EndTurnHovered))
            return;

        TutorialPresenter presenter = TutorialPresenter.Ensure();
        if (presenter == null)
            return;

        for (int i = 0; i < TutorialScript.Beats.Count; i++)
        {
            TutorialBeat beat = TutorialScript.Beats[i];
            if (beat.Played || beat.Trigger != trigger)
                continue;
            if (beat.Encounter != EncounterType.None && beat.Encounter != encounter)
                continue;
            if (beat.Arg >= 0 && beat.Arg != arg)
                continue;
            if (!TutorialScript.HasPlayed(beat.RequiresId))
                continue;

            beat.Played = true;
            presenter.Enqueue(beat);
        }
    }
}
