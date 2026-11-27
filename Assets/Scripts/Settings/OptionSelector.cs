using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A "‹ value ›" row on the Options screen: the arrows (and clicking the value itself) step through Options.
/// Fixed option lists (On/Off, Full/Reduced/Off, window modes) are authored in the prefab; code only fills lists
/// that depend on the machine (resolutions) via SetOptions. Changed fires on player input, not on SetIndex.
/// </summary>
public class OptionSelector : MonoBehaviour
{
    public Button PreviousButton;
    public Button NextButton;
    [Tooltip("Clicking the value steps forward, like the right arrow.")]
    public Button ValueButton;
    public TMP_Text ValueLabel;
    [Tooltip("Dimmed together when the row is disabled (e.g. Frame Limit while VSync is on).")]
    public CanvasGroup RowGroup;
    [Tooltip("Arrows wrap from the last option to the first. Off: the arrow at an end is greyed out.")]
    public bool Wrap = false;
    [Range(0f, 1f)] public float DisabledAlpha = 0.4f;

    public List<string> Options = new List<string>();

    public int Index { get; private set; }
    public event Action<int> Changed;

    bool interactable = true;

    void Awake()
    {
        if (PreviousButton != null) PreviousButton.onClick.AddListener(() => Step(-1));
        if (NextButton != null) NextButton.onClick.AddListener(() => Step(1));
        if (ValueButton != null) ValueButton.onClick.AddListener(() => Step(1, true));
        Refresh();
    }

    public void SetOptions(IList<string> options, int index)
    {
        Options = new List<string>(options);
        SetIndex(index);
    }

    /// <summary>Shows an option without firing Changed.</summary>
    public void SetIndex(int index)
    {
        Index = Options.Count == 0 ? 0 : Mathf.Clamp(index, 0, Options.Count - 1);
        Refresh();
    }

    public void SetInteractable(bool value)
    {
        interactable = value;
        Refresh();
    }

    void Step(int direction, bool alwaysWrap = false)
    {
        if (!interactable || Options.Count < 2)
            return;

        int next = Index + direction;
        if (Wrap || alwaysWrap)
            next = (next + Options.Count) % Options.Count;
        else if (next < 0 || next >= Options.Count)
            return;

        Index = next;
        Refresh();
        Changed?.Invoke(Index);
    }

    void Refresh()
    {
        if (ValueLabel != null)
            ValueLabel.text = Options.Count > 0 ? Options[Index] : "";

        bool canStep = interactable && Options.Count > 1;
        if (PreviousButton != null) PreviousButton.interactable = canStep && (Wrap || Index > 0);
        if (NextButton != null) NextButton.interactable = canStep && (Wrap || Index < Options.Count - 1);
        if (ValueButton != null) ValueButton.interactable = canStep;
        if (RowGroup != null) RowGroup.alpha = interactable ? 1f : DisabledAlpha;
    }
}
