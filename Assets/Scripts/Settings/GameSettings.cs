using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Player settings that aren't audio levels: display (window mode, resolution, VSync, frame limit) and comfort
/// (screen shake, screen flashes, muting when the window loses focus). Stored in PlayerPrefs, applied at boot and
/// whenever the Options screen changes them. Volumes stay in AudioHandler (Master / Music / Sound Effects sliders).
/// </summary>
public static class GameSettings
{
    const string WindowModeKey = "Settings.WindowMode";
    const string ResolutionWidthKey = "Settings.ResolutionWidth";
    const string ResolutionHeightKey = "Settings.ResolutionHeight";
    const string VSyncKey = "Settings.VSync";
    const string FrameLimitKey = "Settings.FrameLimit";
    const string ScreenShakeKey = "Settings.ScreenShake";
    const string ScreenFlashesKey = "Settings.ScreenFlashes";
    const string MuteWhenUnfocusedKey = "Settings.MuteWhenUnfocused";

    // Index order matches the selectors' option lists in OptionsScreen.prefab.
    public enum WindowMode { Borderless = 0, Fullscreen = 1, Windowed = 2 }
    public enum EffectLevel { Full = 0, Reduced = 1, Off = 2 }

    /// <summary>Frame limits offered when VSync is off, in the order of the Frame Limit selector. 0 = unlimited.</summary>
    public static readonly int[] FrameLimits = { 30, 60, 120, 144, 0 };
    public const int DefaultFrameLimitIndex = 1;

    public const WindowMode DefaultWindowMode = WindowMode.Borderless;
    public const bool DefaultVSync = true;
    public const EffectLevel DefaultScreenShake = EffectLevel.Full;
    public const EffectLevel DefaultScreenFlashes = EffectLevel.Full;
    public const bool DefaultMuteWhenUnfocused = false;

    /// <summary>Raised when MuteWhenUnfocused changes, so AudioHandler can re-apply the master level.</summary>
    public static event System.Action AudioSettingsChanged;

    public static WindowMode CurrentWindowMode
    {
        get => (WindowMode)Mathf.Clamp(PlayerPrefs.GetInt(WindowModeKey, (int)DefaultWindowMode), 0, 2);
        set { PlayerPrefs.SetInt(WindowModeKey, (int)value); ApplyWindow(); }
    }

