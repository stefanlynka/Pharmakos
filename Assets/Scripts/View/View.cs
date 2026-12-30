using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Video;
using UnityEngine.XR;
using static ProgressionHandler;

public class View : MonoBehaviour
{
    public static View Instance;

    public static readonly Vector3 CombatCardScale = new Vector3(1.2f, 1.2f, 1.2f);

    public static void ApplyCombatCardScale(Transform cardTransform)
    {
        if (cardTransform != null)
            cardTransform.localScale = CombatCardScale;
    }

    public AnimationHandler AnimationHandler = new AnimationHandler();
    readonly HashSet<StaticPlayerEffect> buffsHiddenUntilAnimation = new HashSet<StaticPlayerEffect>();

    public static GameObject CardViewPrefab;
    private static ObjectPool<GameObject> cardPool = new ObjectPool<GameObject>(CreateCardView, OnCardGet, OnCardRelease, null, false);
    static int targetLayer = -1;

    public static GameObject OfferingPrefab;
    private static ObjectPool<GameObject> offeringPool = new ObjectPool<GameObject>(CreateOffering, OnOfferingGet, OnOfferingRelease, null, false);
    private static GameObject RitualAnimationPrefab;

    public Dictionary<int, ViewCard> CardMap = new Dictionary<int, ViewCard>();


    public ViewPlayer Player1;
    public ViewPlayer Player2;

    public AudioHandler AudioHandler;

    public ViewDiscard ViewDiscard;

    public SelectionHandler SelectionHandler;
    AttackArrowPreview attackArrowPreview;
    DeathPreview deathPreview;
    public MenuSelectionHandler MenuSelectionHandler;
    public SequenceHandler SequenceHandler;
    //public TweenManager TweenManager;

    public FightBanner PlayerTurnBanner;
    public FightBanner AITurnBanner;
    public FightBanner FightNumberBanner;
    public DarknessHandler DarknessHandler;

    public bool IsHumansTurn = true;
    public bool DoingEndOfTurnActions = false;
    public bool TurnIsEnding = false;
    public bool WaitingForTurnBanner = false;
    public bool IsInteractible { get { return IsHumansTurn && !TurnIsEnding && !DoingEndOfTurnActions; } }
    public ViewTarget CurrentHover { get { return SelectionHandler.CurrentHover; } }

    public SpriteRenderer BackgroundRenderer;
    public Transform NewBackgroundHolder;
    public Dictionary<DeckName, string> backgroundNamesByDeckName = new Dictionary<DeckName, string>()
    {
        { DeckName.TestEnemy, "Underworld" },
        { DeckName.Cyclops, "Cyclops" },
        { DeckName.Labyrinth, "Labyrinth" },
        { DeckName.Bacchanalia, "Bacchanalia" },
        { DeckName.Caves, "Caves" },
        { DeckName.Hunt, "Hunt" },
        { DeckName.Troy, "Troy" },
        { DeckName.Trials, "Trials" },
        { DeckName.SeasideCliffs, "Cliffs" },
        { DeckName.Delphi, "Temple" },
        { DeckName.Archiereus, "Archiereus" },
        { DeckName.Throne, "Throne" },
        { DeckName.Fates, "Fates" },
        { DeckName.TheGate, "TheGate" },
        { DeckName.Argonauts, "Argonauts" },
        { DeckName.Calydon, "Calydon" },
        { DeckName.Colchis, "Colchis" },
        { DeckName.Gorgons, "Gorgons" },
        { DeckName.Aeaea, "Aeaea" },
        { DeckName.Asphodel, "Asphodel" },
        { DeckName.Tartarus, "Tartarus" },
        { DeckName.Furies, "Furies" },
        { DeckName.HouseOfSleep, "HouseOfSleep" },
        { DeckName.Elysium, "Elysium" },
        { DeckName.Serpent, "Serpent" },
        { DeckName.Argus, "Argus" },
        { DeckName.Judges, "Judges" },
        { DeckName.Thanatos, "Thanatos" },
        { DeckName.Eidolon, "Eidolon" },
        { DeckName.Lethe, "Lethe" },
        { DeckName.Phlegethon, "Phlegethon" },
        { DeckName.Crossroads, "Crossroads" },
        { DeckName.Garden, "Garden" },
        { DeckName.HundredHanders, "HundredHanders" }
    };



