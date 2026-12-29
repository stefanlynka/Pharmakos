using TMPro;
using UnityEngine;

/// <summary>
/// Defeat: the painted recap of the run (<see cref="RunRecap"/>, nested in the prefab) over two buttons. This only names
/// the first one, which starts the tutorial over after a tutorial run (<see cref="Controller.PlayAgain"/>).
/// </summary>
public class GameOverScreen : Screen
{
    [Header("Buttons")]
    public TextMeshProUGUI AgainLabel;
    public string NewRunLabel = "New Run";
    public string TutorialLabel = "Try Again";

    public override void Enter(bool instant = false)
    {
        AgainLabel.text = Controller.Instance != null && Controller.Instance.IsTutorialRun ? TutorialLabel : NewRunLabel;
        base.Enter(instant);
    }
}
