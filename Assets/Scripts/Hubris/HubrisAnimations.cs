using System;
using System.Collections.Generic;
using UnityEngine;

// The Hubris system's view side (see HubrisRules). Presentation built mostly from what the game already has: the fight
// banner, darkness, post-FX pulse, portrait wash and death flames, plus two stings of its own
// (Tools/Audio/build_hubris_sounds.py). The counter and the Ire's tint live in HubrisHud, which these animations drive.

static class HubrisSounds
{
    const string HecatombSting = "Audio/SFX/Hubris/Hecatomb";
    const string ArrivalSting = "Audio/SFX/Hubris/GodArrives";
    const string Drum = "Audio/Instruments/Percussion/BDrumNewhit_v7_rr1_Sum";
    const string Gong = "Audio/Instruments/Percussion/gongHit_fff";
    const string Thunder = "Audio/SFX/Thunder";
    const string Pluck = "Audio/SFX/Shop/ThreadPluck_0";
    const string Arrow = "Audio/SFX/Arrow";

    static AudioHandler Audio => View.Instance != null ? View.Instance.AudioHandler : null;

    static void Play(string path, float volume, float pitch = 1f)
    {
        AudioHandler audio = Audio;
        AudioClip clip = Resources.Load<AudioClip>(path);
        if (audio == null || clip == null)
            return;
        if (Mathf.Approximately(pitch, 1f))
            audio.PlayOneShot(clip, volume);
        else
            audio.PlayPitched(clip, volume, pitch);
    }

    /// <summary>HECATOMB: the brass call (D, D, a long Eb) with a brief low choir, and the Ire's drone (the temple refusal rumble) begins.</summary>
    public static void Hecatomb()
    {
        Play(HecatombSting, HubrisSettings.Get().HecatombVolume);
        Audio?.PlayRefusalRumble();
    }

    /// <summary>The god comes down: a low gong and a drum, under thunder when it's Zeus.</summary>
    public static void Strike(string god)
    {
        if (god == "Zeus")
            Play(Thunder, 0.9f, 0.8f);
        Play(Gong, 0.6f, 0.5f);
        Play(Drum, 1f, 0.85f);
    }

    /// <summary>One of the bolts before the blow: a short, close crack.</summary>
    public static void Bolt() => Play(Thunder, 0.45f, 1.15f);

    /// <summary>One letter of HECATOMB lands: a low drum, deeper and louder toward the last (progress 0 to 1).</summary>
    public static void Letter(float progress) => Play(Drum, Mathf.Lerp(0.5f, 0.95f, progress), Mathf.Lerp(0.85f, 0.6f, progress));

    /// <summary>Apollo's bow, heard but not seen: a low plucked string.</summary>
    public static void Loose() => Play(Pluck, 0.8f, 0.75f);
    public static void ArrowHit() => Play(Arrow, 0.6f, 0.9f);

    /// <summary>A follower falls Sick: one soft low drum.</summary>
    public static void FallSick() => Play(Drum, 0.35f, 0.5f);

    /// <summary>The god's holder lands: a drum (and Zeus's thunder) under the arrival's brass.</summary>
    public static void Land(string god)
    {
        Play(Drum, 1f, 0.6f);
        if (god == "Zeus")
            Play(Thunder, 0.8f, 0.7f);
    }

    /// <summary>The god relents: a low gong as its portrait burns (any drone still running stops).</summary>
    public static void Relents()
    {
        Audio?.FadeOutRumble();
        Play(Gong, 0.55f, 0.45f);
        Play(Drum, 0.7f, 0.7f);
    }

    /// <summary>The god's face is revealed: the drone stops and the Eb falls to D minor in brass and choir.</summary>
    public static void Arrived()
    {
        Audio?.FadeOutRumble();
        Play(ArrivalSting, HubrisSettings.Get().ArrivalVolume);
    }
}

