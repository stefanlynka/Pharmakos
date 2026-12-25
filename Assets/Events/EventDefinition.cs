using System.Collections.Generic;
using UnityEngine;

namespace Pharmakos.Events
{
    [System.Serializable]
    public class EventOptionData
    {
        [Multiline]
        public string OptionText;
        public EventOutcomeData Outcome = new EventOutcomeData();

        [Tooltip("Krater events: shown in place of the story once this choice is made. Leave empty to leave at once.")]
        [TextArea(2, 5)]
        public string ResultText;
    }

    [System.Serializable]
    public class EventOutcomeData
    {
        public EventOutcomeType OutcomeType = EventOutcomeType.None;
        public List<string> RewardInfo = new();
        [Tooltip("Given instead of Reward Info while the Hubris prototype is on. Empty: the same reward either way.")]
        public List<string> HubrisRewardInfo = new();
        /// <summary>What this outcome gives in this run.</summary>
        public List<string> Rewards =>
            HubrisRules.Enabled && HubrisRewardInfo != null && HubrisRewardInfo.Count > 0 ? HubrisRewardInfo : RewardInfo;
        public int HeartstringCost;
    }


    [CreateAssetMenu(fileName = "New Event", menuName = "Pharmakos/Event Definition", order = 0)]
    public class EventDefinition : ScriptableObject
    {
        [TextArea(3, 8)]
        public string EventText;

        public Sprite BackgroundImage;
        public Vector2 ImageStartingPosition;
        public Vector3 ImageStartingScale;
        public EventSummaryPosition SummaryPosition;

        public List<EventOptionData> Options = new List<EventOptionData>();

        [Header("Krater")]
        [Tooltip("The myth painted round the krater (Tools/Events/compose_frieze.py): the scene, then one panel per option, evenly round the pot. Set it to stage the event on the krater; leave it empty for the painted backdrop.")]
        public Texture2D Frieze;
        [Tooltip("Shown above the story on the krater stage.")]
        public string Title;

        [Header("Launch content")]
        [Tooltip("One of the events of the launch content push: met only where Content/ActSettings says Events are on.")]
        public bool LaunchContent;

        public bool UsesKrater => Frieze != null;
    }

    public enum EventName
    {
        Prometheus,
        Narcissus,
        Medusa,
        Tiresias,
        Pygmalion,
        Penelope,
        Lynceus,
        Leander,
        Psyche,
        Pandora,
        Bellerophon,
        Demeter,
    }
    public enum EventOutcomeType
    {
        None,
        GainCard,
        GainTrinket,
        GainRituals,
        FightEagle,
        IncreaseMaxHealth,
        CopyCardInDeck,
        RemoveCardFromDeck,
        GainHeartstring,
        BecomeLastEnemy,
        GoldenFleeceFight,
        RebukeTheGods,
        RemoveAllSmallFollowers,
    }
}
