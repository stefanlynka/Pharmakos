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

    public void Show(List<OverworldMapNode> ahead)
    {
        int next = 0;
        foreach (OverworldMapNode node in ahead)
        {
            string title = Watchman.NameOf(node);
            if (string.IsNullOrEmpty(title) || next >= Plaques.Count) continue;
            Place(Plaques[next++], node, title);
        }
        for (int i = next; i < Plaques.Count; i++)
            Plaques[i].Root.gameObject.SetActive(false);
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
