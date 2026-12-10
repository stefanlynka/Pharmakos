using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Covers an area with a flurry of painted brushstrokes (Pharmakos/BrushStrokeReveal) that paint in, hold, and wipe out.
/// Every stroke lives for the same PaintIn + Hold + WipeOut time; only the rate at which strokes are created changes,
/// following RateOverTime. Strokes are spread over a coverage grid, always filling the least-covered cell next, so a
/// high enough rate fully obscures the area.
/// With an anchor, the effect is parented to it and placed in its local space (in front of its local -Z face), so it
/// follows, scales, and sorts with e.g. a CardView; Offset and LiftTowardCamera are ignored in that case.
/// </summary>
public class BrushStrokeFlurryVfx : VfxEffect
{
    private const string DefaultMaterialPath = "VFX/Materials/BrushStroke";
    private static Material defaultMaterial;
    private static readonly Dictionary<string, Sprite[]> spritesByFolder = new Dictionary<string, Sprite[]>();
    private static readonly Dictionary<string, AudioClip> soundsByPath = new Dictionary<string, AudioClip>();

    // Every sprite in this Resources folder is used, unless Sprites is set
    public string SpriteFolder = "";
    public Sprite[] Sprites = null;
    public Material Material = null;

    // Optional heat: Resources folders of the same strokes painted cool to hot (e.g. ember, flame, core). Each stroke's
    // heat (0-1) picks its folder, split evenly: HeatOverTime through Duration, plus HeatByHeight (strokes low in the
    // area run hotter, the tips cooler; it is the difference from bottom to top) and a random +-HeatJitter/2.
    // When unset or a folder is empty, every stroke comes from SpriteFolder / Sprites.
    public string[] HeatFolders = null;
    public AnimationCurve HeatOverTime = AnimationCurve.Constant(0f, 1f, 0.5f);
    public float HeatByHeight = 0f;
    public float HeatJitter = 0f;

    // Seconds during which strokes are created; strokes still alive at the end finish their own lifetime
    public float Duration = 2f;
    // Strokes per second when RateOverTime is 1
    public float PeakRate = 40f;
    // x: 0-1 through Duration, y: fraction of PeakRate
    public AnimationCurve RateOverTime = AnimationCurve.Constant(0f, 1f, 1f);

    public float PaintInDuration = 0.2f;
    public float HoldDuration = 0.35f;
    public float WipeOutDuration = 0.25f;

    // Area that stroke centres are spread over, in the anchor's local space. Zero size uses the anchor's BoxCollider.
    public Vector2 AreaSize = Vector2.zero;
    public Vector2 AreaCenter = Vector2.zero;
    // Approximate size of one stroke's painted footprint; the area is split into cells of about this size for even coverage
    public Vector2 CoverageCellSize = new Vector2(1.3f, 1.9f);
    // When non-zero, strokes only spawn in the part of the area a front sweeping in this direction (anchor's local XY)
    // has opened; it crosses the whole area over SweepDuration. PeakRate is then the rate for the whole area, scaled
    // down by the fraction that is open.
    public Vector2 SweepDirection = Vector2.zero;
    public float SweepDuration = 1f;
    // Seconds after the start when a trailing front follows the first across the area (also over SweepDuration),
    // closing it off behind so the area clears in the same direction. Negative keeps the area open once crossed.
    public float SweepOutDelay = -1f;
    // How long the trailing front takes to cross; negative uses SweepDuration
    public float SweepOutDuration = -1f;
    // Fraction of the area each cell's place on the sweep is moved at random (both fronts), so they arrive ragged
    // instead of as a straight line
    public float SweepJitter = 0f;
    // Fraction of the area the top of the area runs ahead of the bottom on both fronts (a wave's face leaning over)
    public float SweepLean = 0f;
    // Strokes hold from painting in until the trailing front (SweepOutDelay) closes their cell, plus up to WipeStagger
    // seconds, then wipe out: a body of paint that stays whole between the fronts instead of being replaced. Needs
    // SweepOutDelay >= 0; Duration should last until the trailing front has crossed.
    public bool HoldUntilSweepOut = false;
    public float WipeStagger = 0f;
    // Most strokes alive in one cell at once; 0 for no limit (the rate alone decides)
    public int MaxStrokesPerCell = 0;
    // Distance in front of the anchor's face (towards its local -Z)
    public float Lift = 0.5f;
    // When set, the flurry is parented here instead of the ViewTarget, in this transform's local space.
    public Transform AnchorOverride;

