#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V14 5x Open-World Regional Signature Architecture & 10 Player-Unlockable Teleport Anchor Builder:
    /// Builds handcrafted, non-filler monumental landmarks for EVERY region (ALL solid & CLIMBABLE!):
    ///  1. 10 Tall Sculpted Teleport Anchor Obelisks (SpiritWaypoint) — floating rotating crystal + sky beacon when unlocked!
    ///  2. Lanxi Lake: 18m Climbable Stone Lighthouse ("蓝溪望湖灯塔") on Lighthouse Island (-82, 265)
    ///  3. Giant Forest: Ranger Tree-Crown Lookout Tower & Elevated Timber Walkways ("苍木巡林哨寨") at (365, 115)
    ///  4. Ancient Ruins: 12-Column Sun Temple Colonnade & Ruined Aqueduct Arches ("赤砂日轮神殿") at (-220, 48)
    ///  5. Snow Peaks: Alpine Fortified Frost-Citadel Gatehouse & Glacier Keep ("霜牙要塞关隘") at (-175, -245)
    ///  6. Emerald Canyon: 58m Sky-Spanning Suspension Bridge & Twin Climbable Canyon Towers ("风鸣悬空古桥与双塔") at (285, -310)
    ///  7. Blossom Valley: 5-Gate Vermilion Torii Avenue & 3-Tiered Pagoda Shrine ("落樱绯云三重阁") at (420, 415)
    ///  8. Obsidian Highlands: 8-Monolith Basalt Meteor Altar & Ruined Obsidian Keep ("黑曜星陨祭坛") at (-410, 405)
    /// All procedural meshes persist in Assets/Generated/TownMeshes/RegionalLandmarkMeshes.asset with outward winding & world UVs!
    /// </summary>
    public static class RegionalLandmarksBuilder
    {
        private const string MeshLibPath = "Assets/Generated/TownMeshes/RegionalLandmarkMeshes.asset";
        private const string MatDir = "Assets/Generated/PBRMats";

        private static Object _meshLibRoot;
        private static Dictionary<string, Mesh> _meshCache;
        private static Mesh _cylinderMesh, _pyramidMesh, _crystalMesh, _obeliskMesh;

        private static Material _stoneLightMat, _stoneSandMat, _stoneSlateMat, _obsidianMat;
        private static Material _timberMat, _darkWoodMat, _vermilionMat, _goldAccentMat;
        private static Material _roofBlueMat, _roofRedMat, _snowCapMat, _amberGlowMat;
        private static Material _anchorStoneMat, _anchorCrystalMat, _anchorBeamMat, _lanternGlowMat, _iceCrystalMat;

        public static void BuildAllRegionalLandmarksAndAnchors(Terrain terrain)
        {
            if (terrain == null) return;
            BeginMeshLibrary();
            PrepareLandmarkMaterials();

            var root = new GameObject("World_V26_Regional_Landmarks_And_Anchors");

            // 1. 28 Iconic Player-Unlockable Teleport Anchors across ALL 16 Regions (only wp_gate unlocked at start!)
            BuildAllTwentyEightTeleportAnchors(terrain, root.transform);

            // 2. Signature Architecture for Inner 7 Regions
            BuildLakeLighthouse(terrain, root.transform, new Vector3(-82f, 0f, 265f));
            BuildForestRangerWatchtowerComplex(terrain, root.transform, new Vector3(365f, 0f, 115f));
            BuildAncientSunTempleRuins(terrain, root.transform, new Vector3(-220f, 0f, 48f));
            BuildSnowPeaksFrostCitadel(terrain, root.transform, new Vector3(-175f, 0f, -245f));
            BuildEmeraldCanyonSuspensionBridgeAndTowers(terrain, root.transform, new Vector3(285f, 0f, -310f));
            BuildBlossomValleyPagodaShrineAndTorii(terrain, root.transform, new Vector3(420f, 0f, 415f));
            BuildObsidianHighlandsMeteorAltar(terrain, root.transform, new Vector3(-410f, 0f, 405f));

            // 3. Monumental Climbable Landmarks for the 4 Mid-Ring Continent Regions
            BuildMirrorSeaGrandSpire(terrain, root.transform, new Vector3(0f, 0f, 1080f));
            BuildDragonspineSkyPavilion(terrain, root.transform, new Vector3(1160f, 0f, 60f));
            BuildGlacierCrownTwinCitadel(terrain, root.transform, new Vector3(-240f, 0f, -1120f));
            BuildAncientColossusSanctum(terrain, root.transform, new Vector3(-1140f, 0f, 80f));

            // 4. Colossal Ultra-Frontier Mega-Landmarks for the 4 V26 Outer Macro-Realms (7260m x 7260m!)
            BuildCelestialSeaSkyObservatory(terrain, root.transform, new Vector3(0f, 0f, 2680f));
            BuildJadeSwordPeaksCitadel(terrain, root.transform, new Vector3(2680f, 0f, 120f));
            BuildAbyssalGlacierSovereignFortress(terrain, root.transform, new Vector3(-280f, 0f, -2660f));
            BuildCrimsonCalderaPyramidCity(terrain, root.transform, new Vector3(-2660f, 0f, 140f));

            AssetDatabase.SaveAssets();
            Debug.Log("🏛 [V26 十六大区域巨型地标与28座传送锚点构建完成] 内圈+中圈+极北42m摘星天阁/东极38m万剑青霄阁/南极36m冰渊王座堡/西极34m焚星金字塔全部就位！");
        }

        // ==================== 1. 28 SCULPTED TALL TELEPORT ANCHORS ====================
        private static void BuildAllTwentyEightTeleportAnchors(Terrain terrain, Transform parent)
        {
            var anchorRoot = new GameObject("Teleport_Anchors_28");
            anchorRoot.transform.SetParent(parent, false);

            var anchors = new (string id, string name, string hint, BiomeId biome, float x, float z)[]
            {
                ("wp_gate",       "柏思科城 · 安全区城门", "柏思科主城大门广场（初始解锁）",       BiomeId.GatePlaza,          11.5f,   12.0f),
                ("wp_lake",       "蓝溪灵湖 · 渡口锚点",   "木栈道湖岸，浅滩游鱼与游泳入口",       BiomeId.LanxiLake,          46.0f,   88.0f),
                ("wp_lighthouse", "蓝溪灵湖 · 灯塔孤岛",   "跨湖游泳登岛，攀登18米望湖石灯塔",     BiomeId.LanxiLake,         -74.0f,  256.0f),
                ("wp_forest",     "苍翠巨林 · 密林前哨",   "东侧巨林边缘，红苹果与向阳蘑菇密布",   BiomeId.GiantForest,       148.0f,  -18.0f),
                ("wp_watchtower", "苍翠巨林 · 巡林高塔",   "高架木桥与巡林瞭望哨寨，极佳滑翔点",   BiomeId.GiantForest,       355.0f,  106.0f),
                ("wp_ruins",      "赤砂古遗迹 · 日轮神殿", "十二石柱古神殿与断桥，盛产铁矿蓝菇",   BiomeId.AncientRuins,     -206.0f,   56.0f),
                ("wp_snow",       "霜雪极峰 · 霜牙关隘",   "高海拔雪山要塞，攀岩挑战与霜牙狼王",   BiomeId.SnowPeaks,        -164.0f, -236.0f),
                ("wp_canyon",     "风鸣大峡谷 · 悬桥东塔", "58米悬空古桥东崖头，疾风草与滑翔环",   BiomeId.EmeraldCanyon,     314.0f, -298.0f),
                ("wp_blossom",    "落樱灵谷 · 绯云神社",   "五重朱红鸟居大道与三重阁樱花果园",     BiomeId.BlossomValley,     413.5f,  386.0f),
                ("wp_obsidian",   "黑曜石荒原 · 星陨祭坛", "八柱黑曜巨石祭坛，古琥珀富矿与烬牙王", BiomeId.ObsidianHighlands,-398.0f,  395.0f),
                // V19 Mid-Ring 8 Anchors:
                ("wp_mirror_spire",  "北境镜海 · 苍穹古塔",   "28m镜海古塔与五座群岛跨海滑翔赛道",   BiomeId.MirrorSea,          12.0f,  1066.0f),
                ("wp_mirror_east",   "北境镜海 · 东松渔岛",   "镜海东松群岛渡口与苍龙狼王领地",       BiomeId.MirrorSea,         372.0f,  1026.0f),
                ("wp_dragonspine_n", "东境龙脊 · 天柱剑阁",   "30m三重金红天柱剑阁，俯瞰金秋山脉",     BiomeId.Dragonspine,      1134.0f,    60.0f),
                ("wp_dragonspine_s", "东境龙脊 · 南麓风车岭", "龙脊南麓高原风车群与金秋林海",         BiomeId.Dragonspine,      1062.0f,  -752.0f),
                ("wp_glacier_w",     "南境冰冠 · 霜原圣殿",   "26m冰冠双塔圣殿与霜帝巨狼雪原",         BiomeId.GlacierCrown,     -226.0f, -1096.0f),
                ("wp_glacier_e",     "南境冰冠 · 东岭寒堡",   "冰冠东侧极寒哨堡与冰川上升气流",       BiomeId.GlacierCrown,      510.0f, -1068.0f),
                ("wp_colossus_s",    "西境焚天 · 远古巨像殿", "24m远古巨像神殿群与赤砂古琥珀矿脉",     BiomeId.SunkenColossus,  -1114.0f,    80.0f),
                ("wp_colossus_n",    "西境焚天 · 熔岩裂谷堡", "西境西北黑曜熔岩要塞与裂谷古桥",       BiomeId.SunkenColossus,  -1066.0f,   824.0f),
                // V26 Ultra-Frontier 10 Mega-Continent Anchors (52.71 km2!):
                ("wp_celestial_spire",  "极北沧溟 · 摘星天阁",   "42m极北沧溟星穹主塔与群岛跨海赛道",     BiomeId.CelestialSea,       16.0f,  2652.0f),
                ("wp_celestial_harbor", "极北沧溟 · 沧溟渡港",   "镜海与极北海峡之间的繁华海港镇",       BiomeId.CelestialSea,       18.0f,  1848.0f),
                ("wp_celestial_west",   "极北沧溟 · 珊瑚灵屿",   "极北西屿海岛渔村与水系灵兽营地",       BiomeId.CelestialSea,     -905.0f,  2405.0f),
                ("wp_jade_citadel",     "忘剑峰 · 寻剑圣殿",     "14.5m青剑灵石碑与东方重檐圣殿",         BiomeId.JadeSwordPeaks,   2648.0f,   120.0f),
                ("wp_jade_ne",          "东极青岚 · 东极樱岚台", "东北极仙林花谷与千刃花王领地",         BiomeId.JadeSwordPeaks,   2405.0f,  2245.0f),
                ("wp_jade_se",          "东极青岚 · 疾风麦浪岭", "东南极高原风车群与青岚山谷驿站",       BiomeId.JadeSwordPeaks,   2405.0f, -2165.0f),
                ("wp_abyss_citadel",    "南极永冻 · 冰渊王座堡", "36m三塔永冻冰渊堡与冰晶圣峡",           BiomeId.AbyssalGlacier,   -256.0f, -2632.0f),
                ("wp_abyss_east",       "南极永冻 · 冰原东哨堡", "南极东麓极寒哨堡与深渊冰川裂缝",       BiomeId.AbyssalGlacier,   1248.0f, -2505.0f),
                ("wp_crimson_pyramid",  "西极赤渊 · 焚星金字塔", "34m五阶赤渊星陨金字塔与熔火圣坛",       BiomeId.CrimsonCaldera,  -2628.0f,   140.0f),
                ("wp_crimson_nw",       "西极赤渊 · 星陨黑曜城", "西北极星陨黑曜要塞与混沌古兽裂谷",     BiomeId.CrimsonCaldera,  -2345.0f,  2225.0f),
                // V37 Outer-Ring 12 Mega-Continent Anchors (±4000m .. ±6800m, 262.44 km2!):
                ("wp_v37_far_north",    "极北沧溟 · 天涯星港",   "16200m极北海域星港锚点，跨海滑翔终点",   BiomeId.CelestialSea,      220.0f,  5350.0f),
                ("wp_v37_nw_forest",    "北境林海 · 古树秘坛",   "西北苍翠巨林深处，参天密林与树冠圣坛",   BiomeId.GiantForest,     -3650.0f,  5080.0f),
                ("wp_v37_ne_sakura",    "东北绯樱 · 落霞神宫",   "东北绯樱高原深处，千株樱林与朱红鸟居",   BiomeId.BlossomValley,    3720.0f,  5120.0f),
                ("wp_v37_far_east",     "东极青岚 · 万剑仙峰",   "东极万剑仙岭高峰，剑气灵脉与滑翔台",     BiomeId.JadeSwordPeaks,   5520.0f,  1620.0f),
                ("wp_v37_se_dragon",    "东境龙脊 · 焚风古堡",   "东南龙脊高原古堡与上升气流峡谷",         BiomeId.Dragonspine,      5380.0f, -2420.0f),
                ("wp_v37_se_canyon",    "东南风鸣 · 翠谷风塔",   "东南风鸣峡谷深处，风翼试炼与古风车",     BiomeId.EmeraldCanyon,    3620.0f, -5180.0f),
                ("wp_v37_far_south",    "南极永冻 · 冰渊圣殿",   "南极永冻冰川中心，冰晶巨阵与御寒烽火",   BiomeId.AbyssalGlacier,   -180.0f, -5320.0f),
                ("wp_v37_sw_peaks",     "西南霜雪 · 寒渊孤塔",   "西南霜雪极峰群岭，极寒试炼与雪松林",     BiomeId.SnowPeaks,       -3720.0f, -5080.0f),
                ("wp_v37_far_west",     "西极赤渊 · 熔岩裂口",   "西极赤渊火山口边缘，炽热喷气口与黑曜石林",BiomeId.CrimsonCaldera,  -5520.0f, -1580.0f),
                ("wp_v37_nw_obsidian",  "西北黑曜 · 陨铁高台",   "西北黑曜高地，星陨玄武石柱与古矿脉",     BiomeId.ObsidianHighlands,-5380.0f,  2320.0f),
                ("wp_v37_mid_ne_lake",  "东境灵湖 · 翠波隐村",   "东北大湖畔隐世渔村与灵草采药台",         BiomeId.LanxiLake,        2820.0f,  2920.0f),
                ("wp_v37_mid_sw_woods", "西南巨林 · 幽谷营地",   "西南古林深谷驿站，密林狩猎与木屋",       BiomeId.GiantForest,     -2820.0f, -2880.0f),
            };

            foreach (var a in anchors)
            {
                float wy = terrain.SampleHeight(new Vector3(a.x, 0f, a.z)) + terrain.transform.position.y;
                if (wy < GameCatalog.WaterLevel + 0.5f) wy = GameCatalog.WaterLevel + 0.6f;

                var go = new GameObject($"Waypoint_{a.id}");
                go.transform.SetParent(anchorRoot.transform, false);
                go.transform.position = new Vector3(a.x, wy, a.z);

                bool desertRuins = a.biome == BiomeId.AncientRuins || a.biome == BiomeId.SunkenColossus || a.biome == BiomeId.CrimsonCaldera;
                string altarModel = desertRuins
                    ? $"{MasterModelLibrary.Tomb}/Podium_Art.glb"
                    : $"{MasterModelLibrary.Crystal}/Crystal_Base.glb";
                MasterModelLibrary.PlaceFittedModel(
                    altarModel, go.transform, Vector3.zero, (a.x + a.z) * 0.25f,
                    1.55f, 2.4f, 0.10f,
                    addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.01f);

                // Grounded carved jade-spirit stone core seated cleanly on stone pedestal
                var crystalRend = AddCustomMesh(go.transform, "AnchorCrystal", _crystalMesh, _anchorCrystalMat, new Vector3(0f, 1.48f, 0f), Quaternion.identity, new Vector3(0.22f, 0.42f, 0.22f), false, false);

                // Delicate Translucent Sky Beacon Veil
                var beamGo = new GameObject("AnchorSkyBeacon");
                beamGo.transform.SetParent(go.transform, false);
                beamGo.transform.localPosition = new Vector3(0f, 2.65f, 0f);
                var beamRend = AddCustomMesh(beamGo.transform, "BeamColumn", _cylinderMesh, _anchorBeamMat, new Vector3(0f, 4.5f, 0f), Quaternion.identity, new Vector3(0.055f, 4.5f, 0.055f), false, false);
                beamRend.shadowCastingMode = ShadowCastingMode.Off;
                beamRend.receiveShadows = false;

                var lGo = new GameObject("AnchorLight");
                lGo.transform.SetParent(go.transform, false);
                lGo.transform.localPosition = new Vector3(0f, 2.45f, 0f);
                var pt = lGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.range = 16f;
                pt.intensity = 2.0f;
                pt.shadows = LightShadows.None;

                var ez = go.AddComponent<GrassExclusionZone>();
                ez.radius = 2.6f;

                var comp = go.AddComponent<SpiritWaypoint>();
                comp.waypointId = a.id;
                comp.waypointName = a.name;
                comp.regionHint = a.hint;
                comp.biome = a.biome;
                comp.crystalRenderer = crystalRend;
                comp.lightBeam = beamGo;
                comp.anchorLight = pt;

                bool initUnlocked = a.id == "wp_gate";
                beamGo.SetActive(initUnlocked);
            }
        }

        private static float LocalY(Terrain terrain, Vector3 baseXZ, float baseY, float dx, float dz)
        {
            float ly = terrain.SampleHeight(new Vector3(baseXZ.x + dx, 0f, baseXZ.z + dz)) + terrain.transform.position.y - baseY;
            return ly;
        }

        // ==================== 2. LANXI LAKE: CC0 LIGHTHOUSE TOWER & SAILING SHIP ====================
        private static void BuildLakeLighthouse(Terrain terrain, Transform parent, Vector3 xz)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var root = new GameObject("Landmark_Lanxi_Lighthouse");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xz.x, y, xz.z);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/PointyTower.glb", root.transform, Vector3.zero, 0f, 22.5f, 7.5f, 0.25f, true, false, true, 0.006f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/House_2.glb", root.transform, new Vector3(5.8f, LocalY(terrain, xz, y, 5.8f, 0f), 0f), -25f, 7.6f, 7.5f, 0.25f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel("Assets/Art/Models/wooden_lantern_01/wooden_lantern_01.fbx", root.transform, new Vector3(-3.8f, LocalY(terrain, xz, y, -3.8f, -3.5f), -3.5f), 20f, 1.35f, 0.78f, 0.03f, true, false, false, 0.012f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Ships}/Sail_ship.glb", root.transform, new Vector3(13.5f, GameCatalog.WaterLevel - y - 0.15f, -10.5f), 38f, 8.2f, 12f, 0f, true, false, true, 0.008f);

            // R19 Cohesive Dark-Roof Harbor House & Market Dock (matches TownHub medieval houses)
            Color harborWarm = new Color(0.76f, 0.72f, 0.68f);
            Color harborProp = new Color(0.68f, 0.64f, 0.58f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/House_4.glb",      root.transform, new Vector3(-9.5f, LocalY(terrain, xz, y, -9.5f, 4.5f), 4.5f), 32f, 7.8f, 9.2f, 0.25f, true, false, true, 0.008f, harborWarm);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Fair}/Booth_Food01.glb", root.transform, new Vector3(-4.5f, LocalY(terrain, xz, y, -4.5f, 7.5f), 7.5f), 12f, 3.8f, 4.2f, 0.12f, true, false, true, 0.008f, harborProp);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Fair}/Fair_Cart.glb",    root.transform, new Vector3( 2.5f, LocalY(terrain, xz, y,  2.5f, 6.8f), 6.8f), -35f, 2.3f, 3.4f, 0.08f, true, false, true, 0.008f, harborProp);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Fair}/SignPost.glb",     root.transform, new Vector3(-2.0f, LocalY(terrain, xz, y, -2.0f, -5.0f), -5.0f), 15f, 2.6f, 1.2f, 0.06f, true, false, true, 0.008f, harborProp);

            var ez = root.AddComponent<GrassExclusionZone>(); ez.radius = 15.0f;
        }

        // ==================== 3. GIANT FOREST: RANGER WATCHTOWER & SKY-WALKWAYS ====================
        private static void BuildForestRangerWatchtowerComplex(Terrain terrain, Transform parent, Vector3 xz)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var root = new GameObject("Landmark_Forest_Ranger_Watchtower");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xz.x, y, xz.z);
            var rends = new List<Renderer>();

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.RTS}/WatchTower_SecondAge_Level3.glb", root.transform, Vector3.zero, 15f, 16.5f, 8.8f, 0.3f, true, false, true, 0.006f);

            // Preserve Elevated Timber Skybridge + V23 GuardrailWalls leading East to Ranger Lodge!
            rends.Add(AddBox(root.transform, "SkyBridgeDeck", new Vector3(8.5f, 4.5f, 0f), new Vector3(11.0f, 0.40f, 2.6f), _timberMat, 2.5f, true));
            foreach (float sz in new[] { -1.22f, 1.22f })
            {
                rends.Add(AddBox(root.transform, $"SkyBridgeRail_{sz}", new Vector3(8.5f, 5.25f, sz), new Vector3(10.8f, 0.16f, 0.14f), _darkWoodMat, 2.0f, true));
                var railWall = new GameObject($"GuardrailWall_SkyBridge_{sz}");
                railWall.transform.SetParent(root.transform, false);
                railWall.transform.localPosition = new Vector3(8.5f, 5.15f, sz);
                var rbc = railWall.AddComponent<BoxCollider>();
                rbc.size = new Vector3(10.8f, 1.15f, 0.20f);
            }

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/House_4.glb", root.transform, new Vector3(15.5f, LocalY(terrain, xz, y, 15.5f, 0f), 0f), -90f, 8.6f, 8.8f, 0.3f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Gazebo.glb",  root.transform, new Vector3(-7.2f, LocalY(terrain, xz, y, -7.2f, 4.5f), 4.5f), 40f, 5.2f, 5.5f, 0.2f, true, false, true, 0.01f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Bonfire_Lit.glb", root.transform, new Vector3(-4.5f, LocalY(terrain, xz, y, -4.5f, -5.5f), -5.5f), 0f, 0.9f, 1.8f, 0.05f, false, false, false, 0.015f);

            var ez = root.AddComponent<GrassExclusionZone>(); ez.radius = 12f;
            AttachLandmarkLOD(root, rends, 0.008f);
        }

        // ==================== 4. ANCIENT RUINS: TOMB TEMPLE ARCHES, COLUMNS & OBELISKS ====================
        private static void BuildAncientSunTempleRuins(Terrain terrain, Transform parent, Vector3 xz)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var root = new GameObject("Landmark_Ancient_Sun_Temple");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xz.x, y, xz.z);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/TempleArch01_Art.glb", root.transform, new Vector3(0f, 0f, 4f), 0f, 15.0f, 18.0f, 0.3f, true, false, true, 0.005f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/Podium_Art.glb",       root.transform, new Vector3(0f, 0f, 0f), 0f, 3.2f, 6.5f, 0.2f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/GodRa_Art.glb",        root.transform, new Vector3(0f, 0f, -7.5f), 0f, 9.5f, 5.5f, 0.2f, true, false, true, 0.006f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/Column_Art.glb",       root.transform, new Vector3(0f, 2.2f, 0f), 0f, 9.2f, 3.4f, 0.2f, true, false, true, 0.006f, new Color(0.76f, 0.68f, 0.58f));

            for (int i = 0; i < 8; i++)
            {
                float rad = i * (Mathf.PI * 2f / 8f);
                float cx = Mathf.Cos(rad) * 10.5f, cz = Mathf.Sin(rad) * 10.5f;
                float ly = LocalY(terrain, xz, y, cx, cz);
                string colPath = (i % 3 == 0) ? $"{MasterModelLibrary.Dungeon}/Column_Broken.glb" : $"{MasterModelLibrary.Tomb}/Column_Art.glb";
                MasterModelLibrary.PlaceFittedModel(colPath, root.transform, new Vector3(cx, ly, cz), i * 45f, i % 3 == 0 ? 5.8f : 9.2f, 3.2f, 0.25f, true, false, true, 0.008f);
            }
            for (int a = 0; a < 3; a++)
            {
                float dx = -19f - a * 10f;
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/TempleArch02_Art.glb", root.transform, new Vector3(dx, LocalY(terrain, xz, y, dx, -8f), -8f), 90f, 11.5f, 12.0f, 0.35f, true, false, true, 0.006f);
            }

            var ez = root.AddComponent<GrassExclusionZone>(); ez.radius = 16f;
        }

        // ==================== 5. SNOW PEAKS: ALPINE FROST-CITADEL ====================
        private static void BuildSnowPeaksFrostCitadel(Terrain terrain, Transform parent, Vector3 xz)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var root = new GameObject("Landmark_SnowPeaks_Frost_Citadel");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xz.x, y, xz.z);

            foreach (float sx in new[] { -8.5f, 8.5f })
            {
                float ly = LocalY(terrain, xz, y, sx, 0f);
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/LargeTower.glb", root.transform, new Vector3(sx, ly, 0f), sx < 0 ? 15f : -15f, 17.5f, 6.8f, 0.35f, true, false, true, 0.006f);
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/FireTorch01_Art.glb", root.transform, new Vector3(sx * 0.56f, LocalY(terrain, xz, y, sx * 0.56f, 4.2f), 4.2f), 0f, 3.0f, 1.5f, 0.1f, true, false, false, 0.012f);
            }
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.RTS}/WallTowers_Door_SecondAge.glb", root.transform, Vector3.zero, 0f, 11.5f, 13.5f, 0.3f, true, false, true, 0.006f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.RTS}/TownCenter_SecondAge_Level3.glb", root.transform, new Vector3(0f, LocalY(terrain, xz, y, 0f, -13.5f), -13.5f), 0f, 14.5f, 16.5f, 0.35f, true, false, true, 0.005f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_ClusterSurrounded.glb", root.transform, new Vector3(0f, LocalY(terrain, xz, y, 0f, 7.5f), 7.5f), 30f, 5.2f, 4.5f, 0.2f, true, true, true, 0.01f);

            var ez = root.AddComponent<GrassExclusionZone>(); ez.radius = 18f;
        }

        // ==================== 6. EMERALD CANYON: 58M SUSPENSION BRIDGE & TWIN CLIMB TOWERS ====================
        private static void BuildEmeraldCanyonSuspensionBridgeAndTowers(Terrain terrain, Transform parent, Vector3 centerXZ)
        {
            // West Cliff Mesa at (256, -310), East Cliff Mesa at (314, -310) -> 58m dramatic canyon span at Y = ~42m!
            float wyW = terrain.SampleHeight(new Vector3(centerXZ.x - 29f, 0f, centerXZ.z)) + terrain.transform.position.y;
            float wyE = terrain.SampleHeight(new Vector3(centerXZ.x + 29f, 0f, centerXZ.z)) + terrain.transform.position.y;
            float deckY = Mathf.Max(wyW, wyE) + 0.4f;

            var root = new GameObject("Landmark_EmeraldCanyon_SkyBridge");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(centerXZ.x, deckY, centerXZ.z);
            var rends = new List<Renderer>();

            // 1. Walkable 62m Timber & Stone Suspension Bridge Deck spanning the 28m-deep Wind Canyon!
            rends.Add(AddBox(root.transform, "BridgeMainDeck", new Vector3(0f, 0f, 0f), new Vector3(62.0f, 0.65f, 4.8f), _timberMat, 3.2f, true));
            // Side Timber Guardrails & Suspension Cable Posts
            for (int p = -6; p <= 6; p++)
            {
                float px = p * 4.6f;
                foreach (float sz in new[] { -2.2f, 2.2f })
                {
                    rends.Add(AddBox(root.transform, $"BridgePost_{p}_{sz}", new Vector3(px, 1.1f, sz), new Vector3(0.32f, 2.1f, 0.32f), _darkWoodMat, 1.5f, true));
                }
            }
            foreach (float sz in new[] { -2.2f, 2.2f })
            {
                rends.Add(AddBox(root.transform, $"RailBeam_{sz}", new Vector3(0f, 1.45f, sz), new Vector3(61.5f, 0.22f, 0.24f), _darkWoodMat, 3.0f, true));
                var guardWall = new GameObject(sz < 0f ? "GuardrailWall_South" : "GuardrailWall_North");
                guardWall.transform.SetParent(root.transform, false);
                guardWall.transform.localPosition = new Vector3(0f, 0.78f, sz);
                var gbc = guardWall.AddComponent<BoxCollider>();
                gbc.size = new Vector3(61.5f, 1.45f, 0.24f);
                // Sweeping Suspension Cables dipping gracefully from Twin Cliff Pylons!
                rends.Add(AddBox(root.transform, $"CableW_{sz}", new Vector3(-14.5f, 5.2f, sz), new Vector3(30.0f, 0.24f, 0.24f), _anchorStoneMat, 3.0f, false, Quaternion.Euler(0f, 0f, -14f)));
                rends.Add(AddBox(root.transform, $"CableE_{sz}", new Vector3( 14.5f, 5.2f, sz), new Vector3(30.0f, 0.24f, 0.24f), _anchorStoneMat, 3.0f, false, Quaternion.Euler(0f, 0f,  14f)));
            }

            // Seamless Bridgehead Approach Ramps if terrain lip height differs from deck height!
            foreach (float side in new[] { -1f, 1f })
            {
                float edgeX = side * 31.0f;
                float outerX = side * 35.0f;
                float terrY = terrain.SampleHeight(new Vector3(centerXZ.x + outerX, 0f, centerXZ.z)) + terrain.transform.position.y;
                float deltaY = (deckY + 0.30f) - terrY;
                if (Mathf.Abs(deltaY) > 0.35f)
                {
                    var ramp = new GameObject(side < 0f ? "BridgeApproachRamp_W" : "BridgeApproachRamp_E");
                    ramp.transform.SetParent(root.transform, false);
                    ramp.transform.localPosition = new Vector3((edgeX + outerX) * 0.5f, -deltaY * 0.5f + 0.12f, 0f);
                    float run = Mathf.Abs(outerX - edgeX);
                    float ang = Mathf.Atan2(deltaY, run) * Mathf.Rad2Deg * (side < 0f ? 1f : -1f);
                    ramp.transform.localRotation = Quaternion.Euler(0f, 0f, ang);
                    var rbc = ramp.AddComponent<BoxCollider>();
                    rbc.size = new Vector3(Mathf.Sqrt(run * run + deltaY * deltaY) + 0.5f, 0.32f, 4.8f);
                }
            }

            // 2. Twin Deep Masonry Bridge Support Piers rising straight up from the Canyon Floor (buried deeply into canyon rock!)
            foreach (float px in new[] { -15f, 15f })
            {
                float floorY = terrain.SampleHeight(new Vector3(centerXZ.x + px, 0f, centerXZ.z)) + terrain.transform.position.y;
                float pierH = Mathf.Max(14f, (deckY - floorY) + 12.0f);
                rends.Add(AddBox(root.transform, $"CanyonPier_{px}", new Vector3(px, -pierH * 0.5f, 0f), new Vector3(3.6f, pierH, 5.4f), _stoneSandMat, 3.5f, true));
            }

            // 3. Twin 14.5m CC0 Brick Towers anchoring the West & East Bridgeheads!
            foreach (float bx in new[] { -31.5f, 31.5f })
            {
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/LargeSquareTowerBricks.glb", root.transform, new Vector3(bx, -2.5f, -3.8f), 0f, 14.5f, 5.2f, 0f, true, false, true, 0.006f);
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/LargeSquareTowerBricks.glb", root.transform, new Vector3(bx, -2.5f,  3.8f), 180f, 14.5f, 5.2f, 0f, true, false, true, 0.006f);
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/Banner.glb", root.transform, new Vector3(bx, 6.2f, 0f), bx < 0 ? 90f : -90f, 3.4f, 1.6f, 0f, false, false, false, 0.015f);
            }

            AttachLandmarkLOD(root, rends, 0.005f);
        }

        // ==================== 7. BLOSSOM VALLEY: EASTERN PORTALS, DRAGON & TEMPLE SHRINE ====================
        private static void BuildBlossomValleyPagodaShrineAndTorii(Terrain terrain, Transform parent, Vector3 xz)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var root = new GameObject("Landmark_BlossomValley_Pagoda_Shrine");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xz.x, y, xz.z);

            for (int t = 0; t < 4; t++)
            {
                float tz = -24f + t * 5.8f;
                float gy = LocalY(terrain, xz, y, 0f, tz);
                MasterModelLibrary.BuildCleanVermilionTorii(root.transform, new Vector3(0f, gy, tz), 0f, 6.2f, 5.8f);
                MasterModelLibrary.BuildCleanStoneLantern(root.transform, new Vector3(t % 2 == 0 ? -3.4f : 3.4f, gy, tz), 0f, 2.35f);
            }

            MasterModelLibrary.BuildCleanEasternShrinePavilion(root.transform, new Vector3(0f, 0f, 6.2f), 0f, 1.15f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Eastern}/BellStructure.glb", root.transform, new Vector3(-8.2f, LocalY(terrain, xz, y, -8.2f, -3.5f), -3.5f), 25f, 7.2f, 5.2f, 0.2f, true, false, true, 0.008f);
            MasterModelLibrary.BuildCleanVermilionTorii(root.transform, new Vector3(8.2f, LocalY(terrain, xz, y, 8.2f, -3.5f), -3.5f), -25f, 5.8f, 5.2f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Eastern}/Drum.glb",          root.transform, new Vector3(4.5f, 0f, -2.5f), -18f, 2.2f, 2.2f, 0.08f, true, false, false, 0.015f);

            // R19 Serene Blossom Shrine Courtyard (removed floating yellow Dragon, kept muted tea-booth & cart)
            Color shrineWarm = new Color(0.72f, 0.68f, 0.62f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Fair}/Booth_Food02.glb",   root.transform, new Vector3( 11.5f, LocalY(terrain, xz, y,  11.5f, -9.5f), -9.5f), -35f, 3.8f, 4.2f, 0.12f, true, false, true, 0.008f, shrineWarm);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Fair}/Fair_Cart.glb",      root.transform, new Vector3(-11.5f, LocalY(terrain, xz, y, -11.5f, -10.5f), -10.5f), 28f, 2.3f, 3.4f, 0.08f, true, false, true, 0.008f, shrineWarm);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Fair}/Fair_Lamp.glb",      root.transform, new Vector3(  8.8f, LocalY(terrain, xz, y,   8.8f, -11.5f), -11.5f), 0f, 3.2f, 1.0f, 0.06f, false, false, false, 0.012f);

            var ez = root.AddComponent<GrassExclusionZone>(); ez.radius = 16f;
        }

        // ==================== 8. OBSIDIAN HIGHLANDS: CRYSTAL ARCH, OBELISKS & METEOR ALTAR ====================
        private static void BuildObsidianHighlandsMeteorAltar(Terrain terrain, Transform parent, Vector3 xz)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var root = new GameObject("Landmark_Obsidian_Meteor_Altar");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xz.x, y, xz.z);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_ClusterSurrounded.glb", root.transform, Vector3.zero, 20f, 11.5f, 8.5f, 0.35f, true, true, true, 0.005f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Arc.glb", root.transform, new Vector3(0f, 0f, -8.5f), 0f, 11.0f, 14.0f, 0.35f, true, false, true, 0.006f);

            for (int m = 0; m < 6; m++)
            {
                float ang = m * 60f;
                float rad = ang * Mathf.Deg2Rad;
                float mx = Mathf.Cos(rad) * 11.2f, mz = Mathf.Sin(rad) * 11.2f;
                float ly = LocalY(terrain, xz, y, mx, mz);
                string mPath = $"{MasterModelLibrary.Crystal}/Crystal_Cluster.glb";
                MasterModelLibrary.PlaceFittedModel(mPath, root.transform, new Vector3(mx, ly, mz), -ang + 90f, (m % 2 == 0) ? 10.2f : 7.8f, 4.5f, 0.25f, true, true, true, 0.008f, new Color(0.95f, 0.48f, 0.24f));
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/FireTorch01_Art.glb", root.transform, new Vector3(mx * 0.68f, LocalY(terrain, xz, y, mx * 0.68f, mz * 0.68f), mz * 0.68f), 0f, 3.2f, 1.5f, 0.1f, true, false, false, 0.012f);
            }

            var lGo = new GameObject("MeteorCoreLight");
            lGo.transform.SetParent(root.transform, false);
            lGo.transform.localPosition = new Vector3(0f, 6.2f, 0f);
            var pt = lGo.AddComponent<Light>();
            pt.type = LightType.Point; pt.color = new Color(1.0f, 0.55f, 0.14f); pt.range = 26f; pt.intensity = 3.8f; pt.shadows = LightShadows.None;

            var ez = root.AddComponent<GrassExclusionZone>(); ez.radius = 18f;
        }

        // ==================== 9. OUTER NORTH MIRROR SEA: 26M GRAND SEA SPIRE & HARBOR VILLAGE ====================
        private static void BuildMirrorSeaGrandSpire(Terrain terrain, Transform parent, Vector3 xz)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var root = new GameObject("Landmark_Outer_MirrorSea_GrandSpire");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xz.x, y, xz.z);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/PointyTower.glb", root.transform, Vector3.zero, 0f, 26.5f, 8.8f, 0.35f, true, false, true, 0.004f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.RTS}/Wonder_SecondAge_Level3.glb", root.transform, new Vector3(0f, LocalY(terrain, xz, y, 0f, 10.5f), 10.5f), 0f, 14.5f, 16.5f, 0.35f, true, false, true, 0.004f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.RTS}/Dock_FirstAge.glb", root.transform, new Vector3(0f, GameCatalog.WaterLevel - y - 0.1f, -15.5f), 0f, 4.8f, 14.0f, 0f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Ships}/Viking_boat.glb", root.transform, new Vector3(-9.5f, GameCatalog.WaterLevel - y - 0.1f, -21f), 45f, 6.2f, 12.0f, 0f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Ships}/Sail_ship.glb", root.transform, new Vector3(11.5f, GameCatalog.WaterLevel - y - 0.1f, -23f), -30f, 9.0f, 14.0f, 0f, true, false, true, 0.008f);

            var cottages = new (string path, Vector3 p, float yaw)[]
            {
                ($"{MasterModelLibrary.Village}/House_1.glb", new Vector3(-15.5f, 0f,  6.5f),  28f),
                ($"{MasterModelLibrary.Village}/Inn.glb",     new Vector3( 16.5f, 0f,  7.5f), -34f),
                ($"{MasterModelLibrary.Village}/House_3.glb", new Vector3(-13.8f, 0f,-12.5f),  55f),
            };
            foreach (var c in cottages)
            {
                float ly = LocalY(terrain, xz, y, c.p.x, c.p.z);
                MasterModelLibrary.PlaceFittedModel(c.path, root.transform, new Vector3(c.p.x, ly, c.p.z), c.yaw, 8.2f, 9.5f, 0.25f, true, false, true, 0.006f);
            }
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_Cluster.glb", root.transform, new Vector3(11.5f, LocalY(terrain, xz, y, 11.5f, -9.5f), -9.5f), 42f, 5.2f, 4.5f, 0.2f, true, true, true, 0.01f);

            root.AddComponent<GrassExclusionZone>().radius = 12f;
        }

        // ==================== 10. OUTER EAST DRAGONSPINE: EASTERN SANCTUARY PAVILION ====================
        private static void BuildDragonspineSkyPavilion(Terrain terrain, Transform parent, Vector3 xz)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var root = new GameObject("Landmark_Outer_Dragonspine_SkyPavilion");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xz.x, y, xz.z);

            MasterModelLibrary.BuildCleanEasternShrinePavilion(root.transform, Vector3.zero, 0f, 1.45f);
            MasterModelLibrary.BuildCleanVermilionTorii(root.transform, new Vector3(-18.5f, LocalY(terrain, xz, y, -18.5f, -18.5f), -18.5f), 45f, 8.6f, 8.8f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Eastern}/BellStructure.glb", root.transform, new Vector3(-16.5f, LocalY(terrain, xz, y, -16.5f, 17.5f), 17.5f), 20f, 8.2f, 6.0f, 0.25f, true, false, true, 0.006f);
            MasterModelLibrary.BuildCleanVermilionTorii(root.transform, new Vector3(17.5f, LocalY(terrain, xz, y, 17.5f, -16.5f), -16.5f), -20f, 7.6f, 7.6f);

            foreach (var lp in new[] { new Vector3(-14f, 0f, 0f), new Vector3(14f, 0f, 0f), new Vector3(0f, 0f, -14f), new Vector3(0f, 0f, 14f) })
            {
                MasterModelLibrary.BuildCleanStoneLantern(root.transform, new Vector3(lp.x, LocalY(terrain, xz, y, lp.x, lp.z), lp.z), 0f, 2.6f);
            }

            root.AddComponent<GrassExclusionZone>().radius = 18f;
        }

        // ==================== 11. OUTER SOUTH GLACIER CROWN: 24M TWIN CITADEL & GLACIAL CRYSTALS ====================
        private static void BuildGlacierCrownTwinCitadel(Terrain terrain, Transform parent, Vector3 xz)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var root = new GameObject("Landmark_Outer_Glacier_TwinCitadel");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xz.x, y, xz.z);

            foreach (float sx in new[] { -11.5f, 11.5f })
            {
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/LargeTower.glb", root.transform, new Vector3(sx, LocalY(terrain, xz, y, sx, 0f), 0f), 0f, 22.5f, 8.8f, 0.4f, true, false, true, 0.004f);
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/Banner.glb", root.transform, new Vector3(sx, 7.5f, 4.2f), 0f, 3.8f, 2.0f, 0f, false, false, false, 0.01f);
            }
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.RTS}/WallTowers_Door_SecondAge.glb", root.transform, Vector3.zero, 0f, 12.5f, 16.5f, 0.35f, true, false, true, 0.004f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_ClusterSurrounded.glb", root.transform, new Vector3(0f, LocalY(terrain, xz, y, 0f, 6.0f), 6.0f), 0f, 7.2f, 6.2f, 0.25f, true, true, true, 0.006f);

            foreach (float side in new[] { -1f, 1f })
            {
                float ox = side * 26.5f;
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/LargeSquareTowerBricks.glb", root.transform, new Vector3(ox, LocalY(terrain, xz, y, ox, 2.5f), 2.5f), 0f, 17.0f, 7.0f, 0.35f, true, false, true, 0.004f);
            }
            for (int ic = 0; ic < 6; ic++)
            {
                float ang = ic * (Mathf.PI * 2f / 6f);
                float cx = Mathf.Cos(ang) * 22.0f, cz = Mathf.Sin(ang) * 14.0f;
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_Cluster.glb", root.transform, new Vector3(cx, LocalY(terrain, xz, y, cx, cz), cz), ic * 55f, 6.8f + (ic % 2) * 2.2f, 5.2f, 0.3f, true, true, true, 0.008f);
            }
            foreach (float bx in new[] { -9.2f, 9.2f })
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/FireTorch01_Art.glb", root.transform, new Vector3(bx, LocalY(terrain, xz, y, bx, 12.5f), 12.5f), 0f, 3.2f, 1.5f, 0.1f, true, false, false, 0.012f);

            root.AddComponent<GrassExclusionZone>().radius = 20f;
        }

        // ==================== 12. OUTER WEST SUNKEN COLOSSUS: COLOSSUS TEMPLE CITY ====================
        private static void BuildAncientColossusSanctum(Terrain terrain, Transform parent, Vector3 xz)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var root = new GameObject("Landmark_Outer_Colossus_Sanctum");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xz.x, y, xz.z);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/TempleArch01_Art.glb", root.transform, new Vector3(0f, 0f, 2f), 0f, 20.0f, 26.0f, 0.4f, true, false, true, 0.003f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/GodAnubis_Art.glb",   root.transform, new Vector3(0f, 0f, -8.5f), 0f, 19.5f, 10.0f, 0.35f, true, false, true, 0.003f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/GodRa_Art.glb",       root.transform, new Vector3(-9.8f, LocalY(terrain, xz, y, -9.8f, 3.5f), 3.5f), 24f, 15.5f, 8.5f, 0.35f, true, false, true, 0.004f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/GodRa_Art.glb",       root.transform, new Vector3( 9.8f, LocalY(terrain, xz, y,  9.8f, 3.5f), 3.5f),-24f, 15.5f, 8.5f, 0.35f, true, false, true, 0.004f);

            for (int ob = 0; ob < 4; ob++)
            {
                float ox = (ob % 2 == 0 ? -18.5f : 18.5f), oz = (ob < 2 ? -6f : 13f);
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/Column_Art.glb", root.transform, new Vector3(ox, LocalY(terrain, xz, y, ox, oz), oz), ob * 45f, 10.5f, 3.6f, 0.3f, true, false, true, 0.006f, new Color(0.72f, 0.66f, 0.58f));
            }
            for (int p = 0; p < 6; p++)
            {
                float px = (p % 2 == 0) ? -7.2f : 7.2f, pz = 9.5f + (p / 2) * 6.5f;
                string cp = (p % 2 == 0) ? $"{MasterModelLibrary.Dungeon}/Column_Broken.glb" : $"{MasterModelLibrary.Dungeon}/Column_Broken2.glb";
                MasterModelLibrary.PlaceFittedModel(cp, root.transform, new Vector3(px, LocalY(terrain, xz, y, px, pz), pz), p * 50f, 6.2f, 3.2f, 0.25f, true, false, true, 0.008f);
            }
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Survival}/Tent.glb", root.transform, new Vector3(18.5f, LocalY(terrain, xz, y, 18.5f, -15.5f), -15.5f), -35f, 3.8f, 6.5f, 0.2f, true, false, true, 0.01f);

            root.AddComponent<GrassExclusionZone>().radius = 20f;
        }

        // ==================== 13. V26 FAR NORTH CELESTIAL SEA: SKY OBSERVATORY CITADEL ====================
        private static void BuildCelestialSeaSkyObservatory(Terrain terrain, Transform parent, Vector3 xz)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var root = new GameObject("Landmark_V26_Celestial_Observatory");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xz.x, y, xz.z);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/PointyTower.glb", root.transform, Vector3.zero, 0f, 34.0f, 12.0f, 0.4f, true, false, true, 0.003f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.RTS}/Wonder_FirstAge_Level3.glb", root.transform, new Vector3(0f, LocalY(terrain, xz, y, 0f, 12.0f), 12.0f), 0f, 16.5f, 18.0f, 0.35f, true, false, true, 0.003f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Arc.glb", root.transform, new Vector3(0f, 0f, -10.5f), 0f, 12.0f, 15.0f, 0.35f, true, false, true, 0.005f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_Base.glb", root.transform, new Vector3(0f, 0f, -10.5f), 0f, 4.5f, 8.0f, 0.2f, true, false, true, 0.008f);
            foreach (float sx in new[] { -16.5f, 16.5f })
            {
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/LargeTower.glb", root.transform, new Vector3(sx, LocalY(terrain, xz, y, sx, -4.5f), -4.5f), 0f, 20.0f, 7.5f, 0.35f, true, false, true, 0.004f);
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/House_4.glb", root.transform, new Vector3(sx, LocalY(terrain, xz, y, sx, 14f), 14f), sx < 0 ? 25f : -25f, 8.5f, 9.5f, 0.25f, true, false, true, 0.006f);
            }
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.RTS}/Dock_FirstAge.glb", root.transform, new Vector3(0f, GameCatalog.WaterLevel - y - 0.1f, -21f), 0f, 5.2f, 16.0f, 0f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.PolyHaven}/dutch_ship_medium/dutch_ship_medium_1k.fbx", root.transform, new Vector3(-15f, GameCatalog.WaterLevel - y - 0.35f, -32f), 28f, 18.0f, 22.0f, 0f, true, false, true, 0.004f);

            root.AddComponent<GrassExclusionZone>().radius = 22f;
        }

        // ==================== 14. V26 FAR EAST JADE SWORD PEAKS: EASTERN CITADEL ====================
        private static void BuildJadeSwordPeaksCitadel(Terrain terrain, Transform parent, Vector3 xz)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var root = new GameObject("Landmark_V26_JadeSword_Citadel");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xz.x, y, xz.z);

            MasterModelLibrary.BuildCleanEasternShrinePavilion(root.transform, new Vector3(0f, LocalY(terrain, xz, y, 0f, 9.5f), 9.5f), 0f, 1.25f);
            MasterModelLibrary.BuildJadeSwordMonolith(root.transform, new Vector3(0f, LocalY(terrain, xz, y, 0f, -4.5f), -4.5f), 0f, 14.5f);
            MasterModelLibrary.BuildCleanVermilionTorii(root.transform, new Vector3(0f, LocalY(terrain, xz, y, 0f, -19f), -19f), 0f, 8.8f, 8.6f);
            MasterModelLibrary.BuildCleanVermilionTorii(root.transform, new Vector3(-22f, LocalY(terrain, xz, y, -22f, 0f), 0f), 90f, 9.5f, 9.2f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Eastern}/BellStructure.glb", root.transform, new Vector3(-13f, LocalY(terrain, xz, y, -13f, -11f), -11f), 40f, 8.5f, 6.2f, 0.25f, true, false, true, 0.006f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Eastern}/Drum.glb",          root.transform, new Vector3(0f, LocalY(terrain, xz, y, 0f, -15f), -15f), 0f, 3.2f, 4.2f, 0.15f, true, false, true, 0.008f);

            for (int s = 0; s < 4; s++)
            {
                float ang = (s * 90f + 45f) * Mathf.Deg2Rad;
                float sx = Mathf.Cos(ang) * 18.5f, sz = Mathf.Sin(ang) * 18.5f;
                MasterModelLibrary.BuildCleanStoneLantern(root.transform, new Vector3(sx, LocalY(terrain, xz, y, sx, sz), sz), s * 90f, 3.2f);
            }

            // R18 Ruined Sanctuary Stone Walls, Broken Columns & Entrance Stairs
            Color ancientSlate = new Color(0.46f, 0.50f, 0.48f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/WallBricks.glb",    root.transform, new Vector3(-15f, LocalY(terrain, xz, y, -15f, 6f), 6f), 30f, 4.6f, 9.0f, 0.25f, true, false, true, 0.006f, ancientSlate);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/WallBricks.glb",    root.transform, new Vector3( 15f, LocalY(terrain, xz, y,  15f, 6f), 6f), -30f, 4.6f, 9.0f, 0.25f, true, false, true, 0.006f, ancientSlate);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Dungeon}/Column_Broken.glb", root.transform, new Vector3(-11f, LocalY(terrain, xz, y, -11f, -12f), -12f), 20f, 5.2f, 2.4f, 0.20f, true, false, true, 0.008f, ancientSlate);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Dungeon}/Column_Broken.glb", root.transform, new Vector3( 11f, LocalY(terrain, xz, y,  11f, -12f), -12f), -25f, 5.2f, 2.4f, 0.20f, true, false, true, 0.008f, ancientSlate);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Eastern}/EntranceStairs.glb",root.transform, new Vector3(  0f, LocalY(terrain, xz, y,   0f,  3.2f),  3.2f), 0f, 2.4f, 6.2f, 0.15f, true, false, true, 0.008f, ancientSlate);

            root.AddComponent<GrassExclusionZone>().radius = 24f;
        }

        // ==================== 15. V26 FAR SOUTH ABYSSAL GLACIER: SOVEREIGN FORTRESS ====================
        private static void BuildAbyssalGlacierSovereignFortress(Terrain terrain, Transform parent, Vector3 xz)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var root = new GameObject("Landmark_V26_Abyssal_Glacier_Fortress");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xz.x, y, xz.z);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.RTS}/TownCenter_SecondAge_Level3.glb", root.transform, new Vector3(0f, 0f, -3.5f), 0f, 22.0f, 26.0f, 0.4f, true, false, true, 0.003f);
            foreach (float sx in new[] { -15.5f, 15.5f })
            {
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/LargeTower.glb", root.transform, new Vector3(sx, LocalY(terrain, xz, y, sx, 2.5f), 2.5f), 0f, 25.0f, 9.2f, 0.4f, true, false, true, 0.003f);
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/TallWallBricks.glb", root.transform, new Vector3(sx * 0.52f, LocalY(terrain, xz, y, sx * 0.52f, -0.5f), -0.5f), 0f, 11.0f, 12.0f, 0.35f, true, false, true, 0.005f);
            }
            for (int ic = 0; ic < 6; ic++)
            {
                float ang = ic * (Mathf.PI * 2f / 6f);
                float cx = Mathf.Cos(ang) * 24.5f, cz = Mathf.Sin(ang) * 17.5f;
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_ClusterSurrounded.glb", root.transform, new Vector3(cx, LocalY(terrain, xz, y, cx, cz), cz), ic * 48f, 8.5f + (ic % 2) * 2.5f, 6.8f, 0.3f, true, true, true, 0.006f);
            }
            foreach (float bx in new[] { -10.5f, 10.5f })
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/FireTorch01_Art.glb", root.transform, new Vector3(bx, LocalY(terrain, xz, y, bx, 14f), 14f), 0f, 3.6f, 1.8f, 0.12f, true, false, false, 0.012f);

            root.AddComponent<GrassExclusionZone>().radius = 25f;
        }

        // ==================== 16. V26 FAR WEST CRIMSON CALDERA: TEMPLE ZIGGURAT CITY ====================
        private static void BuildCrimsonCalderaPyramidCity(Terrain terrain, Transform parent, Vector3 xz)
        {
            float y = terrain.SampleHeight(xz) + terrain.transform.position.y;
            var root = new GameObject("Landmark_V26_Crimson_Pyramid_City");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(xz.x, y, xz.z);

            var pyramidGo = MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.RTS}/Wonder_SecondAge_Level3.glb", root.transform, Vector3.zero, 0f, 24.0f, 28.0f, 0.45f, true, false, true, 0.003f, new Color(0.58f, 0.46f, 0.38f));
            if (pyramidGo != null)
            {
                foreach (var mr in pyramidGo.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr == null) continue;
                    var mats = mr.sharedMaterials;
                    bool changed = false;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        if (mats[m] == null) continue;
                        Color c = mats[m].HasProperty("_BaseColor") ? mats[m].GetColor("_BaseColor") : mats[m].color;
                        if (c.r > c.g + 0.12f && c.r > c.b + 0.08f)
                        {
                            var copy = new Material(mats[m]);
                            copy.SetColor("_BaseColor", new Color(0.46f, 0.36f, 0.28f, 1f));
                            mats[m] = copy;
                            changed = true;
                        }
                    }
                    if (changed) mr.sharedMaterials = mats;
                }
            }

            foreach (float cx in new[] { -20.5f, 20.5f })
                foreach (float cz in new[] { -20.5f, 20.5f })
                {
                    float ly = LocalY(terrain, xz, y, cx, cz);
                    MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/Column_Art.glb", root.transform, new Vector3(cx, ly, cz), cx + cz, 10.5f, 3.4f, 0.35f, true, false, true, 0.005f, new Color(0.45f, 0.36f, 0.32f));
                    float fx = cx * 0.82f, fz = cz * 0.82f;
                    MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/FireTorch01_Art.glb", root.transform, new Vector3(fx, LocalY(terrain, xz, y, fx, fz), fz), 0f, 3.8f, 1.8f, 0.12f, true, false, false, 0.010f);
                }
            for (int vb = 0; vb < 10; vb++)
            {
                float ang = vb * (Mathf.PI * 2f / 10f) + 0.2f;
                float rad = 26f + (vb % 3) * 7f;
                float bx = Mathf.Cos(ang) * rad, bz = Mathf.Sin(ang) * rad;
                float lyB = LocalY(terrain, xz, y, bx, bz);
                MasterModelLibrary.PlaceFittedModel("Assets/Art/Models/boulder_01/boulder_01.fbx", root.transform, new Vector3(bx, lyB, bz), vb * 53f, 2.4f + (vb % 3) * 0.5f, 3.6f, 0.35f, true, false, true, 0.008f, new Color(0.30f, 0.24f, 0.22f));
            }
            foreach (float sz in new[] { -8.5f, 8.5f })
            {
                float lyCol = LocalY(terrain, xz, y, 17.5f, sz);
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/Column_Art.glb", root.transform, new Vector3(17.5f, lyCol, sz), 0f, 9.2f, 3.2f, 0.55f, true, false, true, 0.005f);
                float lyTorch = LocalY(terrain, xz, y, 15.0f, sz);
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/FireTorch01_Art.glb", root.transform, new Vector3(15.0f, lyTorch, sz), 0f, 3.6f, 1.8f, 0.12f, true, false, false, 0.012f);
            }

            // R16 Volcanic Citadel Bastions, Curtain Walls, Outer Gate, Ritual Altar & Expedition Forward Camp
            Color volcanicStone = new Color(0.48f, 0.38f, 0.31f);
            foreach (float bx in new[] { -24f, 24f })
                foreach (float bz in new[] { -24f, 24f })
                {
                    float lyT = LocalY(terrain, xz, y, bx, bz);
                    MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/LargeSquareTowerBricks.glb", root.transform, new Vector3(bx, lyT, bz), (bx > 0 ? 90f : -90f), 15.5f, 6.5f, 0.45f, true, false, true, 0.004f, volcanicStone);
                }

            var wallSegs = new (float wx, float wz, float wyaw)[]
            {
                (-14f, -25f, 0f), (14f, -25f, 0f), (-25f, 0f, 90f), (25f, 0f, 90f)
            };
            foreach (var ws in wallSegs)
            {
                float lyW = LocalY(terrain, xz, y, ws.wx, ws.wz);
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/TallWallBricks.glb", root.transform, new Vector3(ws.wx, lyW, ws.wz), ws.wyaw, 8.2f, 12.0f, 0.40f, true, false, true, 0.005f, volcanicStone);
            }

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/WallEntranceBricks.glb", root.transform, new Vector3(0f, LocalY(terrain, xz, y, 0f, -28f), -28f), 0f, 9.8f, 11.5f, 0.40f, true, false, true, 0.005f, volcanicStone);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Eastern}/MainAltar.glb",           root.transform, new Vector3(-14f, LocalY(terrain, xz, y, -14f, 14f), 14f), 45f, 5.2f, 7.2f, 0.25f, true, false, true, 0.006f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Eastern}/Portal.glb",              root.transform, new Vector3(-14f, LocalY(terrain, xz, y, -14f, 18f), 18f), 45f, 6.5f, 6.0f, 0.25f, true, false, true, 0.006f);

            // R17 Volcanic Expedition Forward Camp (South-East terrace — dark brick watchtower + weathered field tent, NO bright European tavern!)
            Color volcanicCampTint = new Color(0.55f, 0.45f, 0.38f);
            Color volcanicPropTint = new Color(0.58f, 0.50f, 0.44f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/SmallSquareTowerBricks.glb", root.transform, new Vector3(31f, LocalY(terrain, xz, y, 31f, -20f), -20f), -40f, 9.2f, 5.2f, 0.30f, true, false, true, 0.006f, volcanicStone);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Survival}/Tent.glb",                  root.transform, new Vector3(25.5f, LocalY(terrain, xz, y, 25.5f, -25.5f), -25.5f), 15f, 3.4f, 5.4f, 0.18f, true, false, true, 0.008f, volcanicCampTint);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/FireTorch01_Art.glb",           root.transform, new Vector3(28.5f, LocalY(terrain, xz, y, 28.5f, -24.0f), -24.0f), 0f, 3.4f, 1.6f, 0.10f, true, false, false, 0.010f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Fair}/Fair_Cart.glb",                 root.transform, new Vector3(34f, LocalY(terrain, xz, y, 34f, -26f), -26f), -65f, 2.3f, 3.4f, 0.10f, true, false, true, 0.008f, volcanicPropTint);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Fair}/SignPost.glb",                  root.transform, new Vector3(23f, LocalY(terrain, xz, y, 23f, -25f), -25f), -25f, 2.6f, 1.2f, 0.08f, true, false, true, 0.008f, new Color(0.60f, 0.52f, 0.45f));

            root.AddComponent<GrassExclusionZone>().radius = 34f;
        }

        // ==================== MESH & MATERIAL HELPERS ====================
        private static void AttachLandmarkLOD(GameObject root, List<Renderer> rends, float cullRelHeight)
        {
            if (rends == null || rends.Count == 0) return;
            var lg = root.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(cullRelHeight, rends.ToArray()) });
            lg.RecalculateBounds();
        }

        private static Renderer AddBox(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat, float uvMeters, bool addCollider, Quaternion? rot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetOrCreateWorldUvBox(size, uvMeters);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = (size.y >= 1.5f || size.x >= 3.0f) ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            if (addCollider)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.size = size;
            }
            return mr;
        }

        private static Renderer AddCustomMesh(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Quaternion localRot, Vector3 localScale, bool addCollider, bool castShadow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            if (addCollider)
            {
                if (mesh == _pyramidMesh || mesh == _crystalMesh || mesh == _obeliskMesh || mesh == _cylinderMesh)
                {
                    var mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = mesh;
                }
                else
                {
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = mesh.bounds.center;
                    bc.size = mesh.bounds.size;
                }
            }
            return mr;
        }

        private static void BeginMeshLibrary()
        {
            _meshCache = new Dictionary<string, Mesh>();
            _meshLibRoot = null;
            string dir = Path.GetDirectoryName(MeshLibPath);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            if (File.Exists(MeshLibPath)) AssetDatabase.DeleteAsset(MeshLibPath);

            _cylinderMesh = RegisterMesh("Landmark_Cylinder", BuildCylinderMesh(12));
            _pyramidMesh  = RegisterMesh("Landmark_Pyramid",  BuildPyramidMesh());
            _crystalMesh  = RegisterMesh("Landmark_Crystal",  BuildOctahedronCrystalMesh());
            _obeliskMesh  = RegisterMesh("Landmark_Obelisk",  BuildTaperedObeliskMesh());
        }

        private static Mesh RegisterMesh(string key, Mesh m)
        {
            m.name = key;
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            if (_meshLibRoot == null) { AssetDatabase.CreateAsset(m, MeshLibPath); _meshLibRoot = m; }
            else AssetDatabase.AddObjectToAsset(m, _meshLibRoot);
            _meshCache[key] = m;
            return m;
        }

        private static Mesh GetOrCreateWorldUvBox(Vector3 size, float uvMeters)
        {
            string key = $"LBox_{size.x:F2}_{size.y:F2}_{size.z:F2}_{uvMeters:F1}";
            if (_meshCache.TryGetValue(key, out var cached)) return cached;

            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
            float inv = 1f / Mathf.Max(0.25f, uvMeters);
            float ux = size.x * inv, uy = size.y * inv, uz = size.z * inv;

            Vector3[] v =
            {
                new Vector3(-hx, -hy,  hz), new Vector3( hx, -hy,  hz), new Vector3( hx,  hy,  hz), new Vector3(-hx,  hy,  hz), // +Z
                new Vector3( hx, -hy, -hz), new Vector3(-hx, -hy, -hz), new Vector3(-hx,  hy, -hz), new Vector3( hx,  hy, -hz), // -Z
                new Vector3( hx, -hy,  hz), new Vector3( hx, -hy, -hz), new Vector3( hx,  hy, -hz), new Vector3( hx,  hy,  hz), // +X
                new Vector3(-hx, -hy, -hz), new Vector3(-hx, -hy,  hz), new Vector3(-hx,  hy,  hz), new Vector3(-hx,  hy, -hz), // -X
                new Vector3(-hx,  hy,  hz), new Vector3( hx,  hy,  hz), new Vector3( hx,  hy, -hz), new Vector3(-hx,  hy, -hz), // +Y
                new Vector3(-hx, -hy, -hz), new Vector3( hx, -hy, -hz), new Vector3( hx, -hy,  hz), new Vector3(-hx, -hy,  hz), // -Y
            };
            Vector2[] uv =
            {
                new Vector2(0, 0), new Vector2(ux, 0), new Vector2(ux, uy), new Vector2(0, uy),
                new Vector2(0, 0), new Vector2(ux, 0), new Vector2(ux, uy), new Vector2(0, uy),
                new Vector2(0, 0), new Vector2(uz, 0), new Vector2(uz, uy), new Vector2(0, uy),
                new Vector2(0, 0), new Vector2(uz, 0), new Vector2(uz, uy), new Vector2(0, uy),
                new Vector2(0, 0), new Vector2(ux, 0), new Vector2(ux, uz), new Vector2(0, uz),
                new Vector2(0, 0), new Vector2(ux, 0), new Vector2(ux, uz), new Vector2(0, uz),
            };
            // Outward left-handed winding for each quad (0,2,1 and 0,3,2 -> verified Cross(v2-v0, v1-v0) points outward!)
            // Wait check +Z face: v0=(-hx,-hy,+hz), v1=(+hx,-hy,+hz), v2=(+hx,+hy,+hz) -> (v2-v0)=(+x,+y,0), (v1-v0)=(+x,0,0), Cross(v2-v0,v1-v0)=(0,0,-z) INWARD!
            // So Cross(v1-v0, v2-v0) = (0,0,+z) OUTWARD -> triangles (0, 1, 2) and (0, 2, 3) Wait: in Unity LH, Cross(B-A, C-A) points OUTWARD when winding is CLOCKWISE looking from outside!
            // Check +Z looking from +Z toward origin: v0 bottom-left, v1 bottom-right, v2 top-right, v3 top-left. Clockwise from outside (+Z) is v0 -> v3 -> v2, v0 -> v2 -> v1!
            // Verify: (v3-v0)=(0,+2hy,0), (v2-v0)=(+2hx,+2hy,0). In Unity LH: Cross((0,1,0), (1,1,0)) = (0*0 - 0*1, 0*1 - 0*0, 0*1 - 1*1) -> Wait: Unity Vector3.Cross((0,1,0), (1,0,0)) = (0, 0, -1)!
            // Whereas Vector3.Cross((1,0,0), (0,1,0)) = (0, 0, +1)! So (v1-v0)=(+1,0,0), (v3-v0)=(0,+1,0) -> Cross(v1-v0, v3-v0) = (0,0,+1) = +Z OUTWARD!
            // Thus (0, 1, 2) and (0, 2, 3) has normal Cross(v1-v0, v2-v0) = (0, 0, +1) = +Z OUTWARD! Let's verify +Y face:
            // v16=(-hx,+hy,+hz), v17=(+hx,+hy,+hz), v18=(+hx,+hy,-hz) -> (v17-v16)=(+1,0,0), (v18-v16)=(+1,0,-1) -> Cross((1,0,0),(1,0,-1)) = (0, +1, 0) = +Y OUTWARD!!
            // EXACT! (b+0, b+1, b+2, b+0, b+2, b+3) is 100% outward on ALL 6 faces!
            int[] tris = new int[36];
            for (int f = 0; f < 6; f++)
            {
                int b = f * 4, t = f * 6;
                tris[t + 0] = b + 0; tris[t + 1] = b + 1; tris[t + 2] = b + 2;
                tris[t + 3] = b + 0; tris[t + 4] = b + 2; tris[t + 5] = b + 3;
            }
            var m = new Mesh { vertices = v, uv = uv, triangles = tris };
            return RegisterMesh(key, m);
        }

        private static Mesh BuildCylinderMesh(int segs)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int r = 0; r <= 1; r++)
            {
                float y = r == 0 ? -1f : 1f;
                for (int s = 0; s <= segs; s++)
                {
                    float u = (float)s / segs;
                    float a = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a), y, Mathf.Sin(a)));
                    uvs.Add(new Vector2(u * 2f, r * 3f));
                }
            }
            int st = segs + 1;
            for (int s = 0; s < segs; s++)
            {
                int a = s, b = s + 1, c = st + s, d = st + s + 1;
                tris.AddRange(new[] { a, c, d, a, d, b });
            }
            return new Mesh { vertices = verts.ToArray(), uv = uvs.ToArray(), triangles = tris.ToArray() };
        }

        private static Mesh BuildPyramidMesh()
        {
            Vector3 apex = new Vector3(0f, 1f, 0f);
            Vector3 bl = new Vector3(-0.5f, 0f, -0.5f);
            Vector3 br = new Vector3( 0.5f, 0f, -0.5f);
            Vector3 fr = new Vector3( 0.5f, 0f,  0.5f);
            Vector3 fl = new Vector3(-0.5f, 0f,  0.5f);
            // Outward winding verified via Unity LH Cross(B-A, C-A):
            // South face (-Z): A=br, B=bl, C=apex -> B-A=(-1,0,0), C-A=(-0.5,1,0.5) -> Cross = (0, +0.5, -1) -> -Z OUTWARD!
            Vector3[] v =
            {
                br, bl, apex,  // -Z
                fr, br, apex,  // +X
                fl, fr, apex,  // +Z
                bl, fl, apex,  // -X
                bl, br, fr, fl // Bottom (-Y)
            };
            Vector2[] uv =
            {
                new Vector2(0, 0), new Vector2(2, 0), new Vector2(1, 2),
                new Vector2(0, 0), new Vector2(2, 0), new Vector2(1, 2),
                new Vector2(0, 0), new Vector2(2, 0), new Vector2(1, 2),
                new Vector2(0, 0), new Vector2(2, 0), new Vector2(1, 2),
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1)
            };
            int[] tris = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 12, 14, 15 };
            return new Mesh { vertices = v, uv = uv, triangles = tris };
        }

        private static Mesh BuildTaperedObeliskMesh()
        {
            // Base radius 0.5 at y=0, tapering to 0.24 at y=0.88, pointed cap at y=1.0
            Vector3[] b = { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) };
            Vector3[] t = { new Vector3(-0.24f, 0.88f, -0.24f), new Vector3(0.24f, 0.88f, -0.24f), new Vector3(0.24f, 0.88f, 0.24f), new Vector3(-0.24f, 0.88f, 0.24f) };
            Vector3 apex = new Vector3(0f, 1.0f, 0f);
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            int[,] sides = { { 1, 0 }, { 2, 1 }, { 3, 2 }, { 0, 3 } };
            for (int i = 0; i < 4; i++)
            {
                int i0 = sides[i, 0], i1 = sides[i, 1];
                int k = v.Count;
                v.Add(b[i0]); v.Add(b[i1]); v.Add(t[i1]); v.Add(t[i0]);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 3)); uv.Add(new Vector2(0, 3));
                tris.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                int c = v.Count;
                v.Add(t[i0]); v.Add(t[i1]); v.Add(apex);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0.5f, 1));
                tris.AddRange(new[] { c, c + 1, c + 2 });
            }
            return new Mesh { vertices = v.ToArray(), uv = uv.ToArray(), triangles = tris.ToArray() };
        }

        private static Mesh BuildOctahedronCrystalMesh()
        {
            Vector3 top = Vector3.up, bot = Vector3.down;
            Vector3[] eq = { new Vector3(0.5f, 0, 0), new Vector3(0, 0, 0.5f), new Vector3(-0.5f, 0, 0), new Vector3(0, 0, -0.5f) };
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i < 4; i++)
            {
                int n = (i + 1) % 4;
                int k = v.Count;
                v.Add(eq[i]); v.Add(eq[n]); v.Add(top);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0.5f, 1));
                tris.AddRange(new[] { k, k + 2, k + 1 });
                int k2 = v.Count;
                v.Add(eq[n]); v.Add(eq[i]); v.Add(bot);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0.5f, 1));
                tris.AddRange(new[] { k2, k2 + 2, k2 + 1 });
            }
            return new Mesh { vertices = v.ToArray(), uv = uv.ToArray(), triangles = tris.ToArray() };
        }

        private static void PrepareLandmarkMaterials()
        {
            if (!Directory.Exists(MatDir)) Directory.CreateDirectory(MatDir);
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");

            var cobbleDiff = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/CobblePlaza/cobblestone_floor_05_diff.jpg");
            var cobbleNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/CobblePlaza/cobblestone_floor_05_nor.jpg");
            var cliffDiff  = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/CliffSide/cliff_side_diff.jpg");
            var cliffNorm  = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/CliffSide/cliff_side_nor.jpg");
            var barkDiff   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Bark/bark_Diffuse.jpg");
            var snowDiff   = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Snow/snow_02_Diffuse.jpg");

            _stoneLightMat  = MakeTexMat(lit, "Landmark_StoneLight",  cobbleDiff, cobbleNorm, new Color(0.88f, 0.86f, 0.80f), 0.14f, 0f);
            _stoneSandMat   = MakeTexMat(lit, "Landmark_StoneSand",   cliffDiff,  cliffNorm,  new Color(0.86f, 0.72f, 0.54f), 0.12f, 0f);
            _stoneSlateMat  = MakeTexMat(lit, "Landmark_StoneSlate",  cobbleDiff, cobbleNorm, new Color(0.46f, 0.50f, 0.56f), 0.18f, 0.05f);
            _obsidianMat    = MakeTexMat(lit, "Landmark_Obsidian",    cliffDiff,  cliffNorm,  new Color(0.16f, 0.14f, 0.22f), 0.52f, 0.28f);
            _timberMat      = MakeTexMat(lit, "Landmark_Timber",      barkDiff,   null,       new Color(0.76f, 0.56f, 0.36f), 0.18f, 0f);
            _darkWoodMat    = MakeTexMat(lit, "Landmark_DarkWood",    barkDiff,   null,       new Color(0.38f, 0.25f, 0.16f), 0.16f, 0f);
            _vermilionMat   = MakeTexMat(lit, "Landmark_Vermilion",   null,       null,       new Color(0.76f, 0.17f, 0.14f), 0.30f, 0.04f);
            _goldAccentMat  = MakeTexMat(lit, "Landmark_GoldAccent",  null,       null,       new Color(0.92f, 0.74f, 0.26f), 0.68f, 0.75f);
            _roofBlueMat    = MakeTexMat(lit, "Landmark_RoofBlue",    cobbleDiff, null,       new Color(0.24f, 0.32f, 0.44f), 0.26f, 0.08f);
            _roofRedMat     = MakeTexMat(lit, "Landmark_RoofRed",     cobbleDiff, null,       new Color(0.64f, 0.26f, 0.18f), 0.22f, 0.04f);
            _snowCapMat     = MakeTexMat(lit, "Landmark_SnowCap",     snowDiff,   null,       new Color(0.92f, 0.96f, 1.00f), 0.20f, 0f);
            _anchorStoneMat = MakeTexMat(lit, "Landmark_AnchorStone", cobbleDiff, cobbleNorm, new Color(0.32f, 0.38f, 0.44f), 0.24f, 0.12f);

            _amberGlowMat   = MakeGlowMat(lit, "Landmark_AmberGlow",   new Color(1.0f, 0.62f, 0.16f), new Color(1.8f, 0.85f, 0.16f));
            _lanternGlowMat = MakeGlowMat(lit, "Landmark_LanternGlow", new Color(1.0f, 0.90f, 0.56f), new Color(1.6f, 1.25f, 0.48f));
            _anchorCrystalMat = MakeGlowMat(lit, "Landmark_AnchorCrystal", new Color(0.24f, 0.48f, 0.42f), new Color(0.03f, 0.10f, 0.08f));
            _iceCrystalMat    = MakeGlowMat(lit, "Landmark_IceCrystal",    new Color(0.54f, 0.88f, 1.00f), new Color(0.24f, 0.72f, 1.05f));

            string beamPath = $"{MatDir}/Landmark_AnchorBeam.mat";
            if (File.Exists(beamPath)) AssetDatabase.DeleteAsset(beamPath);
            _anchorBeamMat = new Material(unlit);
            _anchorBeamMat.SetFloat("_Surface", 1f);
            _anchorBeamMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            _anchorBeamMat.SetInt("_DstBlend", (int)BlendMode.One);
            _anchorBeamMat.SetInt("_ZWrite", 0);
            _anchorBeamMat.renderQueue = 3100;
            _anchorBeamMat.color = new Color(0.32f, 0.88f, 0.80f, 0.07f);
            AssetDatabase.CreateAsset(_anchorBeamMat, beamPath);
        }

        private static Material MakeTexMat(Shader sh, string name, Texture2D diff, Texture2D norm, Color col, float smooth, float metal)
        {
            string p = $"{MatDir}/{name}.mat";
            if (File.Exists(p)) AssetDatabase.DeleteAsset(p);
            var m = new Material(sh) { enableInstancing = true };
            if (diff != null) m.SetTexture("_BaseMap", diff);
            if (norm != null) { m.SetTexture("_BumpMap", norm); m.SetFloat("_BumpScale", 1.1f); m.EnableKeyword("_NORMALMAP"); }
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            AssetDatabase.CreateAsset(m, p);
            return m;
        }

        private static Material MakeGlowMat(Shader sh, string name, Color col, Color emit)
        {
            string p = $"{MatDir}/{name}.mat";
            if (File.Exists(p)) AssetDatabase.DeleteAsset(p);
            var m = new Material(sh) { enableInstancing = true };
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", 0.72f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emit);
            AssetDatabase.CreateAsset(m, p);
            return m;
        }
    }
}
#endif
