using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>What one god's shrine offers: its ritual, three cards and a trinket. Clicking any of them, or the shrine, picks it.</summary>
public class StarterBundleBucket : MonoBehaviour
{
    public StarterBundle StarterBundle;
    [Tooltip("The statue, fire and lettering round the offer.")]
    public DevotionShrine Shrine;

    public ViewRitual ViewRitual;
    public List<CardReward> CardRewards = new List<CardReward>();
    public ViewBuff ViewTrinket;
    [Tooltip("The shrine's click area.")]
    public ViewTarget ViewTarget;

    public void Load(StarterBundle starterBundle, Action<ViewTarget> clicked)
    {
        StarterBundle = starterBundle;
        ViewTarget.OnClick = clicked;
        Shrine.ShowGod(starterBundle.Ritual, starterBundle.Line);

        ViewRitual.Init(starterBundle.Ritual, false);
        ViewRitual.SummaryPosition = PopupPosition.Above;
        BoxCollider ritualCollider = ViewRitual.GetComponent<BoxCollider>();
        if (ritualCollider != null) ritualCollider.enabled = true;
        ViewRitual.OnClick = _ => clicked?.Invoke(ViewTarget);

        // The cards keep their colliders so hovering one shows it enlarged.
        for (int i = 0; i < CardRewards.Count; i++)
            CardRewards[i].Load(starterBundle.Cards[i], _ => clicked?.Invoke(ViewTarget), true);

        ViewTrinket.SetBuffData(starterBundle.Trinket.MyEffect, starterBundle.Trinket.GetDescriptionData());
        ViewTrinket.SetVisible(true);

        ShowCardsChosen(false);
    }

    public void SetSelected(bool selected)
    {
        Shrine.SetMood(selected ? DevotionShrine.Mood.Chosen : DevotionShrine.Mood.PassedOver);
        ShowCardsChosen(selected);
    }

    void ShowCardsChosen(bool chosen)
    {
        foreach (CardReward reward in CardRewards)
            if (reward.ViewCard != null) reward.ViewCard.SetHighlight(chosen, HighlightState.Choice);
    }
}
