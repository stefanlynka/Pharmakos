using UnityEngine;

/// <summary>
/// Poseidon's Tide on the ground (Docs/Design/GodFights.md): painted water lies over the board, deeper and rougher as the
/// Tide rises, and drains away when it goes out. On the Poseidon Set of the GodStage prefab.
/// </summary>
public class TideWater : MonoBehaviour
{
    [SerializeField] GodSet set;
    [Tooltip("The sheet of water. Its strength follows the Tide")]
    [SerializeField] AmbientStrokes water;
    [Tooltip("White water on top, from the second step up")]
    [SerializeField] AmbientStrokes foam;
    [Tooltip("How strong the water shows at each height of the Tide, 0 to 4")]
    [SerializeField] float[] waterAt = { 0f, 0.3f, 0.55f, 0.78f, 1f };
    [SerializeField] float[] foamAt = { 0f, 0f, 0.35f, 0.7f, 1f };
    [Tooltip("Seconds from dry to full")]
    [SerializeField] float seconds = 3.5f;

    float waterNow, foamNow;

    void Awake() => Apply();

    void LateUpdate()
    {
        int tide = set.Strength >= 0.99f && HubrisHud.InCombat() ? Tide() : 0;
        float step = Time.deltaTime / Mathf.Max(0.05f, seconds);
        waterNow = Mathf.MoveTowards(waterNow, At(waterAt, tide), step);
        foamNow = Mathf.MoveTowards(foamNow, At(foamAt, tide), step);
        Apply();
    }

    static float At(float[] levels, int tide) => levels.Length == 0 ? 0f : levels[Mathf.Clamp(tide, 0, levels.Length - 1)];

    static int Tide()
    {
        GameState state = Controller.Instance != null ? Controller.Instance.CanonGameState : null;
        if (state == null) return 0;
        foreach (PlayerEffect effect in state.AI.PlayerEffects)
            if (effect is TheTideEffectDef tide) return tide.Tide;
        return 0;
    }

    void Apply()
    {
        Show(water, waterNow);
        Show(foam, foamNow);
    }

    static void Show(AmbientStrokes layer, float strength)
    {
        bool on = strength > 0.005f;
        if (layer.gameObject.activeSelf != on) layer.gameObject.SetActive(on);
        layer.Strength = strength;
    }
}
