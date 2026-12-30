using System;
using System.Collections.Generic;

// The cards of the launch content push (Docs/Design/StoryAndActs.md, 25 Dec 2026): the ten new encounters, the new
// bosses and the two new gods. Saves store cards by class name, so don't rename them. Each borrows a painting until a
// file named after its class exists in Images/Cards.

/// <summary>A follower of the act content: stats, text and keywords in the constructor, effects in <see cref="Follower.SetupInnateEffects"/>.</summary>
public abstract class ActFollower : Follower, IPlaceholderArt, IReferencesCards, IActContent
{
    readonly StaticEffect[] keywords;
    readonly Func<Card>[] references;

    public string PlaceholderArt { get; }

    protected ActFollower(string name, int gold, FollowerType type, int attack, int health, string text, string art,
        IconType icon = IconType.None, int value = 0, StaticEffect[] keywords = null, params Func<Card>[] references) : base()
    {
        Costs = HubrisContent.GoldCost(gold);
        OverrideName = name;
        Type = type;
        SetBaseStats(attack, health);
        Text = text;
        Icon = icon;
        PlaceholderArt = art;
        inherentValue = value;
        this.keywords = keywords;
        this.references = references;
        SetupInnateEffects();
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        if (keywords == null) return;
        foreach (StaticEffect keyword in keywords)
            InnateEffects.Add(new StaticEffectDef(EffectTarget.Self, keyword));
    }

    /// <summary>
    /// Adds "when <paramref name="trigger"/>, <paramref name="run"/>(this follower, what set it off)". Clones share the
    /// delegate, so it must be a static method or a lambda that captures nothing: always work from the follower passed in.
    /// </summary>
    protected void On(EffectTrigger trigger, Action<Follower, ITarget> run)
    {
        CustomEffectDef def = new CustomEffectDef(EffectTarget.Self);
        def.ApplyInstanceAction = (effect, follower, offset) =>
            effect.EffectInstances.Add(new ActEffectInstance(effect, follower, offset, trigger, run));
        InnateEffects.Add(def);
    }

    protected static void Queue(Follower follower, GameAction action) => follower.Owner.GameState.ActionHandler.AddAction(action);

    public void AddReferencedCards(List<Card> cards)
    {
        if (references == null) return;
        foreach (Func<Card> make in references) cards.Add(make());
    }
}

/// <summary>Runs a card's own effect when its trigger fires (see <see cref="ActFollower.On"/>).</summary>
public class ActEffectInstance : TriggeredFollowerEffectInstance
{
    readonly Action<Follower, ITarget> run;

    public ActEffectInstance(FollowerEffect def, Follower affectedFollower, int offset, EffectTrigger trigger, Action<Follower, ITarget> run)
        : base(def, affectedFollower, offset, 0, trigger)
    {
        this.run = run;
    }

    public override void Trigger(ITarget target = null, int amount = 0) => run(AffectedFollower, target);
}

/// <summary>Picks followers out of a row. Pure model code, safe in the AI's simulation.</summary>
public static class ActTargeting
{
    /// <summary>The follower with the most Attack, still standing (ties: the rightmost), or null.</summary>
    public static Follower MostAttack(Player player) => Best(player, f => f.GetCurrentAttack());
    /// <summary>The follower with the least Attack, still standing (ties: the rightmost), or null.</summary>
    public static Follower LeastAttack(Player player) => Best(player, f => -f.GetCurrentAttack());
    /// <summary>The follower with the most Health, still standing (ties: the rightmost), or null.</summary>
    public static Follower MostHealth(Player player) => Best(player, f => f.CurrentHealth);

    static Follower Best(Player player, Func<Follower, int> score)
    {
        Follower best = null;
        int bestScore = int.MinValue;
        if (player?.BattleRow == null) return null;
        foreach (Follower follower in player.BattleRow.Followers)
        {
            if (!follower.Alive || follower.CurrentHealth <= 0) continue;
            int value = score(follower);
            if (value < bestScore) continue;
            best = follower;
            bestScore = value;
        }
        return best;
    }
}

// ============================================================================================ the Argonauts ===

