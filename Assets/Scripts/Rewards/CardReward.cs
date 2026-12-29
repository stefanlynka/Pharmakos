using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CardReward : MonoBehaviour
{
    public ViewCard ViewCard;

    public void Load(Card card, Action<ViewTarget> CardClicked, bool clickable = true)
    {
        if (ViewCard == null || card is Follower != ViewCard is ViewFollower)
        {
            if (ViewCard != null)
            {
                View.Instance.ReleaseCard(ViewCard);
                ViewCard.transform.parent = null;
                ViewCard.transform.localScale = Vector3.one; // this slot's scale isn't the pool's
            }

            ViewCard = View.Instance.MakeNewViewCard(card, false);
            if (ViewCard == null) return;

            ViewCard.transform.parent = transform;
            ViewCard.transform.localPosition = new Vector3(0, 0, -0.1f);
            ViewCard.transform.localScale = Vector3.one;
            ViewCard.transform.localRotation = Quaternion.identity;
            ViewCard.gameObject.SetActive(true);
        }

        ViewCard.Load(card, CardClicked);
        ViewCard.SetDescriptiveMode(true);
        ViewCard.SetHighlight(false); // the slot keeps its card between visits, and the last pick may still be lit

        if (ViewCard.CardCollider != null) ViewCard.CardCollider.enabled = clickable;
    }
}
