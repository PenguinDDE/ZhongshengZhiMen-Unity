using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// V21 Full Mobile Touch Controls System for 《众生之门》:
    /// - Ergonomic Left Virtual Joystick (supports both Fixed Bottom-Left and Dynamic Floating Touch, push-to-sprint halo!)
    /// - True Multi-Touch Right-Half Camera Orbit Pad (completely decoupled from buttons & joystick!)
    /// - Genshin / Wuthering Waves inspired Right-Thumb Combat & Skill Arc:
    ///   Primary Attack, Jump/Glide/Climb-Leap, Dodge/Dash/Drop, E Skill (live radial CD), Q Ultimate (charge halo),
    ///   Lock-On, Smart Context Interact Pill, Dev Flight Ascend/Descend, and Bottom-Center 6-System Quick Switcher!
    /// - Live customizable via Settings: Joystick Scale, Button Scale, Opacity, Fixed/Dynamic mode, SafeArea insets.
    /// - Works natively with Android/iOS multi-touch AND with mouse testing on PC when Control Mode = 手机触控!
    /// </summary>
    public class MobileTouchControlsUI : MonoBehaviour
    {
        public static MobileTouchControlsUI Instance { get; private set; }

        public Vector2 MoveAxis { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool JumpDown { get; private set; }
        public bool JumpHeld { get; private set; }
        public bool FlyUpHeld { get; private set; }
        public bool FlyDownHeld { get; private set; }

        private Vector2 _pendingLookDelta;
        private bool _touchVisible;
        private bool _dynamicJoystick;
        private float _joyScale = 1f;
        private RectTransform _dockRt;
        private const float DockButtonGap = 5f;
        private Vector2 _fitSize = new Vector2(-1f, -1f);
        private float _btnScale = 1f;
        private float _opacity = 0.85f;
        private bool _previewMode;

        private GameObject _root;
        private CanvasGroup _canvasGroup;
        private RectTransform _joyAreaRt;
        private RectTransform _joyRingRt;
        private RectTransform _joyKnobRt;
        private Image _joySprintHalo;
        private Vector2 _joyDefaultCenter;

        private RectTransform _actionArcRt;
        private GameObject _flightBtnsRoot;
        private GameObject _smartInteractBtn;
        private Text _smartInteractTxt;
        private Text _jumpBtnLabel;
        private Text _dodgeBtnLabel;
        private Text _attackBtnLabel;
        private Image _attackBtnBg;
        private Image _attackBtnRing;
        private Image _attackBtnIcon;
        private Image _parryBtnBg;
        private Image _parryBtnRing;
        private Text _parryBtnLabel;
        private Text _bowBtnLabel;
        private Text _arrowBtnLabel;
        private GameObject _touchShootBtn;
        private float _atkHoldStart = -1f;
        private Image _touchEFill, _touchQFill, _touchEIcon, _touchQIcon;
        private Text _touchELabel, _touchQLabel;
        private readonly Image[] _touchStanceBgs = new Image[6];
        private readonly Text[] _touchStanceTxts = new Text[6];

        private Font _font;
        private Sprite _circleSprite;
        private Sprite _ringSprite;
        private Sprite _thinRingSprite;
        private Sprite _joyDialSprite;
        private Sprite _pillSprite;
        private Sprite _borderSprite;

        private static readonly Color ObsidianFrost = new Color(0.10f, 0.11f, 0.09f, 0.44f);
        private static readonly Color ChampagneGold = new Color(0.87f, 0.76f, 0.49f, 1f);
        private static readonly Color JadeCyan      = new Color(0.45f, 0.82f, 0.67f, 1f);
        private static readonly Color EmeraldGlow   = new Color(0.45f, 0.82f, 0.67f, 1f);
        private static readonly Color IvoryText     = new Color(0.96f, 0.94f, 0.88f, 1f);

        private void Awake()
        {
            Instance = this;
        }

        public Vector2 ConsumeLookDelta()
        {
            Vector2 d = _pendingLookDelta;
            _pendingLookDelta = Vector2.zero;
            return d;
        }

        public void ClearFrameEdges()
        {
            JumpDown = false;
        }

        internal void AddLookDelta(Vector2 delta)
        {
            _pendingLookDelta += delta;
        }

        internal void SetJoystickVector(Vector2 norm)
        {
            MoveAxis = Vector2.ClampMagnitude(norm, 1f);
            SprintHeld = MoveAxis.sqrMagnitude >= 0.84f;
            if (_joySprintHalo != null)
            {
                Color c = ChampagneGold;
                c.a = SprintHeld ? 0.92f : 0.22f;
                _joySprintHalo.color = c;
            }
        }

        public void Build(Transform safeParent, Font font, Sprite circle, Sprite ring, Sprite pill, Sprite border)
        {
            _font = font;
            _circleSprite = circle;
            _ringSprite = ring;
            _thinRingSprite = BuildRefinedRingSprite(128, 0.89f, 0.99f);
            _joyDialSprite = BuildLuxuryJoystickDialSprite(256);
            _pillSprite = pill;
            _borderSprite = border;

            _root = new GameObject("MobileTouchControlsRoot");
            _root.transform.SetParent(safeParent, false);
            var rootRt = _root.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            _canvasGroup = _root.AddComponent<CanvasGroup>();
            _canvasGroup.alpha = _opacity;

            // 1. RIGHT-HALF TRANSPARENT CAMERA LOOK PAD (behind buttons so buttons take priority!)
            var lookGo = new GameObject("TouchCameraLookPad");
            lookGo.transform.SetParent(_root.transform, false);
            var lookRt = lookGo.AddComponent<RectTransform>();
            lookRt.anchorMin = new Vector2(0.42f, 0f);
            lookRt.anchorMax = new Vector2(1f, 0.86f);
            lookRt.offsetMin = Vector2.zero;
            lookRt.offsetMax = Vector2.zero;
            var lookImg = lookGo.AddComponent<Image>();
            lookImg.color = new Color(0f, 0f, 0f, 0.001f); // Transparent raycast catcher
            lookImg.raycastTarget = true;
            lookGo.AddComponent<TouchCameraPadHandler>().owner = this;

            // 2. LEFT VIRTUAL JOYSTICK AREA (Bottom-Left 42% of screen catches touch when dynamic, or fixed ring!)
            var joyArea = new GameObject("VirtualJoystickZone");
            joyArea.transform.SetParent(_root.transform, false);
            _joyAreaRt = joyArea.AddComponent<RectTransform>();
            _joyAreaRt.anchorMin = new Vector2(0f, 0f);
            _joyAreaRt.anchorMax = new Vector2(0.40f, 0.56f);
            _joyAreaRt.offsetMin = Vector2.zero;
            _joyAreaRt.offsetMax = Vector2.zero;
            var areaImg = joyArea.AddComponent<Image>();
            areaImg.color = new Color(0f, 0f, 0f, 0.001f);
            areaImg.raycastTarget = true;

            var joyRingGo = new GameObject("JoystickRing");
            joyRingGo.transform.SetParent(joyArea.transform, false);
            _joyRingRt = joyRingGo.AddComponent<RectTransform>();
            _joyRingRt.anchorMin = new Vector2(0f, 0f);
            _joyRingRt.anchorMax = new Vector2(0f, 0f);
            _joyRingRt.pivot = new Vector2(0.5f, 0.5f);
            _joyDefaultCenter = new Vector2(158f, 154f);
            _joyRingRt.anchoredPosition = _joyDefaultCenter;
            _joyRingRt.sizeDelta = new Vector2(196f, 196f);
            var ringBg = joyRingGo.AddComponent<Image>();
            ringBg.sprite = UIItemIconFactory.GetCleanJoystickRingSprite();
            ringBg.color = new Color(1f, 1f, 1f, 0.92f);
            ringBg.raycastTarget = false;

            var haloGo = new GameObject("SprintHalo");
            haloGo.transform.SetParent(joyRingGo.transform, false);
            var hRt = haloGo.AddComponent<RectTransform>();
            hRt.anchorMin = Vector2.zero; hRt.anchorMax = Vector2.one;
            hRt.offsetMin = new Vector2(-4f, -4f); hRt.offsetMax = new Vector2(4f, 4f);
            _joySprintHalo = haloGo.AddComponent<Image>();
            _joySprintHalo.sprite = _thinRingSprite;
            _joySprintHalo.color = new Color(ChampagneGold.r, ChampagneGold.g, ChampagneGold.b, 0.45f);
            _joySprintHalo.raycastTarget = false;

            var knobGo = new GameObject("JoystickKnob");
            knobGo.transform.SetParent(joyRingGo.transform, false);
            _joyKnobRt = knobGo.AddComponent<RectTransform>();
            _joyKnobRt.anchorMin = new Vector2(0.5f, 0.5f);
            _joyKnobRt.anchorMax = new Vector2(0.5f, 0.5f);
            _joyKnobRt.pivot = new Vector2(0.5f, 0.5f);
            _joyKnobRt.anchoredPosition = Vector2.zero;
            _joyKnobRt.sizeDelta = new Vector2(76f, 76f);
            var knobImg = knobGo.AddComponent<Image>();
            knobImg.sprite = UIItemIconFactory.GetCleanJoystickKnobSprite();
            knobImg.color = Color.white;
            knobImg.raycastTarget = false;

            var joyHandler = joyArea.AddComponent<VirtualJoystickHandler>();
            joyHandler.owner = this;
            joyHandler.areaRt = _joyAreaRt;
            joyHandler.ringRt = _joyRingRt;
            joyHandler.knobRt = _joyKnobRt;
            joyHandler.defaultCenter = _joyDefaultCenter;

            // 3. RIGHT-THUMB ERGONOMIC COMBAT & SKILL ARC (Genshin / Wuthering Waves frosted glass vector icons)
            var arcGo = new GameObject("RightThumbCombatArc");
            arcGo.transform.SetParent(_root.transform, false);
            _actionArcRt = arcGo.AddComponent<RectTransform>();
            _actionArcRt.anchorMin = new Vector2(1f, 0f);
            _actionArcRt.anchorMax = new Vector2(1f, 0f);
            _actionArcRt.pivot = new Vector2(1f, 0f);
            _actionArcRt.anchoredPosition = new Vector2(-28f, 32f);
            _actionArcRt.sizeDelta = new Vector2(410f, 360f);

            // Primary Large Attack Button (Bottom-Right thumb center — tap light / hold >= 0.28s heavy / Bow Aim+Shoot in bow mode / instant revive when downed!)
            var atkBtn = CreateRoundTouchButton(_actionArcRt, "Btn_Attack", "", new Vector2(-88f, 90f), 112f,
                new Color(0.14f, 0.12f, 0.08f, 0.88f), ChampagneGold, 13,
                () =>
                {
                    var ctrl = AAACombatController.Instance;
                    if (ctrl == null) return;
                    if (ctrl.isDowned)
                    {
                        _atkHoldStart = -1f;
                        ctrl.TriggerTouchAttack();
                    }
                    else if (ctrl.Archery != null && ctrl.Archery.isBowMode)
                    {
                        _atkHoldStart = -2f;
                        ctrl.Archery.BeginTouchAim();
                    }
                    else
                    {
                        _atkHoldStart = Time.unscaledTime;
                    }
                },
                () =>
                {
                    var ctrl = AAACombatController.Instance;
                    if (_atkHoldStart < -1.5f)
                    {
                        _atkHoldStart = -1f;
                        ctrl?.Archery?.ReleaseTouchAim();
                        return;
                    }
                    if (_atkHoldStart < 0f) return;
                    float held = Time.unscaledTime - _atkHoldStart;
                    _atkHoldStart = -1f;
                    if (ctrl == null) return;
                    if (held >= 0.28f) ctrl.TriggerTouchHeavyAttack();
                    else ctrl.TriggerTouchAttack();
                }, "sword");
            var atkHandler = atkBtn.GetComponent<TouchPressButtonHandler>();
            if (atkHandler != null)
            {
                atkHandler.lookOwner = this;
                atkHandler.forwardDragToLook = true;
                // 系统取消触摸（来电、下拉通知栏等）不出招、不放箭：只撤掉蓄力和拉弓。
                atkHandler.onCancel = () =>
                {
                    _atkHoldStart = -1f;
                    var ar = AAACombatController.Instance != null ? AAACombatController.Instance.Archery : null;
                    if (ar != null) ar.touchAimHeld = false;
                };
            }
            _attackBtnBg = atkBtn.GetComponent<Image>();
            _attackBtnLabel = atkBtn.GetComponentInChildren<Text>();
            var atkRingTr = atkBtn.transform.Find("Ring");
            if (atkRingTr != null) _attackBtnRing = atkRingTr.GetComponent<Image>();
            var atkIconTr = atkBtn.transform.Find("VectorIcon");
            if (atkIconTr != null) _attackBtnIcon = atkIconTr.GetComponent<Image>();

            // Dodge / Dash / Climb-Drop Button
            var dodgeBtn = CreateRoundTouchButton(_actionArcRt, "Btn_Dodge", "", new Vector2(-218f, 62f), 74f,
                ObsidianFrost, JadeCyan, 11,
                () => AAACombatController.Instance?.TriggerTouchDodge(), null, "dash");
            _dodgeBtnLabel = dodgeBtn.GetComponentInChildren<Text>();

            // Jump / Glide / Climb-Leap Button
            var jumpBtn = CreateRoundTouchButton(_actionArcRt, "Btn_Jump", "", new Vector2(-48f, 224f), 74f,
                ObsidianFrost, EmeraldGlow, 11,
                () => { JumpDown = true; JumpHeld = true; },
                () => { JumpHeld = false; }, "jump");
            _jumpBtnLabel = jumpBtn.GetComponentInChildren<Text>();

            // Elemental Skill Button (Upper-Left of Attack with refined radial cooldown ring!)
            var skillEGo = CreateRoundSkillTouchButton(_actionArcRt, "Btn_SkillE", "", new Vector2(-146f, 268f), 76f, JadeCyan,
                () => AAACombatController.Instance?.CastElementalSkillE(), out _touchEFill, out _touchELabel, "skill_e");
            var eIconTr = skillEGo.transform.Find("VectorIcon");
            if (eIconTr != null) _touchEIcon = eIconTr.GetComponent<Image>();

            // Ultimate / Entity Domain Button (Top Arc with champagne-gold glow ring!)
            var skillQGo = CreateRoundSkillTouchButton(_actionArcRt, "Btn_SkillQ", "", new Vector2(-252f, 264f), 84f, ChampagneGold,
                () => AAACombatController.Instance?.UnleashEntityDomainQ(), out _touchQFill, out _touchQLabel, "domain_q");
            var qIconTr = skillQGo.transform.Find("VectorIcon");
            if (qIconTr != null) _touchQIcon = qIconTr.GetComponent<Image>();

            // Spirit Parry / Deflect Button
            var parryBtn = CreateRoundTouchButton(_actionArcRt, "Btn_Parry", "", new Vector2(-202f, 168f), 68f,
                ObsidianFrost, ChampagneGold, 11,
                () => AAACombatController.Instance?.TriggerTouchParry(), null, "parry");
            _parryBtnBg = parryBtn.GetComponent<Image>();
            _parryBtnLabel = parryBtn.GetComponentInChildren<Text>();
            var parryRingTr = parryBtn.transform.Find("Ring");
            if (parryRingTr != null) _parryBtnRing = parryRingTr.GetComponent<Image>();

            // Target Lock-On compact button (generous arc clearance from Skill Q)
            CreateRoundTouchButton(_actionArcRt, "Btn_LockOn", "", new Vector2(-346f, 248f), 54f,
                ObsidianFrost, IvoryText, 10,
                () => AAACombatController.Instance?.TriggerTouchLockOn(), null, "lockon");

            // BOTW Mobile Archery Controls (Bow Stance toggle & Arrow Cycle — Btn_Attack morphs to Aim/Shoot in Bow Mode!)
            var bowBtn = CreateRoundTouchButton(_actionArcRt, "Btn_BowMode", "", new Vector2(-304f, 152f), 58f,
                ObsidianFrost, ChampagneGold, 10,
                () => AAACombatController.Instance?.Archery?.ToggleBowMode(), null, "bow");
            _bowBtnLabel = bowBtn.GetComponentInChildren<Text>();

            var arrowBtn = CreateRoundTouchButton(_actionArcRt, "Btn_CycleArrow", "", new Vector2(-304f, 80f), 54f,
                ObsidianFrost, JadeCyan, 10,
                () => AAACombatController.Instance?.Archery?.CycleArrowType(1), null, "arrow");
            var arrowPill = new GameObject("ArrowTypePill");
            arrowPill.transform.SetParent(arrowBtn.transform, false);
            var apRt = arrowPill.AddComponent<RectTransform>();
            apRt.anchorMin = new Vector2(0.5f, 0f); apRt.anchorMax = new Vector2(0.5f, 0f);
            apRt.pivot = new Vector2(0.5f, 1f);
            apRt.anchoredPosition = new Vector2(0f, -2f);
            apRt.sizeDelta = new Vector2(44f, 16f);
            var apImg = arrowPill.AddComponent<Image>();
            apImg.color = new Color(0.06f, 0.065f, 0.055f, 0.88f);
            apImg.raycastTarget = false;
            _arrowBtnLabel = CreateLabel(arrowPill.transform, "灵箭", 10, FontStyle.Bold, ChampagneGold);
            _touchShootBtn = null;

            // Context-Aware Smart Interact Button (clean mid-right breathing room clear of Dock & SkillE!)
            _smartInteractBtn = new GameObject("Btn_SmartInteract");
            _smartInteractBtn.transform.SetParent(_root.transform, false);
            var siRt = _smartInteractBtn.AddComponent<RectTransform>();
            siRt.anchorMin = new Vector2(0.66f, 0.44f);
            siRt.anchorMax = new Vector2(0.66f, 0.44f);
            siRt.pivot = new Vector2(0.5f, 0.5f);
            siRt.anchoredPosition = new Vector2(60f, 0f);
            siRt.sizeDelta = new Vector2(268f, 52f);
            var siImg = _smartInteractBtn.AddComponent<Image>();
            siImg.sprite = UIItemIconFactory.GetBotwSlotTileSprite();
            siImg.type = Image.Type.Sliced;
            siImg.color = new Color(0.08f, 0.09f, 0.075f, 0.82f);
            var siBrd = new GameObject("TopBotHairline");
            siBrd.transform.SetParent(_smartInteractBtn.transform, false);
            var sbRt = siBrd.AddComponent<RectTransform>();
            sbRt.anchorMin = Vector2.zero; sbRt.anchorMax = Vector2.one;
            sbRt.offsetMin = Vector2.zero; sbRt.offsetMax = Vector2.zero;
            var sbImg = siBrd.AddComponent<Image>();
            sbImg.sprite = UIItemIconFactory.GetBotwCornerBracketSprite();
            sbImg.type = Image.Type.Sliced;
            sbImg.color = ChampagneGold;
            sbImg.raycastTarget = false;
            var siBtn = _smartInteractBtn.AddComponent<Button>();
            siBtn.targetGraphic = siImg;
            siBtn.onClick.AddListener(() => AAACombatController.Instance?.TriggerInteract());
            _smartInteractTxt = CreateLabel(_smartInteractBtn.transform, "交互", 15, FontStyle.Bold, ChampagneGold);
            _smartInteractBtn.SetActive(false);

            // Dev Flight Ascend / Descend touch controls (auto-visible ONLY when Dev Flight is active!)
            // 放在弓箭两键左侧的空档：原位置 (-280, 224) 的「下降」与锁定键交叠 38×48、与大招键交叠 7×70，按锁定会触发下降
            _flightBtnsRoot = new GameObject("TouchFlightVertical");
            _flightBtnsRoot.transform.SetParent(_actionArcRt, false);
            var flRt = _flightBtnsRoot.AddComponent<RectTransform>();
            flRt.anchorMin = new Vector2(1f, 0f); flRt.anchorMax = new Vector2(1f, 0f);
            flRt.pivot = new Vector2(1f, 0f);
            flRt.anchoredPosition = new Vector2(-398f, 82f);
            flRt.sizeDelta = new Vector2(84f, 160f);
            CreateRoundTouchButton(flRt, "Btn_FlyUp", "▲\n上升", new Vector2(-42f, 118f), 70f,
                new Color(0.08f, 0.22f, 0.28f, 0.90f), JadeCyan, 13,
                () => FlyUpHeld = true, () => FlyUpHeld = false);
            CreateRoundTouchButton(flRt, "Btn_FlyDown", "▼\n下降", new Vector2(-42f, 38f), 70f,
                new Color(0.08f, 0.14f, 0.22f, 0.90f), ChampagneGold, 13,
                () => FlyDownHeld = true, () => FlyDownHeld = false);
            _flightBtnsRoot.SetActive(false);

            // 4. RIGHT-EDGE VERTICAL 6-SYSTEM SWITCHER (clear of bottom OS home-swipe zone, quest tracker & right thumb arc!)
            var dockGo = new GameObject("TouchSixSystemDock");
            dockGo.transform.SetParent(_root.transform, false);
            var dockRt = dockGo.AddComponent<RectTransform>();
            _dockRt = dockRt;
            dockRt.anchorMin = new Vector2(1f, 0.52f);
            dockRt.anchorMax = new Vector2(1f, 0.52f);
            dockRt.pivot = new Vector2(1f, 0.5f);
            dockRt.anchoredPosition = new Vector2(-24f, 12f);
            dockRt.sizeDelta = new Vector2(96f, 246f);
            string[] shortNames = { "空间", "御灵", "生灵", "锁御", "造物", "心灵" };
            for (int i = 0; i < 6; i++)
            {
                int idx = i;
                var bGo = new GameObject($"TouchSys_{i}");
                bGo.transform.SetParent(dockGo.transform, false);
                var bRt = bGo.AddComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0f, 1f); bRt.anchorMax = new Vector2(1f, 1f);
                bRt.pivot = new Vector2(0.5f, 1f);
                bRt.anchoredPosition = new Vector2(0f, -i * 41f);
                bRt.sizeDelta = new Vector2(0f, 41f - DockButtonGap);
                var bImg = bGo.AddComponent<Image>();
                bImg.sprite = UIItemIconFactory.GetBotwSlotTileSprite();
                bImg.type = Image.Type.Sliced;
                bImg.color = new Color(0.09f, 0.10f, 0.085f, 0.68f);

                var accGo = new GameObject("Accent");
                accGo.transform.SetParent(bGo.transform, false);
                var accRt = accGo.AddComponent<RectTransform>();
                accRt.anchorMin = new Vector2(0f, 0f); accRt.anchorMax = new Vector2(0f, 1f);
                accRt.pivot = new Vector2(0f, 0.5f);
                accRt.anchoredPosition = new Vector2(4f, 0f);
                accRt.sizeDelta = new Vector2(3f, -10f);
                var accImg = accGo.AddComponent<Image>();
                accImg.color = GameCatalog.GetClassColor((ElementClassId)idx);
                accImg.raycastTarget = false;

                var btn = bGo.AddComponent<Button>();
                btn.targetGraphic = bImg;
                btn.onClick.AddListener(() => AAACombatController.Instance?.SwitchElement((ElementClassId)idx));
                var btnLbl = CreateLabel(bGo.transform, shortNames[i], 13, FontStyle.Bold, IvoryText);
                _touchStanceBgs[i] = bImg;
                _touchStanceTxts[i] = btnLbl;
            }

            _root.SetActive(false);
        }

        public void ApplySettings(GameSettingsData s, bool showTouchControls)
        {
            _touchVisible = showTouchControls;
            if (s != null)
            {
                _dynamicJoystick = s.dynamicJoystick;
                _joyScale = Mathf.Clamp(s.joystickScale, 0.75f, 1.35f);
                _btnScale = Mathf.Clamp(s.touchButtonScale, 0.75f, 1.35f);
                _opacity = Mathf.Clamp(s.touchOpacity, 0.35f, 1.0f);
            }
            if (_canvasGroup != null) _canvasGroup.alpha = _opacity;
            if (_joyRingRt != null) _joyRingRt.localScale = Vector3.one * _joyScale;
            _fitSize = new Vector2(-1f, -1f);   // 按键弧缩放和避让由 LateUpdate 按画布尺寸重算
            var jh = _joyAreaRt != null ? _joyAreaRt.GetComponent<VirtualJoystickHandler>() : null;
            if (jh != null) jh.dynamicMode = _dynamicJoystick;
            SyncVisibility();
        }

        // CanvasScaler 在 Update 更新。等新的安全区尺寸生效，再把六系按钮放在按键弧与任务栏之间。
        private void LateUpdate()
        {
            if (_root == null || !_root.activeInHierarchy || _actionArcRt == null || _dockRt == null) return;
            Vector2 size = ((RectTransform)_root.transform).rect.size;
            if (size == _fitSize) return;
            _fitSize = size;
            const float gap = 8f;
            float arcBottom = _actionArcRt.anchoredPosition.y;
            float dockTopLimit = size.y - AAACanvasHUD.TouchQuestBottomInset - gap;
            float dockHeight = _dockRt.rect.height;
            float s = Mathf.Clamp((dockTopLimit - dockHeight - gap - arcBottom) / 261f, 0.75f, _btnScale);
            _actionArcRt.localScale = Vector3.one * s;

            // 小号布局下 E 键也可能伸进六系栏。按键都锚在弧的右下角，坐标和缩放可直接换算。
            float dockLeft = _dockRt.anchoredPosition.x - _dockRt.rect.width;
            float dockBottomLimit = arcBottom;
            for (int i = 0; i < _actionArcRt.childCount; i++)
            {
                var child = (RectTransform)_actionArcRt.GetChild(i);
                float right = _actionArcRt.anchoredPosition.x + (child.anchoredPosition.x + child.rect.xMax) * s;
                if (right > dockLeft)
                    dockBottomLimit = Mathf.Max(dockBottomLimit, arcBottom + (child.anchoredPosition.y + child.rect.yMax) * s);
            }
            dockBottomLimit += gap;
            // 最后一键下方还有一格空隙。仅在最小按键弧仍放不下时，才缩小六系栏。
            float buttonSpan = dockHeight - DockButtonGap;
            float dockScale = Mathf.Clamp01((dockTopLimit - dockBottomLimit) / buttonSpan);
            _dockRt.localScale = Vector3.one * dockScale;
            float halfHeight = dockHeight * dockScale * 0.5f;
            float anchorY = size.y * _dockRt.anchorMin.y;
            float dockTop = Mathf.Clamp(anchorY + 12f + halfHeight, dockBottomLimit + buttonSpan * dockScale, dockTopLimit);
            _dockRt.anchoredPosition = new Vector2(_dockRt.anchoredPosition.x, dockTop - halfHeight - anchorY);
            if (_smartInteractBtn != null)
            {
                // 交互按钮底边放到大招键顶（32+306s）上方 8；右缘让出触控模式下的连击面板（距右 330）
                var siRt = (RectTransform)_smartInteractBtn.transform;
                siRt.anchoredPosition = new Vector2(Mathf.Min(60f, size.x * 0.34f - 472f),
                    Mathf.Max(0f, 32f + 306f * s + 8f + 26f - size.y * 0.44f));
            }
        }

        private readonly Vector3[] _corners = new Vector3[4];

        // 右手按键弧的最左缘（开发者飞行时连同左侧升降键），换算成 space 里距左边的距离；触控没显示时返回 +∞
        public float RightClusterLeftEdge(RectTransform space)
        {
            if (_root == null || !_root.activeInHierarchy || _actionArcRt == null || space == null) return float.PositiveInfinity;
            _actionArcRt.GetWorldCorners(_corners);
            float edge = space.InverseTransformPoint(_corners[0]).x;
            if (_flightBtnsRoot != null && _flightBtnsRoot.activeInHierarchy)
            {
                ((RectTransform)_flightBtnsRoot.transform).GetWorldCorners(_corners);
                edge = Mathf.Min(edge, space.InverseTransformPoint(_corners[0]).x);
            }
            return edge - space.rect.xMin;
        }

        public void SyncVisibility()
        {
            if (_root == null) return;
            if (_previewMode)
            {
                _root.SetActive(true);
                return;
            }
            var c = AAACombatController.Instance;
            bool hudOk = c != null && c.hasEnteredWorld && (AAACanvasHUD.Instance == null || !AAACanvasHUD.Instance.IsAnyModalOpen);
            bool active = _touchVisible && hudOk;
            if (_root.activeSelf != active)
            {
                _root.SetActive(active);
                if (!active)
                {
                    MoveAxis = Vector2.zero;
                    SprintHeld = false;
                    JumpHeld = false;
                    FlyUpHeld = false;
                    FlyDownHeld = false;
                    // 隐藏时手指抬起收不到 OnPointerUp：按住中的攻击蓄力和弓箭瞄准在这里撤掉，不放箭。
                    _atkHoldStart = -1f;
                    if (c != null && c.Archery != null) c.Archery.touchAimHeld = false;
                    // 弹层期间镜头不消费拖动量，留下的余量会在关弹层后第一帧一次性转过去。
                    _pendingLookDelta = Vector2.zero;
                }
            }
        }

        public void SyncLiveCombatState(AAACombatController c)
        {
            if (_root == null || !_root.activeSelf || c == null || c.Save == null) return;
            var s = c.Save;

            if (_attackBtnLabel != null)
            {
                if (c.isDowned)
                {
                    _attackBtnLabel.text = "复苏";
                    _attackBtnLabel.fontSize = 13;
                    if (_attackBtnBg != null) _attackBtnBg.color = new Color(0.08f, 0.34f, 0.34f, 0.96f);
                    if (_attackBtnRing != null)
                    {
                        float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 6f);
                        _attackBtnRing.color = new Color(JadeCyan.r, JadeCyan.g, JadeCyan.b, pulse);
                    }
                }
                else if (c.TryFindFinisherTarget(4.8f) != null)
                {
                    _attackBtnLabel.text = "处决";
                    _attackBtnLabel.fontSize = 14;
                    if (_attackBtnBg != null) _attackBtnBg.color = new Color(0.32f, 0.22f, 0.04f, 0.96f);
                    if (_attackBtnRing != null) _attackBtnRing.color = ChampagneGold;
                }
                else
                {
                    _attackBtnLabel.text = (c.Archery != null && c.Archery.isBowMode) ? "射箭" : "";
                    if (_attackBtnBg != null) _attackBtnBg.color = new Color(0.14f, 0.12f, 0.08f, 0.86f);
                    if (_attackBtnRing != null) _attackBtnRing.color = ChampagneGold;
                }
                if (_attackBtnIcon != null)
                    _attackBtnIcon.sprite = UIItemIconFactory.GetActionIcon((c.Archery != null && c.Archery.isBowMode) ? "bow" : "sword");
            }

            if (_jumpBtnLabel != null)
                _jumpBtnLabel.text = c.isClimbing ? "蹬跃" : c.isGliding ? "收翼" : c.isSwimming ? "跃水" : "";
            if (_dodgeBtnLabel != null)
                _dodgeBtnLabel.text = c.isClimbing ? "松手" : "";
            if (_parryBtnLabel != null)
            {
                if (c.HasCounterSlashReady)
                {
                    _parryBtnLabel.text = "反击!";
                    if (_parryBtnBg != null) _parryBtnBg.color = new Color(0.28f, 0.22f, 0.06f, 0.96f);
                    if (_parryBtnRing != null) _parryBtnRing.color = ChampagneGold;
                }
                else if (c.parryCooldown > 0.05f)
                {
                    _parryBtnLabel.text = $"{c.parryCooldown:F1}s";
                    if (_parryBtnBg != null) _parryBtnBg.color = ObsidianFrost;
                    if (_parryBtnRing != null) _parryBtnRing.color = new Color(0.5f, 0.55f, 0.6f, 0.45f);
                }
                else
                {
                    _parryBtnLabel.text = "";
                    if (_parryBtnBg != null) _parryBtnBg.color = ObsidianFrost;
                    if (_parryBtnRing != null) _parryBtnRing.color = JadeCyan;
                }
            }
            if (_flightBtnsRoot != null && _flightBtnsRoot.activeSelf != c.isDevFlying)
                _flightBtnsRoot.SetActive(c.isDevFlying);
            if (c.Archery != null)
            {
                if (_bowBtnLabel != null)
                    _bowBtnLabel.text = c.Archery.isBowMode ? "收弓" : "";
                if (_arrowBtnLabel != null)
                    _arrowBtnLabel.text = BOTWArcherySystem.ArrowNames[(int)c.Archery.currentArrow].Substring(0, 2);
                if (_touchShootBtn != null && _touchShootBtn.activeSelf != c.Archery.isBowMode)
                    _touchShootBtn.SetActive(c.Archery.isBowMode);
            }

            Color activeCol = GameCatalog.GetClassColor(s.elementClass, s.yulingElement);
            for (int i = 0; i < 6; i++)
            {
                if (_touchStanceBgs[i] == null) continue;
                bool sel = (int)s.elementClass == i;
                _touchStanceBgs[i].color = sel
                    ? new Color(activeCol.r * 0.58f, activeCol.g * 0.58f, activeCol.b * 0.58f, 0.94f)
                    : ObsidianFrost;
                if (i == 1 && _touchStanceTxts[1] != null)
                    _touchStanceTxts[1].text = $"御灵·{GameCatalog.GetYulingShortChar(s.yulingElement)}";
            }

            if (_touchEFill != null)
            {
                bool onCd = c.skillECooldown > 0.1f;
                _touchEFill.fillAmount = 1f - Mathf.Clamp01(c.skillECooldown / Mathf.Max(0.1f, c.skillEMaxCooldown));
                _touchEFill.color = activeCol;
                _touchELabel.text = onCd ? $"{c.skillECooldown:F1}s" : "";
                if (_touchEIcon != null) _touchEIcon.color = onCd ? new Color(1f, 1f, 1f, 0.22f) : IvoryText;
            }
            if (_touchQFill != null)
            {
                _touchQFill.fillAmount = Mathf.Clamp01(c.domainCharge / 100f);
                bool ready = c.domainCharge >= 99f;
                _touchQFill.color = ready ? JadeCyan : ChampagneGold;
                _touchQLabel.text = ready ? "" : $"{Mathf.FloorToInt(c.domainCharge)}%";
                if (_touchQIcon != null) _touchQIcon.color = ready ? ChampagneGold : new Color(1f, 1f, 1f, 0.22f);
            }

            if (_smartInteractBtn != null)
            {
                bool hasInt = !string.IsNullOrEmpty(c.NearbyInteractLabel);
                if (_smartInteractBtn.activeSelf != hasInt) _smartInteractBtn.SetActive(hasInt);
                if (hasInt && _smartInteractTxt != null)
                    _smartInteractTxt.text = c.NearbyInteractLabel.Replace("[F / 左键]", "✦").Replace("[F]", "◈");
            }
        }

