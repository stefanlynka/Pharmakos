using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.XR;
using static Unity.VisualScripting.Member;
using static UnityEngine.GraphicsBuffer;

public class DrawCardAction : GameAction
{
    public ITarget Source;
    public ITarget Target;
    Player player;
    private int cardCount;
    private int drawnGoldCostReduction;
    private List<Card> cardsDrawn = new List<Card>();
    private int preDrawIndex = 0;

    public DrawCardAction(ITarget source, ITarget target, int cardCount, int drawnGoldCostReduction = 0)
    {
        Source = source;
        Target = target;
        this.cardCount = cardCount;
        this.drawnGoldCostReduction = drawnGoldCostReduction;
    }

    public override GameAction DeepCopy(Player newOwner)
    {
        DrawCardAction copy = (DrawCardAction)MemberwiseClone();
        copy.cardsDrawn = new List<Card>(); // its own, or a copy's draws would show up in the original's animation
        copy.Source = newOwner.GameState.GetTargetByID<ITarget>(Source.GetID());
        copy.Target = newOwner.GameState.GetTargetByID<ITarget>(Target.GetID());

        return copy;
    }

    public override void Execute(bool simulated = false, bool success = true)
    {
        player = Target as Player;

        if (player != null )
        {
            preDrawIndex = player.Hand.Count;

            for (int i = 0; i < cardCount; i++)
            {
                Card cardDrawn = player.DrawCard();
                if (cardDrawn != null)
                {
                    if (drawnGoldCostReduction > 0)
                    {
                        // Card.DeepCopy shares Costs with the card it was copied from.
                        cardDrawn.Costs = new Dictionary<OfferingType, int>(cardDrawn.Costs);
                        cardDrawn.Costs[OfferingType.Gold] = Mathf.Max(cardDrawn.Costs[OfferingType.Gold] - drawnGoldCostReduction, 0);
                    }
                    cardsDrawn.Add(cardDrawn);
                }
            }

            if (!simulated)
                TutorialCombatScript.ExpectOpeningHand(player, cardsDrawn.Count);
        }

        base.Execute(simulated);
    }

    public override List<AnimationAction> GetAnimationActions()
    {
        List<AnimationAction> animationActions = new List<AnimationAction>()
        {  
        };
        int index = -1;
        if (player != null)
        {
            //ViewHandHandler handHandler = player.IsHuman ? View.Instance.Player1.HandHandler : View.Instance.Player2.HandHandler;
            index = preDrawIndex; //handHandler.ViewCards.Count;
        }
        foreach (Card card in cardsDrawn)
        {
            MoveCardAnimation animation = new MoveCardAnimation(this, card, card.Owner, GameZone.Deck, card.Owner, GameZone.Hand, 0.25f, index);
            animation.Stackable = true;
            animationActions.Add(animation);

            DelayStartOfAnimation waitAnimation = new DelayStartOfAnimation(this, 0.1f);
            waitAnimation.Stackable = true;
            animationActions.Add(waitAnimation);

            if (index >= 0) index++;
        }

        return animationActions;
    }
    public override void LogAction()
    {
        string cardNames = "";
        foreach (Card card in cardsDrawn)
        {
            cardNames += card.GetName() + " ";
        }
        Debug.LogWarning("DrawCardAction: " + player.Name + " draws " + cardNames);
    }
}
