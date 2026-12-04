using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// How painted strokes fly when a god answers a ritual or a painted spell lands (Docs/StyleGuide.md "Effects (VFX)").
/// One shared vocabulary: rituals pick theirs on RitualTheme.PaintMotion, spells in SpellCues (PaintedCastVfx).
/// Values are serialized as ints on the ritual themes: only ever append.
/// </summary>
public enum PaintMotion
{
    [Tooltip("Flecks flung out all round.")] Burst,
    [Tooltip("Crests sweeping across the target from one side, throwing up foam (Poseidon).")] Wave,
    [Tooltip("Long rays chained outward (Apollo).")] Rays,
    [Tooltip("A fast fan of sparks thrown upward, a second spray after it (Hephaestus).")] Sparks,
    [Tooltip("A small burst, then embers rising slowly round the target (Hestia).")] Embers,
    [Tooltip("A cone of paint sprayed from the caster through the target, spattering beyond it (Ares).")] Spray,
    [Tooltip("Strokes drifting out and down slowly, like falling petals (Aphrodite).")] Petals,
    [Tooltip("Heavy drips running down while ash rises slowly (Hades).")] Ash,
    [Tooltip("Two arms of strokes winding outward (Dionysus, the Muse, the Old Ones).")] Spiral,
    [Tooltip("Fast streaks dashing across the target, all one way (Hermes).")] Dash,
    [Tooltip("Rows of strokes opening upward like a peacock's tail (Hera).")] Fan,
    [Tooltip("Two branches of leaves painted up either side, a wreath (Athena).")] Laurel,
    [Tooltip("Stalks growing up from below the target (Demeter).")] Sprout,
    [Tooltip("A ring of strokes painted round the target, closing like a shield.")] Ward,
    [Tooltip("One curved cut across the target, flecks thrown off it.")] Slash,
}

/// <summary>
/// Plays one PaintMotion: queues its strokes (many staggered over a fraction of a second) and paints them with a
/// StrokeProjectileView of one stroke set, facing the camera. Removes itself once every stroke is painted; the painter
/// removes itself once they've wiped away. View code only.
/// </summary>
public class PaintMotionRun : MonoBehaviour
{
    struct QueuedStroke
    {
        public float Time;
        public Vector3 Position, Direction;
        public float Scale, Paint, Hold, Wipe, Drift;
    }

    readonly List<QueuedStroke> queued = new List<QueuedStroke>();
    string folder;
    StrokeProjectileView painter;
    float elapsed;

    // Frame: the origin, the camera's axes on screen, the reach, and how the strokes are sized and timed
    Vector3 origin, right, up, forward, travel, burstAxis;
    float radius, count, size, strokeScale, linger, pace;

    /// <summary>
    /// Plays a motion at `origin` (world; lift it toward the camera first if a raised card could hide it).
    /// radius: the reach in world units (a board card is ~6.6 wide). count multiplies the number of strokes, size the
    /// size of every stroke, strokeScale only the placed (non-burst) strokes; linger adds hold time (standard pace);
    /// pace stretches every time (a god's 0.75 is quicker). travel: the way the spell or ritual travelled (Spray follows
    /// it). burstAxis: the burst's bias (default the camera's up).
    /// </summary>
    public static PaintMotionRun Play(PaintMotion motion, string strokeFolder, Vector3 origin, float radius, float count = 1f,
        float size = 1f, float strokeScale = 1f, float linger = 0f, float pace = 1f, Vector3 travel = default, Vector3 burstAxis = default)
    {
        GameObject go = new GameObject("PaintMotion " + motion);
        PaintMotionRun run = go.AddComponent<PaintMotionRun>();
        Camera cam = Camera.main;
        run.folder = strokeFolder;
        run.origin = origin;
        run.right = cam != null ? cam.transform.right : Vector3.right;
        run.up = cam != null ? cam.transform.up : Vector3.up;
        run.forward = cam != null ? cam.transform.forward : Vector3.forward;
        run.travel = travel;
        run.burstAxis = burstAxis.sqrMagnitude > 0.0001f ? burstAxis : run.up;
        run.radius = radius;
        run.count = count;
        run.size = size;
        run.strokeScale = strokeScale;
        run.linger = linger;
        run.pace = Mathf.Max(0.05f, pace);
        run.Queue(motion);
        run.Flush();
        return run;
    }

