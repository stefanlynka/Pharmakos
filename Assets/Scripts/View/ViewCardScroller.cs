using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ViewCardScroller : MonoBehaviour
{
    public float Width = 0;
    public float Height = 0;

    public float CardWidth = 0;
    public float CardHeight = 0;
    public float CardMargin = 0;
    public float CardScale = 1f;

    private List<Card> cards = new List<Card>();
    private List<ViewCard> viewCards = new List<ViewCard>();

    private int selectedCards = 0;
    private int numberCardsToRemove = 3;

    public float scrollIncrement = 5f;
    public float scrollSpeed = 5f;
    // The mouse wheel only scrolls while the mouse is inside this region, in viewport space (0-1)
    public Rect ScrollRegion = new Rect(0f, 0f, 1f, 1f);
    [Tooltip("Shrink away cards that are scrolled out of the Height window (or don't fit in it yet) instead of laying them out past it, so a grid on a surface (the Styx altar) never spills over its edges.")]
    public bool ClipToHeight = false;
    private float currentScrollOffset = 0f;
    private float desiredScrollOffset = 0f;
    private float maxScrollOffset = 0f;

    public void Load(List<Card> cards)
    {
        this.cards = cards;
        currentScrollOffset = 0f;
        desiredScrollOffset = 0f;

        CreateViewCards();
    }
    public void Exit()
    {
        ClearViewCards();
    }

    private void CreateViewCards()
    {
        ClearViewCards();

        foreach (Card card in cards)
        {
            ViewCard viewCard = View.Instance.MakeNewViewCard(card, false);
            if (viewCard == null)
                continue;

            // Hide until layout and descriptive mode are applied (avoids one-frame flicker).
            viewCard.transform.localScale = Vector3.zero;
            viewCard.transform.SetParent(transform, false);
            // Pooled cards keep whatever rotation they last had (e.g. fanned in a hand)
            viewCard.transform.localRotation = Quaternion.identity;
            viewCard.SetHighlight(false);
            viewCard.SetDescriptiveMode(true);
            viewCards.Add(viewCard);
        }

        selectedCards = 0;
        RepositionCards();

        foreach (ViewCard viewCard in viewCards)
            ApplyCardScale(viewCard);
    }

    void ApplyCardScale(ViewCard viewCard)
    {
        float scale = CardScale * VisibleFraction(viewCard.transform.localPosition.y);
        viewCard.transform.localScale = new Vector3(scale, scale, 1f);
    }

    // 1 inside the Height window, falling to 0 as the card moves a row past either edge (always 1 without ClipToHeight)
    float VisibleFraction(float y)
    {
        if (!ClipToHeight) return 1f;

        float halfHeight = CardHeight * 0.5f;
        float windowTop = halfHeight;
        float windowBottom = halfHeight - Height;
        float overshoot = Mathf.Max(0f, (y + halfHeight) - windowTop, windowBottom - (y - halfHeight));
        float fade = Mathf.Max(0.0001f, CardHeight + CardMargin);
        return Mathf.SmoothStep(0f, 1f, 1f - overshoot / fade);
    }

    public void ClearViewCards()
    {
        foreach (ViewCard viewCard in viewCards)
        {
            viewCard.transform.localScale = Vector3.zero;
            View.Instance.ReleaseCard(viewCard);
        }
        viewCards.Clear();
    }
    
    private void CardClicked(ViewTarget viewTarget)
    {
        //Debug.LogError("Card Clicked");
        ViewCard viewCard = viewTarget as ViewCard;
        if (viewCard == null) return;

        if (viewCard.IsHighlighted())
        {
            viewCard.SetHighlight(false);
            selectedCards--;
        }
        else if (selectedCards < numberCardsToRemove)
        {
            viewCard.SetHighlight(true);
            selectedCards++;
        }
    }

    public List<Card> GetSelectedCards()
    {
        List<Card> cards = new List<Card>();

        foreach (ViewCard viewCard in viewCards)
        {
            if (viewCard.IsHighlighted()) cards.Add(viewCard.Card);
        }

        return cards;
    }

    // Update is called once per frame
    void Update()
    {
        CheckInputs();

        RepositionCards();
    }
    private void CheckInputs()
    {
        float scrollVector = Input.mouseScrollDelta.y;
        if (scrollVector == 0) return;
        if (!IsMouseInScrollRegion()) return;

        // Clipped grids scroll a whole row at a time, so they never come to rest with a row half shrunk away
        float increment = ClipToHeight ? CardHeight + CardMargin : scrollIncrement;
        float from = ClipToHeight ? desiredScrollOffset : currentScrollOffset;
        if (scrollVector < 0)
        {
            desiredScrollOffset = from + increment;
        }
        else
        {
            desiredScrollOffset = from - increment;
        }

        desiredScrollOffset = Mathf.Clamp(desiredScrollOffset, 0, maxScrollOffset);
    }
    private bool IsMouseInScrollRegion()
    {
        if (UnityEngine.Screen.width <= 0 || UnityEngine.Screen.height <= 0) return true;

        Vector2 mouse = PointerInput.Position;
        Vector2 viewport = new Vector2(mouse.x / UnityEngine.Screen.width, mouse.y / UnityEngine.Screen.height);
        return ScrollRegion.Contains(viewport);
    }

    private void RepositionCards()
    {
        if (CardWidth <= 0) return;

        float direction = desiredScrollOffset > currentScrollOffset ? 1 : -1;
        float delta = direction * Time.deltaTime * scrollSpeed;
        if (Mathf.Abs(delta) > Mathf.Abs(desiredScrollOffset - currentScrollOffset))
        {
            currentScrollOffset = desiredScrollOffset;
        }
        else
        {
            currentScrollOffset += delta;
        }

        // Find out how many columns will fit
        int totalColumns = 1;
        float currentWidth = CardWidth;
        while (currentWidth < Width)
        {
            totalColumns++;
            currentWidth += CardWidth + CardMargin;
        }

        float numRows = Mathf.Ceil(viewCards.Count / (float)totalColumns);
        maxScrollOffset = (numRows*CardHeight + (numRows-1)*CardMargin) - Height;
        maxScrollOffset = Mathf.Max(maxScrollOffset, 0);
        if (ClipToHeight)
        {
            float rowPitch = CardHeight + CardMargin;
            maxScrollOffset = Mathf.Ceil(maxScrollOffset / rowPitch - 0.01f) * rowPitch;
        }

        int col = 0;
        int row = 0;
        foreach (ViewCard viewCard in viewCards)
        {
            viewCard.transform.localPosition = new Vector3(col * (CardWidth + CardMargin), -row * (CardHeight + CardMargin) + currentScrollOffset);
            if (ClipToHeight) ApplyCardScale(viewCard);
            if (col == totalColumns-1)
            {
                col = 0;
                row++;
            }
            else
            {
                col++;
            }
        }
    }
}
