using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The reward for beating a god (Docs/Design/HubrisContent.md §3): "{God} relents", then a favour (one of the fed god's
/// ritual offerings, at random), a pick of one of up to three blessings from the fed god's pool (Zeus's if the fed god
/// has none built), and an anathema chosen from two of the punishments of Tartarus. The enemy's own reward (its cards)
/// comes after it. The tutorial's god gives a regular trinket pick instead of all three.
/// After a god is beaten, its unique cards join the shop for the rest of the run.
///
/// The picks are made as the fight is won (<see cref="OnGodFightWon"/>, from HubrisRules.OnFightEnded) with the run's
/// MetaRNG; Controller shows them on the trinket reward screen (TrinketRewardHandler.LoadStages).
/// </summary>
public static class GodRewards
{
    // ------------------------------------------------------------------------------------------- pools ---
    /// <summary>The built blessings by god. A god missing here (or whose blessings you all have) offers Zeus's.</summary>
    static readonly Dictionary<string, Func<Trinket>[]> blessingsByGod = new Dictionary<string, Func<Trinket>[]>
    {
        { "Zeus", new Func<Trinket>[] { () => new KeraunosBlessing(), () => new AetosDiosBlessing(), () => new TheFourWindsBlessing() } },
        { "Aphrodite", new Func<Trinket>[] { () => new ErosBlessing(), () => new AphroditesGirdleBlessing(), () => new TheGoldenAppleBlessing() } },
        { "Hermes", new Func<Trinket>[] { () => new CaduceusBlessing(), () => new TheStolenCattleBlessing(), () => new HeraldOfTheGodsBlessing() } },
        { "Hades", new Func<Trinket>[] { () => new CharonsObolBlessing(), () => new AsphodelBlessing(), () => new LordOfTheDeadBlessing() } },
        { "Hecate", new Func<Trinket>[] { () => new TorchbearerBlessing(), () => new KeysOfHadesBlessing() } },
        { "Hestia", new Func<Trinket>[] { () => new TheHearthBlessing(), () => new FirstPortionBlessing(), () => new HearthWarmthBlessing() } },
        { "Hera", new Func<Trinket>[] { () => new QueenOfHeavenBlessing(), () => new TheMilkyWayBlessing(), () => new ArgussEyesBlessing() } },
        { "Athena", new Func<Trinket>[] { () => new TheOwlsEyesBlessing(), () => new TheOliveBranchBlessing(), () => new PallassCounselBlessing() } },
        { "Ares", new Func<Trinket>[] { () => new PhobosAndDeimosBlessing(), () => new SpoilsOfWarBlessing(), () => new TheWarCryBlessing() } },
        { "Apollo", new Func<Trinket>[] { () => new LaurelOfDelphiBlessing(), () => new ThePythiasTripodBlessing() } },
        { "Demeter", new Func<Trinket>[] { () => new EleusinianMysteriesBlessing(), () => new TriptolemussChariotBlessing(), () => new TheTwoGoddessesBlessing() } },
        { "Hephaestus", new Func<Trinket>[] { () => new TheAnvilBlessing(), () => new TalosBlessing(), () => new TheForgeFireBlessing() } },
        { "Poseidon", new Func<Trinket>[] { () => new TheTridentBlessing(), () => new LowTideBlessing(), () => new EarthShakerBlessing() } },
        { "Dionysus", new Func<Trinket>[] { () => new TheEndlessKraterBlessing(), () => new ThyrsusBlessing() } },
        { "Muse", new Func<Trinket>[] { () => new CalliopesStylusBlessing(), () => new MnemosyneBlessing() } },
        { "OldOnes", new Func<Trinket>[] { () => new GaiasBroodBlessing(), () => new TitanBloodBlessing() } },
        { "Artemis", new Func<Trinket>[] { () => new TheSilverBowBlessing(), () => new ActaeonsStagBlessing() } },
        { "Prometheus", new Func<Trinket>[] { () => new FennelStalkBlessing() } },
        { "Pan", new Func<Trinket>[] { () => new PanicInTheRanksBlessing(), () => new EchoOfThePipesBlessing() } },
    };

    /// <summary>The anathemas a god can name (§6).</summary>
    static readonly Func<Trinket>[] anathemas =
    {
        () => new SisyphusAnathema(), () => new IxionAnathema(), () => new TityosAnathema(),
        () => new OcnusAnathema(), () => new AloadaeAnathema(), () => new CronusAnathema(),
        () => new TantalusAnathema(), () => new SalmoneusAnathema(), () => new PhlegyasAnathema(),
        () => new ArachneAnathema(), () => new NiobeAnathema(), () => new ErysichthonAnathema(),
        () => new CassiopeiaAnathema(), () => new EchoAnathema(), () => new MidasAnathema(), () => new ActaeonAnathema(),
    };

    /// <summary>Each god's unique cards, which join the shop once it's beaten (its Acolyte is in the general pool instead).</summary>
    static readonly Dictionary<string, string[]> cardPools = new Dictionary<string, string[]>
    {
        { "Zeus", new[] { "EagleOfZeus", "Ganymede", "Nike", "Brontes", "Steropes", "WhiteBull", "Thunderclap" } },
        { "Ares", new[] { "Eris", "DragonOfAres", "Phobos", "Deimos", "Amazon" } },
        { "Apollo", new[] { "Chryses", "ArrowsOfSmintheus", "ApollosPlague" } },
        { "Poseidon", new[] { "Hippocamp", "Triton" } },
        { "Aphrodite", new[] { "Helen", "Anteros" } },
    };

    public const int BlessingsOffered = 3;
    public const int AnathemasOffered = 2;
    public const int LessonTrinketsOffered = 3;

    static Trinket Favour(OfferingType type)
    {
        switch (type)
        {
            case OfferingType.Crop: return new CropFavour();
            case OfferingType.Scroll: return new ScrollFavour();
            case OfferingType.Bone: return new BoneFavour();
            case OfferingType.Blood: return new BloodFavour();
            default: return null;
        }
    }

    // ---------------------------------------------------------------------------------------- run state ---
    static readonly List<string> beatenGods = new List<string>();
    public static IReadOnlyList<string> BeatenGods => beatenGods;

    /// <summary>The reward waiting to be shown (set when a god fight is won, cleared when it has been given).</summary>
    public static Reward Pending { get; private set; }

    public class Reward
    {
        /// <summary>The god who came down and was beaten (the anathema is theirs).</summary>
        public string God;
        /// <summary>The god whose ritual made the Hecatomb (the favour and blessings are theirs).</summary>
        public string FedGod;
        public Trinket Favour;
        public List<Trinket> Blessings = new List<Trinket>();
        /// <summary>The god whose blessings are offered: the fed god's, or Zeus's when the fed god has none to give.</summary>
        public string BlessingGod;
        public List<Trinket> Anathemas = new List<Trinket>();
        /// <summary>The tutorial's god only: a regular trinket pick, in place of the favour, blessing and anathema.</summary>
        public List<Trinket> Trinkets = new List<Trinket>();
    }

    public static void ResetRun()
    {
        beatenGods.Clear();
        Pending = null;
    }

    public static void ApplySave(RunSaveData save)
    {
        if (save?.hubrisBeatenGods != null)
            beatenGods.AddRange(save.hubrisBeatenGods);
    }

    public static void WriteSave(RunSaveData save)
    {
        save.hubrisBeatenGods = new List<string>(beatenGods);
    }

    /// <summary>HubrisPools.AdjustShop: the cards of every god beaten this run.</summary>
    public static void AddBeatenGodCards(List<Card> pool)
    {
        if (pool == null)
            return;
        foreach (string god in beatenGods)
        {
            if (!cardPools.TryGetValue(god, out string[] names))
                continue;
            foreach (string name in names)
            {
                Card card = RunContent.CreateCard(name);
                if (card != null && !pool.Exists(c => c.GetType() == card.GetType()))
                    pool.Add(card);
            }
        }
    }

    /// <summary>Whether beating some god puts this card in the shop (the Library counts it as one a run can offer).</summary>
    public static bool CanOffer(Type cardType)
    {
        foreach (string[] names in cardPools.Values)
            if (Array.IndexOf(names, cardType.Name) >= 0)
                return true;
        return false;
    }

    /// <summary>The cards a god's defeat adds to the shop (class names), for tests and the design page.</summary>
    public static IReadOnlyList<string> CardPool(string god) => cardPools.TryGetValue(god, out string[] names) ? names : new string[0];

    // ------------------------------------------------------------------------------------------ the win ---
    /// <summary>HubrisRules.OnFightEnded, when a god fight is won: picks the reward and marks the god beaten.</summary>
    public static void OnGodFightWon(string god, string fedGod, IList<OfferingType> fedOfferings)
    {
        if (string.IsNullOrEmpty(god))
            return;
        // The tutorial's Ares isn't counted as beaten and leaves a regular trinket: about what a starting devotion gives, so
        // playing the tutorial is never the better way to start a run.
        bool lesson = TutorialHecatomb.Armed;
        if (!lesson && !beatenGods.Contains(god))
            beatenGods.Add(god);

        Controller controller = Controller.Instance;
        CustomRandom rng = controller != null && controller.MetaRNG != null ? controller.MetaRNG : new CustomRandom(1);
        HashSet<Type> owned = OwnedTrinketTypes(controller);

        Reward reward = new Reward { God = god, FedGod = fedGod };
        if (lesson)
        {
            reward.Trinkets = LessonTrinkets(controller);
            Pending = reward;
            string gift = HubrisRules.DisplayName(god) + " beaten (tutorial): trinkets " + Names(reward.Trinkets);
            Debug.Log(gift);
            BugReport.Step(gift);
            HubrisLog.Event("reward", gift);
            return;
        }

        // The favour: one of the fed god's ritual offerings.
        List<OfferingType> offerings = new List<OfferingType>();
        if (fedOfferings != null)
            foreach (OfferingType type in fedOfferings)
                if (type != OfferingType.Gold && !offerings.Contains(type))
                    offerings.Add(type);
        if (offerings.Count == 0)
            offerings.AddRange(new[] { OfferingType.Blood, OfferingType.Bone, OfferingType.Crop, OfferingType.Scroll });
        reward.Favour = Favour(offerings[rng.Next(0, offerings.Count)]);

        // Blessings: the fed god's, or Zeus's when the fed god has none built (or none you don't have).
        reward.BlessingGod = fedGod;
        List<Trinket> blessings = Unowned(BlessingsOf(fedGod), owned);
        if (blessings.Count == 0)
        {
            reward.BlessingGod = "Zeus";
            blessings = Unowned(BlessingsOf("Zeus"), owned);
        }
        reward.Blessings = PickRandom(blessings, BlessingsOffered, rng);

        // Anathemas: two of the six you don't carry yet.
        reward.Anathemas = PickRandom(Unowned(anathemas, owned), AnathemasOffered, rng);

        Pending = reward;

        string summary = HubrisRules.DisplayName(god) + " beaten: favour " + reward.Favour?.Name + "; blessings ("
            + HubrisRules.DisplayName(reward.BlessingGod) + ") " + Names(reward.Blessings) + "; anathemas " + Names(reward.Anathemas);
        Debug.Log(summary);
        BugReport.Step(summary);
        HubrisLog.Event("reward", summary);
    }

    /// <summary>Regular trinkets, none of them for sale at the tutorial's market right after.</summary>
    static List<Trinket> LessonTrinkets(Controller controller)
    {
        if (controller == null || controller.ProgressionHandler == null)
            return new List<Trinket>();
        List<Trinket> forSale = TutorialScript.MarketTrinkets();
        List<Trinket> offered = controller.ProgressionHandler.GetRandomShopTrinkets(LessonTrinketsOffered + forSale.Count);
        offered.RemoveAll(trinket => forSale.Exists(sold => sold.GetType() == trinket.GetType()));
        return offered.GetRange(0, Mathf.Min(LessonTrinketsOffered, offered.Count));
    }

    /// <summary>The reward has been shown and taken (or skipped).</summary>
    public static void ClearPending() => Pending = null;

    static Func<Trinket>[] BlessingsOf(string god) =>
        god != null && blessingsByGod.TryGetValue(god, out Func<Trinket>[] makers) ? makers : new Func<Trinket>[0];

    static HashSet<Type> OwnedTrinketTypes(Controller controller)
    {
        HashSet<Type> owned = new HashSet<Type>();
        PlayerDetails details = controller != null ? controller.HumanPlayerDetails : null;
        if (details?.Trinkets != null && details.Trinkets.TryGetValue(0, out List<Trinket> trinkets) && trinkets != null)
            foreach (Trinket trinket in trinkets)
                if (trinket != null)
                    owned.Add(trinket.GetType());
        return owned;
    }

    static List<Trinket> Unowned(Func<Trinket>[] makers, HashSet<Type> owned)
    {
        List<Trinket> list = new List<Trinket>();
        foreach (Func<Trinket> make in makers)
        {
            Trinket trinket = make();
            if (!owned.Contains(trinket.GetType()))
                list.Add(trinket);
        }
        return list;
    }

    static List<Trinket> PickRandom(List<Trinket> from, int count, CustomRandom rng)
    {
        List<Trinket> pool = new List<Trinket>(from);
        List<Trinket> picked = new List<Trinket>();
        while (picked.Count < count && pool.Count > 0)
        {
            int index = rng.Next(0, pool.Count);
            picked.Add(pool[index]);
            pool.RemoveAt(index);
        }
        return picked;
    }

    static string Names(List<Trinket> trinkets)
    {
        List<string> names = new List<string>();
        foreach (Trinket trinket in trinkets)
            names.Add(trinket.Name);
        return names.Count > 0 ? string.Join(", ", names) : "none";
    }

    // ------------------------------------------------------------------------------------------ the view ---
    /// <summary>"{God} relents": the banner over the board as the god's portrait burns, then onDone (the fade to the reward).</summary>
    public static void PlayRelents(string god, Action onDone)
    {
        HubrisSounds.Relents();
        HubrisBanner.Show(HubrisRules.DisplayName(god) + " relents", 0.6f, 1.3f, null, onDone, HubrisBanner.Middle);
    }
}
