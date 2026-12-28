using TMPro;
using UnityEngine;

/// <summary>The Status button also closes the Status screen: it says so while that screen is open, like the Map button.</summary>
[RequireComponent(typeof(TMP_Text))]
public class StatusButtonLabel : MonoBehaviour
{
    public string OpenLabel = "Status";
    public string CloseLabel = "Return";

    TMP_Text label;
    Screen status;

    void Awake()
    {
        label = GetComponent<TMP_Text>();
    }

    void Update()
    {
        if (status == null && (ScreenHandler.Instance == null || !ScreenHandler.Instance.TryGetScreen(ScreenName.Status, out status)))
            return;

        string text = status.IsActive ? CloseLabel : OpenLabel;
        if (label.text != text) label.text = text;
    }
}
