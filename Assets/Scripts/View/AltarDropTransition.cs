using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The card reward entrance after a won fight: the HUD fades while the enemy burns, the player's portrait hops off
/// the bottom of the screen, the reward altar falls onto the board, and its impact throws every card, ritual, pile
/// and portrait off the board. The combat camera then glides into the card reward camera's pose relative to the
/// altar while the board's light turns into the reward screen's, so the swap to that screen (the same altar on the same
/// board) shows nothing but its cards arriving.
///
/// The board is left exactly as it was: every launched transform, the camera and the dimmed lights are recorded
/// before anything moves and put back at the swap, before the fight is cleared. Launched poses are written in
/// LateUpdate at a late execution order, so view code that sets its own transform each frame can't fight them.
/// Visual only: the fight's outcome is already decided when this starts (see Controller.BeginOpponentDefeatFade).
/// </summary>
[DefaultExecutionOrder(10000)]
public class AltarDropTransition : MonoBehaviour
{
    [Header("Scene")]
    [Tooltip("Inactive copy of the reward altar, placed where it lands on the board (its local up is the board's normal).")]
    public Transform Altar;
    [Tooltip("The card reward screen's altar and camera: the combat camera ends in the same pose relative to Altar.")]
    public Transform RewardAltar;
    public Camera RewardCamera;
    [Tooltip("Lights the altar from below the bottom of the screen as it falls. Off outside the transition.")]
    public Light UpLight;
    [Tooltip("Full-screen image (on a top overlay canvas) that holds the last combat frame while the reward screen comes in.")]
    public RawImage Crossfade;
    [Tooltip("Hops off the bottom of the screen before the altar falls.")]
    public Transform PlayerPortrait;
    [Tooltip("Thrown off the board as whole objects at the impact (if active).")]
    public List<Transform> LaunchObjects = new List<Transform>();
    [Tooltip("Each active child of these is thrown on its own (hands, follower rows, offering trays).")]
    public List<Transform> LaunchChildrenOf = new List<Transform>();
    [Tooltip("Board lights dimmed while the altar takes the stage, and restored at the swap.")]
    public List<Light> DimLights = new List<Light>();
    [Tooltip("The card reward screen's lights. Copies of them come up round the dropped altar while the camera moves in and the board's lights go out, so both sides of the swap are lit the same and the background doesn't fade from one to the other.")]
    public List<Light> RewardLights = new List<Light>();
    [Tooltip("Parts of the combat board the card reward screen doesn't have (the two rows' lanes). Knocked out at the impact, under the dust.")]
    public List<GameObject> HideAtImpact = new List<GameObject>();

    [Header("Timing (seconds from the killing blow)")]
    public float HudFadeDuration = 0.6f;
    public float PortraitHopAt = 0.8f;
    public float FallAt = 1.35f;
    public float FallDuration = 0.5f;
    [Tooltip("Pause after the impact before the camera moves in.")]
    public float CameraMoveDelay = 0.5f;
    public float CameraMoveDuration = 1.2f;
    [Tooltip("Hold on the final framing before the swap.")]
    public float HoldBeforeSwap = 0.1f;
    public float CrossfadeDuration = 0.45f;

    [Header("Fall")]
    [Tooltip("How far above the board (along the altar's up) the fall starts; far enough to begin off screen.")]
    public float FallHeight = 45f;
    [Tooltip("How far up the board (toward the enemy's side) the fall starts, so it comes down from the top of the screen instead of past the camera.")]
    public float FallSlide = 25f;
    [Tooltip("Tilt (degrees) the altar falls with, straightening as it lands.")]
    public Vector3 FallTilt = new Vector3(6f, 0f, -4f);

    [Header("Portrait hop (board units / s)")]
    public float HopUpSpeed = 12f;
    public float HopTowardCamera = 5f;
    public float HopGravity = 75f;
    public float HopSpin = 25f;

    [Header("Launch (board units / s)")]
    public Vector2 LaunchSpeed = new Vector2(38f, 58f);
    [Tooltip("Speed toward the camera (off the board).")]
    public Vector2 LaunchLift = new Vector2(14f, 26f);
    [Tooltip("Pulls launched things back toward the board.")]
    public float LaunchGravity = 22f;
    [Tooltip("Degrees per second.")]
    public Vector2 LaunchSpin = new Vector2(120f, 420f);
    [Tooltip("Things closer to the altar fly faster, up to this multiple.")]
    public float NearBoost = 1.35f;

    [Header("Impact")]
    public AudioClip Thud;
    public float ThudVolume = 1f;
    public float ShakeIntensity = 0.9f;
    public float ShakeDuration = 0.35f;

