using UnityEngine;

/// <summary>
/// The grade every card painting gets (shader globals read by Pharmakos/CardArtClip). Lives at
/// Assets/Resources/Content/CardArtGrade.asset and is applied when play starts; edits in play mode show live.
/// Shipped as a vignette only: the art's corners fall into shadow and its colours are left alone
/// (Claude/CardLook study: stronger grades washed the art out next to the offering icons and portraits).
/// </summary>
[CreateAssetMenu(fileName = "CardArtGrade", menuName = "Hecatomb/Card Art Grade")]
public class CardArtGrade : ScriptableObject
{
    [Tooltip("0 = the original art, 1 = fully graded.")]
    [Range(0f, 1f)] public float Strength = 1f;

    [Tooltip("Edge darkening inside the art rect. Past about 1.16 the corners clip to black.")]
    [Range(0f, 2f)] public float Vignette = 1f;

    [Header("Colour (1 / white / black / 0 = untouched)")]
    [Tooltip("Saturation multiplier.")]
    [Range(0f, 1.5f)] public float Saturation = 1f;
    [Tooltip("Multiplied into the art (linear).")]
    public Color Tint = Color.white;
    [Tooltip("The colour the blacks lift toward (linear).")]
    public Color Shadow = Color.black;
    [Tooltip("Highlight compression: darkens brights more than darks.")]
    [Range(0f, 2f)] public float Shoulder = 0f;

    const string ResourcePath = "Content/CardArtGrade";

    static readonly int StrengthId = Shader.PropertyToID("_ArtGradeStrength");
    static readonly int SaturationId = Shader.PropertyToID("_ArtGradeSaturation");
    static readonly int TintId = Shader.PropertyToID("_ArtGradeTint");
    static readonly int ShadowId = Shader.PropertyToID("_ArtGradeShadow");
    static readonly int ShoulderId = Shader.PropertyToID("_ArtGradeShoulder");
    static readonly int VignetteId = Shader.PropertyToID("_ArtGradeVignette");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ApplyOnStart()
    {
        CardArtGrade grade = Resources.Load<CardArtGrade>(ResourcePath);
        if (grade != null)
            grade.Apply();
        else
            Shader.SetGlobalFloat(StrengthId, 0f);
    }

    public void Apply()
    {
        Shader.SetGlobalFloat(StrengthId, Strength);
        Shader.SetGlobalFloat(SaturationId, Saturation);
        Shader.SetGlobalVector(TintId, Tint);
        Shader.SetGlobalVector(ShadowId, Shadow);
        Shader.SetGlobalFloat(ShoulderId, Shoulder);
        Shader.SetGlobalFloat(VignetteId, Vignette);
    }

#if UNITY_EDITOR
    // The scene view shows the shipped grade too (shader globals otherwise linger from the last play session).
    [UnityEditor.InitializeOnLoadMethod]
    static void ApplyInEditor() => UnityEditor.EditorApplication.delayCall += ApplyOnStart;

    void OnValidate()
    {
        if (Application.isPlaying)
            Apply();
    }
#endif
}
