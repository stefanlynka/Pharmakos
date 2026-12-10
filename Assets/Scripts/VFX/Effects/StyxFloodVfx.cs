using System;
using UnityEngine;

/// <summary>
/// The River Styx flood: a great wave sweeps across the anchor's area, drowns it completely for HoldDuration, then
/// drains away the way it came. Built from layered BrushStrokeFlurryVfx flurries, each in its own sorting range:
///   Body    dense deep-water strokes (Abyss) that paint in behind the front and stay until the drain reaches them,
///           so the area is solidly covered, not a flicker of replaced strokes;
///   Surface short-lived Sea strokes drifting over the body, so the water keeps moving while it holds;
///   Crest   a band of foam (Foam) riding the wave's front, with spray flung ahead of it;
///   Lace    foam along the trailing edge as the water drains.
/// Everything is in the anchor's local XY plane (in front of its -Z face). Times are seconds from Play.
/// </summary>
public class StyxFloodVfx : VfxEffect
{
    public const string BodySet = "Images/Particles/Abyss";
    public const string SurfaceSet = "Images/Particles/Sea";
    public const string FoamSet = "Images/Particles/Foam";
    const string MaterialPath = "VFX/Materials/BrushStroke";

    // The flooded area in the anchor's local space, and the body's coverage cell width (a stroke's height is about
    // half its length, so body cells are BodyCellAspect as tall as they are wide)
    public Vector2 AreaCenter;
    public Vector2 AreaSize = new Vector2(10f, 6f);
    public float CellSize = 1f;
    public float BodyCellAspect = 0.45f;
    // Scale that makes one stroke sprite CellSize long
    public float CellScale = 1f;
    // Body stroke length in cells, and strokes per body cell
    public float StrokeCells = 2f;
    public int BodyStrokesPerCell = 3;

    // The direction the water runs (the anchor's local XY), how long the wave takes to cross, and how long it takes to drain
    public Vector2 Direction = Vector2.left;
    public float SweepIn = 1f;
    public float SweepOut = 1.3f;
    // Seconds the whole area stays under water before the drain starts
    public float HoldDuration = 2.2f;
    // Ragged, leaning fronts (fractions of the area; see BrushStrokeFlurryVfx.SweepJitter / SweepLean)
    public float Jitter = 0.12f;
    public float Lean = 0.1f;
    // The body follows the crest by this much
    public float BodyDelay = 0.1f;
    public float BodyPaintIn = 0.25f;
    public float BodyWipeOut = 0.45f;

    public int SortingOrder = 10000;

    /// <summary>When the whole area is under water.</summary>
    public float CoveredAt => BodyDelay + SweepIn * (1f + (Jitter + Lean) * 0.5f) + BodyPaintIn;
    /// <summary>When the first of the water starts to drain.</summary>
    public float DrainAt => CoveredAt + HoldDuration;
    /// <summary>How long the drain front takes to cross the whole area (ragged and leaning, so longer than SweepOut).</summary>
    public float DrainDuration => SweepOut * (1f + Jitter + Lean);
    /// <summary>When the last stroke has gone.</summary>
    public float EndsAt => DrainAt + DrainDuration + BodyWipeOut + 0.25f;