/// <summary>
/// Paints the fight banner in, holds it with the board darkened, and chars it away (FightBanner.Show). The
/// darkness eases from wherever it is; onShown runs once the banner is in (the moment to change what's under it).
/// </summary>
static class HubrisBanner
{
    /// <summary>The fight banner's place, over the enemy's portrait.</summary>
    public const float Top = -100f;
    /// <summary>Between the two rows, clear of both portraits.</summary>
    public const float Middle = -430f;

    public static void Show(string text, float darkness, float hold, Action onShown, Action onDone, float y = Top)
    {
        FightBanner banner = View.Instance != null ? View.Instance.FightNumberBanner : null;
        if (banner == null)
        {
            onShown?.Invoke();
            onDone?.Invoke();
            return;
        }
        banner.SetText(text);
        float from = Darkness;

        Sequence sequence = new Sequence();
        sequence.Add(new Tween(p => SetDarkness(Mathf.Lerp(from, darkness, p)), 0, 1, 0.2f));
        sequence.Add(new SequenceAction(() => banner.Show(() =>
        {
            Sequence lift = new Sequence();
            lift.Add(new Tween(p => SetDarkness(darkness * p), 1, 0, 0.3f));
            lift.Add(new SequenceAction(() => onDone?.Invoke()));
            lift.Start();
        }, onShown, hold, y)));
        sequence.Start();
    }

    public static float Darkness =>
        View.Instance != null && View.Instance.DarknessHandler != null && View.Instance.DarknessHandler.Image != null
            ? View.Instance.DarknessHandler.Image.color.a : 0f;

    public static void SetDarkness(float value)
    {
        if (View.Instance != null && View.Instance.DarknessHandler != null)
            View.Instance.DarknessHandler.SetDarkness(value);
    }
}

/// <summary>HECATOMB: the counter blazes, the banner names the moment, and the rival's Ire begins (the HUD's tint and the drone).</summary>
public class HecatombMomentAnimation : AnimationAction
{
    readonly string fedGod;
    readonly string rival;

    public HecatombMomentAnimation(GameAction gameAction, string fedGod, string rival) : base(gameAction)
    {
        this.fedGod = fedGod;
        this.rival = rival;
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);

        // The dark, the word, the eyes and the sting (HubrisMoment); the banner stands in without its prefab.
        if (HubrisMoment.Instance != null)
        {
            HubrisMoment.Instance.PlayHecatomb(rival, ShowIre, CallCallback);
            return;
        }
        ShowIre();
        HubrisSounds.Hecatomb();
        ScreenShakeHandler.Shake(1.2f, 0.6f);
        HubrisBanner.Show("Hecatomb", 0.6f, 1.1f, null, CallCallback);
    }

    void ShowIre()
    {
        HubrisHud.OnHecatomb(fedGod, rival);
        GodStage.OnHecatomb(rival);
    }

    protected override void Log() => Debug.LogWarning("HecatombMomentAnimation: " + fedGod + " fed, " + rival + " comes");
}

/// <summary>
/// The god strikes the enemy: the fires sink, bolts fall, and the last burns the portrait and shatters its holder
/// (GodStage.Strike). The dark stays for the sweep that follows; the god's landing (GodArrivalAnimation) lifts it.
/// </summary>
public class GodStrikeAnimation : AnimationAction
{
    readonly Player enemy;
    readonly string god;

    public GodStrikeAnimation(GameAction gameAction, Player enemy, string god) : base(gameAction)
    {
        this.enemy = enemy;
        this.god = god;
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);

        HubrisHud.OnGodDescends(god);
        // An enemy killed just before the line was crossed left its cards held for a defeat that isn't coming.
        Controller.Instance.ReleaseCombatCardHoldIfDefeatNotStarted();
        ViewPlayer viewPlayer = View.Instance.GetViewPlayer(enemy);
        GodStage.Ensure();
        if (GodStage.Instance != null && viewPlayer != null)
        {
            GodStage.Instance.Strike(viewPlayer, god, CallCallback);
            return;
        }
        HubrisSounds.Strike(god);
        CallCallback();
    }

    protected override void Log() => Debug.LogWarning("GodStrikeAnimation: " + god);
}

