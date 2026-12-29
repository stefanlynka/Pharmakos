using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

public class OverworldMapController : MonoBehaviour
{
    public OverworldHexGrid Grid;
    public Transform PlayerMarker;
    public Camera OverworldCamera;
    // public DynamicSmokeSystem.DynamicSmokeSystemController DynamicSmokeSystem;
    public GameObject LightingParent;
    public OverworldLightController OverworldLightController;
    public Vector3 SmokePosition;
    
    [Header("Overworld camera")]
    [Tooltip("Parent-local X/Z: max units per second while WASD is held or the cursor sits in the screen-edge strip.")]
    [FormerlySerializedAs("CameraPanSpeed")]
    public float CameraPanMaxSpeed = 20f;

    [Tooltip("How quickly pan speed ramps up toward max (local X/Z per second²).")]
    public float CameraPanAcceleration = 45f;

    [Tooltip("How quickly pan speed ramps down when pan input stops.")]
    public float CameraPanDeceleration = 55f;

    [Tooltip("Pixels in from each screen edge where the cursor pans the camera the same way WASD does. 0 disables edge panning.")]
    public float CameraEdgePanMargin = 72f;

    [Tooltip("Edge panning moves at this fraction of the WASD max speed (1 = same speed as WASD).")]
    [Range(0f, 1f)]
    public float CameraEdgePanSpeedScale = 0.5f;

    [Tooltip("Multiplier for mouse wheel movement on local Y (per scroll unit).")]
    public float CameraScrollZoomSpeed = 30f;

    [Tooltip("Approximate time to ease toward the scroll target height (seconds). Smaller = snappier.")]
    public float CameraScrollSmoothTime = 0.12f;

    [Tooltip("Minimum local X for the camera (relative to its parent).")]
    public float CameraMinX = -80f;

    [Tooltip("Maximum local X for the camera (relative to its parent).")]
    public float CameraMaxX = 80f;

    [Tooltip("Minimum local Y for the camera (relative to its parent).")]
    [FormerlySerializedAs("CameraMinHeight")]
    public float CameraMinY = 5f;

    [Tooltip("Maximum local Y for the camera (relative to its parent).")]
    [FormerlySerializedAs("CameraMaxHeight")]
    public float CameraMaxY = 80f;

    [Tooltip("Minimum local Z for the camera (relative to its parent).")]
    public float CameraMinZ = -80f;

    [Tooltip("Maximum local Z for the camera (relative to its parent).")]
    public float CameraMaxZ = 80f;

    [Tooltip("Added to CameraMaxZ when the run's map goes all the way to the Throne past act two; part of it when it ends sooner.")]
    public float ActTwoExtraZ = 17.1f;

    [Tooltip("The act two part of the map: its nodes and scenery. Only shown when the run has an act two.")]
    public GameObject[] ActTwoObjects;

    [Tooltip("What only the short map has: its Styx, the stops after it, its Throne and the brazier behind it. Hidden when the run has an act two.")]
    public GameObject[] ShortMapObjects;

    [Tooltip("The end of act two's map: the Styx, the last stops and the Throne. Hidden in the Second Descent, which ends at act 2's boss.")]
    public GameObject[] RiverObjects;

    [Tooltip("The brazier behind the Throne on act two's map. In the First and Second Descents it stands as far behind their last boss instead (moved in play mode only).")]
    public Transform EndTorch;

    [Tooltip("How high up the screen the current hex sits when the map opens (0 = bottom, 0.5 = middle), so the road ahead fills the rest.")]
    [Range(0.1f, 0.5f)]
    public float CurrentNodeScreenHeight = 0.27f;

    [Tooltip("Near the end of the road the view stops moving on once the last row is this high up the screen.")]
    [Range(0.5f, 1f)]
    public float LastRowScreenHeight = 0.86f;

    [Range(0f, 1f)]
    [Tooltip("How far the map can be panned: the first and last rows never pass this height on the screen (0 bottom, 1 top), so some of the road always shows. Camera Min/Max Z still apply.")]
    public float PanLimitScreenHeight = 0.5f;

    [Tooltip("Height of the player icon above the node.")]
    public float PlayerIconHeight = 0.5f;

    [Tooltip("Uniform scale applied to an accessible hex while the mouse hovers it.")]
    public float AccessibleHexHoverScale = 1.1f;

    public PlayerLyre PlayerLyre;

    [Tooltip("The Watchman's name plaques, shown over the hexes ahead.")]
    public WatchmanLabels WatchmanLabels;

    [Header("Overworld lights")]
    [Tooltip("World-space offset along the row axis from the leftmost/rightmost hex center for side lights (grid local ±X).")]
    public float SideLightRowInset = 2.5f;

