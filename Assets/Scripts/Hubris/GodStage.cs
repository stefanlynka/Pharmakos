using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The place a god brings with it (view only; see Docs/Hubris.md "The arrival"). Three moods: a normal fight, the Ire
/// (the fires sink, a storm creeps over the board's edges) and the god fight (the storm stays, lit in the god's light,
/// until the fight ends). It also breaks the old enemy's portrait holder, whose pieces lie on the board for the rest of the
/// fight, and drops the god's own holder, a marble temple front, in its place with the portrait inside.
///
/// Prefab: Resources/Hubris/GodStage (Tools > Hubris > Build God Stage makes it), loaded by HubrisHud.Ensure. Its
/// pieces are laid out in board space with the prefab at the enemy portrait's place, so they can be moved in the prefab.
/// Nothing in GameScene is changed for good: <see cref="ResetFight"/> puts everything back.
/// </summary>
[DefaultExecutionOrder(1000)] // after TorchFlickerLight, which rewrites its light's intensity every LateUpdate
public class GodStage : MonoBehaviour
{
    const string PrefabPath = "Hubris/GodStage";
    const string LightsPath = "GameField/FieldContainer/Lights";
    public static GodStage Instance { get; private set; }

    [Serializable]
    public class Mood
    {
        [Tooltip("The board's own lights, times this")]
        [Range(0f, 1.5f)] public float Light = 1f;
        [Tooltip("How far the board's lights turn to the storm's colour")]
        [Range(0f, 1f)] public float Tint;
        [Tooltip("The storm clouds round the board's edges")]
        [Range(0f, 1f)] public float Storm;
        [Tooltip("The light on the god")]
        [Range(0f, 1f)] public float GodLight;
        [Tooltip("Seconds between far lightning flashes, picked between x and y (0 = none)")]
        public Vector2 FlashGap;
    }

    [Header("Moods")]
    [SerializeField] Mood ire = new Mood { Light = 0.5f, Tint = 0.6f, Storm = 0.75f, FlashGap = new Vector2(1.6f, 3.6f) };
    [SerializeField] Mood arriving = new Mood { Light = 0.12f, Tint = 1f, Storm = 1f };
    [SerializeField] Mood godFight = new Mood { Light = 1f, Tint = 0.7f, Storm = 1f, GodLight = 1f, FlashGap = new Vector2(6f, 13f) };
    [Tooltip("Zeus's storm light. Other gods have a Look below; one without a Look lights the storm in its RitualTheme glow.")]
    [SerializeField] Color zeusStorm = new Color(0.5f, 0.64f, 1f);

    /// <summary>What a god other than Zeus changes: the light, the clouds and the far sound. Zeus uses the fields above.</summary>
    [Serializable]
    public class Look
    {
        [Tooltip("The god's key (Ares, Apollo)")]
        public string God;
        [Tooltip("The colour the board's lights turn to")]
        public Color Light = Color.white;
        [Tooltip("The clouds round the board's edges")]
        [ColorUsage(false, true)] // the paint shader takes these as linear light; the HDR picker shows them as drawn
        public Color Clouds = Color.grey;
        [Tooltip("The painted rim round each cloud stroke. Keep it darker than the clouds")]
        [ColorUsage(false, true)]
        public Color CloudEdge = Color.black;
        [Tooltip("0 = a cut edge like the storm's, 1 = the clouds melt away like smoke")]
        [Range(0f, 1f)] public float CloudSoftness;
        [Tooltip("How bright and coloured the board stays through the god's fight, and how often the far light leaps (0 = never)")]
        public Mood Fight = new Mood();
        [Tooltip("Heard with each far flash (empty = silent)")]
        public AudioClip FarSound;
        [Range(0f, 1f)] public float FarVolume = 0.16f;
        [Tooltip("Picked between x and y")]
        public Vector2 FarPitch = Vector2.one;
        [Tooltip("The board's far light leaps while the god is coming, too")]
        public bool Flashes = true;
    }
    [SerializeField] Look[] looks = new Look[0];
    Look look;
    // The spears, arrows, sparks and sun of a god other than Zeus: children of the prefab, one per god
    GodSet[] sets;
    GodSet set;
    [SerializeField] float moodSeconds = 1.2f;
    [Tooltip("How much a far flash adds to the board's lights at its peak (scaled by the Screen Flashes option)")]
    [SerializeField] float flashStrength = 1.4f;
    [SerializeField, Range(0f, 1f)] float farThunderVolume = 0.16f;

