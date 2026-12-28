using System;
using TMPro;
using UnityEngine;

/// <summary>
/// A modal "are you sure?" plaque (on the Pause screen: Main Menu and Quit). Its layout, the button labels and the
/// messages are in the scene; Show picks a message and what Confirm does. Escape or Cancel closes it.
/// The main menu's dialog can also ask a two-way question: its Cancel button calls Decline, which can do something of
/// its own while Escape still just closes.
/// Author it inactive with its CanvasGroup alpha at 0; Show activates it and fades it in.
/// </summary>
public class ConfirmDialog : MonoBehaviour
{
    public TMP_Text Title;
    public TMP_Text Body;
    public TMP_Text ConfirmLabel;
    [Tooltip("The Cancel button's label. Only needed where Show gives it other words; it goes back to its own text after.")]
    public TMP_Text CancelLabel;
    [Tooltip("Fades the dialog in; also blocks clicks to the menu behind it.")]
    public CanvasGroup Group;
    public float FadeDuration = 0.15f;

    Action onConfirm;
    Action onDecline;
    string authoredCancel;
    float targetAlpha;

    public static ConfirmDialog Open { get; private set; }
    public bool IsOpen => Open == this;

    public void Show(string title, string body, string confirmLabel, Action confirm, string cancelLabel = null, Action decline = null)
    {
        if (Title != null) Title.text = title;
        if (Body != null) Body.text = body;
        if (ConfirmLabel != null) ConfirmLabel.text = confirmLabel;
        if (CancelLabel != null)
        {
            if (authoredCancel == null) authoredCancel = CancelLabel.text;
            CancelLabel.text = cancelLabel ?? authoredCancel;
        }
        onConfirm = confirm;
        onDecline = decline;
        SetVisible(true, false);
    }

    public void Confirm()
    {
        Action action = onConfirm;
        Close();
        action?.Invoke();
    }

    /// <summary>The Cancel button: does what Show gave it to do, if anything, and closes.</summary>
    public void Decline()
    {
        Action action = onDecline;
        Close();
        action?.Invoke();
    }

    public void Close()
    {
        onConfirm = null;
        onDecline = null;
        SetVisible(false, false);
    }

    void SetVisible(bool visible, bool instant)
    {
        if (visible) Open = this;
        else if (Open == this) Open = null;

        gameObject.SetActive(true);
        targetAlpha = visible ? 1f : 0f;
        if (Group != null)
        {
            Group.interactable = visible;
            Group.blocksRaycasts = visible;
            if (instant) Group.alpha = targetAlpha;
        }
        if (instant && !visible)
            gameObject.SetActive(false);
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
