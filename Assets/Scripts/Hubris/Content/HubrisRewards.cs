// The god fight's rewards and the new trinkets from the Hubris design pass (Docs/Design/HubrisContent.md): favours
// (§4, F1-F4), blessings (§5, B1-B46; §17, B47-B48), anathemas (§6, T1-T17) and trinkets (§10, K1-K7; §17, K10-K12).
// All built: HubrisTrinket<T> (trinkets: BuiltTrinket<T>), effects in Hubris/Rewards/RewardEffects.cs. Each has its own icon
// (Images/Icons/Trinkets/<class name>); the DraftIcons one is the fallback.

static class DraftIcons
{
    const string Trinkets = "Images/Icons/Trinkets/";
    /// <summary>Folder of the pieces' own icons, named after the class without "Trinket" (HubrisTrinket.OwnIcon).</summary>
    public const string OwnTrinket = Trinkets;
    const string Rituals = "Images/Icons/Rituals/";
    const string Offerings = "Images/Icons/Offerings/Simple/";

    public const string Zeus = Trinkets + "CyclopsEye";
    public const string Hera = Rituals + "HeraMajor";
    public const string Athena = Trinkets + "AthenasQuill";
    public const string Ares = Rituals + "AresMajor";
    public const string Aphrodite = Trinkets + "GoldenFleeceTuft";
    public const string Apollo = Trinkets + "LyreOfApollo";
    public const string Hermes = Trinkets + "HermesSandals";
    public const string Demeter = Trinkets + "DemetersSickle";
    public const string Hades = Rituals + "HadesMajor";
    public const string Hephaestus = Rituals + "HephaestusMajor";
    public const string Poseidon = Rituals + "PoseidonMajor";
    public const string Dionysus = Trinkets + "PansFlute";
    public const string Hestia = Trinkets + "GrowingBounties";
    public const string Muse = Trinkets + "Odyssey";
    public const string OldOnes = Trinkets + "HydrasScale";
    public const string Artemis = Trinkets + "TheGreatHunt";
    public const string Prometheus = Trinkets + "PandorasBox";
    public const string Hecate = Trinkets + "TwistingCorridors";
    public const string Pan = Trinkets + "WingsOfIcarus";

    public const string Anathema = Trinkets + "TunicOfNessus";

    public const string Blood = Offerings + "blood";
    public const string Bone = Offerings + "bone";
    public const string Crop = Offerings + "crop";
    public const string Scroll = Offerings + "scroll";

    public const string Lethe = Trinkets + "EverDeeper";
    public const string Torch = Trinkets + "TwistingCorridors";
    public const string Crossroads = Trinkets + "GatesBeyond";
    public const string Kernos = Trinkets + "FuneralAmphora";
    public const string Spring = Trinkets + "VialOfAmbrosia";
    public const string Lekythos = Trinkets + "RodOfAsclepius";
    public const string Horn = Trinkets + "PeltastTrumpet";
    public const string Knisa = Trinkets + "CreakingOpen";
}

// ---- Favours (F1-F4): one of the fed god's offerings, at random. Each stacks with itself ----

public class CropFavour : HubrisTrinket<CropFavourEffectDef>
{
    public CropFavour() : base(DraftTrinketKind.Favour, "F1", null, "Crop Favour", "Followers that enter a row on your turn make one more Crop", DraftIcons.Crop) { }
}

public class ScrollFavour : HubrisTrinket<ScrollFavourEffectDef>
{
    public ScrollFavour() : base(DraftTrinketKind.Favour, "F2", null, "Scroll Favour", "Your spells make one more Scroll", DraftIcons.Scroll) { }
}

public class BoneFavour : HubrisTrinket<BoneFavourEffectDef>
{
    public BoneFavour() : base(DraftTrinketKind.Favour, "F3", null, "Bone Favour", "Followers that die on your turn make one more Bone", DraftIcons.Bone) { }
}

