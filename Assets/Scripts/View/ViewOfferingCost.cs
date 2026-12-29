using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ViewOfferingCost : MonoBehaviour
{
    public ViewCostItem GoldCost;
    public List<ViewCostItem> CostItems = new List<ViewCostItem>();

    public void Load(Dictionary<OfferingType, int> costs)
    {
        for (int i = 0; i < CostItems.Count; i++)
        {
            CostItems[i].gameObject.SetActive(false);
        }

        int index = 0;
        foreach (KeyValuePair<OfferingType, int> kvp in costs)
        {
            if (kvp.Key == OfferingType.Gold)
            {
                GoldCost.Load(OfferingType.Gold, kvp.Value);
            }
            else if (kvp.Value > 0)
            {
                CostItems[index].gameObject.SetActive(true);
                CostItems[index].Load(kvp.Key, kvp.Value);
                index++;
            }
        }
    }

    /// <summary>Flushes the cost in this offering, if it's shown.</summary>
    public void PlayShortfall(OfferingType type)
    {
        if (GoldCost != null && type == OfferingType.Gold)
        {
            GoldCost.PlayShortfall();
            return;
        }

        foreach (ViewCostItem item in CostItems)
        {
            if (item.gameObject.activeSelf && item.OfferingType == type)
                item.PlayShortfall();
        }
    }
}
