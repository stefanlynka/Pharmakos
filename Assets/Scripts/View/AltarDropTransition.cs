using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The card reward entrance after a won fight: the HUD fades while the enemy burns, the player's portrait hops off
/// the bottom of the screen, the reward altar falls onto the board, and its impact throws every card, ritual, pile
/// and portrait off the board. The combat camera then glides into the card reward camera's pose relative to the
/// altar, so the swap to the card reward screen (which stands the same altar on the same board) is a short crossfade.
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

    [Header("Light")]
    [Tooltip("DimLights end at this fraction of their intensity.")]
    [Range(0f, 1f)] public float DimTo = 0.45f;
    [Tooltip("The board lights come back to this fraction while the camera moves in (the board is clear by then), so the last frame's light is close to the card reward screen's and the crossfade doesn't jump.")]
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
    readonly List<float> lightIntensities = new List<float>();
    readonly List<bool> lightFlickers = new List<bool>();
    float lightFactor = 1f;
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
        cameraFov = combatCamera.fieldOfView;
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
        float endFov = RewardCamera.fieldOfView;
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
            SetLightFactor(Mathf.Lerp(DimTo, LitAfterImpact, t));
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

        // Hold the last combat frame on screen, swap underneath it, then let it fade.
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