    [Header("Pieces")]
    [SerializeField] Transform holder;
    [Tooltip("The god's portrait frame. It leans as the portrait does, and follows its place and size (so it grows with it when the god is aimed at)")]
    [SerializeField] Transform pictureFrame;
    [Tooltip("The god's portrait beside the mortal one it replaces: smaller, so frame and all stand between the columns")]
    [SerializeField, Range(0.5f, 1.2f)] float pictureScale = 0.87f;
    [Tooltip("Where the god's portrait stands, from the mortal one's place (-Z is toward the camera)")]
    [SerializeField] Vector3 pictureOffset = new Vector3(0f, 0.2f, -0.4f);
    [Tooltip("How far it comes forward when aimed at, clear of the columns and the beam")]
    [SerializeField] float pictureLift = 0.25f;
    [Tooltip("The god's portrait, across: it fills its frame's opening and tucks in behind the gold. (Mortal portraits come in several sizes)")]
    [SerializeField] float pictureSize = 6.8f;
    /// <summary>For HubrisHud.DressPortrait; 0 (the old portrait's size) without a stage.</summary>
    public static float PictureSize => Instance != null ? Instance.pictureSize : 0f;
    [Tooltip("The god's sigil in the pediment")]
    [SerializeField] SpriteRenderer sigil;
    [SerializeField] float sigilSize = 1.55f;
    [SerializeField] Light godLight;
    [SerializeField] AmbientStrokes[] storm;
    [Tooltip("The old holder's pieces, where they sit in the unbroken frame")]
    [SerializeField] Transform[] shards;
    [Tooltip("Where each piece comes to rest, in the same order")]
    [SerializeField] Transform[] shardRests;

    [Header("The fall")]
    [SerializeField] float fallSeconds = 0.5f;
    [Tooltip("How far along the way to the camera the holder starts (0 = in place)")]
    [SerializeField, Range(0f, 0.95f)] float fallFrom = 0.7f;
    [SerializeField] float fallRise = 16f;
    [Tooltip("Room for the wider holder: how far the enemy's deck and offerings move right, and its hand and buffs left")]
    [SerializeField] float moveAside = 4.8f;

    class BoardLight { public Light Light; public Color Color; public float Intensity; public bool Flickers; }
    readonly List<BoardLight> lights = new List<BoardLight>();
    class Moved { public Transform Transform; public Vector3 Home; public float Side; }
    readonly List<Moved> moved = new List<Moved>();

    readonly Mood normal = new Mood();
    readonly Mood now = new Mood();
    Mood target;
    Color stormColour = Color.white;
    float godLightPeak;
    float flashAge = 99f, flashPower, nextFlash;
    float aside, asideTarget;
    bool applied, burning;
    Vector3 holderHome;
    Vector3[] shardStart;
    Quaternion[] shardStartRotation;
    ViewPlayerPortrait portrait;
    Vector3 portraitHome;
    Vector3 portraitScale;
    bool seated; // the portrait stands in the god's holder
    readonly List<Renderer> hidden = new List<Renderer>();
    bool healthHidden;
    Material stormMaterial;
    Color stormMaterialColour;
    Color cloudColour, cloudEdge;
    static readonly int ContourColor = Shader.PropertyToID("_ContourColor");
    static readonly int PaintSoftness = Shader.PropertyToID("_PaintSoftness");
    float cloudSoftness;
    readonly List<KeyValuePair<MeshRenderer, Material>> restoned = new List<KeyValuePair<MeshRenderer, Material>>();

