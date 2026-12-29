using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum PopupPosition
{
    Above,
    Below,
    Left,
    Right,
}

public class PopupScreenHandler : MonoBehaviour
{
    public static PopupScreenHandler Instance { get; private set; }

    const string TextPopupResourcePath = "Prefabs/Popups/TextPopup";
    const string RitualPopupResourcePath = "Prefabs/Popups/RitualPopup";
    const string ImagePopupResourcePath = "Prefabs/Popups/PopupImage";
    const string KeywordReminderResourcePath = "Prefabs/Popups/KeywordReminder";
    const float KeywordReminderGap = 8f;
    const float KeywordReminderPopupGap = 16f / 5f;
    const string PopupRenderTextureOnePath = "RenderTextures/Popup1";
    const string PopupRenderTextureTwoPath = "RenderTextures/Popup2";

    [Tooltip("Parent for instantiated text popups. Defaults to this object's RectTransform.")]
    public RectTransform PopupContainer;

    [Tooltip("Optional template in the scene. If unset, loads from Resources or finds a child TextPopup.")]
    public TextPopup TextPopupTemplate;
    [Tooltip("Optional template in the scene for image popups. If unset, loads from Resources.")]
    public RectTransform PopupImageTemplate;

    public float ScreenMargin = 24f;
    public float TargetGap = 16f;

    [Tooltip("Used when ShowTextPopup is called without an explicit position.")]
    public PopupPosition DefaultPosition = PopupPosition.Above;

    [Tooltip("In combat, a hovered follower's card popup is pinned to the top right corner of the screen (over the status and map buttons), with its keyword reminders to its left and the card it names below it. Off: the popup sits beside the follower.")]
    public bool CombatFollowerPopupsInCorner = true;
    [Tooltip("Gap (canvas units) between that corner popup and the screen's edges. Small enough that the card hides the Status and Map buttons whole.")]
    public float CornerMargin = 8f;

    TextPopup _activePopup;
    Transform _hoverAnchor;
    RitualPopup _activeRitualPopup;
    Transform _ritualHoverAnchor;
    readonly List<Card> _ritualReferenceCards = new List<Card>();
    readonly PopupGroupLayout _ritualGroup = new PopupGroupLayout();
    readonly PopupGroupLayout _followerGroup = new PopupGroupLayout();
    readonly List<Rect> _groupObstacles = new List<Rect>();
    readonly PopupCardUnit _cardUnitOne = new PopupCardUnit();
    readonly PopupCardUnit _cardUnitTwo = new PopupCardUnit();
    Transform _ritualReferenceAnchor;
    int _ritualReferenceKey;
    readonly List<Card> _followerReferenceCards = new List<Card>();
    Transform _followerReferenceAnchor;
    PopupSlot _followerReferenceSlot = PopupSlot.Two;
    int _followerReferenceKey;
    RectTransform _imagePopupOne;
    RectTransform _imagePopupTwo;
    RawImage _imageRawOne;
    RawImage _imageRawTwo;
    Transform _imageAnchorOne;
    Transform _imageAnchorTwo;
    RenderTexture _popupTextureOne;
    RenderTexture _popupTextureTwo;
    readonly List<KeywordReminderPopup> _keywordRemindersOne = new List<KeywordReminderPopup>();
    readonly List<KeywordReminderPopup> _keywordRemindersTwo = new List<KeywordReminderPopup>();
    readonly List<string> _reminderTextBuffer = new List<string>();
    KeywordReminderSource _keywordSourceOne;
    KeywordReminderSource _keywordSourceTwo;
    Transform _textKeywordAnchor;
    PopupSlot _textKeywordSlot = PopupSlot.One;
    Transform _handAnchorOne;
    Transform _handAnchorTwo;
    Screen _popupScreen;
    bool _hiddenByCover;
    readonly List<Transform> _anchorBuffer = new List<Transform>();

    enum KeywordReminderSource
    {
        None,
        ImagePopup,
        Hand,
        Text,
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;

        if (PopupContainer == null)
            PopupContainer = transform as RectTransform;

        if (TextPopupTemplate == null)
            TextPopupTemplate = GetComponentInChildren<TextPopup>(true);

        if (TextPopupTemplate != null)
            TextPopupTemplate.gameObject.SetActive(false);

        if (PopupImageTemplate != null)
            PopupImageTemplate.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        // Hover uses physics raycasts, which nothing on screen blocks, and this layer draws above most
        // screens. HoverGate decides whether what each popup hangs from may be hovered right now.
        DropPopupsOnLostAnchors();

        if (HoverGate.ScreenChanging)
        {
            // The screen is being swapped out: whatever was hovered is going away. Drop the popups for good.
            HideAllPopups();
            SetHiddenByCover(false);
            return;
        }

        // Covered by something that will go away again (a deck viewer, the pause menu, the fight-intro
        // darkness, UI under the pointer): keep the popups but don't draw them, so they come back if the
        // pointer is still on their target when the cover goes.
        SetHiddenByCover(!AllPopupAnchorsHoverable());
    }

    /// <summary>True while popups are held back because their target is covered (see <see cref="HoverGate"/>).</summary>
    public bool IsHiddenByCover => _hiddenByCover;

    void SetHiddenByCover(bool hidden)
    {
        if (_hiddenByCover == hidden)
            return;

        _hiddenByCover = hidden;
        if (_popupScreen == null)
            _popupScreen = GetComponent<Screen>();
        if (_popupScreen != null)
            _popupScreen.SetSuppressed(hidden, instant: true);
    }

    bool AllPopupAnchorsHoverable()
    {
        CollectPopupAnchors(_anchorBuffer);
        for (int i = 0; i < _anchorBuffer.Count; i++)
        {
            if (!HoverGate.AllowsPopupFor(_anchorBuffer[i]))
                return false;
        }
        return true;
    }

    /// <summary>The targets of every popup showing now.</summary>
    void CollectPopupAnchors(List<Transform> anchors)
    {
        anchors.Clear();
        if (_activePopup != null && _activePopup.gameObject.activeSelf)
            AddAnchor(anchors, _hoverAnchor);
        if (_activeRitualPopup != null && _activeRitualPopup.gameObject.activeSelf)
            AddAnchor(anchors, _ritualHoverAnchor);
        if (_imagePopupOne != null && _imagePopupOne.gameObject.activeSelf)
            AddAnchor(anchors, _imageAnchorOne);
        if (_imagePopupTwo != null && _imagePopupTwo.gameObject.activeSelf)
            AddAnchor(anchors, _imageAnchorTwo);
        AddAnchor(anchors, _followerReferenceAnchor);
        AddAnchor(anchors, _textKeywordAnchor);
        if (GetKeywordSource(PopupSlot.One) == KeywordReminderSource.Hand)
            AddAnchor(anchors, _handAnchorOne);
        if (GetKeywordSource(PopupSlot.Two) == KeywordReminderSource.Hand)
            AddAnchor(anchors, _handAnchorTwo);
    }

    static void AddAnchor(List<Transform> anchors, Transform anchor)
    {
        if (anchor != null && !anchors.Contains(anchor))
            anchors.Add(anchor);
    }

    static bool IsLost(Transform anchor) => anchor is not null && (anchor == null || !anchor.gameObject.activeInHierarchy);

    /// <summary>
    /// A popup whose target was destroyed or switched off (a shop closing, a card leaving play) has nothing to
    /// hover any more. Callers usually hide these themselves; this catches the ones that can't.
    /// </summary>
    void DropPopupsOnLostAnchors()
    {
        if (IsLost(_hoverAnchor))
            HideTextPopup();
        if (IsLost(_ritualHoverAnchor))
            HideRitualHoverPopup();
        if (IsLost(_followerReferenceAnchor))
        {
            _followerReferenceAnchor = null;
            _followerReferenceKey = 0;
            HideImagePopup(_followerReferenceSlot);
        }
        if (IsLost(_imageAnchorOne))
            HideImagePopup(PopupSlot.One);
        if (IsLost(_imageAnchorTwo))
            HideImagePopup(PopupSlot.Two);
        if (IsLost(_textKeywordAnchor))
            HideTextKeywordReminders();
        if (IsLost(_handAnchorOne))
            HideHandKeywordReminders(PopupSlot.One);
        if (IsLost(_handAnchorTwo))
            HideHandKeywordReminders(PopupSlot.Two);
    }