    private Vector2 _cameraPanVelocityLocal;
    private float _cameraScrollTargetY;
    private float _cameraScrollSmoothVelocity;
    private bool _cameraScrollInitialized;
    // The button that opened the map is often at the bottom of the screen, inside the edge strip. Edge panning waits
    // until the cursor has left the strip once, so the map doesn't slide away as it opens.
    private bool _edgePanArmed;
    // The rows furthest from and nearest to the end of the road, in the camera parent's space.
    private Vector3 _firstRowLocal;
    private Vector3 _lastRowLocal;
    private OverworldMapNode _currentNode;
    private HashSet<Vector2Int> _clearedNodes = new HashSet<Vector2Int>();
    private OverworldMapNode[] _allNodes;
    private OverworldMapNode _hoveredAccessibleNode;
    // What the last finished stop was: ShowMap blanks the hex itself. For What the Serpent Saw.
    private EncounterType _lastStop;

    // Map view (opened from another screen): the player can look around but not travel.
    private OverworldMapNode _viewOnlyFocusNode;

    public OverworldMapNode CurrentNode => _currentNode;

    /// <summary>Hexes with something on them that this run has finished.</summary>
    public int ClearedEncounterCount => _allNodes.Count(n => n != null && n.Cleared && !n.IsStart);
    public bool IsActive { get; private set; }

    /// <summary>True while the map is shown for viewing only (see <see cref="ShowMapViewOnly"/>).</summary>
    public bool IsViewOnly { get; private set; }

    private void Awake()
    {
        _allNodes = Grid != null ? Grid.GetAllNodes() : new OverworldMapNode[0];
    }

    /// <summary>
    /// New run: floor-based encounters (hex visuals follow encounter), reset cleared/progress from <see cref="OverworldMapNode.IsStart"/>.
    /// </summary>
    public void SetupOverworldForNewRun(CustomRandom mapRng)
    {
        SetTutorialNodesActive(false);
        SetRoad(ActSettings.Get().ActTwoOn);
        _allNodes = Grid != null ? Grid.GetAllNodes() : new OverworldMapNode[0];
        _currentNode = FindStartNode();
        _clearedNodes.Clear();
        _lastStop = EncounterType.None;

        var nodesToAssign = new List<OverworldMapNode>(_allNodes.Length);
        foreach (var node in _allNodes)
        {
            if (node == null || node == _currentNode) continue;
            nodesToAssign.Add(node);
        }
        if (mapRng == null)
            mapRng = new CustomRandom(1);
        OverworldMapNode.AssignEncountersByFloorRules(nodesToAssign.ToArray(), mapRng);
        DrawBosses(mapRng);

        if (_currentNode != null)
            _currentNode.ApplyEncounter(EncounterType.None);
        else
            Debug.LogError("Overworld: No node with IsStart=true found.");

        foreach (var node in _allNodes)
        {
            if (node == null) continue;
            node.Cleared = false;
            node.Waiting = null;
        }

        RefreshHexInteractionLayers();
        ResetHexVisualScales();
        RefreshPlayerLyre();
    }

    /// <summary>
    /// Tutorial prologue: nodes below the hub are active, the player stands on the blank hex,
    /// and the 0,0 hub is the tutorial market.
    /// </summary>
    public void SetupOverworldForTutorialRun()
    {
        RestoreAuthoredTutorialTypes();
        SetTutorialNodesActive(true);
        SetRoad(ActSettings.Get().ActTwoOn);
        _allNodes = Grid != null ? Grid.GetAllNodes() : new OverworldMapNode[0];
        _clearedNodes.Clear();
        _lastStop = EncounterType.None;

        _currentNode = null;
        foreach (var node in _allNodes)
        {
            if (node == null || node.R >= 0 || node.EncounterType != EncounterType.None)
                continue;
            if (_currentNode == null || node.R < _currentNode.R)
                _currentNode = node;
        }

        if (_currentNode == null)
            Debug.LogError("Overworld: No blank tutorial start node was found.");

        foreach (var node in _allNodes)
        {
            if (node != null && node.Q == 0 && node.R == 0)
                node.EncounterType = EncounterType.TutorialMarket;
        }

        var nodesToAssign = new List<OverworldMapNode>(_allNodes.Length);
        foreach (var node in _allNodes)
        {
            if (node == null || node == _currentNode) continue;
            nodesToAssign.Add(node);
        }
        int tutorialMapSeed = Controller.Instance != null ? Controller.starterSeed : 1;
        CustomRandom tutorialMapRng = new CustomRandom(tutorialMapSeed);
        OverworldMapNode.AssignEncountersByFloorRules(nodesToAssign.ToArray(), tutorialMapRng);
        DrawBosses(tutorialMapRng);

        foreach (var node in _allNodes)
        {
            if (node == null) continue;
            node.Cleared = false;
            node.Waiting = null;
        }

        RefreshHexInteractionLayers();
        ResetHexVisualScales();
        RefreshPlayerLyre();

        // // Setup smoke
        // if (DynamicSmokeSystem.isActiveAndEnabled)
        // {
        //     DynamicSmokeSystem.Disperse();
        //     DynamicSmokeSystem.Emit(SmokePosition);
        // }

    }