    public float ScaleMin = 0.9f;
    public float ScaleMax = 1.3f;
    // Extra scale along each stroke's length (the sprite's Y): above 1 draws longer, thinner streaks
    public float LengthStretch = 1f;
    // 0 paints bottom to top in the anchor's space
    public float StrokeAngle = 0f;
    public float AngleJitter = 15f;
    // Mirrors half the strokes horizontally (via negative scale; the paint direction is unaffected)
    public bool RandomFlipX = true;
    // Units per second each stroke drifts up (the anchor's local +Y) over its lifetime; negative sinks
    public float RiseSpeed = 0f;
    // Side-to-side sway along the anchor's local X while drifting: max offset in units, and full swings per second.
    // Each stroke starts at a random point in the swing so they don't move in unison.
    public float WiggleAmplitude = 0f;
    public float WiggleFrequency = 1.5f;
    // Units per second each stroke drifts along the anchor's local XY over its lifetime (added to RiseSpeed)
    public Vector2 DriftVelocity = Vector2.zero;

    // Resources path of a sound played when the effect starts; empty for silence
    public string StartSoundPath = "";
    public float StartSoundVolume = 1f;

    // Optional light and embers played over the same area for the flurry's whole life (fire uses it; water doesn't)
    public FireGlow Glow = null;

    public string SortingLayerName = "CardLayer";
    // Each new stroke gets the next order up from this, so later strokes paint over earlier ones
    public int SortingOrder = 100;
    // Orders used before wrapping back to SortingOrder; flurries layered over each other need separate ranges
    public int SortingRange = 1000;

    public float StrokeLifetime => PaintInDuration + HoldDuration + WipeOutDuration;

    public override void Play(VfxContext context, Action onComplete)
    {
        Sprite[] sprites = ResolveSprites();
        Material material = Material != null ? Material : GetDefaultMaterial();
        if (sprites.Length == 0 || material == null)
        {
            Debug.LogWarning("BrushStrokeFlurryVfx: no sprites (folder '" + SpriteFolder + "') or missing material.");
            onComplete?.Invoke();
            return;
        }

        PlayStartSound();

        Transform root = CreateRoot(context, out Vector2 areaCenter, out Vector2 areaSize);
        FlurryRun run = new FlurryRun(this, root, sprites, ResolveHeatSprites(), material, areaCenter, areaSize);

        float totalDuration = Duration + StrokeLifetime + (HoldUntilSweepOut ? WipeStagger : 0f);
        Glow?.Play(root, areaCenter, areaSize, totalDuration);
        Sequence sequence = new Sequence();
        sequence.Add(new Tween(run.Step, 0f, totalDuration, totalDuration));
        sequence.Add(new SequenceAction(run.Destroy));
        sequence.Start();

        CompleteAfterHold(onComplete);
    }

    private Transform CreateRoot(VfxContext context, out Vector2 areaCenter, out Vector2 areaSize)
    {
        areaCenter = AreaCenter;
        areaSize = AreaSize;

        Transform anchor = AnchorOverride != null ? AnchorOverride : context.GetAnchorTransform(Anchor);
        if (anchor == null)
        {
            return CreateEffectObject(context, "BrushStrokeFlurryVfx").transform;
        }

        if (areaSize == Vector2.zero)
        {
            BoxCollider box = anchor.GetComponent<BoxCollider>();
            if (box == null) box = anchor.GetComponentInChildren<BoxCollider>();
            if (box != null)
            {
                Vector3 localCenter = anchor.InverseTransformPoint(box.transform.TransformPoint(box.center));
                Vector3 localSize = anchor.InverseTransformVector(box.transform.TransformVector(box.size));
                areaCenter += new Vector2(localCenter.x, localCenter.y);
                areaSize = new Vector2(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y));
            }
        }

