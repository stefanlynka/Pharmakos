using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using static ProgressionHandler;


/// <summary>
/// Every source plays through GameMixer (Resources/Content/Audio): Master > Music > Tracks, and Master > SFX > Board /
/// Cues / Rituals / Offerings / Ambience. The settings sliders drive the exposed MusicVolume / SFXVolume faders; each group's own
/// fader is the bus level, and the per-sound fields below are trims within a bus. The Master slider scales the
/// final output (AudioListener.volume) and drops to silence while the window is unfocused if the player asked for it.
/// </summary>
public class AudioHandler : MonoBehaviour
{
    public Slider MasterSlider;
    public Slider MusicSlider;
    public Slider SoundEffectSlider;

    [Header("Mixer")]
    public AudioMixer Mixer;
    [Tooltip("Combat and menu music.")]
    public AudioMixerGroup MusicGroup;
    [Tooltip("SoundEffectSource: card draws, deaths, projectiles, stat changes, flame start, UI one-shots.")]
    public AudioMixerGroup BoardGroup;
    [Tooltip("Trigger cues and spell cast sounds (CuePlayer).")]
    public AudioMixerGroup CuesGroup;
    [Tooltip("Ritual invocations.")]
    public AudioMixerGroup RitualsGroup;
    [Tooltip("Offering collect notes.")]
    public AudioMixerGroup OfferingsGroup;
    [Tooltip("Looping beds: the ritual flame bed and the rumble.")]
    public AudioMixerGroup AmbienceGroup;

    const string MusicVolumeParam = "MusicVolume";
    const string SfxVolumeParam = "SFXVolume";

    public AudioSource MusicSource;
    public AudioSource SoundEffectSource;
    public AudioSource OtherSource;
    
    private Dictionary<OfferingType, AudioClip> offeringCollectClips = new Dictionary<OfferingType, AudioClip>();
    public AudioSource offeringCollectSource;

    [Header("Offering Collect")]
    [Tooltip("Semitone offset of the 0→1 collect for this offering, relative to the recorded clip. Tweak in Play Mode.")]
    public float GoldBaseSemitones = 0f;
    public float BloodBaseSemitones = 0f;
    public float BoneBaseSemitones = 0f;
    public float CropBaseSemitones = 0f;
    public float ScrollBaseSemitones = 0f;
    [Tooltip("Rise in pitch for each additional offering of that type you hold.")]
    public float SemitonesPerOffering = 1f;
    [Tooltip("Base volume for this offering's collect note. Still scaled by the SFX slider.")]
    [Range(0f, 2f)] public float GoldBaseVolume = 1f;
    [Range(0f, 2f)] public float BloodBaseVolume = 1f;
    [Range(0f, 2f)] public float BoneBaseVolume = 1f;
    [Range(0f, 2f)] public float CropBaseVolume = 1f;
    [Range(0f, 2f)] public float ScrollBaseVolume = 1f;
    [Tooltip("Minimum time between queued collect notes, so stacked landings still punch one at a time.")]
    public float MinOfferingCollectInterval = 0.12f;

    public Dictionary<DeckName, AudioClip> MusicByName = new Dictionary<DeckName, AudioClip>();
    public Dictionary<SoundEffectType, AudioClip> SoundEffectsByName = new Dictionary<SoundEffectType, AudioClip>();
    public Dictionary<OtherSoundType, AudioClip> OtherAudioByName = new Dictionary<OtherSoundType, AudioClip>();

    [Header("Music Levels")]
    [Tooltip("Per-track trims (Resources/Content/Audio/MusicLevels). Read every frame, so edits are heard at once, and "
        + "as an asset they survive leaving play mode.")]
    public MusicLevels MusicLevels;

    [Header("Ritual Flames")]
    [Tooltip("Seconds after a ritual flare begins before the looping flame bed starts.")]
    public float FlameOngoingDelay = 2f;
    [Tooltip("Volume of the flare when a ritual becomes ready (Board group). Clip: Audio/SFX/Rituals/FlameStart.")]
    [Range(0f, 2f)] public float FlameStartVolume = 1f;
    [Tooltip("Volume of the flame bed loop while a ritual is ready (Ambience group). At most 1: it's a looping source. Clip: Audio/SFX/Rituals/FlameOngoing.")]
    [Range(0f, 1f)] public float FlameOngoingVolume = 1f;
    [Tooltip("Seconds to fade the flame bed out once no ritual is ready (a dead stop pops).")]
    public float FlameFadeOutDuration = 0.25f;
    [Tooltip("Volume of the rumble that plays while a ritual is selected (Ambience group). At most 1: it's a looping source.")]
    [Range(0f, 1f)] public float RumbleVolume = 0.8f;
    [Tooltip("Volume of the refusal rumble (e.g. Archiereus refusing). At most 1: it's a looping source.")]
    [Range(0f, 1f)] public float RefusalRumbleVolume = 1f;
    [Tooltip("Seconds to fade the rumble out once the screen has fully faded to black.")]
    public float RumbleFadeOutDuration = 0.15f;
    [Tooltip("Seconds to bring a refusal rumble up to full volume.")]
    public float RumbleFadeInDuration = 0.08f;
    [Tooltip("Seconds into the rumble clip to start a refusal. The file's own attack stays quiet for several seconds.")]
    public float RumbleStartTime = 5f;

    [Header("Ritual Invocations")]
    [Tooltip("Volume of a ritual's invocation (its 2-3 notes). Still scaled by the SFX slider. Clips: Audio/SFX/Rituals/Invocations.")]
    [Range(0f, 2f)] public float RitualInvocationVolume = 0.45f;
    [Tooltip("The shop's thread pluck when an item is hovered (ShopHandler).")]
    [Range(0f, 2f)] public float ThreadPluckVolume = 0.5f;
    [Tooltip("Volume of the low string heard when you can't afford something: a market item, a card or a ritual.")]
    [Range(0f, 1f)] public float CannotAffordVolume = 0.8f;
    [Tooltip("Minor rituals play at this fraction of RitualInvocationVolume, so Majors land harder.")]
    [Range(0f, 1f)] public float MinorRitualVolumeScale = 0.8f;