    public void WriteMap(RunSaveData save)
    {
        if (save == null) return;

        OverworldMapNode[] nodes = _allNodes;
        if (nodes == null && Grid != null)
            nodes = Grid.GetAllNodes();

        save.nodes = new List<MapNodeSave>();
        if (nodes != null)
        {
            foreach (OverworldMapNode node in nodes)
            {
                if (node == null) continue;
                save.nodes.Add(new MapNodeSave
                {
                    q = node.Q,
                    r = node.R,
                    encounter = (int)node.EncounterType,
                    cleared = node.Cleared,
                    waiting = node.Waiting,
                });
            }
        }

        save.currentQ = _currentNode != null ? _currentNode.Q : 0;
        save.currentR = _currentNode != null ? _currentNode.R : 0;
        save.lastStop = (int)_lastStop;
    }

    public void ApplySavedMap(RunSaveData save)
    {
        if (save != null && save.isTutorialRun)
        {
            SetTutorialNodesActive(true);
            RestoreAuthoredTutorialTypes();
        }
        else
            SetTutorialNodesActive(false);

        // The map the run started with, whatever ActSettings says now (RunSave has already set its Descent).
        SetRoad(save != null && save.nodes != null && save.nodes.Exists(n => n != null && n.r > Acts.ShortMapLastFloor));

        _allNodes = Grid != null ? Grid.GetAllNodes() : new OverworldMapNode[0];
        _clearedNodes.Clear();

        var byAxial = new Dictionary<Vector2Int, OverworldMapNode>();
        foreach (OverworldMapNode node in _allNodes)
        {
            if (node == null) continue;
            byAxial[node.Axial] = node;
            node.Cleared = false;
            node.Waiting = null;
        }

        if (save != null && save.nodes != null)
        {
            foreach (MapNodeSave saved in save.nodes)
            {
                if (saved == null) continue;
                var key = new Vector2Int(saved.q, saved.r);
                if (!byAxial.TryGetValue(key, out OverworldMapNode node))
                {
                    Debug.LogWarning("Run save: map has no node at " + saved.q + "," + saved.r);
                    continue;
                }

                node.ApplyEncounter((EncounterType)saved.encounter);
                node.Cleared = saved.cleared;
                node.Waiting = string.IsNullOrEmpty(saved.waiting) ? null : saved.waiting;
                if (saved.cleared)
                    _clearedNodes.Add(key);
            }
        }

        _currentNode = null;
        if (save != null && byAxial.TryGetValue(new Vector2Int(save.currentQ, save.currentR), out OverworldMapNode current))
            _currentNode = current;
        if (_currentNode == null)
            _currentNode = FindStartNode();
        _lastStop = save != null ? (EncounterType)save.lastStop : EncounterType.None;

        RefreshHexInteractionLayers();
        ResetHexVisualScales();
        RefreshPlayerLyre();
    }

    public void ShowMap()
    {
        gameObject.SetActive(true);
        IsActive = true;

        if (_currentNode == null)
        {
            var startNode = FindStartNode();
            if (startNode != null)
            {
                _currentNode = startNode;
                _clearedNodes.Clear();
            }
            else
            {
                Debug.LogError("Overworld: No node with IsStart=true found.");
            }
        }

        EncounterType completed = _currentNode != null ? _currentNode.EncounterType : EncounterType.None;
        bool styxAhead = false;
        foreach (OverworldMapNode node in _allNodes)
        {
            if (node != null && node.EncounterType == EncounterType.Styx && IsAccessibleNeighbor(node))
                styxAhead = true;
        }

        if (_currentNode != null && (_currentNode.Cleared || _currentNode.EncounterType == EncounterType.None))
            _currentNode.ApplyEncounter(EncounterType.None);

        UpdatePlayerMarker();
        CenterCameraOnCurrentNode();
        RefreshHexInteractionLayers();
        ResetHexVisualScales();
        PositionSideLightsForCurrentRow();
        SetLights(true);
        RefreshPlayerLyre();
        LookAhead();
        TutorialDirector.Raise(TutorialTrigger.OverworldShown, completed);
        if (styxAhead)
            TutorialDirector.Raise(TutorialTrigger.OverworldShown, EncounterType.Styx);
    }

    /// <summary>
    /// Shows the map for looking around from another screen (combat, events, rewards...).
    /// Panning and zoom work; hovering and clicking nodes do nothing, and no progress or tutorial
    /// state changes. <paramref name="focusNode"/> is where the player is now (the encounter being
    /// played), which can be ahead of <see cref="CurrentNode"/> until the encounter is completed.
    /// </summary>
    public void ShowMapViewOnly(OverworldMapNode focusNode)
    {
        gameObject.SetActive(true);
        IsActive = true;
        IsViewOnly = true;
        _viewOnlyFocusNode = focusNode != null ? focusNode : _currentNode;

        _cameraPanVelocityLocal = Vector2.zero;
        _cameraScrollInitialized = false;
        _cameraScrollSmoothVelocity = 0f;

        UpdatePlayerMarker();
        CenterCameraOnCurrentNode();
        RefreshHexInteractionLayers();
        ResetHexVisualScales();
        PositionSideLightsForCurrentRow();
        SetLights(true);
        RefreshPlayerLyre();
        LookAhead();
    }

