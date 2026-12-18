/// <summary>
/// "One more" for an offering (Docs/Design/HubrisContent.md §4, §9): something that makes the base rule pay one more of
/// its offering. Followers that enter a row on your turn make one more Crop; your spells make one more Scroll;
/// followers that die on your turn make one more Bone; each change to a life total on your turn makes one more Blood.
/// A player effect (the favours) or a follower in the row (the multipliers Triptolemus, Thamyris, Thanatos) implements
/// it; each one adds 1.
/// </summary>
public interface IOneMoreOffering
{
    OfferingType OneMoreOf { get; }
}

/// <summary>
/// The four places that make offerings (Player.SummonFollower, Spell.Play, FollowerDeathAction, Player.ChangeHealth)
/// ask here how many more the player making it gets. Pure model code: it reads the player's effects and row live, so
/// deep copies need nothing of their own, and a multiplier that switches sides helps its new owner. Effects may instead
/// raise <see cref="Player.OfferingBonus"/> in Apply and lower it in Unapply (the favours do); it's added in here too.
/// </summary>
public static class OneMore
{
    /// <summary>
    /// How many more of this offering the player gets each time the base rule makes it. Player effects that add to it
    /// flare their icon (not in simulations).
    /// </summary>
    public static int Extra(Player player, OfferingType type)
    {
        if (player == null)
            return 0;

        int extra = 0;
        if (player.OfferingBonus != null && player.OfferingBonus.TryGetValue(type, out int counted))
            extra += System.Math.Max(0, counted);

        foreach (PlayerEffect effect in player.PlayerEffects)
        {
            if (effect is IOneMoreOffering more && more.OneMoreOf == type)
            {
                extra++;
                (effect as StaticPlayerEffect)?.MarkTriggered();
            }
        }

        if (player.BattleRow != null)
        {
            foreach (Follower follower in player.BattleRow.Followers)
            {
                if (follower is IOneMoreOffering more && more.OneMoreOf == type && follower.CurrentHealth > 0)
                    extra++;
            }
        }

        return extra;
    }
}
