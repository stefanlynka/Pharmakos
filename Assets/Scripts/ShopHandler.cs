using System.Collections.Generic;
using UnityEngine;

public class ShopHandler : MonoBehaviour
{
    public static ShopHandler Instance;

    public Camera ShopCamera;
    public ShopScreenHandler ShopScreenHandler;
    public PlayerLyre PlayerLyre;
    public Transform CardRow1;
    public Transform CardRow2;
    public Transform TrinketContainer;

    public int CardCost = 1;
    public int TrinketCost = 2;

    [Header("Loom threads")]
    [Tooltip("The thread each card slot hangs from, in slot order (Row1's placeholders, then Row2's).")]
    public HangingString[] CardStrings = new HangingString[CardSlotCount];
    [Tooltip("The pair of threads each trinket hangs from, in TrinketContainer's order.")]
    public HangingString[] TrinketStrings = new HangingString[TrinketSlotCount];
    [Tooltip("A bought item is drawn up its thread out of the frame: how far it rises (world units)...")]
    public float BuyLift = 1.2f;
    [Tooltip("...and over how many seconds.")]
    public float BuyDuration = 0.45f;
    [Tooltip("How far a bought item slips back toward the carpet as it starts to rise, so it passes behind the items hanging above it.")]
    public float BuyRecede = 0.06f;

    [Header("Entrance")]
    [Tooltip("The camera starts this far back from its place and glides in as the shop opens (world units, along its view).")]
    public float CameraPullback = 0.45f;
    [Tooltip("Seconds for the camera's glide in (eases out).")]
    public float CameraGlideDuration = 1.8f;
    [Tooltip("Seconds after the shop opens (under the black of the screen change) before anything moves.")]
    public float EntranceDelay = 0.1f;
    [Tooltip("The stock starts this far up its threads, above the frame, and is lowered in.")]
    public float DropHeight = 1.4f;
    [Tooltip("Seconds each item takes to come down (it dips a little past its place and settles, like a weight on a thread).")]
    public float DropDuration = 0.85f;
    [Tooltip("Items start coming down at different times, spread over this many seconds after the first.")]
    public float DropStagger = 0.45f;
    [Tooltip("How far an item dips past its place before settling (0 = no dip).")]
    public float DropSettle = 0.9f;

    const int CardSlotCount = 8;
    const int TrinketSlotCount = 3;

    struct ShopCardSlotPose
    {
        public Transform RowParent;
        public Vector3 LocalPosition;
        public Quaternion LocalRotation;
        public Vector3 LocalScale;
    }

    readonly ShopCardSlotPose[] _cardSlotPoses = new ShopCardSlotPose[CardSlotCount];
    ViewBuff[] _trinketSlots = new ViewBuff[TrinketSlotCount];

    readonly List<Card> _shopCards = new List<Card>();
    readonly List<Trinket> _shopTrinkets = new List<Trinket>();
    readonly List<ViewCard> _cardViews = new List<ViewCard>();
    readonly Dictionary<ViewCard, int> _cardViewToSlot = new Dictionary<ViewCard, int>();
    readonly HashSet<int> _soldCardSlots = new HashSet<int>();
    readonly HashSet<int> _soldTrinketSlots = new HashSet<int>();

    // Items being drawn up their threads after a purchase
    class LeavingItem
    {
        public Transform Item;
        public Vector3 StartPosition;
        public HangingString Thread;
        public float StartTime;
        public ViewCard Card;
        public ViewBuff Buff;
    }

    readonly List<LeavingItem> _leaving = new List<LeavingItem>();