/// <summary>
/// Plays several animations at the same moment rather than one after another (the god sweeps the whole row at once,
/// the old enemy's hand goes all together). The queue moves on when they've all finished or after
/// <c>handOver</c> seconds, whichever is sooner; the rest keep playing underneath what comes next.
/// </summary>
public class TogetherAnimation : AnimationAction
{
    readonly List<AnimationAction> animations;
    readonly float handOver;
    int pending;

    public TogetherAnimation(GameAction gameAction, List<AnimationAction> animations, float handOver) : base(gameAction)
    {
        this.animations = animations;
        this.handOver = handOver;
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);
        pending = animations.Count + 1;
        foreach (AnimationAction animation in animations)
            animation.Play(FinishOne);
        FinishOne();

        if (handOver > 0f && pending > 0)
        {
            Sequence handOverSequence = new Sequence();
            handOverSequence.Add(new Tween(_ => { }, 0, 1, handOver));
            handOverSequence.Add(new SequenceAction(CallCallback));
            handOverSequence.Start();
        }
    }

    void FinishOne()
    {
        pending--;
        if (pending == 0)
            CallCallback();
    }

    protected override void Log() => Debug.LogWarning("TogetherAnimation: " + animations.Count + " at once");
}

/// <summary>
/// The god takes the enemy's place: its holder falls from above with its portrait inside (GodStage.Descend); as it lands
/// the god's altars, light and music come in and its name crosses the board.
/// </summary>
public class GodArrivalAnimation : AnimationAction
{
    readonly Player enemy;
    readonly string god;
    readonly int health;

    public GodArrivalAnimation(GameAction gameAction, Player enemy, string god) : base(gameAction)
    {
        this.enemy = enemy;
        this.god = god;
        health = enemy.Health;
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);
        ViewPlayer viewPlayer = View.Instance.GetViewPlayer(enemy);
        if (GodStage.Instance != null && viewPlayer != null)
            GodStage.Instance.Descend(viewPlayer, god, Dress, Reveal, CallCallback);
        else
            HubrisBanner.Show(HubrisRules.DisplayName(god) + " descends", 0.6f, 1f, () => { Dress(); Reveal(); }, CallCallback, HubrisBanner.Middle);
    }

    /// <summary>The portrait becomes the god's while no one can see it: before the holder falls.</summary>
    void Dress()
    {
        ViewPlayer viewPlayer = View.Instance.GetViewPlayer(enemy);
        if (viewPlayer == null)
            return;
        viewPlayer.SetHealth(health);
        viewPlayer.SetHeartStrings(0, Player.MaxHeartStrings);
        HubrisHud.DressPortrait(viewPlayer.ViewPlayerPortrait, god, GodStage.PictureSize);
    }

    void Reveal()
    {
        ViewPlayer viewPlayer = View.Instance.GetViewPlayer(enemy);
        Color colour = HubrisRules.ColourOf(god);
        if (viewPlayer != null)
        {
            viewPlayer.ViewMinorRitual.Init(enemy.MinorRitual);
            viewPlayer.ViewMajorRitual.Init(enemy.MajorRitual);
            View.Instance.UpdateResources(enemy);
        }
        View.Instance.UpdatePlayerBuffs();

        HubrisSounds.Land(god);
        HubrisSounds.Arrived();
        PostFXPulse.Ritual(colour, 1f, 1.5f);
        AudioHandler audio = View.Instance.AudioHandler;
        if (audio != null)
            audio.PlayMusic(ProgressionHandler.DeckName.Trials);
        HubrisHud.OnGodArrived(god);
    }

    protected override void Log() => Debug.LogWarning("GodArrivalAnimation: " + god);
}