public class BloodFavour : HubrisTrinket<BloodFavourEffectDef>
{
    public BloodFavour() : base(DraftTrinketKind.Favour, "F4", null, "Blood Favour", "Each change to a life total on your turn makes one more Blood", DraftIcons.Blood) { }
}

// ---- Blessings (B1-B46): pick one of up to three from the fed god's pool ----

public class KeraunosBlessing : HubrisTrinket<KeraunosEffectDef>
{
    public KeraunosBlessing() : base(DraftTrinketKind.Blessing, "B01", "Zeus", "Keraunos",
        "When you cast a spell, deal 1 damage to a random enemy", DraftIcons.Zeus) { }
}

public class AetosDiosBlessing : HubrisTrinket<AetosDiosEffectDef>
{
    public AetosDiosBlessing() : base(DraftTrinketKind.Blessing, "B02", "Zeus", "Aetos Dios",
        "Each fight starts with an Eagle of Zeus in your row (2/2 Archer, Sprint). Whenever you use a ritual, it gains +1 Attack (5 times a turn)",
        DraftIcons.Zeus) { }
}

public class TheFourWindsBlessing : HubrisTrinket<TheFourWindsEffectDef>
{
    public TheFourWindsBlessing() : base(DraftTrinketKind.Blessing, "B03", "Zeus", "The Four Winds",
        "The first time each turn you've made all four offerings, gain 1 of each", DraftIcons.Zeus) { }
}

public class QueenOfHeavenBlessing : HubrisTrinket<QueenOfHeavenEffectDef>
{
    public QueenOfHeavenBlessing() : base(DraftTrinketKind.Blessing, "B04", "Hera", "Queen of Heaven",
        "Your Hera ritual starts every fight already cast", DraftIcons.Hera) { }
}

public class TheMilkyWayBlessing : HubrisTrinket<TheMilkyWayEffectDef>
{
    public TheMilkyWayBlessing() : base(DraftTrinketKind.Blessing, "B05", "Hera", "The Milky Way",
        "When you gain life, you gain it again (the second time doesn't repeat)", DraftIcons.Hera) { }
}

public class ArgussEyesBlessing : HubrisTrinket<ArgussEyesEffectDef>
{
    public ArgussEyesBlessing() : base(DraftTrinketKind.Blessing, "B06", "Hera", "Argus's Eyes",
        "Whenever your life changes on your turn, gain 1 Scroll", DraftIcons.Hera) { }
}

public class TheOwlsEyesBlessing : HubrisTrinket<TheOwlsEyesEffectDef>
{
    public TheOwlsEyesBlessing() : base(DraftTrinketKind.Blessing, "B07", "Athena", "The Owl's Eyes",
        "Spells that cost 0 Gold make one more Scroll", DraftIcons.Athena) { }
}

public class TheOliveBranchBlessing : HubrisTrinket<TheOliveBranchEffectDef>
{
    public TheOliveBranchBlessing() : base(DraftTrinketKind.Blessing, "B08", "Athena", "The Olive Branch",
        "The first spell you cast each turn: add a copy of it to your hand that costs 0 Gold", DraftIcons.Athena) { }
}

public class PallassCounselBlessing : HubrisTrinket<PallassCounselEffectDef>
{
    public PallassCounselBlessing() : base(DraftTrinketKind.Blessing, "B09", "Athena", "Pallas's Counsel",
        "Your Athena ritual starts every fight already cast", DraftIcons.Athena) { }
}

public class PhobosAndDeimosBlessing : HubrisTrinket<PhobosAndDeimosEffectDef>
{
    public PhobosAndDeimosBlessing() : base(DraftTrinketKind.Blessing, "B10", "Ares", "Phobos and Deimos",
        "Each fight starts with Phobos and Deimos, Fear and Terror, in your row (2/1, Sprint, On Death: your opponent loses 2 life)",
        DraftIcons.Ares) { }
}

