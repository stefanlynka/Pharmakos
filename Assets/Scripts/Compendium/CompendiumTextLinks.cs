using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Makes &lt;link=pageId&gt;words&lt;/link&gt; in a compendium paragraph clickable: the words are terracotta
/// (touchable), warm on hover like a button label, and open that page. Sits on the text block templates;
/// <see cref="CompendiumBlockView"/> hands it the authored text through <see cref="SetText"/>.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class CompendiumTextLinks : MonoBehaviour, IPointerClickHandler, IPointerExitHandler
{
    public Color LinkColor = new Color(0.851f, 0.451f, 0.247f, 1f);   // Terracotta
    public Color HoverColor = new Color(1f, 0.863f, 0.655f, 1f);       // button label hover

    static readonly Regex LinkPattern = new Regex(@"<link=""?([^"">]+)""?>(.*?)</link>", RegexOptions.Singleline);

    TMP_Text text;
    string authored = "";
    int hoveredLink = -1;
    bool hasLinks;

    void Awake()
    {
        text = GetComponent<TMP_Text>();
    }

    public void SetText(string value)
    {
        if (text == null) text = GetComponent<TMP_Text>();
        authored = value ?? "";
        hasLinks = LinkPattern.IsMatch(authored);
        hoveredLink = -1;
        Render();
    }

    void Render()
    {
        if (!hasLinks)
        {
            text.text = authored;
            return;
        }

        int index = 0;
        text.text = LinkPattern.Replace(authored, match =>
        {
            Color colour = index == hoveredLink ? HoverColor : LinkColor;
            index++;
            return "<link=\"" + match.Groups[1].Value + "\"><color=#" + ColorUtility.ToHtmlStringRGB(colour) + ">"
                + match.Groups[2].Value + "</color></link>";
        });
    }

    void Update()
    {
        if (!hasLinks || !CompendiumScreen.IsOpen) return;
        int link = TMP_TextUtilities.FindIntersectingLink(text, PointerInput.Position, null);
        if (link != hoveredLink)
        {
            hoveredLink = link;
            Render();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (hoveredLink == -1) return;
        hoveredLink = -1;
        Render();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!hasLinks || eventData.button != PointerEventData.InputButton.Left) return;
        int link = TMP_TextUtilities.FindIntersectingLink(text, eventData.position, null);
        if (link < 0 || link >= text.textInfo.linkCount) return;
        string pageId = text.textInfo.linkInfo[link].GetLinkID();
        if (CompendiumScreen.Instance != null) CompendiumScreen.Instance.ShowPage(pageId);
    }
}
