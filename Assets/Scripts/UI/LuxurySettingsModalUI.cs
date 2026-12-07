using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// V21 Luxury 4-Tab System Settings Center for 《众生之门》:
    /// Tab 0: 画质与性能 (5 Quality Presets, RenderScale, FPS Cap, Shadow, Grass, ViewDist, MSAA, PostFX, Live Telemetry)
    /// Tab 1: 操控与手机适配 (Auto / PC / Mobile Touch Mode, Fixed/Dynamic Joystick, Joystick/Button Scale, Opacity, Sensitivity, InvertY, Auto-Lock, SafeArea)
    /// Tab 2: 画面与音频 (FOV, UI Global Scale, Master/SFX/Ambient Volume)
    /// Tab 3: 系统与存档 (Save Now, Unstuck, Return to Title Opening, Reset Defaults, PC & Touch Control Guide)
    /// Works seamlessly both from the Title Screen and during live gameplay ([ESC] or top-right Settings pill)!
    /// </summary>
    public class LuxurySettingsModalUI
    {
        public GameObject Root { get; private set; }
        public bool IsOpen => Root != null && Root.activeSelf;

        private Font _font;
        private Sprite _panelSprite;
        private Sprite _borderSprite;
        private Sprite _solidSprite;

        private int _activeTab = 0;
        private readonly Image[] _tabImgs = new Image[4];
        private readonly Text[] _tabTxts = new Text[4];
        private Transform _contentRoot;
        private Text _telemetryTxt;
        private readonly List<GameObject> _dynamicRows = new List<GameObject>();
        private Action _onCloseCallback;

        private static readonly Color ObsidianDeep  = new Color(0.058f, 0.062f, 0.054f, 0.78f);
        private static readonly Color CardSurface   = new Color(0.110f, 0.115f, 0.100f, 0.56f);
        private static readonly Color CardActive    = new Color(0.240f, 0.215f, 0.155f, 0.84f);
        private static readonly Color ChampagneGold = new Color(0.87f, 0.76f, 0.49f, 1f);
        private static readonly Color JadeCyan      = new Color(0.45f, 0.82f, 0.67f, 1f);
        private static readonly Color EmeraldAccent = new Color(0.45f, 0.82f, 0.67f, 1f);
        private static readonly Color IvoryText     = new Color(0.96f, 0.94f, 0.88f, 1f);
        private static readonly Color BotwHairline  = new Color(0.95f, 0.92f, 0.84f, 0.16f);
        private static readonly Color MutedText     = new Color(0.68f, 0.75f, 0.82f, 0.92f);

        public void Build(Transform canvasParent, Font font, Sprite panelSprite, Sprite borderSprite, Sprite solidSprite, Action onClose)
        {
            _font = font;
            _panelSprite = panelSprite;
            _borderSprite = borderSprite;
            _solidSprite = solidSprite;
            _onCloseCallback = onClose;

            // Dim fullscreen backdrop
            Root = new GameObject("Luxury_Settings_Modal");
            Root.transform.SetParent(canvasParent, false);
            var bgRt = Root.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            var bgImg = Root.AddComponent<Image>();
            bgImg.color = ObsidianDeep;

            // Borderless Full-Screen BOTW/TOTK Editorial Container (no nested AI dark-blue card box!)
            var win = new GameObject("SettingsWindow");
            win.transform.SetParent(Root.transform, false);
            var winRt = win.AddComponent<RectTransform>();
            winRt.anchorMin = Vector2.zero; winRt.anchorMax = Vector2.one;
            winRt.offsetMin = new Vector2(64f, 40f); winRt.offsetMax = new Vector2(-64f, -40f);

            // Header Title + Delicate 1px Warm-Cream Hairline
            var title = CreateText(win.transform, "众生之门 · 系统设置", 26, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
            title.verticalOverflow = VerticalWrapMode.Overflow;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            SetRect(title.rectTransform, new Vector2(0f, 1f), new Vector2(0.68f, 1f), new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(0f, 46f));

            var sub = CreateText(win.transform, "SYSTEM OPTIONS", 11, FontStyle.Bold, ChampagneGold, TextAnchor.MiddleLeft);
            SetRect(sub.rectTransform, new Vector2(0f, 1f), new Vector2(0.60f, 1f), new Vector2(0f, 1f), new Vector2(20f, -58f), new Vector2(0f, 18f));

            CreateButton(win.transform, "关闭 (ESC)", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-12f, -20f), new Vector2(124f, 36f), CardSurface, IvoryText, 14, () => _onCloseCallback?.Invoke());

            var line = CreateSolid(win.transform, "HeaderLine", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -80f), new Vector2(-24f, 1f), BotwHairline);
            line.GetComponent<Image>().raycastTarget = false;

            // Left Borderless Sidebar + Vertical Hairline Divider
            var side = new GameObject("SettingsSidebar");
            side.transform.SetParent(win.transform, false);
            var sideRt = side.AddComponent<RectTransform>();
            SetRect(sideRt, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(12f, -96f), new Vector2(246f, -112f));

            var vDiv = CreateSolid(win.transform, "VerticalDivider", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(272f, -96f), new Vector2(1f, -112f), BotwHairline);
            vDiv.GetComponent<Image>().raycastTarget = false;

            string[] tabLabels = { "画质与性能", "操控与手机适配", "画面与音频", "系统与按键说明" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var tb = CreateButton(side.transform, "     " + tabLabels[i],
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -16f - i * 58f), new Vector2(236f, 46f),
                    new Color(0f, 0f, 0f, 0f), IvoryText, 16, () => SelectTab(idx));
                var tIcoGo = new GameObject("TabDiamond");
                tIcoGo.transform.SetParent(tb.transform, false);
                var tiRt = tIcoGo.AddComponent<RectTransform>();
                SetRect(tiRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(11f, 11f));
                var tiImg = tIcoGo.AddComponent<Image>();
                tiImg.sprite = UIItemIconFactory.GetBotwDiamondSprite();
                tiImg.color = ChampagneGold;
                tiImg.raycastTarget = false;
                _tabImgs[i] = tb.GetComponent<Image>();
                _tabTxts[i] = tb.GetComponentInChildren<Text>();
            }

            // Right Borderless Scrollable Content Viewport
            var contentFrame = new GameObject("SettingsContentFrame");
            contentFrame.transform.SetParent(win.transform, false);
            var cfRt = contentFrame.AddComponent<RectTransform>();
            SetRect(cfRt, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(292f, -96f), new Vector2(-304f, -112f));
            var svp = new GameObject("SettingsScrollVp");
            svp.transform.SetParent(contentFrame.transform, false);
            var svpRt = svp.AddComponent<RectTransform>();
            svpRt.anchorMin = Vector2.zero; svpRt.anchorMax = Vector2.one;
            svpRt.offsetMin = new Vector2(6f, 8f); svpRt.offsetMax = new Vector2(-6f, -8f);
            svp.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.004f);
            svp.AddComponent<RectMask2D>();
            var scont = new GameObject("SettingsContent");
            scont.transform.SetParent(svp.transform, false);
            var scRt = scont.AddComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0f, 1f); scRt.anchorMax = new Vector2(1f, 1f); scRt.pivot = new Vector2(0.5f, 1f);
            scRt.anchoredPosition = Vector2.zero; scRt.sizeDelta = new Vector2(0f, 760f);
            var sScroll = svp.AddComponent<ScrollRect>();
            sScroll.viewport = svpRt; sScroll.content = scRt;
            sScroll.horizontal = false; sScroll.vertical = true; sScroll.scrollSensitivity = 36f;
            _contentRoot = scont.transform;

            Root.SetActive(false);
        }

        public void Open(int initialTab = 0)
        {
            if (Root == null) return;
            Root.SetActive(true);
            SelectTab(Mathf.Clamp(initialTab, 0, 3));
        }

        public void Close()
        {
            if (Root != null) Root.SetActive(false);
        }

        public void SelectTab(int tab)
        {
            _activeTab = Mathf.Clamp(tab, 0, 3);
            for (int i = 0; i < 4; i++)
            {
                bool active = i == _activeTab;
                if (_tabImgs[i] != null) _tabImgs[i].color = active ? new Color(0.24f, 0.22f, 0.16f, 0.65f) : new Color(0f, 0f, 0f, 0f);
                if (_tabTxts[i] != null) _tabTxts[i].color = active ? ChampagneGold : IvoryText;
            }
            RebuildActiveTab();
        }

        public void RefreshTelemetry()
        {
            if (_telemetryTxt == null || !IsOpen) return;
            var perf = PerformanceQualityDirector.Instance;
            int fps = perf != null ? Mathf.RoundToInt(perf.CurrentFps) : 60;
            float ms = perf != null ? perf.AvgFrameMs : 16.6f;
            int enemies = perf != null ? perf.ActiveEnemyCount : 0;
            string modeStr = perf != null && perf.IsMobileTouchModeActive ? "手机触控模式" : "PC 键鼠模式";
            string tierStr = perf != null ? GameCatalog.QualityNames[Mathf.Clamp(perf.CurrentTier, 0, 4)] : "均衡·60帧";
            int w = Application.isPlaying ? Screen.width : 1920;
            int h = Application.isPlaying ? Screen.height : 1080;
            int psCnt = perf != null ? perf.ActiveParticleCount : 0;
            int plCnt = perf != null ? perf.ActivePointLightCount : 0;
            _telemetryTxt.text = $"帧率：{fps} FPS ({ms:F1} ms)  ·  {tierStr}  ·  {modeStr}  ·  敌人:{enemies} · 粒子:{psCnt} · 光源:{plCnt}  ·  {w}×{h}";
        }

        private GameSettingsData GetSettings()
        {
            if (PerformanceQualityDirector.Instance != null && PerformanceQualityDirector.Instance.Settings != null)
                return PerformanceQualityDirector.Instance.Settings;
            if (AAACombatController.Instance != null && AAACombatController.Instance.Save != null)
            {
                if (AAACombatController.Instance.Save.settings == null)
                    AAACombatController.Instance.Save.settings = new GameSettingsData();
                return AAACombatController.Instance.Save.settings;
            }
            return new GameSettingsData();
        }

        private void ApplySliderChange(GameSettingsData s)
        {
            if (PerformanceQualityDirector.Instance != null)
                PerformanceQualityDirector.Instance.ApplyDetailedSettings(s, true);
            else if (AAACombatController.Instance != null && AAACombatController.Instance.Save != null)
            {
                AAACombatController.Instance.Save.settings = s;
                GameCatalog.WriteSave(AAACombatController.Instance.Save);
            }
            RefreshTelemetry();
        }

        private void ApplyAndRefresh(GameSettingsData s)
        {
            if (PerformanceQualityDirector.Instance != null)
                PerformanceQualityDirector.Instance.ApplyDetailedSettings(s, true);
            else if (AAACombatController.Instance != null && AAACombatController.Instance.Save != null)
            {
                AAACombatController.Instance.Save.settings = s;
                GameCatalog.WriteSave(AAACombatController.Instance.Save);
            }
            RebuildActiveTab();
            RefreshTelemetry();
        }

        private void RebuildActiveTab()
        {
            for (int i = 0; i < _dynamicRows.Count; i++)
            {
                if (_dynamicRows[i] == null) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(_dynamicRows[i]);
                else UnityEngine.Object.DestroyImmediate(_dynamicRows[i]);
            }
            _dynamicRows.Clear();

            var s = GetSettings();
            float y = -20f;

            if (_activeTab == 0) // ==================== TAB 0: GRAPHICS & PERFORMANCE ====================
            {
                AddSectionHeader("画质预设档位（五档全平台优化 · 自动同步草地/阴影/分辨率/剔除距离）", ref y);
                // 5 Preset Cards Row
                var row = new GameObject("PresetRow");
                row.transform.SetParent(_contentRoot, false);
                var rRt = row.AddComponent<RectTransform>();
                SetRect(rRt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(-36f, 48f));
                _dynamicRows.Add(row);
                int curTier = PerformanceQualityDirector.Instance != null ? PerformanceQualityDirector.Instance.CurrentTier : Mathf.Clamp(s.qualityTier < 0 ? 2 : s.qualityTier, 0, 4);
                for (int q = 0; q < 5; q++)
                {
                    int tier = q;
                    bool sel = curTier == tier;
                    var pBtn = CreateButton(row.transform, GameCatalog.QualityNames[q],
                        new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                        new Vector2(q * 158f, 0f), new Vector2(150f, 44f),
                        sel ? CardActive : CardSurface, sel ? ChampagneGold : IvoryText, 13, () =>
                        {
                            if (PerformanceQualityDirector.Instance != null)
                                PerformanceQualityDirector.Instance.ApplyQualityPreset(tier, true, true);
                            else
                            {
                                s.qualityTier = tier;
                                ApplyAndRefresh(s);
                            }
                            RebuildActiveTab();
                            RefreshTelemetry();
                        });
                    if (sel)
                    {
                        var pBr = CreateSolid(pBtn.transform, "CornerSel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, ChampagneGold);
                        var pBrImg = pBr.GetComponent<Image>();
                        pBrImg.sprite = UIItemIconFactory.GetBotwCornerBracketSprite();
                        pBrImg.type = Image.Type.Sliced;
                        pBrImg.raycastTarget = false;
                    }
                }
                y -= 62f;

                AddSliderRow("渲染分辨率比例 (RenderScale)", s.renderScale, 0.70f, 1.50f, false,
                    v => $"{Mathf.RoundToInt(v * 100f)}%", ref y,
                    v => { s.renderScale = v; ApplySliderChange(s); });

                int[] fpsOptions = { 30, 60, 120, 144 };
                AddMultiChoiceRow("目标帧率上限 (Target FPS)", new[] { "30 省电", "60 流畅", "120 高刷", "144 电竞" },
                    Array.IndexOf(fpsOptions, s.targetFps) < 0 ? 1 : Array.IndexOf(fpsOptions, s.targetFps), ref y,
                    idx => { s.targetFps = fpsOptions[idx]; ApplyAndRefresh(s); });

                AddMultiChoiceRow("实时阴影质量 (Shadows)", new[] { "关闭", "低·手游", "中·双级联", "高·远影" },
                    Mathf.Clamp(s.shadowQuality, 0, 3), ref y,
                    idx => { s.shadowQuality = idx; ApplyAndRefresh(s); });

                AddMultiChoiceRow("旷野草海密度 (Grass Sea)", new[] { "关闭", "低·省电", "中·均衡", "高·浓密", "极致" },
                    Mathf.Clamp(s.grassQuality, 0, 4), ref y,
                    idx => { s.grassQuality = idx; ApplyAndRefresh(s); });

                AddSliderRow("远景渲染视距 (View Distance)", s.viewDistance, 240f, 840f, true,
                    v => $"{Mathf.RoundToInt(v)} m", ref y,
                    v => { s.viewDistance = v; ApplySliderChange(s); });

                int msaaIdx = s.msaaLevel >= 4 ? 2 : s.msaaLevel >= 2 ? 1 : 0;
                AddMultiChoiceRow("硬件抗锯齿 (MSAA)", new[] { "关闭", "2× MSAA", "4× MSAA" }, msaaIdx, ref y,
                    idx => { s.msaaLevel = idx == 2 ? 4 : idx == 1 ? 2 : 1; ApplyAndRefresh(s); });

                AddToggleRow("电影级后处理与实时帧率显示", s.postProcessing ? "后处理: 开" : "后处理: 关", s.postProcessing,
                    s.showFps ? "左上/右上 FPS: 显" : "FPS: 隐", s.showFps, ref y,
                    () => { s.postProcessing = !s.postProcessing; ApplyAndRefresh(s); },
                    () => { s.showFps = !s.showFps; ApplyAndRefresh(s); });
            }
            else if (_activeTab == 1) // ==================== TAB 1: CONTROLS & MOBILE ADAPTATION ====================
            {
                AddSectionHeader("跨端操控模式与触控布局适配", ref y);

                AddMultiChoiceRow("当前操控模式 (Control Mode)", new[] { "自动适配", "PC 键鼠模式", "手机触控模式" },
                    Mathf.Clamp(s.controlMode, 0, 2), ref y,
                    idx => { s.controlMode = idx; ApplyAndRefresh(s); });

                AddMultiChoiceRow("左手虚拟摇杆模式", new[] { "固定左下角", "动态随手浮现" },
                    s.dynamicJoystick ? 1 : 0, ref y,
                    idx => { s.dynamicJoystick = idx == 1; ApplyAndRefresh(s); });

                AddSliderRow("虚拟摇杆大小缩放", s.joystickScale, 0.75f, 1.35f, false,
                    v => $"{Mathf.RoundToInt(v * 100f)}%", ref y,
                    v => { s.joystickScale = v; ApplySliderChange(s); });

                AddSliderRow("右手技能/攻击按键大小", s.touchButtonScale, 0.75f, 1.35f, false,
                    v => $"{Mathf.RoundToInt(v * 100f)}%", ref y,
                    v => { s.touchButtonScale = v; ApplySliderChange(s); });

                AddSliderRow("触控操作层透明度", s.touchOpacity, 0.35f, 1.0f, false,
                    v => $"{Mathf.RoundToInt(v * 100f)}%", ref y,
                    v => { s.touchOpacity = v; ApplySliderChange(s); });

                AddSliderRow("镜头旋转灵敏度", s.cameraSensitivity, 0.4f, 2.2f, false,
                    v => $"{v:F1}×", ref y,
                    v => { s.cameraSensitivity = v; ApplySliderChange(s); });

                AddToggleRow("战斗辅助与全面屏适配",
                    s.autoLockAssist ? "智能锁敌辅助: 开" : "智能锁敌辅助: 关", s.autoLockAssist,
                    s.safeAreaPadding ? "刘海安全区适配: 开" : "刘海安全区适配: 关", s.safeAreaPadding, ref y,
                    () => { s.autoLockAssist = !s.autoLockAssist; ApplyAndRefresh(s); },
                    () => { s.safeAreaPadding = !s.safeAreaPadding; ApplyAndRefresh(s); });

                AddToggleRow("镜头视角反转设置",
                    s.invertY ? "反转垂直视角 Y: 开" : "反转垂直视角 Y: 关", s.invertY,
                    "推满摇杆自动疾跑: 开", true, ref y,
                    () => { s.invertY = !s.invertY; ApplyAndRefresh(s); },
                    () => { AAACanvasHUD.Instance?.PushNotification("◈ 虚拟摇杆推至外环金色光圈处即自动触发疾跑！"); });
            }
            else if (_activeTab == 2) // ==================== TAB 2: DISPLAY & AUDIO ====================
            {
                AddSectionHeader("镜头视野、全局 UI 缩放与国漫灵质声效调节", ref y);

                AddSliderRow("主镜头基础视野 (FOV)", s.cameraFov, 48f, 72f, true,
                    v => $"{Mathf.RoundToInt(v)}°", ref y,
                    v => { s.cameraFov = v; ApplySliderChange(s); });

                AddSliderRow("全局 UI 界面缩放适配", s.uiScale, 0.85f, 1.20f, false,
                    v => $"{Mathf.RoundToInt(v * 100f)}%", ref y,
                    v => { s.uiScale = v; ApplySliderChange(s); });

                AddSliderRow("主音量 (Master Volume)", s.masterVolume, 0f, 1f, false,
                    v => $"{Mathf.RoundToInt(v * 100f)}%", ref y,
                    v => { s.masterVolume = v; ApplySliderChange(s); });

                AddSliderRow("战斗与交互音效 (SFX)", s.sfxVolume, 0f, 1f, false,
                    v => $"{Mathf.RoundToInt(v * 100f)}%", ref y,
                    v => { s.sfxVolume = v; ApplySliderChange(s); });

                AddSliderRow("开场灵乐与山风环境音", s.ambientVolume, 0f, 1f, false,
                    v => $"{Mathf.RoundToInt(v * 100f)}%", ref y,
                    v => { s.ambientVolume = v; ApplySliderChange(s); });

                AddToggleRow("声效试听与全局静音",
                    (AAAAudioEngine.Instance != null && AAAAudioEngine.Instance.muted) ? "当前状态: 已静音" : "声音输出: 开启",
                    AAAAudioEngine.Instance == null || !AAAAudioEngine.Instance.muted,
                    "试听灵质和弦", true, ref y,
                    () =>
                    {
                        if (AAAAudioEngine.Instance != null)
                        {
                            AAAAudioEngine.Instance.muted = !AAAAudioEngine.Instance.muted;
                            AAAAudioEngine.Instance.ApplyVolumes(s.masterVolume, s.sfxVolume, s.ambientVolume);
                        }
                        RebuildActiveTab();
                    },
                    () => AAAAudioEngine.Instance?.PlayChime());
            }
            else // ==================== TAB 3: SYSTEM, SAVE & CONTROLS GUIDE ====================
            {
                AddSectionHeader("存档管理、脱困传送与全端操作指南", ref y);

                var actRow = new GameObject("SysActionRow");
                actRow.transform.SetParent(_contentRoot, false);
                var arRt = actRow.AddComponent<RectTransform>();
                SetRect(arRt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(-36f, 48f));
                _dynamicRows.Add(actRow);

                CreateButton(actRow.transform, "◆ 立即保存进度", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(0f, 0f), new Vector2(186f, 44f), CardActive, EmeraldAccent, 14, () =>
                    {
                        AAACombatController.Instance?.SaveNow();
                        AAACanvasHUD.Instance?.PushNotification("◈ 《众生之门》冒险存档与设置已安全写入磁盘！");
                    });
                CreateButton(actRow.transform, "◈ 脱离卡死传送", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(198f, 0f), new Vector2(186f, 44f), CardSurface, JadeCyan, 14, () =>
                    {
                        _onCloseCallback?.Invoke();
                        AAACombatController.Instance?.UnstuckToNearestWaypoint();
                    });
                CreateButton(actRow.transform, "❖ 返回开场标题", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(396f, 0f), new Vector2(186f, 44f), CardSurface, ChampagneGold, 14, () =>
                    {
                        _onCloseCallback?.Invoke();
                        AAACombatController.Instance?.ReturnToTitleScreen();
                    });
                CreateButton(actRow.transform, "↺ 恢复推荐默认", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(594f, 0f), new Vector2(186f, 44f), new Color(0.28f, 0.12f, 0.14f, 0.92f), IvoryText, 14, () =>
                    {
                        PerformanceQualityDirector.Instance?.ResetToRecommendedDefaults();
                        RebuildActiveTab();
                        RefreshTelemetry();
                        AAACanvasHUD.Instance?.PushNotification("◈ 已恢复为当前平台最佳推荐配置！");
                    });
                y -= 66f;

                var guideBox = CreateSolid(_contentRoot, "ControlsGuideBox",
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, y), new Vector2(-36f, 340f), new Color(0.042f, 0.056f, 0.078f, 0.90f));
                _dynamicRows.Add(guideBox);

                string guide =
                    "<b><color=#F5D480>PC 键鼠操作说明</color></b>\n" +
                    "  • 移动与探索：WASD 移动 · Shift 疾跑 · Space 跳跃 / 空中滑翔 / 攀岩蹬跃 · Ctrl 松手\n" +
                    "  • 剑技与弓箭：左键 4段连斩 · 右键 闪避时停 · [R] 灵力弹反 · [Z] 切换弓箭 ([U]/滚轮切箭 · 右键瞄准 · 左键蓄力 · 空中子弹时间)\n" +
                    "  • 灵质与冒险：[1-6] 切换六大灵质系 · [E] 战技 · [Q] 领域 · [F] 交互 · [H] 进食 · [B] 背包 · [M] 地图 · [P] 属性 · [C] 外观 · [ESC] 设置\n\n" +
                    "<b><color=#4CE0F0>手机端触控全适配说明</color></b>\n" +
                    "  • 左手区：磨砂虚拟摇杆 360° 移动（推满外环自动疾跑），右半屏任意滑动丝滑转视角\n" +
                    "  • 右手拇指弧：大号【斩击】（弓箭模式下自动变为【长按瞄射】并支持拖拽瞄准）、【闪避】、【跳跃】、【弹反】、【E 战技】、【Q 领域】\n" +
                    "  • 右侧灵质栏与左上角图标：48dp 圆形菜单/背包/地图/快捷回血按钮，靠近交互点自动浮现交互条";

                var gTxt = CreateText(guideBox.transform, guide, 14, FontStyle.Normal, IvoryText, TextAnchor.UpperLeft);
                gTxt.supportRichText = true;
                gTxt.lineSpacing = 1.25f;
                SetRect(gTxt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-32f, -26f));
            }
            RefreshTelemetry();
        }

        // ==================== ROW FACTORIES ====================
        private void AddSectionHeader(string text, ref float y)
        {
            var t = CreateText(_contentRoot, text, 14, FontStyle.Bold, ChampagneGold, TextAnchor.MiddleLeft);
            SetRect(t.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(20f, y), new Vector2(-40f, 24f));
            _dynamicRows.Add(t.gameObject);
            y -= 32f;
        }

        private void AddSliderRow(string label, float curVal, float minVal, float maxVal, bool wholeNumbers, Func<float, string> fmt, ref float y, Action<float> onChanged)
        {
            var row = CreateSolid(_contentRoot, "SliderRow",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, y), new Vector2(-24f, 52f), new Color(0f, 0f, 0f, 0f));
            _dynamicRows.Add(row);
            var sep = CreateSolid(row.transform, "Hairline", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(0f, 1f), BotwHairline);
            sep.GetComponent<Image>().raycastTarget = false;

            var lbl = CreateText(row.transform, label, 15, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
            SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.44f, 1f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), Vector2.zero);

            var sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(row.transform, false);
            var sRt = sliderGo.AddComponent<RectTransform>();
            SetRect(sRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-118f, 0f), new Vector2(360f, 24f));

            var bgGo = new GameObject("Background");
            bgGo.transform.SetParent(sliderGo.transform, false);
            var bgRt = bgGo.AddComponent<RectTransform>();
            SetRect(bgRt, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 2.5f));
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.95f, 0.92f, 0.84f, 0.22f);

            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(sliderGo.transform, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            SetRect(faRt, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-10f, 2.5f));

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(fillArea.transform, false);
            var fRt = fillGo.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.pivot = new Vector2(0.5f, 0.5f);
            fRt.offsetMin = Vector2.zero; fRt.offsetMax = Vector2.zero;
            var fImg = fillGo.AddComponent<Image>();
            fImg.color = ChampagneGold;

            var handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(sliderGo.transform, false);
            var haRt = handleArea.AddComponent<RectTransform>();
            SetRect(haRt, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-16f, 16f));

            var handleGo = new GameObject("Handle");
            handleGo.transform.SetParent(handleArea.transform, false);
            var hRt = handleGo.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.5f, 0.5f); hRt.anchorMax = new Vector2(0.5f, 0.5f);
            hRt.pivot = new Vector2(0.5f, 0.5f);
            hRt.sizeDelta = new Vector2(16f, 16f);
            var hImg = handleGo.AddComponent<Image>();
            hImg.sprite = UIItemIconFactory.GetBotwDiamondSprite();
            hImg.color = IvoryText;
            hImg.preserveAspect = true;

            var slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.targetGraphic = hImg;
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.wholeNumbers = wholeNumbers;
            slider.SetValueWithoutNotify(Mathf.Clamp(curVal, minVal, maxVal));

            var valTxt = CreateText(row.transform, fmt(slider.value), 15, FontStyle.Bold, JadeCyan, TextAnchor.MiddleRight);
            SetRect(valTxt.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(88f, 34f));

            slider.onValueChanged.AddListener(v =>
            {
                valTxt.text = fmt(v);
                onChanged?.Invoke(v);
            });

            y -= 64f;
        }

        private void AddStepperRow(string label, string valueText, ref float y, Action onMinus, Action onPlus)
        {
            var row = CreateSolid(_contentRoot, "StepRow",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, y), new Vector2(-36f, 48f), new Color(0.068f, 0.088f, 0.120f, 0.85f));
            _dynamicRows.Add(row);

            var lbl = CreateText(row.transform, label, 15, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
            SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.55f, 1f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), Vector2.zero);

            CreateButton(row.transform, "－", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-206f, 0f), new Vector2(46f, 34f), CardSurface, ChampagneGold, 18, onMinus);

            var val = CreateText(row.transform, valueText, 15, FontStyle.Bold, JadeCyan, TextAnchor.MiddleCenter);
            SetRect(val.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-72f, 0f), new Vector2(126f, 34f));

            CreateButton(row.transform, "＋", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-18f, 0f), new Vector2(46f, 34f), CardSurface, ChampagneGold, 18, onPlus);

            y -= 56f;
        }

        private void AddMultiChoiceRow(string label, string[] options, int activeIdx, ref float y, Action<int> onPick)
        {
            var row = CreateSolid(_contentRoot, "ChoiceRow",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, y), new Vector2(-24f, 52f), new Color(0f, 0f, 0f, 0f));
            _dynamicRows.Add(row);
            var sep = CreateSolid(row.transform, "Hairline", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(0f, 1f), BotwHairline);
            sep.GetComponent<Image>().raycastTarget = false;

            var lbl = CreateText(row.transform, label, 15, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
            SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.36f, 1f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), Vector2.zero);

            int n = options.Length;
            float btnW = n >= 5 ? 88f : n == 4 ? 106f : n == 3 ? 136f : 180f;
            float gap = 8f;
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                bool sel = i == activeIdx;
                float rx = -12f - (n - 1 - i) * (btnW + gap);
                var b = CreateButton(row.transform, options[i],
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(rx, 0f), new Vector2(btnW, 34f),
                    sel ? CardActive : CardSurface, sel ? ChampagneGold : IvoryText, 13, () => onPick?.Invoke(idx));
                if (sel)
                {
                    var br = CreateSolid(b.transform, "CornerSel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, ChampagneGold);
                    var brImg = br.GetComponent<Image>();
                    brImg.sprite = UIItemIconFactory.GetBotwCornerBracketSprite();
                    brImg.type = Image.Type.Sliced;
                    brImg.raycastTarget = false;
                }
            }
            y -= 62f;
        }

        private void AddToggleRow(string label, string btnALbl, bool aOn, string btnBLbl, bool bOn, ref float y, Action onA, Action onB)
        {
            var row = CreateSolid(_contentRoot, "ToggleRow",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, y), new Vector2(-24f, 52f), new Color(0f, 0f, 0f, 0f));
            _dynamicRows.Add(row);
            var sep = CreateSolid(row.transform, "Hairline", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(0f, 1f), BotwHairline);
            sep.GetComponent<Image>().raycastTarget = false;

            var lbl = CreateText(row.transform, label, 15, FontStyle.Bold, IvoryText, TextAnchor.MiddleLeft);
            SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(0.42f, 1f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), Vector2.zero);

            var bA = CreateButton(row.transform, btnALbl, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-224f, 0f), new Vector2(196f, 34f), aOn ? CardActive : CardSurface, aOn ? EmeraldAccent : MutedText, 13, onA);
            if (aOn)
            {
                var brA = CreateSolid(bA.transform, "CornerSel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, EmeraldAccent);
                var brAImg = brA.GetComponent<Image>();
                brAImg.sprite = UIItemIconFactory.GetBotwCornerBracketSprite(); brAImg.type = Image.Type.Sliced; brAImg.raycastTarget = false;
            }
            var bB = CreateButton(row.transform, btnBLbl, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-18f, 0f), new Vector2(196f, 34f), bOn ? CardActive : CardSurface, bOn ? JadeCyan : MutedText, 13, onB);
            if (bOn)
            {
                var brB = CreateSolid(bB.transform, "CornerSel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, JadeCyan);
                var brBImg = brB.GetComponent<Image>();
                brBImg.sprite = UIItemIconFactory.GetBotwCornerBracketSprite(); brBImg.type = Image.Type.Sliced; brBImg.raycastTarget = false;
            }
            y -= 62f;
        }

        // ==================== PRIMITIVES ====================
        private GameObject CreateLuxuryPanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            SetRect(rt, aMin, aMax, pivot, pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = UIItemIconFactory.GetBotwSlotTileSprite(); img.type = Image.Type.Sliced; img.color = col;
            return go;
        }

        private GameObject CreateSolid(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            SetRect(rt, aMin, aMax, pivot, pos, size);
            var img = go.AddComponent<Image>();
            img.sprite = _solidSprite; img.type = Image.Type.Sliced; img.color = col;
            return go;
        }

        private GameObject CreateButton(Transform parent, string label, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color bg, Color txtCol, int fontSize, Action onClick)
        {
            var go = CreateLuxuryPanel(parent, $"Btn_{label}", aMin, aMax, pivot, pos, size, bg);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            btn.onClick.AddListener(() => onClick?.Invoke());
            var txt = CreateText(go.transform, label, fontSize, FontStyle.Bold, txtCol, TextAnchor.MiddleCenter);
            SetRect(txt.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8f, -4f));
            return go;
        }

        private Text CreateText(Transform parent, string content, int size, FontStyle style, Color col, TextAnchor align)
        {
            var go = new GameObject("Txt");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = _font; t.text = content; t.fontSize = size; t.fontStyle = style;
            t.color = col; t.alignment = align; t.raycastTarget = false;
            return t;
        }

        private static void SetRect(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }
    }
}