    [Header("Follower Death")]
    [Tooltip("A follower dying: the skull landing as the card is crushed into ash. Clip: Audio/SFX/Death/DeathStrike (Tools/Audio/build_death_sounds.py).")]
    [Range(0f, 2f)] public float DeathStrikeVolume = 0.7f;
    [Tooltip("A ritual dropped into a new place on the ritual select screen: a stone tablet dragged a short way. Clip: Audio/SFX/Rituals/StoneDrag (Tools/Audio/build_stone_drag.py).")]
    [Range(0f, 2f)] public float StoneDragVolume = 0.5f;
    [Tooltip("A god's fire catching on the starting devotion screen. Clip: Audio/SFX/Rituals/FlameStart.")]
    [Range(0f, 2f)] public float DevotionFireVolume = 0.55f;

    [Header("Lightning")]
    [Tooltip("Thunder on every lightning strike (Lightning spell, Zeus's invocation; LightningStrikes). Board group. Clip: Audio/SFX/Thunder.")]
    [Range(0f, 2f)] public float ThunderVolume = 0.3f;

    [Header("Hover Tick")]
    [Tooltip("The Bump on hovering a legal target or a main-menu card (PlayHover). Seconds a new tick must wait after the last; "
        + "quicker ones are skipped, so sweeping across cards can't machine-gun it.")]
    public float HoverMinInterval = 0.07f;
    [Tooltip("A tick within this many seconds of the last one plays at HoverRepeatVolume.")]
    public float HoverRepeatWindow = 0.25f;
    [Range(0f, 1f)] public float HoverRepeatVolume = 0.55f;
    [Tooltip("Seconds an older tick fades out over when its voice is reused (a hard stop mid-waveform pops).")]
    public float HoverFadeOut = 0.03f;

    [Header("Cues")]
    [Tooltip("Triggered abilities, trinkets and ritual buffs (CuePlayer). Still scaled by the SFX slider. Clips: Audio/SFX/Cues, rendered by Tools/Audio/build_cue_sounds.py.")]
    [Range(0f, 2f)] public float CueVolume = 0.4f;
    [Tooltip("Spell cast sounds (CuePlayer.PlayCast). Still scaled by the SFX slider. In the test chamber, [ and ] step both cue volumes.")]
    [Range(0f, 2f)] public float SpellCastVolume = 0.45f;

    // New players start at 0.8 (-3.9 dB). Full slider (0 dB) is where the mix peaks just under -3 dBFS.
    public const float DefaultUserVolume = 0.8f;
    private float userMusicVolume = DefaultUserVolume;
    private float userSoundEffectVolume = DefaultUserVolume;
    // Master starts at full: the 0.8 bus defaults above are what the mix was levelled at.
    public const float DefaultMasterVolume = 1f;
    private float userMasterVolume = DefaultMasterVolume;
    private bool appFocused = true;

    // What the music source is playing, for its trim: the menu track, or a combat track by deck name.
    private bool playingMenuTrack = true;
    private DeckName currentTrack = DeckName.None;

    [Header("Music Fade")]
    [Tooltip("Seconds for the music to fade down or back up (e.g. while a ritual is selected).")]
    public float MusicFadeDuration = 1.5f;
    [Tooltip("Fraction of normal music volume while faded down.")]
    [Range(0f, 1f)] public float MusicFadedVolume = 0.2f;
    private float musicFadeMultiplier = 1.0f;
    private float musicFadeTarget = 1.0f;
    AudioClip menuMusicClip;

    [Header("After Combat")]
    [Tooltip("Seconds for the combat track to fade to silence when a combat ends.")]
    public float CombatMusicFadeOutDuration = 2.5f;
    [Tooltip("Seconds for the menu track to fade in once the combat track is silent.")]
    public float MenuMusicFadeInDuration = 3f;

    enum MusicHandover { None, CombatFadingOut, MenuFadingIn }
    MusicHandover musicHandover = MusicHandover.None;
    // Separate from musicFadeMultiplier (the ritual-aim duck) so the two never fight over one value.
    float handoverMultiplier = 1f;

    bool rumbleFadeActive;
    float rumbleFadeFrom = 1f;
    float rumbleFadeTarget = 1f;
    float rumbleFadeElapsed;
    float rumbleFadeDuration;
    float rumbleLevel = 1f;
    bool rumbleIsRefusal;

    private readonly Queue<OfferingCollectNote> offeringCollectQueue = new Queue<OfferingCollectNote>();
    private float nextOfferingCollectTime;

    const string ThreadPluckPath = "Audio/SFX/Shop/ThreadPluck_";
    const int ThreadPluckNotes = 8;
    AudioClip[] threadPluckClips;
    float lastThreadPluckTime = -1f;

    const string HeartstringStrumPath = "Audio/SFX/HeartstringStrum";
    AudioClip heartstringStrumClip;
    bool loggedMissingHeartstringStrum;

    const string RitualInvocationPath = "Audio/SFX/Rituals/Invocations/";
    AudioSource ritualInvocationSource;
    AudioSource cannotAffordSource;
    readonly Dictionary<string, AudioClip> ritualInvocationClips = new Dictionary<string, AudioClip>();

    AudioClip flameStartClip;
    AudioClip flameOngoingClip;
    AudioSource flameOngoingSource;
    readonly HashSet<ViewRitual> readyRituals = new HashSet<ViewRitual>();
    float flameOngoingStartTime = -1f;
    // 1 while the flame bed plays, falling to 0 over FlameFadeOutDuration once no ritual is ready.
    float flameLevel = 1f;
    bool flameFadingOut;

