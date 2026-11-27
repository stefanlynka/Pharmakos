using UnityEngine;

/// <summary>
/// The Pause screen's Main Menu and Quit buttons: both ask first in the ConfirmDialog, because leaving mid-encounter
/// loses whatever happened since the run was last saved (runs save each time you return to the map).
/// The messages are inspector fields so they can be edited in the scene.
/// </summary>
public class PauseMenuHandler : MonoBehaviour
{
    public ConfirmDialog Confirm;

    [Header("Main Menu")]
    public string MainMenuTitle = "Return to Main Menu?";
    [TextArea] public string MainMenuBodySaved = "Your run is saved. Continue it from the main menu.";
    [TextArea] public string MainMenuBodyUnsaved = "Your run was saved when you last stood on the map. Anything since then will be lost.";
    [TextArea] public string MainMenuBodyNoSave = "This run isn't saved.";
    public string MainMenuConfirm = "Main Menu";

    [Header("Quit")]
    public string QuitTitle = "Quit Hecatomb?";
    [TextArea] public string QuitBodySaved = "Your run is saved. Continue it next time.";
    [TextArea] public string QuitBodyUnsaved = "Your run was saved when you last stood on the map. Anything since then will be lost.";
    [TextArea] public string QuitBodyNoSave = "This run isn't saved.";
    public string QuitConfirm = "Quit";

    enum SaveState { Saved, Unsaved, NoSave }

    public void AskMainMenu()
    {
        Show(MainMenuTitle, Pick(MainMenuBodySaved, MainMenuBodyUnsaved, MainMenuBodyNoSave), MainMenuConfirm,
            () => Controller.Instance.RestartGame());
    }

    public void AskQuit()
    {
        Show(QuitTitle, Pick(QuitBodySaved, QuitBodyUnsaved, QuitBodyNoSave), QuitConfirm,
            () => Controller.Instance.QuitGame());
    }

    void Show(string title, string body, string confirmLabel, System.Action action)
    {
        if (Confirm == null)
        {
            action();
            return;
        }
        Confirm.Show(title, body, confirmLabel, action);
    }

    string Pick(string saved, string unsaved, string noSave)
    {
        switch (CurrentSaveState())
        {
            case SaveState.Saved: return saved;
            case SaveState.Unsaved: return unsaved;
            default: return noSave;
        }
    }

    static SaveState CurrentSaveState()
    {
        Controller c = Controller.Instance;
        if (c == null || c.IsTestChamber || c.OverworldMapController == null)
            return SaveState.NoSave;
        // The run is written each time the player returns to the map, so on the map nothing is lost.
        return c.IsOnMap ? SaveState.Saved : SaveState.Unsaved;
    }
}
