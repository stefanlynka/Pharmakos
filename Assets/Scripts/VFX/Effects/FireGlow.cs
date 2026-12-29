using UnityEngine;

/// <summary>
/// The physical side of a painted fire: a flickering warm point light that lights what's around the flames, and embers
/// that rise off them in 3D and drift on after the fire is out. Played by BrushStrokeFlurryVfx (its Glow field) in the
/// flurry's own space, so it covers the same area and follows the same anchor.
/// Sizes and distances are in the anchor's local units (a card is about 5.4 wide), so one preset works on the temple's
/// small cards and the board's large ones. Light intensity is scaled by the anchor's scale squared (URP lights fall off
/// with the square of distance), so the same value lights a temple card and a board card alike.
/// </summary>
public class FireGlow
{
    // Light
    public bool UseLight = true;
    public Color LightColor = new Color(1f, 0.52f, 0.22f);
    // Intensity for an anchor at world scale 1; multiplied by the anchor's scale squared
    public float LightIntensity = 75f;
    // Range and height above the anchor's face, in anchor units
    public float LightRange = 9f;
    public float LightHeight = 2.5f;
    // 0-1 through the fire: how bright the light is (follows the flurry's coverage)
    public AnimationCurve LightEnvelope = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.15f, 1f),
        new Keyframe(0.65f, 0.9f),
        new Keyframe(1f, 0f));
    // Fraction of the intensity the flicker swings by, and how fast it moves
    public float FlickerAmount = 0.35f;
    public float FlickerSpeed = 9f;
    // How far (anchor units) the light wanders, so shadows and highlights shift like a real flame
    public float LightJitter = 0.25f;

    // Embers
    public bool UseEmbers = true;
    // Embers per second at the peak of the fire (follows LightEnvelope), plus a last puff when the fire dies
    public float EmberRate = 40f;
    public int EmberFinalPuff = 16;
    // When the final puff happens, 0-1 through the fire
    public float EmberPuffAt = 0.72f;
    public float EmberLifetimeMin = 0.7f;
    public float EmberLifetimeMax = 1.6f;
    // Ember size, in anchor units
    public float EmberSizeMin = 0.1f;
    public float EmberSizeMax = 0.3f;
    // Embers are drawn as streaks along their motion: length = size x this + speed x EmberStreak
    public float EmberLength = 1.6f;
    public float EmberStreak = 0.05f;
    // Speed out of the anchor's face and along its up, in anchor units per second
    public Vector2 EmberRiseSpeed = new Vector2(2.5f, 6f);
    public Vector2 EmberDriftSpeed = new Vector2(0f, 2.5f);
    public float EmberTurbulence = 1.6f;
    // Pale gold, cooling through terracotta to fired clay
    public Color EmberHotColor = new Color(1f, 0.86f, 0.52f, 1f);
    public Color EmberWarmColor = new Color(1f, 0.45f, 0.16f, 1f);
    public Color EmberCoolColor = new Color(0.55f, 0.2f, 0.08f, 0f);
    // Particle colours can't go above 1, so the material carries the extra brightness that lets embers catch the bloom
    // on cameras that have it
    public float EmberBrightness = 2f;
    public string EmberSortingLayer = "CardLayer";
    // Above the flurry's strokes (100 + up to 1000), so embers rise in front of the flames
    public int EmberSortingOrder = 1200;

    /// <summary>
    /// Plays over a fire that lasts fireDuration seconds. root is the flurry's root (in its anchor's space, on its face);
    /// area is the flurry's area in that space. The light is a child of root and goes when root does; the embers leave
    /// root when the fire ends so the last ones can finish rising.
    /// </summary>
    public void Play(Transform root, Vector2 areaCenter, Vector2 areaSize, float fireDuration)
    {
        if (root == null || fireDuration <= 0f) return;
        if (areaSize == Vector2.zero) areaSize = new Vector2(5.4f, 7.6f);

        GlowRun run = new GlowRun(this, root, areaCenter, areaSize, fireDuration);
        Sequence sequence = new Sequence();
        sequence.Add(new Tween(run.Step, 0f, fireDuration, fireDuration));
        sequence.Add(new SequenceAction(run.Finish));
        sequence.Start();
    }

    private class GlowRun
    {
        private readonly FireGlow settings;
        private readonly Transform root;
        private readonly Vector2 areaCenter;
        private readonly float duration;
        private readonly float scale;
        private readonly float noiseSeed;

        private Light light;
        private Vector3 lightBase;
        private ParticleSystem embers;
        private bool puffed;
        private bool finished;

        public GlowRun(FireGlow settings, Transform root, Vector2 areaCenter, Vector2 areaSize, float duration)
        {
            this.settings = settings;
            this.root = root;
            this.areaCenter = areaCenter;
            this.duration = duration;
            scale = Mathf.Abs(root.lossyScale.x);
            noiseSeed = Random.value * 100f;

            if (settings.UseLight) CreateLight();
            if (settings.UseEmbers) CreateEmbers(areaSize);
        }

        private void CreateLight()
        {
            GameObject lightObject = new GameObject("FireGlowLight");
            lightObject.layer = root.gameObject.layer;
            lightObject.transform.SetParent(root, false);
            lightBase = new Vector3(areaCenter.x, areaCenter.y, -settings.LightHeight);
            lightObject.transform.localPosition = lightBase;

            light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = settings.LightColor;
            light.range = settings.LightRange * scale;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
        }

        private void CreateEmbers(Vector2 areaSize)
        {
            GameObject emberObject = new GameObject("FireGlowEmbers");
            emberObject.layer = root.gameObject.layer;
            emberObject.transform.SetParent(root, false);
            emberObject.transform.localPosition = new Vector3(areaCenter.x, areaCenter.y, 0f);

            embers = emberObject.AddComponent<ParticleSystem>();
            embers.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = embers.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.startLifetime = new ParticleSystem.MinMaxCurve(settings.EmberLifetimeMin, settings.EmberLifetimeMax);
            main.startSpeed = 0f;
            // Hierarchy scaling already scales sizes and the shape by the anchor
            main.startSize = new ParticleSystem.MinMaxCurve(settings.EmberSizeMin, settings.EmberSizeMax);
            main.startColor = Color.white;
            main.maxParticles = 200;

            ParticleSystem.EmissionModule emission = embers.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = embers.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(areaSize.x * 0.8f, areaSize.y * 0.8f, 0.1f);

            // Out of the anchor's face (local -Z) and up along it (local +Y), whichever way the anchor lies in the world
            ParticleSystem.VelocityOverLifetimeModule velocity = embers.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.8f, 0.8f);
            velocity.y = new ParticleSystem.MinMaxCurve(settings.EmberDriftSpeed.x, settings.EmberDriftSpeed.y);
            velocity.z = new ParticleSystem.MinMaxCurve(-settings.EmberRiseSpeed.y, -settings.EmberRiseSpeed.x);

            ParticleSystem.NoiseModule noise = embers.noise;
            noise.enabled = true;
            noise.strength = settings.EmberTurbulence * scale;
            noise.frequency = 1.2f / Mathf.Max(0.0001f, scale * 5.4f);
            noise.scrollSpeed = 0.6f;
            noise.damping = true;

            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(settings.EmberHotColor, 0f),
                    new GradientColorKey(settings.EmberWarmColor, 0.4f),
                    new GradientColorKey(settings.EmberCoolColor, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.08f),
                    new GradientAlphaKey(0.85f, 0.6f),
                    new GradientAlphaKey(0f, 1f),
                });
            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = embers.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystem.SizeOverLifetimeModule size = embers.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.3f)));

            ParticleSystemRenderer renderer = emberObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = settings.EmberLength;
            renderer.velocityScale = settings.EmberStreak;
            renderer.sharedMaterial = GetEmberMaterial(settings.EmberBrightness);
            ParticleBurstVfx.UseDefaultSheet(embers);
            int layerID = SortingLayer.NameToID(settings.EmberSortingLayer);
            if (SortingLayer.IsValid(layerID)) renderer.sortingLayerID = layerID;
            renderer.sortingOrder = settings.EmberSortingOrder;

            embers.Play();
        }

        // One shared material per brightness: the default particle material with its base colour pushed above 1
        private static readonly System.Collections.Generic.Dictionary<float, Material> emberMaterials =
            new System.Collections.Generic.Dictionary<float, Material>();

        private static Material GetEmberMaterial(float brightness)
        {
            if (emberMaterials.TryGetValue(brightness, out Material material) && material != null) return material;

            material = new Material(ParticleBurstVfx.GetDefaultMaterial()) { name = "FireGlowEmbers" };
            material.SetColor("_BaseColor", new Color(brightness, brightness, brightness, 1f));
            emberMaterials[brightness] = material;
            return material;
        }

        public void Step(float elapsed)
        {
            if (finished) return;
            if (root == null || !root.gameObject.activeInHierarchy)
            {
                Finish();
                return;
            }

            float t = Mathf.Clamp01(elapsed / duration);
            float envelope = Mathf.Max(0f, settings.LightEnvelope.Evaluate(t));

            if (light != null)
            {
                float time = elapsed * settings.FlickerSpeed;
                float flicker = 1f + settings.FlickerAmount * (Mathf.PerlinNoise(noiseSeed, time) * 2f - 1f);
                light.intensity = settings.LightIntensity * scale * scale * envelope * flicker;
                float jitter = settings.LightJitter;
                light.transform.localPosition = lightBase + new Vector3(
                    (Mathf.PerlinNoise(noiseSeed + 17f, time * 0.7f) - 0.5f) * 2f * jitter,
                    (Mathf.PerlinNoise(noiseSeed + 31f, time * 0.7f) - 0.5f) * 2f * jitter,
                    0f);
            }

            if (embers != null)
            {
                ParticleSystem.EmissionModule emission = embers.emission;
                emission.rateOverTime = settings.EmberRate * envelope;
                if (!puffed && t >= settings.EmberPuffAt)
                {
                    puffed = true;
                    embers.Emit(settings.EmberFinalPuff);
                }
            }
        }

        public void Finish()
        {
            if (finished) return;
            finished = true;

            if (light != null) Object.Destroy(light.gameObject);

            if (embers != null)
            {
                // Out from under the anchor (which may be hidden or pooled next) so the last embers finish rising
                embers.transform.SetParent(null, true);
                embers.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
