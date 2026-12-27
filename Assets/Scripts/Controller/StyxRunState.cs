using System.Collections.Generic;

/// <summary>
/// Tracks everything the player has removed (sacrificed, replaced, given up) during the
/// current run. The River Styx node swaps the player's current deck/rituals/trinkets with
/// the contents of this state. In a Descent that never reaches the river, nothing is recorded.
/// </summary>
public class StyxRunState
{
    public const int StyxBaseDeckSize = 20;

    public List<Card> RemovedCards = new List<Card>();
    public List<Ritual> RemovedRituals = new List<Ritual>();
    public List<Trinket> RemovedTrinkets = new List<Trinket>();
    // Set once the player has crossed the Styx this run
    public bool HasCrossed;

    public void Reset()
    {
        RemovedCards.Clear();
        RemovedRituals.Clear();
        RemovedTrinkets.Clear();
        HasCrossed = false;
    }

    public void RecordRemovedCard(Card card)
    {
        if (card == null || !Descents.HasStyx) return;
        RemovedCards.Add(card.MakeBaseCopy());
    }

    public void RecordRemovedRitual(Ritual ritual)
    {
        if (ritual == null || !Descents.HasStyx) return;
        RemovedRituals.Add(ritual);
    }

    public void RecordRemovedTrinket(Trinket trinket)
    {
        if (trinket == null || !Descents.HasStyx) return;
        RemovedTrinkets.Add(trinket);
    }

    /// <summary>
    /// The Styx deck starts as 10 Shades and 10 Haunts (alternating). Each card
    /// removed during the run replaces one base card, in removal order. Removals beyond
    /// the base 20 are appended.
    /// </summary>
    public List<Card> GetStyxDeck()
    {
        List<Card> deck = new List<Card>();
        for (int i = 0; i < StyxBaseDeckSize; i++)
        {
            if (i % 2 == 0) deck.Add(new Shade());
            else deck.Add(new Haunt());
        }

        for (int i = 0; i < RemovedCards.Count; i++)
        {
            Card copy = RemovedCards[i].MakeBaseCopy();
            if (i < StyxBaseDeckSize) deck[i] = copy;
            else deck.Add(copy);
        }

        return deck;
    }
}