public class SpoilsOfWarBlessing : HubrisTrinket<SpoilsOfWarEffectDef>
{
    public SpoilsOfWarBlessing() : base(DraftTrinketKind.Blessing, "B11", "Ares", "Spoils of War",
        "The first time each turn one of your Followers kills an enemy Follower, gain 1 Gold", DraftIcons.Ares) { }
}

public class TheWarCryBlessing : HubrisTrinket<TheWarCryEffectDef>
{
    public TheWarCryBlessing() : base(DraftTrinketKind.Blessing, "B12", "Ares", "The War-Cry",
        "Your Ares rituals start every fight already cast", DraftIcons.Ares) { }
}

public class ErosBlessing : HubrisTrinket<ErosEffectDef>
{
    public ErosBlessing() : base(DraftTrinketKind.Blessing, "B13", "Aphrodite", "Eros",
        "When a Follower runs away with another or switches sides, summon a 1/1 Eros (Archer) in your row", DraftIcons.Aphrodite) { }
}

public class AphroditesGirdleBlessing : HubrisTrinket<AphroditesGirdleEffectDef>
{
    public AphroditesGirdleBlessing() : base(DraftTrinketKind.Blessing, "B14", "Aphrodite", "Aphrodite's Girdle",
        "When you damage your opponent, gain 1 life", DraftIcons.Aphrodite) { }
}

public class TheGoldenAppleBlessing : HubrisTrinket<TheGoldenAppleEffectDef>
{
    public TheGoldenAppleBlessing() : base(DraftTrinketKind.Blessing, "B15", "Aphrodite", "The Golden Apple",
        "At the start of your turn, the enemy Follower with the highest Attack attacks its neighbour", DraftIcons.Aphrodite) { }
}

public class LaurelOfDelphiBlessing : HubrisTrinket<LaurelOfDelphiEffectDef>
{
    public LaurelOfDelphiBlessing() : base(DraftTrinketKind.Blessing, "B16", "Apollo", "Laurel of Delphi",
        "Your \"next turn\" effects happen one more time", DraftIcons.Apollo) { }
}

public class ThePythiasTripodBlessing : HubrisTrinket<ThePythiasTripodEffectDef>
{
    public ThePythiasTripodBlessing() : base(DraftTrinketKind.Blessing, "B17", "Apollo", "The Pythia's Tripod",
        "At the start of your turn, gain 1 Scroll for each card you kept in hand (up to 5)", DraftIcons.Apollo) { }
}

public class CaduceusBlessing : HubrisTrinket<CaduceusEffectDef>
{
    public CaduceusBlessing() : base(DraftTrinketKind.Blessing, "B18", "Hermes", "Caduceus",
        "When you discard a card, add a Herald to your hand (5 times a turn)", DraftIcons.Hermes) { }
}

public class TheStolenCattleBlessing : HubrisTrinket<TheStolenCattleEffectDef>
{
    public TheStolenCattleBlessing() : base(DraftTrinketKind.Blessing, "B19", "Hermes", "The Stolen Cattle",
        "At the start of each fight, add a copy of a random card from your opponent's deck to your hand", DraftIcons.Hermes) { }
}

public class HeraldOfTheGodsBlessing : HubrisTrinket<HeraldOfTheGodsEffectDef>
{
    public HeraldOfTheGodsBlessing() : base(DraftTrinketKind.Blessing, "B20", "Hermes", "Herald of the Gods",
        "When you use a Hermes ritual, add a Herald to your hand (5 times a turn)", DraftIcons.Hermes) { }
}

public class EleusinianMysteriesBlessing : HubrisTrinket<EleusinianMysteriesEffectDef>
{
    public EleusinianMysteriesBlessing() : base(DraftTrinketKind.Blessing, "B21", "Demeter", "Eleusinian Mysteries",
        "When one of your Followers dies on your turn, gain 1 Crop", DraftIcons.Demeter) { }
}

public class TriptolemussChariotBlessing : HubrisTrinket<TriptolemussChariotEffectDef>
{
    public TriptolemussChariotBlessing() : base(DraftTrinketKind.Blessing, "B22", "Demeter", "Triptolemus's Chariot",
        "The first Follower you play each turn is summoned twice (the copy is 1/1)", DraftIcons.Demeter) { }
}

