#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;

/// <summary>
/// A small line-based script for recording gameplay takes (shorts, trailers, Steam clips) without writing C#:
/// each line becomes ClipDirector steps. Run from MCP execute_code in play mode:
///     ShortsScript.Run("Tools/Shorts/takes/poseidon_flood.take");   // a file (project-relative or absolute)
///     ShortsScript.Run("chamber\nshowcase 1\nrecord x\n...");          // or the text itself
/// then poll ShortsScript.Status until it starts with "done" (or "failed"). ShortsScript.Check(text) parses a script
/// without running it. The language (one command per line, # comments) is documented in Tools/Shorts/README.md.
/// </summary>
public static class ShortsScript
{
    /// <summary>ClipDirector's status, or the parse error of the last Run.</summary>
    public static string Status => parseError ?? ClipDirector.Status;
    static string parseError;

    /// <summary>Parses and runs a take script (a file path or the script text). False if it doesn't parse or a take is running.</summary>
    public static bool Run(string pathOrText)
    {
        parseError = null;
        ClipDirector.Take take;
        try { take = Compile(ReadScript(pathOrText)); }
        catch (Exception e) { parseError = "failed: parse error: " + e.Message; return false; }
        return ClipDirector.Play(take);
    }

    /// <summary>Parses a script without running it: "ok" or the first error.</summary>
    public static string Check(string pathOrText)
    {
        try { Compile(ReadScript(pathOrText)); return "ok"; }
        catch (Exception e) { return e.Message; }
    }

    /// <summary>
    /// The fight as take targets: both rows, your hand with each card's legal targets, your altars' targets and
    /// each follower's attack targets. Call it after staging a fight to write the take's moves.
    /// </summary>
    public static string Describe()
    {
        GameState state = Controller.Instance.CanonGameState;
        if (state == null) return "no fight";
        Player human = Controller.Instance.Player1, ai = Controller.Instance.Player2;
        var sb = new System.Text.StringBuilder();
        string Names(IEnumerable<ITarget> targets) => string.Join(", ", targets.Select(Describe));
        sb.AppendLine($"turn: {(state.CurrentPlayer.IsHuman ? "yours" : "enemy")}; health you {human.Health} / enemy {ai.Health}; idle {Idle}");
        sb.AppendLine("enemy row: " + string.Join(", ", ai.BattleRow.Followers.Select((f, i) => $"#{i} {f.GetType().Name} {f.GetCurrentAttack()}/{f.CurrentHealth}")));
        sb.AppendLine("your row: " + string.Join(", ", human.BattleRow.Followers.Select((f, i) => $"#{i} {f.GetType().Name} {f.GetCurrentAttack()}/{f.CurrentHealth}")));
        foreach (Follower f in human.BattleRow.Followers)
            if (f.CanAttack()) sb.AppendLine($"  attack {f.GetType().Name} -> {Names(f.GetAttackTargets())}");
        sb.AppendLine("hand:");
        foreach (Card card in human.Hand)
        {
            string costs = string.Join(" ", card.Costs.Where(c => c.Value > 0).Select(c => c.Value + " " + c.Key));
            string targets = card is Spell spell ? (spell.CanPlay() ? " -> " + Names(spell.GetTargets()) : " (can't play now)")
                : (card.CanPlay() ? " (play onto your row)" : " (can't play now)");
            sb.AppendLine($"  {card.GetType().Name} [{costs}]{targets}");
        }
        foreach (var (slot, ritual) in new[] { ("minor", human.MinorRitual), ("major", human.MajorRitual) })
        {
            if (ritual == null) continue;
            sb.AppendLine($"altar {slot}: {ritual.GetType().Name}" + (ritual.CanPlay() ? " -> " + Names(ritual.GetTargets()) : " (can't use now)"));
        }
        return sb.ToString();
    }

    static string ReadScript(string pathOrText)
    {
        if (pathOrText.Contains("\n") || !pathOrText.EndsWith(".take")) return pathOrText;
        string path = Path.IsPathRooted(pathOrText) ? pathOrText : Path.Combine(ProjectRoot, pathOrText);
        return File.ReadAllText(path);
    }

    static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