    StrokeProjectileView Painter()
    {
        if (painter == null)
            painter = StrokeProjectileView.Create(folder, false);
        return painter;
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        Flush();
    }

    // Paints every stroke whose time has come; removes the run once none are left
    void Flush()
    {
        for (int i = queued.Count - 1; i >= 0; i--)
        {
            QueuedStroke s = queued[i];
            if (elapsed < s.Time)
                continue;
            queued.RemoveAt(i);
            StrokeProjectileView strokePainter = Painter();
            if (strokePainter != null)
                strokePainter.Paint(s.Position, s.Direction, s.Scale, s.Paint, s.Hold, s.Wipe, s.Drift);
        }
        if (queued.Count == 0)
            Destroy(gameObject);
    }

    int Count(int full) => Mathf.Max(3, Mathf.RoundToInt(full * count));
    Vector3 Turn(Vector3 v, float degrees) => Quaternion.AngleAxis(degrees, forward) * v;
    Vector3 OnScreen(float x, float y) => right * (x * radius) + up * (y * radius);
    static float Rand(float a, float b) => UnityEngine.Random.Range(a, b);

    void BurstFlecks(int n, float strokeSize, float spread, float drift)
    {
        StrokeProjectileView strokePainter = Painter();
        if (strokePainter != null)
            strokePainter.Burst(origin, burstAxis, n, strokeSize * size, spread, drift);
    }

    // One stroke of the motion, `delay` seconds (standard pace) from now, at `offset` from the origin. Scale and drift
    // are in the stroke painter's card-relative units.
    void QueueStroke(float delay, Vector3 offset, Vector3 direction, float strokeSize, float paint, float hold, float wipe, float drift)
    {
        queued.Add(new QueuedStroke
        {
            Time = elapsed + delay * pace,
            Position = origin + offset,
            Direction = direction,
            Scale = strokeSize * size * strokeScale,
            Paint = paint * pace,
            Hold = (hold + linger) * pace,
            Wipe = wipe * pace,
            Drift = drift / pace,
        });
    }