public class TheTwoGoddessesBlessing : HubrisTrinket<TheTwoGoddessesEffectDef>
{
    public TheTwoGoddessesBlessing() : base(DraftTrinketKind.Blessing, "B23", "Demeter", "The Two Goddesses",
        "Your Demeter ritual starts every fight already cast", DraftIcons.Demeter) { }
}

public class CharonsObolBlessing : HubrisTrinket<CharonsObolEffectDef>
{
    public CharonsObolBlessing() : base(DraftTrinketKind.Blessing, "B24", "Hades", "Charon's Obol",
        "The first time each turn one of your Followers dies on your turn, gain 1 Gold", DraftIcons.Hades) { }
}

public class AsphodelBlessing : HubrisTrinket<AsphodelEffectDef>
{
    public AsphodelBlessing() : base(DraftTrinketKind.Blessing, "B25", "Hades", "Asphodel Meadows",
        "When an enemy Follower dies, summon a Doomed (5 times a turn)", DraftIcons.Hades) { }
}

public class LordOfTheDeadBlessing : HubrisTrinket<LordOfTheDeadEffectDef>
{
    public LordOfTheDeadBlessing() : base(DraftTrinketKind.Blessing, "B26", "Hades", "Lord of the Dead",
        "Your Hades ritual starts every fight already cast", DraftIcons.Hades) { }
}

public class TheAnvilBlessing : HubrisTrinket<TheAnvilEffectDef>
{
    public TheAnvilBlessing() : base(DraftTrinketKind.Blessing, "B27", "Hephaestus", "The Anvil",
        "Spells you cast on your own Followers make one more Scroll", DraftIcons.Hephaestus) { }
}

public class TalosBlessing : HubrisTrinket<TalosEffectDef>
{
    public TalosBlessing() : base(DraftTrinketKind.Blessing, "B28", "Hephaestus", "Talos",
        "Each fight starts with Talos in your row (2/6 Object, Taunt). When you cast a spell on Talos, it gains +2 Attack",
        DraftIcons.Hephaestus) { }
}

public class TheForgeFireBlessing : HubrisTrinket<TheForgeFireEffectDef>
{
    public TheForgeFireBlessing() : base(DraftTrinketKind.Blessing, "B29", "Hephaestus", "The Forge Fire",
        "Your Hephaestus ritual starts every fight already cast", DraftIcons.Hephaestus) { }
}

public class TheTridentBlessing : HubrisTrinket<TheTridentEffectDef>
{
    public TheTridentBlessing() : base(DraftTrinketKind.Blessing, "B30", "Poseidon", "The Trident",
        "Whenever a Follower dies on your turn, your opponent loses 1 life", DraftIcons.Poseidon) { }
}

public class LowTideBlessing : HubrisTrinket<LowTideEffectDef>
{
    public LowTideBlessing() : base(DraftTrinketKind.Blessing, "B31", "Poseidon", "Low Tide",
        "At the start of your turn, the Follower with the lowest Attack on each side is drowned", DraftIcons.Poseidon) { }
}

public class EarthShakerBlessing : HubrisTrinket<EarthShakerEffectDef>
{
    public EarthShakerBlessing() : base(DraftTrinketKind.Blessing, "B32", "Poseidon", "Earth-Shaker",
        "Your Poseidon ritual starts every fight already cast", DraftIcons.Poseidon) { }
}

public class TheEndlessKraterBlessing : HubrisTrinket<TheEndlessKraterEffectDef>
{
    public TheEndlessKraterBlessing() : base(DraftTrinketKind.Blessing, "B33", "Dionysus", "The Endless Krater",
        "When you sacrifice a Follower, gain 2 Crop", DraftIcons.Dionysus) { }
}