    // ------------------------------------------------------------------------------------------------ compile

    public static ClipDirector.Take Compile(string text)
    {
        var take = new ClipDirector.Take(30);
        CueTestSetups.Setup stage = null;
        int lineNumber = 0;
        foreach (string raw in text.Split('\n'))
        {
            lineNumber++;
            string line = raw.Trim();
            int hash = line.IndexOf('#');
            if (hash >= 0) line = line.Substring(0, hash).Trim();
            if (line.Length == 0) continue;
            try { CompileLine(take, line, ref stage); }
            catch (Exception e) { throw new Exception($"line {lineNumber} '{line}': {e.Message}"); }
        }
        return take;
    }

    static void CompileLine(ClipDirector.Take take, string line, ref CueTestSetups.Setup stage)
    {
        string[] words = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        string verb = words[0].ToLowerInvariant();
        string rest = line.Substring(words[0].Length).Trim();
        // A trailing "away" on play / cast / attack / ritual eases the pointer off the target after the release,
        // so the target's hover popup doesn't cover the payoff.
        bool away = words.Length > 2 && words[words.Length - 1].ToLowerInvariant() == "away";
        if (away) words = words.Take(words.Length - 1).ToArray();
        // The camera holds on the release point meanwhile (the edit's frame would otherwise follow the pointer off),
        // and goes back to following the pointer once the action has settled.
        void Away()
        {
            if (!away) return;
            Vector2 held = default;
            take.Do(() => held = PointerInput.Position, "hold focus");
            take.Focus(() => held);
            take.MoveTo(Target("pt:0.8,0.6"), 0.45f);
        }
        void AwayDone() { if (away) take.Focus((Func<Vector2>)null); }
        string Arg(int i) => i < words.Length ? words[i] : throw new Exception("missing argument " + i);
        float Num(int i, float fallback) => i < words.Length ? float.Parse(words[i], CultureInfo.InvariantCulture) : fallback;

        switch (verb)
        {
            // ---------------------------------------------------------------- staging
            case "chamber":
                take.Do(() =>
                {
                    if (Controller.Instance.CanonGameState == null || !Controller.Instance.IsTestChamber)
                        Controller.Instance.StartTestChamber();
                }, "start test chamber");
                WaitForMyTurn(take, 40f);
                break;
            case "showcase":
            case "bench":
            {
                bool showcase = verb == "showcase";
                int index = (int)Num(1, 1);
                take.WaitUntil(CanRebuild, 40f, "turn to rebuild");
                take.Do(() =>
                {
                    CueTestSetups.ShowcaseMode = showcase;
                    CueTestSetups.Current = index - 2;
                    Controller.Instance.LoadCueTestSetup(1, showcase);
                }, $"load {verb} {index}");
                take.Wait(0.3f);
                WaitForMyTurn(take, 40f);
                break;
            }
            case "board": Stage(ref stage).Board = Arg(1); break;
            case "portrait": Stage(ref stage).AiPortrait = Arg(1); break;
            case "rituals": Stage(ref stage).MinorRitual = Arg(1); stage.MajorRitual = Arg(2); break;
            case "health": Stage(ref stage).HumanHealth = (int)Num(1, 20); stage.AiHealth = (int)Num(2, 20); break;
            case "offerings": Stage(ref stage).OfferingAmount = (int)Num(1, 4); break;
            case "chariot": Stage(ref stage).NoChariot = !IsOn(Arg(1)); break;
            case "row":
            case "hand":
            {
                var setup = Stage(ref stage);
                string side = Arg(1).ToLowerInvariant();
                Type[] types = Types(rest.Substring(words[1].Length));
                if (side != "human" && side != "ai") throw new Exception("side must be human or ai");
                if (verb == "row") { if (side == "human") setup.HumanRow = types; else setup.AiRow = types; }
                else { if (side == "human") setup.HumanHand = types; else setup.AiHand = types; }
                break;
            }
            case "trinkets": Stage(ref stage).HumanTrinkets = Types(rest); break;
            case "load":
            {
                CueTestSetups.Setup setup = Stage(ref stage);
                stage = null;
                take.WaitUntil(CanRebuild, 40f, "turn to rebuild");
                take.Do(() =>
                {
                    if (!Controller.Instance.LoadCustomSetup(setup)) throw new Exception("couldn't rebuild the fight now");
                }, "load staged fight");
                take.Wait(0.3f);
                WaitForMyTurn(take, 40f);
                break;
            }
            case "ui":
            {
                string level = Arg(1).ToLowerInvariant();
                CaptureMode.UiLevel ui = level == "all" ? CaptureMode.UiLevel.All
                    : level == "nobuttons" ? CaptureMode.UiLevel.NoButtons
                    : level == "none" ? CaptureMode.UiLevel.NoUi : throw new Exception("ui all|nobuttons|none");
                take.Do(() => CaptureMode.SetLevel(ui), "ui " + level);
                break;
            }
            case "cursor": take.Cursor(IsOn(Arg(1))); break;
            case "music":
            {
                // Record without the game's music, so the edit can lay its own track over clean board sound.
                bool on = IsOn(Arg(1));
                take.Do(() => { AudioSource music = View.Instance.AudioHandler.MusicSource; if (music != null) music.mute = !on; }, "music " + Arg(1));
                break;
            }
            case "timescale": { float scale = Num(1, 1f); take.Do(() => Time.timeScale = scale, "timescale"); break; }

            // ---------------------------------------------------------------- recording
            case "record": take.Record(Arg(1)); break;
            case "stop": take.StopRecording(); break;
            case "mark": take.Mark(rest); break;
            case "focus":
                if (rest == "pointer" || rest == "none") take.Focus((Func<Vector2>)null);
                else take.Focus(Target(rest));
                break;

            // ---------------------------------------------------------------- pointer
            case "teleport": take.Teleport(Target(rest)); break;
            case "move": take.MoveTo(Target(Arg(1)), Num(2, 0.6f)); break;
            case "hover": take.MoveTo(Target(Arg(1)), 0.6f).Wait(Num(2, 1f)); break;
            case "press": take.Press(); break;
            case "release": take.Release(); break;
            case "click": take.MoveTo(Target(Arg(1)), Num(2, 0.6f)).Wait(0.12f).Click().Wait(0.1f); break;
            case "drag": Drag(take, Target(Arg(1)), Target(Arg(2)), Num(3, 0.7f)); break;

            // ---------------------------------------------------------------- game verbs
            case "play":
            {
                // play Card [slot N]: a follower from your hand onto your row (at the end, or before follower N).
                string slot = words.Length > 3 && words[2].ToLowerInvariant() == "slot" ? "slot:human:" + words[3] : "slot:human:end";
                Drag(take, Target("hand:" + Arg(1)), Target(slot), 0.75f);
                take.Mark("played " + Arg(1));
                Away();
                take.Wait(0.2f);
                WaitIdle(take, 20f);
                AwayDone();
                break;
            }
            case "cast":
                CheckLegal(take, "cast " + Arg(1) + " on " + Arg(2), () => ((Spell)FindCard(View.Instance.Player1.HandHandler.ViewCards, Arg(1), "your hand").Card).GetTargets(), Arg(2));
                Drag(take, Target("hand:" + Arg(1)), Target(Arg(2)), 0.75f);
                take.Mark("cast " + Arg(1));
                Away();
                take.Wait(0.2f);
                WaitIdle(take, 25f);
                AwayDone();
                break;
            case "attack":
                CheckLegal(take, Arg(1) + " attacks " + Arg(2), () => FindCard(View.Instance.Player1.BattleRow.Followers, Arg(1), "your row").Follower.GetAttackTargets(), Arg(2));
                Drag(take, Target("human:" + Arg(1)), Target(Arg(2)), 0.65f);
                take.Mark("attack " + Arg(1));
                Away();
                take.Wait(0.2f);
                WaitIdle(take, 20f);
                AwayDone();
                break;
            case "ritual":
                CheckLegal(take, "ritual " + Arg(1) + " on " + Arg(2), () => (Arg(1) == "major" ? View.Instance.Player1.ViewMajorRitual : View.Instance.Player1.ViewMinorRitual).Ritual.GetTargets(), Arg(2));
                Drag(take, Target("altar:" + Arg(1)), Target(Arg(2)), 0.9f, hold: 0.5f);
                take.Mark("ritual " + Arg(1));
                Away();
                take.Wait(0.2f);
                WaitIdle(take, 30f);
                AwayDone();
                break;
            case "endturn":
                // Through the controller, so it works with the buttons hidden (ui nobuttons); "click ui:End Turn" shows the click.
                take.Do(() => Controller.Instance.TryEndTurn(), "end turn");
                take.Mark("end turn");
                take.WaitUntil(() => !Controller.Instance.CanonGameState.CurrentPlayer.IsHuman, 10f, "enemy turn");
                take.Mark("enemy turn");
                WaitForMyTurn(take, Num(1, 60f));
                take.Mark("my turn");
                break;

            case "now":
            {
                // now cast|attack|ritual X Y: the same move without the pointer or the wait after it, for shots where
                // the camera isn't at home (the pointer couldn't reach the altar or the hand).
                string what = Arg(1), who = Arg(2), on = Arg(3);
                take.Do(() => MoveNow(what, who, on), "now " + rest);
                take.Mark("now " + what + " " + who);
                break;
            }

            // ---------------------------------------------------------------- camera
            case "cam":
            {
                // cam cut X,Y,Z look X,Y,Z [fov F] [roll R] | cam move ... over SECONDS [linear] | cam home
                string how = Arg(1).ToLowerInvariant();
                if (how == "home") { take.Do(TakeCamera.Home, "cam home"); break; }
                Vector3 position = Point(Arg(2)), look = Point(Option(words, "look") ?? throw new Exception("cam needs look X,Y,Z"));
                float fov = Number(words, "fov", 45f), roll = Number(words, "roll", 0f), over = how == "cut" ? 0f : Number(words, "over", 2f);
                bool linear = words.Contains("linear");
                take.Do(() => TakeCamera.Move(position, look, fov, roll, over, linear), "cam " + rest);
                break;
            }

            // ---------------------------------------------------------------- timing and escape hatches
            case "wait": take.Wait(Num(1, 1f)); break;
            case "idle": WaitIdle(take, Num(1, 20f)); break;
            case "myturn": WaitForMyTurn(take, Num(1, 60f)); break;
            case "call": { string expression = rest; take.Do(() => Call(expression), "call " + rest); break; }
            case "log": take.Note(rest); break;
            default: throw new Exception("unknown command " + verb);
        }
    }