    private struct OfferingCollectNote
    {
        public OfferingType Type;
        public int CountAfterCollect;
        public Action OnPlayed;
    }

    void Awake()
    {
        if (MusicSource != null)
            menuMusicClip = MusicSource.clip;
    }

    void OnEnable()
    {
        Application.focusChanged += OnFocusChanged;
        GameSettings.AudioSettingsChanged += ApplyMasterVolume;
    }

    void OnDisable()
    {
        Application.focusChanged -= OnFocusChanged;
        GameSettings.AudioSettingsChanged -= ApplyMasterVolume;
    }

    void OnFocusChanged(bool focused)
    {
        appFocused = focused;
        ApplyMasterVolume();
    }

    // Start is called before the first frame update
    void Start()
    {
        LoadMusic();
    }
    private void LoadMusic()
    {
        // Fill MusicByName from the Music in Resources
        IList deckNames = Enum.GetValues(typeof(DeckName));
        for (int i = 0; i < deckNames.Count; i++)
        {
            DeckName name = (DeckName)deckNames[i];
            AudioClip music = Resources.Load<AudioClip>("Audio/Music/" + name.ToString());
            if (music != null)
            {
                MusicByName[name] = music;
            }
        }

        // Fill SoundEffectsByName from the SFX in Resources
        IList soundEffectNames = Enum.GetValues(typeof(SoundEffectType));
        for (int i = 0; i < soundEffectNames.Count; i++)
        {
            SoundEffectType name = (SoundEffectType)soundEffectNames[i];
            AudioClip music = Resources.Load<AudioClip>("Audio/SFX/" + name.ToString());
            if (music != null)
            {
                SoundEffectsByName[name] = music;
            }
        }

        userMusicVolume = PlayerPrefs.GetFloat("UserMusicVolume", DefaultUserVolume);
        MusicSlider.value = userMusicVolume;
        userSoundEffectVolume = PlayerPrefs.GetFloat("UserSoundEffectVolume", DefaultUserVolume);
        SoundEffectSlider.value = userSoundEffectVolume;
        userMasterVolume = PlayerPrefs.GetFloat("UserMasterVolume", DefaultMasterVolume);
        if (MasterSlider != null)
            MasterSlider.value = userMasterVolume;
        ApplyMasterVolume();

        OtherAudioByName[OtherSoundType.Rumble] = Resources.Load<AudioClip>("Audio/Other/Rumble");

        LoadOfferingCollectSounds();
        LoadRitualFlameSounds();

        Route(MusicSource, MusicGroup);
        Route(SoundEffectSource, BoardGroup);
        Route(OtherSource, AmbienceGroup);
        Route(offeringCollectSource, OfferingsGroup);
        Route(flameOngoingSource, AmbienceGroup);

        // Exposed mixer params can't be set in Awake (the mixer isn't ready), so the slider levels go in here.
        ApplyUserVolumes();
        playingMenuTrack = MusicSource != null && MusicSource.clip == menuMusicClip;
        ApplyMusicVolume();
    }

    static void Route(AudioSource source, AudioMixerGroup group)
    {
        if (source != null)
            source.outputAudioMixerGroup = group;
    }

    void ApplyUserVolumes()
    {
        if (Mixer == null)
        {
            Debug.LogError("AudioHandler has no Mixer: the volume sliders do nothing.");
            return;
        }
        Mixer.SetFloat(MusicVolumeParam, SliderToDecibels(userMusicVolume));
        Mixer.SetFloat(SfxVolumeParam, SliderToDecibels(userSoundEffectVolume));
    }

    /// <summary>
    /// Slider position to fader dB. Squared amplitude (40·log10) so each step of the slider sounds like a similar
    /// change: 1 = 0 dB, 0.8 = -3.9 dB, 0.5 = -12 dB, 0.1 = -40 dB.
    /// </summary>
    public static float SliderToDecibels(float slider)
    {
        if (slider <= 0.0001f)
            return -80f;
        return Mathf.Max(-80f, 40f * Mathf.Log10(slider));
    }

    private void LoadOfferingCollectSounds()
    {
        if (offeringCollectSource == null) offeringCollectSource = gameObject.AddComponent<AudioSource>();
        offeringCollectSource.playOnAwake = false;
        offeringCollectSource.spatialBlend = 0f;
        offeringCollectSource.loop = false;

        IList offeringTypes = Enum.GetValues(typeof(OfferingType));
        for (int i = 0; i < offeringTypes.Count; i++)
        {
            OfferingType type = (OfferingType)offeringTypes[i];
            if (type == OfferingType.None) continue;

            AudioClip clip = Resources.Load<AudioClip>("Audio/SFX/Offerings/" + type.ToString());
            if (clip != null)
            {
                offeringCollectClips[type] = clip;
            }
        }
    }

    public void QueueOfferingCollect(OfferingType type, int countAfterCollect, Action onPlayed = null)
    {
        offeringCollectQueue.Enqueue(new OfferingCollectNote
        {
            Type = type,
            CountAfterCollect = countAfterCollect,
            OnPlayed = onPlayed
        });
    }

    public void PreviewOfferingCollect(OfferingType type, int fromCount, int toCount)
    {
        offeringCollectQueue.Clear();
        nextOfferingCollectTime = 0f;
        if (offeringCollectSource != null)
            offeringCollectSource.Stop();

        int start = Mathf.Min(fromCount, toCount);
        int end = Mathf.Max(fromCount, toCount);
        for (int count = start; count <= end; count++)
        {
            QueueOfferingCollect(type, count);
        }
    }