// They snatched the food from blind Phineus's table.
public class Harpy : ActFollower
{
    public Harpy() : base("Harpy", 1, FollowerType.Monster, 1, 1, "Sprint\nOn Draw Blood: Gain 1 Gold", "Siren", IconType.Blood, 2,
        new[] { StaticEffect.Sprint }) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnDrawBlood, (self, _) => Queue(self, new CreateOfferingAction(self.Owner, OfferingType.Gold, 1, self.ID, self.Owner.ITargetID)));
    }
}

// Zetes and Calais, sons of the north wind, who ran the Harpies down.
public class Boreads : ActFollower
{
    public Boreads() : base("The Boreads", 2, FollowerType.Mortal, 2, 2, "Sprint\nOn Kill: Can attack again", "Ekdromos", IconType.Sickle, 3,
        new[] { StaticEffect.Sprint }) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef again = new CustomEffectDef(EffectTarget.Self);
        again.ApplyInstanceAction = (def, follower, offset) =>
            def.EffectInstances.Add(new GrantFrenzyThisTurnInstance(def, follower, offset, 0, EffectTrigger.OnKill));
        InnateEffects.Add(again);
    }
}

// ================================================================================================== Calydon ===

// Artemis sent it to ruin a king's fields.
public class CalydonianBoar : ActFollower
{
    public CalydonianBoar() : base("Calydonian Boar", 4, FollowerType.Beast, 4, 7, "OnAttack: Also damage the target's neighbours", "Boar",
        IconType.Sword, 4, new[] { StaticEffect.Cleave }) { }
}

// He'd live as long as a log lasted in the fire.
public class Meleager : ActFollower
{
    public Meleager() : base("Meleager", 2, FollowerType.Mortal, 4, 5, "End of your turn: Takes 1 damage", "Diomedes", IconType.Sundial) { }

    public override void DoEndOfMyTurnEffects()
    {
        base.DoEndOfMyTurnEffects();
        if (Alive) Queue(this, new DealDamageAction(Owner, this, 1));
    }
}

// ================================================================================================= Colchis ===

// The fire-breathing bulls Jason had to yoke.
public class BronzeBull : ActFollower
{
    public BronzeBull() : base("Bronze Bull", 3, FollowerType.Object, 2, 5, "On Attack: Deal 1 damage to all enemies", "Minotaur", IconType.Sword, 4) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef breath = new CustomEffectDef(EffectTarget.Self);
        breath.ApplyInstanceAction = (def, follower, offset) =>
        {
            DamageAllEnemiesInstance fire = new DamageAllEnemiesInstance(def, follower, offset, 0, EffectTrigger.OnAttack);
            fire.Init(1);
            def.EffectInstances.Add(fire);
        };
        InnateEffects.Add(breath);
    }
}

// It guarded the Fleece and never closed its eyes.
public class SleeplessDragon : ActFollower
{
    public SleeplessDragon() : base("Sleepless Dragon", 4, FollowerType.Monster, 2, 9, "Taunt\nOn Damaged: Gain +1 Attack", "Dragon", IconType.Target, 4,
        new[] { StaticEffect.Taunt }) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnDamaged, (self, _) => Queue(self, new ChangeStatsAction(self, 1, 0)));
    }
}

// ============================================================================================== the Gorgons ===

// The strong one. To strike her you have to look at her.
public class Stheno : ActFollower
{
    public Stheno() : base("Stheno", 3, FollowerType.Monster, 3, 5, "On Attacked: Turn the attacker to stone if it has less attack", "Gorgon", IconType.Shield, 4) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        CustomEffectDef gaze = new CustomEffectDef(EffectTarget.Self);
        gaze.ApplyInstanceAction = (def, follower, offset) =>
        {
            TurnToStoneInstance stone = new TurnToStoneInstance(def, follower, offset, 0, EffectTrigger.OnAttacked);
            stone.Init(useTargetInsteadOfType: true);
            def.EffectInstances.Add(stone);
        };
        InnateEffects.Add(gaze);
    }
}

// The far-roaming one. She looks first.
public class Euryale : ActFollower
{
    public Euryale() : base("Euryale", 3, FollowerType.Monster, 2, 4, "On Enter: Turn the enemy Follower with the most Attack to stone", "Gorgon", IconType.Horn, 1) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnEnter, (self, _) =>
        {
            Follower seen = ActTargeting.MostAttack(self.Owner.GetOtherPlayer());
            if (seen != null) Queue(self, new SetStatsAction(seen, 0, -1));
        });
    }
}

