using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Defeat. The board the player died on stays up, frozen (<see cref="HoldBoard"/>, taken just before the fight is
/// cleared away), and the colour and light drain out of it; then the fight that ended the run and what the run came to
/// come up over it. Layout and copy are on the prefab.
/// </summary>
public class GameOverScreen : Screen
{
    [Header("The board it ended on")]
    public RawImage Board;
    [Tooltip("The combat board's camera.")]
    public Camera BoardCamera;
    public float DrainSeconds = 1.8f;

    [Header("What killed you")]
    public CanvasGroup Content;
    [Tooltip("Seconds after the board starts to drain.")]
    public float ContentDelay = 0.9f;
    public float ContentFadeSeconds = 0.8f;
    public Image Portrait;
    public TextMeshProUGUI FightName;

    public RunSummary Summary;

    [Header("Buttons")]
    public TextMeshProUGUI AgainLabel;
    public string NewRunLabel = "New Run";
    public string TutorialLabel = "Try Again";

    static readonly int DrainID = Shader.PropertyToID("_Drain");

    RenderTexture held;
    Material boardMaterial;
    float since = -1f;

    /// <summary>Keeps the board as it looks right now. Call before the fight's cards are cleared.</summary>
    public void HoldBoard()
    {
        if (BoardCamera == null || !BoardCamera.isActiveAndEnabled) return;

        ReleaseBoard();
        held = new RenderTexture(UnityEngine.Screen.width, UnityEngine.Screen.height, 24)
        {
            name = "GameOverBoard",
            antiAliasing = Mathf.Max(1, UniversalRenderPipeline.asset != null ? UniversalRenderPipeline.asset.msaaSampleCount : 1),
        };

        // The board alone: its overlay cameras (the HUD, the menu's altar) stay out of the picture.
        var stack = BoardCamera.GetUniversalAdditionalCameraData().cameraStack;
        var wasEnabled = new bool[stack.Count];
        for (int i = 0; i < stack.Count; i++)
        {
            if (stack[i] == null) continue;
            wasEnabled[i] = stack[i].enabled;
            stack[i].enabled = false;
        }
        RenderTexture target = BoardCamera.targetTexture;
        BoardCamera.targetTexture = held;
        BoardCamera.Render();
        BoardCamera.targetTexture = target;
        for (int i = 0; i < stack.Count; i++)
            if (stack[i] != null) stack[i].enabled = wasEnabled[i];
    }

    public override void Enter(bool instant = false)
    {
        if (boardMaterial == null)
        {
            boardMaterial = new Material(Board.material); // a copy: the asset keeps its authored values
            Board.material = boardMaterial;
        }
        Board.texture = held;
        Board.enabled = held != null;

        ShowFight();
        Summary.Fill();
        since = 0f;
        Pose();

        // The held frame takes over from the live board in one step, so nothing is seen being cleared away.
        base.Enter(held != null || instant);
        Content.blocksRaycasts = false;
    }

    public override void Exit(bool instant = false)
    {
        base.Exit(instant);
        since = -1f;
    }

    protected override void Update()
    {
        base.Update();
        if (since < 0f) return;

        since += Time.unscaledDeltaTime;
        Pose();
        if (since > Mathf.Max(DrainSeconds, ContentDelay + ContentFadeSeconds)) since = -1f;
    }

    void Pose()
    {
        float drain = Mathf.Clamp01(since / Mathf.Max(0.01f, DrainSeconds));
        boardMaterial.SetFloat(DrainID, drain * drain * (3f - 2f * drain));
        Content.alpha = Mathf.Clamp01((since - ContentDelay) / Mathf.Max(0.01f, ContentFadeSeconds));
        Content.blocksRaycasts = Content.alpha > 0.5f;
    }

    void ShowFight()
    {
        Controller controller = Controller.Instance;
        ProgressionHandler progression = controller != null ? controller.ProgressionHandler : null;
        if (progression == null) return;

        bool god = HubrisRules.GodFight && !string.IsNullOrEmpty(HubrisRules.CurrentGod);
        FightName.text = god ? HubrisRules.DisplayName(HubrisRules.CurrentGod) : progression.GetCurrentFightDisplayName();
        // A god shows the face it wore on the board.
        Sprite portrait = god ? HubrisGods.Portrait(HubrisRules.CurrentGod, 1f)
            : controller.Player2 != null && controller.Player2.PlayerDetails != null
            ? Resources.Load<Sprite>("Images/Portraits/" + controller.Player2.PlayerDetails.PortraitName) : null;
        Portrait.transform.parent.gameObject.SetActive(portrait != null);
        Portrait.sprite = portrait;

        AgainLabel.text = controller.IsTutorialRun ? TutorialLabel : NewRunLabel;
    }

    void ReleaseBoard()
    {
        if (held == null) return;
        held.Release();
        Destroy(held);
        held = null;
    }

    void OnDestroy()
    {
        ReleaseBoard();
        if (boardMaterial != null) Destroy(boardMaterial);
    }
}
