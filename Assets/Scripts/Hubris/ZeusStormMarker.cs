using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The storm over the Tallest Tree (Zeus's god rule, TallestTreeEffectDef): a painted cloud that hangs over the
/// follower Zeus will strike next, so the player can see the rule and play around it. View only.
///
/// It gathers when the HECATOMB moment has played with Zeus coming, and stays for his fight. On the player's turn it
/// follows their follower with the most attack (once the animation queue is idle, so it moves when a play lands); on
/// Zeus's turn it holds still, because the model runs ahead of the animations. The strike's bolt comes down from it
/// (TallestTreeStrikeVfx), then the cloud is spent until the player's next turn.
///
/// Prefab: Resources/Hubris/ZeusStorm (two AmbientStrokes layers: an Ink cloud and Gold glints), loaded by
/// HubrisHud.Ensure.
/// </summary>
public class ZeusStormMarker : MonoBehaviour
{
    const string PrefabPath = "Hubris/ZeusStorm";
    public static ZeusStormMarker Instance { get; private set; }

    [Header("Layers")]
    [Tooltip("The cloud itself (Ink strokes)")]
    public AmbientStrokes Cloud;
    [Tooltip("Lightning glinting inside it (Gold strokes), flickered by this script")]
    public AmbientStrokes Glints;
    [Tooltip("Optional real light that flickers with each glint, lighting the marked card (its intensity here is the peak)")]
    public Light GlintLight;
    float glintLightPeak = -1f;

    [Header("Placement")]
    [Tooltip("From the marked follower's centre, in world units (a card on the board is about 6.6 wide and 9.1 tall)")]
    public Vector3 FollowerOffset = new Vector3(0f, 5.6f, -1.5f);
    [Tooltip("From the player's portrait, when their row is empty and the bolt will strike them")]
    public Vector3 PlayerOffset = new Vector3(0f, 4.5f, -1.5f);
    [Tooltip("Seconds the cloud takes to drift to a new target")]
    public float FollowTime = 0.35f;

    [Header("Timing")]
    public float FadeIn = 1.2f;
    public float FadeOut = 0.5f;
    [Tooltip("Seconds between glints, picked between x and y")]
    public Vector2 GlintGap = new Vector2(1.5f, 3.5f);
    [Tooltip("Seconds one glint (a double flicker) lasts")]
    public float GlintLength = 0.45f;

    float strength;
    Vector3 velocity;
    bool placed;
    bool spent;
    float nextGlint;
    float glintAge = 99f;

    /// <summary>The cloud is showing (at least partly).</summary>
    public bool Visible => strength > 0.05f;

    public static void Ensure()
    {
        if (Instance != null)
            return;
        GameObject prefab = Resources.Load<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("ZeusStormMarker: no prefab at Resources/" + PrefabPath);
            return;
        }
        Instantiate(prefab).name = prefab.name;
    }

    /// <summary>The Tallest Tree's bolt has come down: the cloud is spent until the player's next turn.</summary>
    public static void OnStrike()
    {
        if (Instance != null)
            Instance.spent = true;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (GlintLight != null) glintLightPeak = GlintLight.intensity;
        ApplyStrength(0f, 0f);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        bool zeus = ZeusThreatens();
        bool playersTurn = zeus && PlayersTurnSettled();

        // A new turn of the player's re-forms the cloud.
        if (spent && playersTurn)
            spent = false;

        bool hasTarget = false;
        Vector3 target = transform.position;
        if (zeus && (playersTurn || !placed))
            hasTarget = TryTarget(out target);

        bool want = zeus && !spent && (hasTarget || placed);
        strength = Mathf.MoveTowards(strength, want ? 1f : 0f, dt / Mathf.Max(0.01f, want ? FadeIn : FadeOut));

        if (hasTarget)
        {
            if (!placed || strength <= 0f)
            {
                transform.position = target;
                velocity = Vector3.zero;
                placed = true;
            }
            else
            {
                transform.position = Vector3.SmoothDamp(transform.position, target, ref velocity, FollowTime);
            }
        }
        if (!zeus)
            placed = false;

        glintAge += dt;
        if (want && Time.time >= nextGlint)
        {
            glintAge = 0f;
            nextGlint = Time.time + UnityEngine.Random.Range(GlintGap.x, GlintGap.y);
        }

        ApplyStrength(Mathf.SmoothStep(0f, 1f, strength), Glint(glintAge / Mathf.Max(0.01f, GlintLength)));
    }

    void ApplyStrength(float cloud, float glint)
    {
        if (Cloud != null) Cloud.Strength = cloud;
        if (Glints != null) Glints.Strength = cloud * glint;
        if (GlintLight != null)
        {
            // The authored intensity is the peak; the runtime value is kept apart from it (read once).
            if (glintLightPeak < 0f) glintLightPeak = GlintLight.intensity;
            GlintLight.intensity = glintLightPeak * cloud * glint;
            GlintLight.enabled = GlintLight.intensity > 0.001f;
        }
    }

    // Flash, dip, flash, then fade: the flicker of lightning inside a cloud.
    static float Glint(float u)
    {
        if (u >= 1f) return 0f;
        if (u < 0.1f) return u / 0.1f;
        if (u < 0.2f) return 1f - 0.8f * (u - 0.1f) / 0.1f;
        if (u < 0.3f) return 0.2f + 0.8f * (u - 0.2f) / 0.1f;
        return 1f - (u - 0.3f) / 0.7f;
    }

    /// <summary>Zeus is coming (the HECATOMB moment has played) or is the one fighting (his arrival has played).</summary>
    static bool ZeusThreatens()
    {
        if (!HubrisRules.Enabled || !HubrisHud.InCombat())
            return false;
        HubrisHud hud = HubrisHud.Instance;
        bool comingShown = hud != null ? hud.IreShown : HubrisRules.IrePending;
        if (comingShown && HubrisRules.Rival == "Zeus")
            return true;
        bool arrivedShown = hud == null || hud.GodShown;
        return arrivedShown && HubrisRules.GodFight && HubrisRules.CurrentGod == "Zeus";
    }

    /// <summary>It's the player's turn and every animation has played, so the board on screen is the model's.</summary>
    static bool PlayersTurnSettled()
    {
        GameState state = Controller.Instance.CanonGameState;
        if (state.CurrentPlayer == null || !state.CurrentPlayer.IsHuman)
            return false;
        AnimationHandler animations = View.Instance != null ? View.Instance.AnimationHandler : null;
        return animations == null || (animations.AnimationActionQueue.Count == 0 && !AnimationHandler.IsAnimating);
    }

    bool TryTarget(out Vector3 position)
    {
        position = transform.position;
        if (View.Instance == null)
            return false;

        Player human = Controller.Instance.CanonGameState.Human;
        Follower tallest = ZeusTargeting.Tallest(human);
        if (tallest != null)
        {
            if (!View.Instance.TryGetViewFollower(tallest, out ViewFollower view) || view == null)
                return false;
            position = view.transform.position + FollowerOffset;
            return true;
        }
        if (View.Instance.Player1 == null)
            return false;
        position = View.Instance.Player1.transform.position + PlayerOffset;
        return true;
    }
}

/// <summary>The Tallest Tree's bolt: from Zeus's storm cloud when it's showing, and the cloud is spent.</summary>
public class TallestTreeStrikeVfx : LightningStrikeVfx
{
    public override void Play(VfxContext context, Action onComplete)
    {
        ZeusStormMarker storm = ZeusStormMarker.Instance;
        if (storm != null && storm.Visible && LightningStrikes.Instance != null && TargetIDs.Count > 0)
        {
            Vector3 origin = storm.transform.position;
            origin.z = OriginZ;
            List<Vector3> points = new List<Vector3>();
            foreach (int id in TargetIDs)
            {
                ViewTarget view = View.Instance.GetViewTargetByID(id);
                if (view != null)
                    points.Add(view.transform.position);
            }
            if (points.Count > 0)
                LightningStrikes.Instance.Strike(origin, points);
            ZeusStormMarker.OnStrike();
            CompleteAfterHold(onComplete);
            return;
        }

        ZeusStormMarker.OnStrike();
        base.Play(context, onComplete);
    }
}
