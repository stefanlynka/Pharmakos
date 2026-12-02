using System;
using UnityEngine;

/// <summary>
/// Brickwall limiter on the final mix (after GameMixer and the sliders), on the AudioListener of the always-active "Audio Listener" object in GameScene.
/// Unity's mixer has no true limiter (its Compressor let four stacked Bumps through at +10.7 dBFS), so this keeps
/// the output's sample peaks at or under <see cref="CeilingDb"/> without touching anything quieter.
///
/// How: it looks ahead <see cref="LookaheadMs"/> (the output is delayed by that much). For every frame it works out the
/// gain that would keep that frame under the ceiling, holds the lowest such gain over the lookahead window, then
/// averages over the same window, so the gain is already down when the peak arrives and never steps (no clicks).
/// It recovers over <see cref="ReleaseMs"/>. Below the ceiling the gain is exactly 1.
/// </summary>
[RequireComponent(typeof(AudioListener))]
public class MasterLimiter : MonoBehaviour
{
    [Tooltip("Output peaks are held at or under this (dBFS).")]
    [Range(-6f, 0f)] public float CeilingDb = -1f;
    [Tooltip("How far ahead peaks are seen, and the latency the limiter adds. Read when play starts.")]
    [Range(0.5f, 5f)] public float LookaheadMs = 1.5f;
    [Tooltip("How quickly the gain comes back up after a peak.")]
    [Range(10f, 500f)] public float ReleaseMs = 100f;
    [Tooltip("Turn the limiter off (for A/B listening).")]
    public bool Bypass;

    const int MaxChannels = 8;

    // Read on the audio thread; written on the main thread.
    volatile float ceiling = 0.891f;
    volatile float releaseCoef = 0.0002f;
    volatile bool bypass;
    int sampleRate;

    int lookahead;          // frames
    float[] delayLine;      // lookahead frames x MaxChannels, interleaved
    int delayPos;
    float[] required;       // the per-frame gain needed, last lookahead + 1 frames
    int requiredPos;
    float[] held;           // the held minimum, last lookahead frames (averaged)
    int heldPos;
    double heldSum;
    float envelope = 1f;

    // Stats for the loudness meter (dev) and anyone curious.
    static float currentReduction = 1f;  // lowest gain in the last buffer
    static float worstReduction = 1f;    // lowest gain since ResetStats
    public static float CurrentReductionDb => ToDb(currentReduction);
    public static float WorstReductionDb => ToDb(worstReduction);
    public static bool IsActive { get; private set; }
    public static void ResetStats() { worstReduction = 1f; }

    void Awake()
    {
        sampleRate = AudioSettings.outputSampleRate;
        lookahead = Mathf.Max(1, Mathf.RoundToInt(LookaheadMs * 0.001f * sampleRate));
        delayLine = new float[lookahead * MaxChannels];
        required = new float[lookahead + 1];
        held = new float[lookahead];
        for (int i = 0; i < required.Length; i++) required[i] = 1f;
        for (int i = 0; i < held.Length; i++) held[i] = 1f;
        heldSum = lookahead;
        ApplySettings();
    }

    void OnEnable() => IsActive = true;
    void OnDisable() => IsActive = false;

    void Update() => ApplySettings();

    void OnValidate()
    {
        if (Application.isPlaying && delayLine != null)
            ApplySettings();
    }

    void ApplySettings()
    {
        ceiling = Mathf.Pow(10f, CeilingDb / 20f);
        int fs = sampleRate > 0 ? sampleRate : AudioSettings.outputSampleRate;
        releaseCoef = 1f - Mathf.Exp(-1f / Mathf.Max(1f, ReleaseMs * 0.001f * fs));
        bypass = Bypass;
    }

    // Audio thread.
    void OnAudioFilterRead(float[] data, int channels)
    {
        if (delayLine == null || bypass || channels > MaxChannels)
        {
            currentReduction = 1f;
            return;
        }

        float ceil = ceiling;
        float rel = releaseCoef;
        float lowest = 1f;
        int frames = data.Length / channels;

        for (int f = 0; f < frames; f++)
        {
            int o = f * channels;

            // The gain this frame needs.
            float peak = 0f;
            for (int c = 0; c < channels; c++)
            {
                float a = Math.Abs(data[o + c]);
                if (a > peak) peak = a;
            }
            float need = peak > ceil ? ceil / peak : 1f;

            // Hold the lowest need over the lookahead window (it covers every frame still in the delay line)...
            required[requiredPos] = need;
            requiredPos = (requiredPos + 1) % required.Length;
            float min = 1f;
            for (int i = 0; i < required.Length; i++)
                if (required[i] < min) min = required[i];

            // ...then average the held values over the window, so the gain ramps instead of stepping.
            heldSum += min - held[heldPos];
            held[heldPos] = min;
            heldPos = (heldPos + 1) % held.Length;
            float target = (float)(heldSum / held.Length);

            // Down at once (already smooth), back up slowly. Never above target, so never above the ceiling.
            envelope = target < envelope ? target : envelope + (target - envelope) * rel;
            if (envelope < lowest) lowest = envelope;

            // Output the frame from lookahead ago at this gain; store the new one.
            int d = delayPos * MaxChannels;
            for (int c = 0; c < channels; c++)
            {
                float x = data[o + c];
                data[o + c] = delayLine[d + c] * envelope;
                delayLine[d + c] = x;
            }
            delayPos = (delayPos + 1) % lookahead;
        }

        // Keep the float sum honest over long sessions.
        double sum = 0;
        for (int i = 0; i < held.Length; i++) sum += held[i];
        heldSum = sum;

        currentReduction = lowest;
        if (lowest < worstReduction) worstReduction = lowest;
    }

    static float ToDb(float gain) => 20f * Mathf.Log10(Mathf.Max(gain, 1e-6f));
}