    public void HideMap()
    {
        IsActive = false;
        IsViewOnly = false;
        _viewOnlyFocusNode = null;
        _cameraPanVelocityLocal = Vector2.zero;
        _cameraScrollInitialized = false;
        _cameraScrollSmoothVelocity = 0f;
        ResetHexVisualScales();
        gameObject.SetActive(false);
        SetLights(false);
    }

    public void ReturnToMap(OverworldMapNode completedNode)
    {
        if (completedNode != null)
        {
            _currentNode = completedNode;
            _clearedNodes.Add(completedNode.Axial);
            completedNode.Cleared = true;
            _lastStop = completedNode.EncounterType;
        }

        ShowMap();
    }

    /// <summary>The node the player stands on for display: the map view's focus, else <see cref="CurrentNode"/>.</summary>
    OverworldMapNode DisplayNode => IsViewOnly && _viewOnlyFocusNode != null ? _viewOnlyFocusNode : _currentNode;

    /// <summary>
    /// Whether the player can go from one hex to the other next: the two hexes it touches ahead, and after an event, with
    /// What the Serpent Saw, one further to either side.
    /// </summary>
    bool IsNextStop(OverworldMapNode from, OverworldMapNode target)
    {
        // The stop being played (the map view), or the one just finished: its own hex is blank by then.
        EncounterType stop = from.EncounterType != EncounterType.None ? from.EncounterType : _lastStop;
        int further = stop == EncounterType.Event && BossBoons.Carrying<WhatTheSerpentSawTrinket>() ? 1 : 0;
        return OverworldHexGrid.IsAhead(from.Q, from.R, target.Q, target.R, further);
    }

    /// <summary>The Watchman: decides and labels what waits on the hexes the player can go to next.</summary>
    void LookAhead()
    {
        if (WatchmanLabels == null) return;

        var ahead = new List<OverworldMapNode>();
        OverworldMapNode from = DisplayNode;
        if (from != null && BossBoons.Carrying<TheWatchmanTrinket>())
            foreach (OverworldMapNode node in _allNodes)
                if (node != null && !node.Cleared && IsNextStop(from, node))
                    ahead.Add(node);
        Watchman.Foresee(ahead);
        WatchmanLabels.Show(ahead);
    }

    private OverworldMapNode FindStartNode()
    {
        foreach (var node in _allNodes)
        {
            if (node != null && node.IsStart)
                return node;
        }
        return null;
    }

    /// <summary>
    /// URP rendering layer bits — order matches <c>UniversalRenderPipelineGlobalSettings</c> (Default, GreenHighlight, YellowHighlight).
    /// </summary>
    const uint RenderingLayerDefault = 1u << 0;
    const uint RenderingLayerGreenHighlight = 1u << 1;
    const uint RenderingLayerYellowHighlight = 1u << 2;

    /// <summary>
    /// Default layer + Default rendering, AccessibleHexes + GreenHighlight, CurrentHex + YellowHighlight.
    /// </summary>
    void RefreshHexInteractionLayers()
    {
        int layerDefault = LayerMask.NameToLayer("Default");
        int layerAccessible = LayerMask.NameToLayer("AccessibleHexes");
        int layerCurrent = LayerMask.NameToLayer("CurrentHex");
        if (layerDefault < 0) layerDefault = 0;
        if (layerAccessible < 0) layerAccessible = 0;
        if (layerCurrent < 0) layerCurrent = 0;

        OverworldMapNode displayNode = DisplayNode;
        foreach (var node in _allNodes)
        {
            if (node == null) continue;

            if (displayNode != null && node == displayNode)
                node.ApplyHexInteractionLayers(layerCurrent, RenderingLayerYellowHighlight);
            else if (IsViewOnly)
            {
                // From the encounter being played: show where the player can go next.
                bool next = displayNode != null && !node.Cleared && IsNextStop(displayNode, node);
                node.ApplyHexInteractionLayers(next ? layerAccessible : layerDefault,
                    next ? RenderingLayerGreenHighlight : RenderingLayerDefault);
            }
            else if (_currentNode != null && IsAccessibleNeighbor(node))
                node.ApplyHexInteractionLayers(layerAccessible, RenderingLayerGreenHighlight);
            else
                node.ApplyHexInteractionLayers(layerDefault, RenderingLayerDefault);
        }
    }

    bool IsAccessibleNeighbor(OverworldMapNode target)
    {
        if (_currentNode == null) return false;
        if (Controller.Instance != null
            && Controller.Instance.IsTutorialRun
            && !_currentNode.Cleared
            && _currentNode.EncounterType != EncounterType.None)
            return false;
        if (OverworldMapNode.DevMoveAnywhere
            && (Controller.Instance == null || !Controller.Instance.IsTutorialRun))
            return target != _currentNode;
        if (target.Cleared) return false;
        if (target.IsStart && target.EncounterType == EncounterType.None && _clearedNodes.Count > 0) return false;
        return IsNextStop(_currentNode, target);
    }