    public override void Play(VfxContext context, Action onComplete)
    {
        float lengthScale = CellScale * CellSize * StrokeCells;
        float cellHeight = CellSize * BodyCellAspect;
        float drainSpeed = AreaSize.x / Mathf.Max(0.05f, SweepOut);
        float waveSpeed = AreaSize.x / Mathf.Max(0.05f, SweepIn);
        Vector2 direction = Direction.sqrMagnitude > 0f ? Direction.normalized : Vector2.left;

        // Body: holds from the front until the drain, which starts where the front started
        BrushStrokeFlurryVfx body = Layer(BodySet, SortingOrder, 6000);
        body.SweepDuration = SweepIn;
        body.SweepOutDuration = SweepOut;
        // Cells nearest the start sit up to (Jitter + Lean) / 2 before it, so the first drains right at DrainAt
        body.SweepOutDelay = DrainAt - BodyDelay + (Jitter + Lean) * 0.5f * SweepOut;
        body.HoldUntilSweepOut = true;
        body.WipeStagger = 0.2f;
        body.Duration = body.SweepOutDelay + SweepOut * (1f + Jitter + Lean);
        body.PaintInDuration = BodyPaintIn;
        body.WipeOutDuration = BodyWipeOut;
        body.CoverageCellSize = new Vector2(CellSize, cellHeight);
        body.MaxStrokesPerCell = Mathf.Max(1, BodyStrokesPerCell);
        body.PeakRate = 4000f;
        body.ScaleMin = lengthScale * 0.85f;
        body.ScaleMax = lengthScale * 1.2f;
        body.AngleJitter = 6f;
        body.LengthStretch = 1.7f;
        body.Lift = 0.5f;

        // Surface: moving water over the body, from just behind the front until just before the drain
        BrushStrokeFlurryVfx surface = Layer(SurfaceSet, SortingOrder + 6000, 3000);
        // The flood's own material, not the Sea one other effects share: its contour is tuned for strokes this large
        surface.Material = LoadMaterial(BodySet);
        surface.SweepDuration = SweepIn;
        surface.SweepOutDuration = SweepOut;
        surface.SweepOutDelay = body.SweepOutDelay - 0.3f;
        surface.Duration = surface.SweepOutDelay + SweepOut;
        surface.PaintInDuration = 0.3f;
        surface.HoldDuration = 0.45f;
        surface.WipeOutDuration = 0.5f;
        surface.CoverageCellSize = new Vector2(CellSize * 1.3f, CellSize * 0.8f);
        int surfaceCells = Cells(surface.CoverageCellSize);
        surface.PeakRate = surfaceCells * 0.7f / surface.StrokeLifetime;
        surface.ScaleMin = lengthScale * 0.6f;
        surface.ScaleMax = lengthScale * 1f;
        surface.DriftVelocity = direction * CellSize * 0.5f;
        surface.LengthStretch = 2f;
        surface.AngleJitter = 5f;
        surface.Lift = 0.6f;

        // Crest: a band of foam riding the front, carried along with it
        BrushStrokeFlurryVfx crest = Layer(FoamSet, SortingOrder + 9000, 2000);
        crest.SweepDuration = SweepIn;
        crest.SweepOutDelay = 0.18f;
        crest.Duration = SweepIn * (1f + Jitter + Lean) + crest.SweepOutDelay;
        crest.PaintInDuration = 0.08f;
        crest.HoldDuration = 0.12f;
        crest.WipeOutDuration = 0.3f;
        crest.CoverageCellSize = new Vector2(CellSize * 0.8f, CellSize * 0.5f);
        crest.PeakRate = Cells(crest.CoverageCellSize) * 3f / crest.StrokeLifetime;
        crest.ScaleMin = lengthScale * 0.7f;
        crest.ScaleMax = lengthScale * 1.15f;
        crest.DriftVelocity = direction * waveSpeed * 0.35f;
        crest.AngleJitter = 14f;
        crest.LengthStretch = 1.3f;
        crest.Lift = 0.7f;

        // Spray: small foam flecks thrown ahead of the crest and up
        BrushStrokeFlurryVfx spray = Layer(FoamSet, SortingOrder + 11000, 1000);
        spray.SweepDuration = SweepIn;
        spray.SweepOutDelay = 0.18f;
        spray.Duration = SweepIn * (1f + Jitter + Lean);
        spray.PaintInDuration = 0.06f;
        spray.HoldDuration = 0.1f;
        spray.WipeOutDuration = 0.25f;
        spray.CoverageCellSize = new Vector2(CellSize * 0.5f, CellSize * 0.5f);
        spray.PeakRate = Cells(spray.CoverageCellSize) * 1.2f / spray.StrokeLifetime;
        spray.ScaleMin = lengthScale * 0.18f;
        spray.ScaleMax = lengthScale * 0.35f;
        spray.DriftVelocity = direction * waveSpeed * 0.9f + new Vector2(0f, CellSize * 1.2f);
        spray.AngleJitter = 35f;
        spray.Lift = 0.8f;

        // Lace: foam left along the trailing edge as the water drains
        BrushStrokeFlurryVfx lace = Layer(FoamSet, SortingOrder + 12000, 1000);
        // Just ahead of the body's drain front, so the foam is left on the water as it goes
        float laceDelay = DrainAt - 0.1f;
        lace.SweepDuration = SweepOut;
        lace.SweepOutDelay = 0.3f;
        lace.Duration = SweepOut * (1f + Jitter + Lean) + lace.SweepOutDelay;
        lace.PaintInDuration = 0.1f;
        lace.HoldDuration = 0.15f;
        lace.WipeOutDuration = 0.35f;
        lace.CoverageCellSize = new Vector2(CellSize * 0.7f, CellSize * 0.5f);
        lace.PeakRate = Cells(lace.CoverageCellSize) * 1.5f / lace.StrokeLifetime;
        lace.ScaleMin = lengthScale * 0.25f;
        lace.ScaleMax = lengthScale * 0.45f;
        lace.LengthStretch = 1.6f;
        lace.DriftVelocity = direction * drainSpeed * 0.3f;
        lace.Lift = 0.7f;

        PlayLayer(crest, context, 0f);
        PlayLayer(spray, context, 0f);
        PlayLayer(body, context, BodyDelay);
        PlayLayer(surface, context, BodyDelay + 0.15f);
        PlayLayer(lace, context, laceDelay);

        QueueHold = EndsAt;
        CompleteAfterHold(onComplete);
    }

    BrushStrokeFlurryVfx Layer(string set, int sortingOrder, int sortingRange)
    {
        return new BrushStrokeFlurryVfx
        {
            SpriteFolder = set,
            Material = LoadMaterial(set),
            Anchor = Anchor,
            AreaCenter = AreaCenter,
            AreaSize = AreaSize,
            SweepDirection = Direction,
            SweepJitter = Jitter,
            SweepLean = Lean,
            // The water sprites are vertical: turned a quarter, they lie along the flow and paint/wipe with it
            StrokeAngle = 90f,
            AngleJitter = 8f,
            SortingOrder = sortingOrder,
            SortingRange = sortingRange,
            QueueHold = 0f,
        };
    }

    int Cells(Vector2 cell)
    {
        int columns = Mathf.Max(1, Mathf.RoundToInt(AreaSize.x / Mathf.Max(0.0001f, cell.x)));
        int rows = Mathf.Max(1, Mathf.RoundToInt(AreaSize.y / Mathf.Max(0.0001f, cell.y)));
        return columns * rows;
    }

    static void PlayLayer(BrushStrokeFlurryVfx layer, VfxContext context, float delay)
    {
        if (delay <= 0f)
        {
            layer.Play(context, null);
            return;
        }
        Sequence sequence = new Sequence();
        sequence.Add(new Tween(null, 0, 1, delay));
        sequence.Add(new SequenceAction(() => layer.Play(context, null)));
        sequence.Start();
    }

    // The set's living-paint material (BrushStroke<Set>), else the plain one
    static Material LoadMaterial(string set)
    {
        string name = set.Substring(set.LastIndexOf('/') + 1);
        Material material = Resources.Load<Material>(MaterialPath + name);
        return material != null ? material : BrushStrokeFlurryVfx.GetDefaultMaterial();
    }
}