    static string Option(string[] words, string name)
    {
        int i = Array.IndexOf(words, name);
        return i >= 0 && i + 1 < words.Length ? words[i + 1] : null;
    }

    static float Number(string[] words, string name, float fallback)
    {
        string value = Option(words, name);
        return value == null ? fallback : float.Parse(value, CultureInfo.InvariantCulture);
    }

    static Vector3 Point(string text)
    {
        float[] v = text.Split(',').Select(p => float.Parse(p, CultureInfo.InvariantCulture)).ToArray();
        if (v.Length != 3) throw new Exception("a point is X,Y,Z: " + text);
        return new Vector3(v[0], v[1], v[2]);
    }

    /// <summary>Makes a move through the AI's own execution path (Player.DoDecision), so no pointer is needed.</summary>
    static void MoveNow(string what, string who, string on)
    {
        Player human = Controller.Instance.CanonGameState.Human;
        int target = GameTarget(on)?.GetID() ?? -1;
        PlayerDecision decision;
        switch (what)
        {
            case "cast": decision = new PlaySpellDecision(FindCard(View.Instance.Player1.HandHandler.ViewCards, who, "your hand").Card.ID, target); break;
            case "attack": decision = new AttackWithFollowerDecision(FindCard(View.Instance.Player1.BattleRow.Followers, who, "your row").Follower.ID, target); break;
            case "ritual": decision = new UseRitualDecision((who == "major" ? human.MajorRitual : human.MinorRitual).ID, target); break;
            default: throw new Exception("now cast, attack or ritual, not " + what);
        }
        if (!human.DoDecision(decision)) ClipDirector.LogLine($"warning: now {what} {who} {on} was refused");
    }