// ==================================================================================================== Aeaea ===

public class Circe : ActFollower
{
    public Circe() : base("Circe", 3, FollowerType.Divine, 2, 3, "On Enter: Turn the enemy Follower with the most Attack into a 1/1 Swine", "Medea", IconType.Horn, 1,
        null, () => new Swine()) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnEnter, (self, _) =>
        {
            Follower guest = ActTargeting.MostAttack(self.Owner.GetOtherPlayer());
            if (guest != null) Queue(self, new TransformFollowerAction(guest, typeof(Swine)));
        });
    }
}

public class Swine : ActFollower
{
    public Swine() : base("Swine", 0, FollowerType.Beast, 1, 1, "", "Boar") { }
}

// ================================================================================================= Asphodel ===

public class PaleMeadow : ActFollower
{
    public PaleMeadow() : base("Pale Meadow", 2, FollowerType.Object, 0, 4, "Immobile\nEnd of your turn: Summon a 1/1 Nameless Dead", "WallOfTroy", IconType.Sundial, 5,
        new[] { StaticEffect.Immobile }, () => new NamelessDead()) { }

    public override void DoEndOfMyTurnEffects()
    {
        base.DoEndOfMyTurnEffects();
        if (!Alive) return;
        NamelessDead dead = new NamelessDead();
        dead.Init(Owner);
        Queue(this, new SummonFollowerAction(dead));
    }
}

// They drank from Lethe and forgot who they were.
public class NamelessDead : ActFollower
{
    public NamelessDead() : base("Nameless Dead", 0, FollowerType.Mortal, 1, 1, "", "Shade") { }
}

// ================================================================================================= Tartarus ===

// Up, and up, and down again.
public class Sisyphus : ActFollower
{
    public Sisyphus() : base("Sisyphus", 3, FollowerType.Mortal, 1, 6, "Start of your turn: Double this Follower's Attack\nOn Draw Blood: Its Attack becomes 1", "Hector",
        IconType.Sundial, 4) { }

    public override void DoStartOfMyTurnEffects()
    {
        base.DoStartOfMyTurnEffects();
        if (Alive && CurrentAttack > 0) Queue(this, new ChangeStatsAction(this, CurrentAttack, 0));
    }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnDrawBlood, (self, _) => Queue(self, new SetStatsAction(self, 1, -1)));
    }
}

// Everything he wants, just out of reach.
public class Tantalus : ActFollower
{
    public Tantalus() : base("Tantalus", 2, FollowerType.Mortal, 1, 5, "When an enemy Follower enters: Gain +1 Attack", "Icarus", IconType.Star, 2) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnAnyFollowerEnter, (self, entered) =>
        {
            if (entered is Follower follower && follower.Owner != self.Owner) Queue(self, new ChangeStatsAction(self, 1, 0));
        });
    }
}

// Bound to a burning wheel for looking at Hera.
public class Ixion : ActFollower
{
    public Ixion() : base("Ixion", 2, FollowerType.Mortal, 2, 5, "End of your turn: Deal 1 damage to every other Follower", "Icarus", IconType.Sundial, 3) { }

    public override void DoEndOfMyTurnEffects()
    {
        base.DoEndOfMyTurnEffects();
        if (!Alive) return;
        foreach (Follower follower in new List<Follower>(ITarget.GetAllFollowers(Owner)))
            if (follower != this) Queue(this, new DealDamageAction(Owner, follower, 1));
    }
}

// =============================================================================================== the Furies ===

// The unceasing.
public class Alecto : ActFollower
{
    public Alecto() : base("Alecto", 3, FollowerType.Monster, 3, 4, "Frenzy", "Erinyes", IconType.Sword, 3, new[] { StaticEffect.Frenzy }) { }
}

