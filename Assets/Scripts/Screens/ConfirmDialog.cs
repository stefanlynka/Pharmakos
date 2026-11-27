using System;
using TMPro;
using UnityEngine;

/// <summary>
/// A modal "are you sure?" plaque (on the Pause screen: Main Menu and Quit). Its layout, the button labels and the
/// messages are in the scene; Show picks a message and what Confirm does. Escape or Cancel closes it.
/// Author it inactive with its CanvasGroup alpha at 0; Show activates it and fades it in.
/// </summary>
public class ConfirmDialog : MonoBehaviour
{
    public TMP_Text Title;
    public TMP_Text Body;
    public TMP_Text ConfirmLabel;
    [Tooltip("Fades the dialog in; also blocks clicks to the menu behind it.")]
    public CanvasGroup Group;
    public float FadeDuration = 0.15f;

    Action onConfirm;
    float targetAlpha;

    public static ConfirmDialog Open { get; private set; }
    public bool IsOpen => Open == this;

    public void Show(string title, string body, string confirmLabel, Action confirm)
    {
        if (Title != null) Title.text = title;
        if (Body != null) Body.text = body;
        if (ConfirmLabel != null) ConfirmLabel.text = confirmLabel;
        onConfirm = confirm;
        SetVisible(true, false);
    }

    public void Confirm()
    {
        Action action = onConfirm;
        Close();
        action?.Invoke();
    }

    public void Close()
    {
        onConfirm = null;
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