    /// <summary>
    /// Sets every hex node's local scale to 1 and clears hover state.
    /// </summary>
    void ResetHexVisualScales()
    {
        foreach (var node in _allNodes)
        {
            if (node != null)
                node.transform.localScale = Vector3.one;
        }

        _hoveredAccessibleNode = null;
    }

    void UpdateAccessibleHexHover()
    {
        var cam = GetOverworldCamera();
        OverworldMapNode newHover = null;
        // HoverGate: nothing while the screen is changing, paused, under a full-screen view or under UI.
        if (cam != null && HoverGate.CanHoverWorld)
        {
            var ray = cam.ScreenPointToRay(PointerInput.Position);
            if (Physics.Raycast(ray, out var hit, 1000f))
            {
                var node = hit.collider.GetComponentInParent<OverworldMapNode>();
                if (node != null && CanMoveTo(node))
                    newHover = node;
            }
        }

        if (newHover == _hoveredAccessibleNode)
            return;

        if (_hoveredAccessibleNode != null)
            _hoveredAccessibleNode.transform.localScale = Vector3.one;

        _hoveredAccessibleNode = newHover;

        if (_hoveredAccessibleNode != null)
        {
            float s = Mathf.Max(0.01f, AccessibleHexHoverScale);
            _hoveredAccessibleNode.transform.localScale = new Vector3(s, s, s);
        }
    }

    private void UpdatePlayerMarker()
    {
        OverworldMapNode displayNode = DisplayNode;
        if (PlayerMarker == null || displayNode == null) return;

        PlayerMarker.position = displayNode.transform.position + Vector3.up * PlayerIconHeight;
        PlayerMarker.gameObject.SetActive(true);
    }

    /// <summary>
    /// Pans the overworld camera so <see cref="_currentNode"/> sits at <see cref="CurrentNodeScreenHeight"/>, with the
    /// rows ahead above it. Keeps the current zoom height (local Y).
    /// </summary>
    void CenterCameraOnCurrentNode()
    {
        OverworldMapNode displayNode = DisplayNode;
        if (displayNode == null) return;

        var cam = GetOverworldCamera();
        if (cam == null) return;

        Transform camTransform = cam.transform;
        Transform camParent = camTransform.parent;
        if (camParent == null) return;

        Vector3 nodeLocal = camParent.InverseTransformPoint(displayNode.transform.position);
        Vector3 local = camTransform.localPosition;

        float focusZ = CameraZToSee(cam, nodeLocal, CurrentNodeScreenHeight);

        Vector3 first = nodeLocal;
        Vector3 last = nodeLocal;
        foreach (OverworldMapNode node in _allNodes)
        {
            if (node == null || !node.gameObject.activeInHierarchy) continue;
            Vector3 position = camParent.InverseTransformPoint(node.transform.position);
            if (position.z > last.z) last = position;
            if (position.z < first.z) first = position;
        }
        _firstRowLocal = first;
        _lastRowLocal = last;
        _edgePanArmed = false;
        focusZ = Mathf.Min(focusZ, CameraZToSee(cam, last, LastRowScreenHeight));

        local.x = Mathf.Clamp(nodeLocal.x, CameraMinX, CameraMaxX);
        local.z = Mathf.Clamp(focusZ, CameraMinZ, FarthestCameraZ);
        camTransform.localPosition = local;

        _cameraPanVelocityLocal = Vector2.zero;
    }

    /// <summary>The camera's local Z that puts a point (in its parent's space) at a height on the screen, 0 to 1.</summary>
    static float CameraZToSee(Camera cam, Vector3 point, float screenHeight)
    {
        Vector3 local = cam.transform.localPosition;
        float halfView = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float pitch = cam.transform.localEulerAngles.x * Mathf.Deg2Rad + Mathf.Atan((0.5f - screenHeight) * 2f * halfView);
        return point.z - (local.y - point.y) / Mathf.Tan(Mathf.Max(pitch, 0.1f));
    }

    public void RefreshHeartstrings()
    {
        RefreshPlayerLyre();
    }

    void RefreshPlayerLyre()
    {
        if (PlayerLyre == null || Controller.Instance == null)
            return;

        PlayerLyre.SetHeartstrings(Controller.Instance.RunHeartStrings, 0);
    }

    private void Update()
    {
        if (!IsActive) return;
        if (TutorialPresenter.IsBlocking) return;

        UpdateOverworldCamera();
        UpdateWatchmanHover();

        if (IsViewOnly)
        {
            UpdateViewOnlyClicks();
            return;
        }

        if (_currentNode == null) return;

        UpdateAccessibleHexHover();

        // Clicks follow hover: a press on the pause menu or a button over a node must not enter it.
        if (PointerInput.GetButtonDown(0) && !InputGuard.IsBlocked && HoverGate.CanHoverWorld)
        {
            OverworldMapNode node = GetNodeUnderMouse();
            if (node != null && CanMoveTo(node))
                TryEnterNode(node);
        }
    }

