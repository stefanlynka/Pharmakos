using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The "Report a Bug" panel (Prefabs/UI/BugReportDialog, nested in the Pause and Options screens). The player can
/// describe the bug and leave a contact, then Send posts the report (<see cref="BugReport"/>) to the developer's
/// Discord channel. Every report is also saved to persistentDataPath/BugReports; if sending fails, that folder opens.
/// Layout and copy are in the prefab; author it inactive with its CanvasGroup alpha at 0, like ConfirmDialog.
/// </summary>
public class BugReportDialog : MonoBehaviour
{
    [Tooltip("Fades the panel in; also blocks clicks to the menu behind it.")]
    public CanvasGroup Group;
    public float FadeDuration = 0.15f;

    public TMP_InputField NoteField;
    public TMP_InputField ContactField;
    [Tooltip("One line under the fields: what gets sent, then sending / sent / failed.")]
    public TMP_Text StatusLabel;
    public Button SendButton;
    public TMP_Text CancelLabel;

    [Header("Webhook")]
    [Tooltip("Resources path of a text file holding the Discord webhook URL. The file is git-ignored " +
             "(Assets/Resources/Secrets); without it, reports are only saved locally.")]
    public string WebhookResource = "Secrets/DiscordWebhook";

    [Header("Copy")]
    [TextArea] public string StatusIdle = "Sends your description, a screenshot, the game's log files and your run save to the developer.";
    public string StatusSending = "Sending…";
    [TextArea] public string StatusSent = "Sent. Thank you, this really helps!";
    [TextArea] public string StatusFailed = "Couldn't send the report. Its folder has opened: please share those files with the developer.";
    [TextArea] public string StatusTooSoon = "You just sent a report. Please wait a minute before sending another.";
    public string CancelText = "Cancel";
    public string CloseText = "Close";

    public static BugReportDialog Open { get; private set; }

    float targetAlpha;

    public void Show()
    {
        if (ConfirmDialog.Open != null)
            ConfirmDialog.Open.Close();

        if (NoteField != null) NoteField.text = "";
        if (ContactField != null) ContactField.text = "";
        SetStatus(BugReport.IsSending ? StatusSending : StatusIdle);
        SetSendVisible(true);
        SetVisible(true);
        if (NoteField != null)
            NoteField.ActivateInputField();
    }

    public void Close()
    {
        SetVisible(false);
    }

    public void Send()
    {
        if (BugReport.IsSending)
            return;
        if (BugReport.SecondsUntilNextSend > 0f)
        {
            SetStatus(StatusTooSoon);
            return;
        }

        SetStatus(StatusSending);
        if (SendButton != null) SendButton.interactable = false;

        string webhook = null;
        TextAsset file = string.IsNullOrEmpty(WebhookResource) ? null : Resources.Load<TextAsset>(WebhookResource);
        if (file != null) webhook = file.text.Trim();

        string note = NoteField != null ? NoteField.text : "";
        string contact = ContactField != null ? ContactField.text : "";
        // Run on the Controller so the upload carries on if this panel's screen is hidden mid-send.
        MonoBehaviour host = Controller.Instance != null ? (MonoBehaviour)Controller.Instance : this;
        host.StartCoroutine(BugReport.Send(note, contact, webhook, OnSent));
    }

    void OnSent(BugReport.Result result)
    {
        if (!result.Sent && !result.TooSoon)
            BugReport.OpenFolder(result.Folder);

        if (this == null)
            return;
        if (SendButton != null) SendButton.interactable = true;

        if (result.Sent)
        {
            SetStatus(StatusSent);
            SetSendVisible(false);
        }
        else
        {
            SetStatus(result.TooSoon ? StatusTooSoon : StatusFailed);
        }
    }

    void SetStatus(string text)
    {
        if (StatusLabel != null) StatusLabel.text = text;
    }

    void SetSendVisible(bool visible)
    {
        if (SendButton != null)
        {
            SendButton.gameObject.SetActive(visible);
            SendButton.interactable = !BugReport.IsSending;
        }
        if (CancelLabel != null)
        {
            CancelLabel.text = visible ? CancelText : CloseText;
            ButtonFeedback feedback = CancelLabel.GetComponentInParent<ButtonFeedback>();
            if (feedback != null) feedback.CaptureLabelColors();
        }
    }

    void SetVisible(bool visible)
    {
        if (visible) Open = this;
        else if (Open == this) Open = null;

        gameObject.SetActive(true);
        targetAlpha = visible ? 1f : 0f;
        if (Group != null)
        {
            Group.interactable = visible;
            Group.blocksRaycasts = visible;
        }
    }

    void Update()
    {
        if (Group == null)
            return;
        Group.alpha = Mathf.MoveTowards(Group.alpha, targetAlpha, Time.unscaledDeltaTime / Mathf.Max(0.01f, FadeDuration));
        if (targetAlpha <= 0f && Group.alpha <= 0f)
            gameObject.SetActive(false);
    }

    void OnDisable()
    {
        if (Open == this) Open = null;
    }
}