public class ThyrsusBlessing : HubrisTrinket<ThyrsusEffectDef>
{
    public ThyrsusBlessing() : base(DraftTrinketKind.Blessing, "B34", "Dionysus", "Thyrsus",
        "When you sacrifice a Follower, summon a Satyr (5 times a turn)", DraftIcons.Dionysus) { }
}

public class TheHearthBlessing : HubrisTrinket<TheHearthEffectDef>
{
    public TheHearthBlessing() : base(DraftTrinketKind.Blessing, "B35", "Hestia", "The Hearth",
        "Each fight starts with the Hearth in your row (0/6 Object, Immobile). Start of your turn: gain 1 Crop for each turn it has stayed alive",
        DraftIcons.Hestia) { }
}

public class FirstPortionBlessing : HubrisTrinket<FirstPortionEffectDef>
{
    public FirstPortionBlessing() : base(DraftTrinketKind.Blessing, "B36", "Hestia", "Shared Meal",
        "When you play a Follower, summon an Ekdromos (5 times a turn)", DraftIcons.Hestia) { }
}

public class HearthWarmthBlessing : HubrisTrinket<HearthWarmthEffectDef>
{
    public HearthWarmthBlessing() : base(DraftTrinketKind.Blessing, "B37", "Hestia", "Hearth-Warmth",
        "When you use a ritual on a friendly Follower, give its neighbours +1/+1 (5 times a turn)", DraftIcons.Hestia) { }
}

public class CalliopesStylusBlessing : HubrisTrinket<CalliopesStylusEffectDef>
{
    public CalliopesStylusBlessing() : base(DraftTrinketKind.Blessing, "B38", "the Muse", "Calliope's Stylus",
        "When you cast your third spell each turn, draw 3 cards", DraftIcons.Muse) { }
}

public class MnemosyneBlessing : HubrisTrinket<MnemosyneEffectDef>
{
    public MnemosyneBlessing() : base(DraftTrinketKind.Blessing, "B39", "the Muse", "Mnemosyne",
        "Your hand refills to one more card", DraftIcons.Muse) { }
}

public class GaiasBroodBlessing : HubrisTrinket<GaiasBroodEffectDef>
{
    public GaiasBroodBlessing() : base(DraftTrinketKind.Blessing, "B40", "the Old Ones", "Gaia's Brood",
        "Your Followers that cost 5 or more Gold cost 2 less", DraftIcons.OldOnes) { }
}

public class TitanBloodBlessing : HubrisTrinket<TitanBloodEffectDef>
{
    public TitanBloodBlessing() : base(DraftTrinketKind.Blessing, "B41", "the Old Ones", "Titan Blood",
        "Monsters you play have +1/+1 and Sprint", DraftIcons.OldOnes) { }
}

public class TheSilverBowBlessing : HubrisTrinket<TheSilverBowEffectDef>
{
    public TheSilverBowBlessing() : base(DraftTrinketKind.Blessing, "B42", "Artemis", "The Silver Bow",
        "Your Archers have +1 Attack", DraftIcons.Artemis) { }
}

public class ActaeonsStagBlessing : HubrisTrinket<ActaeonsStagEffectDef>
{
    public ActaeonsStagBlessing() : base(DraftTrinketKind.Blessing, "B43", "Artemis", "Actaeon's Stag",
        "Each fight starts with Actaeon's Stag in your row (0/4 Beast, On Death: summon three 1/1 Hounds with Sprint)",
        DraftIcons.Artemis) { }
}

public class FennelStalkBlessing : HubrisTrinket<FennelStalkEffectDef>
{
    public FennelStalkBlessing() : base(DraftTrinketKind.Blessing, "B44", "Prometheus", "Fennel Stalk",
        "When you gain life on your turn, deal 1 damage to a random enemy", DraftIcons.Prometheus) { }
}

public class TorchbearerBlessing : HubrisTrinket<TorchbearerEffectDef>
{
    public TorchbearerBlessing() : base(DraftTrinketKind.Blessing, "B45", "Hecate", "Torchbearer",
        "When you discard a card, draw a card (5 times a turn)", DraftIcons.Hecate) { }
}

