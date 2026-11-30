using TMPro;
using UnityEngine;

public class ViewRitual : ViewTarget
{
    public Ritual Ritual;
    public TextMeshPro BloodText;
    public TextMeshPro BonesText;
    public TextMeshPro CropsText;
    public TextMeshPro ScrollsText;

    public TextMeshPro Title;
    public TextMeshPro Description;

    public MeshHighlightEffect MeshHighlightEffect;
    [SerializeField] Transform altarRoot;

    public Light Spotlight;

    [Header("Spotlight")]
    [Tooltip("The Spotlight's own Inner/Outer angles are the resting cone. The flare widens them by these amounts.")]
    [SerializeField] float flareInnerIncrease = 10f;
    [SerializeField] float flareOuterIncrease = 15f;
    [SerializeField] float unusableIntensity = 150f;
    [SerializeField] float flareIntensity = 500f;
    [SerializeField] float usableIntensity = 250f;
    [Tooltip("While usable and not selected, intensity oscillates between Usable Intensity and this value.")]
    [SerializeField] float usablePulseIntensity = 350f;
    [Tooltip("Full oscillation cycles per second while usable and not selected.")]
    [SerializeField] float usablePulseSpeed = 0.5f;
    [SerializeField] float flareUpDuration = 0.18f;
    [SerializeField] float flareSettleDuration = 0.5f;
    [SerializeField] float dimDuration = 0.35f;
    [Tooltip("Fixed intensity for rituals shown outside combat (rewards, Styx, play history).")]
    [SerializeField] float displayIntensity = 50f;

    [Header("Use Pulse")]
    [SerializeField] float usePulseScale = 1.2f;
    [SerializeField] float usePulseDuration = 0.5f;
    [Tooltip("Spotlight intensity at the peak of an enemy use pulse.")]
    [SerializeField] float usePulseIntensity = 600f;
    [Tooltip("Portion of the pulse spent rising. The rest eases back to rest.")]
    [SerializeField] float usePulseRisePortion = 0.28f;

    [Header("Hover")]
    [SerializeField] float hoverScaleMultiplier = 1.1f;
    [Tooltip("Which side of this ritual the hover summary popup appears on.")]
    public PopupPosition SummaryPosition = PopupPosition.Above;

    /// <summary>While true, no ritual shows its hover summary (e.g. while one is being dragged).</summary>
    public static bool HoverSummariesSuppressed;

    [Header("Idle Rattle")]
    [SerializeField] float rattleIntervalMin = 4f;
    [SerializeField] float rattleIntervalMax = 6f;
    [SerializeField] float rattleDuration = 0.1f;
    [SerializeField] float rattleAngleDegrees = 1.75f;
    [Tooltip("Multiplier for rattle angle and shake speed. 0 = none, 1 = default.")]
    [SerializeField] float rattleIntensity = 1f;

    bool isHighlightActive;
    Vector3 defaultLocalScale;
    Transform hoverScaleTarget;
    Vector3 hoverScaleTargetDefault;
    bool isHoverSummaryShown;

    public Transform rattleTarget;
    Quaternion defaultRattleLocalRotation;
    bool hasDefaultRattleRotation;
    bool isRattling;
    float nextRattleAt = -1f;
    float rattleEndTime;

    enum SpotlightPhase
    {
        Hold,
        FlareUp,
        Settle,
        Dim,
    }

    struct SpotlightProfile
    {
        public float Inner;
        public float Outer;
        public float Intensity;

        public static SpotlightProfile Lerp(SpotlightProfile a, SpotlightProfile b, float t)
        {
            return new SpotlightProfile
            {
                Inner = Mathf.Lerp(a.Inner, b.Inner, t),
                Outer = Mathf.Lerp(a.Outer, b.Outer, t),
                Intensity = Mathf.Lerp(a.Intensity, b.Intensity, t),
            };
        }
    }

    SpotlightPhase spotlightPhase = SpotlightPhase.Hold;
    bool spotlightIsUsable;
    SpotlightProfile spotlightFrom;
    float spotlightElapsed;
    float pulseTime;
    float pulseWeight;
    const float PulseBlendDuration = 0.25f;

    float usePulseTime = -1f;
    float usePulseWeight;
    float usePulseBaseIntensity;
    bool restoreUsePulseIntensity;

    // The Spotlight's authored cone, read once before any state animation touches it.
    float baseInnerAngle;
    float baseOuterAngle;

