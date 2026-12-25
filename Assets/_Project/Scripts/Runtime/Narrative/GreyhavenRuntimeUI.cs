using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Yarn.Unity;
using WhereTheSoundingsEnd.Inventory;
using WhereTheSoundingsEnd.Persistence;
using WhereTheSoundingsEnd.NPC;
using WhereTheSoundingsEnd.Interaction;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Narrative
{
    /// <summary>
    /// Runtime UI Toolkit presenter for Yarn dialogue and the starter vessel's spatial cargo hold.
    /// This is the Greyhaven prototype interface; it intentionally owns presentation, not game rules.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GreyhavenRuntimeUI : DialoguePresenterBase
    {
        [Header("Scene references")]
        [SerializeField] private UIDocument document;
        [SerializeField] private DialogueRunner dialogueRunner;
        [SerializeField] private SpatialCargoHold cargoHold;
        [SerializeField] private InputActionAsset controls;

        private VisualElement _root;
        private VisualElement _dialoguePanel;
        private VisualElement _optionsContainer;
        private VisualElement _inventoryPanel;
        private VisualElement _chartPanel;
        private VisualElement _journalPanel;
        private VisualElement _journalList;
        private VisualElement _journalDetail;
        private Label _journalCountLabel;
        private Label _journalDetailTitle;
        private Label _journalDetailBody;
        private int _journalFilter;
        private string _selectedJournalItemId;
        private string _selectedJournalFindingId;
        private SoundingRigController soundingRig;
        private VisualElement _chartSurface;
        private VisualElement _chartSiteList;
        private VisualElement _chartVisitedList;
        private Label _chartRegionLabel;
        private Label _chartStatusLabel;
        private VisualElement _gridContainer;
        private VisualElement _catalogueContainer;
        private Label _promptLabel;
        private Label _statusLabel;
        private Label _usedCellsLabel;
        private Label _selectedItemLabel;
        private Label _speakerLabel;
        private VisualElement _speakerPortrait;
        private Label _dialogueText;
        private Label _relationshipStatusLabel;
        private VisualElement _relationshipPanel;
        private VisualElement _relationshipMeterFill;
        private Button _continueButton;
        private NpcAgent _activeNpc;
        private InputAction _inventoryAction;
        private bool _ownsInventoryAction;
        private bool _inventoryOpen;
        private bool _chartOpen;
        private bool _journalOpen;
        private string _lastChartNotice = string.Empty;
        private RegionalChartController chartController;
        private bool _lineWaiting;
        private bool _pauseOwned;
        private float _timeScaleBeforeUi;
        private SeaStateDirector _seaState;
        private GreyhavenFrontEndUI frontEnd;
        private DocksideHubController docksideHub;
        private string _selectedInstanceId;
        private int _selectedRotation;
        private readonly List<Action> _optionActions = new List<Action>();
        private readonly List<Button> _optionButtons = new List<Button>();

        public UIDocument Document { get => document; set => document = value; }
        public DialogueRunner Runner { get => dialogueRunner; set => dialogueRunner = value; }
        public SpatialCargoHold CargoHold { get => cargoHold; set => cargoHold = value; }
        public InputActionAsset Controls { get => controls; set => controls = value; }
        public bool IsInventoryOpen => _inventoryOpen;
        public bool IsChartOpen => _chartOpen;
        public bool IsJournalOpen => _journalOpen;
        public bool IsDialogueOpen => dialogueRunner != null && dialogueRunner.IsDialogueRunning;
        public GreyhavenFrontEndUI FrontEnd => frontEnd;
        public DocksideHubController DocksideHub { get => docksideHub; set => docksideHub = value; }

        private void Start()
        {
            _seaState = FindFirstObjectByType<SeaStateDirector>();
            chartController = FindFirstObjectByType<RegionalChartController>();
            InitializeUi();
            BindInventoryInput();
            frontEnd = GetComponent<GreyhavenFrontEndUI>();
            if (frontEnd != null)
            {
                frontEnd.GameplayUI = this;
                frontEnd.Initialize(document, controls, FindFirstObjectByType<SaveGameCoordinator>());
            }
        }

        private void OnDestroy()
        {
            if (_ownsInventoryAction && _inventoryAction != null)
                _inventoryAction.Disable();
            ReleasePause();
        }

        private void Update()
        {
            if (chartController != null && !string.IsNullOrWhiteSpace(chartController.LatestDiscovery) &&
                !string.Equals(_lastChartNotice, chartController.LatestDiscovery, StringComparison.Ordinal))
            {
                _lastChartNotice = chartController.LatestDiscovery;
                SetInteractionPrompt(_lastChartNotice);
            }

            Keyboard keyboard = Keyboard.current;
            if (_inventoryAction != null && _inventoryAction.WasPressedThisFrame())
                ToggleInventory();

            if (keyboard == null) return;

            if (_journalOpen)
            {
                if (keyboard.escapeKey.wasPressedThisFrame || keyboard.jKey.wasPressedThisFrame)
                    SetJournalVisible(false);
                return;
            }

            if (_chartOpen)
            {
                if (keyboard.escapeKey.wasPressedThisFrame || keyboard.mKey.wasPressedThisFrame)
                    SetChartVisible(false);
                return;
            }

            if (_inventoryOpen)
            {
                if (keyboard.escapeKey.wasPressedThisFrame)
                    SetInventoryVisible(false);
                if (keyboard.rKey.wasPressedThisFrame)
                    RotateSelected();
                return;
            }

            if (!_inventoryOpen && keyboard.jKey.wasPressedThisFrame)
                ToggleJournal();

            if (!_inventoryOpen && (keyboard.mKey.wasPressedThisFrame))
                ToggleChart();

            if (dialogueRunner != null && dialogueRunner.IsDialogueRunning)
            {
                if (_lineWaiting &&
                    (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                {
                    dialogueRunner.RequestNextLine();
                }

                if (_optionActions.Count > 0)
                {
                    if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) ChooseOption(0);
                    else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) ChooseOption(1);
                    else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) ChooseOption(2);
                    else if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) ChooseOption(3);
                    else if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) ChooseOption(4);
                }
            }
        }

        private void InitializeUi()
        {
            if (document == null || document.rootVisualElement == null)
            {
                Debug.LogError("GreyhavenRuntimeUI requires a UIDocument with PanelSettings.", this);
                return;
            }

            _root = document.rootVisualElement;
            _root.Clear();
            _root.style.flexGrow = 1f;
            _root.style.paddingLeft = 22;
            _root.style.paddingRight = 22;
            _root.style.paddingTop = 18;
            _root.style.paddingBottom = 18;
            _root.style.flexDirection = FlexDirection.Column;
            _root.pickingMode = PickingMode.Ignore;

            BuildHud();
            BuildDialoguePanel();
            BuildInventoryPanel();
            BuildChartPanel();
            BuildJournalPanel();
            RefreshInventory();
        }

        private void BindInventoryInput()
        {
            if (controls == null) return;

            InputActionMap map = controls.FindActionMap("Boat", false);
            _inventoryAction = map?.FindAction("Inventory", false);
            if (_inventoryAction != null && !_inventoryAction.enabled)
            {
                _inventoryAction.Enable();
                _ownsInventoryAction = true;
            }
        }

        private void BuildHud()
        {
            VisualElement row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.justifyContent = Justify.SpaceBetween;
            row.style.paddingLeft = 14;
            row.style.paddingRight = 14;
            row.style.paddingTop = 9;
            row.style.paddingBottom = 9;
            row.style.backgroundColor = new Color(0.035f, 0.075f, 0.085f, 0.94f);
            row.style.borderBottomWidth = 1;
            row.style.borderBottomColor = new Color(0.40f, 0.48f, 0.45f, 0.85f);
            _root.Add(row);

            Label title = new Label("GREYHAVEN  /  FIELD LOG");
            title.style.color = new Color(0.83f, 0.85f, 0.79f);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.fontSize = 13;
            row.Add(title);

            VisualElement actions = new VisualElement();
            actions.style.flexDirection = FlexDirection.Row;
            row.Add(actions);

            Button chartButton = MakeButton("CHART  [M]", () => ToggleChart());
            chartButton.style.minWidth = 118;
            actions.Add(chartButton);

            Button journalButton = MakeButton("FIELD JOURNAL  [J]", () => ToggleJournal());
            journalButton.style.minWidth = 164;
            actions.Add(journalButton);

            Button holdButton = MakeButton("CARGO HOLD  [I]", () => ToggleInventory());
            holdButton.style.minWidth = 150;
            actions.Add(holdButton);

            _promptLabel = new Label(string.Empty);
            _promptLabel.style.color = new Color(0.88f, 0.78f, 0.55f);
            _promptLabel.style.fontSize = 13;
            _promptLabel.style.marginTop = 8;
            _promptLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            _root.Add(_promptLabel);
        }

        private void BuildDialoguePanel()
        {
            _dialoguePanel = new VisualElement();
            _dialoguePanel.style.position = Position.Absolute;
            _dialoguePanel.style.left = 0;
            _dialoguePanel.style.right = 0;
            _dialoguePanel.style.bottom = 18;
            _dialoguePanel.style.alignSelf = Align.Center;
            _dialoguePanel.style.width = new Length(78, LengthUnit.Percent);
            _dialoguePanel.style.maxWidth = 900;
            _dialoguePanel.style.paddingLeft = 24;
            _dialoguePanel.style.paddingRight = 24;
            _dialoguePanel.style.paddingTop = 18;
            _dialoguePanel.style.paddingBottom = 18;
            _dialoguePanel.style.backgroundColor = new Color(0.025f, 0.055f, 0.065f, 0.97f);
            _dialoguePanel.style.borderTopWidth = 2;
            _dialoguePanel.style.borderTopColor = new Color(0.66f, 0.30f, 0.20f);
            _dialoguePanel.style.borderBottomWidth = 1;
            _dialoguePanel.style.borderBottomColor = new Color(0.35f, 0.43f, 0.42f);
            _dialoguePanel.style.display = DisplayStyle.None;
            _dialoguePanel.pickingMode = PickingMode.Position;
            _root.Add(_dialoguePanel);

            VisualElement dialogueHeader = new VisualElement();
            dialogueHeader.style.flexDirection = FlexDirection.Row;
            dialogueHeader.style.alignItems = Align.Center;
            dialogueHeader.style.marginBottom = 10;
            _dialoguePanel.Add(dialogueHeader);

            _speakerPortrait = new VisualElement();
            _speakerPortrait.style.width = 76;
            _speakerPortrait.style.height = 86;
            _speakerPortrait.style.marginRight = 14;
            _speakerPortrait.style.flexShrink = 0;
            _speakerPortrait.style.backgroundColor = new Color(0.06f, 0.09f, 0.10f, 1f);
            _speakerPortrait.style.borderTopWidth = 1;
            _speakerPortrait.style.borderBottomWidth = 1;
            _speakerPortrait.style.borderLeftWidth = 1;
            _speakerPortrait.style.borderRightWidth = 1;
            _speakerPortrait.style.borderTopColor = new Color(0.38f, 0.46f, 0.44f, 0.9f);
            _speakerPortrait.style.borderBottomColor = new Color(0.38f, 0.46f, 0.44f, 0.9f);
            _speakerPortrait.style.borderLeftColor = new Color(0.38f, 0.46f, 0.44f, 0.9f);
            _speakerPortrait.style.borderRightColor = new Color(0.38f, 0.46f, 0.44f, 0.9f);
            _speakerPortrait.style.display = DisplayStyle.None;
            dialogueHeader.Add(_speakerPortrait);

            VisualElement headerMeta = new VisualElement();
            headerMeta.style.flexGrow = 1f;
            headerMeta.style.flexDirection = FlexDirection.Column;
            dialogueHeader.Add(headerMeta);

            _speakerLabel = new Label("GREYHAVEN");
            _speakerLabel.style.color = new Color(0.85f, 0.54f, 0.36f);
            _speakerLabel.style.fontSize = 12;
            _speakerLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            _speakerLabel.style.marginBottom = 8;
            headerMeta.Add(_speakerLabel);

            _relationshipPanel = new VisualElement();
            _relationshipPanel.style.flexDirection = FlexDirection.Column;
            _relationshipPanel.style.marginBottom = 4;
            _relationshipPanel.style.display = DisplayStyle.None;
            headerMeta.Add(_relationshipPanel);

            _relationshipStatusLabel = new Label(string.Empty);
            _relationshipStatusLabel.style.color = new Color(0.72f, 0.80f, 0.76f);
            _relationshipStatusLabel.style.fontSize = 10;
            _relationshipStatusLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            _relationshipStatusLabel.style.marginBottom = 5;
            _relationshipPanel.Add(_relationshipStatusLabel);

            VisualElement relationshipTrack = new VisualElement();
            relationshipTrack.style.height = 5;
            relationshipTrack.style.width = new Length(100, LengthUnit.Percent);
            relationshipTrack.style.backgroundColor = new Color(0.12f, 0.17f, 0.17f);
            relationshipTrack.style.borderTopLeftRadius = 3;
            relationshipTrack.style.borderTopRightRadius = 3;
            relationshipTrack.style.borderBottomLeftRadius = 3;
            relationshipTrack.style.borderBottomRightRadius = 3;
            relationshipTrack.style.overflow = Overflow.Hidden;
            _relationshipPanel.Add(relationshipTrack);

            _relationshipMeterFill = new VisualElement();
            _relationshipMeterFill.style.height = new Length(100, LengthUnit.Percent);
            _relationshipMeterFill.style.width = new Length(50, LengthUnit.Percent);
            _relationshipMeterFill.style.backgroundColor = new Color(0.55f, 0.66f, 0.59f);
            relationshipTrack.Add(_relationshipMeterFill);

            _dialogueText = new Label(string.Empty);
            _dialogueText.style.color = new Color(0.91f, 0.91f, 0.84f);
            _dialogueText.style.fontSize = 17;
            _dialogueText.style.whiteSpace = WhiteSpace.Normal;
            _dialogueText.style.marginBottom = 14;
            _dialoguePanel.Add(_dialogueText);

            _optionsContainer = new VisualElement();
            _optionsContainer.style.flexDirection = FlexDirection.Column;
            _dialoguePanel.Add(_optionsContainer);

            _continueButton = MakeButton("CONTINUE  [SPACE / ENTER]", () =>
            {
                if (dialogueRunner != null && _lineWaiting)
                    dialogueRunner.RequestNextLine();
            });
            _continueButton.style.alignSelf = Align.FlexEnd;
            _continueButton.style.minWidth = 210;
            _dialoguePanel.Add(_continueButton);
        }


        private void BuildChartPanel()
        {
            _chartPanel = new VisualElement();
            _chartPanel.style.position = Position.Absolute;
            _chartPanel.style.left = 0;
            _chartPanel.style.right = 0;
            _chartPanel.style.top = 0;
            _chartPanel.style.bottom = 0;
            _chartPanel.style.justifyContent = Justify.Center;
            _chartPanel.style.alignItems = Align.Center;
            _chartPanel.style.backgroundColor = new Color(0.008f, 0.018f, 0.021f, 0.94f);
            _chartPanel.style.display = DisplayStyle.None;
            _chartPanel.pickingMode = PickingMode.Position;
            _root.Add(_chartPanel);

            VisualElement window = new VisualElement();
            window.style.width = new Length(96, LengthUnit.Percent);
            window.style.maxWidth = 1180;
            window.style.maxHeight = new Length(94, LengthUnit.Percent);
            window.style.paddingLeft = 20;
            window.style.paddingRight = 20;
            window.style.paddingTop = 16;
            window.style.paddingBottom = 16;
            window.style.backgroundColor = new Color(0.055f, 0.075f, 0.073f, 1f);
            window.style.borderTopWidth = 2;
            window.style.borderTopColor = new Color(0.70f, 0.43f, 0.25f);
            window.style.flexDirection = FlexDirection.Column;
            _chartPanel.Add(window);

            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.marginBottom = 12;
            window.Add(header);

            VisualElement titleGroup = new VisualElement();
            titleGroup.style.flexDirection = FlexDirection.Column;
            header.Add(titleGroup);
            Label title = new Label("VESSEL CHART / FIELD NOTES");
            title.style.color = new Color(0.91f, 0.85f, 0.71f);
            title.style.fontSize = 20;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            titleGroup.Add(title);
            _chartRegionLabel = new Label("NO CHART SELECTED");
            _chartRegionLabel.style.color = new Color(0.68f, 0.76f, 0.70f);
            _chartRegionLabel.style.fontSize = 12;
            titleGroup.Add(_chartRegionLabel);
            header.Add(MakeButton("CLOSE  [ESC]", () => SetChartVisible(false)));

            VisualElement body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.flexGrow = 1f;
            body.style.minHeight = 0;
            window.Add(body);

            _chartSurface = new VisualElement();
            _chartSurface.style.position = Position.Relative;
            _chartSurface.style.flexGrow = 1f;
            _chartSurface.style.minWidth = 360;
            _chartSurface.style.height = 490;
            _chartSurface.style.backgroundColor = new Color(0.70f, 0.66f, 0.54f);
            Texture2D chartBg = GameArtCatalog.LoadChartBackground();
            if (chartBg != null)
            {
                _chartSurface.style.backgroundImage = new StyleBackground(chartBg);
                _chartSurface.style.unityBackgroundImageTintColor = new Color(0.88f, 0.85f, 0.78f, 0.86f);
                _chartSurface.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;
            }
            _chartSurface.style.borderTopWidth = 2;
            _chartSurface.style.borderBottomWidth = 2;
            _chartSurface.style.borderLeftWidth = 2;
            _chartSurface.style.borderRightWidth = 2;
            _chartSurface.style.borderTopColor = new Color(0.35f, 0.32f, 0.25f);
            _chartSurface.style.borderBottomColor = new Color(0.35f, 0.32f, 0.25f);
            _chartSurface.style.borderLeftColor = new Color(0.35f, 0.32f, 0.25f);
            _chartSurface.style.borderRightColor = new Color(0.35f, 0.32f, 0.25f);
            body.Add(_chartSurface);

            VisualElement side = new VisualElement();
            side.style.width = 285;
            side.style.minWidth = 230;
            side.style.marginLeft = 18;
            side.style.flexDirection = FlexDirection.Column;
            body.Add(side);

            _chartStatusLabel = new Label(string.Empty);
            _chartStatusLabel.style.color = new Color(0.87f, 0.81f, 0.67f);
            _chartStatusLabel.style.whiteSpace = WhiteSpace.Normal;
            _chartStatusLabel.style.marginBottom = 12;
            side.Add(_chartStatusLabel);

            Label sitesTitle = new Label("RECORDED SOUNDINGS");
            sitesTitle.style.color = new Color(0.83f, 0.65f, 0.46f);
            sitesTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            sitesTitle.style.marginBottom = 6;
            side.Add(sitesTitle);
            _chartSiteList = new VisualElement();
            _chartSiteList.style.flexDirection = FlexDirection.Column;
            side.Add(_chartSiteList);

            Label visitedTitle = new Label("CHARTS IN YOUR LOGBOOK");
            visitedTitle.style.color = new Color(0.83f, 0.65f, 0.46f);
            visitedTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            visitedTitle.style.marginTop = 18;
            visitedTitle.style.marginBottom = 6;
            side.Add(visitedTitle);
            _chartVisitedList = new VisualElement();
            _chartVisitedList.style.flexDirection = FlexDirection.Column;
            side.Add(_chartVisitedList);
        }

        private void ToggleChart()
        {
            if (_chartOpen)
            {
                SetChartVisible(false);
                return;
            }

            if (chartController == null)
                chartController = FindFirstObjectByType<RegionalChartController>();

            if (chartController == null ||
                _inventoryOpen || IsDialogueOpen ||
                (docksideHub != null && docksideHub.IsMenuOpen) ||
                (frontEnd != null && frontEnd.IsOverlayOpen) ||
                Time.timeScale <= 0.0001f ||
                (_seaState != null && _seaState.IsGameplayActionBusy))
                return;

            SetChartVisible(true);
        }

        private void SetChartVisible(bool visible)
        {
            if (_chartPanel == null) return;
            _chartOpen = visible;
            _chartPanel.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (visible)
            {
                RefreshChart();
                AcquirePause();
            }
            else
            {
                ReleasePauseWhenUiClosed();
            }
        }

        private void RefreshChart()
        {
            if (_chartSurface == null || chartController == null) return;
            _chartSurface.Clear();
            _chartSiteList.Clear();
            _chartVisitedList.Clear();

            Label surfaceHeading = new Label("FIELD PLOT  /  LOCAL SURVEY EXTENT");
            surfaceHeading.style.position = Position.Absolute;
            surfaceHeading.style.left = 12;
            surfaceHeading.style.top = 8;
            surfaceHeading.style.color = new Color(0.22f, 0.24f, 0.20f);
            surfaceHeading.style.fontSize = 10;
            surfaceHeading.style.unityFontStyleAndWeight = FontStyle.Bold;
            _chartSurface.Add(surfaceHeading);

            for (int line = 1; line <= 3; line++)
            {
                float percent = line * 25f;
                VisualElement vertical = new VisualElement();
                vertical.style.position = Position.Absolute;
                vertical.style.left = new Length(percent, LengthUnit.Percent);
                vertical.style.top = 0;
                vertical.style.bottom = 0;
                vertical.style.width = 1;
                vertical.style.backgroundColor = new Color(0.34f, 0.35f, 0.29f, 0.24f);
                _chartSurface.Add(vertical);

                VisualElement horizontal = new VisualElement();
                horizontal.style.position = Position.Absolute;
                horizontal.style.top = new Length(percent, LengthUnit.Percent);
                horizontal.style.left = 0;
                horizontal.style.right = 0;
                horizontal.style.height = 1;
                horizontal.style.backgroundColor = new Color(0.34f, 0.35f, 0.29f, 0.24f);
                _chartSurface.Add(horizontal);
            }

            _chartRegionLabel.text = chartController.HasCurrentChart
                ? RegionalChartController.GetDisplayName(chartController.CurrentRegionId).ToUpperInvariant()
                : "NO CHART ON FILE";
            if (chartController.HasCurrentChart)
            {
                RegionalHistoryAndPlotCatalog.RegionOverview overview;
                string statusText = RegionalHistoryAndPlotCatalog.GetRegionOverview(chartController.CurrentRegionId, out overview)
                    ? overview.Summary
                    : "Only waters physically visited are recorded. Unknown regions are omitted.";

                GreyhavenQuestController quest = FindFirstObjectByType<GreyhavenQuestController>();
                if (quest != null)
                {
                    statusText += "\n\nACT I  ·  " + GreyhavenQuestPolicy.GetStageTitle(quest.CurrentStage).ToUpperInvariant() +
                                  "\n" + GreyhavenQuestPolicy.GetNextStepGuidance(quest.CurrentStage);
                }
                _chartStatusLabel.text = statusText;
            }
            else
            {
                _chartStatusLabel.text = "NO CHART ON FILE. This water remains unrecorded.";
            }

            if (!chartController.HasCurrentChart)
            {
                Label unknown = new Label("UNRECORDED WATER\nNO MARKS  /  NO BEARINGS");
                unknown.style.position = Position.Absolute;
                unknown.style.left = new Length(15, LengthUnit.Percent);
                unknown.style.top = new Length(42, LengthUnit.Percent);
                unknown.style.color = new Color(0.28f, 0.28f, 0.23f);
                unknown.style.unityTextAlign = TextAnchor.MiddleCenter;
                unknown.style.width = new Length(70, LengthUnit.Percent);
                unknown.style.whiteSpace = WhiteSpace.Normal;
                _chartSurface.Add(unknown);
            }
            else
            {
                AddChartMarker(chartController.GetChartPosition(chartController.VesselPosition), "VESSEL", false);
                List<DeepOceanPhenomenonSite> knownSites = chartController.GetKnownSitesForCurrentRegion();
                for (int i = 0; i < knownSites.Count; i++)
                {
                    DeepOceanPhenomenonSite site = knownSites[i];
                    AddChartMarker(chartController.GetChartPosition(site.transform.position),
                        (i + 1).ToString("00"), true);
                    Label siteLabel = new Label(site.DisplayName);
                    siteLabel.style.color = new Color(0.24f, 0.20f, 0.16f);
                    siteLabel.style.fontSize = 10;
                    siteLabel.style.marginBottom = 4;
                    _chartSiteList.Add(siteLabel);
                }
                if (knownSites.Count == 0)
                {
                    Label none = new Label("No confirmed site marks. Use the Sounding Rig to record a return.");
                    none.style.color = new Color(0.73f, 0.76f, 0.70f);
                    none.style.whiteSpace = WhiteSpace.Normal;
                    _chartSiteList.Add(none);
                }
            }

            List<string> visitedNames = chartController.GetVisitedRegionNames();
            for (int i = 0; i < visitedNames.Count; i++)
            {
                Label visited = new Label("•  " + visitedNames[i]);
                visited.style.color = new Color(0.75f, 0.79f, 0.72f);
                visited.style.fontSize = 11;
                _chartVisitedList.Add(visited);
            }
        }

        private void AddChartMarker(Vector2 normalizedPosition, string label, bool isSite)
        {
            VisualElement marker = new VisualElement();
            marker.style.position = Position.Absolute;
            marker.style.left = new Length(normalizedPosition.x * 100f, LengthUnit.Percent);
            marker.style.top = new Length(normalizedPosition.y * 100f, LengthUnit.Percent);
            marker.style.width = isSite ? 13 : 17;
            marker.style.height = isSite ? 13 : 17;
            marker.style.marginLeft = isSite ? -6 : -8;
            marker.style.marginTop = isSite ? -6 : -8;
            marker.style.backgroundColor = isSite
                ? new Color(0.63f, 0.19f, 0.12f)
                : new Color(0.10f, 0.20f, 0.18f);
            marker.style.borderTopLeftRadius = 20;
            marker.style.borderTopRightRadius = 20;
            marker.style.borderBottomLeftRadius = 20;
            marker.style.borderBottomRightRadius = 20;
            marker.tooltip = isSite ? "Recorded sounding site" : "Current vessel position";
            _chartSurface.Add(marker);

            Label markerLabel = new Label(label);
            markerLabel.style.position = Position.Absolute;
            markerLabel.style.left = new Length(normalizedPosition.x * 100f, LengthUnit.Percent);
            markerLabel.style.top = new Length(normalizedPosition.y * 100f, LengthUnit.Percent);
            markerLabel.style.marginLeft = 10;
            markerLabel.style.marginTop = -6;
            markerLabel.style.color = new Color(0.18f, 0.20f, 0.17f);
            markerLabel.style.fontSize = 9;
            markerLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            _chartSurface.Add(markerLabel);
        }

        private void BuildInventoryPanel()
        {
            _inventoryPanel = new VisualElement();
            _inventoryPanel.style.position = Position.Absolute;
            _inventoryPanel.style.left = 0;
            _inventoryPanel.style.right = 0;
            _inventoryPanel.style.top = 0;
            _inventoryPanel.style.bottom = 0;
            _inventoryPanel.style.justifyContent = Justify.Center;
            _inventoryPanel.style.alignItems = Align.Center;
            _inventoryPanel.style.backgroundColor = new Color(0.008f, 0.02f, 0.024f, 0.88f);
            _inventoryPanel.style.display = DisplayStyle.None;
            _inventoryPanel.pickingMode = PickingMode.Position;
            _root.Add(_inventoryPanel);

            VisualElement window = new VisualElement();
            window.style.width = new Length(94, LengthUnit.Percent);
            window.style.maxWidth = 1040;
            window.style.maxHeight = new Length(92, LengthUnit.Percent);
            window.style.paddingLeft = 20;
            window.style.paddingRight = 20;
            window.style.paddingTop = 16;
            window.style.paddingBottom = 16;
            window.style.backgroundColor = new Color(0.045f, 0.085f, 0.09f, 0.99f);
            window.style.borderTopWidth = 2;
            window.style.borderTopColor = new Color(0.65f, 0.31f, 0.21f);
            window.style.borderBottomWidth = 1;
            window.style.borderBottomColor = new Color(0.33f, 0.43f, 0.42f);
            window.style.flexDirection = FlexDirection.Column;
            _inventoryPanel.Add(window);

            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.marginBottom = 12;
            window.Add(header);

            Label heading = new Label("VESSEL HOLD");
            heading.style.color = new Color(0.91f, 0.86f, 0.72f);
            heading.style.fontSize = 20;
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            header.Add(heading);

            Button close = MakeButton("CLOSE  [ESC]", () => SetInventoryVisible(false));
            header.Add(close);

            _usedCellsLabel = new Label("0 / 63 CELLS");
            _usedCellsLabel.style.color = new Color(0.66f, 0.76f, 0.72f);
            _usedCellsLabel.style.fontSize = 12;
            _usedCellsLabel.style.marginBottom = 10;
            window.Add(_usedCellsLabel);

            VisualElement body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.flexGrow = 1;
            body.style.minHeight = 0;
            window.Add(body);

            VisualElement holdSide = new VisualElement();
            holdSide.style.flexGrow = 1;
            holdSide.style.marginRight = 18;
            holdSide.style.minWidth = 0;
            body.Add(holdSide);

            VisualElement gridFrame = new VisualElement();
            gridFrame.style.paddingLeft = 10;
            gridFrame.style.paddingRight = 10;
            gridFrame.style.paddingTop = 10;
            gridFrame.style.paddingBottom = 10;
            gridFrame.style.backgroundColor = new Color(0.018f, 0.04f, 0.046f);
            gridFrame.style.borderTopWidth = 1;
            gridFrame.style.borderTopColor = new Color(0.29f, 0.39f, 0.38f);
            holdSide.Add(gridFrame);

            _gridContainer = new VisualElement();
            _gridContainer.style.flexDirection = FlexDirection.Column;
            _gridContainer.style.alignItems = Align.FlexStart;
            gridFrame.Add(_gridContainer);

            _selectedItemLabel = new Label("Select cargo to move or inspect.");
            _selectedItemLabel.style.color = new Color(0.77f, 0.79f, 0.72f);
            _selectedItemLabel.style.whiteSpace = WhiteSpace.Normal;
            _selectedItemLabel.style.marginTop = 10;
            holdSide.Add(_selectedItemLabel);

            VisualElement actions = new VisualElement();
            actions.style.flexDirection = FlexDirection.Row;
            actions.style.flexWrap = Wrap.Wrap;
            actions.style.marginTop = 9;
            holdSide.Add(actions);
            actions.Add(MakeButton("ROTATE  [R]", RotateSelected));
            actions.Add(MakeButton("REMOVE", RemoveSelected));

            VisualElement catalogue = new VisualElement();
            catalogue.style.width = 270;
            catalogue.style.minWidth = 220;
            catalogue.style.paddingLeft = 12;
            catalogue.style.paddingRight = 12;
            catalogue.style.paddingTop = 10;
            catalogue.style.paddingBottom = 10;
            catalogue.style.backgroundColor = new Color(0.025f, 0.06f, 0.067f);
            body.Add(catalogue);

            Label catalogueTitle = new Label("CATCH INTAKE");
            catalogueTitle.style.color = new Color(0.86f, 0.83f, 0.72f);
            catalogueTitle.style.fontSize = 14;
            catalogueTitle.style.unityFontStyleAndWeight = FontStyle.Bold;
            catalogue.Add(catalogueTitle);

            Label catalogueNote = new Label("F: timed fishing  ·  G: precision dredging. Prototype intake remains available for testing.");
            catalogueNote.style.color = new Color(0.62f, 0.70f, 0.66f);
            catalogueNote.style.fontSize = 11;
            catalogueNote.style.whiteSpace = WhiteSpace.Normal;
            catalogueNote.style.marginTop = 5;
            catalogueNote.style.marginBottom = 10;
            catalogue.Add(catalogueNote);

            _catalogueContainer = new VisualElement();
            _catalogueContainer.style.flexDirection = FlexDirection.Column;
            catalogue.Add(_catalogueContainer);

            _statusLabel = new Label("The hold is clear.");
            _statusLabel.style.color = new Color(0.80f, 0.72f, 0.57f);
            _statusLabel.style.fontSize = 12;
            _statusLabel.style.whiteSpace = WhiteSpace.Normal;
            _statusLabel.style.marginTop = 12;
            window.Add(_statusLabel);

            Label controlsHint = new Label("Select a packed item, then click an empty cell to move it. R rotates. Quest cargo cannot be discarded.");
            controlsHint.style.color = new Color(0.56f, 0.65f, 0.62f);
            controlsHint.style.fontSize = 11;
            controlsHint.style.whiteSpace = WhiteSpace.Normal;
            controlsHint.style.marginTop = 6;
            window.Add(controlsHint);
        }

        private void RefreshInventory()
        {
            if (_gridContainer == null || cargoHold == null) return;

            _gridContainer.Clear();
            for (int y = cargoHold.Height - 1; y >= 0; y--)
            {
                VisualElement row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.marginBottom = 3;
                _gridContainer.Add(row);

                for (int x = 0; x < cargoHold.Width; x++)
                {
                    int cellX = x;
                    int cellY = y;
                    CargoPlacement placement;
                    bool hasCargo = cargoHold.TryGetPlacementAtCell(x, y, out placement);
                    bool blocked = cargoHold.IsCellBlocked(x, y);

                    string label = blocked ? "×" : string.Empty;
                    Color background = blocked
                        ? new Color(0.16f, 0.19f, 0.18f)
                        : new Color(0.11f, 0.17f, 0.17f);

                    if (hasCargo)
                    {
                        CargoItemDefinition definition = cargoHold.GetItemDefinition(placement.itemId);
                        label = definition == null
                            ? "?"
                            : (x == placement.anchorX && y == placement.anchorY
                                ? ShortName(definition.DisplayName)
                                : "·");
                        background = string.Equals(placement.instanceId, _selectedInstanceId, StringComparison.Ordinal)
                            ? new Color(0.63f, 0.28f, 0.18f)
                            : new Color(0.25f, 0.39f, 0.35f);
                    }

                    Button cellButton = MakeButton(label, () => HandleCellPressed(cellX, cellY));
                    cellButton.style.width = 43;
                    cellButton.style.height = 41;
                    cellButton.style.minWidth = 43;
                    cellButton.style.paddingLeft = 1;
                    cellButton.style.paddingRight = 1;
                    cellButton.style.paddingTop = 1;
                    cellButton.style.paddingBottom = 1;
                    cellButton.style.marginRight = 3;
                    cellButton.style.backgroundColor = background;
                    cellButton.style.color = new Color(0.92f, 0.91f, 0.83f);
                    cellButton.style.fontSize = 11;
                    cellButton.style.unityFontStyleAndWeight = FontStyle.Bold;
                    row.Add(cellButton);
                }
            }

            int used = cargoHold.GetUsedCellCount();
            _usedCellsLabel.text = used + " / " + (cargoHold.Width * cargoHold.Height) + " CELLS OCCUPIED";

            CargoPlacement selected = FindSelectedPlacement();
            if (selected == null)
            {
                _selectedInstanceId = null;
                _selectedItemLabel.text = "Select cargo to inspect or move it.";
            }
            else
            {
                CargoItemDefinition definition = cargoHold.GetItemDefinition(selected.itemId);
                string name = definition != null ? definition.DisplayName : selected.itemId;
                _selectedRotation = selected.rotationQuarterTurns;
                _selectedItemLabel.text = name + "  ·  Qty " + selected.quantity +
                    "  ·  Quality " + selected.quality.ToString("P0") +
                    "  ·  Freshness " + selected.freshness.ToString("P0") +
                    "  ·  Rotation " + (selected.rotationQuarterTurns * 90) + "°";
            }

            RefreshCatalogue();
        }

        private void RefreshCatalogue()
        {
            if (_catalogueContainer == null || cargoHold == null) return;
            _catalogueContainer.Clear();

            IReadOnlyList<CargoItemDefinition> definitions = cargoHold.ItemDefinitions;
            for (int i = 0; i < definitions.Count; i++)
            {
                CargoItemDefinition definition = definitions[i];
                if (definition == null || definition.Category == CargoItemCategory.Quest ||
                    definition.Category == CargoItemCategory.Equipment)
                    continue;

                string itemId = definition.ItemId;
                string itemName = definition.DisplayName;
                Button intake = MakeButton("+  " + itemName, () => IntakePrototypeCatch(itemId));
                intake.style.width = new Length(100, LengthUnit.Percent);
                intake.style.marginBottom = 6;
                intake.style.unityTextAlign = TextAnchor.MiddleLeft;
                _catalogueContainer.Add(intake);
            }
        }

        private void HandleCellPressed(int x, int y)
        {
            if (cargoHold == null) return;

            CargoPlacement clicked;
            if (cargoHold.TryGetPlacementAtCell(x, y, out clicked))
            {
                if (string.Equals(clicked.instanceId, _selectedInstanceId, StringComparison.Ordinal))
                {
                    SetStatus("That cell belongs to the selected cargo.");
                }
                else
                {
                    _selectedInstanceId = clicked.instanceId;
                    _selectedRotation = clicked.rotationQuarterTurns;
                    SetStatus("Selected " + clicked.itemId + ".");
                }
                RefreshInventory();
                return;
            }

            if (cargoHold.IsCellBlocked(x, y))
            {
                SetStatus("That part of the hold is obstructed.");
                return;
            }

            CargoPlacement selected = FindSelectedPlacement();
            if (selected == null)
            {
                SetStatus("Choose a cargo item before moving it.");
                return;
            }

            if (cargoHold.TryMove(selected.instanceId, x, y, _selectedRotation))
            {
                SetStatus("Cargo repositioned.");
                RefreshInventory();
            }
            else
            {
                SetStatus("That shape will not fit there. Existing cargo was left untouched.");
            }
        }

        private void IntakePrototypeCatch(string itemId)
        {
            if (cargoHold == null) return;

            string instanceId;
            if (cargoHold.TryPlaceFirstFit(itemId, 1, 0.92f, 1f, out instanceId))
            {
                _selectedInstanceId = instanceId;
                SetStatus("Catch packed into the first available space.");
            }
            else
            {
                SetStatus("No space for that catch. Rearrange the hold or return to harbour.");
            }

            RefreshInventory();
        }

        private void RotateSelected()
        {
            CargoPlacement selected = FindSelectedPlacement();
            if (selected == null)
            {
                SetStatus("Select cargo before rotating it.");
                return;
            }

            _selectedRotation = (_selectedRotation + 1) % 4;
            _selectedItemLabel.text = "Rotation preview: " + (_selectedRotation * 90) +
                                      "°. Click an empty cell to apply it.";
            SetStatus("Rotation preview changed. Placement is committed only when it fits.");
        }

        private void RemoveSelected()
        {
            CargoPlacement selected = FindSelectedPlacement();
            if (selected == null)
            {
                SetStatus("Select cargo before removing it.");
                return;
            }

            CargoItemDefinition definition = cargoHold.GetItemDefinition(selected.itemId);
            if (definition != null && (definition.IsQuestCritical || definition.Category == CargoItemCategory.Equipment))
            {
                SetStatus("Quest cargo and installed equipment cannot be discarded here.");
                return;
            }

            CargoPlacement removed;
            if (cargoHold.TryRemove(selected.instanceId, out removed))
            {
                _selectedInstanceId = null;
                SetStatus("Removed " + (definition != null ? definition.DisplayName : removed.itemId) + ".");
            }

            RefreshInventory();
        }

        private CargoPlacement FindSelectedPlacement()
        {
            if (cargoHold == null || string.IsNullOrEmpty(_selectedInstanceId)) return null;

            IReadOnlyList<CargoPlacement> placements = cargoHold.Placements;
            for (int i = 0; i < placements.Count; i++)
            {
                CargoPlacement placement = placements[i];
                if (placement != null &&
                    string.Equals(placement.instanceId, _selectedInstanceId, StringComparison.Ordinal))
                    return placement;
            }

            return null;
        }

        private void BuildJournalPanel()
        {
            _journalPanel = new VisualElement();
            _journalPanel.style.position = Position.Absolute;
            _journalPanel.style.left = 0;
            _journalPanel.style.right = 0;
            _journalPanel.style.top = 0;
            _journalPanel.style.bottom = 0;
            _journalPanel.style.justifyContent = Justify.Center;
            _journalPanel.style.alignItems = Align.Center;
            _journalPanel.style.backgroundColor = new Color(0.008f, 0.018f, 0.021f, 0.96f);
            _journalPanel.style.display = DisplayStyle.None;
            _journalPanel.pickingMode = PickingMode.Position;
            _root.Add(_journalPanel);

            VisualElement window = new VisualElement();
            window.style.width = new Length(96, LengthUnit.Percent);
            window.style.maxWidth = 1220;
            window.style.maxHeight = new Length(94, LengthUnit.Percent);
            window.style.minHeight = 420;
            window.style.paddingLeft = 20;
            window.style.paddingRight = 20;
            window.style.paddingTop = 16;
            window.style.paddingBottom = 16;
            window.style.backgroundColor = new Color(0.055f, 0.075f, 0.073f, 1f);
            window.style.borderTopWidth = 2;
            window.style.borderTopColor = new Color(0.70f, 0.43f, 0.25f);
            window.style.flexDirection = FlexDirection.Column;
            _journalPanel.Add(window);

            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.justifyContent = Justify.SpaceBetween;
            header.style.marginBottom = 12;
            window.Add(header);

            VisualElement heading = new VisualElement();
            heading.style.flexDirection = FlexDirection.Column;
            header.Add(heading);
            Label title = new Label("FIELD JOURNAL  /  RECOVERY REGISTER");
            title.style.color = new Color(0.91f, 0.85f, 0.71f);
            title.style.fontSize = 20;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.Add(title);
            _journalCountLabel = new Label("NO SPECIMENS OR OBJECTS RECORDED");
            _journalCountLabel.style.color = new Color(0.68f, 0.76f, 0.70f);
            _journalCountLabel.style.fontSize = 12;
            heading.Add(_journalCountLabel);
            header.Add(MakeButton("CLOSE  [J / ESC]", () => SetJournalVisible(false)));

            VisualElement filters = new VisualElement();
            filters.style.flexDirection = FlexDirection.Row;
            filters.style.marginBottom = 10;
            window.Add(filters);
            filters.Add(MakeButton("ALL RECORDS", () => { _journalFilter = 0; RefreshJournal(); }));
            filters.Add(MakeButton("SPECIMENS", () => { _journalFilter = 1; RefreshJournal(); }));
            filters.Add(MakeButton("RECOVERED OBJECTS", () => { _journalFilter = 2; RefreshJournal(); }));
            filters.Add(MakeButton("UNEXPLAINED FINDINGS", () => { _journalFilter = 3; RefreshJournal(); }));

            VisualElement body = new VisualElement();
            body.style.flexDirection = FlexDirection.Row;
            body.style.flexGrow = 1f;
            body.style.minHeight = 0;
            window.Add(body);

            ScrollView listScroll = new ScrollView(ScrollViewMode.Vertical);
            listScroll.style.width = new Length(38, LengthUnit.Percent);
            listScroll.style.minWidth = 250;
            listScroll.style.maxWidth = 410;
            listScroll.style.marginRight = 18;
            listScroll.style.paddingRight = 8;
            listScroll.style.backgroundColor = new Color(0.035f, 0.055f, 0.055f);
            body.Add(listScroll);
            _journalList = listScroll;

            ScrollView detailScroll = new ScrollView(ScrollViewMode.Vertical);
            detailScroll.style.flexGrow = 1f;
            detailScroll.style.minWidth = 0;
            detailScroll.style.paddingLeft = 18;
            detailScroll.style.paddingRight = 18;
            detailScroll.style.paddingTop = 12;
            detailScroll.style.backgroundColor = new Color(0.075f, 0.095f, 0.088f);
            body.Add(detailScroll);
            _journalDetail = detailScroll;
        }

        private void ToggleJournal()
        {
            if (_journalOpen)
            {
                SetJournalVisible(false);
                return;
            }

            if (_inventoryOpen || _chartOpen || IsDialogueOpen ||
                (docksideHub != null && docksideHub.IsMenuOpen) ||
                (frontEnd != null && frontEnd.IsOverlayOpen) ||
                Time.timeScale <= 0.0001f ||
                (_seaState != null && _seaState.IsGameplayActionBusy))
                return;

            SetJournalVisible(true);
        }

        private void SetJournalVisible(bool visible)
        {
            if (_journalPanel == null) return;
            _journalOpen = visible;
            _journalPanel.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (visible)
            {
                RefreshJournal();
                AcquirePause();
            }
            else
            {
                ReleasePauseWhenUiClosed();
            }
        }

        private void RefreshJournal()
        {
            if (_journalList == null || _journalDetail == null) return;
            if (fishingSystem == null)
                fishingSystem = FindFirstObjectByType<FishingSystemDirector>();
            if (soundingRig == null)
                soundingRig = FindFirstObjectByType<SoundingRigController>();

            _journalList.Clear();
            _journalDetail.Clear();
            List<CargoItemDefinition> records = new List<CargoItemDefinition>();
            IReadOnlyList<CargoItemDefinition> definitions = cargoHold != null
                ? cargoHold.ItemDefinitions
                : Array.Empty<CargoItemDefinition>();
            IReadOnlyCollection<string> discovered = fishingSystem != null
                ? fishingSystem.DiscoveredFieldItemIds
                : new List<string>();

            for (int i = 0; i < definitions.Count; i++)
            {
                CargoItemDefinition definition = definitions[i];
                if (definition == null || !discovered.Contains(definition.ItemId)) continue;
                bool specimen = definition.Category == CargoItemCategory.Fish ||
                    definition.Category == CargoItemCategory.Shellfish ||
                    definition.Category == CargoItemCategory.Cephalopod ||
                    definition.Category == CargoItemCategory.Seaweed;
                if (_journalFilter == 3 || (_journalFilter == 1 && !specimen) ||
                    (_journalFilter == 2 && specimen)) continue;
                records.Add(definition);
            }
            records.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));

            List<DeepOceanPhenomenonSite> findings = new List<DeepOceanPhenomenonSite>();
            if (soundingRig != null && (_journalFilter == 0 || _journalFilter == 3))
            {
                DeepOceanPhenomenonSite[] knownSites =
                    FindObjectsByType<DeepOceanPhenomenonSite>(FindObjectsSortMode.None);
                foreach (string siteId in soundingRig.DiscoveredSiteIds)
                {
                    DeepOceanPhenomenonSite site = Array.Find(knownSites,
                        candidate => candidate != null && string.Equals(candidate.SiteId, siteId, StringComparison.Ordinal));
                    if (site != null) findings.Add(site);
                }
                findings.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));
            }

            int unread = 0;
            for (int i = 0; i < records.Count; i++)
            {
                string region, recordedAt;
                bool read;
                if (fishingSystem != null &&
                    fishingSystem.TryGetFieldJournalMetadata(records[i].ItemId, out region, out recordedAt, out read) &&
                    !read && !string.Equals(_selectedJournalItemId, records[i].ItemId, StringComparison.Ordinal))
                    unread++;
            }
            for (int i = 0; i < findings.Count; i++)
            {
                string region, recordedAt;
                bool read;
                if (soundingRig.TryGetFindingMetadata(findings[i].SiteId, out region, out recordedAt, out read) &&
                    !read && !string.Equals(_selectedJournalFindingId, findings[i].SiteId, StringComparison.Ordinal))
                    unread++;
            }

            int totalItems = fishingSystem != null ? fishingSystem.DiscoveredFieldItemIds.Count : records.Count;
            int totalFindings = soundingRig != null ? soundingRig.DiscoveredSiteIds.Count : findings.Count;
            int totalCatalog = totalItems + totalFindings;
            string archiveSummary = FieldJournalPolicy.BuildArchiveSummary(records.Count + findings.Count, totalCatalog, unread);
            _journalCountLabel.text = archiveSummary.ToUpperInvariant();

            if (records.Count == 0 && findings.Count == 0)
            {
                Label empty = new Label("NO ENTRIES IN THIS REGISTER.\n\nSecure a specimen or salvage object, or use the Sounding Rig to record a repeatable return. Unconfirmed observations are not added to the journal.");
                empty.style.color = new Color(0.70f, 0.75f, 0.69f);
                empty.style.whiteSpace = WhiteSpace.Normal;
                empty.style.paddingLeft = 14;
                empty.style.paddingTop = 18;
                _journalList.Add(empty);
                AddJournalDetailLabel("NOTHING RECORDED", "The journal does not invent entries for cargo you have not secured or signals you have not confirmed.");
                return;
            }

            for (int i = 0; i < records.Count; i++)
            {
                CargoItemDefinition item = records[i];
                string region, recordedAt;
                bool read;
                if (fishingSystem != null)
                    fishingSystem.TryGetFieldJournalMetadata(item.ItemId, out region, out recordedAt, out read);
                else
                {
                    region = "unknown";
                    recordedAt = string.Empty;
                    read = true;
                }

                if (string.Equals(_selectedJournalItemId, item.ItemId, StringComparison.Ordinal)) read = true;
                string prefix = item.Category == CargoItemCategory.Salvage ? "RECOVERED OBJECT" : "SPECIMEN";
                string rowText = (read ? "" : "●  ") + prefix + "\n" + item.DisplayName +
                    "\n" + RegionalChartController.GetDisplayName(region);
                Button row = MakeButton(rowText, () =>
                {
                    _selectedJournalItemId = item.ItemId;
                    _selectedJournalFindingId = string.Empty;
                    RefreshJournal();
                });
                row.style.width = new Length(100, LengthUnit.Percent);
                row.style.minHeight = 68;
                row.style.unityTextAlign = TextAnchor.MiddleLeft;
                row.style.whiteSpace = WhiteSpace.Normal;
                row.style.marginBottom = 5;
                row.style.backgroundColor = string.Equals(_selectedJournalItemId, item.ItemId, StringComparison.Ordinal)
                    ? new Color(0.20f, 0.25f, 0.21f)
                    : new Color(0.10f, 0.15f, 0.14f);
                _journalList.Add(row);
            }

            for (int i = 0; i < findings.Count; i++)
            {
                DeepOceanPhenomenonSite site = findings[i];
                string region, recordedAt;
                bool read;
                soundingRig.TryGetFindingMetadata(site.SiteId, out region, out recordedAt, out read);
                if (string.Equals(_selectedJournalFindingId, site.SiteId, StringComparison.Ordinal)) read = true;
                Button row = MakeButton((read ? "" : "●  ") + "UNEXPLAINED FINDING\n" +
                    site.DisplayName + "\n" + RegionalChartController.GetDisplayName(region), () =>
                {
                    _selectedJournalItemId = string.Empty;
                    _selectedJournalFindingId = site.SiteId;
                    RefreshJournal();
                });
                row.style.width = new Length(100, LengthUnit.Percent);
                row.style.minHeight = 68;
                row.style.unityTextAlign = TextAnchor.MiddleLeft;
                row.style.whiteSpace = WhiteSpace.Normal;
                row.style.marginBottom = 5;
                row.style.backgroundColor = string.Equals(_selectedJournalFindingId, site.SiteId, StringComparison.Ordinal)
                    ? new Color(0.25f, 0.20f, 0.17f)
                    : new Color(0.10f, 0.15f, 0.14f);
                _journalList.Add(row);
            }

            CargoItemDefinition selected = _journalFilter == 3 ? null : records.Find(item =>
                string.Equals(item.ItemId, _selectedJournalItemId, StringComparison.Ordinal));
            if (selected != null)
            {
                ShowJournalEntry(selected);
                return;
            }

            DeepOceanPhenomenonSite selectedFinding = findings.Find(site =>
                string.Equals(site.SiteId, _selectedJournalFindingId, StringComparison.Ordinal));
            if (selectedFinding != null)
            {
                ShowJournalFinding(selectedFinding);
                return;
            }

            if (_journalFilter != 3 && records.Count > 0)
            {
                _selectedJournalItemId = records[0].ItemId;
                _selectedJournalFindingId = string.Empty;
                ShowJournalEntry(records[0]);
                return;
            }

            if (findings.Count > 0)
            {
                selectedFinding = findings[0];
                _selectedJournalFindingId = selectedFinding.SiteId;
                _selectedJournalItemId = string.Empty;
                ShowJournalFinding(selectedFinding);
            }
        }

        private void ShowJournalEntry(CargoItemDefinition item)
        {
            if (item == null) return;
            string region, recordedAt;
            bool read;
            if (fishingSystem != null)
                fishingSystem.TryGetFieldJournalMetadata(item.ItemId, out region, out recordedAt, out read);
            else
            {
                region = "unknown";
                recordedAt = string.Empty;
                read = true;
            }
            if (fishingSystem != null) fishingSystem.MarkFieldJournalEntryRead(item.ItemId);

            string kind = item.Category == CargoItemCategory.Salvage ? "RECOVERED OBJECT" : "BIOLOGICAL SPECIMEN";
            AddJournalDetailArtwork(
                GameArtCatalog.ResolveItemOrCatchPath(item.ItemId) ??
                GameArtCatalog.ResolveItemOrCatchPath(item.DisplayName) ??
                GameArtCatalog.ResolveRegionPlatePath(region));
            AddJournalDetailLabel(kind + "  /  " + item.ItemId, item.DisplayName.ToUpperInvariant());
            AddJournalDetailLabel("RECOVERY RECORD",
                "LOCATION: " + RegionalChartController.GetDisplayName(region) +
                "\nRECORDED: " + FormatJournalDate(recordedAt) +
                "\nCLASSIFICATION: " + item.Category.ToString().ToUpperInvariant());
            AddJournalDetailLabel("FIELD DESCRIPTION", GetJournalDescription(item));
            if (item.Category != CargoItemCategory.Salvage)
            {
                AddJournalDetailLabel("OBSERVED PROFILE",
                    "HABITAT: " + item.Habitats +
                    "\nMARKET CLASS: " + item.MarketClass +
                    "\nDEPTH: " + item.MinimumDepthMetres.ToString("0") + "–" +
                    item.MaximumDepthMetres.ToString("0") + " m" +
                    "\nPREFERRED METHOD: " + item.PreferredTechnique);
            }
            AddJournalDetailLabel("UNRESOLVED NOTES",
                item.Category == CargoItemCategory.Salvage
                    ? "Material, wear and markings are recorded as evidence. The object's maker, intended use and route into the wreck field remain unconfirmed."
                    : "The specimen is identified by the current catalogue. Its presence here does not explain the unusual returns reported elsewhere in these waters.");
            AddJournalDetailLabel("ARCHIVE STATUS", "RECOVERED AND SECURED  /  ENTRY RETAINED IN CAMPAIGN RECORD");
            RegionalHistoryAndPlotCatalog.RegionOverview entryRegion;
            if (RegionalHistoryAndPlotCatalog.GetRegionOverview(region, out entryRegion))
                AddJournalDetailLabel("WATERS OF ORIGIN  /  " + entryRegion.DisplayName.ToUpperInvariant(), entryRegion.Summary);
        }

        private void ShowJournalFinding(DeepOceanPhenomenonSite site)
        {
            if (site == null) return;
            string region, recordedAt;
            bool read;
            soundingRig.TryGetFindingMetadata(site.SiteId, out region, out recordedAt, out read);
            soundingRig.MarkFindingRead(site.SiteId);
            AddJournalDetailArtwork(GameArtCatalog.ResolveRegionPlatePath(region));
            AddJournalDetailLabel("UNEXPLAINED FINDING  /  " + site.SiteId, site.DisplayName.ToUpperInvariant());
            AddJournalDetailLabel("SURVEY RECORD",
                "LOCATION: " + RegionalChartController.GetDisplayName(region) +
                "\nRECORDED: " + FormatJournalDate(recordedAt) +
                "\nRETURN TYPE: " + site.PhenomenonType.ToString().ToUpperInvariant() +
                "\nDEPTH: " + site.DepthMeters.ToString("0") + " m");
            AddJournalDetailLabel("EVIDENCE CLASS", site.EvidenceLabel);
            AddJournalDetailLabel("FIRST OBSERVATION", site.FirstSurveyNote);
            AddJournalDetailLabel("UNRESOLVED NOTES",
                "The sounding is repeatable enough to be entered in the survey register. Its source has not been established. A recorded return is not a confirmed explanation.");
            AddJournalDetailLabel("ARCHIVE STATUS", "SOUNDING RECORDED  /  ORIGIN UNRESOLVED");
            RegionalHistoryAndPlotCatalog.RegionOverview findingRegion;
            if (RegionalHistoryAndPlotCatalog.GetRegionOverview(region, out findingRegion))
                AddJournalDetailLabel("WATERS OF RECORD  /  " + findingRegion.DisplayName.ToUpperInvariant(), findingRegion.Summary);
        }

        private void AddJournalDetailArtwork(string resourcePath)
        {
            Texture2D tex = GameArtCatalog.LoadTexture(resourcePath);
            if (tex == null) return;

            VisualElement art = new VisualElement();
            art.style.width = new Length(100, LengthUnit.Percent);
            art.style.height = 170;
            art.style.marginBottom = 10;
            art.style.backgroundColor = new Color(0.06f, 0.09f, 0.10f, 1f);
            art.style.backgroundImage = new StyleBackground(tex);
            art.style.unityBackgroundScaleMode = ScaleMode.ScaleToFit;
            art.style.borderTopWidth = 1;
            art.style.borderBottomWidth = 1;
            art.style.borderLeftWidth = 1;
            art.style.borderRightWidth = 1;
            art.style.borderTopColor = new Color(0.38f, 0.46f, 0.44f, 0.85f);
            art.style.borderBottomColor = new Color(0.38f, 0.46f, 0.44f, 0.85f);
            art.style.borderLeftColor = new Color(0.38f, 0.46f, 0.44f, 0.85f);
            art.style.borderRightColor = new Color(0.38f, 0.46f, 0.44f, 0.85f);
            _journalDetail.Add(art);
        }

        private void AddJournalDetailLabel(string heading, string body)
        {
            Label title = new Label(heading);
            title.style.color = new Color(0.83f, 0.65f, 0.46f);
            title.style.fontSize = 11;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.marginTop = 12;
            title.style.marginBottom = 5;
            _journalDetail.Add(title);

            Label text = new Label(body);
            text.style.color = new Color(0.84f, 0.86f, 0.79f);
            text.style.fontSize = 14;
            text.style.whiteSpace = WhiteSpace.Normal;
            text.style.marginBottom = 8;
            _journalDetail.Add(text);
        }

        private static string FormatJournalDate(string recordedAtUtc)
        {
            DateTime parsed;
            if (DateTime.TryParse(recordedAtUtc, null,
                System.Globalization.DateTimeStyles.RoundtripKind, out parsed))
                return parsed.ToLocalTime().ToString("yyyy-MM-dd  HH:mm");
            return "DATE NOT RECORDED";
        }

        private static string GetJournalDescription(CargoItemDefinition item)
        {
            switch (item.ItemId)
            {
                case "FSH-101":
                    return "A fast pelagic billfish with an elongated bill and a high, sail-like dorsal fin. Its recovery suggests open-water passage through the Outer Shoals.";
                case "FSH-102":
                    return "A heavy-bodied coastal and offshore fish, often found around floating structure and current lines. Its presence spans several Greyhaven grounds.";
                case "FSH-103":
                    return "A slender, long-snouted fish associated with reef edges and open coastal water. The narrow profile can be mistaken for drifting debris at a distance.";
                case "FSH-104":
                    return "A powerful open-ocean billfish. The recorded specimen is a trophy-class catch; the journal does not treat size as proof of age.";
                case "FSH-105":
                    return "A long, ribbon-shaped deepwater fish rarely observed near the surface. Its appearance in a secured catch is recorded without assigning a cause.";
                case "SALVAGE-ARCHIVE-01":
                    return "A dense brass weight with worn calibration marks. Salt deposits have collected in the recesses; the original measuring standard is unknown.";
                case "SALVAGE-ARCHIVE-02":
                    return "A fractured ceramic insulator with darkened channels along one edge. No intact cable or instrument was recovered with it.";
                case "SALVAGE-ARCHIVE-03":
                    return "A signal-lamp lens clouded by salt and fine scratches. Its optical assembly is incomplete, and no reliable bearing can be reconstructed.";
                case "SALVAGE-ARCHIVE-04":
                    return "A sealed chart tube with a distorted cap. The contents have not been opened or interpreted by this entry.";
                default:
                    return item.Category == CargoItemCategory.Salvage
                        ? "Recovered from a wreck or debris field. Record its material, condition and recovery location before drawing conclusions."
                        : "A secured specimen from the current catch catalogue. Compare its habitat, depth range and recovery grounds with later observations.";
            }
        }

        private void ToggleInventory()
        {
            // Closing an already-open panel must remain possible even if another
            // state became busy after the panel was opened.
            if (_inventoryOpen)
            {
                SetInventoryVisible(false);
                return;
            }

            if (_chartOpen || _journalOpen || !DocksideModalPolicy.CanOpenInventory(
                    docksideHub != null && docksideHub.IsMenuOpen,
                    frontEnd != null && frontEnd.IsOverlayOpen,
                    IsDialogueOpen) ||
                (_seaState != null && !_seaState.TryClaimInteraction()))
                return;

            SetInventoryVisible(true);
        }

        private void SetInventoryVisible(bool visible)
        {
            if (_inventoryPanel == null) return;
            _inventoryOpen = visible;
            _inventoryPanel.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (visible)
            {
                RefreshInventory();
                AcquirePause();
                SetStatus("Plan the hold before leaving harbour.");
            }
            else
            {
                ReleasePauseWhenUiClosed();
            }
        }

        private void AcquirePause()
        {
            if (_pauseOwned) return;
            _timeScaleBeforeUi = Time.timeScale;
            _pauseOwned = true;
            Time.timeScale = 0f;
        }

        private void ReleasePauseWhenUiClosed()
        {
            bool dialogueVisible = _dialoguePanel != null && _dialoguePanel.style.display == DisplayStyle.Flex;
            if (!dialogueVisible && !_chartOpen && !_inventoryOpen && !_journalOpen) ReleasePause();
        }

        private void ReleasePause()
        {
            if (!_pauseOwned) return;
            Time.timeScale = _timeScaleBeforeUi;
            _pauseOwned = false;
        }

        private void SetStatus(string message)
        {
            if (_statusLabel != null) _statusLabel.text = message;
        }

        public void SetInteractionPrompt(string message)
        {
            if (_promptLabel != null) _promptLabel.text = message ?? string.Empty;
        }

        public void BeginDialogue(string nodeName)
        {
            BeginDialogue(nodeName, null);
        }

        public void BeginDialogue(string nodeName, NpcAgent npc)
        {
            if (dialogueRunner == null)
            {
                Debug.LogError("No DialogueRunner is assigned to GreyhavenRuntimeUI.", this);
                return;
            }

            if (_inventoryOpen || _chartOpen || _journalOpen || (docksideHub != null && docksideHub.IsMenuOpen) ||
                (frontEnd != null && frontEnd.IsOverlayOpen) ||
                Time.timeScale <= 0.0001f || dialogueRunner.IsDialogueRunning)
                return;

            if (npc != null && !npc.CanTalk)
                return;

            _activeNpc = npc;
            if (npc != null && frontEnd != null &&
                frontEnd.TryPlayFirstContact(npc, () => BeginDialogueAfterFirstContact(nodeName)))
                return;

            BeginDialogueAfterFirstContact(nodeName);
        }

        private void BeginDialogueAfterFirstContact(string nodeName)
        {
            if (dialogueRunner == null || dialogueRunner.IsDialogueRunning ||
                _inventoryOpen || _chartOpen ||
                (docksideHub != null && docksideHub.IsMenuOpen) ||
                (frontEnd != null && frontEnd.IsOverlayOpen) ||
                Time.timeScale <= 0.0001f)
                return;

            if (_activeNpc != null && !_activeNpc.CanTalk)
                return;

            if (_seaState != null && !_seaState.TryClaimInteraction())
                return;

            SyncRelationshipVariables();
            RefreshRelationshipMeter();

            dialogueRunner.StartDialogue(string.IsNullOrWhiteSpace(nodeName)
                ? "Greyhaven_Harbourmaster"
                : nodeName);
        }

        /// <summary>Yarn command: <<relationship "stable.event.id" delta>>.</summary>
        public void ApplyRelationshipCommand(string memoryId, int delta)
        {
            if (_activeNpc == null || !_activeNpc.TryApplyRelationshipEvent(memoryId, delta))
                return;

            SyncRelationshipVariables();
            RefreshRelationshipMeter();
        }

        private void SyncRelationshipVariables()
        {
            if (dialogueRunner == null || dialogueRunner.VariableStorage == null)
                return;

            float score = _activeNpc != null ? _activeNpc.RelationshipScore : 50f;
            bool canTalk = _activeNpc == null || _activeNpc.CanTalk;
            bool canTrade = _activeNpc == null || _activeNpc.CanTrade;
            float multiplier = _activeNpc != null ? _activeNpc.BuyPriceMultiplier : 1f;

            dialogueRunner.VariableStorage.SetValue("$npc_relationship", score);
            dialogueRunner.VariableStorage.SetValue("$npc_can_talk", canTalk);
            dialogueRunner.VariableStorage.SetValue("$npc_can_trade", canTrade);
            dialogueRunner.VariableStorage.SetValue("$npc_buy_price_multiplier", multiplier);
        }

        private void RefreshRelationshipMeter()
        {
            if (_relationshipPanel == null)
                return;

            if (_activeNpc == null)
            {
                _relationshipPanel.style.display = DisplayStyle.None;
                return;
            }

            int score = _activeNpc.RelationshipScore;
            _relationshipStatusLabel.text = _activeNpc.DisplayName.ToUpperInvariant() +
                "  /  " + NpcRelationshipRules.GetTierLabel(score).ToUpperInvariant() +
                "  /  " + score + " / 100";
            _relationshipMeterFill.style.width = new Length(score, LengthUnit.Percent);
            _relationshipMeterFill.style.backgroundColor = score < 30
                ? new Color(0.66f, 0.30f, 0.24f)
                : score < 45
                    ? new Color(0.72f, 0.53f, 0.30f)
                    : score < 60
                        ? new Color(0.56f, 0.64f, 0.61f)
                        : new Color(0.35f, 0.67f, 0.54f);
            _relationshipPanel.style.display = DisplayStyle.Flex;
        }

        public void RequestCheckpointAutosave(string checkpointId)
        {
            AutosaveController autosave = FindFirstObjectByType<AutosaveController>();
            if (autosave == null)
            {
                Debug.LogWarning("Dialogue checkpoint requested but no AutosaveController is present.", this);
                return;
            }

            SaveOperationResult result = autosave.RequestCheckpointAutosave(checkpointId);
            if (!result.Success) Debug.LogWarning("Dialogue checkpoint autosave failed: " + result.Message, this);
        }

        public override YarnTask OnDialogueStartedAsync()
        {
            if (_dialoguePanel != null)
            {
                _dialoguePanel.style.display = DisplayStyle.Flex;
                _speakerLabel.text = "GREYHAVEN";
                UpdateSpeakerPortrait(_activeNpc != null ? _activeNpc.DisplayName : null);
                _dialogueText.text = string.Empty;
                _continueButton.style.display = DisplayStyle.None;
                ClearOptions();
                AcquirePause();
            }
            return YarnTask.CompletedTask;
        }

        public override YarnTask OnDialogueCompleteAsync()
        {
            _lineWaiting = false;
            ClearOptions();
            if (_dialoguePanel != null)
            {
                _dialoguePanel.style.display = DisplayStyle.None;
                _dialogueText.text = string.Empty;
                _continueButton.style.display = DisplayStyle.Flex;
            }
            _activeNpc = null;
            UpdateSpeakerPortrait(null);
            RefreshRelationshipMeter();
            ReleasePauseWhenUiClosed();
            return YarnTask.CompletedTask;
        }

        private void UpdateSpeakerPortrait(string speakerName)
        {
            if (_speakerPortrait == null) return;
            string lookup = !string.IsNullOrWhiteSpace(speakerName)
                ? speakerName
                : (_activeNpc != null ? _activeNpc.DisplayName : null);
            string path = GameArtCatalog.ResolvePortraitPath(lookup);
            if (string.IsNullOrEmpty(path) && _activeNpc != null)
                path = GameArtCatalog.ResolvePortraitPath(_activeNpc.NpcId);

            Texture2D portrait = GameArtCatalog.LoadTexture(path);
            if (portrait != null)
            {
                _speakerPortrait.style.backgroundImage = new StyleBackground(portrait);
                _speakerPortrait.style.unityBackgroundScaleMode = ScaleMode.ScaleAndCrop;
                _speakerPortrait.style.display = DisplayStyle.Flex;
            }
            else
            {
                _speakerPortrait.style.backgroundImage = StyleKeyword.None;
                _speakerPortrait.style.display = DisplayStyle.None;
            }
        }

        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            if (_dialoguePanel == null) return;

            string speaker = line.CharacterName;
            _speakerLabel.text = string.IsNullOrWhiteSpace(speaker) ? "GREYHAVEN" : speaker.ToUpperInvariant();
            UpdateSpeakerPortrait(speaker);
            _dialogueText.text = line.TextWithoutCharacterName.Text;
            _continueButton.style.display = DisplayStyle.Flex;
            _lineWaiting = true;

            await YarnTask.WaitUntilCanceled(token.NextContentToken);

            _lineWaiting = false;
            if (_continueButton != null) _continueButton.style.display = DisplayStyle.None;
        }

        public override async YarnTask<DialogueOption> RunOptionsAsync(
            DialogueOption[] dialogueOptions,
            LineCancellationToken token)
        {
            if (_optionsContainer == null || dialogueOptions == null)
                return null;

            ClearOptions();
            _continueButton.style.display = DisplayStyle.None;

            YarnTaskCompletionSource<DialogueOption> chosen = new YarnTaskCompletionSource<DialogueOption>();
            int visibleIndex = 0;

            for (int i = 0; i < dialogueOptions.Length; i++)
            {
                DialogueOption option = dialogueOptions[i];
                if (!option.IsAvailable) continue;

                int choiceIndex = visibleIndex;
                Button button = MakeButton((choiceIndex + 1) + ".  " + option.Line.TextWithoutCharacterName.Text,
                    () => chosen.TrySetResult(option));
                button.style.width = new Length(100, LengthUnit.Percent);
                button.style.marginBottom = 6;
                button.style.unityTextAlign = TextAnchor.MiddleLeft;
                _optionsContainer.Add(button);
                _optionButtons.Add(button);
                _optionActions.Add(() => chosen.TrySetResult(option));
                visibleIndex++;
            }

            if (visibleIndex == 0) return null;

            DialogueOption result;
            using (token.NextContentToken.Register(() => chosen.TrySetResult(null)))
            {
                result = await chosen.Task;
            }

            ClearOptions();
            return result;
        }

        private void ChooseOption(int index)
        {
            if (index < 0 || index >= _optionActions.Count) return;
            _optionActions[index]?.Invoke();
        }

        private void ClearOptions()
        {
            _optionActions.Clear();
            _optionButtons.Clear();
            if (_optionsContainer != null) _optionsContainer.Clear();
        }

        private static string ShortName(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName)) return "C";
            string value = displayName.Trim();
            return value.Length <= 3 ? value.ToUpperInvariant() : value.Substring(0, 2).ToUpperInvariant();
        }

        private static Button MakeButton(string text, Action callback)
        {
            Button button = new Button(callback) { text = text };
            button.style.minHeight = 34;
            button.style.marginRight = 6;
            button.style.marginBottom = 6;
            button.style.paddingLeft = 10;
            button.style.paddingRight = 10;
            button.style.paddingTop = 5;
            button.style.paddingBottom = 5;
            button.style.backgroundColor = new Color(0.12f, 0.20f, 0.20f);
            button.style.color = new Color(0.89f, 0.89f, 0.82f);
            button.style.borderTopWidth = 1;
            button.style.borderBottomWidth = 1;
            button.style.borderLeftWidth = 1;
            button.style.borderRightWidth = 1;
            button.style.borderTopColor = new Color(0.31f, 0.42f, 0.40f);
            button.style.borderBottomColor = new Color(0.31f, 0.42f, 0.40f);
            button.style.borderLeftColor = new Color(0.31f, 0.42f, 0.40f);
            button.style.borderRightColor = new Color(0.31f, 0.42f, 0.40f);
            return button;
        }
    }
}