public class KeysOfHadesBlessing : HubrisTrinket<KeysOfHadesEffectDef>
{
    public KeysOfHadesBlessing() : base(DraftTrinketKind.Blessing, "B46", "Hecate", "Keys of Hades",
        "The first Follower you discard each turn is summoned instead", DraftIcons.Hecate) { }
}

// ---- Anathemas (T1-T17): the punishments of Tartarus. The god names two; you choose one ----

public class SisyphusAnathema : HubrisTrinket<SisyphusEffectDef>
{
    public SisyphusAnathema() : base(DraftTrinketKind.Anathema, "T01", "Sisyphus", "The Boulder",
        "The Boulder joins your deck: a 2 Gold spell that puts itself back on top of your deck, even when discarded", DraftIcons.Anathema) { }
}

public class TantalusAnathema : HubrisTrinket<TantalusEffectDef>
{
    public TantalusAnathema() : base(DraftTrinketKind.Anathema, "T02", "Tantalus", "Out of Reach",
        "At the start of your turn, your most or least expensive card in hand (at random) can't be played or discarded this turn", DraftIcons.Anathema) { }
}

public class IxionAnathema : HubrisTrinket<IxionEffectDef>
{
    public IxionAnathema() : base(DraftTrinketKind.Anathema, "T03", "Ixion", "The Wheel",
        "At the start of your turn, your leftmost Follower moves to the right end of your row and takes 1 damage", DraftIcons.Anathema) { }
}

public class TityosAnathema : HubrisTrinket<TityosEffectDef>
{
    public TityosAnathema() : base(DraftTrinketKind.Anathema, "T04", "Tityos", "The Vultures", "At the start of your turn, lose 2 life", DraftIcons.Anathema) { }
}

public class SalmoneusAnathema : HubrisTrinket<SalmoneusEffectDef>
{
    public SalmoneusAnathema() : base(DraftTrinketKind.Anathema, "T06", "Salmoneus", "False Thunder",
        "When you damage your opponent or their Followers with a spell, you take 1 damage", DraftIcons.Anathema) { }
}

public class PhlegyasAnathema : HubrisTrinket<PhlegyasEffectDef>
{
    public PhlegyasAnathema() : base(DraftTrinketKind.Anathema, "T07", "Phlegyas", "The Hanging Rock",
        "At the start of your turn, the Follower in the middle of your row takes 2 damage", DraftIcons.Anathema) { }
}

public class OcnusAnathema : HubrisTrinket<OcnusEffectDef>
{
    public OcnusAnathema() : base(DraftTrinketKind.Anathema, "T08", "Ocnus", "The Rope", "At the end of your turn, discard a random card from your hand", DraftIcons.Anathema) { }
}

public class AloadaeAnathema : HubrisTrinket<AloadaeEffectDef>
{
    public AloadaeAnathema() : base(DraftTrinketKind.Anathema, "T09", "the Aloadae", "Ossa on Pelion", "Your Followers can't have more than 6 Attack", DraftIcons.Anathema) { }
}

public class CronusAnathema : HubrisTrinket<CronusEffectDef>
{
    public CronusAnathema() : base(DraftTrinketKind.Anathema, "T10", "Cronus", "The Devoured",
        "At the end of your turn, the last Follower you played this turn is sacrificed", DraftIcons.Anathema) { }
}

// T11-T17: one per god, for when the rivals return.

public class ArachneAnathema : HubrisTrinket<ArachneEffectDef>
{
    public ArachneAnathema() : base(DraftTrinketKind.Anathema, "T11", "Arachne", "The Web",
        "At the start of your turn, a random Follower of yours is webbed: it can't attack this turn", DraftIcons.Anathema) { }
}

public class NiobeAnathema : HubrisTrinket<NiobeEffectDef>
{
    public NiobeAnathema() : base(DraftTrinketKind.Anathema, "T12", "Niobe", "The Arrows",
        "At the end of your turn, if you have 5 or more Followers, your strongest is shot (sacrificed)", DraftIcons.Anathema) { }
}