    Vector3 _cameraRestLocal;
    Vector3[] _trinketRestLocal = new Vector3[TrinketSlotCount];
    float _entranceStart = -1f;
    readonly bool[] _cardThreadWasLit = new bool[CardSlotCount];
    readonly bool[] _trinketThreadWasLit = new bool[TrinketSlotCount];

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        CacheSlotsFromEditorMarkers();
        if (ShopCamera != null)
            _cameraRestLocal = ShopCamera.transform.localPosition;
        for (int i = 0; i < _trinketSlots.Length && i < _trinketRestLocal.Length; i++)
            if (_trinketSlots[i] != null)
                _trinketRestLocal[i] = _trinketSlots[i].transform.localPosition;
        SetShopCameraActive(false);
        SetShopAreaActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (!gameObject.activeInHierarchy)
            return;

        UpdateEntrance();
        UpdateLeavingItems();
        UpdateHangingItems();
        UpdateShopHoverHighlights();
    }

    public void BeginShop(List<Card> forcedCards = null, List<Trinket> forcedTrinkets = null)
    {
        if (Controller.Instance == null || View.Instance == null)
        {
            Debug.LogError("ShopHandler: Controller or View is missing.");
            return;
        }

        _soldCardSlots.Clear();
        _soldTrinketSlots.Clear();
        if (forcedCards != null || forcedTrinkets != null)
            BuildForcedShopStock(forcedCards, forcedTrinkets);
        else
            BuildShopStock();

        SetShopAreaActive(true);
        SetShopCameraActive(true);

        if (ShopScreenHandler != null)
        {
            ShopScreenHandler.ResetForShop();
            ShopScreenHandler.RefreshHeartstringsDisplay();
        }

        RefreshPlayerLyre();

        if (View.Instance.MenuSelectionHandler != null)
            View.Instance.MenuSelectionHandler.Activate(ShopCamera, () => false);

        DisplayStock();
        BeginEntrance();
        if (Controller.Instance != null && Controller.Instance.IsTutorialRun)
            TutorialDirector.Raise(TutorialTrigger.ShopOpened);
    }

    public void EndShop()
    {
        BossBoons.LeaveBehind(UnsoldTrinkets());
        ClearDisplayedStock();
        _shopCards.Clear();
        _shopTrinkets.Clear();
        _soldCardSlots.Clear();
        _soldTrinketSlots.Clear();

        EndEntrance();
        SetShopCameraActive(false);
        SetShopAreaActive(false);

        if (View.Instance != null && View.Instance.MenuSelectionHandler != null)
            View.Instance.MenuSelectionHandler.Deactivate();
    }

    List<Trinket> UnsoldTrinkets()
    {
        var unsold = new List<Trinket>();
        for (int i = 0; i < _shopTrinkets.Count; i++)
            if (!_soldTrinketSlots.Contains(i)) unsold.Add(_shopTrinkets[i]);
        return unsold;
    }

    void BuildShopStock()
    {
        _shopCards.Clear();
        _shopTrinkets.Clear();

        List<Card> cardPool = Controller.Instance.ProgressionHandler.GetShopCardPoolHere();
        int cardCount = Mathf.Min(CardSlotCount, cardPool.Count);
        for (int i = 0; i < cardCount; i++)
        {
            int idx = HubrisPools.PickIndex(cardPool, Controller.Instance.MetaRNG);
            _shopCards.Add(cardPool[idx]);
            cardPool.RemoveAt(idx);
        }

        _shopTrinkets.AddRange(Controller.Instance.ProgressionHandler.GetRandomShopTrinkets(TrinketSlotCount));
    }

    void BuildForcedShopStock(List<Card> forcedCards, List<Trinket> forcedTrinkets)
    {
        _shopCards.Clear();
        _shopTrinkets.Clear();

        if (forcedCards != null)
        {
            int cardCount = Mathf.Min(CardSlotCount, forcedCards.Count);
            for (int i = 0; i < cardCount; i++)
            {
                if (forcedCards[i] != null)
                    _shopCards.Add(forcedCards[i]);
            }
        }

        if (forcedTrinkets != null)
        {
            int trinketCount = Mathf.Min(TrinketSlotCount, forcedTrinkets.Count);
            for (int i = 0; i < trinketCount; i++)
            {
                if (forcedTrinkets[i] != null)
                    _shopTrinkets.Add(forcedTrinkets[i]);
            }
        }
    }

    void DisplayStock()
    {
        ClearDisplayedStock();

        for (int i = 0; i < _shopCards.Count; i++)
        {
            if (!TryGetCardSlotPose(i, out ShopCardSlotPose slotPose))
                continue;

            ViewCard viewCard = View.Instance.MakeNewViewCard(_shopCards[i], false);
            viewCard.transform.SetParent(slotPose.RowParent, false);
            viewCard.transform.localPosition = slotPose.LocalPosition;
            viewCard.transform.localRotation = slotPose.LocalRotation;
            viewCard.transform.localScale = slotPose.LocalScale;
            viewCard.Load(_shopCards[i], OnCardClicked);
            viewCard.SetDescriptiveMode(true);
            if (viewCard.CardCollider != null) viewCard.CardCollider.enabled = true;
            viewCard.SetHighlight(false);
            viewCard.gameObject.SetActive(true);
            _cardViews.Add(viewCard);
            _cardViewToSlot[viewCard] = i;
        }

        for (int i = 0; i < CardStrings.Length; i++)
            ResetThread(CardStrings[i], i < _shopCards.Count);
        for (int i = 0; i < TrinketStrings.Length; i++)
            ResetThread(TrinketStrings[i], i < _shopTrinkets.Count && i < _trinketSlots.Length && _trinketSlots[i] != null);

        for (int i = 0; i < _shopTrinkets.Count && i < _trinketSlots.Length; i++)
        {
            ViewBuff viewBuff = _trinketSlots[i];
            if (viewBuff == null) continue;

            Trinket trinket = _shopTrinkets[i];
            viewBuff.SetBuffData(trinket.MyEffect, trinket.GetDescriptionData());
            viewBuff.SetOnClick(OnTrinketClicked);
            viewBuff.SetHighlight(false);
            viewBuff.SetVisible(true);
            // viewBuff.SetSummaryForced(true);
        }
    }

    void OnCardClicked(ViewTarget viewTarget)
    {
        ViewCard clicked = CardViewRaycastTarget.ResolveViewCard(viewTarget);
        if (clicked == null) return;

        if (!_cardViewToSlot.TryGetValue(clicked, out int slot) || _soldCardSlots.Contains(slot)) return;

        TryPurchaseCard(slot, clicked);
    }

    void OnTrinketClicked(ViewBuff clicked)
    {
        if (clicked == null) return;

        int slot = System.Array.IndexOf(_trinketSlots, clicked);
        if (slot < 0 || _soldTrinketSlots.Contains(slot)) return;

        TryPurchaseTrinket(slot);
    }

    void TryPurchaseCard(int slot, ViewCard clicked)
    {
        if (slot < 0 || slot >= _shopCards.Count) return;
        if (!Controller.Instance.TrySpendHeartstrings(CardCost))
        {
            Refuse(slot < CardStrings.Length ? CardStrings[slot] : null);
            return;
        }

        Controller.Instance.AddCardsToPlayerDeck(new List<Card> { _shopCards[slot].MakeBaseCopy() });
        MarkCardSold(slot, clicked);
        ShopScreenHandler?.RefreshHeartstringsDisplay();
        RefreshPlayerLyre();
        PlayPurchaseStrum();
    }

    void TryPurchaseTrinket(int slot)
    {
        if (slot < 0 || slot >= _shopTrinkets.Count) return;
        if (!Controller.Instance.TrySpendHeartstrings(TrinketCost))
        {
            Refuse(slot < TrinketStrings.Length ? TrinketStrings[slot] : null);
            return;
        }

        Controller.Instance.AddTrinket(_shopTrinkets[slot].MakeBaseCopy());
        MarkTrinketSold(slot);
        ShopScreenHandler?.RefreshHeartstringsDisplay();
        RefreshPlayerLyre();
        PlayPurchaseStrum();
    }

    void MarkCardSold(int slot, ViewCard clicked)
    {
        _soldCardSlots.Add(slot);
        _cardViewToSlot.Remove(clicked);
        _cardViews.Remove(clicked);

        // The card can't be hovered or bought again while it rises up its thread
        clicked.SetHighlight(false);
        if (clicked.CardCollider != null) clicked.CardCollider.enabled = false;
        HangingString thread = slot < CardStrings.Length ? CardStrings[slot] : null;
        if (thread != null)
            thread.Lit = false;
        _leaving.Add(new LeavingItem { Item = clicked.transform, StartPosition = clicked.transform.position, Thread = thread, StartTime = Time.time, Card = clicked });
    }

    void MarkTrinketSold(int slot)
    {
        _soldTrinketSlots.Add(slot);
        ViewBuff viewBuff = _trinketSlots[slot];
        if (viewBuff != null)
        {
            viewBuff.SetOnClick(null);
            viewBuff.SetHighlight(false);
            HangingString thread = slot < TrinketStrings.Length ? TrinketStrings[slot] : null;
            if (thread != null)
                thread.Lit = false;
            _leaving.Add(new LeavingItem { Item = viewBuff.transform, StartPosition = viewBuff.transform.position, Thread = thread, StartTime = Time.time, Buff = viewBuff });
        }
    }

    // A bought item is drawn up its thread (easing in, like a pull) and the thread shortens with it, then the item
    // is gone: cards go back to the pool, trinket slots are hidden and put back where they hang.
    void UpdateLeavingItems()
    {
        for (int i = _leaving.Count - 1; i >= 0; i--)
        {
            LeavingItem leaving = _leaving[i];
            float t = BuyDuration > 0f ? (Time.time - leaving.StartTime) / BuyDuration : 1f;
            if (t >= 1f || leaving.Item == null)
            {
                FinishLeaving(leaving);
                _leaving.RemoveAt(i);
                continue;
            }

            float eased = t * t;
            Transform frame = leaving.Thread != null ? leaving.Thread.transform : transform;
            float recede = BuyRecede * Mathf.Clamp01(t * 4f);
            leaving.Item.position = leaving.StartPosition + frame.up * (BuyLift * eased) + frame.forward * recede;
            if (leaving.Thread != null && leaving.Thread.Length > 0f)
                leaving.Thread.Retract = Mathf.Clamp01(BuyLift * eased / leaving.Thread.Length);
        }
    }

    void FinishLeaving(LeavingItem leaving)
    {
        if (leaving.Card != null)
            ReleaseViewCard(leaving.Card);
        if (leaving.Buff != null)
        {
            leaving.Buff.SetVisible(false);
            int slot = System.Array.IndexOf(_trinketSlots, leaving.Buff);
            if (slot >= 0 && slot < _trinketRestLocal.Length)
                leaving.Buff.transform.localPosition = _trinketRestLocal[slot];
            else
                leaving.Buff.transform.position = leaving.StartPosition;
        }
        if (leaving.Thread != null)
        {
            leaving.Thread.Hidden = true;
            leaving.Thread.Retract = 0f;
        }
    }

    void FinishAllLeaving()
    {
        foreach (LeavingItem leaving in _leaving)
            FinishLeaving(leaving);
        _leaving.Clear();
    }

    // ---------------------------------------------------------------- entrance and hanging

    // The camera starts back and glides in while the stock is lowered in on its threads, each item at its own time.
    void BeginEntrance()
    {
        _entranceStart = Time.time;
        System.Array.Clear(_cardThreadWasLit, 0, _cardThreadWasLit.Length);
        System.Array.Clear(_trinketThreadWasLit, 0, _trinketThreadWasLit.Length);
        if (ShopCamera != null)
            ShopCamera.transform.localPosition = _cameraRestLocal + ShopCamera.transform.localRotation * Vector3.back * CameraPullback;
        ForEachThread((thread, index) => thread.Lift = DropHeight);
        UpdateHangingItems();
    }

    void EndEntrance()
    {
        _entranceStart = -1f;
        if (ShopCamera != null)
            ShopCamera.transform.localPosition = _cameraRestLocal;
        ForEachThread((thread, index) => thread.Lift = 0f);
    }

    void UpdateEntrance()
    {
        if (_entranceStart < 0f)
            return;

        float t = Time.time - _entranceStart - EntranceDelay;
        float glide = CameraGlideDuration > 0f ? Mathf.Clamp01(t / CameraGlideDuration) : 1f;
        float eased = 1f - Mathf.Pow(1f - glide, 3f);
        if (ShopCamera != null)
            ShopCamera.transform.localPosition = _cameraRestLocal + ShopCamera.transform.localRotation * Vector3.back * (CameraPullback * (1f - eased));

        bool settled = glide >= 1f;
        ForEachThread((thread, index) =>
        {
            float delay = DropStagger * Mathf.Repeat(index * 0.618f + 0.1f, 1f);
            float p = DropDuration > 0f ? Mathf.Clamp01((t - delay) / DropDuration) : 1f;
            thread.Lift = DropHeight * (1f - EaseOutBack(p, DropSettle));
            if (p < 1f) settled = false;
        });

        if (settled)
            _entranceStart = -1f;
    }

    static float EaseOutBack(float x, float overshoot)
    {
        float c3 = overshoot + 1f;
        float u = x - 1f;
        return 1f + c3 * u * u * u + overshoot * u * u;
    }

    void ForEachThread(System.Action<HangingString, int> action)
    {
        for (int i = 0; i < CardStrings.Length; i++)
            if (CardStrings[i] != null) action(CardStrings[i], i);
        for (int i = 0; i < TrinketStrings.Length; i++)
            if (TrinketStrings[i] != null) action(TrinketStrings[i], CardStrings.Length + i);
    }

    // Every item on display hangs from its thread's end, which sways and is lowered in on entry.
    void UpdateHangingItems()
    {
        for (int i = 0; i < _cardViews.Count; i++)
        {
            ViewCard viewCard = _cardViews[i];
            if (viewCard == null || !_cardViewToSlot.TryGetValue(viewCard, out int slot))
                continue;
            if (!TryGetCardSlotPose(slot, out ShopCardSlotPose pose) || pose.RowParent == null)
                continue;
            Vector3 offset = slot < CardStrings.Length && CardStrings[slot] != null ? CardStrings[slot].HangOffset() : Vector3.zero;
            viewCard.transform.position = pose.RowParent.TransformPoint(pose.LocalPosition) + offset;
        }

        for (int i = 0; i < _trinketSlots.Length && i < _trinketRestLocal.Length; i++)
        {
            ViewBuff viewBuff = _trinketSlots[i];
            if (viewBuff == null || _soldTrinketSlots.Contains(i) || i >= _shopTrinkets.Count)
                continue;
            Transform parent = viewBuff.transform.parent;
            Vector3 rest = parent != null ? parent.TransformPoint(_trinketRestLocal[i]) : _trinketRestLocal[i];
            Vector3 offset = i < TrinketStrings.Length && TrinketStrings[i] != null ? TrinketStrings[i].HangOffset() : Vector3.zero;
            viewBuff.transform.position = rest + offset;
        }
    }

    // A thread that lights up under the cursor is plucked: a soft harp note, its pitch rising left to right across
    // the loom; a trinket's pair plucks two neighbouring notes.
    void PluckIfNewlyLit(HangingString thread, bool lit, ref bool wasLit)
    {
        if (lit && !wasLit && thread != null && ShopCamera != null && View.Instance != null && View.Instance.AudioHandler != null)
        {
            float x = ShopCamera.WorldToViewportPoint(thread.transform.position).x;
            View.Instance.AudioHandler.PlayThreadPluck(Mathf.InverseLerp(0.08f, 0.78f, x), thread.Count);
        }
        wasLit = lit;
    }

    static void ResetThread(HangingString thread, bool stocked)
    {
        if (thread == null)
            return;
        thread.Hidden = !stocked;
        thread.Retract = 0f;
        thread.Lit = false;
    }

    void ClearDisplayedStock()
    {
        FinishAllLeaving();
        foreach (ViewCard viewCard in _cardViews)
            ReleaseViewCard(viewCard);
        _cardViews.Clear();
        _cardViewToSlot.Clear();

        if (_trinketSlots == null) return;
        foreach (ViewBuff viewBuff in _trinketSlots)
        {
            if (viewBuff == null) continue;
            viewBuff.SetOnClick(null);
            viewBuff.SetVisible(false);
            // viewBuff.SetSummaryForced(false);
        }
    }

    void ReleaseViewCard(ViewCard viewCard)
    {
        if (viewCard == null) return;
        viewCard.SetHighlight(false);
        if (viewCard.CardCollider != null) viewCard.CardCollider.enabled = false;
        View.Instance.ReleaseCard(viewCard);
    }

    void CacheSlotsFromEditorMarkers()
    {
        int slot = 0;
        CacheRowSlotPoses(CardRow1, ref slot);
        CacheRowSlotPoses(CardRow2, ref slot);

        if (TrinketContainer != null)
        {
            ViewBuff[] buffs = TrinketContainer.GetComponentsInChildren<ViewBuff>(true);
            for (int i = 0; i < TrinketSlotCount && i < buffs.Length; i++)
                _trinketSlots[i] = buffs[i];
        }
    }

    void CacheRowSlotPoses(Transform row, ref int slotIndex)
    {
        if (row == null)
            return;

        int childCount = row.childCount;
        var placeholders = new Transform[Mathf.Min(childCount, CardSlotCount - slotIndex)];
        for (int i = 0; i < placeholders.Length; i++)
            placeholders[i] = row.GetChild(i);

        for (int i = 0; i < placeholders.Length; i++)
        {
            Transform placeholder = placeholders[i];
            _cardSlotPoses[slotIndex] = new ShopCardSlotPose
            {
                RowParent = row,
                LocalPosition = placeholder.localPosition,
                LocalRotation = placeholder.localRotation,
                LocalScale = placeholder.localScale,
            };
            slotIndex++;
            Destroy(placeholder.gameObject);
        }
    }

    bool TryGetCardSlotPose(int slotIndex, out ShopCardSlotPose pose)
    {
        if (slotIndex < 0 || slotIndex >= _cardSlotPoses.Length || _cardSlotPoses[slotIndex].RowParent == null)
        {
            pose = default;
            return false;
        }

        pose = _cardSlotPoses[slotIndex];
        return true;
    }

    void SetShopAreaActive(bool active)
    {
        gameObject.SetActive(active);
    }

    void SetShopCameraActive(bool active)
    {
        if (ShopCamera == null) return;

        ShopCamera.gameObject.SetActive(active);
        ShopCamera.enabled = active;
    }

    void UpdateShopHoverHighlights()
    {
        if (Controller.Instance == null)
            return;

        ViewCard hoveredCard = GetHoveredShopCard();
        bool canAffordCard = CanAfford(CardCost);

        for (int i = 0; i < _cardViews.Count; i++)
        {
            ViewCard viewCard = _cardViews[i];
            bool highlight = viewCard == hoveredCard && canAffordCard;
            viewCard.SetHighlight(highlight, HighlightState.Choice);
            if (_cardViewToSlot.TryGetValue(viewCard, out int cardSlot) && cardSlot < CardStrings.Length && CardStrings[cardSlot] != null)
            {
                CardStrings[cardSlot].Lit = highlight;
                PluckIfNewlyLit(CardStrings[cardSlot], highlight, ref _cardThreadWasLit[cardSlot]);
            }
        }

        ViewBuff hoveredTrinket = GetHoveredTrinket();
        bool canAffordTrinket = CanAfford(TrinketCost);

        for (int i = 0; i < _trinketSlots.Length; i++)
        {
            ViewBuff viewBuff = _trinketSlots[i];
            if (viewBuff == null || !viewBuff.gameObject.activeInHierarchy)
                continue;

            if (_soldTrinketSlots.Contains(i))
            {
                viewBuff.SetHighlight(false);
                continue;
            }

            bool lit = viewBuff == hoveredTrinket && canAffordTrinket;
            viewBuff.SetHighlight(lit);
            if (i < TrinketStrings.Length && TrinketStrings[i] != null)
            {
                TrinketStrings[i].Lit = lit;
                PluckIfNewlyLit(TrinketStrings[i], lit, ref _trinketThreadWasLit[i]);
            }
        }

        int hoverHighlightCost = 0;
        if (hoveredCard != null && canAffordCard)
            hoverHighlightCost = CardCost;
        else if (hoveredTrinket != null && canAffordTrinket)
            hoverHighlightCost = TrinketCost;

        RefreshPlayerLyre(hoverHighlightCost);
    }

    public void RefreshHeartstrings()
    {
        RefreshPlayerLyre();
        ShopScreenHandler?.RefreshHeartstringsDisplay();
    }

    void RefreshPlayerLyre(int highlightedCount = 0)
    {
        if (PlayerLyre == null || Controller.Instance == null)
            return;

        PlayerLyre.SetHeartstrings(Controller.Instance.RunHeartStrings, highlightedCount);
    }

    // Not enough heartstrings: the item swings on its thread and a low, short string answers.
    void Refuse(HangingString thread)
    {
        if (thread != null) thread.Jolt();
        if (View.Instance != null && View.Instance.AudioHandler != null)
            View.Instance.AudioHandler.PlayCannotAfford();
    }

    void PlayPurchaseStrum()
    {
        if (View.Instance == null || View.Instance.AudioHandler == null)
            return;

        View.Instance.AudioHandler.PlayHeartstringStrum();
    }

    ViewCard GetHoveredShopCard()
    {
        if (MenuSelectionHandler.Instance == null || !MenuSelectionHandler.Instance.IsActive)
            return null;

        ViewCard hoveredCard = CardViewRaycastTarget.ResolveViewCard(MenuSelectionHandler.Instance.CurrentHover);
        if (hoveredCard == null || !_cardViewToSlot.ContainsKey(hoveredCard))
            return null;

        if (_cardViewToSlot.TryGetValue(hoveredCard, out int slot) && _soldCardSlots.Contains(slot))
            return null;

        return hoveredCard;
    }

    ViewBuff GetHoveredTrinket()
    {
        if (!HoverGate.CanHoverWorld)
            return null;

        Camera camera = ShopCamera;
        if (camera == null && MenuSelectionHandler.Instance != null)
            camera = MenuSelectionHandler.Instance.GetSelectionCamera();
        if (camera == null)
            return null;

        Ray ray = camera.ScreenPointToRay(PointerInput.Position);
        if (!Physics.Raycast(ray, out RaycastHit hit, 1000f))
            return null;

        ViewBuff viewBuff = hit.collider.GetComponentInParent<ViewBuff>();
        if (viewBuff == null)
            return null;

        for (int i = 0; i < _trinketSlots.Length; i++)
        {
            if (_trinketSlots[i] != viewBuff || _soldTrinketSlots.Contains(i))
                continue;

            return viewBuff;
        }

        return null;
    }

    bool CanAfford(int cost)
    {
        return Controller.Instance != null && Controller.Instance.RunHeartStrings >= cost;
    }
}