    /// <summary>Before a drag: logs a warning (in Status and the console) if the game won't accept that target, with the ones it would.</summary>
    static void CheckLegal(ClipDirector.Take take, string what, Func<List<ITarget>> legal, string target)
    {
        take.Do(() =>
        {
            List<ITarget> targets = legal() ?? new List<ITarget>();
            ITarget wanted = GameTarget(target);
            if (wanted != null && !targets.Contains(wanted))
                ClipDirector.LogLine($"warning: {what} isn't legal now; legal targets: {string.Join(", ", targets.Select(Describe))}");
        }, "check " + what);
    }

    static string Describe(ITarget target)
    {
        if (target is Player player) return player.IsHuman ? "player:human" : "player:ai";
        if (target is Follower follower) return (follower.Owner.IsHuman ? "human:" : "ai:") + follower.GetType().Name;
        return target?.GetType().Name ?? "none";
    }

    /// <summary>The game object behind a row or portrait target (null for screen points, slots, UI).</summary>
    static ITarget GameTarget(string spec)
    {
        int colon = spec.IndexOf(':');
        string kind = colon < 0 ? "" : spec.Substring(0, colon).ToLowerInvariant();
        string what = spec.Substring(colon + 1);
        if (kind == "human") return FindCard(View.Instance.Player1.BattleRow.Followers, what, "your row").Follower;
        if (kind == "ai") return FindCard(View.Instance.Player2.BattleRow.Followers, what, "the enemy row").Follower;
        if (kind == "player") return what == "ai" || what == "enemy" ? Controller.Instance.Player2 : (ITarget)Controller.Instance.Player1;
        return null;
    }