    private float GetOfferingBaseSemitones(OfferingType type)
    {
        switch (type)
        {
            case OfferingType.Gold: return GoldBaseSemitones;
            case OfferingType.Blood: return BloodBaseSemitones;
            case OfferingType.Bone: return BoneBaseSemitones;
            case OfferingType.Crop: return CropBaseSemitones;
            case OfferingType.Scroll: return ScrollBaseSemitones;
            default: return 0f;
        }
    }

    private float GetOfferingBaseVolume(OfferingType type)
    {
        switch (type)
        {
            case OfferingType.Gold: return GoldBaseVolume;
            case OfferingType.Blood: return BloodBaseVolume;
            case OfferingType.Bone: return BoneBaseVolume;
            case OfferingType.Crop: return CropBaseVolume;
            case OfferingType.Scroll: return ScrollBaseVolume;
            default: return 1f;
        }
    }

    private void LoadRitualFlameSounds()
    {
        flameStartClip = Resources.Load<AudioClip>("Audio/SFX/Rituals/FlameStart");
        flameOngoingClip = Resources.Load<AudioClip>("Audio/SFX/Rituals/FlameOngoing");

        if (flameOngoingSource == null)
            flameOngoingSource = gameObject.AddComponent<AudioSource>();

        flameOngoingSource.playOnAwake = false;
        flameOngoingSource.spatialBlend = 0f;
        flameOngoingSource.loop = true;
    }

    public void NotifyRitualReady(ViewRitual ritual)
    {
        if (ritual == null || !readyRituals.Add(ritual))
            return;

        if (flameStartClip != null && SoundEffectSource != null)
            SoundEffectSource.PlayOneShot(flameStartClip, FlameStartVolume);

        if (flameOngoingSource != null && flameOngoingSource.isPlaying)
        {
            // Ready again while the bed was fading out: keep it going.
            flameFadingOut = false;
            flameLevel = 1f;
            return;
        }

        if (flameOngoingStartTime < 0f)
            flameOngoingStartTime = Time.time + Mathf.Max(0f, FlameOngoingDelay);
    }

    public void NotifyRitualUnready(ViewRitual ritual)
    {
        if (ritual == null || !readyRituals.Remove(ritual))
            return;

        if (readyRituals.Count > 0)
            return;

        flameOngoingStartTime = -1f;
        if (flameOngoingSource != null && flameOngoingSource.isPlaying)
            flameFadingOut = true;
    }

    public void FadeMusicOut()
    {
        musicFadeTarget = MusicFadedVolume;
    }

    public void FadeMusicIn()
    {
        musicFadeTarget = 1f;
    }

    private void UpdateMusicFade()
    {
        if (Mathf.Approximately(musicFadeMultiplier, musicFadeTarget))
            return;

        float fadeRange = Mathf.Max(0.01f, 1f - MusicFadedVolume);
        float step = MusicFadeDuration > 0f ? Time.unscaledDeltaTime * fadeRange / MusicFadeDuration : 1f;
        musicFadeMultiplier = Mathf.MoveTowards(musicFadeMultiplier, musicFadeTarget, step);
        ApplyMusicVolume();
    }

    /// <summary>
    /// Ends combat music: the combat track fades to silence, then the menu track fades in and keeps playing
    /// (through overworld, events, shops and temples) until the next PlayMusic starts a combat.
    /// </summary>
    public void FadeToMenuMusicAfterCombat()
    {
        if (MusicSource == null || menuMusicClip == null)
            return;
        if (musicHandover != MusicHandover.None)
            return;

        if (!MusicSource.isPlaying)
            return;

        if (MusicSource.clip == menuMusicClip)
            return;

        musicHandover = MusicHandover.CombatFadingOut;
    }

    void CancelMusicHandover()
    {
        musicHandover = MusicHandover.None;
        handoverMultiplier = 1f;
    }

    private void UpdateMusicHandover()
    {
        if (musicHandover == MusicHandover.None || MusicSource == null)
            return;

        if (musicHandover == MusicHandover.CombatFadingOut)
        {
            float step = CombatMusicFadeOutDuration > 0f ? Time.unscaledDeltaTime / CombatMusicFadeOutDuration : 1f;
            handoverMultiplier = Mathf.MoveTowards(handoverMultiplier, 0f, step);
            ApplyMusicVolume();
            if (handoverMultiplier > 0f)
                return;

            // Silent: swap to the menu track at zero and bring it up.
            playingMenuTrack = true;
            musicFadeMultiplier = 1f;
            musicFadeTarget = 1f;
            MusicSource.clip = menuMusicClip;
            MusicSource.loop = true;
            ApplyMusicVolume();
            MusicSource.Play();
            musicHandover = MusicHandover.MenuFadingIn;
            return;
        }

        float inStep = MenuMusicFadeInDuration > 0f ? Time.unscaledDeltaTime / MenuMusicFadeInDuration : 1f;
        handoverMultiplier = Mathf.MoveTowards(handoverMultiplier, 1f, inStep);
        ApplyMusicVolume();
        if (handoverMultiplier >= 1f)
            musicHandover = MusicHandover.None;
    }

    /// <summary>The trim (dB) of whatever the music source is playing.</summary>
    float CurrentTrackDecibels()
    {
        if (MusicLevels == null)
            return 0f;
        return playingMenuTrack ? MusicLevels.MenuMusicDecibels : MusicLevels.GetDecibels(currentTrack);
    }

    static float DecibelsToGain(float decibels)
    {
        return Mathf.Clamp01(Mathf.Pow(10f, decibels / 20f));
    }

    private void ApplyMusicVolume()
    {
        if (MusicSource != null)
            MusicSource.volume = DecibelsToGain(CurrentTrackDecibels()) * musicFadeMultiplier * handoverMultiplier;
    }

