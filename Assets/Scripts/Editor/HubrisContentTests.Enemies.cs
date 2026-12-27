using System.Collections.Generic;
using System.Linq;

// Enemies: Gold only, no rituals, four pools, and the Twist of Fate gifts made for them (Acts/EnemyTwists.cs).
public static partial class HubrisContentTests
{
    static void EnemiesHaveOnlyGold(Bench b)
    {
        foreach (OfferingType type in new[] { OfferingType.Blood, OfferingType.Bone, OfferingType.Crop, OfferingType.Scroll })
        {
            int before = b.A.Offerings[type];
            b.S.ActionHandler.AddAction(new CreateOfferingAction(b.A, type, 3, b.A.ITargetID, b.A.ITargetID));
            b.S.ActionHandler.StartEvaluating();
            b.Eq(b.A.Offerings[type], before, type.ToString());
        }
        int gold = b.A.Offerings[OfferingType.Gold];
        b.A.ChangeOffering(OfferingType.Gold, 2);
        b.Eq(b.A.Offerings[OfferingType.Gold], gold + 2, "Gold");
    }

    /// <summary>Loaded as an enemy, everyone comes without rituals or the trinkets that feed them; loaded for the player, with both.</summary>
    static void EnemiesHaveNoRituals(Bench b)
    {
        PlayerDetails delphi = Controller.Instance.ProgressionHandler.DetailsByDeckName[ProgressionHandler.DeckName.Delphi];
        b.Check(delphi.MinorRituals[2] != null, "Delphi's ritual stays in its details");
        b.A.LoadDetails(delphi, 2);
        b.Check(b.A.MinorRitual == null && b.A.MajorRitual == null, "no rituals");

        var fates = new PlayerDetails
        {
            DeckBlueprint = { [4] = new List<Card> { new Peltast() } },
            Trinkets = { [4] = new List<Trinket> { new LyreOfApolloTrinket(), new AresWhetstoneTrinket(), new CyclopsEyeTrinket() } },
        };
        b.A.LoadDetails(fates, 4);
        b.Eq(string.Join(" ", b.A.Trinkets.Select(t => t.GetType().Name)), "CyclopsEyeTrinket", "a copied player's trinkets");
    }

    /// <summary>Every regular enemy: more Gold and faster twists pool by pool, a gift that works for it, and a full deck.</summary>
    static void PoolsGetHarder(Bench b)
    {
        var details = Controller.Instance.ProgressionHandler.DetailsByDeckName;
        b.Eq(string.Join(" ", new[] { 1, 5, 6, 11, 12, 16, 17, 26 }.Select(ProgressionHandler.GetFightPool)), "1 1 2 2 3 3 4 4", "pool by floor");
        foreach (var entry in details)
        {
            PlayerDetails enemy = entry.Value;
            foreach (var gifts in enemy.TwistOfFateBuffs)
                foreach (Trinket gift in gifts.Value)
                    b.Check(!enemy.IsEnemy || !gift.NeedsRituals, entry.Key + "'s twist does nothing without rituals: " + gift.Name);
            if (!enemy.IsEnemy || !enemy.IsFightableEnemy) continue;

            for (int pool = enemy.Act == 2 ? ProgressionHandler.FirstActTwoPool : 1; pool <= ProgressionHandler.EnemyPoolCount; pool++)
            {
                string who = entry.Key + " pool " + pool;
                b.Check(enemy.DeckBlueprint.TryGetValue(pool, out List<Card> deck) && deck.Count >= 10, who + " deck");
                b.Check(enemy.StartingBattleRow.TryGetValue(pool, out List<Follower> row) && row.Count > 0, who + " row");
                b.Check(enemy.TwistOfFateBuffs.TryGetValue(pool, out List<Trinket> gift) && gift.Count > 0, who + " twist");
                if (pool == 1) continue;
                b.Check(TwistsBy(enemy, pool, 5) > TwistsBy(enemy, pool - 1, 5), who + " twists faster");
                b.Check(ProgressionHandler.EnemyGoldForFloor(enemy, FloorOf(pool)) > ProgressionHandler.EnemyGoldForFloor(enemy, FloorOf(pool - 1)), who + " more Gold");
            }
        }
        b.Eq(ProgressionHandler.NearestPool(details[ProgressionHandler.DeckName.Lethe], 2), 3, "an underworld enemy met early");
        b.Eq(ProgressionHandler.NearestPool(details[ProgressionHandler.DeckName.Lethe], 5), 4, "a pool from an older save");
    }

    static int FloorOf(int pool) => new[] { 1, Acts.LateActOneFloor, Acts.FirstActTwoFloor, Acts.LateActTwoFloor }[pool - 1];

    static int TwistsBy(PlayerDetails enemy, int pool, int turn)
    {
        (int first, int every) = ProgressionHandler.TwistTurns(enemy, pool);
        return Enumerable.Range(1, turn).Count(t => t >= first && (t - first) % every == 0);
    }

    static void KindredGiftsStack(Bench b)
    {
        Follower rat = b.Put<Rat>(b.A);
        Follower hoplite = b.Put<Hoplite>(b.A);
        Give(b, new EchidnasBroodTrinket());
        b.Eq(rat.CurrentAttack + "/" + hoplite.CurrentAttack, "2/1", "the row, Monsters only");
        Give(b, new EchidnasBroodTrinket());
        b.Eq(rat.CurrentAttack, 3, "twice");

        // The AI plans on copies: a copy must not bless the row again, but must bless who comes next.
        GameState copy = new GameState(b.S, true);
        copy.ActionHandler.StartEvaluating();
        b.Eq(copy.AI.BattleRow.Followers[0].CurrentAttack, 3, "in a copy");
        Follower late = new Rat();
        late.Init(copy.AI);
        copy.ActionHandler.AddAction(new SummonFollowerAction(late, -1, false));
        copy.ActionHandler.StartEvaluating();
        b.Eq(late.CurrentAttack, 3, "a Rat that comes later");
    }

    static void StartOfTurnGifts(Bench b)
    {
        Follower strongest = b.Put<Myrmidon>(b.H);
        b.H.DeckBlueprint = new List<Card> { new Smite() };
        foreach (Trinket gift in new Trinket[] { new SownTeethTrinket(), new TheCountlessDeadTrinket(), new StoneGazeTrinket(), new TheRiverKeepsTrinket(), new TheVerdictTrinket(), new TheRiverBurnsTrinket() })
            Give(b, gift);
        int health = b.H.Health, attack = strongest.CurrentAttack, follower = strongest.CurrentHealth;
        b.EndTurn();
        b.Eq(b.Count<Peltast>(b.A) + "/" + b.Count<NamelessDead>(b.A), "1/1", "Sown Teeth, The Countless Dead");
        b.Eq(strongest.CurrentAttack, attack - 1, "Stone Gaze");
        b.Eq(b.H.Health, health - 2, "The Verdict, The River Burns");
        b.Eq(strongest.CurrentHealth, follower - 1, "The River Burns");
        b.Check(b.A.Hand.Exists(card => card is Smite && card.Costs[OfferingType.Gold] == 0), "The River Keeps");
    }

    static void Give(Bench b, Trinket gift)
    {
        gift.ApplyEffect(b.A);
        b.S.ActionHandler.StartEvaluating();
    }
}