    static CueTestSetups.Setup Stage(ref CueTestSetups.Setup stage)
    {
        // Defaults read as a real fight mid-run: modest health, four of each offering, no bench Chariot.
        return stage ?? (stage = new CueTestSetups.Setup
        {
            Name = "Shorts stage", Hint = "staged by ShortsScript", NoChariot = true, OfferingAmount = 4,
            HumanHealth = 20, AiHealth = 24,
        });
    }

    static bool IsOn(string word) => word == "on" || word == "yes" || word == "true" || word == "1";

    static Type[] Types(string list)
    {
        var types = new List<Type>();
        foreach (string part in list.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            types.Add(FindType(part.Trim()));
        return types.ToArray();
    }

    static Type FindType(string name)
    {
        Type type = typeof(Card).Assembly.GetType(name);
        if (type != null) return type;
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            if ((type = assembly.GetType(name)) != null) return type;
        throw new Exception("no class " + name);
    }

    static void Drag(ClipDirector.Take take, Func<Vector2> from, Func<Vector2> to, float seconds, float hold = 0.2f)
    {
        take.MoveTo(Once(from), 0.6f).Wait(0.15f).Press().Wait(hold).MoveTo(to, seconds).Wait(0.25f).Release().Wait(0.1f);
    }

    /// <summary>Reads the target once, when the step starts: a hand card rises under the pointer, and chasing it would jitter.</summary>
    static Func<Vector2> Once(Func<Vector2> target)
    {
        bool read = false;
        Vector2 point = default;
        return () =>
        {
            if (!read) { point = target(); read = true; }
            return point;
        };
    }

    // ------------------------------------------------------------------------------------------------ waits

    static bool Idle => !AnimationHandler.IsAnimating && View.Instance.AnimationHandler.AnimationActionQueue.Count == 0;

    static bool MyTurn
    {
        get
        {
            GameState state = Controller.Instance.CanonGameState;
            return state != null && state.CurrentPlayer.IsHuman && View.Instance.IsInteractible && Idle;
        }
    }

    static bool CanRebuild()
    {
        GameState state = Controller.Instance.CanonGameState;
        return state != null && state.CurrentPlayer.IsHuman && Idle;
    }

    static void WaitIdle(ClipDirector.Take take, float timeout)
    {
        // Animations chain with small gaps; idle must hold for a moment to count.
        take.WaitUntil(Settled(() => Idle, 0.35f), timeout, "animations to finish");
    }

    static void WaitForMyTurn(ClipDirector.Take take, float timeout)
    {
        take.WaitUntil(Settled(() => MyTurn, 0.35f), timeout, "your turn");
    }

    static Func<bool> Settled(Func<bool> condition, float seconds)
    {
        float since = -1f;
        return () =>
        {
            if (!condition()) { since = -1f; return false; }
            if (since < 0f) since = Time.unscaledTime;
            if (Time.unscaledTime - since >= seconds) { since = -1f; return true; }
            return false;
        };
    }

    // ------------------------------------------------------------------------------------------------ targets

    /// <summary>
    /// A screen point for a target name, read when the step runs:
    /// hand:Card (your hand; Card.2 for the second), human:Follower / ai:Follower (rows; or #N for the Nth, from 0),
    /// slot:human:N (where a follower dropped there lands; N = end for the end), player:human / player:ai (portraits),
    /// altar:minor / altar:major, discard, deck, ui:Label (a button or text with that label), go:Name (a GameObject),
    /// pt:X,Y (screen fractions from the top-left).
    /// </summary>
    public static Func<Vector2> Target(string spec)
    {
        int colon = spec.IndexOf(':');
        if (colon < 0) throw new Exception("target needs a kind: " + spec);
        string kind = spec.Substring(0, colon).ToLowerInvariant();
        string what = spec.Substring(colon + 1);
        switch (kind)
        {
            case "hand": return () => ScreenOfObject(FindCard(View.Instance.Player1.HandHandler.ViewCards, what, "your hand").gameObject);
            case "human": return () => ScreenOfObject(FindCard(View.Instance.Player1.BattleRow.Followers, what, "your row").gameObject);
            case "ai": return () => ScreenOfObject(FindCard(View.Instance.Player2.BattleRow.Followers, what, "the enemy row").gameObject);
            case "slot":
                return () =>
                {
                    string[] parts = what.Split(':');
                    ViewBattleRow row = parts[0] == "ai" ? View.Instance.Player2.BattleRow : View.Instance.Player1.BattleRow;
                    int index = parts.Length < 2 || parts[1] == "end" ? row.Followers.Count : int.Parse(parts[1]);
                    // Followers sit between slots: aim at the new follower's place in a row one longer.
                    Vector3 world = row.GetPotentialFollowerPosition(Mathf.Clamp(index, 0, row.Followers.Count));
                    return ClipDirector.ScreenOf(world, CameraFor(row.gameObject));
                };
            case "player":
                return () =>
                {
                    ViewPlayer player = what == "ai" || what == "enemy" ? View.Instance.Player2 : View.Instance.Player1;
                    return ScreenOfObject(player.ViewPlayerPortrait != null ? player.ViewPlayerPortrait.gameObject : player.gameObject);
                };
            case "altar":
                return () =>
                {
                    ViewRitual altar = what == "major" ? View.Instance.Player1.ViewMajorRitual : View.Instance.Player1.ViewMinorRitual;
                    return ScreenOfObject(altar.gameObject);
                };
            case "discard": return () => ScreenOfObject(View.Instance.ViewDiscard.gameObject);
            case "ui": return () => ClipDirector.ScreenOf(FindLabel(what));
            case "go":
                return () =>
                {
                    GameObject go = GameObject.Find(what);
                    if (go == null) throw new Exception("no active GameObject " + what);
                    return ScreenOfObject(go);
                };
            case "pt":
            {
                string[] xy = what.Split(',');
                float x = float.Parse(xy[0], CultureInfo.InvariantCulture), y = float.Parse(xy[1], CultureInfo.InvariantCulture);
                return () => new Vector2(x * UnityEngine.Screen.width, (1f - y) * UnityEngine.Screen.height);
            }
            default: throw new Exception("unknown target kind " + kind);
        }
    }

    static T FindCard<T>(List<T> cards, string what, string where) where T : ViewCard
    {
        if (what.StartsWith("#"))
        {
            int index = int.Parse(what.Substring(1));
            if (index < cards.Count) return cards[index];
            throw new Exception($"no card #{index} in {where} ({cards.Count} there)");
        }
        int nth = 1;
        int dot = what.LastIndexOf('.');
        if (dot > 0 && int.TryParse(what.Substring(dot + 1), out int n)) { nth = n; what = what.Substring(0, dot); }
        string wanted = Simplify(what);
        foreach (T card in cards)
        {
            if (card == null || card.Card == null) continue;
            if (Simplify(card.Card.GetType().Name) == wanted || Simplify(card.Card.GetName()) == wanted)
                if (--nth == 0) return card;
        }
        throw new Exception($"no {what} in {where} (there: {string.Join(", ", cards.Where(c => c != null && c.Card != null).Select(c => c.Card.GetType().Name))})");
    }

    static string Simplify(string name) => new string(name.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

    static Transform FindLabel(string label)
    {
        string wanted = Simplify(label);
        Transform best = null;
        foreach (TMP_Text text in UnityEngine.Object.FindObjectsOfType<TMP_Text>())
        {
            if (!text.isActiveAndEnabled || Simplify(text.text) != wanted) continue;
            var button = text.GetComponentInParent<UnityEngine.UI.Button>();
            Transform found = button != null ? button.transform : text.transform;
            if (best == null || button != null) best = found;
        }
        if (best == null) throw new Exception("no visible label " + label);
        return best;
    }

    /// <summary>The middle of an object's collider (what the game raycasts against), else its position.</summary>
    static Vector2 ScreenOfObject(GameObject go)
    {
        Collider collider = go.GetComponent<Collider>();
        if (collider == null || !collider.enabled) collider = go.GetComponentsInChildren<Collider>().FirstOrDefault(c => c.enabled);
        if (collider != null) return ClipDirector.ScreenOf(collider.bounds.center, CameraFor(collider.gameObject));
        return ClipDirector.ScreenOf(go.transform);
    }

    /// <summary>The highest-depth enabled camera that renders an object's layer.</summary>
    static Camera CameraFor(GameObject go)
    {
        int bit = 1 << go.layer;
        Camera best = null;
        foreach (Camera camera in Camera.allCameras)
            if ((camera.cullingMask & bit) != 0 && camera.targetTexture == null && (best == null || camera.depth > best.depth)) best = camera;
        return best != null ? best : Camera.main;
    }

    // ------------------------------------------------------------------------------------------------ call

    /// <summary>Runs "Type.Member.Member.Method(arg, arg)" by reflection (static start, then fields/properties).</summary>
    static void Call(string expression)
    {
        string args = "";
        int paren = expression.IndexOf('(');
        if (paren >= 0)
        {
            args = expression.Substring(paren + 1, expression.LastIndexOf(')') - paren - 1);
            expression = expression.Substring(0, paren);
        }
        string[] parts = expression.Split('.');
        Type type = null;
        int used = 0;
        for (int i = parts.Length; i > 0 && type == null; i--)
        {
            try { type = FindType(string.Join(".", parts, 0, i)); used = i; } catch (Exception) { }
        }
        if (type == null) throw new Exception("no type in " + expression);
        object target = null;
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        for (int i = used; i < parts.Length; i++)
        {
            Type on = target != null ? target.GetType() : type;
            bool last = i == parts.Length - 1;
            if (last && paren >= 0)
            {
                string[] values = args.Length == 0 ? new string[0] : args.Split(',').Select(a => a.Trim().Trim('"')).ToArray();
                MethodInfo method = on.GetMethods(flags).FirstOrDefault(m => m.Name == parts[i] && m.GetParameters().Length >= values.Length
                    && m.GetParameters().Skip(values.Length).All(p => p.IsOptional));
                if (method == null) throw new Exception("no method " + parts[i] + " on " + on.Name);
                ParameterInfo[] parameters = method.GetParameters();
                object[] converted = new object[parameters.Length];
                for (int p = 0; p < parameters.Length; p++)
                    converted[p] = p < values.Length ? Convert.ChangeType(values[p], parameters[p].ParameterType, CultureInfo.InvariantCulture) : parameters[p].DefaultValue;
                method.Invoke(target, converted);
                return;
            }
            FieldInfo field = on.GetField(parts[i], flags);
            PropertyInfo property = field == null ? on.GetProperty(parts[i], flags) : null;
            if (field == null && property == null) throw new Exception("no member " + parts[i] + " on " + on.Name);
            target = field != null ? field.GetValue(target) : property.GetValue(target);
        }
    }
}
#endif