    void Queue(PaintMotion motion)
    {
        float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;

        switch (motion)
        {
            case PaintMotion.Wave:
                // Three crests sweep across from one side, rising at the front and curling over, then foam thrown up
                for (int c = 0; c < 3; c++)
                {
                    int n = Count(9);
                    for (int j = 0; j < n; j++)
                    {
                        float u = j / (float)(n - 1);
                        float a = Mathf.Lerp(55f, -35f, u) * Mathf.Deg2Rad;
                        Vector3 dir = right * (side * Mathf.Cos(a)) + up * Mathf.Sin(a);
                        Vector3 at = OnScreen(side * Mathf.Lerp(-1.1f, 1.1f, u), (c - 1) * 0.28f + Mathf.Sin(u * Mathf.PI) * 0.12f);
                        QueueStroke(c * 0.06f + u * 0.16f, at, dir, Rand(0.6f, 0.9f), 0.05f, 0.12f, 0.35f, 5f);
                    }
                }
                for (int i = 0; i < Count(9); i++)
                    QueueStroke(Rand(0.1f, 0.32f), OnScreen(Rand(-0.9f, 0.9f), Rand(0.25f, 0.45f)), Turn(up, Rand(-30f, 30f)),
                        Rand(0.3f, 0.45f), 0.05f, 0.1f, 0.35f, Rand(3f, 5f));
                break;

            case PaintMotion.Rays:
                // Long rays: each a chain of strokes painted outward, thinning toward its end
                for (int i = 0, n = Count(12); i < n; i++)
                {
                    Vector3 dir = Turn(up, i * 360f / n + Rand(-6f, 6f));
                    for (int k = 0; k < 4; k++)
                        QueueStroke(k * 0.035f, dir * (radius * (0.25f + 0.3f * k)), dir, 0.9f - 0.15f * k, 0.04f, 0.1f, 0.35f, 3f);
                }
                break;

            case PaintMotion.Sparks:
                // A fast fan of sparks thrown up off the anvil, then a smaller, wider spray
                for (int i = 0; i < Count(28); i++)
                {
                    Vector3 dir = Turn(up, Rand(-60f, 60f));
                    QueueStroke(Rand(0f, 0.1f), OnScreen(Rand(-0.2f, 0.2f), 0.25f) + dir * (radius * Rand(0.05f, 0.25f)), dir,
                        Rand(0.3f, 0.55f), 0.03f, 0.05f, 0.25f, Rand(12f, 20f));
                }
                for (int i = 0; i < Count(10); i++)
                {
                    Vector3 dir = Turn(up, Rand(-80f, 80f));
                    QueueStroke(Rand(0.12f, 0.22f), OnScreen(0f, 0.2f) + dir * (radius * 0.15f), dir, Rand(0.25f, 0.4f), 0.03f, 0.05f, 0.25f, Rand(7f, 11f));
                }
                break;

            case PaintMotion.Embers:
                // The hearth flares, then embers rise slowly all round the target
                BurstFlecks(Count(8), 1.6f, 2.4f, 4f);
                for (int i = 0; i < Count(26); i++)
                    QueueStroke(Rand(0f, 0.6f), OnScreen(Rand(-0.8f, 0.8f), Rand(-0.6f, 0.2f)), Turn(up, Rand(-20f, 20f)),
                        Rand(0.3f, 0.55f), 0.08f, 0.25f, 0.4f, Rand(3.5f, 6f));
                break;

            case PaintMotion.Spray:
            {
                // A cone of blood sprayed from the caster's side through the target, spattering beyond it
                Vector3 dirS = Vector3.ProjectOnPlane(travel, forward);
                dirS = dirS.sqrMagnitude > 0.01f ? dirS.normalized : -up;
                Vector3 across = Vector3.Cross(dirS, forward).normalized;
                for (int i = 0; i < Count(26); i++)
                {
                    Vector3 dir = Turn(dirS, Rand(-24f, 24f));
                    QueueStroke(Rand(0f, 0.07f), -dirS * (radius * Rand(0.4f, 0.8f)) + across * (radius * Rand(-0.15f, 0.15f)), dir,
                        Rand(0.6f, 1f), 0.03f, 0.08f, 0.3f, Rand(14f, 22f));
                }
                for (int i = 0; i < Count(12); i++)
                    QueueStroke(Rand(0.08f, 0.18f), dirS * (radius * Rand(0.6f, 1.3f)) + across * (radius * Rand(-0.5f, 0.5f)),
                        Turn(dirS, Rand(-70f, 70f)), Rand(0.35f, 0.6f), 0.03f, 0.25f, 0.35f, 2f);
                break;
            }

            case PaintMotion.Petals:
                // Strokes drift out and fall slowly, turned every way like petals
                for (int i = 0; i < Count(18); i++)
                {
                    Vector3 outward = Turn(up, Rand(0f, 360f));
                    QueueStroke(Rand(0f, 0.35f), outward * (radius * Rand(0.1f, 0.4f)), (outward - up * 0.6f).normalized,
                        Rand(0.35f, 0.6f), 0.07f, 0.35f, 0.45f, Rand(2f, 4f));
                }
                break;

            case PaintMotion.Ash:
                // Heavy drips run down off the origin while ash rises slowly from it
                for (int i = 0; i < Count(9); i++)
                    QueueStroke(Rand(0f, 0.15f), OnScreen(Rand(-0.4f, 0.4f), Rand(-0.6f, -0.4f)), Turn(-up, Rand(-6f, 6f)),
                        Rand(0.6f, 0.9f), 0.1f, 0.35f, 0.5f, Rand(3f, 5f));
                for (int i = 0; i < Count(14); i++)
                    QueueStroke(Rand(0.1f, 0.9f), OnScreen(Rand(-0.5f, 0.5f), Rand(-0.4f, 0.4f)), Turn(up, Rand(-35f, 35f)),
                        Rand(0.25f, 0.4f), 0.08f, 0.3f, 0.5f, Rand(1.2f, 2.2f));
                break;

            case PaintMotion.Spiral:
                // Two arms winding outward from the origin, each stroke along the arm
                for (int i = 0, n = Count(22); i < n; i++)
                {
                    int k = i / 2;
                    Vector3 outward = Turn(up, (i % 2) * 180f + k * 38f * side);
                    Vector3 tangent = Turn(outward, -90f * side);
                    QueueStroke(k * 0.025f, outward * (radius * (0.12f + 0.07f * k)), tangent, Rand(0.5f, 0.75f), 0.04f, 0.1f, 0.35f, 3.5f);
                }
                break;

            case PaintMotion.Dash:
                // Fast streaks dashing across the target, all the same way
                for (int i = 0; i < Count(20); i++)
                    QueueStroke(Rand(0f, 0.14f), OnScreen(-side * Rand(0.3f, 1f), Rand(-0.6f, 0.6f)), Turn(right * side, Rand(-5f, 5f)),
                        Rand(0.6f, 1f), 0.025f, 0.08f, 0.25f, Rand(16f, 24f));
                break;

            case PaintMotion.Fan:
                // Rows of strokes opening upward like a peacock's tail, the middle first
                for (int r = 0; r < 3; r++)
                {
                    int n = Count(9);
                    for (int j = 0; j < n; j++)
                    {
                        float a = Mathf.Lerp(-75f, 75f, j / (float)(n - 1));
                        Vector3 dir = Turn(up, a);
                        QueueStroke(r * 0.05f + Mathf.Abs(a) / 75f * 0.06f, dir * (radius * (0.3f + 0.22f * r)) - up * (radius * 0.15f),
                            dir, 0.55f + 0.12f * r, 0.05f, 0.2f, 0.4f, 1.2f);
                    }
                }
                break;

            case PaintMotion.Laurel:
                // Two branches painted up either side of the origin, leaves turned out and in along them: a wreath
                for (int s = -1; s <= 1; s += 2)
                {
                    int n = Count(10);
                    for (int j = 0; j < n; j++)
                    {
                        float u = j / (float)(n - 1);
                        float a = Mathf.Lerp(-100f, 75f, u) * Mathf.Deg2Rad;
                        Vector3 at = (right * (s * Mathf.Cos(a)) + up * Mathf.Sin(a)) * (radius * 0.62f);
                        Vector3 along = right * (-s * Mathf.Sin(a)) + up * Mathf.Cos(a);
                        QueueStroke(u * 0.18f, at, Turn(along, (j % 2 == 0 ? 35f : -35f) * s), Rand(0.5f, 0.7f), 0.05f, 0.25f, 0.4f, 0.6f);
                    }
                }
                break;

            case PaintMotion.Sprout:
                // Stalks growing up from below the target, each painted from the root
                for (int i = 0, n = Count(6); i < n; i++)
                {
                    float x = Mathf.Lerp(-0.7f, 0.7f, n > 1 ? i / (float)(n - 1) : 0.5f) + Rand(-0.06f, 0.06f);
                    float start = Rand(0f, 0.08f);
                    for (int k = 0; k < 4; k++)
                        QueueStroke(start + k * 0.04f, OnScreen(x + x * 0.08f * k, -0.55f + 0.22f * k), Turn(up, -x * 14f + Rand(-8f, 8f)),
                            0.7f - 0.1f * k, 0.05f, 0.25f, 0.4f, 1f);
                }
                break;

            case PaintMotion.Ward:
                // A ring of strokes painted round the target, each along the ring, closing like a shield
                for (int i = 0, n = Count(14); i < n; i++)
                {
                    Vector3 outward = Turn(up, i * 360f / n * side);
                    QueueStroke(i * 0.018f, outward * (radius * 0.72f), Turn(outward, -90f * side), Rand(0.55f, 0.75f), 0.04f, 0.3f, 0.4f, 0.4f);
                }
                break;

            case PaintMotion.Slash:
            {
                // One curved cut across the target, high on one side to low on the other, thickest in the middle,
                // with flecks thrown off it
                Vector3 cut = (right * (1.3f * side) - up).normalized;
                Vector3 across = Turn(cut, 90f);
                for (int i = 0, n = Count(12); i < n; i++)
                {
                    float u = i / (float)(n - 1);
                    float bow = Mathf.Sin(u * Mathf.PI);
                    Vector3 at = cut * (radius * Mathf.Lerp(-0.95f, 0.95f, u)) + across * (radius * 0.18f * bow);
                    QueueStroke(u * 0.08f, at, Turn(cut, Mathf.Lerp(-20f, 20f, u)), 0.45f + 0.5f * bow, 0.02f, 0.12f, 0.3f, 3f);
                }
                for (int i = 0; i < Count(6); i++)
                {
                    Vector3 dir = Turn(across, Rand(-40f, 40f) + (i % 2 == 0 ? 0f : 180f));
                    QueueStroke(Rand(0.04f, 0.12f), cut * (radius * Rand(-0.3f, 0.3f)), dir, Rand(0.25f, 0.4f), 0.03f, 0.08f, 0.3f, Rand(4f, 7f));
                }
                break;
            }

            default:
                // Flecks flung wide off the origin
                BurstFlecks(Count(16), 2.2f, 3.2f, 6f);
                break;
        }
    }
}
