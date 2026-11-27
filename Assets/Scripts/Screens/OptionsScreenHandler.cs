using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Options screen's volume rows: keeps each slider's percentage label current and resets both sliders to the
/// default level. The sliders themselves drive AudioHandler through their VolumeSettings (onValueChanged).
/// Layout lives in Prefabs/OptionsScreen.prefab.
/// </summary>
public class OptionsScreenHandler : MonoBehaviour
{
    public Slider MusicSlider;
    public Slider SoundEffectSlider;
    public TMP_Text MusicValue;
    public TMP_Text SoundEffectValue;

    void OnEnable()
    {
        if (MusicSlider != null) MusicSlider.onValueChanged.AddListener(OnMusicChanged);
        if (SoundEffectSlider != null) SoundEffectSlider.onValueChanged.AddListener(OnSoundEffectChanged);
        Refresh();
    }

    void OnDisable()
    {
        if (MusicSlider != null) MusicSlider.onValueChanged.RemoveListener(OnMusicChanged);
        if (SoundEffectSlider != null) SoundEffectSlider.onValueChanged.RemoveListener(OnSoundEffectChanged);
    }

    void OnMusicChanged(float value) => SetLabel(MusicValue, value);
    void OnSoundEffectChanged(float value) => SetLabel(SoundEffectValue, value);

    void Refresh()
    {
        if (MusicSlider != null) SetLabel(MusicValue, MusicSlider.value);
        if (SoundEffectSlider != null) SetLabel(SoundEffectValue, SoundEffectSlider.value);
    }

    static void SetLabel(TMP_Text label, float value)
    {
        if (label != null)
            label.text = Mathf.RoundToInt(value * 100f) + "%";
    }

    /// <summary>Defaults button: both sliders back to exactly AudioHandler.DefaultUserVolume.</summary>
    public void ResetToDefaults()
    {
        if (MusicSlider != null) MusicSlider.value = AudioHandler.DefaultUserVolume;
        if (SoundEffectSlider != null) SoundEffectSlider.value = AudioHandler.DefaultUserVolume;
    }
}