    // The Watchman says more about the hex under the pointer, both when travelling and when only looking at the map.
    void UpdateWatchmanHover()
    {
        if (WatchmanLabels == null || !WatchmanLabels.AnyShown) return;
        bool blocked = MapIsCovered || HoverGate.ScreenChanging || TutorialPresenter.BlocksGameInput || HoverGate.TopUIUnderPointer() != null;
        WatchmanLabels.UpdateHover(blocked ? null : GetNodeUnderMouse());
    }

    /// <summary>
    /// In the map view nothing can be entered; a click on any node tells <see cref="OverworldMapView"/>,
    /// which nudges the Return button in case the player forgot they're only looking.
    /// </summary>
    private void UpdateViewOnlyClicks()
    {
        if (!PointerInput.GetButtonDown(0) || InputGuard.IsBlocked || ContentScrollView.BlocksGameInput
            || CompendiumScreen.BlocksGameInput || TutorialPresenter.BlocksGameInput)
            return;

        // Physics raycasts ignore UI, so a click on the Return/Status button would also hit the node behind it.
        if (UnityEngine.EventSystems.EventSystem.current != null
            && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            return;

        if (GetNodeUnderMouse() != null)
            OverworldMapView.NotifyNodeClicked();
    }

    private OverworldMapNode GetNodeUnderMouse()
    {
        var cam = GetOverworldCamera();
        if (cam == null) return null;

        var ray = cam.ScreenPointToRay(PointerInput.Position);
        RaycastHit[] hits = Physics.RaycastAll(ray, 1000f);
        for (int i = 0; i < hits.Length; i++)
        {
            OverworldMapNode node = hits[i].collider.GetComponentInParent<OverworldMapNode>();
            if (node != null)
                return node;
        }
        return null;
    }

    private Camera GetOverworldCamera()
    {
        return OverworldCamera != null ? OverworldCamera : Camera.main;
    }

    /// <summary>The status screen, a deck viewer, the compendium or the pause menu is over the map.</summary>
    private static bool MapIsCovered =>
        ContentScrollView.CapturesScrollWheel
        || CompendiumScreen.BlocksGameInput
        || (Controller.Instance != null && Controller.Instance.GamePaused);

    private void UpdateOverworldCamera()
    {
        var cam = GetOverworldCamera();
        if (cam == null) return;

        var t = cam.transform;
        var local = t.localPosition;

        // The map keeps still behind a screen drawn over it: neither the keys, the screen's edges nor the wheel move it.
        bool covered = MapIsCovered;
        float h = covered ? 0f : Input.GetAxisRaw("Horizontal");
        float v = covered ? 0f : Input.GetAxisRaw("Vertical");
        var input = new Vector2(h, v);
        if (input.sqrMagnitude > 1f)
            input.Normalize();
        // Edge pan only applies when the keys aren't held, at its own (slower) speed.
        if (input.sqrMagnitude < 1e-6f && !covered)
            input = ReadScreenEdgePan().normalized * CameraEdgePanSpeedScale;

        if (covered)
            _cameraPanVelocityLocal = Vector2.zero;

        bool hasInput = input.sqrMagnitude > 1e-6f;
        var targetVel = hasInput ? input * CameraPanMaxSpeed : Vector2.zero;
        float rate = hasInput ? CameraPanAcceleration : CameraPanDeceleration;
        _cameraPanVelocityLocal = Vector2.MoveTowards(_cameraPanVelocityLocal, targetVel, rate * Time.deltaTime);

        local.x += _cameraPanVelocityLocal.x * Time.deltaTime;
        local.z += _cameraPanVelocityLocal.y * Time.deltaTime;

        if (!_cameraScrollInitialized)
        {
            _cameraScrollTargetY = local.y;
            _cameraScrollSmoothVelocity = 0f;
            _cameraScrollInitialized = true;
        }

        if (!covered)
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll != 0f)
            {
                _cameraScrollTargetY -= scroll * CameraScrollZoomSpeed;
                _cameraScrollTargetY = Mathf.Clamp(_cameraScrollTargetY, CameraMinY, CameraMaxY);
            }
        }

        float smooth = Mathf.Max(0.0001f, CameraScrollSmoothTime);
        local.y = Mathf.SmoothDamp(local.y, _cameraScrollTargetY, ref _cameraScrollSmoothVelocity, smooth, Mathf.Infinity, Time.deltaTime);
        local.y = Mathf.Clamp(local.y, CameraMinY, CameraMaxY);

        local.x = Mathf.Clamp(local.x, CameraMinX, CameraMaxX);
        // The limits below are measured from the camera where it stood at the start of this frame.
        float minZ = Mathf.Max(CameraMinZ, CameraZToSee(cam, _firstRowLocal, PanLimitScreenHeight));
        float maxZ = Mathf.Min(FarthestCameraZ, CameraZToSee(cam, _lastRowLocal, PanLimitScreenHeight));
        if (maxZ < minZ) maxZ = minZ;
        local.z = Mathf.Clamp(local.z, minZ, maxZ);

