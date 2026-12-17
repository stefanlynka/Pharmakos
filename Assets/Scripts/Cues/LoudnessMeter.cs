#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dev-only loudness meter for the game's final output (after the mixer), per ITU-R BS.1770 / EBU R128:
/// K-weighted momentary (400 ms), short-term (3 s) and gated integrated loudness in LUFS, plus sample peak.
/// F11 toggles it (Controller.HandleDevHotkeys); every time it's shown the integrated reading restarts.
/// It sits on the active AudioListener and reads the mix in OnAudioFilterRead, so it measures exactly what the
/// player hears at the current sliders. Compiled out of release builds.
/// </summary>
public class LoudnessMeter : MonoBehaviour
{
    public const float TargetLufs = -20f;

    static LoudnessMeter instance;

    // K-weighting: high shelf then high pass, coefficients for the output sample rate.
    double sb0, sb1, sb2, sa1, sa2;
    double hb0, hb1, hb2, ha1, ha2;
    double[] x1 = new double[8], x2 = new double[8], y1 = new double[8], y2 = new double[8];
    double[] z1 = new double[8], z2 = new double[8], w1 = new double[8], w2 = new double[8];

    int framesPerSubBlock;
    int subBlockFrames;
    double subBlockEnergy;
    float subBlockPeak;

    readonly object gate = new object();
    // 100 ms sub-blocks (energy = sum over channels of the mean square, K-weighted) and their sample peaks.
    readonly List<double> subBlocks = new List<double>();
    readonly List<float> subPeaks = new List<float>();
    // Overlapping 400 ms blocks (75% overlap) for the integrated measurement.
    readonly List<double> gatingBlocks = new List<double>();
    float sessionPeak;

    float shownAt;
    float nextIntegrate;
    double cachedIntegrated = double.NegativeInfinity;
    GUIStyle style;

    /// <summary>Shows the meter (on the active listener) or hides it.</summary>
    public static void Toggle()
    {
        if (instance != null)
        {
            Destroy(instance);
            instance = null;
            return;
        }

        AudioListener listener = FindListener();
        if (listener == null)
        {
            Debug.LogWarning("LoudnessMeter: no active AudioListener");
            return;
        }
        instance = listener.gameObject.AddComponent<LoudnessMeter>();
    }

    public static bool IsShown => instance != null;

    /// <summary>Starts the readings over (integrated, peaks, limiter max) without hiding the meter.</summary>
    public static void Restart()
    {
        if (instance == null)
            return;
        lock (instance.gate)
        {
            instance.subBlocks.Clear();
            instance.subPeaks.Clear();
            instance.gatingBlocks.Clear();
            instance.sessionPeak = 0;
            instance.cachedIntegrated = double.NegativeInfinity;
            instance.nextIntegrate = 0;
        }
        instance.shownAt = Time.unscaledTime;
        MasterLimiter.ResetStats();
    }

    /// <summary>The integrated reading, if the meter is open and has measured at least minSeconds.</summary>
    public static bool TryGetIntegrated(out double lufs, float minSeconds)
    {
        lufs = double.NegativeInfinity;
        if (instance == null)
            return false;
        instance.Read(out _, out _, out double integrated, out float seconds, out _, out _);
        lufs = integrated;
        return seconds >= minSeconds && !double.IsNegativeInfinity(integrated);
    }

    /// <summary>Current readings, for checking from code (MCP execute_code): momentary, short-term, integrated LUFS,
    /// seconds measured, peak over the last 3 s and over the session (dBFS).</summary>
    public static string Snapshot()
    {
        if (instance == null)
            return "LoudnessMeter is off (F11)";
        instance.Read(out double m, out double s, out double i, out float seconds, out float peak3, out float peakAll);
        return string.Format("M {0} S {1} I {2} LUFS over {3:F0} s, peak {4} (max {5}) dBFS, limiter {6} (max {7}) dB",
            Fmt(m), Fmt(s), Fmt(i), seconds, Fmt(peak3), Fmt(peakAll),
            Fmt(MasterLimiter.CurrentReductionDb), Fmt(MasterLimiter.WorstReductionDb));
    }

