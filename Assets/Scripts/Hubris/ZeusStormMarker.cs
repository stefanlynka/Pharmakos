using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The storm over the Tallest Tree (Zeus's god rule, TallestTreeEffectDef): a painted cloud over each follower Zeus
/// will strike next (or over the player, for bolts with no follower to strike), so the player can see the rule and
/// play around it. View only.
///
/// The clouds only gather once Zeus has arrived, and only on the player's turn: once the animation queue is idle they
/// follow the player's followers with the most attack (so they move when a play lands). On Zeus's turn they hold still,
/// because the model runs ahead of the animations. The bolts come down from them (TallestTreeStrikeVfx), then they are
/// spent until the player's next turn. His first bolt, as he arrives, comes from his portrait instead.
///
/// <see cref="Instance"/> is the first cloud; it makes one more copy of itself (from the same prefab) for every extra
/// bolt the storm has gathered (TallestTreeEffectDef.Bolts). Each copy follows its own target in order of attack.
///
/// Prefab: Resources/Hubris/ZeusStorm (two AmbientStrokes layers: an Ink cloud and Gold glints), loaded by
/// HubrisHud.Ensure.
/// </summary>
public class ZeusStormMarker : MonoBehaviour
{
    const string PrefabPath = "Hubris/ZeusStorm";
    /// <summary>The first cloud (it spawns the others).</summary>
    public static ZeusStormMarker Instance { get; private set; }
    static readonly List<ZeusStormMarker> clouds = new List<ZeusStormMarker>();
    static bool spawningExtra;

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
    [Tooltip("From the player's portrait, when bolts are left over with no follower to strike")]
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

    /// <summary>Which bolt this cloud marks: 0 for the first (the tallest follower), 1 for the next...</summary>
    int index;
    /// <summary>The ID of the follower (or player) this cloud is over, -1 for none.</summary>
    int targetID = -1;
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

    /// <summary>The Tallest Tree's bolts have come down: every cloud is spent until the player's next turn.</summary>
    public static void OnStrike()
    {
        foreach (ZeusStormMarker cloud in clouds)
            cloud.spent = true;
    }

    /// <summary>The showing cloud over this target (by ID), else any showing cloud, else null.</summary>
    public static ZeusStormMarker CloudOver(int id)
    {
        ZeusStormMarker any = null;
        foreach (ZeusStormMarker cloud in clouds)
        {
            if (!cloud.Visible) continue;
            if (cloud.targetID == id) return cloud;
            if (any == null) any = cloud;
        }
        return any;
    }

    void Awake()
    {
        if (spawningExtra)
        {
            index = clouds.Count;
            clouds.Add(this);
        }
        else
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            index = 0;
            clouds.Insert(0, this);
        }
        if (GlintLight != null) glintLightPeak = GlintLight.intensity;
        ApplyStrength(0f, 0f);
    }

    void OnDestroy()
    {
        clouds.Remove(this);
        if (Instance != this)
            return;
        Instance = null;
        // The extra clouds go with the first one.
        foreach (ZeusStormMarker cloud in new List<ZeusStormMarker>(clouds))
            if (cloud != null)
                Destroy(cloud.gameObject);
        clouds.Clear();
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        bool zeus = ZeusThreatens();
        bool playersTurn = zeus && PlayersTurnSettled();

        // One cloud per target: the first cloud makes more as the storm gathers (they're kept, and fade when unused).
        if (this == Instance && playersTurn)
        {
            int needed = Targets(null);
            for (int i = clouds.Count; i < needed; i++)
                SpawnExtra();
        }

        // A new turn of the player's re-forms the clouds.
        if (spent && playersTurn)
            spent = false;

        bool hasTarget = false;
        Vector3 target = transform.position;
        if (playersTurn)
        {
            hasTarget = TryTarget(out target, out int id);
            if (hasTarget)
                targetID = id;
            else
                placed = false;
        }
        if (!zeus)
        {
            placed = false;
            targetID = -1;
        }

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

        glintAge += dt;
        if (want && Time.time >= nextGlint)
        {
            glintAge = 0f;
            nextGlint = Time.time + UnityEngine.Random.Range(GlintGap.x, GlintGap.y);
        }

        ApplyStrength(Mathf.SmoothStep(0f, 1f, strength), Glint(glintAge / Mathf.Max(0.01f, GlintLength)));
    }

    void SpawnExtra()
    {
        // From the prefab, not this object: its painted strokes are runtime children that a copy would duplicate.
        GameObject prefab = Resources.Load<GameObject>(PrefabPath);
        if (prefab == null)
            return;
        spawningExtra = true;
        try
        {
            GameObject extra = Instantiate(prefab);
            extra.name = prefab.name + " " + (clouds.Count - 1);
        }
        finally
        {
            spawningExtra = false;
        }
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

    /// <summary>Zeus is the one fighting and his arrival has played. (Not while he's only coming: a cloud before he's
    /// on screen read as a mystery.)</summary>
    static bool ZeusThreatens()
    {
        if (!HubrisRules.Enabled || !HubrisHud.InCombat())
            return false;
        HubrisHud hud = HubrisHud.Instance;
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

    /// <summary>
    /// What Zeus's next bolts strike, in order (the followers with the most attack, then the player if bolts are left
    /// over), into <paramref name="into"/> if given. Returns how many targets there are.
    /// </summary>
    static int Targets(List<ITarget> into)
    {
        GameState state = Controller.Instance.CanonGameState;
        var followers = new List<Follower>();
        int leftover = ZeusTargeting.Struck(state.Human, TallestTreeEffectDef.Bolts(state.AI), followers);
        if (into != null)
        {
            into.Clear();
            into.AddRange(followers);
            if (leftover > 0)
                into.Add(state.Human);
        }
        return followers.Count + (leftover > 0 ? 1 : 0);
    }

    bool TryTarget(out Vector3 position, out int id)
    {
        position = transform.position;
        id = -1;
        if (View.Instance == null)
            return false;

        var targets = new List<ITarget>();
        Targets(targets);
        if (index >= targets.Count)
            return false;

        ITarget target = targets[index];
        id = target.GetID();
        if (target is Follower follower)
        {
            if (!View.Instance.TryGetViewFollower(follower, out ViewFollower view) || view == null)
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

/// <summary>
/// The Tallest Tree's bolts: each from the storm cloud over its target when one is showing; when none is (his first
/// bolt, as he arrives), from his portrait like any Lightning. Then the clouds are spent.
/// </summary>
public class TallestTreeStrikeVfx : LightningStrikeVfx
{
    public override void Play(VfxContext context, Action onComplete)
    {
        bool fromClouds = false;
        if (LightningStrikes.Instance != null)
        {
            foreach (int id in TargetIDs)
            {
                ZeusStormMarker cloud = ZeusStormMarker.CloudOver(id);
                ViewTarget view = View.Instance.GetViewTargetByID(id);
                if (cloud == null || view == null)
                    continue;
                Vector3 origin = cloud.transform.position;
                origin.z = OriginZ;
                LightningStrikes.Instance.Strike(origin, new List<Vector3> { view.transform.position });
                fromClouds = true;
            }
        }

        ZeusStormMarker.OnStrike();
        if (fromClouds)
            CompleteAfterHold(onComplete);
        else
            base.Play(context, onComplete);
    }
}