    void Awake()
    {
        if (Spotlight != null)
        {
            baseInnerAngle = Spotlight.innerSpotAngle;
            baseOuterAngle = Spotlight.spotAngle;
        }

        defaultLocalScale = transform.localScale;
        EnsureMeshHighlight();
        SetHighlight(false);
        ApplySpotlight(RestingSpotlight());
    }

    void OnEnable()
    {
        spotlightIsUsable = false;
        spotlightPhase = SpotlightPhase.Hold;
        ApplySpotlight(RestingSpotlight());
    }

    void LateUpdate()
    {
        AdvanceUsePulse();
        UpdateHoverScale();
        UpdateHoverSummary();
        UpdateIdleRattle();
        UpdateSpotlight();
        ApplyUsePulseSpotlight();
    }

    void OnDisable()
    {
        if (isHighlightActive)
            SetHighlight(false);

        HideHoverSummary();
        StopIdleRattle(resetSchedule: true);
        if (spotlightIsUsable)
            NotifyRitualFlame(false);
        spotlightIsUsable = false;
        spotlightPhase = SpotlightPhase.Hold;
        CancelUsePulse();
    }

    public void Init(Ritual ritual, bool clickable = true)
    {
        HideHoverSummary();
        EnsureMeshHighlight();
        Ritual = ritual;
        Target = Ritual;

        OnClick = RitualClicked;
        Refresh();

        BoxCollider collider = GetComponent<BoxCollider>();
        if (collider != null) collider.enabled = clickable;
    }

    public void SetDisplayScale(Vector3 scale)
    {
        defaultLocalScale = scale;
        transform.localScale = scale;
    }

    public void Refresh()
    {
        gameObject.SetActive(Ritual != null);

        if (Ritual == null)
        {
            Title.text = "";
            Description.text = "";
            transform.localScale = defaultLocalScale;
            ResetHoverScale();
            HideHoverSummary();
            return;
        }

        LibraryRecord.NoteRitual(Ritual);
        Title.text = Ritual.Name;
        Description.text = Ritual.Description;
        ApplyAltarStyle();

        BloodText.text = Ritual.GetCost(OfferingType.Blood).ToString();
        BonesText.text = Ritual.GetCost(OfferingType.Bone).ToString();
        CropsText.text = Ritual.GetCost(OfferingType.Crop).ToString();
        ScrollsText.text = Ritual.GetCost(OfferingType.Scroll).ToString();
    }

    // Dresses the altar in its god's style (AltarStyle): the materials of the altar kit mesh and the colour of the
    // rules text. Altars that aren't the kit mesh (same slot count as the style) are left as authored.
    void ApplyAltarStyle()
    {
        AltarStyle style = AltarStyle.For(Ritual);
        if (style == null)
            return;

        Transform root = ResolveAltarRoot();
        MeshRenderer altarRenderer = root != null ? root.GetComponent<MeshRenderer>() : null;
        if (altarRenderer == null || altarRenderer.sharedMaterials.Length != style.Materials.Length)
            return;

        altarRenderer.sharedMaterials = style.Materials;
        if (Description != null)
        {
            // The prefab's text material is the default; a style can swap in its own (e.g. heavier for dark text).
            if (defaultTextMaterial == null)
                defaultTextMaterial = Description.fontSharedMaterial;
            Material textMaterial = style.TextMaterial != null ? style.TextMaterial : defaultTextMaterial;
            if (Description.fontSharedMaterial != textMaterial)
                Description.fontSharedMaterial = textMaterial;
            // TMP 3.0 feeds vertex colours to its shaders unconverted, so in a Linear project a dark colour shows up
            // much lighter than authored (#3F0000 renders near #890000). Convert, so the altar shows the style's colour.
            Color textColor = style.TextColor;
            if (QualitySettings.activeColorSpace == ColorSpace.Linear)
                textColor = new Color(Mathf.GammaToLinearSpace(textColor.r), Mathf.GammaToLinearSpace(textColor.g),
                    Mathf.GammaToLinearSpace(textColor.b), textColor.a);
            Description.color = textColor;
        }
    }

    Material defaultTextMaterial;

