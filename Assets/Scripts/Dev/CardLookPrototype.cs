#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;

/// <summary>
/// Dev-only card-look study (Claude/CardLook). Lays an alternative frame over every face-up card and can swap the
/// mist glow for a tight rim light, so frame directions can be compared live on real cards in any screen.
/// Frames are PNGs from Tools/Cards/card_frames.py, read from Claude/CardLook/frames/&lt;Direction&gt;/ at runtime (not
/// assets, so nothing in the project changes). J / H: next / previous direction. U: mist / rim glow.
/// Nothing here is saved; leaving play mode (or direction 0) restores the cards.
/// </summary>
public class CardLookPrototype : MonoBehaviour
{
    public class Look
    {
        public string Name;
        public string Folder;            // null = the shipped look
        public Color NameColor = new Color(0.91f, 0.86f, 0.76f);
        public Color RulesColor = new Color(0.91f, 0.86f, 0.76f);
        public Color StatColor = new Color(0.91f, 0.86f, 0.76f);
        public Color? CostColor;
        public Color EdgeColor = new Color(0.07f, 0.055f, 0.045f);
        public bool RimByDefault = true;
        public bool RimLightsEdge;
        public bool KeepCard;            // leave the card as shipped; only the glow changes       // the glow also lights the card's own outer edge (a band on top of the frame)
    }

    // TMP vertex colours render lighter than set in this Linear project (see View/CLAUDE.md), so dark text is set darker.
    static readonly Color Bone = new Color(0.91f, 0.86f, 0.76f);
    static readonly Color InkOnStone = new Color(0.035f, 0.025f, 0.018f);

    public static readonly Look[] Looks =
    {
        new Look { Name = "Current", Folder = null, RimByDefault = false },
        new Look { Name = "A  Black-figure", Folder = "A_BlackFigure", EdgeColor = new Color(0.12f, 0.09f, 0.075f) },
        // Dark lettering straight on the stone read grey and faint at board size (thin Cinzel, SDF edges), so the
        // stele carries its words on dark inscription panels instead.
        new Look { Name = "B  Votive stele", Folder = "B_VotiveStele", EdgeColor = new Color(0.45f, 0.40f, 0.33f) },
        new Look { Name = "C  Kiln and gold", Folder = "C_KilnGold", EdgeColor = new Color(0.08f, 0.065f, 0.05f) },
        new Look { Name = "D  Refined current", Folder = "D_Refined" },
        new Look { Name = "E  Red-figure", Folder = "E_RedFigure", EdgeColor = new Color(0.30f, 0.13f, 0.07f) },
        // Round 2 (after Stefan's notes): today's card kept honest, with an outer edge that reads on the dark board.
        // Full art for followers with no abilities, loose digits, no ornament. Only the edge colour differs.
        new Look { Name = "F  Edged: bronze", Folder = "F_EdgeBronze", EdgeColor = new Color(0.30f, 0.22f, 0.13f) },
        new Look { Name = "G  Edged: bone", Folder = "G_EdgeBone", EdgeColor = new Color(0.36f, 0.33f, 0.28f) },
        new Look { Name = "H  Edged: offering", Folder = "H_EdgeOffering", EdgeColor = new Color(0.12f, 0.2f, 0.16f) },
        // Round 3: a ready card must read at a glance next to one that isn't. Dimmer bronze edge, no lifted green on
        // the card, and the glow lights the card's own edge as well as the halo round it.
        new Look { Name = "I  Dim bronze, bronze keyline", Folder = "I_BronzeKeyline", EdgeColor = new Color(0.2f, 0.15f, 0.09f), RimLightsEdge = true },
        new Look { Name = "J  Dim bronze, deep offering keyline", Folder = "J_DeepOffering", EdgeColor = new Color(0.2f, 0.15f, 0.09f), RimLightsEdge = true },
        new Look { Name = "I2 Dim bronze, bronze keyline, halo only", Folder = "I_BronzeKeyline", EdgeColor = new Color(0.2f, 0.15f, 0.09f) },
        // Round 4: the shipped card untouched (black bevel, thin mint / ice keyline round the art), only the glow swapped.
        new Look { Name = "K  Shipped card, new glow (halo)", Folder = null, KeepCard = true },
        new Look { Name = "K2 Shipped card, new glow lights edge", Folder = null, KeepCard = true, RimLightsEdge = true },
    };

