using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Choosing a Descent: opens over the altar while the New Run card waits in the groove (MainMenuAltar). One plaque per
/// Descent, with an open side, a locked side and, for the demo, a side that says it's in the full game; every text is in the
/// prefab (Prefabs/DescentMenu). Escape or Back closes it
/// and the card goes back to the hand. Author it inactive with its CanvasGroup alpha at 0, like ConfirmDialog.
/// </summary>
public class DescentMenu : MonoBehaviour
{
    [Serializable]
    public class Plaque
    {
        public Descent Descent;
        [Tooltip("Starts this Descent. On the open side.")]
        public Button Button;
        [Tooltip("Shown while this Descent can be chosen.")]
        public GameObject OpenSide;
        [Tooltip("Shown while it's locked: how to open it.")]
        public GameObject LockedSide;
        [Tooltip("Shown in a demo build instead of the locked side: it's in the full game. Empty on the one the demo has.")]
        public GameObject FullGameSide;
        [Tooltip("The whole plaque, dimmed to Locked Alpha while it's locked.")]
        public CanvasGroup Group;
    }

    public Plaque[] Plaques;
    public Button BackButton;
    [Range(0f, 1f)] public float LockedAlpha = 0.55f;
    [Tooltip("Fades the menu in; also blocks clicks to the altar behind it.")]
    public CanvasGroup Group;
    public float FadeDuration = 0.2f;

    Action<Descent> onChosen;
    float targetAlpha;

    /// <summary>The menu while it's up; null otherwise. (Named apart from ConfirmDialog.Open, which works the same way.)</summary>
    public static DescentMenu Current { get; private set; }

    void Awake()
    {
        foreach (Plaque plaque in Plaques)
        {
            Descent descent = plaque.Descent;
            if (plaque.Button != null) plaque.Button.onClick.AddListener(() => Choose(descent));
        }
        if (BackButton != null) BackButton.onClick.AddListener(Close);
    }

    public void Show(Action<Descent> chosen)
    {
        foreach (Plaque plaque in Plaques)
        {
            bool open = Descents.IsOpen(plaque.Descent);
            if (plaque.OpenSide != null) plaque.OpenSide.SetActive(open);
            bool fullGame = !open && Descents.Demo && plaque.FullGameSide != null;
            if (plaque.FullGameSide != null) plaque.FullGameSide.SetActive(fullGame);
            if (plaque.LockedSide != null) plaque.LockedSide.SetActive(!open && !fullGame);
            // What's in the full game is there to be read, not greyed out.
            if (plaque.Group != null) plaque.Group.alpha = open || fullGame ? 1f : LockedAlpha;
        }
        onChosen = chosen;
        SetVisible(true);
    }

    public void Choose(Descent descent)
    {
        if (Current != this || !Descents.IsOpen(descent)) return;
        Action<Descent> chosen = onChosen;
        Close();
        chosen?.Invoke(descent);
    }

    public void Close()
    {
        onChosen = null;
        SetVisible(false);
    }

    void SetVisible(bool visible)
    {
        if (visible) Current = this;
        else if (Current == this) Current = null;

        gameObject.SetActive(true);
        targetAlpha = visible ? 1f : 0f;
        if (Group == null) return;
        Group.interactable = visible;
        Group.blocksRaycasts = visible;
    }

    void Update()
    {
        if (Group == null) return;
        Group.alpha = Mathf.MoveTowards(Group.alpha, targetAlpha, Time.unscaledDeltaTime / Mathf.Max(0.01f, FadeDuration));
        if (targetAlpha <= 0f && Group.alpha <= 0f)
            gameObject.SetActive(false);
    }

    void OnDisable()
    {
        if (Current == this) Current = null;
    }
}