    void OnEnable()
    {
        StaticPlayerEffect.Triggered += OnPlayerEffectTriggered;
        StaticPlayerEffect.TriggeredWithoutAction += QueuePlayerEffectTriggered;
    }

    void OnDisable()
    {
        StaticPlayerEffect.Triggered -= OnPlayerEffectTriggered;
        StaticPlayerEffect.TriggeredWithoutAction -= QueuePlayerEffectTriggered;
    }

    // An effect acted without an action (MarkTriggered): flare it in turn with the rest of the animations.
    void QueuePlayerEffectTriggered(StaticPlayerEffect effect)
    {
        if (AnimationHandler == null)
        {
            OnPlayerEffectTriggered(effect);
            return;
        }
        AnimationHandler.AddAnimationActionToQueue(new EffectFlareAnimation(effect, OnPlayerEffectTriggered));
    }

    void OnPlayerEffectTriggered(StaticPlayerEffect effect)
    {
        if (effect == null)
            return;

        if (Player1 != null && effect.Owner == Player1.Player)
            Player1.FlareBuff(effect);
        else if (Player2 != null && effect.Owner == Player2.Player)
            Player2.FlareBuff(effect);

        CueLibrary.PlayEffectCue(effect);
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(this);
        }

        // VSync and the frame limit are player settings (GameSettings, Options screen).
        GameSettings.ApplyFrameRate();


        CardViewPrefab = Resources.Load<GameObject>("Prefabs/Cards/CardView");
        RitualAnimationPrefab = Resources.Load<GameObject>("Prefabs/Animations/MagicCircle2");

        OfferingPrefab = Resources.Load<GameObject>("Prefabs/Offerings/Offering");

        SelectionHandler = new SelectionHandler();
        attackArrowPreview = new AttackArrowPreview();
        deathPreview = new DeathPreview();

        MenuSelectionHandler = GetComponent<MenuSelectionHandler>();
        if (MenuSelectionHandler == null)
            MenuSelectionHandler = gameObject.AddComponent<MenuSelectionHandler>();

