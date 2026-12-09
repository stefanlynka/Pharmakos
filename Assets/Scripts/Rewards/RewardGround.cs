using UnityEngine;

/// <summary>
/// The ground a reward altar stands on: the painted board of the fight just won (<see cref="View.CurrentBoardStyle"/>),
/// so the rewards are handed out on that battlefield, or a fixed board for screens that don't follow a fight (the
/// ritual reward mostly opens after a temple, so it stands on the Temple board). Put it on a quad laid over the reward camera's view the way the
/// combat ground covers the combat camera's, so the board's composition (calm arena in the middle, story in the
/// margins) lands the same way.
///
/// In play mode the renderer's material is replaced by the current board's Ground material (the one in the scene is
/// only the editor preview). Board materials carry tiling tuned for the combat plane, so the quad's tiling is reset to
/// 1 x 1 through a property block, in the editor too.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshRenderer))]
public class RewardGround : MonoBehaviour
{
    [Tooltip("On: show the board of the fight just won. Off: always show the Fallback Board.")]
    public bool FollowLastFight = true;

    [Tooltip("Shown when Follow Last Fight is off, or when no painted board has been fought yet (or the last one has no BoardStyle).")]
    public BoardStyle FallbackBoard;

    MeshRenderer meshRenderer;
    MaterialPropertyBlock block;
    Material applied;

    void OnEnable()
    {
        applied = null;
        Refresh();
    }

    void LateUpdate()
    {
        if (Application.isPlaying)
            Refresh();
    }

    void Refresh()
    {
        if (meshRenderer == null)
            meshRenderer = GetComponent<MeshRenderer>();

        Material ground = meshRenderer.sharedMaterial;
        if (Application.isPlaying)
        {
            BoardStyle style = FollowLastFight && View.Instance != null ? View.Instance.CurrentBoardStyle : null;
            if (style == null || style.Ground == null)
                style = FallbackBoard;
            if (style != null && style.Ground != null)
                ground = style.Ground;
        }
        if (ground == applied)
            return;

        applied = ground;
        if (Application.isPlaying)
            meshRenderer.sharedMaterial = ground;
        block ??= new MaterialPropertyBlock();
        meshRenderer.GetPropertyBlock(block);
        block.SetVector("_BaseMap_ST", new Vector4(1f, 1f, 0f, 0f));
        meshRenderer.SetPropertyBlock(block);
    }
}