    public static int Index;
    public static bool? RimOverride;
    public static Look Current => Looks[Mathf.Clamp(Index, 0, Looks.Length - 1)];
    public static bool UseRim => RimOverride ?? Current.RimByDefault;

    static CardLookPrototype instance;
    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
    static readonly Dictionary<float, Sprite> rimSprites = new Dictionary<float, Sprite>();

    class CardState
    {
        public SpriteRenderer Frame;
        public SpriteRenderer Rim;
        public SpriteRenderer RimEdge;
        public readonly Dictionary<TMP_Text, Color> TextColors = new Dictionary<TMP_Text, Color>();
        public readonly Dictionary<Renderer, (int layer, int order)> Sorting = new Dictionary<Renderer, (int, int)>();
        public MaterialPropertyBlock EdgeBlock;
    }

    readonly Dictionary<ViewCard, CardState> states = new Dictionary<ViewCard, CardState>();
    readonly List<ViewCard> cards = new List<ViewCard>();
    float nextScan;

    public static void Step(int step)
    {
        Ensure();
        Index = ((Index + step) % Looks.Length + Looks.Length) % Looks.Length;
        RimOverride = null;
        Debug.Log($"Card look: {Current.Name} (rim glow {(UseRim ? "on" : "off")})");
    }

    /// <summary>Card-art grades (CardArtClip shader globals). 0 = off.</summary>
    // Vignette-only steps. Past ~1.16 the corners clip to black (the shader's falloff runs from 45% of the way out).
    static readonly float[] Vignettes = { 0f, 0.4f, 0.6f, 0.8f, 1.0f, 1.25f, 1.5f, 2.0f };
    public static readonly string[] GradeNames =
        { "off", "vignette 0.4", "vignette 0.6", "vignette 0.8", "vignette 1.0", "vignette 1.25", "vignette 1.5", "vignette 2.0", "gentle", "medium" };
    public static int Grade;
    public static bool ArtGrade => Grade != 0;

    public static void ToggleArtGrade() => SetGrade((Grade + 1) % GradeNames.Length);

    public static void SetArtGrade(bool on) => SetGrade(on ? GradeNames.Length - 1 : 0);

    public static void SetGrade(int grade)
    {
        Ensure();
        Grade = Mathf.Clamp(grade, 0, GradeNames.Length - 1);
        // saturation, tint, shadow lift, shoulder, vignette
        float sat = 1f, shoulder = 0f, vignette = 0f;
        Vector4 tint = Vector4.one, shadow = Vector4.zero;
        switch (Grade)
        {
            case 1: case 2: case 3: case 4: case 5: case 6: case 7: // edge darkening only: colours untouched
                vignette = Vignettes[Grade];
                break;
            case 8: // a touch of warmth and highlight roll-off, saturation nearly kept
                sat = 0.92f; tint = new Vector4(1f, 0.95f, 0.88f, 1); shoulder = 0.2f; vignette = 0.3f;
                break;
            case 9: // the Medium grade from Claude/ArtGrade
                sat = 0.62f; tint = new Vector4(1f, 0.88f, 0.72f, 1); shadow = new Vector4(0.012f, 0.008f, 0.006f, 1);
                shoulder = 0.7f; vignette = 0.4f;
                break;
        }
        Shader.SetGlobalFloat("_ArtGradeStrength", Grade == 0 ? 0f : 1f);
        Shader.SetGlobalFloat("_ArtGradeSaturation", sat);
        Shader.SetGlobalVector("_ArtGradeTint", tint);
        Shader.SetGlobalVector("_ArtGradeShadow", shadow);
        Shader.SetGlobalFloat("_ArtGradeShoulder", shoulder);
        Shader.SetGlobalFloat("_ArtGradeVignette", vignette);
    }

    void OnDisable()
    {
        // Shader globals outlive play mode in the editor.
        Shader.SetGlobalFloat("_ArtGradeStrength", 0f);
    }

    public static void ToggleRim()
    {
        Ensure();
        RimOverride = !UseRim;
        Debug.Log($"Card look: rim glow {(UseRim ? "on" : "off")}");
    }