        if (local.x <= CameraMinX && _cameraPanVelocityLocal.x < 0f)
            _cameraPanVelocityLocal.x = 0f;
        if (local.x >= CameraMaxX && _cameraPanVelocityLocal.x > 0f)
            _cameraPanVelocityLocal.x = 0f;
        if (local.z <= minZ && _cameraPanVelocityLocal.y < 0f)
            _cameraPanVelocityLocal.y = 0f;
        if (local.z >= maxZ && _cameraPanVelocityLocal.y > 0f)
            _cameraPanVelocityLocal.y = 0f;

        t.localPosition = local;
    }

    /// <summary>
    /// Unit pan in parent-local X/Z when the cursor is inside the screen and within <see cref="CameraEdgePanMargin"/> of an edge.
    /// Top of the screen matches W; bottom matches S.
    /// </summary>
    Vector2 ReadScreenEdgePan()
    {
        if (CameraEdgePanMargin <= 0f || !Application.isFocused)
            return Vector2.zero;

        Vector3 mouse = PointerInput.Position;
        float screenWidth = UnityEngine.Screen.width;
        float screenHeight = UnityEngine.Screen.height;
        if (mouse.x < 0f || mouse.y < 0f || mouse.x > screenWidth || mouse.y > screenHeight)
            return Vector2.zero;

        // Buttons near the edge (the legend's ?, Status, Map) shouldn't drag the map away while you aim at them.
        if (IsPointerOverButton())
            return Vector2.zero;

        float margin = CameraEdgePanMargin;
        float x = 0f;
        float z = 0f;
        if (mouse.x <= margin)
            x = -1f;
        else if (mouse.x >= screenWidth - margin)
            x = 1f;

        if (mouse.y <= margin)
            z = -1f;
        else if (mouse.y >= screenHeight - margin)
            z = 1f;

        if (x == 0f && z == 0f)
            _edgePanArmed = true;
        return _edgePanArmed ? new Vector2(x, z) : Vector2.zero;
    }

    static bool IsPointerOverButton()
    {
        GameObject top = HoverGate.TopUIUnderPointer();
        return top != null && top.GetComponentInParent<UnityEngine.UI.Selectable>() != null;
    }

    bool UseFreeMove()
    {
        return OverworldMapNode.DevMoveAnywhere
            && (Controller.Instance == null || !Controller.Instance.IsTutorialRun);
    }

    // CameraMaxZ suits the short map and ActTwoExtraZ the longest one; the Descents that end sooner stop in proportion.
    float FarthestCameraZ => CameraMaxZ + (Acts.LastFloor - Acts.ShortMapLastFloor) * FloorDepth;

    /// <summary>Shows the parts of the road this run has: act two, the river and the Throne beyond it, or the short map's end.</summary>
    void SetRoad(bool actTwo)
    {
        actTwo &= Descents.HasActTwo && ActTwoObjects != null && ActTwoObjects.Length > 0;
        Acts.ActTwoThisRun = actTwo;
        SetShown(ActTwoObjects, actTwo);
        SetShown(RiverObjects, actTwo && Descents.HasStyx);
        SetShown(ShortMapObjects, !actTwo && Descents.HasStyx);
        if (EndTorch != null)
        {
            if (_endTorchHome == null) _endTorchHome = EndTorch.localPosition;
            EndTorch.localPosition = _endTorchHome.Value + Vector3.back * (Acts.ThroneFloor - Acts.LastFloor) * FloorDepth;
            EndTorch.gameObject.SetActive(actTwo || Descents.ThisRun == Descent.First);
        }
    }

    Vector3? _endTorchHome;

    /// <summary>Local Z from one floor to the next.</summary>
    float FloorDepth => ActTwoExtraZ / (Acts.ThroneFloor - Acts.ShortMapLastFloor);

    static void SetShown(GameObject[] parts, bool shown)
    {
        if (parts == null) return;
        foreach (GameObject part in parts)
            if (part != null) part.SetActive(shown);
    }

    /// <summary>Picks which bosses wait at the end of each act, in place of the ones authored on the nodes.</summary>
    void DrawBosses(CustomRandom rng)
    {
        if (ActSettings.Get().BossesOn)
            PlaceBosses(ActBosses.DrawActOne(rng), below: Acts.FirstActTwoFloor);
        if (Acts.ActTwoThisRun)
            PlaceBosses(ActBosses.DrawActTwo(rng), below: int.MaxValue);
    }

    void PlaceBosses(List<EncounterType> bosses, int below)
    {
        var nodes = new List<OverworldMapNode>();
        foreach (OverworldMapNode node in _allNodes)
        {
            if (node == null || node.EncounterType == EncounterType.BossThrone || !ProgressionHandler.TryGetBossDeckName(node.EncounterType, out _))
                continue;
            if (node.R < below && (below < int.MaxValue || node.R >= Acts.FirstActTwoFloor))
                nodes.Add(node);
        }
        nodes.Sort((a, b) => a.Q.CompareTo(b.Q));
        for (int i = 0; i < nodes.Count && i < bosses.Count; i++)
            nodes[i].ApplyEncounter(bosses[i]);
    }

    void SetTutorialNodesActive(bool active)
    {
        if (Grid == null) return;

        OverworldMapNode[] nodes = Grid.GetComponentsInChildren<OverworldMapNode>(true);
        foreach (var node in nodes)
        {
            if (node == null || node.R >= 0) continue;
            node.gameObject.SetActive(active);
        }
    }

    void RestoreAuthoredTutorialTypes()
    {
        if (Grid == null) return;

        OverworldMapNode[] nodes = Grid.GetComponentsInChildren<OverworldMapNode>(true);
        foreach (var node in nodes)
        {
            if (node != null && OverworldEncounters.IsTutorial(node.AuthoredTutorialType))
                node.EncounterType = node.AuthoredTutorialType;
        }
    }

    private bool CanMoveTo(OverworldMapNode target)
    {
        if (target == null || _currentNode == null) return false;

        if (Controller.Instance != null && Controller.Instance.IsTutorialRun)
        {
            bool standingOnEncounter = !_currentNode.Cleared && _currentNode.EncounterType != EncounterType.None;
            if (standingOnEncounter)
                return target == _currentNode;
        }

        if (UseFreeMove()) return target != _currentNode;
        if (target.Cleared) return false;
        if (target.IsStart && target.EncounterType == EncounterType.None && _clearedNodes.Count > 0) return false;
        return IsNextStop(_currentNode, target);
    }

    private void TryEnterNode(OverworldMapNode node)
    {
        if (Controller.Instance == null) return;
        if (Controller.Instance.IsTestChamber) return;

        if (node.IsStart && _clearedNodes.Count == 0 && node.EncounterType == EncounterType.None)
        {
            Debug.Log("Already at start.");
            return;
        }

        InputGuard.BlockFor(InputGuard.ClickBlockDuration);
        TutorialPresenter.Instance?.DismissForOverworldTravel();
        Controller.Instance.BeginEncounterFromOverworldNode(node);
    }

    public void SetCompleted(OverworldMapNode node)
    {
        if (node != null)
            _clearedNodes.Add(node.Axial);
    }

    public void SetLights(bool active)
    {
        if (LightingParent != null)
            LightingParent.SetActive(active);

        if (OverworldLightController != null)
            OverworldLightController.SetAllLightsEnabled(active);
    }

    /// <summary>
    /// Places <see cref="OverworldLightController.LeftLightGameObject"/> / <see cref="OverworldLightController.RightLightGameObject"/>
    /// at <see cref="SideLightRowInset"/> along grid local ±X from the leftmost/rightmost hex on the player's
    /// current row (same axial <c>R</c> as <see cref="_currentNode"/>).
    /// </summary>
    private void PositionSideLightsForCurrentRow()
    {
        OverworldMapNode displayNode = DisplayNode;
        if (OverworldLightController == null || Grid == null || displayNode == null)
            return;

        var leftGo = OverworldLightController.LeftLightGameObject;
        var rightGo = OverworldLightController.RightLightGameObject;
        if (leftGo == null || rightGo == null)
            return;

        int rowR = displayNode.R;
        OverworldMapNode leftMost = null;
        OverworldMapNode rightMost = null;
        float minLocalX = float.MaxValue;
        float maxLocalX = float.MinValue;

        var gridTx = Grid.transform;
        foreach (var node in _allNodes)
        {
            if (node == null || node.R != rowR)
                continue;

            float lx = gridTx.InverseTransformPoint(node.transform.position).x;
            if (lx < minLocalX)
            {
                minLocalX = lx;
                leftMost = node;
            }

            if (lx > maxLocalX)
            {
                maxLocalX = lx;
                rightMost = node;
            }
        }

        if (leftMost == null || rightMost == null)
            return;

        float inset = Mathf.Max(0f, SideLightRowInset);

        Vector3 leftLocal = gridTx.InverseTransformPoint(leftMost.transform.position);
        leftLocal.x -= inset;
        leftGo.transform.position = gridTx.TransformPoint(leftLocal);
        leftGo.transform.SetLocalPositionAndRotation(new Vector3(leftGo.transform.localPosition.x, 0, leftGo.transform.localPosition.z), Quaternion.identity);

        Vector3 rightLocal = gridTx.InverseTransformPoint(rightMost.transform.position);
        rightLocal.x += inset;
        rightGo.transform.position = gridTx.TransformPoint(rightLocal);
        rightGo.transform.SetLocalPositionAndRotation(new Vector3(rightGo.transform.localPosition.x, 0, rightGo.transform.localPosition.z), Quaternion.identity);
    }
}
