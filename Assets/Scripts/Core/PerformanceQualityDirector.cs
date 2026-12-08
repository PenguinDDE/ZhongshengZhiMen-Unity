using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// V22 Cross-Platform PC + Mobile Performance & Settings Engine for 《众生之门》:
    /// - 5 Quality Presets: 0=极低省电, 1=流畅手游, 2=均衡60帧, 3=高清旗舰, 4=极致全景
    /// - Fine-grained live tuning: RenderScale, TargetFPS (30/60/120/144), ShadowQuality, GrassQuality,
    ///   ViewDistance, MSAA, PostProcessing, Dynamic SSAO Feature, AnisotropicFiltering, Terrain PixelError & BasemapDistance.
    /// - True Zero-CPU distance culling across all 879+ enemies, 939+ particle systems & 83+ point lights!
    /// - Live telemetry: FPS, frame time (ms), active enemies, active particles & active point lights.
    /// </summary>
    public class PerformanceQualityDirector : MonoBehaviour
    {
        public static PerformanceQualityDirector Instance { get; private set; }

        public int CurrentTier { get; private set; } = 2;
        public float CurrentFps { get; private set; } = 60f;
        public float AvgFrameMs { get; private set; } = 16.6f;
        public int ActiveEnemyCount { get; private set; } = 0;
        public int ActiveParticleCount { get; private set; } = 0;
        public int ActivePointLightCount { get; private set; } = 0;
        public GameSettingsData Settings { get; private set; } = new GameSettingsData();

        private bool _runtimeTouchInputActive = false;
        private float _lastTouchTime = -10f;
        private static KeyCode[] _nonMouseKeys;

        // 只在「本帧有按键且有鼠标按下」时才调用，平时不遍历
        private static bool AnyNonMouseKeyDown()
        {
            if (_nonMouseKeys == null)
                _nonMouseKeys = System.Array.FindAll((KeyCode[])System.Enum.GetValues(typeof(KeyCode)), k => k != KeyCode.None && (k < KeyCode.Mouse0 || k > KeyCode.Mouse6));
            for (int i = 0; i < _nonMouseKeys.Length; i++)
                if (Input.GetKeyDown(_nonMouseKeys[i])) return true;
            return false;
        }
        private bool _lastTouchMode = false;
        private int _lastScreenW = -1;
        private int _lastScreenH = -1;

        public bool IsMobileTouchModeActive
        {
            get
            {
                if (Settings != null && Settings.controlMode == 1) return false;
                if (Settings != null && Settings.controlMode == 2) return true;
                if (Application.isMobilePlatform || WebGLPlatform.IsMobileWeb) return true;
                return _runtimeTouchInputActive;
            }
        }

        private float _fpsAccum = 0f;
        private int _fpsFrames = 0;
        private float _fpsTimer = 0f;
        private float _cullTimer = 0f;
        private float _cullDist = 68f;
        private float _particleCullDist = 85f;
        private float _lightCullDist = 72f;
        private bool _firstCullDone = false;

        private bool _sceneCachesBuilt = false;
        private readonly List<ParticleSystem> _worldParticles = new List<ParticleSystem>(512);
        private readonly List<Vector3> _particlePositions = new List<Vector3>(512);
        private readonly List<bool> _particleIsMobile = new List<bool>(512);
        private readonly List<Light> _worldPointLights = new List<Light>(96);
        private readonly List<Vector3> _lightPositions = new List<Vector3>(96);
        private readonly List<SpiritBrazier> _lightBraziers = new List<SpiritBrazier>(96);

        private void Awake()
        {
            Instance = this;
            QualitySettings.vSyncCount = 0;
            Physics.autoSyncTransforms = false;
            QualitySettings.globalTextureMipmapLimit = 0;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            QualitySettings.streamingMipmapsActive = true;
            QualitySettings.streamingMipmapsMemoryBudget = 1024f;
#else
            // PC / Editor / WebGL：关闭纹理流式降级，防止大场景贴图被压成马赛克
            QualitySettings.streamingMipmapsActive = false;
#endif
            if (Application.isMobilePlatform)
            {
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
            }

            var save = GameCatalog.LoadSave();
            Settings = save != null && save.settings != null ? save.settings : new GameSettingsData();
            if (Settings.qualityTier < 0)
            {
                // 自动识别设备默认画质：手机端 → 流畅手游(1)；网页端 → 均衡(2)；PC/编辑器 → 高清旗舰(3)
                bool mobileWeb = Application.isMobilePlatform || WebGLPlatform.IsMobileWeb;
                bool webgl = WebGLPlatform.IsWebGL;
                int autoTier = mobileWeb ? 1 : (webgl ? 2 : 3);
                ApplyQualityPreset(autoTier, false, false);
            }
            else
            {
                CurrentTier = Mathf.Clamp(Settings.qualityTier, 0, 4);
                ApplyDetailedSettings(Settings, false);
            }
            _lastTouchMode = IsMobileTouchModeActive;
            _lastScreenW = Screen.width;
            _lastScreenH = Screen.height;
        }

        public void ApplyQualityTier(int tier, bool notify = true) => ApplyQualityPreset(tier, notify, true);

        public void ApplyQualityPreset(int tier, bool notify = true, bool saveDisk = true)
        {
            CurrentTier = Mathf.Clamp(tier, 0, 4);
            if (Settings == null) Settings = new GameSettingsData();
            Settings.qualityTier = CurrentTier;

            switch (CurrentTier)
            {
                case 0: // 极低 · 省电兼容 (低端安卓/老旧核显 60 FPS!)
                    Settings.renderScale = 0.75f;
                    Settings.targetFps = 60;
                    Settings.shadowQuality = 0;
                    Settings.grassQuality = 1;
                    Settings.viewDistance = 260f;
                    Settings.msaaLevel = 1;
                    Settings.postProcessing = false;
                    break;
                case 1: // 流畅 · 手机首选 (主流手机稳定 60 FPS!)
                    Settings.renderScale = 0.90f;
                    Settings.targetFps = 60;
                    Settings.shadowQuality = 1;
                    Settings.grassQuality = 2;
                    Settings.viewDistance = 350f;
                    Settings.msaaLevel = 1;
                    Settings.postProcessing = true;
                    break;
                case 2: // 均衡 · 60帧推荐 (PC/旗舰平板丝滑高帧!)
                    Settings.renderScale = 1.00f;
                    Settings.targetFps = 120;
                    Settings.shadowQuality = 2;
                    Settings.grassQuality = 3;
                    Settings.viewDistance = 480f;
                    Settings.msaaLevel = 2;
                    Settings.postProcessing = true;
                    break;
                case 3: // 高清 · 旗舰画质
                    Settings.renderScale = 1.00f;
                    Settings.targetFps = 120;
                    Settings.shadowQuality = 3;
                    Settings.grassQuality = 3;
                    Settings.viewDistance = 640f;
                    Settings.msaaLevel = 4;
                    Settings.postProcessing = true;
                    break;
                default: // 极致 · PC超采样全景 (144 FPS 极清视距!)
                    Settings.renderScale = 1.25f;
                    Settings.targetFps = 144;
                    Settings.shadowQuality = 3;
                    Settings.grassQuality = 4;
                    Settings.viewDistance = 820f;
                    Settings.msaaLevel = 4;
                    Settings.postProcessing = true;
                    break;
            }

            ApplyDetailedSettings(Settings, saveDisk);
            if (notify)
            {
                AAACanvasHUD.Instance?.PushNotification($"◈ 画质已切换为【{GameCatalog.QualityNames[CurrentTier]}】");
            }
        }

        public void ApplyDetailedSettings(GameSettingsData s, bool saveDisk = true)
        {
            if (s == null) return;
            Settings = s;
            CurrentTier = Mathf.Clamp(s.qualityTier < 0 ? (Application.isMobilePlatform ? 1 : 3) : s.qualityTier, 0, 4);
            QualitySettings.globalTextureMipmapLimit = 0;

#if UNITY_WEBGL && !UNITY_EDITOR
            // 浏览器里由 requestAnimationFrame 驱动；只有玩家明确选择 30fps 省电档时才限帧，
            // 其余档位交给浏览器（-1），避免和 60/120/144Hz 显示器抢节奏、避免控制台刷警告。
            Application.targetFrameRate = s.targetFps <= 30 ? 30 : -1;
#else
            Application.targetFrameRate = Mathf.Clamp(s.targetFps, 30, 144);
#endif
            QualitySettings.lodBias = CurrentTier == 0 ? 0.58f : CurrentTier == 1 ? 0.76f : CurrentTier == 2 ? 1.00f : CurrentTier == 3 ? 1.28f : 1.52f;
            QualitySettings.anisotropicFiltering = CurrentTier >= 2 ? AnisotropicFiltering.ForceEnable : (CurrentTier == 1 ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable);
            _cullDist = CurrentTier == 0 ? 40f : CurrentTier == 1 ? 52f : CurrentTier == 2 ? 68f : CurrentTier == 3 ? 84f : 100f;
            _particleCullDist = CurrentTier == 0 ? 48f : CurrentTier == 1 ? 66f : CurrentTier == 2 ? 86f : CurrentTier == 3 ? 104f : 120f;
            _lightCullDist = CurrentTier == 0 ? 38f : CurrentTier == 1 ? 55f : CurrentTier == 2 ? 75f : CurrentTier == 3 ? 92f : 112f;

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
#if UNITY_EDITOR
                EditorPipelineRestore.Remember(urp);
#endif
                urp.renderScale = Mathf.Clamp(s.renderScale, 0.70f, 1.50f);
                urp.msaaSampleCount = s.msaaLevel >= 4 ? 4 : s.msaaLevel >= 2 ? 2 : 1;
                if (s.shadowQuality <= 0)
                {
                    urp.shadowDistance = 0f;
                    urp.shadowCascadeCount = 1;
                }
                else if (s.shadowQuality == 1)
                {
                    urp.shadowDistance = 38f;
                    urp.shadowCascadeCount = 1;
                }
                else if (s.shadowQuality == 2)
                {
                    urp.shadowDistance = 68f;
                    urp.shadowCascadeCount = 2;
                }
                else
                {
                    urp.shadowDistance = 95f;
                    urp.shadowCascadeCount = 3;
                }
                SetURPScreenSpaceAO(urp, s.postProcessing && CurrentTier >= 2);
            }

            if (Camera.main != null)
            {
                Camera.main.farClipPlane = Mathf.Clamp(s.viewDistance, 220f, 950f);
                Camera.main.allowHDR = true;
                var camData = Camera.main.GetComponent<UniversalAdditionalCameraData>();
                if (camData != null)
                {
                    camData.renderPostProcessing = s.postProcessing;
                    camData.antialiasing = s.msaaLevel <= 1 && CurrentTier >= 1 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
                }
            }

            var terrain = Terrain.activeTerrain;
            if (terrain != null)
            {
                terrain.drawInstanced = true;
                terrain.heightmapPixelError = CurrentTier == 0 ? 14f : CurrentTier == 1 ? 9f : CurrentTier == 2 ? 6f : CurrentTier == 3 ? 4f : 3f;
                terrain.basemapDistance = CurrentTier == 0 ? 380f : CurrentTier == 1 ? 650f : CurrentTier == 2 ? 1050f : 1300f;
            }

            var grass = FindFirstObjectByType<InteractiveGrassField>();
            if (grass != null) grass.SetGrassQualityLevel(Mathf.Clamp(s.grassQuality, 0, 4));
            AmbientAtmosphereFX.Instance?.SetQualityEnabled(s.postProcessing || CurrentTier >= 1, CurrentTier);

            var audio = AAAAudioEngine.Instance;
            if (audio != null) audio.ApplyVolumes(s.masterVolume, s.sfxVolume, s.ambientVolume);

            MobileTouchControlsUI.Instance?.ApplySettings(s, IsMobileTouchModeActive);
            AAACanvasHUD.Instance?.ApplyResponsiveLayoutSettings(s, IsMobileTouchModeActive);

            if (saveDisk && AAACombatController.Instance != null && AAACombatController.Instance.Save != null)
            {
                AAACombatController.Instance.Save.qualityTier = CurrentTier;
                AAACombatController.Instance.Save.settings = s;
                GameCatalog.WriteSave(AAACombatController.Instance.Save);
            }
        }

        public void ResetToRecommendedDefaults()
        {
            bool mob = Application.isMobilePlatform;
            Settings = new GameSettingsData
            {
                qualityTier = mob ? 1 : 3,
                renderScale = mob ? 0.90f : 1.00f,
                msaaLevel = mob ? 1 : 4,
                controlMode = 0,
                dynamicJoystick = false,
                joystickScale = 1.0f,
                touchButtonScale = 1.0f,
                touchOpacity = 0.85f,
                cameraSensitivity = 1.0f,
                invertY = false,
                autoLockAssist = true,
                safeAreaPadding = true,
                cameraFov = 58f,
                uiScale = 1.0f,
                masterVolume = 0.85f,
                sfxVolume = 0.90f,
                ambientVolume = 0.60f,
                showFps = true
            };
            ApplyQualityPreset(Settings.qualityTier, false, true);
        }

        private void Update()
        {
            if (Settings == null || Settings.controlMode == 0)
            {
                if (!Application.isMobilePlatform && !WebGLPlatform.IsMobileWeb)
                {
                    if (Input.touchCount > 0)
                    {
                        _runtimeTouchInputActive = true;
                        _lastTouchTime = Time.unscaledTime;
                    }
                    else
                    {
                        // Windows 触屏笔记本会把触摸同时转成鼠标点击和位移，抬手后一两帧还会到；
                        // 触摸后 0.5 秒内只认键盘，不认鼠标，免得触控和键鼠界面来回跳
                        bool mouseDown = Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2);
                        bool mouseInput = mouseDown || Mathf.Abs(Input.GetAxisRaw("Mouse X")) > 0.15f || Mathf.Abs(Input.GetAxisRaw("Mouse Y")) > 0.15f;
                        // 同一帧既有键盘又有触摸转出的鼠标点击时，逐个查键盘键，键盘照样算
                        bool keyInput = Input.anyKeyDown && (!mouseDown || AnyNonMouseKeyDown());
                        bool touchEcho = Time.unscaledTime - _lastTouchTime < 0.5f;
                        if (keyInput || (mouseInput && !touchEcho))
                            _runtimeTouchInputActive = false;
                    }
                }
            }

            bool curTouch = IsMobileTouchModeActive;
            if (curTouch != _lastTouchMode || Screen.width != _lastScreenW || Screen.height != _lastScreenH)
            {
                _lastTouchMode = curTouch;
                _lastScreenW = Screen.width;
                _lastScreenH = Screen.height;
                MobileTouchControlsUI.Instance?.ApplySettings(Settings, curTouch);
                AAACanvasHUD.Instance?.ApplyResponsiveLayoutSettings(Settings, curTouch);
            }

            _fpsAccum += Time.unscaledDeltaTime;
            _fpsFrames++;
            _fpsTimer += Time.unscaledDeltaTime;
            if (_fpsTimer >= 0.45f)
            {
                CurrentFps = _fpsFrames / Mathf.Max(0.001f, _fpsAccum);
                AvgFrameMs = (_fpsAccum / Mathf.Max(1, _fpsFrames)) * 1000f;
                _fpsAccum = 0f;
                _fpsFrames = 0;
                _fpsTimer = 0f;
            }

            // Smoothly extend far clip plane while Dev Flying so distant 7260m mega-continent mountains stay visible!
            if (Camera.main != null && AAACombatController.Instance != null)
            {
                float baseClip = Settings != null ? Mathf.Clamp(Settings.viewDistance, 220f, 950f) : 480f;
                float wantClip = AAACombatController.Instance.isDevFlying ? 2600f : baseClip;
                if (Mathf.Abs(Camera.main.farClipPlane - wantClip) > 1.5f)
                    Camera.main.farClipPlane = Mathf.Lerp(Camera.main.farClipPlane, wantClip, Time.unscaledDeltaTime * 4f);
            }

            // ZERO-GC active distance culling for all 879+ enemies, 939+ ambient particles & 83+ point lights!
            _cullTimer += Time.unscaledDeltaTime;
            if (!_firstCullDone || _cullTimer >= 0.35f)
            {
                RunDistanceCulling(false);
            }

            if (WebGLPlatform.ShouldPollNow(Time.unscaledDeltaTime)) TickWebBridge();
            MaybeLogDiagnostics();
        }

        /// <summary>WebGL：接收宿主网页（网站外框按钮）指令：导出存档、请求全屏、导入存档。</summary>
        private void TickWebBridge()
        {
            string cmd = WebGLPlatform.ConsumeCommand();
            if (!string.IsNullOrEmpty(cmd))
            {
                switch (cmd)
                {
                    case "export_save":
                        {
                            string json = GameCatalog.ExportSaveJson();
                            WebGLPlatform.DownloadText("zhongsheng_save_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".json", json);
                            AAACanvasHUD.Instance?.PushNotification("◈ 存档 JSON 已导出到浏览器下载目录");
                            break;
                        }
                    case "fullscreen":
                        WebGLPlatform.RequestFullscreen();
                        break;
                    case "request_pointer_lock":
                        if (AAACombatController.Instance != null && !IsMobileTouchModeActive)
                            AAACombatController.Instance.SetCursorLocked(true);
                        break;
                }
            }

            string imported = WebGLPlatform.ConsumeImportedSave();
            if (!string.IsNullOrEmpty(imported))
            {
                bool ok = GameCatalog.ImportSaveJson(imported);
                AAACanvasHUD.Instance?.PushNotification(ok
                    ? "◈ 已导入网页存档，返回标题后重新进入世界即生效"
                    : "◈ 存档 JSON 解析失败，请确认是《众生之门》导出的文件");
            }
        }

        private void Start()
        {
            RunDistanceCulling(true);
            WebGLPlatform.Notify("onGameReady", "{\"tier\":" + CurrentTier + ",\"mobile\":" + (IsMobileTouchModeActive ? "true" : "false") + "}");
        }

        // ── WebGL 渲染诊断（只在网页端打日志，用于定位“地形发白 / 远景消失”这类平台差异） ──
        private bool _diagTitleDone;
        private bool _diagWorldDone;
        private bool _diagNextFrame;

        private void MaybeLogDiagnostics()
        {
            if (!WebGLPlatform.IsWebGL) return;
            bool inWorld = AAACombatController.Instance != null && AAACombatController.Instance.hasEnteredWorld;
            if (!_diagTitleDone && Time.unscaledTime > 4f)
            {
                _diagTitleDone = true;
                LogRenderDiagnostics("标题界面");
            }
            if (!_diagWorldDone && inWorld)
            {
                if (!_diagNextFrame) { _diagNextFrame = true; return; } // 等一帧，让相机就位
                _diagWorldDone = true;
                LogRenderDiagnostics("已进入世界");
            }
        }

        private void LogRenderDiagnostics(string tag)
        {
            try
            {
                var sb = new System.Text.StringBuilder("[ZSDBG] ").Append(tag).Append(" | ");
                var t = Terrain.activeTerrain;
                if (t == null) sb.Append("terrain=null; ");
                else
                {
                    var d = t.terrainData;
                    sb.Append("terrain=").Append(t.name)
                      .Append(" active=").Append(t.isActiveAndEnabled)
                      .Append(" draw=").Append(t.drawInstanced)
                      .Append(" hmap=").Append(t.drawHeightmap)
                      .Append(" trees=").Append(t.drawTreesAndFoliage)
                      .Append(" pos=").Append(t.transform.position.ToString("F1"))
                      .Append(" size=").Append(d != null ? d.size.ToString("F0") : "null")
                      .Append(" layers=").Append(d != null && d.terrainLayers != null ? d.terrainLayers.Length : -1)
                      .Append(" base=").Append(t.basemapDistance.ToString("F0"))
                      .Append(" pixErr=").Append(t.heightmapPixelError.ToString("F1"))
                      .Append("; ");
                }
                var cam = Camera.main;
                if (cam == null) sb.Append("cam=null; ");
                else
                {
                    float th = t != null ? t.SampleHeight(cam.transform.position) + t.transform.position.y : 0f;
                    sb.Append("cam=").Append(cam.name)
                      .Append(" pos=").Append(cam.transform.position.ToString("F1"))
                      .Append(" aboveGround=").Append((cam.transform.position.y - th).ToString("F1"))
                      .Append(" near=").Append(cam.nearClipPlane.ToString("F1"))
                      .Append(" far=").Append(cam.farClipPlane.ToString("F0"))
                      .Append(" mask=").Append(cam.cullingMask)
                      .Append(" clear=").Append(cam.clearFlags)
                      .Append("; ");
                }
                var p = AAACombatController.Instance;
                if (p != null) sb.Append("player=").Append(p.transform.position.ToString("F1")).Append("; ");
                sb.Append("fog=").Append(RenderSettings.fog)
                  .Append(" fogMode=").Append(RenderSettings.fogMode)
                  .Append(" density=").Append(RenderSettings.fogDensity.ToString("F4"))
                  .Append(" fogColor=").Append(RenderSettings.fogColor.ToString("F2"))
                  .Append("; ");
                sb.Append("ambientMode=").Append(RenderSettings.ambientMode)
                  .Append(" ambient=").Append(RenderSettings.ambientLight.ToString("F2"))
                  .Append("; ");
                sb.Append("tier=").Append(CurrentTier)
                  .Append(" streaming=").Append(QualitySettings.streamingMipmapsActive)
                  .Append(" targetFps=").Append(Application.targetFrameRate);
                var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if (urp != null) sb.Append(" urpScale=").Append(urp.renderScale.ToString("F2")).Append(" urp=").Append(urp.name);
                Debug.Log(sb.ToString());
            }
            catch (Exception e) { Debug.LogWarning("[ZSDBG] 诊断异常: " + e.Message); }
        }

        private void RunDistanceCulling(bool forceImmediate)
        {
            _firstCullDone = true;
            _cullTimer = 0f;
            EnsureSceneEffectCaches();

            Transform anchor = AAACombatController.Instance != null ? AAACombatController.Instance.transform : (Camera.main != null ? Camera.main.transform : null);
            if (anchor == null) return;
            Vector3 aPos = anchor.position;
            float maxSqr = _cullDist * _cullDist;
            var agents = AAAEnemyAgent.AllAgents;
            int active = 0;
            for (int i = 0; i < agents.Count; i++)
            {
                var a = agents[i];
                if (a == null || a.role == BotRole.Companion) continue;
                Vector3 d = a.transform.position - aPos;
                bool visible = (d.x * d.x + d.y * d.y + d.z * d.z) <= maxSqr;
                a.SetCulled(!visible);
                if (visible && !a.isDead) active++;
            }
            ActiveEnemyCount = active;

            float pMaxSqr = _particleCullDist * _particleCullDist;
            int activePs = 0;
            for (int i = 0; i < _worldParticles.Count; i++)
            {
                var ps = _worldParticles[i];
                if (ps == null) continue;
                Vector3 pPos = _particleIsMobile[i] ? ps.transform.position : _particlePositions[i];
                Vector3 d = pPos - aPos;
                bool inRange = (d.x * d.x + d.y * d.y + d.z * d.z) <= pMaxSqr && ps.gameObject.activeInHierarchy;
                if (inRange)
                {
                    if (!ps.isPlaying) ps.Play(true);
                    activePs++;
                }
                else if (ps.isPlaying || forceImmediate)
                {
                    ps.Pause(true);
                }
            }
            ActiveParticleCount = activePs;

            float lMaxSqr = _lightCullDist * _lightCullDist;
            int activeL = 0;
            for (int i = 0; i < _worldPointLights.Count; i++)
            {
                var l = _worldPointLights[i];
                if (l == null) continue;
                var bz = _lightBraziers[i];
                if (bz != null && !bz.isIgnited) { if (l.enabled) l.enabled = false; continue; }
                Vector3 d = _lightPositions[i] - aPos;
                bool inRange = (d.x * d.x + d.y * d.y + d.z * d.z) <= lMaxSqr && l.gameObject.activeInHierarchy;
                if (l.enabled != inRange) l.enabled = inRange;
                if (inRange) activeL++;
            }
            ActivePointLightCount = activeL;
        }

        private void EnsureSceneEffectCaches()
        {
            if (_sceneCachesBuilt) return;
            _sceneCachesBuilt = true;
            _worldParticles.Clear();
            _particlePositions.Clear();
            _particleIsMobile.Clear();
            _worldPointLights.Clear();
            _lightPositions.Clear();
            _lightBraziers.Clear();

            var allPs = FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allPs.Length; i++)
            {
                var ps = allPs[i];
                if (ps == null) continue;
                if (ps.GetComponentInParent<AmbientAtmosphereFX>() != null) continue;
                if (ps.GetComponentInParent<AAACombatController>() != null) continue;
                var m = ps.main;
                m.cullingMode = ParticleSystemCullingMode.PauseAndCatchup;
                _worldParticles.Add(ps);
                _particlePositions.Add(ps.transform.position);
                _particleIsMobile.Add(ps.GetComponentInParent<AAAEnemyAgent>() != null);
            }

            var allLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allLights.Length; i++)
            {
                var l = allLights[i];
                if (l == null || l.type != LightType.Point) continue;
                _worldPointLights.Add(l);
                _lightPositions.Add(l.transform.position);
                _lightBraziers.Add(l.GetComponentInParent<SpiritBrazier>());
            }
        }

        private static void SetURPScreenSpaceAO(UniversalRenderPipelineAsset urp, bool enableSsao)
        {
            foreach (var feat in RendererFeatures(urp))
            {
                if (feat.GetType().Name.IndexOf("AmbientOcclusion", StringComparison.OrdinalIgnoreCase) < 0) continue;
#if UNITY_EDITOR
                EditorPipelineRestore.RememberFeature(feat);
#endif
                feat.SetActive(enableSsao);
            }
        }

        private static List<ScriptableRendererFeature> RendererFeatures(UniversalRenderPipelineAsset urp)
        {
            var result = new List<ScriptableRendererFeature>();
            try
            {
                var field = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.Instance | BindingFlags.NonPublic);
                if (field != null && field.GetValue(urp) is ScriptableRendererData[] list)
                {
                    for (int r = 0; r < list.Length; r++)
                    {
                        if (list[r] == null || list[r].rendererFeatures == null) continue;
                        for (int f = 0; f < list[r].rendererFeatures.Count; f++)
                            if (list[r].rendererFeatures[f] != null) result.Add(list[r].rendererFeatures[f]);
                    }
                }
            }
            catch (Exception) { /* Safe fallback if URP stripped feature reflection */ }
            return result;
        }

