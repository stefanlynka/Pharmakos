using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using static UnityEngine.GraphicsBuffer;
using static UnityEngine.UI.GridLayoutGroup;


public class Controller : MonoBehaviour
{
    public static Controller Instance;

    public static int starterSeed = 1;
    public int RunSeed = 1;
    public bool GamePaused = false;

    public static bool ActionDebugMode = false;
    public static bool AnimationDebugMode = false;
    public static bool AIDebugMode = false;
    public static bool ShowCardIDs = false;

    public static bool BlitzMode = true;


    public CancellationTokenSource CancellationTokenSource = new();

    public View View;

    public GameState CanonGameState;

    public bool GameRunning = false;
    // While an opponent's defeat fade is covering the board, card views stay until it is black.
    public bool HoldCombatCardRemoval { get; private set; }
    bool opponentDefeatFadeStarted;
    bool opponentDefeatCompleted;
    public bool IsTestChamber = false;
    public bool IsTutorialRun = false;
    private bool isGameSetup = false;

    public CustomRandom MetaRNG = new CustomRandom(2);

    public Player Player1 = null;
    public Player Player2 = null;

    public PlayerDetails HumanPlayerDetails;

    private ScreenName CurrentScreen = ScreenName.Blank;

    /// <summary>The screen the run is on, seen through the Status overlay to the place it opened over.</summary>
    public ScreenName PlaceScreen => CurrentScreen == ScreenName.Status ? _screenBeforeStatus : CurrentScreen;

    public List<Follower> SacrificedFollowers = new List<Follower>();

    /// <summary>Tracks cards/rituals/trinkets removed during the current run for the River Styx node.</summary>
    public StyxRunState StyxRunState = new StyxRunState();

    /// <summary>Event definitions the player has already seen this run.</summary>
    public HashSet<Pharmakos.Events.EventDefinition> EncounteredEventsThisRun = new HashSet<Pharmakos.Events.EventDefinition>();

    /// <summary>Human player's heartstring count for the current run; persists between combats and events.</summary>
    public int RunHeartStrings = Player.StartingHeartStrings;


    public Player CurrentPlayer
    {
        get
        {
            if (CanonGameState == null) return null;
            return CanonGameState.CurrentPlayer;
        }
    }
    public Player OtherPlayer
    {
        get
        {
            return CurrentPlayer == Player1 ? Player2 : Player1;
        }
    }

    public GameObject GameField;
    public CardGainRewardHandler CardGainRewardHandler;
    [Tooltip("Card reward entrance after a won fight (the reward altar drops onto the board). Empty = the plain fade.")]
    public AltarDropTransition AltarDrop;
    public RitualRewardHandler RitualRewardHandler;
    public StarterBundleHandler StarterBundleHandler;
    public TutorialHandler TutorialHandler;
    public ProgressionHandler ProgressionHandler;
    public DeckViewer DeckViewer;
    public ContentScrollView ContentScrollView;
    public TextHandler TextHandler = new TextHandler();
    public PlayHistoryHandler PlayHistoryHandler = new PlayHistoryHandler();
    public ViewPlayHistoryHandler ViewPlayHistoryHandler;
    public TrinketRewardHandler TrinketRewardHandler;
    public LightingHandler LightingHandler;
    public OverworldMapController OverworldMapController;
    public EventHandler EventHandler;
    public TempleHandler TempleHandler;
    public ShopHandler ShopHandler;

    private StyxScreenHandler _styxScreenHandler;
    private StyxHandler _styxHandler;
    private TrinketUnlockHandler _trinketUnlockHandler;
    private StyxTrinketSelectHandler _styxTrinketSelectHandler;
    private StatusScreenHandler _statusScreenHandler;
    private ScreenName _screenBeforeStatus;

    private static readonly ScreenName[] StatusButtonScreens =
    {
        ScreenName.Game,
        ScreenName.Overworld,
        ScreenName.StarterBundle,
        ScreenName.CardGainRewards,
        ScreenName.Temple,
        ScreenName.Event,
        ScreenName.Shop,
        ScreenName.RitualRewards,
        ScreenName.TrinketRewardScreen,
    };

    // Screens where the Map button can open the view-only map (the overworld itself doesn't need it).
    private static readonly ScreenName[] MapButtonScreens =
    {
        ScreenName.Game,
        ScreenName.CardGainRewards,
        ScreenName.Temple,
        ScreenName.Event,
        ScreenName.Shop,
        ScreenName.RitualRewards,
        ScreenName.TrinketRewardScreen,
    };

