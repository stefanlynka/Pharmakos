using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ShowBannerAnimation : AnimationAction
{
    private bool playerBanner; // Is it the player's banner moving, or the AI's

    public ShowBannerAnimation(GameAction gameAction, bool playerBanner) : base(gameAction)
    {
        this.playerBanner = playerBanner;
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);

        View.Instance.IsHumansTurn = playerBanner;

        // End-of-turn offering resets apply to the view when the next turn banner appears.
        SyncResourceLabels();

        FightBanner banner = playerBanner ? View.Instance.PlayerTurnBanner : View.Instance.AITurnBanner;
        banner.Show(() =>
        {
            AnimationOver();
            CallCallback();
        });
    }

    private void SyncResourceLabels()
    {
        if (View.Instance == null || Controller.Instance == null)
            return;

        SyncPlayerResources(Controller.Instance.Player1);
        SyncPlayerResources(Controller.Instance.Player2);
    }

    private void SyncPlayerResources(Player player)
    {
        if (player == null || View.Instance == null)
            return;

        ViewPlayer viewPlayer = View.Instance.GetViewPlayer(player);
        if (viewPlayer?.ViewResources == null)
            return;

        // Whoever's turn is starting sees their Gold for the turn arrive now.
        if (player.IsHuman == playerBanner)
            viewPlayer.ViewResources.RevealGoldIncome();

        viewPlayer.ViewResources.SyncToPlayerState();

        // Start-of-turn gains are already in the player's totals but their sprites play after
        // the banner, so keep them hidden until they land.
        foreach (AnimationAction queued in View.Instance.AnimationHandler.AnimationActionQueue)
        {
            if (queued is CreateOfferingAnimation offering && View.Instance.GetViewPlayer(offering.Owner) == viewPlayer)
                viewPlayer.ViewResources.QueuePendingCollect(offering.OfferingType, offering.Amount);
        }
    }

    protected override void Log()
    {
        Debug.LogWarning("ShowBannerAnimation: Moving Banner");
    }

    private void AnimationOver()
    {
        View.Instance.TurnIsEnding = false;
        View.Instance.WaitingForTurnBanner = false;
        View.Instance.DoingEndOfTurnActions = false;
    }
}