    [Header("Impact dust (painted strokes, board units)")]
    [Tooltip("The card reward's battle smoke (BrushStrokeSmoke with the Ink sprites), so the puff rhymes with the screen it leads into.")]
    public Material DustMaterial;
    public string DustSprites = "Images/Particles/Ink";
    public int DustCount = 22;
    public Vector2 DustOpacity = new Vector2(0.07f, 0.13f);
    public Vector2 DustSize = new Vector2(12f, 20f);
    [Tooltip("Strokes lie across their travel, like the front of a wave rolling out, this many times longer than they are deep. Along the travel they streaked toward the camera like scratches.")]
    public float DustStretch = 1.5f;
    [Tooltip("How far a stroke rolls outward from the altar's foot before it settles.")]
    public Vector2 DustTravel = new Vector2(6f, 12f);
    public float DustPaint = 0.12f;
    public float DustWipe = 1f;

    [Header("Impact shards (board units)")]
    [Tooltip("Black glaze on the faces, terracotta on the broken edges: the band frame atlas (RewardAltar_BandFrame).")]
    public Material ShardMaterial;
    public int ShardCount = 14;
    [Tooltip("Across a shard.")]
    public Vector2 ShardSize = new Vector2(2.4f, 4.8f);
    public Vector2 ShardSpeed = new Vector2(30f, 52f);
    public Vector2 ShardLift = new Vector2(12f, 26f);
    public float ShardGravity = 60f;
    public Vector2 ShardSpin = new Vector2(300f, 800f);
    [Tooltip("Seconds a shard lives; it shrinks away over the last ShardShrink of them, long before the screen swap.")]
    public float ShardLife = 1.1f;
    public float ShardShrink = 0.3f;

    [Header("Light")]
    [Tooltip("DimLights end at this fraction of their intensity.")]
    [Range(0f, 1f)] public float DimTo = 0.45f;
    [Tooltip("Without Reward Lights: the board lights come back to this fraction while the camera moves in, so the last frame's light is close to the card reward screen's.")]
    [Range(0f, 2f)] public float LitAfterImpact = 1f;
    public float UpLightIntensity = 300f;

    public bool IsPlaying { get; private set; }

    class Flyer
    {
        public Transform Transform;
        public Vector3 LocalPosition;
        public Quaternion LocalRotation;
        public Vector3 StartPosition;
        public Quaternion StartRotation;
        public Vector3 Velocity;
        public Vector3 Gravity;
        public Vector3 SpinAxis;
        public float SpinSpeed;
        public float StartTime;
        public bool Flying;
    }

    readonly List<Flyer> flyers = new List<Flyer>();

    class Shard
    {
        public Transform Transform;
        public Vector3 StartPosition;
        public Quaternion StartRotation;
        public Vector3 Velocity;
        public Vector3 Gravity;
        public Vector3 SpinAxis;
        public float SpinSpeed;
        public float StartTime;
        public Vector3 Scale;
    }

    readonly List<Shard> shards = new List<Shard>();

    class Dust
    {
        public SpriteRenderer Renderer;
        public Vector3 Start;
        public Vector3 Travel;
        public float StartTime;
        public float Opacity;
        public float Seed;
    }

    readonly List<Dust> dust = new List<Dust>();
    Sprite[] dustSprites;
    readonly List<float> lightIntensities = new List<float>();
    readonly List<bool> lightFlickers = new List<bool>();
    float lightFactor = 1f;
    // The reward screen's lights as they stand round the dropped altar, and how far they have come up (0-1).
    readonly List<Light> litCopies = new List<Light>();
    readonly List<float> litIntensities = new List<float>();
    float rewardLight;
    readonly List<GameObject> hidden = new List<GameObject>();
    Camera combatCamera;
    Vector3 cameraPosition;
    Quaternion cameraRotation;
    float cameraFov;
    Vector3 altarPosition;
    Quaternion altarRotation;
    System.Random random;
    // The transition's own clock: it stands still while the game is paused (the pause menu can open over it).
    float clock;

    static bool Paused => Controller.Instance != null && Controller.Instance.GamePaused;
    float Delta => Paused ? 0f : Time.deltaTime;
    // Left the fight under the pause menu (quit to the main menu): put the board back and stop.
    bool Abandoned => Controller.Instance == null || Controller.Instance.GameField == null || !Controller.Instance.GameField.activeInHierarchy;

    /// <summary>Plays the transition; <paramref name="swap"/> clears the fight and opens the card reward screen.</summary>
    public void Play(Action swap)
    {
        if (IsPlaying)
            return;
        IsPlaying = true;
        // The host must outlive the GameField, which the swap switches off.
        Controller.Instance.StartCoroutine(Run(swap));
    }