    private void LateUpdate()
    {
        // Every frame, so a trim changed in MusicLevels (inspector or the F11 tuning keys) is heard at once.
        ApplyMusicVolume();
        UpdateMusicFade();
        UpdateMusicHandover();
        UpdateRumbleFade();
        UpdateHoverFades();
        UpdateRitualFlame();

        if (offeringCollectQueue.Count == 0)
            return;

        if (Time.time < nextOfferingCollectTime)
            return;

        OfferingCollectNote note = offeringCollectQueue.Dequeue();
        float wait = Mathf.Max(0.01f, MinOfferingCollectInterval);

        if (offeringCollectClips.TryGetValue(note.Type, out AudioClip clip) && clip != null && offeringCollectSource != null)
        {
            float pitch = GetOfferingPitch(note.Type, note.CountAfterCollect);
            offeringCollectSource.Stop();
            offeringCollectSource.pitch = pitch;
            // PlayOneShot so base volumes above 1 still count (AudioSource.volume clamps at 1).
            offeringCollectSource.volume = 1f;
            offeringCollectSource.PlayOneShot(clip, GetOfferingBaseVolume(note.Type));
            wait = Mathf.Max(wait, clip.length / Mathf.Max(0.01f, Mathf.Abs(pitch)));
        }

        nextOfferingCollectTime = Time.time + wait;
        note.OnPlayed?.Invoke();
    }

    private void UpdateRitualFlame()
    {
        if (flameOngoingSource != null && flameOngoingSource.isPlaying)
        {
            if (flameFadingOut)
            {
                float step = FlameFadeOutDuration > 0f ? Time.unscaledDeltaTime / FlameFadeOutDuration : 1f;
                flameLevel = Mathf.MoveTowards(flameLevel, 0f, step);
                if (flameLevel <= 0f)
                {
                    flameOngoingSource.Stop();
                    flameFadingOut = false;
                    flameLevel = 1f;
                }
            }
            // Every frame, so the trim can be tuned while the bed plays.
            flameOngoingSource.volume = FlameOngoingVolume * flameLevel;
        }

        if (flameOngoingStartTime < 0f || Time.time < flameOngoingStartTime)
            return;

        flameOngoingStartTime = -1f;
        if (readyRituals.Count == 0 || flameOngoingClip == null || flameOngoingSource == null)
            return;

        flameOngoingSource.clip = flameOngoingClip;
        flameOngoingSource.loop = true;
        flameFadingOut = false;
        flameLevel = 1f;
        flameOngoingSource.volume = FlameOngoingVolume;
        flameOngoingSource.Play();
    }

    private float GetOfferingPitch(OfferingType type, int countAfterCollect)
    {
        int stepsAboveBase = Mathf.Max(0, countAfterCollect - 1);
        float semitones = GetOfferingBaseSemitones(type) + stepsAboveBase * SemitonesPerOffering;
        return Mathf.Clamp(Mathf.Pow(2f, semitones / 12f), 0.5f, 3f);
    }

    public void StopMusic()
    {
        CancelMusicHandover();
        if (MusicSource != null)
            MusicSource.Stop();
    }

