using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A compendium block showing a list of cards as small tiles (art, name, Gold cost; edged green for followers and
/// blue for spells, as the card frames are). The tile is a template child; the grid layout is on <see cref="Grid"/>.
/// </summary>
public class CompendiumCardGridView : MonoBehaviour
{
    public RectTransform Grid;
    public CompendiumCardTile TileTemplate;
    public Color FollowerEdge = new Color(0.184f, 0.420f, 0.227f, 1f); // Crop
    public Color SpellEdge = new Color(0.180f, 0.361f, 0.541f, 1f);    // Scroll

    public void Set(IEnumerable<Card> cards, System.Func<Card, string> note)
    {
        if (TileTemplate != null) TileTemplate.gameObject.SetActive(false);
        foreach (Card card in cards)
        {
            CompendiumCardTile tile = Instantiate(TileTemplate, Grid);
            tile.gameObject.SetActive(true);
            tile.Set(card, card is Follower ? FollowerEdge : SpellEdge, note != null ? note(card) : null);
        }
    }
}