// The grudging.
public class Megaera : ActFollower
{
    public Megaera() : base("Megaera", 2, FollowerType.Monster, 2, 4, "When an enemy Follower enters: Deal 1 damage to it", "Erinyes", IconType.Star, 3) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnAnyFollowerEnter, (self, entered) =>
        {
            if (entered is Follower follower && follower.Owner != self.Owner) Queue(self, new DealDamageAction(self.Owner, follower, 1));
        });
    }
}

// The avenger of blood.
public class Tisiphone : ActFollower
{
    public Tisiphone() : base("Tisiphone", 3, FollowerType.Monster, 2, 5, "When another of your Followers dies: Deal 1 damage to each enemy Follower", "Erinyes",
        IconType.Skull, 4) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnAnyFollowerDeath, (self, died) =>
        {
            if (!(died is Follower follower) || follower == self || follower.Owner != self.Owner) return;
            foreach (Follower enemy in new List<Follower>(self.Owner.GetOtherPlayer().BattleRow.Followers))
                Queue(self, new DealDamageAction(self.Owner, enemy, 1));
        });
    }
}

// ======================================================================================= the House of Sleep ===

public class Hypnos : ActFollower
{
    public Hypnos() : base("Hypnos", 3, FollowerType.Divine, 1, 6, "Start of your turn: The enemy Follower with the most Attack is Immobile until its next turn ends", "Endymion",
        IconType.Sundial, 6) { }

    public override void DoStartOfMyTurnEffects()
    {
        base.DoStartOfMyTurnEffects();
        if (Alive) Queue(this, new PutToSleepAction(Owner.GetOtherPlayer()));
    }
}

// He takes the shape of whoever you'd most like to see.
public class Morpheus : ActFollower
{
    public Morpheus() : base("Morpheus", 4, FollowerType.Divine, 1, 3, "On Enter: Summon a copy of the enemy Follower with the most Attack", "Reflection", IconType.Horn, 1) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnEnter, (self, _) =>
        {
            Follower dreamt = ActTargeting.MostAttack(self.Owner.GetOtherPlayer());
            if (dreamt != null) Queue(self, new SummonFollowerCopyAction(self.Owner, dreamt));
        });
    }
}

// The nightmare that wakes you.
public class Phobetor : ActFollower
{
    public Phobetor() : base("Phobetor", 3, FollowerType.Monster, 3, 3, "Sprint\nOn Draw Blood: Your opponent discards a random card", "Phantasma", IconType.Blood, 3,
        new[] { StaticEffect.Sprint }) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnDrawBlood, (self, _) =>
        {
            Player opponent = self.Owner.GetOtherPlayer();
            if (opponent.Hand.Count == 0) return;
            Card card = opponent.Hand[self.Owner.GameState.RNG.Next(0, opponent.Hand.Count)];
            Queue(self, new DiscardCardAction(self, opponent, card));
        });
    }
}

// =================================================================================================== Lethe ===

// One mouthful, and you forget why you came down.
public class NaiadOfLethe : ActFollower
{
    public NaiadOfLethe() : base("Naiad of Lethe", 2, FollowerType.Divine, 2, 4, "On Enter: Your opponent discards a random card", "Nereid", IconType.Horn, 1) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnEnter, (self, _) =>
        {
            Player opponent = self.Owner.GetOtherPlayer();
            if (opponent.Hand.Count == 0) return;
            Card card = opponent.Hand[self.Owner.GameState.RNG.Next(0, opponent.Hand.Count)];
            Queue(self, new DiscardCardAction(self, opponent, card));
        });
    }
}

// They drank too deep. Touch them and you start to forget as well.
public class TheForgetful : ActFollower
{
    public TheForgetful() : base("The Forgetful", 2, FollowerType.Mortal, 2, 5, "On Damage: Reduce target's Attack by 2", "Shade", IconType.Fangs, 3) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnDamage, (self, touched) =>
        {
            if (touched is Follower follower && follower.Alive) Queue(self, new ChangeStatsAction(follower, -2, 0));
        });
    }
}

// ============================================================================================== Phlegethon ===

public class RiverOfFire : ActFollower
{
    public RiverOfFire() : base("River of Fire", 3, FollowerType.Object, 0, 5, "Immobile\nEnd of your turn: Deal 1 damage to all enemies", "WallOfTroy", IconType.Sundial, 5,
        new[] { StaticEffect.Immobile }) { }