#if UNITY_EDITOR
        public void SetEditorPreviewShowcase()
        {
            _previewMode = true;
            if (_root == null) return;
            _root.SetActive(true);
            if (_canvasGroup != null) _canvasGroup.alpha = 0.94f;
            if (_joyKnobRt != null) _joyKnobRt.anchoredPosition = Vector2.zero;
            if (_joySprintHalo != null) _joySprintHalo.color = new Color(ChampagneGold.r, ChampagneGold.g, ChampagneGold.b, 0.55f);
            if (_touchEFill != null) { _touchEFill.fillAmount = 1f; _touchEFill.color = JadeCyan; }
            if (_touchQFill != null) { _touchQFill.fillAmount = 1f; _touchQFill.color = JadeCyan; _touchQLabel.text = ""; }
            if (_touchEIcon != null) _touchEIcon.color = IvoryText;
            if (_touchQIcon != null) _touchQIcon.color = ChampagneGold;
            if (_arrowBtnLabel != null) _arrowBtnLabel.text = "灵箭";
            if (_touchStanceBgs[0] != null) _touchStanceBgs[0].color = new Color(0.18f, 0.50f, 0.56f, 0.95f);
            if (_smartInteractBtn != null)
            {
                _smartInteractBtn.SetActive(true);
                if (_smartInteractTxt != null) _smartInteractTxt.text = "烹饪锅 · 自由烹制料理";
            }
        }

        public void SetEditorDownedShowcase()
        {
            SetEditorPreviewShowcase();
            if (_attackBtnLabel != null)
            {
                _attackBtnLabel.text = "✦\n灵力\n复苏";
                _attackBtnLabel.fontSize = 18;
            }
            if (_attackBtnBg != null) _attackBtnBg.color = new Color(0.08f, 0.34f, 0.34f, 0.96f);
            if (_attackBtnRing != null) _attackBtnRing.color = JadeCyan;
            if (_smartInteractBtn != null)
            {
                _smartInteractBtn.SetActive(true);
                if (_smartInteractTxt != null) _smartInteractTxt.text = "✦ 灵力复苏自救（或点攻击键）";
            }
        }
