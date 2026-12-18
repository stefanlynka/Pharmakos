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

    /// <summary>The god comes down: thunder, a low gong and a drum.</summary>
    public static void Strike()
    {
        Play(Thunder, 0.9f, 0.8f);
        Play(Gong, 0.6f, 0.5f);
        Play(Drum, 1f, 0.85f);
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
/// Moves the fight banner in, holds it with the board darkened, and moves it out (StartFightAnimation's motion). The
/// darkness eases from wherever it is; onShown runs once the banner is in (the moment to change what's under it).
/// </summary>
static class HubrisBanner
{
    static readonly Vector3 hidden = new Vector3(0, 205, 0);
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
        RectTransform rect = banner.RectTransform;
        Vector3 shown = new Vector3(0, y, 0);
        banner.SetText(text);
        const float move = 0.35f;
        float from = Darkness;

        Sequence moveSequence = new Sequence();
        moveSequence.Add(new Tween(p => SetDarkness(Mathf.Lerp(from, darkness, p)), 0, 1, 0.2f));
        moveSequence.Add(new Tween(p => rect.anchoredPosition = Vector2.Lerp(hidden, shown, p), 0, 1, move));
        moveSequence.Add(new SequenceAction(() => onShown?.Invoke()));
        moveSequence.Add(new Tween(_ => { }, 0, 1, hold));
        moveSequence.Add(new Tween(p => rect.anchoredPosition = Vector2.Lerp(hidden, shown, p), 1, 0, move));
        moveSequence.Add(new Tween(p => SetDarkness(darkness * p), 1, 0, 0.3f));
        moveSequence.Add(new SequenceAction(() => onDone?.Invoke()));
        moveSequence.Start();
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

        HubrisHud.OnHecatomb(fedGod, rival);
        HubrisSounds.Hecatomb();
        ScreenShakeHandler.Shake(1.2f, 0.6f);
        PostFXPulse.Ritual(HubrisRules.ColourOf(rival), 1f, 1.6f);

        HubrisBanner.Show("Hecatomb", 0.6f, 1.1f, null, CallCallback);
    }

    protected override void Log() => Debug.LogWarning("HecatombMomentAnimation: " + fedGod + " fed, " + rival + " comes");
}

/// <summary>
/// The god strikes the enemy's side: thunder, the board darkens, the enemy's portrait washes in the god's colour and
/// burns (if it still stands). The darkness stays for the sweep that follows; GodArrivalAnimation lifts it.
/// </summary>
public class GodStrikeAnimation : AnimationAction
{
    readonly Player enemy;
    readonly string god;
    int pending;

    public GodStrikeAnimation(GameAction gameAction, Player enemy, string god) : base(gameAction)
    {
        this.enemy = enemy;
        this.god = god;
    }

    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);

        HubrisHud.OnGodDescends(god);
        HubrisSounds.Strike();
        ScreenShakeHandler.Shake(1.6f, 0.8f);
        Color colour = HubrisRules.ColourOf(god);
        PostFXPulse.Ritual(colour, 1f, 2f);

        pending = 1;
        ViewPlayer viewPlayer = View.Instance.GetViewPlayer(enemy);
        if (viewPlayer != null)
        {
            VfxLibrary.PortraitColorFlash(colour, 1.2f).Play(new VfxContext(null, viewPlayer), null);
            // An enemy killed during the Ire has burned already; one still standing burns now.
            if (viewPlayer.GetHealth() > 0)
            {
                pending++;
                viewPlayer.SetHealth(0);
                viewPlayer.PlayDeathFlames(FinishOne);
            }
        }

        float from = HubrisBanner.Darkness;
        Sequence darken = new Sequence();
        darken.Add(new Tween(p => HubrisBanner.SetDarkness(Mathf.Lerp(from, 0.55f, p)), 0, 1, 0.25f));
        darken.Add(new Tween(_ => { }, 0, 1, 0.45f));
        darken.Add(new SequenceAction(FinishOne));
        darken.Start();
    }

    void FinishOne()
    {
        pending--;
        if (pending == 0)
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
/// The god takes the enemy's place: the banner names it over a dark board, and under it the portrait becomes the god
/// (its painting, a placeholder), its altars, health and music come in; then the board lights again.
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
        HubrisBanner.Show(HubrisRules.DisplayName(god) + " descends", 0.6f, 1f, Reveal, CallCallback, HubrisBanner.Middle);
    }

    void Reveal()
    {
        ViewPlayer viewPlayer = View.Instance.GetViewPlayer(enemy);
        Color colour = HubrisRules.ColourOf(god);
        if (viewPlayer != null)
        {
            viewPlayer.ViewMinorRitual.Init(enemy.MinorRitual);
            viewPlayer.ViewMajorRitual.Init(enemy.MajorRitual);
            viewPlayer.SetHealth(health);
            viewPlayer.SetHeartStrings(0, Player.MaxHeartStrings);
            HubrisHud.DressPortrait(viewPlayer.ViewPlayerPortrait, god);
            // A brief hit of the god's light, not a wash: the painting must read at once.
            Color hit = colour;
            hit.a *= 0.5f;
            VfxLibrary.PortraitColorFlash(hit, 0.35f).Play(new VfxContext(null, viewPlayer), null);
            View.Instance.UpdateResources(enemy);
        }
        View.Instance.UpdatePlayerBuffs();

        HubrisSounds.Arrived();
        ScreenShakeHandler.Shake(0.8f, 0.5f);
        PostFXPulse.Ritual(colour, 1f, 1.5f);
        AudioHandler audio = View.Instance.AudioHandler;
        if (audio != null)
            audio.PlayMusic(ProgressionHandler.DeckName.Trials);
        HubrisHud.OnGodArrived(god);
    }

    protected override void Log() => Debug.LogWarning("GodArrivalAnimation: " + god);
}