    /// <summary>
    /// Plays the menu track. Leaves it alone when that track is already playing, so startup does not restart it.
    /// </summary>
    public void PlayMenuMusic()
    {
        if (MusicSource == null || menuMusicClip == null)
            return;

        // Already playing, or already on its way in after a combat: leave it alone.
        if (MusicSource.isPlaying && MusicSource.clip == menuMusicClip)
            return;
        if (musicHandover == MusicHandover.CombatFadingOut)
            return;

        CancelMusicHandover();
        playingMenuTrack = true;
        musicFadeMultiplier = 1f;
        musicFadeTarget = 1f;
        MusicSource.clip = menuMusicClip;
        MusicSource.loop = true;
        ApplyMusicVolume();
        MusicSource.Play();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Music tuning bench, used while the F11 loudness meter is open (Controller.HandleDevHotkeys):
    // , / . play the previous / next track (menu first, then every combat track), - / = nudge the playing track's
    // trim by 0.5 dB. Each switch or nudge restarts the meter so its integrated reading is that track alone, and the
    // last reading of every track heard is kept so they can be matched.
    public const float TuningStepDecibels = 0.5f;
    readonly Dictionary<string, double> tuningReadings = new Dictionary<string, double>();

    List<DeckName> TuningTracks()
    {
        var tracks = new List<DeckName>(MusicByName.Keys);
        tracks.Sort();
        return tracks;
    }

    string CurrentTrackLabel() => playingMenuTrack ? "Menu" : currentTrack.ToString();

    public void DevCycleTrack(int step)
    {
        if (MusicSource == null)
            return;
        RecordTuningReading();

        List<DeckName> tracks = TuningTracks();
        // Index 0 is the menu track, 1.. the combat tracks.
        int count = tracks.Count + 1;
        int index = playingMenuTrack ? 0 : tracks.IndexOf(currentTrack) + 1;
        index = ((index + step) % count + count) % count;

        CancelMusicHandover();
        musicFadeMultiplier = 1f;
        musicFadeTarget = 1f;
        playingMenuTrack = index == 0;
        if (!playingMenuTrack)
            currentTrack = tracks[index - 1];
        MusicSource.clip = playingMenuTrack ? menuMusicClip : MusicByName[currentTrack];
        MusicSource.loop = true;
        ApplyMusicVolume();
        MusicSource.Play();
        LoudnessMeter.Restart();
    }

    public void DevNudgeTrim(int step)
    {
        if (MusicLevels == null)
            return;
        float decibels = CurrentTrackDecibels() + step * TuningStepDecibels;
        if (playingMenuTrack)
            MusicLevels.MenuMusicDecibels = Mathf.Clamp(decibels, MusicLevels.MinDecibels, 0f);
        else
            MusicLevels.SetDecibels(currentTrack, decibels);
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(MusicLevels);
#endif
        ApplyMusicVolume();
        LoudnessMeter.Restart();
    }

    void RecordTuningReading()
    {
        if (LoudnessMeter.TryGetIntegrated(out double lufs, minSeconds: 5f))
            tuningReadings[CurrentTrackLabel()] = lufs;
    }

    /// <summary>Lines for the loudness meter: the playing track and its trim, the keys, and earlier readings.</summary>
    public string DevTuningLabel()
    {
        RecordTuningReading();
        var text = new System.Text.StringBuilder();
        text.Append("<b>music</b>  ").Append(CurrentTrackLabel())
            .Append("   trim ").Append(CurrentTrackDecibels().ToString("F1")).Append(" dB\n");
        text.Append("<size=12>, . track    - = trim ").Append(TuningStepDecibels.ToString("0.#")).Append(" dB</size>");
        if (tuningReadings.Count > 0)
        {
            text.Append("\n<size=12>");
            int i = 0;
            foreach (KeyValuePair<string, double> reading in tuningReadings)
            {
                text.Append(i % 2 == 0 ? (i > 0 ? "\n" : "") : "    ");
                text.Append(reading.Key).Append(" ").Append(reading.Value.ToString("F1"));
                i++;
            }
            text.Append("</size>");
        }
        return text.ToString();
    }
#endif

    public void PlayMusic(DeckName name)
    {
        if (Controller.Instance != null && Controller.Instance.ProgressionHandler != null)
            name = Controller.Instance.ProgressionHandler.GetPresentedDeck(name);
        if (MusicByName.ContainsKey(name))
        {
            AudioClip audioClip = MusicByName[name];
            if (audioClip != null)
            {
                CancelMusicHandover();
                MusicSource.clip = audioClip;

                playingMenuTrack = false;
                currentTrack = name;

                ApplyMusicVolume();

                MusicSource.Play();
            }
        }
    }

    public void PlaySoundEffect(SoundEffectType name)
    {
        if (SoundEffectsByName.ContainsKey(name))
        {
            AudioClip audioClip = SoundEffectsByName[name];
            if (audioClip != null)
            {
                //AudioSource.clip = audioClip;
                switch(name)
                {
                    case SoundEffectType.CardDraw:
                        SoundEffectSource.PlayOneShot(audioClip, 0.1f);
                        break;
                    case SoundEffectType.Impact:
                        SoundEffectSource.PlayOneShot(audioClip, 0.5f);
                        break;
                    case SoundEffectType.Blood:
                        SoundEffectSource.PlayOneShot(audioClip, 0.25f);
                        break;
                    case SoundEffectType.Scroll:
                        SoundEffectSource.PlayOneShot(audioClip, 0.6f);
                        break;
                    case SoundEffectType.Defeat:
                        SoundEffectSource.PlayOneShot(audioClip, 0.3f);
                        break;
                    case SoundEffectType.Whoosh:
                        SoundEffectSource.PlayOneShot(audioClip, 0.5f);
                        break;
                    default:
                        SoundEffectSource.PlayOneShot(audioClip);
                        break;

                }
            }
        }
    }

    AudioClip deathStrikeClip;

    /// <summary>A follower dying (FollowerDeathAnimation's impact).</summary>
    public void PlayDeathStrike()
    {
        if (deathStrikeClip == null)
            deathStrikeClip = Resources.Load<AudioClip>("Audio/SFX/Death/DeathStrike");
        PlayOneShot(deathStrikeClip, DeathStrikeVolume);
    }

    AudioClip stoneDragClip;

    /// <summary>A ritual dropped into a new place on the ritual select screen.</summary>
    public void PlayStoneDrag()
    {
        if (stoneDragClip == null)
            stoneDragClip = Resources.Load<AudioClip>("Audio/SFX/Rituals/StoneDrag");
        PlayOneShot(stoneDragClip, StoneDragVolume);
    }

    /// <summary>A shrine's fire catching on the starting devotion screen: softer for the ones that light as you arrive.</summary>
    public void PlayDevotionFire(float scale) => PlayOneShot(flameStartClip, DevotionFireVolume * scale);

    const int PitchedVoiceCount = 10;
    readonly List<AudioSource> pitchedVoices = new List<AudioSource>();
    int nextPitchedVoice;

    /// <summary>
    /// Plays a clip at a pitch of its own (PlayOneShot shares the source's pitch), on a small pool of voices that
    /// copy the SFX source's mixer routing. The oldest voice is reused when all are busy.
    /// </summary>
    public void PlayPitched(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
    {
        if (clip == null)
            return;

        if (pitchedVoices.Count == 0)
        {
            for (int i = 0; i < PitchedVoiceCount; i++)
            {
                AudioSource voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.spatialBlend = 0f;
                voice.outputAudioMixerGroup = CuesGroup;
                if (SoundEffectSource != null)
                    voice.priority = SoundEffectSource.priority;
                pitchedVoices.Add(voice);
            }
        }

        AudioSource source = null;
        for (int i = 0; i < pitchedVoices.Count; i++)
        {
            AudioSource candidate = pitchedVoices[(nextPitchedVoice + i) % pitchedVoices.Count];
            if (!candidate.isPlaying)
            {
                source = candidate;
                break;
            }
        }
        if (source == null)
            source = pitchedVoices[nextPitchedVoice];
        nextPitchedVoice = (pitchedVoices.IndexOf(source) + 1) % pitchedVoices.Count;

        source.Stop();
        source.clip = clip;
        source.pitch = pitch;
        source.volume = Mathf.Clamp01(volumeScale);
        source.Play();
    }

    public void PlayOneShot(AudioClip clip, float volumeScale = 1f)
    {
        if (clip != null && SoundEffectSource != null)
            SoundEffectSource.PlayOneShot(clip, volumeScale);
    }

    const int HoverVoiceCount = 2;
    readonly AudioSource[] hoverVoices = new AudioSource[HoverVoiceCount];
    readonly float[] hoverFadeRate = new float[HoverVoiceCount];
    int nextHoverVoice;
    float lastHoverTime = -1f;

    /// <summary>
    /// UI hover ticks (the legal-target Bump, main-menu cards) on two voices of their own. A new tick lets the last
    /// one ring out (cutting it mid-waveform popped), ticks closer than HoverMinInterval are skipped and quick repeats
    /// play quieter, so sweeping the cursor back and forth can't pile copies up into a loud clicking buzz.
    /// </summary>
    public void PlayHover(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null)
            return;

        float now = Time.unscaledTime;
        float sinceLast = lastHoverTime < 0f ? float.MaxValue : now - lastHoverTime;
        if (sinceLast < HoverMinInterval)
            return;
        lastHoverTime = now;

        if (sinceLast < HoverRepeatWindow)
            volumeScale *= HoverRepeatVolume;

        int index = nextHoverVoice;
        nextHoverVoice = (nextHoverVoice + 1) % HoverVoiceCount;
        AudioSource voice = hoverVoices[index];
        if (voice == null)
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            voice.loop = false;
            voice.outputAudioMixerGroup = BoardGroup;
            hoverVoices[index] = voice;
        }

        // The other voice (the previous tick) fades out under this one instead of stopping dead.
        int other = (index + 1) % HoverVoiceCount;
        if (hoverVoices[other] != null && hoverVoices[other].isPlaying)
            hoverFadeRate[other] = hoverVoices[other].volume / Mathf.Max(0.001f, HoverFadeOut);

        // This voice began fading when the last tick started (HoverFadeOut < HoverMinInterval), so it is silent by now.
        voice.Stop();
        hoverFadeRate[index] = 0f;
        voice.clip = clip;
        voice.volume = Mathf.Clamp01(volumeScale);
        voice.Play();
    }