    private OverworldMapNode _lastOverworldNodeEntered;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(this);
            return;
        }

        if (GetComponent<CursorHandler>() == null)
            gameObject.AddComponent<CursorHandler>();
        if (GetComponent<RitualCursorOfferings>() == null)
            gameObject.AddComponent<RitualCursorOfferings>();

        starterSeed = GetRandomMetaSeed(); // UnityEngine.Random.Range(0, 1000);
        Debug.Log("MetaSeed: " + starterSeed);

        MetaRNG = new CustomRandom(starterSeed);
    }

    private void Start()
    {
        //FirstTimeSetup();
        GoToStartScreen();

        AfterRestart next = afterRestart;
        afterRestart = AfterRestart.Menu;
        // Stay black until the run's own first screen: the menu isn't worth a glimpse.
        if (next != AfterRestart.Menu && ScreenHandler.Instance.TryGetScreen(ScreenName.Blank, out Screen cover))
            cover.Enter(true);
        if (next == AfterRestart.NewRun) GoToStarterBundleScreen();
        else if (next == AfterRestart.Tutorial) LoadTutorialNew();
    }

    private void Update()
    {
        // The map view and the compendium freeze whatever is underneath them (combat turns, queued animations,
        // screen transitions) so nothing can happen out of sight.
        // (Over the main menu there's nothing to freeze, and its burn VFX run on the same sequence queue.)
        bool readingOverMenu = ScreenHandler.Instance != null && ScreenHandler.Instance.CurrentScreen != null
            && ScreenHandler.Instance.CurrentScreen.Name == ScreenName.Start;
        bool frozenByOverlay = OverworldMapView.IsOpen
            || ((CompendiumScreen.IsOpen || LibraryScreen.IsOpen) && !readingOverMenu);

        if (Player1 != null && Player2 != null && GameRunning && !frozenByOverlay)
        {
            Player1.RunUpdate();
            Player2.RunUpdate();
            View.Instance.PlayerUpdate();
        }

        if (Input.GetKeyDown(KeyCode.Escape))
            HandleEscapeKey();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        HandleDevHotkeys();
#endif

        if (pauseScreenPending && Time.frameCount > pauseRequestedFrame + 3)
            ShowPendingPauseScreen();

        if (!frozenByOverlay)
            View.Instance.AnimationUpdate();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // Dev-only shortcuts. Compiled out of release (non-development) player builds.
    private void HandleDevHotkeys()
    {
        HandleLibraryDevHotkeys();

        // In the test chamber: the legend's rows (cue setups, showcase moments, board, rituals, volume, Hubris), F1 to show
        // or hide it, arrows / 1-6 to pick and change (TestChamberControls).
        TestChamberControls.HandleKeys(this, CurrentScreen == ScreenName.Game);

        // F11 anywhere: show / hide the loudness meter (LUFS of the final mix). Showing it restarts the reading.
        // (F9 is the Profiler's record key in the editor.)
        if (Input.GetKeyDown(KeyCode.F11))
            LoudnessMeter.Toggle();

        // F5-F8 anywhere: capture tools for trailers and store shots (CaptureMode): F7 hide UI, F6 slow time,
        // F8 still (Shift: 4x), F5 camera push-in.
        CaptureMode.HandleHotkeys();

        // While the meter is open: , / . play the previous / next music track, - / = trim it down / up 0.5 dB
        // (saved to MusicLevels). Best done on the main menu, where only the music is playing.
        if (LoudnessMeter.IsShown && View.Instance != null && View.Instance.AudioHandler != null)
        {
            AudioHandler audio = View.Instance.AudioHandler;
            int trackStep = Input.GetKeyDown(KeyCode.Period) ? 1 : Input.GetKeyDown(KeyCode.Comma) ? -1 : 0;
            if (trackStep != 0)
                audio.DevCycleTrack(trackStep);
            int trimStep = Input.GetKeyDown(KeyCode.Equals) ? 1 : Input.GetKeyDown(KeyCode.Minus) ? -1 : 0;
            if (trimStep != 0)
                audio.DevNudgeTrim(trimStep);
        }

        bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if (!ctrl || !shift) return;

        // Ctrl+Shift+T: start the test chamber from the main menu.
        if (Input.GetKeyDown(KeyCode.T) && CanStartTestChamberFromHotkey())
        {
            Debug.Log("Dev hotkey: starting test chamber");
            StartTestChamber();
        }

        // Ctrl+Shift+D on the main menu: play the demo instead of the full game, or back (PlaytestMode).
        if (Input.GetKeyDown(KeyCode.D) && CanStartTestChamberFromHotkey())
        {
            PlaytestMode.Toggle();
            return;
        }

        // Ctrl+Shift+N: replay the Ninefold studio splash (prototype; StudioSplash).
        if (Input.GetKeyDown(KeyCode.N) && StudioSplash.Instance != null && !StudioSplash.IsPlaying)
            StudioSplash.Instance.Play();

        // Ctrl+Shift+I on the main menu: replay the opening flight through the temple (MenuIntro).
        if (Input.GetKeyDown(KeyCode.I))
        {
            MenuIntro intro = FindObjectOfType<MenuIntro>();
            if (intro != null) intro.Replay();
        }

        // Ctrl+Shift+H anywhere: switch Hubris on / off for this run or the test chamber (HubrisRules; runs follow
        // HubrisSettings, and the test chamber's legend has a Hubris row too).
        if (Input.GetKeyDown(KeyCode.H))
            HubrisRules.SetEnabled(!HubrisRules.Enabled);
    }

    /// <summary>Rebuilds the test chamber fight as the next / previous cue setup or showcase moment (CueTestSetups).</summary>
    public void LoadCueTestSetup(int step, bool showcase = false)
    {
        // Rebuilding mid-animation or on the AI's turn would leave animations and planning pointing at the old fight.
        if (AnimationHandler.IsAnimating || View.Instance.AnimationHandler.AnimationActionQueue.Count > 0
            || CanonGameState == null || !CanonGameState.CurrentPlayer.IsHuman
            || (View.Instance.SelectionHandler != null && View.Instance.SelectionHandler.IsSelectingTarget()))
        {
            Debug.Log("Cue setups: wait for the animations to finish on your turn");
            return;
        }

        CueTestSetups.Step(step, showcase);
        PlayHistoryHandler.Clear();
        ClearLevel();
        LoadLevel();
    }

    /// <summary>Rebuilds the test chamber fight from a setup built in code (Dev/ShortsScript's stage lines), under the
    /// same rules as LoadCueTestSetup. Returns false when it can't now (animating, not your turn).</summary>
    public bool LoadCustomSetup(CueTestSetups.Setup setup)
    {
        if (AnimationHandler.IsAnimating || View.Instance.AnimationHandler.AnimationActionQueue.Count > 0
            || CanonGameState == null || !CanonGameState.CurrentPlayer.IsHuman
            || (View.Instance.SelectionHandler != null && View.Instance.SelectionHandler.IsSelectingTarget()))
            return false;

        CueTestSetups.Override = setup;
        PlayHistoryHandler.Clear();
        ClearLevel();
        LoadLevel();
        return true;
    }

    /// <summary>Rebuilds the test chamber fight against a real enemy's deck, row and health on this floor (the legend's
    /// Enemy row), under the same rules as LoadCueTestSetup. Returns false when it can't now.</summary>
    public bool LoadChamberEnemy(ProgressionHandler.DeckName enemy, int floor)
    {
        if (AnimationHandler.IsAnimating || View.Instance.AnimationHandler.AnimationActionQueue.Count > 0
            || CanonGameState == null || !CanonGameState.CurrentPlayer.IsHuman
            || (View.Instance.SelectionHandler != null && View.Instance.SelectionHandler.IsSelectingTarget()))
        {
            Debug.Log("Test chamber: wait for the animations to finish on your turn");
            return false;
        }

        CueTestSetups.Off();
        ProgressionHandler.CurrentEnemy = enemy;
        ProgressionHandler.CurrentFightNumber = floor;
        ProgressionHandler.CurrentLevel = floor; // your health on that floor
        Acts.ActTwoThisRun = floor >= Acts.FirstActTwoFloor;
        PlayHistoryHandler.Clear();
        ClearLevel();
        LoadLevel();
        return true;
    }

    void OnGUI()
    {
        TestChamberControls.Draw(this, CurrentScreen == ScreenName.Game);
        if (!CaptureMode.HideDevOverlays && CanStartTestChamberFromHotkey())
            PlaytestMode.DrawLabel();
    }

    // Ctrl+Shift+F9 / Ctrl+Shift+F10: mark every Library entry discovered / forget them all (refreshes an open Library).
    // In the editor they also show / hide LibrarySettings.RevealAllInEditor for the session, so F10 shows the
    // undiscovered look even while that setting is on.
    private void HandleLibraryDevHotkeys()
    {
        bool chord = (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
            && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
        if (!chord) return;
        bool reveal = Input.GetKeyDown(KeyCode.F9), forget = Input.GetKeyDown(KeyCode.F10);
        if (!reveal && !forget) return;

        LibraryRecord.SetAll(reveal);
        EncounterRecord.SetAll(reveal);
        LibraryRecord.SetDevReveal(reveal);
        Debug.Log(reveal ? "Library: everything discovered." : "Library: discoveries cleared.");
        if (LibraryScreen.IsOpen) LibraryScreen.Instance.Refresh();
    }

    private bool CanStartTestChamberFromHotkey()
    {
        if (GameRunning || GamePaused) return false;
        return ScreenHandler.Instance != null
            && ScreenHandler.Instance.TryGetCurrentScreen(out var screen)
            && screen.Name == ScreenName.Start;
    }
#endif

    private void HandleEscapeKey()
    {
        // The bug report panel or a confirm dialog (e.g. the pause menu's Quit) closes first.
        if (BugReportDialog.Open != null)
        {
            BugReportDialog.Open.Close();
            return;
        }

        if (ConfirmDialog.Open != null)
        {
            ConfirmDialog.Open.Close();
            return;
        }

        if (DescentMenu.Current != null)
        {
            DescentMenu.Current.Close();
            return;
        }

        if (DescentStair.Current != null)
        {
            DescentStair.Current.Back();
            return;
        }

        if (CompendiumScreen.IsOpen)
        {
            CompendiumScreen.Instance.Close();
            return;
        }

        if (LibraryScreen.IsOpen)
        {
            LibraryScreen.Instance.Close();
            return;
        }

        if (ContentScrollView.IsActive)
        {
            if (CurrentScreen == ScreenName.Status)
                CloseStatusScreen();
            else
                HideContentScrollView();
            return;
        }

        if (OverworldMapView.IsOpen)
        {
            CloseMapView();
            return;
        }

        // Legacy SetActive viewers only. ViewPlayHistoryHandler sits on DeckViewerScreen,
        // which stays active while hidden, so activeSelf must not gate Escape.
        if (ContentScrollView.Instance == null)
        {
            if (DeckViewer != null && DeckViewer.gameObject.activeSelf)
            {
                HideDeckViewer();
                return;
            }

            if (ViewPlayHistoryHandler != null && ViewPlayHistoryHandler.gameObject.activeSelf)
            {
                HidePlayHistory();
                return;
            }
        }

        if (ScreenHandler.Instance.CurrentScreen != null
            && ScreenHandler.Instance.CurrentScreen.Name == ScreenName.Options)
        {
            LeaveOptions();
            return;
        }

        if (GamePaused)
        {

            UnPauseGame();
            return;
        }

        if (!CanOpenPauseMenu())
            return;

        PauseGame();
    }

    private bool CanOpenPauseMenu()
    {
        if (!isGameSetup)
            return false;

        switch (CurrentScreen)
        {
            case ScreenName.Start:
            case ScreenName.Blank:
            case ScreenName.Pause:
            case ScreenName.Options:
            case ScreenName.GameOver:
            case ScreenName.Success:
            case ScreenName.Tutorial:
                return false;
            default:
                return true;
        }
    }

    void OnDisable() // Called when exiting Play Mode
    {
        AlertCancelToken();
    }
    void OnApplicationQuit()
    {
        AlertCancelToken();
    }
    private void AlertCancelToken()
    {
        if (CancellationTokenSource != null)
        {
            CancellationTokenSource.Cancel(); // Request cancellation
            CancellationTokenSource.Dispose();
            CancellationTokenSource = null;
        }
    }

    private void FirstTimeSetup()
    {
        if (isGameSetup) return;

        ProgressionHandler = new ProgressionHandler();

        CardHandler.LoadCards();

        // This should be changed. We shouldn't save "PlayerStartingHealth" we should be saving PlayerDetails which stores everything
        if (Player1 == null)
        {
            Player1 = new HumanPlayer();
            ProgressionHandler.DeckName playerDeckName = IsTestChamber ? ProgressionHandler.DeckName.TestPlayer : ProgressionHandler.DeckName.PlayerStarterDeck;
            ProgressionHandler.LoadPlayer(Player1, playerDeckName);
            HumanPlayerDetails = Player1.PlayerDetails;
        }

        Player1 = new HumanPlayer();
        Player2 = new AIPlayer();
        CanonGameState = new GameState(Player1, Player2);
        ProgressionHandler = new ProgressionHandler();
        if (IsTestChamber)
            ProgressionHandler.SetupNextEnemy(true);

        isGameSetup = true;
    }
    private void LoadLevel()
    {
        opponentDefeatFadeStarted = false;
        opponentDefeatCompleted = false;
        HoldCombatCardRemoval = false;

        CardGainRewardHandler.gameObject.SetActive(false);
        RitualRewardHandler.gameObject.SetActive(false);
        if (TrinketRewardHandler != null)
            TrinketRewardHandler.gameObject.SetActive(false);
        GameField.SetActive(true);

        Player1 = new HumanPlayer();
        Player2 = new AIPlayer();
        int fightSeed = MetaRNG != null ? MetaRNG.Next(1, int.MaxValue) : GetRandomMetaSeed();
        CanonGameState = new GameState(Player1, Player2, fightSeed);
        BugReport.Step("Fight: " + (ProgressionHandler != null ? ProgressionHandler.GetCurrentFightDisplayName() : "?") + ", fight seed " + fightSeed);
        Player1.AttachToGameState(CanonGameState);
        Player2.AttachToGameState(CanonGameState);

        Player1.LoadDetails(HumanPlayerDetails, 0);
        Player1.FreeRituals = IsTestChamber;
        HubrisRules.OnFightStart(Player1);

        Player1.Init(0);

        ProgressionHandler.LoadEnemy(Player2);
        BossPhases.OnFightStart(ProgressionHandler.CurrentEnemy);
        RuleMarks.Ensure();
        ProtectedMarks.Ensure();
        ProgressionHandler.RecordLastFoughtEnemy();
        if (!IsTestChamber)
            EncounterRecord.Note(ProgressionHandler.CurrentEnemy);
        //Player2.LoadDeck(Player2.DeckBlueprint);
        Player2.Init(1);

        View.Instance.Setup();

        Player1.ApplyTrinketBuffs();
        Player2.ApplyTrinketBuffs();

        if (!IsTestChamber)
        {
            var startFightAction = new StartFightAction(ProgressionHandler.GetCurrentFightDisplayName());
            CanonGameState.ActionHandler.AddAction(startFightAction);
        }

        TutorialCombatScript.ArmForCurrentFight(Player1, Player2);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Test chamber cue bench (the legend's Setup row, TestChamberControls): the setup's rows, hands and buffs instead of the deck's own start.
        if (IsTestChamber && CueTestSetups.Active != null)
        {
            CueTestSetups.Apply(Player1, Player2);
            GameRunning = true;
            CurrentPlayer.StartTurn();
            CueTestSetups.AfterStart(Player1, Player2);
            return;
        }
#endif

        // Load Starting BattleRow
        LoadStartingBattleRow();

        GameRunning = true;

        Player1.DrawHand();
        Player2.DrawHand();
        CurrentPlayer.StartTurn();
    }


    public void ClearLevel()
    {
        HoldCombatCardRemoval = false;

        // Animations still queued for this fight would create card views after the clear,
        // and those views would still be on the board when the next fight loads.
        if (View.Instance != null && View.Instance.AnimationHandler != null)
            View.Instance.AnimationHandler.AnimationActionQueue.Clear();

        Player1.Clear();
        Player2.Clear();

        View.Instance.Clear();
    }
    public void StartNextLevel(bool useScreenTransition = true)
    {
        PlayHistoryHandler.Clear();
        float fadeOut = TakeHeartstringDepartureFadeOut();

        if (!IsTestChamber && OverworldMapController != null)
        {
            if (useScreenTransition)
                ReturnToOverworld(fadeOut);
            else
                ReturnToOverworldImmediate();
            return;
        }

        ProgressionHandler.SetupNextEnemy();
        View.Instance.DarknessHandler.SetDarkness();
        ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, ShowNextLevel);
        ApplyHeartstringDepartureFadeOut(transitionAnimation, fadeOut);
        View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);
    }

    private void ReturnToOverworld(float fadeOutDuration = -1f)
    {
        View.Instance.DarknessHandler.SetDarkness();
        ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, ReturnToOverworldImmediate);
        ApplyHeartstringDepartureFadeOut(transitionAnimation, fadeOutDuration);
        View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);
    }

    float TakeHeartstringDepartureFadeOut()
    {
        if (EventHandler == null)
            return -1f;

        return EventHandler.ConsumeHeartstringDepartureFadeOut();
    }

    // Halfway through this transition the hearing camera is turned off, which cuts a one-shot still playing.
    // Hold the fade-out until the strum has finished.
    static void ApplyHeartstringDepartureFadeOut(ScreenTransitionAnimation transitionAnimation, float fadeOutDuration)
    {
        if (fadeOutDuration <= 0f)
            return;

        transitionAnimation.FadeOutDuration = Mathf.Max(Screen.ScreenChangeDuration, fadeOutDuration);
    }

    private void ReturnToOverworldImmediate()
    {
        TearDownOverworldEncounter();
        OverworldMapController.ReturnToMap(_lastOverworldNodeEntered);
        CurrentScreen = ScreenName.Overworld;
        ScreenHandler.Instance.ShowScreen(ScreenName.Overworld);
        ShowStatusButton();
        SaveCurrentRun();
    }

    /// <summary>
    /// Called at the midpoint of the fade when leaving shop, events, etc. back to the overworld.
    /// </summary>
    void TearDownOverworldEncounter()
    {
        if (ShopHandler == null)
            ShopHandler = FindObjectOfType<ShopHandler>(true);

        if (ShopHandler != null && ShopHandler.gameObject.activeInHierarchy)
            ShopHandler.EndShop();

        if (TempleHandler == null)
            TempleHandler = FindObjectOfType<TempleHandler>(true);

        if (TempleHandler != null && TempleHandler.gameObject.activeInHierarchy)
            TempleHandler.EndTemple();

        if (EventHandler == null)
            EventHandler = FindObjectOfType<EventHandler>(true);

        if (EventHandler != null)
            EventHandler.CleanupEventPresentation();

        StyxHandler styxHandler = GetStyxHandler();
        if (styxHandler != null && styxHandler.gameObject.activeInHierarchy)
            styxHandler.EndStyx();

        if (ScreenHandler.Instance.TryGetScreen(ScreenName.SelectableDeckViewerScreen, out Screen deckScreen))
        {
            deckScreen.GetComponent<SelectableDeckViewerScreenHandler>()?.Hide();
            ScreenHandler.Instance.HideScreen(ScreenName.SelectableDeckViewerScreen, true);
        }

        ScreenHandler.Instance.HideScreen(ScreenName.Event, true);
        ScreenHandler.Instance.HideScreen(ScreenName.Styx, true);
        ScreenHandler.Instance.HideScreen(ScreenName.TrinketUnlock, true);
        ScreenHandler.Instance.HideScreen(ScreenName.TrinketRewardScreen, true);
        ScreenHandler.Instance.HideScreen(ScreenName.Game, true);
        if (TrinketRewardHandler != null && TrinketRewardHandler.gameObject.activeInHierarchy)
            TrinketRewardHandler.Hide();
        GameField.SetActive(false);
        SetMainCombatCameraActive(false);
    }

    void SetMainCombatCameraActive(bool active)
    {
        if (ScreenHandler.Instance == null
            || !ScreenHandler.Instance.TryGetScreen(ScreenName.Overworld, out Screen screen))
            return;

        OverworldScreen overworldScreen = screen as OverworldScreen;
        if (overworldScreen == null || overworldScreen.MainCamera == null)
            return;

        overworldScreen.MainCamera.gameObject.SetActive(active);
    }

    void FadeOverworldLegendOut()
    {
        if (ScreenHandler.Instance == null
            || !ScreenHandler.Instance.TryGetScreen(ScreenName.Overworld, out Screen screen))
            return;

        if (screen is OverworldScreen overworld)
            overworld.FadeLegendOut();
    }

    public void BeginEncounterFromOverworldNode(OverworldMapNode node)
    {
        if (node == null || IsTestChamber) return;

        _lastOverworldNodeEntered = node;
        BugReport.Step("Node: " + node.EncounterType);

        if (node.EncounterType == EncounterType.Temple || node.EncounterType == EncounterType.TutorialTemple)
        {
            if (node.EncounterType == EncounterType.Temple)
                ProgressionHandler.RegisterTempleEncounter();
            BeginTempleEncounter(node.EncounterType == EncounterType.TutorialTemple);
            return;
        }

        if (node.EncounterType == EncounterType.Market || node.EncounterType == EncounterType.TutorialMarket)
        {
            if (node.EncounterType == EncounterType.Market)
                ProgressionHandler.RegisterMarketEncounter();
            BeginShopEncounter(node.EncounterType == EncounterType.TutorialMarket);
            return;
        }

        // Styx = exchange deck/rituals/trinkets for everything removed this run (no combat).
        if (node.EncounterType == EncounterType.Styx)
        {
            ProgressionHandler.RegisterStyxEncounter();
            BeginStyxEncounter();
            return;
        }

        if (node.EncounterType == EncounterType.Event)
        {
            ProgressionHandler.RegisterEventEncounter();
            if (EventHandler == null)
            {
                EventHandler = FindObjectOfType<EventHandler>(true);
            }

            if (EventHandler != null)
            {
                ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, () =>
                {
                    OverworldMapController.HideMap();
                    SetMainCombatCameraActive(false);
                    CurrentScreen = ScreenName.Event;
                    ScreenHandler.Instance.ShowScreen(ScreenName.Event, true, true);
                    ScreenHandler.Instance.HideScreen(ScreenName.PlayHistoryButton, true);
                    ShowStatusButton();
                    EventHandler.BeginRandomEvent(() => StartNextLevel(), node.Waiting);
                }, () => {}, FadeOverworldLegendOut);
                View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);
            }
            else
                Debug.LogError("Controller: EventHandler is not assigned and none was found in the scene. Assign the EventHandler component on the Controller.");
            return;
        }

        int fightNumber = Mathf.Max(1, node.R);
        if (node.EncounterType == EncounterType.TutorialCombat1)
            ProgressionHandler.SetupScriptedEncounter(ProgressionHandler.DeckName.TutorialCombat1);
        else if (node.EncounterType == EncounterType.TutorialCombat2)
            ProgressionHandler.SetupScriptedEncounter(ProgressionHandler.DeckName.TutorialCombat2);
        else if (ProgressionHandler.TryGetBossDeckName(node.EncounterType, out _))
            ProgressionHandler.SetupBossEncounter(node.EncounterType, fightNumber);
        else
            ProgressionHandler.SetupNextCombatEnemy(fightNumber, node.Waiting);

        EncounterType begunEncounter = node.EncounterType;
        ScreenTransitionAnimation combatTransitionAnimation = new ScreenTransitionAnimation(null, () =>
        {
            OverworldMapController.HideMap();
            CurrentScreen = ScreenName.Game;
            ScreenHandler.Instance.ShowScreen(ScreenName.Game, true, true);
            // ScreenHandler.Instance.ShowScreen(ScreenName.DeckScreenButton, false, false);
            ScreenHandler.Instance.ShowScreen(ScreenName.PlayHistoryButton, false, false);
            TutorialDirector.Raise(TutorialTrigger.EncounterBegan, begunEncounter);
            LoadLevel();
        }, () => { }, FadeOverworldLegendOut);
        View.Instance.AnimationHandler.AddAnimationActionToQueue(combatTransitionAnimation);
    }

    private void BeginTempleEncounter(bool scriptedTutorial = false)
    {
        if (TempleHandler == null)
            TempleHandler = FindObjectOfType<TempleHandler>(true);

        if (TempleHandler == null)
        {
            Debug.LogError("Controller: TempleHandler is not assigned and none was found in the scene.");
            return;
        }

        ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, () =>
        {
            OverworldMapController.HideMap();
            GameField.SetActive(false);
            SetMainCombatCameraActive(false);
            CurrentScreen = ScreenName.Temple;
            ScreenHandler.Instance.ShowScreen(ScreenName.Temple, true, true);
            ScreenHandler.Instance.HideScreen(ScreenName.PlayHistoryButton, true);
            ShowStatusButton();
            if (scriptedTutorial)
                TutorialDirector.Raise(TutorialTrigger.EncounterBegan, EncounterType.TutorialTemple);
            TempleHandler.BeginTempleSacrifice(scriptedTutorial ? TutorialScript.SacrificeBatches() : null);
        }, () => { }, FadeOverworldLegendOut);
        View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);
    }

    private void BeginStyxEncounter()
    {
        StyxScreenHandler styxScreenHandler = GetStyxScreenHandler();
        if (styxScreenHandler == null)
        {
            Debug.LogError("Controller: No StyxScreenHandler found in the scene.");
            StartNextLevel();
            return;
        }

        // Status stays unavailable for the whole crossing; returning to the overworld shows it again
        HideStatusButton();

        ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, () =>
        {
            OverworldMapController.HideMap();
            GameField.SetActive(false);
            SetMainCombatCameraActive(false);
            CurrentScreen = ScreenName.Styx;
            ScreenHandler.Instance.ShowScreen(ScreenName.Styx, true, true);
            ScreenHandler.Instance.HideScreen(ScreenName.PlayHistoryButton, true);
            styxScreenHandler.BeginStyx();
        }, () => { }, FadeOverworldLegendOut);
        View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);
    }

    private void BeginShopEncounter(bool scriptedTutorial = false)
    {
        if (ShopHandler == null)
            ShopHandler = FindObjectOfType<ShopHandler>(true);

        if (ShopHandler == null)
        {
            Debug.LogError("Controller: ShopHandler is not assigned and none was found in the scene.");
            StartNextLevel();
            return;
        }

        ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, () =>
        {
            OverworldMapController.HideMap();
            GameField.SetActive(false);
            SetMainCombatCameraActive(false);
            CurrentScreen = ScreenName.Shop;
            ScreenHandler.Instance.ShowScreen(ScreenName.Shop, true, true);
            ScreenHandler.Instance.HideScreen(ScreenName.PlayHistoryButton, true);
            ShowStatusButton();
            if (scriptedTutorial)
            {
                TutorialDirector.Raise(TutorialTrigger.EncounterBegan, EncounterType.TutorialMarket);
                ShopHandler.BeginShop(TutorialScript.MarketCards(), TutorialScript.MarketTrinkets());
            }
            else
                ShopHandler.BeginShop();
        }, () => { }, FadeOverworldLegendOut);
        View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);
    }

    private void ShowNextLevel()
    {
        // A god's reward continues straight into the next fight (in runs the overworld teardown does this).
        if (TrinketRewardHandler != null && TrinketRewardHandler.gameObject.activeInHierarchy)
        {
            TrinketRewardHandler.Hide();
            ScreenHandler.Instance.HideScreen(ScreenName.TrinketRewardScreen, true);
        }

        LoadLevel();
        // The test chamber has no fight banner to lift the darkness StartNextLevel set (as StartTestChamber does).
        if (IsTestChamber)
            View.Instance.DarknessHandler.SetDarkness(0);

        CurrentScreen = ScreenName.Game;

        ScreenHandler.Instance.HideScreen(ScreenName.CardGainRewards, true);
        ScreenHandler.Instance.HideScreen(ScreenName.CardRemovalRewards, true);
        ScreenHandler.Instance.HideScreen(ScreenName.RitualRewards, true);
        ScreenHandler.Instance.HideScreen(ScreenName.Temple, true);
        ScreenHandler.Instance.HideScreen(ScreenName.Shop, true);
        // ScreenHandler.Instance.ShowScreen(ScreenName.DeckScreenButton, false, false);
        ScreenHandler.Instance.ShowScreen(ScreenName.PlayHistoryButton, false, false);
        ScreenHandler.Instance.ShowScreen(ScreenName.Game, true, false);
    }
    public void TryEndTurn()
    {
        if (CanonGameState.CurrentPlayer.IsHuman)
        {
            var endTurnAction = new TryEndTurnAction(CanonGameState.CurrentPlayer);
            CanonGameState.ActionHandler.AddAction(endTurnAction);
            //CanonGameState.EndTurn();
        }
    }

    public void DiscardPlayerHand()
    {
        if (CanonGameState.CurrentPlayer.IsHuman)
        {
            CanonGameState.CurrentPlayer.DiscardHand();
        }
    }

    public Player GetOtherPlayer(Player player)
    {
        return player == Player1 ? Player2 : Player1;
    }

    public void RestartGame()
    {

        View.ClearPools();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Set by the defeat and victory screens' second button; the reloaded scene picks it up in Start.
    enum AfterRestart { Menu, NewRun, Tutorial }
    static AfterRestart afterRestart;

    /// <summary>Straight into another run (the tutorial again, if that was the run and it was lost), without stopping at the menu.</summary>
    public void PlayAgain()
    {
        afterRestart = IsTutorialRun && CurrentScreen != ScreenName.Success ? AfterRestart.Tutorial : AfterRestart.NewRun;
        RestartGame();
    }

    // Options opens from the pause menu or the start menu; Back returns to whichever it came from.
    bool optionsOpenedFromStart;

    /// <summary>True while the Options screen is open over the main menu (the altar stays shown behind it).</summary>
    public bool OptionsOpenFromStart => optionsOpenedFromStart
        && ScreenHandler.Instance != null
        && ScreenHandler.Instance.TryGetScreen(ScreenName.Options, out Screen options)
        && options.IsActive;

    /// <summary>True on the overworld map, where the run has just been saved (the pause menu's leave prompts use it).</summary>
    public bool IsOnMap => CurrentScreen == ScreenName.Overworld;

    public void GoToOptions()
    {
        optionsOpenedFromStart = ScreenHandler.Instance.CurrentScreen != null
            && ScreenHandler.Instance.CurrentScreen.Name == ScreenName.Start;
        // The screen's backdrop: from the pause menu, the still taken as the game paused; from the main menu, one taken now.
        if (optionsOpenedFromStart)
            StartCoroutine(CaptureThenShowOptions());
        else
            ScreenHandler.Instance.ShowScreen(ScreenName.Options, true);
    }

    IEnumerator CaptureThenShowOptions()
    {
        yield return BugReport.CaptureAtEndOfFrame();
        ScreenHandler.Instance.ShowScreen(ScreenName.Options, true);
    }

    /// <summary>The Options screen's Back button (and Escape there).</summary>
    public void LeaveOptions()
    {
        if (!optionsOpenedFromStart)
        {
            GoToPause();
            return;
        }

        ScreenHandler.Instance.HideScreen(ScreenName.Options, true);
        ScreenHandler.Instance.ShowScreen(ScreenName.Start, true);
        RefreshStartMenu();
    }
    // The compendium opens over whatever is showing. Over the main menu it hides the Start screen (as Options does)
    // so the altar's hand unlocks when the Start screen comes back.
    bool compendiumOpenedFromStart;

    /// <summary>True while the compendium is open over the main menu (the altar stays shown behind it).</summary>
    public bool CompendiumOpenFromStart => compendiumOpenedFromStart && CompendiumScreen.IsOpen;

    /// <summary>
    /// Opens the compendium at <paramref name="pageId"/> (null: the page last read). Used by the pause menu, the
    /// main menu's Compendium card and every ? button (<see cref="CompendiumLink"/>).
    /// </summary>
    public void OpenCompendium(string pageId = null)
    {
        CompendiumScreen compendium = CompendiumScreen.Instance;
        if (compendium == null)
        {
            Debug.LogWarning("No CompendiumScreen in the scene.");
            return;
        }
        if (CompendiumScreen.IsOpen)
        {
            if (!string.IsNullOrEmpty(pageId)) compendium.ShowPage(pageId);
            return;
        }

        // Over the Library (its ? button) the book just sits on top of it, even if the Library is over the main menu:
        // hiding/showing the Start screen here would hide the Library underneath (ShowScreen hides every screen).
        bool fromStart = ScreenHandler.Instance.CurrentScreen != null
            && ScreenHandler.Instance.CurrentScreen.Name == ScreenName.Start
            && !LibraryScreen.IsOpen;
        if (!fromStart)
        {
            compendium.Open(pageId);
            return;
        }

        compendiumOpenedFromStart = true;
        ScreenHandler.Instance.HideScreen(ScreenName.Start, true);
        compendium.Open(pageId, () =>
        {
            compendiumOpenedFromStart = false;
            // Only if nothing moved the game on meanwhile (e.g. a dev shortcut starting a combat).
            if (ScreenHandler.Instance.CurrentScreen == null || ScreenHandler.Instance.CurrentScreen.Name != ScreenName.Start)
                return;
            ScreenHandler.Instance.ShowScreen(ScreenName.Start, true);
            RefreshStartMenu();
        });
    }

    /// <summary>
    /// Opens the Library (the pause menu's Library button). From the compendium use
    /// <see cref="CompendiumScreen.OpenLibrary"/>, which comes back to the book when the Library closes.
    /// </summary>
    public void OpenLibrary() => OpenLibrary(null);

    public void OpenLibrary(System.Action closed)
    {
        if (LibraryScreen.Instance == null)
        {
            Debug.LogWarning("No LibraryScreen in the scene.");
            closed?.Invoke();
            return;
        }
        if (LibraryScreen.IsOpen) return;
        LibraryScreen.Instance.Open(closed);
    }

    public void GoToPause()
    {
        ScreenHandler.Instance.HideScreen(ScreenName.Options, true);
        ScreenHandler.Instance.ShowScreen(ScreenName.Pause, true);
    }
    public void GoToStartScreen()
    {
        CurrentScreen = ScreenName.Blank;
        HideStatusButton();

        ScreenHandler.Instance.HideScreen(ScreenName.Blank, true);
        // Hide the rest instantly: the altar menu is 3D under the UI, so a fading screen (e.g. combat's) would show over it.
        ScreenHandler.Instance.ShowScreen(ScreenName.Start, true, true, true);
        RefreshStartMenu();
        if (View.Instance != null && View.Instance.AudioHandler != null)
            View.Instance.AudioHandler.PlayMenuMusic();
    }
    public void StartGame()
    {
        IsTutorialRun = false;
        TutorialDirector.Reset();
        RunSeed = UnityEngine.Random.Range(1, int.MaxValue);
        starterSeed = RunSeed;
        MetaRNG = new CustomRandom(RunSeed);
        BugReport.Step("New run: seed " + RunSeed + (IsTestChamber ? " (test chamber)" : "")
            + (Descents.ThisRun != Descent.None ? ", " + Descents.ThisRun + " Descent" : "") + ", version " + Application.version);
        RunHeartStrings = Player.StartingHeartStrings;
        StyxRunState.Reset();
        EncounteredEventsThisRun.Clear();
        SacrificedFollowers.Clear();
        HubrisRules.OnRunStart(IsTestChamber);
        FirstTimeSetup();
        BossBoons.OnRunStart(IsTestChamber);

        if (!IsTestChamber && OverworldMapController != null)
        {
            OverworldMapController.SetupOverworldForNewRun(new CustomRandom(RunSeed));
        }

        CurrentScreen = ScreenName.Game;

        ScreenHandler.Instance.HideScreen(ScreenName.Start);
        // ScreenHandler.Instance.HideScreen(ScreenName.StarterBundle);
        // ScreenHandler.Instance.ShowScreen(ScreenName.Game, true, false);
        // ScreenHandler.Instance.ShowScreen(ScreenName.PlayHistoryButton, false, false);

        if (IsTestChamber)
        {
            ScreenHandler.Instance.HideScreen(ScreenName.Blank);
            ScreenHandler.Instance.ShowScreen(ScreenName.Game, false, false);
            View.Instance.DarknessHandler.SetDarkness(0);
            LoadLevel();
        }
        else if (OverworldMapController != null)
        {
            ShowOverworldFromMenu();
        }
        else
        {
            ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, HideStarterBundles);
            View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);
            LoadLevel();
        }
    }
    private void HideStarterBundles()
    {
        StarterBundleHandler.Hide();
        ScreenHandler.Instance.HideScreen(ScreenName.StarterBundle, true);
        View.Instance.DarknessHandler.SetDarkness();
    }
    public void StartTestChamber()
    {
        IsTestChamber = true;
        Descents.Resume(Descent.None);

        CurrentScreen = ScreenName.Game;

        StartGame();
    }
    private void GoToGameOverScreen()
    {
        BugReport.Step("Run lost");
        DeleteRunSave();
        CurrentScreen = ScreenName.GameOver;
        HideStatusButton();
        ScreenHandler.Instance.HideScreen(ScreenName.PlayHistoryButton, true);

        ScreenHandler.Instance.ShowScreen(ScreenName.GameOver);
    }
    /// <summary>
    /// Fades out of the temple sacrifice, then opens the ritual rewards once the screen is black.
    /// If this runs inside the fade that opened the temple, that fade already covers the swap.
    /// </summary>
    public void ContinueFromTempleSacrifice()
    {
        if (View.Instance == null || AnimationHandler.IsAnimating)
        {
            OpenRitualRewardsAfterTemple();
            return;
        }

        ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, OpenRitualRewardsAfterTemple);
        View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);
    }

    void OpenRitualRewardsAfterTemple()
    {
        if (TempleHandler != null)
            TempleHandler.EndTemple();

        if (IsTutorialRun)
        {
            var rewards = TutorialScript.TempleRitualRewards();
            GoToRitualRewardScreen(rewards.top, rewards.bottom);
        }
        else
            GoToRitualRewardScreen();
    }

    public void GoToRitualRewardScreen()
    {
        GoToRitualRewardScreen(null, null);
    }

    public void GoToRitualRewardScreen(Ritual offeredTopReward, Ritual offeredBottomReward)
    {
        CurrentScreen = ScreenName.RitualRewards;

        GameField.SetActive(false);
        RitualRewardHandler.gameObject.SetActive(true);
        RitualRewardHandler.Load(
            ProgressionHandler.CurrentLevel,
            HumanPlayerDetails.MajorRituals[0],
            HumanPlayerDetails.MinorRituals[0],
            offeredTopReward,
            offeredBottomReward);
        ScreenHandler.Instance.HideScreen(ScreenName.Event, true);
        ScreenHandler.Instance.ShowScreen(ScreenName.RitualRewards);
        ShowStatusButton();
        TutorialDirector.Raise(TutorialTrigger.RitualRewardsShown);
    }
    public void GoToCardGainRewardScreen()
    {
        CurrentScreen = ScreenName.CardGainRewards;

        GameField.SetActive(false);
        CardGainRewardHandler.gameObject.SetActive(true);
        CardGainRewardHandler.Load(ProgressionHandler.CurrentLevel);

        //ScreenHandler.Instance.HideScreen(ScreenName.DeckScreenButton, true);
        ScreenHandler.Instance.HideScreen(ScreenName.PlayHistoryButton, true);
        ScreenHandler.Instance.ShowScreen(ScreenName.CardGainRewards);
        ShowStatusButton();
        TutorialDirector.Raise(TutorialTrigger.CardRewardsShown, TutorialCombatScript.ActiveEncounter);
    }

    public void OnNewRun()
    {
        GoToStarterBundleScreen();
    }

    /// <summary>Sets up a new run, starting with the devotions. No Descent given: the furthest one that's open.</summary>
    public void GoToStarterBundleScreen(Descent descent = Descent.None)
    {
        IsTutorialRun = false;
        Descents.Begin(descent);
        HubrisRules.OnRunStart(testChamber: false); // the devotions and the trinket pool below depend on it
        CurrentScreen = ScreenName.StarterBundle;

        FirstTimeSetup();

        ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, () =>
        {
            ScreenHandler.Instance.HideScreen(ScreenName.Start, true);
            ScreenHandler.Instance.ShowScreen(ScreenName.StarterBundle, true, false);
            // ScreenHandler.Instance.ShowScreen(ScreenName.DeckScreenButton, true, false);
            ShowStatusButton();

            GameField.SetActive(false);
            StarterBundleHandler.gameObject.SetActive(true);
            StarterBundleHandler.Load();
        }, () => {});
        View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);

        //ScreenHandler.Instance.ShowScreen(ScreenName.PlayHistoryButton, false, false);
    }

    public void PauseGame()
    {
        if (GamePaused)
            return;

        GamePaused = true;
        // The menu shows once this frame has been captured, so a bug report sent from it has a screenshot of the game.
        pauseScreenPending = true;
        pauseRequestedFrame = Time.frameCount;
        StartCoroutine(CaptureThenShowPause());
    }

    bool pauseScreenPending;
    int pauseRequestedFrame;

    IEnumerator CaptureThenShowPause()
    {
        yield return BugReport.CaptureAtEndOfFrame();
        ShowPendingPauseScreen();
    }

    // Also called from Update a few frames on, in case end-of-frame never comes (an editor Game view that isn't drawing).
    void ShowPendingPauseScreen()
    {
        if (!pauseScreenPending)
            return;
        pauseScreenPending = false;
        if (GamePaused)
            ScreenHandler.Instance.ShowScreen(ScreenName.Pause, true, true, true);
    }

    public void UnPauseGame()
    {
        if (!GamePaused)
            return;

        if (ConfirmDialog.Open != null)
            ConfirmDialog.Open.Close();
        if (BugReportDialog.Open != null)
            BugReportDialog.Open.Close();
        pauseScreenPending = false;
        GamePaused = false;
        ScreenHandler.Instance.HideScreen(ScreenName.Pause, true);
        ScreenHandler.Instance.HideScreen(ScreenName.Options, true);
        RestoreScreenAfterUnpause();
    }

    private void RestoreScreenAfterUnpause()
    {
        GameField.SetActive(CurrentScreen == ScreenName.Game && GameRunning);

        ScreenHandler.Instance.ShowScreen(CurrentScreen, true, true);

        switch (CurrentScreen)
        {
            case ScreenName.Game:
                // ScreenHandler.Instance.ShowScreen(ScreenName.DeckScreenButton, true, false);
                ScreenHandler.Instance.ShowScreen(ScreenName.PlayHistoryButton, true, false);
                break;
            case ScreenName.Status:
                GetStatusScreenHandler()?.Open();
                break;
            case ScreenName.StarterBundle:
                // ScreenHandler.Instance.ShowScreen(ScreenName.DeckScreenButton, true, false);
                ShowStatusButton();
                break;
            default:
                if (ScreenSupportsStatusButton(CurrentScreen))
                    ShowStatusButton();
                break;
        }
    }
    public void QuitGame()
    {
#if UNITY_STANDALONE
        Application.Quit();
#endif
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
    public void HideStarterBundleScreen()
    {
        ScreenHandler.Instance.HideScreen(ScreenName.StarterBundle);
    }

    /// <summary>The enemy is down but the fight isn't over: something is about to take its place (HubrisRules, BossPhases).</summary>
    static bool EnemyDeathHeld => HubrisRules.HoldsEnemyDeath || BossPhases.HoldsEnemyDeath;

    public bool CheckForPlayerDeath()
    {
        if (opponentDefeatFadeStarted)
            return true;

        if (CurrentScreen != ScreenName.Game) return false;

        if (Player1.Health <= 0)
        {
            HubrisRules.OnFightEnded(won: false);
            LayHandToRest();
            ClearLevel();
            GameRunning = false;
            FadeOutCombatMusic();

            GoToGameOverScreen();
            Player1.Health = 1;
            return true;
        }
        else if (Player2.Health <= 0 && !EnemyDeathHeld)
        {
            BeginOpponentDefeatFade();
            return true;
        }

        return false;
    }

    // The board stops updating when a fight ends: without this a hovered card stays raised over what follows.
    static void LayHandToRest()
    {
        View.Instance.SelectionHandler.CurrentHover = null;
        View.Instance.Player1.HandHandler.UpdateHand();
    }

    // The live opponent has been killed. Card views stay until the defeat fade is black.
    public void HoldCombatCardsForDefeat()
    {
        if (opponentDefeatCompleted || CurrentScreen != ScreenName.Game)
            return;
        // A Hecatomb's god, or the Unseen, is coming to take the enemy's place: no defeat yet.
        if (EnemyDeathHeld)
            return;
        if (Player1 != null && Player1.Health <= 0)
            return;

        HoldCombatCardRemoval = true;
    }

    public void ReleaseCombatCardHoldIfDefeatNotStarted()
    {
        if (opponentDefeatFadeStarted)
            return;

        HoldCombatCardRemoval = false;
    }

    // The combat track fades out; the menu track fades in after it and plays until the next combat.
    void FadeOutCombatMusic()
    {
        if (View.Instance != null && View.Instance.AudioHandler != null)
            View.Instance.AudioHandler.FadeToMenuMusicAfterCombat();
    }

    /// <summary>The enemy has been beaten and the board is on its way out: nothing on it reacts to the mouse.</summary>
    public bool FightWonEnding => opponentDefeatFadeStarted && CurrentScreen == ScreenName.Game;

    // Starts the fade as soon as the killing blow's flames do. The board stays up until the overlay is black.
    public void BeginOpponentDefeatFade()
    {
        if (opponentDefeatFadeStarted || CurrentScreen != ScreenName.Game)
            return;
        if (EnemyDeathHeld)
            return;
        if (Player1 != null && Player1.Health <= 0)
            return;
        if (Player2 == null || Player2.Health > 0)
            return;
        if (View.Instance == null || View.Instance.AnimationHandler == null)
            return;

        opponentDefeatFadeStarted = true;
        // Triggers still waiting to play would go off over the enemy's death.
        View.Instance.AnimationHandler.DropQueued();
        HubrisRules.OnFightEnded(won: true);
        HoldCombatCardRemoval = true;
        GameRunning = false;
        FadeOutCombatMusic();
        Player2.Health = 1;
        View.Instance.TurnIsEnding = false;
        View.Instance.WaitingForTurnBanner = false;
        View.Instance.DoingEndOfTurnActions = false;
        LayHandToRest();

        // A god beaten (Hubris): "{God} relents" over the board, then the fade to its reward (GodRewards).
        if (GodRewards.Pending != null)
        {
            GodRewards.PlayRelents(GodRewards.Pending.God, () =>
                View.Instance.AnimationHandler.PlayAlongsideCurrent(new ScreenTransitionAnimation(null, FinishOpponentDefeat)));
            return;
        }

        if (AltarDrop != null && AltarDrop.CanPlay && WillOfferCardRewardAfterFight())
        {
            AltarDrop.Play(CompleteOpponentDefeat);
            return;
        }

        ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, FinishOpponentDefeat);
        View.Instance.AnimationHandler.PlayAlongsideCurrent(transitionAnimation);
    }

    // True when winning this fight leads straight to the card reward screen: the same branches as
    // ApplyPostEncounterProgression, without unlocking anything.
    bool WillOfferCardRewardAfterFight()
    {
        ProgressionHandler.DeckName enemy = ProgressionHandler.CurrentEnemy;
        if (enemy == ProgressionHandler.DeckName.Fates && !StyxUnlocks.StringsOfFateUnlocked)
            return false;
        if (enemy == ProgressionHandler.DeckName.TheGate && !StyxUnlocks.GatesBeyondUnlocked)
            return false;
        if (enemy == ProgressionHandler.DeckName.Throne)
            return false;
        if (enemy == ProgressionHandler.DeckName.Archiereus && IsTutorialRun)
            return false;
        return !ProgressionHandler.IsCurrentEnemyBoss();
    }

    void FinishOpponentDefeat()
    {
        if (BlankScreenAlpha() >= 1f)
        {
            CompleteOpponentDefeat();
            return;
        }

        StartCoroutine(CompleteOpponentDefeatWhenBlack());
    }

    IEnumerator CompleteOpponentDefeatWhenBlack()
    {
        // Halfway lines up with the fade, but the overlay alpha ticks in Screen.Update.
        // Wait until that black is actually opaque before taking the cards away.
        float elapsed = 0f;
        float previousAlpha = BlankScreenAlpha();
        while (BlankScreenAlpha() < 1f && elapsed < ScreenTransitionAnimation.HalfwayPauseDuration)
        {
            float alpha = BlankScreenAlpha();
            // The overlay has started fading back in, so swap while it is still black.
            if (alpha < previousAlpha)
                break;

            previousAlpha = alpha;
            elapsed += Time.deltaTime;
            yield return null;
        }

        CompleteOpponentDefeat();
    }

    void CompleteOpponentDefeat()
    {
        if (opponentDefeatCompleted)
            return;

        opponentDefeatCompleted = true;
        BugReport.Step("Fight won");

        ClearLevel();
        ProgressToNextLevel();
    }

    private void ProgressToNextLevel()
    {
        // After winning a fight (combat or boss).
        ApplyPostEncounterProgression(offerCardPackReward: true);
    }

    /// <summary>
    /// Called when the non-combat temple flow finishes (removal + ritual UI). No extra card pack unless trinket tier says so.
    /// </summary>
    public void OnOverworldRitualNodeRewardsComplete()
    {
        ApplyPostEncounterProgression(offerCardPackReward: false);
    }

    /// <summary>The boss just beaten is the end of the road: the Throne, or the last boss of this Descent.</summary>
    bool RunIsWon => Descents.EndsWith(ProgressionHandler.CurrentEnemy);

    void ApplyPostEncounterProgression(bool offerCardPackReward)
    {
        // Settled before anything is shown: leaving from here on must not bring the last boss back.
        if (RunIsWon && !IsTestChamber)
        {
            Descents.NoteWin();
            DeleteRunSave();
        }

        if (TryShowStyxTrinketUnlock(offerCardPackReward))
            return;

        ApplyPostEncounterProgressionCore(offerCardPackReward);
    }

    /// <summary>
    /// The first time each boss falls, its boon is unlocked for good (BossBoons) and shown on the
    /// reveal screen before the usual post-encounter rewards. An act's boss also gives its boon for the
    /// rest of the run when the Descent goes on past it, unlocked before or not.
    /// </summary>
    private bool TryShowStyxTrinketUnlock(bool offerCardPackReward)
    {
        // The enemy stays the last one fought after a temple, so only a fight that was just won gives anything.
        if (IsTestChamber || !offerCardPackReward) return false;
        Trinket unlockedTrinket = BossBoons.UnlockFor(ProgressionHandler.CurrentEnemy);
        Trinket givenTrinket = BossBoons.GivenBy(ProgressionHandler.CurrentEnemy);
        if (unlockedTrinket == null && givenTrinket == null) return false;

        if (givenTrinket != null)
        {
            AddTrinket(givenTrinket);
            BugReport.Step("Boss boon given: " + givenTrinket.Name);
        }

        TrinketUnlockHandler.Reveal reveal = givenTrinket == null ? TrinketUnlockHandler.Reveal.Unlocked
            : unlockedTrinket == null ? TrinketUnlockHandler.Reveal.Given : TrinketUnlockHandler.Reveal.UnlockedAndGiven;
        GoToTrinketUnlockScreen(givenTrinket ?? unlockedTrinket, reveal,
            () => ApplyPostEncounterProgressionCore(offerCardPackReward, useScreenTransition: false));
        return true;
    }

    void ApplyPostEncounterProgressionCore(bool offerCardPackReward, bool useScreenTransition = true)
    {
        if (RunIsWon)
        {
            GameField.SetActive(false);
            SetMainCombatCameraActive(false);
            DeleteRunSave();
            CurrentScreen = ScreenName.Success;
            HideStatusButton();
            ScreenHandler.Instance.HideScreen(ScreenName.PlayHistoryButton, true);
            ScreenHandler.Instance.ShowScreen(ScreenName.Success);
            if (View.Instance != null && View.Instance.AudioHandler != null)
            {
                View.Instance.AudioHandler.StopMusic();
                View.Instance.AudioHandler.PlaySoundEffect(AudioHandler.SoundEffectType.VictoryFanfare);
            }
            return;
        }

        // A god's reward comes first; the fight's own follows it (ContinueFromGodReward comes back here).
        if (offerCardPackReward && GodRewards.Pending != null)
        {
            GoToGodReward();
            return;
        }

        if (ProgressionHandler.IsCurrentEnemyBoss())
        {
            if (offerCardPackReward && BossBoons.GivesTrinketPick(ProgressionHandler.CurrentEnemy))
            {
                GoToTrinketScreen();
                return;
            }
            StartNextLevel(useScreenTransition);
            return;
        }

        if (offerCardPackReward && ProgressionHandler.CurrentEnemy == ProgressionHandler.DeckName.Archiereus)
        {
            // Cards (its own mix, CardRewardOffers), then the trinket, then rituals. The tutorial's script has no cards here.
            AddHeartstrings(1);
            if (IsTutorialRun)
                GoToTrinketScreen();
            else
                GoToCardGainRewardScreen();
            return;
        }

        if (offerCardPackReward)
        {
            // Combat nodes: card gain only. Temple uses removal + rituals without a fight.
            GoToCardGainRewardScreen();
        }
        else
            StartNextLevel(useScreenTransition);
    }

    /// <summary>The card reward is taken or skipped: on to the map, or to the Archiereus's trinket.</summary>
    public void ContinueFromCardReward()
    {
        if (ProgressionHandler.CurrentEnemy != ProgressionHandler.DeckName.Archiereus)
        {
            StartNextLevel();
            return;
        }

        View.Instance.AnimationHandler.AddAnimationActionToQueue(new ScreenTransitionAnimation(null, () =>
        {
            ScreenHandler.Instance.HideScreen(ScreenName.CardGainRewards, true);
            GoToTrinketScreen();
        }));
    }

    public void AddCardsToPlayerDeck(List<Card> cards)
    {
        HumanPlayerDetails.DeckBlueprint[0].AddRange(cards);
    }
    public void SetRituals(Ritual topRitual, Ritual bottomRitual)
    {
        RecordReplacedRitual(HumanPlayerDetails.MajorRituals[0], topRitual);
        RecordReplacedRitual(HumanPlayerDetails.MinorRituals[0], bottomRitual);

        HumanPlayerDetails.MajorRituals[0] = topRitual;
        HumanPlayerDetails.MinorRituals[0] = bottomRitual;
    }

    /// <summary>Rituals swapped out for a different ritual count as removed for the Styx.</summary>
    private void RecordReplacedRitual(Ritual previousRitual, Ritual newRitual)
    {
        if (previousRitual == null) return;
        if (newRitual != null && newRitual.GetType() == previousRitual.GetType()) return;

        StyxRunState.RecordRemovedRitual(previousRitual);
    }

    /// <summary>Cards and rituals given up in a full deck swap count as sacrificed to the Styx.</summary>
    public void RecordSacrificedDeckAndRituals()
    {
        foreach (Card card in HumanPlayerDetails.DeckBlueprint[0])
            StyxRunState.RecordRemovedCard(card);

        StyxRunState.RecordRemovedRitual(HumanPlayerDetails.MajorRituals[0]);
        StyxRunState.RecordRemovedRitual(HumanPlayerDetails.MinorRituals[0]);
    }

    public void AddTrinket(Trinket trinket)
    {
        HumanPlayerDetails.Trinkets[0].Add(trinket);

        if (trinket is GatesBeyondTrinket)
            HumanPlayerDetails.CanSacrificeForHeartstrings = true;
    }

    public bool RemoveTrinket(Trinket trinket)
    {
        if (trinket == null) return false;
        if (!HumanPlayerDetails.Trinkets[0].Remove(trinket)) return false;

        StyxRunState.RecordRemovedTrinket(trinket);
        RefreshCanSacrificeForHeartstrings();
        return true;
    }

    private void RefreshCanSacrificeForHeartstrings()
    {
        HumanPlayerDetails.CanSacrificeForHeartstrings =
            HumanPlayerDetails.Trinkets[0].Exists(trinket => trinket is GatesBeyondTrinket);
    }

    /// <summary>Whether the hammer (Gates Beyond) can be used right now, and if not, why.</summary>
    public enum HammerState { Open, InFight, StyxIsNear }

    /// <summary>
    /// The hammer is closed during fights, and from the last boss before the Styx until the crossing: the river takes
    /// everything the player carries, so there it would trade things that are already lost.
    /// </summary>
    public HammerState GetHammerState()
    {
        ScreenName screen = CurrentScreen == ScreenName.Status ? _screenBeforeStatus : CurrentScreen;
        if (screen == ScreenName.Game) return HammerState.InFight;
        if (IsTestChamber || StyxRunState.HasCrossed || !Descents.HasStyx) return HammerState.Open;

        // The node being played (its rewards included), or the last one finished.
        int floor = _lastOverworldNodeEntered != null ? _lastOverworldNodeEntered.R : 0;
        if (OverworldMapController != null && OverworldMapController.CurrentNode != null)
            floor = Mathf.Max(floor, OverworldMapController.CurrentNode.R);
        return floor >= Acts.LastBossBeforeStyxFloor ? HammerState.StyxIsNear : HammerState.Open;
    }

    /// <summary>Gates Beyond: sacrifice a trinket to the Styx in exchange for a heartstring.</summary>
    public bool TrySacrificeTrinketForHeartstring(Trinket trinket)
    {
        if (!HumanPlayerDetails.CanSacrificeForHeartstrings || GetHammerState() != HammerState.Open) return false;
        if (!RemoveTrinket(trinket)) return false;

        AddHeartstrings(1);
        SyncHeartstringDisplays();
        return true;
    }

    /// <summary>Gates Beyond: sacrifice the major or minor ritual to the Styx in exchange for a heartstring.</summary>
    public bool TrySacrificeRitualForHeartstring(bool major)
    {
        if (!HumanPlayerDetails.CanSacrificeForHeartstrings || GetHammerState() != HammerState.Open) return false;

        Dictionary<int, Ritual> slot = major ? HumanPlayerDetails.MajorRituals : HumanPlayerDetails.MinorRituals;
        Ritual ritual = slot[0];
        if (ritual == null) return false;

        slot[0] = null;
        StyxRunState.RecordRemovedRitual(ritual);
        AddHeartstrings(1);
        SyncHeartstringDisplays();
        return true;
    }

    /// <summary>Keeps the run count, the combat player, and the heartstring readouts on the same number.</summary>
    public void SyncHeartstringDisplays()
    {
        if (Player1 != null && Player1.IsHuman)
        {
            Player1.CurrentHeartStrings = RunHeartStrings;
            if (View.Instance != null && View.Instance.Player1 != null)
                View.Instance.Player1.SetHeartStrings(RunHeartStrings, Player.MaxHeartStrings);
        }

        OverworldMapController?.RefreshHeartstrings();
        ShopHandler?.RefreshHeartstrings();
    }

    /// <summary>
    /// The River Styx exchange: the Styx deck/trinkets/chosen rituals become the player's,
    /// while everything the player carried joins the removed pool.
    /// </summary>
    public void ApplyStyxExchange(List<Ritual> chosenRituals)
    {
        if (chosenRituals == null) chosenRituals = new List<Ritual>();

        // Deck swap.
        List<Card> oldDeck = HumanPlayerDetails.DeckBlueprint[0];
        HumanPlayerDetails.DeckBlueprint[0] = StyxRunState.GetStyxDeck();
        StyxRunState.RemovedCards.Clear();
        foreach (Card card in oldDeck)
            StyxRunState.RecordRemovedCard(card);

        // Trinket swap. What a boss or a god gave stays with the player (BossBoons).
        List<Trinket> oldTrinkets = HumanPlayerDetails.Trinkets[0].FindAll(trinket => !BossBoons.CrossesStyx(trinket));
        List<Trinket> kept = HumanPlayerDetails.Trinkets[0].FindAll(BossBoons.CrossesStyx);
        HumanPlayerDetails.Trinkets[0] = kept;
        kept.AddRange(StyxRunState.RemovedTrinkets);
        StyxRunState.RemovedTrinkets.Clear();
        StyxRunState.RemovedTrinkets.AddRange(oldTrinkets);

        // Rituals: first chosen -> Major, second chosen -> Minor; old rituals join the pool.
        Ritual newMajor = chosenRituals.Count > 0 ? chosenRituals[0] : null;
        Ritual newMinor = chosenRituals.Count > 1 ? chosenRituals[1] : null;
        StyxRunState.RemovedRituals.Remove(newMajor);
        StyxRunState.RemovedRituals.Remove(newMinor);

        Ritual oldMajor = HumanPlayerDetails.MajorRituals[0];
        Ritual oldMinor = HumanPlayerDetails.MinorRituals[0];
        HumanPlayerDetails.MajorRituals[0] = newMajor;
        HumanPlayerDetails.MinorRituals[0] = newMinor;
        StyxRunState.RecordRemovedRitual(oldMajor);
        StyxRunState.RecordRemovedRitual(oldMinor);
        StyxRunState.HasCrossed = true;

        RefreshCanSacrificeForHeartstrings();
    }
    public void AddHeartstrings(int amount)
    {
        if (amount <= 0) return;

        RunHeartStrings = Mathf.Clamp(RunHeartStrings + amount, 0, Player.MaxHeartStrings);
    }

    public bool TrySpendHeartstrings(int amount)
    {
        if (amount <= 0) return true;
        if (RunHeartStrings < amount) return false;

        RunHeartStrings -= amount;
        return true;
    }
    public void RemoveCardsFromPlayerDeck(List<Card> cards)
    {
        foreach (Card card in cards)
        {
            if (card is Follower follower) SacrificedFollowers.Add(follower);

            if (HumanPlayerDetails.DeckBlueprint[0].Remove(card))
                StyxRunState.RecordRemovedCard(card);
        }
    }

    public void RemoveOneCardCopyFromPlayerDeck(string cardType)
    {
        List<Card> deck = HumanPlayerDetails.DeckBlueprint[0];
        for (int i = 0; i < deck.Count; i++)
        {
            if (deck[i].GetCardType() == cardType)
            {
                RemoveCardsFromPlayerDeck(new List<Card> { deck[i] });
                return;
            }
        }
    }

    private void LoadStartingBattleRow()
    {
        foreach (Follower follower in Player1.StartingBattleRow)
        {
            int index = Player1.BattleRow.Followers.Count;
            follower.Init(Player1);
            //follower.Owner.SummonFollower(follower, index, false);
            GameAction newAction = new SummonFollowerAction(follower, index, false);
            Player1.GameState.ActionHandler.AddAction(newAction);
            follower.PlayedThisTurn = false;
        }

        foreach (Follower follower in Player2.StartingBattleRow)
        {
            int index = Player2.BattleRow.Followers.Count;
            follower.Init(Player2);
            //follower.Owner.SummonFollower(follower, index, false);
            GameAction newAction = new SummonFollowerAction(follower, index, false);
            Player2.GameState.ActionHandler.AddAction(newAction);
            follower.PlayedThisTurn = false;
        }
    }

    public void LoadTutorial()
    {
        ScreenHandler.Instance.ShowScreen(ScreenName.Tutorial);
        TutorialHandler.Load();
    }
    public void LoadTutorialNew()
    {
        IsTutorialRun = true;
        IsTestChamber = false;
        Descents.Begin(Descent.First);
        TutorialDirector.Reset();
        HubrisRules.OnRunStart(testChamber: false); // before the trinket pool is made
        FirstTimeSetup();
        BeginFreshPlayerDeck();

        RunHeartStrings = Player.StartingHeartStrings;
        StyxRunState.Reset();
        EncounteredEventsThisRun.Clear();
        SacrificedFollowers.Clear();

        if (OverworldMapController != null)
            OverworldMapController.SetupOverworldForTutorialRun();

        ShowOverworldFromMenu();
    }

    void BeginFreshPlayerDeck()
    {
        ProgressionHandler = new ProgressionHandler();
        var temp = new HumanPlayer();
        ProgressionHandler.LoadPlayer(temp, ProgressionHandler.DeckName.PlayerStarterDeck);
        HumanPlayerDetails = temp.PlayerDetails;
    }

    void ShowOverworldFromMenu()
    {
        ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, () =>
        {
            HideStarterBundles();
            ScreenHandler.Instance.HideScreen(ScreenName.Start, true);
            ScreenHandler.Instance.HideScreen(ScreenName.StyxTrinketSelect, true);
            CurrentScreen = ScreenName.Overworld;
            ScreenHandler.Instance.ShowScreen(ScreenName.Overworld, true, false);
            ShowStatusButton();
            SaveCurrentRun();
        });
        View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);
    }

    public void ContinueRun()
    {
        if (!RunSave.TryLoad(out RunSaveData save))
        {
            RefreshStartMenu();
            return;
        }

        IsTutorialRun = save.isTutorialRun;
        IsTestChamber = false;
        BugReport.Step("Continue run: seed " + save.runSeed + (save.isTutorialRun ? " (tutorial)" : "") + ", version " + Application.version);
        TutorialDirector.Reset();
        FirstTimeSetup();
        BeginFreshPlayerDeck();
        if (!RunSave.Apply(save))
        {
            IsTutorialRun = false;
            RefreshStartMenu();
            return;
        }

        ShowOverworldFromMenu();
    }

    public void AbandonRun()
    {
        DeleteRunSave();
    }

    public void RefreshLoadedRunFlags()
    {
        RefreshCanSacrificeForHeartstrings();
    }

    void SaveCurrentRun()
    {
        if (IsTestChamber) return;
        if (OverworldMapController == null) return;

        RunSave.WriteFromCurrentRun();
        SaveIcon.Show();
    }

    void DeleteRunSave()
    {
        if (IsTestChamber) return;
        RunSave.Delete();
    }

    void RefreshStartMenu()
    {
        StartMenuHandler menu = FindObjectOfType<StartMenuHandler>(true);
        if (menu != null)
            menu.Refresh();
    }

    public void HideTutorial()
    {
        ScreenHandler.Instance.HideScreen(ScreenName.Tutorial);
        ScreenHandler.Instance.ShowScreen(ScreenName.Start);
        HideStatusButton();
        RefreshStartMenu();
    }
    public void ToggleDeckViewer()
    {
        if (IsContentScrollViewActive())
            HideContentScrollView();
        else
            LoadDeckViewer();
    }
    public void LoadDeckViewer()
    {
        ScreenHandler.Instance.HideScreen(CurrentScreen, true);
        // ScreenHandler.Instance.HideScreen(ScreenName.DeckScreenButton, true);
        ScreenHandler.Instance.HideScreen(ScreenName.PlayHistoryButton, true);

        List<Card> playerDeck = new List<Card>(HumanPlayerDetails.DeckBlueprint[0]);

        // Sort by Gold cost, then by type (Followers before Spells)
        playerDeck.Sort((a, b) =>
        {
            int costCompare = a.Costs[OfferingType.Gold].CompareTo(b.Costs[OfferingType.Gold]);
            if (costCompare != 0)
                return costCompare;

            // Followers before Spells
            bool aIsFollower = a is Follower;
            bool bIsFollower = b is Follower;
            if (aIsFollower && !bIsFollower) return -1;
            if (!aIsFollower && bIsFollower) return 1;
            return 0;
        });

        ScreenHandler.Instance.ShowScreen(ScreenName.DeckViewerScreen, true, false);

        if (ContentScrollView.Instance != null)
            ContentScrollView.ShowCards(playerDeck);
        else if (DeckViewer != null)
        {
            DeckViewer.gameObject.SetActive(true);
            DeckViewer.Load(playerDeck);
        }
    }
    public void BeginCopyCardFromDeck(System.Action<Card> onChosen)
    {
        if (ScreenHandler.Instance == null
            || !ScreenHandler.Instance.TryGetScreen(ScreenName.SelectableDeckViewerScreen, out Screen screen))
        {
            Debug.LogError("Controller: SelectableDeckViewerScreen is not in the scene.");
            onChosen?.Invoke(null);
            return;
        }

        SelectableDeckViewerScreenHandler picker = screen.GetComponent<SelectableDeckViewerScreenHandler>();
        if (picker == null)
            picker = screen.gameObject.AddComponent<SelectableDeckViewerScreenHandler>();

        List<Card> playerDeck = new List<Card>(HumanPlayerDetails.DeckBlueprint[0]);
        playerDeck.Sort((a, b) =>
        {
            int costCompare = a.Costs[OfferingType.Gold].CompareTo(b.Costs[OfferingType.Gold]);
            if (costCompare != 0)
                return costCompare;

            bool aIsFollower = a is Follower;
            bool bIsFollower = b is Follower;
            if (aIsFollower && !bIsFollower) return -1;
            if (!aIsFollower && bIsFollower) return 1;
            return 0;
        });

        ScreenHandler.Instance.ShowScreen(ScreenName.SelectableDeckViewerScreen, true, true);
        picker.Show(playerDeck, onChosen);
    }

    public void HideDeckViewer() => HideContentScrollView();
    public void HideContentScrollView()
    {
        if (ContentScrollView.Instance != null)
            ContentScrollView.Hide();

        ScreenHandler.Instance.HideScreen(ScreenName.DeckViewerScreen, true);
        ScreenHandler.Instance.HideScreen(ScreenName.PlayHistoryScreen, true);
        // Combat deck menu (DeckPileScreenHandler).
        if (ScreenHandler.Instance.TryGetScreen(ScreenName.DeckPileScreen, out Screen deckPileScreen))
            deckPileScreen.Exit(true);

        // Legacy SetActive path only; Screen-hosted handlers stay active while hidden.
        if (ContentScrollView.Instance == null)
        {
            if (DeckViewer != null && DeckViewer.gameObject.activeSelf)
            {
                DeckViewer.Exit();
                DeckViewer.gameObject.SetActive(false);
            }

            if (ViewPlayHistoryHandler != null && ViewPlayHistoryHandler.gameObject.activeSelf)
            {
                ViewPlayHistoryHandler.Exit();
                ViewPlayHistoryHandler.gameObject.SetActive(false);
            }
        }

        ScreenHandler.Instance.ShowScreen(CurrentScreen, true);
        if (CurrentScreen == ScreenName.Game)
        {
            ScreenHandler.Instance.ShowScreen(ScreenName.PlayHistoryButton, true, false);
            // ScreenHandler.Instance.ShowScreen(ScreenName.DeckScreenButton, true, false);
        }
    }
    bool IsContentScrollViewActive() => ContentScrollView.IsActive;
    public static int GetRandomMetaSeed()
    {
        //return 1; // For consistent testing
        return UnityEngine.Random.Range(0, 1000);
    }

    public void TogglePlayHistory()
    {
        if (IsContentScrollViewActive())
            HidePlayHistory();
        else
            LoadPlayHistory();
    }
    public void LoadPlayHistory()
    {
        ScreenHandler.Instance.HideScreen(CurrentScreen, true);
        // ScreenHandler.Instance.HideScreen(ScreenName.DeckScreenButton, true);
        ScreenHandler.Instance.HideScreen(ScreenName.PlayHistoryButton, true);

        List<PlayHistoryItem> items = PlayHistoryHandler.GetPlayHistoryItems();

        ScreenHandler.Instance.ShowScreen(ScreenName.PlayHistoryScreen, true, false);

        if (ContentScrollView.Instance != null)
            ContentScrollView.ShowPlayHistory(items);
        else if (ViewPlayHistoryHandler != null)
        {
            ViewPlayHistoryHandler.gameObject.SetActive(true);
            ViewPlayHistoryHandler.Load(items);
        }
    }
    public void HidePlayHistory() => HideContentScrollView();

    // The gods' anger under the rumble: a tremble, not a jolt (it runs for the whole fade to black). A share of the
    // screen's height, because the event's camera is far closer to its krater than the temple's is to the altar.
    const float RefusalShake = 0.006f;
    const float AltarDistance = 12f;

    public void BeginArchiereusEncounter(bool playRefusalRumble = false)
    {
        if (playRefusalRumble)
            StartCoroutine(RumbleUntilScreenIsBlack());

        int fightNumber = 1;
        if (_lastOverworldNodeEntered != null)
            fightNumber = Mathf.Max(1, _lastOverworldNodeEntered.R);

        ProgressionHandler.SetupArchiereusEncounter(fightNumber);

        Camera shakeCamera = null;
        float focusDistance = AltarDistance;
        if (CurrentScreen == ScreenName.Event && EventHandler != null)
        {
            shakeCamera = EventHandler.ActiveCamera;
            focusDistance = EventHandler.FocusDistance;
        }
        if (shakeCamera == null && TempleHandler != null)
            shakeCamera = TempleHandler.TempleCamera;
        if (shakeCamera == null
            && ScreenHandler.Instance != null
            && ScreenHandler.Instance.TryGetScreen(ScreenName.Temple, out Screen templeScreen))
            shakeCamera = templeScreen.Camera;

        ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, () =>
        {
            ScreenShakeHandler.StopShake();

            if (TempleHandler != null)
                TempleHandler.EndTemple();
            else
                ScreenHandler.Instance.HideScreen(ScreenName.Temple, true);

            if (EventHandler != null)
                EventHandler.CleanupEventPresentation();
            ScreenHandler.Instance.HideScreen(ScreenName.Event, true);

            if (OverworldMapController != null)
                OverworldMapController.HideMap();

            CurrentScreen = ScreenName.Game;
            ScreenHandler.Instance.ShowScreen(ScreenName.Game, true, true);
            ScreenHandler.Instance.ShowScreen(ScreenName.PlayHistoryButton, false, false);
            LoadLevel();
        }, null, () =>
        {
            if (shakeCamera != null)
            {
                float viewHeight = 2f * focusDistance * Mathf.Tan(shakeCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
                ScreenShakeHandler.Shake(shakeCamera, RefusalShake * viewHeight, Screen.ScreenChangeDuration);
            }
        });
        View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);
    }

    IEnumerator RumbleUntilScreenIsBlack()
    {
        AudioHandler audio = View.Instance != null ? View.Instance.AudioHandler : null;
        if (audio == null)
            yield break;

        audio.PlayRefusalRumble();
        yield return null;
        audio.CatchRefusalRumbleStart();

        // The blank overlay fades in on its own. Wait until that fade has actually reached opaque,
        // then drop the rumble. A stale full-black overlay (alpha already 1) does not count.
        float elapsed = 0f;
        float timeout = Screen.ScreenChangeDuration + ScreenTransitionAnimation.HalfwayPauseDuration + 2f;
        bool sawScreen = false;
        while (elapsed < timeout)
        {
            float alpha = BlankScreenAlpha();
            if (alpha < 1f)
                sawScreen = true;
            else if (sawScreen)
                break;

            elapsed += Time.deltaTime;
            yield return null;
        }

        audio.FadeOutRumble();
    }

    static float BlankScreenAlpha()
    {
        if (ScreenHandler.Instance == null
            || !ScreenHandler.Instance.TryGetScreen(ScreenName.Blank, out Screen blank)
            || blank.UIHolder == null)
            return 0f;

        return blank.UIHolder.alpha;
    }

    public void GoToTrinketScreen()
    {
        CurrentScreen = ScreenName.TrinketRewardScreen;

        GameField.SetActive(false);
        if (View.Instance != null)
            View.Instance.Clear();

        TrinketRewardHandler.gameObject.SetActive(true);
        TrinketRewardHandler.Load();

        ScreenHandler.Instance.HideScreen(ScreenName.PlayHistoryButton, true);
        ScreenHandler.Instance.ShowScreen(ScreenName.TrinketRewardScreen);
        ShowStatusButton();
    }

    /// <summary>
    /// The reward for beating a god (Hubris, GodRewards): the favour, the blessing pick and the anathema pick (the tutorial's:
    /// a plain trinket pick), as stages of the trinket reward screen. Its titles are inspector fields on TrinketRewardHandler.
    /// </summary>
    void GoToGodReward()
    {
        GodRewards.Reward reward = GodRewards.Pending;
        CurrentScreen = ScreenName.TrinketRewardScreen;

        GameField.SetActive(false);
        if (View.Instance != null)
            View.Instance.Clear();

        TrinketRewardHandler handler = TrinketRewardHandler;
        string fed = HubrisRules.DisplayName(reward.FedGod);
        bool twoFaces = BossBoons.Carrying<TwoFacesTrinket>();
        List<TrinketRewardHandler.Stage> stages = new List<TrinketRewardHandler.Stage>();
        if (reward.Favour != null)
            stages.Add(new TrinketRewardHandler.Stage { Title = string.Format(handler.FavourTitle, fed), Trinkets = new List<Trinket> { reward.Favour } });
        stages.Add(new TrinketRewardHandler.Stage { Trinkets = reward.Trinkets }); // the tutorial's: no title, so the screen's own
        stages.Add(new TrinketRewardHandler.Stage { Title = string.Format(handler.BlessingTitle, HubrisRules.DisplayName(reward.BlessingGod)), Trinkets = reward.Blessings, Take = twoFaces ? 2 : 1 });
        stages.Add(new TrinketRewardHandler.Stage { Title = string.Format(handler.AnathemaTitle, HubrisRules.DisplayName(reward.God)), Trinkets = reward.Anathemas, Take = twoFaces ? reward.Anathemas.Count : 1 });

        handler.gameObject.SetActive(true);
        ScreenHandler.Instance.HideScreen(ScreenName.PlayHistoryButton, true);
        ScreenHandler.Instance.ShowScreen(ScreenName.TrinketRewardScreen);
        ShowStatusButton();
        BugReport.Step("God reward shown");
        handler.LoadStages(stages, ContinueFromGodReward);
        TutorialDirector.Raise(TutorialTrigger.GodRewardShown, TutorialCombatScript.ActiveEncounter);
    }

    // The god took the place of an enemy whose own reward is still owed: cards, or the Archiereus's heartstring, cards, trinket and
    // rituals. A boss has none after its boon, and StartNextLevel's own transition takes the screen down
    // (TearDownOverworldEncounter in runs, ShowNextLevel in the test chamber): wrapping that in a second one left the next
    // fight's board dark.
    void ContinueFromGodReward()
    {
        GodRewards.ClearPending();
        if (ProgressionHandler.IsCurrentEnemyBoss())
        {
            StartNextLevel();
            return;
        }

        ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, () =>
        {
            if (TrinketRewardHandler != null)
                TrinketRewardHandler.Hide();
            ScreenHandler.Instance.HideScreen(ScreenName.TrinketRewardScreen, true);
            ApplyPostEncounterProgressionCore(offerCardPackReward: true, useScreenTransition: false);
        });
        View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);
    }

    public void ContinueFromTrinketReward()
    {
        // A boss's trinket is its last reward: on to the map, whose own transition takes the screen down.
        if (ProgressionHandler.IsCurrentEnemyBoss())
        {
            StartNextLevel();
            return;
        }

        ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, () =>
        {
            if (TrinketRewardHandler != null)
                TrinketRewardHandler.Hide();

            ScreenHandler.Instance.HideScreen(ScreenName.TrinketRewardScreen, true);
            GameField.SetActive(false);
            if (IsTutorialRun && ProgressionHandler.CurrentEnemy == ProgressionHandler.DeckName.Archiereus)
            {
                var rewards = TutorialScript.TempleRitualRewards();
                GoToRitualRewardScreen(rewards.top, rewards.bottom);
            }
            else
                GoToRitualRewardScreen();
        });
        View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);
    }

    // ---------------------------------------------------------------------
    // Styx feature: handler lookups (found in scene on demand, like ShopHandler).
    // ---------------------------------------------------------------------

    private StyxScreenHandler GetStyxScreenHandler()
    {
        if (_styxScreenHandler == null)
            _styxScreenHandler = FindObjectOfType<StyxScreenHandler>(true);
        return _styxScreenHandler;
    }

    private StyxHandler GetStyxHandler()
    {
        if (_styxHandler == null)
            _styxHandler = FindObjectOfType<StyxHandler>(true);
        return _styxHandler;
    }

    private TrinketUnlockHandler GetTrinketUnlockHandler()
    {
        if (_trinketUnlockHandler == null)
            _trinketUnlockHandler = FindObjectOfType<TrinketUnlockHandler>(true);
        return _trinketUnlockHandler;
    }

    private StyxTrinketSelectHandler GetStyxTrinketSelectHandler()
    {
        if (_styxTrinketSelectHandler == null)
            _styxTrinketSelectHandler = FindObjectOfType<StyxTrinketSelectHandler>(true);
        return _styxTrinketSelectHandler;
    }

    private StatusScreenHandler GetStatusScreenHandler()
    {
        if (_statusScreenHandler == null)
            _statusScreenHandler = FindObjectOfType<StatusScreenHandler>(true);
        return _statusScreenHandler;
    }

    /// <summary>Reveal screen for a boss boon that was unlocked, or given for this run; continues the reward flow afterwards.</summary>
    public void GoToTrinketUnlockScreen(Trinket trinket, TrinketUnlockHandler.Reveal reveal, Action onContinue)
    {
        TrinketUnlockHandler trinketUnlockHandler = GetTrinketUnlockHandler();
        if (trinketUnlockHandler == null)
        {
            Debug.LogError("Controller: No TrinketUnlockHandler found in the scene.");
            onContinue?.Invoke();
            return;
        }

        CurrentScreen = ScreenName.TrinketUnlock;

        GameField.SetActive(false);
        SetMainCombatCameraActive(false);

        ScreenHandler.Instance.HideScreen(ScreenName.PlayHistoryButton, true);
        ScreenHandler.Instance.ShowScreen(ScreenName.TrinketUnlock);
        trinketUnlockHandler.Show(trinket, reveal, onContinue);
    }

    /// <summary>Fades out through the blank screen before running post-trinket-unlock progression.</summary>
    public void ContinueFromTrinketUnlockScreen(Action onContinue)
    {
        ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, () =>
        {
            ScreenHandler.Instance.HideScreen(ScreenName.TrinketUnlock, true);
            GameField.SetActive(false);
            SetMainCombatCameraActive(false);
            onContinue?.Invoke();
        });
        View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);
    }

    /// <summary>
    /// Shown after the starting devotion pick when the player has unlocked Styx trinkets.
    /// The handler calls StartGame() once a choice is made.
    /// </summary>
    public void GoToStyxTrinketSelectScreen()
    {
        StyxTrinketSelectHandler styxTrinketSelectHandler = GetStyxTrinketSelectHandler();
        if (styxTrinketSelectHandler == null)
        {
            Debug.LogError("Controller: No StyxTrinketSelectHandler found in the scene.");
            StartGame();
            return;
        }

        CurrentScreen = ScreenName.StyxTrinketSelect;

        ScreenTransitionAnimation transitionAnimation = new ScreenTransitionAnimation(null, () =>
        {
            StarterBundleHandler.Hide();
            ScreenHandler.Instance.HideScreen(ScreenName.StarterBundle, true);
            // ScreenHandler.Instance.HideScreen(ScreenName.DeckScreenButton, true);
            ScreenHandler.Instance.ShowScreen(ScreenName.StyxTrinketSelect, true, true);
            styxTrinketSelectHandler.Show();
        }, () => { });
        View.Instance.AnimationHandler.AddAnimationActionToQueue(transitionAnimation);
    }

    static bool ScreenSupportsStatusButton(ScreenName screen)
    {
        foreach (ScreenName supportedScreen in StatusButtonScreens)
        {
            if (supportedScreen == screen)
                return true;
        }

        return false;
    }

    void ShowStatusButton()
    {
        if (IsOverworldStatusDisabled())
        {
            HideStatusButton();
            return;
        }

        ScreenHandler.Instance.ShowScreen(ScreenName.StatusButton, true, false);
    }

    void HideStatusButton()
    {
        if (CurrentScreen == ScreenName.Status)
            CloseStatusScreen();

        ScreenHandler.Instance.HideScreen(ScreenName.StatusButton, true);
        ScreenHandler.Instance.HideScreen(ScreenName.Status, true);
    }

    bool IsOverworldStatusDisabled()
    {
        return !IsTestChamber
            && OverworldMapController != null
            && OverworldMapController.CurrentNode != null
            && OverworldMapController.CurrentNode.R == Acts.LastBossBeforeStyxFloor;
    }

    public void ToggleStatusScreen()
    {
        if (CurrentScreen == ScreenName.Status)
            CloseStatusScreen();
        else
            OpenStatusScreen();
    }

    public void OpenStatusScreen()
    {
        if (!ScreenSupportsStatusButton(CurrentScreen)) return;
        if (CurrentScreen == ScreenName.Overworld && IsOverworldStatusDisabled()) return;

        StatusScreenHandler statusScreenHandler = GetStatusScreenHandler();
        if (statusScreenHandler == null)
        {
            Debug.LogError("Controller: No StatusScreenHandler found in the scene.");
            return;
        }

        _screenBeforeStatus = CurrentScreen;
        CurrentScreen = ScreenName.Status;
        ScreenHandler.Instance.ShowScreen(ScreenName.Status, true, false);
        statusScreenHandler.Open();
    }

    /// <summary>
    /// Whether the Map button should be showing: same places as the Status button, minus the
    /// overworld itself (and the starter bundle, before the map exists). Hidden while Status is
    /// open, where it would sit over the Rituals panel; the Status button closes it.
    /// </summary>
    public bool ShouldShowMapButton()
    {
        if (CurrentScreen == ScreenName.Status) return false;
        if (OverworldMapView.IsOpen) return true;
        if (IsTestChamber || OverworldMapController == null) return false;
        if (!System.Array.Exists(MapButtonScreens, screen => screen == CurrentScreen)) return false;

        return ScreenHandler.Instance != null
            && ScreenHandler.Instance.TryGetScreen(ScreenName.StatusButton, out Screen statusButton)
            && statusButton.IsActive;
    }

    public void ToggleMapView()
    {
        if (OverworldMapView.IsOpen)
            CloseMapView();
        else
            OpenMapView();
    }

    public void OpenMapView()
    {
        if (OverworldMapView.IsOpen || !ShouldShowMapButton()) return;
        if (TutorialPresenter.IsBlocking) return;

        OverworldMapNode focus = _lastOverworldNodeEntered != null
            ? _lastOverworldNodeEntered
            : OverworldMapController.CurrentNode;
        OverworldMapView.Open(focus);
    }

    public void CloseMapView()
    {
        if (!OverworldMapView.IsOpen) return;

        if (CurrentScreen == ScreenName.Status)
            CloseStatusScreen();

        OverworldMapView.Close();
    }

    public void CloseStatusScreen()
    {
        if (CurrentScreen != ScreenName.Status) return;

        GetStatusScreenHandler()?.Close();

        ScreenName returnScreen = _screenBeforeStatus;
        CurrentScreen = returnScreen;
        ScreenHandler.Instance.HideScreen(ScreenName.Status, true);

        if (ScreenHandler.Instance.TryGetScreen(returnScreen, out Screen screen))
            ScreenHandler.Instance.CurrentScreen = screen;

        ShowStatusButton();
    }
}