public class ErysichthonAnathema : HubrisTrinket<ErysichthonEffectDef>
{
    public ErysichthonAnathema() : base(DraftTrinketKind.Anathema, "T13", "Erysichthon", "Endless Hunger",
        "At the end of your turn, if you summoned no Follower this turn, lose 4 life", DraftIcons.Anathema) { }
}

public class CassiopeiaAnathema : HubrisTrinket<CassiopeiaEffectDef>
{
    public CassiopeiaAnathema() : base(DraftTrinketKind.Anathema, "T14", "Cassiopeia", "Cetus",
        "Every fight starts with Cetus, a 3/5 sea monster, on the enemy's side", DraftIcons.Anathema) { }
}

public class EchoAnathema : HubrisTrinket<EchoEffectDef>
{
    public EchoAnathema() : base(DraftTrinketKind.Anathema, "T15", "Echo", "The Last Word", "You can't cast the same spell twice in a turn", DraftIcons.Anathema) { }
}

public class MidasAnathema : HubrisTrinket<MidasEffectDef>
{
    public MidasAnathema() : base(DraftTrinketKind.Anathema, "T16", "Midas", "The Golden Touch",
        "At the start of your turn, a random card in your hand turns to gold: it becomes \"0 Gold: gain 1 Gold\"", DraftIcons.Anathema) { }
}

public class ActaeonAnathema : HubrisTrinket<ActaeonEffectDef>
{
    public ActaeonAnathema() : base(DraftTrinketKind.Anathema, "T17", "Actaeon", "The Stag",
        "At the start of your turn, a random Follower of yours becomes a stag: the Followers beside it attack it", DraftIcons.Anathema) { }
}

// ---- New trinkets (K1-K7; all passive) ----

// A vessel with many cups.
public class KernosTrinket : BuiltTrinket<KernosTrinketEffectDef>
{
    public KernosTrinket() : base("Kernos", "The first time each turn you use both your altars, gain 2 Gold",
        DraftIcons.Kernos) { RepeatTrinket = false; }
}

public class CastalianSpringTrinket : BuiltTrinket<CastalianSpringTrinketEffectDef>
{
    public CastalianSpringTrinket() : base("Castalian Spring", "At the start of your turn, gain 3 life", DraftIcons.Spring) { RepeatTrinket = false; }
}

// ---- Third pass (§17): Pan's blessings (B47-B48) and three trinkets (K10-K12) ----

public class PanicInTheRanksBlessing : HubrisTrinket<PanicInTheRanksEffectDef>
{
    public PanicInTheRanksBlessing() : base(DraftTrinketKind.Blessing, "B47", "Pan", "Panic in the Ranks",
        "Your Pan ritual starts every fight already cast", DraftIcons.Pan) { }
}

public class EchoOfThePipesBlessing : HubrisTrinket<EchoOfThePipesEffectDef>
{
    public EchoOfThePipesBlessing() : base(DraftTrinketKind.Blessing, "B48", "Pan", "Echo of the Pipes",
        "Your On Attack effects happen one more time", DraftIcons.Pan) { }
}

// K10 Lekythos is built: Content/BuiltTrinkets.cs.

// The cornucopia.
public class AmaltheasHornTrinket : BuiltTrinket<AmaltheasHornTrinketEffectDef>
{
    public AmaltheasHornTrinket() : base("Amalthea's Horn", "At the start of your turn, summon a 1/1 Peltast",
        DraftIcons.Horn) { RepeatTrinket = false; }
}

// The savour of the burnt offering, the gods' share.
public class KnisaTrinket : BuiltTrinket<KnisaTrinketEffectDef>
{
    public KnisaTrinket() : base("Knisa", "When you use a ritual, deal 1 damage to a random enemy (5 times a turn)", DraftIcons.Knisa) { RepeatTrinket = false; }
}
