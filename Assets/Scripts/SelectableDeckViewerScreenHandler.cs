using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Deck picker on <see cref="ScreenName.SelectableDeckViewerScreen"/>.
/// One card can be selected. Continue copies nothing until the caller decides what the selection means. Its label says
/// whether pressing it now takes the selected card or goes on without one, so the offer can't be thrown away by accident.
/// </summary>
public class SelectableDeckViewerScreenHandler : MonoBehaviour
{
    public Button ContinueButton;
    public TMP_Text ContinueLabel;
    [Tooltip("The button's words while no card is selected: pressing it gives the copy up.")]
    public string SkipText = "Skip";
    [Tooltip("The button's words once a card is selected.")]
    public string TakeText = "Copy Card";

    ContentScrollView _viewer;
    Action<Card> _onContinue;

    void Awake()
    {
        if (ContinueButton == null)
            ContinueButton = GetComponentInChildren<Button>(true);

        if (ContinueButton != null)
            ContinueButton.onClick.AddListener(Continue);
        if (ContinueLabel == null && ContinueButton != null)
            ContinueLabel = ContinueButton.GetComponentInChildren<TMP_Text>(true);
    }

    void Update()
    {
        if (_onContinue != null)
            RefreshLabel();
    }

    void RefreshLabel()
    {
        if (ContinueLabel == null) return;
        string text = _viewer != null && _viewer.SelectedCard != null ? TakeText : SkipText;
        if (ContinueLabel.text != text)
            ContinueLabel.text = text;
    }

    void OnDestroy()
    {
        if (ContinueButton != null)
            ContinueButton.onClick.RemoveListener(Continue);
    }

    public void Show(List<Card> cards, Action<Card> onContinue)
    {
        _onContinue = onContinue;
        _viewer = FindViewer();

        ContentScrollScreenHandler scrollScreen = GetComponent<ContentScrollScreenHandler>();
        if (scrollScreen == null)
            scrollScreen = gameObject.AddComponent<ContentScrollScreenHandler>();
        scrollScreen.BindRenderTexture();

        if (_viewer == null)
        {
            Debug.LogError("SelectableDeckViewerScreen: no selectable deck viewer area.");
            Finish(null);
            return;
        }

        if (ContinueButton != null)
            ContinueButton.interactable = true;

        _viewer.ShowSelectableCards(cards, scrollScreen.ContentView);
        RefreshLabel();
    }

    public void Hide()
    {
        _onContinue = null;
        if (_viewer != null)
            _viewer.HideView();
    }

    void Continue()
    {
        if (ContinueButton != null)
            ContinueButton.interactable = false;

        Card selected = _viewer != null ? _viewer.SelectedCard : null;
        Finish(selected);
    }

    void Finish(Card selected)
    {
        Action<Card> callback = _onContinue;
        _onContinue = null;
        callback?.Invoke(selected);
    }

    ContentScrollView FindViewer()
    {
        if (_viewer != null)
            return _viewer;

        ContentScrollView[] viewers = FindObjectsOfType<ContentScrollView>(true);
        foreach (ContentScrollView viewer in viewers)
        {
            if (viewer != null && viewer.IsSelectableCopy)
                return viewer;
        }

        return null;
    }
}
