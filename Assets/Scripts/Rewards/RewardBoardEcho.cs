using UnityEngine;

/// <summary>
/// Lays the board of the fight just won round the card reward altar exactly as it lay round the altar that dropped onto
/// it (<see cref="AltarDropTransition"/>), so the swap from the combat camera to the reward camera shows the same ground
/// in the same place instead of a different crop of it.
///
/// Put it on an empty object in the card reward area. In play mode it places itself where the combat world's origin
/// lands when the drop's altar is mapped onto <see cref="RewardAltar"/>, then copies the combat ground (mesh, pose,
/// material with its own tiling) into <see cref="Ground"/> and the board's 3D back edge under itself. The usual
/// <see cref="RewardGround"/> is switched off while this shows. With no drop assigned on the Controller it does nothing
/// and the RewardGround stays.
/// </summary>
public class RewardBoardEcho : MonoBehaviour
{
    [Tooltip("The drop whose altar stands in for this area's altar on the combat board.")]
    public AltarDropTransition Drop;
    [Tooltip("The combat board's ground (GameField/.../NewBackgroundHolder/Background).")]
    public MeshRenderer CombatGround;
    [Tooltip("This area's own altar.")]
    public Transform RewardAltar;
    [Tooltip("Child that shows the copy of the combat ground.")]
    public MeshRenderer Ground;
    [Tooltip("This area's usual ground, hidden while the echo shows.")]
    public GameObject RewardGround;

    GameObject backEdge;
    GameObject backEdgeSource;

    void OnEnable()
    {
        if (!Application.isPlaying)
            return;

        bool show = Drop != null && CombatGround != null && RewardAltar != null && Ground != null
            && Controller.Instance != null && Controller.Instance.AltarDrop == Drop;
        Ground.gameObject.SetActive(show);
        if (RewardGround != null)
            RewardGround.SetActive(!show);
        if (!show)
        {
            SetBackEdge(null);
            return;
        }

        // The drop's altar rests at its landing pose; map that pose onto this area's altar (same scale, so rigid).
        Transform dropAltar = Drop.Altar;
        Quaternion toReward = RewardAltar.rotation * Quaternion.Inverse(dropAltar.rotation);
        transform.SetPositionAndRotation(RewardAltar.position + toReward * (-dropAltar.position), toReward);
        transform.localScale = Vector3.one;

        Transform combat = CombatGround.transform;
        Ground.transform.SetParent(transform, false);
        Ground.transform.localPosition = combat.position;
        Ground.transform.localRotation = combat.rotation;
        Ground.transform.localScale = combat.lossyScale;
        MeshFilter combatMesh = CombatGround.GetComponent<MeshFilter>();
        MeshFilter groundMesh = Ground.GetComponent<MeshFilter>();
        if (combatMesh != null && groundMesh != null)
            groundMesh.sharedMesh = combatMesh.sharedMesh;
        Ground.sharedMaterial = CombatGround.sharedMaterial;

        BoardStyle style = View.Instance != null ? View.Instance.CurrentBoardStyle : null;
        SetBackEdge(style != null ? style.BackEdge : null);
    }

    // The back edge is built in combat world space (View places it at the world origin), and this object stands where
    // that origin maps to.
    void SetBackEdge(GameObject prefab)
    {
        if (prefab == backEdgeSource && (backEdge != null || prefab == null))
            return;
        if (backEdge != null)
            Destroy(backEdge);
        backEdge = null;
        backEdgeSource = prefab;
        if (prefab == null)
            return;
        backEdge = Instantiate(prefab, transform);
        backEdge.name = prefab.name;
        backEdge.transform.localPosition = Vector3.zero;
        backEdge.transform.localRotation = Quaternion.identity;
        backEdge.transform.localScale = Vector3.one;
        foreach (Transform t in backEdge.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = gameObject.layer;
    }
}