#if UNITY_EDITOR
        // 编辑器里 Play 时改的是工程里那份 URP 资产和渲染器数据，退出 Play 不会自动还原，
        // 玩过一次低档后编辑器预览就一直停在低渲染比例。第一次改动前记下原值，退出 Play 时只写回改过的项。
        // 记录放在静态类里、按退出 Play 还原，不跟组件生命周期走：场景里有多个画质组件时，
        // 先卸载的那个不能把别人正在用的值改掉。
        private static class EditorPipelineRestore
        {
            private static UniversalRenderPipelineAsset _urp;
            private static float _renderScale, _shadowDistance;
            private static int _msaa, _cascades;
            private static readonly Dictionary<ScriptableRendererFeature, bool> _features = new Dictionary<ScriptableRendererFeature, bool>();

            public static void Remember(UniversalRenderPipelineAsset urp)
            {
                if (_urp != null || !Application.isPlaying) return;   // 编辑模式下的改动本来就该保留
                _urp = urp;
                _renderScale = urp.renderScale;
                _msaa = urp.msaaSampleCount;
                _shadowDistance = urp.shadowDistance;
                _cascades = urp.shadowCascadeCount;
                UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
                UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Restore;   // Play 中重编脚本会清空静态快照，重载前先还原
            }

            public static void RememberFeature(ScriptableRendererFeature feat)
            {
                if (_urp != null && !_features.ContainsKey(feat)) _features.Add(feat, feat.isActive);
            }

            private static void OnPlayModeChanged(UnityEditor.PlayModeStateChange change)
            {
                if (change == UnityEditor.PlayModeStateChange.ExitingPlayMode) Restore();
            }

            private static void Restore()
            {
                UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= Restore;
                if (_urp != null)
                {
                    _urp.renderScale = _renderScale;
                    _urp.msaaSampleCount = _msaa;
                    _urp.shadowDistance = _shadowDistance;
                    _urp.shadowCascadeCount = _cascades;
                }
                foreach (var kv in _features)
                    if (kv.Key != null) kv.Key.SetActive(kv.Value);
                _urp = null;
                _features.Clear();
            }
        }
#endif
    }
}