    public static void Set(int index, bool? rim = null)
    {
        Ensure();
        Index = Mathf.Clamp(index, 0, Looks.Length - 1);
        RimOverride = rim;
    }

    /// <summary>
    /// Captures every look (2x stills) into Claude/CardLook/shots/&lt;prefix&gt;_&lt;n&gt;_&lt;Folder&gt;.png, one per look, with the
    /// given glow and art grade. Done flips true when finished.
    /// </summary>
    public static bool CaptureDone = true;

    public static void CaptureAll(string prefix, bool? rim = null, bool grade = false, int superSize = 2, int[] only = null)
        => CaptureAll(prefix, rim, grade ? GradeNames.Length - 1 : 0, superSize, only);

    public static void CaptureAll(string prefix, bool? rim, int grade, int superSize = 2, int[] only = null)
    {
        Ensure();
        CaptureDone = false;
        instance.StartCoroutine(instance.CaptureRoutine(prefix, rim, grade, superSize, only));
    }

    System.Collections.IEnumerator CaptureRoutine(string prefix, bool? rim, int grade, int superSize, int[] only)
    {
        string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Claude", "CardLook", "shots");
        Directory.CreateDirectory(dir);
        int keepIndex = Index;
        bool? keepRim = RimOverride;
        int keepGrade = Grade;
        SetGrade(grade);
        for (int i = 0; i < Looks.Length; i++)
        {
            if (only != null && System.Array.IndexOf(only, i) < 0)
                continue;
            Set(i, rim);
            for (int f = 0; f < 4; f++) yield return null;
            string name = $"{prefix}_{i}_{Looks[i].Folder ?? "Current"}.png";
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name), superSize);
            for (int f = 0; f < 4; f++) yield return null;
        }
        Set(keepIndex, keepRim);
        SetGrade(keepGrade);
        CaptureDone = true;
    }

    /// <summary>Captures one look at several art grades, back to back: shots/&lt;prefix&gt;_g&lt;grade&gt;.png.</summary>
    public static void CaptureGrades(string prefix, int look, int[] grades, int superSize = 2)
    {
        Ensure();
        CaptureDone = false;
        instance.StartCoroutine(instance.CaptureGradesRoutine(prefix, look, grades, superSize));
    }

    System.Collections.IEnumerator CaptureGradesRoutine(string prefix, int look, int[] grades, int superSize)
    {
        string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Claude", "CardLook", "shots");
        Directory.CreateDirectory(dir);
        int keepIndex = Index, keepGrade = Grade;
        bool? keepRim = RimOverride;
        Set(look);
        foreach (int g in grades)
        {
            SetGrade(g);
            for (int f = 0; f < 3; f++) yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"{prefix}_g{g}.png"), superSize);
            for (int f = 0; f < 2; f++) yield return null;
        }
        Set(keepIndex, keepRim);
        SetGrade(keepGrade);
        CaptureDone = true;
    }

    /// <summary>Re-reads the frame PNGs (after re-running card_frames.py).</summary>
    public static void Reload()
    {
        foreach (Sprite s in sprites.Values)
        {
            if (s != null)
            {
                Destroy(s.texture);
                Destroy(s);
            }
        }
        sprites.Clear();
    }

    static void Ensure()
    {
        if (instance != null)
            return;
        var go = new GameObject("CardLookPrototype");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CardLookPrototype>();
    }

    void OnGUI()
    {
        if ((Index == 0 && !ArtGrade) || CaptureMode.HideDevOverlays)
            return;
        GUI.Label(new Rect(12, UnityEngine.Screen.height - 28, 600, 24),
            $"Card look: {Current.Name}   glow: {(UseRim ? "rim" : "mist")}   art grade: {GradeNames[Grade]}   (J / H look, U glow, Y grade)");
    }

    void LateUpdate()
    {
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 0.2f;
            cards.Clear();
            cards.AddRange(FindObjectsOfType<ViewCard>());
            // forget cards that were destroyed
            var dead = new List<ViewCard>();
            foreach (ViewCard c in states.Keys)
                if (c == null) dead.Add(c);
            foreach (ViewCard c in dead) states.Remove(c);
        }

        foreach (ViewCard card in cards)
        {
            if (card == null)
                continue;
            if (Index == 0)
            {
                if (states.TryGetValue(card, out CardState old))
                {
                    Restore(card, old);
                    states.Remove(card);
                }
                continue;
            }
            Apply(card);
        }
    }

    void Apply(ViewCard card)
    {
        if (card.Card == null || card.CardHolder == null)
            return;
        if (!states.TryGetValue(card, out CardState st))
        {
            st = new CardState();
            states[card] = st;
        }

        Look look = Current;
        if (look.KeepCard)
        {
            // coming from a framed look: put the card back as shipped first
            if (st.Frame != null || st.TextColors.Count > 0)
            {
                Restore(card, st);
                st = new CardState();
                states[card] = st;
            }
            ApplyGlow(card, st);
            return;
        }
        bool isFollower = card.Card is Follower;
        string layout = isFollower
            ? (card.IsInDescriptiveMode ? "F_desc" : "F_board")
            : (card.IsInDescriptiveMode ? "S_desc" : "S_full");
        if (isFollower && ((Follower)card.Card).Icon != IconType.None)
            layout += "_icon";
        if (card.IsCostShown)
            layout += "_cost";

        // Frame overlay: above the art (CardLayer -2), below every text (CardLayer >= 0).
        if (st.Frame == null)
        {
            var go = new GameObject("ProtoFrame");
            go.layer = card.CardHolder.layer;
            go.transform.SetParent(card.CardHolder.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.002f);
            st.Frame = go.AddComponent<SpriteRenderer>();
            st.Frame.sortingLayerName = "CardLayer";
            st.Frame.sortingOrder = -1;
        }
        st.Frame.sprite = LoadFrame(look.Folder, layout);
        st.Frame.enabled = st.Frame.sprite != null;

        // Default-layer renderers on the card face would draw under the frame: lift them onto CardLayer.
        if (card is ViewFollower vf)
        {
            LiftSorting(st, vf.SummaryIcon, 2);
            LiftSorting(st, vf.SummaryLeftArrow, 2);
            LiftSorting(st, vf.SummaryRightArrow, 2);
            if (vf.StatDivider != null)
            {
                var r = vf.StatDivider.GetComponent<Renderer>();
                if (r != null) r.forceRenderingOff = true;
            }
            Recolor(st, vf.AttackText, look.StatColor, onlyIfBase: true);
            Recolor(st, vf.HealthText, look.StatColor, onlyIfBase: true);
            Recolor(st, vf.FollowerText, look.RulesColor);
        }
        if (card is ViewSpell vs)
            Recolor(st, vs.SpellText, look.RulesColor);
        var spellView = card.GetComponent<ViewSpell>();
        if (spellView != null)
            Recolor(st, spellView.SpellText, look.RulesColor);
        Recolor(st, card.NameText, look.NameColor);
        Recolor(st, card.NameTextWithoutCost, look.NameColor);
        if (look.CostColor.HasValue && card.ViewOfferingCost != null)
        {
            foreach (TMP_Text t in card.ViewOfferingCost.GetComponentsInChildren<TMP_Text>(true))
                Recolor(st, t, look.CostColor.Value);
        }

        // The card body's own edge (its texture's mint / ice keyline would peek out at an angle).
        Transform basic = card.CardHolder.transform.Find("CardBasic");
        Renderer body = basic != null ? basic.GetComponentInChildren<Renderer>() : null;
        if (body != null)
        {
            st.EdgeBlock ??= new MaterialPropertyBlock();
            body.GetPropertyBlock(st.EdgeBlock);
            st.EdgeBlock.SetTexture("_BaseMap", Texture2D.whiteTexture);
            st.EdgeBlock.SetColor("_BaseColor", look.EdgeColor);
            body.SetPropertyBlock(st.EdgeBlock);
        }

        ApplyGlow(card, st);
    }

    void ApplyGlow(ViewCard card, CardState st)
    {
        bool rim = UseRim;
        CardHighlightEffect effect = card.CardHighlightEffect;
        if (effect != null)
        {
            foreach (SpriteRenderer r in effect.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (r.name.StartsWith("Highlight"))
                    r.forceRenderingOff = rim;
            }
        }

        if (st.Rim == null)
        {
            var go = new GameObject("ProtoRim");
            go.layer = card.CardHolder.layer;
            go.transform.SetParent(card.CardHolder.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 0.09f);
            st.Rim = go.AddComponent<SpriteRenderer>();
            st.Rim.sortingLayerName = "Default";
            st.Rim.sortingOrder = 0;
            st.Rim.material = RimMaterial();
        }

        if (st.RimEdge == null)
        {
            // On top of the frame (CardLayer -1), under the text: lights the card's own edge band.
            var go = new GameObject("ProtoRimEdge");
            go.layer = card.CardHolder.layer;
            go.transform.SetParent(card.CardHolder.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -0.003f);
            st.RimEdge = go.AddComponent<SpriteRenderer>();
            st.RimEdge.sortingLayerName = "CardLayer";
            st.RimEdge.sortingOrder = 0;
            st.RimEdge.material = RimMaterial();
            st.RimEdge.sprite = RimEdgeSprite();
        }

        bool lit = rim && card.IsHighlighted() && card.CardHolder.activeInHierarchy;
        st.Rim.enabled = lit;
        st.RimEdge.enabled = lit && Current.RimLightsEdge;
        if (!lit || effect == null)
            return;

        // Ready: a tight line. Target / Choice: the same line with a wider halo, so an ember target still reads
        // against a terracotta frame. Selected: Ready, brighter.
        HighlightState state = card.CurrentHighlightState;
        bool wide = state == HighlightState.Target || state == HighlightState.Choice;
        st.Rim.sprite = RimSprite(wide ? 0.42f : 0.26f);
        MeshHighlightSettings preset = effect.LivePreset;
        Color c = preset != null ? preset.glowColor : Color.white;
        float pulseSpeed = preset != null ? preset.pulseSpeed : 0.3f;
        float scale = effect.IntensityScale;
        // Gentle breath at the preset's rate; Selected burns brighter and steadier.
        float breath = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed * Mathf.PI * 2f);
        float strength = Mathf.Lerp(0.70f, 1.0f, breath) * (scale > 1.01f ? 1.35f : 1f);
        c.a = Mathf.Clamp01(strength);
        st.Rim.color = c;
        st.RimEdge.color = c;
    }

    static Material rimMaterial;

    static Material RimMaterial()
    {
        if (rimMaterial != null)
            return rimMaterial;
        // Plain alpha blend: on the dark board a coloured light painted over it reads the same as additive.
        rimMaterial = new Material(Shader.Find("Sprites/Default")) { name = "ProtoRim" };
        return rimMaterial;
    }

    static void LiftSorting(CardState st, Renderer r, int order)
    {
        if (r == null)
            return;
        if (!st.Sorting.ContainsKey(r))
            st.Sorting[r] = (r.sortingLayerID, r.sortingOrder);
        r.sortingLayerName = "CardLayer";
        r.sortingOrder = order;
    }

    static void Recolor(CardState st, TMP_Text t, Color c, bool onlyIfBase = false)
    {
        if (t == null)
            return;
        if (!st.TextColors.ContainsKey(t))
            st.TextColors[t] = t.color;
        if (onlyIfBase)
        {
            // Stats keep their raised / lowered colours; only the printed (white) value changes.
            bool isBase = t.color == Color.white || ApproximatelyEqual(t.color, c);
            if (!isBase)
                return;
        }
        if (!ApproximatelyEqual(t.color, c))
            t.color = c;
    }

    static bool ApproximatelyEqual(Color a, Color b) =>
        Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;

    void Restore(ViewCard card, CardState st)
    {
        if (st.Frame != null) Destroy(st.Frame.gameObject);
        if (st.Rim != null) Destroy(st.Rim.gameObject);
        if (st.RimEdge != null) Destroy(st.RimEdge.gameObject);
        foreach (var kv in st.TextColors)
        {
            if (kv.Key == null) continue;
            // only stats that still show the prototype colour go back to white; others belong to the game now
            kv.Key.color = kv.Value;
        }
        foreach (var kv in st.Sorting)
        {
            if (kv.Key == null) continue;
            kv.Key.sortingLayerID = kv.Value.layer;
            kv.Key.sortingOrder = kv.Value.order;
        }
        if (card is ViewFollower vf && vf.StatDivider != null)
        {
            var r = vf.StatDivider.GetComponent<Renderer>();
            if (r != null) r.forceRenderingOff = false;
        }
        if (card.CardHighlightEffect != null)
        {
            foreach (SpriteRenderer r in card.CardHighlightEffect.GetComponentsInChildren<SpriteRenderer>(true))
                if (r.name.StartsWith("Highlight")) r.forceRenderingOff = false;
        }
        Transform basic = card.CardHolder != null ? card.CardHolder.transform.Find("CardBasic") : null;
        Renderer body = basic != null ? basic.GetComponentInChildren<Renderer>() : null;
        if (body != null) body.SetPropertyBlock(null);
    }

    static string FramesRoot => Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "Claude", "CardLook", "frames");

    static Sprite LoadFrame(string folder, string layout)
    {
        if (string.IsNullOrEmpty(folder))
            return null;
        string key = folder + "/" + layout;
        if (sprites.TryGetValue(key, out Sprite cached))
            return cached;

        string path = Path.Combine(FramesRoot, folder, layout + ".png");
        Sprite sprite = null;
        if (File.Exists(path))
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            tex.LoadImage(File.ReadAllBytes(path));
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 4;
            // the card face is 5.54 units wide (CardBasic mesh)
            float ppu = tex.width / 5.54f;
            sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
        }
        else
        {
            Debug.LogWarning("Card look: missing frame " + path);
        }
        sprites[key] = sprite;
        return sprite;
    }

    static Sprite rimEdgeSprite;

    /// <summary>The card's outer edge band (the frame's 1.5-unit edge, ~0.1 world units), soft on its inner side.</summary>
    static Sprite RimEdgeSprite()
    {
        if (rimEdgeSprite != null)
            return rimEdgeSprite;
        const float cardW = 5.54f, cardH = 7.58f, radius = 0.245f, ppu = 160f;
        int w = Mathf.CeilToInt(cardW * ppu), h = Mathf.CeilToInt(cardH * ppu);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[w * h];
        float hx = cardW * 0.5f - radius, hy = cardH * 0.5f - radius;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float lx = (x + 0.5f) / ppu - cardW * 0.5f;
                float ly = (y + 0.5f) / ppu - cardH * 0.5f;
                float qx = Mathf.Abs(lx) - hx, qy = Mathf.Abs(ly) - hy;
                float sd = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                // full over the edge band (sd -0.11 .. 0), fading out over the next 0.06 inward
                float a = sd > 0f ? 0f : 1f - Mathf.Clamp01((-sd - 0.11f) / 0.06f);
                byte b = (byte)Mathf.RoundToInt(a * 255f);
                px[y * w + x] = new Color32(b, b, b, b);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(true);
        rimEdgeSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        return rimEdgeSprite;
    }

    /// <summary>A rounded-rect light hugging the card edge: a bright line at the edge and a short soft falloff.</summary>
    static Sprite RimSprite(float haloFalloff)
    {
        if (rimSprites.TryGetValue(haloFalloff, out Sprite cachedRim) && cachedRim != null)
            return cachedRim;
        const float cardW = 5.54f, cardH = 7.58f, radius = 0.245f, margin = 1.1f, ppu = 64f;
        int w = Mathf.CeilToInt((cardW + margin * 2) * ppu), h = Mathf.CeilToInt((cardH + margin * 2) * ppu);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[w * h];
        float hx = cardW * 0.5f - radius, hy = cardH * 0.5f - radius;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float lx = (x + 0.5f) / ppu - (cardW * 0.5f + margin);
                float ly = (y + 0.5f) / ppu - (cardH * 0.5f + margin);
                float qx = Mathf.Abs(lx) - hx, qy = Mathf.Abs(ly) - hy;
                float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                float d = Mathf.Max(outside, 0f);
                float line = Mathf.Exp(-(d * d) / (0.06f * 0.06f));
                float halo = Mathf.Exp(-d / haloFalloff) * (haloFalloff > 0.3f ? 0.85f : 0.7f);
                float a = outside < -0.02f ? 0f : Mathf.Clamp01(line + halo);
                byte b = (byte)Mathf.RoundToInt(a * 255f);
                px[y * w + x] = new Color32(b, b, b, b);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(true);
        Sprite rimSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        rimSprites[haloFalloff] = rimSprite;
        return rimSprite;
    }
}
#endif