    void UpdateHoverFades()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < HoverVoiceCount; i++)
        {
            AudioSource voice = hoverVoices[i];
            if (voice == null || hoverFadeRate[i] <= 0f)
                continue;
            voice.volume = Mathf.Max(0f, voice.volume - hoverFadeRate[i] * dt);
            if (voice.volume <= 0f)
            {
                voice.Stop();
                hoverFadeRate[i] = 0f;
            }
        }
    }

    /// <summary>
    /// Plays a ritual's invocation, timed to RitualInvocationVfx (its notes fall on the VFX beats). Falls back to the
    /// old whoosh if the ritual has no clip yet. Rendered by Tools/Audio/build_ritual_sounds.py.
    /// </summary>
    public void PlayRitualInvocation(Ritual ritual)
    {
        if (ritual == null)
            return;

        string name = ritual.GetName();
        if (!ritualInvocationClips.TryGetValue(name, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>(RitualInvocationPath + name);
            ritualInvocationClips[name] = clip;
        }

        if (clip == null)
        {
            PlaySoundEffect(SoundEffectType.Whoosh);
            return;
        }

        if (ritualInvocationSource == null)
        {
            ritualInvocationSource = gameObject.AddComponent<AudioSource>();
            ritualInvocationSource.playOnAwake = false;
            ritualInvocationSource.spatialBlend = 0f;
            ritualInvocationSource.loop = false;
            ritualInvocationSource.outputAudioMixerGroup = RitualsGroup;
        }

        float volume = RitualInvocationVolume;
        if (!RitualInvocationVfx.IsMajor(ritual))
            volume *= MinorRitualVolumeScale;
        ritualInvocationSource.PlayOneShot(clip, volume);
    }

    /// <summary>
    /// A shop thread lighting under the cursor: a soft harp note in the strum's key (Tools/Audio/build_thread_pluck.py),
    /// chosen by where the thread hangs (0 = left of the loom, 1 = right), so sweeping along the stock plays up a
    /// scale. A trinket's pair of threads (count 2) plucks two neighbouring notes. Plucks closer than 50 ms are skipped.
    /// </summary>
    public void PlayThreadPluck(float position01, int count = 1)
    {
        float now = Time.unscaledTime;
        if (lastThreadPluckTime >= 0f && now - lastThreadPluckTime < 0.05f)
            return;
        lastThreadPluckTime = now;
        LoadThreadPlucks();

        count = Mathf.Clamp(count, 1, ThreadPluckNotes);
        int first = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(position01) * (ThreadPluckNotes - count)), 0, ThreadPluckNotes - count);
        for (int k = 0; k < count; k++)
            PlayOneShot(threadPluckClips[first + k], ThreadPluckVolume * (k == 0 ? 1f : 0.8f));
    }

    void LoadThreadPlucks()
    {
        if (threadPluckClips != null) return;
        threadPluckClips = new AudioClip[ThreadPluckNotes];
        for (int i = 0; i < ThreadPluckNotes; i++)
            threadPluckClips[i] = Resources.Load<AudioClip>(ThreadPluckPath + i);
    }

    /// <summary>
    /// Something you can't afford (a market item, a card, a ritual): the loom's lowest pluck an octave down, on a voice
    /// of its own (so it can be pitched, and a second click restarts it instead of piling up).
    /// </summary>
    public void PlayCannotAfford()
    {
        LoadThreadPlucks();
        if (threadPluckClips[0] == null) return;
        if (cannotAffordSource == null)
        {
            cannotAffordSource = gameObject.AddComponent<AudioSource>();
            cannotAffordSource.playOnAwake = false;
            cannotAffordSource.spatialBlend = 0f;
            cannotAffordSource.loop = false;
            cannotAffordSource.pitch = 0.5f;
            cannotAffordSource.outputAudioMixerGroup = SoundEffectSource != null ? SoundEffectSource.outputAudioMixerGroup : null;
            cannotAffordSource.clip = threadPluckClips[0];
        }
        cannotAffordSource.volume = CannotAffordVolume;
        cannotAffordSource.Play();
    }

    public float PlayHeartstringStrum()
    {
        if (heartstringStrumClip == null && !loggedMissingHeartstringStrum)
        {
            heartstringStrumClip = Resources.Load<AudioClip>(HeartstringStrumPath);
            if (heartstringStrumClip == null)
            {
                loggedMissingHeartstringStrum = true;
                Debug.LogError("Missing heartstring sound at Resources/" + HeartstringStrumPath);
            }
        }

        PlayOneShot(heartstringStrumClip);
        return heartstringStrumClip != null ? heartstringStrumClip.length : 0f;
    }

    public void SetMasterVolume(float volume)
    {
        userMasterVolume = volume;
        PlayerPrefs.SetFloat("UserMasterVolume", userMasterVolume);
        ApplyMasterVolume();
    }

    /// <summary>Master slider on the same curve as the bus sliders (squared amplitude), times the unfocused mute.</summary>
    void ApplyMasterVolume()
    {
        bool muted = !appFocused && GameSettings.MuteWhenUnfocused;
        AudioListener.volume = muted ? 0f : DecibelsToGain(SliderToDecibels(userMasterVolume));
    }

    public void SetMusicVolume(float volume)
    {
        userMusicVolume = volume;
        PlayerPrefs.SetFloat("UserMusicVolume", userMusicVolume);

        if (Mixer != null)
            Mixer.SetFloat(MusicVolumeParam, SliderToDecibels(userMusicVolume));
    }
    public void SetSoundEffectVolume(float volume)
    {
        userSoundEffectVolume = volume;
        PlayerPrefs.SetFloat("UserSoundEffectVolume", userSoundEffectVolume);

        if (Mixer != null)
            Mixer.SetFloat(SfxVolumeParam, SliderToDecibels(userSoundEffectVolume));
    }

    public void PlayOther(OtherSoundType name)
    {
        rumbleFadeActive = false;
        rumbleLevel = 1f;
        rumbleIsRefusal = false;

        if (OtherSource == null || !OtherAudioByName.ContainsKey(name))
            return;

        AudioClip audioClip = OtherAudioByName[name];
        if (audioClip == null)
            return;

        OtherSource.clip = audioClip;

        if (name == OtherSoundType.Rumble)
        {
            OtherSource.loop = true;
            ApplyRumbleVolume();
        }

        OtherSource.Play();
    }

    public void PlayRefusalRumble()
    {
        if (OtherSource == null || !OtherAudioByName.TryGetValue(OtherSoundType.Rumble, out AudioClip clip) || clip == null)
            return;

        if (clip.loadState != AudioDataLoadState.Loaded)
            clip.LoadAudioData();

        rumbleFadeActive = false;
        rumbleLevel = 0f;
        rumbleIsRefusal = true;
        OtherSource.clip = clip;
        OtherSource.loop = true;
        ApplyRumbleVolume();
        OtherSource.Play();

        float start = RumbleStartTime;
        if (clip.length > 0.05f)
            start = Mathf.Clamp(start, 0f, clip.length - 0.05f);
        OtherSource.time = start;

        StartRumbleFade(1f, RumbleFadeInDuration);
    }

    public void CatchRefusalRumbleStart()
    {
        if (OtherSource == null || !OtherSource.isPlaying || !IsRumbleClip(OtherSource.clip))
            return;

        float start = RumbleStartTime;
        if (OtherSource.clip.length > 0.05f)
            start = Mathf.Clamp(start, 0f, OtherSource.clip.length - 0.05f);

        if (OtherSource.time + 0.05f < start)
            OtherSource.time = start;
    }

    public void FadeOutRumble()
    {
        if (OtherSource == null || !OtherSource.isPlaying || !IsRumbleClip(OtherSource.clip))
            return;

        StartRumbleFade(0f, RumbleFadeOutDuration);
    }

    public void StopOther()
    {
        rumbleFadeActive = false;
        rumbleLevel = 1f;
        if (OtherSource != null)
            OtherSource.Stop();
    }

    void StartRumbleFade(float target, float duration)
    {
        if (duration <= 0f)
        {
            rumbleFadeActive = false;
            rumbleLevel = target;
            ApplyRumbleVolume();
            if (target <= 0f && OtherSource != null)
                OtherSource.Stop();
            return;
        }

        rumbleFadeFrom = rumbleLevel;
        rumbleFadeTarget = target;
        rumbleFadeElapsed = 0f;
        rumbleFadeDuration = duration;
        rumbleFadeActive = true;
    }

    void UpdateRumbleFade()
    {
        if (!rumbleFadeActive || OtherSource == null)
            return;

        float duration = Mathf.Max(0.01f, rumbleFadeDuration);
        rumbleFadeElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(rumbleFadeElapsed / duration);
        rumbleLevel = Mathf.Lerp(rumbleFadeFrom, rumbleFadeTarget, t);
        ApplyRumbleVolume();

        if (t < 1f)
            return;

        rumbleFadeActive = false;
        rumbleLevel = rumbleFadeTarget;
        if (rumbleFadeTarget <= 0f)
            OtherSource.Stop();
    }

    void ApplyRumbleVolume()
    {
        if (OtherSource == null || !IsRumbleClip(OtherSource.clip))
            return;

        float volume = rumbleIsRefusal ? RefusalRumbleVolume : RumbleVolume;
        OtherSource.volume = volume * rumbleLevel;
    }

    bool IsRumbleClip(AudioClip clip)
    {
        return clip != null
            && OtherAudioByName.TryGetValue(OtherSoundType.Rumble, out AudioClip rumbleClip)
            && clip == rumbleClip;
    }
    public enum SoundEffectType
    {
        CardDraw,
        Bone,
        Crop,
        Scroll,
        Blood,
        Impact,
        Bump,
        Defeat,
        Whoosh,
        VictoryFanfare,
    }
    public enum OtherSoundType
    {
        Rumble
    }
}