    public override void DoEndOfMyTurnEffects()
    {
        base.DoEndOfMyTurnEffects();
        if (Alive) BurnEnemies(this);
    }

    /// <summary>1 damage to each enemy Follower, then to the enemy.</summary>
    public static void BurnEnemies(Follower from)
    {
        Player enemy = from.Owner.GetOtherPlayer();
        foreach (Follower follower in new List<Follower>(enemy.BattleRow.Followers))
            Queue(from, new DealDamageAction(from.Owner, follower, 1));
        Queue(from, new DealDamageAction(from.Owner, enemy, 1));
    }
}

// Burnt all the way through, and still walking.
public class CinderShade : ActFollower
{
    public CinderShade() : base("Cinder Shade", 1, FollowerType.Monster, 1, 1, "On Death: Deal 1 damage to all enemies", "Ataphoi", IconType.Skull, 1) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnDeath, (self, _) => RiverOfFire.BurnEnemies(self));
    }
}

// ========================================================================================== the Crossroads ===

// The nymphs who light Hecate's way. Look at the torches too long and you go mad.
public class Lampad : ActFollower
{
    public Lampad() : base("Lampad", 2, FollowerType.Divine, 2, 3, "Archer\nWhen you cast a spell: Gain +1 Attack", "AcolyteOfHecate", IconType.Scroll, 3,
        new[] { StaticEffect.RangedAttacker }) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnAnySpellCast, (self, _) => Queue(self, new ChangeStatsAction(self, 1, 0)));
    }
}

// You hear them before she comes.
public class HoundOfHecate : ActFollower
{
    public HoundOfHecate() : base("Hound of Hecate", 2, FollowerType.Beast, 2, 3, "On Enter: Summon a 1/1 Hound with Sprint", "Hound", IconType.Horn, 1,
        null, () => new Hound()) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnEnter, (self, _) =>
        {
            Hound hound = new Hound();
            hound.Init(self.Owner);
            Queue(self, new SummonFollowerAction(hound));
        });
    }
}

// ================================================================================ the Garden of Persephone ===

// He saw her eat the seeds, and he told. She made him an owl for it.
public class Ascalaphus : ActFollower
{
    public Ascalaphus() : base("Ascalaphus", 2, FollowerType.Beast, 1, 5, "When an enemy Follower enters: You gain 2 life", "Strix", IconType.Star, 3) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnAnyFollowerEnter, (self, entered) =>
        {
            if (entered is Follower follower && follower.Owner != self.Owner) Queue(self, new ChangePlayerHealthAction(self.Owner, self, 2));
        });
    }
}

// Nobody has picked them since she left.
public class PomegranateTree : ActFollower
{
    public PomegranateTree() : base("Pomegranate Tree", 2, FollowerType.Object, 0, 5, "Taunt\nImmobile\nEnd of your turn: Adjacent Followers gain +1 Health", "WallOfTroy", IconType.Sundial, 4,
        new[] { StaticEffect.Taunt, StaticEffect.Immobile })
    {
        AffectsAdjacent = true;
    }

    public override void DoEndOfMyTurnEffects()
    {
        base.DoEndOfMyTurnEffects();
        if (!Alive) return;
        foreach (Follower neighbour in GetAllAdjacentFollowers())
            Queue(this, new ChangeStatsAction(neighbour, 0, 1));
    }
}

// ====================================================================================== the Hundred-Handers ===

// Three hundred rocks at a throw, between the three of them.
public class Cottus : ActFollower
{
    public Cottus() : base("Cottus", 4, FollowerType.Monster, 3, 8, "Frenzy", "Cyclops", IconType.Sword, 4, new[] { StaticEffect.Frenzy }) { }
}

public class Briareus : ActFollower
{
    public Briareus() : base("Briareus", 5, FollowerType.Monster, 4, 10, "Taunt\nOnAttack: Also damage the target's neighbours", "Typhon", IconType.Target, 5,
        new[] { StaticEffect.Taunt, StaticEffect.Cleave }) { }
}

// =============================================================================================== the bosses ===