        if (SequenceHandler.Instance == null) SequenceHandler = new SequenceHandler();
        //TweenManager = new TweenManager();
    }

    public void Setup()
    {
        buffsHiddenUntilAnimation.Clear();
        SelectionHandler.Setup();

        Player1.Load(Controller.Instance.Player1);
        Player2.Load(Controller.Instance.Player2);

        LoadBackground();
        LoadMusic();

        if (!Controller.Instance.IsTestChamber)
        {
            DarknessHandler.SetDarkness();
        }

        //AnimationHandler = new AnimationHandler();
    }
    private void LoadMusic()
    {
        AudioHandler.PlayMusic(Controller.Instance.ProgressionHandler.GetPresentedDeck(Controller.Instance.ProgressionHandler.CurrentEnemy));
    }


    public void Clear()
    {
        buffsHiddenUntilAnimation.Clear();
        deathPreview?.Clear();
        Player1.Clear();
        Player2.Clear();

        SelectionHandler.Clear();
        attackArrowPreview?.Clear();
        // TODO: Check if everything in CardMap is getting cleared up
        Dictionary<int, ViewCard> tempCardMap = new Dictionary<int, ViewCard>(CardMap);

        foreach (KeyValuePair<int, ViewCard> kvp in tempCardMap)
        {
            RemoveViewCard(kvp.Value);
        }
        CardMap.Clear();
    }

    public void PlayerUpdate()
    {
        bool useCombatSelection = !ContentScrollView.BlocksGameInput
            && !CompendiumScreen.BlocksGameInput
            && !TutorialPresenter.BlocksGameInput
            && (MenuSelectionHandler == null || !MenuSelectionHandler.IsActive);
        if (useCombatSelection)
            SelectionHandler.UpdateSelections();

        Player1.UpdatePlayer();
        Player2.UpdatePlayer();
        attackArrowPreview?.Tick();
        deathPreview?.Tick();

        //TweenManager.Update();
    }

    private void LateUpdate()
    {
        if (Controller.Instance == null || !Controller.Instance.GameRunning)
            return;

        bool combatInput = !ContentScrollView.BlocksGameInput
            && !CompendiumScreen.BlocksGameInput
            && !TutorialPresenter.BlocksGameInput
            && (MenuSelectionHandler == null || !MenuSelectionHandler.IsActive);
        if (combatInput)
            SelectionHandler.UpdateHeldCardAfterHandLayout();

        SelectionHandler.UpdateLegalTargetHoverFeedback();
    }
    public void AnimationUpdate()
    {
        SequenceHandler.Instance.Update();
        AnimationHandler.UpdateAnimations();
    }

    private const string BackgroundMaterialFolder = "Images/Backgrounds/Materials/";

    private void LoadBackground()
    {
        DeckName enemy = Controller.Instance.ProgressionHandler.CurrentEnemy;
        if (!backgroundNamesByDeckName.TryGetValue(enemy, out string materialBaseName))
            backgroundNamesByDeckName.TryGetValue(Controller.Instance.ProgressionHandler.GetPresentedDeck(enemy), out materialBaseName);
        if (string.IsNullOrEmpty(materialBaseName))
        {
            Debug.LogError("No background found for current enemy: " + enemy);
            return;
        }

        ShowBoard(materialBaseName);
    }

    private const string BoardStyleFolder = "Content/Boards/";

    /// <summary>The painted board last shown (the fight just fought), or null when that board has no BoardStyle.
    /// The reward screens stand their altar on it (<see cref="RewardGround"/>).</summary>
    public BoardStyle CurrentBoardStyle { get; private set; }

    /// <summary>The board look for a board name (a value of backgroundNamesByDeckName): its BoardStyle when one exists,
    /// otherwise the old Images/Backgrounds/Materials pair; bosses without either fall back to Underworld.</summary>
    public void ShowBoard(string materialBaseName)
    {
        if (BackgroundRenderer != null)
            BackgroundRenderer.enabled = false;

        BoardStyle style = Resources.Load<BoardStyle>(BoardStyleFolder + materialBaseName + "/" + materialBaseName);
        if (style == null && LoadBackgroundMaterial(materialBaseName, 1) == null && materialBaseName != "Underworld")
        {
            ShowBoard("Underworld");
            return;
        }
        CurrentBoardStyle = style;

        MeshRenderer backgroundRenderer = FindChildMeshRenderer("Background");
        if (style != null)
        {
            MeshRenderer enemyLane = FindChildMeshRenderer("AIBattleRow");
            MeshRenderer playerLane = FindChildMeshRenderer("PlayerBattleRow");
            ApplySharedMaterial(backgroundRenderer, style.Ground, materialBaseName, 1);
            ApplySharedMaterial(playerLane, style.PlayerLane, materialBaseName, 2);
            ApplySharedMaterial(enemyLane, style.EnemyLane != null ? style.EnemyLane : style.PlayerLane, materialBaseName, 2);
            SetBoardAmbience(backgroundRenderer, style.Ground, style.Flicker, style.FlickerSpeed);
            SetBoardBackEdge(style.BackEdge);
            return;
        }
        SetBoardAmbience(backgroundRenderer, null, 0f, 0f);
        SetBoardBackEdge(null);

        MeshRenderer aiBattleRowRenderer = FindChildMeshRenderer("AIBattleRow");
        MeshRenderer playerBattleRowRenderer = FindChildMeshRenderer("PlayerBattleRow");

        ApplySharedMaterial(backgroundRenderer, LoadBackgroundMaterial(materialBaseName, 1), materialBaseName, 1);

        Material battleRowMaterial = LoadBackgroundMaterial(materialBaseName, 2);
        ApplySharedMaterial(aiBattleRowRenderer, battleRowMaterial, materialBaseName, 2);
        ApplySharedMaterial(playerBattleRowRenderer, battleRowMaterial, materialBaseName, 2);
    }

    GameObject boardBackEdge;
    GameObject boardBackEdgeSource;

    /// <summary>Shows the board's 3D back edge (built in board world space, so placed at the world origin), replacing
    /// the previous board's.</summary>
    private void SetBoardBackEdge(GameObject prefab)
    {
        if (prefab == boardBackEdgeSource && boardBackEdge != null)
            return;
        if (boardBackEdge != null)
        {
            boardBackEdge.SetActive(false);     // Destroy only lands at the end of the frame
            Destroy(boardBackEdge);
        }
        boardBackEdge = null;
        boardBackEdgeSource = prefab;
        if (prefab == null || NewBackgroundHolder == null)
            return;
        boardBackEdge = Instantiate(prefab, NewBackgroundHolder.parent);
        boardBackEdge.name = prefab.name;
        boardBackEdge.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        boardBackEdge.transform.localScale = Vector3.one;
    }

    private static void SetBoardAmbience(MeshRenderer ground, Material material, float flicker, float speed)
    {
        if (ground == null)
            return;
        BoardAmbience ambience = ground.GetComponent<BoardAmbience>();
        if (ambience == null)
        {
            if (flicker <= 0f)
                return;
            ambience = ground.gameObject.AddComponent<BoardAmbience>();
        }
        ambience.Configure(material, flicker, speed);
    }

    private MeshRenderer FindChildMeshRenderer(string childName)
    {
        if (NewBackgroundHolder == null)
            return null;

        Transform child = NewBackgroundHolder.Find(childName);
        return child != null ? child.GetComponent<MeshRenderer>() : null;
    }

    private static Material LoadBackgroundMaterial(string materialBaseName, int variant)
    {
        Material material = Resources.Load<Material>(BackgroundMaterialFolder + materialBaseName + "_" + variant);
        if (material == null && materialBaseName == "Trials" && variant == 1)
            material = Resources.Load<Material>(BackgroundMaterialFolder + "Trails_1");
        return material;
    }

    private static void ApplySharedMaterial(MeshRenderer renderer, Material material, string materialBaseName, int variant)
    {
        if (renderer == null)
        {
            Debug.LogError("Missing mesh renderer for background material: " + materialBaseName + "_" + variant);
            return;
        }

        if (material == null)
        {
            Debug.LogError("No material found for: " + BackgroundMaterialFolder + materialBaseName + "_" + variant);
            return;
        }

        renderer.sharedMaterial = material;
    }
    

    public ViewCard MakeNewViewCard(Card card, bool addToCardMap = true)
    {
        if (CardMap.ContainsKey(card.ID))
        {
            Debug.LogError("FUCK");
        }

        GameObject newCard = cardPool.Get();
        if (newCard == null)
        {
            Debug.LogError("Failed to get card from pool for: " + card.GetType().Name);
            return null;
        }

        ViewCard viewCard = GetViewCardComponent(newCard, card);
        if (viewCard == null)
        {
            Debug.LogError("Failed to make ViewCard for: " + card.GetType().Name);
            cardPool.Release(newCard);
            return null;
        }

        viewCard.Load(card);
        viewCard.SetHighlight(false);
        if (addToCardMap)
        {
            CardMap[card.ID] = viewCard;
            ApplyCombatCardScale(viewCard.transform);
        }

        return viewCard;
    }

    static ViewCard GetViewCardComponent(GameObject cardObject, Card card)
    {
        if (card is Follower)
            return cardObject.GetComponent<ViewFollower>();

        if (card is Spell)
            return cardObject.GetComponent<ViewSpell>();

        Debug.LogError("Unsupported card type for view: " + card.GetType().Name);
        return null;
    }
    public void RemoveCard(int id)
    {
        if (!CardMap.ContainsKey(id))
        {
            Debug.LogError("ViewCard: " + id + " not found");
            return;
        }

        ViewCard viewCard = CardMap[id];
        RemoveViewCard(viewCard);
    }

    /// <summary>
    /// Takes a card off the board. A lethal hit holds the board as it is, except for a follower that has already
    /// crumbled (<paramref name="crumbled"/>), whose card would otherwise come back; once the board is on its way out
    /// (FightWonEnding) nothing leaves it.
    /// </summary>
    public void RemoveViewCard(ViewCard viewCard, bool crumbled = false)
    {
        Controller controller = Controller.Instance;
        if (controller != null && controller.HoldCombatCardRemoval && !(crumbled && !controller.FightWonEnding))
            return;

        if (viewCard == null)
        {
            Debug.LogError("Tried to remove null ViewCard");
            return;
        }
        if (viewCard.Card == null)
        {
            Debug.LogError("Removing ViewCard without Card");
            ReleaseCard(viewCard);
            return;
        }

        int cardID = viewCard.Card.ID;

        // Remove it from hand
        ViewBattleRow viewBattleRow = null;
        if (viewCard.Card.Owner != null)
        {
            ViewHandHandler viewHandHandler = viewCard.Card.Owner.IsHuman ? Player1.HandHandler : Player2.HandHandler;
            viewBattleRow = viewCard.Card.Owner.IsHuman ? Player1.BattleRow : Player2.BattleRow;
            viewHandHandler.RemoveCard(viewCard);
        }

        if (viewCard is ViewFollower viewFollower && viewBattleRow != null)
            viewBattleRow.TryRemoveFollower(viewFollower);

        ReleaseCard(viewCard);
        CardMap.Remove(cardID);
    }

    public void ReleaseCard(ViewCard viewCard)
    {
        if (viewCard == null) return;
        cardPool.Release(viewCard.gameObject);
    }

    public bool TryGetViewCard(Card card, out ViewCard viewCard)
    {
        if (CardMap.ContainsKey(card.ID))
        {
            viewCard = CardMap[card.ID];
            return true;
        }

        viewCard = null;
        return false;
    }
    public bool TryGetViewFollower(Card card, out ViewFollower viewFollower)
    {
        if (!TryGetViewCard(card, out ViewCard viewCard))
        {
            viewFollower = null;
            return false;
        }

        viewFollower = viewCard as ViewFollower;

        return viewFollower != null;
    }

    /// <summary>Where a trinket's or buff's icon is on its owner's side; false if it isn't showing.</summary>
    public bool TryGetBuffPosition(StaticPlayerEffect effect, out Vector3 position)
    {
        position = default;
        if (effect == null)
            return false;
        ViewPlayer owner = Player1 != null && effect.Owner == Player1.Player ? Player1
            : Player2 != null && effect.Owner == Player2.Player ? Player2 : null;
        return owner != null && owner.TryGetBuffPosition(effect, out position);
    }

    public ViewPlayer GetViewPlayer(Player player)
    {
        return Player1.Player == player ? Player1 : Player2;
    }

    private static GameObject CreateCardView()
    {
        if (CardViewPrefab != null)
            return Instantiate(CardViewPrefab);

        Debug.LogError("CardViewPrefab was Null when trying to instantiate new Card");
        return null;
    }
    private static void OnCardGet(GameObject cardObject)
    {
        if (!cardObject.TryGetComponent(out CardViewRaycastTarget _))
            cardObject.AddComponent<CardViewRaycastTarget>();

        SetLayerRecursively(cardObject, GetTargetLayer());
        cardObject.SetActive(true);
        cardObject.transform.SetParent(null);
        cardObject.transform.localScale = new Vector3(1, 1, 1);
        cardObject.transform.localRotation = Quaternion.identity;
    }
    private static void OnCardRelease(GameObject cardObject)
    {
        cardObject.transform.localScale = new Vector3(1, 1, 1);
        cardObject.transform.SetParent(null);

        ViewFollower viewFollower = cardObject.GetComponent<ViewFollower>();
        if (viewFollower != null)
            viewFollower.ResetForPool();

        ViewSpell viewSpell = cardObject.GetComponent<ViewSpell>();
        if (viewSpell != null)
            viewSpell.ResetForPool();

        if (viewFollower != null)
            viewFollower.ApplyCardMode(isFollower: true);

        if (cardObject.TryGetComponent(out CardViewRaycastTarget raycastTarget))
            raycastTarget.Clear();

        // A card leaving the enemy's face-down hand, or dropped mid-draw, may still carry a card back.
        if (cardObject.TryGetComponent(out ViewCard pooledCard))
        {
            CardBackFace.Detach(pooledCard);
            pooledCard.ClearHandLayering();
        }

        cardObject.SetActive(false);
    }

    static int GetTargetLayer()
    {
        if (targetLayer < 0)
            targetLayer = LayerMask.NameToLayer("Target");
        return targetLayer;
    }

    static void SetLayerRecursively(GameObject target, int layer)
    {
        if (target == null || layer < 0)
            return;

        target.layer = layer;
        foreach (Transform child in target.transform)
            SetLayerRecursively(child.gameObject, layer);
    }


    public GameObject MakeNewOffering(OfferingType offeringType)
    {
        GameObject newOffering = offeringPool.Get();
        if (newOffering == null)
        {
            Debug.LogError("Offering creation failed");
            return null;
        }

        SpriteRenderer spriteRenderer = newOffering.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            Debug.LogError("Offering prefab does not have a SpriteRenderer component");
            return null;
        }

        spriteRenderer.sprite = OfferingHandler.Instance.GetOfferingSprite(offeringType);
        return newOffering;
    }
    public void RemoveOffering(GameObject offering)
    {
        offeringPool.Release(offering);
    }

    private static GameObject CreateOffering()
    {
        if (OfferingPrefab != null)
        {
            GameObject card = Instantiate(OfferingPrefab);
            return card;
        }

        Debug.LogError("OfferingPrefab was Null when trying to instantiate new Card");
        return null;
    }
    private static void OnOfferingGet(GameObject gameObject)
    {
        gameObject.SetActive(true);
    }
    private static void OnOfferingRelease(GameObject gameObject)
    {
        gameObject.SetActive(false);
    }

    public GameObject CreateRitualAnimation()
    {
        GameObject animationObject = Instantiate(RitualAnimationPrefab);
        if (animationObject == null) Debug.LogError("RitualAnimationPrefab was Null when trying to instantiate new RitualAnimation");

        return animationObject;
    }

    //public void DrawCard(Card card)
    //{
    //    //Debug.LogError(card.Owner.GetName() + " draws: " + card.GetName());
    //    ViewCard viewCard = MakeNewViewCard(card);

    //    if (card == null || card.Owner == null)
    //    {
    //        Debug.LogError("Failed to make and draw ViewCard");
    //    }

    //    if (viewCard != null)
    //    {
    //        ViewHandHandler handHandler = card.Owner.IsHuman ? Player1.HandHandler : Player2.HandHandler;
    //        handHandler.MoveCardToHand(viewCard);
    //    }
    //}


    public void DiscardCard(Card card)
    {
        RemoveCard(card.ID);
    }


    public void HighlightTargets(List<ITarget> targets)
    {
        Player1.SetHighlight(targets.Contains(Controller.Instance.Player1));
        Player2.SetHighlight(targets.Contains(Controller.Instance.Player2));

        Player1.BattleRow.HighlightTargets(targets);
        Player2.BattleRow.HighlightTargets(targets);
    }

    public ViewTarget GetViewTargetByID(int targetID)
    {
        // Player
        if (Player1.Player.ITargetID == targetID) return Player1;
        if (Player2.Player.ITargetID == targetID) return Player2;
        // In BattleRow
        ViewFollower follower = Player1.BattleRow.GetViewFollowerByID(targetID);
        if (follower != null) return follower;
        follower = Player2.BattleRow.GetViewFollowerByID(targetID);
        if (follower != null) return follower;
        // In Hand
        ViewCard viewCard = Player1.HandHandler.GetViewCardByITargetID(targetID);
        if (viewCard != null) return viewCard;
        viewCard = Player2.HandHandler.GetViewCardByITargetID(targetID);
        if (viewCard != null) return viewCard;
        // Rituals
        if (Player1.ViewMinorRitual.Ritual != null && Player1.ViewMinorRitual.Ritual.ID == targetID) return Player1.ViewMinorRitual;
        if (Player1.ViewMajorRitual.Ritual != null && Player1.ViewMajorRitual.Ritual.ID == targetID) return Player1.ViewMajorRitual;
        if (Player2.ViewMinorRitual.Ritual != null && Player2.ViewMinorRitual.Ritual.ID == targetID) return Player2.ViewMinorRitual;
        if (Player2.ViewMajorRitual.Ritual != null && Player2.ViewMajorRitual.Ritual.ID == targetID) return Player2.ViewMajorRitual;

        // A card being dragged is removed from the hand list but still has a view
        if (CardMap.TryGetValue(targetID, out viewCard)) return viewCard;

        return null;
    }

    public void UpdateResources(Player player)
    {
        ViewPlayer viewPlayer = player == Player1.Player ? Player1 : Player2;
        viewPlayer.ViewResources.RefreshResources();
    }

    public void MoveFollowerToBattleRow(Follower follower, int index = -1)
    {
        // If we can't find a ViewCard for this Follower
        if (!TryGetViewCard(follower, out ViewCard viewCard))
        {
            // Make a new ViewCard
            viewCard = MakeNewViewCard(follower);
        }

        ViewFollower viewFollower = viewCard as ViewFollower;
        if (viewFollower == null)
        {
            Debug.LogError("Didn't find ViewFollower");
            return;
        }

        //View.Instance.Player1.BattleRow.TryRemoveFollower(viewFollower);
        //View.Instance.Player2.BattleRow.TryRemoveFollower(viewFollower);

        //ViewFollower viewFollower = (ViewFollower)MakeNewViewCard(follower);
        ViewBattleRow battleRow = follower.Owner.IsHuman ? Player1.BattleRow : Player2.BattleRow;
        battleRow.AddFollower(viewFollower, index);
        ApplyCombatCardScale(viewFollower.transform);

        viewFollower.SetDescriptiveMode(false);

        //CardMap[follower.ID] = viewFollower;
    }

    public void HideBuffUntilRevealed(StaticPlayerEffect effect)
    {
        if (effect != null)
            buffsHiddenUntilAnimation.Add(effect);
    }

    public void RevealBuff(StaticPlayerEffect effect)
    {
        if (effect != null)
            buffsHiddenUntilAnimation.Remove(effect);

        UpdatePlayerBuffs();

        if (effect == null)
            return;

        if (Player1 != null && effect.Owner == Player1.Player)
            Player1.FlareBuff(effect);
        else if (Player2 != null && effect.Owner == Player2.Player)
            Player2.FlareBuff(effect);
    }

    public void UpdatePlayerBuffs()
    {
        Player1.ClearBuffs();
        Player2.ClearBuffs();

        foreach (PlayerEffect playerEffect in Player1.Player.PlayerEffects)
        {
            ViewPlayer effectTarget = Player1;
            StaticPlayerEffect staticPlayerEffect = playerEffect as StaticPlayerEffect;
            if (staticPlayerEffect == null || buffsHiddenUntilAnimation.Contains(staticPlayerEffect)) continue;
            //if (playerEffect is StaticPlayerEffect ritualPlayerEffect)
            //{
            //    effectTarget = ritualPlayerEffect.TargetPlayer == Player1.Player ? Player1 : Player2;
            //}
            effectTarget.AddBuff(staticPlayerEffect);
        }

        foreach (PlayerEffect playerEffect in Player2.Player.PlayerEffects)
        {
            ViewPlayer effectTarget = Player2;
            StaticPlayerEffect staticPlayerEffect = playerEffect as StaticPlayerEffect;
            if (staticPlayerEffect == null || buffsHiddenUntilAnimation.Contains(staticPlayerEffect)) continue;
            //if (playerEffect is StaticPlayerEffect ritualPlayerEffect)
            //{
            //    effectTarget = ritualPlayerEffect.TargetPlayer == Player1.Player ? Player1 : Player2;
            //}
            effectTarget.AddBuff(staticPlayerEffect);
        }
    }

    // Clear static variables before restarting game
    public void ClearPools()
    {
        cardPool.Clear();
        offeringPool.Clear();
    }
}
