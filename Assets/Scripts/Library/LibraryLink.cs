using UnityEngine;
using UnityEngine.UI;

/// <summary>A button that opens the Library (the pause menu's). The click is wired at runtime, like CompendiumLink.</summary>
[RequireComponent(typeof(Button))]
public class LibraryLink : MonoBehaviour
{
    void Awake()
    {
        GetComponent<Button>().onClick.AddListener(() =>
        {
            if (Controller.Instance != null) Controller.Instance.OpenLibrary();
        });
    }
}
