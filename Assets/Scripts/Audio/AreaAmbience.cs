using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The quiet sound bed of each 3D place (the temple's hearth, the market at night, the Styx's river...): one loop per
/// place, playing while one of that place's cameras renders and crossfading when the screen changes. Lives on an
/// always-active object so a place being switched off can't cut its bed dead. Routed to the Ambience group, so the
/// Sound Effects slider sets it. See Docs/StyleGuide.md, "One altar, a different place each time".
/// </summary>
public class AreaAmbience : MonoBehaviour
{
    [Serializable]
    public class Place
    {
        public string Name;
        [Tooltip("The bed plays while any of these cameras is enabled and active (a place can serve more than one screen: the temple's bed carries on into the ritual reward).")]
        public Camera[] Cameras;
        public AudioClip Clip;
        [Tooltip("Trim on the source (linear, at most 1). The clips are mastered near -30 LUFS and the Ambience bus adds 12 dB.")]
        [Range(0f, 1f)] public float Volume = 0.3f;

        [NonSerialized] public AudioSource Source;
        [NonSerialized] public float Level;
    }

    public List<Place> Places = new List<Place>();
    [Tooltip("Seconds to fade a bed in when its place appears.")]
    public float FadeIn = 2f;
    [Tooltip("Seconds to fade a bed out when its place goes (screen changes swap under a 0.6 s black cover).")]
    public float FadeOut = 0.8f;

    void Start()
    {
        var audio = View.Instance != null ? View.Instance.AudioHandler : null;
        foreach (var place in Places)
        {
            if (place.Clip == null)
                continue;
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = place.Clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.outputAudioMixerGroup = audio != null ? audio.AmbienceGroup : null;
            place.Source = source;
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        foreach (var place in Places)
        {
            if (place.Source == null)
                continue;
            bool showing = IsShowing(place);
            float duration = Mathf.Max(0.01f, showing ? FadeIn : FadeOut);
            place.Level = Mathf.MoveTowards(place.Level, showing ? 1f : 0f, dt / duration);

            if (place.Level > 0f && !place.Source.isPlaying)
            {
                // Each visit starts somewhere new in the loop, so coming back doesn't sound like a replay
                place.Source.time = UnityEngine.Random.Range(0f, place.Clip.length * 0.9f);
                place.Source.Play();
            }
            else if (place.Level <= 0f && place.Source.isPlaying)
            {
                place.Source.Stop();
            }

            // Equal-power curve, so two beds crossfading don't dip in the middle
            place.Source.volume = place.Volume * Mathf.Sin(place.Level * Mathf.PI * 0.5f);
        }
    }

    static bool IsShowing(Place place)
    {
        if (place.Cameras == null)
            return false;
        foreach (var camera in place.Cameras)
            if (camera != null && camera.isActiveAndEnabled)
                return true;
        return false;
    }

    void OnDisable()
    {
        foreach (var place in Places)
        {
            if (place.Source != null)
                place.Source.Stop();
            place.Level = 0f;
        }
    }
}