    public void SetHighlight(bool active)
    {
        if (isHighlightActive == active)
            return;

        isHighlightActive = active;

        // Kit altars burn with AltarFlame; older altar models fall back to the shell-based MeshHighlightEffect.
        Transform root = ResolveAltarRoot();
        AltarFlame flame = root != null ? root.GetComponent<AltarFlame>() : null;
        if (flame != null)
        {
            flame.SetActive(active);
            return;
        }

        EnsureMeshHighlight();
        if (MeshHighlightEffect != null)
            MeshHighlightEffect.SetActive(active);
    }

    public void RitualClicked(ViewTarget viewTarget)
    {
        ViewEventHandler.Instance.FireRitualClicked(viewTarget);
    }

    public void UpdateRitual()
    {
        bool highlight = false;
        if (View.Instance.SelectionHandler.SelectedRitual != null)
        {
            if (View.Instance.SelectionHandler.SelectedRitual == this)
                highlight = true;
        }
        else if (Ritual != null && Ritual.Owner.IsHuman && CanUseFromDisplayedOfferings() && View.Instance.IsInteractible)
        {
            highlight = true;
        }

        SetHighlight(highlight);
    }

    public void SyncOfferingReadyState()
    {
        UpdateSpotlight();
        ApplyUsePulseSpotlight();
    }

    public void PlayUsePulse()
    {
        if (usePulseTime < 0f && Spotlight != null)
            usePulseBaseIntensity = Spotlight.intensity;

        usePulseTime = 0f;
        restoreUsePulseIntensity = Spotlight != null;
    }

    public bool HasDisplayedOfferings()
    {
        if (Ritual == null || Ritual.Owner == null)
            return false;

        if (Ritual.Owner.FreeRituals)
            return true;

        if (View.Instance == null)
            return Ritual.Owner.CanPayForRitual(Ritual);

        ViewPlayer viewPlayer = View.Instance.GetViewPlayer(Ritual.Owner);
        if (viewPlayer == null || viewPlayer.ViewResources == null)
            return Ritual.Owner.CanPayForRitual(Ritual);

        return viewPlayer.ViewResources.HasDisplayedOfferingsFor(Ritual);
    }

    bool CanUseFromDisplayedOfferings()
    {
        return HasDisplayedOfferings() && Ritual != null && Ritual.CanPlay();
    }

    bool IsAffordableByPlayer()
    {
        return Ritual != null
            && Ritual.Owner != null
            && Ritual.Owner.IsHuman
            && HasDisplayedOfferings();
    }

    SpotlightProfile UnusableSpotlight()
    {
        return new SpotlightProfile
        {
            Inner = baseInnerAngle,
            Outer = baseOuterAngle,
            Intensity = unusableIntensity,
        };
    }

    SpotlightProfile FlareSpotlight()
    {
        return new SpotlightProfile
        {
            Inner = baseInnerAngle + flareInnerIncrease,
            Outer = baseOuterAngle + flareOuterIncrease,
            Intensity = flareIntensity,
        };
    }

    SpotlightProfile UsableSpotlight()
    {
        return new SpotlightProfile
        {
            Inner = baseInnerAngle,
            Outer = baseOuterAngle,
            Intensity = usableIntensity,
        };
    }

    SpotlightProfile DisplaySpotlight()
    {
        SpotlightProfile profile = UnusableSpotlight();
        profile.Intensity = displayIntensity;
        return profile;
    }

    SpotlightProfile RestingSpotlight()
    {
        return IsCombatRitual() ? UnusableSpotlight() : DisplaySpotlight();
    }

    // Only the rituals on a player's board react to offerings; any other copy is just on display
    bool IsCombatRitual()
    {
        View view = View.Instance;
        return view != null && (IsRitualOf(view.Player1) || IsRitualOf(view.Player2));
    }

    bool IsRitualOf(ViewPlayer viewPlayer)
    {
        return viewPlayer != null && (viewPlayer.ViewMajorRitual == this || viewPlayer.ViewMinorRitual == this);
    }

    SpotlightProfile CurrentSpotlight()
    {
        if (Spotlight == null)
            return UnusableSpotlight();

        return new SpotlightProfile
        {
            Inner = Spotlight.innerSpotAngle,
            Outer = Spotlight.spotAngle,
            Intensity = Spotlight.intensity,
        };
    }

    void ApplySpotlight(SpotlightProfile profile)
    {
        if (Spotlight == null)
            return;

        Spotlight.spotAngle = profile.Outer;
        Spotlight.innerSpotAngle = Mathf.Min(profile.Inner, profile.Outer);
        Spotlight.intensity = profile.Intensity;
    }

