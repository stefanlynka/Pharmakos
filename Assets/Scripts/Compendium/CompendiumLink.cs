using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A ? button (or any button) that opens the compendium at a page. Put it on the button's GameObject and pick the
/// page; the click is wired at runtime, so the Button's own OnClick list stays empty.
/// <see cref="PageId"/> can be changed from code for screens whose topic changes (e.g. the status screen's tabs).
/// </summary>
[RequireComponent(typeof(Button))]
public class CompendiumLink : MonoBehaviour
{
    [CompendiumPageId]
    public string PageId;

    void Awake()
    {
        GetComponent<Button>().onClick.AddListener(Open);
    }

    public void Open()
    {
        if (Controller.Instance != null) Controller.Instance.OpenCompendium(PageId);
    }
}

/// <summary>Draws a string field as a dropdown of the compendium's page ids (editor only).</summary>
public class CompendiumPageIdAttribute : PropertyAttribute { }