    /// <summary>Hides every hover popup.</summary>
    public void HideAllPopups()
    {
        HideTextPopup();
        HideRitualHoverPopup();

        if (_followerReferenceAnchor is not null)
        {
            _followerReferenceAnchor = null;
            _followerReferenceKey = 0;
            HideImagePopup(_followerReferenceSlot);
        }

        HideImagePopup(PopupSlot.One);
        HideImagePopup(PopupSlot.Two);
        HideHandKeywordReminders(PopupSlot.One);
        HideHandKeywordReminders(PopupSlot.Two);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Shows a text popup near <paramref name="anchor"/>, kept on-screen and offset so it does not cover the anchor.</summary>
    public void ShowTextPopup(string text, Transform anchor, Camera worldCamera = null)
    {
        ShowTextPopup(text, anchor, DefaultPosition, worldCamera);
    }

    /// <summary>Shows a text popup on the given side of <paramref name="anchor"/>, with fallbacks if it does not fit on screen.</summary>
    /// <param name="size">The popup's size in canvas units, when the authored square doesn't suit the text.</param>
    /// <param name="showKeywordReminders">Also show reminder popups for keywords named in <paramref name="text"/>, beside this popup.</param>
    public void ShowTextPopup(string text, Transform anchor, PopupPosition position, Camera worldCamera = null, bool showKeywordReminders = false, Vector2? size = null)
    {
        if (HoverGate.ScreenChanging || string.IsNullOrEmpty(text) || anchor == null)
            return;

        _hoverAnchor = anchor;

        TextPopup popup = GetOrCreatePopup();
        if (popup == null)
            return;

        popup.SetSize(size);
        popup.SetText(text);
        popup.gameObject.SetActive(true);
        popup.SetRaycastTargets(false);

        PositionNearTarget(popup.RectTransform, anchor, position, worldCamera);

        if (showKeywordReminders)
            ShowTextKeywordReminders(text, anchor, worldCamera);
        else
            HideTextKeywordReminders();
    }

    /// <summary>Hides the hover popup only if it was shown for <paramref name="anchor"/>.</summary>
    public void HideTextPopup(Transform anchor)
    {
        if (_activePopup == null || _hoverAnchor != anchor)
            return;

        HideTextPopup();
    }

    public void HideTextPopup()
    {
        _hoverAnchor = null;
        HideTextKeywordReminders();

        if (_activePopup != null)
            _activePopup.gameObject.SetActive(false);
    }

    /// <summary>Shows the ritual summary popup on the given side of <paramref name="anchor"/>.</summary>
    public void ShowRitualHoverPopup(Ritual ritual, Transform anchor, PopupPosition position, Camera worldCamera = null)
    {
        if (HoverGate.ScreenChanging || ritual == null || anchor == null)
            return;

        if (_ritualHoverAnchor != null && _ritualHoverAnchor != anchor)
            HideRitualReferenceCards(_ritualHoverAnchor);

        _ritualHoverAnchor = anchor;

        RitualPopup popup = GetOrCreateRitualPopup();
        if (popup == null)
            return;

        popup.SetRitual(ritual);
        popup.gameObject.SetActive(true);
        popup.SetRaycastTargets(false);

        PositionNearTarget(popup.RectTransform, anchor, position, worldCamera);
        ShowRitualReferenceCards(ritual, anchor, position, worldCamera);

        // Keywords its altar text names (Sprint, draws blood), beside the summary. A ritual that previews
        // cards keeps the space beyond the summary for them and their own reminders.
        if (_ritualReferenceAnchor == anchor)
            HideTextKeywordReminders(anchor);
        else
            ShowTextKeywordReminders(ritual.Description, anchor, worldCamera, popup.RectTransform);
    }

    /// <summary>Hides the ritual summary popup only if it was shown for <paramref name="anchor"/>.</summary>
    public void HideRitualHoverPopup(Transform anchor)
    {
        if (anchor == null)
            return;

        // Another altar may already have replaced the summary. Still drop cards this one opened.
        if (_activeRitualPopup == null || _ritualHoverAnchor != anchor)
        {
            HideRitualReferenceCards(anchor);
            return;
        }

        HideRitualHoverPopup();
    }

    public void HideRitualHoverPopup()
    {
        Transform anchor = _ritualHoverAnchor;
        _ritualHoverAnchor = null;
        _ritualReferenceAnchor = null;
        _ritualReferenceKey = 0;

        if (_activeRitualPopup != null)
            _activeRitualPopup.gameObject.SetActive(false);

        HideTextKeywordReminders(anchor);
        HideRitualReferenceCards(anchor);
    }

    void ShowRitualReferenceCards(Ritual ritual, Transform anchor, PopupPosition position, Camera worldCamera)
    {
        _ritualReferenceCards.Clear();
        if (ritual != null)
            ritual.CollectReferencedCards(_ritualReferenceCards);

        int count = Mathf.Min(_ritualReferenceCards.Count, 2);
        int key = 17;
        for (int i = 0; i < count; i++)
        {
            Card card = _ritualReferenceCards[i];
            key = key * 31 + (card != null ? card.GetType().GetHashCode() : 0);
        }

        bool reuse = count > 0 && key == _ritualReferenceKey && _ritualReferenceAnchor == anchor;
        _ritualReferenceKey = count > 0 ? key : 0;
        _ritualReferenceAnchor = count > 0 ? anchor : null;

        for (int i = 0; i < 2; i++)
        {
            PopupSlot slot = i == 0 ? PopupSlot.One : PopupSlot.Two;
            if (i >= count || _ritualReferenceCards[i] == null)
            {
                if (GetImageAnchor(slot) == anchor)
                    HideImagePopup(slot);
                continue;
            }

            RectTransform existing = GetImagePopup(slot);
            bool showing = existing != null && existing.gameObject.activeSelf && GetImageAnchor(slot) == anchor;
            if (!reuse || !showing)
                ShowCardPopup(_ritualReferenceCards[i], anchor, PopupPosition.Right, slot, worldCamera);
        }

        if (count == 0)
            return;

        for (int i = 0; i < count; i++)
        {
            Card card = _ritualReferenceCards[i];
            if (card == null)
                continue;

            PopupSlot slot = i == 0 ? PopupSlot.One : PopupSlot.Two;
            SetKeywordSource(slot, KeywordReminderSource.ImagePopup);
            ShowStaticEffectReminders(slot, card, anchor, worldCamera, besidePopup: true);
        }

        LayoutRitualHoverGroup(anchor, position, worldCamera, count);
    }

    /// <summary>
    /// Lays out the summary, its referenced cards and their keyword reminders as one block:
    /// summary next to the altar, cards stacked beyond it, each card's reminders beyond that.
    /// The block flips to whichever side of the altar it fits on as a whole.
    /// </summary>
    void LayoutRitualHoverGroup(Transform anchor, PopupPosition position, Camera worldCamera, int count)
    {
        if (_activeRitualPopup == null)
            return;

        RectTransform summary = _activeRitualPopup.RectTransform;
        LayoutRebuilder.ForceRebuildLayoutImmediate(summary);
        Rect summaryRect = GetRectInContainer(summary);
        Rect altarRect = GetAnchorRectInContainer(anchor, ResolveWorldCamera(worldCamera));
        Rect screenBounds = GetContainerLocalScreenBounds();
        if (summaryRect.width <= 0f || summaryRect.height <= 0f || screenBounds.width <= 0f)
            return;

        // No visible altar to measure: anchor on the point just inside the summary's near edge,
        // so the group still lays out as one block instead of leaving cards stacked.
        if (altarRect.width <= 0f || altarRect.height <= 0f)
            altarRect = new Rect(summaryRect.xMin - TargetGap, summaryRect.center.y, 0f, 0f);

        _ritualGroup.Clear();
        int summaryIndex = _ritualGroup.Add(new Rect(0f, -summaryRect.height * 0.5f, summaryRect.width, summaryRect.height));

        // Cards stack in a column beyond the summary, each with its reminders beyond it.
        int units = 0;
        float cardWidth = 0f;
        float columnHeight = 0f;
        for (int i = 0; i < count; i++)
        {
            PopupSlot slot = i == 0 ? PopupSlot.One : PopupSlot.Two;
            PopupCardUnit unit = GetCardUnit(slot);
            unit.Included = GetImageAnchor(slot) == anchor && TryMeasureCardUnit(slot, unit);
            if (!unit.Included)
                continue;

            cardWidth = Mathf.Max(cardWidth, unit.FaceSize.x);
            columnHeight += unit.Height + (units > 0 ? KeywordReminderPopupGap : 0f);
            units++;
        }

        float cardX = summaryRect.width + KeywordReminderPopupGap;
        float reminderX = cardX + cardWidth + KeywordReminderPopupGap;
        float top = columnHeight * 0.5f;
        for (int i = 0; i < count; i++)
        {
            PopupCardUnit unit = GetCardUnit(i == 0 ? PopupSlot.One : PopupSlot.Two);
            if (!unit.Included)
                continue;

            AddCardUnit(_ritualGroup, unit, cardX, top, reminderX);
            top -= unit.Height + KeywordReminderPopupGap;
        }

        if (!_ritualGroup.Place(altarRect, screenBounds, position, TargetGap))
            return;

        MovePopupToContainerPoint(summary, _ritualGroup.GetPlaced(summaryIndex).center);
        summary.SetAsLastSibling();

        for (int i = 0; i < count; i++)
        {
            PopupCardUnit unit = GetCardUnit(i == 0 ? PopupSlot.One : PopupSlot.Two);
            if (unit.Included)
                ApplyCardUnit(_ritualGroup, unit);
        }
    }

    /// <summary>A popup card plus its keyword reminders, measured for a <see cref="PopupGroupLayout"/>.</summary>
    sealed class PopupCardUnit
    {
        public RectTransform Popup;
        public Vector2 FaceSize;
        // The capture texture has padding around the card: face centre minus popup centre.
        public Vector2 FaceOffset;
        public List<KeywordReminderPopup> Reminders;
        public int ReminderCount;
        public float Height;
        public bool Included;
        public int CardIndex;
        public readonly List<int> ReminderIndices = new List<int>();
    }

    PopupCardUnit GetCardUnit(PopupSlot slot) => slot == PopupSlot.One ? _cardUnitOne : _cardUnitTwo;

    bool TryMeasureCardUnit(PopupSlot slot, PopupCardUnit unit)
    {
        RectTransform popup = GetImagePopup(slot);
        if (popup == null || !popup.gameObject.activeSelf)
            return false;

        LayoutRebuilder.ForceRebuildLayoutImmediate(popup);
        Rect imageRect = GetRectInContainer(popup);
        Rect face = GetVisiblePopupCardRect(slot, popup);
        if (face.width <= 1f || face.height <= 1f)
            face = imageRect;
        if (face.width <= 0f || face.height <= 0f)
            return false;

        unit.Popup = popup;
        unit.FaceSize = face.size;
        unit.FaceOffset = face.center - imageRect.center;
        unit.Reminders = GetKeywordReminders(slot);
        unit.ReminderCount = GetKeywordSource(slot) == KeywordReminderSource.ImagePopup
            ? ActiveReminderCount(unit.Reminders)
            : 0;

        float remindersHeight = 0f;
        for (int r = 0; r < unit.ReminderCount; r++)
            remindersHeight += unit.Reminders[r].RectTransform.rect.height + (r > 0 ? KeywordReminderGap : 0f);

        unit.Height = Mathf.Max(face.height, remindersHeight);
        return true;
    }

    // Card face with its top edge at top; reminders stacked from the same top edge at reminderX.
    static void AddCardUnit(PopupGroupLayout group, PopupCardUnit unit, float cardX, float top, float reminderX)
    {
        unit.CardIndex = group.Add(new Rect(cardX, top - unit.FaceSize.y, unit.FaceSize.x, unit.FaceSize.y));

        unit.ReminderIndices.Clear();
        float y = top;
        for (int r = 0; r < unit.ReminderCount; r++)
        {
            Vector2 size = unit.Reminders[r].RectTransform.rect.size;
            unit.ReminderIndices.Add(group.Add(new Rect(reminderX, y - size.y, size.x, size.y)));
            y -= size.y + KeywordReminderGap;
        }
    }

    void ApplyCardUnit(PopupGroupLayout group, PopupCardUnit unit)
    {
        MovePopupToContainerPoint(unit.Popup, group.GetPlaced(unit.CardIndex).center - unit.FaceOffset);
        unit.Popup.SetAsLastSibling();

        for (int r = 0; r < unit.ReminderCount; r++)
        {
            RectTransform rect = unit.Reminders[r].RectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = group.GetPlaced(unit.ReminderIndices[r]).center;
            rect.SetAsLastSibling();
        }
    }

    void HideRitualReferenceCards(Transform anchor)
    {
        if (anchor == null)
            return;

        if (GetImageAnchor(PopupSlot.One) == anchor)
            HideImagePopup(PopupSlot.One);
        if (GetImageAnchor(PopupSlot.Two) == anchor)
            HideImagePopup(PopupSlot.Two);
    }

    void PlaceReminderStack(List<KeywordReminderPopup> reminders, int count, float centerX, float edgeY, bool upward)
    {
        float cursor = edgeY;
        for (int i = 0; i < count; i++)
        {
            RectTransform rect = reminders[i].RectTransform;
            float height = rect.rect.height;
            float centerY = upward ? cursor + height * 0.5f : cursor - height * 0.5f;

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(centerX, centerY);

            float step = height + KeywordReminderGap;
            cursor = upward ? cursor + step : cursor - step;
        }
    }

    float RitualReminderScore(List<KeywordReminderPopup> reminders, int count, Rect cardRect, Rect ritualRect, Rect siblingRect, Rect screenBounds)
    {
        return OffScreenAmount(reminders, count, screenBounds) * 100000f
            + ReminderOverlap(reminders, count, ritualRect) * 100000f
            + ReminderOverlap(reminders, count, cardRect) * 10000f
            + ReminderOverlap(reminders, count, siblingRect) * 10000f;
    }

    void ClampRemindersIntoBounds(List<KeywordReminderPopup> reminders, int count, Rect bounds, Rect cardRect, Rect ritualRect, Rect siblingRect)
    {
        if (bounds.width <= 0f || bounds.height <= 0f)
            return;

        GetReminderUnion(reminders, count, out float xMin, out float xMax, out float yMin, out float yMax);
        if (xMin == float.MaxValue)
            return;

        float shiftY = 0f;
        if (yMin < bounds.yMin)
            shiftY += bounds.yMin - yMin;
        if (yMax + shiftY > bounds.yMax)
            shiftY += bounds.yMax - (yMax + shiftY);
        shiftY = LimitReminderShift(xMin, xMax, yMin, yMax, cardRect, shiftY, vertical: true);
        shiftY = LimitReminderShift(xMin, xMax, yMin, yMax, ritualRect, shiftY, vertical: true);
        shiftY = LimitReminderShift(xMin, xMax, yMin, yMax, siblingRect, shiftY, vertical: true);
        ShiftReminders(reminders, count, 0f, shiftY);

        GetReminderUnion(reminders, count, out xMin, out xMax, out yMin, out yMax);
        float shiftX = 0f;
        if (xMin < bounds.xMin)
            shiftX += bounds.xMin - xMin;
        if (xMax + shiftX > bounds.xMax)
            shiftX += bounds.xMax - (xMax + shiftX);
        shiftX = LimitReminderShift(xMin, xMax, yMin, yMax, cardRect, shiftX, vertical: false);
        shiftX = LimitReminderShift(xMin, xMax, yMin, yMax, ritualRect, shiftX, vertical: false);
        shiftX = LimitReminderShift(xMin, xMax, yMin, yMax, siblingRect, shiftX, vertical: false);
        ShiftReminders(reminders, count, shiftX, 0f);
    }

    static void ShiftReminders(List<KeywordReminderPopup> reminders, int count, float shiftX, float shiftY)
    {
        if (shiftX == 0f && shiftY == 0f)
            return;

        for (int i = 0; i < count; i++)
        {
            Vector2 position = reminders[i].RectTransform.anchoredPosition;
            position.x += shiftX;
            position.y += shiftY;
            reminders[i].RectTransform.anchoredPosition = position;
        }
    }

    static Vector2[] CopyReminderPositions(List<KeywordReminderPopup> reminders, int count)
    {
        Vector2[] positions = new Vector2[count];
        for (int i = 0; i < count; i++)
            positions[i] = reminders[i].RectTransform.anchoredPosition;
        return positions;
    }

    static void ApplyReminderPositions(List<KeywordReminderPopup> reminders, int count, Vector2[] positions)
    {
        for (int i = 0; i < count; i++)
            reminders[i].RectTransform.anchoredPosition = positions[i];
    }

    static float OffScreenAmount(Rect rect, Rect bounds)
    {
        if (bounds.width <= 0f || bounds.height <= 0f)
            return 0f;

        float amount = 0f;
        if (rect.xMin < bounds.xMin)
            amount += bounds.xMin - rect.xMin;
        if (rect.xMax > bounds.xMax)
            amount += rect.xMax - bounds.xMax;
        if (rect.yMin < bounds.yMin)
            amount += bounds.yMin - rect.yMin;
        if (rect.yMax > bounds.yMax)
            amount += rect.yMax - bounds.yMax;
        return amount;
    }

    void MovePopupToContainerPoint(RectTransform popup, Vector2 containerCenter)
    {
        Rect current = GetRectInContainer(popup);
        if (current.width <= 0f || current.height <= 0f)
        {
            popup.anchoredPosition = containerCenter;
            return;
        }

        Vector2 delta = containerCenter - current.center;
        popup.anchoredPosition += delta;
    }

    public void ShowCardPopup(Card card, Transform anchor, PopupPosition position, PopupSlot slot = PopupSlot.One, Camera worldCamera = null, float lowerByWorld = 0f, float sideGapWorld = 0f, string reminderText = null)
    {
        if (HoverGate.ScreenChanging || card == null || anchor == null || PopupHandler.Instance == null)
            return;

        PopupHandler.ShowCard(slot, card);
        ShowImagePopup(slot, anchor, position, worldCamera, lowerByWorld, sideGapWorld);

        // Followers always own their reminder slot (it refreshes as their keywords change); a spell only when
        // its text names a keyword or the caller adds a reminder.
        StaticEffectReminders.Collect(card, _reminderTextBuffer);
        if (!string.IsNullOrEmpty(reminderText))
            _reminderTextBuffer.Add(reminderText);

        if (card is Follower || _reminderTextBuffer.Count > 0)
        {
            SetKeywordSource(slot, KeywordReminderSource.ImagePopup);
            PresentReminderBuffer(slot, anchor, worldCamera, besidePopup: true);
        }
        else if (GetKeywordSource(slot) == KeywordReminderSource.ImagePopup)
        {
            HideStaticEffectReminders(slot);
            SetKeywordSource(slot, KeywordReminderSource.None);
        }
    }

    public void ShowRitualPopup(Ritual ritual, Transform anchor, PopupPosition position, PopupSlot slot = PopupSlot.One, Camera worldCamera = null)
    {
        if (HoverGate.ScreenChanging || ritual == null || anchor == null || PopupHandler.Instance == null)
            return;

        PopupHandler.ShowRitual(slot, ritual);
        ShowImagePopup(slot, anchor, position, worldCamera);
    }

    public void ShowTrinketPopup(Trinket trinket, Transform anchor, PopupPosition position, PopupSlot slot = PopupSlot.One, Camera worldCamera = null)
    {
        if (HoverGate.ScreenChanging || trinket == null || anchor == null || PopupHandler.Instance == null)
            return;

        PopupHandler.ShowTrinket(slot, trinket);
        ShowImagePopup(slot, anchor, position, worldCamera);

        string description = trinket.Description;
        PlayerEffectDescriptionData descriptionData = trinket.GetDescriptionData();
        if (descriptionData != null && !string.IsNullOrEmpty(descriptionData.Description))
            description = descriptionData.Description;

        ShowDescribedKeywordReminders(slot, description, anchor, worldCamera);
    }

    public void ShowBuffPopup(StaticPlayerEffect buff, Transform anchor, PopupPosition position, PopupSlot slot = PopupSlot.One, int amount = 1, Camera worldCamera = null)
    {
        if (HoverGate.ScreenChanging || buff == null || anchor == null || PopupHandler.Instance == null)
            return;

        PopupHandler.ShowBuff(slot, buff, amount);
        ShowImagePopup(slot, anchor, position, worldCamera);
    }

    public void ShowHeartstringPopup(Transform anchor, PopupPosition position, PopupSlot slot = PopupSlot.One, Camera worldCamera = null)
    {
        if (HoverGate.ScreenChanging || anchor == null || PopupHandler.Instance == null)
            return;

        PopupHandler.ShowHeartstring(slot);
        ShowImagePopup(slot, anchor, position, worldCamera);
    }

    public void HideImagePopup(PopupSlot slot)
    {
        SetImageAnchor(slot, null);
        RectTransform popup = GetImagePopup(slot);
        if (popup != null)
            popup.gameObject.SetActive(false);

        PopupHandler.Clear(slot);
        KeywordReminderSource source = GetKeywordSource(slot);
        if (source != KeywordReminderSource.Hand && source != KeywordReminderSource.Text)
        {
            HideStaticEffectReminders(slot);
            SetKeywordSource(slot, KeywordReminderSource.None);
        }
    }

    /// <summary>Keyword reminders beside a card raised in the hand or hovered in a menu (a spell's from its text).</summary>
    public void ShowHandKeywordReminders(Card card, Transform anchor, PopupSlot slot, Camera worldCamera = null)
    {
        if (HoverGate.ScreenChanging || card == null || anchor == null)
            return;

        SetKeywordSource(slot, KeywordReminderSource.Hand);
        SetHandAnchor(slot, anchor);
        ShowStaticEffectReminders(slot, card, anchor, worldCamera, besidePopup: false);
    }

    void SetHandAnchor(PopupSlot slot, Transform anchor)
    {
        if (slot == PopupSlot.One)
            _handAnchorOne = anchor;
        else
            _handAnchorTwo = anchor;
    }

    public void HideHandKeywordReminders(PopupSlot slot)
    {
        SetHandAnchor(slot, null);
        if (GetKeywordSource(slot) != KeywordReminderSource.Hand)
            return;

        HideStaticEffectReminders(slot);
        SetKeywordSource(slot, KeywordReminderSource.None);
    }

    public Transform FollowerReferenceAnchor => _followerReferenceAnchor;

    /// <summary>
    /// Shows the card a hovered follower names, in the popup slot that is not already showing that follower.
    /// Placed outside the follower and its keyword reminders.
    /// </summary>
    public void ShowFollowerReferencedCard(Follower follower, Transform anchor, PopupSlot primarySlot, Camera worldCamera = null)
    {
        if (!TryShowFollowerReferencePopup(follower, anchor, primarySlot, worldCamera, out PopupSlot referenceSlot))
            return;

        worldCamera = ResolveWorldCamera(worldCamera);
        Rect anchorRect = GetAnchorRectInContainer(anchor, worldCamera);
        RectTransform primaryPopup = GetImagePopup(primarySlot);
        bool primaryPopupShown = primaryPopup != null
            && primaryPopup.gameObject.activeSelf
            && GetImageAnchor(primarySlot) == anchor;
        Rect host = primaryPopupShown ? GetRectInContainer(primaryPopup) : anchorRect;
        Rect alignTo = host;
        if (primaryPopupShown)
        {
            Rect visible = GetVisiblePopupCardRect(primarySlot, primaryPopup);
            if (visible.width > 1f && visible.height > 1f)
                alignTo = visible;
        }

        Rect sourceReminders = GetActiveReminderBounds(primarySlot);
        Rect blocked = UnionRect(UnionRect(host, anchorRect), sourceReminders);
        if (blocked.width <= 0f || blocked.height <= 0f)
            blocked = host.width > 0f ? host : anchorRect;

        bool preferRight = true;
        if (anchorRect.width > 0f && host.width > 0f && Mathf.Abs(host.center.x - anchorRect.center.x) > 1f)
            preferRight = host.center.x >= anchorRect.center.x;
        else
        {
            Rect screenBounds = GetContainerLocalScreenBounds();
            if (screenBounds.width > 0f && host.width > 0f)
                preferRight = screenBounds.xMax - host.xMax >= host.xMin - screenBounds.xMin;
        }

        LayoutFollowerReferenceGroup(referenceSlot, primarySlot, blocked, alignTo, preferRight, host, anchorRect, sourceReminders);
    }

    /// <summary>
    /// A follower hovered on the combat board. With <see cref="CombatFollowerPopupsInCorner"/> its popup is pinned
    /// to the top right corner of the screen (keyword reminders to the card's left, the card it names below it);
    /// otherwise it sits beside the follower, <paramref name="lowerByWorld"/> down and <paramref name="sideGapWorld"/> out.
    /// </summary>
    public void ShowCombatFollowerPopup(Follower follower, Transform anchor, PopupSlot slot, float lowerByWorld = 0f, float sideGapWorld = 0f)
    {
        if (!CombatFollowerPopupsInCorner)
        {
            ShowCardPopup(follower, anchor, PopupPosition.Right, slot, null, lowerByWorld, sideGapWorld);
            ShowFollowerReferencedCard(follower, anchor, slot);
            return;
        }

        ShowCornerCardPopup(follower, anchor, slot);
    }

    /// <summary>
    /// A card enlarged in the top right corner of the screen, its keyword reminders to its left and the card it names
    /// (followers) below it: a follower hovered in combat, or an offered card on the card reward screen.
    /// </summary>
    public void ShowCornerCardPopup(Card card, Transform anchor, PopupSlot slot, Camera worldCamera = null)
    {
        ShowCardPopup(card, anchor, PopupPosition.Right, slot, worldCamera);
        bool hasReference = TryShowFollowerReferencePopup(card as Follower, anchor, slot, worldCamera, out PopupSlot referenceSlot);
        if (GetImageAnchor(slot) == anchor)
            LayoutCornerColumn(slot, hasReference ? referenceSlot : (PopupSlot?)null, anchor, worldCamera);
    }

    /// <summary>
    /// Pins a card popup to the top right corner of the screen with its keyword reminders stacked to its left,
    /// and the card it names (if any) below it, with that card's reminders to its left too.
    /// </summary>
    void LayoutCornerColumn(PopupSlot slot, PopupSlot? referenceSlot, Transform anchor, Camera worldCamera)
    {
        Rect screenBounds = GetContainerLocalScreenBounds();
        PopupCardUnit main = GetCardUnit(slot);
        if (screenBounds.width <= 0f || !TryMeasureCardUnit(slot, main))
            return;

        // The reminders reach over the right end of the rows; they must not hide the follower being hovered.
        Rect hovered = GetAnchorRectInContainer(anchor, ResolveWorldCamera(worldCamera));
        Vector2 corner = ScreenPointToContainerLocal(new Vector2(UnityEngine.Screen.width, UnityEngine.Screen.height)) - Vector2.one * CornerMargin;
        float faceBottom = PlaceCornerUnit(main, corner.x, corner.y, screenBounds.yMax, hovered, screenBounds.xMin, out float remindersBottom);

        if (referenceSlot.HasValue)
        {
            PopupCardUnit reference = GetCardUnit(referenceSlot.Value);
            if (TryMeasureCardUnit(referenceSlot.Value, reference))
            {
                float top = faceBottom - KeywordReminderPopupGap;
                float reminderTop = Mathf.Min(top, remindersBottom - KeywordReminderGap);
                PlaceCornerUnit(reference, corner.x, top, reminderTop, hovered, screenBounds.xMin, out _);
            }
        }

        BringRemindersToFront(slot);
    }

    // Card face with its top right corner at (right, top); its reminders right-aligned to its left, stacking down
    // from reminderTop. A reminder that would cover `avoid` starts a new column further left, from reminderTop again.
    // Returns the face's bottom edge; remindersBottom is the lowest reminder edge (reminderTop if none).
    float PlaceCornerUnit(PopupCardUnit unit, float right, float top, float reminderTop, Rect avoid, float leftLimit, out float remindersBottom)
    {
        Rect face = new Rect(right - unit.FaceSize.x, top - unit.FaceSize.y, unit.FaceSize.x, unit.FaceSize.y);
        MovePopupToContainerPoint(unit.Popup, face.center - unit.FaceOffset);
        unit.Popup.SetAsLastSibling();

        float columnRight = face.xMin - KeywordReminderPopupGap;
        float columnLeft = columnRight;
        float y = reminderTop;
        remindersBottom = reminderTop;
        for (int r = 0; r < unit.ReminderCount; r++)
        {
            RectTransform rect = unit.Reminders[r].RectTransform;
            Vector2 size = rect.rect.size;
            Rect placed = new Rect(columnRight - size.x, y - size.y, size.x, size.y);
            while (OverlapArea(placed, avoid) > 0f)
            {
                // New column left of everything placed so far (and of this blocked spot), from the top again.
                float nextRight = Mathf.Min(columnLeft, placed.xMin) - KeywordReminderPopupGap;
                if (nextRight - size.x < leftLimit)
                    break;

                columnRight = nextRight;
                columnLeft = nextRight;
                y = reminderTop;
                placed = new Rect(columnRight - size.x, y - size.y, size.x, size.y);
            }

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = placed.center;
            rect.SetAsLastSibling();
            columnLeft = Mathf.Min(columnLeft, placed.xMin);
            remindersBottom = Mathf.Min(remindersBottom, placed.yMin);
            y = placed.yMin - KeywordReminderGap;
        }

        return face.yMin;
    }

    /// <summary>
    /// Shows the card a follower names in the popup slot that isn't showing the follower (placed beside
    /// <paramref name="anchor"/> until the caller lays it out). False, with that slot cleared, when it names none.
    /// </summary>
    bool TryShowFollowerReferencePopup(Follower follower, Transform anchor, PopupSlot primarySlot, Camera worldCamera, out PopupSlot referenceSlot)
    {
        referenceSlot = primarySlot == PopupSlot.One ? PopupSlot.Two : PopupSlot.One;
        if (HoverGate.ScreenChanging || anchor == null)
            return false;

        if (_followerReferenceAnchor != null && _followerReferenceAnchor != anchor)
            HideFollowerReferencedCard(_followerReferenceAnchor);

        _followerReferenceCards.Clear();
        if (follower != null)
            follower.CollectReferencedCards(_followerReferenceCards);

        Card preview = null;
        for (int i = 0; i < _followerReferenceCards.Count; i++)
        {
            if (_followerReferenceCards[i] != null)
            {
                preview = _followerReferenceCards[i];
                break;
            }
        }

        if (preview == null)
        {
            HideFollowerReferencedCard(anchor);
            return false;
        }

        int key = preview.GetType().GetHashCode();
        if (preview.Costs != null && preview.Costs.TryGetValue(OfferingType.Gold, out int gold))
            key = key * 31 + gold;

        RectTransform existing = GetImagePopup(referenceSlot);
        bool reuse = key == _followerReferenceKey
            && _followerReferenceAnchor == anchor
            && GetImageAnchor(referenceSlot) == anchor
            && existing != null
            && existing.gameObject.activeSelf;

        _followerReferenceAnchor = anchor;
        _followerReferenceSlot = referenceSlot;
        _followerReferenceKey = key;

        if (!reuse)
            ShowCardPopup(preview, anchor, PopupPosition.Right, referenceSlot, worldCamera);

        RectTransform popup = GetImagePopup(referenceSlot);
        return popup != null && popup.gameObject.activeSelf;
    }

    /// <summary>
    /// Places the referenced card and its keyword reminders as one block beside the hovered
    /// follower's own popup and reminders, which stay where their callers put them.
    /// </summary>
    void LayoutFollowerReferenceGroup(PopupSlot referenceSlot, PopupSlot primarySlot, Rect blocked, Rect alignTo, bool preferRight, Rect host, Rect anchorRect, Rect sourceReminders)
    {
        Rect screenBounds = GetContainerLocalScreenBounds();
        PopupCardUnit unit = GetCardUnit(referenceSlot);
        if (screenBounds.width <= 0f || !TryMeasureCardUnit(referenceSlot, unit))
            return;

        _followerGroup.Clear();
        AddCardUnit(_followerGroup, unit, 0f, unit.FaceSize.y * 0.5f, unit.FaceSize.x + KeywordReminderPopupGap);

        // blocked is a union with empty corners, so score overlap against the real pieces.
        // The main card counts by its visible face, not the padded capture rect.
        _groupObstacles.Clear();
        AddObstacle(alignTo.width > 0f ? alignTo : host);
        AddObstacle(anchorRect);
        AddObstacle(sourceReminders);

        float? alignY = alignTo.height > 0f ? alignTo.center.y : (float?)null;
        PopupPosition side = preferRight ? PopupPosition.Right : PopupPosition.Left;
        if (!_followerGroup.Place(blocked, screenBounds, side, KeywordReminderPopupGap, _groupObstacles, alignY))
            return;

        ApplyCardUnit(_followerGroup, unit);
        BringRemindersToFront(primarySlot);
    }

    void AddObstacle(Rect rect)
    {
        if (rect.width > 0f && rect.height > 0f)
            _groupObstacles.Add(rect);
    }

    public void HideFollowerReferencedCard(Transform anchor)
    {
        if (anchor == null || _followerReferenceAnchor != anchor)
            return;

        PopupSlot slot = _followerReferenceSlot;
        _followerReferenceAnchor = null;
        _followerReferenceKey = 0;
        HideImagePopup(slot);
    }

    /// <summary>Hides the referenced card when the object it was anchored to has been destroyed.</summary>
    public void HideOrphanedFollowerReferencedCard()
    {
        if (_followerReferenceAnchor is null || _followerReferenceAnchor != null)
            return;

        PopupSlot slot = _followerReferenceSlot;
        _followerReferenceAnchor = null;
        _followerReferenceKey = 0;
        HideImagePopup(slot);
    }

    public void HideFollowerReferencedCardUnder(Transform root)
    {
        if (_followerReferenceAnchor == null || root == null)
            return;

        if (_followerReferenceAnchor == root || _followerReferenceAnchor.IsChildOf(root))
            HideFollowerReferencedCard(_followerReferenceAnchor);
    }

    void BringRemindersToFront(PopupSlot slot)
    {
        List<KeywordReminderPopup> reminders = GetKeywordReminders(slot);
        int count = ActiveReminderCount(reminders);
        for (int i = 0; i < count; i++)
            reminders[i].transform.SetAsLastSibling();
    }

    int ActiveReminderCount(List<KeywordReminderPopup> reminders)
    {
        int count = 0;
        while (count < reminders.Count && reminders[count] != null && reminders[count].gameObject.activeSelf)
            count++;
        return count;
    }

    Rect GetActiveReminderBounds(PopupSlot slot)
    {
        List<KeywordReminderPopup> reminders = GetKeywordReminders(slot);
        int count = ActiveReminderCount(reminders);
        if (count == 0)
            return Rect.zero;

        GetReminderUnion(reminders, count, out float xMin, out float xMax, out float yMin, out float yMax);
        if (xMin == float.MaxValue)
            return Rect.zero;

        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }

    static Rect UnionRect(Rect a, Rect b)
    {
        if (a.width <= 0f || a.height <= 0f)
            return b;
        if (b.width <= 0f || b.height <= 0f)
            return a;

        return Rect.MinMaxRect(
            Mathf.Min(a.xMin, b.xMin),
            Mathf.Min(a.yMin, b.yMin),
            Mathf.Max(a.xMax, b.xMax),
            Mathf.Max(a.yMax, b.yMax));
    }

    public Transform GetImageAnchor(PopupSlot slot)
    {
        return slot == PopupSlot.One ? _imageAnchorOne : _imageAnchorTwo;
    }

    public void HideImagePopup(Transform anchor)
    {
        if (_imageAnchorOne == anchor)
            HideImagePopup(PopupSlot.One);
        if (_imageAnchorTwo == anchor)
            HideImagePopup(PopupSlot.Two);
    }

    TextPopup GetOrCreatePopup()
    {
        if (_activePopup != null)
            return _activePopup;

        if (TextPopupTemplate != null)
            _activePopup = Instantiate(TextPopupTemplate, PopupContainer);
        else
        {
            TextPopup prefab = Resources.Load<TextPopup>(TextPopupResourcePath);
            if (prefab == null)
            {
                Debug.LogError($"PopupScreenHandler: could not load TextPopup at Resources/{TextPopupResourcePath}");
                return null;
            }

            _activePopup = Instantiate(prefab, PopupContainer);
        }

        return _activePopup;
    }

    RitualPopup GetOrCreateRitualPopup()
    {
        if (_activeRitualPopup != null)
            return _activeRitualPopup;

        RitualPopup prefab = Resources.Load<RitualPopup>(RitualPopupResourcePath);
        if (prefab == null)
        {
            Debug.LogError($"PopupScreenHandler: could not load RitualPopup at Resources/{RitualPopupResourcePath}");
            return null;
        }

        _activeRitualPopup = Instantiate(prefab, PopupContainer);
        return _activeRitualPopup;
    }

    void ShowImagePopup(PopupSlot slot, Transform anchor, PopupPosition position, Camera worldCamera, float lowerByWorld = 0f, float sideGapWorld = 0f)
    {
        RectTransform popup = GetOrCreateImagePopup(slot);
        if (popup == null)
            return;

        popup.gameObject.SetActive(true);
        SetImageAnchor(slot, anchor);
        PositionNearTarget(popup, anchor, position, worldCamera, lowerByWorld, sideGapWorld);
    }

    RectTransform GetOrCreateImagePopup(PopupSlot slot)
    {
        RectTransform current = GetImagePopup(slot);
        if (current != null)
            return current;

        RectTransform template = PopupImageTemplate;
        if (template == null)
        {
            GameObject prefab = Resources.Load<GameObject>(ImagePopupResourcePath);
            if (prefab == null)
            {
                Debug.LogError($"PopupScreenHandler: could not load PopupImage at Resources/{ImagePopupResourcePath}");
                return null;
            }

            GameObject instanceFromPrefab = Instantiate(prefab, PopupContainer);
            current = instanceFromPrefab.GetComponent<RectTransform>();
        }
        else
            current = Instantiate(template, PopupContainer);

        if (current == null)
            return null;

        RawImage rawImage = current.GetComponentInChildren<RawImage>(true);
        if (rawImage == null)
        {
            Debug.LogError("PopupScreenHandler: PopupImage prefab is missing a RawImage.");
            Destroy(current.gameObject);
            return null;
        }

        rawImage.texture = GetPopupTexture(slot);
        rawImage.raycastTarget = false;
        current.gameObject.SetActive(false);

        if (slot == PopupSlot.One)
        {
            _imagePopupOne = current;
            _imageRawOne = rawImage;
        }
        else
        {
            _imagePopupTwo = current;
            _imageRawTwo = rawImage;
        }

        return current;
    }

    RectTransform GetImagePopup(PopupSlot slot)
    {
        return slot == PopupSlot.One ? _imagePopupOne : _imagePopupTwo;
    }

    void SetImageAnchor(PopupSlot slot, Transform anchor)
    {
        if (slot == PopupSlot.One)
            _imageAnchorOne = anchor;
        else
            _imageAnchorTwo = anchor;
    }

    Texture GetPopupTexture(PopupSlot slot)
    {
        if (slot == PopupSlot.One)
        {
            if (_popupTextureOne == null)
                _popupTextureOne = Resources.Load<RenderTexture>(PopupRenderTextureOnePath);
            return _popupTextureOne;
        }

        if (_popupTextureTwo == null)
            _popupTextureTwo = Resources.Load<RenderTexture>(PopupRenderTextureTwoPath);
        return _popupTextureTwo;
    }

    void PositionNearTarget(RectTransform popupRect, Transform anchor, PopupPosition position, Camera worldCamera, float lowerByWorld = 0f, float sideGapWorld = 0f)
    {
        if (popupRect == null || PopupContainer == null)
            return;

        worldCamera = ResolveWorldCamera(worldCamera);
        if (worldCamera == null && !HasOwnScreenRect(anchor))
            return;

        Rect targetScreenRect = GetScreenRect(anchor, worldCamera);
        LayoutRebuilder.ForceRebuildLayoutImmediate(popupRect);

        Vector2 popupSize = PopupSizeOnScreen(popupRect);

        Rect screenBounds = GetScreenBounds();
        float verticalScreenOffset = WorldDownToScreenY(anchor, worldCamera, lowerByWorld);
        float sideGapScreen = WorldDistanceToScreen(anchor, worldCamera, sideGapWorld);
        Vector2 anchoredPosition = ChoosePopupPosition(targetScreenRect, popupSize, screenBounds, position, verticalScreenOffset, sideGapScreen);

        popupRect.anchorMin = new Vector2(0.5f, 0.5f);
        popupRect.anchorMax = new Vector2(0.5f, 0.5f);
        popupRect.pivot = new Vector2(0.5f, 0.5f);
        popupRect.anchoredPosition = anchoredPosition;
    }

    static Camera ResolveWorldCamera(Camera explicitCamera)
    {
        if (ScreenHandler.Instance != null)
            return ScreenHandler.Instance.ResolveWorldCamera(explicitCamera);

        if (explicitCamera != null && explicitCamera.isActiveAndEnabled)
            return explicitCamera;

        return Camera.main;
    }

    Vector2 ChoosePopupPosition(Rect targetScreenRect, Vector2 popupSize, Rect screenBounds, PopupPosition preferredPosition, float verticalScreenOffset = 0f, float sideGapScreen = 0f)
    {
        float halfW = popupSize.x * 0.5f;
        float halfH = popupSize.y * 0.5f;

        PopupPosition[] candidateOrder = GetCandidateOrder(preferredPosition);

        Vector2 bestPosition = Vector2.zero;
        float bestScore = float.MinValue;
        bool foundCandidate = false;

        for (int i = 0; i < candidateOrder.Length; i++)
        {
            PopupPosition side = candidateOrder[i];
            bool lateral = side == PopupPosition.Left || side == PopupPosition.Right;
            float gap = TargetGap + (lateral ? sideGapScreen : 0f);

            Vector2 candidate = GetPositionForSide(side, targetScreenRect, halfW, halfH, gap);
            // Side choice stays based on the unshifted rect so dropping the popup does not flip it above or below.
            Vector2 placed = new Vector2(candidate.x, candidate.y + verticalScreenOffset);
            Rect popupScreenRect = ClampRectToBounds(CenteredScreenRect(placed, popupSize), screenBounds);

            Vector2 localCenter = ScreenPointToContainerLocal(popupScreenRect.center);
            if (localCenter == Vector2.negativeInfinity)
                continue;

            // Score the rect that is actually drawn. Clamping an off-screen spot back
            // onto the screen can drop the popup on top of an anchor in the corner.
            float score = Overlaps(popupScreenRect, targetScreenRect, gap)
                ? -RectOverlapArea(popupScreenRect, targetScreenRect)
                : 100000f;

            // Strongly prefer the requested side; only use fallbacks when it cannot fit.
            score -= i * 10000f;
            score -= Vector2.Distance(popupScreenRect.center, placed);

            if (score > bestScore)
            {
                bestScore = score;
                bestPosition = localCenter;
                foundCandidate = true;
            }
        }

        if (!foundCandidate)
            bestPosition = ScreenPointToContainerLocal(targetScreenRect.center);

        return bestPosition;
    }

    static PopupPosition[] GetCandidateOrder(PopupPosition preferred)
    {
        switch (preferred)
        {
            case PopupPosition.Above:
                return new[] { PopupPosition.Above, PopupPosition.Below, PopupPosition.Right, PopupPosition.Left };
            case PopupPosition.Below:
                return new[] { PopupPosition.Below, PopupPosition.Above, PopupPosition.Right, PopupPosition.Left };
            case PopupPosition.Left:
                return new[] { PopupPosition.Left, PopupPosition.Right, PopupPosition.Above, PopupPosition.Below };
            case PopupPosition.Right:
                return new[] { PopupPosition.Right, PopupPosition.Left, PopupPosition.Above, PopupPosition.Below };
            default:
                return new[] { PopupPosition.Above, PopupPosition.Below, PopupPosition.Right, PopupPosition.Left };
        }
    }

    static float WorldDownToScreenY(Transform anchor, Camera camera, float worldDistance)
    {
        if (worldDistance == 0f || anchor == null || camera == null)
            return 0f;

        Vector3 origin = camera.WorldToScreenPoint(anchor.position);
        Vector3 lowered = camera.WorldToScreenPoint(anchor.position - camera.transform.up * worldDistance);
        return lowered.y - origin.y;
    }

    static float WorldDistanceToScreen(Transform anchor, Camera camera, float worldDistance)
    {
        if (worldDistance == 0f || anchor == null || camera == null)
            return 0f;

        Vector3 origin = camera.WorldToScreenPoint(anchor.position);
        Vector3 shifted = camera.WorldToScreenPoint(anchor.position + camera.transform.right * worldDistance);
        return Vector2.Distance(new Vector2(origin.x, origin.y), new Vector2(shifted.x, shifted.y));
    }

    static Vector2 GetPositionForSide(PopupPosition side, Rect targetScreenRect, float halfW, float halfH, float gap)
    {
        Vector2 targetCenter = targetScreenRect.center;

        switch (side)
        {
            case PopupPosition.Below:
                return new Vector2(targetCenter.x, targetScreenRect.yMin - gap - halfH);
            case PopupPosition.Left:
                return new Vector2(targetScreenRect.xMin - gap - halfW, targetCenter.y);
            case PopupPosition.Right:
                return new Vector2(targetScreenRect.xMax + gap + halfW, targetCenter.y);
            case PopupPosition.Above:
            default:
                return new Vector2(targetCenter.x, targetScreenRect.yMax + gap + halfH);
        }
    }

    static float RectOverlapArea(Rect a, Rect b)
    {
        float xOverlap = Mathf.Max(0f, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin));
        float yOverlap = Mathf.Max(0f, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));
        return xOverlap * yOverlap;
    }

    static bool Overlaps(Rect a, Rect b, float gap)
    {
        return a.xMin - gap < b.xMax
            && a.xMax + gap > b.xMin
            && a.yMin - gap < b.yMax
            && a.yMax + gap > b.yMin;
    }

    static Rect CenteredScreenRect(Vector2 center, Vector2 size)
    {
        return new Rect(center.x - size.x * 0.5f, center.y - size.y * 0.5f, size.x, size.y);
    }

    static Rect ClampRectToBounds(Rect rect, Rect bounds)
    {
        float xMin = Mathf.Clamp(rect.xMin, bounds.xMin, bounds.xMax - rect.width);
        float yMin = Mathf.Clamp(rect.yMin, bounds.yMin, bounds.yMax - rect.height);
        return new Rect(xMin, yMin, rect.width, rect.height);
    }

    Rect GetScreenBounds()
    {
        return new Rect(
            ScreenMargin,
            ScreenMargin,
            UnityEngine.Screen.width - ScreenMargin * 2f,
            UnityEngine.Screen.height - ScreenMargin * 2f);
    }

    Vector2 ScreenPointToContainerLocal(Vector2 screenPoint)
    {
        if (PopupContainer == null)
            return Vector2.negativeInfinity;

        Canvas canvas = PopupContainer.GetComponentInParent<Canvas>();
        Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                PopupContainer, screenPoint, eventCamera, out Vector2 localPoint))
            return localPoint;

        return Vector2.negativeInfinity;
    }

    static Vector2 PopupSizeOnScreen(RectTransform popupRect)
    {
        Vector2 size = popupRect.rect.size;
        if (size.x <= 0f || size.y <= 0f)
            size = popupRect.sizeDelta;

        // rect.size is in canvas units. Placement math is in screen pixels.
        Canvas canvas = popupRect.GetComponentInParent<Canvas>();
        if (canvas == null)
            return size;

        Canvas root = canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
        if (root.renderMode == RenderMode.WorldSpace)
        {
            Vector3 lossy = popupRect.lossyScale;
            return new Vector2(size.x * Mathf.Abs(lossy.x), size.y * Mathf.Abs(lossy.y));
        }

        float scale = root.scaleFactor;
        if (scale > 0.001f)
            size *= scale;

        return size;
    }

    // Such an anchor needs no camera, and there may be none: over the map, the status screen has no world camera.
    static bool HasOwnScreenRect(Transform anchor) => anchor != null && anchor.TryGetComponent(out ScreenRectAnchor _);

    static Rect GetScreenRect(Transform target, Camera camera)
    {
        if (target == null)
            return Rect.zero;

        // Anchors for items drawn by an offscreen camera (play history) carry their screen rect directly.
        if (target.TryGetComponent(out ScreenRectAnchor screenRectAnchor))
            return screenRectAnchor.ScreenRect;

        if (camera == null)
            return Rect.zero;

        if (!TryGetAnchorBounds(target, out Bounds bounds))
        {
            Vector3 screenPoint = camera.WorldToScreenPoint(target.position);
            float size = 48f;
            return new Rect(screenPoint.x - size * 0.5f, screenPoint.y - size * 0.5f, size, size);
        }

        return BoundsToScreenRect(bounds, camera);
    }

    // Collider plus drawn meshes. The ritual collider is a tall upright box, while the altar
    // mesh lies flat and the camera looks along the board, so either one alone misses the
    // visible silhouette.
    static bool TryGetAnchorBounds(Transform target, out Bounds bounds)
    {
        bounds = default;
        bool hasBounds = false;

        Collider anchorCollider = target.GetComponent<Collider>();
        if (anchorCollider != null && anchorCollider.enabled)
        {
            bounds = anchorCollider.bounds;
            hasBounds = true;
        }

        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (!IsAnchorRenderer(renderer))
                continue;

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
                bounds.Encapsulate(renderer.bounds);
        }

        if (!hasBounds)
        {
            Collider[] colliders = target.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider collider = colliders[i];
                if (collider == null || !collider.enabled)
                    continue;

                if (!hasBounds)
                {
                    bounds = collider.bounds;
                    hasBounds = true;
                }
                else
                    bounds.Encapsulate(collider.bounds);
            }
        }

        return hasBounds;
    }

    static bool IsAnchorRenderer(Renderer renderer)
    {
        if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
            return false;

        return renderer is not ParticleSystemRenderer
            && renderer is not TrailRenderer
            && renderer is not LineRenderer;
    }

    static Rect BoundsToScreenRect(Bounds bounds, Camera camera)
    {
        Vector3[] corners =
        {
            new Vector3(bounds.min.x, bounds.min.y, bounds.min.z),
            new Vector3(bounds.min.x, bounds.min.y, bounds.max.z),
            new Vector3(bounds.min.x, bounds.max.y, bounds.min.z),
            new Vector3(bounds.min.x, bounds.max.y, bounds.max.z),
            new Vector3(bounds.max.x, bounds.min.y, bounds.min.z),
            new Vector3(bounds.max.x, bounds.min.y, bounds.max.z),
            new Vector3(bounds.max.x, bounds.max.y, bounds.min.z),
            new Vector3(bounds.max.x, bounds.max.y, bounds.max.z),
        };

        float near = Mathf.Max(camera.nearClipPlane, 0.01f);
        bool hasPoint = false;
        float xMin = 0f;
        float xMax = 0f;
        float yMin = 0f;
        float yMax = 0f;

        for (int i = 0; i < corners.Length; i++)
        {
            Vector3 screen = camera.WorldToScreenPoint(corners[i]);
            // A pitched camera puts some of a tall box behind the near plane.
            // Those points mirror across the screen and throw the rect into a corner.
            if (screen.z <= near)
                continue;

            if (!hasPoint)
            {
                xMin = xMax = screen.x;
                yMin = yMax = screen.y;
                hasPoint = true;
                continue;
            }

            xMin = Mathf.Min(xMin, screen.x);
            xMax = Mathf.Max(xMax, screen.x);
            yMin = Mathf.Min(yMin, screen.y);
            yMax = Mathf.Max(yMax, screen.y);
        }

        if (!hasPoint)
        {
            Vector3 center = camera.WorldToScreenPoint(bounds.center);
            float size = 48f;
            return new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size);
        }

        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }

    void ShowDescribedKeywordReminders(PopupSlot slot, string text, Transform anchor, Camera worldCamera)
    {
        StaticEffectReminders.CollectFromText(text, _reminderTextBuffer);
        if (_reminderTextBuffer.Count > 0)
        {
            SetKeywordSource(slot, KeywordReminderSource.ImagePopup);
            PresentReminderBuffer(slot, anchor, worldCamera, besidePopup: true);
            return;
        }

        if (GetKeywordSource(slot) == KeywordReminderSource.ImagePopup)
        {
            HideStaticEffectReminders(slot);
            SetKeywordSource(slot, KeywordReminderSource.None);
        }
    }

    /// <param name="hostPopup">The popup the reminders sit beside; the text popup when null.</param>
    void ShowTextKeywordReminders(string text, Transform anchor, Camera worldCamera, RectTransform hostPopup = null)
    {
        StaticEffectReminders.CollectFromText(text, _reminderTextBuffer);
        if (_reminderTextBuffer.Count == 0)
        {
            HideTextKeywordReminders();
            return;
        }

        PopupSlot slot = ChooseTextKeywordSlot();
        _textKeywordSlot = slot;
        _textKeywordAnchor = anchor;
        SetKeywordSource(slot, KeywordReminderSource.Text);

        if (hostPopup == null && _activePopup != null)
            hostPopup = _activePopup.RectTransform;

        int count = FillReminderPopups(slot);
        if (count == 0 || hostPopup == null)
            return;

        LayoutRebuilder.ForceRebuildLayoutImmediate(hostPopup);
        Rect host = GetRectInContainer(hostPopup);
        worldCamera = ResolveWorldCamera(worldCamera);
        Rect avoid = GetAnchorRectInContainer(anchor, worldCamera);
        LayoutKeywordReminders(GetKeywordReminders(slot), count, host, avoid);
    }

    /// <summary>Hides the text reminders only if they were shown for <paramref name="anchor"/>.</summary>
    void HideTextKeywordReminders(Transform anchor)
    {
        if (anchor != null && _textKeywordAnchor == anchor)
            HideTextKeywordReminders();
    }

    void HideTextKeywordReminders()
    {
        if (_textKeywordAnchor == null)
            return;

        PopupSlot slot = _textKeywordSlot;
        _textKeywordAnchor = null;
        if (GetKeywordSource(slot) != KeywordReminderSource.Text)
            return;

        HideStaticEffectReminders(slot);
        SetKeywordSource(slot, KeywordReminderSource.None);
    }

    PopupSlot ChooseTextKeywordSlot()
    {
        if (_textKeywordAnchor != null && GetKeywordSource(_textKeywordSlot) == KeywordReminderSource.Text)
            return _textKeywordSlot;

        if (IsKeywordSlotFree(PopupSlot.One))
            return PopupSlot.One;
        if (IsKeywordSlotFree(PopupSlot.Two))
            return PopupSlot.Two;

        return PopupSlot.One;
    }

    bool IsKeywordSlotFree(PopupSlot slot)
    {
        KeywordReminderSource source = GetKeywordSource(slot);
        return source == KeywordReminderSource.None || source == KeywordReminderSource.Text;
    }

    void ShowStaticEffectReminders(PopupSlot slot, Card card, Transform anchor, Camera worldCamera, bool besidePopup, string extraReminder = null)
    {
        StaticEffectReminders.Collect(card, _reminderTextBuffer);
        if (!string.IsNullOrEmpty(extraReminder))
            _reminderTextBuffer.Add(extraReminder);

        PresentReminderBuffer(slot, anchor, worldCamera, besidePopup);
    }

    void PresentReminderBuffer(PopupSlot slot, Transform anchor, Camera worldCamera, bool besidePopup)
    {
        RectTransform cardPopup = GetImagePopup(slot);
        if (besidePopup && (cardPopup == null || !cardPopup.gameObject.activeSelf))
        {
            HideStaticEffectReminders(slot);
            return;
        }

        List<KeywordReminderPopup> reminders = GetKeywordReminders(slot);
        int count = FillReminderPopups(slot);
        if (count == 0)
            return;

        LayoutKeywordReminders(slot, reminders, count, cardPopup, anchor, worldCamera, besidePopup);
    }

    int FillReminderPopups(PopupSlot slot)
    {
        List<KeywordReminderPopup> reminders = GetKeywordReminders(slot);

        while (reminders.Count < _reminderTextBuffer.Count)
        {
            KeywordReminderPopup created = CreateKeywordReminder();
            if (created == null)
                return 0;

            reminders.Add(created);
        }

        for (int i = 0; i < reminders.Count; i++)
        {
            bool show = i < _reminderTextBuffer.Count;
            reminders[i].gameObject.SetActive(show);
            if (!show)
                continue;

            reminders[i].SetText(_reminderTextBuffer[i]);
            reminders[i].SetRaycastTargets(false);
            reminders[i].transform.SetAsLastSibling();
        }

        return _reminderTextBuffer.Count;
    }

    void HideStaticEffectReminders(PopupSlot slot)
    {
        List<KeywordReminderPopup> reminders = GetKeywordReminders(slot);
        for (int i = 0; i < reminders.Count; i++)
        {
            if (reminders[i] != null)
                reminders[i].gameObject.SetActive(false);
        }
    }

    List<KeywordReminderPopup> GetKeywordReminders(PopupSlot slot)
    {
        return slot == PopupSlot.One ? _keywordRemindersOne : _keywordRemindersTwo;
    }

    KeywordReminderPopup CreateKeywordReminder()
    {
        KeywordReminderPopup prefab = Resources.Load<KeywordReminderPopup>(KeywordReminderResourcePath);
        if (prefab == null)
        {
            Debug.LogError($"PopupScreenHandler: could not load KeywordReminder at Resources/{KeywordReminderResourcePath}");
            return null;
        }

        return Instantiate(prefab, PopupContainer);
    }

    void LayoutKeywordReminders(PopupSlot slot, List<KeywordReminderPopup> reminders, int count, RectTransform cardPopup, Transform anchor, Camera worldCamera, bool besidePopup)
    {
        worldCamera = ResolveWorldCamera(worldCamera);
        Rect followerRect = GetAnchorRectInContainer(anchor, worldCamera);
        Rect popupBounds = besidePopup ? GetVisiblePopupCardRect(slot, cardPopup) : followerRect;
        if (popupBounds.width <= 0f || popupBounds.height <= 0f)
            popupBounds = followerRect;

        Rect screenBounds = GetContainerLocalScreenBounds();
        bool outerOnRight = true;
        if (besidePopup && followerRect.width > 0f)
            outerOnRight = popupBounds.center.x >= followerRect.center.x;
        else if (screenBounds.width > 0f && followerRect.width > 0f)
            outerOnRight = screenBounds.xMax - followerRect.xMax >= followerRect.xMin - screenBounds.xMin;

        // The follower on the board is a separate rect from its popup. Near the right edge the
        // popup already fills the remaining space, so a screen clamp must not slide reminders onto it.
        Rect avoidFollower = besidePopup ? followerRect : Rect.zero;
        LayoutKeywordReminders(reminders, count, popupBounds, avoidFollower, outerOnRight);
    }

    void LayoutKeywordReminders(List<KeywordReminderPopup> reminders, int count, Rect host, Rect avoid, bool? preferRight = null)
    {
        Rect screenBounds = GetContainerLocalScreenBounds();
        bool outerOnRight = preferRight ?? true;
        if (!preferRight.HasValue)
        {
            if (avoid.width > 0f)
                outerOnRight = host.center.x >= avoid.center.x;
            else if (screenBounds.width > 0f && host.width > 0f)
                outerOnRight = screenBounds.xMax - host.xMax >= host.xMin - screenBounds.xMin;
        }

        float bestScore = float.MaxValue;
        Vector2[] bestPositions = null;

        void Consider(System.Action place)
        {
            place();
            ClampRemindersIntoBounds(reminders, count, screenBounds, host, avoid, Rect.zero);
            float score = RitualReminderScore(reminders, count, avoid, host, Rect.zero, screenBounds);
            if (score >= bestScore)
                return;

            bestScore = score;
            bestPositions = CopyReminderPositions(reminders, count);
        }

        Consider(() => PlaceKeywordReminders(reminders, count, host, outerOnRight));
        Consider(() => PlaceKeywordReminders(reminders, count, host, !outerOnRight));
        Consider(() => PlaceReminderStack(reminders, count, host.center.x, host.yMax + KeywordReminderPopupGap, upward: true));
        Consider(() => PlaceReminderStack(reminders, count, host.center.x, host.yMin - KeywordReminderPopupGap, upward: false));

        if (bestPositions != null)
            ApplyReminderPositions(reminders, count, bestPositions);
    }

    void PlaceKeywordReminders(List<KeywordReminderPopup> reminders, int count, Rect popupBounds, bool placeOnRight)
    {
        float y = popupBounds.yMax;

        for (int i = 0; i < count; i++)
        {
            RectTransform rect = reminders[i].RectTransform;
            float width = rect.rect.width;
            float height = rect.rect.height;
            float x = placeOnRight
                ? popupBounds.xMax + KeywordReminderPopupGap + width * 0.5f
                : popupBounds.xMin - KeywordReminderPopupGap - width * 0.5f;
            float centerY = y - height * 0.5f;

            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, centerY);

            y -= height + KeywordReminderGap;
        }
    }

    static float LimitReminderShift(float xMin, float xMax, float yMin, float yMax, Rect forbidden, float shift, bool vertical)
    {
        if (shift == 0f || forbidden.width <= 0f || forbidden.height <= 0f)
            return shift;

        float alongMin = vertical ? yMin : xMin;
        float alongMax = vertical ? yMax : xMax;
        float crossMin = vertical ? xMin : yMin;
        float crossMax = vertical ? xMax : yMax;
        float blockMin = vertical ? forbidden.yMin : forbidden.xMin;
        float blockMax = vertical ? forbidden.yMax : forbidden.xMax;
        float crossBlockMin = vertical ? forbidden.xMin : forbidden.yMin;
        float crossBlockMax = vertical ? forbidden.xMax : forbidden.yMax;

        bool crossOverlap = crossMin < crossBlockMax && crossMax > crossBlockMin;
        if (!crossOverlap)
            return shift;

        if (shift < 0f && alongMin >= blockMax)
        {
            float minShift = blockMax + KeywordReminderPopupGap - alongMin;
            return Mathf.Max(shift, minShift);
        }

        if (shift > 0f && alongMax <= blockMin)
        {
            float maxShift = blockMin - KeywordReminderPopupGap - alongMax;
            return Mathf.Min(shift, maxShift);
        }

        float movedMin = alongMin + shift;
        float movedMax = alongMax + shift;
        if (movedMin < blockMax && movedMax > blockMin)
            return 0f;

        return shift;
    }

    float ReminderOverlap(List<KeywordReminderPopup> reminders, int count, Rect other)
    {
        if (other.width <= 0f || other.height <= 0f)
            return 0f;

        float area = 0f;
        for (int i = 0; i < count; i++)
            area += OverlapArea(GetReminderRect(reminders[i].RectTransform), other);

        return area;
    }

    float OffScreenAmount(List<KeywordReminderPopup> reminders, int count, Rect bounds)
    {
        if (bounds.width <= 0f || bounds.height <= 0f)
            return 0f;

        GetReminderUnion(reminders, count, out float xMin, out float xMax, out float yMin, out float yMax);
        float amount = 0f;
        if (xMin < bounds.xMin)
            amount += bounds.xMin - xMin;
        if (xMax > bounds.xMax)
            amount += xMax - bounds.xMax;
        if (yMin < bounds.yMin)
            amount += bounds.yMin - yMin;
        if (yMax > bounds.yMax)
            amount += yMax - bounds.yMax;
        return amount;
    }

    static Rect GetReminderRect(RectTransform rect)
    {
        Vector2 center = rect.anchoredPosition;
        Vector2 size = rect.rect.size;
        return new Rect(center.x - size.x * 0.5f, center.y - size.y * 0.5f, size.x, size.y);
    }

    static void GetReminderUnion(List<KeywordReminderPopup> reminders, int count, out float xMin, out float xMax, out float yMin, out float yMax)
    {
        xMin = float.MaxValue;
        xMax = float.MinValue;
        yMin = float.MaxValue;
        yMax = float.MinValue;

        for (int i = 0; i < count; i++)
        {
            Rect rect = GetReminderRect(reminders[i].RectTransform);
            xMin = Mathf.Min(xMin, rect.xMin);
            xMax = Mathf.Max(xMax, rect.xMax);
            yMin = Mathf.Min(yMin, rect.yMin);
            yMax = Mathf.Max(yMax, rect.yMax);
        }
    }

    static float OverlapArea(Rect a, Rect b)
    {
        float xOverlap = Mathf.Max(0f, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin));
        float yOverlap = Mathf.Max(0f, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));
        return xOverlap * yOverlap;
    }

    KeywordReminderSource GetKeywordSource(PopupSlot slot)
    {
        return slot == PopupSlot.One ? _keywordSourceOne : _keywordSourceTwo;
    }

    void SetKeywordSource(PopupSlot slot, KeywordReminderSource source)
    {
        if (source != KeywordReminderSource.Text && _textKeywordSlot == slot)
            _textKeywordAnchor = null;

        if (slot == PopupSlot.One)
            _keywordSourceOne = source;
        else
            _keywordSourceTwo = source;
    }

    Rect GetAnchorRectInContainer(Transform anchor, Camera camera)
    {
        if (anchor == null || (camera == null && !HasOwnScreenRect(anchor)))
            return Rect.zero;

        Rect screenRect = GetScreenRect(anchor, camera);
        Vector2 min = ScreenPointToContainerLocal(new Vector2(screenRect.xMin, screenRect.yMin));
        Vector2 max = ScreenPointToContainerLocal(new Vector2(screenRect.xMax, screenRect.yMax));
        if (min == Vector2.negativeInfinity || max == Vector2.negativeInfinity)
            return Rect.zero;

        return Rect.MinMaxRect(
            Mathf.Min(min.x, max.x),
            Mathf.Min(min.y, max.y),
            Mathf.Max(min.x, max.x),
            Mathf.Max(min.y, max.y));
    }

    Rect GetVisiblePopupCardRect(PopupSlot slot, RectTransform cardPopup)
    {
        Rect imageRect = GetRectInContainer(cardPopup);
        if (imageRect.width <= 0f || imageRect.height <= 0f)
            return imageRect;

        if (PopupHandler.Instance == null)
            return imageRect;

        PopupCapture capture = slot == PopupSlot.One ? PopupHandler.Instance.Popup1 : PopupHandler.Instance.Popup2;
        if (capture == null || capture.ViewFollower == null || !capture.ViewFollower.gameObject.activeInHierarchy)
            return imageRect;

        Camera popupCamera = capture.GetComponentInChildren<Camera>(true);
        if (popupCamera == null)
            return imageRect;

        Rect viewport = GetViewportRect(capture.ViewFollower.transform, popupCamera);
        if (viewport.width <= 0.05f || viewport.height <= 0.05f)
            return imageRect;

        return new Rect(
            imageRect.x + viewport.xMin * imageRect.width,
            imageRect.y + viewport.yMin * imageRect.height,
            viewport.width * imageRect.width,
            viewport.height * imageRect.height);
    }

    static Rect GetViewportRect(Transform target, Camera camera)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        bool hasBounds = false;
        Bounds bounds = default;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null || !renderer.enabled)
                continue;

            if (!hasBounds)
            {
                bounds = renderer.bounds;
                hasBounds = true;
            }
            else
                bounds.Encapsulate(renderer.bounds);
        }

        if (!hasBounds)
            return new Rect(0f, 0f, 1f, 1f);

        Vector3[] corners =
        {
            new Vector3(bounds.min.x, bounds.min.y, bounds.min.z),
            new Vector3(bounds.min.x, bounds.min.y, bounds.max.z),
            new Vector3(bounds.min.x, bounds.max.y, bounds.min.z),
            new Vector3(bounds.min.x, bounds.max.y, bounds.max.z),
            new Vector3(bounds.max.x, bounds.min.y, bounds.min.z),
            new Vector3(bounds.max.x, bounds.min.y, bounds.max.z),
            new Vector3(bounds.max.x, bounds.max.y, bounds.min.z),
            new Vector3(bounds.max.x, bounds.max.y, bounds.max.z),
        };

        float xMin = 1f;
        float xMax = 0f;
        float yMin = 1f;
        float yMax = 0f;
        bool hasPoint = false;
        for (int i = 0; i < corners.Length; i++)
        {
            Vector3 viewport = camera.WorldToViewportPoint(corners[i]);
            if (viewport.z <= 0f)
                continue;

            hasPoint = true;
            xMin = Mathf.Min(xMin, viewport.x);
            xMax = Mathf.Max(xMax, viewport.x);
            yMin = Mathf.Min(yMin, viewport.y);
            yMax = Mathf.Max(yMax, viewport.y);
        }

        if (!hasPoint || xMax <= xMin || yMax <= yMin)
            return new Rect(0f, 0f, 1f, 1f);

        xMin = Mathf.Clamp01(xMin);
        xMax = Mathf.Clamp01(xMax);
        yMin = Mathf.Clamp01(yMin);
        yMax = Mathf.Clamp01(yMax);
        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }

    Rect GetRectInContainer(RectTransform target)
    {
        if (target == null || PopupContainer == null)
            return Rect.zero;

        Vector3[] corners = new Vector3[4];
        bool hasBounds = false;
        Bounds bounds = new Bounds();
        RectTransform[] rects = target.GetComponentsInChildren<RectTransform>(false);
        for (int r = 0; r < rects.Length; r++)
        {
            rects[r].GetWorldCorners(corners);
            for (int i = 0; i < 4; i++)
            {
                Vector3 local = PopupContainer.InverseTransformPoint(corners[i]);
                if (!hasBounds)
                {
                    bounds = new Bounds(local, Vector3.zero);
                    hasBounds = true;
                }
                else
                    bounds.Encapsulate(local);
            }
        }

        if (!hasBounds)
            return new Rect(target.anchoredPosition, target.rect.size);

        return new Rect(bounds.min.x, bounds.min.y, bounds.size.x, bounds.size.y);
    }

    Rect GetContainerLocalScreenBounds()
    {
        Vector2 min = ScreenPointToContainerLocal(new Vector2(ScreenMargin, ScreenMargin));
        Vector2 max = ScreenPointToContainerLocal(new Vector2(UnityEngine.Screen.width - ScreenMargin, UnityEngine.Screen.height - ScreenMargin));
        if (min == Vector2.negativeInfinity || max == Vector2.negativeInfinity)
            return Rect.zero;

        return Rect.MinMaxRect(
            Mathf.Min(min.x, max.x),
            Mathf.Min(min.y, max.y),
            Mathf.Max(min.x, max.x),
            Mathf.Max(min.y, max.y));
    }
}
