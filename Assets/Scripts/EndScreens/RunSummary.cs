using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What a run amounted to, shown on the defeat and victory screens: how far it got, its deck and its trinkets.
/// Layout and copy live on the prefab (Prefabs/RunSummary); this only fills in numbers and icons.
/// </summary>
public class RunSummary : MonoBehaviour
{
    [System.Serializable]
    public class Stat
    {
        [Tooltip("Hidden when the number has no meaning this run (no map in the test chamber, no Hecatombs with Hubris off).")]
        public GameObject Root;
        public TextMeshProUGUI Value;
    }

    public Stat Floor;
    public Stat Encounters;
    public Stat Cards;
    public Stat Hecatombs;

    [Tooltip("An inactive child of the trinket row: one copy is shown per trinket.")]
    public Image TrinketTemplate;

    readonly List<Image> icons = new List<Image>();

    public void Fill()
    {
        Controller controller = Controller.Instance;
        if (controller == null) return;

        OverworldMapController map = controller.IsTestChamber ? null : controller.OverworldMapController;
        OverworldMapNode node = map == null ? null : controller.EncounterNode != null ? controller.EncounterNode : map.CurrentNode;
        // The tutorial's own hexes sit below the map's first floor.
        Set(Floor, node != null && node.R > 0, node != null ? node.R : 0);
        Set(Encounters, node != null, map != null ? map.ClearedEncounterCount : 0);
        Set(Hecatombs, HubrisRules.Enabled && HubrisRules.Crossings > 0, HubrisRules.Crossings);

        PlayerDetails details = controller.HumanPlayerDetails;
        List<Card> deck = First(details?.DeckBlueprint);
        Set(Cards, deck != null, deck != null ? deck.Count : 0);
        ShowTrinkets(First(details?.Trinkets));
    }

    static T First<T>(Dictionary<int, T> byPool) where T : class =>
        byPool != null && byPool.TryGetValue(0, out T value) ? value : null;

    static void Set(Stat stat, bool shown, int value)
    {
        stat.Root.SetActive(shown);
        stat.Value.text = value.ToString();
    }

    void ShowTrinkets(List<Trinket> trinkets)
    {
        List<Sprite> sprites = trinkets == null ? new List<Sprite>()
            : trinkets.Where(t => t != null).Select(t => t.GetDescriptionData()?.Icon).Where(s => s != null).ToList();

        while (icons.Count < sprites.Count)
            icons.Add(Instantiate(TrinketTemplate, TrinketTemplate.transform.parent));
        for (int i = 0; i < icons.Count; i++)
        {
            icons[i].gameObject.SetActive(i < sprites.Count);
            if (i < sprites.Count) icons[i].sprite = sprites[i];
        }
        TrinketTemplate.transform.parent.gameObject.SetActive(sprites.Count > 0);
    }
}
