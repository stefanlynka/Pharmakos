using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds the event krater's meshes (Tools → Events → Build Krater Meshes): a calyx krater thrown as a surface of
/// revolution, so the painted frieze wraps it with clean UVs, plus the terracotta tablets the choices are written on
/// and the black-glaze stands they lean in.
///
/// Krater.asset has two submeshes: 0 the black glaze (foot, stem, bowl, lip, inside, handles), 1 the painted wall,
/// whose UVs run u = 0..1 once round (u = 0 faces local -Z, increasing toward +X, i.e. clockwise seen from above) and
/// v = 0..1 from the wall's foot to its top. The glaze's v runs 0..1 along the whole profile by arc length (foot edge,
/// up the outside, over the lip, down the inside), for the wear map (Tools/Events/krater_glaze.py, which copies the
/// profile); the handles sample a plain stretch of the bowl. The krater stands on y = 0 and is 1 unit tall.
/// </summary>
public static class KraterBuilder
{
    const string Folder = "Assets/Events/Krater";
    const int Segments = 160;

    // Outside profile (height, radius), foot to lip. Indices WallStart..WallEnd are the painted wall.
    static readonly Vector2[] Outside =
    {
        new Vector2(0.000f, 0.000f),
        new Vector2(0.000f, 0.255f),
        new Vector2(0.010f, 0.268f),
        new Vector2(0.028f, 0.262f),
        new Vector2(0.044f, 0.225f),
        new Vector2(0.060f, 0.150f),
        new Vector2(0.085f, 0.112f),
        new Vector2(0.120f, 0.106f),
        new Vector2(0.150f, 0.130f),
        new Vector2(0.185f, 0.205f),
        new Vector2(0.220f, 0.295f),
        new Vector2(0.255f, 0.365f),
        new Vector2(0.290f, 0.412f),
        new Vector2(0.320f, 0.438f),
        new Vector2(0.333f, 0.446f),
        new Vector2(0.343f, 0.437f),
        new Vector2(0.355f, 0.441f),
        // painted wall
        new Vector2(0.360f, 0.442f),
        new Vector2(0.420f, 0.446f),
        new Vector2(0.500f, 0.450f),
        new Vector2(0.600f, 0.455f),
        new Vector2(0.700f, 0.462f),
        new Vector2(0.800f, 0.472f),
        new Vector2(0.860f, 0.482f),
        new Vector2(0.900f, 0.495f),
        // lip, then down the inside
        new Vector2(0.930f, 0.515f),
        new Vector2(0.955f, 0.533f),
        new Vector2(0.970f, 0.540f),
        new Vector2(0.981f, 0.534f),
        new Vector2(0.984f, 0.518f),
        new Vector2(0.972f, 0.498f),
        new Vector2(0.900f, 0.474f),
        new Vector2(0.700f, 0.442f),
        new Vector2(0.500f, 0.420f),
        new Vector2(0.420f, 0.390f),
        new Vector2(0.385f, 0.300f),
        new Vector2(0.375f, 0.000f),
    };
    const int WallStart = 17;
    const int WallEnd = 24;

    [MenuItem("Tools/Events/Build Krater Meshes")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Events", "Krater");

        SaveMesh(BuildKrater(), Folder + "/Krater.asset");
        for (int i = 0; i < 4; i++)
            SaveMesh(BuildTablet(i), Folder + "/Tablet" + i + ".asset");
        SaveMesh(BuildTabletStand(), Folder + "/TabletStand.asset");
        SaveMesh(BuildHeartstring(), Folder + "/Heartstring.asset");
        Mesh wall = BuildBackWall();
        if (wall != null)
            SaveMesh(wall, Folder + "/BackWall.asset");
        AssetDatabase.SaveAssets();
        Debug.Log("KraterBuilder: built Krater.asset, 4 tablets, the tablet stand, the heartstring and the back wall in " + Folder);
    }

    static void SaveMesh(Mesh mesh, string path)
    {
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
        {
            existing.Clear();
            EditorUtility.CopySerialized(mesh, existing);
            EditorUtility.SetDirty(existing);
        }
        else
        {
            AssetDatabase.CreateAsset(mesh, path);
        }
    }