    static AudioListener FindListener()
    {
        foreach (AudioListener l in FindObjectsOfType<AudioListener>())
            if (l.isActiveAndEnabled)
                return l;
        return null;
    }

    void Awake()
    {
        double fs = AudioSettings.outputSampleRate;

        double f0 = 1681.974450955533, gain = 3.999843853973347, q = 0.7071752369554196;
        double k = Math.Tan(Math.PI * f0 / fs);
        double vh = Math.Pow(10, gain / 20), vb = Math.Pow(vh, 0.4996667741545416);
        double a0 = 1 + k / q + k * k;
        sb0 = (vh + vb * k / q + k * k) / a0;
        sb1 = 2 * (k * k - vh) / a0;
        sb2 = (vh - vb * k / q + k * k) / a0;
        sa1 = 2 * (k * k - 1) / a0;
        sa2 = (1 - k / q + k * k) / a0;

        double f1 = 38.13547087602444, q1 = 0.5003270373238773;
        double k1 = Math.Tan(Math.PI * f1 / fs);
        double c0 = 1 + k1 / q1 + k1 * k1;
        hb0 = 1; hb1 = -2; hb2 = 1;
        ha1 = 2 * (k1 * k1 - 1) / c0;
        ha2 = (1 - k1 / q1 + k1 * k1) / c0;

        framesPerSubBlock = Mathf.Max(1, (int)(fs / 10));
        shownAt = Time.unscaledTime;
        MasterLimiter.ResetStats();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    // Audio thread.
    void OnAudioFilterRead(float[] data, int channels)
    {
        int ch = Mathf.Min(channels, 8);
        int frames = data.Length / channels;
        for (int f = 0; f < frames; f++)
        {
            double frameEnergy = 0;
            for (int c = 0; c < ch; c++)
            {
                double x = data[f * channels + c];
                float abs = (float)Math.Abs(x);
                if (abs > subBlockPeak) subBlockPeak = abs;

                double y = sb0 * x + sb1 * x1[c] + sb2 * x2[c] - sa1 * y1[c] - sa2 * y2[c];
                x2[c] = x1[c]; x1[c] = x; y2[c] = y1[c]; y1[c] = y;
                double z = hb0 * y + hb1 * z1[c] + hb2 * z2[c] - ha1 * w1[c] - ha2 * w2[c];
                z2[c] = z1[c]; z1[c] = y; w2[c] = w1[c]; w1[c] = z;
                frameEnergy += z * z;
            }
            subBlockEnergy += frameEnergy;

            if (++subBlockFrames >= framesPerSubBlock)
            {
                CloseSubBlock();
            }
        }
    }

    void CloseSubBlock()
    {
        double energy = subBlockEnergy / subBlockFrames;
        float peak = subBlockPeak;
        subBlockEnergy = 0;
        subBlockFrames = 0;
        subBlockPeak = 0;

        lock (gate)
        {
            subBlocks.Add(energy);
            subPeaks.Add(peak);
            if (peak > sessionPeak) sessionPeak = peak;
            int n = subBlocks.Count;
            if (n >= 4)
                gatingBlocks.Add((subBlocks[n - 1] + subBlocks[n - 2] + subBlocks[n - 3] + subBlocks[n - 4]) / 4);
            // Momentary and short-term only need the last 3 s.
            if (n > 60)
            {
                subBlocks.RemoveRange(0, n - 30);
                subPeaks.RemoveRange(0, subPeaks.Count - 30);
            }
        }
    }

    void Read(out double momentary, out double shortTerm, out double integrated, out float seconds, out float peak3, out float peakAll)
    {
        lock (gate)
        {
            momentary = Loudness(Mean(subBlocks, 4));
            shortTerm = Loudness(Mean(subBlocks, 30));
            float p = 0;
            for (int i = 0; i < subPeaks.Count; i++) p = Mathf.Max(p, subPeaks[i]);
            peak3 = Decibels(p);
            peakAll = Decibels(sessionPeak);
            seconds = gatingBlocks.Count / 10f;

            if (Time.unscaledTime >= nextIntegrate)
            {
                cachedIntegrated = Integrate(gatingBlocks);
                nextIntegrate = Time.unscaledTime + 0.5f;
            }
            integrated = cachedIntegrated;
        }
    }

    static double Mean(List<double> blocks, int last)
    {
        int n = Math.Min(last, blocks.Count);
        if (n == 0) return 0;
        double sum = 0;
        for (int i = blocks.Count - n; i < blocks.Count; i++) sum += blocks[i];
        return sum / n;
    }

    // BS.1770 gating: drop blocks under -70 LUFS, then blocks more than 10 LU under the mean of the rest.
    static double Integrate(List<double> blocks)
    {
        double absGate = Energy(-70);
        double sum = 0; int count = 0;
        for (int i = 0; i < blocks.Count; i++)
            if (blocks[i] > absGate) { sum += blocks[i]; count++; }
        if (count == 0) return double.NegativeInfinity;

        double relGate = Energy(Loudness(sum / count) - 10);
        sum = 0; count = 0;
        for (int i = 0; i < blocks.Count; i++)
            if (blocks[i] > absGate && blocks[i] > relGate) { sum += blocks[i]; count++; }
        return count == 0 ? double.NegativeInfinity : Loudness(sum / count);
    }

    static double Loudness(double energy) => energy <= 0 ? double.NegativeInfinity : -0.691 + 10 * Math.Log10(energy);
    static double Energy(double lufs) => Math.Pow(10, (lufs + 0.691) / 10);
    static float Decibels(float amplitude) => amplitude <= 0 ? float.NegativeInfinity : 20f * Mathf.Log10(amplitude);
    static string Fmt(double v) => double.IsNegativeInfinity(v) || v < -99 ? "  -inf" : v.ToString("F1").PadLeft(6);

    void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.UpperLeft,
                fontSize = 15,
                richText = true,
                padding = new RectOffset(10, 10, 8, 8),
            };
            style.normal.textColor = Color.white;
        }

        Read(out double m, out double s, out double i, out float seconds, out float peak3, out float peakAll);
        string integratedColour = double.IsNegativeInfinity(i) ? "white"
            : Math.Abs(i - TargetLufs) <= 2 ? "#8fd18f" : "#e8c070";
        // The limiter holds peaks at its ceiling (-1 dBFS), so red means something got past it.
        string peakColour = peakAll > -0.9f ? "#ff7070" : "white";
        string limiter = MasterLimiter.IsActive
            ? "limiter " + Fmt(MasterLimiter.CurrentReductionDb) + " dB   max " + Fmt(MasterLimiter.WorstReductionDb)
            : "limiter off";

        AudioHandler audio = View.Instance != null ? View.Instance.AudioHandler : null;
        string sliders = audio != null
            ? string.Format("sliders  music {0:F2}  sfx {1:F2}", audio.MusicSlider.value, audio.SoundEffectSlider.value)
            : "";

        string text =
            "<b>Loudness (LUFS)</b>   target about " + TargetLufs.ToString("F0") + "\n" +
            "momentary  " + Fmt(m) + "\n" +
            "short-term " + Fmt(s) + "\n" +
            "<color=" + integratedColour + ">integrated " + Fmt(i) + "</color>   over " + FormatTime(seconds) + "\n" +
            "<color=" + peakColour + ">peak " + Fmt(peak3) + " dBFS   max " + Fmt(peakAll) + "</color>\n" +
            limiter + "\n" +
            sliders + "\n" +
            "<size=12>F11 twice restarts the reading</size>";
        if (audio != null)
            text += "\n\n" + audio.DevTuningLabel();

        // Laid out at 1080p and scaled with the screen, so it reads the same at 4K.
        float scale = Mathf.Max(1f, UnityEngine.Screen.height / 1080f);
        Matrix4x4 matrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = 320;
        float height = style.CalcHeight(new GUIContent(text), width);
        GUI.Box(new Rect(UnityEngine.Screen.width / scale - width - 10, 10, width, height), text, style);
        GUI.matrix = matrix;
    }

    static string FormatTime(float seconds)
    {
        int s = Mathf.FloorToInt(seconds);
        return (s / 60) + ":" + (s % 60).ToString("00");
    }
}
#endif
