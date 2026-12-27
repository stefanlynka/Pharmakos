using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// The Watchman's name plaques on the overworld map, one per hex the player can go to next. The plaques are authored under
/// the map in the scene; this names them, sizes them to their text and stands them over their hexes, facing the camera.
/// </summary>
public class WatchmanLabels : MonoBehaviour
{
    [Serializable]
    public class Plaque
    {
        public Transform Root;
        public TextMeshPro Label;
        [Tooltip("The plaque behind the name: a pill, scaled to the name's height and sliced to its width.")]
        public SpriteRenderer Back;
    }

    [Tooltip("As many as there can be hexes ahead (four, with What the Serpent Saw).")]
    public List<Plaque> Plaques = new List<Plaque>();
    public Camera MapCamera;
    [Tooltip("The bottom middle of the plaque, from the hex's centre in world units: up, and along the map away from (+) or toward (-) the camera. Keep it inside the hex: the move border draws over everything.")]
    public Vector3 Offset = new Vector3(0f, 0.3f, -0.76f);
    [Tooltip("Space round the name, in the label's units: width (per line, since a taller pill has rounder ends), height.")]
    public Vector2 Padding = new Vector2(2f, 0.7f);
    [Tooltip("The widest a plaque gets, in the label's units, so neighbours don't touch. Longer names take two lines.")]
    public float MaxWidth = 14.1f;

    [Header("The popup over a hex")]
    [Tooltip("Size of the popup that says more about what waits, in canvas units.")]
    public Vector2 PopupSize = new Vector2(560f, 340f);
    [Tooltip("Ends the popup when the Compendium has a page to read. A right click on the hex opens it.")]
    public string ReadMoreText = "<size=80%><color=#D9B45A>Right-click to read more</color></size>";

    readonly List<OverworldMapNode> shown = new List<OverworldMapNode>();
    OverworldMapNode hovered;
    ScreenRectAnchor anchor;

    public bool AnyShown => shown.Count > 0;

    public void Show(List<OverworldMapNode> ahead)
    {
        HidePopup();
        shown.Clear();
        int next = 0;
        foreach (OverworldMapNode node in ahead)
        {
            string title = Watchman.NameOf(node);
            if (string.IsNullOrEmpty(title) || next >= Plaques.Count) continue;
            Place(Plaques[next++], node, title);
            shown.Add(node);
        }
        for (int i = next; i < Plaques.Count; i++)
            Plaques[i].Root.gameObject.SetActive(false);
    }

    /// <summary>Every frame while the map is up: the hex under the pointer, or null. Only named hexes say anything.</summary>
    public void UpdateHover(OverworldMapNode node)
    {
        if (node != null && !shown.Contains(node)) node = null;
        if (node == null)
        {
            HidePopup();
            return;
        }

        Rect rect = ScreenRectOf(node);
        bool moved = anchor == null || Vector2.Distance(anchor.ScreenRect.center, rect.center) > 0.5f;
        if (node != hovered || moved) ShowPopup(node, rect);

        string page = Watchman.PageOf(node);
        if (page != null && PointerInput.GetButtonDown(1) && !InputGuard.IsBlocked)
            Controller.Instance.OpenCompendium(page);
    }

    void ShowPopup(OverworldMapNode node, Rect rect)
    {
        if (PopupScreenHandler.Instance == null) return;
        hovered = node;
        if (anchor == null)
        {
            // Judged by UpdateHover's caller, since the map view counts as a cover for everything else in the world
            anchor = new GameObject("WatchmanPopupAnchor").AddComponent<ScreenRectAnchor>();
            anchor.transform.SetParent(transform, false);
        }
        anchor.ScreenRect = rect;

        string text = GameFonts.InDisplayFont(Watchman.NameOf(node)) + "\n" + Watchman.Describe(node);
        if (Watchman.PageOf(node) != null) text += "\n" + ReadMoreText;

        // Outwards, so it doesn't cover the other hexes the player is choosing between
        float middle = 0f;
        foreach (OverworldMapNode other in shown) middle += ScreenRectOf(other).center.x / shown.Count;
        PopupScreenHandler.Instance.ShowTextPopup(text, anchor.transform,
            rect.center.x < middle - 1f ? PopupPosition.Left : PopupPosition.Right, size: PopupSize);
    }

    void HidePopup()
    {
        hovered = null;
        if (anchor != null && PopupScreenHandler.Instance != null)
            PopupScreenHandler.Instance.HideTextPopup(anchor.transform);
    }

    void OnDisable() => HidePopup();

    Rect ScreenRectOf(OverworldMapNode node)
    {
        Collider hex = node.GetComponentInChildren<Collider>();
        Bounds bounds = hex != null ? hex.bounds : new Bounds(node.transform.position, Vector3.one);
        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
        for (int i = 0; i < 8; i++)
        {
            Vector2 corner = MapCamera.WorldToScreenPoint(bounds.center + Vector3.Scale(bounds.extents,
                new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)));
            min = Vector2.Min(min, corner);
            max = Vector2.Max(max, corner);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    void Place(Plaque plaque, OverworldMapNode node, string title)
    {
        plaque.Root.gameObject.SetActive(true);
        if (MapCamera != null)
            plaque.Root.rotation = MapCamera.transform.rotation;

        // The hex is no wider than one long word, so the article goes
        TextMeshPro label = plaque.Label;
        label.text = title.StartsWith("The ") ? title.Substring(4) : title;
        label.rectTransform.sizeDelta = new Vector2(MaxWidth - Padding.x, 10f);
        label.ForceMeshUpdate();
        Vector2 text = label.GetRenderedValues(true);
        label.rectTransform.sizeDelta = new Vector2(MaxWidth - Padding.x, text.y);

        Vector2 size = text + new Vector2(Padding.x * label.textInfo.lineCount, Padding.y);
        if (plaque.Back != null)
        {
            // The sprite has no middle to stretch upwards, so the pill keeps its own height and is scaled up to the name's
            float height = plaque.Back.sprite.rect.height / plaque.Back.sprite.pixelsPerUnit;
            float scale = size.y / height;
            plaque.Back.transform.localScale = Vector3.one * scale;
            plaque.Back.size = new Vector2(size.x / scale, height);
        }
        plaque.Root.position = node.transform.position + Offset + plaque.Root.up * (size.y * 0.5f * plaque.Root.lossyScale.y);
    }
}