    void UpdateSpotlight()
    {
        if (Spotlight == null)
            return;

        if (!IsCombatRitual())
        {
            if (spotlightIsUsable)
            {
                spotlightIsUsable = false;
                NotifyRitualFlame(false);
            }
            spotlightPhase = SpotlightPhase.Hold;
            ApplySpotlight(DisplaySpotlight());
            return;
        }

        bool usable = IsAffordableByPlayer();
        if (usable != spotlightIsUsable)
        {
            spotlightIsUsable = usable;
            spotlightFrom = CurrentSpotlight();
            spotlightElapsed = 0f;
            spotlightPhase = usable ? SpotlightPhase.FlareUp : SpotlightPhase.Dim;
            NotifyRitualFlame(usable);
        }

        if (spotlightPhase == SpotlightPhase.Hold)
        {
            // Re-apply while unusable too: the resting profile set on Awake/OnEnable can be the display
            // one if View wasn't ready yet, and Hold would otherwise never correct it.
            if (spotlightIsUsable)
                UpdateUsablePulse();
            else
                ApplySpotlight(UnusableSpotlight());
            return;
        }

        float duration = dimDuration;
        SpotlightProfile target = UnusableSpotlight();
        if (spotlightPhase == SpotlightPhase.FlareUp)
        {
            duration = flareUpDuration;
            target = FlareSpotlight();
        }
        else if (spotlightPhase == SpotlightPhase.Settle)
        {
            duration = flareSettleDuration;
            target = UsableSpotlight();
        }

        spotlightElapsed += Time.deltaTime;
        float t = duration <= 0f ? 1f : Mathf.Clamp01(spotlightElapsed / duration);
        float eased = spotlightPhase == SpotlightPhase.FlareUp ? EaseOutQuad(t) : EaseOutSine(t);
        ApplySpotlight(SpotlightProfile.Lerp(spotlightFrom, target, eased));

        if (t < 1f)
            return;

        if (spotlightPhase == SpotlightPhase.FlareUp && spotlightIsUsable)
        {
            spotlightPhase = SpotlightPhase.Settle;
            spotlightFrom = FlareSpotlight();
            spotlightElapsed = 0f;
            return;
        }

        spotlightPhase = SpotlightPhase.Hold;
        ApplySpotlight(spotlightIsUsable ? UsableSpotlight() : UnusableSpotlight());

        // Wave starts at 0 so the pulse begins exactly at usableIntensity with no pop.
        pulseTime = 0f;
        pulseWeight = IsSelected() ? 0f : 1f;
    }

    void UpdateUsablePulse()
    {
        float targetWeight = IsSelected() ? 0f : 1f;
        pulseWeight = Mathf.MoveTowards(pulseWeight, targetWeight, Time.deltaTime / PulseBlendDuration);
        pulseTime += Time.deltaTime * Mathf.Max(0f, usablePulseSpeed);

        float wave = 0.5f - 0.5f * Mathf.Cos(pulseTime * Mathf.PI * 2f);
        Spotlight.intensity = Mathf.Lerp(usableIntensity, usablePulseIntensity, wave * pulseWeight);
    }

    bool IsSelected()
    {
        return View.Instance != null
            && View.Instance.SelectionHandler != null
            && View.Instance.SelectionHandler.SelectedRitual == this;
    }

    void NotifyRitualFlame(bool ready)
    {
        if (View.Instance == null || View.Instance.AudioHandler == null)
            return;

        if (ready)
        {
            View.Instance.AudioHandler.NotifyRitualReady(this);
            if (Ritual != null && Ritual.Owner != null && Ritual.Owner.IsHuman)
                TutorialDirector.Raise(TutorialTrigger.RitualReady, TutorialCombatScript.ActiveEncounter);
        }
        else
            View.Instance.AudioHandler.NotifyRitualUnready(this);
    }

    void AdvanceUsePulse()
    {
        if (usePulseTime < 0f)
        {
            usePulseWeight = 0f;
            return;
        }

        if (usePulseDuration <= 0f)
        {
            usePulseTime = -1f;
            usePulseWeight = 0f;
            return;
        }

        usePulseTime += Time.deltaTime;
        if (usePulseTime >= usePulseDuration)
        {
            usePulseTime = -1f;
            usePulseWeight = 0f;
            return;
        }

        float t = usePulseTime / usePulseDuration;
        float risePortion = Mathf.Clamp(usePulseRisePortion, 0.05f, 0.95f);
        usePulseWeight = t < risePortion
            ? EaseOutQuad(t / risePortion)
            : 1f - EaseOutSine((t - risePortion) / (1f - risePortion));
    }