#endif

        // ==================== UI BUILDER HELPERS ====================
        private void AddMiniTick(Transform parent, string glyph, Vector2 pos)
        {
            var go = new GameObject("Tick");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(24f, 24f);
            var t = go.AddComponent<Text>();
            t.font = _font; t.text = glyph; t.fontSize = 11;
            t.color = new Color(ChampagneGold.r, ChampagneGold.g, ChampagneGold.b, 0.45f);
            t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
        }

        private GameObject CreateRoundTouchButton(Transform parent, string name, string label, Vector2 pos, float size, Color bgCol, Color accentCol, int fontSize, System.Action onDown, System.Action onUp, string iconId = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f); rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);

            var bg = go.AddComponent<Image>();
            bg.sprite = UIItemIconFactory.GetBotwThinCircleSprite();
            bg.color = Color.white;

            var ringGo = new GameObject("Ring");
            ringGo.transform.SetParent(go.transform, false);
            var rRt = ringGo.AddComponent<RectTransform>();
            rRt.anchorMin = Vector2.zero; rRt.anchorMax = Vector2.one;
            rRt.offsetMin = Vector2.zero; rRt.offsetMax = Vector2.zero;
            var rImg = ringGo.AddComponent<Image>();
            rImg.sprite = _thinRingSprite;
            rImg.color = new Color(accentCol.r, accentCol.g, accentCol.b, 0.52f);
            rImg.raycastTarget = false;

            if (!string.IsNullOrEmpty(iconId))
            {
                var icoGo = new GameObject("VectorIcon");
                icoGo.transform.SetParent(go.transform, false);
                var icoRt = icoGo.AddComponent<RectTransform>();
                icoRt.anchorMin = new Vector2(0.5f, 0.5f); icoRt.anchorMax = new Vector2(0.5f, 0.5f);
                icoRt.anchoredPosition = string.IsNullOrEmpty(label) ? Vector2.zero : new Vector2(0f, 5f);
                float icoSz = size * 0.54f;
                icoRt.sizeDelta = new Vector2(icoSz, icoSz);
                var icoImg = icoGo.AddComponent<Image>();
                icoImg.sprite = UIItemIconFactory.GetActionIcon(iconId);
                icoImg.color = IvoryText;
                icoImg.preserveAspect = true;
                icoImg.raycastTarget = false;
            }

            var lbl = CreateLabel(go.transform, label, fontSize, FontStyle.Bold, IvoryText);
            if (!string.IsNullOrEmpty(iconId))
            {
                lbl.alignment = TextAnchor.LowerCenter;
                lbl.rectTransform.offsetMin = new Vector2(0f, 4f);
                lbl.rectTransform.offsetMax = new Vector2(0f, 0f);
            }
            var h = go.AddComponent<TouchPressButtonHandler>();
            h.onDown = onDown;
            h.onUp = onUp;
            h.visualRt = rt;
            return go;
        }

        private GameObject CreateRoundSkillTouchButton(Transform parent, string name, string label, Vector2 pos, float size, Color ringCol, System.Action onDown, out Image fillImg, out Text txt, string iconId = null)
        {
            var go = CreateRoundTouchButton(parent, name, label, pos, size, ObsidianFrost, ringCol, 12, onDown, null, iconId);
            txt = go.GetComponentInChildren<Text>();
            if (txt != null)
            {
                txt.alignment = TextAnchor.MiddleCenter;
                txt.rectTransform.offsetMin = Vector2.zero;
                txt.rectTransform.offsetMax = Vector2.zero;
            }

            var fGo = new GameObject("RadialFill");
            fGo.transform.SetParent(go.transform, false);
            fGo.transform.SetSiblingIndex(1);
            var fRt = fGo.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            fillImg = fGo.AddComponent<Image>();
            fillImg.sprite = _thinRingSprite;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Radial360;
            fillImg.fillOrigin = (int)Image.Origin360.Top;
            fillImg.color = ringCol;
            fillImg.raycastTarget = false;
            return go;
        }

        private static Sprite BuildRefinedRingSprite(int size, float innerFrac, float outerFrac)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float c = (size - 1) * 0.5f;
            float outer = c * outerFrac;
            float inner = c * innerFrac;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float a = Mathf.Clamp01(outer - d + 0.7f) * Mathf.Clamp01(d - inner + 0.7f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildLuxuryJoystickDialSprite(int size)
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
                    // Frosted dark obsidian radial disc (clean high contrast over sunlit cobbles & bright terrain!)
                    float discA = Mathf.Clamp01((0.985f - d) * 45f) * Mathf.Lerp(0.84f, 0.62f, d * d);
                    // Subtle inner concentric compass ring at 54% radius
                    float midRing = Mathf.Clamp01(1f - Mathf.Abs(d - 0.54f) * 90f) * 0.28f;
                    // Crisp hairline outer rim at 95% radius
                    float outerRim = Mathf.Clamp01(1f - Mathf.Abs(d - 0.955f) * 75f) * 0.60f;
                    float goldMix = Mathf.Clamp01(midRing + outerRim);
                    Color baseCol = new Color(0.04f, 0.058f, 0.090f, 1f);
                    Color col = Color.Lerp(baseCol, ChampagneGold, goldMix);
                    float finalA = Mathf.Clamp01(Mathf.Max(discA, goldMix));
                    px[y * size + x] = new Color32((byte)(col.r * 255f), (byte)(col.g * 255f), (byte)(col.b * 255f), (byte)(finalA * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private void AddGoldBorder(Transform parent, Color col)
        {
            var go = new GameObject("GoldBorder");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = _borderSprite;
            img.type = Image.Type.Sliced;
            img.color = col;
            img.raycastTarget = false;
        }

        private Text CreateLabel(Transform parent, string text, int size, FontStyle style, Color col)
        {
            var go = new GameObject("Txt");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var t = go.AddComponent<Text>();
            t.font = _font; t.text = text; t.fontSize = size; t.fontStyle = style;
            t.color = col; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.88f);
            sh.effectDistance = new Vector2(1.4f, -1.4f);
            return t;
        }

        // ==================== MULTI-TOUCH POINTER HANDLERS ====================
        private class VirtualJoystickHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public MobileTouchControlsUI owner;
            public RectTransform areaRt;
            public RectTransform ringRt;
            public RectTransform knobRt;
            public Vector2 defaultCenter;
            public bool dynamicMode;
            private int _pointerId = -999;
            private const float MaxRadius = 74f;

            public void OnPointerDown(PointerEventData e)
            {
                if (_pointerId != -999) return;
                _pointerId = e.pointerId;
                if (dynamicMode && RectTransformUtility.ScreenPointToLocalPointInRectangle(areaRt, e.position, e.pressEventCamera, out Vector2 lp))
                {
                    Vector2 anchored = lp + new Vector2(areaRt.rect.width * 0.5f, areaRt.rect.height * 0.5f);
                    // 环半径 98 + 光晕 4，随摇杆缩放；缩放 1 时边距仍是 110。
                    float edge = 102f * ringRt.localScale.x + 8f;
                    anchored.x = Mathf.Clamp(anchored.x, edge, Mathf.Max(edge + 20f, areaRt.rect.width - edge));
                    anchored.y = Mathf.Clamp(anchored.y, edge, Mathf.Max(edge + 20f, areaRt.rect.height - edge));
                    ringRt.anchoredPosition = anchored;
                }
                UpdateStick(e);
            }

            public void OnDrag(PointerEventData e)
            {
                if (e.pointerId != _pointerId) return;
                UpdateStick(e);
            }

            public void OnPointerUp(PointerEventData e)
            {
                if (e.pointerId != _pointerId) return;
                _pointerId = -999;
                if (knobRt != null) knobRt.anchoredPosition = Vector2.zero;
                if (dynamicMode && ringRt != null) ringRt.anchoredPosition = defaultCenter;
                owner?.SetJoystickVector(Vector2.zero);
            }

            // 弹层或切键鼠把整组控件隐藏时收不到 OnPointerUp，不复位就会一直占着旧手指。
            private void OnDisable()
            {
                _pointerId = -999;
                if (knobRt != null) knobRt.anchoredPosition = Vector2.zero;
                if (dynamicMode && ringRt != null) ringRt.anchoredPosition = defaultCenter;
            }

            private void UpdateStick(PointerEventData e)
            {
                if (ringRt == null || knobRt == null) return;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(ringRt, e.position, e.pressEventCamera, out Vector2 local))
                {
                    Vector2 clamped = Vector2.ClampMagnitude(local, MaxRadius);
                    knobRt.anchoredPosition = clamped;
                    owner?.SetJoystickVector(clamped / MaxRadius);
                }
            }
        }

        private class TouchCameraPadHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public MobileTouchControlsUI owner;
            private int _pointerId = -999;

            public void OnPointerDown(PointerEventData e)
            {
                if (_pointerId == -999) _pointerId = e.pointerId;
            }

            public void OnDrag(PointerEventData e)
            {
                if (e.pointerId != _pointerId) return;
                owner?.AddLookDelta(e.delta * 0.22f);
            }

            public void OnPointerUp(PointerEventData e)
            {
                if (e.pointerId == _pointerId) _pointerId = -999;
            }

            private void OnDisable() => _pointerId = -999;
        }

        private class TouchPressButtonHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
        {
            public System.Action onDown;
            public System.Action onUp;
            public System.Action onCancel;   // 设了才区分系统取消；没设的键取消时照常走 onUp 清掉按住状态
            public RectTransform visualRt;
            public MobileTouchControlsUI lookOwner;
            public bool forwardDragToLook;

            public void OnPointerDown(PointerEventData e)
            {
                if (visualRt != null) visualRt.localScale = Vector3.one * 0.90f;
                onDown?.Invoke();
            }

            public void OnDrag(PointerEventData e)
            {
                if (forwardDragToLook && lookOwner != null)
                    lookOwner.AddLookDelta(e.delta * 0.22f);
            }

            public void OnPointerUp(PointerEventData e)
            {
                if (visualRt != null) visualRt.localScale = Vector3.one;
                // UGUI 把 TouchPhase.Canceled 和正常抬手一样发成 OnPointerUp
                if (onCancel != null && IsCanceledTouch(e)) onCancel();
                else onUp?.Invoke();
            }

            private static bool IsCanceledTouch(PointerEventData e)
            {
                var es = EventSystem.current;
                var input = es != null && es.currentInputModule != null ? es.currentInputModule.input : null;
                if (input == null) return false;
                for (int i = 0; i < input.touchCount; i++)
                {
                    Touch t = input.GetTouch(i);
                    if (t.fingerId == e.pointerId) return t.phase == TouchPhase.Canceled;
                }
                return false;
            }

            // 隐藏时只恢复按下缩放，不补发 onUp，免得开菜单时打出一刀或放出一箭。
            private void OnDisable()
            {
                if (visualRt != null) visualRt.localScale = Vector3.one;
            }
        }
    }
}
