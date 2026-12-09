using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// V13 Complete Breath-of-the-Wild (旷野之息) UI Overhaul:
    /// - Minimalist Sheikah Obsidian + Antique-Gold Hairline Border Visual Language
    /// - Live Gameplay HUD: 10 Procedural BOTW Red Heart Containers, Warm Amber Hunger/Satiety Gauge,
    ///   Live Food Buff Countdown Pills (ATK/DEF/SPD/STAM), Minimalist Compass Ribbon, Compact Quest Tracker,
    ///   Iconic Floating Green Stamina Wheel, Quick-Eat [H] Dish Belt & 6-Stance Combat Ring.
    /// - [B] / [Tab] Full-Screen BOTW 5-Category Grid Backpack (Ingredients / Dishes & Potions / Weapons / Armor & Models / Materials)
    ///   with visual color-coded emblem cards, stack counters, full Inspector Card, Eat / Equip / Sell actions.
    /// - [F] 5-Slot Free-Form Campfire Cooking Cauldron UI with live predicted Dish & Buff preview + Quick Recipe Presets!
    /// - Cohesive BOTW Town NPC Modals (Blacksmith / Alchemist / Guild / Inn), [C] 3D Wardrobe & [M] World Map.
    /// - Preserves instant Dead-Enemy HP Bar hide & zero-GC HUD updates.
    /// </summary>
    public class AAACanvasHUD : MonoBehaviour
    {
        public static AAACanvasHUD Instance { get; private set; }

        public bool IsAnyModalOpen => _mapModalOpen || _wardrobeOpen || _npcModalOpen || _bagOpen || _cookingOpen || _devModalOpen || _attrModalOpen || (_settingsUI != null && _settingsUI.IsOpen);

        private Canvas _canvas;
        private CanvasScaler _canvasScaler;
        private RectTransform _safeHudRoot;
        private int _lastCanvasW = -1;
        private int _lastCanvasH = -1;
        private Font _font;
        private Sprite _panelSprite;
        private Sprite _borderFrameSprite;
        private Sprite _solidRoundedSprite;
        private Sprite _circleSprite;
        private Sprite _ringSprite;
        private Sprite _heartSprite;
        private Sprite _gateCrestSprite;
        private Sprite _vignetteSprite;
        private Sprite _damageEdgeSprite;
        private Sprite _minimapDialSprite;
        private Sprite _minimapArrowSprite;

        // Top-level panels & V21 Luxury Systems
        private GameObject _titleOverlay;
        private GameObject _hudRoot;
        private GameObject _pcBottomLeftBar;
        private GameObject _pcMenuDrawer;
        private GameObject _pcBottomRightBar;
        private GameObject _mobileQuickBar;
        private GameObject _mobileMenuDrawer;
        private GameObject _sysCardDetailPopup;
        private float _sysPopupTimer;
        private int _lastSysSig = -1;
        private GameObject _fpsBtnObj;
        private Text _titleStartBtnTxt;
        private Text _titleControlModeTxt;
        private readonly Image[] _titleQualityImgs = new Image[5];
        private readonly Text[] _titleQualityTxts = new Text[5];
        private GameObject _arrivalBannerRoot;
        private CanvasGroup _arrivalBannerGroup;
        private Text _arrivalTitleTxt, _arrivalSubTxt;
        private float _arrivalBannerTimer;
        private LuxurySettingsModalUI _settingsUI;
        private MobileTouchControlsUI _touchUI;
        private float _hudTextTimer;
        private readonly System.Text.StringBuilder _hudSb = new System.Text.StringBuilder(128);
        private Rect _lastSafeArea;
        private bool _lastSafePadding = true;
        private GameObject _modalBackdrop;
        private GameObject _bowReticleRoot;
        private readonly RectTransform[] _bowReticleTicks = new RectTransform[4];
        private readonly Image[] _bowReticleImgs = new Image[5];
        private GameObject _bowQuiverRoot;
        private Text _bowQuiverText;
        private Image _inspBadgeIcon;
        private GameObject _bagModal;
        private GameObject _cookingModal;
        private GameObject _mapModal;
        private GameObject _wardrobeModal;
        private GameObject _npcModal;
        private GameObject _devModal;
        private GameObject _attrModal;
        private GameObject _downedModal;
        private GameObject _bossBarRoot;
        private GameObject _bossInviteBanner;
        private GameObject _interactPill;
        private GameObject _statePill;
        private GameObject _lockReticle;
        private Image _damageFlash;

        // BOTW Top-Left Hearts, Satiety & Buffs
        private const int HeartCount = 10;
        private readonly Image[] _heartFills = new Image[HeartCount];
        private Text _hpNumericText;
        private Image _hungerFill;
        private Text _hungerText;
        private Image _spiritFill;
        private Text _spiritText;
        private Text _goldStatsText;
        private GameObject _buffsRow;
        private Text _buffsText;

        // BOTW Top-Center Compass & Objective
        private Text _compassText, _biomeSubText, _objectiveText;

        // BOTW Top-Right FPS, Minimap Radar & Quest Tracker
        private Text _fpsQualityText;
        private Text _questTrackerBody;
        private const int MaxMinimapBlips = 32;
        private GameObject _minimapRoot;
        private RectTransform _minimapHeroArrow;
        private readonly Image[] _minimapBlips = new Image[MaxMinimapBlips];
        private readonly RectTransform[] _minimapBlipRts = new RectTransform[MaxMinimapBlips];

        // V22 Combat Combo Counter
        private GameObject _comboRoot;
        private Text _comboNumTxt, _comboTierTxt;
        private int _comboCount;
        private float _comboDecayTimer;

        // BOTW Bottom-Left Quick Belt & Bottom-Right Combat
        private Text _quickEatBtnText, _tonicBtnText, _bagBtnText, _mobHealCountText;
        private readonly List<GameObject> _pcKeycapBadges = new List<GameObject>();
        private GameObject _mapConfirmCard;
        private Text _mapConfirmTitle, _mapConfirmSub;
        private System.Action _onMapConfirmTeleport;
        private Image _staminaWheelFill;
        private GameObject _staminaWheelRoot;
        private Image _skillEFill, _skillQFill;
        private Text _skillELabel, _skillQLabel;
        private Text _sysCardTitle, _sysCardSkills, _sysCardPassive;
        private readonly Image[] _stanceBgs = new Image[6];
        private readonly Text[] _stanceTxts = new Text[6];

        // Boss / Interact / Toast / Downed / V35 Parry & Poise UI
        private Text _bossNameText, _bossHpText, _bossStatusText;
        private Image _bossHpFill, _bossPoiseFill;
        private Image _parryPillBg;
        private Text _parryPillText;
        private Text _bossInviteText, _interactText, _downedText, _downedReviveBtnText, _toastText, _stateText;
        private float _toastTimer;
        private float _damageFlashAlpha;
        private float _parryFlashAlpha;
        private float _objectiveTimer;

        // =================== [B] BOTW 5-TAB GRID BACKPACK STATE ===================
        private bool _bagOpen;
        private BagCategory _bagTab = BagCategory.Ingredient;
        private readonly Image[] _bagTabImgs = new Image[5];
        private readonly Text[] _bagTabTexts = new Text[5];
        private Text _bagHeaderStats;
        private Transform _bagGridRoot;
        private readonly List<GameObject> _bagGridCards = new List<GameObject>();
        private Image _inspBadgeBg;
        private Text _inspBadgeChar, _inspTitle, _inspSubtitle, _inspStats, _inspDesc;
        private GameObject _inspPrimaryBtn, _inspSecondaryBtn;
        private Text _inspPrimaryLabel, _inspSecondaryLabel;

        // Selected item descriptor inside Backpack
        private enum BagSelectionKind { None, BagItem, HpPotion, AtkTonic, Weapon, Outfit, HeroModel, IronOre, WolfFang, MonsterPelt }
        private BagSelectionKind _selKind = BagSelectionKind.None;
        private int _selIntId = 0;

        // =================== [F] BOTW 5-SLOT COOKING CAULDRON STATE ===================
        private bool _cookingOpen;
        private CookingPotStation _activePot;
        private readonly List<ItemId> _potSlots = new List<ItemId>(5);
        private Text _cookHeaderTitle, _cookPreviewTitle, _cookPreviewStats, _cookLastResult;
        private Image _cookPreviewBadgeBg;
        private Text _cookPreviewBadgeChar;
        private Transform _cookBagGridRoot;
        private readonly List<GameObject> _cookDynamicCards = new List<GameObject>();
        private readonly Image[] _cookSlotImgs = new Image[5];
        private readonly Image[] _cookSlotIcons = new Image[5];
        private readonly Text[] _cookSlotTexts = new Text[5];
        private Image _cookPreviewBadgeIcon;
        private RawImage _minimapAtlasRaw;

        // Wardrobe / NPC / Map / DevMode state
        private bool _mapModalOpen;
        private bool _wardrobeOpen;
        private bool _npcModalOpen;
        private bool _devModalOpen;
        private bool _attrModalOpen;
        private bool _hudHiddenForPhoto;

        // Official Attribute & Spiritual Space Panel Refs
        private Text _attrPointsBadge, _attrRaceDesc, _attrRealmTitle, _attrRealmDesc, _attrInnateDesc, _attrDerivedLeft, _attrDerivedRight;
        private Image _attrDualBtnImg;
        private Text _attrDualBtnTxt, _attrDualSubTxt;
        private GameObject _attrDualSubBtnObj;
        private readonly Image[] _attrRaceImgs = new Image[4];
        private readonly Image[] _attrInnateSysImgs = new Image[6];
        private readonly Image[] _attrInnateSubImgs = new Image[5];
        private readonly Text[] _attrStatTexts = new Text[6];
        private readonly GameObject[] _attrPlusBtns = new GameObject[6];
        private readonly Image[] _attrSysCardImgs = new Image[6];
        private readonly Text[] _attrSysCardTexts = new Text[6];
        private Text _devTelemetryText;
        private Image _devFlightBtnImg, _devNoClipBtnImg, _devGodBtnImg, _devOhkBtnImg, _devFreezeBtnImg;
        private Text _devFlightBtnTxt, _devNoClipBtnTxt, _devGodBtnTxt, _devOhkBtnTxt, _devFreezeBtnTxt;
        private readonly Image[] _devSpeedImgs = new Image[4];
        private readonly Text[] _devSpeedTxts = new Text[4];
        private readonly List<Image> _modelBtns = new List<Image>();
        private readonly List<Text> _modelBtnLabels = new List<Text>();
        private readonly List<Image> _outfitBtns = new List<Image>();
        private readonly List<Text> _outfitBtnLabels = new List<Text>();
        private readonly List<Image> _weaponBtns = new List<Image>();
        private readonly List<Text> _weaponBtnLabels = new List<Text>();
        private Text _wardrobeHeaderTitle;

        private Text _npcModalTitle, _npcModalSub;
        private Transform _npcModalBody;
        private readonly List<GameObject> _npcDynamicItems = new List<GameObject>();
        private TownNpcRole _activeNpcRole;
        private string _activeNpcName, _activeNpcGreeting;
        private readonly List<GameObject> _mapRows = new List<GameObject>();
        private Transform _mapCanvasBox, _mapListBox;
        private RectTransform _mapListContent;
        private Text _mapHeaderProgress, _mapSelectedHint;
        // V27 全境地形图视图
        private RectTransform _mapViewport, _mapContent;
        private SpiritMapViewport _mapView;
        private Image _mapAtlasImage;
        private Text _mapCoordText, _mapScaleText;
        private RectTransform _mapScaleFill, _mapPlayerHalo, _mapPlayerArrow;
        private readonly List<RectTransform> _mapScaled = new List<RectTransform>();
        private readonly List<GameObject> _mapWaypointLabels = new List<GameObject>();
        private readonly List<(GameObject go, float minZoom)> _mapRegionLabels = new List<(GameObject, float)>();

        // World-space popups, NPC nameplates & Enemy HP bars (instant hide on death!)
        private class DamagePopup { public RectTransform rt; public Text txt; public Vector3 worldPos; public float age; }
        private readonly List<DamagePopup> _popups = new List<DamagePopup>();
        private readonly Dictionary<AAAEnemyAgent, (RectTransform rt, Image fill, Image poiseFill, Text name)> _enemyBars = new Dictionary<AAAEnemyAgent, (RectTransform, Image, Image, Text)>();
        private readonly List<AAAEnemyAgent> _staleBarKeys = new List<AAAEnemyAgent>();
        private readonly Dictionary<TownNpcAgent, RectTransform> _npcNameplates = new Dictionary<TownNpcAgent, RectTransform>();

        // Authentic BOTW / TOTK Warm Charcoal × Parchment Cream × Antique Gold × Zonai Sage-Jade Palette
        private static readonly Color ObsidianGlass = new Color(0.065f, 0.068f, 0.058f, 0.72f);
        private static readonly Color ObsidianDeep  = new Color(0.058f, 0.062f, 0.054f, 0.84f);
        private static readonly Color CardSurface   = new Color(0.115f, 0.120f, 0.105f, 0.62f);
        private static readonly Color CardSelected  = new Color(0.240f, 0.215f, 0.150f, 0.86f);
        private static readonly Color SheikahGold   = new Color(0.87f, 0.76f, 0.49f, 1f);
        private static readonly Color SheikahCyan   = new Color(0.45f, 0.82f, 0.67f, 1f);
        private static readonly Color WildEmerald   = new Color(0.45f, 0.82f, 0.67f, 1f);
        private static readonly Color HeartCrimson  = new Color(0.95f, 0.24f, 0.26f, 1f);
        private static readonly Color HeartEmpty    = new Color(0.16f, 0.13f, 0.16f, 0.72f);
        private static readonly Color SatietyAmber  = new Color(0.76f, 0.52f, 0.14f, 1f);
        private static readonly Color SpiritTeal    = new Color(0.14f, 0.62f, 0.72f, 1f);
        private static readonly Color IvoryText     = new Color(0.97f, 0.96f, 0.92f, 1f);
        private static readonly Color MutedText     = new Color(0.68f, 0.75f, 0.82f, 0.92f);

        private void Awake()
        {
            Instance = this;
            InitializeLuxurySprites();
        }

        private void InitializeLuxurySprites()
        {
            // V32 WebGL：浏览器里没有系统字体回退，必须自带中文字体（Noto Sans CJK SC，SIL OFL 授权）
            // 否则 WebGL 端所有中文 UI 会渲染成空白（桌面端靠 OS 字体回退看不出问题）。
            _font = Resources.Load<Font>("Fonts/ZhongshengCJK");
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 18);
            _solidRoundedSprite = BuildRoundedRectSprite(64, 64, 12);
            _panelSprite = BuildLuxuryGlassPanelSprite(64, 64, 14);
            _borderFrameSprite = BuildLuxuryGoldFrameSprite(96, 96, 14);
            _circleSprite = BuildCircleSprite(96, false);
            _ringSprite = BuildCircleSprite(96, true);
            _heartSprite = BuildHeartSprite(64);
            _gateCrestSprite = BuildGateOfAllBeingsCrestSprite(256);
            _vignetteSprite = BuildOpeningVignetteSprite(256);
            _damageEdgeSprite = BuildDamageEdgeSprite(128);
            _minimapDialSprite = BuildMinimapDialSprite(192);
            _minimapArrowSprite = BuildTriangleArrowSprite(48);
        }

        private void Start()
        {
            EnsureEventSystem();
            BuildCanvas();
            BuildTitleScreen();
            BuildGameplayHUD();
            BuildModalBackdrop();
            BuildBackpackModal();
            BuildCookingModal();
            BuildWardrobePanel();
            BuildTownNpcModal();
            BuildWorldMapModal();
            BuildDevPanelModal();
            BuildSettingsModal();
            BuildAttributeModal();
            BuildDownedModal();
            BuildBossInviteBanner();
            BuildArrivalBanner();

            _hudRoot.SetActive(false);
            _titleOverlay.SetActive(true);
            RefreshTitleScreenBadges();

            if (PerformanceQualityDirector.Instance != null)
            {
                ApplyResponsiveLayoutSettings(PerformanceQualityDirector.Instance.Settings, PerformanceQualityDirector.Instance.IsMobileTouchModeActive);
            }
        }

        private void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("UI_EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        private void BuildCanvas()
        {
            var go = new GameObject("ZhongshengZhiMen_LuxuryCanvas");
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;
            _canvasScaler = go.AddComponent<CanvasScaler>();
            _canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
            _canvasScaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            var fl = new GameObject("DamageFlash");
            fl.transform.SetParent(_canvas.transform, false);
            var flRt = fl.AddComponent<RectTransform>();
            flRt.anchorMin = Vector2.zero; flRt.anchorMax = Vector2.one;
            flRt.offsetMin = Vector2.zero; flRt.offsetMax = Vector2.zero;
            _damageFlash = fl.AddComponent<Image>();
            _damageFlash.sprite = _damageEdgeSprite;
            _damageFlash.color = new Color(0.90f, 0.14f, 0.18f, 0f);
            _damageFlash.raycastTarget = false;
        }

        private void BuildModalBackdrop()
        {
            _modalBackdrop = new GameObject("ModalAtmosphericBackdrop");
            _modalBackdrop.transform.SetParent(_canvas.transform, false);
            var rt = _modalBackdrop.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = _modalBackdrop.AddComponent<Image>();
            img.color = new Color(0.020f, 0.028f, 0.044f, 0.68f);
            _modalBackdrop.SetActive(false);
        }

        private GameObject CreateGradientStrip(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Sprite gradSprite, Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            SetRect(rt, aMin, aMax, pivot, pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = gradSprite;
            img.color = tint;
            img.raycastTarget = false;
            return go;
        }

        private void SyncModalVisibilityState()
        {
            bool modalOpen = IsAnyModalOpen;
            if (_modalBackdrop != null && _modalBackdrop.activeSelf != modalOpen)
                _modalBackdrop.SetActive(modalOpen);
            if (_safeHudRoot != null && _titleOverlay != null && !_titleOverlay.activeSelf)
            {
                bool showHud = !modalOpen && !_hudHiddenForPhoto;
                if (_safeHudRoot.gameObject.activeSelf != showHud)
                    _safeHudRoot.gameObject.SetActive(showHud);
            }
        }

        // ==================== V21 LUXURY CINEMATIC OPENING SCREEN (《众生之门》) ====================
        private void BuildTitleScreen()
        {
            _titleOverlay = new GameObject("TitleOverlay_ZhongshengZhiMen");
            _titleOverlay.transform.SetParent(_canvas.transform, false);
            var rt = _titleOverlay.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            // 1. Atmospheric Left-Gradient Ink Vignette (leaves live 3D Gatehouse & Sakura vista glowing on the right!)
            var vigGo = new GameObject("OpeningVignette");
            vigGo.transform.SetParent(_titleOverlay.transform, false);
            var vigRt = vigGo.AddComponent<RectTransform>();
            vigRt.anchorMin = Vector2.zero; vigRt.anchorMax = Vector2.one;
            vigRt.offsetMin = Vector2.zero; vigRt.offsetMax = Vector2.zero;
            var vigImg = vigGo.AddComponent<Image>();
            vigImg.sprite = _vignetteSprite;
            vigImg.color = Color.white;
            vigImg.raycastTarget = false;

            // Subtle top & bottom champagne-gold cinematic frame hairlines
            var topLine = CreateSolidPanel(_titleOverlay.transform, "CinemaTopLine",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(-96f, 1f), new Color(SheikahGold.r, SheikahGold.g, SheikahGold.b, 0.24f));
            topLine.GetComponent<Image>().raycastTarget = false;
            var botLine = CreateSolidPanel(_titleOverlay.transform, "CinemaBotLine",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 26f), new Vector2(-96f, 1f), new Color(SheikahGold.r, SheikahGold.g, SheikahGold.b, 0.24f));
            botLine.GetComponent<Image>().raycastTarget = false;

            // 2. Left-Aligned Editorial Luxury Title Column (Wuthering Waves / Black Myth inspired composition!)
            var leftScrim = CreateGradientStrip(_titleOverlay.transform, "BrandLeftScrim",
                new Vector2(0f, 0f), new Vector2(0.54f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero, UIItemIconFactory.GetLeftFadeSprite(), new Color(0.04f, 0.042f, 0.036f, 0.54f));
            var leftCol = new GameObject("OpeningBrandColumn");
            leftCol.transform.SetParent(_titleOverlay.transform, false);
            var lcRt = leftCol.AddComponent<RectTransform>();
            SetRect(lcRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(96f, 0f), new Vector2(560f, 760f));

            // Radiant Procedural 《众生之门》 Gate Crest Emblem
            var crestGo = new GameObject("GateOfAllBeingsCrest");
            crestGo.transform.SetParent(leftCol.transform, false);
            var crRt = crestGo.AddComponent<RectTransform>();
            SetRect(crRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(6f, -14f), new Vector2(116f, 116f));
            var crImg = crestGo.AddComponent<Image>();
            crImg.sprite = _gateCrestSprite;
            crImg.color = Color.white;
            crImg.raycastTarget = false;

            var tagBadge = CreateText(leftCol.transform, "二百六十二平方公里开放大陆", 13, FontStyle.Bold, SheikahCyan, TextAnchor.MiddleLeft);
            SetRect(tagBadge.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(8f, -146f), new Vector2(0f, 24f));
            tagBadge.gameObject.SetActive(false);

            // Monumental 《众生之门》 Title with overflow enabled so glyph metrics never clip!
            var title = CreateText(leftCol.transform, "众  生  之  门", 72, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Overflow;
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(2f, -176f), new Vector2(0f, 108f));
            var tShadow = title.gameObject.AddComponent<Shadow>();
            tShadow.effectColor = new Color(0.01f, 0.02f, 0.04f, 0.94f);
            tShadow.effectDistance = new Vector2(3f, -4f);

            var enSub = CreateText(leftCol.transform, "G A T E   O F   A L L   B E I N G S", 14, FontStyle.Bold, new Color(SheikahGold.r, SheikahGold.g, SheikahGold.b, 0.78f), TextAnchor.MiddleLeft);
            SetRect(enSub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(8f, -284f), new Vector2(0f, 24f));

            var rule = CreateGradientStrip(leftCol.transform, "GoldDivider",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(8f, -318f), new Vector2(360f, 2f), UIItemIconFactory.GetLeftFadeSprite(), new Color(SheikahGold.r, SheikahGold.g, SheikahGold.b, 0.72f));

            var poetic = CreateText(leftCol.transform, "罗小黑灵质开放世界  ·  踏入众生之门", 15, FontStyle.Normal, new Color(IvoryText.r, IvoryText.g, IvoryText.b, 0.82f), TextAnchor.UpperLeft);
            SetRect(poetic.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(8f, -334f), new Vector2(0f, 28f));

            // Borderless BOTW / TOTK Floating Title Actions (no opaque rounded SaaS buttons!)
            var startBtn = CreatePillButton(leftCol.transform, "踏 入 众 生 之 门",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(6f, -396f), new Vector2(300f, 52f),
                new Color(0f, 0f, 0f, 0f), SheikahGold, 22, () =>
                {
                    _titleOverlay.SetActive(false);
                    _hudRoot.SetActive(true);
                    AAACombatController.Instance?.EnterWorldFromTitle();
                    if (PerformanceQualityDirector.Instance != null)
                        ApplyResponsiveLayoutSettings(PerformanceQualityDirector.Instance.Settings, PerformanceQualityDirector.Instance.IsMobileTouchModeActive);
                });
            startBtn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
            _titleStartBtnTxt = startBtn.GetComponentInChildren<Text>();
            var startDia = new GameObject("StartDiamond");
            startDia.transform.SetParent(startBtn.transform, false);
            var sdRt = startDia.AddComponent<RectTransform>();
            SetRect(sdRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-18f, 0f), new Vector2(12f, 12f));
            var sdImg = startDia.AddComponent<Image>();
            sdImg.sprite = UIItemIconFactory.GetBotwDiamondSprite();
            sdImg.color = SheikahGold;
            sdImg.raycastTarget = false;
            CreateGradientStrip(startBtn.transform, "StartLine", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),
                Vector2.zero, new Vector2(0f, 1f), UIItemIconFactory.GetLeftFadeSprite(), new Color(SheikahGold.r, SheikahGold.g, SheikahGold.b, 0.65f));

            var setBtn = CreatePillButton(leftCol.transform, "系 统 设 置",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(6f, -460f), new Vector2(260f, 44f),
                new Color(0f, 0f, 0f, 0f), IvoryText, 17, () => OpenSettingsModal(0));
            setBtn.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
        }

        private void RefreshTitleScreenBadges()
        {
            var c = AAACombatController.Instance;
            if (_titleStartBtnTxt != null)
            {
                if (c != null && c.Save != null && (c.Save.level > 1 || c.Save.gatheredTotal > 0 || c.Save.kills > 0))
                    _titleStartBtnTxt.text = $"◈   继 续 众 生 旅 途  (Lv.{c.Save.level})";
                else
                    _titleStartBtnTxt.text = "◈   踏 入 众 生 之 门";
            }

            var perf = PerformanceQualityDirector.Instance;
            int curTier = perf != null ? Mathf.Clamp(perf.CurrentTier, 0, 4) : 2;
            for (int q = 0; q < 5; q++)
            {
                bool sel = q == curTier;
                if (_titleQualityImgs[q] != null) _titleQualityImgs[q].color = sel ? CardSelected : CardSurface;
                if (_titleQualityTxts[q] != null) _titleQualityTxts[q].color = sel ? SheikahGold : IvoryText;
            }
            if (_titleControlModeTxt != null && perf != null && perf.Settings != null)
            {
                string m = perf.Settings.controlMode == 1 ? "PC 键鼠模式" : perf.Settings.controlMode == 2 ? "手机触控模式" : (perf.IsMobileTouchModeActive ? "自动适配 (手机触控)" : "自动适配 (PC键鼠)");
                _titleControlModeTxt.text = $"◆   操控模式：{m}";
            }
        }

        public void ShowTitleScreenOverlay()
        {
            CloseAllModals();
            if (_hudRoot != null) _hudRoot.SetActive(false);
            if (_touchUI != null) _touchUI.SyncVisibility();
            if (_titleOverlay != null) _titleOverlay.SetActive(true);
            RefreshTitleScreenBadges();
        }

        private void BuildSettingsModal()
        {
            _settingsUI = new LuxurySettingsModalUI();
            _settingsUI.Build(_canvas.transform, _font, _panelSprite, _borderFrameSprite, _solidRoundedSprite, () =>
            {
                _settingsUI.Close();
                RefreshTitleScreenBadges();
                var c = AAACombatController.Instance;
                if (c != null && c.hasEnteredWorld && !IsAnyModalOpen) c.SetCursorLocked(true);
                _touchUI?.SyncVisibility();
            });
        }

        public void OpenSettingsModal(int tab = 0)
        {
            if (_settingsUI == null) return;
            if (AAACombatController.Instance != null && AAACombatController.Instance.hasEnteredWorld)
            {
                CloseAllModals();
                AAACombatController.Instance.SetCursorLocked(false);
            }
            _settingsUI.Open(tab);
            _touchUI?.SyncVisibility();
            AAAAudioEngine.Instance?.PlayChime();
        }

        public void ToggleSettingsModal()
        {
            if (_settingsUI == null) return;
            if (_settingsUI.IsOpen)
            {
                _settingsUI.Close();
                var c = AAACombatController.Instance;
                if (c != null && c.hasEnteredWorld && !IsAnyModalOpen) c.SetCursorLocked(true);
                _touchUI?.SyncVisibility();
            }
            else
            {
                OpenSettingsModal(0);
            }
        }

        private void BuildArrivalBanner()
        {
            _arrivalBannerRoot = new GameObject("CeremonialArrivalBanner");
            _arrivalBannerRoot.transform.SetParent(_canvas.transform, false);
            var rt = _arrivalBannerRoot.AddComponent<RectTransform>();
            SetRect(rt, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 118f));
            _arrivalBannerGroup = _arrivalBannerRoot.AddComponent<CanvasGroup>();
            _arrivalBannerGroup.blocksRaycasts = false;

            var bg = CreateSolidPanel(_arrivalBannerRoot.transform, "Bg", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.03f, 0.045f, 0.068f, 0.78f));
            bg.GetComponent<Image>().raycastTarget = false;
            CreateSolidPanel(_arrivalBannerRoot.transform, "TopGold", new Vector2(0.1f, 1f), new Vector2(0.9f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(0f, 2f), SheikahGold).GetComponent<Image>().raycastTarget = false;
            CreateSolidPanel(_arrivalBannerRoot.transform, "BotGold", new Vector2(0.1f, 0f), new Vector2(0.9f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(0f, 2f), SheikahGold).GetComponent<Image>().raycastTarget = false;

            _arrivalTitleTxt = CreateText(_arrivalBannerRoot.transform, "──   众  生  之  门   ──", 34, FontStyle.Bold, SheikahGold, TextAnchor.MiddleCenter);
            SetRect(_arrivalTitleTxt.rectTransform, new Vector2(0f, 0.42f), new Vector2(1f, 0.92f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _arrivalSubTxt = CreateText(_arrivalBannerRoot.transform, "二百六十二平方公里十七境域 · 灵质开放世界已启程", 15, FontStyle.Normal, IvoryText, TextAnchor.MiddleCenter);
            SetRect(_arrivalSubTxt.rectTransform, new Vector2(0f, 0.08f), new Vector2(1f, 0.44f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _arrivalBannerRoot.SetActive(false);
        }

        public void TriggerArrivalBanner(string titleText, string subText)
        {
            if (_arrivalBannerRoot == null) return;
            _arrivalTitleTxt.text = $"──   {titleText}   ──";
            _arrivalSubTxt.text = subText;
            _arrivalBannerTimer = 3.4f;
            _arrivalBannerGroup.alpha = 0f;
            _arrivalBannerRoot.SetActive(true);
        }

        // 追踪栏最多三条任务，11 号字每行约 16 高，正文区 = 面板高 - 32
        private const float QuestTrackerHeight = 84f;
        private const float TouchQuestTopInset = 162f;
        internal const float TouchQuestBottomInset = TouchQuestTopInset + QuestTrackerHeight;

        public void ApplyResponsiveLayoutSettings(GameSettingsData s, bool mobileTouchMode)
        {
            _lastCanvasW = Screen.width;
            _lastCanvasH = Screen.height;
            if (_canvasScaler != null)
            {
                float userScale = s != null ? Mathf.Clamp(s.uiScale, 0.85f, 1.20f) : 1.0f;
                float mobileBoost = mobileTouchMode && Screen.width < 1400 ? 1.08f : 1.0f;
                float eff = Mathf.Clamp(userScale * mobileBoost, 0.80f, 1.25f);
                _canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                _canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                _canvasScaler.referenceResolution = new Vector2(1920f / eff, 1080f / eff);
                float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 1.77f;
                _canvasScaler.matchWidthOrHeight = aspect > 2.0f ? 0.65f : 0.50f;
            }
            _lastSafePadding = s == null || s.safeAreaPadding;
            ApplySafeAreaInsets(true);
            Canvas.ForceUpdateCanvases();

            if (_fpsBtnObj != null) _fpsBtnObj.SetActive(s == null || s.showFps);
            if (_pcBottomLeftBar != null) _pcBottomLeftBar.SetActive(!mobileTouchMode);
            if (_pcBottomRightBar != null) _pcBottomRightBar.SetActive(!mobileTouchMode);
            if (_mobileQuickBar != null) _mobileQuickBar.SetActive(mobileTouchMode);
            for (int i = 0; i < _pcKeycapBadges.Count; i++)
                if (_pcKeycapBadges[i] != null) _pcKeycapBadges[i].SetActive(!mobileTouchMode);
            if (_minimapRoot != null)
            {
                var mmRt = _minimapRoot.GetComponent<RectTransform>();
                if (mobileTouchMode)
                {
                    SetRect(mmRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -18f), new Vector2(134f, 134f));
                    string[] topIds = { "TopBtn_Settings", "TopBtn_Bag", "TopBtn_Map", "TopBtn_Char" };
                    for (int t = 0; t < topIds.Length; t++)
                    {
                        var tr = _safeHudRoot.Find(topIds[t]) as RectTransform;
                        if (tr != null) SetRect(tr, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-174f - t * 48f, -20f), new Vector2(40f, 40f));
                    }
                    var qtTr = _safeHudRoot.Find("QuestTrackerPanel") as RectTransform;
                    if (qtTr != null) SetRect(qtTr, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -TouchQuestTopInset), new Vector2(246f, QuestTrackerHeight));
                }
                else
                {
                    SetRect(mmRt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 26f), new Vector2(158f, 158f));
                    string[] topIds = { "TopBtn_Settings", "TopBtn_Bag", "TopBtn_Map", "TopBtn_Char" };
                    for (int t = 0; t < topIds.Length; t++)
                    {
                        var tr = _safeHudRoot.Find(topIds[t]) as RectTransform;
                        if (tr != null) SetRect(tr, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f - t * 48f, -20f), new Vector2(40f, 40f));
                    }
                    var qtTr = _safeHudRoot.Find("QuestTrackerPanel") as RectTransform;
                    if (qtTr != null) SetRect(qtTr, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -84f), new Vector2(246f, QuestTrackerHeight));
                }
            }
            // 触控模式右缘是六系切换栏（宽 96、距右 24），连击面板原位置压住它 92×58，挪到栏左侧
            if (_comboRoot != null)
            {
                var comboRt = (RectTransform)_comboRoot.transform;
                comboRt.anchoredPosition = new Vector2(mobileTouchMode ? -132f : -28f, comboRt.anchoredPosition.y);
            }
            if (_biomeSubText != null)
            {
                if (mobileTouchMode)
                {
                    _biomeSubText.alignment = TextAnchor.MiddleCenter;
                    SetRect(_biomeSubText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(360f, 22f));
                }
                else
                {
                    _biomeSubText.alignment = TextAnchor.MiddleRight;
                    SetRect(_biomeSubText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 190f), new Vector2(300f, 22f));
                }
            }
            if (_touchUI != null) _touchUI.ApplySettings(s, mobileTouchMode);

            if (AAACombatController.Instance != null && AAACombatController.Instance.hasEnteredWorld && !IsAnyModalOpen)
            {
                AAACombatController.Instance.SetCursorLocked(!mobileTouchMode);
            }
        }

        private void ApplySafeAreaInsets(bool force = false)
        {
            if (_safeHudRoot == null) return;
            Rect sa = _lastSafePadding ? Screen.safeArea : new Rect(0f, 0f, Screen.width, Screen.height);
            if (!force && sa == _lastSafeArea) return;
            _lastSafeArea = sa;
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 aMin = new Vector2(sa.x / Screen.width, sa.y / Screen.height);
            Vector2 aMax = new Vector2((sa.x + sa.width) / Screen.width, (sa.y + sa.height) / Screen.height);
            _safeHudRoot.anchorMin = aMin;
            _safeHudRoot.anchorMax = aMax;
            _safeHudRoot.offsetMin = Vector2.zero;
            _safeHudRoot.offsetMax = Vector2.zero;
        }

        // ==================== LIVE LUXURY GAMEPLAY HUD (SAFE-AREA + PC & MOBILE ADAPTIVE!) ====================
        private void BuildGameplayHUD()
        {
            _hudRoot = new GameObject("GameplayHUD");
            _hudRoot.transform.SetParent(_canvas.transform, false);
            var rt = _hudRoot.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            var safeGo = new GameObject("SafeAreaRoot");
            safeGo.transform.SetParent(_hudRoot.transform, false);
            _safeHudRoot = safeGo.AddComponent<RectTransform>();
            _safeHudRoot.anchorMin = Vector2.zero; _safeHudRoot.anchorMax = Vector2.one;
            _safeHudRoot.offsetMin = Vector2.zero; _safeHudRoot.offsetMax = Vector2.zero;

            // Attach V21 Full Mobile Touch Controls inside SafeAreaRoot (behind top bar popups!)
            _touchUI = gameObject.GetComponent<MobileTouchControlsUI>() ?? gameObject.AddComponent<MobileTouchControlsUI>();
            _touchUI.Build(_safeHudRoot, _font, _circleSprite, _ringSprite, _panelSprite, _borderFrameSprite);

            // 1. TOP-LEFT: PURE BOTW FLOATING SCARLET HEARTS + SLIM SPIRIT/SATIETY LINES (zero dark box!)
            var vitalsPanel = new GameObject("BOTW_TopLeftVitals");
            vitalsPanel.transform.SetParent(_safeHudRoot, false);
            var vpRt = vitalsPanel.AddComponent<RectTransform>();
            SetRect(vpRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -20f), new Vector2(400f, 108f));

            for (int i = 0; i < HeartCount; i++)
            {
                var bgGo = new GameObject($"HeartBg_{i}");
                bgGo.transform.SetParent(vitalsPanel.transform, false);
                var bRt = bgGo.AddComponent<RectTransform>();
                SetRect(bRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(i * 26f, -4f), new Vector2(22f, 20f));
                var bImg = bgGo.AddComponent<Image>();
                bImg.sprite = _heartSprite;
                bImg.color = new Color(0.08f, 0.09f, 0.12f, 0.65f);
                bImg.raycastTarget = false;

                var fillGo = new GameObject("Fill");
                fillGo.transform.SetParent(bgGo.transform, false);
                var fRt = fillGo.AddComponent<RectTransform>();
                fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
                fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
                var fImg = fillGo.AddComponent<Image>();
                fImg.sprite = _heartSprite;
                fImg.type = Image.Type.Filled;
                fImg.fillMethod = Image.FillMethod.Horizontal;
                fImg.fillOrigin = (int)Image.OriginHorizontal.Left;
                fImg.color = HeartCrimson;
                fImg.raycastTarget = false;
                _heartFills[i] = fImg;
            }

            _hpNumericText = CreateText(vitalsPanel.transform, "220 / 220", 13, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
            AddHudTextContrast(_hpNumericText);
            SetRect(_hpNumericText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(266f, -3f), new Vector2(120f, 22f));

            // Ultra-slim 7px Spirit Energy Bar (no fat 20px brick!)
            var spiritTrack = CreateSolidPanel(vitalsPanel.transform, "SpiritTrack",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -34f), new Vector2(256f, 7f), new Color(0.03f, 0.05f, 0.08f, 0.72f));
            _spiritFill = CreateFillBar(spiritTrack.transform, new Color(0.20f, 0.86f, 0.90f, 1f));
            _spiritText = CreateText(vitalsPanel.transform, "灵力 120/120", 11, FontStyle.Bold, SheikahCyan, TextAnchor.MiddleLeft);
            AddHudTextContrast(_spiritText);
            SetRect(_spiritText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(266f, -28f), new Vector2(126f, 18f));

            // Ultra-slim 5px Satiety Bar
            var hunTrack = CreateSolidPanel(vitalsPanel.transform, "HungerTrack",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -49f), new Vector2(256f, 5f), new Color(0.03f, 0.05f, 0.08f, 0.70f));
            _hungerFill = CreateFillBar(hunTrack.transform, new Color(0.92f, 0.66f, 0.22f, 1f));
            _hungerText = CreateText(vitalsPanel.transform, "饱食 100%", 11, FontStyle.Normal, new Color(0.96f, 0.82f, 0.48f, 0.92f), TextAnchor.MiddleLeft);
            AddHudTextContrast(_hungerText);
            SetRect(_hungerText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(266f, -43f), new Vector2(126f, 18f));

            _goldStatsText = CreateText(vitalsPanel.transform, "Lv.1 人类行者 · 220 金", 13, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            AddHudTextContrast(_goldStatsText);
            SetRect(_goldStatsText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(0f, -64f), new Vector2(360f, 22f));

            _buffsRow = CreateGradientStrip(_safeHudRoot, "BOTW_ActiveBuffs",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -114f), new Vector2(340f, 24f), UIItemIconFactory.GetLeftFadeSprite(), new Color(0.04f, 0.05f, 0.08f, 0.72f));
            _buffsText = CreateText(_buffsRow.transform, "", 12, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            _buffsText.horizontalOverflow = HorizontalWrapMode.Overflow;   // 24 高只放得下一行 12 号字，折行后第二行会被整行截掉
            _buffsText.verticalOverflow = VerticalWrapMode.Overflow;       // 9 号折两行时不整行截掉
            AddHudTextContrast(_buffsText);
            SetRect(_buffsText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(-12f, 0f));
            _buffsRow.SetActive(false);

            // Mobile-Only Single Quick-Heal Frosted-Glass Circle + compact count pill
            _mobileQuickBar = new GameObject("MobileQuickShortcutBar");
            _mobileQuickBar.transform.SetParent(_safeHudRoot, false);
            var mqRt = _mobileQuickBar.AddComponent<RectTransform>();
            SetRect(mqRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -148f), new Vector2(56f, 64f));
            var mobHealBtn = CreateIconCircleButton(_mobileQuickBar.transform, "MobHeal", "heal", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), 46f, WildEmerald, () => AAACombatController.Instance?.QuickEatBestFood());
            var mhBadge = CreateSolidPanel(mobHealBtn.transform, "CountPill", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                new Vector2(0f, -2f), new Vector2(36f, 16f), new Color(0.04f, 0.06f, 0.10f, 0.92f));
            _mobHealCountText = CreateText(mhBadge.transform, "×2", 10, FontStyle.Bold, IvoryText, TextAnchor.MiddleCenter);
            SetRect(_mobHealCountText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _mobileMenuDrawer = null;
            _mobileQuickBar.SetActive(false);

            // 2. TOP-CENTER: BORDERLESS FEATHERED COMPASS RIBBON + FLOATING BIOME SUBTITLE
            var compPanel = CreateGradientStrip(_safeHudRoot, "BOTW_Compass",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -18f), new Vector2(480f, 32f), UIItemIconFactory.GetHorizontalFadeSprite(), new Color(0.025f, 0.038f, 0.058f, 0.72f));
            CreateGradientStrip(compPanel.transform, "TopHair", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 1f), UIItemIconFactory.GetHorizontalFadeSprite(), new Color(SheikahGold.r, SheikahGold.g, SheikahGold.b, 0.32f));
            CreateGradientStrip(compPanel.transform, "BotHair", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(0f, 1f), UIItemIconFactory.GetHorizontalFadeSprite(), new Color(SheikahGold.r, SheikahGold.g, SheikahGold.b, 0.20f));
            _compassText = CreateText(compPanel.transform, "西   ·   |   北 N 0°   |   ·   东", 14, FontStyle.Bold, IvoryText, TextAnchor.MiddleCenter);
            AddHudTextContrast(_compassText);
            SetRect(_compassText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            compPanel.SetActive(false); // BOTW/TOTK clean open sky!
            _biomeSubText = CreateText(_safeHudRoot, "柏思科城 · 安全区城门", 13, FontStyle.Bold, IvoryText, TextAnchor.MiddleRight);
            AddHudTextContrast(_biomeSubText);
            SetRect(_biomeSubText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 190f), new Vector2(300f, 22f));

            var objPill = new GameObject("ObjectiveLine");
            objPill.transform.SetParent(_safeHudRoot, false);
            var objRt = objPill.AddComponent<RectTransform>();
            SetRect(objRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(540f, 22f));
            _objectiveText = CreateText(objPill.transform, "", 12, FontStyle.Normal, new Color(0.88f, 0.92f, 0.96f, 0.85f), TextAnchor.MiddleCenter);
            AddHudTextContrast(_objectiveText);
            SetRect(_objectiveText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            objPill.SetActive(false);

            // 3. BOTTOM-RIGHT (PC) / TOP-RIGHT (MOBILE): ICONIC BOTW/TOTK MINIMAP RADAR!
            _minimapRoot = new GameObject("BOTW_MinimapRadar");
            _minimapRoot.transform.SetParent(_safeHudRoot, false);
            var mmRt = _minimapRoot.AddComponent<RectTransform>();
            SetRect(mmRt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 26f), new Vector2(158f, 158f));
            var mmBg = _minimapRoot.AddComponent<Image>();
            mmBg.sprite = _minimapDialSprite;
            mmBg.color = Color.white;
            var mmBtn = _minimapRoot.AddComponent<Button>();
            mmBtn.targetGraphic = mmBg;
            mmBtn.onClick.AddListener(ToggleMapModal);

            // Live textured terrain atlas clipped to circular radar!
            var mmMaskGo = new GameObject("MapAtlasMask");
            mmMaskGo.transform.SetParent(_minimapRoot.transform, false);
            var mmMaskRt = mmMaskGo.AddComponent<RectTransform>();
            mmMaskRt.anchorMin = Vector2.zero; mmMaskRt.anchorMax = Vector2.one;
            mmMaskRt.offsetMin = new Vector2(6f, 6f); mmMaskRt.offsetMax = new Vector2(-6f, -6f);
            var mmMaskImg = mmMaskGo.AddComponent<Image>();
            mmMaskImg.sprite = _circleSprite;
            mmMaskImg.color = Color.white;
            mmMaskImg.raycastTarget = false;
            var mmMask = mmMaskGo.AddComponent<Mask>();
            mmMask.showMaskGraphic = false;

            var mmAtlasGo = new GameObject("MinimapAtlas");
            mmAtlasGo.transform.SetParent(mmMaskGo.transform, false);
            var mmAtlasRt = mmAtlasGo.AddComponent<RectTransform>();
            mmAtlasRt.anchorMin = Vector2.zero; mmAtlasRt.anchorMax = Vector2.one;
            mmAtlasRt.offsetMin = Vector2.zero; mmAtlasRt.offsetMax = Vector2.zero;
            _minimapAtlasRaw = mmAtlasGo.AddComponent<RawImage>();
            _minimapAtlasRaw.texture = Resources.Load<Texture2D>("WorldMap/WorldMapAtlas");
            _minimapAtlasRaw.color = _minimapAtlasRaw.texture != null ? new Color(0.82f, 0.86f, 0.90f, 0.88f) : new Color(0.06f, 0.08f, 0.12f, 0.9f);
            _minimapAtlasRaw.uvRect = new Rect(0.46f, 0.46f, 0.08f, 0.08f);
            _minimapAtlasRaw.raycastTarget = false;

            var mmNorth = CreateText(_minimapRoot.transform, "N", 11, FontStyle.Bold, SheikahGold, TextAnchor.MiddleCenter);
            SetRect(mmNorth.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(20f, 16f));

            for (int i = 0; i < MaxMinimapBlips; i++)
            {
                var blipGo = new GameObject($"Blip_{i}");
                blipGo.transform.SetParent(_minimapRoot.transform, false);
                var bRt = blipGo.AddComponent<RectTransform>();
                SetRect(bRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7f, 7f));
                var bImg = blipGo.AddComponent<Image>();
                bImg.sprite = _circleSprite;
                bImg.raycastTarget = false;
                blipGo.SetActive(false);
                _minimapBlips[i] = bImg;
                _minimapBlipRts[i] = bRt;
            }

            var heroArrowGo = new GameObject("HeroArrow");
            heroArrowGo.transform.SetParent(_minimapRoot.transform, false);
            _minimapHeroArrow = heroArrowGo.AddComponent<RectTransform>();
            SetRect(_minimapHeroArrow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
            var haImg = heroArrowGo.AddComponent<Image>();
            haImg.sprite = _minimapArrowSprite;
            haImg.color = SheikahGold;
            haImg.raycastTarget = false;

            var mmHint = CreateText(_minimapRoot.transform, "M", 10, FontStyle.Bold, MutedText, TextAnchor.MiddleCenter);
            SetRect(mmHint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-4f, 2f), new Vector2(18f, 16f));

            // 4 BOTW/TOTK Translucent Ivory-Ring Menu Icons (Top-Right)
            CreateIconCircleButton(_safeHudRoot, "TopBtn_Settings", "gear", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -20f), 40f, IvoryText, ToggleSettingsModal, "ESC");
            CreateIconCircleButton(_safeHudRoot, "TopBtn_Bag", "bag", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-76f, -20f), 40f, IvoryText, ToggleBag, "B");
            CreateIconCircleButton(_safeHudRoot, "TopBtn_Map", "map", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-124f, -20f), 40f, IvoryText, ToggleMapModal, "M");
            CreateIconCircleButton(_safeHudRoot, "TopBtn_Char", "character", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-172f, -20f), 40f, IvoryText, ToggleAttributeModal, "P");

            // Borderless Floating Quest Tracker (Top-Right below icons, clean text shadow!)
            var qtPanel = CreateGradientStrip(_safeHudRoot, "QuestTrackerPanel",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -84f), new Vector2(246f, QuestTrackerHeight), UIItemIconFactory.GetRightFadeSprite(), new Color(0.06f, 0.065f, 0.055f, 0.48f));
            CreateSolidPanel(qtPanel.transform, "RightAccent", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(2f, -8f), SheikahGold);
            var qtBtn = qtPanel.AddComponent<Button>();
            qtBtn.targetGraphic = qtPanel.GetComponent<Image>();
            qtBtn.targetGraphic.raycastTarget = true;
            qtBtn.onClick.AddListener(OpenQuestBoardModal);

            var qtHdr = CreateText(qtPanel.transform, "众生悬赏", 12, FontStyle.Bold, SheikahGold, TextAnchor.MiddleRight);
            AddHudTextContrast(qtHdr);
            SetRect(qtHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -6f), new Vector2(-16f, 20f));
            _questTrackerBody = CreateText(qtPanel.transform, "荒野觅食：0/5\n初试锋芒：0/5", 11, FontStyle.Normal, IvoryText, TextAnchor.UpperRight);
            _questTrackerBody.horizontalOverflow = HorizontalWrapMode.Overflow;   // 「• 荒野觅食 · 采集食材 (0/5 · 180金)」一行接近 230 宽，折行就挤掉下一条
            AddHudTextContrast(_questTrackerBody);
            SetRect(_questTrackerBody.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -28f), new Vector2(-16f, -32f));

            // V22 Combat Combo Counter (Right-Center Upper, borderless gradient strip!)
            _comboRoot = CreateGradientStrip(_safeHudRoot, "CombatComboPanel",
                new Vector2(1f, 0.56f), new Vector2(1f, 0.56f), new Vector2(1f, 0.5f),
                new Vector2(-28f, 0f), new Vector2(198f, 58f), UIItemIconFactory.GetRightFadeSprite(), new Color(0.03f, 0.045f, 0.07f, 0.72f));
            _comboNumTxt = CreateText(_comboRoot.transform, "3 HIT", 26, FontStyle.Bold, SheikahGold, TextAnchor.MiddleRight);
            AddHudTextContrast(_comboNumTxt);
            SetRect(_comboNumTxt.rectTransform, new Vector2(0f, 0.45f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-12f, -2f), new Vector2(-20f, 34f));
            _comboTierTxt = CreateText(_comboRoot.transform, "灵质连击", 12, FontStyle.Bold, SheikahCyan, TextAnchor.MiddleRight);
            AddHudTextContrast(_comboTierTxt);
            SetRect(_comboTierTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.45f), new Vector2(1f, 0.5f), new Vector2(-12f, 2f), new Vector2(-20f, 22f));
            _comboRoot.SetActive(false);

            // World Boss Bar (Sleek centered crimson bar, no bulky border box)
            _bossBarRoot = CreateGradientStrip(_safeHudRoot, "BossHPBar",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -84f), new Vector2(560f, 58f), UIItemIconFactory.GetHorizontalFadeSprite(), new Color(0.08f, 0.02f, 0.03f, 0.80f));
            _bossNameText = CreateText(_bossBarRoot.transform, "首领", 15, FontStyle.Bold, new Color(1f, 0.86f, 0.72f), TextAnchor.MiddleLeft);
            AddHudTextContrast(_bossNameText);
            SetRect(_bossNameText.rectTransform, new Vector2(0f, 1f), new Vector2(0.72f, 1f), new Vector2(0f, 1f), new Vector2(32f, -4f), new Vector2(0f, 22f));
            _bossHpText = CreateText(_bossBarRoot.transform, "100%", 13, FontStyle.Bold, IvoryText, TextAnchor.MiddleRight);
            AddHudTextContrast(_bossHpText);
            SetRect(_bossHpText.rectTransform, new Vector2(0.72f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -4f), new Vector2(0f, 22f));
            var bossTrack = CreateSolidPanel(_bossBarRoot.transform, "Track", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 19f), new Vector2(-64f, 8f), new Color(0.04f, 0.02f, 0.03f, 0.88f));
            _bossHpFill = CreateFillBar(bossTrack.transform, HeartCrimson);
            var bossPoiseTrk = CreateSolidPanel(_bossBarRoot.transform, "PoiseTrack", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(-64f, 4f), new Color(0.04f, 0.03f, 0.02f, 0.85f));
            _bossPoiseFill = CreateFillBar(bossPoiseTrk.transform, SheikahGold);
            _bossStatusText = CreateText(_bossBarRoot.transform, "", 11, FontStyle.Bold, SheikahCyan, TextAnchor.MiddleCenter);
            AddHudTextContrast(_bossStatusText);
            SetRect(_bossStatusText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(-64f, 12f));
            _bossBarRoot.SetActive(false);

            // 4. BOTTOM-LEFT (PC MODE): ULTRA-MINIMAL QUICK-CONSUMABLE CHIPS (H Eat / V Tonic)
            _pcBottomLeftBar = new GameObject("BOTW_BottomLeftBar");
            _pcBottomLeftBar.transform.SetParent(_safeHudRoot, false);
            var qRt = _pcBottomLeftBar.AddComponent<RectTransform>();
            SetRect(qRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(22f, 20f), new Vector2(280f, 34f));

            var eatBtn = CreatePillButton(_pcBottomLeftBar.transform, "H 进食 ×2", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 0f), new Vector2(124f, 30f), CardSurface, IvoryText, 12, () => AAACombatController.Instance?.QuickEatBestFood());
            _quickEatBtnText = eatBtn.GetComponentInChildren<Text>();

            var tonBtn = CreatePillButton(_pcBottomLeftBar.transform, "V 磨刀 ×1", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(132f, 0f), new Vector2(106f, 30f), CardSurface, SheikahGold, 11, () => AAACombatController.Instance?.UseAttackTonic());
            _tonicBtnText = tonBtn.GetComponentInChildren<Text>();
            _bagBtnText = null;
            _pcMenuDrawer = null;

            // 5. BOTTOM-LEFT (PC MODE): TOTK ABILITY ORBS + 6-STANCE STRIP (keeps Bottom-Right pure for BOTW Minimap!)
            _pcBottomRightBar = new GameObject("BOTW_BottomRightCombat");
            _pcBottomRightBar.transform.SetParent(_safeHudRoot, false);
            var brRt = _pcBottomRightBar.AddComponent<RectTransform>();
            SetRect(brRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(22f, 62f), new Vector2(512f, 150f));

            var sysCard = CreateGradientStrip(_pcBottomRightBar.transform, "BOTW_ActiveSystemCard",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 34f), new Vector2(290f, 26f), UIItemIconFactory.GetRightFadeSprite(), new Color(0.03f, 0.045f, 0.07f, 0.65f));
            _sysCardTitle = CreateText(sysCard.transform, "【空间系】· 双灵质", 12, FontStyle.Bold, SheikahCyan, TextAnchor.MiddleRight);
            AddHudTextContrast(_sysCardTitle);
            SetRect(_sysCardTitle.rectTransform, Vector2.zero, Vector2.one, new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(-16f, 0f));

            _sysCardDetailPopup = CreateBotwPanel(_pcBottomRightBar.transform, "BOTW_ActiveSystemDetailPopup",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, 92f), new Vector2(288f, 74f), ObsidianGlass);
            _sysCardSkills = CreateText(_sysCardDetailPopup.transform, "E: 传送·虚空吞噬\nQ: 绝对领域·万象主宰", 12, FontStyle.Bold, IvoryText, TextAnchor.UpperLeft);
            SetRect(_sysCardSkills.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(12f, -8f), new Vector2(-22f, 34f));
            _sysCardPassive = CreateText(_sysCardDetailPopup.transform, "被动：双灵质跃迁 · 空间破防", 11, FontStyle.Normal, MutedText, TextAnchor.UpperLeft);
            SetRect(_sysCardPassive.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(12f, 6f), new Vector2(-22f, 28f));
            _sysCardDetailPopup.SetActive(false);

            CreateCircularSkill(_pcBottomRightBar.transform, "E 战技", new Vector2(-104f, 36f), 68f, SheikahCyan, out _skillEFill, out _skillELabel);
            CreateCircularSkill(_pcBottomRightBar.transform, "Q 领域", new Vector2(-6f, 34f), 78f, SheikahGold, out _skillQFill, out _skillQLabel);
            _parryPillBg = null;
            _parryPillText = null;

            string[] stanceShort = { "1 空间", "2 御灵·金", "3 生灵", "4 锁御", "5 造物", "6 心灵" };
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                var stBtn = CreatePillButton(_pcBottomRightBar.transform, stanceShort[i],
                    new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-(5 - i) * 86f, 0f), new Vector2(82f, 26f),
                    CardSurface, IvoryText, 11, () => AAACombatController.Instance?.SwitchElement((ElementClassId)idx));
                _stanceBgs[i] = stBtn.GetComponent<Image>();
                _stanceTxts[i] = stBtn.GetComponentInChildren<Text>();
            }

            // 5b. CRISP CANVAS ARCHERY RETICLE & QUIVER (Replaces legacy OnGUI rectangles!)
            _bowReticleRoot = new GameObject("BOTW_CanvasBowReticle");
            _bowReticleRoot.transform.SetParent(_safeHudRoot, false);
            var retRt = _bowReticleRoot.AddComponent<RectTransform>();
            SetRect(retRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80f, 80f));
            var cDot = CreateSolidPanel(_bowReticleRoot.transform, "CenterDot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 4f), Color.white);
            _bowReticleImgs[4] = cDot.GetComponent<Image>();
            _bowReticleImgs[4].raycastTarget = false;
            Vector2[] tickSizes = { new Vector2(10f, 2f), new Vector2(10f, 2f), new Vector2(2f, 10f), new Vector2(2f, 10f) };
            for (int t = 0; t < 4; t++)
            {
                var tk = CreateSolidPanel(_bowReticleRoot.transform, $"Tick_{t}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, tickSizes[t], Color.white);
                _bowReticleTicks[t] = tk.GetComponent<RectTransform>();
                _bowReticleImgs[t] = tk.GetComponent<Image>();
                _bowReticleImgs[t].raycastTarget = false;
            }
            _bowReticleRoot.SetActive(false);

            _bowQuiverRoot = CreateGradientStrip(_safeHudRoot, "BOTW_CanvasBowQuiver",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 22f), new Vector2(360f, 28f), UIItemIconFactory.GetHorizontalFadeSprite(), new Color(0.03f, 0.045f, 0.07f, 0.78f));
            _bowQuiverText = CreateText(_bowQuiverRoot.transform, "[Z] 弓箭架势 · 普通灵箭 ∞", 12, FontStyle.Bold, SheikahGold, TextAnchor.MiddleCenter);
            AddHudTextContrast(_bowQuiverText);
            SetRect(_bowQuiverText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _bowQuiverRoot.SetActive(false);

            // 6. ICONIC FLOATING CIRCULAR STAMINA WHEEL!
            _staminaWheelRoot = new GameObject("BOTW_StaminaWheel");
            _staminaWheelRoot.transform.SetParent(_safeHudRoot, false);
            var swRt = _staminaWheelRoot.AddComponent<RectTransform>();
            SetRect(swRt, new Vector2(0.58f, 0.52f), new Vector2(0.58f, 0.52f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(74f, 74f));
            var swBg = _staminaWheelRoot.AddComponent<Image>();
            swBg.sprite = _ringSprite;
            swBg.color = new Color(0.04f, 0.06f, 0.08f, 0.72f);
            swBg.raycastTarget = false;

            var swFillGo = new GameObject("Fill");
            swFillGo.transform.SetParent(_staminaWheelRoot.transform, false);
            var swfRt = swFillGo.AddComponent<RectTransform>();
            swfRt.anchorMin = Vector2.zero; swfRt.anchorMax = Vector2.one;
            swfRt.offsetMin = Vector2.zero; swfRt.offsetMax = Vector2.zero;
            _staminaWheelFill = swFillGo.AddComponent<Image>();
            _staminaWheelFill.sprite = _ringSprite;
            _staminaWheelFill.type = Image.Type.Filled;
            _staminaWheelFill.fillMethod = Image.FillMethod.Radial360;
            _staminaWheelFill.fillOrigin = (int)Image.Origin360.Top;
            _staminaWheelFill.fillClockwise = false;
            _staminaWheelFill.color = WildEmerald;
            _staminaWheelFill.raycastTarget = false;
            _staminaWheelRoot.SetActive(false);

            // 7. STATE PILL, [F] INTERACT PROMPT, TOAST BANNER & LOCK RETICLE
            _statePill = CreateBotwPanel(_safeHudRoot, "MovementStatePill",
                new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(820f, 38f), new Color(0.04f, 0.12f, 0.18f, 0.88f));
            _statePill.GetComponent<Image>().raycastTarget = false;   // 只显示状态，原来会吃掉压在下面的触控键（如锁定键）
            _stateText = CreateText(_statePill.transform, "", 14, FontStyle.Bold, SheikahCyan, TextAnchor.MiddleCenter);
            SetRect(_stateText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _statePill.SetActive(false);

            _interactPill = CreateBotwPanel(_safeHudRoot, "InteractPill",
                new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(520f, 46f), new Color(0.05f, 0.08f, 0.11f, 0.92f));
            _interactText = CreateText(_interactPill.transform, "[F] 交互", 17, FontStyle.Bold, SheikahGold, TextAnchor.MiddleCenter);
            SetRect(_interactText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _interactPill.SetActive(false);

            var toastGo = CreateBotwPanel(_safeHudRoot, "ToastBanner",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -172f), new Vector2(820f, 42f), new Color(0.045f, 0.065f, 0.092f, 0.92f));
            _toastText = CreateText(toastGo.transform, "", 15, FontStyle.Bold, IvoryText, TextAnchor.MiddleCenter);
            SetRect(_toastText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            toastGo.SetActive(false);

            _lockReticle = new GameObject("LockReticle");
            _lockReticle.transform.SetParent(_safeHudRoot, false);
            var lrRt = _lockReticle.AddComponent<RectTransform>();
            lrRt.sizeDelta = new Vector2(44f, 44f);
            var lrImg = _lockReticle.AddComponent<Image>();
            lrImg.sprite = _ringSprite;
            lrImg.color = SheikahGold;
            lrImg.raycastTarget = false;
            _lockReticle.SetActive(false);
        }

        // ==================== [B] / [Tab] BOTW 5-CATEGORY GRID BACKPACK ====================
        private void BuildBackpackModal()
        {
            // Borderless Full-Screen BOTW/TOTK Warm-Charcoal Editorial Veil (no nested AI box!)
            _bagModal = CreateSolidPanel(_canvas.transform, "BOTW_BackpackModal",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.065f, 0.068f, 0.058f, 0.76f));

            var title = CreateText(_bagModal.transform, "旷野行囊  ·  INVENTORY", 26, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(48f, -26f), new Vector2(0f, 38f));

            _bagHeaderStats = CreateText(_bagModal.transform, "220 金币 · 饱食 100% · HP 220/220", 15, FontStyle.Bold, SheikahGold, TextAnchor.MiddleRight);
            SetRect(_bagHeaderStats.rectTransform, new Vector2(0.38f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-180f, -28f), new Vector2(0f, 32f));

            CreatePillButton(_bagModal.transform, "关闭 (ESC)", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-42f, -26f), new Vector2(120f, 36f), CardSurface, IvoryText, 14, CloseAllModals);

            // 5 Borderless BOTW Flat Category Tabs + 1px Cream Hairline
            string[] tabLabels = { "食材", "料理药水", "武器", "防具外观", "素材矿石" };
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                var tb = CreatePillButton(_bagModal.transform, tabLabels[i],
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(48f + i * 204f, -76f), new Vector2(188f, 38f),
                    new Color(0f, 0f, 0f, 0f), IvoryText, 16, () =>
                    {
                        _bagTab = (BagCategory)idx;
                        _selKind = BagSelectionKind.None;
                        RefreshBackpackUI();
                    });
                _bagTabImgs[i] = tb.GetComponent<Image>();
                _bagTabTexts[i] = tb.GetComponentInChildren<Text>();
            }
            CreateSolidPanel(_bagModal.transform, "BagTopHairline", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -120f), new Vector2(-84f, 1f), new Color(0.95f, 0.92f, 0.84f, 0.18f)).GetComponent<Image>().raycastTarget = false;
            CreateSolidPanel(_bagModal.transform, "BagVertHairline", new Vector2(0.64f, 0f), new Vector2(0.64f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -40f), new Vector2(1f, -188f), new Color(0.95f, 0.92f, 0.84f, 0.16f)).GetComponent<Image>().raycastTarget = false;

            // Left 62%: Borderless Scrollable BOTW Square Grid
            var gridPanel = new GameObject("BagGridBox");
            gridPanel.transform.SetParent(_bagModal.transform, false);
            var gpRt = gridPanel.AddComponent<RectTransform>();
            SetRect(gpRt, new Vector2(0f, 0f), new Vector2(0.64f, 1f), new Vector2(0f, 0.5f),
                new Vector2(42f, -44f), new Vector2(-60f, -172f));
            var bagVp = new GameObject("BagScrollVp");
            bagVp.transform.SetParent(gridPanel.transform, false);
            var bagVpRt = bagVp.AddComponent<RectTransform>();
            bagVpRt.anchorMin = Vector2.zero; bagVpRt.anchorMax = Vector2.one;
            bagVpRt.offsetMin = new Vector2(12f, 12f); bagVpRt.offsetMax = new Vector2(-12f, -12f);
            bagVp.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.004f);
            bagVp.AddComponent<RectMask2D>();
            var bagContent = new GameObject("BagScrollContent");
            bagContent.transform.SetParent(bagVp.transform, false);
            var bcRt = bagContent.AddComponent<RectTransform>();
            bcRt.anchorMin = new Vector2(0f, 1f); bcRt.anchorMax = new Vector2(1f, 1f); bcRt.pivot = new Vector2(0.5f, 1f);
            bcRt.anchoredPosition = Vector2.zero; bcRt.sizeDelta = new Vector2(0f, 600f);
            var glg = bagContent.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(138f, 146f);
            glg.spacing = new Vector2(14f, 14f);
            glg.padding = new RectOffset(10, 10, 10, 10);
            glg.constraint = GridLayoutGroup.Constraint.Flexible;
            var csf = bagContent.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var bagScroll = bagVp.AddComponent<ScrollRect>();
            bagScroll.viewport = bagVpRt; bagScroll.content = bcRt;
            bagScroll.horizontal = false; bagScroll.vertical = true; bagScroll.scrollSensitivity = 36f;
            _bagGridRoot = bagContent.transform;

            // Right 34%: Borderless BOTW Item Inspector
            var insp = new GameObject("BagInspector");
            insp.transform.SetParent(_bagModal.transform, false);
            var inspRt = insp.AddComponent<RectTransform>();
            SetRect(inspRt, new Vector2(0.64f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                new Vector2(-42f, -44f), new Vector2(-60f, -172f));

            var badgeGo = CreateSolidPanel(insp.transform, "InspBadge",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -24f), new Vector2(78f, 78f), SheikahGold);
            _inspBadgeBg = badgeGo.GetComponent<Image>();
            var inspIconGo = new GameObject("InspVectorIcon");
            inspIconGo.transform.SetParent(badgeGo.transform, false);
            var iiRt = inspIconGo.AddComponent<RectTransform>();
            iiRt.anchorMin = Vector2.zero; iiRt.anchorMax = Vector2.one;
            iiRt.offsetMin = new Vector2(10f, 10f); iiRt.offsetMax = new Vector2(-10f, -10f);
            _inspBadgeIcon = inspIconGo.AddComponent<Image>();
            _inspBadgeIcon.color = Color.white;
            _inspBadgeIcon.preserveAspect = true;
            _inspBadgeIcon.raycastTarget = false;
            _inspBadgeChar = CreateText(badgeGo.transform, "果", 34, FontStyle.Bold, IvoryText, TextAnchor.MiddleCenter);
            SetRect(_inspBadgeChar.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _inspBadgeChar.enabled = false;

            _inspTitle = CreateText(insp.transform, "选择左侧物品", 22, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(_inspTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(116f, -24f), new Vector2(-132f, 36f));

            _inspSubtitle = CreateText(insp.transform, "分类 · 持有数量", 14, FontStyle.Normal, MutedText, TextAnchor.MiddleLeft);
            SetRect(_inspSubtitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(116f, -64f), new Vector2(-132f, 28f));

            var statBox = CreateSolidPanel(insp.transform, "InspStatsBox",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -120f), new Vector2(-48f, 118f), new Color(0.13f, 0.135f, 0.115f, 0.58f));
            _inspStats = CreateText(statBox.transform, "", 15, FontStyle.Bold, WildEmerald, TextAnchor.MiddleLeft);
            _inspStats.supportRichText = true;
            SetRect(_inspStats.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-28f, -16f));

            _inspDesc = CreateText(insp.transform, "点击左侧背包格子查看属性、直接食用恢复生命与饱食度、装备神兵，或在篝火铁锅处烹制强力料理。", 15, FontStyle.Normal, IvoryText, TextAnchor.UpperLeft);
            SetRect(_inspDesc.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -254f), new Vector2(-48f, -390f));

            _inspPrimaryBtn = CreatePillButton(insp.transform, "立即使用",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 76f), new Vector2(-48f, 48f), new Color(0.10f, 0.30f, 0.26f, 0.94f), SheikahGold, 17, OnBagPrimaryAction);
            _inspPrimaryLabel = _inspPrimaryBtn.GetComponentInChildren<Text>();

            _inspSecondaryBtn = CreatePillButton(insp.transform, "出售 1 个",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 20f), new Vector2(-48f, 42f), CardSurface, SheikahGold, 15, OnBagSecondaryAction);
            _inspSecondaryLabel = _inspSecondaryBtn.GetComponentInChildren<Text>();

            var tip = CreateText(_bagModal.transform, "提示：荒野中树上挂着红苹果/野蜂蜜，地面长着向阳蘑菇/铁甲蓝菇/野浆果/疾风草，湖中有鲜鱼；走到篝火三脚架铁锅旁按 [F] 可自由投入 1~5 种食材烹饪。", 13, FontStyle.Normal, MutedText, TextAnchor.MiddleCenter);
            SetRect(tip.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(-40f, 22f));

            _bagModal.SetActive(false);
        }

        public void ToggleBag()
        {
            var c = AAACombatController.Instance;
            if (c == null || !c.hasEnteredWorld) return;
            bool next = !_bagOpen;
            CloseAllModals();
            _bagOpen = next;
            if (_bagOpen)
            {
                _selKind = BagSelectionKind.None;
                RefreshBackpackUI();
                _bagModal.SetActive(true);
                c.SetCursorLocked(false);
                AAAAudioEngine.Instance?.PlayChime();
            }
        }

        private void RefreshBackpackUI()
        {
            for (int i = 0; i < _bagGridCards.Count; i++) Destroy(_bagGridCards[i]);
            _bagGridCards.Clear();

            var c = AAACombatController.Instance;
            if (c == null || c.Save == null) return;
            var s = c.Save;

            _bagHeaderStats.text = $"{s.gold} 金币   |   饱食 {Mathf.RoundToInt(s.hunger)}%   |   生命 {Mathf.CeilToInt(c.hp)}/{Mathf.CeilToInt(c.maxHp)}   |   采集 {s.gatheredTotal} · 料理 {s.cookedTotal}";

            for (int i = 0; i < 5; i++)
            {
                bool active = (int)_bagTab == i;
                _bagTabImgs[i].color = active ? new Color(0.24f, 0.21f, 0.14f, 0.55f) : new Color(0f, 0f, 0f, 0f);
                _bagTabTexts[i].color = active ? SheikahGold : new Color(0.75f, 0.72f, 0.65f, 0.85f);
            }

            var cards = new List<(BagSelectionKind kind, int id, string badge, Color tint, string name, string countTag, string subTag)>();

            if (_bagTab == BagCategory.Ingredient)
            {
                for (int i = 0; i < GameCatalog.BagCatalog.Length; i++)
                {
                    var def = GameCatalog.BagCatalog[i];
                    if (def.category != BagCategory.Ingredient) continue;
                    int cnt = GameCatalog.GetBagCount(s, def.id);
                    if (cnt <= 0) continue;
                    cards.Add((BagSelectionKind.BagItem, (int)def.id, def.iconBadge, def.tint, def.name, $"×{cnt}", $"+{def.healHp}血 +{def.restoreHunger:F0}饱"));
                }
            }
            else if (_bagTab == BagCategory.Food)
            {
                for (int i = 0; i < GameCatalog.BagCatalog.Length; i++)
                {
                    var def = GameCatalog.BagCatalog[i];
                    if (def.category != BagCategory.Food) continue;
                    int cnt = GameCatalog.GetBagCount(s, def.id);
                    if (cnt <= 0) continue;
                    string bTag = def.buffType != FoodBuffType.None ? $"{GetBuffShort(def.buffType)}" : $"+{def.healHp}血";
                    cards.Add((BagSelectionKind.BagItem, (int)def.id, def.iconBadge, def.tint, def.name, $"×{cnt}", bTag));
                }
                if (s.hpPotions > 0)
                    cards.Add((BagSelectionKind.HpPotion, 0, "药", WildEmerald, "生命药水", $"×{s.hpPotions}", "回45%血"));
                if (s.atkTonics > 0)
                    cards.Add((BagSelectionKind.AtkTonic, 0, "刃", new Color(0.95f, 0.45f, 0.16f), "狂暴磨刀石", $"×{s.atkTonics}", "攻+35%"));
            }
            else if (_bagTab == BagCategory.Weapon)
            {
                for (int i = 0; i < GameCatalog.WeaponNames.Length; i++)
                {
                    var w = GameCatalog.GetWeaponDef(i);
                    bool owned = s.ownedWeapons.Contains(i);
                    bool eq = s.weaponId == i;
                    cards.Add((BagSelectionKind.Weapon, i, "剑", eq ? WildEmerald : owned ? SheikahCyan : new Color(0.42f, 0.36f, 0.24f),
                        w.name, eq ? "装备中" : owned ? "已拥有" : $"{w.priceGold}金", $"攻+{w.atkBonus}"));
                }
            }
            else if (_bagTab == BagCategory.Armor)
            {
                for (int i = 0; i < GameCatalog.Outfits.Length; i++)
                {
                    var o = GameCatalog.Outfits[i];
                    bool owned = s.ownedOutfits.Contains(i);
                    bool eq = s.outfitId == i;
                    cards.Add((BagSelectionKind.Outfit, i, "甲", eq ? WildEmerald : o.accentColor,
                        o.name, eq ? "穿戴中" : owned ? "已拥有" : $"{o.priceGold}金", $"+{o.hpBonus}血"));
                }
                for (int i = 0; i < GameCatalog.HeroModelNames.Length; i++)
                {
                    bool eq = s.heroModelId == i;
                    cards.Add((BagSelectionKind.HeroModel, i, "人", eq ? SheikahGold : new Color(0.32f, 0.48f, 0.66f),
                        GameCatalog.HeroModelNames[i], eq ? "当前" : "外观", "免费切换"));
                }
            }
            else // Material
            {
                int wood = GameCatalog.GetBagCount(s, ItemId.Firewood);
                if (wood > 0)
                {
                    var wDef = GameCatalog.GetItemDef(ItemId.Firewood);
                    cards.Add((BagSelectionKind.BagItem, (int)ItemId.Firewood, wDef.iconBadge, wDef.tint, wDef.name, $"×{wood}", "3根搭锅"));
                }
                if (s.ironOre > 0) cards.Add((BagSelectionKind.IronOre, 0, "铁", new Color(0.54f, 0.62f, 0.72f), "精铁矿石", $"×{s.ironOre}", "锻造武器"));
                int amber = GameCatalog.GetBagCount(s, ItemId.AncientAmber);
                if (amber > 0)
                {
                    var def = GameCatalog.GetItemDef(ItemId.AncientAmber);
                    cards.Add((BagSelectionKind.BagItem, (int)ItemId.AncientAmber, def.iconBadge, def.tint, def.name, $"×{amber}", $"售{def.sellGold}金"));
                }
                if (s.wolfFangs > 0) cards.Add((BagSelectionKind.WolfFang, 0, "牙", new Color(0.84f, 0.78f, 0.66f), "荒狼尖牙", $"×{s.wolfFangs}", "售25金"));
                if (s.monsterPelts > 0) cards.Add((BagSelectionKind.MonsterPelt, 0, "皮", new Color(0.68f, 0.46f, 0.30f), "荒野兽皮", $"×{s.monsterPelts}", "售35金"));
            }

            // Auto-select first card if current selection is empty
            if (_selKind == BagSelectionKind.None && cards.Count > 0)
            {
                _selKind = cards[0].kind;
                _selIntId = cards[0].id;
            }

            if (cards.Count == 0)
            {
                var empty = CreateText(_bagGridRoot, "此分类暂时空空如也。\n\n去城门外的果树摘红苹果、草地采蘑菇浆果、湖边抓鲜鱼，或狩猎荒野怪物来充实你的行囊吧！", 16, FontStyle.Normal, MutedText, TextAnchor.MiddleCenter);
                SetRect(empty.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-60f, -40f));
                _bagGridCards.Add(empty.gameObject);
            }
            else
            {
                for (int i = 0; i < cards.Count; i++)
                {
                    var cd = cards[i];
                    bool isSel = cd.kind == _selKind && cd.id == _selIntId;

                    var cardGo = CreateBotwPanel(_bagGridRoot, $"BagCard_{i}",
                        new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                        Vector2.zero, new Vector2(138f, 146f), isSel ? CardSelected : CardSurface);

                    if (isSel)
                    {
                        var brGo = new GameObject("BotwCornerBrackets");
                        brGo.transform.SetParent(cardGo.transform, false);
                        var brRt = brGo.AddComponent<RectTransform>();
                        brRt.anchorMin = Vector2.zero; brRt.anchorMax = Vector2.one;
                        brRt.offsetMin = new Vector2(-2f, -2f); brRt.offsetMax = new Vector2(2f, 2f);
                        var brImg = brGo.AddComponent<Image>();
                        brImg.sprite = UIItemIconFactory.GetBotwCornerBracketSprite();
                        brImg.type = Image.Type.Sliced;
                        brImg.color = SheikahGold;
                        brImg.raycastTarget = false;
                    }

                    var btn = cardGo.AddComponent<Button>();
                    btn.targetGraphic = cardGo.GetComponent<Image>();
                    var capKind = cd.kind; int capId = cd.id;
                    btn.onClick.AddListener(() => { _selKind = capKind; _selIntId = capId; RefreshBackpackUI(); });

                    // Clean BOTW painted icon floating directly on translucent stone tile
                    var iconImgGo = new GameObject("VectorIcon");
                    iconImgGo.transform.SetParent(cardGo.transform, false);
                    var iiRt = iconImgGo.AddComponent<RectTransform>();
                    SetRect(iiRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(82f, 82f));
                    var iiImg = iconImgGo.AddComponent<Image>();
                    iiImg.sprite = UIItemIconFactory.GetIconForBadge(cd.badge);
                    iiImg.color = Color.white;
                    iiImg.preserveAspect = true;
                    iiImg.raycastTarget = false;

                    // Top-right stack / status badge
                    var cntTxt = CreateText(cardGo.transform, cd.countTag, 13, FontStyle.Bold, SheikahGold, TextAnchor.MiddleRight);
                    SetRect(cntTxt.rectTransform, new Vector2(0.4f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-8f, -6f), new Vector2(0f, 20f));

                    // Clean Item Name centered below icon
                    var nmTxt = CreateText(cardGo.transform, cd.name, 13, FontStyle.Bold, IvoryText, TextAnchor.MiddleCenter);
                    SetRect(nmTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(-12f, 24f));

                    _bagGridCards.Add(cardGo);
                }
                // Pad grid to 20 etched slots (5x4) so no dead black void remains
                for (int e = cards.Count; e < 20; e++)
                {
                    var emptySlot = new GameObject($"BagEmpty_{e}");
                    emptySlot.transform.SetParent(_bagGridRoot, false);
                    emptySlot.AddComponent<RectTransform>().sizeDelta = new Vector2(138f, 146f);
                    var eImg = emptySlot.AddComponent<Image>();
                    eImg.sprite = UIItemIconFactory.GetEmptySlotSprite();
                    eImg.type = Image.Type.Sliced;
                    eImg.color = new Color(1f, 1f, 1f, 0.70f);
                    eImg.raycastTarget = false;
                    _bagGridCards.Add(emptySlot);
                }
            }

            RefreshBagInspector(c);
            if (_inspBadgeIcon != null && _inspBadgeChar != null)
            {
                _inspBadgeIcon.sprite = UIItemIconFactory.GetIconForBadge(_inspBadgeChar.text);
                _inspBadgeIcon.enabled = _selKind != BagSelectionKind.None;
            }
        }

        private void RefreshBagInspector(AAACombatController c)
        {
            var s = c.Save;
            _inspPrimaryBtn.SetActive(false);
            _inspSecondaryBtn.SetActive(false);

            if (_selKind == BagSelectionKind.BagItem)
            {
                var def = GameCatalog.GetItemDef((ItemId)_selIntId);
                int cnt = GameCatalog.GetBagCount(s, def.id);
                if (cnt <= 0) { _selKind = BagSelectionKind.None; _inspTitle.text = "已用尽"; _inspStats.text = ""; _inspDesc.text = ""; return; }

                _inspBadgeBg.color = new Color(0.14f, 0.145f, 0.12f, 0.88f);
                _inspBadgeChar.text = def.iconBadge;
                _inspTitle.text = def.name;
                string catStr = def.category == BagCategory.Food ? "烹饪料理" : def.category == BagCategory.Ingredient ? "野生食材" : "珍稀矿石";
                _inspSubtitle.text = $"{catStr}  ·  持有 ×{cnt}  ·  售价 {def.sellGold} 金";
                if (def.id == ItemId.Firewood)
                {
                    _inspStats.text = $"◆ 伐木所得木材 · 持有 ×{cnt}\n✦ 消耗 3 根可在野外任意位置就地生火搭起烹饪锅！";
                    _inspPrimaryBtn.SetActive(cnt >= 3);
                    _inspPrimaryLabel.text = "✦ 消耗 3 木柴就地生火搭烹饪锅";
                    _inspSecondaryBtn.SetActive(true);
                    _inspSecondaryLabel.text = $"◈ 随身出售 1 根 (+{def.sellGold} 金币)";
                }
                else if (def.category == BagCategory.Material)
                {
                    _inspStats.text = $"◈ 稀有矿物\n◆ 出售可得：{def.sellGold} 金币 / 个";
                    _inspPrimaryBtn.SetActive(true);
                    _inspPrimaryLabel.text = $"◈ 出售 1 个 (+{def.sellGold} 金币)";
                }
                else
                {
                    string buffLine = def.buffType != FoodBuffType.None ? $"\n特殊增益：{GetBuffDesc(def.buffType)} ({def.buffDuration:F0}秒)" : "\n纯净美味 · 无副作用";
                    _inspStats.text = $"生命恢复：+{def.healHp} HP\n饱食恢复：+{def.restoreHunger:F0}%   耐力：+{def.restoreStamina:F0}{buffLine}";
                    _inspPrimaryBtn.SetActive(true);
                    _inspPrimaryLabel.text = def.category == BagCategory.Food ? "立即享用料理" : "食用此食材";
                    _inspSecondaryBtn.SetActive(true);
                    _inspSecondaryLabel.text = $"随身出售 1 个 (+{def.sellGold} 金币)";
                }
                _inspDesc.text = def.desc;
            }
            else if (_selKind == BagSelectionKind.HpPotion)
            {
                _inspBadgeBg.color = WildEmerald; _inspBadgeChar.text = "药";
                _inspTitle.text = "生命药水"; _inspSubtitle.text = $"炼金补给 · 持有 ×{s.hpPotions}";
                _inspStats.text = "♥ 瞬间恢复：45% 最大生命值\n✦ 快捷使用：战斗中按 [H]";
                _inspDesc.text = "柏思科城炼金药房秘制的翡翠回复药水，危急关头迅速稳住血线。";
                _inspPrimaryBtn.SetActive(s.hpPotions > 0); _inspPrimaryLabel.text = "✦ 立即饮用生命药水";
            }
            else if (_selKind == BagSelectionKind.AtkTonic)
            {
                _inspBadgeBg.color = new Color(0.95f, 0.45f, 0.16f); _inspBadgeChar.text = "刃";
                _inspTitle.text = "狂暴磨刀石"; _inspSubtitle.text = $"战斗药剂 · 持有 ×{s.atkTonics}";
                _inspStats.text = "⚔ 攻击增幅：+35% 全伤害\n◆ 持续时间：30 秒（快捷键 [V]）";
                _inspDesc.text = "涂抹于刀锋的炽炎矿粉，大幅提升爆发斩击伤害。";
                _inspPrimaryBtn.SetActive(s.atkTonics > 0); _inspPrimaryLabel.text = "✦ 立即使用磨刀石";
            }
            else if (_selKind == BagSelectionKind.Weapon)
            {
                var w = GameCatalog.GetWeaponDef(_selIntId);
                bool owned = s.ownedWeapons.Contains(_selIntId);
                bool eq = s.weaponId == _selIntId;
                _inspBadgeBg.color = eq ? WildEmerald : SheikahCyan; _inspBadgeChar.text = "剑";
                _inspTitle.text = w.name;
                _inspSubtitle.text = eq ? $"已装备 · 铁匠强化 +{s.weaponUpgradeLevel}" : owned ? "已拥有" : $"未拥有 · 售价 {w.priceGold} 金币";
                _inspStats.text = $"⚔ 武器攻击：+{w.atkBonus} (强化额外 +{s.weaponUpgradeLevel * 8})\n✦ 暴击几率：+{Mathf.RoundToInt(w.critBonus * 100)}%";
                _inspDesc.text = w.desc;
                _inspPrimaryBtn.SetActive(!eq);
                _inspPrimaryLabel.text = owned ? "⚔ 立即装备此武器" : $"◈ 花费 {w.priceGold} 金币购买并装备";
            }
            else if (_selKind == BagSelectionKind.Outfit)
            {
                var o = GameCatalog.Outfits[_selIntId];
                bool owned = s.ownedOutfits.Contains(_selIntId);
                bool eq = s.outfitId == _selIntId;
                _inspBadgeBg.color = o.accentColor; _inspBadgeChar.text = "甲";
                _inspTitle.text = o.name;
                _inspSubtitle.text = eq ? "当前穿戴中" : owned ? "已拥有" : $"售价 {o.priceGold} 金币";
                _inspStats.text = $"♥ 生命上限：+{o.hpBonus} HP\n❖ 物理减伤：{Mathf.RoundToInt(o.defPercent * 100)}%";
                _inspDesc.text = o.desc;
                _inspPrimaryBtn.SetActive(!eq);
                _inspPrimaryLabel.text = owned ? "❖ 穿戴此防具" : $"◈ 花费 {o.priceGold} 金币购买并穿戴";
            }
            else if (_selKind == BagSelectionKind.HeroModel)
            {
                bool eq = s.heroModelId == _selIntId;
                _inspBadgeBg.color = SheikahGold; _inspBadgeChar.text = "人";
                _inspTitle.text = GameCatalog.HeroModelNames[_selIntId];
                _inspSubtitle.text = eq ? "当前主角模型" : "免费奇幻人类模型";
                _inspStats.text = "✦ 真实 Mixamo 人形动捕骨骼\n◆ 按 [C] 可开启 360° 3D 预览";
                _inspDesc.text = "可在 6 位不同职业风格的奇幻人类英雄外观间自由切换，保留全部等级、武器与行囊物品。";
                _inspPrimaryBtn.SetActive(!eq);
                _inspPrimaryLabel.text = "✦ 切换为主角外观";
            }
            else if (_selKind == BagSelectionKind.IronOre)
            {
                _inspBadgeBg.color = new Color(0.54f, 0.62f, 0.72f); _inspBadgeChar.text = "铁";
                _inspTitle.text = "精铁矿石"; _inspSubtitle.text = $"锻造素材 · 持有 ×{s.ironOre}";
                _inspStats.text = "❖ 用途：在主城铁匠铺强化武器至 +10\n◈ 获取：挥剑劈开野外岩壁矿脉或开宝箱";
                _inspDesc.text = "高纯度荒野精铁原矿，是欧冶子大师锻造神兵的核心材料。";
            }
            else if (_selKind == BagSelectionKind.WolfFang || _selKind == BagSelectionKind.MonsterPelt)
            {
                bool fang = _selKind == BagSelectionKind.WolfFang;
                int cnt = fang ? s.wolfFangs : s.monsterPelts;
                int price = fang ? 25 : 35;
                _inspBadgeBg.color = fang ? new Color(0.84f, 0.78f, 0.66f) : new Color(0.68f, 0.46f, 0.30f);
                _inspBadgeChar.text = fang ? "牙" : "皮";
                _inspTitle.text = fang ? "荒狼尖牙" : "荒野兽皮";
                _inspSubtitle.text = $"狩猎战利品 · 持有 ×{cnt}";
                _inspStats.text = $"◈ 回收单价：{price} 金币 / 个\n◈ 全部出售价值：+{cnt * price} 金币";
                _inspDesc.text = "出城狩猎荒狼与劫匪获得的战利品，可一键出售换取大量金币！";
                _inspPrimaryBtn.SetActive(cnt > 0);
                _inspPrimaryLabel.text = "◈ 一键出售全部狩猎战利品";
            }
            else
            {
                _inspBadgeBg.color = CardSurface; _inspBadgeChar.text = "囊";
                _inspTitle.text = "旷野行囊"; _inspSubtitle.text = "选择左侧物品查看详情";
                _inspStats.text = "◆ 摘树上苹果 / 采地面蘑菇浆果\n✦ 靠近篝火三脚架铁锅按 [F] 烹饪增益料理";
                _inspDesc.text = "按 [H] 可快捷食用背包中最佳料理或回复品。";
            }
        }

        private void OnBagPrimaryAction()
        {
            var c = AAACombatController.Instance;
            if (c == null) return;
            switch (_selKind)
            {
                case BagSelectionKind.BagItem:
                    var def = GameCatalog.GetItemDef((ItemId)_selIntId);
                    if (def.id == ItemId.Firewood)
                    {
                        if (c.BuildPortableCampfirePot()) { CloseAllModals(); return; }
                    }
                    else if (def.category == BagCategory.Material) c.SellBagItem(def.id, 1);
                    else c.EatItem(def.id);
                    break;
                case BagSelectionKind.HpPotion: c.UseHealthPotion(); break;
                case BagSelectionKind.AtkTonic: c.UseAttackTonic(); break;
                case BagSelectionKind.Weapon: c.BuyOrEquipWeapon(_selIntId); break;
                case BagSelectionKind.Outfit: c.BuyOrEquipOutfit(_selIntId); break;
                case BagSelectionKind.HeroModel: HeroWardrobeManager.Instance?.SwitchHeroModel(_selIntId); break;
                case BagSelectionKind.WolfFang:
                case BagSelectionKind.MonsterPelt: c.SellAllMaterials(); break;
            }
            RefreshBackpackUI();
        }

        private void OnBagSecondaryAction()
        {
            var c = AAACombatController.Instance;
            if (c == null) return;
            if (_selKind == BagSelectionKind.BagItem)
            {
                c.SellBagItem((ItemId)_selIntId, 1);
                RefreshBackpackUI();
            }
        }

        // ==================== [F] BOTW 5-SLOT CAMPFIRE COOKING CAULDRON ====================
        private void BuildCookingModal()
        {
            _cookingModal = CreateSolidPanel(_canvas.transform, "BOTW_CookingModal",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.065f, 0.068f, 0.058f, 0.76f));

            _cookHeaderTitle = CreateText(_cookingModal.transform, "行者篝火烹饪锅 · 自由配方料理", 26, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
            SetRect(_cookHeaderTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(48f, -26f), new Vector2(-200f, 38f));

            CreatePillButton(_cookingModal.transform, "离开 (ESC)", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-42f, -26f), new Vector2(120f, 36f), CardSurface, IvoryText, 14, CloseAllModals);

            CreateSolidPanel(_cookingModal.transform, "CookTopHairline", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -76f), new Vector2(-84f, 1f), new Color(0.95f, 0.92f, 0.84f, 0.18f)).GetComponent<Image>().raycastTarget = false;
            CreateSolidPanel(_cookingModal.transform, "CookVertHairline", new Vector2(0.54f, 0f), new Vector2(0.54f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -44f), new Vector2(1f, -124f), new Color(0.95f, 0.92f, 0.84f, 0.16f)).GetComponent<Image>().raycastTarget = false;

            // LEFT: Borderless Scrollable Owned Ingredients Picker Grid
            var leftBox = new GameObject("CookBagPanel");
            leftBox.transform.SetParent(_cookingModal.transform, false);
            var lbRt = leftBox.AddComponent<RectTransform>();
            SetRect(lbRt, new Vector2(0f, 0f), new Vector2(0.54f, 1f), new Vector2(0f, 0.5f),
                new Vector2(42f, -44f), new Vector2(-60f, -124f));
            var lHdr = CreateText(leftBox.transform, "1. 选择食材投入铁锅（4~5 份出双倍或至尊盛宴）", 14, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
            SetRect(lHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(20f, -14f), new Vector2(-36f, 24f));

            var cookVp = new GameObject("CookScrollVp");
            cookVp.transform.SetParent(leftBox.transform, false);
            var cookVpRt = cookVp.AddComponent<RectTransform>();
            cookVpRt.anchorMin = Vector2.zero; cookVpRt.anchorMax = Vector2.one;
            cookVpRt.offsetMin = new Vector2(12f, 12f); cookVpRt.offsetMax = new Vector2(-12f, -46f);
            cookVp.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.004f);
            cookVp.AddComponent<RectMask2D>();
            var gridHolder = new GameObject("CookBagGrid");
            gridHolder.transform.SetParent(cookVp.transform, false);
            var ghRt = gridHolder.AddComponent<RectTransform>();
            ghRt.anchorMin = new Vector2(0f, 1f); ghRt.anchorMax = new Vector2(1f, 1f); ghRt.pivot = new Vector2(0.5f, 1f);
            ghRt.anchoredPosition = Vector2.zero; ghRt.sizeDelta = new Vector2(0f, 600f);
            var cglg = gridHolder.AddComponent<GridLayoutGroup>();
            cglg.cellSize = new Vector2(150f, 108f);
            cglg.spacing = new Vector2(12f, 12f);
            cglg.padding = new RectOffset(10, 10, 10, 10);
            var ccsf = gridHolder.AddComponent<ContentSizeFitter>();
            ccsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var cookScroll = cookVp.AddComponent<ScrollRect>();
            cookScroll.viewport = cookVpRt; cookScroll.content = ghRt;
            cookScroll.horizontal = false; cookScroll.vertical = true; cookScroll.scrollSensitivity = 36f;
            _cookBagGridRoot = gridHolder.transform;

            // RIGHT: Borderless 5 Illustrated Cauldron Slots + Live Predicted Dish Preview + Cook Button!
            var rightBox = new GameObject("CookCauldronPanel");
            rightBox.transform.SetParent(_cookingModal.transform, false);
            var rbRt = rightBox.AddComponent<RectTransform>();
            SetRect(rbRt, new Vector2(0.54f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                new Vector2(-42f, -44f), new Vector2(-60f, -124f));

            var rHdr = CreateText(rightBox.transform, "2. 烹饪锅内食材（点击锅位可取出）", 14, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(rHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(-48f, 24f));

            for (int i = 0; i < 5; i++)
            {
                int slotIdx = i;
                var sl = CreatePillButton(rightBox.transform, "",
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(24f + i * 114f, -48f), new Vector2(102f, 104f),
                    CardSurface, MutedText, 12, () =>
                    {
                        if (slotIdx < _potSlots.Count)
                        {
                            _potSlots.RemoveAt(slotIdx);
                            RefreshCookingUI();
                        }
                    });
                _cookSlotImgs[i] = sl.GetComponent<Image>();
                _cookSlotTexts[i] = sl.GetComponentInChildren<Text>();
                SetRect(_cookSlotTexts[i].rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.34f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), Vector2.zero);

                var sIcoGo = new GameObject("SlotVectorIcon");
                sIcoGo.transform.SetParent(sl.transform, false);
                var siRt = sIcoGo.AddComponent<RectTransform>();
                SetRect(siRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(52f, 52f));
                var sIco = sIcoGo.AddComponent<Image>();
                sIco.color = Color.white;
                sIco.preserveAspect = true;
                sIco.raycastTarget = false;
                sIco.enabled = false;
                _cookSlotIcons[i] = sIco;
            }

            // Live Recipe Prediction Card
            var prevBox = CreateBotwPanel(rightBox.transform, "PreviewCard",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -172f), new Vector2(-48f, 210f), new Color(0.13f, 0.135f, 0.115f, 0.58f));

            var pBadge = CreateSolidPanel(prevBox.transform, "PrevBadge",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, -20f), new Vector2(84f, 84f), new Color(0.18f, 0.14f, 0.10f, 0.90f));
            _cookPreviewBadgeBg = pBadge.GetComponent<Image>();
            var pIcoGo = new GameObject("PreviewVectorIcon");
            pIcoGo.transform.SetParent(pBadge.transform, false);
            var piRt = pIcoGo.AddComponent<RectTransform>();
            piRt.anchorMin = Vector2.zero; piRt.anchorMax = Vector2.one;
            piRt.offsetMin = new Vector2(10f, 10f); piRt.offsetMax = new Vector2(-10f, -10f);
            _cookPreviewBadgeIcon = pIcoGo.AddComponent<Image>();
            _cookPreviewBadgeIcon.sprite = UIItemIconFactory.GetIconForBadge("食");
            _cookPreviewBadgeIcon.color = Color.white;
            _cookPreviewBadgeIcon.preserveAspect = true;
            _cookPreviewBadgeIcon.raycastTarget = false;
            _cookPreviewBadgeChar = CreateText(pBadge.transform, "锅", 30, FontStyle.Bold, IvoryText, TextAnchor.MiddleCenter);
            SetRect(_cookPreviewBadgeChar.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _cookPreviewBadgeChar.enabled = false;

            _cookPreviewTitle = CreateText(prevBox.transform, "请投入食材预览料理", 20, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(_cookPreviewTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(120f, -20f), new Vector2(-136f, 34f));

            _cookPreviewStats = CreateText(prevBox.transform, "向阳蘑菇/兽肉 → 强攻料理\n铁甲蓝菇 → 铁壁减伤炖肉\n蓝溪鱼/疾风草 → 疾行提速烤鱼\n野蜂蜜 → 精力减耗金蜜糕", 14, FontStyle.Normal, IvoryText, TextAnchor.UpperLeft);
            SetRect(_cookPreviewStats.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(120f, -60f), new Vector2(-136f, -72f));

            // 3 Quick-Fill Preset Recipe Buttons
            var qHdr = CreateText(rightBox.transform, "快捷配菜：", 13, FontStyle.Bold, MutedText, TextAnchor.MiddleLeft);
            SetRect(qHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(24f, -400f), new Vector2(-48f, 22f));

            CreatePillButton(rightBox.transform, "蜜烤果串", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -430f), new Vector2(168f, 40f), CardSurface, IvoryText, 13, () => QuickFillRecipe(ItemId.Apple, ItemId.WildBerry));
            CreatePillButton(rightBox.transform, "强攻烤肉", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(204f, -430f), new Vector2(168f, 40f), CardSurface, SheikahGold, 13, () => QuickFillRecipe(ItemId.RawMeat, ItemId.Sunshroom));
            CreatePillButton(rightBox.transform, "铁壁炖肉", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(384f, -430f), new Vector2(168f, 40f), CardSurface, SheikahCyan, 13, () => QuickFillRecipe(ItemId.Ironshroom, ItemId.RawMeat));

            _cookLastResult = CreateText(rightBox.transform, "", 14, FontStyle.Bold, WildEmerald, TextAnchor.MiddleCenter);
            SetRect(_cookLastResult.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(-48f, 28f));

            // Main Cook & Clear buttons
            CreatePillButton(rightBox.transform, "点火烹饪 · 立即下锅", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(24f, 24f), new Vector2(380f, 54f), new Color(0.82f, 0.38f, 0.14f, 0.96f), IvoryText, 18, ExecuteCookAtPot);
            CreatePillButton(rightBox.transform, "清空锅位", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 24f), new Vector2(140f, 54f), CardSurface, MutedText, 14, () => { _potSlots.Clear(); RefreshCookingUI(); });

            _cookingModal.SetActive(false);
        }

        public void OpenCookingModal(CookingPotStation pot)
        {
            var c = AAACombatController.Instance;
            if (c == null || !c.hasEnteredWorld) return;
            CloseAllModals();
            _activePot = pot;
            _potSlots.Clear();
            _cookLastResult.text = "";
            _cookingOpen = true;
            RefreshCookingUI();
            _cookingModal.SetActive(true);
            c.SetCursorLocked(false);
            AAAAudioEngine.Instance?.PlayChime();
        }

        private void QuickFillRecipe(ItemId a, ItemId b)
        {
            var c = AAACombatController.Instance;
            if (c == null || c.Save == null) return;
            _potSlots.Clear();
            if (GameCatalog.GetBagCount(c.Save, a) > 0) _potSlots.Add(a);
            if (GameCatalog.GetBagCount(c.Save, b) > (_potSlots.Contains(b) ? 1 : 0)) _potSlots.Add(b);
            if (_potSlots.Count == 0) _cookLastResult.text = "对应食材不足，请从左侧点击已有食材放入！";
            RefreshCookingUI();
        }

        private void ExecuteCookAtPot()
        {
            var c = AAACombatController.Instance;
            if (c == null || _potSlots.Count == 0)
            {
                _cookLastResult.text = "请先从左侧点击至少 1 种食材放入铁锅！";
                return;
            }
            var res = c.CookAtPot(_potSlots, _activePot);
            if (res.HasValue)
            {
                var def = GameCatalog.GetItemDef(res.Value.dish);
                _cookLastResult.text = $"✦ 出锅成功！【{def.name} ×{res.Value.portions}】已存入背包！";
                _potSlots.Clear();
                RefreshCookingUI();
            }
        }

        private void RefreshCookingUI()
        {
            for (int i = 0; i < _cookDynamicCards.Count; i++) Destroy(_cookDynamicCards[i]);
            _cookDynamicCards.Clear();

            var c = AAACombatController.Instance;
            if (c == null || c.Save == null) return;
            var s = c.Save;

            string potName = _activePot != null ? _activePot.stationName : "行者篝火烹饪锅";
            _cookHeaderTitle.text = $"{potName}   <size=15><color=#F0CC6A>已烹制 {s.cookedTotal} 份料理</color></size>";
            _cookHeaderTitle.supportRichText = true;

            // Count how many of each ingredient are currently reserved in _potSlots
            var used = new Dictionary<ItemId, int>();
            for (int i = 0; i < _potSlots.Count; i++)
                used[_potSlots[i]] = used.TryGetValue(_potSlots[i], out int u) ? u + 1 : 1;

            // Populate left grid of owned ingredients
            int cardIdx = 0;
            for (int i = 0; i < GameCatalog.BagCatalog.Length; i++)
            {
                var def = GameCatalog.BagCatalog[i];
                if (def.category != BagCategory.Ingredient) continue;
                int total = GameCatalog.GetBagCount(s, def.id);
                if (total <= 0) continue;
                int rem = total - (used.TryGetValue(def.id, out int u) ? u : 0);

                int col = cardIdx % 3;
                int row = cardIdx / 3;
                var itemId = def.id;
                var cardGo = CreateBotwPanel(_cookBagGridRoot, $"CookIng_{cardIdx}",
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(10f + col * 160f, -10f - row * 108f), new Vector2(150f, 98f),
                    rem > 0 ? CardSurface : new Color(0.08f, 0.08f, 0.10f, 0.50f));
                var btn = cardGo.AddComponent<Button>();
                btn.targetGraphic = cardGo.GetComponent<Image>();
                btn.interactable = rem > 0 && _potSlots.Count < 5;
                btn.onClick.AddListener(() => { if (_potSlots.Count < 5) { _potSlots.Add(itemId); RefreshCookingUI(); } });

                var badge = CreateSolidPanel(cardGo.transform, "B", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10f, -10f), new Vector2(46f, 46f), new Color(0.07f, 0.095f, 0.135f, 0.92f));
                var bIconGo = new GameObject("VectorIcon");
                bIconGo.transform.SetParent(badge.transform, false);
                var bRt = bIconGo.AddComponent<RectTransform>();
                bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one;
                bRt.offsetMin = new Vector2(4f, 4f); bRt.offsetMax = new Vector2(-4f, -4f);
                var bImg = bIconGo.AddComponent<Image>();
                bImg.sprite = UIItemIconFactory.GetIconForBadge(def.iconBadge);
                bImg.color = Color.white;
                bImg.preserveAspect = true;
                bImg.raycastTarget = false;

                var cTxt = CreateText(cardGo.transform, $"余 {rem}", 13, FontStyle.Bold, rem > 0 ? SheikahGold : MutedText, TextAnchor.MiddleRight);
                SetRect(cTxt.rectTransform, new Vector2(0.4f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -12f), new Vector2(0f, 22f));

                var nTxt = CreateText(cardGo.transform, def.name, 14, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
                SetRect(nTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(10f, 24f), new Vector2(-14f, 20f));

                string effect = def.buffType != FoodBuffType.None ? GetBuffShort(def.buffType) : $"+{def.restoreHunger:F0}饱";
                var eTxt = CreateText(cardGo.transform, effect, 11, FontStyle.Normal, MutedText, TextAnchor.MiddleLeft);
                SetRect(eTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(10f, 6f), new Vector2(-14f, 16f));

                _cookDynamicCards.Add(cardGo);
                cardIdx++;
            }
            for (int e = cardIdx; e < 18; e++)
            {
                var emptySlot = new GameObject($"CookEmpty_{e}");
                emptySlot.transform.SetParent(_cookBagGridRoot, false);
                emptySlot.AddComponent<RectTransform>().sizeDelta = new Vector2(150f, 98f);
                var eImg = emptySlot.AddComponent<Image>();
                eImg.sprite = UIItemIconFactory.GetEmptySlotSprite();
                eImg.type = Image.Type.Sliced;
                eImg.color = new Color(1f, 1f, 1f, 0.65f);
                eImg.raycastTarget = false;
                _cookDynamicCards.Add(emptySlot);
            }
            if (cardIdx == 0)
            {
                var empty = CreateText(_cookBagGridRoot, "背包中没有食材！\n去外面摘树上红苹果或采地面蘑菇、浆果、湖鱼再来烹饪吧！", 15, FontStyle.Normal, MutedText, TextAnchor.MiddleCenter);
                SetRect(empty.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-30f, -30f));
                _cookDynamicCards.Add(empty.gameObject);
            }

            // Update 5 illustrated cauldron slots (zero 1-letter text boxes!)
            for (int i = 0; i < 5; i++)
            {
                if (i < _potSlots.Count)
                {
                    var def = GameCatalog.GetItemDef(_potSlots[i]);
                    _cookSlotImgs[i].sprite = UIItemIconFactory.GetBotwSlotTileSprite();
                    _cookSlotImgs[i].color = i == _potSlots.Count - 1 ? CardSelected : CardSurface;
                    _cookSlotTexts[i].color = IvoryText;
                    _cookSlotTexts[i].text = def.name;
                    if (_cookSlotIcons[i] != null)
                    {
                        _cookSlotIcons[i].sprite = UIItemIconFactory.GetIconForBadge(def.iconBadge);
                        _cookSlotIcons[i].enabled = true;
                    }
                }
                else
                {
                    _cookSlotImgs[i].sprite = UIItemIconFactory.GetEmptySlotSprite();
                    _cookSlotImgs[i].color = new Color(1f, 1f, 1f, 0.85f);
                    _cookSlotTexts[i].color = MutedText;
                    _cookSlotTexts[i].text = "";
                    if (_cookSlotIcons[i] != null) _cookSlotIcons[i].enabled = false;
                }
            }

            // Live recipe prediction with vector dish artwork!
            if (_potSlots.Count > 0)
            {
                var pred = GameCatalog.EvaluateCooking(_potSlots);
                var dDef = GameCatalog.GetItemDef(pred.dish);
                _cookPreviewBadgeBg.color = new Color(dDef.tint.r * 0.30f, dDef.tint.g * 0.30f, dDef.tint.b * 0.30f, 0.92f);
                if (_cookPreviewBadgeIcon != null) _cookPreviewBadgeIcon.sprite = UIItemIconFactory.GetIconForBadge("食");
                _cookPreviewTitle.text = $"预计出锅：{dDef.name}  ×{pred.portions}";
                string bLine = dDef.buffType != FoodBuffType.None ? $"\n增益：{GetBuffDesc(dDef.buffType)} ({dDef.buffDuration:F0}秒)" : "\n香甜可口 · 无副作用";
                _cookPreviewStats.text = $"生命 +{dDef.healHp}  |  饱食 +{dDef.restoreHunger:F0}%  |  耐力 +{dDef.restoreStamina:F0}{bLine}\n<color=#B8C4CC>{dDef.desc}</color>";
                _cookPreviewStats.supportRichText = true;
            }
            else
            {
                _cookPreviewBadgeBg.color = new Color(0.18f, 0.14f, 0.10f, 0.90f);
                if (_cookPreviewBadgeIcon != null) _cookPreviewBadgeIcon.sprite = UIItemIconFactory.GetIconForBadge("食");
                _cookPreviewTitle.text = "投入 1~5 种食材自由配方";
                _cookPreviewStats.text = "• 兽肉 + 向阳蘑菇 → 炽焰烤肉排 (+35% 攻击)\n• 铁甲蓝菇 + 兽肉 → 铁壁秘制炖肉 (-30% 受伤)\n• 蓝溪鲜鱼 / 疾风草 → 疾风烤湖鱼 (+28% 移速)\n• 野蜂蜜 → 金蜜果香糕 (耐力消耗减半)\n• 4~5 种混搭含肉/鱼 → 众生至尊炖锅 (瞬满血耐!)";
            }
        }

        // ==================== [C] ARMORY & 3D WARDROBE PANEL ====================
        private void BuildWardrobePanel()
        {
            _wardrobeModal = CreateBotwPanel(_canvas.transform, "WardrobePanel",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-24f, 0f), new Vector2(590f, 675f), ObsidianDeep);

            _wardrobeHeaderTitle = CreateText(_wardrobeModal.transform, "行者人物与装备库 · 实时 3D 预览", 21, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(_wardrobeHeaderTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(-120f, 34f));

            CreatePillButton(_wardrobeModal.transform, "完成 (C)", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-20f, -16f), new Vector2(96f, 34f), WildEmerald, new Color(0.04f, 0.08f, 0.06f), 15, ToggleWardrobe);

            float y = -68f;
            y = AddWardrobeSection(_wardrobeModal.transform, "1. 主角人物模型（6 款奇幻/剑士人类模型 · 免费随时切换）", y, GameCatalog.HeroModelNames.Length,
                _modelBtns, _modelBtnLabels, i => { HeroWardrobeManager.Instance?.SwitchHeroModel(i); RefreshWardrobeHighlights(); }, 48f);

            y = AddWardrobeSection(_wardrobeModal.transform, "2. 护甲与战袍（真实生命上限 + 减伤，未拥有可直接金币购入）", y, GameCatalog.Outfits.Length,
                _outfitBtns, _outfitBtnLabels, i => { AAACombatController.Instance?.BuyOrEquipOutfit(i); RefreshWardrobeHighlights(); }, 58f);

            y = AddWardrobeSection(_wardrobeModal.transform, "3. 真实 3D 武器（真实攻击 + 暴击，可前往城内铁匠铺强化至 +10）", y, GameCatalog.WeaponNames.Length,
                _weaponBtns, _weaponBtnLabels, i => { AAACombatController.Instance?.BuyOrEquipWeapon(i); RefreshWardrobeHighlights(); }, 58f);

            var tip = CreateText(_wardrobeModal.transform, "提示：左侧按住鼠标左键拖动可 360° 观赏角色与装备 · 按 [B] 打开完整旷野背包", 13, FontStyle.Normal, MutedText, TextAnchor.MiddleCenter);
            SetRect(tip.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(0f, 24f));

            _wardrobeModal.SetActive(false);
        }

        private float AddWardrobeSection(Transform parent, string title, float startY, int count, List<Image> store, List<Text> labels, System.Action<int> onPick, float btnH = 60f)
        {
            var hdr = CreateText(parent, title, 14, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
            SetRect(hdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(24f, startY), new Vector2(-48f, 22f));

            float curY = startY - 28f;
            float btnW = 174f, gapX = 10f, gapY = 8f;
            for (int i = 0; i < count; i++)
            {
                int idx = i;
                var b = CreatePillButton(parent, "...",
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(24f + (i % 3) * (btnW + gapX), curY - (i / 3) * (btnH + gapY)),
                    new Vector2(btnW, btnH), CardSurface, IvoryText, 13, () => onPick(idx));
                store.Add(b.GetComponent<Image>());
                labels.Add(b.GetComponentInChildren<Text>());
            }
            return curY - ((count + 2) / 3) * (btnH + gapY) - 14f;
        }

        private void RefreshWardrobeHighlights()
        {
            var c = AAACombatController.Instance;
            if (c == null || c.Save == null) return;
            for (int i = 0; i < _modelBtns.Count; i++)
            {
                bool eq = c.Save.heroModelId == i;
                _modelBtns[i].color = eq ? new Color(0.20f, 0.48f, 0.64f, 0.96f) : CardSurface;
                _modelBtnLabels[i].text = $"{GameCatalog.HeroModelNames[i]}\n<size=11>{(eq ? "<color=#66FFBB>当前外观</color>" : "点击切换")}</size>";
            }
            for (int i = 0; i < _outfitBtns.Count; i++)
            {
                var def = GameCatalog.Outfits[i];
                bool owned = c.Save.ownedOutfits.Contains(i);
                bool eq = c.Save.outfitId == i;
                _outfitBtns[i].color = eq ? CardSelected : owned ? CardSurface : new Color(0.15f, 0.13f, 0.11f, 0.92f);
                string tag = eq ? "<color=#66FFBB>已穿戴</color>" : owned ? "已拥有" : $"<color=#FFD25A>{def.priceGold} 金币</color>";
                _outfitBtnLabels[i].text = $"{def.name}\n<size=11>+{def.hpBonus}血 {Mathf.RoundToInt(def.defPercent * 100)}%防 · {tag}</size>";
            }
            for (int i = 0; i < _weaponBtns.Count; i++)
            {
                var def = GameCatalog.GetWeaponDef(i);
                bool owned = c.Save.ownedWeapons.Contains(i);
                bool eq = c.Save.weaponId == i;
                _weaponBtns[i].color = eq ? CardSelected : owned ? CardSurface : new Color(0.15f, 0.13f, 0.11f, 0.92f);
                string tag = eq ? "<color=#66FFBB>已装备</color>" : owned ? "已拥有" : $"<color=#FFD25A>{def.priceGold} 金币</color>";
                _weaponBtnLabels[i].text = $"{def.name}\n<size=11>攻+{def.atkBonus} 暴+{Mathf.RoundToInt(def.critBonus * 100)}% · {tag}</size>";
            }
            if (_wardrobeHeaderTitle != null)
                _wardrobeHeaderTitle.text = $"❖ 装备库 · ◈ {c.Save.gold} 金币 · 强化 +{c.Save.weaponUpgradeLevel}";
        }

        // ==================== HUB TOWN NPC SERVICE MODAL ====================
        private void BuildTownNpcModal()
        {
            _npcModal = CreateBotwPanel(_canvas.transform, "TownNpcModal",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(840f, 680f), ObsidianDeep);

            _npcModalTitle = CreateText(_npcModal.transform, "柏思科城商铺", 23, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(_npcModalTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(26f, -18f), new Vector2(-140f, 36f));

            _npcModalSub = CreateText(_npcModal.transform, "", 14, FontStyle.Normal, IvoryText, TextAnchor.MiddleLeft);
            SetRect(_npcModalSub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(26f, -56f), new Vector2(-52f, 28f));

            CreatePillButton(_npcModal.transform, "关闭 (ESC)", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-22f, -18f), new Vector2(110f, 36f), CardSurface, IvoryText, 14, CloseAllModals);

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(_npcModal.transform, false);
            var brt = bodyGo.AddComponent<RectTransform>();
            SetRect(brt, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(-48f, -110f));
            _npcModalBody = bodyGo.transform;

            _npcModal.SetActive(false);
        }

        public void OpenTownNpcService(TownNpcAgent npc)
        {
            if (npc == null) return;
            if (npc.role == TownNpcRole.Villager || npc.role == TownNpcRole.Guard)
            {
                AAAAudioEngine.Instance?.PlayChime();
                PushNotification($"◈ {npc.npcName}：「{npc.greeting}」");
                return;
            }
            OpenNpcRoleModal(npc.role, npc.npcName, npc.greeting);
        }

        public void OpenQuestBoardModal()
        {
            OpenNpcRoleModal(TownNpcRole.GuildMaster, "冒险者公会 · 悬赏榜", "采摘荒野食材、清剿野外营地、点燃古迹篝火与讨伐巨兽，随时领取金币与经验！");
        }

        private void OpenNpcRoleModal(TownNpcRole role, string titleName, string greeting)
        {
            var c = AAACombatController.Instance;
            if (c == null || !c.hasEnteredWorld) return;
            CloseAllModals();
            _activeNpcRole = role;
            _activeNpcName = titleName;
            _activeNpcGreeting = greeting;
            _npcModalOpen = true;
            RebuildTownNpcModalContent();
            _npcModal.SetActive(true);
            c.SetCursorLocked(false);
            AAAAudioEngine.Instance?.PlayChime();
        }

        private void RebuildTownNpcModalContent()
        {
            for (int i = 0; i < _npcDynamicItems.Count; i++) Destroy(_npcDynamicItems[i]);
            _npcDynamicItems.Clear();

            var c = AAACombatController.Instance;
            if (c == null || c.Save == null) return;
            var s = c.Save;

            _npcModalTitle.text = $"❖ {_activeNpcName}    <size=16><color=#FFD25A>◈ {s.gold} 金币</color>  ·  <color=#88E5FF>◆ 精铁矿 ×{s.ironOre}</color></size>";
            _npcModalTitle.supportRichText = true;
            _npcModalSub.text = $"「{_activeNpcGreeting}」";

            if (_activeNpcRole == TownNpcRole.Blacksmith)
            {
                int costG = GameCatalog.GetForgeCostGold(s.weaponUpgradeLevel);
                int costOre = GameCatalog.GetForgeCostOre(s.weaponUpgradeLevel);
                string forgeTxt = s.weaponUpgradeLevel >= 10
                    ? $"❖ 武器强化已满级 (+10) · 总攻击加成 +{GameCatalog.GetTotalAttackBonus(s)}"
                    : $"❖ 强化当前武器 (+{s.weaponUpgradeLevel} → +{s.weaponUpgradeLevel + 1}) · 攻击+8 · 消耗 {costG} 金币 + {costOre} 精铁矿";

                _npcDynamicItems.Add(CreatePillButton(_npcModalBody, forgeTxt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(0f, -6f), new Vector2(598f, 50f), new Color(0.56f, 0.28f, 0.10f, 0.96f), SheikahGold, 15, () => { c.ForgeUpgradeWeapon(); RebuildTownNpcModalContent(); }));
                _npcDynamicItems.Add(CreatePillButton(_npcModalBody, "◆ 买精铁矿 (60金)", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, -6f), new Vector2(180f, 50f), CardSurface, SheikahCyan, 14, () => { c.BuyIronOre(); RebuildTownNpcModalContent(); }));

                var wHdr = CreateText(_npcModalBody, "⚔ 神兵兵器铺", 15, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
                SetRect(wHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(0f, -68f), new Vector2(0f, 24f));
                _npcDynamicItems.Add(wHdr.gameObject);

                for (int i = 0; i < GameCatalog.WeaponNames.Length; i++)
                {
                    int idx = i; var w = GameCatalog.GetWeaponDef(i);
                    bool owned = s.ownedWeapons.Contains(i); bool eq = s.weaponId == i;
                    string status = eq ? "<color=#66FFBB>[已装备]</color>" : owned ? "<color=#AADDFF>[装备]</color>" : $"<color=#FFD25A>[{w.priceGold}金]</color>";
                    _npcDynamicItems.Add(CreatePillButton(_npcModalBody, $"<b>{w.name}</b> {status}\n<size=12>攻+{w.atkBonus} · 暴+{Mathf.RoundToInt(w.critBonus * 100)}%</size>",
                        new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2((i % 2) * 400f, -98f - (i / 2) * 64f), new Vector2(388f, 56f),
                        eq ? CardSelected : CardSurface, IvoryText, 14, () => { c.BuyOrEquipWeapon(idx); RebuildTownNpcModalContent(); }));
                }

                var aHdr = CreateText(_npcModalBody, "❖ 战甲防具铺", 15, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
                SetRect(aHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(0f, -302f), new Vector2(0f, 24f));
                _npcDynamicItems.Add(aHdr.gameObject);

                for (int i = 0; i < GameCatalog.Outfits.Length; i++)
                {
                    int idx = i; var o = GameCatalog.Outfits[i];
                    bool owned = s.ownedOutfits.Contains(i); bool eq = s.outfitId == i;
                    string status = eq ? "<color=#66FFBB>[已穿戴]</color>" : owned ? "<color=#AADDFF>[穿戴]</color>" : $"<color=#FFD25A>[{o.priceGold}金]</color>";
                    _npcDynamicItems.Add(CreatePillButton(_npcModalBody, $"<b>{o.name}</b> {status}\n<size=12>生命+{o.hpBonus} · 减伤{Mathf.RoundToInt(o.defPercent * 100)}%</size>",
                        new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2((i % 2) * 400f, -332f - (i / 2) * 62f), new Vector2(388f, 54f),
                        eq ? CardSelected : CardSurface, IvoryText, 14, () => { c.BuyOrEquipOutfit(idx); RebuildTownNpcModalContent(); }));
                }
            }
            else if (_activeNpcRole == TownNpcRole.Alchemist)
            {
                _npcDynamicItems.Add(CreatePillButton(_npcModalBody, $"✦ 购买 生命药水 ×1 （持有 {s.hpPotions} 瓶）\n<size=13>战斗中恢复 45% 最大生命  ·  售价 45 金币</size>",
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(0f, 76f),
                    new Color(0.12f, 0.34f, 0.24f, 0.95f), IvoryText, 16, () => { c.BuyHpPotion(); RebuildTownNpcModalContent(); }));

                _npcDynamicItems.Add(CreatePillButton(_npcModalBody, $"⚔ 购买 狂暴磨刀石 ×1 （持有 {s.atkTonics} 个）\n<size=13>按 [V] 开启 30 秒 +35% 伤害增幅  ·  售价 75 金币</size>",
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(0f, 76f),
                    new Color(0.40f, 0.20f, 0.10f, 0.95f), SheikahGold, 16, () => { c.BuyAtkTonic(); RebuildTownNpcModalContent(); }));

                _npcDynamicItems.Add(CreatePillButton(_npcModalBody, $"◆ 购买 精铁矿石 ×1 （持有 {s.ironOre} 块）\n<size=13>用于铁匠铺锻造强化武器（最高 +10）  ·  售价 60 金币</size>",
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -194f), new Vector2(0f, 76f),
                    CardSurface, SheikahCyan, 16, () => { c.BuyIronOre(); RebuildTownNpcModalContent(); }));

                int amber = GameCatalog.GetBagCount(s, ItemId.AncientAmber);
                int lootVal = s.wolfFangs * 25 + s.monsterPelts * 35 + amber * 55;
                _npcDynamicItems.Add(CreatePillButton(_npcModalBody, $"◈ 一键出售狩猎战利品与古琥珀（狼牙×{s.wolfFangs} · 兽皮×{s.monsterPelts} · 古琥珀×{amber}）\n<size=14>可换取总额：+{lootVal} 金币（烹饪食材与精铁矿自动保留）</size>",
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -304f), new Vector2(0f, 92f),
                    lootVal > 0 ? new Color(0.70f, 0.50f, 0.14f, 0.96f) : CardSurface,
                    lootVal > 0 ? new Color(0.06f, 0.05f, 0.02f) : MutedText, 16, () => { c.SellAllMaterials(); RebuildTownNpcModalContent(); }));
            }
            else if (_activeNpcRole == TownNpcRole.GuildMaster)
            {
                for (int i = 0; i < GameCatalog.GuildQuests.Length; i++)
                {
                    int idx = i; var q = GameCatalog.GuildQuests[i]; var st = GameCatalog.GetQuestStatus(s, i);
                    string badge = st.claimed ? "<color=#88CCAA>[已领赏]</color>" : st.ready ? "<color=#FFE066>[★ 点击领奖!]</color>" : $"<color=#AACCFF>[{st.cur}/{st.target}]</color>";
                    string lbl = $"<b>{q.title}</b>   {badge}   <color=#FFD25A>+{q.rewardGold} 金币 / +{q.rewardXp} 经验</color>\n<size=12>{q.desc}</size>";
                    Color bg = st.ready ? CardSelected : st.claimed ? new Color(0.09f, 0.11f, 0.13f, 0.72f) : CardSurface;
                    var btn = CreatePillButton(_npcModalBody, lbl, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0f, -10f - i * 86f), new Vector2(0f, 76f), bg, IvoryText, 14, () => { c.ClaimGuildQuest(idx); RebuildTownNpcModalContent(); });
                    _npcDynamicItems.Add(btn);
                }
            }
            else if (_activeNpcRole == TownNpcRole.Innkeeper)
            {
                _npcDynamicItems.Add(CreatePillButton(_npcModalBody, "◆ 饱餐休整（花费 15 金币）\n<size=13>瞬间回满 生命值 / 100% 饱食度 / 耐力，并补充 +40% 领域充能</size>",
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(0f, 88f),
                    new Color(0.18f, 0.42f, 0.30f, 0.95f), IvoryText, 17, () => { c.RestAtInn(false); RebuildTownNpcModalContent(); }));

                _npcDynamicItems.Add(CreatePillButton(_npcModalBody, "☾ 饱餐休整并切换昼夜（花费 15 金币）\n<size=13>回满全部生命、饱食与耐力，并立即推进至清晨 / 夜晚</size>",
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(0f, 88f),
                    new Color(0.20f, 0.28f, 0.44f, 0.95f), SheikahCyan, 17, () => { c.RestAtInn(true); RebuildTownNpcModalContent(); }));

                var rumor = CreateText(_npcModalBody, "❖ 旅馆传闻板：\n• 旅馆门口庭院和城门广场都有三脚架大铁锅，靠近按 [F] 可投入苹果、蘑菇、兽肉与蓝溪鱼烹制增益料理！\n• 挥剑砍树或靠近树干按 [F] 都能摘下红苹果与野蜂蜜。\n• 蓝溪码头浅滩里游动着银鳞鲜鱼，烤熟后移动速度暴增 +28%！", 15, FontStyle.Normal, MutedText, TextAnchor.UpperLeft);
                SetRect(rumor.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(-24f, 220f));
                _npcDynamicItems.Add(rumor.gameObject);
            }
        }

        // ==================== [M] INTERACTIVE 2D BOTW CONTINENT MAP (16 REGIONS & 28 TELEPORT ANCHORS!) ====================
        // ==================== V27 全境地形图 · 真实制图风大地图 ====================
        private const float MapContentSize = 1120f;
        private const float MapFrameSize = 726f;
        private const float MapWorldSpan = 16200f;

        private static readonly (string label, float x, float z, int size, float alpha, float minZoom)[] MapRegions =
        {
            ("极北沧溟\n浮空天屿",     200f,  5850f, 14, 0.94f, 1.0f),
            ("东极青岚\n万剑仙岭",    5500f,  2150f, 14, 0.94f, 1.0f),
            ("南极永冻\n冰渊王城",    -180f, -5850f, 14, 0.94f, 1.0f),
            ("西极赤渊\n焚星古都",   -5500f, -2150f, 14, 0.94f, 1.0f),
            ("北境镜海\n苍穹群岛",      40f,  1550f, 13, 0.90f, 1.0f),
            ("东境龙脊\n天柱剑阁",    1750f,  -180f, 13, 0.90f, 1.0f),
            ("南境冰冠\n霜原圣殿",     -60f, -1650f, 13, 0.90f, 1.0f),
            ("西境焚天\n巨像裂谷",   -1750f,   120f, 13, 0.90f, 1.0f),
            ("北境苍翠林海",         -3600f,  5650f, 12, 0.90f, 1.0f),
            ("东北绯樱高原",          3700f,  5650f, 12, 0.90f, 1.0f),
            ("东南风鸣峡谷",          3600f, -5750f, 12, 0.90f, 1.0f),
            ("西南霜雪极峰",         -3700f, -5650f, 12, 0.90f, 1.0f),
            ("黑曜荒原",              -380f,   360f, 10, 0.86f, 1.8f),
            ("蓝溪灵湖",                 6f,   265f, 10, 0.86f, 1.8f),
            ("落樱谷",                 420f,   415f, 10, 0.86f, 1.8f),
            ("柏思科城",                 0f,   -30f, 10, 0.96f, 1.8f),
        };

        private void BuildWorldMapModal()
        {
            _mapModal = CreateSolidPanel(_canvas.transform, "WorldMapModal",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.024f, 0.034f, 0.050f, 1f));

            // Seamless Cartographic Ocean Backdrop matching WorldMapAtlas sea!
            var frame = CreateSolidPanel(_mapModal.transform, "MapFrame",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero, new Color(0.048f, 0.130f, 0.215f, 1f));

            var vpGo = new GameObject("MapViewport");
            vpGo.transform.SetParent(frame.transform, false);
            var vpRt = vpGo.AddComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero; vpRt.offsetMax = Vector2.zero;
            var vpImg = vpGo.AddComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.004f);
            vpImg.raycastTarget = true;
            vpGo.AddComponent<RectMask2D>();
            _mapViewport = vpRt;

            var contentGo = new GameObject("MapContent");
            contentGo.transform.SetParent(vpRt, false);
            var contentRt = contentGo.AddComponent<RectTransform>();
            SetRect(contentRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(MapContentSize, MapContentSize));
            _mapContent = contentRt;

            var mapImg = contentGo.AddComponent<Image>();
            mapImg.sprite = LoadWorldMapSprite();
            mapImg.preserveAspect = true;
            mapImg.raycastTarget = true;
            mapImg.color = mapImg.sprite != null ? Color.white : new Color(0.10f, 0.13f, 0.17f, 1f);
            _mapAtlasImage = mapImg;
            // Soft ocean edge feathering so 1:1 map blends seamlessly into 16:9 sea!
            var oceanCol = new Color(0.048f, 0.130f, 0.215f, 1f);
            CreateGradientStrip(contentGo.transform, "LeftSeaFade", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(140f, 0f), UIItemIconFactory.GetLeftFadeSprite(), oceanCol);
            CreateGradientStrip(contentGo.transform, "RightSeaFade", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                Vector2.zero, new Vector2(140f, 0f), UIItemIconFactory.GetRightFadeSprite(), oceanCol);

            _mapView = vpGo.AddComponent<SpiritMapViewport>();
            _mapView.onViewChanged = OnMapViewChanged;
            _mapView.Configure(vpRt, contentRt, _canvas);

            // Top translucent header bar over map
            var topBar = CreateSolidPanel(_mapModal.transform, "MapTopHeader",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 64f), new Color(0.024f, 0.034f, 0.050f, 0.84f));
            var title = CreateText(topBar.transform, "众生之门 · 全境大陆图", 22, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(title.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), Vector2.zero);

            _mapHeaderProgress = CreateText(topBar.transform, "传送锚点  1 / 28", 14, FontStyle.Bold, SheikahCyan, TextAnchor.MiddleRight);
            SetRect(_mapHeaderProgress.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-300f, 0f), new Vector2(220f, 30f));

            CreatePillButton(topBar.transform, "锚点列表", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-154f, 0f), new Vector2(114f, 36f), CardSurface, SheikahGold, 14,
                () => { if (_mapListBox != null) _mapListBox.gameObject.SetActive(!_mapListBox.gameObject.activeSelf); });

            CreatePillButton(topBar.transform, "关闭 (M)", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-28f, 0f), new Vector2(114f, 36f), CardSurface, IvoryText, 14, CloseAllModals);

            // 指北针 & 光标坐标读数 (cleanly inside top-left of active map viewport!)
            var compass = CreateText(frame.transform, "▲\n北", 12, FontStyle.Bold, SheikahGold, TextAnchor.MiddleCenter);
            SetRect(compass.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -80f), new Vector2(38f, 36f));

            var coordBg = CreateSolidPanel(frame.transform, "MapCoordBg",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(68f, -82f), new Vector2(280f, 28f), new Color(0.03f, 0.045f, 0.07f, 0.86f));
            coordBg.GetComponent<Image>().raycastTarget = false;
            _mapCoordText = CreateText(coordBg.transform, "柏思科城 · 安全区城门  (0, 0)", 11, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
            _mapCoordText.rectTransform.anchorMin = Vector2.zero;
            _mapCoordText.rectTransform.anchorMax = Vector2.one;
            _mapCoordText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _mapCoordText.rectTransform.offsetMin = new Vector2(10f, 0f);
            _mapCoordText.rectTransform.offsetMax = new Vector2(-10f, 0f);

            // 比例尺 & 缩放按钮 (Bottom-Left of Map — fixed blank glyph!)
            var scaleBg = CreateSolidPanel(frame.transform, "MapScaleBar",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(28f, 24f), new Vector2(196f, 34f), new Color(0.02f, 0.03f, 0.04f, 0.74f));
            scaleBg.GetComponent<Image>().raycastTarget = false;
            var sf = CreateSolidPanel(scaleBg.transform, "ScaleFill",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(12f, 8f), new Vector2(120f, 3f), SheikahCyan);
            sf.GetComponent<Image>().raycastTarget = false;
            _mapScaleFill = sf.GetComponent<RectTransform>();
            _mapScaleText = CreateText(scaleBg.transform, "1 km", 11, FontStyle.Bold, IvoryText, TextAnchor.MiddleRight);
            SetRect(_mapScaleText.rectTransform, Vector2.zero, Vector2.one, new Vector2(1f, 0.5f), new Vector2(-12f, 6f), new Vector2(90f, 20f));

            CreatePillButton(frame.transform, "－", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(236f, 24f), new Vector2(38f, 34f), CardSurface, IvoryText, 18, () => _mapView?.NudgeZoom(-0.25f));
            CreatePillButton(frame.transform, "＋", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(280f, 24f), new Vector2(38f, 34f), CardSurface, IvoryText, 18, () => _mapView?.NudgeZoom(0.25f));
            CreatePillButton(frame.transform, "重置", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(324f, 24f), new Vector2(62f, 34f), CardSurface, SheikahGold, 13, () => _mapView?.ResetView());

            // ---------- 右：可折叠的传送锚点抽屉 (默认收起以展示 100% 全屏旷野大地图!) ----------
            var listGo = CreateBotwPanel(_mapModal.transform, "MapAnchorList",
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f),
                new Vector2(-16f, -32f), new Vector2(344f, -92f),
                new Color(0.058f, 0.062f, 0.054f, 0.90f));
            _mapListBox = listGo.transform;
            listGo.SetActive(false);

            var listTitle = CreateText(listGo.transform, "传送锚点", 15, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(listTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(0f, 24f));

            // Destination Confirmation Card (Bottom-Center of Map Viewport)
            _mapConfirmCard = CreateBotwPanel(frame.transform, "MapConfirmCard",
                new Vector2(0.38f, 0f), new Vector2(0.38f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(360f, 56f), new Color(0.04f, 0.065f, 0.105f, 0.94f));
            _mapConfirmTitle = CreateText(_mapConfirmCard.transform, "柏思科城 · 安全区城门", 13, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
            SetRect(_mapConfirmTitle.rectTransform, new Vector2(0f, 0f), new Vector2(0.66f, 1f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(-10f, 0f));
            CreatePillButton(_mapConfirmCard.transform, "确认传送",
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-10f, 0f), new Vector2(106f, 36f), new Color(0.10f, 0.30f, 0.26f, 0.96f), SheikahGold, 13,
                () => _onMapConfirmTeleport?.Invoke());
            _mapConfirmCard.SetActive(false);

            var vp2 = new GameObject("ScrollViewport");
            vp2.transform.SetParent(_mapListBox, false);
            var vp2Rt = vp2.AddComponent<RectTransform>();
            vp2Rt.anchorMin = Vector2.zero; vp2Rt.anchorMax = Vector2.one;
            vp2Rt.offsetMin = new Vector2(10f, 66f); vp2Rt.offsetMax = new Vector2(-10f, -46f);
            var vp2Img = vp2.AddComponent<Image>();
            vp2Img.color = new Color(0f, 0f, 0f, 0.01f);
            vp2Img.raycastTarget = true;
            vp2.AddComponent<RectMask2D>();

            var contentGo2 = new GameObject("ScrollContent");
            contentGo2.transform.SetParent(vp2.transform, false);
            _mapListContent = contentGo2.AddComponent<RectTransform>();
            _mapListContent.anchorMin = new Vector2(0f, 1f);
            _mapListContent.anchorMax = new Vector2(1f, 1f);
            _mapListContent.pivot = new Vector2(0.5f, 1f);
            _mapListContent.anchoredPosition = Vector2.zero;
            _mapListContent.sizeDelta = new Vector2(0f, 840f);

            var scroll = vp2.AddComponent<ScrollRect>();
            scroll.viewport = vp2Rt;
            scroll.content = _mapListContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 36f;

            _mapSelectedHint = CreateText(listGo.transform,
                "提示：靠近红色未解锁锚点即可点亮（+80 金币）；地图可滚轮缩放、拖拽平移。",
                11, FontStyle.Normal, MutedText, TextAnchor.MiddleCenter);
            _mapSelectedHint.lineSpacing = 1.15f;
            SetRect(_mapSelectedHint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 12f), new Vector2(-24f, 44f));

            _mapModal.SetActive(false);
        }

        private Sprite LoadWorldMapSprite()
        {
            var s = Resources.Load<Sprite>("WorldMap/WorldMapAtlas");
            if (s != null) return s;
            var tex = Resources.Load<Texture2D>("WorldMap/WorldMapAtlas");
            if (tex != null) return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            return null;
        }

        private static Vector2 MapWorldToContent(Vector3 world)
        {
            Vector2 n = MapWorldNormalized(world);
            return new Vector2((n.x - 0.5f) * MapContentSize, (n.y - 0.5f) * MapContentSize);
        }

        private static Vector2 MapWorldNormalized(Vector3 world)
        {
            return new Vector2(
                Mathf.Clamp01((world.x + MapWorldSpan * 0.5f) / MapWorldSpan),
                Mathf.Clamp01((world.z + MapWorldSpan * 0.5f) / MapWorldSpan));
        }

        private RectTransform CreateMapMarker(Transform parent, string name, Vector2 anchored, float size, bool counterScale = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            SetRect(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchored, new Vector2(size, size));
            _mapRows.Add(go);
            if (counterScale) _mapScaled.Add(rt);
            return rt;
        }

        private void RebuildMapRows()
        {
            for (int i = 0; i < _mapRows.Count; i++)
            {
                if (_mapRows[i] == null) continue;
                if (Application.isPlaying) Destroy(_mapRows[i]);
                else DestroyImmediate(_mapRows[i]);
            }
            _mapRows.Clear();
            _mapScaled.Clear();
            _mapWaypointLabels.Clear();
            _mapRegionLabels.Clear();
            _mapPlayerHalo = null;

            var c = AAACombatController.Instance;
            if (c == null || c.Save == null) return;

            var waypoints = new List<SpiritWaypoint>(SpiritWaypoint.All);
            if (waypoints.Count == 0) waypoints.AddRange(Object.FindObjectsByType<SpiritWaypoint>(FindObjectsSortMode.None));
            waypoints.Sort((a, b) => string.CompareOrdinal(a.waypointId, b.waypointId));

            int unlockedCount = 0;
            for (int i = 0; i < waypoints.Count; i++)
                if (c.Save.unlockedWaypoints.Contains(waypoints[i].waypointId)) unlockedCount++;
            if (_mapHeaderProgress != null)
                _mapHeaderProgress.text = $"传送锚点  {unlockedCount} / {waypoints.Count}";

            Transform root = _mapContent != null ? _mapContent : _mapCanvasBox;
            if (root == null) return;

            // ---------- 1. 境域名 ----------
            _mapRegionLabels.Clear();
            for (int i = 0; i < MapRegions.Length; i++)
            {
                var r = MapRegions[i];
                var rt = CreateMapMarker(root, $"Region_{i}", MapWorldToContent(new Vector3(r.x, 0f, r.z)), 156f);
                var txt = CreateText(rt, r.label, r.size, FontStyle.Bold, new Color(0.97f, 0.95f, 0.88f, r.alpha), TextAnchor.MiddleCenter);
                SetRect(txt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                txt.lineSpacing = 1.05f;
                txt.raycastTarget = false;
                AddHudTextContrast(txt);
                _mapRegionLabels.Add((rt.gameObject, r.minZoom));
            }

            // ---------- 1b. 12座要塞阵地与野外营地标点（自动避让区名与锚点） ----------
            var allCamps = Object.FindObjectsByType<EnemyCampZone>(FindObjectsSortMode.None);
            for (int i = 0; i < allCamps.Length; i++)
            {
                var cp = allCamps[i];
                if (cp == null) continue;
                bool isStronghold = cp.name.Contains("Stronghold") || (cp.campId != null && cp.campId.Contains("stronghold"));
                bool isV37Camp = cp.name.StartsWith("BOTW_Camp_");
                if (!isStronghold && !isV37Camp) continue;

                Vector2 mapPos = MapWorldToContent(cp.transform.position);
                if (isStronghold) mapPos += new Vector2(18f, 16f);
                var fortRt = CreateMapMarker(root, isStronghold ? $"FortPin_{i}" : $"CampPin_{i}", mapPos, isStronghold ? 10f : 5.5f);
                fortRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
                var fortImg = fortRt.gameObject.AddComponent<Image>();
                fortImg.color = cp.isCleared
                    ? new Color(0.45f, 0.72f, 0.50f, 0.55f)
                    : (isStronghold ? new Color(0.94f, 0.32f, 0.24f, 0.90f) : new Color(0.95f, 0.62f, 0.28f, 0.72f));
                fortImg.raycastTarget = false;
            }

            // ---------- 2. 传送锚点 ----------
            Transform listParent = _mapListContent != null ? _mapListContent : _mapListBox;
            for (int i = 0; i < waypoints.Count; i++)
            {
                var wp = waypoints[i];
                if (wp == null) continue;
                bool unlocked = c.Save.unlockedWaypoints.Contains(wp.waypointId);
                float distM = Vector3.Distance(c.transform.position, wp.transform.position);
                Vector3 wpPos = wp.transform.position;

                var pinRt = CreateMapMarker(root, $"Pin_{wp.waypointId}", MapWorldToContent(wpPos), unlocked ? 18f : 11f);
                var pinImg = pinRt.gameObject.AddComponent<Image>();
                pinImg.sprite = unlocked ? _ringSprite : _circleSprite;
                pinImg.color = unlocked ? new Color(0.36f, 0.93f, 0.96f, 0.95f) : new Color(0.92f, 0.52f, 0.30f, 0.85f);
                pinImg.raycastTarget = true;

                var dotRt = CreateMapMarker(pinRt, "Dot", Vector2.zero, unlocked ? 7f : 6f, false);
                var dotImg = dotRt.gameObject.AddComponent<Image>();
                dotImg.sprite = _circleSprite;
                dotImg.color = unlocked ? new Color(0.06f, 0.30f, 0.34f, 1f) : new Color(0.55f, 0.18f, 0.10f, 1f);
                dotImg.raycastTarget = false;

                var btn = pinRt.gameObject.AddComponent<Button>();
                btn.targetGraphic = pinImg;
                btn.onClick.AddListener(() =>
                {
                    if (unlocked)
                    {
                        _mapView?.CenterOnNormalized(MapWorldNormalized(wpPos), 2.4f);
                        if (_mapConfirmCard != null)
                        {
                            _mapConfirmCard.SetActive(true);
                            if (_mapConfirmTitle != null) _mapConfirmTitle.text = $"{wp.waypointName}  ({Mathf.RoundToInt(distM)}m)";
                            _onMapConfirmTeleport = () => { c.FastTravel(wp); CloseAllModals(); };
                        }
                        else { c.FastTravel(wp); CloseAllModals(); }
                    }
                    else
                    {
                        if (_mapSelectedHint != null)
                            _mapSelectedHint.text = $"未解锁【{wp.waypointName}】{Mathf.RoundToInt(distM)}m · {wp.regionHint} — 靠近即可点亮！";
                        _mapView?.CenterOnNormalized(MapWorldNormalized(wpPos), 2.6f);
                    }
                });

                // 锚点名（放大后才显示）
                var nameRt = CreateMapMarker(pinRt, "Name", new Vector2(0f, -14f), 130f, false);
                var nameTxt = CreateText(nameRt, wp.waypointName, 10, FontStyle.Bold,
                    unlocked ? new Color(0.72f, 1f, 1f, 0.95f) : new Color(1f, 0.88f, 0.72f, 0.92f), TextAnchor.MiddleCenter);
                SetRect(nameTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
                nameTxt.raycastTarget = false;
                var nOl = nameTxt.gameObject.AddComponent<Outline>();
                nOl.effectColor = new Color(0f, 0f, 0f, 0.9f);
                nOl.effectDistance = new Vector2(1.1f, -1.1f);
                _mapWaypointLabels.Add(nameRt.gameObject);

                string status = unlocked ? "<color=#73D1AB>已解锁 · 可传送</color>" : $"<color=#DEC27D>{Mathf.RoundToInt(distM)}m</color>";
                string rowLbl = $"<b>{wp.waypointName}</b>\n{status}<size=10><color=#B4C2CC>   {GameCatalog.GetBiomeName(wp.biome).Split('·')[0].Trim()}</color></size>";
                var rowBtn = CreatePillButton(listParent, rowLbl,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(10f, -6f - i * 60f), new Vector2(304f, 54f),
                    unlocked ? new Color(0.16f, 0.22f, 0.18f, 0.90f) : CardSurface,
                    IvoryText, 12, () =>
                    {
                        if (unlocked)
                        {
                            _mapView?.CenterOnNormalized(MapWorldNormalized(wpPos), 2.4f);
                            if (_mapConfirmCard != null)
                            {
                                _mapConfirmCard.SetActive(true);
                                if (_mapConfirmTitle != null) _mapConfirmTitle.text = $"{wp.waypointName}  ({Mathf.RoundToInt(distM)}m)";
                                _onMapConfirmTeleport = () => { c.FastTravel(wp); CloseAllModals(); };
                            }
                            else { c.FastTravel(wp); CloseAllModals(); }
                        }
                        else
                        {
                            if (_mapSelectedHint != null)
                                _mapSelectedHint.text = $"未解锁【{wp.waypointName}】{Mathf.RoundToInt(distM)}m · {wp.regionHint} — 靠近即可点亮！";
                            _mapView?.CenterOnNormalized(MapWorldNormalized(wpPos), 2.6f);
                        }
                    });
                _mapRows.Add(rowBtn);
            }
            if (_mapListContent != null)
            {
                _mapListContent.sizeDelta = new Vector2(0f, waypoints.Count * 60f + 16f);
                _mapListContent.anchoredPosition = Vector2.zero;
            }

            // ---------- 3. 玩家标记 ----------
            Vector2 pPos = MapWorldToContent(c.transform.position);
            var haloRt = CreateMapMarker(root, "PlayerHalo", pPos, 42f);
            var haloImg = haloRt.gameObject.AddComponent<Image>();
            haloImg.sprite = _ringSprite;
            haloImg.color = new Color(0.98f, 0.84f, 0.42f, 0.32f);
            haloImg.raycastTarget = false;
            _mapPlayerHalo = haloRt;

            var playerRt = CreateMapMarker(root, "PlayerPin", pPos, 24f);
            var playerImg = playerRt.gameObject.AddComponent<Image>();
            playerImg.sprite = _minimapArrowSprite;
            playerImg.color = new Color(1f, 0.86f, 0.38f, 1f);
            playerImg.raycastTarget = false;
            _mapPlayerArrow = playerRt;
            playerRt.localRotation = Quaternion.Euler(0f, 0f, -c.transform.eulerAngles.y);

            // ---------- 4. 视图 ----------
            if (_mapView != null)
                _mapView.CenterOnNormalized(MapWorldNormalized(c.transform.position), 1f);
            ApplyMapMarkerScale();
        }

        private void OnMapViewChanged() => ApplyMapMarkerScale();

        private void ApplyMapMarkerScale()
        {
            float z = _mapView != null ? Mathf.Max(0.001f, _mapView.Zoom) : 1f;
            float inv = 1f / z;
            for (int i = 0; i < _mapScaled.Count; i++)
            {
                var rt = _mapScaled[i];
                if (rt == null) continue;
                rt.localScale = new Vector3(inv, inv, 1f);
            }
            bool showNames = z >= 1.75f;
            for (int i = 0; i < _mapWaypointLabels.Count; i++)
            {
                var go = _mapWaypointLabels[i];
                if (go != null && go.activeSelf != showNames) go.SetActive(showNames);
            }
            for (int i = 0; i < _mapRegionLabels.Count; i++)
            {
                var e = _mapRegionLabels[i];
                if (e.go == null) continue;
                bool vis = z >= e.minZoom;
                if (e.go.activeSelf != vis) e.go.SetActive(vis);
            }
            UpdateMapScaleBar();
        }

        private void UpdateMapScaleBar()
        {
            if (_mapScaleFill == null || _mapScaleText == null) return;
            float z = _mapView != null ? Mathf.Max(0.001f, _mapView.Zoom) : 1f;
            float mPerPx = MapWorldSpan / (MapContentSize * z);
            float[] nice = { 50f, 100f, 200f, 500f, 1000f, 2000f, 3000f, 5000f };
            float target = mPerPx * 130f;
            float pick = nice[0];
            for (int i = 0; i < nice.Length; i++) if (nice[i] <= target) pick = nice[i];
            float w = Mathf.Clamp(pick / mPerPx, 24f, 168f);
            _mapScaleFill.sizeDelta = new Vector2(w, 3f);
            _mapScaleText.text = pick >= 1000f ? $"{pick / 1000f:0.#} km" : $"{pick:0} m";
        }

        private void UpdateMapHover()
        {
            if (_mapView == null || _mapViewport == null) return;
            var cam = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_mapViewport, Input.mousePosition, cam, out Vector2 lp))
            {
                Vector2 local = (lp - _mapView.Pan) / _mapView.Zoom;
                float nx = local.x / MapContentSize + 0.5f;
                float ny = local.y / MapContentSize + 0.5f;
                if (nx >= 0f && nx <= 1f && ny >= 0f && ny <= 1f && _mapCoordText != null)
                {
                    float wx = nx * MapWorldSpan - MapWorldSpan * 0.5f;
                    float wz = ny * MapWorldSpan - MapWorldSpan * 0.5f;
                    string bn = GameCatalog.GetBiomeName(GameCatalog.GetBiome(new Vector3(wx, 0f, wz))).Split('·')[0].Trim();
                    _mapCoordText.text = $"X {wx:0}   Z {wz:0}   ·   {bn}";
                }
            }
            if (_mapPlayerHalo != null)
            {
                float inv = 1f / Mathf.Max(0.001f, _mapView.Zoom);
                float pulse = 1f + 0.16f * Mathf.Sin(Time.unscaledTime * 1.9f);
                _mapPlayerHalo.localScale = new Vector3(inv * pulse, inv * pulse, 1f);
            }
            if (_mapPlayerArrow != null)
            {
                var pl = AAACombatController.Instance;
                if (pl != null) _mapPlayerArrow.localRotation = Quaternion.Euler(0f, 0f, -pl.transform.eulerAngles.y);
            }
        }

        // ==================== DOWNED, ATTRIBUTE SYSTEM & BOSS INVITE ====================
        private void BuildDownedModal()
        {
            _downedModal = CreateBotwPanel(_canvas.transform, "DownedModal",
                new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(620f, 206f), new Color(0.14f, 0.045f, 0.07f, 0.94f));
            _downedText = CreateText(_downedModal.transform, "", 17, FontStyle.Bold, IvoryText, TextAnchor.MiddleCenter);
            SetRect(_downedText.rectTransform, new Vector2(0f, 0.42f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(-36f, -18f));
            _downedText.lineSpacing = 1.3f;

            var revBtn = CreatePillButton(_downedModal.transform, "✦ 灵力复苏自救",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-138f, 22f), new Vector2(270f, 48f),
                new Color(0.10f, 0.38f, 0.36f, 0.96f), SheikahCyan, 15, () => AAACombatController.Instance?.TrySelfReviveWithSpiritOrStones());
            _downedReviveBtnText = revBtn.GetComponentInChildren<Text>();

            CreatePillButton(_downedModal.transform, "◈ 立即回石碑复活",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(146f, 22f), new Vector2(236f, 48f),
                CardSurface, SheikahGold, 15, () => AAACombatController.Instance?.ForceRespawnAtWaypointNow());

            _downedModal.SetActive(false);
        }

        private void BuildAttributeModal()
        {
            _attrModal = CreateBotwPanel(_canvas.transform, "OfficialAttributeModal",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1180f, 710f), ObsidianDeep);

            var title = CreateText(_attrModal.transform, "❖  众生灵质属性  ·  SPIRITUAL SPACE & ATTRIBUTES", 23, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0.6f, 1f), new Vector2(0f, 1f), new Vector2(24f, -16f), new Vector2(0f, 34f));

            _attrPointsBadge = CreateText(_attrModal.transform, "自由属性点：3", 16, FontStyle.Bold, WildEmerald, TextAnchor.MiddleRight);
            SetRect(_attrPointsBadge.rectTransform, new Vector2(0.45f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-264f, -18f), new Vector2(0f, 30f));

            CreatePillButton(_attrModal.transform, "↺ 免费洗点", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-144f, -16f), new Vector2(112f, 34f), CardSurface, SheikahCyan, 13,
                () => { AAACombatController.Instance?.ResetAttributePoints(); RefreshAttributeModal(); });

            CreatePillButton(_attrModal.transform, "关闭 (P/ESC)", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-22f, -16f), new Vector2(114f, 34f), CardSurface, IvoryText, 13, CloseAllModals);

            // LEFT COLUMN: Race Identity + Spiritual Space Realm & Dual Space + Innate Affinity
            var leftCard = CreateBotwPanel(_attrModal.transform, "LeftCol", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(22f, -26f), new Vector2(354f, -86f), new Color(0.055f, 0.072f, 0.10f, 0.92f));

            var raceHdr = CreateText(leftCard.transform, "1. 行者身份（原著设定：人类主角）", 14, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(raceHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(14f, -10f), new Vector2(-24f, 22f));
            var humanBadge = CreatePillButton(leftCard.transform, "人类行者 · 众生之门唯一大服（不可切换种族）",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(14f, -38f), new Vector2(326f, 36f),
                CardSelected, SheikahCyan, 12, null);
            _attrRaceImgs[0] = humanBadge.GetComponent<Image>();
            _attrRaceDesc = CreateText(leftCard.transform, "", 11, FontStyle.Normal, MutedText, TextAnchor.UpperLeft);
            _attrRaceDesc.lineSpacing = 1.25f;
            SetRect(_attrRaceDesc.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(14f, -84f), new Vector2(-24f, 76f));

            var realmHdr = CreateText(leftCard.transform, "2. 灵质空间境界与双灵质觉醒", 14, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(realmHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(14f, -172f), new Vector2(-24f, 22f));
            _attrRealmTitle = CreateText(leftCard.transform, "凡境·篮球级", 16, FontStyle.Bold, SheikahCyan, TextAnchor.MiddleLeft);
            SetRect(_attrRealmTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(14f, -196f), new Vector2(-24f, 24f));
            _attrRealmDesc = CreateText(leftCard.transform, "", 11, FontStyle.Normal, IvoryText, TextAnchor.UpperLeft);
            _attrRealmDesc.lineSpacing = 1.25f;
            SetRect(_attrRealmDesc.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(14f, -222f), new Vector2(-24f, 44f));

            var dualBtn = CreatePillButton(leftCard.transform, "🌌 觉醒【双灵质空间】",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(14f, -270f), new Vector2(326f, 36f),
                new Color(0.10f, 0.28f, 0.34f, 0.94f), SheikahCyan, 13,
                () => { AAACombatController.Instance?.TryAwakenDualSpiritSpace(); RefreshAttributeModal(); });
            _attrDualBtnImg = dualBtn.GetComponent<Image>();
            _attrDualBtnTxt = dualBtn.GetComponentInChildren<Text>();

            _attrDualSubBtnObj = CreatePillButton(leftCard.transform, "◈ 副灵质五行：火",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(14f, -312f), new Vector2(326f, 32f),
                CardSurface, SheikahGold, 12,
                () => { AAACombatController.Instance?.CycleDualYulingElement(); RefreshAttributeModal(); });
            _attrDualSubTxt = _attrDualSubBtnObj.GetComponentInChildren<Text>();

            var innHdr = CreateText(leftCard.transform, "3. 先天灵质共鸣 (+20%伤 / -20%耗灵)", 14, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(innHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(14f, -356f), new Vector2(-24f, 22f));
            _attrInnateDesc = CreateText(leftCard.transform, "", 11, FontStyle.Normal, MutedText, TextAnchor.MiddleLeft);
            SetRect(_attrInnateDesc.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(14f, -378f), new Vector2(-24f, 22f));

            string[] sysShort = { "空间", "御灵", "生灵", "锁御", "造物", "心灵" };
            for (int i = 0; i < 6; i++)
            {
                ElementClassId cid = (ElementClassId)i;
                var sb = CreatePillButton(leftCard.transform, sysShort[i],
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(14f + (i % 3) * 110f, -406f - (i / 3) * 38f), new Vector2(104f, 32f),
                    CardSurface, IvoryText, 12, () =>
                    {
                        var c = AAACombatController.Instance;
                        if (c != null && c.Save != null) c.SetInnateAffinity(cid, c.Save.innateYuling);
                        RefreshAttributeModal();
                    });
                _attrInnateSysImgs[i] = sb.GetComponent<Image>();
            }
            string[] wxChars = { "金", "木", "冰", "火", "土" };
            for (int w = 0; w < 5; w++)
            {
                YulingSubElement sub = (YulingSubElement)w;
                var wb = CreatePillButton(leftCard.transform, wxChars[w],
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(14f + w * 66f, -488f), new Vector2(60f, 32f),
                    CardSurface, GameCatalog.GetYulingSubColor(sub), 13, () =>
                    {
                        var c = AAACombatController.Instance;
                        if (c != null && c.Save != null) c.SetInnateAffinity(c.Save.innateSystem, sub);
                        RefreshAttributeModal();
                    });
                _attrInnateSubImgs[w] = wb.GetComponent<Image>();
            }
            var canonNote = CreateText(leftCard.transform, "注：《众生之门》占领势力领地内享 4×灵质/2.5×攻击/50%减伤！", 11, FontStyle.Normal, WildEmerald, TextAnchor.LowerLeft);
            SetRect(canonNote.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(14f, 12f), new Vector2(-24f, 30f));

            // CENTER COLUMN: Six Core Attributes Allocation + Derived Combat Stats
            var midCard = CreateBotwPanel(_attrModal.transform, "MidCol", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(390f, -26f), new Vector2(394f, -86f), new Color(0.055f, 0.072f, 0.10f, 0.92f));

            var statHdr = CreateText(midCard.transform, "4. 六维修炼属性分配（升级获 +3 点）", 15, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(statHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(14f, -10f), new Vector2(-24f, 24f));

            for (int s = 0; s < 6; s++)
            {
                int idx = s;
                var row = CreateBotwPanel(midCard.transform, $"StatRow_{s}",
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                    new Vector2(14f, -42f - s * 56f), new Vector2(-28f, 48f), CardSurface);
                var stTxt = CreateText(row.transform, "", 13, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
                stTxt.supportRichText = true;
                SetRect(stTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(-78f, -6f));
                _attrStatTexts[s] = stTxt;

                var plusBtn = CreatePillButton(row.transform, "+1",
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-8f, 0f), new Vector2(54f, 34f),
                    new Color(0.74f, 0.56f, 0.18f, 0.96f), new Color(0.05f, 0.04f, 0.02f), 15,
                    () => { AAACombatController.Instance?.AllocateAttributePoint(idx); RefreshAttributeModal(); });
                _attrPlusBtns[s] = plusBtn;
            }

            var derBox = CreateBotwPanel(midCard.transform, "DerivedStatsBox",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(-28f, 214f), new Color(0.038f, 0.050f, 0.072f, 0.94f));
            var derHdr = CreateText(derBox.transform, "◈ 衍生实战能力总览", 14, FontStyle.Bold, SheikahCyan, TextAnchor.MiddleLeft);
            SetRect(derHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(12f, -8f), new Vector2(-20f, 22f));
            _attrDerivedLeft = CreateText(derBox.transform, "", 12, FontStyle.Normal, IvoryText, TextAnchor.UpperLeft);
            _attrDerivedLeft.supportRichText = true; _attrDerivedLeft.lineSpacing = 1.32f;
            SetRect(_attrDerivedLeft.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(12f, -34f), new Vector2(-12f, -42f));
            _attrDerivedRight = CreateText(derBox.transform, "", 12, FontStyle.Normal, IvoryText, TextAnchor.UpperLeft);
            _attrDerivedRight.supportRichText = true; _attrDerivedRight.lineSpacing = 1.32f;
            SetRect(_attrDerivedRight.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(6f, -34f), new Vector2(-14f, -42f));

            // RIGHT COLUMN: Official Six-System Mastery & Representatives + Five-Element Counter Chart
            var rightCard = CreateBotwPanel(_attrModal.transform, "RightCol", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(798f, -26f), new Vector2(358f, -86f), new Color(0.055f, 0.072f, 0.10f, 0.92f));

            var sysHdr = CreateText(rightCard.transform, "5. 六大灵质系别熟练度（点击切换）", 14, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(sysHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(14f, -10f), new Vector2(-24f, 22f));

            for (int c = 0; c < 6; c++)
            {
                ElementClassId cls = (ElementClassId)c;
                var sc = CreateBotwPanel(rightCard.transform, $"SysMastery_{c}",
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                    new Vector2(14f, -38f - c * 62f), new Vector2(-28f, 56f), CardSurface);
                var b = sc.AddComponent<Button>();
                b.targetGraphic = sc.GetComponent<Image>();
                b.onClick.AddListener(() => { AAACombatController.Instance?.SwitchElement(cls); RefreshAttributeModal(); });
                _attrSysCardImgs[c] = sc.GetComponent<Image>();
                var st = CreateText(sc.transform, "", 11, FontStyle.Normal, IvoryText, TextAnchor.MiddleLeft);
                st.supportRichText = true; st.lineSpacing = 1.2f;
                st.resizeTextForBestFit = true; st.resizeTextMinSize = 9; st.resizeTextMaxSize = 11;   // 放不下时缩字，不截行
                SetRect(st.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-18f, -6f));
                _attrSysCardTexts[c] = st;
            }

            var chartBox = CreateBotwPanel(rightCard.transform, "CounterMatrixBox",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 14f), new Vector2(-28f, 184f), new Color(0.038f, 0.050f, 0.072f, 0.94f));
            var chartHdr = CreateText(chartBox.transform, "⚡ 原著五行相克与六系制衡表", 13, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(chartHdr.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(12f, -8f), new Vector2(-20f, 20f));
            var chartTxt = CreateText(chartBox.transform,
                "• <color=#FF9240>焚焰火</color> 克 <color=#6AE8FF>冰系(1.45×)</color> / <color=#FFD25A>金系(1.40×)</color>\n" +
                "• <color=#FFD25A>御灵金</color> 克 <color=#56E878>木系(1.40×)</color>   • <color=#56E878>木系</color> 克 <color=#DDA658>土系(1.40×)</color>\n" +
                "• <color=#DDA658>厚土系</color> 克 <color=#6AE8FF>冰系(1.35×)</color>   • <color=#6AE8FF>极寒冰</color> 克 <color=#FF9240>火系(1.40×)</color>\n" +
                "• <color=#4CE0FF>空间系</color>：无视五行抗性，恒定 1.18× 真实穿刺\n" +
                "• <color=#BC82FF>锁御系</color>：压制御灵/空间(1.30×) · <color=#56E898>生灵系</color>：威压妖兽(1.25×)\n" +
                "• <color=#F676D8>心灵系</color>：震慑人类强者(1.30×) · <color=#FFB240>造物系</color>：破阵(1.22×)",
                11, FontStyle.Normal, IvoryText, TextAnchor.UpperLeft);
            chartTxt.supportRichText = true; chartTxt.lineSpacing = 1.28f;
            SetRect(chartTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(12f, -32f), new Vector2(-22f, -38f));

            _attrModal.SetActive(false);
        }

        public void ToggleAttributeModal()
        {
            var c = AAACombatController.Instance;
            if (c == null || !c.hasEnteredWorld) return;
            bool next = !_attrModalOpen;
            CloseAllModals();
            _attrModalOpen = next;
            if (_attrModalOpen)
            {
                RefreshAttributeModal();
                _attrModal.SetActive(true);
                c.SetCursorLocked(false);
                AAAAudioEngine.Instance?.PlayChime();
            }
        }

        private void RefreshAttributeModal()
        {
            var c = AAACombatController.Instance;
            if (c == null || c.Save == null || _attrModal == null) return;
            var s = c.Save;

            if (_attrPointsBadge != null)
            {
                _attrPointsBadge.text = s.freeAttrPoints > 0 ? $"✦ 自由属性点：{s.freeAttrPoints}" : "自由属性点：0 (升级+3)";
                _attrPointsBadge.color = s.freeAttrPoints > 0 ? WildEmerald : MutedText;
            }

            if (_attrRaceImgs[0] != null) _attrRaceImgs[0].color = CardSelected;
            var raceDef = GameCatalog.GetRaceDef(RaceId.Human);
            if (_attrRaceDesc != null)
                _attrRaceDesc.text = $"{raceDef.repLore}\n{raceDef.summary}";

            var realm = GameCatalog.GetSpiritRealm(s);
            if (_attrRealmTitle != null)
                _attrRealmTitle.text = $"{realm.realmName}{(s.hasDualSpiritSpace ? "  ★双灵质空间" : "")}";
            if (_attrRealmDesc != null)
                _attrRealmDesc.text = $"{realm.scaleDesc}\n境界灵力+{realm.bonusSpirit:F0}  ·  灵术增幅+{Mathf.RoundToInt(realm.skillBonus * 100f)}%";

            if (_attrDualBtnTxt != null)
            {
                _attrDualBtnTxt.text = s.hasDualSpiritSpace
                    ? "★ 已觉醒【双灵质空间】(+45灵力 / +12%灵术)"
                    : "🌌 觉醒【双灵质空间】(需Lv.3或120灵石)";
                if (_attrDualBtnImg != null)
                    _attrDualBtnImg.color = s.hasDualSpiritSpace ? CardSelected : new Color(0.10f, 0.28f, 0.34f, 0.94f);
            }
            if (_attrDualSubBtnObj != null) _attrDualSubBtnObj.SetActive(s.hasDualSpiritSpace);
            if (_attrDualSubTxt != null) _attrDualSubTxt.text = $"◈ 副灵质五行：{GameCatalog.GetYulingSubName(s.dualYuling)}（点击流转）";

            for (int i = 0; i < 6; i++)
                if (_attrInnateSysImgs[i] != null) _attrInnateSysImgs[i].color = (int)s.innateSystem == i ? CardSelected : CardSurface;
            for (int w = 0; w < 5; w++)
                if (_attrInnateSubImgs[w] != null) _attrInnateSubImgs[w].color = (int)s.innateYuling == w ? new Color(0.24f, 0.36f, 0.28f, 0.96f) : CardSurface;
            if (_attrInnateDesc != null)
            {
                string innStr = s.innateSystem == ElementClassId.Yuling
                    ? $"当前先天共鸣：御灵·{GameCatalog.GetYulingSubName(s.innateYuling)}"
                    : $"当前先天共鸣：{GameCatalog.GetClassName(s.innateSystem)}";
                _attrInnateDesc.text = innStr + "（切换时直接生效）";
            }

            int[] vals = { s.statVitality, s.statMight, s.statSpirit, s.statAgility, s.statPerception, s.statTenacity };
            string[] names = { "体魄 Vitality", "武技 Might", "灵力 Spirit", "身法 Agility", "洞察 Perception", "韧性 Tenacity" };
            string[] effs =
            {
                $"生命+{s.statVitality * 22} · 物抗+{s.statVitality * 1.2f:F1}%",
                $"斩击基础攻击力 +{s.statMight * 4}",
                $"灵力+{s.statSpirit * 18} · 灵术+{s.statSpirit * 2.5f:F1}%",
                $"移速+{s.statAgility * 2.2f:F1}% · 耐力+{s.statAgility * 6}",
                $"暴击+{s.statPerception * 1.8f:F1}% · 爆伤+{s.statPerception * 4}%",
                $"全伤额外减免 +{s.statTenacity * 2.0f:F1}%"
            };
            for (int i = 0; i < 6; i++)
            {
                if (_attrStatTexts[i] != null)
                    _attrStatTexts[i].text = $"<b>{names[i]}</b>   <color=#F5D47F>{vals[i]} 点</color>\n<size=11><color=#B5C2CC>{effs[i]}</color></size>";
                if (_attrPlusBtns[i] != null) _attrPlusBtns[i].SetActive(s.freeAttrPoints > 0);
            }

            if (_attrDerivedLeft != null && _attrDerivedRight != null)
            {
                float skillPct = GameCatalog.GetDerivedSkillPowerMult(s, s.elementClass, s.yulingElement) * 100f;
                _attrDerivedLeft.text =
                    $"生命上限：<color=#FF6B78>{Mathf.RoundToInt(GameCatalog.GetDerivedMaxHp(s))}</color>\n" +
                    $"灵力上限：<color=#4CE0FF>{Mathf.RoundToInt(GameCatalog.GetDerivedMaxSpirit(s))}</color>\n" +
                    $"回灵速率：<color=#4CE0FF>{GameCatalog.GetDerivedSpiritRegen(s):F1}/s</color>\n" +
                    $"斩击基攻：<color=#FFD25A>{Mathf.RoundToInt(GameCatalog.GetDerivedAttack(s))}</color>\n" +
                    $"耐力上限：<color=#56E898>{Mathf.RoundToInt(GameCatalog.GetDerivedMaxStamina(s))}</color>";

                _attrDerivedRight.text =
                    $"灵术倍率：<color=#4CE0FF>{skillPct:F0}%</color>\n" +
                    $"暴击几率：<color=#FFD25A>{GameCatalog.GetDerivedCritChance(s) * 100f:F1}%</color>\n" +
                    $"暴击伤害：<color=#FFD25A>{GameCatalog.GetDerivedCritDamageMult(s) * 100f:F0}%</color>\n" +
                    $"综合减伤：<color=#56E898>{GameCatalog.GetDerivedDamageReduction(s) * 100f:F1}%</color>\n" +
                    $"移速/领地：<color=#56E898>{GameCatalog.GetDerivedMoveSpeedMult(s) * 100f:F0}%</color> / {(c.IsInOwnedTerritory ? "<color=#FFD25A>4×灵质·2.5×攻·50%减伤</color>" : "1.00×")}";
            }

            for (int i = 0; i < 6; i++)
            {
                ElementClassId cid = (ElementClassId)i;
                var def = GameCatalog.GetSystemDef(cid);
                bool active = s.elementClass == cid;
                int mastery = GameCatalog.GetSystemMasteryLevel(s, cid);
                if (_attrSysCardImgs[i] != null) _attrSysCardImgs[i].color = active ? CardSelected : CardSurface;
                if (_attrSysCardTexts[i] != null)
                {
                    string actTag = active ? " <color=#66FFBB>[当前]</color>" : "";
                    string innTag = s.innateSystem == cid ? " <color=#F5D47F>[先天]</color>" : "";
                    _attrSysCardTexts[i].text =
                        $"<b>{def.name} Lv.{mastery}</b>{actTag}{innTag} · {def.branchTag}\n<color=#AEB9C4>{GameCatalog.GetCanonicalReps(cid)}</color>";
                }
            }
        }

        private void BuildBossInviteBanner()
        {
            _bossInviteBanner = CreateBotwPanel(_canvas.transform, "BossInviteBanner",
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -124f), new Vector2(680f, 54f), new Color(0.20f, 0.06f, 0.09f, 0.92f));
            _bossInviteText = CreateText(_bossInviteBanner.transform, "", 15, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(_bossInviteText.rectTransform, new Vector2(0f, 0f), new Vector2(0.72f, 1f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), Vector2.zero);
            CreatePillButton(_bossInviteBanner.transform, "Y 接受", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-96f, 0f), new Vector2(76f, 34f), WildEmerald, new Color(0.04f, 0.08f, 0.06f), 14, () => AAACombatController.Instance?.AcceptBossPossession());
            CreatePillButton(_bossInviteBanner.transform, "N 忽略", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-12f, 0f), new Vector2(76f, 34f), CardSurface, IvoryText, 14, () => AAACombatController.Instance?.DeclineBossPossession());
            _bossInviteBanner.SetActive(false);
        }

        // ==================== [F1 / ~] DEVELOPER MODE CONTROL PANEL ====================
        private void BuildDevPanelModal()
        {
            _devModal = CreateBotwPanel(_canvas.transform, "BOTW_DeveloperModePanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1120f, 680f), ObsidianDeep);

            var title = CreateText(_devModal.transform, "❖  众生之门 · 开发者控制台  ·  DEVELOPER MODE", 24, FontStyle.Bold, SheikahCyan, TextAnchor.MiddleLeft);
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0.75f, 1f), new Vector2(0f, 1f), new Vector2(28f, -16f), new Vector2(0f, 36f));

            CreatePillButton(_devModal.transform, "关闭 (F1 / ESC)", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -16f), new Vector2(138f, 36f), CardSurface, IvoryText, 14, CloseAllModals);

            // Live Telemetry Banner
            var telBox = CreateSolidPanel(_devModal.transform, "DevTelemetry",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -62f), new Vector2(-56f, 34f), new Color(0.04f, 0.08f, 0.12f, 0.94f));
            _devTelemetryText = CreateText(telBox.transform, "◈ 坐标 (0, 12, 16)  ·  区域：众生之门  ·  飞行：关  ·  活跃敌人：0  ·  60 FPS", 14, FontStyle.Bold, SheikahGold, TextAnchor.MiddleCenter);
            SetRect(_devTelemetryText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // Section 1: Flight & Core Dev Cheats
            var s1 = CreateText(_devModal.transform, "◆ 飞行与核心调试开关", 15, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(s1.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(28f, -104f), new Vector2(-56f, 22f));

            var bFly = CreatePillButton(_devModal.transform, "▲ 自由飞行: 关 (F2)", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -132f), new Vector2(256f, 44f), CardSurface, IvoryText, 15, () => { AAACombatController.Instance?.ToggleDevFlight(); RefreshDevPanelUI(); });
            _devFlightBtnImg = bFly.GetComponent<Image>(); _devFlightBtnTxt = bFly.GetComponentInChildren<Text>();

            var bClip = CreatePillButton(_devModal.transform, "◈ 穿墙 NoClip: 关 (F3)", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(296f, -132f), new Vector2(256f, 44f), CardSurface, IvoryText, 15, () => { AAACombatController.Instance?.ToggleDevNoClip(); RefreshDevPanelUI(); });
            _devNoClipBtnImg = bClip.GetComponent<Image>(); _devNoClipBtnTxt = bClip.GetComponentInChildren<Text>();

            var bGod = CreatePillButton(_devModal.transform, "❖ 无敌模式: 关 (F4)", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(564f, -132f), new Vector2(256f, 44f), CardSurface, IvoryText, 15, () => { AAACombatController.Instance?.ToggleDevGodMode(); RefreshDevPanelUI(); });
            _devGodBtnImg = bGod.GetComponent<Image>(); _devGodBtnTxt = bGod.GetComponentInChildren<Text>();

            var bOhk = CreatePillButton(_devModal.transform, "✦ 一击必杀: 关", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(832f, -132f), new Vector2(260f, 44f), CardSurface, IvoryText, 15, () => { AAACombatController.Instance?.ToggleDevOneHitKill(); RefreshDevPanelUI(); });
            _devOhkBtnImg = bOhk.GetComponent<Image>(); _devOhkBtnTxt = bOhk.GetComponentInChildren<Text>();

            // Flight Speed Tier Row
            var spdLbl = CreateText(_devModal.transform, "▸ 飞行速度档位 (F5 / Shift×2.4):", 14, FontStyle.Bold, MutedText, TextAnchor.MiddleLeft);
            SetRect(spdLbl.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -188f), new Vector2(264f, 36f));
            for (int i = 0; i < 4; i++)
            {
                int tier = i;
                var sb = CreatePillButton(_devModal.transform, AAACombatController.DevFlightSpeedNames[i],
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(298f + i * 200f, -188f), new Vector2(190f, 36f), CardSurface, IvoryText, 14,
                    () => { AAACombatController.Instance?.SetDevFlightSpeedTier(tier); RefreshDevPanelUI(); });
                _devSpeedImgs[i] = sb.GetComponent<Image>();
                _devSpeedTxts[i] = sb.GetComponentInChildren<Text>();
            }

            // Section 2: Instant Resources, Gear & Progress
            var s2 = CreateText(_devModal.transform, "◆ 物资、神兵与进度一键测试", 15, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(s2.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(28f, -236f), new Vector2(-56f, 22f));

            CreatePillButton(_devModal.transform, "◈ +5000金币与灵石", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -264f), new Vector2(204f, 40f), new Color(0.24f, 0.20f, 0.10f, 0.94f), SheikahGold, 14, () => { AAACombatController.Instance?.DevGrantResources(); RefreshDevPanelUI(); });
            CreatePillButton(_devModal.transform, "✦ 全食材/柴薪+20", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(243f, -264f), new Vector2(204f, 40f), new Color(0.12f, 0.24f, 0.16f, 0.94f), WildEmerald, 14, () => { AAACombatController.Instance?.DevGrantAllBagItems(); RefreshDevPanelUI(); });
            CreatePillButton(_devModal.transform, "⚔ 全武器护甲+10", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(458f, -264f), new Vector2(204f, 40f), CardSurface, IvoryText, 14, () => { AAACombatController.Instance?.DevUnlockAllGear(); RefreshDevPanelUI(); });
            CreatePillButton(_devModal.transform, "▲ 角色直升 5 级", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(673f, -264f), new Vector2(204f, 40f), CardSurface, IvoryText, 14, () => { AAACombatController.Instance?.DevLevelUp(5); RefreshDevPanelUI(); });
            CreatePillButton(_devModal.transform, "◆ 解锁全部40锚点", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(888f, -264f), new Vector2(204f, 40f), new Color(0.10f, 0.22f, 0.28f, 0.94f), SheikahCyan, 14, () => { AAACombatController.Instance?.DevUnlockAllWaypoints(); RefreshDevPanelUI(); });

            // Section 3: Atmosphere, Time & Combat Debug
            var s3 = CreateText(_devModal.transform, "☀ 天色时间与场景工具", 15, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(s3.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(28f, -316f), new Vector2(-56f, 22f));

            CreatePillButton(_devModal.transform, "☀ 晨曦 07:30", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -344f), new Vector2(148f, 38f), CardSurface, IvoryText, 13, () => { DynamicAtmosphereSystem.Instance?.SetTimeOfDay(7.5f); RefreshDevPanelUI(); });
            CreatePillButton(_devModal.transform, "☀ 晴昼 13:00", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(184f, -344f), new Vector2(148f, 38f), CardSurface, IvoryText, 13, () => { DynamicAtmosphereSystem.Instance?.SetTimeOfDay(13.0f); RefreshDevPanelUI(); });
            CreatePillButton(_devModal.transform, "✦ 暮金 17:45", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(340f, -344f), new Vector2(148f, 38f), CardSurface, IvoryText, 13, () => { DynamicAtmosphereSystem.Instance?.SetTimeOfDay(17.75f); RefreshDevPanelUI(); });
            CreatePillButton(_devModal.transform, "☾ 星夜 22:30", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(496f, -344f), new Vector2(148f, 38f), CardSurface, IvoryText, 13, () => { DynamicAtmosphereSystem.Instance?.SetTimeOfDay(22.5f); RefreshDevPanelUI(); });

            var bFrz = CreatePillButton(_devModal.transform, "■ 冻结时间: 关", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(656f, -344f), new Vector2(142f, 38f), CardSurface, IvoryText, 13, () =>
                {
                    if (DynamicAtmosphereSystem.Instance != null) DynamicAtmosphereSystem.Instance.freezeTime = !DynamicAtmosphereSystem.Instance.freezeTime;
                    RefreshDevPanelUI();
                });
            _devFreezeBtnImg = bFrz.GetComponent<Image>(); _devFreezeBtnTxt = bFrz.GetComponentInChildren<Text>();

            CreatePillButton(_devModal.transform, "⚔ 清除周围敌人", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(806f, -344f), new Vector2(140f, 38f), new Color(0.32f, 0.11f, 0.14f, 0.94f), IvoryText, 13, () => { AAACombatController.Instance?.DevClearNearbyEnemies(65f); RefreshDevPanelUI(); });
            CreatePillButton(_devModal.transform, "◈ 纯净画面(F9)", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(954f, -344f), new Vector2(138f, 38f), CardSurface, SheikahCyan, 13, () => { TogglePhotoHudHidden(); CloseAllModals(); });

            // Section 4: Instant 12-Spot World Teleport Grid
            var s4 = CreateText(_devModal.transform, "▸ 全境 12 处一键直飞传送（开启飞行时将直接空降悬停）", 15, FontStyle.Bold, SheikahGold, TextAnchor.MiddleLeft);
            SetRect(s4.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(28f, -396f), new Vector2(-56f, 22f));

            var teleports = new (string label, float x, float z, float? y, bool autoFly, bool spawnPot)[]
            {
                ("◆ 众生之门正门",        0f,    16f, null, false, false),
                ("◆ 蓝溪望湖灯塔",      -82f,   255f, null, false, false),
                ("◆ 风鸣悬空古桥",      310f,  -310f, null, false, false),
                ("◈ 北境镜海古塔",        0f,  1066f, null, false, false),
                ("⚔ 东境龙脊剑阁",     1134f,    60f, null, false, false),
                ("❄ 南境冰冠圣殿",     -226f, -1096f, null, false, false),
                ("✦ 极北摘星天阁",       16f,  2652f, null, false, false),
                ("⚔ 东极万剑青霄阁",   2648f,   120f, null, false, false),
                ("❄ 南极冰渊王座堡",   -256f, -2632f, null, false, false),
                ("◈ 西极焚星金字塔",  -2628f,   140f, null, false, false),
                ("▲ 高空 480m 鸟瞰",      0f,   180f, 480f, true,  false),
                ("❖ 就地免费搭烹饪锅",    0f,     0f, null, false, true),
            };
            for (int i = 0; i < teleports.Length; i++)
            {
                var tp = teleports[i];
                int col = i % 4;
                int row = i / 4;
                Color btnCol = tp.autoFly ? new Color(0.10f, 0.24f, 0.34f, 0.94f)
                             : tp.spawnPot ? new Color(0.32f, 0.18f, 0.08f, 0.94f) : CardSurface;
                CreatePillButton(_devModal.transform, tp.label, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(28f + col * 268f, -424f - row * 48f), new Vector2(258f, 40f), btnCol, IvoryText, 14, () =>
                    {
                        var ctrl = AAACombatController.Instance;
                        if (ctrl == null) return;
                        if (tp.spawnPot) ctrl.DevSpawnFreeCampfirePot();
                        else ctrl.DevTeleportTo(tp.label, tp.x, tp.z, tp.y, tp.autoFly);
                        CloseAllModals();
                    });
            }

            // Bottom Hotkey Reference Bar
            var tipBox = CreateSolidPanel(_devModal.transform, "DevHotkeyTip",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 16f), new Vector2(-56f, 48f), new Color(0.04f, 0.06f, 0.09f, 0.90f));
            var tipTxt = CreateText(tipBox.transform, "快捷键：[F1 / ~] 开发者面板  ·  [F2 / 双击Space] 开关自由飞行  ·  飞行控制：WASD移动 / Space上升 / Ctrl或Z下降 / Shift极速  ·  [F3] 穿墙  ·  [F4] 无敌  ·  [F5] 变速  ·  [F9] 隐/显HUD", 13, FontStyle.Normal, MutedText, TextAnchor.MiddleCenter);
            SetRect(tipTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20f, 0f));

            _devModal.SetActive(false);
        }

        public void ToggleDevPanel()
        {
            var c = AAACombatController.Instance;
            if (c == null || !c.hasEnteredWorld) return;
            c.devModeEnabled = true;
            bool next = !_devModalOpen;
            CloseAllModals();
            _devModalOpen = next;
            if (_devModalOpen)
            {
                RefreshDevPanelUI();
                _devModal.SetActive(true);
                c.SetCursorLocked(false);
                AAAAudioEngine.Instance?.PlayChime();
            }
        }

        public void TogglePhotoHudHidden()
        {
            _hudHiddenForPhoto = !_hudHiddenForPhoto;
            if (_hudRoot != null) _hudRoot.SetActive(!_hudHiddenForPhoto);
            if (!_hudHiddenForPhoto) PushNotification("◈ 已恢复 HUD 显示（按 F9 可随时隐藏界面纯享风景）");
        }

        private void RefreshDevPanelUI()
        {
            var c = AAACombatController.Instance;
            if (c == null || _devModal == null) return;

            Vector3 p = c.transform.position;
            int aliveEnemies = 0;
            for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                if (AAAEnemyAgent.AllAgents[i] != null && !AAAEnemyAgent.AllAgents[i].isDead && AAAEnemyAgent.AllAgents[i].faction != "player") aliveEnemies++;
            string timeLbl = DynamicAtmosphereSystem.Instance != null ? DynamicAtmosphereSystem.Instance.GetTimeLabel() : "晴昼";
            int fps = PerformanceQualityDirector.Instance != null ? Mathf.RoundToInt(PerformanceQualityDirector.Instance.CurrentFps) : 60;
            _devTelemetryText.text = $"◈ 坐标 ({p.x:F0}, {p.y:F1}, {p.z:F0})  ·  {GameCatalog.GetBiomeName(GameCatalog.GetBiome(p))}  ·  飞行:{(c.isDevFlying ? "开" : "关")}  ·  敌人:{aliveEnemies}  ·  {timeLbl}  ·  {fps} FPS";

            Color onCyan = new Color(0.14f, 0.54f, 0.68f, 0.96f);
            Color onGreen = new Color(0.16f, 0.52f, 0.34f, 0.96f);
            Color onGold = new Color(0.68f, 0.48f, 0.14f, 0.96f);
            Color onRed = new Color(0.64f, 0.18f, 0.22f, 0.96f);

            _devFlightBtnImg.color = c.isDevFlying ? onCyan : CardSurface;
            _devFlightBtnTxt.text = c.isDevFlying ? "▲ 自由飞行: 开 (F2)" : "▲ 自由飞行: 关 (F2)";
            _devNoClipBtnImg.color = c.devNoClip ? onGold : CardSurface;
            _devNoClipBtnTxt.text = c.devNoClip ? "◈ 穿墙 NoClip: 开 (F3)" : "◈ 穿墙 NoClip: 关 (F3)";
            _devGodBtnImg.color = c.devGodMode ? onGreen : CardSurface;
            _devGodBtnTxt.text = c.devGodMode ? "❖ 无敌模式: 开 (F4)" : "❖ 无敌模式: 关 (F4)";
            _devOhkBtnImg.color = c.devOneHitKill ? onRed : CardSurface;
            _devOhkBtnTxt.text = c.devOneHitKill ? "⚔ 一击必杀: 开" : "⚔ 一击必杀: 关";

            bool frz = DynamicAtmosphereSystem.Instance != null && DynamicAtmosphereSystem.Instance.freezeTime;
            _devFreezeBtnImg.color = frz ? onGold : CardSurface;
            _devFreezeBtnTxt.text = frz ? "■ 冻结时间: 开" : "■ 冻结时间: 关";

            for (int i = 0; i < 4; i++)
            {
                bool active = c.devFlightSpeedIndex == i;
                _devSpeedImgs[i].color = active ? onCyan : CardSurface;
                _devSpeedTxts[i].color = active ? Color.white : MutedText;
            }
        }

        // ==================== PUBLIC CONTROLS & MODALS ====================
        public void CloseAllModals()
        {
            _bagOpen = false;
            _cookingOpen = false;
            _mapModalOpen = false;
            _wardrobeOpen = false;
            _npcModalOpen = false;
            _devModalOpen = false;
            _attrModalOpen = false;
            if (_bagModal != null) _bagModal.SetActive(false);
            if (_cookingModal != null) _cookingModal.SetActive(false);
            if (_mapModal != null) _mapModal.SetActive(false);
            if (_wardrobeModal != null) _wardrobeModal.SetActive(false);
            if (_npcModal != null) _npcModal.SetActive(false);
            if (_devModal != null) _devModal.SetActive(false);
            if (_attrModal != null) _attrModal.SetActive(false);
            if (_settingsUI != null) _settingsUI.Close();
            var c = AAACombatController.Instance;
            if (c != null)
            {
                c.isWardrobePreview = false;
                if (c.hasEnteredWorld) c.SetCursorLocked(true);
            }
            _touchUI?.SyncVisibility();
        }

        public void ToggleWardrobe()
        {
            var c = AAACombatController.Instance;
            if (c == null || !c.hasEnteredWorld) return;
            bool next = !_wardrobeOpen;
            CloseAllModals();
            _wardrobeOpen = next;
            if (_wardrobeOpen)
            {
                RefreshWardrobeHighlights();
                _wardrobeModal.SetActive(true);
                c.isWardrobePreview = true;
                c.SetCursorLocked(false);
            }
        }

        public void ToggleMapModal()
        {
            var c = AAACombatController.Instance;
            if (c == null || !c.hasEnteredWorld) return;
            bool next = !_mapModalOpen;
            CloseAllModals();
            _mapModalOpen = next;
            if (_mapModalOpen)
            {
                RebuildMapRows();
                _mapModal.SetActive(true);
                c.SetCursorLocked(false);
            }
        }

        public void ToggleMap() => ToggleMapModal();

        public void PushNotification(string msg)
        {
            if (_toastText == null) return;
            _toastText.text = msg;
            _toastText.transform.parent.gameObject.SetActive(true);
            _toastTimer = 4.6f;
        }

        public void FlashDamageVignette() => _damageFlashAlpha = 0.56f;
        public void FlashParryVignette() => _parryFlashAlpha = 0.44f;
        public void FlashPerfectDodge() => PushNotification("✦ 极限闪避 · 灵觉时停！领域充能 +35%，反击必爆！");

        public void RegisterCombatHit(bool crit)
        {
            if (_comboRoot == null) return;
            _comboCount++;
            _comboDecayTimer = 3.8f;
            _comboRoot.SetActive(!IsAnyModalOpen);
            var ctrl = AAACombatController.Instance;
            string rank = ctrl != null ? ctrl.StyleRankLabel : "C";
            int bonusPct = ctrl != null ? Mathf.RoundToInt((ctrl.StyleDamageMultiplier - 1f) * 100f) : 0;
            _comboNumTxt.text = crit ? $"{rank} · {_comboCount} HIT ★" : $"{rank} · {_comboCount} HIT";
            _comboNumTxt.color = rank.StartsWith("S") ? SheikahCyan : SheikahGold;
            _comboTierTxt.text = bonusPct > 0 ? $"灵技阶位 {rank} (+{bonusPct}%伤)" : (_comboCount >= 8 ? "行云流水!" : "灵质连击");
        }

        public void SpawnDamageNumber(Vector3 worldPos, int amount, bool crit, string prefixTag = "", Color? overrideCol = null)
        {
            if (_canvas == null) return;
            var go = new GameObject("DmgPopup");
            go.transform.SetParent(_hudRoot.transform, false);
            var txt = go.AddComponent<Text>();
            txt.font = _font;
            txt.text = string.IsNullOrEmpty(prefixTag)
                ? (crit ? $"暴击 -{amount}!" : $"-{amount}")
                : $"{prefixTag}{(crit ? $"暴击 -{amount}!" : $"-{amount}")}";
            txt.fontSize = !string.IsNullOrEmpty(prefixTag) ? (crit ? 29 : 24) : (crit ? 28 : 21);
            txt.fontStyle = FontStyle.Bold;
            txt.color = overrideCol.HasValue ? overrideCol.Value : (crit ? SheikahGold : IvoryText);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
            var outl = go.AddComponent<Outline>();
            outl.effectColor = new Color(0f, 0f, 0f, 0.85f);
            txt.rectTransform.sizeDelta = new Vector2(260f, 44f);
            _popups.Add(new DamagePopup { rt = txt.rectTransform, txt = txt, worldPos = worldPos, age = 0f });
        }

        // ==================== FRAME UPDATE ====================
        private void Update()
        {
            if (_damageFlash != null)
            {
                if (_damageFlashAlpha > 0.001f)
                    _damageFlashAlpha = Mathf.Max(0f, _damageFlashAlpha - Time.unscaledDeltaTime * 1.45f);
                if (_parryFlashAlpha > 0.001f)
                    _parryFlashAlpha = Mathf.Max(0f, _parryFlashAlpha - Time.unscaledDeltaTime * 2.1f);
                var playerRef = AAACombatController.Instance;
                float lowHpPulse = (playerRef != null && playerRef.hasEnteredWorld && !playerRef.isDowned && playerRef.hp > 0f && playerRef.hp < playerRef.maxHp * 0.25f)
                    ? (0.14f + 0.14f * Mathf.Sin(Time.unscaledTime * 5.5f))
                    : 0f;
                float redA = Mathf.Max(_damageFlashAlpha, lowHpPulse);
                if (_parryFlashAlpha > redA && _parryFlashAlpha > 0.001f)
                    _damageFlash.color = new Color(0.28f, 0.94f, 0.88f, _parryFlashAlpha);
                else if (redA > 0.001f || _damageFlash.color.a > 0.001f)
                    _damageFlash.color = new Color(0.90f, 0.14f, 0.18f, redA);
            }

            if (_comboCount > 0)
            {
                _comboDecayTimer -= Time.deltaTime;
                if (_comboDecayTimer <= 0f)
                {
                    _comboCount = 0;
                    if (_comboRoot != null) _comboRoot.SetActive(false);
                }
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastText != null) _toastText.transform.parent.gameObject.SetActive(false);
            }
            if (_sysPopupTimer > 0f && _sysCardDetailPopup != null)
            {
                _sysPopupTimer -= Time.unscaledDeltaTime;
                if (_sysPopupTimer <= 0f) _sysCardDetailPopup.SetActive(false);
            }

            // Ceremonial Arrival Banner smooth fade-in / hold / fade-out
            if (_arrivalBannerTimer > 0f && _arrivalBannerRoot != null && _arrivalBannerGroup != null)
            {
                _arrivalBannerTimer -= Time.unscaledDeltaTime;
                float elapsed = 3.4f - _arrivalBannerTimer;
                float alpha = elapsed < 0.55f ? (elapsed / 0.55f) : (_arrivalBannerTimer < 0.85f ? Mathf.Clamp01(_arrivalBannerTimer / 0.85f) : 1f);
                _arrivalBannerGroup.alpha = alpha;
                if (_arrivalBannerTimer <= 0f) _arrivalBannerRoot.SetActive(false);
            }

            if (Screen.width != _lastCanvasW || Screen.height != _lastCanvasH)
            {
                var pqd = PerformanceQualityDirector.Instance;
                ApplyResponsiveLayoutSettings(pqd != null ? pqd.Settings : null, pqd != null && pqd.IsMobileTouchModeActive);
            }
            else
            {
                ApplySafeAreaInsets(false);
            }
            if (_settingsUI != null && _settingsUI.IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                ToggleSettingsModal();
                return;
            }
            if (_settingsUI != null && _settingsUI.IsOpen)
            {
                _settingsUI.RefreshTelemetry();
            }

            var c = AAACombatController.Instance;
            if (c == null || !c.hasEnteredWorld) return;

            if (Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.BackQuote)) ToggleDevPanel();
            if (Input.GetKeyDown(KeyCode.F9)) TogglePhotoHudHidden();
            if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Tab)) ToggleBag();
            if (Input.GetKeyDown(KeyCode.C)) ToggleWardrobe();
            if (Input.GetKeyDown(KeyCode.P)) ToggleAttributeModal();
            if (Input.GetKeyDown(KeyCode.M)) ToggleMapModal();
            if (_mapModalOpen) UpdateMapHover();
            if (Input.GetKeyDown(KeyCode.J))
            {
                if (_npcModalOpen && _activeNpcRole == TownNpcRole.GuildMaster) CloseAllModals();
                else OpenQuestBoardModal();
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_comboRoot != null) _comboRoot.SetActive(false);
                if (IsAnyModalOpen) CloseAllModals();
                else OpenSettingsModal(0);
            }
            if (_devModalOpen) RefreshDevPanelUI();

            if (c.bossInviteActive)
            {
                if (Input.GetKeyDown(KeyCode.Y)) c.AcceptBossPossession();
                if (Input.GetKeyDown(KeyCode.N)) c.DeclineBossPossession();
            }

            // Sync Full-Screen Atmospheric Backdrop (hide cluttered HUD behind open menus!)
            SyncModalVisibilityState();

            UpdateHUDValues(c);
            _touchUI?.SyncVisibility();
            _touchUI?.SyncLiveCombatState(c);
            UpdateFloatingPopupsAndEnemyBars(c);
        }

        private void UpdateHUDValues(AAACombatController c)
        {
            var s = c.Save;

            // 1. Update 10 Heart Containers & Stamina Wheel smoothly every frame (zero GC!)
            float hpPerHeart = Mathf.Max(1f, c.maxHp / HeartCount);
            for (int i = 0; i < HeartCount; i++)
            {
                float fill = Mathf.Clamp01((c.hp - i * hpPerHeart) / hpPerHeart);
                _heartFills[i].fillAmount = fill;
            }
            _hungerFill.fillAmount = Mathf.Clamp01(s.hunger / 100f);
            if (_spiritFill != null) _spiritFill.fillAmount = Mathf.Clamp01(c.spiritEnergy / Mathf.Max(1f, c.maxSpiritEnergy));

            float stamRatio = Mathf.Clamp01(c.stamina / Mathf.Max(1f, c.maxStamina));
            bool showStam = stamRatio < 0.99f && !IsAnyModalOpen;
            if (_staminaWheelRoot.activeSelf != showStam) _staminaWheelRoot.SetActive(showStam);
            if (showStam)
            {
                _staminaWheelFill.fillAmount = stamRatio;
                _staminaWheelFill.color = c.staminaBuffLeft > 0.2f ? SheikahCyan
                    : stamRatio < 0.25f ? HeartCrimson
                    : stamRatio < 0.55f ? SheikahGold : WildEmerald;
            }

            // Smooth Skill Rings every frame (zero string allocations!)
            Color activeCol = GameCatalog.GetClassColor(s.elementClass, s.yulingElement);
            _skillEFill.color = activeCol;
            _skillEFill.fillAmount = 1f - Mathf.Clamp01(c.skillECooldown / Mathf.Max(0.1f, c.skillEMaxCooldown));
            _skillQFill.color = s.elementClass == ElementClassId.Kongjian ? SheikahCyan : SheikahGold;
            _skillQFill.fillAmount = Mathf.Clamp01(c.domainCharge / 100f);

            // Canvas Archery Reticle & Quiver Indicator (replaces legacy OnGUI rectangles!)
            var arch = c.Archery;
            bool showAim = arch != null && arch.isAiming && !IsAnyModalOpen;
            if (_bowReticleRoot != null)
            {
                if (_bowReticleRoot.activeSelf != showAim) _bowReticleRoot.SetActive(showAim);
                if (showAim)
                {
                    float spread = Mathf.Lerp(22f, 7f, arch.drawCharge);
                    Color acol = BOTWArcherySystem.ArrowColors[(int)arch.currentArrow];
                    for (int t = 0; t < _bowReticleImgs.Length; t++)
                        if (_bowReticleImgs[t] != null) _bowReticleImgs[t].color = acol;
                    if (_bowReticleTicks[0] != null) _bowReticleTicks[0].anchoredPosition = new Vector2(-spread - 6f, 0f);
                    if (_bowReticleTicks[1] != null) _bowReticleTicks[1].anchoredPosition = new Vector2(spread + 6f, 0f);
                    if (_bowReticleTicks[2] != null) _bowReticleTicks[2].anchoredPosition = new Vector2(0f, spread + 6f);
                    if (_bowReticleTicks[3] != null) _bowReticleTicks[3].anchoredPosition = new Vector2(0f, -spread - 6f);
                }
            }
            bool showQuiver = arch != null && (arch.isBowMode || arch.isAiming) && !IsAnyModalOpen;
            if (_bowQuiverRoot != null)
            {
                if (_bowQuiverRoot.activeSelf != showQuiver) _bowQuiverRoot.SetActive(showQuiver);
                if (showQuiver && _bowQuiverText != null)
                {
                    int ai = (int)arch.currentArrow;
                    string cnt = arch.currentArrow == ArrowType.Normal ? "∞" : $"×{arch.arrowCounts[ai]}";
                    string bt = arch.isAirBulletTime ? "  ·  ✦ 灵觉缓时" : "";
                    _bowQuiverText.text = $"[Z] 弓箭  |  [U/滚轮] {BOTWArcherySystem.ArrowNames[ai]} {cnt}{bt}";
                }
            }

            // V21 ZERO-GC THROTTLE: Format HUD text strings at 10 Hz instead of 144 Hz (90% less GC & Canvas rebuild!)
            _hudTextTimer -= Time.unscaledDeltaTime;
            if (_hudTextTimer > 0f) return;
            _hudTextTimer = 0.10f;

            _hpNumericText.text = c.shield > 1f
                ? $"{Mathf.CeilToInt(c.hp)}+{Mathf.CeilToInt(c.shield)}"
                : $"{Mathf.CeilToInt(c.hp)} / {Mathf.CeilToInt(c.maxHp)}";

            _hungerFill.color = s.hunger >= 70f ? SatietyAmber : s.hunger >= 25f ? new Color(0.70f, 0.44f, 0.14f, 1f) : HeartCrimson;
            string hunAlert = s.hunger >= 25f ? "" : (c.IsTouchControlActive ? " · 进食" : " · 饥饿[H]");
            _hungerText.text = $"◆ 饱食 {Mathf.RoundToInt(s.hunger)}%{hunAlert}";

            if (_spiritText != null)
                _spiritText.text = $"✦ 灵力 {Mathf.CeilToInt(c.spiritEnergy)}/{Mathf.CeilToInt(c.maxSpiritEnergy)}";

            string ptAlert = s.freeAttrPoints > 0 ? $"  ·  +{s.freeAttrPoints}点" : "";
            _goldStatsText.text = $"◈ {s.gold} 金  ·  Lv.{s.level} {GameCatalog.GetRaceName(s.race)}{ptAlert}";

            bool anyBuff = c.atkBuffLeft > 0.2f || c.defBuffLeft > 0.2f || c.speedBuffLeft > 0.2f || c.staminaBuffLeft > 0.2f || c.shenglingAwakenLeft > 0.2f || c.domainActiveLeft > 0.2f || c.IsInOwnedTerritory || c.combatExitTimer > 0.2f;
            if (_buffsRow.activeSelf != anyBuff) _buffsRow.SetActive(anyBuff);
            if (anyBuff)
            {
                _hudSb.Clear();
                if (c.IsInOwnedTerritory) _hudSb.Append("◈ 领地主权 · 4x灵质增幅  ");
                if (c.combatExitTimer > 0.2f) _hudSb.Append($"⚔ 脱战 {Mathf.CeilToInt(c.combatExitTimer)}s  ");
                if (c.shenglingAwakenLeft > 0.2f) _hudSb.Append($"✦破限觉醒 {c.shenglingAwakenLeft:F0}s  ");
                if (c.domainActiveLeft > 0.2f) _hudSb.Append(c.activeDomainClass == ElementClassId.Kongjian ? $"◈绝对领域 {c.domainActiveLeft:F0}s  " : $"✦奥义持续 {c.domainActiveLeft:F0}s  ");
                if (c.atkBuffLeft > 0.2f) _hudSb.Append($"⚔攻+35% {c.atkBuffLeft:F0}s  ");
                if (c.defBuffLeft > 0.2f) _hudSb.Append($"❖防+30% {c.defBuffLeft:F0}s  ");
                if (c.speedBuffLeft > 0.2f) _hudSb.Append($"▸速+28% {c.speedBuffLeft:F0}s  ");
                if (c.staminaBuffLeft > 0.2f) _hudSb.Append($"◆耐力减半 {c.staminaBuffLeft:F0}s");
                _buffsText.text = _hudSb.ToString();
                // 三个以上增益同时生效时超过 340 宽，底条跟着文字拉长；但不伸到顶部居中的 Boss 血条（宽 560）下面。
                // 界面缩放 120% 时仍放不下就把字缩到最小 9 号，保持一行（下方是触控快捷回血键，不能往下长）
                float buffsMaxW = Mathf.Max(340f, _safeHudRoot.rect.width * 0.5f - 280f - 26f - 16f);
                if (_buffsText.text != _buffsFitText || buffsMaxW != _buffsFitMaxW) FitBuffsRow(buffsMaxW);
            }

            if (_quickEatBtnText != null) _quickEatBtnText.text = GetQuickEatButtonLabel(s);
            if (_tonicBtnText != null) _tonicBtnText.text = c.atkBuffLeft > 0.2f ? $"✦ 攻+35% ({c.atkBuffLeft:F0}s)" : $"V 磨刀石 ×{s.atkTonics}";
            int bagCount = 0;
            for (int i = 0; i < s.bagItems.Count; i++) bagCount += s.bagItems[i].count;
            if (_bagBtnText != null) _bagBtnText.text = $"B 旷野背包 ({bagCount})";

            var perf = PerformanceQualityDirector.Instance;
            if (perf != null && _fpsQualityText != null)
            {
                int fps = Mathf.RoundToInt(perf.CurrentFps);
                string tShort = GameCatalog.QualityShortNames[Mathf.Clamp(perf.CurrentTier, 0, GameCatalog.QualityShortNames.Length - 1)];
                _fpsQualityText.text = $"{fps} FPS · {tShort}";
                _fpsQualityText.color = fps >= 50 ? WildEmerald : SheikahGold;
            }

            if (Camera.main != null)
            {
                float yaw = Mathf.Repeat(Camera.main.transform.eulerAngles.y, 360f);
                string centerDir = yaw < 45f || yaw >= 315f ? "北 N" : yaw < 135f ? "东 E" : yaw < 225f ? "南 S" : "西 W";
                string leftDir = yaw < 45f || yaw >= 315f ? "西" : yaw < 135f ? "北" : yaw < 225f ? "东" : "南";
                string rightDir = yaw < 45f || yaw >= 315f ? "东" : yaw < 135f ? "南" : yaw < 225f ? "西" : "北";
                _compassText.text = $"{leftDir}   ·   |   {centerDir} {Mathf.RoundToInt(yaw)}°   |   ·   {rightDir}";
            }
            string bName = GameCatalog.GetBiomeName(GameCatalog.GetBiome(c.transform.position));
            string bEff = BiomeGameplayDirector.Instance != null ? BiomeGameplayDirector.Instance.ActiveBiomeEffectTag : "";
            _biomeSubText.text = string.IsNullOrEmpty(bEff) ? bName : $"{bName} · {bEff}";

            _objectiveTimer -= 0.10f;
            if (_objectiveTimer <= 0f)
            {
                _objectiveTimer = 0.45f;
                UpdateNearestObjectiveAndQuestTracker(c);
            }
            UpdateMinimapRadar(c);

            if (c.isDevFlying && !IsAnyModalOpen)
            {
                Vector3 fp = c.transform.position;
                string clipTag = c.devNoClip ? " · 穿墙" : "";
                string godTag = c.devGodMode ? " · 无敌" : "";
                _statePill.SetActive(true);
                _stateText.text = c.IsTouchControlActive
                    ? $"▲ 开发者飞行 [{c.CurrentDevFlightSpeedName}{clipTag}{godTag}] ({fp.x:F0}, {fp.y:F0}, {fp.z:F0})"
                    : $"▲ 开发者飞行 [{c.CurrentDevFlightSpeedName}{clipTag}{godTag}] ({fp.x:F0}, {fp.y:F0}, {fp.z:F0}) · Space上升 · Ctrl/Z下降 · Shift加速 · F2落地";
                _stateText.color = SheikahCyan;
            }
            else if (c.isClimbing && !IsAnyModalOpen)
            {
                _statePill.SetActive(true);
                _stateText.text = c.IsTouchControlActive ? "攀爬中 · 自由攀岩 · 跳跃蹬跃 · 闪避松手" : "攀爬中 · 自由攀岩 · Space 蹬跃 · Ctrl/右键 松手 · 登顶自动翻越";
                _stateText.color = SheikahGold;
            }
            else if (c.isSwimming && !IsAnyModalOpen)
            {
                _statePill.SetActive(true);
                _stateText.text = c.IsTouchControlActive ? "游泳中 · 推满摇杆加速 · 跳跃跃出水面" : "游泳中 · 游动 · Shift 加速 · Space 跃水 · [F] 可直接捕捞浅滩鲜鱼";
                _stateText.color = SheikahCyan;
            }
            else if (c.isGliding && !IsAnyModalOpen)
            {
                _statePill.SetActive(true);
                _stateText.text = c.IsTouchControlActive ? "御风滑翔中 · 转向 · 点击【收翼】降落" : "御风滑翔中 · 转向 · Space 收起滑翔";
                _stateText.color = WildEmerald;
            }
            else _statePill.SetActive(false);
            if (_statePill.activeSelf)
            {
                // 原来固定 820 宽，界面缩放 120% 时压到左下技能栏和右手触控区；按文字收窄，开发者飞行的长说明仍会较宽
                var spRt = (RectTransform)_statePill.transform;
                float spW = Mathf.Max(360f, _stateText.preferredWidth + 48f);
                spRt.sizeDelta = new Vector2(spW, spRt.sizeDelta.y);
                // 触控时右手按键弧（开发者飞行时连同升降键）会伸到底部中间：界面缩放 120%、按钮 1.35、4:3 时压住下降键，状态条往左让
                float spX = 0f;
                if (_touchUI != null)
                {
                    float arcLeft = _touchUI.RightClusterLeftEdge(_safeHudRoot);
                    if (!float.IsInfinity(arcLeft)) spX = Mathf.Min(0f, arcLeft - 8f - spW * 0.5f - _safeHudRoot.rect.width * 0.5f);
                }
                spRt.anchoredPosition = new Vector2(spX, spRt.anchoredPosition.y);
            }

            var sysDef = GameCatalog.GetSystemDef(s.elementClass);
            for (int i = 0; i < 6; i++)
            {
                bool active = (int)s.elementClass == i;
                Color cCol = GameCatalog.GetClassColor((ElementClassId)i, s.yulingElement);
                _stanceBgs[i].color = active ? new Color(cCol.r * 0.62f, cCol.g * 0.62f, cCol.b * 0.62f, 0.96f) : ObsidianGlass;
                if (_stanceTxts[i] != null && i == 1)
                    _stanceTxts[i].text = $"2 御灵·{GameCatalog.GetYulingShortChar(s.yulingElement)}";
            }
            int sysSig = ((int)s.elementClass << 4) | (int)s.yulingElement;
            if (_lastSysSig != -1 && _lastSysSig != sysSig && _sysCardDetailPopup != null)
            {
                _sysCardDetailPopup.SetActive(true);
                _sysPopupTimer = 2.2f;
            }
            _lastSysSig = sysSig;

            if (_sysCardTitle != null)
            {
                _sysCardTitle.color = activeCol;
                _sysCardTitle.text = s.elementClass == ElementClassId.Yuling
                    ? $"【御灵系 · {GameCatalog.GetYulingSubName(s.yulingElement)}】"
                    : $"【{sysDef.name}】{(s.hasDualSpiritSpace ? "· 双灵质" : "")}";
                _sysCardSkills.text = $"E: {GameCatalog.GetSkillEName(s.elementClass, s.yulingElement)}\nQ: {sysDef.ultimateQName}";
                _sysCardPassive.text = s.elementClass == ElementClassId.Yuling
                    ? (c.IsTouchControlActive ? "再点底部【御灵】切换五行" : "再按 [2] 切换五行 (金/木/冰/火/土)")
                    : $"被动：{sysDef.passiveName}";
            }
            _skillELabel.text = c.skillECooldown > 0.05f ? $"{c.skillECooldown:F1}s" : "E 战技";
            string qTag = s.elementClass == ElementClassId.Kongjian ? "领域" : "奥义";
            _skillQLabel.text = c.domainActiveLeft > 0.1f ? $"{qTag} {c.domainActiveLeft:F0}s"
                : c.shenglingAwakenLeft > 0.1f ? $"觉醒 {c.shenglingAwakenLeft:F0}s"
                : (c.domainCharge >= 100f ? $"Q {qTag}!" : $"Q {Mathf.FloorToInt(c.domainCharge)}%");
            FitSkillKeycap(_skillELabel);
            FitSkillKeycap(_skillQLabel);

            if (_parryPillText != null && _parryPillBg != null)
            {
                if (c.HasCounterSlashReady)
                {
                    _parryPillText.text = "✦ 反击就绪 · 下击必爆! · [Z]弓箭";
                    _parryPillText.color = SheikahGold;
                    _parryPillBg.color = new Color(0.24f, 0.18f, 0.06f, 0.94f);
                }
                else if (c.parryCooldown > 0.05f)
                {
                    _parryPillText.text = $"R 弹反冷却 {c.parryCooldown:F1}s · [Z]弓箭 · [U]切箭";
                    _parryPillText.color = MutedText;
                    _parryPillBg.color = ObsidianGlass;
                }
                else
                {
                    _parryPillText.text = "R 灵力弹反 · Z 弓箭 · U 切箭 · 空中下落斩";
                    _parryPillText.color = SheikahCyan;
                    _parryPillBg.color = ObsidianGlass;
                }
            }

            bool hasInteract = !string.IsNullOrEmpty(c.NearbyInteractLabel) && !IsAnyModalOpen && !c.IsTouchControlActive;
            _interactPill.SetActive(hasInteract);
            if (hasInteract) _interactText.text = c.NearbyInteractLabel;

            _downedModal.SetActive(c.isDowned);
            if (c.isDowned)
            {
                _downedText.text = c.IsTouchControlActive
                    ? $"重伤倒地（绝不删号）· 剩余 {c.downedTimer:F1}s\n伙伴正赶来救援 ({c.reviveProgress:F0}%) · 点右下【攻击键】或下方按钮复苏"
                    : $"重伤倒地（绝不删号）· 剩余 {c.downedTimer:F1}s\n伙伴正赶来救援 ({c.reviveProgress:F0}%) · 按 [F/左键] 或点击下方按钮复苏";
                if (_downedReviveBtnText != null)
                {
                    _downedReviveBtnText.text = s.spiritStones >= 20
                        ? "✦ 灵力复苏 (消耗20灵石)"
                        : (c.spiritEnergy >= 35f ? "✦ 燃灵复苏 (消耗35灵力)" : "✦ 灵质余烬回溯复苏");
                }
            }

            _bossInviteBanner.SetActive(c.bossInviteActive);
            if (c.bossInviteActive)
                _bossInviteText.text = $"★ 试炼邀请：{c.bossInviteName}（{Mathf.Max(0f, c.bossInviteExpire - Time.time):F0}s，结束无损回归+150灵石）";
        }

        private string GetQuickEatButtonLabel(OpenWorldSaveData s)
        {
            for (int i = 0; i < s.bagItems.Count; i++)
            {
                var st = s.bagItems[i];
                if (st.count <= 0) continue;
                var def = GameCatalog.GetItemDef((ItemId)st.itemId);
                if (def.category == BagCategory.Food) return $"H {def.name} ×{st.count}";
            }
            if (s.hpPotions > 0) return $"H 生命药水 ×{s.hpPotions}";
            for (int i = 0; i < s.bagItems.Count; i++)
            {
                var st = s.bagItems[i];
                if (st.count <= 0) continue;
                var def = GameCatalog.GetItemDef((ItemId)st.itemId);
                if (def.category == BagCategory.Ingredient) return $"H 吃{def.name} ×{st.count}";
            }
            return "H 快捷进食 (空)";
        }

        private void UpdateNearestObjectiveAndQuestTracker(AAACombatController c)
        {
            Vector3 p = c.transform.position;
            if (_objectiveText != null)
            {
                if (GameCatalog.GetBiome(p) == BiomeId.TownHub)
                {
                    _objectiveText.text = c.IsTouchControlActive
                        ? "❖ 柏思科城安全区 · 旅馆门口有烹饪铁锅 · 铁匠铺/药房/公会悬赏"
                        : "❖ 柏思科城安全区 · 旅馆门口有烹饪铁锅 [F] · 铁匠铺/药房/公会悬赏";
                }
                else
                {
                    EnemyCampZone nearCamp = null; float bestCampSqr = float.MaxValue;
                    for (int i = 0; i < EnemyCampZone.All.Count; i++)
                    {
                        var camp = EnemyCampZone.All[i];
                        if (camp == null || camp.isCleared) continue;
                        float d = (p - camp.transform.position).sqrMagnitude;
                        if (d < bestCampSqr) { bestCampSqr = d; nearCamp = camp; }
                    }
                    CookingPotStation nearPot = null; float bestPotSqr = float.MaxValue;
                    for (int i = 0; i < CookingPotStation.All.Count; i++)
                    {
                        var pot = CookingPotStation.All[i];
                        if (pot == null) continue;
                        float d = (p - pot.transform.position).sqrMagnitude;
                        if (d < bestPotSqr) { bestPotSqr = d; nearPot = pot; }
                    }
                    if (nearPot != null && bestPotSqr < 900f)
                        _objectiveText.text = c.IsTouchControlActive
                            ? $"✦ 附近烹饪锅：{Mathf.RoundToInt(Mathf.Sqrt(bestPotSqr))}m  |  ◆ 挥剑砍树/靠近采摘食材  |  点上方【背包】"
                            : $"✦ 附近烹饪锅：{Mathf.RoundToInt(Mathf.Sqrt(bestPotSqr))}m  |  ◆ 树上红苹果/地面蘑菇按[F]或挥剑采集  |  [B] 背包";
                    else if (nearCamp != null)
                        _objectiveText.text = c.IsTouchControlActive
                            ? $"⚔ 最近营地：{nearCamp.campName} ({Mathf.RoundToInt(Mathf.Sqrt(bestCampSqr))}m · 剩 {nearCamp.AliveCount} 怪)  |  善用属性克制"
                            : $"⚔ 最近营地：{nearCamp.campName} ({Mathf.RoundToInt(Mathf.Sqrt(bestCampSqr))}m · 剩 {nearCamp.AliveCount} 怪)  |  [P] 灵质属性";
                    else
                        _objectiveText.text = "✦ 探索旷野采集食材，回篝火三脚架铁锅烹饪强力料理！";
                }
            }

            if (_questTrackerBody != null)
            {
                var sb = new System.Text.StringBuilder(160);
                int shown = 0;
                for (int i = 0; i < GameCatalog.GuildQuests.Length && shown < 3; i++)
                {
                    var st = GameCatalog.GetQuestStatus(c.Save, i);
                    if (st.claimed) continue;
                    var q = GameCatalog.GuildQuests[i];
                    if (shown > 0) sb.Append('\n');
                    if (st.ready) sb.Append($"★ {q.title} [可领 {q.rewardGold}金!]");
                    else sb.Append($"• {q.title} ({st.cur}/{st.target} · {q.rewardGold}金)");
                    shown++;
                }
                if (shown == 0) sb.Append("✦ 全部悬赏任务已完成！");
                _questTrackerBody.text = sb.ToString();
            }
        }

        private void UpdateMinimapRadar(AAACombatController c)
        {
            if (_minimapRoot == null) return;
            Vector3 p = c.transform.position;
            if (_minimapHeroArrow != null)
            {
                float yaw = c.transform.eulerAngles.y;
                _minimapHeroArrow.localRotation = Quaternion.Euler(0f, 0f, -yaw);
            }

            // Update live textured minimap uvRect around player world (x, z)
            if (_minimapAtlasRaw != null && _minimapAtlasRaw.texture != null)
            {
                Vector2 norm = MapWorldNormalized(p);
                const float uvSpan = 0.08f;
                float u = Mathf.Clamp(norm.x - uvSpan * 0.5f, 0f, 1f - uvSpan);
                float v = Mathf.Clamp(norm.y - uvSpan * 0.5f, 0f, 1f - uvSpan);
                _minimapAtlasRaw.uvRect = new Rect(u, v, uvSpan, uvSpan);
            }

            const float radarRange = 175f;
            const float radarRadiusPx = 62f;
            float invScale = radarRadiusPx / radarRange;
            int idx = 0;

            for (int i = 0; i < SpiritWaypoint.All.Count && idx < MaxMinimapBlips; i++)
            {
                var wp = SpiritWaypoint.All[i];
                if (wp == null) continue;
                bool unlocked = c.Save != null && c.Save.unlockedWaypoints.Contains(wp.waypointId);
                PlaceMinimapBlip(ref idx, wp.WorldPos - p, radarRange, invScale, unlocked ? SheikahCyan : new Color(1f, 0.48f, 0.22f, 0.95f), 8.5f);
            }
            for (int i = 0; i < CookingPotStation.All.Count && idx < MaxMinimapBlips; i++)
            {
                var pot = CookingPotStation.All[i];
                if (pot == null) continue;
                PlaceMinimapBlip(ref idx, pot.WorldPos - p, radarRange, invScale, SatietyAmber, 6.5f);
            }
            for (int i = 0; i < TownNpcAgent.All.Count && idx < MaxMinimapBlips; i++)
            {
                var npc = TownNpcAgent.All[i];
                if (npc == null) continue;
                PlaceMinimapBlip(ref idx, npc.transform.position - p, radarRange, invScale, WildEmerald, 5.5f);
            }
            for (int i = 0; i < AAAEnemyAgent.AllAgents.Count && idx < MaxMinimapBlips; i++)
            {
                var e = AAAEnemyAgent.AllAgents[i];
                if (e == null || e.isDead || e.IsCulled || e.faction == "player") continue;
                PlaceMinimapBlip(ref idx, e.transform.position - p, radarRange, invScale, e.role == BotRole.WorldBoss ? SheikahGold : HeartCrimson, e.role == BotRole.WorldBoss ? 8f : 5.5f);
            }

            for (int i = idx; i < MaxMinimapBlips; i++)
            {
                if (_minimapBlips[i] != null && _minimapBlips[i].gameObject.activeSelf)
                    _minimapBlips[i].gameObject.SetActive(false);
            }
        }

        private void PlaceMinimapBlip(ref int idx, Vector3 delta, float range, float invScale, Color col, float sizePx)
        {
            if (Mathf.Abs(delta.x) > range || Mathf.Abs(delta.z) > range) return;
            float sq = delta.x * delta.x + delta.z * delta.z;
            if (sq > range * range) return;
            var img = _minimapBlips[idx];
            var rt = _minimapBlipRts[idx];
            img.color = col;
            rt.anchoredPosition = new Vector2(delta.x * invScale, delta.z * invScale);
            rt.sizeDelta = new Vector2(sizePx, sizePx);
            if (!img.gameObject.activeSelf) img.gameObject.SetActive(true);
            idx++;
        }

        private void UpdateFloatingPopupsAndEnemyBars(AAACombatController c)
        {
            var cam = Camera.main;
            if (cam == null) return;

            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                var p = _popups[i];
                p.age += Time.unscaledDeltaTime;
                if (p.age >= 0.85f) { Destroy(p.rt.gameObject); _popups.RemoveAt(i); continue; }
                Vector3 sp = cam.WorldToScreenPoint(p.worldPos + Vector3.up * (p.age * 1.3f));
                p.rt.gameObject.SetActive(sp.z > 0f);
                p.rt.position = sp;
                var col = p.txt.color; col.a = 1f - (p.age / 0.85f); p.txt.color = col;
            }

            if (c.LockedTarget != null && !c.LockedTarget.isDead && !IsAnyModalOpen)
            {
                Vector3 sp = cam.WorldToScreenPoint(c.LockedTarget.transform.position + Vector3.up * 1.15f);
                _lockReticle.SetActive(sp.z > 0f);
                _lockReticle.transform.position = sp;
                _lockReticle.transform.Rotate(0f, 0f, 80f * Time.unscaledDeltaTime);
            }
            else _lockReticle.SetActive(false);

            // Overhead Town NPC Nameplates
            for (int i = 0; i < TownNpcAgent.All.Count; i++)
            {
                var npc = TownNpcAgent.All[i];
                if (npc == null) continue;
                bool show = (c.transform.position - npc.transform.position).sqrMagnitude < 676f && !IsAnyModalOpen;
                if (show && !_npcNameplates.ContainsKey(npc))
                {
                    Color col = npc.role == TownNpcRole.Blacksmith ? SheikahGold
                              : npc.role == TownNpcRole.Alchemist ? WildEmerald
                              : npc.role == TownNpcRole.GuildMaster ? SheikahCyan
                              : npc.role == TownNpcRole.Innkeeper ? new Color(1f, 0.74f, 0.56f) : IvoryText;
                    string icon = npc.role == TownNpcRole.Blacksmith ? "⚔ " : npc.role == TownNpcRole.Alchemist ? "✦ " : npc.role == TownNpcRole.GuildMaster ? "◈ " : npc.role == TownNpcRole.Innkeeper ? "◆ " : "";
                    var plate = CreateBotwPanel(_hudRoot.transform, $"NpcPlate_{npc.npcName}",
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        Vector2.zero, new Vector2(182f, 34f), ObsidianGlass);
                    var t = CreateText(plate.transform, $"{icon}{npc.npcName}\n<size=10>{npc.roleTitle}</size>", 12, FontStyle.Bold, col, TextAnchor.MiddleCenter);
                    t.supportRichText = true;
                    SetRect(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    _npcNameplates[npc] = plate.GetComponent<RectTransform>();
                }
                if (_npcNameplates.TryGetValue(npc, out var rt))
                {
                    if (!show) { rt.gameObject.SetActive(false); continue; }
                    Vector3 sp = cam.WorldToScreenPoint(npc.transform.position + Vector3.up * 2.18f);
                    rt.gameObject.SetActive(sp.z > 0f);
                    rt.position = sp;
                }
            }

            // Enemy HP Bars (instant hide on death / cull / inactive -> ZERO ghost bars!)
            AAAEnemyAgent nearBoss = null;
            float bestBossSqr = 2704f; // 52m squared
            var agents = AAAEnemyAgent.AllAgents;
            Vector3 playerPos = c.transform.position;
            for (int i = 0; i < agents.Count; i++)
            {
                var e = agents[i];
                if (e == null) continue;
                if (e.isDead || e.IsCulled || !e.isActiveAndEnabled)
                {
                    if (_enemyBars.TryGetValue(e, out var hiddenUi) && hiddenUi.rt != null)
                        hiddenUi.rt.gameObject.SetActive(false);
                    continue;
                }

                float dSqr = (playerPos - e.transform.position).sqrMagnitude;
                if (e.role == BotRole.WorldBoss && dSqr < bestBossSqr) { bestBossSqr = dSqr; nearBoss = e; }

                bool showBar = dSqr < 1024f && !IsAnyModalOpen; // 32m squared
                if (showBar && !_enemyBars.ContainsKey(e))
                {
                    var bar = CreateSolidPanel(_hudRoot.transform, $"Bar_{e.agentName}",
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        Vector2.zero, new Vector2(132f, 30f), new Color(0.05f, 0.065f, 0.09f, 0.78f));
                    var nTxt = CreateText(bar.transform, e.agentName, 11, FontStyle.Bold, e.faction == "player" ? WildEmerald : e.isRedName ? HeartCrimson : IvoryText, TextAnchor.UpperCenter);
                    SetRect(nTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), Vector2.zero);
                    var trk = CreateSolidPanel(bar.transform, "T", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(-10f, 5f), new Color(0.02f, 0.03f, 0.05f, 0.92f));
                    var fill = CreateFillBar(trk.transform, e.faction == "player" ? WildEmerald : HeartCrimson);
                    var pTrk = CreateSolidPanel(bar.transform, "P", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(-10f, 3f), new Color(0.03f, 0.03f, 0.02f, 0.92f));
                    var pFill = CreateFillBar(pTrk.transform, SheikahGold);
                    _enemyBars[e] = (bar.GetComponent<RectTransform>(), fill, pFill, nTxt);
                }

                if (_enemyBars.TryGetValue(e, out var ui))
                {
                    if (!showBar) { ui.rt.gameObject.SetActive(false); continue; }
                    e.EnsureCanonicalAttribute();
                    Vector3 sp = cam.WorldToScreenPoint(e.transform.position + Vector3.up * (e.role == BotRole.WorldBoss ? 3.2f : 2.1f));
                    ui.rt.gameObject.SetActive(sp.z > 0f);
                    ui.rt.position = sp;
                    ui.fill.fillAmount = Mathf.Clamp01(e.hp / Mathf.Max(1f, e.maxHp));
                    if (ui.poiseFill != null) ui.poiseFill.fillAmount = e.IsGuardBroken ? 0f : Mathf.Clamp01(e.poise / Mathf.Max(1f, e.maxPoise));

                    string elemBadge = GameCatalog.GetElementBadge(e.spiritSystem, e.yulingElement);
                    string auraTag = e.activeAura != ElementAuraId.None ? $" <{GameCatalog.GetAuraBadge(e.activeAura)}附>" : "";
                    var match = GameCatalog.EvaluateAttributeMatchup(c.Save.elementClass, c.Save.yulingElement, e.spiritSystem, e.yulingElement, e.race, e.role);
                    string matchSuffix = match.isAdvantage ? " ⚡克" : match.isResisted ? " ▾抗" : "";
                    if (e.IsGuardBroken)
                    {
                        ui.name.text = $"★破防可处决! {e.agentName}";
                        ui.name.color = SheikahGold;
                        ui.fill.color = new Color(1.0f, 0.68f, 0.22f);
                    }
                    else if (e.IsCharmed)
                    {
                        ui.name.text = $"[傀儡倒戈] {e.agentName}";
                        ui.name.color = new Color(0.98f, 0.42f, 0.88f);
                        ui.fill.color = new Color(0.96f, 0.36f, 0.84f);
                    }
                    else if (e.IsSpiritLocked)
                    {
                        ui.name.text = $"[锁灵·{elemBadge}]{auraTag} {e.agentName}";
                        ui.name.color = new Color(0.76f, 0.54f, 1.0f);
                        ui.fill.color = new Color(0.68f, 0.42f, 1.0f);
                    }
                    else
                    {
                        ui.name.text = $"[{elemBadge}]{auraTag} {e.agentName}{matchSuffix}";
                        ui.name.color = match.isAdvantage ? match.color : (e.faction == "player" ? WildEmerald : e.isRedName ? HeartCrimson : IvoryText);
                        ui.fill.color = e.faction == "player" ? WildEmerald : HeartCrimson;
                    }
                }
            }

            if (_enemyBars.Count > 0)
            {
                _staleBarKeys.Clear();
                foreach (var kv in _enemyBars)
                {
                    if (kv.Key == null)
                    {
                        if (kv.Value.rt != null) Destroy(kv.Value.rt.gameObject);
                        _staleBarKeys.Add(kv.Key);
                    }
                    else if ((kv.Key.isDead || kv.Key.IsCulled || !kv.Key.isActiveAndEnabled) && kv.Value.rt != null && kv.Value.rt.gameObject.activeSelf)
                    {
                        kv.Value.rt.gameObject.SetActive(false);
                    }
                }
                for (int i = 0; i < _staleBarKeys.Count; i++) _enemyBars.Remove(_staleBarKeys[i]);
            }

            _bossBarRoot.SetActive(nearBoss != null && !IsAnyModalOpen);
            if (nearBoss != null)
            {
                nearBoss.EnsureCanonicalAttribute();
                nearBoss.EnsureArchetype();
                string bossElem = GameCatalog.GetElementBadge(nearBoss.spiritSystem, nearBoss.yulingElement);
                string phaseTag = nearBoss.bossPhase >= 2 ? " · 🔥二阶段狂暴" : "";
                _bossNameText.text = $"❖ [{bossElem}属性] {nearBoss.agentName} · Lv.{nearBoss.level}{phaseTag}";
                _bossHpFill.fillAmount = Mathf.Clamp01(nearBoss.hp / Mathf.Max(1f, nearBoss.maxHp));
                if (_bossPoiseFill != null) _bossPoiseFill.fillAmount = nearBoss.IsGuardBroken ? 0f : Mathf.Clamp01(nearBoss.poise / Mathf.Max(1f, nearBoss.maxPoise));
                _bossHpText.text = $"{Mathf.CeilToInt(nearBoss.hp)} / {Mathf.CeilToInt(nearBoss.maxHp)}";
                if (_bossStatusText != null)
                {
                    string auraStr = nearBoss.activeAura != ElementAuraId.None ? $"当前附着：【{GameCatalog.GetAuraBadge(nearBoss.activeAura)}】 · 切系攻击触发连锁反应！" : "R 弹反可反弹首领灵球与重砸！";
                    _bossStatusText.text = nearBoss.IsGuardBroken ? "★ 首领灵质破防！靠近按左键 / F 发动【破防处决】！★" : auraStr;
                    _bossStatusText.color = nearBoss.IsGuardBroken ? SheikahGold : (nearBoss.bossPhase >= 2 ? new Color(1f, 0.62f, 0.32f) : SheikahCyan);
                }
            }
        }

        // ==================== TEXT HELPERS ====================
        private static string GetBuffShort(FoodBuffType b) => b switch
        {
            FoodBuffType.AttackUp => "⚔ 强攻+35%",
            FoodBuffType.DefenseUp => "❖ 铁壁-30%",
            FoodBuffType.SpeedUp => "▸ 疾行+28%",
            FoodBuffType.StaminaUp => "✦ 耐力减半",
            _ => ""
        };

        private static string GetBuffDesc(FoodBuffType b) => b switch
        {
            FoodBuffType.AttackUp => "全攻击伤害提升 +35%",
            FoodBuffType.DefenseUp => "受到伤害降低 30%",
            FoodBuffType.SpeedUp => "移动与游泳速度 +28%",
            FoodBuffType.StaminaUp => "冲刺/滑翔/闪避耐力消耗减半",
            _ => "无"
        };

        // ==================== BOTW UI FACTORY HELPERS ====================
        private GameObject CreateBotwPanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            SetRect(rt, aMin, aMax, pivot, pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = UIItemIconFactory.GetBotwSlotTileSprite();
            img.type = Image.Type.Sliced;
            img.color = color;
            return go;
        }

        private GameObject CreateSolidPanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            SetRect(rt, aMin, aMax, pivot, pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = _solidRoundedSprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            return go;
        }

        private GameObject CreatePillButton(Transform parent, string label, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color bg, Color txtCol, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreateBotwPanel(parent, $"Btn_{label}", aMin, aMax, pivot, pos, size, bg);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            var txt = CreateText(go.transform, label, fontSize, FontStyle.Bold, txtCol, TextAnchor.MiddleCenter);
            txt.supportRichText = true;
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-10f, -4f));
            return go;
        }

        private GameObject CreateIconCircleButton(Transform parent, string name, string actionIcon, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, float diameter, Color iconCol, UnityEngine.Events.UnityAction onClick, string keyHint = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            SetRect(rt, aMin, aMax, pivot, pos, new Vector2(diameter, diameter));
            var bg = go.AddComponent<Image>();
            bg.sprite = UIItemIconFactory.GetBotwThinCircleSprite();
            bg.color = Color.white;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(onClick);

            var icoGo = new GameObject("Icon");
            icoGo.transform.SetParent(go.transform, false);
            var iRt = icoGo.AddComponent<RectTransform>();
            iRt.anchorMin = Vector2.zero; iRt.anchorMax = Vector2.one;
            float pad = diameter * 0.20f;
            iRt.offsetMin = new Vector2(pad, pad); iRt.offsetMax = new Vector2(-pad, -pad);
            var ico = icoGo.AddComponent<Image>();
            ico.sprite = UIItemIconFactory.GetActionIcon(actionIcon);
            ico.color = new Color(0.96f, 0.95f, 0.92f, 0.96f);
            ico.preserveAspect = true;
            ico.raycastTarget = false;

            if (!string.IsNullOrEmpty(keyHint))
            {
                var kc = CreateSolidPanel(go.transform, "Keycap", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -2f), new Vector2(keyHint.Length >= 3 ? 30f : 20f, 14f), new Color(0.03f, 0.045f, 0.08f, 0.94f));
                kc.GetComponent<Image>().raycastTarget = false;
                var kTxt = CreateText(kc.transform, keyHint, 9, FontStyle.Bold, SheikahGold, TextAnchor.MiddleCenter);
                SetRect(kTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                _pcKeycapBadges.Add(kc);
            }
            return go;
        }

        private GameObject CreateCircularSkill(Transform parent, string label, Vector2 pos, float diameter, Color ringCol, out Image fillImg, out Text labelTxt)
        {
            var go = new GameObject($"Skill_{label}");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            SetRect(rt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), pos, new Vector2(diameter, diameter));
            var bg = go.AddComponent<Image>();
            bg.sprite = UIItemIconFactory.GetBotwThinCircleSprite();
            bg.color = Color.white;

            var ringGo = new GameObject("RingFill");
            ringGo.transform.SetParent(go.transform, false);
            var rRt = ringGo.AddComponent<RectTransform>();
            rRt.anchorMin = Vector2.zero; rRt.anchorMax = Vector2.one;
            rRt.offsetMin = Vector2.zero; rRt.offsetMax = Vector2.zero;
            fillImg = ringGo.AddComponent<Image>();
            fillImg.sprite = _ringSprite;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Radial360;
            fillImg.fillOrigin = (int)Image.Origin360.Top;
            fillImg.color = ringCol;

            var icoGo = new GameObject("SkillIcon");
            icoGo.transform.SetParent(go.transform, false);
            var iRt = icoGo.AddComponent<RectTransform>();
            iRt.anchorMin = Vector2.zero; iRt.anchorMax = Vector2.one;
            float pad = diameter * 0.24f;
            iRt.offsetMin = new Vector2(pad, pad); iRt.offsetMax = new Vector2(-pad, -pad);
            var ico = icoGo.AddComponent<Image>();
            ico.sprite = UIItemIconFactory.GetActionIcon(label.StartsWith("Q") ? "domain_q" : "skill_e");
            ico.color = IvoryText;
            ico.preserveAspect = true;
            ico.raycastTarget = false;

            var skCap = CreateSolidPanel(go.transform, "SkillKeycap", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                new Vector2(0f, 6f), new Vector2(26f, 16f), new Color(0.03f, 0.045f, 0.08f, 0.94f));
            skCap.GetComponent<Image>().raycastTarget = false;
            labelTxt = CreateText(skCap.transform, label.StartsWith("Q") ? "Q" : "E", 10, FontStyle.Bold, SheikahGold, TextAnchor.MiddleCenter);
            labelTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetRect(labelTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return go;
        }

        // 小字号下中文字宽不按字号线性缩放，逐档实测：12 号放得下就用 12，否则一档档减到 9。
        // 按 1 倍画布缩放量：动态字体按缩放后字号向下取整出字形，1 倍时最宽；画布缩放在改尺寸后要过一两帧才同步到文字，
        // 用固定 1 倍就不受这个时序影响，再留 2% 余量
        private string _buffsFitText;
        private float _buffsFitMaxW;
        private void FitBuffsRow(float maxW)
        {
            _buffsFitText = _buffsText.text;
            _buffsFitMaxW = maxW;
            var gen = _buffsText.cachedTextGeneratorForLayout;
            var gs = _buffsText.GetGenerationSettings(Vector2.zero);
            gs.scaleFactor = 1f;
            int fs = 12;
            gs.fontSize = fs;
            float w = gen.GetPreferredWidth(_buffsFitText, gs) * 1.02f;
            while (fs > 9 && w + 28f > maxW)
            {
                gs.fontSize = --fs;
                w = gen.GetPreferredWidth(_buffsFitText, gs) * 1.02f;
            }
            _buffsText.fontSize = fs;
            // 9 号仍放不下（触控 + 界面缩放 120% 时七个增益全开）就折成两行，9 号两行刚好在 24 高内
            _buffsText.horizontalOverflow = w + 28f > maxW ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            var rt = (RectTransform)_buffsRow.transform;
            rt.sizeDelta = new Vector2(Mathf.Clamp(w + 28f, 340f, maxW), 24f);
        }

        // 键帽原来固定 26 宽，「E 战技」「Q 85%」「领域 12s」折到第二行被截掉，只剩首字；按文字加宽
        private static void FitSkillKeycap(Text label)
        {
            if (label == null) return;
            var cap = (RectTransform)label.transform.parent;
            cap.sizeDelta = new Vector2(Mathf.Max(26f, label.preferredWidth + 10f), cap.sizeDelta.y);
        }

        private Image CreateFillBar(Transform parent, Color color)
        {
            var go = new GameObject("Fill");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = _solidRoundedSprite;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private Text CreateText(Transform parent, string content, int size, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        private static void SetRect(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        // ==================== V21 PROCEDURAL LUXURY SPRITES (SILK GLASS + FILIGREE FRAME + 《众生之门》 CREST + VIGNETTE) ====================
        private static Sprite BuildLuxuryGlassPanelSprite(int w, int h, int r)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1); // 0=bottom, 1=top
                // Subtle top specular glass sheen + smooth deep ink gradient
                float grad = Mathf.Lerp(0.84f, 1.0f, ny);
                float topRim = ny > 0.88f ? (ny - 0.88f) * 1.4f : 0f;
                float lum = Mathf.Clamp01(grad + topRim * 0.22f);
                byte cVal = (byte)(lum * 255f);
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (w - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (h - 1 - r)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    px[y * w + x] = new Color32(cVal, cVal, cVal, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r + 2, r + 2, r + 2, r + 2));
        }

        private static Sprite BuildLuxuryGoldFrameSprite(int w, int h, int r)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (w - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (h - 1 - r)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float outerA = Mathf.Clamp01(r - d + 0.5f);
                    float innerA = Mathf.Clamp01((r - 2.0f) - d + 0.5f);
                    float ringA = Mathf.Clamp01(outerA - innerA);

                    // Subtle second inner filigree hairline inset by 4px
                    float inner2O = Mathf.Clamp01((r - 4.2f) - d + 0.5f);
                    float inner2I = Mathf.Clamp01((r - 5.2f) - d + 0.5f);
                    float hairline2 = Mathf.Clamp01(inner2O - inner2I) * 0.36f;

                    // Bright sculpted corner bracket accents in all 4 corners
                    int cx = Mathf.Min(x, w - 1 - x);
                    int cy = Mathf.Min(y, h - 1 - y);
                    bool cornerBracket = outerA > 0.5f && ((cx < 20 && cy < 4) || (cy < 20 && cx < 4));
                    float alpha = Mathf.Clamp01(Mathf.Max(ringA, hairline2) + (cornerBracket ? 0.55f : 0f));
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(22, 22, 22, 22));
        }

        /// <summary>Procedural Chinese-Fantasy 《众生之门》 Radiant Gate Crest Emblem (256x256).</summary>
        private static Sprite BuildGateOfAllBeingsCrestSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            Color gold = new Color(0.98f, 0.85f, 0.50f, 1f);
            Color jade = new Color(0.32f, 0.92f, 0.96f, 1f);

            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half; // -1..1
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float manh = Mathf.Abs(nx) + Mathf.Abs(ny);

                    // Outer celestial double ring + rotated diamond seal
                    float ring1 = Mathf.Clamp01(1f - Mathf.Abs(r - 0.88f) * 32f);
                    float ring2 = Mathf.Clamp01(1f - Mathf.Abs(r - 0.78f) * 44f) * 0.55f;
                    float diamond = Mathf.Clamp01(1f - Mathf.Abs(manh - 0.92f) * 34f) * 0.88f;

                    // Twin Gate Pillars + Arched Lintel ("门" silhouette!)
                    bool inPillarL = Mathf.Abs(nx + 0.25f) < 0.055f && ny > -0.46f && ny < 0.34f;
                    bool inPillarR = Mathf.Abs(nx - 0.25f) < 0.055f && ny > -0.46f && ny < 0.34f;
                    bool inLintel1 = Mathf.Abs(ny - 0.34f) < 0.048f && Mathf.Abs(nx) < 0.42f;
                    bool inLintel2 = Mathf.Abs(ny - 0.22f) < 0.032f && Mathf.Abs(nx) < 0.33f;
                    bool inBase    = Mathf.Abs(ny + 0.46f) < 0.035f && Mathf.Abs(nx) < 0.44f;
                    float gateShape = (inPillarL || inPillarR || inLintel1 || inLintel2 || inBase) ? 1f : 0f;

                    // Radiant central Spirit Orb inside the Gate!
                    float orbDist = Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, -0.04f));
                    float orbCore = Mathf.Clamp01(1f - orbDist * 6.5f);
                    float orbGlow = Mathf.Exp(-orbDist * 3.8f) * 0.55f;

                    float goldA = Mathf.Clamp01(Mathf.Max(ring1, Mathf.Max(ring2, Mathf.Max(diamond, gateShape))));
                    Color col = Color.Lerp(jade, gold, Mathf.Clamp01(goldA / Mathf.Max(0.001f, goldA + orbCore + orbGlow)));
                    float finalA = Mathf.Clamp01(Mathf.Max(goldA, orbCore + orbGlow));
                    px[y * size + x] = new Color32((byte)(col.r * 255f), (byte)(col.g * 255f), (byte)(col.b * 255f), (byte)(finalA * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        /// <summary>Atmospheric cinematic left-fade & letterbox ink vignette for the 《众生之门》 Opening Screen.</summary>
        private static Sprite BuildOpeningVignetteSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1);
                float edgeY = Mathf.Max(Mathf.Clamp01((0.12f - ny) / 0.12f) * 0.62f, Mathf.Clamp01((ny - 0.88f) / 0.12f) * 0.58f);
                for (int x = 0; x < size; x++)
                {
                    float nx = (float)x / (size - 1);
                    float leftT = Mathf.Clamp01(1f - nx / 0.62f);
                    float leftFade = leftT * leftT * (3f - 2f * leftT) * 0.86f;
                    float a = Mathf.Clamp01(Mathf.Max(leftFade, edgeY));
                    px[y * size + x] = new Color32(8, 12, 20, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildHollowBorderSprite(int w, int h, int r, float thickness)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (w - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (h - 1 - r)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float outerA = Mathf.Clamp01(r - d + 0.5f);
                    float innerA = Mathf.Clamp01((r - thickness) - d + 0.5f);
                    float ringA = Mathf.Clamp01(outerA - innerA);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(ringA * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r + 2, r + 2, r + 2, r + 2));
        }

        private static Sprite BuildRoundedRectSprite(int w, int h, int r)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (w - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (h - 1 - r)));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        private static Sprite BuildCircleSprite(int size, bool ringOnly)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            float outer = c - 1.5f;
            float inner = outer * 0.72f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float a = Mathf.Clamp01(outer - d + 0.6f);
                    if (ringOnly) a *= Mathf.Clamp01(d - inner + 0.6f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        /// <summary>Builds a crisp anti-aliased BOTW Heart Container sprite using the classic algebraic heart curve.</summary>
        private static Sprite BuildHeartSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int py = 0; py < size; py++)
            {
                float ny = ((py + 0.5f) / size) * 2.55f - 1.18f;
                for (int pxX = 0; pxX < size; pxX++)
                {
                    float nx = ((pxX + 0.5f) / size) * 2.55f - 1.275f;
                    float q = nx * nx + ny * ny - 1f;
                    float f = q * q * q - nx * nx * ny * ny * ny;
                    float a = Mathf.Clamp01((-f) * 9.0f + 0.5f);
                    // Subtle glossy highlight on top-left lobe for authentic BOTW heart sheen
                    float sheen = (nx < -0.15f && ny > 0.25f) ? 1f : 0.92f;
                    byte cVal = (byte)(sheen * 255f);
                    px[py * size + pxX] = new Color32(cVal, cVal, cVal, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildDamageEdgeSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                    float d = Mathf.Sqrt(nx * nx * 0.85f + ny * ny * 0.85f);
                    float a = Mathf.Pow(Mathf.Clamp01((d - 0.58f) / 0.62f), 1.6f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildMinimapDialSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                    if (d > 1.0f) { px[y * size + x] = new Color32(0, 0, 0, 0); continue; }
                    float discA = Mathf.Clamp01((0.99f - d) * 45f) * 0.86f;
                    float midRing = Mathf.Clamp01(1f - Mathf.Abs(d - 0.54f) * 90f) * 0.25f;
                    float goldOuter = Mathf.Clamp01(1f - Mathf.Abs(d - 0.96f) * 70f) * 0.78f;
                    float goldInner = Mathf.Clamp01(1f - Mathf.Abs(d - 0.90f) * 95f) * 0.34f;
                    float goldMix = Mathf.Clamp01(midRing + goldOuter + goldInner);
                    Color baseCol = new Color(0.036f, 0.052f, 0.082f, 1f);
                    Color goldCol = new Color(0.96f, 0.83f, 0.50f, 1f);
                    Color col = Color.Lerp(baseCol, goldCol, goldMix);
                    px[y * size + x] = new Color32((byte)(col.r * 255f), (byte)(col.g * 255f), (byte)(col.b * 255f), (byte)(Mathf.Clamp01(Mathf.Max(discA, goldMix)) * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildTriangleArrowSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size; // 0 bottom .. 1 top tip
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x + 0.5f) / size - 0.5f) * 2f; // 0 center .. 1 edge
                    float halfW = (1f - ny) * 0.72f;
                    float notch = ny < 0.22f ? Mathf.Clamp01((nx - 0.10f) * 10f) : 1f;
                    float edge = Mathf.Clamp01((halfW - nx) * 14f) * Mathf.Clamp01((ny - 0.08f) * 14f) * Mathf.Clamp01((0.94f - ny) * 14f) * notch;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(edge * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        // 运行时 HUD 构建也会调用（BuildGameplayHUD），不能放在 UNITY_EDITOR 块里，否则打包时编译失败
        private static void AddHudTextContrast(Text txt)
        {
            if (txt == null) return;
            var sh = txt.gameObject.GetComponent<Shadow>() ?? txt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.02f, 0.03f, 0.05f, 0.96f);
            sh.effectDistance = new Vector2(1.2f, -1.2f);
            var ol = txt.gameObject.GetComponent<Outline>() ?? txt.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.02f, 0.03f, 0.05f, 0.88f);
            ol.effectDistance = new Vector2(0.85f, -0.85f);
        }

#if UNITY_EDITOR
        /// <summary>Editor-only visual verification helper: renders live HUD / Bag / Cooking / Map / Dev / Opening / Settings / Mobile Touch UI!</summary>
        public void EditorBuildAndShowPreview(Camera cam, int mode, OpenWorldSaveData sampleSave)
        {
            InitializeLuxurySprites();

            BuildCanvas();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = cam;
            _canvas.planeDistance = 1.2f;

            BuildTitleScreen();
            BuildGameplayHUD();
            BuildModalBackdrop();
            BuildBackpackModal();
            BuildCookingModal();
            BuildWardrobePanel();
            BuildTownNpcModal();
            BuildWorldMapModal();
            BuildDevPanelModal();
            BuildSettingsModal();
            BuildAttributeModal();
            BuildDownedModal();
            BuildBossInviteBanner();
            BuildArrivalBanner();

            // Mode 5: 《众生之门》 Cinematic Opening Screen!
            if (mode == 5)
            {
                _hudRoot.SetActive(false);
                _titleOverlay.SetActive(true);
                if (_titleStartBtnTxt != null) _titleStartBtnTxt.text = "踏 入 众 生 之 门";
                if (_titleQualityImgs[2] != null) _titleQualityImgs[2].color = CardSelected;
                if (_titleQualityTxts[2] != null) _titleQualityTxts[2].color = SheikahGold;
                Canvas.ForceUpdateCanvases();
                return;
            }

            _titleOverlay.SetActive(false);
            _hudRoot.SetActive(true);

            // Populate crisp live preview state (7.5/10 hearts, 84% satiety, 2 active food buffs, stamina wheel & interact prompt!)
            for (int i = 0; i < HeartCount; i++)
                _heartFills[i].fillAmount = Mathf.Clamp01(7.6f - i);
            _hpNumericText.text = "168 / 220";
            _hungerFill.fillAmount = 0.84f;
            _hungerText.text = "饱食 84%";
            if (_spiritFill != null) _spiritFill.fillAmount = 0.86f;
            if (_spiritText != null) _spiritText.text = "灵力 142/165";
            _goldStatsText.text = $"{sampleSave.gold} 金  ·  Lv.{sampleSave.level} {GameCatalog.GetRaceName(sampleSave.race)}  ·  +{sampleSave.freeAttrPoints}点";
            _buffsRow.SetActive(true);
            _buffsText.text = "攻+35% 54s   |   速+28% 42s";
            _staminaWheelRoot.SetActive(false);
            _staminaWheelFill.fillAmount = 0.68f;
            _interactPill.SetActive(false);
            _interactText.text = "[F] 交互";
            if (_quickEatBtnText != null) _quickEatBtnText.text = "H 进食 ×2";
            if (_bagBtnText != null) _bagBtnText.text = "B 背包 (15)";
            var pSys = GameCatalog.GetSystemDef(ElementClassId.Kongjian);
            if (_sysCardTitle != null)
            {
                _sysCardTitle.color = pSys.color;
                _sysCardTitle.text = $"【{pSys.name}】· 双灵质";
                if (_sysCardDetailPopup != null) _sysCardDetailPopup.SetActive(false);
                _stanceBgs[0].color = CardSelected;
                _skillEFill.color = pSys.color;
                _skillQFill.color = SheikahCyan;
                _skillQLabel.text = "Q";
            }

            var player = Object.FindFirstObjectByType<AAACombatController>();
            if (player != null)
            {
                var saveProp = typeof(AAACombatController).GetProperty("Save");
                saveProp?.SetValue(player, sampleSave);
                var instProp = typeof(AAACombatController).GetProperty("Instance");
                instProp?.SetValue(null, player);
                player.hp = 168f; player.maxHp = 220f;
            }

            if (mode == 1)
            {
                _bagOpen = true;
                _bagTab = BagCategory.Ingredient;
                _selKind = BagSelectionKind.BagItem;
                _selIntId = (int)ItemId.Sunshroom;
                RefreshBackpackUI();
                _bagModal.SetActive(true);
            }
            else if (mode == 2)
            {
                _cookingOpen = true;
                _potSlots.Clear();
                _potSlots.Add(ItemId.RawMeat);
                _potSlots.Add(ItemId.Sunshroom);
                _potSlots.Add(ItemId.Apple);
                RefreshCookingUI();
                _cookingModal.SetActive(true);
            }
            else if (mode == 3)
            {
                sampleSave.unlockedWaypoints = new List<string> { "wp_gate", "wp_lake", "wp_forest", "wp_mirror_spire", "wp_dragonspine_n", "wp_celestial_spire", "wp_jade_citadel" };
                _mapModalOpen = true;
                RebuildMapRows();
                _mapModal.SetActive(true);
            }
            else if (mode == 4)
            {
                if (player != null)
                {
                    player.devModeEnabled = true;
                    player.isDevFlying = true;
                    player.devGodMode = true;
                    player.devFlightSpeedIndex = 2;
                }
                _devModalOpen = true;
                RefreshDevPanelUI();
                _devModal.SetActive(true);
            }
            else if (mode == 6) // Mode 6: 4-Tab Luxury Settings Panel (Tab 0: Graphics & Performance Optimization!)
            {
                _settingsUI.Open(0);
            }
            else if (mode == 8) // Mode 8: 4-Tab Luxury Settings Panel (Tab 1: Mobile Touch & Controls Adaptation!)
            {
                _settingsUI.Open(1);
            }
            else if (mode == 7) // Mode 7: Full Mobile Touch Adaptation HUD (Virtual Joystick + Right-Thumb Combat Arc!)
            {
                ApplyResponsiveLayoutSettings(sampleSave.settings, true);
                if (_objectiveText != null) _objectiveText.text = "探索旷野采集食材 · 靠近目标点击右侧浮现交互钮";
                if (_touchUI != null) _touchUI.SetEditorPreviewShowcase();
            }
            else if (mode == 9) // Mode 9: Mobile Downed State + Universal Revive Button + Dual Interactive Modal!
            {
                ApplyResponsiveLayoutSettings(sampleSave.settings, true);
                if (_interactPill != null) _interactPill.SetActive(false);
                if (_objectiveText != null) _objectiveText.text = "✦ 倒地状态 · 点击右下【灵力复苏】攻击键或浮窗按钮自救";
                if (_touchUI != null) _touchUI.SetEditorDownedShowcase();
                if (_downedModal != null)
                {
                    _downedModal.SetActive(true);
                    _downedText.text = "重伤倒地（绝不删号）· 剩余 24.5s\n伙伴正赶来救援 (42%) · 点右下【攻击键】或下方按钮复苏";
                    if (_downedReviveBtnText != null) _downedReviveBtnText.text = "✦ 灵力复苏 (消耗20灵石)";
                }
            }
            else if (mode == 10) // Mode 10: Official 《罗小黑战记 / 众生之门》 Attribute & Spiritual Space Panel!
            {
                sampleSave.race = RaceId.Human;
                sampleSave.level = 5;
                sampleSave.statVitality = 4; sampleSave.statMight = 5; sampleSave.statSpirit = 6;
                sampleSave.statAgility = 5; sampleSave.statPerception = 4; sampleSave.statTenacity = 3;
                sampleSave.freeAttrPoints = 6;
                sampleSave.hasDualSpiritSpace = true;
                sampleSave.dualYuling = YulingSubElement.Huo;
                sampleSave.innateSystem = ElementClassId.Kongjian;
                sampleSave.elementClass = ElementClassId.Yuling;
                sampleSave.yulingElement = YulingSubElement.Jin;
                sampleSave.systemMasteryXp = new int[] { 240, 180, 120, 90, 60, 120 };
                _attrModalOpen = true;
                RefreshAttributeModal();
                _attrModal.SetActive(true);
            }

            if ((mode == 0 || mode == 7) && _minimapRoot != null)
            {
                int bIdx = 0;
                PlaceMinimapBlip(ref bIdx, new Vector3(0f, 0f, -14f), 175f, 62f / 175f, SheikahCyan, 8.5f);
                PlaceMinimapBlip(ref bIdx, new Vector3(18f, 0f, 4f), 175f, 62f / 175f, SatietyAmber, 7.0f);
                PlaceMinimapBlip(ref bIdx, new Vector3(-22f, 0f, -24f), 175f, 62f / 175f, WildEmerald, 6.0f);
                PlaceMinimapBlip(ref bIdx, new Vector3(56f, 0f, -28f), 175f, 62f / 175f, HeartCrimson, 6.5f);
                PlaceMinimapBlip(ref bIdx, new Vector3(64f, 0f, -22f), 175f, 62f / 175f, HeartCrimson, 6.5f);
                PlaceMinimapBlip(ref bIdx, new Vector3(-68f, 0f, 52f), 175f, 62f / 175f, new Color(1f, 0.48f, 0.22f, 0.95f), 8.5f);
            }
            SyncModalVisibilityState();
            Canvas.ForceUpdateCanvases();
        }

        public void EditorDestroyPreviewCanvas()
        {
            if (_canvas != null) Object.DestroyImmediate(_canvas.gameObject);
        }
#endif
    }
}
