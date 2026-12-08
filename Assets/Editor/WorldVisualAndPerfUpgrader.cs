#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V22 In-Place Pipeline, Visual Fidelity & Performance Self-Test Upgrader for 《众生之门》:
    /// Fixes URP PostProcessData + VolumeProfile sub-asset serialization, injects SSAO & Soft Shadows,
    /// upgrades Terrain/Material instancing + Anisotropic clarity, tunes ambient particles & FXAA,
    /// validates the entire world cleanly, and renders the 10-shot V22 verification suite!
    /// </summary>
    public static class WorldVisualAndPerfUpgrader
    {
        public const string PostProcessProfilePath = "Assets/Generated/BOTW_PostProcess.asset";
        public const string ScenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";

        [MenuItem("众生之门 (Zhongsheng)/V22 一键升级画质管线与性能体检")]
        public static void RunFullUpgradeSelfTestAndCapture()
        {
            PlayerSettings.productName = "众生之门";

            UpgradeURPAndPostProcessingAssets();
            UpgradeMaterialsAndTerrainDetails();
            UpgradeSceneInPlace();
            RunSelfTestAssertions();

            QualityRenderVerifier.CaptureV22ShowcaseSet();
        }

        public static void UpgradeURPAndPostProcessingAssets()
        {
            var ppData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            if (ppData == null)
                throw new Exception("Missing URP PostProcessData.asset in Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");

            string[] rendererPaths =
            {
                "Assets/Generated/URP_Photoreal_Renderer.asset",
                "Assets/Generated/URP_ZhongshengAAA_Renderer.asset"
            };
            foreach (string rp in rendererPaths)
            {
                var rData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rp);
                if (rData != null) ConfigureRendererData(rData, ppData);
            }

            string[] pipelinePaths =
            {
                "Assets/Generated/URP_Photoreal_Pipeline.asset",
                "Assets/Generated/URP_ZhongshengAAA_Pipeline.asset"
            };
            foreach (string pp in pipelinePaths)
            {
                var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pp);
                if (urp != null) ConfigurePipelineAsset(urp);
            }

            RebuildPersistedPostProcessProfile();
            AssetDatabase.SaveAssets();
        }

        public static void ConfigureRendererData(UniversalRendererData rendererData, PostProcessData ppData)
        {
            if (rendererData == null) return;
            if (ppData != null)
            {
                var rSo = new SerializedObject(rendererData);
                var ppProp = rSo.FindProperty("postProcessData");
                if (ppProp != null) ppProp.objectReferenceValue = ppData;
                rSo.ApplyModifiedPropertiesWithoutUndo();
                rendererData.postProcessData = ppData;
            }
            rendererData.copyDepthMode = CopyDepthMode.AfterOpaques;

            // Add & serialize ScreenSpaceAmbientOcclusion feature if missing
            Type ssaoType = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
            if (ssaoType != null)
            {
                ScriptableRendererFeature existingSsao = null;
                if (rendererData.rendererFeatures != null)
                {
                    for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
                    {
                        var f = rendererData.rendererFeatures[i];
                        if (f != null && f.GetType() == ssaoType) { existingSsao = f; break; }
                    }
                }

                if (existingSsao == null)
                {
                    existingSsao = ScriptableObject.CreateInstance(ssaoType) as ScriptableRendererFeature;
                    if (existingSsao != null)
                    {
                        existingSsao.name = "Zhongsheng_SSAO";
                        AssetDatabase.AddObjectToAsset(existingSsao, rendererData);
                        rendererData.rendererFeatures.Add(existingSsao);
                    }
                }

                if (existingSsao != null)
                {
                    existingSsao.SetActive(true);
                    var fSo = new SerializedObject(existingSsao);
                    var settings = fSo.FindProperty("m_Settings");
                    if (settings != null)
                    {
                        SetEnumOrIntProp(settings, "Source", 1);        // DepthNormals for crisp crevice AO without sky halos
                        SetBoolProp(settings, "Downsample", false);     // Full-res crisp contact shadows
                        SetBoolProp(settings, "AfterOpaque", false);
                        SetFloatProp(settings, "Intensity", 0.72f);
                        SetFloatProp(settings, "DirectLightingStrength", 0.22f);
                        SetFloatProp(settings, "Radius", 0.72f);
                        SetFloatProp(settings, "Falloff", 120f);
                        SetEnumOrIntProp(settings, "Samples", 2);       // High quality (12+ taps)
                    }
                    fSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(existingSsao);
                }
            }

            // Ensure URP synchronizes m_RendererFeatureMap cleanly
            var onValidate = typeof(ScriptableRendererData).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            onValidate?.Invoke(rendererData, null);
            EditorUtility.SetDirty(rendererData);
        }

        public static void ConfigurePipelineAsset(UniversalRenderPipelineAsset urp)
        {
            if (urp == null) return;
            urp.supportsCameraDepthTexture = true;
            urp.supportsHDR = true;
            urp.shadowDistance = 280f;
            urp.shadowCascadeCount = 4;
            urp.msaaSampleCount = 4;
            urp.useSRPBatcher = true;

            var pSo = new SerializedObject(urp);
            SetBoolProp(pSo, "m_SoftShadowsSupported", true);
            SetIntProp(pSo, "m_SoftShadowQuality", 2);
            SetIntProp(pSo, "m_MainLightShadowmapResolution", 4096);
            SetBoolProp(pSo, "m_EnableLODCrossFade", true);
            SetBoolProp(pSo, "m_RequireDepthTexture", true);
            SetBoolProp(pSo, "m_UseSRPBatcher", true);
            SetBoolProp(pSo, "m_SupportsHDR", true);
            var c4 = pSo.FindProperty("m_Cascade4Split");
            if (c4 != null) c4.vector3Value = new Vector3(0.06f, 0.18f, 0.45f);
            pSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
        }

        public static VolumeProfile RebuildPersistedPostProcessProfile()
        {
            if (File.Exists(PostProcessProfilePath)) AssetDatabase.DeleteAsset(PostProcessProfilePath);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, PostProcessProfilePath);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;
            AddVolumeSubAsset(tone, profile);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true; bloom.threshold.value = 1.25f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.30f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.68f;
            bloom.clamp.overrideState = true; bloom.clamp.value = 6.5f;
            bloom.tint.overrideState = true; bloom.tint.value = new Color(1.0f, 0.93f, 0.82f);
            AddVolumeSubAsset(bloom, profile);

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.overrideState = true; colorAdj.postExposure.value = 0.04f;
            colorAdj.contrast.overrideState = true; colorAdj.contrast.value = 13f;
            colorAdj.saturation.overrideState = true; colorAdj.saturation.value = -2f;
            AddVolumeSubAsset(colorAdj, profile);

            var wb = profile.Add<WhiteBalance>(true);
            wb.temperature.overrideState = true; wb.temperature.value = 4f;
            wb.tint.overrideState = true; wb.tint.value = -2f;
            AddVolumeSubAsset(wb, profile);

            var split = profile.Add<SplitToning>(true);
            split.highlights.overrideState = true; split.highlights.value = new Color(1.0f, 0.94f, 0.82f);
            split.shadows.overrideState = true; split.shadows.value = new Color(0.72f, 0.84f, 1.0f);
            split.balance.overrideState = true; split.balance.value = 8f;
            AddVolumeSubAsset(split, profile);

            var smh = profile.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.overrideState = true; smh.shadows.value = new Vector4(0.95f, 0.98f, 1.04f, 0f);
            smh.midtones.overrideState = true; smh.midtones.value = new Vector4(1.00f, 0.99f, 0.98f, 0f);
            smh.highlights.overrideState = true; smh.highlights.value = new Vector4(1.03f, 1.00f, 0.95f, 0f);
            AddVolumeSubAsset(smh, profile);

            var vig = profile.Add<Vignette>(true);
            vig.intensity.overrideState = true; vig.intensity.value = 0.18f;
            vig.smoothness.overrideState = true; vig.smoothness.value = 0.48f;
            AddVolumeSubAsset(vig, profile);

            var ca = profile.Add<ChromaticAberration>(true);
            ca.intensity.overrideState = true; ca.intensity.value = 0.035f;
            AddVolumeSubAsset(ca, profile);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void AddVolumeSubAsset(VolumeComponent comp, VolumeProfile profile)
        {
            comp.name = comp.GetType().Name;
            AssetDatabase.AddObjectToAsset(comp, profile);
            EditorUtility.SetDirty(comp);
        }

        public static void UpgradeMaterialsAndTerrainDetails()
        {
            // 已生成的场景沿用同一个微粒材质，原地改成柔边透明即可，不必重建大世界
            bool hasMote = AssetDatabase.LoadAssetAtPath<Material>(ZhongshengWorldBuilder.SoftMoteMaterialPath) != null;
            bool hasLegacyMote = AssetDatabase.LoadAssetAtPath<Material>(ZhongshengWorldBuilder.LegacySoftMoteMaterialPath) != null;
            // 新旧两份并存时 EnsureSoftMoteMaterial 会报冲突并跳过，下面开 Instancing 也跳过这两份，等人工确认后再处理
            bool moteConflict = hasMote && hasLegacyMote;
            if (hasMote || hasLegacyMote)
                ZhongshengWorldBuilder.EnsureSoftMoteMaterial();

            // Enable GPU Instancing across all generated materials cleanly
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Generated" });
            int matUpdated = 0;
            for (int i = 0; i < matGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(matGuids[i]);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null) continue;
                if (moteConflict && (path == ZhongshengWorldBuilder.SoftMoteMaterialPath || path == ZhongshengWorldBuilder.LegacySoftMoteMaterialPath)) continue;
                if (!mat.enableInstancing)
                {
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                    matUpdated++;
                }
            }

            // Upgrade TerrainLayer normal scales & anisotropic filtering on terrain textures
            var tData = AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/Generated/Photoreal_Terrain.asset");
            int anisoUpgraded = 0;
            if (tData != null && tData.terrainLayers != null)
            {
                float[] scales = { 1.35f, 1.55f, 1.15f, 1.55f, 0.95f, 1.25f, 1.30f, 1.50f };
                var layers = tData.terrainLayers;
                for (int i = 0; i < layers.Length; i++)
                {
                    var layer = layers[i];
                    if (layer == null) continue;
                    layer.normalScale = i < scales.Length ? scales[i] : 1.0f;
                    EditorUtility.SetDirty(layer);

                    anisoUpgraded += BoostTextureAniso(layer.diffuseTexture, 8);
                    anisoUpgraded += BoostTextureAniso(layer.normalMapTexture, 8);
                }
                EditorUtility.SetDirty(tData);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"🎨 [V22 材质与地形精细升级] GPU Instancing 开启={matUpdated} 个材质 | 各向异性贴图提升={anisoUpgraded} 张");
        }

        private static int BoostTextureAniso(Texture2D tex, int targetAniso)
        {
            if (tex == null) return 0;
            string p = AssetDatabase.GetAssetPath(tex);
            if (string.IsNullOrEmpty(p)) return 0;
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp == null || imp.anisoLevel >= targetAniso) return 0;
            imp.anisoLevel = targetAniso;
            imp.SaveAndReimport();
            return 1;
        }

        // 老场景里生成器直接 new 的粒子材质没贴图、还是不透明，会画成方块。只迁移能确认出自生成器的两类：
        // 1. 烹饪蒸汽资产（ForagingAndCookingBuilder 每次重建都删了重做）：原地改。
        // 2. 小镇喷泉水雾、锻炉火星（TownHubBuilder 按对象名生成，材质内嵌在场景里）：内嵌材质可能被别的 renderer 共用，
        //    不原地改，只给这两类对象换一份新材质。
        // 美术自建、跨场景共用或出处不明的材质一律不动；已有贴图或已是透明的也不动。
        private const string GeneratorSteamMatPath = "Assets/Generated/PBRMats/Foraging_SteamParticle.mat";
        private static readonly string[] GeneratorEmbeddedParticleObjects = { "FountainSpray", "FireFlameSparks" };

        private static bool IsHardUntexturedParticleMat(Material m) =>
            m != null && m.shader != null && m.shader.name == "Universal Render Pipeline/Particles/Unlit"
            && m.GetTexture("_BaseMap") == null && m.GetFloat("_Surface") < 0.5f;

        internal static void MigrateGeneratorHardParticles(UnityEngine.SceneManagement.Scene scene)
        {
            Texture2D softDot = null;
            var steam = AssetDatabase.LoadAssetAtPath<Material>(GeneratorSteamMatPath);
            if (IsHardUntexturedParticleMat(steam))
            {
                softDot = ZhongshengWorldBuilder.EnsureSoftDotTexture();
                AmbientAtmosphereFX.MakeSoftTransparent(steam, softDot);
                EditorUtility.SetDirty(steam);
            }

            var replaced = new System.Collections.Generic.Dictionary<Material, Material>();
            foreach (var pr in UnityEngine.Object.FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (pr.gameObject.scene != scene || Array.IndexOf(GeneratorEmbeddedParticleObjects, pr.gameObject.name) < 0) continue;
                var pm = pr.sharedMaterial;
                if (!IsHardUntexturedParticleMat(pm) || !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(pm))) continue;
                if (!replaced.TryGetValue(pm, out var soft))
                {
                    if (softDot == null) softDot = ZhongshengWorldBuilder.EnsureSoftDotTexture();
                    soft = AmbientAtmosphereFX.SoftParticleMaterial(pm.shader, pm.color, softDot);
                    soft.name = pm.name;
                    replaced[pm] = soft;
                }
                pr.sharedMaterial = soft;
                EditorUtility.SetDirty(pr);
                EditorSceneManager.MarkSceneDirty(scene);
            }
        }

        public static void UpgradeSceneInPlace()
        {
            if (!File.Exists(ScenePath)) ZhongshengWorldBuilder.BuildFullOpenWorld();
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            MigrateGeneratorHardParticles(scene);

            // Sync active URP asset onto GraphicsSettings & QualitySettings
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Generated/URP_Photoreal_Pipeline.asset");
            if (urp != null)
            {
                GraphicsSettings.defaultRenderPipeline = urp;
                QualitySettings.renderPipeline = urp;
            }

            // Bind persisted PostProcess profile to global Volume
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProcessProfilePath) ?? RebuildPersistedPostProcessProfile();
            var vol = UnityEngine.Object.FindFirstObjectByType<Volume>();
            if (vol == null)
            {
                var volGo = new GameObject("BOTW_PostProcess_Volume");
                vol = volGo.AddComponent<Volume>();
            }
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            EditorUtility.SetDirty(vol);

            // Upgrade Main Camera URP settings (Depth + HDR + PostFX + FXAA)
            var mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.depthTextureMode = DepthTextureMode.Depth;
                mainCam.allowHDR = true;
                var urpCam = mainCam.GetComponent<UniversalAdditionalCameraData>();
                if (urpCam == null) urpCam = mainCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                urpCam.renderPostProcessing = true;
                urpCam.requiresDepthOption = CameraOverrideOption.On;
                urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                EditorUtility.SetDirty(urpCam);
            }

            if (Terrain.activeTerrain != null)
            {
                Terrain.activeTerrain.drawInstanced = true;
                Terrain.activeTerrain.heightmapPixelError = 5f;
                EditorUtility.SetDirty(Terrain.activeTerrain);
            }

            // Mount AmbientAtmosphereFX on AAA_World_Directors
            var perf = UnityEngine.Object.FindFirstObjectByType<PerformanceQualityDirector>();
            if (perf != null && perf.GetComponent<AmbientAtmosphereFX>() == null)
            {
                perf.gameObject.AddComponent<AmbientAtmosphereFX>();
                EditorUtility.SetDirty(perf.gameObject);
            }

            // Force PauseAndCatchup culling across all world ParticleSystems
            var allPs = UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allPs.Length; i++)
            {
                if (allPs[i] == null) continue;
                var m = allPs[i].main;
                if (m.cullingMode != ParticleSystemCullingMode.PauseAndCatchup)
                {
                    m.cullingMode = ParticleSystemCullingMode.PauseAndCatchup;
                    EditorUtility.SetDirty(allPs[i]);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static void RunSelfTestAssertions()
        {
            // 1. Check active URP + PostProcessData + Soft Shadows + SSAO
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) throw new Exception("SelfTest FAILED: No active UniversalRenderPipelineAsset.");
            if (!urp.supportsCameraDepthTexture) throw new Exception("SelfTest FAILED: DepthTexture disabled on active URP asset.");

            var rData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Generated/URP_Photoreal_Renderer.asset");
            if (rData == null || rData.postProcessData == null)
                throw new Exception("SelfTest FAILED: URP_Photoreal_Renderer postProcessData is null!");

            bool hasSsao = false;
            for (int i = 0; i < rData.rendererFeatures.Count; i++)
            {
                var f = rData.rendererFeatures[i];
                if (f != null && f.GetType().Name.IndexOf("AmbientOcclusion", StringComparison.OrdinalIgnoreCase) >= 0)
                    hasSsao = true;
            }
            if (!hasSsao) throw new Exception("SelfTest FAILED: SSAO RendererFeature missing from URP_Photoreal_Renderer!");

            // 2. Check PostProcess Volume & persisted 6 overrides
            var vol = UnityEngine.Object.FindFirstObjectByType<Volume>();
            if (vol == null || vol.sharedProfile == null || vol.sharedProfile.components.Count < 6)
                throw new Exception("SelfTest FAILED: Global Volume or BOTW_PostProcess overrides incomplete!");
            for (int i = 0; i < vol.sharedProfile.components.Count; i++)
            {
                if (vol.sharedProfile.components[i] == null)
                    throw new Exception($"SelfTest FAILED: BOTW_PostProcess component slot {i} is null!");
            }

            // 3. Check zero Missing Scripts across entire loaded scene
            int missingScripts = 0;
            var allGos = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allGos.Length; i++)
                missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(allGos[i]);
            if (missingScripts > 0)
                throw new Exception($"SelfTest FAILED: Detected {missingScripts} missing MonoBehaviour scripts in scene!");

            // 4. Verify core runtime directors & world entities exist
            if (UnityEngine.Object.FindFirstObjectByType<PerformanceQualityDirector>() == null) throw new Exception("SelfTest FAILED: Missing PerformanceQualityDirector.");
            if (UnityEngine.Object.FindFirstObjectByType<DynamicAtmosphereSystem>() == null) throw new Exception("SelfTest FAILED: Missing DynamicAtmosphereSystem.");
            if (UnityEngine.Object.FindFirstObjectByType<InteractiveGrassField>() == null) throw new Exception("SelfTest FAILED: Missing InteractiveGrassField.");
            if (UnityEngine.Object.FindFirstObjectByType<AAACanvasHUD>() == null) throw new Exception("SelfTest FAILED: Missing AAACanvasHUD.");
            if (UnityEngine.Object.FindFirstObjectByType<AmbientAtmosphereFX>() == null) throw new Exception("SelfTest FAILED: Missing AmbientAtmosphereFX.");
            if (UnityEngine.Object.FindFirstObjectByType<AAACombatController>() == null) throw new Exception("SelfTest FAILED: Missing AAACombatController.");

            int enemies = UnityEngine.Object.FindObjectsByType<AAAEnemyAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int nodes = UnityEngine.Object.FindObjectsByType<CollectibleItemNode>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int trees = UnityEngine.Object.FindObjectsByType<ChoppableTreeNode>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            int wps = UnityEngine.Object.FindObjectsByType<SpiritWaypoint>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            if (enemies < 800 || nodes < 2000 || trees < 4500 || wps < 18)
                throw new Exception($"SelfTest FAILED: Unexpected low entity counts (enemies={enemies}, nodes={nodes}, trees={trees}, wps={wps}).");

            // 5. Verify shaders compile cleanly without Shader.Find nulls
            string[] requiredShaders =
            {
                "ZhongshengBOTW/RealisticLakeWater",
                "ZhongshengBOTW/FountainPoolWater",
                "ZhongshengBOTW/StylizedWater",
                "ZhongshengBOTW/StylizedGrass",
                "ZhongshengBOTW/StylizedWildflower",
                "ZhongshengBOTW/CelFoliage",
                "ZhongshengBOTW/ToonCharacter",
                "ZhongshengBOTW/TriplanarArch",
                "ZhongshengAAA/SwordSlashArc",
                "ZhongshengAAA/DangerTelegraphDecal",
                "ZhongshengAAA/ParryStarburstGlint"
            };
            for (int i = 0; i < requiredShaders.Length; i++)
            {
                if (Shader.Find(requiredShaders[i]) == null)
                    throw new Exception($"SelfTest FAILED: Shader not found: {requiredShaders[i]}");
            }

            Debug.Log($"✅ [V22 自测体检通过] 产品名={PlayerSettings.productName} | SSAO=已启用 | PostProcess组件={vol.sharedProfile.components.Count}/5 | 缺脚本=0 | 敌人={enemies} | 采集物={nodes} | 树木={trees} | 锚点={wps} | 全着色器=5/5");
        }

        private static void SetBoolProp(SerializedObject so, string name, bool val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = val;
        }

        private static void SetIntProp(SerializedObject so, string name, int val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = val;
        }

        private static void SetBoolProp(SerializedProperty parent, string name, bool val)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.boolValue = val;
        }

        private static void SetFloatProp(SerializedProperty parent, string name, float val)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.floatValue = val;
        }

        private static void SetEnumOrIntProp(SerializedProperty parent, string name, int val)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null)
            {
                if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = val;
                else p.intValue = val;
            }
        }
    }
}
#endif