    public static bool VSync
    {
        get => PlayerPrefs.GetInt(VSyncKey, DefaultVSync ? 1 : 0) == 1;
        set { PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0); ApplyFrameRate(); }
    }

    public static int FrameLimitIndex
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(FrameLimitKey, DefaultFrameLimitIndex), 0, FrameLimits.Length - 1);
        set { PlayerPrefs.SetInt(FrameLimitKey, value); ApplyFrameRate(); }
    }

    public static EffectLevel ScreenShake
    {
        get => (EffectLevel)Mathf.Clamp(PlayerPrefs.GetInt(ScreenShakeKey, (int)DefaultScreenShake), 0, 2);
        set => PlayerPrefs.SetInt(ScreenShakeKey, (int)value);
    }

    public static EffectLevel ScreenFlashes
    {
        get => (EffectLevel)Mathf.Clamp(PlayerPrefs.GetInt(ScreenFlashesKey, (int)DefaultScreenFlashes), 0, 2);
        set => PlayerPrefs.SetInt(ScreenFlashesKey, (int)value);
    }

    public static bool MuteWhenUnfocused
    {
        get => PlayerPrefs.GetInt(MuteWhenUnfocusedKey, DefaultMuteWhenUnfocused ? 1 : 0) == 1;
        set { PlayerPrefs.SetInt(MuteWhenUnfocusedKey, value ? 1 : 0); AudioSettingsChanged?.Invoke(); }
    }

    /// <summary>Multiplier for camera shake intensity (ScreenShakeHandler).</summary>
    public static float ScreenShakeScale => LevelScale(ScreenShake);

    /// <summary>Multiplier for full-screen post-processing pulses: damage, rituals, Twist of Fate (PostFXPulse).</summary>
    public static float ScreenFlashScale => LevelScale(ScreenFlashes);

    static float LevelScale(EffectLevel level)
    {
        switch (level)
        {
            case EffectLevel.Reduced: return 0.4f;
            case EffectLevel.Off: return 0f;
            default: return 1f;
        }
    }

    // ---------------------------------------------------------------- resolution

    /// <summary>
    /// Resolutions offered: the display's distinct sizes at least 1280x720 and no narrower than 16:10 (the board and
    /// hand are framed for 16:9, so 4:3 / 5:4 sizes would crop them), smallest first.
    /// </summary>
    public static List<Vector2Int> AvailableResolutions()
    {
        var list = new List<Vector2Int>();
        foreach (Resolution r in UnityEngine.Screen.resolutions)
        {
            if (r.width < 1280 || r.height < 720)
                continue;
            if ((float)r.width / r.height < 1.59f)
                continue;
            var size = new Vector2Int(r.width, r.height);
            if (!list.Contains(size))
                list.Add(size);
        }

        Vector2Int native = NativeResolution();
        if (!list.Contains(native))
            list.Add(native);

        list.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return list;
    }

    /// <summary>The monitor's own resolution: the default until the player picks one.</summary>
    public static Vector2Int NativeResolution()
    {
        Resolution r = UnityEngine.Screen.currentResolution;
        return new Vector2Int(r.width, r.height);
    }

    public static bool HasSavedResolution => PlayerPrefs.HasKey(ResolutionWidthKey) && PlayerPrefs.HasKey(ResolutionHeightKey);

    public static Vector2Int CurrentResolution
    {
        get
        {
            if (!HasSavedResolution)
                return NativeResolution();
            return new Vector2Int(PlayerPrefs.GetInt(ResolutionWidthKey), PlayerPrefs.GetInt(ResolutionHeightKey));
        }
        set
        {
            PlayerPrefs.SetInt(ResolutionWidthKey, value.x);
            PlayerPrefs.SetInt(ResolutionHeightKey, value.y);
            ApplyWindow();
        }
    }

    public static string FormatResolution(Vector2Int size) => size.x + " x " + size.y;

    // ---------------------------------------------------------------- apply

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ApplyAtBoot()
    {
        ApplyFrameRate();
        // Leave the window alone until the player has chosen something, so first boot keeps the player settings.
        if (HasSavedResolution || PlayerPrefs.HasKey(WindowModeKey))
            ApplyWindow();
    }

    public static void ApplyFrameRate()
    {
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        int limit = FrameLimits[FrameLimitIndex];
        // With VSync on, Unity ignores targetFrameRate; -1 means "as fast as possible" when it's off.
        Application.targetFrameRate = limit > 0 ? limit : -1;
    }

    public static void ApplyWindow()
    {
#if !UNITY_EDITOR
        Vector2Int size = CurrentResolution;
        UnityEngine.Screen.SetResolution(size.x, size.y, ToFullScreenMode(CurrentWindowMode));
#endif
    }

    static FullScreenMode ToFullScreenMode(WindowMode mode)
    {
        switch (mode)
        {
            case WindowMode.Fullscreen: return FullScreenMode.ExclusiveFullScreen;
            case WindowMode.Windowed: return FullScreenMode.Windowed;
            default: return FullScreenMode.FullScreenWindow;
        }
    }

    /// <summary>Everything on this class back to its default (the Options screen's Defaults button).</summary>
    public static void ResetToDefaults()
    {
        PlayerPrefs.DeleteKey(WindowModeKey);
        PlayerPrefs.DeleteKey(ResolutionWidthKey);
        PlayerPrefs.DeleteKey(ResolutionHeightKey);
        PlayerPrefs.DeleteKey(VSyncKey);
        PlayerPrefs.DeleteKey(FrameLimitKey);
        PlayerPrefs.DeleteKey(ScreenShakeKey);
        PlayerPrefs.DeleteKey(ScreenFlashesKey);
        PlayerPrefs.DeleteKey(MuteWhenUnfocusedKey);
        ApplyFrameRate();
        ApplyWindow();
        AudioSettingsChanged?.Invoke();
    }

    public static void Save() => PlayerPrefs.Save();
}