        GameObject rootObject = new GameObject("BrushStrokeFlurryVfx");
        rootObject.layer = anchor.gameObject.layer;
        Transform root = rootObject.transform;
        root.SetParent(anchor, false);
        root.localPosition = new Vector3(0f, 0f, -Lift);
        return root;
    }

    private void PlayStartSound()
    {
        if (string.IsNullOrEmpty(StartSoundPath) || View.Instance == null || View.Instance.AudioHandler == null) return;

        if (!soundsByPath.TryGetValue(StartSoundPath, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>(StartSoundPath);
            if (clip == null) Debug.LogWarning("BrushStrokeFlurryVfx: missing sound Resources/" + StartSoundPath);
            soundsByPath[StartSoundPath] = clip;
        }
        View.Instance.AudioHandler.PlayOneShot(clip, StartSoundVolume);
    }

    private Sprite[] ResolveSprites()
    {
        if (Sprites != null && Sprites.Length > 0) return Sprites;
        return LoadFolder(SpriteFolder);
    }

    // One sprite set per heat band (coolest first), or null when heat isn't used or a band has no sprites
    private Sprite[][] ResolveHeatSprites()
    {
        if (HeatFolders == null || HeatFolders.Length == 0) return null;

        Sprite[][] bands = new Sprite[HeatFolders.Length][];
        for (int i = 0; i < HeatFolders.Length; i++)
        {
            bands[i] = LoadFolder(HeatFolders[i]);
            if (bands[i].Length == 0)
            {
                Debug.LogWarning("BrushStrokeFlurryVfx: no sprites in heat folder '" + HeatFolders[i] + "'; using SpriteFolder.");
                return null;
            }
        }
        return bands;
    }

    private static Sprite[] LoadFolder(string folder)
    {
        if (string.IsNullOrEmpty(folder)) return Array.Empty<Sprite>();

        if (!spritesByFolder.TryGetValue(folder, out Sprite[] sprites))
        {
            sprites = Resources.LoadAll<Sprite>(folder);
            spritesByFolder[folder] = sprites;
        }
        return sprites;
    }

    public static Material GetDefaultMaterial()
    {
        if (defaultMaterial == null) defaultMaterial = Resources.Load<Material>(DefaultMaterialPath);
        return defaultMaterial;
    }

    private class Stroke
    {
        public SpriteRenderer Renderer;
        public Vector3 StartPosition;
        public float WigglePhase;
        public float SpawnTime;
        public int Cell;
        public float NoiseSeed;
        // When the stroke starts wiping out (seconds from the start); only for HoldUntilSweepOut
        public float WipeStart;
    }

    private class FlurryRun
    {
        private readonly BrushStrokeFlurryVfx settings;
        private readonly Transform root;
        private readonly Sprite[] sprites;
        // Per heat band, coolest first; null when the flurry has no heat
        private readonly Sprite[][] heatSprites;
        private readonly Material material;
        private readonly int sortingLayerID;

        private readonly Vector2 areaMin;
        private readonly Vector2 cellSize;
        private readonly int columns;
        private readonly int rows;
        private readonly int[] strokesPerCell;
        // 0 for cells on the sweep's starting edge up to 1 on the far edge; null when not sweeping
        private readonly float[] cellSweepPosition;
        private readonly List<int> candidateCells = new List<int>();

        private readonly List<Stroke> activeStrokes = new List<Stroke>();
        private readonly Stack<SpriteRenderer> freeRenderers = new Stack<SpriteRenderer>();

        private float lastElapsed;
        private float spawnBudget;
        private int spawnCount;

        public FlurryRun(BrushStrokeFlurryVfx settings, Transform root, Sprite[] sprites, Sprite[][] heatSprites, Material material, Vector2 areaCenter, Vector2 areaSize)
        {
            this.settings = settings;
            this.root = root;
            this.sprites = sprites;
            this.heatSprites = heatSprites;
            this.material = material;

            int layerID = SortingLayer.NameToID(settings.SortingLayerName);
            sortingLayerID = SortingLayer.IsValid(layerID) ? layerID : 0;

            areaSize = new Vector2(Mathf.Max(0f, areaSize.x), Mathf.Max(0f, areaSize.y));
            areaMin = areaCenter - areaSize * 0.5f;
            columns = CellCount(areaSize.x, settings.CoverageCellSize.x);
            rows = CellCount(areaSize.y, settings.CoverageCellSize.y);
            cellSize = new Vector2(areaSize.x / columns, areaSize.y / rows);
            strokesPerCell = new int[columns * rows];
            cellSweepPosition = BuildSweepPositions(settings.SweepDirection);
        }

        private float[] BuildSweepPositions(Vector2 direction)
        {
            if (direction.sqrMagnitude <= 0f) return null;
            direction.Normalize();

            float[] positions = new float[strokesPerCell.Length];
            float min = float.MaxValue;
            float max = float.MinValue;
            for (int i = 0; i < positions.Length; i++)
            {
                Vector2 cellCenter = new Vector2((i % columns + 0.5f) * cellSize.x, (i / columns + 0.5f) * cellSize.y);
                positions[i] = Vector2.Dot(cellCenter, direction);
                min = Mathf.Min(min, positions[i]);
                max = Mathf.Max(max, positions[i]);
            }

            float range = max - min;
            for (int i = 0; i < positions.Length; i++)
            {
                positions[i] = range > 0f ? (positions[i] - min) / range : 0f;
                float height = (i / columns + 0.5f) / rows;
                positions[i] += settings.SweepLean * (0.5f - height)
                    + settings.SweepJitter * (UnityEngine.Random.value - 0.5f);
            }
            return positions;
        }

        private static int CellCount(float extent, float cell)
        {
            if (cell <= 0f) return 1;
            return Mathf.Max(1, Mathf.RoundToInt(extent / cell));
        }

        public void Step(float elapsed)
        {
            // The anchor (and with it the root) may have been destroyed, or deactivated and pooled, mid-effect
            if (root == null) return;
            if (!root.gameObject.activeInHierarchy)
            {
                Destroy();
                return;
            }

            float deltaTime = elapsed - lastElapsed;
            lastElapsed = elapsed;

            if (elapsed < settings.Duration && settings.Duration > 0f)
            {
                float rate = settings.PeakRate * Mathf.Max(0f, settings.RateOverTime.Evaluate(elapsed / settings.Duration));
                if (cellSweepPosition != null)
                    rate *= OpenCellCount(elapsed) / (float)strokesPerCell.Length;

                spawnBudget += rate * deltaTime;
                while (spawnBudget >= 1f)
                {
                    spawnBudget -= 1f;
                    if (!Spawn(elapsed)) spawnBudget = 0f;
                }
            }

            for (int i = activeStrokes.Count - 1; i >= 0; i--)
            {
                Stroke stroke = activeStrokes[i];
                float age = elapsed - stroke.SpawnTime;
                if (settings.HoldUntilSweepOut ? elapsed >= stroke.WipeStart + settings.WipeOutDuration : age >= settings.StrokeLifetime)
                {
                    Retire(i);
                    continue;
                }
                stroke.Renderer.color = EvaluateStroke(stroke, age, elapsed);
                stroke.Renderer.transform.localPosition = stroke.StartPosition + DriftOffset(stroke, age);
            }
        }

        private Vector3 DriftOffset(Stroke stroke, float age)
        {
            float wiggle = settings.WiggleAmplitude * Mathf.Sin(stroke.WigglePhase + 2f * Mathf.PI * settings.WiggleFrequency * age);
            return new Vector3(wiggle + settings.DriftVelocity.x * age, (settings.RiseSpeed + settings.DriftVelocity.y) * age, 0f);
        }

        private Color EvaluateStroke(Stroke stroke, float age, float elapsed)
        {
            float reveal = settings.PaintInDuration > 0f ? BrushStroke.EaseOutCubic(age / settings.PaintInDuration) : 1f;

            float wipeAge = settings.HoldUntilSweepOut ? elapsed - stroke.WipeStart : age - settings.PaintInDuration - settings.HoldDuration;
            float erase = 0f;
            if (wipeAge > 0f)
                erase = settings.WipeOutDuration > 0f ? BrushStroke.EaseOutCubic(wipeAge / settings.WipeOutDuration) : 1f;

            return BrushStroke.EncodeState(reveal, erase, stroke.NoiseSeed, 1f);
        }

        private bool Spawn(float time)
        {
            int cell = PickLeastCoveredCell(time);
            if (cell < 0) return false;
            strokesPerCell[cell]++;

            int column = cell % columns;
            int row = cell / columns;
            Vector2 position = areaMin + new Vector2(
                (column + UnityEngine.Random.value) * cellSize.x,
                (row + UnityEngine.Random.value) * cellSize.y);

            SpriteRenderer strokeRenderer = GetRenderer();
            Transform strokeTransform = strokeRenderer.transform;
            strokeTransform.localPosition = new Vector3(position.x, position.y, 0f);
            strokeTransform.localRotation = Quaternion.Euler(0f, 0f, settings.StrokeAngle + UnityEngine.Random.Range(-settings.AngleJitter, settings.AngleJitter));
            float scale = UnityEngine.Random.Range(settings.ScaleMin, settings.ScaleMax);
            float flip = settings.RandomFlipX && UnityEngine.Random.value < 0.5f ? -1f : 1f;
            strokeTransform.localScale = new Vector3(scale * flip, scale * settings.LengthStretch, scale);

            Sprite[] pool = PickSprites(time, (row + 0.5f) / rows);
            strokeRenderer.sprite = pool[UnityEngine.Random.Range(0, pool.Length)];
            strokeRenderer.sortingOrder = settings.SortingOrder + spawnCount % Mathf.Max(1, settings.SortingRange);
            spawnCount++;

            Stroke stroke = new Stroke
            {
                Renderer = strokeRenderer,
                StartPosition = strokeTransform.localPosition,
                WigglePhase = UnityEngine.Random.Range(0f, 2f * Mathf.PI),
                SpawnTime = time,
                Cell = cell,
                NoiseSeed = UnityEngine.Random.value,
                WipeStart = CellCloseTime(cell) + UnityEngine.Random.value * settings.WipeStagger,
            };
            strokeRenderer.color = EvaluateStroke(stroke, 0f, time);
            activeStrokes.Add(stroke);
            return true;
        }

        // The sprite set for a stroke born at this time, this far up the area (0 bottom, 1 top)
        private Sprite[] PickSprites(float time, float height)
        {
            if (heatSprites == null) return sprites;

            float progress = settings.Duration > 0f ? Mathf.Clamp01(time / settings.Duration) : 0f;
            float heat = settings.HeatOverTime.Evaluate(progress)
                + settings.HeatByHeight * (0.5f - height)
                + settings.HeatJitter * (UnityEngine.Random.value - 0.5f);
            int band = Mathf.Clamp(Mathf.FloorToInt(heat * heatSprites.Length), 0, heatSprites.Length - 1);
            return heatSprites[band];
        }

        // Whether the sweep has opened this cell (and its trailing front hasn't closed it yet) at this time
        private bool IsCellOpen(int cell, float time)
        {
            if (cellSweepPosition == null) return true;

            float sweepDuration = Mathf.Max(0.0001f, settings.SweepDuration);
            if (cellSweepPosition[cell] > time / sweepDuration) return false;
            if (settings.SweepOutDelay >= 0f && cellSweepPosition[cell] < (time - settings.SweepOutDelay) / SweepOutDuration) return false;
            return true;
        }

        // When the trailing front closes this cell (seconds from the start); never when there's no trailing front
        private float CellCloseTime(int cell)
        {
            if (cellSweepPosition == null || settings.SweepOutDelay < 0f) return float.MaxValue / 4f;
            return settings.SweepOutDelay + Mathf.Max(0f, cellSweepPosition[cell]) * SweepOutDuration;
        }

        private float SweepOutDuration => Mathf.Max(0.0001f, settings.SweepOutDuration >= 0f ? settings.SweepOutDuration : settings.SweepDuration);

        private int OpenCellCount(float time)
        {
            int open = 0;
            for (int i = 0; i < strokesPerCell.Length; i++)
                if (IsCellOpen(i, time)) open++;
            return open;
        }

        private int PickLeastCoveredCell(float time)
        {
            int fewest = int.MaxValue;
            candidateCells.Clear();
            for (int i = 0; i < strokesPerCell.Length; i++)
            {
                if (!IsCellOpen(i, time)) continue;
                if (settings.MaxStrokesPerCell > 0 && strokesPerCell[i] >= settings.MaxStrokesPerCell) continue;

                if (strokesPerCell[i] < fewest)
                {
                    fewest = strokesPerCell[i];
                    candidateCells.Clear();
                }
                if (strokesPerCell[i] == fewest) candidateCells.Add(i);
            }
            if (candidateCells.Count == 0) return -1;
            return candidateCells[UnityEngine.Random.Range(0, candidateCells.Count)];
        }

        private SpriteRenderer GetRenderer()
        {
            if (freeRenderers.Count > 0)
            {
                SpriteRenderer reused = freeRenderers.Pop();
                reused.gameObject.SetActive(true);
                return reused;
            }

            GameObject strokeObject = new GameObject("Stroke");
            strokeObject.layer = root.gameObject.layer;
            strokeObject.transform.SetParent(root, false);
            SpriteRenderer strokeRenderer = strokeObject.AddComponent<SpriteRenderer>();
            strokeRenderer.sharedMaterial = material;
            strokeRenderer.sortingLayerID = sortingLayerID;
            return strokeRenderer;
        }

        private void Retire(int index)
        {
            Stroke stroke = activeStrokes[index];
            activeStrokes.RemoveAt(index);
            strokesPerCell[stroke.Cell]--;
            stroke.Renderer.gameObject.SetActive(false);
            freeRenderers.Push(stroke.Renderer);
        }

        public void Destroy()
        {
            if (root != null) UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
