#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V7 PURE-HUMAN OPEN-WORLD ACTION-RPG BUILDER:
    /// - 100% Pure Human Hero & NPCs (ZERO character/race switching or cosplay accessories!)
    /// - Full Physical Colliders on ALL Structures (walkable wooden pier MeshCollider, wide-open iron gate with pillar/door
    ///   BoxColliders, standable boulder MeshColliders, cliff MeshColliders, tree trunk CapsuleColliders, prop BoxColliders)
    /// - Realistic URP Depth-Textured Lake Water (96x96 subdivided mesh, 4K HDRI sky reflections, Beer-Lambert shallow transparency,
    ///   underwater caustics, crisp multi-octave wind ripples, shoreline & pier-piling contact foam) + Swim-To Lake Island!
    /// - Rich Open-World Gameplay & 44+ Monsters: 6 Tactical Enemy Camps (clear guards -> unlock golden chest), 5 Ancient Signal
    ///   Braziers, 6 Exploration Swim/Glide Rings, 5 Waystones, 3 Strongholds, 13+ Treasures & 4 World Bosses!
    /// - Preserves 60-144 FPS Mobile/PC budget (~170K visible tris, LOD trees/boulders, 2x MSAA, 95m enemy culling) & ZERO grass on rocks!
    /// </summary>
    [InitializeOnLoad]
    public static class ZhongshengWorldBuilder
    {
        static ZhongshengWorldBuilder()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isPlaying || Application.isBatchMode) return;
                if (!File.Exists("Assets/Scenes/ZhongshengOpenWorld.unity"))
                {
                    BuildFullOpenWorld();
                }
                else if (EditorSceneManager.GetActiveScene().name == "" || EditorSceneManager.GetActiveScene().name == "Untitled")
                {
                    EditorSceneManager.OpenScene("Assets/Scenes/ZhongshengOpenWorld.unity");
                }
            };
        }

        private const int TerrainSize = 16200;    // V37 5.0x area vs 7260m! (16200m x 16200m = 262.44 km2!)
        private const int TerrainHeight = 360;    // Majestic towering peaks & deep abyssal glaciers!
        private const int HeightmapRes = 2049;    // Crisp 3.54m/texel detail across entire 52.7km2 mega-continent
        private const int AlphamapRes = 2048;

        internal static Material _treeEmeraldMat, _treeAutumnMat, _treeJadeMat, _treeBlossomMat, _treeTrunkMat, _bushMat;
        private static GameObject _cachedTreePrefab, _cachedBushPrefab;
        private static readonly System.Collections.Generic.Dictionary<string, GameObject> _cachedBoulderPrefabs = new System.Collections.Generic.Dictionary<string, GameObject>();
        private static Material _sharedMoteParticleMat;

        // V35 GuoMan Anime Protagonist Roster + Quaternius Fantasy Town NPCs
        public const string AnimeWuxianPath       = "Assets/Art/AnimeRoster/Char_Wuxian_Swordsman.glb";
        public const string AnimeQingningPath     = "Assets/Art/AnimeRoster/Char_Qingning_Maiden.glb";
        public const string AnimeLuochenPath      = "Assets/Art/AnimeRoster/Char_Luochen_Wanderer.glb";
        public const string AnimeXiaoheiDarkPath  = "Assets/Art/AnimeRoster/Char_Xiaohei_Dark.glb";
        public const string AnimeLingyePath       = "Assets/Art/AnimeRoster/Char_Lingye_WoodSpirit.glb";
        public const string AnimeJifengPath       = "Assets/Art/AnimeRoster/Char_Jifeng_WolfRanger.glb";

        public const string FantasyMaleAdvPath    = "Assets/Art/FantasyHumans/Hero_Adventurer_Male.glb";
        public const string FantasyFemaleAdvPath  = "Assets/Art/FantasyHumans/Hero_Adventurer_Female.glb";
        public const string FantasySoldierPath    = "Assets/Art/FantasyHumans/NPC_Soldier_Female.glb";
        public const string FantasyCommanderPath  = "Assets/Art/FantasyHumans/NPC_Guild_Commander.glb";
        public const string FantasyAlchemistPath  = "Assets/Art/FantasyHumans/NPC_Alchemist_Mage.glb";
        public const string FantasyInnkeeperPath  = "Assets/Art/FantasyHumans/NPC_Medieval_Innkeeper.glb";
        public const string FantasyBlacksmithPath = "Assets/Art/FantasyHumans/NPC_Blacksmith_Worker.glb";
        public const string FantasyVillagerPath   = "Assets/Art/FantasyHumans/NPC_Villager_Farmer.glb";
        private const string ClassicSwordsmanPath = AnimeQingningPath;

        private const string HeroMalePrefabPath     = AnimeLuochenPath;
        private const string GuardMalePrefabPath    = FantasySoldierPath;
        private const string BanditFemalePrefabPath = FantasyFemaleAdvPath;
        private const string BanditRangerPrefabPath = FantasyVillagerPath;

        public static readonly string[] WeaponPaths =
        {
            "Assets/Art/ScannedAAA/Weapons/SpiritKatana.glb",
            "Assets/Art/V34_MasterModels/PropsAndShips/MedievalWeapons/Sword_Golden.glb",
            "Assets/Art/V34_MasterModels/PropsAndShips/MedievalWeapons/Claymore.glb",
            "Assets/Art/V34_MasterModels/PropsAndShips/MedievalWeapons/Spear.glb",
            "Assets/Art/V34_MasterModels/PropsAndShips/PolyHaven/ornate_medieval_dagger/ornate_medieval_dagger_1k.fbx",
            "Assets/Art/V34_MasterModels/PropsAndShips/MedievalWeapons/Axe_Double.glb"
        };

        [MenuItem("众生之门 (Zhongsheng)/一键生成开放大世界 (全碰撞·真实水体·多营地)")]
        public static void BuildFullOpenWorld()
        {
            // 先搬走微粒材质，下面整目录删除时保住它的 GUID；搬不了就停在清目录之前，原件不动。
            // 用异常而不是 return：V26、截图验证等调用方要跟着停下，不能接着打开、修复、保存旧场景。
            if (!MoveLegacySoftMoteMaterial())
                throw new System.InvalidOperationException("[SpiritMotes] 已中止重建，PBRMats 未清理：" + LegacySoftMoteMaterialPath + " 无法搬到 " + SoftMoteMaterialPath
                    + "。两处都有材质时，先确认场景引用的是哪一份，移走另一份后再重建。");
            if (Directory.Exists("Assets/Generated/PBRMats"))
            {
                Directory.Delete("Assets/Generated/PBRMats", true);
            }
            if (Directory.Exists("Assets/Generated/Avatars"))
            {
                Directory.Delete("Assets/Generated/Avatars", true);
            }
            AssetDatabase.Refresh();
            EnsureDirectory("Assets/Generated");
            EnsureDirectory("Assets/Generated/PBRMats");
            EnsureDirectory("Assets/Generated/MonsterControllers");
            EnsureDirectory("Assets/Scenes");
            MasterModelLibrary.ClearCache();
            MasterModelLibrary.BuildNatureMaterials();

            EnsureMobileAndPCOptimizedURP();
            HumanoidMocapImporter.EnsureMocapControllerReady();
            _sharedMoteParticleMat = null;
            _cachedTreePrefab = null;
            _cachedBushPrefab = null;
            _cachedBoulderPrefabs.Clear();
            PrepareBOTWFoliageMaterials();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Light sun = SetupBOTWSunAndAtmosphere();
            Terrain terrain = BuildBOTWPainterlyTerrain();
            BuildRealisticReflectiveLake(terrain);
            BuildSanctuaryGateAndVillage(terrain);
            RegionalLandmarksBuilder.BuildAllRegionalLandmarksAndAnchors(terrain);
            PopulateOptimizedBOTWForestAndIsland(terrain);
            PlaceLandmarksBraziersAndRings(terrain);
            SpawnPureHumanHeroCampsAndMonsters(terrain);
            EditorUtility.UnloadUnusedAssetsImmediate(true);
            System.GC.Collect();
            WorldWildernessEnrichment.Enrich(terrain);
            EditorUtility.UnloadUnusedAssetsImmediate(true);
            System.GC.Collect();
            ForagingAndCookingBuilder.PopulateForagingAndCookingWorld(terrain);
            BiomeCampsAndFortressesBuilder.BuildCampsAndStrongholds(terrain);
            OuterBiomesLandmarkBuilder.Build(terrain);
            DistantForestCanopyBuilder.Build(terrain);
            BuildWorldBoundaryWalls();
            SetupDirectorsAndBOTWPostFX(sun);

            string scenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.SaveAssets();
            TerrainSurfaceRepainter.Repaint();
            WorldMapAtlasBaker.Bake(false);
            AssetDatabase.Refresh();
            Debug.Log("🎉 [众生之门 V37] 5倍超大 262.44 km² 多境域开放世界（16200m×16200m）构建完成：有机交错生态 + 6.5万株密林 + 48怪物营地 + 12怪物阵地要塞！");
        }

        private static void EnsureMobileAndPCOptimizedURP()
        {
            string assetPath = "Assets/Generated/URP_Photoreal_Pipeline.asset";
            string rendererPath = "Assets/Generated/URP_Photoreal_Renderer.asset";
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (urpAsset == null || rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, rendererPath);
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, assetPath);
            }
            // CRITICAL: Copy depth AFTER opaques so Transparent Realistic Water ALWAYS gets accurate depth for pier posts & swimmer!
            rendererData.copyDepthMode = CopyDepthMode.AfterOpaques;
            var ppData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            WorldVisualAndPerfUpgrader.ConfigureRendererData(rendererData, ppData);
            WorldVisualAndPerfUpgrader.ConfigurePipelineAsset(urpAsset);
            AssetDatabase.SaveAssets();

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
        }

        private static void PrepareBOTWFoliageMaterials()
        {
            var folShader = Shader.Find("ZhongshengBOTW/CelFoliage") ?? Shader.Find("Universal Render Pipeline/Lit");
            var leafTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/BOTW_Nature/Tree/Leaf.png");
            var bushTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/BOTW_Nature/Bush/Bushes.png");

            _treeEmeraldMat = CreateBOTWFoliageMat("BOTW_Tree_Emerald", folShader, leafTex,
                new Color(0.31f, 0.50f, 0.25f), new Color(0.16f, 0.34f, 0.20f), new Color(0.08f, 0.18f, 0.20f), new Color(0.52f, 0.66f, 0.34f));
            _treeJadeMat = CreateBOTWFoliageMat("BOTW_Tree_DeepForest", folShader, leafTex,
                new Color(0.22f, 0.43f, 0.24f), new Color(0.11f, 0.29f, 0.19f), new Color(0.06f, 0.16f, 0.18f), new Color(0.40f, 0.60f, 0.36f));
            _treeAutumnMat = CreateBOTWFoliageMat("BOTW_Tree_AutumnAmber", folShader, leafTex,
                new Color(0.72f, 0.55f, 0.26f), new Color(0.52f, 0.34f, 0.18f), new Color(0.24f, 0.17f, 0.16f), new Color(0.86f, 0.72f, 0.42f));
            _treeBlossomMat = CreateBOTWFoliageMat("BOTW_Tree_SoftSakura", folShader, leafTex,
                new Color(0.90f, 0.73f, 0.75f), new Color(0.71f, 0.50f, 0.55f), new Color(0.40f, 0.30f, 0.34f), new Color(0.97f, 0.85f, 0.86f));
            _bushMat = CreateBOTWFoliageMat("BOTW_Bush_Lush", folShader, bushTex != null ? bushTex : leafTex,
                new Color(0.42f, 0.62f, 0.22f), new Color(0.18f, 0.42f, 0.20f), new Color(0.10f, 0.23f, 0.26f), new Color(0.72f, 0.82f, 0.40f));

            // Real Poly Haven Scanned Bark PBR Texture + Normal Map on ALL Tree Trunks!
            _treeTrunkMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            var barkDiff = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Bark/bark_Diffuse.jpg");
            var barkNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Bark/bark_nor_gl.jpg");
            if (barkDiff != null) _treeTrunkMat.SetTexture("_BaseMap", barkDiff);
            if (barkNorm != null)
            {
                _treeTrunkMat.SetTexture("_BumpMap", barkNorm);
                _treeTrunkMat.SetFloat("_BumpScale", 1.35f);
                _treeTrunkMat.EnableKeyword("_NORMALMAP");
            }
            _treeTrunkMat.SetColor("_BaseColor", new Color(0.82f, 0.74f, 0.66f, 1f));
            _treeTrunkMat.SetFloat("_Smoothness", 0.08f);
            AssetDatabase.CreateAsset(_treeTrunkMat, "Assets/Generated/PBRMats/BOTW_Tree_Trunk.mat");
        }

        private static Material CreateBOTWFoliageMat(string name, Shader sh, Texture2D tex, Color lit, Color mid, Color shadow, Color rim)
        {
            var m = new Material(sh) { enableInstancing = true };
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_LitColor", lit);
            m.SetColor("_MidColor", mid);
            m.SetColor("_ShadowColor", shadow);
            m.SetColor("_RimColor", rim);
            m.SetFloat("_Cutoff", 0.32f);
            m.SetFloat("_NormalUpBias", 0.26f);
            AssetDatabase.CreateAsset(m, $"Assets/Generated/PBRMats/{name}.mat");
            return m;
        }

        private static Light SetupBOTWSunAndAtmosphere()
        {
            var sunGo = new GameObject("Directional Sun Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.00f, 0.82f, 0.58f);
            sun.intensity = 1.62f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.54f;
            sun.shadowBias = 0.025f;
            sun.shadowNormalBias = 0.14f;
            sunGo.transform.rotation = Quaternion.Euler(20f, -46f, 0f);
            RenderSettings.sun = sun;

            string hdrPath = File.Exists("Assets/Art/ScannedAAA/Sky4K/puresky_4k.hdr")
                ? "Assets/Art/ScannedAAA/Sky4K/puresky_4k.hdr"
                : "Assets/Art/Skyboxes/autumn_field_puresky_2k.hdr";

            var hdrTex = AssetDatabase.LoadAssetAtPath<Texture>(hdrPath);
            if (hdrTex != null)
            {
                var skyMat = new Material(Shader.Find("Skybox/Cubemap"));
                skyMat.SetTexture("_Tex", hdrTex);
                skyMat.SetColor("_Tint", new Color(0.86f, 0.80f, 0.74f, 1f));
                skyMat.SetFloat("_Exposure", 0.96f);
                skyMat.SetFloat("_Rotation", 165f);
                AssetDatabase.CreateAsset(skyMat, "Assets/Generated/BOTW_Skybox.mat");
                RenderSettings.skybox = skyMat;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.64f, 0.75f, 0.94f);
            RenderSettings.ambientEquatorColor = new Color(0.90f, 0.84f, 0.75f);
            RenderSettings.ambientGroundColor = new Color(0.62f, 0.56f, 0.48f);
            RenderSettings.ambientIntensity = 1.32f;
            RenderSettings.reflectionIntensity = 1.0f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.84f, 0.79f, 0.74f);
            RenderSettings.fogDensity = 0.00024f;
            return sun;
        }

        private static Terrain BuildBOTWPainterlyTerrain()
        {
            const string terrainAssetPath = "Assets/Generated/Photoreal_Terrain.asset";
            if (File.Exists(terrainAssetPath)) AssetDatabase.DeleteAsset(terrainAssetPath);

            var tData = new TerrainData
            {
                heightmapResolution = HeightmapRes,
                alphamapResolution = AlphamapRes,
                size = new Vector3(TerrainSize, TerrainHeight, TerrainSize)
            };
            AssetDatabase.CreateAsset(tData, terrainAssetPath);

            float[,] rawMeters = new float[HeightmapRes, HeightmapRes];
            float half = TerrainSize * 0.5f;
            for (int z = 0; z < HeightmapRes; z++)
            {
                for (int x = 0; x < HeightmapRes; x++)
                {
                    float wx = ((float)x / (HeightmapRes - 1)) * TerrainSize - half;
                    float wz = ((float)z / (HeightmapRes - 1)) * TerrainSize - half;
                    rawMeters[z, x] = SampleElevation(wx, wz);
                }
            }

            // Smooth walkable inter-regional adventure road network directly into the terrain (ZERO blocked cliffs!)
            CarveSmoothInterRegionalRoads(rawMeters, half);

            float[,] heights = new float[HeightmapRes, HeightmapRes];
            for (int z = 0; z < HeightmapRes; z++)
                for (int x = 0; x < HeightmapRes; x++)
                    heights[z, x] = Mathf.Clamp01(rawMeters[z, x] / TerrainHeight);
            tData.SetHeights(0, 0, heights);

            var layers = new[]
            {
                CreateTerrainLayer("Layer0_BOTWMeadow",   "Assets/Art/Textures/Grass/grass_ground_Diffuse.jpg",             "Assets/Art/Textures/Grass/grass_ground_nor_gl.jpg",             10f, new Color(0.52f, 0.62f, 0.40f, 1f)),
                CreateTerrainLayer("Layer1_AncientStone", "Assets/Art/Textures/CobblePlaza/cobblestone_floor_05_diff.jpg",  "Assets/Art/Textures/CobblePlaza/cobblestone_floor_05_nor.jpg",  5.2f, new Color(0.84f, 0.82f, 0.76f, 1f)),
                CreateTerrainLayer("Layer2_ShoreSand",    "Assets/Art/Textures/Shoreline/coast_sand_rocks_02_diff.jpg",     "Assets/Art/Textures/Shoreline/coast_sand_rocks_02_nor.jpg",     7.5f, new Color(0.86f, 0.80f, 0.68f, 1f)),
                CreateTerrainLayer("Layer3_BOTWCliff",    "Assets/Art/Textures/RuinsRock/aerial_rocks_01_Diffuse.jpg",    "Assets/Art/Textures/RuinsRock/aerial_rocks_01_nor_gl.jpg",    24f,  new Color(0.76f, 0.72f, 0.66f, 1f)),
                CreateTerrainLayer("Layer4_AlpineSnow",   "Assets/Art/Textures/Snow/snow_02_Diffuse.jpg",                   "Assets/Art/Textures/Snow/snow_02_nor_gl.jpg",                   14f,  new Color(0.88f, 0.92f, 0.98f, 1f))
            };
            tData.terrainLayers = layers;

            BuildRoadAABBFilters();
            float[,,] alpha = new float[AlphamapRes, AlphamapRes, 5];
            for (int z = 0; z < AlphamapRes; z++)
            {
                for (int x = 0; x < AlphamapRes; x++)
                {
                    float u = (float)x / (AlphamapRes - 1);
                    float v = (float)z / (AlphamapRes - 1);
                    float wx = u * TerrainSize - half;
                    float wz = v * TerrainSize - half;
                    float h = tData.GetInterpolatedHeight(u, v);
                    float slope = tData.GetSteepness(u, v);

                    // Domain-warped organic coordinates so biome textures transition naturally with ZERO grid seams!
                    Vector2 warped = WarpBiomeXZ(wx, wz);
                    float ux = warped.x, uz = warped.y;

                    float distGate = new Vector2(wx, wz + 6f).magnitude;
                    float avenueZ = SmoothStep(-60f, -54f, wz) * (1f - SmoothStep(24f, 34f, wz));
                    float avenueX = 1f - SmoothStep(5.8f, 8.8f, Mathf.Abs(wx));
                    float inTownSquare = SmoothStep(-60f, -52f, wz) * (1f - SmoothStep(-12f, -6f, wz)) * (1f - SmoothStep(22f, 29f, Mathf.Abs(wx)));
                    float templePlaza = 1f - SmoothStep(15f, 25f, new Vector2(wx + 220f, wz - 48f).magnitude);
                    float shrinePlaza = 1f - SmoothStep(14f, 24f, new Vector2(wx - 420f, wz - 415f).magnitude);
                    float frostPlaza  = 1f - SmoothStep(13f, 22f, new Vector2(wx + 175f, wz + 245f).magnitude);
                    float dragonPlaza = 1f - SmoothStep(18f, 30f, new Vector2(wx - 1160f, wz - 60f).magnitude);
                    float glacierPlaza = 1f - SmoothStep(18f, 28f, new Vector2(wx + 240f, wz + 1120f).magnitude);
                    float colossusPlaza = 1f - SmoothStep(20f, 34f, new Vector2(wx + 1140f, wz - 80f).magnitude);
                    // V26 Ultra-Frontier Mega-Landmark Plazas:
                    float celestialPlaza = 1f - SmoothStep(22f, 36f, new Vector2(wx, wz - 2680f).magnitude);
                    float jadePlaza      = 1f - SmoothStep(24f, 40f, new Vector2(wx - 2680f, wz - 120f).magnitude);
                    float abyssPlaza     = 1f - SmoothStep(24f, 40f, new Vector2(wx + 280f, wz + 2660f).magnitude);
                    float crimsonPlaza   = 1f - SmoothStep(26f, 44f, new Vector2(wx + 2660f, wz - 140f).magnitude);
                    float v26Plazas = Mathf.Max(celestialPlaza * 0.78f, Mathf.Max(jadePlaza * 0.84f, Mathf.Max(abyssPlaza * 0.74f, crimsonPlaza * 0.72f)));
                    float wCobble = Mathf.Max(
                        Mathf.Max(1f - SmoothStep(10.5f, 16.5f, distGate), avenueX * avenueZ),
                        Mathf.Max(inTownSquare, Mathf.Max(templePlaza * 0.85f, Mathf.Max(shrinePlaza * 0.80f, Mathf.Max(frostPlaza * 0.60f,
                            Mathf.Max(dragonPlaza * 0.82f, Mathf.Max(glacierPlaza * 0.72f, Mathf.Max(colossusPlaza * 0.68f, v26Plazas))))))));

                    // Natural dirt/sand adventure footpaths & Grand Frontier Highways connecting ALL 16 Regions!
                    float roadDist = DistanceToRoadNetwork(wx, wz);
                    float wRoadTrail = (1f - SmoothStep(3.2f, 7.0f, roadDist)) * (1f - SmoothStep(24f, 35f, slope));
                    wCobble = Mathf.Max(wCobble, wRoadTrail * 0.30f);

                    float wShore = Mathf.Max(1f - SmoothStep(GameCatalog.WaterLevel + 0.15f, GameCatalog.WaterLevel + 2.9f, h), wRoadTrail * 0.55f);
                    float innerDistWarped = Mathf.Max(Mathf.Abs(ux), Mathf.Abs(uz));
                    float innerMask = 1f - SmoothStep(580f, 780f, innerDistWarped);
                    float wRuins = SmoothStep(-90f, -210f, ux) * SmoothStep(220f, 120f, uz) * SmoothStep(-190f, -85f, uz) * innerMask;
                    float wObsidian = SmoothStep(-190f, -310f, ux) * SmoothStep(195f, 305f, uz) * innerMask;
                    float wColossus = SmoothStep(-640f, -860f, ux);
                    float wCrimDesert = SmoothStep(-1580f, -1860f, ux) * (1f - SmoothStep(-1580f, -1860f, uz) * 0.45f);
                    wShore = Mathf.Max(wShore, Mathf.Max(wColossus * 0.34f, wCrimDesert * 0.58f) * (1f - SmoothStep(24f, 38f, slope)));

                    // Crisp slope-based rocky cliffs + warm ruins/colossus sandstone + dark volcanic basalt
                    float wCliff = Mathf.Clamp01(Mathf.Max(SmoothStep(21f, 35f, slope), Mathf.Max(wRuins * 0.58f, Mathf.Max(wObsidian * 0.88f, Mathf.Max(wColossus * 0.48f, wCrimDesert * 0.78f)))));
                    // Alpine snow on Inner Snow Peaks, Mid Glacier Crown & Far South Abyssal Glacier!
                    float snowCornerMask = 1f - SmoothStep(210f, 360f, new Vector2((ux + 250f) * 0.85f, uz + 340f).magnitude);
                    float snowRegion = Mathf.Max(SmoothStep(-105f, -215f, uz) * SmoothStep(65f, -55f, ux) * innerMask * snowCornerMask, snowCornerMask * 0.88f);
                    float glacierRegion = SmoothStep(-540f, -760f, uz) * SmoothStep(1060f, 760f, Mathf.Abs(ux));
                    float abyssGlacierRegion = SmoothStep(-1550f, -1850f, uz) * SmoothStep(2250f, 1850f, Mathf.Abs(ux));
                    float frostLineJitter = (SampleFbm(wx * 0.008f + 19f, wz * 0.008f + 43f, 2) - 0.5f) * 9.5f;
                    float wSnow = Mathf.Max(snowRegion * SmoothStep(27f, 44f, h + frostLineJitter),
                                    Mathf.Max(glacierRegion, abyssGlacierRegion) * SmoothStep(27f, 47f, h + frostLineJitter))
                                * (1f - SmoothStep(44f, 58f, slope) * 0.65f);

                    float rCobble = wCobble;
                    float rem = 1f - rCobble;
                    float rSnow = wSnow * rem; rem -= rSnow;
                    float rCliff = wCliff * rem; rem -= rCliff;
                    float rShore = wShore * rem; rem -= rShore;
                    float rGrass = Mathf.Max(0f, rem);

                    float sum = Mathf.Max(0.0001f, rGrass + rCobble + rShore + rCliff + rSnow);
                    alpha[z, x, 0] = rGrass / sum;
                    alpha[z, x, 1] = rCobble / sum;
                    alpha[z, x, 2] = rShore / sum;
                    alpha[z, x, 3] = rCliff / sum;
                    alpha[z, x, 4] = rSnow / sum;
                }
            }
            tData.SetAlphamaps(0, 0, alpha);
            EditorUtility.SetDirty(tData);
            AssetDatabase.SaveAssets();

            var terrainGo = Terrain.CreateTerrainGameObject(tData);
            terrainGo.name = "Zhongsheng_BOTW_Terrain";
            terrainGo.transform.position = new Vector3(-half, 0f, -half);
            var terr = terrainGo.GetComponent<Terrain>();
            terr.drawInstanced = true;
            terr.heightmapPixelError = 5.5f;
            terr.basemapDistance = 1600f;
            return terr;
        }

        // ==================== V26 NATURAL GEOMORPHOLOGY & 16-REGION HIGHWAY NETWORK ====================
        internal static readonly Vector2[][] AdventureRoads =
        {
            // Inner Core 7 Roads (100% preserved!)
            new[] { new Vector2(0f, 18f), new Vector2(12f, 48f), new Vector2(28f, 78f), new Vector2(33f, 94f) },
            new[] { new Vector2(32f, -6f), new Vector2(88f, -14f), new Vector2(148f, -18f), new Vector2(238f, 36f), new Vector2(316f, 86f), new Vector2(356f, 110f), new Vector2(382f, 206f), new Vector2(404f, 305f), new Vector2(416f, 386f) },
            new[] { new Vector2(-32f, -4f), new Vector2(-94f, 18f), new Vector2(-152f, 36f), new Vector2(-198f, 48f) },
            new[] { new Vector2(-216f, 82f), new Vector2(-268f, 178f), new Vector2(-334f, 286f), new Vector2(-392f, 388f) },
            new[] { new Vector2(-24f, -66f), new Vector2(-68f, -112f), new Vector2(-122f, -178f), new Vector2(-175f, -245f), new Vector2(-218f, -315f) },
            new[] { new Vector2(148f, -18f), new Vector2(188f, -112f), new Vector2(226f, -214f), new Vector2(252f, -310f) },
            new[] { new Vector2(318f, -310f), new Vector2(368f, -278f), new Vector2(415f, -210f) },
            // V19 Mid-Continent Highways
            new[] { new Vector2(28f, 434f), new Vector2(18f, 585f), new Vector2(4f, 745f) },                                                // North Mirror Sea Harbor Road
            new[] { new Vector2(356f, 110f), new Vector2(610f, 92f), new Vector2(880f, 76f), new Vector2(1140f, 60f) },                      // East Dragonspine Sky Pavilion Highway
            new[] { new Vector2(415f, -210f), new Vector2(690f, -430f), new Vector2(960f, -680f), new Vector2(1080f, -760f) },               // SE Dragonspine Windmill Foothill Road
            new[] { new Vector2(-218f, -315f), new Vector2(-228f, -580f), new Vector2(-236f, -860f), new Vector2(-240f, -1095f) },           // South Glacier Crown Citadel Pass
            new[] { new Vector2(-220f, 48f), new Vector2(-520f, 58f), new Vector2(-840f, 70f), new Vector2(-1120f, 80f) },                   // West Ancient Colossus Highway
            new[] { new Vector2(1080f, -760f), new Vector2(810f, -940f), new Vector2(520f, -1080f), new Vector2(140f, -1095f), new Vector2(-240f, -1095f) }, // Southern Frontier Ring Road
            new[] { new Vector2(-1120f, 80f), new Vector2(-1100f, 460f), new Vector2(-1080f, 830f) },                                        // West Obsidian Rift Trail
            // V26 Ultra-Frontier 8 Grand Continent Trunk & Perimeter Highways (7260m x 7260m!)
            new[] { new Vector2(0f, 1420f), new Vector2(0f, 1640f), new Vector2(0f, 1860f) },                                                // Celestial Sea South Harbor Extension
            new[] { new Vector2(1160f, 60f), new Vector2(1880f, 90f), new Vector2(2680f, 120f) },                                            // East Jade Sword Citadel Grand Trunk
            new[] { new Vector2(-240f, -1120f), new Vector2(-260f, -1920f), new Vector2(-280f, -2660f) },                                    // South Abyssal Glacier Sovereign Pass
            new[] { new Vector2(-1140f, 80f), new Vector2(-1920f, 110f), new Vector2(-2660f, 140f) },                                        // West Crimson Pyramid Trunk
            new[] { new Vector2(2680f, 120f), new Vector2(2580f, 1240f), new Vector2(2420f, 2260f), new Vector2(1620f, 2880f) },             // NE Outer Ring Road
            new[] { new Vector2(2680f, 120f), new Vector2(2520f, -1080f), new Vector2(2420f, -2180f), new Vector2(1260f, -2520f), new Vector2(-280f, -2660f) }, // SE Outer Ring Road
            new[] { new Vector2(-280f, -2660f), new Vector2(-1460f, -2480f), new Vector2(-2380f, -2220f), new Vector2(-2520f, -1080f), new Vector2(-2660f, 140f) }, // SW Outer Ring Road
            new[] { new Vector2(-2660f, 140f), new Vector2(-2520f, 1220f), new Vector2(-2360f, 2240f), new Vector2(-1580f, 2860f) },         // NW Outer Ring Road
        };

        private static Vector4[] _roadAabbs;

        private static void BuildRoadAABBFilters()
        {
            _roadAabbs = new Vector4[AdventureRoads.Length];
            for (int r = 0; r < AdventureRoads.Length; r++)
            {
                var pts = AdventureRoads[r];
                float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
                for (int i = 0; i < pts.Length; i++)
                {
                    if (pts[i].x < minX) minX = pts[i].x;
                    if (pts[i].x > maxX) maxX = pts[i].x;
                    if (pts[i].y < minZ) minZ = pts[i].y;
                    if (pts[i].y > maxZ) maxZ = pts[i].y;
                }
                _roadAabbs[r] = new Vector4(minX - 12f, maxX + 12f, minZ - 12f, maxZ + 12f);
            }
        }

        private static Vector2 WarpBiomeXZ(float x, float z)
        {
            float wx = (SampleFbm(x * 0.0036f + 31.4f, z * 0.0036f + 17.2f, 3) * 2f - 1f) * 54f;
            float wz = (SampleFbm(x * 0.0036f + 97.1f, z * 0.0036f + 53.8f, 3) * 2f - 1f) * 54f;
            return new Vector2(x + wx, z + wz);
        }

        internal static float SampleFbm(float x, float z, int octaves)
        {
            float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Mathf.PerlinNoise(x * freq, z * freq) * amp;
                norm += amp;
                freq *= 2.04f;
                amp *= 0.48f;
            }
            return sum / Mathf.Max(0.001f, norm);
        }

        internal static float SampleRidgedFbm(float x, float z, int octaves)
        {
            float sum = 0f, amp = 0.5f, freq = 1f, norm = 0f, weight = 1f;
            for (int i = 0; i < octaves; i++)
            {
                float n = 1f - Mathf.Abs(Mathf.PerlinNoise(x * freq, z * freq) * 2f - 1f);
                n = n * n * weight;
                weight = Mathf.Clamp01(n * 1.8f);
                sum += n * amp;
                norm += amp;
                freq *= 2.12f;
                amp *= 0.46f;
            }
            return sum / Mathf.Max(0.001f, norm);
        }

        internal static float SampleElevation(float x, float z)
        {
            // 1. Domain-warped organic biome weights (ZERO ruler-straight grid boundaries!)
            Vector2 warped = WarpBiomeXZ(x, z);
            float ux = warped.x, uz = warped.y;

            float fbmLarge = SampleFbm((x + 2400f) * 0.0022f, (z + 2400f) * 0.0022f, 4) * 2f - 1f;
            float fbmMid   = SampleFbm((x + 650f)  * 0.0095f, (z + 410f)  * 0.0095f, 3) * 2f - 1f;
            float ridge    = SampleRidgedFbm((x + 1420f) * 0.0028f, (z + 1740f) * 0.0028f, 4);
            float micro    = (Mathf.PerlinNoise((x + 2100f) * 0.032f, (z + 1900f) * 0.032f) * 2f - 1f) * 1.1f;

            // Organic radial/warped regional masks (keep Lanxi Lake shoreline strongly irregular with bays & headlands, while anchoring Pier Cove!)
            float shoreWarpX = (SampleFbm(x * 0.0065f + 71f, z * 0.0065f + 13f, 3) * 2f - 1f) * 68f;
            float shoreWarpZ = (SampleFbm(x * 0.0065f + 19f, z * 0.0065f + 83f, 3) * 2f - 1f) * 52f;
            float lakeEllip = new Vector2((x - 6f + shoreWarpX) / 215f, (z - 255f + shoreWarpZ) / 168f).magnitude;
            float lakeW     = 1f - SmoothStep(0.76f, 1.06f, lakeEllip);
            float pierHarbor = 1f - SmoothStep(26f, 52f, new Vector2(x - 24f, z - 122f).magnitude);
            lakeW = Mathf.Clamp01(Mathf.Max(lakeW, pierHarbor));
            lakeW *= SmoothStep(91f, 103f, z);

            float innerRimFade = 1f - SmoothStep(580f, 780f, Mathf.Max(Mathf.Abs(ux), Mathf.Abs(uz)));
            float blossomW  = SmoothStep(195f, 315f, ux) * SmoothStep(205f, 325f, uz) * innerRimFade;
            float obsidianW = SmoothStep(-190f, -315f, ux) * SmoothStep(190f, 315f, uz) * innerRimFade;
            float canyonW   = SmoothStep(100f, 200f, ux) * SmoothStep(-115f, -225f, uz) * innerRimFade;
            float snowCurveMask = 1f - SmoothStep(220f, 370f, new Vector2((ux + 250f) * 0.85f, uz + 340f).magnitude);
            float snowW     = SmoothStep(-92f, -205f, uz) * SmoothStep(75f, -35f, ux) * innerRimFade * snowCurveMask;
            float ruinsW    = SmoothStep(-72f, -170f, ux) * (1f - snowW * 0.72f) * (1f - obsidianW * 0.85f) * (1f - lakeW * 0.88f) * innerRimFade;

            // V19 Outer Continent Masks (beyond ~650m across 3240m x 3240m world!)
            float mirrorEllip = new Vector2((x + shoreWarpX * 1.4f) / 670f, (z - 1115f + shoreWarpZ * 1.2f) / 345f).magnitude;
            float mirrorSeaW  = (1f - SmoothStep(0.78f, 1.06f, mirrorEllip)) * SmoothStep(725f, 770f, z);
            float dragonW     = SmoothStep(630f, 830f, ux) * (1f - mirrorSeaW);
            float glacierW    = SmoothStep(-630f, -830f, uz) * SmoothStep(1060f, 760f, Mathf.Abs(ux));
            float colossusW   = SmoothStep(-630f, -830f, ux) * (1f - glacierW * 0.45f) * (1f - mirrorSeaW);

            // V37 Organic Multi-Biome Frontier across 16200m x 16200m (262.44 km2!)
            float maxC = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            float rimDist = Mathf.Lerp(new Vector2(x, z).magnitude * 0.96f, maxC, 0.25f);
            float rimMountW = SmoothStep(7450f, 8150f, rimDist);
            float v26Outer = SmoothStep(1420f, 1880f, maxC);
            float celSeaEllip = new Vector2((x + shoreWarpX * 1.8f) / 1920f, (z - 2560f + shoreWarpZ * 1.5f) / 920f).magnitude;
            float celSeaW = (1f - SmoothStep(0.76f, 1.05f, celSeaEllip)) * SmoothStep(1600f, 1740f, z);
            float jadePeaksW = SmoothStep(1580f, 1860f, ux) * (1f - celSeaW);
            float abyssGlacierW = SmoothStep(-1580f, -1860f, uz) * SmoothStep(2350f, 1950f, Mathf.Abs(ux));
            float crimsonCalderaW = SmoothStep(-1580f, -1860f, ux) * (1f - abyssGlacierW * 0.45f) * (1f - celSeaW);

            float forestW   = Mathf.Clamp01(1f - lakeW - snowW - ruinsW - canyonW - blossomW - obsidianW - mirrorSeaW - dragonW - glacierW - colossusW);

            // Base gentle river-valley elevation
            float h = 12.6f;

            // A. GIANT FOREST (East & Outer Foothill Ring): Rolling wooded foothills & open adventure plains
            h += forestW * (fbmLarge * 11.5f + fbmMid * 3.8f + ridge * 15.5f + 6.5f + micro);

            // B. ANCIENT RUINS (West): Sunlit ochre rolling plains
            h += ruinsW * (fbmLarge * 7.0f + fbmMid * 3.2f + ridge * 11.0f + 7.2f + micro);

            // C. SNOW PEAKS (Inner South-West)
            if (snowW > 0.01f)
            {
                float crag = 0.45f + 0.78f * ridge + 0.16f * Mathf.Abs(fbmMid);
                float alpineBase = 22f + fbmLarge * 10f + ridge * 30f + fbmMid * 5.0f;
                float peakW  = (1f - SmoothStep(18f, 165f, new Vector2(x + 320f, z + 270f).magnitude)) * 58f * crag;
                float peakSE = (1f - SmoothStep(16f, 155f, new Vector2(x + 82f,  z + 395f).magnitude)) * 56f * crag;
                float peakSW = (1f - SmoothStep(22f, 195f, new Vector2(x + 420f, z + 455f).magnitude)) * 66f * crag;
                float passDist = DistanceToSegment(new Vector2(x, z), new Vector2(-45f, -85f), new Vector2(-235f, -330f));
                float passCarve = 1f - SmoothStep(24f, 82f, passDist);
                float passTarget = Mathf.Lerp(14f, 54f, Mathf.Clamp01((-z - 85f) / 245f));
                float snowH = alpineBase + peakW + peakSE + peakSW;
                snowH = Mathf.Lerp(snowH, passTarget + fbmMid * 1.8f, passCarve * 0.88f);
                h = Mathf.Lerp(h, snowH, snowW);
            }

            // D. EMERALD WIND CANYON (Inner South-East)
            if (canyonW > 0.01f)
            {
                float zOff = z + 310f;
                float meanderX = 285f + Mathf.Sin(zOff * 0.0125f) * 42f + (SampleFbm(z * 0.012f + 19f, 4.3f, 2) * 2f - 1f) * 18f;
                float distAxis = Mathf.Abs(x - meanderX);
                float northOpen = SmoothStep(-215f, -115f, z);
                float halfWidth = Mathf.Lerp(21f + SampleFbm(z * 0.02f, 9.1f, 2) * 10f, 56f, northOpen);
                float innerGorge = 1f - SmoothStep(halfWidth * 0.42f, halfWidth * 0.92f, distAxis);
                float talusShelf = (1f - SmoothStep(halfWidth * 0.80f, halfWidth * 1.38f, distAxis)) * 0.36f;
                float canyonCut = Mathf.Clamp01(Mathf.Max(innerGorge, talusShelf)) * (1f - northOpen * 0.85f);

                float mesaH = 38.5f + fbmLarge * 7.5f + ridge * 16.0f + fbmMid * 3.0f;
                float floorH = Mathf.Lerp(14.5f, 18.5f, Mathf.Clamp01((-z - 160f) / 360f)) + fbmMid * 1.6f;
                float canyonH = Mathf.Lerp(mesaH, floorH, canyonCut);
                h = Mathf.Lerp(h, canyonH, canyonW);
            }

            // E. BLOSSOM VALLEY (Inner North-East)
            if (blossomW > 0.01f)
            {
                float backdropHills = SmoothStep(445f, 590f, x) * (20f + ridge * 22f) + SmoothStep(445f, 590f, z) * (20f + ridge * 22f);
                float valleyFloor = 31.0f + fbmMid * 2.4f + ridge * 5.0f + backdropHills;
                h = Mathf.Lerp(h, valleyFloor, blossomW);
            }

            // F. OBSIDIAN HIGHLANDS (Inner North-West)
            if (obsidianW > 0.01f)
            {
                float calderaRim = SmoothStep(-435f, -585f, x) * (22f + ridge * 28f) + SmoothStep(430f, 585f, z) * (22f + ridge * 28f);
                float obsH = 44.5f + fbmMid * 3.8f + ridge * 14.5f + calderaRim;
                h = Mathf.Lerp(h, obsH, obsidianW);
            }

            // G1. OUTER EAST — DRAGONSPINE HIGHLANDS ("东境龙脊 · 金秋阶梯山脉与天柱剑阁")
            if (dragonW > 0.01f)
            {
                float ridgePeak1 = (1f - SmoothStep(40f, 360f, new Vector2(x - 1340f, z - 260f).magnitude)) * (54f + ridge * 46f);
                float ridgePeak2 = (1f - SmoothStep(40f, 320f, new Vector2(x - 1280f, z + 380f).magnitude)) * (48f + ridge * 40f);
                float dragonH = 26f + fbmLarge * 14f + ridge * 28f + fbmMid * 4f + ridgePeak1 + ridgePeak2;
                h = Mathf.Lerp(h, dragonH, dragonW);
            }

            // G2. OUTER SOUTH — GLACIER CROWN ("南境冰冠 · 霜原圣殿与百米雪峰")
            if (glacierW > 0.01f)
            {
                float crag = 0.55f + 0.85f * ridge;
                float peakA = (1f - SmoothStep(45f, 360f, new Vector2(x + 560f, z + 1280f).magnitude)) * 96f * crag;
                float peakB = (1f - SmoothStep(45f, 340f, new Vector2(x - 220f, z + 1320f).magnitude)) * 92f * crag;
                float peakC = (1f - SmoothStep(50f, 380f, new Vector2(x - 780f, z + 1240f).magnitude)) * 88f * crag;
                float glPass = DistanceToSegment(new Vector2(x, z), new Vector2(-220f, -640f), new Vector2(-240f, -1160f));
                float passFade = 1f - SmoothStep(38f, 130f, glPass);
                float glH = 38f + fbmLarge * 16f + ridge * 42f + peakA + peakB + peakC;
                glH = Mathf.Lerp(glH, 60f + fbmMid * 2.5f, passFade * 0.78f);
                h = Mathf.Lerp(h, glH, glacierW);
            }

            // G3. OUTER WEST — SUNKEN COLOSSUS CANYONS & VOLCANIC RIFT ("西境焚天 · 巨像裂谷与熔岩高地")
            if (colossusW > 0.01f)
            {
                float mesaStep = Mathf.Floor((fbmLarge * 0.5f + 0.5f) * 3.5f) * 8.5f;
                float westPeak = (1f - SmoothStep(45f, 340f, new Vector2(x + 1340f, z - 440f).magnitude)) * (56f + ridge * 42f);
                float colH = 26f + mesaStep + fbmLarge * 10f + ridge * 26f + fbmMid * 3.5f + westPeak;
                h = Mathf.Lerp(h, colH, colossusW);
            }

            // V37 ORGANIC MULTI-BIOME FRONTIER (1420m..8100m -> 262.44 km2!)
            if (v26Outer > 0.001f)
            {
                BiomeId ob = GameCatalog.GetBiome(new Vector3(x, 0f, z));
                float outerH;
                if (ob == BiomeId.CelestialSea || ob == BiomeId.MirrorSea || ob == BiomeId.LanxiLake)
                {
                    float islFbm = SampleFbm(x * 0.0022f + 31.4f, z * 0.0022f + 17.8f, 3);
                    float islLift = SmoothStep(0.54f, 0.72f, islFbm) * (24f + ridge * 26f);
                    outerH = 4.2f + islLift;
                }
                else if (ob == BiomeId.AbyssalGlacier || ob == BiomeId.GlacierCrown || ob == BiomeId.SnowPeaks)
                {
                    outerH = 42f + fbmLarge * 18f + ridge * 88f + fbmMid * 6f;
                }
                else if (ob == BiomeId.JadeSwordPeaks)
                {
                    outerH = 34f + fbmLarge * 14f + Mathf.Pow(ridge, 1.35f) * 96f + fbmMid * 5f;
                }
                else if (ob == BiomeId.CrimsonCaldera || ob == BiomeId.ObsidianHighlands || ob == BiomeId.SunkenColossus)
                {
                    float strataPhase = (fbmLarge * 0.5f + 0.5f) * 4.2f;
                    float sFloor = Mathf.Floor(strataPhase);
                    float mesaTerr = (sFloor + SmoothStep(0.62f, 0.96f, strataPhase - sFloor)) * 10.0f;
                    outerH = 30f + mesaTerr + fbmLarge * 12f + ridge * 40f + fbmMid * 4f;
                    // Carve 3 depressed volcanic caldera crater bowls for lava lakes
                    float c1 = 1f - SmoothStep(16f, 38f, new Vector2(x + 5495f, z + 1585f).magnitude);
                    float c2 = 1f - SmoothStep(12f, 28f, new Vector2(x + 5575f, z + 1640f).magnitude);
                    float c3 = 1f - SmoothStep(14f, 30f, new Vector2(x + 5390f, z + 1500f).magnitude);
                    float crater = Mathf.Max(c1, Mathf.Max(c2, c3));
                    if (crater > 0.001f) outerH = Mathf.Lerp(outerH, 44.0f, crater * 0.86f);
                }
                else if (ob == BiomeId.Dragonspine)
                {
                    outerH = 26f + fbmLarge * 15f + ridge * 44f + fbmMid * 4f;
                }
                else if (ob == BiomeId.EmeraldCanyon)
                {
                    float gorgeMask = SmoothStep(0.45f, 0.75f, SampleFbm(x * 0.003f + 5.1f, z * 0.003f + 9.2f, 3));
                    outerH = 32f + fbmLarge * 12f + ridge * 28f - gorgeMask * 16f;
                }
                else
                {
                    outerH = 18f + fbmLarge * 13f + fbmMid * 3.8f + ridge * 22f + micro;
                }

                h = Mathf.Lerp(h, outerH, v26Outer);
                h += Mathf.Pow(rimMountW, 1.8f) * (12f + ridge * 68f + fbmLarge * 22f);
            }

            // H1. OUTER NORTH — MIRROR SEA ARCHIPELAGO ("北境镜海 · 五座群岛海域")
            if (mirrorSeaW > 0.01f)
            {
                float seaWarp = (SampleFbm(x * 0.025f + 41f, z * 0.025f + 19f, 2) * 2f - 1f) * 14f;
                float islCenter = (1f - SmoothStep(22f, 64f, new Vector2(x, z - 1080f).magnitude + seaWarp)) * 12.8f;
                float islWest   = (1f - SmoothStep(18f, 52f, new Vector2(x + 360f, z - 1020f).magnitude + seaWarp * 0.8f)) * 10.6f;
                float islEast   = (1f - SmoothStep(18f, 56f, new Vector2(x - 380f, z - 1040f).magnitude + seaWarp * 0.8f)) * 11.4f;
                float islNorthW = (1f - SmoothStep(16f, 46f, new Vector2(x + 190f, z - 1290f).magnitude + seaWarp * 0.7f)) * 10.4f;
                float islNorthE = (1f - SmoothStep(16f, 48f, new Vector2(x - 230f, z - 1290f).magnitude + seaWarp * 0.7f)) * 11.8f;
                float archLift = Mathf.Max(islCenter, Mathf.Max(islWest, Mathf.Max(islEast, Mathf.Max(islNorthW, islNorthE))));
                h = Mathf.Lerp(h, 4.4f + archLift, mirrorSeaW);
            }

            // H2. INNER VAST ORGANIC LANXI LAKE + ISLANDS
            if (lakeW > 0.01f)
            {
                float clearPierWater = SmoothStep(18f, 36f, new Vector2(x - 32f, z - 116f).magnitude);
                float noiseShoal = SmoothStep(0.76f, 0.92f, SampleFbm((x + 310f) * 0.015f, (z + 180f) * 0.015f, 3)) * clearPierWater;

                float iWarp1 = (SampleFbm(x * 0.045f + 11f, z * 0.045f + 7f, 2) * 2f - 1f) * 9.5f;
                float heroIslandDist = new Vector2(x - 6f, z - 136f).magnitude + iWarp1;
                float heroIsland = 1f - SmoothStep(11.0f, 32.0f, heroIslandDist);

                float iWarp2 = (SampleFbm(x * 0.038f + 51f, z * 0.038f + 29f, 2) * 2f - 1f) * 11.5f;
                Vector2 relL = new Vector2(x + 82f, z - 265f);
                float lightHeadland = 1f - SmoothStep(14.0f, 36.0f, new Vector2(relL.x * 0.86f, relL.y * 1.05f).magnitude + iWarp2);
                float lightBeachCove = (1f - SmoothStep(8.0f, 32.0f, new Vector2(x + 56f, z - 246f).magnitude + iWarp2 * 0.6f)) * 0.56f;

                float islandLift = Mathf.Max(noiseShoal * 6.5f, Mathf.Max(heroIsland * 6.4f, Mathf.Max(lightHeadland * 11.2f, lightBeachCove * 9.0f)));
                h = Mathf.Lerp(h, 3.8f + islandLift, lakeW);
            }

            // Smooth shoreline ramp onto the Wooden Pier at (33, 95.5)
            float pierApproach = 1f - SmoothStep(4.5f, 13.5f, new Vector2(x - 33f, z - 95.5f).magnitude);
            if (pierApproach > 0.01f) h = Mathf.Lerp(h, GameCatalog.WaterLevel + 0.55f, pierApproach * 0.80f);

            // V28 微地形：给外围荒野补上中频起伏（±680m 内圈与道路/台地不受影响）
            float microOuter = SmoothStep(680f, 1000f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)));
            if (microOuter > 0.001f && h > GameCatalog.WaterLevel + 1.6f)
            {
                float landW = SmoothStep(GameCatalog.WaterLevel + 1.6f, GameCatalog.WaterLevel + 9f, h);
                float n1 = (SampleFbm(x * 0.0195f + 5.1f, z * 0.0195f + 9.3f, 3) * 2f - 1f) * 4.6f;
                float n2 = (SampleFbm(x * 0.052f + 17.7f, z * 0.052f + 3.3f, 2) * 2f - 1f) * 1.5f;
                float n3 = (SampleFbm(x * 0.0068f + 41.2f, z * 0.0068f + 27.9f, 2) * 2f - 1f) * 5.2f;
                h += (n1 + n2 + n3) * microOuter * landW;
            }

            // I. NATURAL PROMONTORY & PLATEAU CROWNS (Inner 7 + Outer 7 Landmarks!)
            h = BlendTerrace(h, x, z, -82f,   265f, 11f, 24f, 15.0f);
            h = BlendTerrace(h, x, z, 365f,   115f, 16f, 38f, 30.0f);
            h = BlendTerrace(h, x, z,-220f,    48f, 20f, 52f, 34.0f);
            h = BlendTerrace(h, x, z,-175f,  -245f, 18f, 44f, 42.0f);
            h = BlendTerrace(h, x, z, 255f,  -310f,  9f, 20f, 41.0f);
            h = BlendTerrace(h, x, z, 315f,  -310f,  9f, 20f, 41.0f);
            h = BlendTerrace(h, x, z, 420f,   415f, 22f, 48f, 32.0f);
            h = BlendTerrace(h, x, z,-410f,   405f, 20f, 46f, 49.0f);
            // Outer Continent Landmarks & Archipelago Island Crowns:
            h = BlendTerrace(h, x, z,    0f, 1080f, 18f, 42f, 16.5f); // Mirror Sea Grand Spire Island
            h = BlendTerrace(h, x, z, 1160f,   60f, 24f, 64f, 56.0f); // Dragonspine Sky Pavilion Plateau
            h = BlendTerrace(h, x, z, 1080f, -760f, 20f, 54f, 44.0f); // Dragonspine South Windmill Plateau
            h = BlendTerrace(h, x, z, -240f,-1120f, 26f, 68f, 64.0f); // Glacier Crown Twin Citadel
            h = BlendTerrace(h, x, z,  520f,-1080f, 20f, 52f, 52.0f); // Glacier East Frost Bastion
            h = BlendTerrace(h, x, z,-1140f,   80f, 28f, 70f, 48.0f); // Ancient Colossus Sanctum Plateau
            h = BlendTerrace(h, x, z,-1080f,  840f, 22f, 56f, 56.0f); // Volcanic Rift Citadel Plateau
            // V26 Ultra-Frontier Mega-Landmarks & Outer Settlements Crowns (flush dry foundations!):
            h = BlendTerrace(h, x, z,    0f, 2680f, 44f, 108f, 38.0f); // Celestial Sea Sky Observatory Island
            h = BlendTerrace(h, x, z,    0f, 1860f, 28f,  68f, 22.0f); // Celestial Sea Harbor Settlement
            h = BlendTerrace(h, x, z, -920f, 2420f, 28f,  68f, 24.0f); // Celestial Sea Coral Island Village
            h = BlendTerrace(h, x, z,  960f, 2460f, 28f,  68f, 26.0f); // Celestial Sea Pine Island Village
            h = BlendTerrace(h, x, z, 2680f,  120f, 46f, 118f, 88.0f); // East Jade Sword Peaks Citadel
            h = BlendTerrace(h, x, z, 2420f, 2260f, 28f,  72f, 56.0f); // NE Jade Blossom Village
            h = BlendTerrace(h, x, z, 2420f,-2180f, 28f,  72f, 62.0f); // SE Windmill Ridge Hamlet
            h = BlendTerrace(h, x, z, 1980f, -680f, 24f,  60f, 42.0f); // East Valley Courier Station
            h = BlendTerrace(h, x, z, -280f,-2660f, 48f, 120f, 96.0f); // South Abyssal Glacier Fortress
            h = BlendTerrace(h, x, z, 1260f,-2520f, 28f,  72f, 78.0f); // SE Glacier Frost Outpost
            h = BlendTerrace(h, x, z,-1460f,-2480f, 28f,  72f, 74.0f); // SW Polar Snow Camp
            h = BlendTerrace(h, x, z,-2660f,  140f, 48f, 120f, 72.0f); // West Crimson Pyramid Ziggurat City
            h = BlendTerrace(h, x, z,-2360f, 2240f, 28f,  72f, 66.0f); // NW Starfall Obsidian Bastion
            h = BlendTerrace(h, x, z,-2380f,-2220f, 28f,  72f, 58.0f); // SW Crimson Canyon Fort

            // Flat sheltered central valley for Walled Hub Town & Sanctuary Gate Plaza (100% preserved!)
            float distTown = new Vector2(x, z - 4f).magnitude;
            float plazaBlend = 1f - SmoothStep(26f, 52f, distTown);
            float townFlatX = 1f - SmoothStep(31f, 48f, Mathf.Abs(x));
            float townFlatZ = SmoothStep(-78f, -66f, z) * (1f - SmoothStep(16f, 30f, z));
            float flatBlend = Mathf.Max(plazaBlend, townFlatX * townFlatZ);
            return Mathf.Clamp(Mathf.Lerp(h, 11.8f, flatBlend), 1.5f, TerrainHeight - 2f);
        }

        private static void CarveSmoothInterRegionalRoads(float[,] rawMeters, float half)
        {
            // Sample smooth gently-graded target heights along each road waypoint first
            var roadElevs = new float[AdventureRoads.Length][];
            for (int r = 0; r < AdventureRoads.Length; r++)
            {
                var pts = AdventureRoads[r];
                roadElevs[r] = new float[pts.Length];
                for (int i = 0; i < pts.Length; i++)
                {
                    int gx = Mathf.Clamp(Mathf.RoundToInt(((pts[i].x + half) / TerrainSize) * (HeightmapRes - 1)), 0, HeightmapRes - 1);
                    int gz = Mathf.Clamp(Mathf.RoundToInt(((pts[i].y + half) / TerrainSize) * (HeightmapRes - 1)), 0, HeightmapRes - 1);
                    roadElevs[r][i] = Mathf.Max(GameCatalog.WaterLevel + 0.9f, rawMeters[gz, gx]);
                }
                // Relax intermediate waypoints so mountain roads climb smoothly without roller-coaster bumps!
                for (int iter = 0; iter < 2; iter++)
                    for (int i = 1; i < pts.Length - 1; i++)
                        roadElevs[r][i] = Mathf.Lerp(roadElevs[r][i], (roadElevs[r][i - 1] + roadElevs[r][i + 1]) * 0.5f, 0.45f);
            }

            // Gently grade terrain within 16m of each road spine (fast bounding-box scan per segment!)
            for (int r = 0; r < AdventureRoads.Length; r++)
            {
                var pts = AdventureRoads[r];
                for (int s = 0; s < pts.Length - 1; s++)
                {
                    Vector2 a = pts[s], b = pts[s + 1];
                    float hA = roadElevs[r][s], hB = roadElevs[r][s + 1];
                    float pad = 26f;
                    int minX = Mathf.Clamp(Mathf.FloorToInt(((Mathf.Min(a.x, b.x) - pad + half) / TerrainSize) * (HeightmapRes - 1)), 0, HeightmapRes - 1);
                    int maxX = Mathf.Clamp(Mathf.CeilToInt (((Mathf.Max(a.x, b.x) + pad + half) / TerrainSize) * (HeightmapRes - 1)), 0, HeightmapRes - 1);
                    int minZ = Mathf.Clamp(Mathf.FloorToInt(((Mathf.Min(a.y, b.y) - pad + half) / TerrainSize) * (HeightmapRes - 1)), 0, HeightmapRes - 1);
                    int maxZ = Mathf.Clamp(Mathf.CeilToInt (((Mathf.Max(a.y, b.y) + pad + half) / TerrainSize) * (HeightmapRes - 1)), 0, HeightmapRes - 1);

                    Vector2 ab = b - a;
                    float abSqr = Mathf.Max(0.001f, ab.sqrMagnitude);
                    for (int gz = minZ; gz <= maxZ; gz++)
                    {
                        float wz = ((float)gz / (HeightmapRes - 1)) * TerrainSize - half;
                        for (int gx = minX; gx <= maxX; gx++)
                        {
                            float wx = ((float)gx / (HeightmapRes - 1)) * TerrainSize - half;
                            float t = Mathf.Clamp01(Vector2.Dot(new Vector2(wx, wz) - a, ab) / abSqr);
                            Vector2 proj = a + ab * t;
                            float d = Vector2.Distance(new Vector2(wx, wz), proj);
                            if (d >= pad) continue;
                            float w = 1f - SmoothStep(4.5f, pad, d);
                            float targetH = Mathf.Lerp(hA, hB, t);
                            rawMeters[gz, gx] = Mathf.Lerp(rawMeters[gz, gx], targetH, w * 0.65f);
                        }
                    }
                }
            }
        }

        internal static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }

        private static float DistanceToRoadNetwork(float wx, float wz)
        {
            Vector2 p = new Vector2(wx, wz);
            float best = 999f;
            for (int r = 0; r < AdventureRoads.Length; r++)
            {
                if (_roadAabbs != null)
                {
                    Vector4 bb = _roadAabbs[r];
                    if (wx < bb.x || wx > bb.y || wz < bb.z || wz > bb.w) continue;
                }
                var pts = AdventureRoads[r];
                for (int s = 0; s < pts.Length - 1; s++)
                {
                    float d = DistanceToSegment(p, pts[s], pts[s + 1]);
                    if (d < best) best = d;
                }
            }
            return best;
        }

        private static float BlendTerrace(float curH, float x, float z, float cx, float cz, float innerR, float outerR, float targetH)
        {
            float d = new Vector2(x - cx, z - cz).magnitude;
            if (d >= outerR) return curH;
            float w = 1f - SmoothStep(innerR, outerR, d);
            return Mathf.Lerp(curH, targetH, w);
        }

        private static TerrainLayer CreateTerrainLayer(string name, string diffPath, string normPath, float tileSize, Color tint)
        {
            string lp = $"Assets/Generated/{name}.terrainlayer";
            if (File.Exists(lp)) AssetDatabase.DeleteAsset(lp);
            var layer = new TerrainLayer
            {
                tileSize = new Vector2(tileSize, tileSize),
                diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath),
                normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath),
                normalScale = 1.15f,
                smoothness = 0.04f,
                diffuseRemapMax = tint
            };
            AssetDatabase.CreateAsset(layer, lp);
            return layer;
        }

        /// <summary>
        /// High-resolution subdivided 96x96 lake mesh with baked real terrain depth map + URP AfterOpaques depth,
        /// 4K HDRI Sky Reflections, underwater caustics, crisp 8-octave wind ripples, and lacy shoreline foam!
        /// </summary>
        private static void BuildRealisticReflectiveLake(Terrain terrain)
        {
            // 1. Inner Lanxi Lake (540m x 420m)
            BuildRealisticWaterSheet(terrain, "Lanxi_Realistic_Lake", "Lanxi", new Vector3(8f, GameCatalog.WaterLevel, 248f), 540f, 420f, 64);
            // 2. V19 Mid North Mirror Sea Archipelago (1480m x 780m!)
            BuildRealisticWaterSheet(terrain, "MirrorSea_Realistic_Water", "MirrorSea", new Vector3(0f, GameCatalog.WaterLevel, 1115f), 1480f, 780f, 80);
            // 3. V26 Ultra-Frontier Far North Celestial Sea Ocean (3960m x 1920m, separated cleanly at Z>=1600m -> zero overlap!)
            BuildRealisticWaterSheet(terrain, "CelestialSea_Realistic_Water", "CelestialSea", new Vector3(0f, GameCatalog.WaterLevel, 2560f), 3960f, 1920f, 96);
        }

        private static void BuildRealisticWaterSheet(Terrain terrain, string objName, string assetTag, Vector3 lakeCenter, float lakeW, float lakeD, int segs)
        {
            const int mapRes = 512;
            var depthTex = new Texture2D(mapRes, mapRes, TextureFormat.RGBA32, false, true);
            var cols = new Color[mapRes * mapRes];
            float tBaseY = terrain != null ? terrain.transform.position.y : 0f;
            for (int z = 0; z < mapRes; z++)
            {
                float vz = (z + 0.5f) / mapRes;
                float wz = lakeCenter.z + (vz - 0.5f) * lakeD;
                for (int x = 0; x < mapRes; x++)
                {
                    float vx = (x + 0.5f) / mapRes;
                    float wx = lakeCenter.x + (vx - 0.5f) * lakeW;
                    float ty = terrain != null ? (terrain.SampleHeight(new Vector3(wx, 0f, wz)) + tBaseY) : 4f;
                    float depth = Mathf.Clamp01(Mathf.Max(0f, GameCatalog.WaterLevel - ty) / 6.0f);
                    cols[z * mapRes + x] = new Color(depth, depth, depth, 1f);
                }
            }
            depthTex.SetPixels(cols);
            depthTex.Apply();
            string depthPngPath = $"Assets/Generated/{assetTag}_WaterDepthMap.png";
            File.WriteAllBytes(depthPngPath, depthTex.EncodeToPNG());
            Object.DestroyImmediate(depthTex);
            AssetDatabase.ImportAsset(depthPngPath, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(depthPngPath) as TextureImporter;
            if (imp != null)
            {
                imp.sRGBTexture = false;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.filterMode = FilterMode.Bilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
            var bakedDepthMap = AssetDatabase.LoadAssetAtPath<Texture2D>(depthPngPath);

            string meshPath = $"Assets/Generated/{assetTag}_RealisticWaterMesh.asset";
            if (File.Exists(meshPath)) AssetDatabase.DeleteAsset(meshPath);
            Mesh waterMesh = BuildSubdividedGridMesh(segs, segs, lakeW, lakeD);
            AssetDatabase.CreateAsset(waterMesh, meshPath);

            var water = new GameObject(objName);
            water.transform.position = lakeCenter;
            var mf = water.AddComponent<MeshFilter>();
            mf.sharedMesh = waterMesh;
            var mr = water.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;

            var waterShader = Shader.Find("ZhongshengBOTW/RealisticLakeWater") ?? Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(waterShader);

            string hdrPath = File.Exists("Assets/Art/ScannedAAA/Sky4K/puresky_4k.hdr")
                ? "Assets/Art/ScannedAAA/Sky4K/puresky_4k.hdr"
                : "Assets/Art/Skyboxes/autumn_field_puresky_2k.hdr";
            var skyCube = AssetDatabase.LoadAssetAtPath<Texture>(hdrPath);
            if (bakedDepthMap != null && mat.HasProperty("_WaterDepthMap")) mat.SetTexture("_WaterDepthMap", bakedDepthMap);
            if (skyCube != null && mat.HasProperty("_SkyCube")) mat.SetTexture("_SkyCube", skyCube);
            if (mat.HasProperty("_SkyRotation")) mat.SetFloat("_SkyRotation", 155f);
            if (mat.HasProperty("_DepthFade")) mat.SetFloat("_DepthFade", 3.2f);
            if (mat.HasProperty("_FoamDistance")) mat.SetFloat("_FoamDistance", 0.58f);
            if (mat.HasProperty("_NormalStrength")) mat.SetFloat("_NormalStrength", 0.24f);
            if (mat.HasProperty("_ReflectStrength")) mat.SetFloat("_ReflectStrength", 0.96f);

            string matPath = $"Assets/Generated/{assetTag}_RealisticWater.mat";
            if (File.Exists(matPath)) AssetDatabase.DeleteAsset(matPath);
            AssetDatabase.CreateAsset(mat, matPath);
            mr.sharedMaterial = mat;
        }

        private static Mesh BuildSubdividedGridMesh(int segX, int segZ, float width, float depth)
        {
            var mesh = new Mesh { name = "SubdividedLakeWaterMesh" };
            int vCount = (segX + 1) * (segZ + 1);
            var verts = new Vector3[vCount];
            var norms = new Vector3[vCount];
            var uvs = new Vector2[vCount];
            var tris = new int[segX * segZ * 6];

            int vi = 0;
            for (int z = 0; z <= segZ; z++)
            {
                float vz = (float)z / segZ;
                float pz = (vz - 0.5f) * depth;
                for (int x = 0; x <= segX; x++)
                {
                    float vx = (float)x / segX;
                    float px = (vx - 0.5f) * width;
                    verts[vi] = new Vector3(px, 0f, pz);
                    norms[vi] = Vector3.up;
                    uvs[vi] = new Vector2(vx, vz);
                    vi++;
                }
            }

            int ti = 0;
            for (int z = 0; z < segZ; z++)
            {
                for (int x = 0; x < segX; x++)
                {
                    int a = z * (segX + 1) + x;
                    int b = a + segX + 1;
                    int c = a + 1;
                    int d = b + 1;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = c;
                    tris[ti++] = c; tris[ti++] = b; tris[ti++] = d;
                }
            }

            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void BuildSanctuaryGateAndVillage(Terrain terrain)
        {
            var root = new GameObject("Sanctuary_Gate_Of_All_Beings_BOTW");
            float y = terrain.SampleHeight(new Vector3(0f, 0f, -6f));
            root.transform.position = new Vector3(0f, y, -6f);

            const string ironGatePath = "Assets/Art/ScannedAAA/Architecture/large_iron_gate/large_iron_gate.fbx";
            const string cliff1Path = "Assets/Art/CliffsAndRoots/rock_face_01/rock_face_01.fbx";
            const string cliff2Path = "Assets/Art/CliffsAndRoots/rock_face_02/rock_face_02.fbx";
            const string catPath = "Assets/Art/ScannedAAA/Architecture/concrete_cat_statue/concrete_cat_statue.fbx";
            const string gothicPath = "Assets/Art/ScannedAAA/Architecture/gothic_statue/gothic_statue.fbx";
            const string lanternPath = "Assets/Art/Models/wooden_lantern_01/wooden_lantern_01.fbx";
            const string firePitPath = "Assets/Art/Models/stone_fire_pit/stone_fire_pit.fbx";
            const string boulderPath = "Assets/Art/Models/boulder_01/boulder_01.fbx";

            // 1. Monumental Fortified Stone Gatehouse (stone arch, overhead bridge, raised iron portcullis & hinged iron-bound oak double gates)
            //    is now built cleanly and seamlessly inside TownHubBuilder.BuildMonumentalGatehouse()! (Replaced detached cemetery wire gate.)

            // 2. Flanking Mountain Cliffs positioned outside the City Walls (framing the Walled Town!)
            PlacePropWithLOD(cliff1Path, root.transform, new Vector3(-36.5f, -0.8f, -4.5f), Quaternion.Euler(0f, 16f, 0f), 2.5f, 160f, addCollider: true, useMeshCollider: true);
            PlacePropWithLOD(cliff2Path, root.transform, new Vector3(36.5f, -0.8f, -4.5f), Quaternion.Euler(0f, -20f, 0f), 2.6f, 160f, addCollider: true, useMeshCollider: true);

            // 3. Guardian Stone Statues & Pedestal Boulders flanking the outer Gatehouse Approach cleanly (zero tower clipping!)
            foreach (float side in new[] { -6.4f, 6.4f })
            {
                PlacePropWithLOD(gothicPath, root.transform, new Vector3(side, 0f, 3.6f), Quaternion.Euler(0f, side > 0 ? -155f : 155f, 0f), 2.1f, 110f, addCollider: true);
            }

            // 4. Lush Trees framing the Castle Gatehouse & Walls cleanly (positioned outside the front stone wall!)
            PlaceBOTWTree(root.transform, new Vector3(-12.5f, -0.1f, 3.8f), 28f, 1.55f, _treeBlossomMat);
            PlaceBOTWTree(root.transform, new Vector3(12.5f, -0.1f, 3.8f), -95f, 1.60f, _treeBlossomMat);
            PlaceBOTWTree(root.transform, new Vector3(-16.5f, -0.1f, 11.5f), 145f, 1.55f, _treeEmeraldMat);
            PlaceBOTWTree(root.transform, new Vector3(16.5f, -0.1f, 11.5f), -42f, 1.60f, _treeAutumnMat);
            PlaceBOTWTree(root.transform, new Vector3(-14.5f, -0.1f, 21.5f), 72f, 1.45f, _treeJadeMat);
            PlaceBOTWTree(root.transform, new Vector3(14.5f, -0.1f, 21.5f), -130f, 1.50f, _treeEmeraldMat);

            // Lush blossom & emerald trees rising cleanly behind the North City Wall (Z = -66..-94) & outside West/East walls!
            Vector3[] backdrop =
            {
                new Vector3(-12f, 0f, -66f), new Vector3(12f, 0f, -66f),
                new Vector3(-24f, 0f, -66f), new Vector3(24f, 0f, -66f),
                new Vector3(-5f, 0f, -72f),  new Vector3(6f, 0f, -73f),
                new Vector3(-18f, 0f, -76f), new Vector3(18f, 0f, -76f),
                new Vector3(-34f, 0f, -24f), new Vector3(34f, 0f, -24f),
                new Vector3(-35f, 0f, -48f), new Vector3(35f, 0f, -48f),
                new Vector3(-11f, 0f, -86f), new Vector3(11f, 0f, -86f)
            };
            for (int i = 0; i < backdrop.Length; i++)
            {
                Vector3 wp = root.transform.position + backdrop[i];
                float gy = terrain.SampleHeight(wp) - root.transform.position.y;
                Material cm = i % 5 == 0 ? _treeAutumnMat : (i % 4 == 0 ? _treeJadeMat : _treeEmeraldMat);
                PlaceBOTWTree(root.transform, new Vector3(backdrop[i].x, gy - 0.35f, backdrop[i].z), i * 57f, 1.55f + (i % 3) * 0.35f, cm);
            }

            // 5. Ornate Stone Pedestal Lanterns & Flanking Boulders (ALL with solid Colliders!)
            for (int i = 0; i < 3; i++)
            {
                float lz = 4.0f + i * 7.5f;
                foreach (float side in new[] { -6.0f, 6.0f })
                {
                    MasterModelLibrary.PlaceFittedModel(
                        $"{MasterModelLibrary.Modular}/ColumnBase.glb",
                        root.transform, new Vector3(side, 0f, lz), 0f,
                        0.82f, 0.65f, 0.02f,
                        addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.01f);
                    MasterModelLibrary.PlaceFittedModel(
                        lanternPath,
                        root.transform, new Vector3(side, 0.80f, lz), side > 0 ? -90f : 90f,
                        0.88f, 0.62f, 0.02f,
                        addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.01f);
                    PlaceOptimizedBoulder(boulderPath, root.transform, new Vector3(side * 1.26f, -0.22f, lz + 0.9f), Quaternion.Euler(0f, i * 73f, 0f), 1.05f);
                    PlaceBOTWBush(root.transform, new Vector3(side * 1.15f, -0.05f, lz - 1.2f), i * 95f, 0.85f);
                }
            }

            // Sanctuary Warm Campfire (with BoxCollider!)
            var pit = PlacePropWithLOD(firePitPath, root.transform, new Vector3(-9.2f, 0f, 12.0f), Quaternion.identity, 1.85f, 80f, addCollider: true);
            if (pit != null)
            {
                var fl = new GameObject("CampfireLight");
                fl.transform.SetParent(pit.transform, false);
                fl.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                var pt = fl.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.60f, 0.22f);
                pt.range = 14f;
                pt.intensity = 2.6f;
                pt.shadows = LightShadows.None;
                AddSoftParticles(pit.transform, new Vector3(0f, 0.25f, 0f), new Color(2.0f, 0.88f, 0.25f), 0.3f, 12f);
            }

            AddSoftParticles(root.transform, new Vector3(0f, 3.6f, 0f), new Color(0.55f, 1.75f, 1.35f), 2.8f, 14f);
        }

        private static void OpenGateDoorsAndAddColliders(GameObject gateObj)
        {
            PrefabUtility.UnpackPrefabInstance(gateObj, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var childNames = new List<string>();
            bool foundSeparateDoors = false;

            foreach (Transform ch in gateObj.GetComponentsInChildren<Transform>(true))
            {
                if (ch == gateObj.transform) continue;
                var mf = ch.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                string n = ch.name.ToLowerInvariant();
                childNames.Add(ch.name);

                bool isDoor = (n.Contains("door") || n.Contains("leaf") || n.Contains("wing")) &&
                              !n.Contains("frame") && !n.Contains("pillar") && !n.Contains("post") && !n.Contains("arch");

                if (isDoor)
                {
                    foundSeparateDoors = true;
                    var rend = ch.GetComponent<Renderer>();
                    bool isLeft = n.Contains("left") || n.Contains("_l") || (rend != null && gateObj.transform.InverseTransformPoint(rend.bounds.center).x < 0f);
                    if (rend != null)
                    {
                        Vector3 hinge = isLeft
                            ? new Vector3(rend.bounds.min.x, rend.bounds.center.y, rend.bounds.center.z)
                            : new Vector3(rend.bounds.max.x, rend.bounds.center.y, rend.bounds.center.z);
                        ch.RotateAround(hinge, Vector3.up, isLeft ? -74f : 74f);
                    }
                    else
                    {
                        ch.localRotation *= Quaternion.Euler(0f, isLeft ? -74f : 74f, 0f);
                    }
                    AddBoundsBoxCollider(ch.gameObject);
                }
            }

            // Always add solid BoxColliders on the left & right gate stone pillars (leaving center archway 100% walkable!)
            var leftPillar = new GameObject("Gate_LeftPillar_Collider");
            leftPillar.transform.SetParent(gateObj.transform, false);
            var lbc = leftPillar.AddComponent<BoxCollider>();
            lbc.center = new Vector3(-1.35f, 1.45f, 0f);
            lbc.size = new Vector3(0.75f, 3.0f, 0.85f);

            var rightPillar = new GameObject("Gate_RightPillar_Collider");
            rightPillar.transform.SetParent(gateObj.transform, false);
            var rbc = rightPillar.AddComponent<BoxCollider>();
            rbc.center = new Vector3(1.35f, 1.45f, 0f);
            rbc.size = new Vector3(0.75f, 3.0f, 0.85f);

            Debug.Log($"[Gate] Children=[{string.Join(", ", childNames)}] | OpenedSeparateDoors={foundSeparateDoors}");
        }

        private static void PopulateOptimizedBOTWForestAndIsland(Terrain terrain)
        {
            var container = new GameObject("World_BOTW_OptimizedForest_LOD");
            const string boulderPath = "Assets/Art/Models/boulder_01/boulder_01.fbx";
            const string pierPath = "Assets/Art/Models/modular_wooden_pier/modular_wooden_pier.fbx";
            const string lanternPath = "Assets/Art/Models/wooden_lantern_01/wooden_lantern_01.fbx";

            // 1. WALKABLE Lanxi Spirit Lake Wooden Pier — strips spare loose pieces (section_03/04/05) & keeps clean intact mossy rope walkway!
            var pierObj = PlaceCleanWalkableWoodenPier(pierPath, container.transform, new Vector3(34f, GameCatalog.WaterLevel - 0.55f, 102.5f), Quaternion.Euler(0f, 14f, 0f), 2.05f);
            if (pierObj != null)
            {
                pierObj.name = "Lanxi_Walkable_Wooden_Pier";
            }

            PlacePropWithLOD(lanternPath, container.transform, new Vector3(37.5f, terrain.SampleHeight(new Vector3(37.5f, 0f, 94.5f)), 94.5f), Quaternion.Euler(0f, -20f, 0f), 1.15f, 90f, addCollider: true);

            // Lakeside trees & shoreline boulders (sitting partly in water to generate gorgeous water contact foam!)
            Vector3[] pierTrees =
            {
                new Vector3(16f, 0f, 84f), new Vector3(24f, 0f, 88f), new Vector3(48f, 0f, 88f),
                new Vector3(56f, 0f, 94f), new Vector3(10f, 0f, 92f), new Vector3(-4f, 0f, 98f),
                new Vector3(66f, 0f, 82f), new Vector3(28f, 0f, 74f), new Vector3(44f, 0f, 72f)
            };
            for (int i = 0; i < pierTrees.Length; i++)
            {
                float ty = terrain.SampleHeight(pierTrees[i]);
                if (ty < GameCatalog.WaterLevel + 0.6f) continue;
                Material m = i % 3 == 0 ? _treeJadeMat : _treeEmeraldMat;
                PlaceBOTWTree(container.transform, new Vector3(pierTrees[i].x, ty - 0.25f, pierTrees[i].z), i * 67f, Random.Range(1.25f, 1.85f), m);
                PlaceBOTWBush(container.transform, new Vector3(pierTrees[i].x + 2.8f, ty - 0.1f, pierTrees[i].z + 2.2f), i * 41f, 0.9f);
            }
            PlaceOptimizedBoulder(boulderPath, container.transform, new Vector3(24f, terrain.SampleHeight(new Vector3(24f, 0f, 98f)) - 0.85f, 98f), Quaternion.Euler(0f, 35f, 0f), 1.6f);
            PlaceOptimizedBoulder(boulderPath, container.transform, new Vector3(45f, terrain.SampleHeight(new Vector3(45f, 0f, 98f)) - 0.85f, 98f), Quaternion.Euler(0f, 140f, 0f), 1.4f);
            // Half-submerged coastal boulders right in the shallows for crisp white foam rings!
            PlaceOptimizedBoulder(boulderPath, container.transform, new Vector3(26f, GameCatalog.WaterLevel - 0.55f, 108f), Quaternion.Euler(0f, 65f, 0f), 1.35f);
            PlaceOptimizedBoulder(boulderPath, container.transform, new Vector3(44f, GameCatalog.WaterLevel - 0.48f, 111f), Quaternion.Euler(0f, 210f, 0f), 1.25f);

            // 2. Swim-To Wooded Lake Island Foliage around (6, 136)
            Vector3[] islandTrees =
            {
                new Vector3(-1f, 0f, 142f), new Vector3(13f, 0f, 143f), new Vector3(-3f, 0f, 130f),
                new Vector3(14f, 0f, 131f), new Vector3(6f, 0f, 146f)
            };
            for (int i = 0; i < islandTrees.Length; i++)
            {
                float iy = terrain.SampleHeight(islandTrees[i]);
                if (iy < GameCatalog.WaterLevel + 0.5f) continue;
                PlaceBOTWTree(container.transform, new Vector3(islandTrees[i].x, iy - 0.25f, islandTrees[i].z), i * 74f, Random.Range(1.25f, 1.70f), i % 2 == 0 ? _treeJadeMat : _treeEmeraldMat);
                PlaceBOTWBush(container.transform, new Vector3(islandTrees[i].x + 2.2f, iy - 0.1f, islandTrees[i].z - 1.8f), i * 51f, 0.85f);
            }

            // 3. Optimized GPU-Instanced LOD Forest across the 1440m 5x Open World (460 region-themed LOD trees + Blossom Orchard!)
            // Dedicated Sakura Orchard framing Blossom Valley Pagoda Shrine (420, 415)!
            for (int b = 0; b < 28; b++)
            {
                float ang = b * (Mathf.PI * 2f / 28f);
                float rad = (b % 2 == 0) ? 21f : 34f;
                float bx = 420f + Mathf.Cos(ang) * rad;
                float bz = 415f + Mathf.Sin(ang) * rad;
                // Keep South Torii Avenue clear!
                if (Mathf.Abs(bx - 420f) < 6.5f && bz < 412f) continue;
                float by = terrain.SampleHeight(new Vector3(bx, 0f, bz));
                Material sm = b % 4 == 0 ? _treeAutumnMat : _treeBlossomMat;
                PlaceBOTWTree(container.transform, new Vector3(bx, by - 0.3f, bz), b * 43f, Random.Range(1.45f, 2.05f), sm);
            }

            // V20 Curated Scenic Framing Trees & Boulders around Mirror Sea Islands, Dragonspine Sanctuary & Colossus Rim!
            for (int k = 0; k < 18; k++)
            {
                float ang = k * (Mathf.PI * 2f / 18f);
                if (ang > 4.65f && ang < 5.95f) continue; // Keep Mirror Sea SE camera sightline open!
                float rad = (k % 2 == 0) ? 28f : 38f;
                float mx = Mathf.Cos(ang) * rad, mz = 1080f + Mathf.Sin(ang) * rad;
                float my = terrain.SampleHeight(new Vector3(mx, 0f, mz));
                if (my >= GameCatalog.WaterLevel + 1.0f)
                {
                    PlaceBOTWTree(container.transform, new Vector3(mx, my - 0.3f, mz), k * 57f, Random.Range(1.25f, 1.85f), k % 3 == 0 ? _treeEmeraldMat : _treeJadeMat);
                    if (k % 2 == 0) PlaceOptimizedBoulder(boulderPath, container.transform, new Vector3(mx * 1.12f, my - 0.35f, 1080f + Mathf.Sin(ang) * (rad + 4.5f)), Quaternion.Euler(0f, k * 41f, 0f), Random.Range(1.4f, 2.4f));
                }
            }
            for (int k = 0; k < 20; k++)
            {
                float ang = k * (Mathf.PI * 2f / 20f);
                if (ang > 3.25f && ang < 4.45f) continue; // Keep Dragonspine SW camera sightline & Torii Gate open!
                float rad = (k % 2 == 0) ? 34f : 48f;
                float dx = 1160f + Mathf.Cos(ang) * rad, dz = 60f + Mathf.Sin(ang) * rad;
                if (new Vector2(dx - 1148f, dz - 96f).magnitude < 16f) continue;
                float dy = terrain.SampleHeight(new Vector3(dx, 0f, dz));
                if (dy >= GameCatalog.WaterLevel + 1.2f && dy < 140f)
                {
                    PlaceBOTWTree(container.transform, new Vector3(dx, dy - 0.3f, dz), k * 71f, Random.Range(1.4f, 2.2f), k % 3 == 0 ? _treeEmeraldMat : _treeAutumnMat);
                    if (k % 3 == 0) PlaceBOTWBush(container.transform, new Vector3(dx + 2.4f, dy - 0.1f, dz - 2.0f), k * 33f, Random.Range(0.85f, 1.35f));
                }
            }
            for (int k = 0; k < 18; k++)
            {
                float ang = k * (Mathf.PI * 2f / 18f);
                if (ang > 0.25f && ang < 1.15f) continue; // Keep Colossus NE camera sightline open!
                float rad = (k % 2 == 0) ? 36f : 50f;
                float cx = -1140f + Mathf.Cos(ang) * rad, cz = 80f + Mathf.Sin(ang) * rad;
                float cy = terrain.SampleHeight(new Vector3(cx, 0f, cz));
                if (cy >= GameCatalog.WaterLevel + 1.2f && cy < 140f)
                {
                    PlaceOptimizedBoulder(boulderPath, container.transform, new Vector3(cx, cy - 0.4f, cz), Quaternion.Euler(0f, k * 49f, 0f), Random.Range(1.8f, 3.4f));
                    if (k % 2 == 0) PlaceBOTWTree(container.transform, new Vector3(cx + 3.2f, cy - 0.3f, cz + 2.6f), k * 63f, Random.Range(1.15f, 1.75f), _treeAutumnMat);
                }
            }

            // V26 Curated Scenic Framing Groves & Boulders around ALL 4 New Ultra-Frontier Mega-Landmarks!
            for (int k = 0; k < 24; k++)
            {
                float ang = k * (Mathf.PI * 2f / 24f);
                if (ang > 3.65f && ang < 4.55f) continue; // Keep SW Observatory camera sightline open!
                float rad = (k % 2 == 0) ? 46f : 68f;
                float ox = Mathf.Cos(ang) * rad, oz = 2680f + Mathf.Sin(ang) * rad;
                float oy = terrain.SampleHeight(new Vector3(ox, 0f, oz));
                if (oy >= GameCatalog.WaterLevel + 1.2f && oy < 140f)
                {
                    PlaceBOTWTree(container.transform, new Vector3(ox, oy - 0.35f, oz), k * 53f, Random.Range(1.35f, 2.05f), k % 3 == 0 ? _treeEmeraldMat : _treeJadeMat);
                    if (k % 2 == 0) PlaceOptimizedBoulder(boulderPath, container.transform, new Vector3(ox * 1.01f + 3.5f, oy - 0.35f, oz + 2.5f), Quaternion.Euler(0f, k * 37f, 0f), Random.Range(1.5f, 2.6f));
                }
            }
            for (int k = 0; k < 24; k++)
            {
                float ang = k * (Mathf.PI * 2f / 24f);
                if (ang > 3.45f && ang < 4.35f) continue; // Keep SW Jade Sword Citadel camera sightline & West Torii open!
                float rad = (k % 2 == 0) ? 46f : 72f;
                float jx = 2680f + Mathf.Cos(ang) * rad, jz = 120f + Mathf.Sin(ang) * rad;
                float jy = terrain.SampleHeight(new Vector3(jx, 0f, jz));
                if (jy >= GameCatalog.WaterLevel + 1.2f && jy < 165f)
                {
                    Material jm = k % 4 == 0 ? _treeBlossomMat : (k % 2 == 0 ? _treeAutumnMat : _treeEmeraldMat);
                    PlaceBOTWTree(container.transform, new Vector3(jx, jy - 0.35f, jz), k * 67f, Random.Range(1.4f, 2.2f), jm);
                    if (k % 3 == 0) PlaceBOTWBush(container.transform, new Vector3(jx + 2.6f, jy - 0.1f, jz - 2.2f), k * 29f, Random.Range(0.9f, 1.4f));
                }
            }
            for (int k = 0; k < 18; k++)
            {
                float ang = k * (Mathf.PI * 2f / 18f);
                if (ang > 0.65f && ang < 1.35f) continue; // Keep NE Abyssal Glacier camera sightline open!
                float rad = (k % 2 == 0) ? 50f : 74f;
                float gx = -280f + Mathf.Cos(ang) * rad, gz = -2660f + Mathf.Sin(ang) * rad;
                float gy = terrain.SampleHeight(new Vector3(gx, 0f, gz));
                if (gy >= GameCatalog.WaterLevel + 1.2f && gy < 165f)
                {
                    PlaceBOTWTree(container.transform, new Vector3(gx, gy - 0.35f, gz), k * 47f, Random.Range(1.3f, 1.9f), _treeJadeMat);
                    if (k % 2 == 0) PlaceOptimizedBoulder(boulderPath, container.transform, new Vector3(gx - 3.2f, gy - 0.35f, gz + 2.8f), Quaternion.Euler(0f, k * 61f, 0f), Random.Range(1.6f, 2.8f));
                }
            }
            for (int k = 0; k < 20; k++)
            {
                float ang = k * (Mathf.PI * 2f / 20f);
                if (ang > 5.05f && ang < 6.05f) continue; // Keep SE Crimson Pyramid camera sightline & East Ramp open!
                float rad = (k % 2 == 0) ? 48f : 72f;
                float px = -2660f + Mathf.Cos(ang) * rad, pz = 140f + Mathf.Sin(ang) * rad;
                float py = terrain.SampleHeight(new Vector3(px, 0f, pz));
                if (py >= GameCatalog.WaterLevel + 1.2f && py < 165f)
                {
                    PlaceOptimizedBoulder(boulderPath, container.transform, new Vector3(px, py - 0.4f, pz), Quaternion.Euler(0f, k * 55f, 0f), Random.Range(1.9f, 3.6f));
                    if (k % 3 == 0) PlaceBOTWTree(container.transform, new Vector3(px + 3.4f, py - 0.3f, pz - 2.4f), k * 79f, Random.Range(1.1f, 1.65f), _treeAutumnMat);
                }
            }

            // V20 Ultra-Lush GPU-Instanced Forest, Bush & Boulder Scatter across the 3240m 10.5km2 Continent!
            Random.InitState(20269999);
            for (int i = 0; i < 2450; i++)
            {
                float wx = Random.Range(-1460f, 1460f);
                float wz = Random.Range(-1440f, 1460f);
                if (new Vector2(wx, wz - 6f).magnitude < 28f) continue;
                if (wx > -37f && wx < 37f && wz > -72f && wz < 32f) continue;
                if (new Vector2(wx - 34f, wz - 104f).magnitude < 18f) continue;
                if (new Vector2(wx - 6f, wz - 136f).magnitude < 16f) continue;
                if (new Vector2(wx + 82f, wz - 265f).magnitude < 16f) continue;
                if (new Vector2(wx - 365f, wz - 115f).magnitude < 20f) continue;
                if (new Vector2(wx + 220f, wz - 48f).magnitude < 26f) continue;
                if (new Vector2(wx + 175f, wz + 245f).magnitude < 24f) continue;
                if (new Vector2(wx - 285f, wz + 310f).magnitude < 38f) continue;
                if (new Vector2(wx - 420f, wz - 415f).magnitude < 24f) continue;
                if (new Vector2(wx + 410f, wz - 405f).magnitude < 28f) continue;
                if (new Vector2(wx - 56f, wz + 12f).magnitude < 14f) continue;
                // Keep V19/V20 Outer Monumental Landmark Complexes & foreground plazas clear!
                if (new Vector2(wx, wz - 1080f).magnitude < 36f) continue;
                if (new Vector2(wx - 1160f, wz - 60f).magnitude < 44f) continue;
                if (new Vector2(wx + 240f, wz + 1120f).magnitude < 52f) continue;
                if (new Vector2(wx + 226f, wz + 1096f).magnitude < 30f) continue;
                if (new Vector2(wx + 1140f, wz - 80f).magnitude < 48f) continue;
                // Keep V20 8 Frontier Settlements clear of stray trees inside plazas!
                if (new Vector2(wx - 24f, wz - 745f).magnitude < 24f) continue;
                if (new Vector2(wx - 380f, wz - 1040f).magnitude < 24f) continue;
                if (new Vector2(wx - 760f, wz - 88f).magnitude < 26f) continue;
                if (new Vector2(wx - 1080f, wz + 760f).magnitude < 26f) continue;
                if (new Vector2(wx - 520f, wz + 1080f).magnitude < 26f) continue;
                if (new Vector2(wx + 232f, wz + 740f).magnitude < 24f) continue;
                if (new Vector2(wx + 760f, wz - 68f).magnitude < 26f) continue;
                if (new Vector2(wx + 1080f, wz - 840f).magnitude < 26f) continue;
                // Keep outer WindUpdraftZones clear of forest trees!
                if (new Vector2(wx + 22f, wz - 1072f).magnitude < 16f) continue;
                if (new Vector2(wx - 1148f, wz - 96f).magnitude < 16f) continue;
                if (new Vector2(wx + 196f, wz + 1088f).magnitude < 16f) continue;
                if (new Vector2(wx + 1098f, wz - 44f).magnitude < 16f) continue;

                float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz));
                if (wy < GameCatalog.WaterLevel + 1.1f || wy > 142f) continue;

                var biome = GameCatalog.GetBiome(new Vector3(wx, wy, wz));
                if (biome == BiomeId.ObsidianHighlands && Random.value < 0.65f) continue;
                if (biome == BiomeId.SunkenColossus && Random.value < 0.52f) continue;
                if ((biome == BiomeId.GlacierCrown || biome == BiomeId.SnowPeaks) && wy > 68f) continue;
                Material mat = _treeEmeraldMat;
                if (biome == BiomeId.BlossomValley) mat = Random.value < 0.72f ? _treeBlossomMat : _treeAutumnMat;
                else if (biome == BiomeId.AncientRuins || biome == BiomeId.SunkenColossus) mat = Random.value < 0.35f ? _treeAutumnMat : _treeEmeraldMat;
                else if (biome == BiomeId.Dragonspine) mat = Random.value < 0.30f ? _treeAutumnMat : (Random.value < 0.5f ? _treeEmeraldMat : _treeJadeMat);
                else if (biome == BiomeId.EmeraldCanyon) mat = Random.value < 0.25f ? _treeAutumnMat : _treeEmeraldMat;
                else if (biome == BiomeId.LanxiLake || biome == BiomeId.SnowPeaks || biome == BiomeId.MirrorSea || biome == BiomeId.GlacierCrown) mat = _treeJadeMat;
                else if (biome == BiomeId.ObsidianHighlands) mat = _treeAutumnMat;
                else mat = Random.value < 0.14f ? _treeAutumnMat : (Random.value < 0.45f ? _treeJadeMat : _treeEmeraldMat);

                float sc = Random.Range(1.25f, 2.45f);
                PlaceBOTWTree(container.transform, new Vector3(wx, wy - 0.3f, wz), Random.Range(0f, 360f), sc, mat);

                float decoRoll = Random.value;
                if (decoRoll < 0.34f)
                {
                    PlaceBOTWBush(container.transform, new Vector3(wx + Random.Range(-4.0f, 4.0f), wy - 0.1f, wz + Random.Range(-4.0f, 4.0f)), Random.Range(0f, 360f), Random.Range(0.75f, 1.35f));
                }
                else if (decoRoll < 0.52f)
                {
                    PlaceOptimizedBoulder(boulderPath, container.transform, new Vector3(wx + Random.Range(-5.0f, 5.0f), wy - 0.30f, wz + Random.Range(-5.0f, 5.0f)), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), Random.Range(1.3f, 3.0f));
                }
            }
        }

        private static void PlaceLandmarksBraziersAndRings(Terrain terrain)
        {
            var root = new GameObject("World_Landmarks");
            const string chestPath = "Assets/Art/Models/treasure_chest/treasure_chest.fbx";
            const string firePitPath = "Assets/Art/Models/stone_fire_pit/stone_fire_pit.fbx";

            // 1. All 10 Iconic Tall Teleport Anchors are now built by RegionalLandmarksBuilder.BuildAllRegionalLandmarksAndAnchors()!

            // 2. 10 Interactive Ancient Signal Braziers spanning ALL 8 Regions!
            var braziers = new (string id, string name, float x, float z)[]
            {
                ("bz_gate_east", "主城东坡 · 古迹篝火",   36f,    14f),
                ("bz_lake_pier", "蓝溪渡口 · 望湖篝火",   42f,    94f),
                ("bz_forest",    "苍翠密林 · 猎人篝火",  165f,   -28f),
                ("bz_watchtower","巡林高塔 · 哨寨篝火",  346f,   122f),
                ("bz_ruins",     "赤砂神殿 · 圣火盆",   -202f,    36f),
                ("bz_snow",      "霜雪关隘 · 寒谷篝火", -162f,  -228f),
                ("bz_canyon",    "风鸣峡谷 · 悬桥烽火",  255f,  -296f),
                ("bz_blossom",   "落樱灵谷 · 神社庭火",  408f,   402f),
                ("bz_obsidian",  "黑曜荒原 · 星陨火坛", -395f,   415f),
                ("bz_lighthouse","灯塔孤岛 · 望海烽火",  -72f,   272f),
            };
            foreach (var b in braziers)
            {
                Vector3 pos = FindSafeDryLand(terrain, b.x, b.z);
                var go = PlacePropWithLOD(firePitPath, root.transform, pos, Quaternion.identity, 2.2f, 120f, addCollider: true);
                if (go == null) continue;
                go.name = $"Brazier_{b.id}";

                var flameGo = new GameObject("BrazierFlameVFX");
                flameGo.transform.SetParent(go.transform, false);
                AddSoftParticles(flameGo.transform, new Vector3(0f, 0.32f, 0f), new Color(2.4f, 0.95f, 0.22f), 0.35f, 18f);
                flameGo.SetActive(false);

                var lightGo = new GameObject("BrazierLight");
                lightGo.transform.SetParent(go.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                var pt = lightGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.58f, 0.18f);
                pt.range = 16f;
                pt.intensity = 3.2f;
                pt.shadows = LightShadows.None;
                pt.enabled = false;

                var comp = go.AddComponent<SpiritBrazier>();
                comp.brazierId = b.id;
                comp.brazierName = b.name;
                comp.flameVfx = flameGo;
                comp.flameLight = pt;
            }

            // 3. 12 Exploration Glide / Swim / Climb Rings across all 8 Regions!
            var rings = new (string id, string name, float x, float yOff, float z, bool overWater)[]
            {
                ("ring_meadow",    "东野风环",       28f,  3.2f,   42f, false),
                ("ring_pier",      "栈道跃水环",     35f,  2.0f,  111f, true),
                ("ring_lake",      "蓝溪游泳环",     19f,  1.35f, 123f, true),
                ("ring_lighthouse","灯塔跃海滑翔环", -68f, 18.5f, 255f, false),
                ("ring_forest",    "林海滑翔环",    120f,  6.5f,  -18f, false),
                ("ring_watchtower","巡林高塔凌空环", 365f, 16.5f,  98f, false),
                ("ring_ruins",     "日轮神殿断柱环",-220f, 14.0f,  48f, false),
                ("ring_snow",      "雪峰极境风环",  -175f, 11.0f,-225f, false),
                ("ring_canyon_w",  "风鸣峡谷滑翔环", 285f, 30.0f,-310f, false),
                ("ring_canyon_s",  "峡谷深渊风环",   285f,  9.5f,-345f, false),
                ("ring_blossom",   "绯云三重阁樱环", 420f, 15.0f, 405f, false),
                ("ring_obsidian",  "黑曜星陨祭坛环",-410f, 11.0f, 405f, false),
            };
            var ringMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            ringMat.SetFloat("_Surface", 1f);
            ringMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            ringMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            ringMat.SetInt("_ZWrite", 0);
            ringMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            ringMat.renderQueue = 3050;
            ringMat.color = new Color(0.76f, 0.94f, 0.84f, 0.14f);
            AssetDatabase.CreateAsset(ringMat, "Assets/Generated/PBRMats/ExplorationRing.mat");

            foreach (var r in rings)
            {
                float baseY = r.overWater ? GameCatalog.WaterLevel : terrain.SampleHeight(new Vector3(r.x, 0f, r.z));
                var rGo = new GameObject($"ExplorationRing_{r.id}");
                rGo.transform.SetParent(root.transform);
                rGo.transform.position = new Vector3(r.x, baseY + r.yOff, r.z);

                // Soft spirit motes only (removed LineRenderer wireframe circle gizmos!)
                AddSoftParticles(rGo.transform, Vector3.zero, new Color(0.45f, 1.55f, 1.35f), 1.4f, 5f);

                var comp = rGo.AddComponent<ExplorationRing>();
                comp.ringId = r.id;
                comp.ringName = r.name;
                comp.rewardStones = 75;
            }

            // 4. 3 Faction Strongholds
            var shList = new (string id, string name, string owner, string ownerName, float x, float z)[]
            {
                ("sh_forest", "巨树之心圣树据点", "bot_faction_a", "青木盟（人类势力）", 92f, 22f),
                ("sh_lake", "蓝溪西岸高地据点", "", "无主据点", -18f, 86f),
                ("sh_ruins", "荒野古坛要塞据点", "bot_faction_b", "赤砂帮（人类势力）", -105f, -32f),
            };
            foreach (var s in shList)
            {
                Vector3 pos = FindSafeDryLand(terrain, s.x, s.z);
                var go = new GameObject($"Stronghold_{s.id}");
                go.transform.SetParent(root.transform);
                go.transform.position = pos;

                PlaceBOTWTree(go.transform, new Vector3(0f, -0.4f, 0f), 0f, 3.4f, _treeJadeMat);
                AddSoftParticles(go.transform, new Vector3(0f, 5f, 0f), new Color(1.4f, 1.2f, 0.45f), 8f, 12f);

                var comp = go.AddComponent<FactionStronghold>();
                comp.strongholdId = s.id;
                comp.strongholdName = s.name;
                comp.ownerFaction = s.owner;
                comp.ownerName = s.ownerName;
            }

            // 5. 14 Free Open-World Exploration Treasures (placed at scenic climb tops & landmarks + 10 Camp-Locked Chests = 24 total!)
            var treasures = new (string id, string name, string lore, float x, float z)[]
            {
                ("tr_01", "行者补给箱",     "主城东侧草地遗留的冒险者补给。",               17f,    2f),
                ("tr_02", "苍林古木箱",     "隐藏在苍翠巨林深处的珍稀宝箱。",              195f,  -42f),
                ("tr_03", "巡林哨塔藏宝箱", "巡林高塔哨寨旁的猎人秘匣。",                  358f,  126f),
                ("tr_04", "渡口沉木箱",     "蓝溪码头南岸石缝中的秘宝。",                   24f,   82f),
                ("tr_05", "望湖灯塔孤岛箱", "蓝溪望湖灯塔石台上的守塔人宝箱。",            -88f,  260f),
                ("tr_06", "日轮神殿祭礼箱", "赤砂日轮神殿十二石柱中央的远古供箱。",       -214f,   44f),
                ("tr_07", "赤砂断崖古箱",   "古遗迹西侧断桥下的藏金匣。",                 -272f,   32f),
                ("tr_08", "霜牙关隘秘宝箱", "霜雪极峰要塞城墙后的寒玉宝箱。",             -186f, -256f),
                ("tr_09", "雪峰绝顶宝藏",   "攀登霜雪极峰高处才能发现的秘宝。",           -265f, -345f),
                ("tr_10", "风鸣悬桥东崖箱", "风鸣大峡谷东崖桥头石塔旁的宝箱。",            324f, -310f),
                ("tr_11", "风鸣谷底秘匣",   "藏在风鸣峡谷悬桥正下方的失落商旅箱。",        285f, -328f),
                ("tr_12", "绯云神社祈愿箱", "落樱灵谷绯云三重阁后院的供奉宝匣。",          420f,  430f),
                ("tr_13", "樱林溪谷蜜藏箱", "落樱灵谷东侧樱树林中的旅行者补给。",          458f,  395f),
                ("tr_14", "黑曜星陨核心箱", "黑曜石荒原八柱祭坛旁的星陨珍宝。",           -416f,  418f),
            };
            foreach (var t in treasures)
            {
                Vector3 pos = FindSafeDryLand(terrain, t.x, t.z);
                var go = PlacePropWithLOD(chestPath, root.transform, pos + Vector3.up * 0.04f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), 1.55f, 48f, addCollider: true);
                if (go == null) continue;
                go.name = $"Treasure_{t.id}";
                var comp = go.AddComponent<SpiritTreasure>();
                comp.treasureId = t.id;
                comp.treasureName = t.name;
                comp.lore = t.lore;
                AddSoftParticles(go.transform, new Vector3(0f, 0.6f, 0f), new Color(1.8f, 1.4f, 0.35f), 0.6f, 6f);
            }
        }

        private static void SpawnPureHumanHeroCampsAndMonsters(Terrain terrain)
        {
            var heroMale = AssetDatabase.LoadAssetAtPath<GameObject>(HeroMalePrefabPath);
            var guardMale = AssetDatabase.LoadAssetAtPath<GameObject>(GuardMalePrefabPath) ?? heroMale;
            var banditFemale = AssetDatabase.LoadAssetAtPath<GameObject>(BanditFemalePrefabPath) ?? heroMale;
            var banditRanger = AssetDatabase.LoadAssetAtPath<GameObject>(BanditRangerPrefabPath) ?? heroMale;
            GameObject wolfPrefab = null; // V34: Monsters spawned dynamically via MasterModelLibrary (no SpiritWolfFox.glb!)

            var weaponPrefabs = new GameObject[WeaponPaths.Length];
            int loadedWeapons = 0;
            for (int i = 0; i < WeaponPaths.Length; i++)
            {
                weaponPrefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPaths[i]);
                if (weaponPrefabs[i] != null) loadedWeapons++;
                else Debug.LogWarning($"[WeaponMissing] {WeaponPaths[i]}");
            }
            Debug.Log($"⚔ [武器加载校验] 成功加载 {loadedWeapons}/{WeaponPaths.Length} 把真实 3D 武器模型！");

            // 1. PURE-HUMAN PLAYER PROTAGONIST (ZERO cat ears/tails/buns/character switcher!)
            var playerRoot = new GameObject("Player_Hero");
            float py = terrain.SampleHeight(new Vector3(0f, 0f, 16f));
            playerRoot.transform.position = new Vector3(0f, py, 16f);
            playerRoot.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var cc = playerRoot.AddComponent<CharacterController>();
            cc.height = 1.66f;
            cc.center = new Vector3(0f, 0.86f, 0f);
            cc.radius = 0.32f;
            cc.stepOffset = 0.55f;
            cc.slopeLimit = 52f;
            cc.skinWidth = 0.04f;

            var visualHolder = new GameObject("Hero_Visual_Root");
            visualHolder.transform.SetParent(playerRoot.transform, false);
            BuildPureHumanVisual(visualHolder.transform, heroMale, weaponPrefabs, 0, 0,
                new Color(0.12f, 0.13f, 0.16f), new Color(0.24f, 0.30f, 0.38f));

            var wardrobe = playerRoot.AddComponent<HeroWardrobeManager>();
            wardrobe.humanPrefab = heroMale;
            wardrobe.heroModelPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>(AnimeLuochenPath),
                AssetDatabase.LoadAssetAtPath<GameObject>(AnimeQingningPath),
                AssetDatabase.LoadAssetAtPath<GameObject>(AnimeWuxianPath),
                AssetDatabase.LoadAssetAtPath<GameObject>(AnimeXiaoheiDarkPath),
                AssetDatabase.LoadAssetAtPath<GameObject>(AnimeLingyePath),
                AssetDatabase.LoadAssetAtPath<GameObject>(AnimeJifengPath)
            };
            wardrobe.weaponPrefabs = weaponPrefabs;

            playerRoot.AddComponent<ProceduralAnimeRigDriver>();
            var combat = playerRoot.AddComponent<AAACombatController>();
            combat.companionPrefab = guardMale;

            // 2. 2 Grounded Armored Fantasy Gate Guards flanking the open Iron Gate Avenue
            var guardsRoot = new GameObject("Sanctuary_Human_Guards");
            var gateGuardLeft  = AssetDatabase.LoadAssetAtPath<GameObject>(FantasyCommanderPath) ?? guardMale;
            var gateGuardRight = AssetDatabase.LoadAssetAtPath<GameObject>(FantasySoldierPath)   ?? banditFemale;
            SpawnHumanGuardNPC(guardsRoot.transform, terrain, gateGuardLeft,  weaponPrefabs, "城门守卫·林岳", 0, 0, -3.4f, 11.5f, 32f);
            SpawnHumanGuardNPC(guardsRoot.transform, terrain, gateGuardRight, weaponPrefabs, "城门剑客·沈清", 0, 0,  3.4f, 11.5f, -32f);

            // 2B. WALLED HUB TOWN INSIDE THE GATE (Blacksmith, Alchemist, Guild Hall, Inn, Fountain, Bell Tower & 8 Living NPCs!)
            TownHubBuilder.BuildWalledHubTown(terrain, heroMale, guardMale, banditFemale, banditRanger, weaponPrefabs);

            // 3. 6 TACTICAL ENEMY CAMPS (29 camp enemies + 6 locked golden camp chests + solid cover props!)
            var campsRoot = new GameObject("World_Enemy_Camps");

            // Camp 1: Right outside East Gate so players can fight within seconds!
            BuildEnemyCamp(campsRoot.transform, terrain, "camp_east_meadow", "东林狼匪前哨", "tr_camp_01", "狼匪掠夺箱", 110, 56f, -12f,
                new (bool isWolf, string name, int lv, float dx, float dz, int outfit, int weap, Color wolfTint)[]
                {
                    (false, "林海劫匪头目", 2, -2.5f,  2.2f, 4, 2, Color.white),
                    (false, "林海刀手",     1,  3.2f,  1.8f, 1, 0, Color.white),
                    (true,  "凶悍荒狼",     1, -3.6f, -2.6f, 0, 0, new Color(0.72f, 0.68f, 0.64f)),
                    (true,  "巡逻灰狼",     2,  2.8f, -3.2f, 0, 0, new Color(0.64f, 0.68f, 0.74f)),
                    (true,  "林间恶狼",     2,  0.4f, -4.4f, 0, 0, new Color(0.58f, 0.62f, 0.66f)),
                }, guardMale, banditRanger, wolfPrefab, weaponPrefabs);

            // Camp 2: SWIM-TO Wooded Lake Island Camp right in Lanxi Lake (6, 136)!
            BuildEnemyCamp(campsRoot.transform, terrain, "camp_lake_island", "蓝溪湖心岛贼营", "tr_camp_02", "湖心岛黄金宝箱", 160, 6f, 136f,
                new (bool, string, int, float, float, int, int, Color)[]
                {
                    (false, "湖岛水贼头领", 3, -2.2f,  2.4f, 4, 5, Color.white),
                    (false, "湖岛掠夺者",   3,  3.0f,  1.5f, 1, 1, Color.white),
                    (false, "湖岛游击手",   2, -3.0f, -2.0f, 5, 4, Color.white),
                    (true,  "泽畔水狼",     3,  2.6f, -2.8f, 0, 0, new Color(0.52f, 0.78f, 0.88f)),
                    (true,  "岛岸猎狼",     2,  0.2f, -3.6f, 0, 0, new Color(0.58f, 0.82f, 0.90f)),
                }, guardMale, banditFemale, wolfPrefab, weaponPrefabs);

            // Camp 3: Deep Forest Timber Wolf & Beastmaster Camp
            BuildEnemyCamp(campsRoot.transform, terrain, "camp_deep_forest", "苍木林海狼巢", "tr_camp_03", "林海秘藏箱", 130, 112f, 16f,
                new (bool, string, int, float, float, int, int, Color)[]
                {
                    (false, "驯狼猎手",     4, -2.4f,  2.8f, 3, 3, Color.white),
                    (false, "苍林斥候",     3,  3.4f,  2.0f, 1, 0, Color.white),
                    (true,  "苍木头狼",     4, -3.5f, -2.2f, 0, 0, new Color(0.62f, 0.78f, 0.56f)),
                    (true,  "苍木猎狼",     3,  2.9f, -2.6f, 0, 0, new Color(0.58f, 0.72f, 0.52f)),
                    (true,  "苍木影狼",     3,  0.0f, -4.2f, 0, 0, new Color(0.50f, 0.66f, 0.48f)),
                }, guardMale, banditRanger, wolfPrefab, weaponPrefabs);

            // Camp 4: South Lake Shore Raider Camp
            BuildEnemyCamp(campsRoot.transform, terrain, "camp_lake_shore", "南岸渡口劫匪营", "tr_camp_04", "渡口商旅箱", 125, 76f, 82f,
                new (bool, string, int, float, float, int, int, Color)[]
                {
                    (false, "渡口巨斧匪",   4, -2.5f,  2.5f, 4, 5, Color.white),
                    (false, "渡口长剑手",   3,  3.1f,  2.1f, 5, 1, Color.white),
                    (false, "渡口刺客",     3, -3.2f, -2.4f, 1, 4, Color.white),
                    (false, "渡口哨兵",     3,  2.8f, -2.6f, 0, 0, Color.white),
                    (true,  "营地猎犬",     3,  0.4f, -3.8f, 0, 0, new Color(0.76f, 0.64f, 0.50f)),
                }, guardMale, banditFemale, wolfPrefab, weaponPrefabs);

            // Camp 5: Ancient Ruins Bandit Stronghold Camp
            BuildEnemyCamp(campsRoot.transform, terrain, "camp_ruins", "荒野断崖古迹营", "tr_camp_05", "遗迹战利品箱", 150, -92f, 18f,
                new (bool, string, int, float, float, int, int, Color)[]
                {
                    (false, "赤砂重剑督军", 5, -2.6f,  2.6f, 4, 2, Color.white),
                    (false, "赤砂断崖刺客", 5,  3.2f,  1.8f, 1, 4, Color.white),
                    (false, "赤砂掠夺者",   4, -3.0f, -2.5f, 5, 0, Color.white),
                    (true,  "赤砂荒狼",     5,  3.0f, -3.0f, 0, 0, new Color(0.92f, 0.66f, 0.44f)),
                    (true,  "赤砂噬骨狼",   4,  0.2f, -4.1f, 0, 0, new Color(0.86f, 0.58f, 0.38f)),
                }, guardMale, banditRanger, wolfPrefab, weaponPrefabs);

            // Camp 6: Snow Peaks Frost Outlaw Fortress
            BuildEnemyCamp(campsRoot.transform, terrain, "camp_snow", "雪峰霜狼要塞营", "tr_camp_06", "雪原冰封宝箱", 180, -148f, -218f,
                new (bool, string, int, float, float, int, int, Color)[]
                {
                    (false, "雪原狂战首领", 7, -2.5f,  2.5f, 2, 5, Color.white),
                    (false, "寒谷游侠",     6,  3.3f,  2.2f, 0, 2, Color.white),
                    (true,  "霜原白狼",     6, -3.4f, -2.5f, 0, 0, new Color(0.86f, 0.94f, 1.0f)),
                    (true,  "雪峰冰狼",     6,  2.9f, -2.8f, 0, 0, new Color(0.78f, 0.88f, 0.98f)),
                }, guardMale, banditFemale, wolfPrefab, weaponPrefabs);

            // Camp 7: Emerald Canyon Skybridge Raider Camp
            BuildEnemyCamp(campsRoot.transform, terrain, "camp_canyon", "风鸣峡谷盗匪营", "tr_camp_07", "风鸣峡谷金箱", 170, 232f, -278f,
                new (bool, string, int, float, float, int, int, Color)[]
                {
                    (false, "峡谷重斧匪首", 6, -2.4f,  2.4f, 4, 5, Color.white),
                    (false, "风鸣斥候",     5,  3.0f,  1.8f, 3, 1, Color.white),
                    (true,  "疾风苍狼",     5, -3.0f, -2.4f, 0, 0, new Color(0.45f, 0.86f, 0.62f)),
                    (true,  "风谷猎狼",     5,  2.8f, -2.8f, 0, 0, new Color(0.52f, 0.82f, 0.56f)),
                }, guardMale, banditRanger, wolfPrefab, weaponPrefabs);

            // Camp 8: Blossom Valley Fallen Ronin Camp
            BuildEnemyCamp(campsRoot.transform, terrain, "camp_blossom", "落樱灵谷浪人营", "tr_camp_08", "绯云神社秘箱", 175, 378f, 355f,
                new (bool, string, int, float, float, int, int, Color)[]
                {
                    (false, "绯樱叛刀头领", 6, -2.4f,  2.4f, 4, 0, Color.white),
                    (false, "樱谷剑客",     5,  3.0f,  1.8f, 2, 1, Color.white),
                    (false, "落樱游刃",     5, -2.8f, -2.2f, 5, 4, Color.white),
                    (true,  "红枫灵狐",     5,  2.6f, -2.8f, 0, 0, new Color(0.95f, 0.52f, 0.58f)),
                }, guardMale, banditFemale, wolfPrefab, weaponPrefabs);

            // Camp 9: Obsidian Highlands Cultist Vanguard Camp
            BuildEnemyCamp(campsRoot.transform, terrain, "camp_obsidian", "黑曜荒原熔晶营", "tr_camp_09", "星陨黑曜宝箱", 210, -356f, 368f,
                new (bool, string, int, float, float, int, int, Color)[]
                {
                    (false, "黑曜铁甲督军", 8, -2.5f,  2.4f, 5, 2, Color.white),
                    (false, "熔晶战斧手",   7,  3.2f,  1.8f, 4, 5, Color.white),
                    (true,  "烬火黑狼",     7, -3.2f, -2.4f, 0, 0, new Color(0.28f, 0.22f, 0.34f)),
                    (true,  "熔岩嗜狼",     7,  2.8f, -2.6f, 0, 0, new Color(0.88f, 0.34f, 0.16f)),
                }, guardMale, banditRanger, wolfPrefab, weaponPrefabs);

            // Camp 10: Deep Giant Forest Timber Keep Camp
            BuildEnemyCamp(campsRoot.transform, terrain, "camp_watchtower", "巡林哨寨匪巢", "tr_camp_10", "巡林守望宝箱", 160, 325f, 92f,
                new (bool, string, int, float, float, int, int, Color)[]
                {
                    (false, "哨寨大当家",   5, -2.4f,  2.4f, 3, 2, Color.white),
                    (false, "密林伏击手",   4,  3.0f,  1.8f, 1, 4, Color.white),
                    (true,  "巨林灰狼",     4, -3.0f, -2.4f, 0, 0, new Color(0.56f, 0.72f, 0.52f)),
                    (true,  "树冠猎犬",     4,  2.6f, -2.8f, 0, 0, new Color(0.68f, 0.62f, 0.48f)),
                }, guardMale, banditFemale, wolfPrefab, weaponPrefabs);

            // 4. EXTRA OPEN-WORLD PATROLS, WOLF PACKS, RED HUNTERS & 4 GIANT WORLD BOSSES (+17 enemies -> 46 TOTAL!)
            var ecoRoot = new GameObject("World_Roaming_Monsters_And_Bosses");

            // Wild Roaming Wolves & Foxes across roads/meadows/coast
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "原野赤狐", BotRole.WildBeast, RaceId.WolfYaoguai, "wild", 1, 34, 34, 150, 12, 0.014f, new Color(0.88f, 0.52f, 0.30f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "东径灰狼", BotRole.WildBeast, RaceId.WolfYaoguai, "wild", 2, 46, 52, 180, 14, 0.015f, new Color(0.68f, 0.72f, 0.76f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "溪岸水狐", BotRole.WildBeast, RaceId.WolfYaoguai, "wild", 3, 52, 78, 200, 15, 0.015f, new Color(0.55f, 0.84f, 0.94f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "西野荒狼", BotRole.WildBeast, RaceId.WolfYaoguai, "wild", 4, -66, 42, 230, 17, 0.016f, new Color(0.90f, 0.66f, 0.44f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "寒峰雪狐", BotRole.WildBeast, RaceId.WolfYaoguai, "wild", 6, -42, -78, 270, 20, 0.016f, new Color(0.86f, 0.94f, 1.0f));

            // 10m Spirit-Tether Forest Wolf Pack
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "青林狼·苍", BotRole.WolfPack, RaceId.WolfYaoguai, "wolf", 3, 38, -28, 220, 16, 0.016f, new Color(0.74f, 0.84f, 0.96f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "青林狼·岚", BotRole.WolfPack, RaceId.WolfYaoguai, "wolf", 3, 43, -32, 220, 16, 0.016f, new Color(0.68f, 0.78f, 0.92f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "青林狼·影", BotRole.WolfPack, RaceId.WolfYaoguai, "wolf", 3, 40, -36, 220, 16, 0.016f, new Color(0.62f, 0.74f, 0.88f));

            // 3-Member Rival Human Faction Squad at Stronghold
            SpawnHumanEnemy(ecoRoot.transform, terrain, guardMale, weaponPrefabs, "青木盟·阿风", BotRole.FactionSquad, "bot_faction_a", 4, 88, 20, 250, 17, 3, 1, false);
            SpawnHumanEnemy(ecoRoot.transform, terrain, banditFemale, weaponPrefabs, "青木盟·林叶", BotRole.FactionSquad, "bot_faction_a", 4, 96, 24, 250, 17, 2, 3, false);
            SpawnHumanEnemy(ecoRoot.transform, terrain, heroMale, weaponPrefabs, "青木盟·洛尘", BotRole.FactionSquad, "bot_faction_a", 4, 92, 28, 250, 17, 0, 2, false);

            // 2 Red-Name Human Bounty Hunters
            SpawnHumanEnemy(ecoRoot.transform, terrain, heroMale, weaponPrefabs, "红名悬赏猎手·赤影", BotRole.RedHunter, "red", 6, -84, 38, 360, 25, 4, 0, true);
            SpawnHumanEnemy(ecoRoot.transform, terrain, banditRanger, weaponPrefabs, "红名赏金刺客·夜刃", BotRole.RedHunter, "red", 5, 76, 56, 320, 22, 1, 4, true);

            // 10 Giant World Boss Beasts across ALL 12 Regions (6 Inner + 4 Massive Outer Continent Bosses!)
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "林海巨兽首领 · 苍牙",     BotRole.WorldBoss, RaceId.WolfYaoguai, "boss",  7,   245,   -46, 1350, 32, 0.031f, new Color(0.45f, 0.88f, 0.56f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "蓝溪畔巨兽 · 玄涛",       BotRole.WorldBoss, RaceId.WolfYaoguai, "boss",  7,  -148,   156, 1400, 34, 0.031f, new Color(0.46f, 0.80f, 0.96f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "赤砂神殿霸主 · 蚀骨",     BotRole.WorldBoss, RaceId.WolfYaoguai, "boss",  8,  -268,    74, 1650, 38, 0.032f, new Color(0.95f, 0.44f, 0.34f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "霜雪极境狼王 · 霜牙",     BotRole.WorldBoss, RaceId.WolfYaoguai, "boss",  9,  -225,  -285, 1950, 44, 0.034f, new Color(0.88f, 0.96f, 1.0f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "风鸣峡谷暴风兽 · 风啸",   BotRole.WorldBoss, RaceId.WolfYaoguai, "boss",  9,   345,  -345, 2050, 46, 0.034f, new Color(0.36f, 0.95f, 0.68f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "黑曜星陨炎狼王 · 烬牙",   BotRole.WorldBoss, RaceId.WolfYaoguai, "boss", 10,  -445,   438, 2400, 52, 0.036f, new Color(0.96f, 0.32f, 0.16f));
            // V19 Outer Continent Frontier Overlord World Bosses:
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "镜海苍龙狼王 · 溟渊",     BotRole.WorldBoss, RaceId.WolfYaoguai, "boss", 10,   380,  1040, 2500, 54, 0.036f, new Color(0.24f, 0.92f, 0.96f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "龙脊金甲兽王 · 断岳",     BotRole.WorldBoss, RaceId.WolfYaoguai, "boss", 11,  1100,  -180, 2800, 58, 0.038f, new Color(0.96f, 0.78f, 0.24f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "冰冠霜帝巨狼 · 凛冬",     BotRole.WorldBoss, RaceId.WolfYaoguai, "boss", 12,  -240, -1040, 3200, 64, 0.039f, new Color(0.84f, 0.95f, 1.0f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "焚天黑曜魔狼 · 炎狱",     BotRole.WorldBoss, RaceId.WolfYaoguai, "boss", 12, -1080,   180, 3300, 66, 0.040f, new Color(0.98f, 0.28f, 0.14f));
            // V26 Ultra-Frontier Sovereign World Bosses (+6 -> 16 Total World Bosses!):
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "沧溟星穹妖王 · 鲲渊",     BotRole.WorldBoss, RaceId.WolfYaoguai, "boss", 13,   960,  2480, 3600, 70, 0.041f, new Color(0.24f, 0.78f, 0.98f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "青岚剑尊巨兽 · 凌霄",     BotRole.WorldBoss, RaceId.WolfYaoguai, "boss", 14,  2580,  -140, 3900, 74, 0.042f, new Color(0.32f, 0.90f, 0.62f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "东极千刃花王 · 绯月",     BotRole.WorldBoss, RaceId.WolfYaoguai, "boss", 14,  2380,  2180, 3850, 72, 0.041f, new Color(0.96f, 0.50f, 0.64f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "永冻冰渊帝王 · 极夜",     BotRole.WorldBoss, RaceId.WolfYaoguai, "boss", 15,  -340, -2560, 4200, 78, 0.043f, new Color(0.78f, 0.92f, 1.00f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "焚星炎狱魔君 · 灼天",     BotRole.WorldBoss, RaceId.WolfYaoguai, "boss", 15, -2580,  -120, 4300, 80, 0.044f, new Color(0.98f, 0.26f, 0.14f));
            SpawnWolfBeast(ecoRoot.transform, terrain, wolfPrefab, "星陨黑曜古兽 · 混沌",     BotRole.WorldBoss, RaceId.WolfYaoguai, "boss", 16, -2310,  2190, 4500, 84, 0.045f, new Color(0.34f, 0.22f, 0.42f));

            // 5. HIGH-DENSITY OPEN-WORLD CONTENT POPULATOR (18 New Architectural POIs + 14 Extra Camps + 32 Lush Groves!)
            WorldContentDensityPopulator.PopulateRichOpenWorldContent(terrain, guardMale, banditFemale, banditRanger, wolfPrefab, weaponPrefabs);
        }

        internal static void BuildEnemyCamp(
            Transform parent, Terrain terrain,
            string campId, string campName, string chestId, string chestName, int bounty,
            float cx, float cz,
            (bool isWolf, string name, int lv, float dx, float dz, int outfit, int weap, Color wolfTint)[] roster,
            GameObject malePrefab, GameObject femalePrefab, GameObject wolfPrefab, GameObject[] weapons)
        {
            const string boulderPath = "Assets/Art/Models/boulder_01/boulder_01.fbx";
            const string chestPath = "Assets/Art/Models/treasure_chest/treasure_chest.fbx";

            Vector3 center = FindSafeDryLand(terrain, cx, cz);
            var campGo = new GameObject($"Camp_{campId}");
            campGo.transform.SetParent(parent);
            campGo.transform.position = center;

            // Camp Blazing Bonfire + Glow
            var pit = MasterModelLibrary.PlaceFittedModel(
                $"{MasterModelLibrary.Village}/Bonfire_Lit.glb",
                campGo.transform, Vector3.zero, 15f, 0.95f, 1.9f, 0.06f,
                addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.01f);
            if (pit != null)
            {
                AddSoftParticles(pit.transform, new Vector3(0f, 0.32f, 0f), new Color(2.2f, 0.85f, 0.22f), 0.32f, 14f);
            }

            // Camp Survival Tent + Crates + Barrels + Wooden Torch!
            float tentY = terrain.SampleHeight(center + new Vector3(-4.6f, 0f, 3.8f)) - center.y;
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Survival}/Tent.glb", campGo.transform, new Vector3(-4.6f, tentY, 3.8f), 135f, 3.2f, 5.2f, 0.18f, true, false, true, 0.008f);
            float barY = terrain.SampleHeight(center + new Vector3(4.2f, 0f, -3.2f)) - center.y;
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Barrel.glb", campGo.transform, new Vector3(4.2f, barY, -3.2f), 25f, 1.05f, 1.3f, 0.04f, true, false, true, 0.012f);
            MasterModelLibrary.PlaceFittedModel("Assets/Art/TownProps/wooden_crate_01/wooden_crate_01.fbx", campGo.transform, new Vector3(5.2f, barY, -2.4f), -18f, 0.92f, 1.2f, 0.03f, true, false, true, 0.012f);

            // Perimeter Stone Cover Boulders + Standing Torch!
            Vector3[] coverOffsets = { new Vector3(-8.8f, 0f, 1.4f), new Vector3(5.6f, 0f, 4.4f), new Vector3(-5.4f, 0f, -4.6f), new Vector3(5.5f, 0f, -4.2f) };
            for (int i = 0; i < coverOffsets.Length; i++)
            {
                Vector3 wp = center + coverOffsets[i];
                float gy = terrain.SampleHeight(wp) - center.y;
                PlaceOptimizedBoulder(boulderPath, campGo.transform, new Vector3(coverOffsets[i].x, gy - 0.22f, coverOffsets[i].z), Quaternion.Euler(0f, i * 87f, 0f), 1.35f);
            }
            Vector3 lp = center + new Vector3(4.2f, 0f, 0.6f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Survival}/WoodenTorch_Fire.glb", campGo.transform, new Vector3(4.2f, terrain.SampleHeight(lp) - center.y, 0.6f), -45f, 2.2f, 1.0f, 0.08f, true, false, true, 0.012f);

            // Locked Golden Camp Reward Chest (unlocks automatically when all camp enemies fall!)
            Vector3 chWp = center + new Vector3(0f, 0f, 3.6f);
            float chY = terrain.SampleHeight(chWp) - center.y;
            var chestGo = PlacePropWithLOD(chestPath, campGo.transform, new Vector3(0f, chY + 0.04f, 3.6f), Quaternion.Euler(0f, 180f, 0f), 1.65f, 65f, addCollider: true);
            SpiritTreasure rewardChest = null;
            if (chestGo != null)
            {
                chestGo.name = $"CampChest_{chestId}";
                rewardChest = chestGo.AddComponent<SpiritTreasure>();
                rewardChest.treasureId = chestId;
                rewardChest.treasureName = chestName;
                rewardChest.lore = $"清剿【{campName}】后解锁的丰厚战利品！";
                rewardChest.lockedByCamp = true;
                AddSoftParticles(chestGo.transform, new Vector3(0f, 0.65f, 0f), new Color(2.2f, 1.65f, 0.32f), 0.7f, 9f);
            }

            var zone = campGo.AddComponent<EnemyCampZone>();
            zone.campId = campId;
            zone.campName = campName;
            zone.bountyStones = bounty;
            zone.rewardChest = rewardChest;

            for (int i = 0; i < roster.Length; i++)
            {
                var r = roster[i];
                Vector2 off = new Vector2(r.dx, r.dz);
                Vector2 tentOff = new Vector2(-4.6f, 3.8f);
                Vector2 dTent = off - tentOff;
                if (dTent.magnitude < 4.4f)
                {
                    Vector2 dir = dTent.sqrMagnitude > 0.01f ? dTent.normalized : new Vector2(0.8f, -0.6f);
                    off = tentOff + dir * 4.5f;
                }
                Vector2 chestOff = new Vector2(0f, 3.6f);
                Vector2 dChest = off - chestOff;
                if (dChest.magnitude < 2.4f)
                {
                    Vector2 dir = dChest.sqrMagnitude > 0.01f ? dChest.normalized : new Vector2(0.7f, -0.7f);
                    off = chestOff + dir * 2.5f;
                }
                if (off.magnitude < 2.2f)
                {
                    Vector2 dir = off.sqrMagnitude > 0.01f ? off.normalized : new Vector2(0.7f, 0.7f);
                    off = dir * 2.4f;
                }

                AAAEnemyAgent agent;
                if (r.isWolf)
                {
                    agent = SpawnWolfBeast(campGo.transform, terrain, wolfPrefab, r.name, BotRole.WolfPack, RaceId.WolfYaoguai, $"camp_{campId}",
                        r.lv, center.x + off.x, center.z + off.y, 165f + r.lv * 32f, 12f + r.lv * 2.5f, 0.0155f, r.wolfTint);
                }
                else
                {
                    GameObject p = (i % 2 == 0) ? malePrefab : femalePrefab;
                    agent = SpawnHumanEnemy(campGo.transform, terrain, p, weapons, r.name, BotRole.WildBeast, $"camp_{campId}",
                        r.lv, center.x + off.x, center.z + off.y, 190f + r.lv * 36f, 14f + r.lv * 2.8f, r.outfit, r.weap, false);
                }
                if (agent != null) zone.guards.Add(agent);
            }
        }

        private static void BuildPureHumanVisual(Transform parent, GameObject prefab, GameObject[] weapons, int outfitId, int weaponId, Color hairCol, Color eyeCol)
        {
            if (prefab == null) return;
            var outfit = GameCatalog.Outfits[Mathf.Clamp(outfitId, 0, GameCatalog.Outfits.Length - 1)];
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.name = "HumanRigModel";
            model.transform.SetParent(parent, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            model.transform.localScale = Vector3.one * 1.06f;

            HeroWardrobeManager.ApplyHumanMaterials(model, hairCol, eyeCol, outfit.topColor, outfit.bottomColor, outfitId > 0);

            // Wire genuine Mixamo Humanoid Mocap Avatar & persist Avatar asset so Edit & Play Mode BOTH animate cleanly!
            var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HumanoidMocapImporter.ControllerPath);
            Animator mocap = HumanAvatarBuilder.SetupHumanoidMocapAnimator(parent.gameObject, ctrl);
            if (mocap != null && mocap.avatar != null && mocap.avatar.isValid)
            {
                EnsureDirectory("Assets/Generated/Avatars");
                string avPath = $"Assets/Generated/Avatars/{prefab.name}_HumanAvatar.asset";
                var savedAv = AssetDatabase.LoadAssetAtPath<Avatar>(avPath);
                if (savedAv == null)
                {
                    AssetDatabase.CreateAsset(mocap.avatar, avPath);
                    savedAv = mocap.avatar;
                }
                else
                {
                    Object.DestroyImmediate(mocap.avatar);
                }
                mocap.avatar = savedAv;
                // Sample & bake clean relaxed Idle mocap frame right in Edit Mode so characters NEVER stand in T-Pose!
                MasterModelLibrary.BakeEditModeIdlePose(mocap, 0.2f);
            }

            Transform rHand = HeroWardrobeManager.FindRightHandBone(model.transform);
            if (mocap == null)
            {
                rHand = ProceduralAnimeRigDriver.ApplyNaturalHeroStance(model, true);
            }
            HeroWardrobeManager.AttachWeaponStatic(rHand, weapons, weaponId);
        }

        private static void SpawnHumanGuardNPC(Transform parent, Terrain terrain, GameObject prefab, GameObject[] weapons, string npcName, int outfitId, int weaponId, float x, float z, float yaw)
        {
            float y = terrain.SampleHeight(new Vector3(x, 0f, z));
            var go = new GameObject($"Guard_{npcName}");
            go.transform.SetParent(parent);
            go.transform.position = new Vector3(x, y, z);
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            var visRoot = new GameObject("Hero_Visual_Root");
            visRoot.transform.SetParent(go.transform, false);
            if (prefab != null)
            {
                BuildPureHumanVisual(visRoot.transform, prefab, weapons, outfitId, weaponId,
                    new Color(0.15f, 0.14f, 0.16f), new Color(0.24f, 0.30f, 0.38f));
            }
            else
            {
                var (assetPath, targetH) = MasterModelLibrary.SelectBanditOrGuardSpec(go.transform.position, true, false, npcName.GetHashCode() + outfitId);
                MasterModelLibrary.SpawnRiggedMonsterVisual(visRoot.transform, assetPath, targetH, npcName.GetHashCode());
            }
            go.AddComponent<ProceduralAnimeRigDriver>();
            var cap = go.AddComponent<CapsuleCollider>();
            cap.center = new Vector3(0f, 0.88f, 0f);
            cap.radius = 0.36f;
            cap.height = 1.78f;
        }

        internal static AAAEnemyAgent SpawnHumanEnemy(Transform parent, Terrain terrain, GameObject prefab, GameObject[] weapons, string botName, BotRole role, string faction, int lv, float x, float z, float hp, float dmg, int outfitId, int weaponId, bool red)
        {
            Vector3 pos = FindSafeDryLand(terrain, x, z);
            var go = new GameObject($"HumanBot_{botName}");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            var visRoot = new GameObject("Hero_Visual_Root");
            visRoot.transform.SetParent(go.transform, false);
            var (assetPath, targetH) = MasterModelLibrary.SelectBanditOrGuardSpec(pos, false, red, botName.GetHashCode() ^ outfitId);
            var spawned = MasterModelLibrary.SpawnRiggedMonsterVisual(visRoot.transform, assetPath, targetH, botName.GetHashCode());
            if (spawned == null && prefab != null)
            {
                BuildPureHumanVisual(visRoot.transform, prefab, weapons, outfitId, weaponId,
                    red ? new Color(0.22f, 0.10f, 0.12f) : new Color(0.16f, 0.14f, 0.13f),
                    red ? new Color(0.85f, 0.20f, 0.20f) : new Color(0.26f, 0.24f, 0.22f));
            }
            go.AddComponent<ProceduralAnimeRigDriver>();

            var agent = go.AddComponent<AAAEnemyAgent>();
            agent.agentName = botName;
            agent.role = role;
            agent.race = RaceId.Human;
            agent.faction = faction;
            agent.level = lv;
            agent.maxHp = hp;
            agent.hp = hp;
            agent.damage = dmg;
            agent.isRedName = red;
            agent.moveSpeed = red ? 6.6f : 5.4f;
            agent.EnsureCanonicalAttribute();
            var enemyCap = go.AddComponent<CapsuleCollider>();
            enemyCap.center = new Vector3(0f, 0.90f, 0f);
            enemyCap.radius = 0.38f;
            enemyCap.height = 1.80f;
            return agent;
        }

        private static AAAEnemyAgent SpawnWolfBeast(Transform parent, Terrain terrain, GameObject unusedBeastPrefab, string botName, BotRole role, RaceId race, string faction, int lv, float x, float z, float hp, float dmg, float scale, Color furTint)
        {
            Vector3 pos = FindSafeDryLand(terrain, x, z);
            var go = new GameObject($"Monster_{botName}");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            var (assetPath, targetHeight) = MasterModelLibrary.SelectBeastOrMonsterSpec(pos, role, botName);
            int poseHash = botName.GetHashCode() ^ Mathf.RoundToInt(x * 13f);
            MasterModelLibrary.SpawnRiggedMonsterVisual(go.transform, assetPath, targetHeight, poseHash);
            go.AddComponent<ProceduralAnimeRigDriver>();

            var agent = go.AddComponent<AAAEnemyAgent>();
            agent.agentName = botName;
            agent.role = role;
            agent.race = race;
            agent.faction = faction;
            agent.level = lv;
            agent.maxHp = hp;
            agent.hp = hp;
            agent.damage = dmg;
            agent.moveSpeed = role == BotRole.WorldBoss ? 4.8f : 6.2f;
            agent.EnsureCanonicalAttribute();
            float capH = Mathf.Clamp(targetHeight, 1.35f, 3.80f);
            float capR = Mathf.Clamp(targetHeight * 0.28f, 0.42f, 1.15f);
            var monsterCap = go.AddComponent<CapsuleCollider>();
            monsterCap.radius = capR;
            monsterCap.height = capH;
            monsterCap.center = new Vector3(0f, capH * 0.50f, 0f);

            if (role == BotRole.WorldBoss)
            {
                // Sovereign Boss Ground Rune Aura Ring aligned to terrain slope normal (zero hillside clipping!)
                var auraMat = GetOrCreateBossAuraMat(furTint);
                if (auraMat != null)
                {
                    Vector3 upN = Vector3.up;
                    if (terrain != null && terrain.terrainData != null)
                    {
                        Vector3 lp = pos - terrain.transform.position;
                        float nx = Mathf.Clamp01(lp.x / terrain.terrainData.size.x);
                        float nz = Mathf.Clamp01(lp.z / terrain.terrainData.size.z);
                        upN = terrain.terrainData.GetInterpolatedNormal(nx, nz);
                    }
                    var ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    ring.name = "Boss_SovereignAuraRing";
                    Object.DestroyImmediate(ring.GetComponent<Collider>());
                    ring.transform.SetParent(go.transform, false);
                    ring.transform.position = pos + upN * 0.18f;
                    ring.transform.rotation = Quaternion.FromToRotation(Vector3.up, upN) * Quaternion.Euler(90f, 0f, 0f);
                    ring.transform.localScale = new Vector3(3.8f, 3.8f, 1f);
                    var rr = ring.GetComponent<Renderer>();
                    rr.sharedMaterial = auraMat;
                    rr.shadowCastingMode = ShadowCastingMode.Off;
                    rr.receiveShadows = false;
                }
                AddSoftParticles(go.transform, new Vector3(0f, 1.6f, 0f), furTint * 1.4f, 1.45f, 14f);
            }
            return agent;
        }

        private static Material GetOrCreateBossAuraMat(Color tint)
        {
            string key = ColorUtility.ToHtmlStringRGB(tint);
            string p = $"Assets/Generated/PBRMats/BossAura_{key}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            Shader sh = Shader.Find("ZhongshengAAA/DangerTelegraphDecal") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) return null;
            if (m == null)
            {
                if (!Directory.Exists("Assets/Generated/PBRMats")) Directory.CreateDirectory("Assets/Generated/PBRMats");
                m = new Material(sh) { enableInstancing = true };
                AssetDatabase.CreateAsset(m, p);
            }
            else if (m.shader != sh)
            {
                m.shader = sh;
            }
            if (m.HasProperty("_MainColor")) m.SetColor("_MainColor", new Color(tint.r, tint.g, tint.b, 0.28f));
            if (m.HasProperty("_RingColor")) m.SetColor("_RingColor", new Color(tint.r * 1.65f, tint.g * 1.65f, tint.b * 1.65f, 0.92f));
            if (m.HasProperty("_Progress")) m.SetFloat("_Progress", 0.84f);
            if (m.HasProperty("_Pulse")) m.SetFloat("_Pulse", 0.72f);
            EditorUtility.SetDirty(m);
            return m;
        }

        // =================== COLLIDER & LOD FACTORY HELPERS ===================
        internal static GameObject PlaceBOTWTree(Transform parent, Vector3 pos, float yaw, float scale, Material canopyMat)
        {
            return MasterModelLibrary.PlaceRealBiomeTree(parent, pos, yaw, scale, canopyMat);
        }

        internal static GameObject PlaceBOTWBush(Transform parent, Vector3 pos, float yaw, float scale)
        {
            return MasterModelLibrary.PlaceRealBiomeBush(parent, pos, yaw, scale);
        }

        internal static GameObject PlaceOptimizedBoulder(string fbxPath, Transform parent, Vector3 pos, Quaternion rot, float scale)
        {
            GameObject prefab;
            if (!_cachedBoulderPrefabs.TryGetValue(fbxPath, out prefab))
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                _cachedBoulderPrefabs[fbxPath] = prefab;
            }
            if (prefab == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = pos;
            inst.transform.localRotation = rot;
            inst.transform.localScale = Vector3.one * scale;

            var lod2 = new List<Renderer>();
            var lod3 = new List<Renderer>();
            var toDestroy = new List<GameObject>();
            foreach (Transform ch in inst.transform)
            {
                string n = ch.name.ToLowerInvariant();
                if (n.Contains("lod0") || n.Contains("lod1")) toDestroy.Add(ch.gameObject);
                else if (n.Contains("lod2"))
                {
                    var r = ch.GetComponent<Renderer>();
                    if (r != null) lod2.Add(r);
                    // Static MeshCollider on lightweight LOD2 boulder so players can jump & stand ON rocks!
                    var mf = ch.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        var mc = ch.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                    }
                }
                else if (n.Contains("lod3"))
                {
                    var r = ch.GetComponent<Renderer>();
                    if (r != null) { r.shadowCastingMode = ShadowCastingMode.Off; lod3.Add(r); }
                }
            }
            foreach (var d in toDestroy) Object.DestroyImmediate(d);
            if (scale < 1.35f)
            {
                for (int i = 0; i < lod2.Count; i++) lod2[i].shadowCastingMode = ShadowCastingMode.Off;
            }

            PhotogrammetryAssetPostprocessor.ApplyPhotogrammetryURPMaterials(inst, fbxPath, false);
            if (GameCatalog.GetBiome(inst.transform.position) == BiomeId.CrimsonCaldera)
            {
                Shader lit = Shader.Find("Universal Render Pipeline/Lit");
                if (lit != null)
                {
                    var basaltMat = new Material(lit) { color = new Color(0.28f, 0.22f, 0.20f, 1f) };
                    basaltMat.SetFloat("_Smoothness", 0.14f);
                    foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                        if (r != null) r.sharedMaterial = basaltMat;
                }
            }
            var excl = inst.AddComponent<GrassExclusionZone>();
            excl.radius = 1.65f * scale;

            if (lod2.Count > 0 || lod3.Count > 0)
            {
                var lg = inst.GetComponent<LODGroup>();
                if (lg == null) lg = inst.AddComponent<LODGroup>();
                lg.SetLODs(new[] { new LOD(0.12f, lod2.ToArray()), new LOD(0.02f, lod3.ToArray()) });
                lg.RecalculateBounds();
            }
            return inst;
        }

        private static GameObject PlaceCleanWalkableWoodenPier(string assetPath, Transform parent, Vector3 pos, Quaternion rot, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = pos;
            inst.transform.localRotation = rot;
            inst.transform.localScale = Vector3.one * scale;

            // Remove ALL spare disconnected modular pieces (planks, poles, section_03, section_04, section_05) — keep ONLY intact mossy rope pier!
            var toDestroy = new List<GameObject>();
            var kept = new List<string>();
            foreach (Transform ch in inst.transform)
            {
                string n = ch.name.ToLowerInvariant();
                if (n.Contains("section_03") || n.Contains("section_04") || n.Contains("section_05") || n.Contains("planks") || n.Contains("poles"))
                {
                    toDestroy.Add(ch.gameObject);
                }
                else
                {
                    kept.Add(ch.name);
                }
            }
            foreach (var d in toDestroy) Object.DestroyImmediate(d);

            PhotogrammetryAssetPostprocessor.ApplyPhotogrammetryURPMaterials(inst, assetPath, false);

            // Attach exact walkable MeshColliders to EVERY plank & piling!
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var mc = mf.gameObject.GetComponent<MeshCollider>();
                if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
            }

            // Add gentle shore-entry walkable ramp bridging beach sand onto the wooden planks!
            var ramp = new GameObject("Pier_Shore_WalkRamp");
            ramp.transform.SetParent(inst.transform, false);
            var rbc = ramp.AddComponent<BoxCollider>();
            rbc.center = new Vector3(-0.35f, 0.35f, -2.5f);
            rbc.size = new Vector3(1.65f, 0.25f, 2.4f);
            ramp.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);

            Debug.Log($"[Pier] Kept=[{string.Join(", ", kept)}] | RemovedSpare={toDestroy.Count}");
            return inst;
        }

        internal static GameObject PlacePropWithLOD(string assetPath, Transform parent, Vector3 pos, Quaternion rot, float scale, float cullDist, bool addCollider = true, bool useMeshCollider = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) return null;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = pos;
            inst.transform.localRotation = rot;
            inst.transform.localScale = Vector3.one * scale;
            if (!assetPath.EndsWith(".glb", System.StringComparison.OrdinalIgnoreCase))
            {
                PhotogrammetryAssetPostprocessor.ApplyPhotogrammetryURPMaterials(inst, assetPath, false);
            }

            string lower = assetPath.ToLowerInvariant();
            float exclR = lower.Contains("rock_face") ? 3.8f * scale
                        : lower.Contains("lantern") ? 0.55f * scale
                        : lower.Contains("fire_pit") ? 1.15f * scale
                        : lower.Contains("statue") ? 0.95f * scale
                        : lower.Contains("chest") ? 0.85f * scale
                        : 0f;
            if (exclR > 0.1f)
            {
                var ez = inst.AddComponent<GrassExclusionZone>();
                ez.radius = exclR;
            }

            if (addCollider)
            {
                if (useMeshCollider)
                {
                    bool addedAnyMeshCol = false;
                    foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                        string n = mf.gameObject.name.ToLowerInvariant();
                        if (n.Contains("lod1") || n.Contains("lod2") || n.Contains("lod3")) continue;
                        var mc = mf.gameObject.GetComponent<MeshCollider>();
                        if (mc == null) mc = mf.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                        addedAnyMeshCol = true;
                    }
                    if (!addedAnyMeshCol) AddBoundsBoxCollider(inst);
                }
                else
                {
                    AddBoundsBoxCollider(inst);
                }
            }

            var rends = inst.GetComponentsInChildren<Renderer>(true);
            bool disableShadow = lower.Contains("chest") || lower.Contains("lantern") || lower.Contains("fire_pit") || lower.Contains("cat_statue");
            if (disableShadow)
            {
                for (int i = 0; i < rends.Length; i++) rends[i].shadowCastingMode = ShadowCastingMode.Off;
            }
            if (rends.Length > 0)
            {
                var lg = inst.GetComponent<LODGroup>();
                if (lg == null) lg = inst.AddComponent<LODGroup>();
                float relH = lower.Contains("chest") ? 0.085f : Mathf.Clamp(3.0f / Mathf.Max(20f, cullDist), 0.015f, 0.09f);
                lg.SetLODs(new[] { new LOD(relH, rends) });
                lg.RecalculateBounds();
            }
            return inst;
        }

        internal static void AddBoundsBoxCollider(GameObject go)
        {
            var filters = go.GetComponentsInChildren<MeshFilter>(true);
            bool hasB = false;
            Bounds localB = default;
            for (int f = 0; f < filters.Length; f++)
            {
                var mf = filters[f];
                if (mf == null || mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                Vector3 min = mb.min;
                Vector3 max = mb.max;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 cornerLocalToMesh = new Vector3(
                        (c & 1) != 0 ? max.x : min.x,
                        (c & 2) != 0 ? max.y : min.y,
                        (c & 4) != 0 ? max.z : min.z);
                    Vector3 cornerWorld = mf.transform.TransformPoint(cornerLocalToMesh);
                    Vector3 cornerInGo = go.transform.InverseTransformPoint(cornerWorld);
                    if (!hasB) { localB = new Bounds(cornerInGo, Vector3.zero); hasB = true; }
                    else localB.Encapsulate(cornerInGo);
                }
            }
            if (!hasB)
            {
                var rends = go.GetComponentsInChildren<Renderer>(true);
                if (rends.Length == 0) return;
                Bounds wb = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) wb.Encapsulate(rends[i].bounds);
                localB = new Bounds(go.transform.InverseTransformPoint(wb.center), wb.size);
            }

            var bc = go.GetComponent<BoxCollider>();
            if (bc == null) bc = go.AddComponent<BoxCollider>();
            bc.center = localB.center;
            bc.size = new Vector3(
                Mathf.Max(0.05f, localB.size.x),
                Mathf.Max(0.05f, localB.size.y),
                Mathf.Max(0.05f, localB.size.z));
        }

        internal static void BuildWorldBoundaryWalls()
        {
            var old = GameObject.Find("World_Boundary_Walls");
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject("World_Boundary_Walls");
            void AddWall(string wallName, Vector3 pos, Vector3 size)
            {
                var w = new GameObject(wallName);
                w.transform.SetParent(root.transform, false);
                w.transform.position = pos;
                var bc = w.AddComponent<BoxCollider>();
                bc.size = size;
            }
            AddWall("WorldBoundary_North", new Vector3(0f, 320f, 8050f), new Vector3(16200f, 1020f, 28f));
            AddWall("WorldBoundary_South", new Vector3(0f, 320f, -8050f), new Vector3(16200f, 1020f, 28f));
            AddWall("WorldBoundary_East",  new Vector3(8050f, 320f, 0f), new Vector3(28f, 1020f, 16200f));
            AddWall("WorldBoundary_West",  new Vector3(-8050f, 320f, 0f), new Vector3(28f, 1020f, 16200f));
            AddWall("WorldBoundary_SkyCeiling", new Vector3(0f, 540f, 0f), new Vector3(16200f, 16f, 16200f));
        }

        internal static Vector3 FindSafeDryLand(Terrain terrain, float x, float z)
        {
            float y = terrain.SampleHeight(new Vector3(x, 0f, z));
            if (y >= GameCatalog.WaterLevel + 1.0f) return new Vector3(x, y, z);
            for (float r = 4f; r <= 75f; r += 4f)
            {
                for (int a = 0; a < 12; a++)
                {
                    float ang = a * (Mathf.PI * 2f / 12f);
                    float nx = x + Mathf.Cos(ang) * r;
                    float nz = z + Mathf.Sin(ang) * r;
                    float ny = terrain.SampleHeight(new Vector3(nx, 0f, nz));
                    if (ny >= GameCatalog.WaterLevel + 1.1f) return new Vector3(nx, ny, nz);
                }
            }
            return new Vector3(0f, terrain.SampleHeight(Vector3.zero), 18f);
        }

        private static void SetupDirectorsAndBOTWPostFX(Light sun)
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 54f;
            cam.farClipPlane = 520f;
            cam.depthTextureMode = DepthTextureMode.Depth;
            camGo.AddComponent<AudioListener>();
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.requiresDepthOption = CameraOverrideOption.On;
            urpCam.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var volGo = new GameObject("BOTW_PostProcess_Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = WorldVisualAndPerfUpgrader.RebuildPersistedPostProcessProfile();

            var sys = new GameObject("AAA_World_Directors");
            sys.AddComponent<PerformanceQualityDirector>();
            var atmo = sys.AddComponent<DynamicAtmosphereSystem>();
            atmo.sunLight = sun;
            sys.AddComponent<InteractiveGrassField>();
            sys.AddComponent<CombatVFXSystem>();
            sys.AddComponent<AAAAudioEngine>();
            sys.AddComponent<AAACanvasHUD>();
            sys.AddComponent<AmbientAtmosphereFX>();

            var windGo = new GameObject("World_WindZone");
            var wind = windGo.AddComponent<WindZone>();
            wind.windMain = 0.55f;
            wind.windTurbulence = 0.3f;
        }

        internal static void AddSoftParticles(Transform parent, Vector3 localPos, Color color, float radius, float rate)
        {
            var go = new GameObject("SpiritMotes");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 4.0f;
            main.startSpeed = 0.35f;
            main.startSize = 0.12f;
            main.startColor = color;
            main.maxParticles = 60;
            var em = ps.emission;
            em.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (_sharedMoteParticleMat == null) _sharedMoteParticleMat = EnsureSoftMoteMaterial();
            rend.sharedMaterial = _sharedMoteParticleMat;
        }

        // 放在 FX 而不是 PBRMats：完整重建会把 PBRMats 整个删掉（连 .meta），材质 GUID 随之改变
        private const string SoftMoteFolder = "Assets/Generated/FX";
        public const string SoftMoteMaterialPath = SoftMoteFolder + "/SharedSpiritMotes.mat";
        public const string LegacySoftMoteMaterialPath = "Assets/Generated/PBRMats/SharedSpiritMotes.mat";
        private const string SoftMoteTexturePath = SoftMoteFolder + "/SharedSpiritMotes_SoftDot.asset";

        /// <summary>
        /// 旧位置的微粒材质用 MoveAsset 搬到 FX，GUID 不变，引用它的场景不受影响。
        /// 返回 false 表示旧材质还留在 PBRMats（新旧两处都有，或搬移失败），调用方不能清 PBRMats。
        /// </summary>
        public static bool MoveLegacySoftMoteMaterial()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(LegacySoftMoteMaterialPath) == null) return true;
            if (AssetDatabase.LoadAssetAtPath<Material>(SoftMoteMaterialPath) != null) return false;
            if (!AssetDatabase.IsValidFolder(SoftMoteFolder)) AssetDatabase.CreateFolder("Assets/Generated", "FX");
            string err = AssetDatabase.MoveAsset(LegacySoftMoteMaterialPath, SoftMoteMaterialPath);
            if (string.IsNullOrEmpty(err)) return true;
            Debug.LogWarning("[SpiritMotes] 搬移旧微粒材质失败: " + err);
            return false;
        }

        /// <summary>
        /// 环境微粒材质：原地更新同一个 .mat（GUID 不变，已生成的场景直接受益）。
        /// Particles/Unlit 默认贴图是纯白、默认不透明，不设贴图和透明时每颗微粒都画成实心方块。
        /// </summary>
        public static Material EnsureSoftMoteMaterial()
        {
            if (!MoveLegacySoftMoteMaterial())
            {
                Debug.LogWarning("[SpiritMotes] 新旧位置的微粒材质冲突，本次不改：" + LegacySoftMoteMaterialPath + " / " + SoftMoteMaterialPath);
                return null;
            }
            EnsureDirectory(SoftMoteFolder);   // 与生成器其它资产同样的建目录方式（全新克隆时 Generated 还没导入）
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(SoftMoteTexturePath);
            if (tex == null)
            {
                tex = AmbientAtmosphereFX.BuildSoftRadialDotTexture(64);
                AssetDatabase.CreateAsset(tex, SoftMoteTexturePath);
            }
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SoftMoteMaterialPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, SoftMoteMaterialPath);
            }
            else if (sh != null && mat.shader != sh) mat.shader = sh;

            mat.color = Color.white;
            mat.SetTexture("_BaseMap", tex);
            mat.SetFloat("_Surface", 1f);   // URP 17 粒子着色器按 _Surface 决定是否输出 alpha
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static float SmoothStep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        private static void EnsureDirectory(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }
    }
}
#endif