// Small, in the grass, and enough.
public class Adder : ActFollower
{
    public Adder() : base("Adder", 2, FollowerType.Beast, 1, 2, "On Damage: Destroy the damaged Follower", "Pytho", IconType.Fangs, 4) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnDamage, (self, bitten) =>
        {
            if (bitten is Follower follower && follower.Alive) Queue(self, new KillFollowerAction(self, follower));
        });
    }
}

public class EyeOfArgus : ActFollower
{
    public EyeOfArgus() : base("Eye of Argus", 1, FollowerType.Object, 1, 2, "Archer", "Toxotes", IconType.Bow, 1, new[] { StaticEffect.RangedAttacker }) { }
}

public class Minos : ActFollower
{
    public Minos() : base("Minos", 3, FollowerType.Mortal, 3, 5, "On Enter: Destroy the enemy Follower with the least Attack", "Agamemnon", IconType.Horn, 1) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnEnter, (self, _) =>
        {
            Follower least = ActTargeting.LeastAttack(self.Owner.GetOtherPlayer());
            if (least != null) Queue(self, new KillFollowerAction(self, least));
        });
    }
}

public class Rhadamanthus : ActFollower
{
    public Rhadamanthus() : base("Rhadamanthus", 3, FollowerType.Mortal, 3, 4, "On Enter: Deal 3 damage to the enemy Follower with the most Attack", "Menelaus", IconType.Horn, 1) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnEnter, (self, _) =>
        {
            Follower most = ActTargeting.MostAttack(self.Owner.GetOtherPlayer());
            if (most != null) Queue(self, new DealDamageAction(self.Owner, most, 3));
        });
    }
}

// He holds the keys.
public class Aeacus : ActFollower
{
    public Aeacus() : base("Aeacus", 3, FollowerType.Mortal, 2, 6, "Taunt\nOn Enter: Gain 3 life", "Calchas", IconType.Target, 1, new[] { StaticEffect.Taunt }) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnEnter, (self, _) => Queue(self, new ChangePlayerHealthAction(self.Owner, self.Owner, 3)));
    }
}

// ============================================================================================= the new gods ===

// Horse in front, fish behind.
public class Hippocamp : ActFollower, IHubrisContent
{
    public Hippocamp() : base("Hippocamp", 2, FollowerType.Beast, 3, 2, "Sprint", "Pegasus", IconType.Bolt, 0, new[] { StaticEffect.Sprint }) { }
}

// He blows the conch and the sea answers.
public class Triton : ActFollower, IHubrisContent
{
    public Triton() : base("Triton", 3, FollowerType.Divine, 2, 5, "On Enter: All enemy Followers lose 1 Attack", "Nereid", IconType.Horn, 1) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnEnter, (self, _) =>
        {
            foreach (Follower follower in new List<Follower>(self.Owner.GetOtherPlayer().BattleRow.Followers))
                Queue(self, new ChangeStatsAction(follower, -1, 0));
        });
    }
}

// Taken once, and ten years of war.
public class Helen : ActFollower, IHubrisContent
{
    public Helen() : base("Helen", 3, FollowerType.Mortal, 1, 4, "Taunt\nOn Death: The enemy Follower with the most Attack goes over to your side", "Hippolyta", IconType.Skull, 4,
        new[] { StaticEffect.Taunt }) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnDeath, (self, _) => GoOver(self, ActTargeting.MostAttack(self.Owner.GetOtherPlayer())));
    }

    /// <summary>Queues a follower going over to this one's side, if there is one and there's room.</summary>
    public static void GoOver(Follower to, Follower follower)
    {
        if (follower != null) Queue(to, new TakeControlOfFollowerAction(to.Owner, follower));
    }
}

// Love returned: brother of Eros.
public class Anteros : ActFollower, IHubrisContent
{
    public Anteros() : base("Anteros", 3, FollowerType.Divine, 2, 2, "Archer\nOn Enter: The enemy Follower with the least Attack goes over to your side", "Paris", IconType.Horn, 1,
        new[] { StaticEffect.RangedAttacker }) { }

    public override void SetupInnateEffects()
    {
        base.SetupInnateEffects();
        On(EffectTrigger.OnEnter, (self, _) => Helen.GoOver(self, ActTargeting.LeastAttack(self.Owner.GetOtherPlayer())));
    }
}