    void ApplyUsePulseSpotlight()
    {
        if (Spotlight == null)
            return;

        if (usePulseWeight > 0f)
        {
            float peak = Mathf.Max(usePulseBaseIntensity, usePulseIntensity);
            Spotlight.intensity = Mathf.Lerp(usePulseBaseIntensity, peak, usePulseWeight);
            return;
        }

        if (!restoreUsePulseIntensity)
            return;

        Spotlight.intensity = usePulseBaseIntensity;
        restoreUsePulseIntensity = false;
    }

    void CancelUsePulse()
    {
        bool wasPulsing = usePulseTime >= 0f || usePulseWeight > 0f;
        usePulseTime = -1f;
        usePulseWeight = 0f;

        if (wasPulsing)
            ResetHoverScale();

        if (restoreUsePulseIntensity && Spotlight != null)
            Spotlight.intensity = usePulseBaseIntensity;

        restoreUsePulseIntensity = false;
    }

    static float EaseOutQuad(float t)
    {
        return 1f - (1f - t) * (1f - t);
    }

    static float EaseOutSine(float t)
    {
        return Mathf.Sin(t * Mathf.PI * 0.5f);
    }

    void EnsureMeshHighlight()
    {
        if (MeshHighlightEffect != null)
            return;

        Transform root = ResolveAltarRoot();
        if (root != null)
            MeshHighlightEffect = root.GetComponent<MeshHighlightEffect>();
    }

    Transform ResolveAltarRoot()
    {
        if (altarRoot != null)
            return altarRoot;

        Transform namedRoot = transform.Find("Altar2");
        if (namedRoot != null)
            return namedRoot;

        foreach (Transform child in transform)
        {
            if (child.name.Contains("Altar") && child.GetComponentInChildren<MeshRenderer>() != null)
                return child;
        }

        return null;
    }

    void UpdateHoverScale()
    {
        if (View.Instance != null
            && View.Instance.SelectionHandler != null
            && View.Instance.SelectionHandler.IsHoveredLegalTarget(this))
            return;

        float scaleFactor = IsHoveredAndUsable() ? hoverScaleMultiplier : 1f;
        scaleFactor *= Mathf.Lerp(1f, usePulseScale, usePulseWeight);

        Transform target = EnsureHoverScaleTarget();
        target.localScale = HoverScaleBase() * scaleFactor;
    }

    /// <summary>
    /// Hover and use-pulse scaling apply to the altar only, so the spotlight, name plate and
    /// description stay put (scaling the root pushed the spotlight away and dimmed it).
    /// </summary>
    Transform EnsureHoverScaleTarget()
    {
        if (hoverScaleTarget == null)
        {
            Transform altar = ResolveAltarRoot();
            hoverScaleTarget = altar != null ? altar : transform;
            hoverScaleTargetDefault = hoverScaleTarget.localScale;
        }
        return hoverScaleTarget;
    }

    // The root's resting scale can change via SetDisplayScale; the altar's is fixed by the prefab.
    Vector3 HoverScaleBase() => hoverScaleTarget == transform ? defaultLocalScale : hoverScaleTargetDefault;

    void ResetHoverScale()
    {
        if (hoverScaleTarget != null)
            hoverScaleTarget.localScale = HoverScaleBase();
    }

    bool IsHoveredAndUsable()
    {
        if (Ritual == null || View.Instance == null)
            return false;

        if (Ritual.Owner == null || !Ritual.Owner.IsHuman || !CanUseFromDisplayedOfferings() || !View.Instance.IsInteractible)
            return false;

        if (View.Instance.SelectionHandler.SelectedRitual != null)
            return false;

        return IsHovered();
    }

    bool IsHovered()
    {
        if (View.Instance == null)
            return false;

        if (View.Instance.SelectionHandler.CurrentHover == this)
            return true;

        return MenuSelectionHandler.Instance != null
            && MenuSelectionHandler.Instance.IsActive
            && MenuSelectionHandler.Instance.CurrentHover == this;
    }