    // Thrown by hand: the wall wanders a little round and up.
    static float Wobble(float angle, float height)
    {
        return 1f + 0.006f * Mathf.Sin(angle * 2f + height * 3f) + 0.004f * Mathf.Sin(angle * 3f + 1.3f);
    }

    static Mesh BuildKrater()
    {
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var glaze = new List<int>();
        var wall = new List<int>();

        // Arc length along the painted wall, for its v, and along the whole profile, for the glaze's.
        float wallLength = 0f;
        for (int i = WallStart; i < WallEnd; i++)
            wallLength += Vector2.Distance(Outside[i], Outside[i + 1]);
        float profileLength = 0f;
        for (int i = 0; i < Outside.Length - 1; i++)
            profileLength += Vector2.Distance(Outside[i], Outside[i + 1]);
        float along = 0f;

        // Each profile segment gets its own ring pair so the glaze/wall split and hard creases stay clean.
        float run = 0f;
        for (int p = 0; p < Outside.Length - 1; p++)
        {
            Vector2 a = Outside[p];
            Vector2 b = Outside[p + 1];
            bool painted = p >= WallStart && p < WallEnd;
            float segLength = Vector2.Distance(a, b);
            float va = painted ? run / wallLength : along / profileLength;
            float vb = painted ? (run + segLength) / wallLength : (along + segLength) / profileLength;
            if (painted)
                run += segLength;
            along += segLength;

            int baseIndex = verts.Count;
            for (int s = 0; s <= Segments; s++)
            {
                float u = s / (float)Segments;
                float angle = u * Mathf.PI * 2f;
                verts.Add(Ring(angle, a));
                uvs.Add(new Vector2(u, va));
                verts.Add(Ring(angle, b));
                uvs.Add(new Vector2(u, vb));
            }

            List<int> target = painted ? wall : glaze;
            for (int s = 0; s < Segments; s++)
            {
                int i0 = baseIndex + s * 2;
                int i1 = i0 + 1;
                int i2 = i0 + 2;
                int i3 = i0 + 3;
                // Outside faces outward; the inside run of the profile goes downward, so the same winding faces inward.
                target.Add(i0); target.Add(i1); target.Add(i2);
                target.Add(i1); target.Add(i3); target.Add(i2);
            }
        }

        AddHandle(verts, uvs, glaze, Mathf.PI * 0.5f);
        AddHandle(verts, uvs, glaze, Mathf.PI * 1.5f);

        var mesh = new Mesh { name = "Krater" };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(glaze, 0);
        mesh.SetTriangles(wall, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    // u = 0 faces -Z (toward a camera looking down +Z), increasing clockwise seen from above.
    static Vector3 Ring(float angle, Vector2 profile)
    {
        float r = profile.y * Wobble(angle, profile.x);
        return new Vector3(Mathf.Sin(angle) * r, profile.x, -Mathf.Cos(angle) * r);
    }

    /// <summary>An upswept loop handle on the bowl, like a calyx krater's, centred on <paramref name="centre"/>.</summary>
    static void AddHandle(List<Vector3> verts, List<Vector2> uvs, List<int> tris, float centre)
    {
        const int along = 28;
        const int around = 12;
        const float tube = 0.019f;

        var path = new Vector3[along + 1];
        for (int i = 0; i <= along; i++)
        {
            float t = i / (float)along;
            float lift = Mathf.Max(0f, Mathf.Sin(Mathf.PI * t));
            float radius = 0.405f + 0.13f * lift;
            float height = 0.285f + 0.12f * Mathf.Pow(lift, 0.8f);
            float angle = centre + 0.34f * Mathf.Cos(Mathf.PI * t);
            path[i] = new Vector3(Mathf.Sin(angle) * radius, height, -Mathf.Cos(angle) * radius);
        }

        int baseIndex = verts.Count;
        for (int i = 0; i <= along; i++)
        {
            Vector3 tangent = (path[Mathf.Min(i + 1, along)] - path[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 side = Vector3.Cross(tangent, Vector3.up).normalized;
            if (side.sqrMagnitude < 0.01f)
                side = Vector3.right;
            Vector3 up = Vector3.Cross(side, tangent).normalized;
            // Taper toward the roots, as if pulled from the clay.
            float t = i / (float)along;
            float thickness = tube * (0.85f + 0.3f * Mathf.Sin(Mathf.PI * t));
            for (int j = 0; j <= around; j++)
            {
                float a = j / (float)around * Mathf.PI * 2f;
                verts.Add(path[i] + (Mathf.Cos(a) * side + Mathf.Sin(a) * up) * thickness);
                // A plain stretch of the bowl's glaze (v ~0.22), so no lip or foot marks land on the handles.
                uvs.Add(new Vector2(0.02f + 0.1f * t, 0.22f + 0.01f * j / around));
            }
        }

        for (int i = 0; i < along; i++)
        {
            for (int j = 0; j < around; j++)
            {
                int a = baseIndex + i * (around + 1) + j;
                int b = a + around + 1;
                tris.Add(a); tris.Add(a + 1); tris.Add(b);
                tris.Add(a + 1); tris.Add(b + 1); tris.Add(b);
            }
        }
    }

    // The tablet face is the UI button tile (Images/UI/Button3.png, copied to Krater/TabletFace.png with mipmaps), laid
    // out the way a Tiled UI image is: fixed borders, the key bands and the fill repeated a whole number of times so the
    // key keeps its proportions. Source borders in pixels (left, bottom, right, top) and its size:
    static readonly Vector4 FaceBorder = new Vector4(230f, 227f, 212f, 200f);
    static readonly Vector2 FaceSize = new Vector2(1300f, 1254f);
    // World units per source pixel: the key band then shows about as thick as a UI button's (~28 px at 1080p) from the
    // krater camera, the UI's 8.2 pixels-per-unit multiplier.
    const float FaceScale = 0.045f / 230f;

    public const float TabletWidth = 0.62f;
    public const float TabletHeight = 0.36f;
    public const float TabletThickness = 0.032f;
    public const float StandHeight = 0.034f;

    /// <summary>
    /// A fired-clay tablet with the button tile on its face, standing on its bottom edge: X across (centred), Y up from
    /// 0 to <see cref="TabletHeight"/>, the face toward -Z at z = 0 and the back at +<see cref="TabletThickness"/>.
    /// Hand-made: its outline wanders a little and the face bows. Submesh 0 is the face, 1 the edges and back.
    /// </summary>
    static Mesh BuildTablet(int seed)
    {
        float phase = seed * 1.7f;
        float w = TabletWidth;
        float h = TabletHeight;

        // Columns and rows: (position, u or v) pairs per cell edge; the middles repeat the tile's middle.
        List<Vector4> cols = Slices(w, FaceBorder.x, FaceBorder.z, FaceSize.x);
        List<Vector4> rows = Slices(h, FaceBorder.y, FaceBorder.w, FaceSize.y);

        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var face = new List<int>();
        var edge = new List<int>();

        foreach (Vector4 c in cols)
        {
            foreach (Vector4 r in rows)
            {
                // c = (x0, x1, u0, u1), r = (y0, y1, v0, v1); x measured from the left edge.
                int b = verts.Count;
                verts.Add(TabletPoint(c.x, r.x, 0f, phase));
                verts.Add(TabletPoint(c.x, r.y, 0f, phase));
                verts.Add(TabletPoint(c.y, r.y, 0f, phase));
                verts.Add(TabletPoint(c.y, r.x, 0f, phase));
                uvs.Add(new Vector2(c.z, r.z));
                uvs.Add(new Vector2(c.z, r.w));
                uvs.Add(new Vector2(c.w, r.w));
                uvs.Add(new Vector2(c.w, r.z));
                // Seen from -Z (the front): bottom-left, top-left, top-right is clockwise.
                face.Add(b); face.Add(b + 1); face.Add(b + 2);
                face.Add(b); face.Add(b + 2); face.Add(b + 3);
            }
        }

        // Outline, counter-clockwise seen from the front, for the edges and the back.
        var outline = new List<Vector2>();
        const int perSide = 24;
        for (int i = 0; i < perSide; i++) outline.Add(new Vector2(w * i / perSide, 0f));
        for (int i = 0; i < perSide; i++) outline.Add(new Vector2(w, h * i / perSide));
        for (int i = 0; i < perSide; i++) outline.Add(new Vector2(w * (1f - i / (float)perSide), h));
        for (int i = 0; i < perSide; i++) outline.Add(new Vector2(0f, h * (1f - i / (float)perSide)));

        int edgeBase = verts.Count;
        int n = outline.Count;
        for (int i = 0; i <= n; i++)
        {
            Vector2 o = outline[i % n];
            verts.Add(TabletPoint(o.x, o.y, 0f, phase));
            verts.Add(TabletPoint(o.x, o.y, TabletThickness, phase));
            uvs.Add(new Vector2(i / (float)n, 0f));
            uvs.Add(new Vector2(i / (float)n, 1f));
        }
        for (int i = 0; i < n; i++)
        {
            int a = edgeBase + i * 2;
            // front edge a, back edge a + 1; the next pair along the outline is a + 2, a + 3
            edge.Add(a); edge.Add(a + 2); edge.Add(a + 1);
            edge.Add(a + 1); edge.Add(a + 2); edge.Add(a + 3);
        }

        int backCentre = verts.Count;
        verts.Add(TabletPoint(w * 0.5f, h * 0.5f, TabletThickness, phase));
        uvs.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i < n; i++)
        {
            verts.Add(TabletPoint(outline[i].x, outline[i].y, TabletThickness, phase));
            uvs.Add(new Vector2(outline[i].x / w, outline[i].y / h));
        }
        for (int i = 0; i < n; i++)
        {
            edge.Add(backCentre);
            edge.Add(backCentre + 1 + i);
            edge.Add(backCentre + 1 + (i + 1) % n);
        }

        var mesh = new Mesh { name = "Tablet" + seed };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 2;
        mesh.SetTriangles(face, 0);
        mesh.SetTriangles(edge, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>
    /// Cell edges along one side of the face: (start, end, uv start, uv end) per cell, from 0 to <paramref name="length"/>.
    /// Two cells per border, then the tile's middle repeated a whole number of times (stretched a little to fit), each
    /// repeat split in four so the bow and wobble stay smooth.
    /// </summary>
    static List<Vector4> Slices(float length, float lowPx, float highPx, float sizePx)
    {
        var cells = new List<Vector4>();
        float low = lowPx * FaceScale;
        float high = highPx * FaceScale;
        float midPx = sizePx - lowPx - highPx;
        float mid = length - low - high;
        int repeats = Mathf.Max(1, Mathf.RoundToInt(mid / (midPx * FaceScale)));
        float uLow = lowPx / sizePx;
        float uHigh = 1f - highPx / sizePx;

        for (int i = 0; i < 2; i++)
            cells.Add(new Vector4(low * i / 2f, low * (i + 1) / 2f, uLow * i / 2f, uLow * (i + 1) / 2f));
        float span = mid / repeats;
        for (int r = 0; r < repeats; r++)
        {
            for (int k = 0; k < 4; k++)
            {
                float a = low + span * r + span * k / 4f;
                float b = low + span * r + span * (k + 1) / 4f;
                cells.Add(new Vector4(a, b, Mathf.Lerp(uLow, uHigh, k / 4f), Mathf.Lerp(uLow, uHigh, (k + 1) / 4f)));
            }
        }
        for (int i = 0; i < 2; i++)
            cells.Add(new Vector4(length - high + high * i / 2f, length - high + high * (i + 1) / 2f,
                uHigh + (1f - uHigh) * i / 2f, uHigh + (1f - uHigh) * (i + 1) / 2f));
        return cells;
    }

    /// <summary>A point of the tablet: x from its left edge, y up from its foot, z back from the face.</summary>
    static Vector3 TabletPoint(float x, float y, float z, float phase)
    {
        float w = TabletWidth;
        float h = TabletHeight;
        float nx = x / w;
        float ny = y / h;
        // The outline wanders by a millimetre or two, more toward the corners, which are softly knocked off.
        float edgeX = Mathf.Max(0f, 1f - Mathf.Min(nx, 1f - nx) * 6f);
        float edgeY = Mathf.Max(0f, 1f - Mathf.Min(ny, 1f - ny) * 6f);
        float dx = 0.0035f * Mathf.Sin(ny * 9.1f + phase) * edgeX * Mathf.Sign(nx - 0.5f);
        float dy = 0.003f * Mathf.Sin(nx * 7.3f + phase * 1.3f) * edgeY * Mathf.Sign(ny - 0.5f);
        float corner = edgeX * edgeY;
        dx -= 0.006f * corner * Mathf.Sign(nx - 0.5f);
        dy -= 0.006f * corner * Mathf.Sign(ny - 0.5f);
        // The face bows out a little in the middle, as a slab of clay does in the kiln.
        float bow = 0.005f * (1f - (2f * nx - 1f) * (2f * nx - 1f)) * (1f - (2f * ny - 1f) * (2f * ny - 1f));
        return new Vector3(x - w * 0.5f + dx, y + dy, z - bow * (1f - z / TabletThickness * 0.5f));
    }

    /// <summary>
    /// The black-glaze stand a tablet leans in: a low base with softened edges, the tablet's foot set into its top just
    /// behind the front, and a wedge behind holding it up (hidden from the krater camera). The base is centred on X,
    /// its top at y = <see cref="StandHeight"/>; the tablet's foot sits at z = 0 there.
    /// </summary>
    static Mesh BuildTabletStand()
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        float halfW = TabletWidth * 0.5f + 0.035f;
        // base: front at z -0.05, back at z 0.17
        AddChamferBox(verts, tris, new Vector3(-halfW, 0f, -0.05f), new Vector3(halfW, StandHeight, 0.17f), 0.008f);
        // wedge behind the tablet, a little narrower than it, its front slope just behind the tablet's back at the
        // rest lean (EventChoiceTablet.RestLean, 44 degrees)
        float wedgeHalf = TabletWidth * 0.5f - 0.06f;
        float lean = 44f * Mathf.Deg2Rad;
        float backAtFoot = TabletThickness / Mathf.Cos(lean) + 0.006f;
        const float wedgeHeight = 0.15f;
        AddWedge(verts, tris, wedgeHalf,
            new Vector2(backAtFoot, StandHeight),
            new Vector2(backAtFoot + wedgeHeight * Mathf.Tan(lean), StandHeight + wedgeHeight),
            new Vector2(backAtFoot + wedgeHeight * Mathf.Tan(lean) + 0.03f, StandHeight));

        var mesh = new Mesh { name = "TabletStand" };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        var uv = new Vector2[verts.Count];
        for (int i = 0; i < uv.Length; i++)
            uv[i] = new Vector2(0.03f + verts[i].x * 0.05f, 0.22f);   // a plain stretch of the glaze map
        mesh.uv = uv;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>A box from <paramref name="min"/> to <paramref name="max"/> with its top edges chamfered; flat-shaded.</summary>
    static void AddChamferBox(List<Vector3> verts, List<int> tris, Vector3 min, Vector3 max, float chamfer)
    {
        float c = chamfer;
        // Corner rings: bottom, under the chamfer, top (inset).
        Vector3[] ring(float y, float inset) => new[]
        {
            new Vector3(min.x + inset, y, min.z + inset),
            new Vector3(min.x + inset, y, max.z - inset),
            new Vector3(max.x - inset, y, max.z - inset),
            new Vector3(max.x - inset, y, min.z + inset),
        };
        Vector3[] r0 = ring(min.y, 0f);
        Vector3[] r1 = ring(max.y - c, 0f);
        Vector3[] r2 = ring(max.y, c);
        Band(verts, tris, r0, r1);
        Band(verts, tris, r1, r2);
        // top
        int b = verts.Count;
        verts.AddRange(r2);
        tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
        tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
    }

    /// <summary>Quads joining two rings of four (lower, upper), wound to face outward; each its own vertices.</summary>
    static void Band(List<Vector3> verts, List<int> tris, Vector3[] lower, Vector3[] upper)
    {
        for (int i = 0; i < 4; i++)
        {
            int j = (i + 1) % 4;
            int b = verts.Count;
            verts.Add(lower[i]); verts.Add(upper[i]); verts.Add(upper[j]); verts.Add(lower[j]);
            // rings run min-z/min-x corner, then +z, +x...: counter-clockwise seen from above, so this faces outward
            tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
            tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
        }
    }

    /// <summary>A triangular wedge across X, its cross-section (z, y) front-bottom p0, top p2, back-bottom p1.</summary>
    static void AddWedge(List<Vector3> verts, List<int> tris, float halfW, Vector2 p0, Vector2 p2, Vector2 p1)
    {
        Vector3 L(Vector2 p) => new Vector3(-halfW, p.y, p.x);
        Vector3 R(Vector2 p) => new Vector3(halfW, p.y, p.x);
        void Quad(Vector3 a, Vector3 b2, Vector3 c2, Vector3 d)
        {
            int b = verts.Count;
            verts.Add(a); verts.Add(b2); verts.Add(c2); verts.Add(d);
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
            tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
        }
        void Tri(Vector3 a, Vector3 b2, Vector3 c2)
        {
            int b = verts.Count;
            verts.Add(a); verts.Add(b2); verts.Add(c2);
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
        }
        Quad(L(p0), L(p2), R(p2), R(p0));   // front slope
        Quad(R(p1), R(p2), L(p2), L(p1));   // back slope
        Tri(L(p0), L(p1), L(p2));           // left end
        Tri(R(p0), R(p2), R(p1));           // right end
    }

    /// <summary>
    /// A heartstring as a thing: a cord of two twisted gold strands laid in the S of the heartstring icon
    /// (Images/Misc/Heartstrings/Heartstring.png), a spiral curling in at each end. In the XY plane, facing -Z,
    /// about 1 unit across, centred on the origin.
    /// </summary>
    static Mesh BuildHeartstring()
    {
        // One spiral from its inner end out to the origin; the other is the same turned half round.
        var centre = new Vector2(-0.235f, -0.115f);
        float outer = centre.magnitude;
        const float inner = 0.04f;
        const float turns = 1.6f;
        float sweep = turns * Mathf.PI * 2f;
        float end = Mathf.Atan2(-centre.y, -centre.x);
        const int perSpiral = 150;
        var half = new List<Vector2>();
        for (int i = 0; i <= perSpiral; i++)
        {
            float f = i / (float)perSpiral;
            // Ease the radius so the inner curl is tight and the outer sweep is long.
            float r = Mathf.Lerp(inner, outer, f * f * (0.6f + 0.4f * f) / 1f);
            float a = end - sweep + sweep * f;
            half.Add(centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
        }
        var path = new List<Vector3>();
        foreach (Vector2 p in half)
            path.Add(p);
        for (int i = half.Count - 2; i >= 0; i--)
            path.Add(-half[i]);

        var verts = new List<Vector3>();
        var tris = new List<int>();
        var uvs = new List<Vector2>();
        const int around = 8;
        const float strand = 0.022f;
        const float offset = 0.018f;
        const float twist = 0.9f;     // radians per path step
        float length = 0f;
        for (int k = 0; k < 2; k++)
        {
            int baseIndex = verts.Count;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 t = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 n = new Vector3(-t.y, t.x, 0f);
                Vector3 b = Vector3.forward;
                float alpha = i * twist * 0.12f + k * Mathf.PI;
                Vector3 centreLine = path[i] + (n * Mathf.Cos(alpha) + b * Mathf.Sin(alpha)) * offset;
                // The ends taper to a point, like a cut cord whipped tight.
                float taper = Mathf.Clamp01(Mathf.Min(i, path.Count - 1 - i) / 6f);
                float radius = strand * (0.35f + 0.65f * taper);
                if (k == 0 && i > 0)
                    length += Vector3.Distance(path[i], path[i - 1]);
                for (int j = 0; j <= around; j++)
                {
                    float a = j / (float)around * Mathf.PI * 2f;
                    verts.Add(centreLine + (n * Mathf.Cos(a) + b * Mathf.Sin(a)) * radius);
                    uvs.Add(new Vector2(i / (float)(path.Count - 1), j / (float)around));
                }
            }
            for (int i = 0; i < path.Count - 1; i++)
            {
                for (int j = 0; j < around; j++)
                {
                    int a = baseIndex + i * (around + 1) + j;
                    int c = a + around + 1;
                    tris.Add(a); tris.Add(c); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(c); tris.Add(c + 1);
                }
            }
        }

        var mesh = new Mesh { name = "Heartstring" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    [System.Serializable]
    class WallBlock { public float x0, x1, y0, y1, proud, bulge; }

    [System.Serializable]
    class WallLayout { public float width, height, joint; public List<WallBlock> blocks; }

    /// <summary>
    /// The stage's back wall from the layout Tools/Events/krater_wall.py writes (BackWall.json, beside its texture):
    /// a recessed mortar bed over the whole wall and, standing proud of it, one bevelled slab per block whose face
    /// bulges a little. The wall stands on y = 0 in the XY plane, its face toward -Z; UVs are planar over the wall
    /// rect, matching BackWall.png.
    /// </summary>
    static Mesh BuildBackWall()
    {
        var json = AssetDatabase.LoadAssetAtPath<TextAsset>(Folder + "/BackWall.json");
        if (json == null)
        {
            Debug.LogWarning("KraterBuilder: no BackWall.json; run Tools/Events/krater_wall.py first.");
            return null;
        }
        WallLayout layout = JsonUtility.FromJson<WallLayout>(json.text);
        float x0 = -layout.width / 2f;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        System.Func<Vector3, Vector2> uv = p => new Vector2((p.x - x0) / layout.width, p.y / layout.height);
        System.Action<Vector3, Vector3, Vector3, Vector3> quad = (a, b, c, d) =>
        {
            // a, b, c, d counter-clockwise seen from the front (-Z side).
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            uvs.Add(uv(a)); uvs.Add(uv(b)); uvs.Add(uv(c)); uvs.Add(uv(d));
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
            tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
        };

        // The mortar bed, a little behind the blocks' backs.
        const float bed = 0.01f;
        quad(new Vector3(x0, 0f, bed), new Vector3(-x0, 0f, bed), new Vector3(-x0, layout.height, bed), new Vector3(x0, layout.height, bed));

        const float bevel = 0.012f;
        const int nx = 6, ny = 3;
        float half = layout.joint / 2f;
        foreach (WallBlock b in layout.blocks)
        {
            float bx0 = b.x0 + half, bx1 = b.x1 - half, by0 = b.y0 + half, by1 = b.y1 - half;
            float fx0 = bx0 + bevel, fx1 = bx1 - bevel, fy0 = by0 + bevel, fy1 = by1 - bevel;
            float front = -b.proud;
            float shoulder = front + bevel;

            // Face: a grid so it can bulge.
            int start = verts.Count;
            for (int j = 0; j <= ny; j++)
            {
                for (int i = 0; i <= nx; i++)
                {
                    float s = i / (float)nx, t = j / (float)ny;
                    float bulge = b.bulge * (1f - Mathf.Pow(2f * s - 1f, 2f)) * (1f - Mathf.Pow(2f * t - 1f, 2f));
                    var p = new Vector3(Mathf.Lerp(fx0, fx1, s), Mathf.Lerp(fy0, fy1, t), front - bulge);
                    verts.Add(p);
                    uvs.Add(uv(p));
                }
            }
            for (int j = 0; j < ny; j++)
            {
                for (int i = 0; i < nx; i++)
                {
                    int a = start + j * (nx + 1) + i;
                    int c = a + nx + 1;
                    tris.Add(a); tris.Add(c + 1); tris.Add(a + 1);
                    tris.Add(a); tris.Add(c); tris.Add(c + 1);
                }
            }

            // Bevel from the face's edge out to the block's rect, then straight back to the bed.
            var f = new[] { new Vector3(fx0, fy0, front), new Vector3(fx1, fy0, front), new Vector3(fx1, fy1, front), new Vector3(fx0, fy1, front) };
            var r = new[] { new Vector3(bx0, by0, shoulder), new Vector3(bx1, by0, shoulder), new Vector3(bx1, by1, shoulder), new Vector3(bx0, by1, shoulder) };
            var k = new[] { new Vector3(bx0, by0, bed), new Vector3(bx1, by0, bed), new Vector3(bx1, by1, bed), new Vector3(bx0, by1, bed) };
            for (int e = 0; e < 4; e++)
            {
                int n = (e + 1) % 4;
                quad(r[e], r[n], f[n], f[e]);
                quad(k[e], k[n], r[n], r[e]);
            }
        }

        var mesh = new Mesh { name = "BackWall" };
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }
}
