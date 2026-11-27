using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>
/// The Options screen: a Sound column (Master / Music / Sound Effects sliders, Background Audio) and a Visuals
/// column (Window Mode, Resolution, VSync, Frame Limit, Screen Shake, Screen Flashes).
/// The sliders drive AudioHandler through their VolumeSettings (onValueChanged, wired in the prefab); this keeps their
/// percentage labels current. The selectors read and write GameSettings. Layout and option names live in
/// Prefabs/OptionsScreen.prefab; only the resolution list is filled from code (it depends on the monitor).
/// </summary>
public class OptionsScreenHandler : MonoBehaviour
{
    [Header("Sound")]
    public Slider MasterSlider;
    public Slider MusicSlider;
    public Slider SoundEffectSlider;
    public TMP_Text MasterValue;
    public TMP_Text MusicValue;
    public TMP_Text SoundEffectValue;
    [Tooltip("On / Off: Off mutes everything while the game window isn't focused.")]
    [FormerlySerializedAs("MuteWhenUnfocused")] public OptionSelector BackgroundAudio;

    [Header("Visuals")]
    public OptionSelector WindowMode;
    public OptionSelector Resolution;
    public OptionSelector VSync;
    public OptionSelector FrameLimit;
    public OptionSelector ScreenShake;
    public OptionSelector ScreenFlashes;

    // VSync lists Off, On; Background Audio lists On, Off.
    const int OffIndex = 0;
    const int OnIndex = 1;
    const int BackgroundAudioOn = 0;

    Screen screen;
    bool wasActive;
    List<Vector2Int> resolutions = new List<Vector2Int>();

    void Awake()
    {
        screen = GetComponent<Screen>();

        if (BackgroundAudio != null) BackgroundAudio.Changed += i => GameSettings.MuteWhenUnfocused = i != BackgroundAudioOn;
        if (WindowMode != null) WindowMode.Changed += i => GameSettings.CurrentWindowMode = (GameSettings.WindowMode)i;
        if (Resolution != null) Resolution.Changed += OnResolutionChanged;
        if (VSync != null) VSync.Changed += OnVSyncChanged;
        if (FrameLimit != null) FrameLimit.Changed += i => GameSettings.FrameLimitIndex = i;
        if (ScreenShake != null) ScreenShake.Changed += i => GameSettings.ScreenShake = (GameSettings.EffectLevel)i;
        if (ScreenFlashes != null) ScreenFlashes.Changed += i => GameSettings.ScreenFlashes = (GameSettings.EffectLevel)i;
    }

    void OnEnable()
    {
        if (MasterSlider != null) MasterSlider.onValueChanged.AddListener(OnMasterChanged);
        if (MusicSlider != null) MusicSlider.onValueChanged.AddListener(OnMusicChanged);
        if (SoundEffectSlider != null) SoundEffectSlider.onValueChanged.AddListener(OnSoundEffectChanged);
        Refresh();
    }

    void OnDisable()
    {
        if (MasterSlider != null) MasterSlider.onValueChanged.RemoveListener(OnMasterChanged);
        if (MusicSlider != null) MusicSlider.onValueChanged.RemoveListener(OnMusicChanged);
        if (SoundEffectSlider != null) SoundEffectSlider.onValueChanged.RemoveListener(OnSoundEffectChanged);
    }

    // Screens stay active while hidden (they fade a CanvasGroup), so catch the screen opening and closing here.
    void Update()
    {
        bool active = screen == null || screen.IsActive;
        if (active && !wasActive)
            Refresh();
        else if (!active && wasActive)
            GameSettings.Save();
        wasActive = active;
    }

    void OnMasterChanged(float value) => SetLabel(MasterValue, value);
    void OnMusicChanged(float value) => SetLabel(MusicValue, value);
    void OnSoundEffectChanged(float value) => SetLabel(SoundEffectValue, value);

    void OnResolutionChanged(int index)
    {
        if (index >= 0 && index < resolutions.Count)
            GameSettings.CurrentResolution = resolutions[index];
    }

    void OnVSyncChanged(int index)
    {
        GameSettings.VSync = index == OnIndex;
        if (FrameLimit != null) FrameLimit.SetInteractable(!GameSettings.VSync);
    }

    /// <summary>Shows every control's current value.</summary>
    public void Refresh()
    {
        if (MasterSlider != null) SetLabel(MasterValue, MasterSlider.value);
        if (MusicSlider != null) SetLabel(MusicValue, MusicSlider.value);
        if (SoundEffectSlider != null) SetLabel(SoundEffectValue, SoundEffectSlider.value);

        if (BackgroundAudio != null) BackgroundAudio.SetIndex(GameSettings.MuteWhenUnfocused ? 1 - BackgroundAudioOn : BackgroundAudioOn);
        if (WindowMode != null) WindowMode.SetIndex((int)GameSettings.CurrentWindowMode);
        RefreshResolutions();
        if (VSync != null) VSync.SetIndex(GameSettings.VSync ? OnIndex : OffIndex);
        if (FrameLimit != null)
        {
            FrameLimit.SetIndex(GameSettings.FrameLimitIndex);
            FrameLimit.SetInteractable(!GameSettings.VSync);
        }
        if (ScreenShake != null) ScreenShake.SetIndex((int)GameSettings.ScreenShake);
        if (ScreenFlashes != null) ScreenFlashes.SetIndex((int)GameSettings.ScreenFlashes);
    }

    void RefreshResolutions()
    {
        if (Resolution == null)
            return;

        resolutions = GameSettings.AvailableResolutions();
        Vector2Int current = GameSettings.CurrentResolution;
        if (!resolutions.Contains(current))
        {
            resolutions.Add(current);
            resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        }

        var names = new List<string>(resolutions.Count);
        foreach (Vector2Int size in resolutions)
            names.Add(GameSettings.FormatResolution(size));
        Resolution.SetOptions(names, resolutions.IndexOf(current));
    }

    static void SetLabel(TMP_Text label, float value)
    {
        if (label != null)
            label.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    /// <summary>Defaults button: volumes back to AudioHandler's defaults, every other setting to GameSettings'.</summary>
    public void ResetToDefaults()
    {
        if (MasterSlider != null) MasterSlider.value = AudioHandler.DefaultMasterVolume;
        if (MusicSlider != null) MusicSlider.value = AudioHandler.DefaultUserVolume;
        if (SoundEffectSlider != null) SoundEffectSlider.value = AudioHandler.DefaultUserVolume;
        GameSettings.ResetToDefaults();
        Refresh();
    }
}