    bool IsReadyToUse()
    {
        if (Ritual == null || View.Instance == null)
            return false;

        if (View.Instance.SelectionHandler.SelectedRitual != null
            && View.Instance.SelectionHandler.SelectedRitual != this)
            return false;

        return Ritual.Owner != null
            && Ritual.Owner.IsHuman
            && CanUseFromDisplayedOfferings()
            && View.Instance.IsInteractible;
    }

    bool ShouldIdleRattle()
    {
        return IsReadyToUse()
            && !IsHovered()
            && View.Instance.SelectionHandler.SelectedRitual != this;
    }

    void EnsureRattleTarget()
    {
        // Prefab may wire rattleTarget to this transform; prefer the altar mesh.
        if (rattleTarget == null || rattleTarget == transform)
        {
            Transform altar = ResolveAltarRoot();
            if (altar != null)
                rattleTarget = altar;
        }

        if (rattleTarget == null)
            return;

        if (!hasDefaultRattleRotation)
        {
            defaultRattleLocalRotation = rattleTarget.localRotation;
            hasDefaultRattleRotation = true;
        }
    }

    void UpdateIdleRattle()
    {
        if (!ShouldIdleRattle())
        {
            StopIdleRattle(resetSchedule: true);
            return;
        }

        EnsureRattleTarget();
        if (rattleTarget == null)
            return;

        if (isRattling)
        {
            ApplyIdleRattle();
            if (Time.unscaledTime >= rattleEndTime)
                StopIdleRattle(resetSchedule: false);
            return;
        }

        if (nextRattleAt < 0f)
            ScheduleNextRattle();

        if (Time.unscaledTime >= nextRattleAt)
            StartIdleRattle();
    }

    void ScheduleNextRattle()
    {
        float interval = Random.Range(rattleIntervalMin, rattleIntervalMax);
        nextRattleAt = Time.unscaledTime + interval;
    }

    void StartIdleRattle()
    {
        EnsureRattleTarget();
        if (rattleTarget == null)
            return;

        isRattling = true;
        rattleEndTime = Time.unscaledTime + rattleDuration;
        ApplyIdleRattle();
    }

    void ApplyIdleRattle()
    {
        if (rattleTarget == null || !hasDefaultRattleRotation)
            return;

        float elapsed = rattleDuration - (rattleEndTime - Time.unscaledTime);
        float t = Mathf.Clamp01(elapsed / rattleDuration);
        float dampen = 1f - t;
        float intensity = Mathf.Max(0f, rattleIntensity);
        float wobble = dampen * rattleAngleDegrees * intensity;
        float x = Mathf.Sin(t * 50f * intensity) * wobble;
        float z = Mathf.Cos(t * 43f * intensity) * wobble * 0.75f;
        rattleTarget.localRotation = defaultRattleLocalRotation * Quaternion.Euler(x, 0f, z);
    }

    void StopIdleRattle(bool resetSchedule)
    {
        if (isRattling && rattleTarget != null && hasDefaultRattleRotation)
            rattleTarget.localRotation = defaultRattleLocalRotation;

        isRattling = false;

        if (resetSchedule)
            nextRattleAt = -1f;
        else
            ScheduleNextRattle();
    }

    void UpdateHoverSummary()
    {
        if (HoverSummariesSuppressed || IsSelectedForTargeting())
        {
            if (isHoverSummaryShown)
                HideHoverSummary();
            return;
        }

        if (IsHovered())
            ShowHoverSummary();
        else if (isHoverSummaryShown)
            HideHoverSummary();
    }

    bool IsSelectedForTargeting()
    {
        return View.Instance != null
            && View.Instance.SelectionHandler != null
            && View.Instance.SelectionHandler.SelectedRitual == this;
    }

    void ShowHoverSummary()
    {
        if (Ritual == null)
        {
            if (isHoverSummaryShown)
                HideHoverSummary();
            return;
        }

        PopupScreenHandler.Instance?.ShowRitualHoverPopup(Ritual, transform, HoverSummaryPosition());
        isHoverSummaryShown = true;
    }

    // Enemy altars sit at the top of the board, so the summary opens underneath them.
    PopupPosition HoverSummaryPosition()
    {
        if (Ritual != null && Ritual.Owner != null && !Ritual.Owner.IsHuman)
            return PopupPosition.Below;

        return SummaryPosition;
    }

    void HideHoverSummary()
    {
        PopupScreenHandler.Instance?.HideRitualHoverPopup(transform);
        isHoverSummaryShown = false;
    }
}
