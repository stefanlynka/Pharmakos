using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Run End: shows the Success or Game Over screen with a made-up run on it, from the main menu in play mode, to
/// check the RunRecap prefab without playing to the end. Nothing is saved; leave play mode afterwards.
/// </summary>
public static class RunEndPreview
{
    const string SampleDeck = "Typhon,Chariot,Hoplite,Hoplite,Peltast,Peltast,Myrmidon,Hippeis,Smite,Smite,Scry,Drown,Panic,"
        + "Nekyia,Satyr,Satyr,Maenad,Charon,Echo,Talaria,TheBoulder,Medea,Sphinx,Minotaur,DragonTeeth";

    [MenuItem("Tools/Run End/Won")] static void Won() => Show(true, ProgressionHandler.DeckName.Serpent, 11, Descent.First, 25, 5);
    [MenuItem("Tools/Run End/Lost")] static void Lost() => Show(false, ProgressionHandler.DeckName.Judges, 22, Descent.Second, 25, 9);
    [MenuItem("Tools/Run End/Lost on the first floor")] static void LostEarly() => Show(false, ProgressionHandler.DeckName.Cyclops, 1, Descent.First, 10, 0);
    [MenuItem("Tools/Run End/Won", true)] [MenuItem("Tools/Run End/Lost", true)] [MenuItem("Tools/Run End/Lost on the first floor", true)]
    static bool CanShow() => EditorApplication.isPlaying;

    public static void Show(bool won, ProgressionHandler.DeckName enemy, int floor, Descent descent, int cards, int trinkets)
    {
        Controller controller = Controller.Instance;
        if (controller.HumanPlayerDetails == null) Set(controller, "HumanPlayerDetails", new PlayerDetails());
        if (controller.ProgressionHandler == null) Set(controller, "ProgressionHandler", new ProgressionHandler());

        PlayerDetails details = controller.HumanPlayerDetails;
        Assembly game = typeof(Controller).Assembly;
        List<Card> deck = SampleDeck.Split(',').Select(n => game.GetType(n)).Where(t => t != null)
            .Select(t => (Card)Activator.CreateInstance(t)).Reverse().Take(cards).ToList();
        details.DeckBlueprint[0] = deck;
        details.MajorRituals[0] = new ZeusMajor();
        details.MinorRituals.Clear();
        if (floor > 1) details.MinorRituals[0] = new AphroditeMinor();
        details.Trinkets[0] = game.GetTypes()
            .Where(t => typeof(Trinket).IsAssignableFrom(t) && !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) != null
                && Resources.Load<Sprite>("Images/Icons/Trinkets/" + t.Name.Replace("Trinket", "")) != null)
            .Take(trinkets).Select(t => (Trinket)Activator.CreateInstance(t)).ToList();

        controller.ProgressionHandler.CurrentEnemy = enemy;
        controller.ProgressionHandler.CurrentLevel = floor;
        controller.SacrificedFollowers.Clear();
        if (floor > 3) controller.SacrificedFollowers.AddRange(deck.OfType<Follower>().Take(floor / 5));
        Set(null, "Enabled", true);
        Set(null, "Crossings", floor / 8);
        Set(null, "BestTurnThisRun", floor > 1 ? 9 + floor : 3);
        Descents.Resume(descent);

        ScreenHandler.Instance.HideScreen(ScreenName.Start, true);
        ScreenHandler.Instance.HideScreen(won ? ScreenName.GameOver : ScreenName.Success, true);
        ScreenHandler.Instance.ShowScreen(won ? ScreenName.Success : ScreenName.GameOver);
        foreach (RunRecap recap in UnityEngine.Object.FindObjectsOfType<RunRecap>())
            if (recap.Won == won) recap.Fill(); // the screen may have been open already
    }

    /// <summary>Sets a field or a property with a private setter: on the controller, or on HubrisRules when there's no target.</summary>
    static void Set(object target, string name, object value)
    {
        Type type = target != null ? target.GetType() : typeof(HubrisRules);
        const BindingFlags any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        FieldInfo field = type.GetField(name, any);
        if (field != null) field.SetValue(target, value);
        else type.GetProperty(name, any).GetSetMethod(true).Invoke(target, new[] { value });
    }
}