    public bool CanPlay => Altar != null && RewardAltar != null && RewardCamera != null && Crossfade != null && Camera.main != null;

    IEnumerator Run(Action swap)
    {
        InputGuard.BeginTransition();
        random = new System.Random();
        clock = 0f;
        float time = 0f;

        combatCamera = Camera.main;
        cameraPosition = combatCamera.transform.position;
        cameraRotation = combatCamera.transform.rotation;
        cameraFov = AspectFitCamera.AuthoredFieldOfView(combatCamera);
        altarPosition = Altar.position;
        altarRotation = Altar.rotation;
        RecordLights();
        RecordFlyers();

        if (ScreenHandler.Instance != null)
        {
            ScreenHandler.Instance.HideScreen(ScreenName.Game);
            ScreenHandler.Instance.HideScreen(ScreenName.PlayHistoryButton);
        }
        PopupScreenHandler.Instance?.HideAllPopups();

        bool hopped = false, fell = false;
        while (time < FallAt + FallDuration)
        {
            if (Abandoned) { Finish(null); yield break; }
            float delta = Delta;
            clock += delta;
            time += delta;
            SetDim(Mathf.Clamp01(time / Mathf.Max(0.01f, FallAt)));

            if (!hopped && time >= PortraitHopAt)
            {
                hopped = true;
                HopPortrait();
            }

            if (time >= FallAt)
            {
                if (!fell)
                {
                    fell = true;
                    Altar.gameObject.SetActive(true);
                    MeasureAltar();
                    if (UpLight != null)
                    {
                        UpLight.intensity = 0f;
                        UpLight.gameObject.SetActive(true);
                    }
                }

                float t = Mathf.Clamp01((time - FallAt) / FallDuration);
                PoseFallingAltar(t * t);
                KnockAwayReached(FallHeight * (1f - t * t));
                if (UpLight != null)
                    UpLight.intensity = UpLightIntensity * Mathf.SmoothStep(0f, 1f, t * 1.5f);
            }

            InputGuard.RefreshTransition();
            yield return null;
        }

        PoseFallingAltar(1f);
        Impact();

        float wait = 0f;
        while (wait < CameraMoveDelay)
        {
            if (Abandoned) { Finish(null); yield break; }
            float delta = Delta;
            clock += delta;
            wait += delta;
            yield return null;
        }

        InputGuard.RefreshTransition();
        Vector3 endPosition;
        Quaternion endRotation;
        RewardCameraPose(out endPosition, out endRotation);
        float endFov = AspectFitCamera.AuthoredFieldOfView(RewardCamera);
        CopyRewardLights();
        float boardLightEnd = litCopies.Count > 0 ? 0f : LitAfterImpact;
        float upLightStart = UpLight != null ? UpLight.intensity : 0f;
        Vector3 startPosition = combatCamera.transform.position;
        Quaternion startRotation = combatCamera.transform.rotation;
        float move = 0f;
        while (move < CameraMoveDuration)
        {
            if (Abandoned) { Finish(null); yield break; }
            float delta = Delta;
            clock += delta;
            move += delta;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(move / CameraMoveDuration));
            combatCamera.transform.SetPositionAndRotation(Vector3.Lerp(startPosition, endPosition, t),
                Quaternion.Slerp(startRotation, endRotation, t));
            combatCamera.fieldOfView = Mathf.Lerp(cameraFov, endFov, t);
            SetLightFactor(Mathf.Lerp(DimTo, boardLightEnd, t));
            rewardLight = t;
            if (UpLight != null && litCopies.Count > 0)
                UpLight.intensity = Mathf.Lerp(upLightStart, 0f, t);
            yield return null;
        }

        wait = 0f;
        while (wait < HoldBeforeSwap || Paused)
        {
            if (Abandoned) { Finish(null); yield break; }
            float delta = Delta;
            clock += delta;
            wait += delta;
            yield return null;
        }

        // Hold the last combat frame on screen, swap underneath it, then let it fade. Both sides show the same altar,
        // board and light, so all that seems to happen is the cards coming up.
        yield return new WaitForEndOfFrame();
        Texture2D still = CaptureStill();
        Crossfade.texture = still;
        Crossfade.color = Color.white;
        Crossfade.gameObject.SetActive(true);

        Restore();
        try
        {
            swap?.Invoke();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }

        InputGuard.RefreshTransition();
        float fade = 0f;
        while (fade < CrossfadeDuration)
        {
            fade += Time.unscaledDeltaTime;
            Crossfade.color = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, fade / CrossfadeDuration));
            yield return null;
        }

        Crossfade.gameObject.SetActive(false);
        Crossfade.texture = null;
        Destroy(still);
        InputGuard.EndTransition();
        IsPlaying = false;
    }

    void Finish(Texture2D still)
    {
        Restore();
        if (Crossfade != null)
        {
            Crossfade.gameObject.SetActive(false);
            Crossfade.texture = null;
        }
        if (still != null)
            Destroy(still);
        InputGuard.EndTransition();
        IsPlaying = false;
    }

    // The screen as shown. The capture holds display (gamma) values but comes back as a linear texture, which this
    // Linear project's UI then shows washed out; copying it into an sRGB texture shows it exactly as it was.
    static Texture2D CaptureStill()
    {
        Texture2D capture = ScreenCapture.CaptureScreenshotAsTexture();
        Texture2D still = new Texture2D(capture.width, capture.height, TextureFormat.RGBA32, false, false);
        still.SetPixels32(capture.GetPixels32());
        still.Apply(false, true);
        Destroy(capture);
        return still;
    }

    void RecordLights()
    {
        lightIntensities.Clear();
        lightFlickers.Clear();
        lightFactor = 1f;
        foreach (Light light in DimLights)
        {
            lightIntensities.Add(light != null ? light.intensity : 0f);
            lightFlickers.Add(light != null && light.TryGetComponent(out TorchFlickerLight flicker) && flicker.isActiveAndEnabled);
        }
    }

    void SetDim(float progress)
    {
        SetLightFactor(Mathf.Lerp(1f, DimTo, Mathf.SmoothStep(0f, 1f, progress)));
    }

    void SetLightFactor(float factor)
    {
        lightFactor = factor;
    }

    // Runs in LateUpdate after everything else (execution order 10000): a TorchFlickerLight writes its light in its
    // own LateUpdate, so the factor goes on top of this frame's flicker and the torchlight keeps breathing while it
    // dims. Steady lights scale from what they were when the sequence began.
    void ApplyLightFactor()
    {
        for (int i = 0; i < DimLights.Count && i < lightIntensities.Count; i++)
        {
            Light light = DimLights[i];
            if (light == null)
                continue;
            light.intensity = lightFlickers[i] ? light.intensity * lightFactor : lightIntensities[i] * lightFactor;
        }

        for (int i = 0; i < litCopies.Count; i++)
        {
            Light light = litCopies[i];
            if (light == null)
                continue;
            bool flickers = light.TryGetComponent(out TorchFlickerLight flicker) && flicker.isActiveAndEnabled;
            light.intensity = (flickers ? light.intensity : litIntensities[i]) * rewardLight;
        }
    }

    // The reward area's lights, standing round the dropped altar as they stand round the reward screen's.
    void CopyRewardLights()
    {
        rewardLight = 0f;
        Quaternion toAltar = altarRotation * Quaternion.Inverse(RewardAltar.rotation);
        foreach (Light source in RewardLights)
        {
            if (source == null || !source.enabled || !source.gameObject.activeSelf)
                continue;
            Light copy = Instantiate(source, transform);
            copy.name = source.name + " (drop)";
            copy.transform.SetPositionAndRotation(altarPosition + toAltar * (source.transform.position - RewardAltar.position),
                toAltar * source.transform.rotation);
            if (copy.TryGetComponent(out TorchFlickerLight flicker))
                flicker.RecalculateBaseline(); // it read its place as it was made
            litCopies.Add(copy);
            litIntensities.Add(source.intensity);
            copy.intensity = source.intensity;
        }
    }

    void ClearRewardLights()
    {
        foreach (Light copy in litCopies)
            if (copy != null)
                Destroy(copy.gameObject);
        litCopies.Clear();
        litIntensities.Clear();
        rewardLight = 0f;
    }

    void RecordFlyers()
    {
        flyers.Clear();
        if (PlayerPortrait != null && PlayerPortrait.gameObject.activeInHierarchy)
            AddFlyer(PlayerPortrait);
        foreach (Transform target in LaunchObjects)
            if (target != null && target.gameObject.activeInHierarchy)
                AddFlyer(target);
        foreach (Transform parent in LaunchChildrenOf)
        {
            if (parent == null || !parent.gameObject.activeInHierarchy)
                continue;
            foreach (Transform child in parent)
                if (child.gameObject.activeInHierarchy && child.GetComponentInChildren<Renderer>() != null)
                    AddFlyer(child);
        }
        // Cards lying elsewhere: the spell that struck the killing blow is still held up over the board.
        if (View.Instance != null)
            foreach (ViewCard card in View.Instance.CardMap.Values)
                if (card != null && card.gameObject.activeInHierarchy && !flyers.Exists(f => card.transform.IsChildOf(f.Transform)))
                    AddFlyer(card.transform);
    }

    void AddFlyer(Transform target)
    {
        foreach (Flyer existing in flyers)
            if (existing.Transform == target)
                return;
        flyers.Add(new Flyer { Transform = target, LocalPosition = target.localPosition, LocalRotation = target.localRotation });
    }

    float Range(Vector2 range) => Mathf.Lerp(range.x, range.y, (float)random.NextDouble());

    Vector3 RandomAxis()
    {
        Vector3 axis = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f);
        return axis.sqrMagnitude < 0.0001f ? Vector3.forward : axis.normalized;
    }

    void HopPortrait()
    {
        Flyer portrait = flyers.Find(f => f.Transform == PlayerPortrait);
        if (portrait == null || portrait.Transform == null)
            return;

        // Board space: the altar's forward runs up the screen, its up off the board toward the camera.
        Vector3 boardUp = Altar.forward;
        Vector3 towardCamera = Altar.up;
        Launch(portrait, boardUp * HopUpSpeed + towardCamera * HopTowardCamera, -boardUp * HopGravity, Altar.right, HopSpin);
    }

    void Impact()
    {
        if (Thud != null && View.Instance != null && View.Instance.AudioHandler != null)
            View.Instance.AudioHandler.PlayOneShot(Thud, ThudVolume);
        if (ShakeIntensity > 0f)
            ScreenShakeHandler.Shake(combatCamera, ShakeIntensity, ShakeDuration);

        foreach (Flyer flyer in flyers)
            if (!flyer.Flying && flyer.Transform != null)
                LaunchFromAltar(flyer);

        // The whole object: a lane's carved edge is drawn by its LaneEdge, not by a renderer
        foreach (GameObject part in HideAtImpact)
        {
            if (part == null || !part.activeSelf)
                continue;
            part.SetActive(false);
            hidden.Add(part);
        }

        PaintImpactDust();
        ThrowShards();
    }

    // A point on the rim of the altar's footprint at board level, and the outward direction there (in the board plane).
    // edge01 runs once round the rim.
    void FootprintRim(float edge01, out Vector3 point, out Vector3 outward)
    {
        Vector3 up = altarRotation * Vector3.up, right = altarRotation * Vector3.right, forward = altarRotation * Vector3.forward;
        float w = footprint.x, h = footprint.y;
        float d = Mathf.Repeat(edge01, 1f) * 4f * (w + h);
        Vector2 p, n;
        if (d < 2f * w) { p = new Vector2(-w + d, -h); n = new Vector2(0, -1); }
        else if ((d -= 2f * w) < 2f * h) { p = new Vector2(w, -h + d); n = new Vector2(1, 0); }
        else if ((d -= 2f * h) < 2f * w) { p = new Vector2(w - d, h); n = new Vector2(0, 1); }
        else { d -= 2f * w; p = new Vector2(-w, h - d); n = new Vector2(-1, 0); }
        // Fan the corners outward
        Vector2 outward2 = (n + p / new Vector2(Mathf.Max(w, 0.01f), Mathf.Max(h, 0.01f)) * 0.35f).normalized;
        Vector3 board = altarPosition - up * baseDepth;
        point = board + right * p.x + forward * p.y;
        outward = (right * outward2.x + forward * outward2.y).normalized;
    }

    // A ring of dust kicked out from under the altar's foot, rolling outward along the floor and thinning away: the
    // card reward's battle smoke strokes, so the puff becomes the haze of the screen it leads into.
    void PaintImpactDust()
    {
        if (DustMaterial == null || DustCount <= 0)
            return;
        if (dustSprites == null || dustSprites.Length == 0)
            dustSprites = Resources.LoadAll<Sprite>(DustSprites);
        if (dustSprites.Length == 0)
            return;

        Vector3 towardCamera = altarRotation * Vector3.up;
        for (int i = 0; i < DustCount; i++)
        {
            FootprintRim((i + (float)random.NextDouble() * 0.8f) / DustCount, out Vector3 point, out Vector3 outward);
            GameObject go = new GameObject("Dust");
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = DustMaterial;
            renderer.sprite = dustSprites[random.Next(dustSprites.Length)];
            float size = Range(DustSize) / Mathf.Max(0.0001f, renderer.sprite.bounds.size.x);
            go.transform.localScale = new Vector3(size * (random.NextDouble() < 0.5 ? -1f : 1f), size * DustStretch, size);

            dust.Add(new Dust
            {
                Renderer = renderer,
                Start = point + towardCamera * Range(new Vector2(0.3f, 1f)),
                Travel = outward * Range(DustTravel) + towardCamera * Range(new Vector2(0.3f, 1.2f)),
                StartTime = clock + Range(new Vector2(0f, 0.05f)),
                Opacity = Range(DustOpacity),
                Seed = (float)random.NextDouble(),
            });
        }
        UpdateDust();
    }

    void UpdateDust()
    {
        Vector3 boardUp = altarRotation * Vector3.up;
        for (int i = dust.Count - 1; i >= 0; i--)
        {
            Dust d = dust[i];
            float t = Mathf.Max(0f, clock - d.StartTime);
            if (d.Renderer == null || t >= DustPaint + DustWipe)
            {
                if (d.Renderer != null)
                    Destroy(d.Renderer.gameObject);
                dust.RemoveAt(i);
                continue;
            }
            // Thrown out fast, settling: most of the travel in the first half second
            float travel = 1f - Mathf.Exp(-t * 5f);
            Vector3 position = d.Start + d.Travel * travel;
            d.Renderer.transform.position = position;

            // Flat on the board, across its travel (the sprites' length is their local y). Facing the camera, the lower half
            // of a stroke dipped under the board and was cut off in a straight line.
            Vector3 along = Vector3.ProjectOnPlane(d.Travel, boardUp).normalized;
            d.Renderer.transform.rotation = Quaternion.LookRotation(-boardUp, Vector3.Cross(boardUp, along));

            float reveal = DustPaint > 0f ? BrushStroke.EaseOutCubic(Mathf.Clamp01(t / DustPaint)) : 1f;
            float erase = DustWipe > 0f ? BrushStroke.EaseOutCubic(Mathf.Clamp01((t - DustPaint * 0.5f) / DustWipe)) : 0f;
            d.Renderer.color = BrushStroke.EncodeState(reveal, erase, d.Seed, d.Opacity);
        }
    }

    void ClearDust()
    {
        foreach (Dust d in dust)
            if (d.Renderer != null)
                Destroy(d.Renderer.gameObject);
        dust.Clear();
    }

    // Chips of the altar's glaze knocked off by the landing, flung out low with the board pieces.
    void ThrowShards()
    {
        if (ShardMaterial == null || ShardCount <= 0)
            return;
        Vector3 towardCamera = altarRotation * Vector3.up;
        for (int i = 0; i < ShardCount; i++)
        {
            FootprintRim((i + (float)random.NextDouble()) / ShardCount, out Vector3 point, out Vector3 outward);
            GameObject go = new GameObject("Shard");
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = BuildShardMesh();
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ShardMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            float size = Range(ShardSize);
            Shard shard = new Shard
            {
                Transform = go.transform,
                StartPosition = point + towardCamera * Range(new Vector2(0.5f, 2.5f)),
                StartRotation = Quaternion.LookRotation(outward, towardCamera) * Quaternion.Euler(Range(new Vector2(-40f, 40f)), 0f, Range(new Vector2(-40f, 40f))),
                Velocity = (Quaternion.AngleAxis(Range(new Vector2(-25f, 25f)), towardCamera) * outward) * Range(ShardSpeed) + towardCamera * Range(ShardLift),
                Gravity = -towardCamera * ShardGravity,
                SpinAxis = RandomAxis(),
                SpinSpeed = Range(ShardSpin),
                StartTime = clock,
                Scale = Vector3.one * size,
            };
            go.transform.SetPositionAndRotation(shard.StartPosition, shard.StartRotation);
            go.transform.localScale = shard.Scale;
            shards.Add(shard);
        }
    }

    // A flat, irregular chip one unit across: black glaze on its two faces, terracotta (fired clay) on the broken edge.
    // Samples the band frame atlas's solid black and terracotta.
    Mesh BuildShardMesh()
    {
        int sides = random.Next(4, 7);
        float thickness = Range(new Vector2(0.12f, 0.2f));
        float start = (float)random.NextDouble() * 360f;
        Vector3[] rim = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float angle = (start + 360f * (i + Range(new Vector2(-0.3f, 0.3f))) / sides) * Mathf.Deg2Rad;
            float radius = 0.5f * Range(new Vector2(0.55f, 1f));
            rim[i] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }

        Vector2 glaze = new Vector2(0.75f, 0.25f), clay = new Vector2(0.75f, 0.75f);
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        Vector3 top = Vector3.up * thickness * 0.5f;
        foreach (int face in new[] { 1, -1 })
        {
            int b = vertices.Count;
            for (int i = 0; i < sides; i++) { vertices.Add(rim[i] + top * face); normals.Add(Vector3.up * face); uvs.Add(glaze); }
            for (int i = 1; i < sides - 1; i++)
            {
                // Front faces are the ones whose cross(v1 - v0, v2 - v0) points along the normal
                bool along = Vector3.Dot(Vector3.Cross(rim[i] - rim[0], rim[i + 1] - rim[0]), Vector3.up * face) > 0f;
                if (along) { triangles.Add(b); triangles.Add(b + i); triangles.Add(b + i + 1); }
                else { triangles.Add(b); triangles.Add(b + i + 1); triangles.Add(b + i); }
            }
        }
        for (int i = 0; i < sides; i++)
        {
            Vector3 a = rim[i], c = rim[(i + 1) % sides];
            Vector3 normal = Vector3.Cross(c - a, Vector3.up).normalized;
            if (Vector3.Dot(normal, (a + c) * 0.5f) < 0f) normal = -normal;
            int b = vertices.Count;
            vertices.Add(a + top); vertices.Add(c + top); vertices.Add(c - top); vertices.Add(a - top);
            for (int k = 0; k < 4; k++) { normals.Add(normal); uvs.Add(clay); }
            if (Vector3.Dot(Vector3.Cross(vertices[b + 1] - vertices[b], vertices[b + 2] - vertices[b]), normal) > 0f)
            { triangles.Add(b); triangles.Add(b + 1); triangles.Add(b + 2); triangles.Add(b); triangles.Add(b + 2); triangles.Add(b + 3); }
            else
            { triangles.Add(b); triangles.Add(b + 2); triangles.Add(b + 1); triangles.Add(b); triangles.Add(b + 3); triangles.Add(b + 2); }
        }

        Mesh mesh = new Mesh { name = "AltarShard" };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    void UpdateShards()
    {
        for (int i = shards.Count - 1; i >= 0; i--)
        {
            Shard shard = shards[i];
            float t = clock - shard.StartTime;
            if (shard.Transform == null || t >= ShardLife)
            {
                RemoveShard(i);
                continue;
            }
            shard.Transform.position = shard.StartPosition + shard.Velocity * t + 0.5f * shard.Gravity * t * t;
            shard.Transform.rotation = Quaternion.AngleAxis(shard.SpinSpeed * t, shard.SpinAxis) * shard.StartRotation;
            float left = ShardLife - t;
            shard.Transform.localScale = shard.Scale * (ShardShrink > 0f ? Mathf.Clamp01(left / ShardShrink) : 1f);
        }
    }

    void RemoveShard(int index)
    {
        Shard shard = shards[index];
        shards.RemoveAt(index);
        if (shard.Transform == null)
            return;
        MeshFilter filter = shard.Transform.GetComponent<MeshFilter>();
        if (filter != null && filter.sharedMesh != null)
            Destroy(filter.sharedMesh);
        Destroy(shard.Transform.gameObject);
    }

    void ClearShards()
    {
        for (int i = shards.Count - 1; i >= 0; i--)
            RemoveShard(i);
    }

    void LaunchFromAltar(Flyer flyer)
    {
        Vector3 towardCamera = Altar.up;
        Vector3 boardRight = Altar.right;
        Vector3 boardUp = Altar.forward;
        Vector3 offset = flyer.Transform.position - altarPosition;
        Vector3 flat = boardRight * Vector3.Dot(offset, boardRight) + boardUp * Vector3.Dot(offset, boardUp);
        Vector3 direction = flat.sqrMagnitude > 0.01f ? flat.normalized : boardUp;
        // Things under or near the altar fly hardest.
        float nearness = Mathf.Clamp01(1f - flat.magnitude / Mathf.Max(1f, footprint.magnitude * 1.5f));
        float speed = Range(LaunchSpeed) * Mathf.Lerp(1f, NearBoost, nearness);
        Vector3 velocity = direction * speed + towardCamera * Range(LaunchLift);
        Launch(flyer, velocity, -towardCamera * LaunchGravity, RandomAxis(), Range(LaunchSpin));
    }

    void Launch(Flyer flyer, Vector3 velocity, Vector3 gravity, Vector3 spinAxis, float spinSpeed)
    {
        flyer.StartPosition = flyer.Transform.position;
        flyer.StartRotation = flyer.Transform.rotation;
        flyer.Velocity = velocity;
        flyer.Gravity = gravity;
        flyer.SpinAxis = spinAxis;
        flyer.SpinSpeed = spinSpeed;
        flyer.StartTime = clock;
        flyer.Flying = true;
    }

    void LateUpdate()
    {
        if (!IsPlaying)
            return;

        ApplyLightFactor();
        UpdateShards();
        UpdateDust();

        foreach (Flyer flyer in flyers)
        {
            if (!flyer.Flying || flyer.Transform == null)
                continue;

            float t = clock - flyer.StartTime;
            flyer.Transform.position = flyer.StartPosition + flyer.Velocity * t + 0.5f * flyer.Gravity * t * t;
            flyer.Transform.rotation = Quaternion.AngleAxis(flyer.SpinSpeed * t, flyer.SpinAxis) * flyer.StartRotation;
        }
    }

    // The altar's footprint (half extents along its right and forward) and how far its base sits below its origin,
    // measured from its renderers at the landing pose.
    Vector2 footprint;
    float baseDepth;

    void MeasureAltar()
    {
        Altar.SetPositionAndRotation(altarPosition, altarRotation);
        Vector3 up = altarRotation * Vector3.up, right = altarRotation * Vector3.right, forward = altarRotation * Vector3.forward;
        float minUp = 0f, maxRight = 0f, maxForward = 0f;
        foreach (Renderer renderer in Altar.GetComponentsInChildren<Renderer>())
        {
            Bounds b = renderer.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 local = corner - altarPosition;
                minUp = Mathf.Min(minUp, Vector3.Dot(local, up));
                maxRight = Mathf.Max(maxRight, Mathf.Abs(Vector3.Dot(local, right)));
                maxForward = Mathf.Max(maxForward, Mathf.Abs(Vector3.Dot(local, forward)));
            }
        }
        footprint = new Vector2(maxRight, maxForward);
        baseDepth = -minUp;
    }

    // Anything standing proud of the board (the enemy's hand floats in front of the back wall) is knocked away as
    // the falling altar reaches it, instead of the altar passing through it before the impact.
    void KnockAwayReached(float baseHeight)
    {
        Vector3 up = altarRotation * Vector3.up, right = altarRotation * Vector3.right, forward = altarRotation * Vector3.forward;
        Vector3 boardPoint = altarPosition - up * baseDepth;
        foreach (Flyer flyer in flyers)
        {
            if (flyer.Flying || flyer.Transform == null)
                continue;
            Vector3 offset = flyer.Transform.position - boardPoint;
            if (Mathf.Abs(Vector3.Dot(offset, right)) > footprint.x * 1.05f || Mathf.Abs(Vector3.Dot(offset, forward)) > footprint.y * 1.05f)
                continue;
            if (Vector3.Dot(offset, up) < baseHeight)
                continue;
            LaunchFromAltar(flyer);
        }
    }

    void PoseFallingAltar(float progress)
    {
        Vector3 up = altarRotation * Vector3.up;
        Vector3 forward = altarRotation * Vector3.forward;
        Altar.position = altarPosition + (up * FallHeight + forward * FallSlide) * (1f - progress);
        Altar.rotation = altarRotation * Quaternion.Euler(FallTilt * (1f - progress));
    }

    // The reward camera's pose relative to the reward altar, carried over to the dropped altar (rotation and offset
    // only: both altars have the same scale, so the same offset gives the same framing).
    void RewardCameraPose(out Vector3 position, out Quaternion rotation)
    {
        Quaternion toAltar = altarRotation * Quaternion.Inverse(RewardAltar.rotation);
        Vector3 offset = RewardCamera.transform.position - RewardAltar.position;
        position = altarPosition + toAltar * offset;
        rotation = toAltar * RewardCamera.transform.rotation;
    }

    void Restore()
    {
        ClearShards();
        ClearDust();
        ClearRewardLights();
        foreach (GameObject part in hidden)
            if (part != null)
                part.SetActive(true);
        hidden.Clear();
        foreach (Flyer flyer in flyers)
        {
            if (flyer.Transform == null)
                continue;
            flyer.Transform.localPosition = flyer.LocalPosition;
            flyer.Transform.localRotation = flyer.LocalRotation;
            flyer.Flying = false;
        }
        flyers.Clear();

        lightFactor = 1f;
        for (int i = 0; i < DimLights.Count && i < lightIntensities.Count; i++)
            if (DimLights[i] != null && !lightFlickers[i])
                DimLights[i].intensity = lightIntensities[i];
        if (combatCamera != null)
        {
            combatCamera.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
            combatCamera.fieldOfView = cameraFov;
        }

        Altar.SetPositionAndRotation(altarPosition, altarRotation);
        Altar.gameObject.SetActive(false);
        if (UpLight != null)
            UpLight.gameObject.SetActive(false);
    }
}