    // ------------------------------------------------------------------------------------- static API ---
    public static void Ensure()
    {
        if (Instance != null || View.Instance == null)
            return;
        GameObject prefab = Resources.Load<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("GodStage: no prefab at Resources/" + PrefabPath);
            return;
        }
        Instantiate(prefab).name = prefab.name;
    }

    /// <summary>A new fight or run (HubrisRules): the board as it was. Main thread only.</summary>
    public static void ResetFight()
    {
        if (Instance != null)
            Instance.Restore();
    }

    /// <summary>The line is crossed: the fires sink and the storm comes in.</summary>
    public static void OnHecatomb(string rival)
    {
        Ensure();
        if (Instance == null) return;
        Instance.TakeLook(rival);
        Instance.target = Instance.ire;
        if (Instance.set != null) Instance.set.Coming();
        Instance.nextFlash = Time.time + 2.8f;
    }

    // ------------------------------------------------------------------------------------------- life ---
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        target = normal;
        sets = GetComponentsInChildren<GodSet>(true);
        foreach (GodSet each in sets)
            each.Prepare();
        holderHome = holder.localPosition;
        holder.gameObject.SetActive(false);
        godLightPeak = godLight.intensity;
        godLight.intensity = 0f;
        godLight.enabled = false;
        shardStart = new Vector3[shards.Length];
        shardStartRotation = new Quaternion[shards.Length];
        for (int i = 0; i < shards.Length; i++)
        {
            shardStart[i] = shards[i].localPosition;
            shardStartRotation[i] = shards[i].localRotation;
            shards[i].gameObject.SetActive(false);
        }
        foreach (AmbientStrokes layer in storm)
        {
            if (stormMaterial == null && layer.Material != null)
            {
                stormMaterial = new Material(layer.Material); // a copy: flashes never touch the asset
                stormMaterialColour = cloudColour = stormMaterial.color;
                cloudEdge = stormMaterial.GetColor(ContourColor);
                cloudSoftness = stormMaterial.GetFloat(PaintSoftness);
            }
            layer.Material = stormMaterial;
            layer.gameObject.SetActive(false);
        }

        FindLights();
    }

    // The stage is made with the HUD, which can be before the board is switched on (Find skips what's off), so this
    // is tried again when a god's look is taken.
    void FindLights()
    {
        if (lights.Count > 0) return;
        GameObject root = GameObject.Find(LightsPath);
        if (root == null) return;
        foreach (Light light in root.GetComponentsInChildren<Light>(true))
            lights.Add(new BoardLight { Light = light, Color = light.color, Intensity = light.intensity, Flickers = light.GetComponent<TorchFlickerLight>() != null });
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        Restore();
        Instance = null;
    }

    void TakeLook(string god)
    {
        FindLights();
        if (lights.Count == 0) Debug.LogWarning("GodStage: no lights at " + LightsPath);
        look = Array.Find(looks, l => l.God == god);
        set = Array.Find(sets, s => s.God == god);
        stormColour = look != null ? look.Light : god == "Zeus" ? zeusStorm : HubrisRules.ColourOf(god);
        cloudColour = look != null ? look.Clouds : stormMaterialColour;
        if (stormMaterial != null)
        {
            stormMaterial.SetColor(ContourColor, look != null ? look.CloudEdge : cloudEdge);
            stormMaterial.SetFloat(PaintSoftness, look != null ? look.CloudSoftness : cloudSoftness);
        }
    }

    Mood FightMood => look != null ? look.Fight : godFight;

    /// <summary>The far light behind the board: Zeus's lightning and thunder, or the god's own sound (Ares's drums).</summary>
    void FarSound()
    {
        AudioHandler audio = View.Instance != null ? View.Instance.AudioHandler : null;
        AudioClip clip = look != null ? look.FarSound : Resources.Load<AudioClip>("Audio/SFX/Thunder");
        if (audio == null || clip == null) return;
        Vector2 pitch = look != null ? look.FarPitch : new Vector2(0.5f, 0.65f);
        audio.PlayPitched(clip, look != null ? look.FarVolume : farThunderVolume, UnityEngine.Random.Range(pitch.x, pitch.y));
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        // Once the fight is over (the god relents) the storm lifts.
        Mood want = HubrisHud.InCombat() ? target : normal;
        float step = dt / Mathf.Max(0.05f, want == arriving ? 0.3f : moodSeconds);
        now.Light = Mathf.MoveTowards(now.Light, want.Light, step);
        now.Tint = Mathf.MoveTowards(now.Tint, want.Tint, step);
        now.Storm = Mathf.MoveTowards(now.Storm, want.Storm, step);
        now.GodLight = Mathf.MoveTowards(now.GodLight, want.GodLight, step);

        if (want.FlashGap.y > 0f && Time.time >= nextFlash && (look == null || look.Flashes))
        {
            nextFlash = Time.time + UnityEngine.Random.Range(want.FlashGap.x, want.FlashGap.y);
            Flash(UnityEngine.Random.Range(0.45f, 1f));
            FarSound();
        }
        flashAge += dt;

        ApplyLights();
        ApplyStorm();
        HoldPicture();

        if (!Mathf.Approximately(aside, asideTarget))
        {
            aside = Mathf.MoveTowards(aside, asideTarget, dt * 2.2f);
            float p = Mathf.SmoothStep(0f, 1f, aside);
            foreach (Moved m in moved)
                if (m.Transform != null)
                    m.Transform.position = m.Home + Vector3.right * (m.Side * moveAside * p);
        }
    }

    /// <summary>The god's portrait stays in its holder, and its frame stays on it. Aiming at the god scales the
    /// portrait's container (SelectionHandler): the frame grows with it, and both come forward out of the temple.</summary>
    void HoldPicture()
    {
        if (!seated || portrait == null) return;
        Transform container = portrait.PortraitContainer;
        float size = container.localScale.x / portraitScale.x;
        float grown = Mathf.Max(0f, size / pictureScale - 1f);
        container.position = portraitHome + pictureOffset + (holder.localPosition - holderHome)
            + Vector3.back * (pictureLift * grown * 10f); // a legal target grows by a tenth
        pictureFrame.position = portrait.PortraitRenderer.transform.position;
        pictureFrame.localScale = Vector3.one * size;
    }

    void Flash(float power)
    {
        flashAge = 0f;
        flashPower = power * GameSettings.ScreenFlashScale;
    }

    /// <summary>A double flicker: a quick hit, a dip, a longer one.</summary>
    float FlashNow()
    {
        if (flashAge > 0.6f) return 0f;
        float first = Mathf.Clamp01(1f - flashAge / 0.09f);
        float second = flashAge < 0.13f ? 0f : Mathf.Clamp01(1f - (flashAge - 0.13f) / 0.45f);
        return Mathf.Max(first * 0.8f, second * second) * flashPower;
    }

    void ApplyLights()
    {
        bool plain = now.Tint <= 0f && Mathf.Approximately(now.Light, 1f) && now.GodLight <= 0f;
        if (plain && !applied)
            return;
        float flash = plain ? 0f : FlashNow() * flashStrength;
        foreach (BoardLight b in lights)
        {
            if (b.Light == null) continue;
            float basis = b.Flickers ? b.Light.intensity : b.Intensity;
            b.Light.intensity = basis * now.Light + b.Intensity * flash;
            b.Light.color = Color.Lerp(b.Color, stormColour, Mathf.Clamp01(now.Tint + flash * 0.3f));
        }
        godLight.enabled = now.GodLight > 0.01f;
        godLight.intensity = godLightPeak * now.GodLight * (1f + flash * 0.5f);
        applied = !plain;
    }

    void ApplyStorm()
    {
        // Lightning lights the clouds from within
        if (stormMaterial != null)
            stormMaterial.color = Color.Lerp(cloudColour, stormColour, Mathf.Clamp01(FlashNow() * 0.45f));
        foreach (AmbientStrokes layer in storm)
        {
            bool on = now.Storm > 0.01f;
            if (layer.gameObject.activeSelf != on)
                layer.gameObject.SetActive(on);
            layer.Strength = now.Storm;
        }
    }

    // ------------------------------------------------------------------------------------ the arrival ---
    /// <summary>The god breaks the old enemy: a gathering dark, bolts (Zeus), then the blow that burns the portrait and
    /// shatters its holder. onDone runs once the pieces have landed; the portrait may still be burning.</summary>
    public void Strike(ViewPlayer enemy, string god, Action onDone) => StartCoroutine(StrikeRoutine(enemy, god, onDone));

    IEnumerator StrikeRoutine(ViewPlayer enemy, string god, Action onDone)
    {
        portrait = enemy.ViewPlayerPortrait;
        portraitHome = portrait.PortraitContainer.position;
        TakeLook(god);
        target = arriving;
        yield return new WaitForSeconds(0.55f);

        Vector3 centre = portraitHome;
        if (god == "Zeus")
        {
            foreach (float x in new[] { -17f, 18f, -8f })
            {
                PaintedBolt.Strike(centre, centre + new Vector3(x, x > 0f ? -5f : -4f, 0f));
                Flash(0.8f);
                HubrisSounds.Bolt();
                ScreenShakeHandler.Shake(0.5f, 0.18f);
                yield return new WaitForSeconds(0.24f);
            }
            yield return new WaitForSeconds(0.3f);
            for (int i = -1; i <= 1; i++)
                PaintedBolt.Strike(centre + Vector3.right * (i * 60f), centre + Vector3.right * (i * 2.5f));
        }
        else if (set != null)
        {
            set.Coming();
            yield return set.Strike(Flash);
        }

        Flash(1.6f);
        HubrisSounds.Strike(god);
        ScreenShakeHandler.Shake(2.2f, 0.7f);
        PostFXPulse.Ritual(HubrisRules.ColourOf(god), 1f, 2f);
        VfxLibrary.PortraitColorFlash(HubrisRules.ColourOf(god), 0.6f).Play(new VfxContext(null, enemy), null);
        // An enemy killed during the Ire has burned already; one still standing burns now.
        if (enemy.GetHealth() > 0)
        {
            burning = true;
            enemy.SetHealth(0);
            enemy.PlayDeathFlames(() => { burning = false; Hide(portrait != null ? portrait.PortraitRenderer : null); });
        }
        else
            Hide(portrait.PortraitRenderer);
        Shatter();
        Dust(centre, 7f, 26);
        yield return new WaitForSeconds(1.1f);
        onDone?.Invoke();
    }

    void Hide(Renderer renderer)
    {
        if (renderer == null || !renderer.enabled) return;
        renderer.enabled = false;
        hidden.Add(renderer);
    }

    void Shatter()
    {
        Transform container = portrait.PortraitContainer;
        foreach (MeshRenderer frame in container.GetComponentsInChildren<MeshRenderer>())
            if (frame.name == "PortraitFrame") Hide(frame);
        foreach (SpriteRenderer sprite in container.GetComponentsInChildren<SpriteRenderer>())
            if (sprite.name == "Background") Hide(sprite);
        portrait.SetHealthVisible(false);
        healthHidden = true;
        for (int i = 0; i < shards.Length; i++)
            StartCoroutine(ShardRoutine(i));
    }

    IEnumerator ShardRoutine(int i)
    {
        Transform shard = shards[i], rest = shardRests[i];
        shard.gameObject.SetActive(true);
        Vector3 from = shardStart[i], to = rest.localPosition;
        float seconds = UnityEngine.Random.Range(0.55f, 0.95f);
        float height = UnityEngine.Random.Range(9f, 20f); // toward the camera
        Vector3 spin = UnityEngine.Random.insideUnitSphere * UnityEngine.Random.Range(360f, 900f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
        {
            shard.localPosition = Vector3.Lerp(from, to, t) + Vector3.back * (height * 4f * t * (1f - t));
            shard.localRotation = Quaternion.Euler(spin * (1f - t)) * Quaternion.Slerp(shardStartRotation[i], rest.localRotation, t);
            yield return null;
        }
        shard.localPosition = to;
        shard.localRotation = rest.localRotation;
    }

    /// <summary>
    /// The god comes down: a held breath in the dark, then its holder falls from above the camera onto the enemy's place
    /// with the portrait in it. dress runs unseen, before the fall; onLanded at the impact.
    /// </summary>
    public void Descend(ViewPlayer enemy, string god, Action dress, Action onLanded, Action onDone) =>
        StartCoroutine(DescendRoutine(enemy, god, dress, onLanded, onDone));

    IEnumerator DescendRoutine(ViewPlayer enemy, string god, Action dress, Action onLanded, Action onDone)
    {
        for (float waited = 0f; burning && waited < 3f; waited += Time.deltaTime)
            yield return null;
        portrait = enemy.ViewPlayerPortrait;
        TakeLook(god);
        target = arriving;
        MakeRoom(enemy);
        yield return new WaitForSeconds(0.7f);

        dress?.Invoke();
        ShowFace();
        HideBackEdge();
        Restone(god);
        RitualTheme theme = Resources.Load<RitualTheme>("Content/RitualThemes/" + god);
        Texture2D mark = theme != null ? theme.Sigil : null;
        sigil.sprite = mark == null ? null : Sprite.Create(mark, new Rect(0, 0, mark.width, mark.height), new Vector2(0.5f, 0.5f), mark.width / sigilSize);

        Camera cam = Camera.main;
        Vector3 home = holder.parent.TransformPoint(holderHome);
        Vector3 start = (cam != null ? Vector3.Lerp(home, cam.transform.position, fallFrom) : home) + Vector3.up * fallRise;
        holder.position = start;
        holder.gameObject.SetActive(true);
        portraitScale = portrait.PortraitContainer.localScale;
        portrait.PortraitContainer.localScale = portraitScale * pictureScale;
        seated = true;
        godLight.enabled = true;
        for (float t = 0f; t < 1f; t += Time.deltaTime / fallSeconds)
        {
            holder.position = home + (start - home) * (1f - t * t * t); // HoldPicture brings the portrait along
            now.GodLight = t * 0.6f;
            yield return null;
        }
        holder.position = home;

        target = FightMood;
        now.Light = FightMood.Light;
        now.GodLight = 1f;
        nextFlash = Time.time + UnityEngine.Random.Range(FightMood.FlashGap.x, FightMood.FlashGap.y);
        Flash(1.8f);
        ScreenShakeHandler.Shake(2.6f, 0.75f);
        Dust(home + Vector3.down * 2f, 12f, 40);
        onLanded?.Invoke();
        if (god == "Zeus")
        {
            yield return new WaitForSeconds(0.16f);
            PaintedBolt.Strike(home, home + new Vector3(-13f, -5f, 0f));
            PaintedBolt.Strike(home, home + new Vector3(13f, -5f, 0f));
        }
        else if (set != null)
            set.Land();
        yield return new WaitForSeconds(0.45f);
        if (HubrisMoment.Instance != null)
            HubrisMoment.Instance.PlayArrival(god, onDone);
        else
            onDone?.Invoke();
    }

    /// <summary>The portrait in the god's holder: the face and its seal, never the clay frame.</summary>
    void ShowFace()
    {
        for (int i = hidden.Count - 1; i >= 0; i--)
        {
            if (hidden[i] == null || hidden[i].name == "PortraitFrame") continue;
            hidden[i].enabled = true;
            hidden.RemoveAt(i);
        }
        portrait.SetHealthVisible(true);
        healthHidden = false;
    }

    /// <summary>The board's far wall overhangs where the pediment stands: under a god the board ends in storm instead.</summary>
    void HideBackEdge()
    {
        foreach (MeshRenderer renderer in FindObjectsOfType<MeshRenderer>())
            if (renderer.name.EndsWith("_BackEdge") || (renderer.transform.parent != null && renderer.transform.parent.name.EndsWith("_BackEdge")))
                Hide(renderer);
    }

    /// <summary>The holder's marble becomes the stone of the god's altar (its AltarStyle). Zeus keeps the marble.</summary>
    void Restone(string god)
    {
        AltarStyle style = god == "Zeus" ? null : Resources.Load<AltarStyle>("Content/AltarStyles/" + god + "/" + god);
        if (style == null || style.Stone == null || restoned.Count > 0) return;
        foreach (MeshRenderer renderer in holder.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (renderer.sharedMaterial == null || renderer.sharedMaterial.name != "GodMarble") continue;
            restoned.Add(new KeyValuePair<MeshRenderer, Material>(renderer, renderer.sharedMaterial));
            renderer.sharedMaterial = style.Stone;
        }
    }

    void MakeRoom(ViewPlayer enemy)
    {
        if (moved.Count == 0)
        {
            Move(enemy.transform.Find("DeckPile"), 1f);
            Move(enemy.ViewResources.transform, 1f);
            Move(enemy.HandHandler.transform, -1f);
            Move(enemy.ViewPlayerPortrait.transform.Find("Buffs"), -1f);
        }
        asideTarget = 1f;
    }

    void Move(Transform piece, float side)
    {
        if (piece != null)
            moved.Add(new Moved { Transform = piece, Home = piece.position, Side = side });
    }

    static void Dust(Vector3 centre, float halfWidth, int count)
    {
        StrokeProjectileView painter = StrokeProjectileView.Create("Images/Particles/Ink", false);
        Camera cam = Camera.main;
        if (painter == null || cam == null) return;
        Vector3 right = cam.transform.right, up = cam.transform.up, toward = -cam.transform.forward;
        for (int i = 0; i < count; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            Vector3 dir = Quaternion.AngleAxis(side * UnityEngine.Random.Range(-40f, 20f), cam.transform.forward) * (right * side);
            Vector3 from = centre + toward * 4f + right * (side * halfWidth * UnityEngine.Random.Range(0.3f, 1f)) - up * UnityEngine.Random.Range(0f, 4f);
            painter.PaintLater(UnityEngine.Random.Range(0f, 0.08f), from, dir, UnityEngine.Random.Range(0.5f, 1f),
                0.04f, 0.15f, 0.8f, UnityEngine.Random.Range(7f, 15f));
        }
    }

    void Restore()
    {
        StopAllCoroutines();
        burning = false;
        target = normal;
        now.Light = 1f;
        now.Tint = now.Storm = now.GodLight = 0f;
        flashAge = 99f;
        foreach (BoardLight b in lights)
        {
            if (b.Light == null) continue;
            b.Light.color = b.Color;
            if (!b.Flickers) b.Light.intensity = b.Intensity;
        }
        applied = false;
        godLight.enabled = false;
        foreach (KeyValuePair<MeshRenderer, Material> piece in restoned)
            if (piece.Key != null) piece.Key.sharedMaterial = piece.Value;
        restoned.Clear();
        look = null;
        set = null;
        foreach (GodSet each in sets)
            each.Clear();
        cloudColour = stormMaterialColour;
        if (stormMaterial != null)
        {
            stormMaterial.SetColor(ContourColor, cloudEdge);
            stormMaterial.SetFloat(PaintSoftness, cloudSoftness);
        }
        ApplyStorm();
        holder.gameObject.SetActive(false);
        holder.localPosition = holderHome;
        for (int i = 0; i < shards.Length; i++)
        {
            shards[i].gameObject.SetActive(false);
            shards[i].localPosition = shardStart[i];
            shards[i].localRotation = shardStartRotation[i];
        }
        foreach (Renderer renderer in hidden)
            if (renderer != null) renderer.enabled = true;
        hidden.Clear();
        if (portrait != null)
        {
            portrait.PortraitContainer.position = portraitHome;
            if (seated) portrait.PortraitContainer.localScale = portraitScale;
            if (healthHidden) portrait.SetHealthVisible(true);
        }
        healthHidden = false;
        seated = false;
        portrait = null;
        foreach (Moved m in moved)
            if (m.Transform != null) m.Transform.position = m.Home;
        moved.Clear();
        aside = asideTarget = 0f;
    }
}
