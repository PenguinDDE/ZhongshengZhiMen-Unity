#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V16.1 High-Density Open-World Content & Micro-Landmark Populator (BOTW 40-Second Sightline Rule):
    /// Eliminates EVERY empty/boring stretch across the 1440m x 1440m 5x open world by adding:
    /// - 24 Distinct Architectural POIs (4 Detailed Spinning Windmill Farmsteads w/ rolled hay bales & fences,
    ///   6 Climbable Roadside Watchtowers, 4 Ancient Ruined Stone Archways, 3 Waterline-Snapped Lakeside
    ///   Fishing Boathouses w/ piers extending straight into the lake, 3 Cliffside Stone Pavilions,
    ///   2 Obsidian Basalt Outposts, and 2 Ancient Glowing Megalith Stone Circles)
    ///   — ALL solid, deeply grounded (-2.5m foundations), climbable, persisted world-UV meshes with LOD culling!
    /// - 18 Brand-New Guarded Enemy Camps (+72 enemies -> ~136 total, auto-culled beyond 48/66/92m!)
    /// - 18 Climbable Summit / Archway / Megalith Exploration Treasure Chests
    /// - 50 Natural Clustered Forest Groves (~450+ extra choppable LOD trees -> ~900 choppable trees total!)
    /// </summary>
    public static class WorldContentDensityPopulator
    {
        private const string MeshLibPath = "Assets/Generated/TownMeshes/DensityLandmarkMeshes.asset";
        private const string MatDir = "Assets/Generated/PBRMats";
        private const string ChestPath = "Assets/Art/Models/treasure_chest/treasure_chest.fbx";

        private static Object _meshLibRoot;
        private static Dictionary<string, Mesh> _meshCache;
        private static Mesh _pyramidMesh, _cylMesh, _crystalMesh;

        private static Material _stoneMat, _sandStoneMat, _obsidianMat, _timberMat, _darkWoodMat;
        private static Material _sailLinenMat, _roofRedMat, _roofBlueMat, _lanternGlowMat, _strawBaleMat, _runeCyanMat;
        private static Material _barrelRedMat, _ironBandMat, _updraftWindMat, _skyGlideHaloMat, _springWaterMat;
        private static Material _snowCapMat, _vermilionMat, _goldMat, _iceCrystalMat, _amberGlowMat;
        private static Mesh _torusMesh;

        public static void PopulateRichOpenWorldContent(
            Terrain terrain,
            GameObject malePrefab, GameObject femalePrefab, GameObject rangerPrefab,
            GameObject wolfPrefab, GameObject[] weapons)
        {
            if (terrain == null) return;
            BeginMeshLibrary();
            PrepareMaterials();

            var root = new GameObject("World_V16_HighDensity_POIs_Camps_Groves");
            var archRoot = new GameObject("MicroLandmarks_24").transform; archRoot.SetParent(root.transform, false);
            var campsRoot = new GameObject("ExtraEnemyCamps_18").transform; campsRoot.SetParent(root.transform, false);
            var chestRoot = new GameObject("SummitAndArchChests_18").transform; chestRoot.SetParent(root.transform, false);
            var groveRoot = new GameObject("NaturalForestGroves_50").transform; groveRoot.SetParent(root.transform, false);

            int pois = 0;

            // ==================== A. 10 DETAILED SPINNING WINDMILL FARMSTEADS ====================
            var windmills = new (string name, float x, float z, float yaw)[]
            {
                ("风车农庄 · 东野麦坡",    135f,  -135f,   35f),
                ("风车农庄 · 林海高丘",    245f,    22f,  -40f),
                ("风车农庄 · 蓝溪东坡",    268f,   222f, -115f),
                ("风车农庄 · 南岭翠坡",    -14f,  -158f,   25f),
                // V19 Outer Continent Windmills:
                ("风车农庄 · 龙脊北原",    840f,   280f,  -70f),
                ("风车农庄 · 龙脊东牧",    960f,  -320f,   45f),
                ("风车农庄 · 龙脊南麓",   1140f,  -620f,  -20f),
                ("风车农庄 · 东北樱原",    620f,   660f, -135f),
                ("风车农庄 · 赤砂西坡",   -760f,  -280f,   65f),
                ("风车农庄 · 焚天绿洲",   -820f,   480f,  120f),
            };
            foreach (var w in windmills)
            {
                BuildSpinningWindmillFarmstead(terrain, archRoot, chestRoot, w.name, w.x, w.z, w.yaw);
                pois++;
            }

            // ==================== B. 12 ROADSIDE CLIMBABLE WATCHTOWERS ====================
            var towers = new (string name, float x, float z, float yaw)[]
            {
                ("官道哨塔 · 蓝溪北路",   -14f,    62f,   20f),
                ("官道哨塔 · 赤砂西坡",  -112f,    24f,  -75f),
                ("官道哨塔 · 雪岭前哨",   -86f,  -138f,   45f),
                ("官道哨塔 · 落樱山道",   388f,   255f, -155f),
                ("官道哨塔 · 北湖高岭",  -115f,   468f,  155f),
                ("官道哨塔 · 东南林谷",   168f,  -268f,  -30f),
                // V19 Outer Continent Watchtowers:
                ("官道哨塔 · 龙脊西口",   680f,    80f,  -90f),
                ("官道哨塔 · 龙脊东北",   920f,   460f, -135f),
                ("官道哨塔 · 南疆雪道",   820f,  -860f,   40f),
                ("官道哨塔 · 冰冠中哨",   180f,  -880f,  -15f),
                ("官道哨塔 · 西南雪岭",  -640f,  -760f,   60f),
                ("官道哨塔 · 巨像前哨",  -880f,   -80f,   95f),
            };
            foreach (var t in towers)
            {
                BuildRoadsideWatchtower(terrain, archRoot, chestRoot, t.name, t.x, t.z, t.yaw);
                pois++;
            }

            // ==================== C. 8 ANCIENT RUINED STONE ARCHWAYS (WITH SUMMIT CHESTS!) ====================
            var arches = new (string name, float x, float z, float yaw)[]
            {
                ("古道石门 · 西湖高崖",  -232f,   290f,   55f),
                ("古道石门 · 北湖翠岸",    28f,   434f,    5f),
                ("古道石门 · 西域断谷",  -345f,   -45f,  -55f),
                ("古道石门 · 南谷雪径",    32f,  -235f,   18f),
                // V19 Outer Continent Archways:
                ("古道石门 · 西域沙门",  -960f,   360f,   30f),
                ("古道石门 · 极西断崖", -1220f,  -480f,  -40f),
                ("古道石门 · 龙脊东门",  1240f,   420f,  -75f),
                ("古道石门 · 冰冠东径",   440f,  -960f,   15f),
            };
            foreach (var a in arches)
            {
                BuildAncientStoneArchway(terrain, archRoot, chestRoot, a.name, a.x, a.z, a.yaw);
                pois++;
            }

            // ==================== D. 7 EXACT WATERLINE-SNAPPED BOATHOUSES & ISLAND DOCKS ====================
            var dockAngles = new (string name, float angleDeg)[]
            {
                ("蓝溪渔屋 · 东北浅湾",  44f),
                ("蓝溪渔屋 · 西北秘湾", 142f),
                ("蓝溪渔屋 · 西南渡口", 224f),
            };
            foreach (var d in dockAngles)
            {
                BuildWaterlineLakesideBoathouse(terrain, archRoot, d.name, d.angleDeg);
                pois++;
            }
            // 4 Mirror Sea Island Boathouses snapped cleanly to island shoreline facing Mirror Spire sea!
            var seaDocks = new (string name, float x, float z)[]
            {
                ("镜海渔屋 · 西珊瑚岛", -360f, 1020f),
                ("镜海渔屋 · 东松渔岛",  380f, 1040f),
                ("镜海渔屋 · 北湾秘岛", -190f, 1290f),
                ("镜海渔屋 · 远灯渔岛",  230f, 1290f),
            };
            foreach (var sd in seaDocks)
            {
                BuildIslandShoreBoathouse(terrain, archRoot, sd.name, sd.x, sd.z, 0f, 1110f);
                pois++;
            }

            // ==================== E. 5 CLIFFSIDE STONE PAVILIONS ====================
            BuildCliffsidePavilion(terrain, archRoot, chestRoot, "绝壁观景亭 · 风鸣南崖",  242f, -412f); pois++;
            BuildCliffsidePavilion(terrain, archRoot, chestRoot, "绝壁观景亭 · 落樱东岭",  492f,  452f); pois++;
            BuildCliffsidePavilion(terrain, archRoot, chestRoot, "绝壁观景亭 · 北湖松崖",  152f,  468f); pois++;
            BuildCliffsidePavilion(terrain, archRoot, chestRoot, "绝壁观景亭 · 龙脊绝壁", 1280f, -220f); pois++;
            BuildCliffsidePavilion(terrain, archRoot, chestRoot, "绝壁观景亭 · 焚天高崖",-1260f,  520f); pois++;

            // ==================== F. 4 OBSIDIAN BASALT OUTPOSTS & 4 MEGALITH STONE CIRCLES ====================
            BuildObsidianOutpost(terrain, archRoot, chestRoot, "黑曜哨堡 · 熔岩南口", -295f,  225f); pois++;
            BuildObsidianOutpost(terrain, archRoot, chestRoot, "黑曜哨堡 · 断崖北堡", -465f,  325f); pois++;
            BuildMegalithStoneCircle(terrain, archRoot, chestRoot, "远古巨石阵 · 西北荒丘", -218f,  412f); pois++;
            BuildMegalithStoneCircle(terrain, archRoot, chestRoot, "远古巨石阵 · 南野绿丘",   68f, -148f); pois++;
            BuildMegalithStoneCircle(terrain, archRoot, chestRoot, "远古巨石阵 · 东北草原",  780f,  780f); pois++;
            BuildMegalithStoneCircle(terrain, archRoot, chestRoot, "远古巨石阵 · 西南冰原", -840f, -880f); pois++;

            // ==================== H. 18 NEW ENEMY CAMPS ACROSS ALL QUIET SECTORS (+72 ENEMIES -> ~136 TOTAL!) ====================
            var newCamps = new (string id, string name, string chId, string chName, int bounty, float x, float z, int lv, Color wolfCol)[]
            {
                ("camp_windmill_se",  "麦坡风车劫匪营", "tr_c11", "风车麦仓金箱", 145,  148f, -122f, 4, new Color(0.76f, 0.66f, 0.46f)),
                ("camp_windmill_e",   "林海丘陵狼匪营", "tr_c12", "丘陵掠夺宝箱", 140,  256f,   36f, 4, new Color(0.62f, 0.74f, 0.56f)),
                ("camp_lake_east",    "蓝溪东坡盗贼营", "tr_c13", "东坡商旅金箱", 150,  255f,  208f, 5, new Color(0.50f, 0.78f, 0.86f)),
                ("camp_lake_north",   "北湖石门水贼营", "tr_c14", "北岸藏宝箱",   155,   36f,  422f, 5, new Color(0.46f, 0.74f, 0.88f)),
                ("camp_lake_nw",      "西湖高崖伏击营", "tr_c15", "西崖战利品箱", 160, -218f,  278f, 6, new Color(0.68f, 0.60f, 0.54f)),
                ("camp_south_valley", "南谷古道荒狼巢", "tr_c16", "南谷秘藏宝箱", 155,   42f, -222f, 5, new Color(0.78f, 0.82f, 0.88f)),
                ("camp_snow_road",    "雪岭前哨霜匪营", "tr_c17", "雪道补给金箱", 165,  -78f, -152f, 6, new Color(0.84f, 0.92f, 1.00f)),
                ("camp_ruins_road",   "赤砂坡口哨塔营", "tr_c18", "坡口掠夺宝箱", 145, -122f,   16f, 4, new Color(0.90f, 0.62f, 0.40f)),
                ("camp_ruins_deep",   "西域断谷遗迹营", "tr_c19", "古谷黄金宝箱", 180, -335f,  -36f, 7, new Color(0.94f, 0.56f, 0.34f)),
                ("camp_blossom_road", "落樱山道浪人营", "tr_c20", "山道樱花宝匣", 165,  376f,  248f, 6, new Color(0.94f, 0.58f, 0.64f)),
                ("camp_blossom_east", "东岭绯樱剑客营", "tr_c21", "东岭祈愿宝箱", 185,  482f,  442f, 7, new Color(0.96f, 0.52f, 0.58f)),
                ("camp_canyon_south", "风鸣南崖猎手营", "tr_c22", "南崖风行宝箱", 185,  234f, -398f, 7, new Color(0.42f, 0.88f, 0.60f)),
                ("camp_obsidian_s",   "熔岩南口黑曜营", "tr_c23", "南口黑曜宝箱", 195, -285f,  218f, 8, new Color(0.36f, 0.24f, 0.42f)),
                ("camp_obsidian_n",   "断崖北堡狂战营", "tr_c24", "北堡星陨金箱", 215, -455f,  338f, 8, new Color(0.92f, 0.36f, 0.18f)),
                ("camp_nw_megalith",  "西北石阵遗迹营", "tr_c25", "巨石阵古宝箱", 175, -204f,  400f, 6, new Color(0.60f, 0.66f, 0.74f)),
                ("camp_north_ridge",  "北湖高岭哨匪营", "tr_c26", "北岭守卫宝箱", 165, -104f,  456f, 6, new Color(0.54f, 0.72f, 0.80f)),
                ("camp_south_wm",     "南岭翠坡强盗营", "tr_c27", "南岭风车宝箱", 150,   -2f, -146f, 5, new Color(0.76f, 0.70f, 0.52f)),
                ("camp_se_tower",     "东南林谷巡猎营", "tr_c28", "林谷猎手宝箱", 170,  156f, -256f, 6, new Color(0.56f, 0.78f, 0.52f)),
            };

            foreach (var c in newCamps)
            {
                ZhongshengWorldBuilder.BuildEnemyCamp(campsRoot, terrain, c.id, c.name, c.chId, c.chName, c.bounty, c.x, c.z,
                    new (bool isWolf, string name, int lv, float dx, float dz, int outfit, int weap, Color wolfTint)[]
                    {
                        (false, $"{c.name.Substring(0, 4)}头目", c.lv + 1, -2.4f,  2.2f, 4, (c.lv % 5) + 1, Color.white),
                        (false, $"{c.name.Substring(0, 4)}刀手", c.lv,      3.0f,  1.8f, 1, c.lv % 5,       Color.white),
                        (true,  "荒原恶狼",                       c.lv,     -3.0f, -2.4f, 0, 0,              c.wolfCol),
                        (true,  "凶悍猎狼",                       c.lv,      2.6f, -2.6f, 0, 0,              c.wolfCol),
                    }, malePrefab, femalePrefab, wolfPrefab, weapons);
            }

            // ==================== I. 18 REGIONAL FRONTIER SETTLEMENTS, HIGHWAY DRESSING, BIOME RUINS & 212 FOREST GROVES ====================
            var settleRoot = new GameObject("V26_FrontierSettlements_18").transform; settleRoot.SetParent(root.transform, false);
            var roadRoot   = new GameObject("V26_HighwayCorridors_22").transform;   roadRoot.SetParent(root.transform, false);
            var sigRoot    = new GameObject("V26_BiomeSignatureRuins").transform;   sigRoot.SetParent(root.transform, false);

            int settlements = BuildRegionalFrontierSettlements(terrain, settleRoot, chestRoot, groveRoot);
            int highwayProps = DressAllAdventureHighways(terrain, roadRoot, groveRoot);
            int biomeSignatures = PopulateBiomeLandscapeSignatures(terrain, sigRoot, chestRoot);
            int groveTrees = PopulateNaturalForestGroves(terrain, groveRoot);

            // ==================== J. V17/V20/V26 FULL-MAP EMPTY-FLATLAND SWEEPER & FUN GAMEPLAY SYSTEMS ====================
            var funRoot = new GameObject("V17_InteractiveGameplay_Barrels_Updrafts_Sectors").transform;
            funRoot.SetParent(root.transform, false);

            // 1. Place red chain-reacting Explosive Fire Barrels in EVERY existing enemy camp!
            int totalBarrels = EquipExistingCampsWithExplosiveBarrels(terrain, funRoot);
            // 2. Place signature Emerald Wind-Updraft launchpads right near iconic landmarks + Windmill/Gate!
            int totalUpdrafts = SpawnSignatureLandmarkUpdrafts(terrain, funRoot, out int totalSkyRings);
            // 3. Sweep EVERY sector across the ENTIRE 7260m (52.71 km2) mega-continent (10 handcrafted archetypes!) so ZERO empty flatlands remain!
            var sweepStats = AutoFillAllEmptyFlatlandsWithFunContent(
                terrain, funRoot, campsRoot, chestRoot, groveRoot,
                malePrefab, femalePrefab, wolfPrefab, weapons);

            // 4. R16: 12 Walled Frontier Tavern-Fairs & Garrison Outposts + 32 Canon Wilderness NPCs (40 total w/ TownHub)
            var outpostStats = BuildWildernessFrontierOutpostsAndNpcs(terrain, archRoot, weapons);

            // 5. R24: 120+ BOTW Interactive Collectibles, 36 Archery Puzzle Targets & 24 Ice-Sealed Treasure Shrines!
            var botwStats = PopulateBOTWCollectiblesAndPuzzles(terrain, funRoot, chestRoot);

            AssetDatabase.SaveAssets();
            Debug.Log($"🏡 [V26 五十二平方公里超大世界构建完成] 边疆村镇要塞={settlements} | 特色微地标={pois} | 边疆驿站酒馆={outpostStats.outposts} | 野外功能NPC={outpostStats.npcs} | 官道驿站路灯拱门={highwayProps} | 生态奇观遗迹={biomeSignatures} | 自动填充平地据点={sweepStats.sectors} | 炸药桶={totalBarrels + sweepStats.barrels} | 上升气流={totalUpdrafts + sweepStats.updrafts} | 高空风环={totalSkyRings + sweepStats.rings} | 治愈灵泉={sweepStats.springs} | 补盲树木={groveTrees + sweepStats.trees}棵 | BOTW谜题收集(射箭靶={botwStats.targets}, 冰封宝箱={botwStats.iceChests}, 高处收集={botwStats.collectibles})！");
        }

        // ==================== MICRO-LANDMARK BUILDERS ====================
        private static void BuildSpinningWindmillFarmstead(Terrain terrain, Transform parent, Transform chestParent, string label, float x, float z, float yaw)
        {
            Vector3 pos = ZhongshengWorldBuilder.FindSafeDryLand(terrain, x, z);
            var root = new GameObject($"POI_Windmill_{label}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            string millAsset = (Mathf.Abs(Mathf.RoundToInt(x)) % 2 == 0)
                ? $"{MasterModelLibrary.Village}/Mill.glb"
                : $"{MasterModelLibrary.RTS}/Windmill_SecondAge.glb";
            var millObj = MasterModelLibrary.PlaceFittedModel(millAsset, root.transform, Vector3.zero, 0f, 13.5f, 10.5f, 0.35f, true, false, true, 0.008f);
            if (millObj != null)
            {
                // Rotate blades child if present, otherwise add subtle sail hub spin
                var spin = millObj.GetComponentInChildren<Transform>();
                foreach (Transform t in millObj.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.ToLowerInvariant().Contains("blade") || t.name.ToLowerInvariant().Contains("sail") || t.name.ToLowerInvariant().Contains("wheel"))
                    {
                        t.gameObject.AddComponent<SpinningWindmillBlade>().degreesPerSecond = 24f;
                        break;
                    }
                }
            }

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Stable.glb", root.transform, new Vector3(7.2f, 0f, -1.2f), -20f, 5.8f, 7.2f, 0.25f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Hay.glb",    root.transform, new Vector3(-4.2f, 0f, 1.4f), 18f, 1.6f, 2.5f, 0.06f, true, false, false, 0.012f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Cart.glb",   root.transform, new Vector3(-4.8f, 0f, -1.4f), 42f, 1.8f, 3.2f, 0.06f, true, false, false, 0.012f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Fence.glb",  root.transform, new Vector3(-3.4f, 0f, 4.1f), 0f, 1.25f, 5.2f, 0.05f, false, false, false, 0.012f);

            // Preserve explicit V23 FenceWallCollider
            var fenceWall = new GameObject("FenceWallCollider");
            fenceWall.transform.SetParent(root.transform, false);
            fenceWall.transform.localPosition = new Vector3(-3.4f, 0.58f, 4.1f);
            fenceWall.AddComponent<BoxCollider>().size = new Vector3(5.1f, 1.25f, 0.24f);

            SpawnBonusChest(chestParent, pos + root.transform.rotation * new Vector3(3.6f, 0.15f, 2.8f), $"tr_wm_{Mathf.RoundToInt(x)}", $"{label}储藏箱");
            root.AddComponent<GrassExclusionZone>().radius = 5.2f;
        }

        private static void BuildRoadsideWatchtower(Terrain terrain, Transform parent, Transform chestParent, string label, float x, float z, float yaw)
        {
            Vector3 pos = ZhongshengWorldBuilder.FindSafeDryLand(terrain, x, z);
            var root = new GameObject($"POI_Watchtower_{label}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            string asset = (Mathf.Abs(Mathf.RoundToInt(x + z)) % 2 == 0)
                ? $"{MasterModelLibrary.RTS}/WatchTower_SecondAge_Level3.glb"
                : $"{MasterModelLibrary.RTS}/WatchTower_FirstAge_Level3.glb";
            MasterModelLibrary.PlaceFittedModel(asset, root.transform, Vector3.zero, 0f, 11.5f, 6.2f, 0.3f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Bonfire_Lit.glb", root.transform, new Vector3(2.8f, 0f, 2.6f), 0f, 0.7f, 1.4f, 0.05f, false, false, false, 0.015f);

            SpawnBonusChest(chestParent, pos + root.transform.rotation * new Vector3(-2.6f, 0.15f, 2.8f), $"tr_tw_{Mathf.RoundToInt(x)}_{Mathf.RoundToInt(z)}", $"{label}守望宝箱");
            root.AddComponent<GrassExclusionZone>().radius = 3.8f;
        }

        private static void BuildAncientStoneArchway(Terrain terrain, Transform parent, Transform chestParent, string label, float x, float z, float yaw)
        {
            Vector3 pos = ZhongshengWorldBuilder.FindSafeDryLand(terrain, x, z);
            var root = new GameObject($"POI_Archway_{label}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Dungeon}/Column_Broken.glb", root.transform, new Vector3(-3.8f, 0f, 0f), 15f, 7.5f, 3.2f, 0.25f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Dungeon}/Column_Broken2.glb", root.transform, new Vector3( 3.8f, 0f, 0f), -25f, 7.5f, 3.2f, 0.25f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Dungeon}/Column_Broken.glb", root.transform, new Vector3(-6.4f, 0f, 1.4f), 25f, 4.5f, 2.8f, 0.2f, true, false, true, 0.01f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Dungeon}/Column_Broken2.glb", root.transform, new Vector3( 6.4f, 0f, -1.2f), -40f, 3.8f, 2.8f, 0.2f, true, false, true, 0.01f);

            SpawnBonusChest(chestParent, pos + root.transform.rotation * new Vector3(2.2f, 0.15f, 2.4f), $"tr_ar_{Mathf.RoundToInt(x)}_{Mathf.RoundToInt(z)}", $"{label}古迹秘箱");
            root.AddComponent<GrassExclusionZone>().radius = 4.6f;
        }

        /// <summary>
        /// Steps radially outward from Blue Creek Lake center (0, 260) along angleDeg until hitting the EXACT
        /// water surface contour (WaterLevel + 0.30m), placing the dock & boat right at the shoreline!
        /// </summary>
        private static void BuildWaterlineLakesideBoathouse(Terrain terrain, Transform parent, string label, float angleDeg)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            float dx = Mathf.Cos(rad);
            float dz = Mathf.Sin(rad);
            float baseY = terrain.transform.position.y;
            float waterY = GameCatalog.WaterLevel;

            float shoreDist = 175f;
            for (float r = 80f; r <= 275f; r += 1.5f)
            {
                float sx = dx * r;
                float sz = 260f + dz * r;
                float h = terrain.SampleHeight(new Vector3(sx, 0f, sz)) + baseY;
                if (h >= waterY + 0.30f)
                {
                    shoreDist = r + 2.4f;
                    break;
                }
            }

            Vector3 pos = new Vector3(dx * shoreDist, waterY + 0.35f, 260f + dz * shoreDist);
            float yaw = Mathf.Atan2(-dx, -dz) * Mathf.Rad2Deg;
            CreateBoathouseObject(parent, label, pos, yaw);
        }

        private static void BuildIslandShoreBoathouse(Terrain terrain, Transform parent, string label, float islandX, float islandZ, float seaX, float seaZ)
        {
            Vector2 dir = new Vector2(seaX - islandX, seaZ - islandZ);
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
            dir.Normalize();
            float baseY = terrain.transform.position.y;
            float waterY = GameCatalog.WaterLevel;

            float shoreDist = 28f;
            for (float r = 12f; r <= 68f; r += 1.5f)
            {
                float sx = islandX + dir.x * r;
                float sz = islandZ + dir.y * r;
                float h = terrain.SampleHeight(new Vector3(sx, 0f, sz)) + baseY;
                if (h <= waterY + 0.35f)
                {
                    shoreDist = Mathf.Max(8f, r - 2.4f);
                    break;
                }
            }
            Vector3 pos = new Vector3(islandX + dir.x * shoreDist, waterY + 0.35f, islandZ + dir.y * shoreDist);
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            CreateBoathouseObject(parent, label, pos, yaw);
        }

        private static void CreateBoathouseObject(Transform parent, string label, Vector3 pos, float yaw)
        {
            var root = new GameObject($"POI_Boathouse_{label}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.RTS}/Port_SecondAge_Level3.glb", root.transform, new Vector3(0f, -0.45f, 1.5f), 0f, 6.2f, 10.5f, 0.25f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Ships}/BoatWSail.glb", root.transform, new Vector3(4.2f, -0.45f, 7.8f), 25f, 4.2f, 7.5f, 0f, true, false, true, 0.01f);

            root.AddComponent<GrassExclusionZone>().radius = 4.6f;
        }

        private static void BuildCliffsidePavilion(Terrain terrain, Transform parent, Transform chestParent, string label, float x, float z)
        {
            Vector3 pos = ZhongshengWorldBuilder.FindSafeDryLand(terrain, x, z);
            var root = new GameObject($"POI_Pavilion_{label}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            string asset = $"{MasterModelLibrary.Village}/Gazebo.glb";
            MasterModelLibrary.PlaceFittedModel(asset, root.transform, Vector3.zero, 20f, 6.2f, 6.5f, 0.25f, true, false, true, 0.008f);

            SpawnBonusChest(chestParent, pos + new Vector3(2.2f, 0.15f, 2.2f), $"tr_pv_{Mathf.RoundToInt(x)}", $"{label}供奉宝箱");
            root.AddComponent<GrassExclusionZone>().radius = 4.5f;
        }

        private static void BuildObsidianOutpost(Terrain terrain, Transform parent, Transform chestParent, string label, float x, float z)
        {
            Vector3 pos = ZhongshengWorldBuilder.FindSafeDryLand(terrain, x, z);
            var root = new GameObject($"POI_ObsidianKeep_{label}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/Tower.glb", root.transform, new Vector3(-2.4f, 0f, -2.0f), 15f, 10.5f, 5.5f, 0.3f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_Cluster.glb", root.transform, new Vector3(2.5f, 0f, -1.8f), -25f, 5.2f, 4.0f, 0.2f, true, true, true, 0.009f, new Color(0.34f, 0.44f, 0.46f, 1f));
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/FireTorch01_Art.glb", root.transform, new Vector3(-1.2f, 0f, 2.8f), 0f, 2.8f, 1.4f, 0.1f, true, false, false, 0.012f);

            SpawnBonusChest(chestParent, pos + new Vector3(2.2f, 0.15f, 1.8f), $"tr_ob_{Mathf.RoundToInt(x)}", $"{label}黑曜宝箱");
            root.AddComponent<GrassExclusionZone>().radius = 6.2f;
        }

        private static void BuildMegalithStoneCircle(Terrain terrain, Transform parent, Transform chestParent, string label, float x, float z)
        {
            Vector3 pos = ZhongshengWorldBuilder.FindSafeDryLand(terrain, x, z);
            var root = new GameObject($"POI_Megalith_{label}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_Base.glb", root.transform, Vector3.zero, 0f, 2.6f, 5.2f, 0.15f, true, false, true, 0.008f, new Color(0.36f, 0.46f, 0.48f, 1f));

            for (int i = 0; i < 6; i++)
            {
                float a = i * (Mathf.PI * 2f / 6f);
                float sx = Mathf.Cos(a) * 8.4f, sz = Mathf.Sin(a) * 8.4f;
                string col = (i % 2 == 0) ? $"{MasterModelLibrary.Dungeon}/Column_Broken.glb" : $"{MasterModelLibrary.Dungeon}/Column_Broken2.glb";
                MasterModelLibrary.PlaceFittedModel(col, root.transform, new Vector3(sx, 0f, sz), -a * Mathf.Rad2Deg, i % 2 == 0 ? 5.6f : 4.2f, 2.8f, 0.25f, true, false, true, 0.009f);
            }

            SpawnBonusChest(chestParent, pos + new Vector3(0f, 0.15f, 3.2f), $"tr_mg_{Mathf.RoundToInt(x)}_{Mathf.RoundToInt(z)}", $"{label}灵石宝箱");
            root.AddComponent<GrassExclusionZone>().radius = 3.2f;
        }

        private static void SpawnBonusChest(Transform parent, Vector3 worldPos, string id, string chestName)
        {
            var go = ZhongshengWorldBuilder.PlacePropWithLOD(ChestPath, parent, worldPos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), 1.55f, 52f, addCollider: true);
            if (go == null) return;
            go.name = $"BonusChest_{id}";
            var comp = go.AddComponent<SpiritTreasure>();
            comp.treasureId = id;
            comp.treasureName = chestName;
            comp.lore = "探索野外特色建筑与高处攀爬发现的珍稀宝藏！";
            ZhongshengWorldBuilder.AddSoftParticles(go.transform, new Vector3(0f, 0.65f, 0f), new Color(1.9f, 1.45f, 0.35f), 0.6f, 6f);
        }

        // ==================== V20/V26: 18 REGIONAL FRONTIER SETTLEMENTS / FORTIFIED VILLAGES ====================
        private static readonly Vector2[] FrontierSettlementCenters =
        {
            new Vector2(   24f,   745f), // 1. Mirror Sea South Harbor Village
            new Vector2(  380f,  1040f), // 2. Mirror Sea East Pine Island Village
            new Vector2(  760f,    88f), // 3. Dragonspine Autumn Courier Village
            new Vector2( 1080f,  -760f), // 4. Dragonspine South Windmill Hamlet
            new Vector2(  520f, -1080f), // 5. Glacier Crown East Frost Bastion
            new Vector2( -232f,  -740f), // 6. Glacier Mid-Pass Alpine Waystation
            new Vector2( -760f,    68f), // 7. Sunken Colossus Desert Caravan Fort
            new Vector2(-1080f,   840f), // 8. Obsidian Rift Expedition Bastion
            // V26 Ultra-Frontier 10 Outer Continent Settlements (7260m x 7260m!):
            new Vector2(    0f,  1860f), // 9. Celestial Sea South Strait Harbor
            new Vector2( -920f,  2420f), // 10. Celestial Sea Coral Island Village
            new Vector2(  960f,  2460f), // 11. Celestial Sea Jade Island Village
            new Vector2( 2420f,  2260f), // 12. NE Jade Blossom Peak Village
            new Vector2( 2420f, -2180f), // 13. SE Jade Windmill Ridge Hamlet
            new Vector2( 1980f,  -680f), // 14. East Jade Valley Courier Town
            new Vector2( 1260f, -2520f), // 15. SE Abyssal Glacier Frost Bastion
            new Vector2(-1460f, -2480f), // 16. SW Polar Eternal Snow Camp
            new Vector2(-2360f,  2240f), // 17. NW Starfall Obsidian Fortress
            new Vector2(-2380f, -2220f), // 18. SW Crimson Caldera Caravan Fort
        };

        private static int BuildRegionalFrontierSettlements(Terrain terrain, Transform parent, Transform chestRoot, Transform groveRoot)
        {
            var specs = new (string name, Vector2 xz, int theme, float yaw)[]
            {
                ("镜海南港渔村",     FrontierSettlementCenters[0],  0,  180f),
                ("镜海东松渔寨",     FrontierSettlementCenters[1],  0,  -95f),
                ("龙脊金秋山驿村",   FrontierSettlementCenters[2],  1,  -85f),
                ("龙脊南麓风车庄",   FrontierSettlementCenters[3],  1,   35f),
                ("冰冠东岭霜牙寨",   FrontierSettlementCenters[4],  2,   20f),
                ("冰冠中道雪原驿",   FrontierSettlementCenters[5],  2,  175f),
                ("焚天裂谷黑曜堡",   FrontierSettlementCenters[6],  3,   85f),
                ("熔岩北原远征寨",   FrontierSettlementCenters[7],  3,  140f),
                // V26 Outer +10:
                ("极北沧溟南港镇",   FrontierSettlementCenters[8],  0,  180f),
                ("极北珊瑚灵屿村",   FrontierSettlementCenters[9],  0,   65f),
                ("极北青松星岛寨",   FrontierSettlementCenters[10], 0, -110f),
                ("东极樱岚山林村",   FrontierSettlementCenters[11], 1, -135f),
                ("东极疾风麦浪庄",   FrontierSettlementCenters[12], 1,   45f),
                ("青岚山谷商驿镇",   FrontierSettlementCenters[13], 1,  -90f),
                ("永冻东岭霜哨堡",   FrontierSettlementCenters[14], 2,   15f),
                ("极夜雪原冰渊营",   FrontierSettlementCenters[15], 2,  -25f),
                ("西极星陨黑曜堡",   FrontierSettlementCenters[16], 3,  135f),
                ("赤渊南谷烈焰寨",   FrontierSettlementCenters[17], 3,   45f),
            };

            float baseY = terrain.transform.position.y;
            for (int i = 0; i < specs.Length; i++)
            {
                var sp = specs[i];
                Vector3 center = ZhongshengWorldBuilder.FindSafeDryLand(terrain, sp.xz.x, sp.xz.y);
                var root = new GameObject($"Settlement_{sp.name}");
                root.transform.SetParent(parent, false);
                root.transform.position = center;
                Quaternion baseRot = Quaternion.Euler(0f, sp.yaw, 0f);

                // 5 Grounded CC0 Village Buildings arranged around a sunlit central square!
                var houses = new (Vector3 off, string asset, float targetH, float maxFoot, float hYaw)[]
                {
                    (new Vector3(  0.0f, 0f, -11.5f), i % 2 == 0 ? $"{MasterModelLibrary.Village}/Inn.glb" : $"{MasterModelLibrary.RTS}/TownCenter_SecondAge_Level3.glb", 9.6f, 11.5f, 0f),
                    (new Vector3(-11.5f, 0f,  -2.5f), $"{MasterModelLibrary.Village}/House_1.glb", 7.4f, 8.2f, 78f),
                    (new Vector3( 11.8f, 0f,  -1.8f), $"{MasterModelLibrary.Village}/Blacksmith.glb", 7.6f, 8.8f, -82f),
                    (new Vector3( -9.2f, 0f,   9.5f), $"{MasterModelLibrary.Village}/House_2.glb", 6.8f, 7.6f, 132f),
                    (new Vector3( 10.2f, 0f,   9.8f), $"{MasterModelLibrary.Village}/House_4.glb", 7.2f, 7.8f, -128f),
                };
                for (int h = 0; h < houses.Length; h++)
                {
                    var hs = houses[h];
                    Vector3 worldOff = baseRot * hs.off;
                    float hy = terrain.SampleHeight(center + worldOff) + baseY - center.y;
                    Vector3 lp = new Vector3(worldOff.x, hy, worldOff.z);
                    MasterModelLibrary.PlaceFittedModel(hs.asset, root.transform, lp, sp.yaw + hs.hYaw, hs.targetH, hs.maxFoot, 0.25f, true, false, true, 0.006f);
                }

                // Village Gateway Arch & Watchtower & Market Stall
                Vector3 gateOff = baseRot * new Vector3(0f, 0f, 14.5f);
                float gy = terrain.SampleHeight(center + gateOff) + baseY - center.y;
                if (sp.theme == 1)
                {
                    MasterModelLibrary.BuildCleanVermilionTorii(root.transform, new Vector3(gateOff.x, gy, gateOff.z), sp.yaw, 7.2f, 6.8f);
                }
                else
                {
                    string gateAsset = (sp.theme == 3) ? $"{MasterModelLibrary.Dungeon}/Entrance2.glb" : $"{MasterModelLibrary.Modular}/TallWallEntrance.glb";
                    MasterModelLibrary.PlaceFittedModel(gateAsset, root.transform, new Vector3(gateOff.x, gy, gateOff.z), sp.yaw, 7.2f, 9.2f, 0.25f, true, false, true, 0.006f);
                }

                Vector3 twOff = baseRot * new Vector3(16.5f, 0f, -12.5f);
                float twY = terrain.SampleHeight(center + twOff) + baseY - center.y;
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.RTS}/WatchTower_FirstAge_Level3.glb", root.transform, new Vector3(twOff.x, twY, twOff.z), sp.yaw, 12.0f, 6.2f, 0.3f, true, false, true, 0.005f);

                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/MarketStand_1.glb", root.transform, new Vector3(-3.8f, 0f, 1.8f), 15f, 3.6f, 4.4f, 0.1f, true, false, false, 0.01f);
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Crate.glb", root.transform, new Vector3(3.6f, 0f, 2.2f), 20f, 1.1f, 1.3f, 0.05f, true, false, false, 0.012f);
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Well.glb", root.transform, new Vector3(0.4f, 0f, 2.8f), 0f, 3.2f, 3.2f, 0.1f, true, false, true, 0.01f);

                if (sp.theme == 2)
                {
                    MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_Cluster.glb", root.transform, new Vector3(-16.5f, 0f, -9.5f), 25f, 5.4f, 4.5f, 0.2f, true, true, true, 0.008f);
                }
                else if (sp.theme == 3)
                {
                    MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_Cluster.glb", root.transform, new Vector3(-15.5f, 0f, -11.0f), 0f, 6.8f, 4.2f, 0.2f, true, true, true, 0.008f, new Color(1.0f, 0.45f, 0.22f));
                }
                else
                {
                    MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Hay.glb", root.transform, new Vector3(5.8f, 0f, -3.5f), 22f, 1.5f, 2.4f, 0.05f, true, false, false, 0.012f);
                }

                // Ring of 8 lush framing trees outside the village courtyard!
                BiomeId b = GameCatalog.GetBiome(center);
                for (int t = 0; t < 8; t++)
                {
                    float ang = t * (Mathf.PI * 2f / 8f) + 0.3f;
                    float rad = 22.5f + (t % 2) * 5.5f;
                    float tx = center.x + Mathf.Cos(ang) * rad;
                    float tz = center.z + Mathf.Sin(ang) * rad;
                    float ty = terrain.SampleHeight(new Vector3(tx, 0f, tz)) + baseY;
                    if (ty < GameCatalog.WaterLevel + 1.2f || (sp.theme == 2 && ty > 68f)) continue;
                    Material tMat = (b == BiomeId.Dragonspine || b == BiomeId.JadeSwordPeaks) ? (t % 2 == 0 ? ZhongshengWorldBuilder._treeAutumnMat : ZhongshengWorldBuilder._treeEmeraldMat)
                                  : (b == BiomeId.SunkenColossus || b == BiomeId.CrimsonCaldera) ? ZhongshengWorldBuilder._treeAutumnMat
                                  : (b == BiomeId.MirrorSea || b == BiomeId.GlacierCrown || b == BiomeId.CelestialSea || b == BiomeId.AbyssalGlacier) ? ZhongshengWorldBuilder._treeJadeMat
                                  : ZhongshengWorldBuilder._treeEmeraldMat;
                    ZhongshengWorldBuilder.PlaceBOTWTree(groveRoot, new Vector3(tx, ty - 0.35f, tz), t * 49f, Random.Range(1.3f, 2.0f), tMat);
                }

                SpawnBonusChest(chestRoot, center + new Vector3(0f, 0.2f, -2.5f), $"tr_settle_{i}", $"{sp.name}村长秘宝箱");
                root.AddComponent<GrassExclusionZone>().radius = 12f;
            }
            return specs.Length;
        }

        // ==================== V20: AUTOMATED HIGHWAY CORRIDOR DRESSING (ALL 14 ROADS!) ====================
        private static int DressAllAdventureHighways(Terrain terrain, Transform parent, Transform groveRoot)
        {
            int count = 0;
            float baseY = terrain.transform.position.y;
            var roads = ZhongshengWorldBuilder.AdventureRoads;
            if (roads == null) return 0;

            Random.InitState(20264411);
            int globalStop = 0;
            for (int r = 0; r < roads.Length; r++)
            {
                var pts = roads[r];
                float accum = 36f;
                for (int s = 0; s < pts.Length - 1; s++)
                {
                    Vector2 a = pts[s], b = pts[s + 1];
                    Vector2 seg = b - a;
                    float segLen = seg.magnitude;
                    if (segLen < 1f) continue;
                    Vector2 dir = seg / segLen;
                    Vector2 right = new Vector2(dir.y, -dir.x);
                    float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;

                    float dist = accum;
                    float corridorStep = (r >= 14) ? 148f : 74f;
                    while (dist < segLen)
                    {
                        Vector2 p2 = a + dir * dist;
                        dist += corridorStep;
                        // Skip central town interior, outer landmark courtyards & lake water
                        if (p2.x > -46f && p2.x < 46f && p2.y > -78f && p2.y < 36f) continue;
                        if (new Vector2(p2.x - 1160f, p2.y - 60f).magnitude < 52f) continue;
                        if (new Vector2(p2.x + 240f, p2.y + 1120f).magnitude < 52f) continue;
                        if (new Vector2(p2.x + 1140f, p2.y - 80f).magnitude < 52f) continue;
                        if (new Vector2(p2.x, p2.y - 2680f).magnitude < 64f) continue;
                        if (new Vector2(p2.x - 2680f, p2.y - 120f).magnitude < 64f) continue;
                        if (new Vector2(p2.x + 280f, p2.y + 2660f).magnitude < 64f) continue;
                        if (new Vector2(p2.x + 2660f, p2.y - 140f).magnitude < 64f) continue;
                        float py = terrain.SampleHeight(new Vector3(p2.x, 0f, p2.y)) + baseY;
                        if (py < GameCatalog.WaterLevel + 1.4f || py > 138f) continue;

                        globalStop++;
                        BiomeId biome = GameCatalog.GetBiome(new Vector3(p2.x, py, p2.y));

                        // Every 3rd stop (~220m): CC0 Roadside Torii Portal / Temple Arch / Stone Entrance!
                        if (globalStop % 3 == 0)
                        {
                            if (biome == BiomeId.BlossomValley || biome == BiomeId.Dragonspine || biome == BiomeId.JadeSwordPeaks)
                            {
                                var gate = MasterModelLibrary.BuildCleanVermilionTorii(parent, new Vector3(p2.x, py, p2.y), yaw, 7.2f, 6.8f);
                                if (gate != null) gate.name = $"HighwayArch_{r}_{globalStop}";
                            }
                            else
                            {
                                string archAsset = $"{MasterModelLibrary.Dungeon}/Entrance2.glb";
                                var gate = MasterModelLibrary.PlaceFittedModel(archAsset, parent, new Vector3(p2.x, py, p2.y), yaw, 7.2f, 11.5f, 0.25f, true, false, true, 0.007f);
                                if (gate != null) gate.name = $"HighwayArch_{r}_{globalStop}";
                            }
                            count++;
                        }
                        else
                        {
                            // CC0 Ornate Roadside Lantern / Torch along the highway shoulder!
                            float side = (globalStop % 2 == 0) ? 1f : -1f;
                            Vector2 sp2 = p2 + right * (side * 6.2f);
                            float sy = terrain.SampleHeight(new Vector3(sp2.x, 0f, sp2.y)) + baseY;
                            if (sy >= GameCatalog.WaterLevel + 1.0f)
                            {
                                string lampAsset = (biome == BiomeId.SunkenColossus || biome == BiomeId.AncientRuins || biome == BiomeId.CrimsonCaldera || biome == BiomeId.ObsidianHighlands)
                                    ? $"{MasterModelLibrary.Tomb}/FireTorch01_Art.glb"
                                    : $"{MasterModelLibrary.Survival}/WoodenTorch_Fire.glb";
                                var post = MasterModelLibrary.PlaceFittedModel(lampAsset, parent, new Vector3(sp2.x, sy, sp2.y), yaw + (side > 0 ? -90f : 90f), 3.4f, 1.2f, 0.1f, true, false, false, 0.008f);
                                if (post != null) post.name = $"HighwayLantern_{r}_{globalStop}";
                                count++;
                            }
                        }

                        // Roadside framing trees + bushes along highway shoulders (keeps road deck clear!)
                        if (py <= 66f || (biome != BiomeId.GlacierCrown && biome != BiomeId.SnowPeaks && biome != BiomeId.AbyssalGlacier))
                        {
                            float tSide = (globalStop % 2 == 0) ? -1f : 1f;
                            Vector2 tp2 = p2 + right * (tSide * Random.Range(10.5f, 15.5f));
                            float ty = terrain.SampleHeight(new Vector3(tp2.x, 0f, tp2.y)) + baseY;
                            if (ty >= GameCatalog.WaterLevel + 1.4f && ty < 128f && new Vector2(tp2.x + 240f, tp2.y + 1120f).magnitude > 48f)
                            {
                                Material tMat = biome == BiomeId.BlossomValley ? ZhongshengWorldBuilder._treeBlossomMat
                                              : (biome == BiomeId.Dragonspine || biome == BiomeId.SunkenColossus || biome == BiomeId.AncientRuins || biome == BiomeId.CrimsonCaldera) ? ZhongshengWorldBuilder._treeAutumnMat
                                              : (biome == BiomeId.GlacierCrown || biome == BiomeId.SnowPeaks || biome == BiomeId.MirrorSea || biome == BiomeId.CelestialSea || biome == BiomeId.AbyssalGlacier) ? ZhongshengWorldBuilder._treeJadeMat
                                              : ZhongshengWorldBuilder._treeEmeraldMat;
                                ZhongshengWorldBuilder.PlaceBOTWTree(groveRoot, new Vector3(tp2.x, ty - 0.35f, tp2.y), Random.Range(0f, 360f), Random.Range(1.25f, 1.95f), tMat);
                                ZhongshengWorldBuilder.PlaceBOTWBush(groveRoot, new Vector3(tp2.x + Random.Range(-3f, 3f), ty - 0.1f, tp2.y + Random.Range(-3f, 3f)), Random.Range(0f, 360f), Random.Range(0.8f, 1.25f));
                            }
                        }
                    }
                    accum = dist - segLen;
                }
            }
            return count;
        }

        // ==================== V20: 96 BIOME-SIGNATURE LANDSCAPE RUINS, ICE SPIRES & AQUEDUCTS ====================
        private static int PopulateBiomeLandscapeSignatures(Terrain terrain, Transform parent, Transform chestRoot)
        {
            int placed = 0;
            float baseY = terrain.transform.position.y;
            Random.InitState(20267788);

            for (int i = 0; i < 390 && placed < 206; i++)
            {
                bool outerRing = placed >= 96;
                float wx = outerRing ? Random.Range(-3340f, 3340f) : Random.Range(-1410f, 1410f);
                float wz = outerRing ? Random.Range(-3340f, 3340f) : Random.Range(-1410f, 1410f);
                if (outerRing && Mathf.Abs(wx) < 1480f && Mathf.Abs(wz) < 1480f) continue;
                if (wx > -75f && wx < 75f && wz > -95f && wz < 55f) continue;
                if (new Vector2(wx, wz - 1080f).magnitude < 48f) continue;
                if (new Vector2(wx - 1160f, wz - 60f).magnitude < 54f) continue;
                if (new Vector2(wx + 240f, wz + 1120f).magnitude < 56f) continue;
                if (new Vector2(wx + 1140f, wz - 80f).magnitude < 56f) continue;
                if (new Vector2(wx, wz - 2680f).magnitude < 72f) continue;
                if (new Vector2(wx - 2680f, wz - 120f).magnitude < 72f) continue;
                if (new Vector2(wx + 280f, wz + 2660f).magnitude < 72f) continue;
                if (new Vector2(wx + 2660f, wz - 140f).magnitude < 72f) continue;
                bool nearSettle = false;
                for (int s = 0; s < FrontierSettlementCenters.Length; s++)
                    if (new Vector2(wx - FrontierSettlementCenters[s].x, wz - FrontierSettlementCenters[s].y).magnitude < 42f) { nearSettle = true; break; }
                if (nearSettle) continue;

                float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + baseY;
                BiomeId biome = GameCatalog.GetBiome(new Vector3(wx, wy, wz));

                // Allow sunken sea-arches in shallow CelestialSea / MirrorSea / LanxiLake water, otherwise dry land!
                bool isSeaArch = (biome == BiomeId.CelestialSea || biome == BiomeId.MirrorSea || biome == BiomeId.LanxiLake) && wy < GameCatalog.WaterLevel + 0.5f && wy > GameCatalog.WaterLevel - 7.5f;
                if (!isSeaArch && (wy < GameCatalog.WaterLevel + 1.8f || wy > 168f)) continue;

                var root = new GameObject($"BiomeSig_{biome}_{placed}");
                root.transform.SetParent(parent, false);
                root.transform.position = new Vector3(wx, isSeaArch ? GameCatalog.WaterLevel - 1.2f : wy, wz);
                root.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

                if (isSeaArch)
                {
                    MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Dungeon}/Entrance2.glb", root.transform, Vector3.zero, 0f, 10.5f, 11.0f, 0f, true, false, true, 0.005f);
                }
                else if (biome == BiomeId.GlacierCrown || biome == BiomeId.SnowPeaks || biome == BiomeId.AbyssalGlacier)
                {
                    string cry = (placed % 2 == 0) ? $"{MasterModelLibrary.Crystal}/Crystal_ClusterSurrounded.glb" : $"{MasterModelLibrary.Crystal}/Crystal_Cluster.glb";
                    MasterModelLibrary.PlaceFittedModel(cry, root.transform, Vector3.zero, 0f, Random.Range(7.5f, 10.5f), 7.2f, 0.3f, true, true, true, 0.006f, new Color(0.52f, 0.64f, 0.72f, 1f));
                }
                else if (biome == BiomeId.SunkenColossus || biome == BiomeId.AncientRuins || biome == BiomeId.ObsidianHighlands || biome == BiomeId.CrimsonCaldera)
                {
                    string rAsset = (placed % 3 == 0) ? $"{MasterModelLibrary.Tomb}/Column_Art.glb" : (placed % 3 == 1) ? $"{MasterModelLibrary.Tomb}/TempleArch02_Art.glb" : $"{MasterModelLibrary.Crystal}/Arc.glb";
                    MasterModelLibrary.PlaceFittedModel(rAsset, root.transform, Vector3.zero, 0f, 10.5f, 12.0f, 0.3f, true, false, true, 0.006f);
                }
                else if (biome == BiomeId.Dragonspine || biome == BiomeId.BlossomValley || biome == BiomeId.JadeSwordPeaks)
                {
                    if (placed % 2 == 0)
                        MasterModelLibrary.BuildCleanVermilionTorii(root.transform, Vector3.zero, 0f, 7.2f, 6.6f);
                    else
                        MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Gazebo.glb", root.transform, Vector3.zero, 0f, 7.6f, 8.2f, 0.25f, true, false, true, 0.006f);
                }
                else
                {
                    MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Dungeon}/Entrance.glb", root.transform, Vector3.zero, 0f, 7.5f, 8.5f, 0.25f, true, false, true, 0.006f);
                    MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_Small_01.glb", root.transform, new Vector3(0f, 0f, 1.5f), 25f, 3.2f, 2.5f, 0.1f, true, true, false, 0.01f, new Color(0.34f, 0.44f, 0.46f, 1f));
                }

                if (!isSeaArch && placed % 4 == 0)
                    SpawnBonusChest(chestRoot, new Vector3(wx, wy + 0.15f, wz) + root.transform.rotation * new Vector3(0f, 0f, 2.6f), $"tr_bsig_{placed}", $"{GetBiomeShortTag(biome)}奇观秘箱");

                placed++;
            }
            return placed;
        }

        // ==================== 136 NATURAL FOREST GROVES (ALL 12 REGIONS & TRANSITION VALLEYS!) ====================
        private static int PopulateNaturalForestGroves(Terrain terrain, Transform parent)
        {
            var groveCenters = new List<Vector2>
            {
                // Scenic hills around North Lake & East/West shores (Inner 50)
                new Vector2(-115f, 175f), new Vector2(-165f, 225f), new Vector2(-95f, 405f),  new Vector2(85f, 425f),
                new Vector2(185f, 355f),  new Vector2(245f, 185f),  new Vector2(165f, 125f),  new Vector2(-55f, 75f),
                new Vector2(-240f, 380f), new Vector2(-190f, 455f), new Vector2(-110f, 495f), new Vector2(-35f, 485f),
                new Vector2(135f, 485f),  new Vector2(240f, 445f),  new Vector2(295f, 345f),
                new Vector2(88f, -72f),   new Vector2(175f, -78f),  new Vector2(115f, -185f), new Vector2(58f, -175f),
                new Vector2(192f, -175f), new Vector2(142f, -265f), new Vector2(85f, -310f),  new Vector2(365f, -145f),
                new Vector2(415f, -55f),  new Vector2(295f, 195f),  new Vector2(210f, 115f),  new Vector2(445f, 225f),
                new Vector2(-25f, -135f), new Vector2(28f, -195f),  new Vector2(-62f, -245f), new Vector2(95f, -245f),
                new Vector2(175f, -225f), new Vector2(245f, -265f), new Vector2(18f, -325f),
                new Vector2(-88f, -52f),  new Vector2(-135f, -95f), new Vector2(-52f, -185f), new Vector2(-168f, -115f),
                new Vector2(-285f, 135f), new Vector2(-265f, -85f), new Vector2(-148f, 95f),  new Vector2(-245f, 195f),
                new Vector2(-185f, -185f),new Vector2(-255f, -155f),new Vector2(-335f, 65f),  new Vector2(-375f, 225f),
                new Vector2(345f, 365f),  new Vector2(478f, 345f),  new Vector2(375f, 478f),  new Vector2(475f, 485f),

                // V20 NEW 86 OUTER-CONTINENT & TRANSITION-BELT FOREST GROVES (Fills shot22, shot23 & all 4 frontier regions!)
                // North Transition Belt & Mirror Sea South Shores (shot22 foreground-mid!)
                new Vector2(-320f, 590f), new Vector2(-180f, 595f), new Vector2(-75f, 635f),  new Vector2(95f, 610f),
                new Vector2(225f, 590f),  new Vector2(345f, 635f),  new Vector2(490f, 610f),  new Vector2(615f, 540f),
                new Vector2(-460f, 640f), new Vector2(-290f, 705f), new Vector2(-140f, 720f), new Vector2(165f, 710f),
                new Vector2(315f, 735f),  new Vector2(465f, 745f),  new Vector2(620f, 790f),  new Vector2(-560f, 760f),
                // Mirror Sea Outer Shores & 4 Surrounding Islands
                new Vector2(-360f, 1020f),new Vector2(380f, 1040f), new Vector2(-190f, 1290f),new Vector2(230f, 1290f),
                new Vector2(-760f, 1050f),new Vector2(-720f, 1280f),new Vector2(760f, 1050f), new Vector2(740f, 1280f),
                new Vector2(-480f, 1410f),new Vector2(0f, 1440f),   new Vector2(480f, 1410f),
                // East Dragonspine Golden Highlands & Mountain Valleys
                new Vector2(580f, 320f),  new Vector2(640f, 160f),  new Vector2(620f, -40f),  new Vector2(610f, -240f),
                new Vector2(640f, -460f), new Vector2(790f, 440f),  new Vector2(860f, 220f),  new Vector2(880f, -60f),
                new Vector2(840f, -290f), new Vector2(880f, -520f), new Vector2(1020f, 560f), new Vector2(1060f, 340f),
                new Vector2(1040f, 140f), new Vector2(1020f, -160f),new Vector2(1060f, -420f),new Vector2(1180f, -560f),
                new Vector2(1260f, 280f), new Vector2(1280f, -120f),new Vector2(1260f, -420f),new Vector2(960f, -860f),
                // South Transition Valley & Glacier Crown Sub-Alpine Pine Foothills (shot23 foreground-mid!)
                new Vector2(55f, -455f),  new Vector2(185f, -485f), new Vector2(365f, -495f), new Vector2(510f, -560f),
                new Vector2(-65f, -540f), new Vector2(95f, -610f),  new Vector2(275f, -630f), new Vector2(460f, -720f),
                new Vector2(650f, -720f), new Vector2(-420f, -580f),new Vector2(-560f, -640f),new Vector2(-440f, -780f),
                new Vector2(150f, -810f), new Vector2(360f, -860f), new Vector2(680f, -940f), new Vector2(-660f, -880f),
                new Vector2(-880f, -760f),new Vector2(-840f, -1040f),new Vector2(840f, -1060f),new Vector2(40f, -960f),
                // West Sunken Colossus Desert Oases, Canyon Groves & Obsidian Foothills
                new Vector2(-560f, 420f), new Vector2(-620f, 180f), new Vector2(-590f, -80f), new Vector2(-610f, -320f),
                new Vector2(-780f, 560f), new Vector2(-820f, 260f), new Vector2(-810f, -180f),new Vector2(-790f, -460f),
                new Vector2(-980f, 640f), new Vector2(-960f, 260f), new Vector2(-960f, -120f),new Vector2(-980f, -480f),
                new Vector2(-1180f, 580f),new Vector2(-1240f, 280f),new Vector2(-1220f, -220f),new Vector2(-1180f, -620f),
                new Vector2(-1020f, -880f),new Vector2(-1280f, 860f),new Vector2(-720f, 860f),
                // V26 Ultra-Frontier +64 Outer Continent Forest Groves (7260m x 7260m!):
                // Celestial Sea 7 Islands & Coastlines
                new Vector2(0f, 1860f), new Vector2(-920f, 2420f), new Vector2(960f, 2460f), new Vector2(-1580f, 2860f),
                new Vector2(1620f, 2880f), new Vector2(380f, 3140f), new Vector2(-75f, 2680f), new Vector2(85f, 2680f),
                new Vector2(-480f, 1780f), new Vector2(480f, 1780f), new Vector2(-1820f, 2120f), new Vector2(1840f, 2140f),
                // East Jade Sword Peaks & Autumn Foothills
                new Vector2(1740f, 880f), new Vector2(1820f, 260f), new Vector2(1780f, -320f), new Vector2(1760f, -940f),
                new Vector2(2160f, 1640f), new Vector2(2240f, 860f), new Vector2(2180f, 180f), new Vector2(2160f, -540f),
                new Vector2(2220f, -1280f), new Vector2(2240f, -1880f), new Vector2(2560f, 1480f), new Vector2(2620f, 680f),
                new Vector2(2660f, -360f), new Vector2(2620f, -1080f), new Vector2(2960f, 820f), new Vector2(2980f, -240f),
                new Vector2(2920f, -1420f), new Vector2(2880f, 1940f), new Vector2(2880f, -2260f),
                // South Abyssal Glacier Sub-Alpine Pine Valleys
                new Vector2(420f, -1720f), new Vector2(-580f, -1760f), new Vector2(1180f, -1840f), new Vector2(-1320f, -1860f),
                new Vector2(220f, -2140f), new Vector2(-880f, -2180f), new Vector2(1420f, -2280f), new Vector2(-1620f, -2260f),
                new Vector2(720f, -2460f), new Vector2(-1040f, -2540f), new Vector2(1780f, -2580f), new Vector2(-1940f, -2580f),
                new Vector2(460f, -2960f), new Vector2(-780f, -3040f), new Vector2(1280f, -2980f), new Vector2(-1480f, -2960f),
                // West Crimson Caldera Canyon Oases & Red Sandstone Mesas
                new Vector2(-1760f, 920f), new Vector2(-1820f, 340f), new Vector2(-1780f, -360f), new Vector2(-1760f, -980f),
                new Vector2(-2180f, 1680f), new Vector2(-2220f, 840f), new Vector2(-2160f, 140f), new Vector2(-2180f, -640f),
                new Vector2(-2240f, -1380f), new Vector2(-2220f, -1920f), new Vector2(-2580f, 1460f), new Vector2(-2620f, 680f),
                new Vector2(-2640f, -380f), new Vector2(-2620f, -1120f), new Vector2(-2960f, 760f), new Vector2(-2980f, -320f),
                new Vector2(-2920f, -1440f), new Vector2(-2860f, 1980f), new Vector2(-2880f, -2280f)
            };

            int spawned = 0;
            Random.InitState(16202699);
            for (int g = 0; g < groveCenters.Count; g++)
            {
                Vector2 c = groveCenters[g];
                int treesInGrove = g < 50 ? 26 : g < 136 ? 20 : 15;
                for (int k = 0; k < treesInGrove; k++)
                {
                    float ang = k * (Mathf.PI * 2f / treesInGrove) + Random.Range(-0.35f, 0.35f);
                    float rad = g >= 136 ? Random.Range(8.0f, 30.0f) : Random.Range(3.0f, 25.0f);
                    float wx = c.x + Mathf.Cos(ang) * rad;
                    float wz = c.y + Mathf.Sin(ang) * rad;
                    if (wx > -42f && wx < 42f && wz > -74f && wz < 32f) continue;
                    if (new Vector2(wx, wz - 1080f).magnitude < 34f) continue;
                    if (new Vector2(wx - 1160f, wz - 60f).magnitude < 42f) continue;
                    if (new Vector2(wx + 240f, wz + 1120f).magnitude < 52f) continue;
                    if (new Vector2(wx + 1140f, wz - 80f).magnitude < 46f) continue;
                    if (new Vector2(wx, wz - 2680f).magnitude < 64f) continue;
                    if (new Vector2(wx - 2680f, wz - 120f).magnitude < 64f) continue;
                    if (new Vector2(wx + 280f, wz + 2660f).magnitude < 64f) continue;
                    if (new Vector2(wx + 2660f, wz - 140f).magnitude < 64f) continue;

                    float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
                    if (wy < GameCatalog.WaterLevel + 1.4f || wy > 142f) continue;

                    var b = GameCatalog.GetBiome(new Vector3(wx, wy, wz));
                    if ((b == BiomeId.GlacierCrown || b == BiomeId.SnowPeaks || b == BiomeId.AbyssalGlacier) && wy > 82f) continue;
                    Material mat = b == BiomeId.BlossomValley ? (k % 3 == 0 ? ZhongshengWorldBuilder._treeAutumnMat : ZhongshengWorldBuilder._treeBlossomMat)
                                 : b == BiomeId.CrimsonCaldera ? ZhongshengWorldBuilder._treeAutumnMat
                                 : (b == BiomeId.AncientRuins || b == BiomeId.SunkenColossus || b == BiomeId.Dragonspine || b == BiomeId.JadeSwordPeaks) ? (k % 3 == 0 ? ZhongshengWorldBuilder._treeAutumnMat : (k % 2 == 0 ? ZhongshengWorldBuilder._treeEmeraldMat : ZhongshengWorldBuilder._treeJadeMat))
                                 : (b == BiomeId.SnowPeaks || b == BiomeId.GlacierCrown || b == BiomeId.LanxiLake || b == BiomeId.MirrorSea || b == BiomeId.CelestialSea || b == BiomeId.AbyssalGlacier) ? ZhongshengWorldBuilder._treeJadeMat
                                 : (k % 9 == 0 ? ZhongshengWorldBuilder._treeAutumnMat : k % 2 == 0 ? ZhongshengWorldBuilder._treeJadeMat : ZhongshengWorldBuilder._treeEmeraldMat);

                    ZhongshengWorldBuilder.PlaceBOTWTree(parent, new Vector3(wx, wy - 0.35f, wz), Random.Range(0f, 360f), Random.Range(1.25f, 2.35f), mat);
                    if (k % 3 == 0)
                        ZhongshengWorldBuilder.PlaceBOTWBush(parent, new Vector3(wx + Random.Range(-3.2f, 3.2f), wy - 0.1f, wz + Random.Range(-3.2f, 3.2f)), Random.Range(0f, 360f), Random.Range(0.8f, 1.3f));
                    spawned++;
                }
            }
            return spawned;
        }

        // ==================== V17 FULL-MAP FUN GAMEPLAY BUILDERS & EMPTY-FLATLAND SWEEPER ====================
        private static int EquipExistingCampsWithExplosiveBarrels(Terrain terrain, Transform parent)
        {
            int count = 0;
            var camps = Object.FindObjectsByType<EnemyCampZone>(FindObjectsSortMode.None);
            for (int i = 0; i < camps.Length; i++)
            {
                var c = camps[i];
                if (c == null) continue;
                Vector3 baseP = c.transform.position;
                SpawnExplosiveBarrelCluster(terrain, parent, baseP + new Vector3(2.8f, 0f, -2.4f), 2);
                count += 2;
            }
            return count;
        }

        private static int SpawnSignatureLandmarkUpdrafts(Terrain terrain, Transform parent, out int ringsCount)
        {
            ringsCount = 0;
            var spots = new (string name, float x, float z, float dirDeg)[]
            {
                ("古镇东坡御风柱",     38f,   18f,   32f),
                ("麦坡风车上升气流",  112f, -118f,  155f),
                ("蓝溪南岸高空风场",  -42f,   98f,   15f),
                ("风鸣峡谷跃升风柱",  276f, -284f, -125f),
                ("赤砂神殿沙风柱",   -186f,   58f,  -45f),
                ("霜牙雪岭寒风柱",   -136f, -205f,   70f),
                ("落樱山道花风柱",    362f,  345f,   40f),
                ("镜海苍穹古塔气柱",  -22f,  1072f,  -65f),
                ("镜海西珊瑚岛风柱", -345f,  1022f,   12f),
                ("镜海东松岛跨海风柱", 368f, 1044f,  -75f),
                ("龙脊天柱剑阁御风柱",1148f,   96f,  135f),
                ("龙脊南麓风车气流",  1055f, -738f,  -45f),
                ("冰冠圣殿寒风上升柱", -196f,-1088f,   45f),
                ("冰冠东岭雪风柱",    495f,-1060f, -135f),
                ("巨像神殿苍穹风柱", -1098f,   44f,   95f),
                ("熔岩裂谷热风柱",   -1045f,  812f,   15f),
                ("北境大陆港风柱",      0f,  748f,    0f),
                // V26 Ultra-Frontier +10 Signature Wind Updraft Launchpads:
                ("极北摘星天阁海风柱", -28f, 2652f,  -45f),
                ("沧溟珊瑚灵屿飞翔柱",-895f, 2405f,   75f),
                ("沧溟青松海岛风柱",   940f, 2445f, -105f),
                ("东极万剑青霄御风柱",2642f,   95f,   30f),
                ("东极樱岚台花风柱",  2395f, 2245f, -150f),
                ("南极冰渊王座寒风柱",-245f,-2630f,   55f),
                ("永冻东哨堡极风柱",  1238f,-2502f, -135f),
                ("西极焚星金字塔热柱",-2620f, 118f,   85f),
                ("西极星陨黑曜炽风柱",-2335f,2215f, -165f),
                ("南极雪原冰渊滑翔柱",-1435f,-2460f,  35f),
            };
            for (int i = 0; i < spots.Length; i++)
            {
                var s = spots[i];
                Vector3 p = ZhongshengWorldBuilder.FindSafeDryLand(terrain, s.x, s.z);
                BuildWindUpdraftAndSkyRings(terrain, parent, s.name, p, s.dirDeg, $"v17_sig_{i}");
                ringsCount += 3;
            }
            return spots.Length;
        }

        private static (int sectors, int barrels, int updrafts, int rings, int springs, int trees) AutoFillAllEmptyFlatlandsWithFunContent(
            Terrain terrain, Transform funRoot, Transform campsRoot, Transform chestRoot, Transform groveRoot,
            GameObject malePrefab, GameObject femalePrefab, GameObject wolfPrefab, GameObject[] weapons)
        {
            // Collect ALL existing camps, landmarks & waypoints so we fill ONLY genuinely empty plains!
            var occupied = new List<Vector2>(128);
            foreach (var c in Object.FindObjectsByType<EnemyCampZone>(FindObjectsSortMode.None))
                occupied.Add(new Vector2(c.transform.position.x, c.transform.position.z));
            foreach (var w in Object.FindObjectsByType<SpiritWaypoint>(FindObjectsSortMode.None))
                occupied.Add(new Vector2(w.transform.position.x, w.transform.position.z));
            foreach (var u in Object.FindObjectsByType<WindUpdraftZone>(FindObjectsSortMode.None))
                occupied.Add(new Vector2(u.transform.position.x, u.transform.position.z));
            occupied.Add(new Vector2(0f, 1080f));
            occupied.Add(new Vector2(1160f, 60f));
            occupied.Add(new Vector2(-240f, -1120f));
            occupied.Add(new Vector2(-1140f, 80f));
            occupied.Add(new Vector2(0f, 2680f));
            occupied.Add(new Vector2(2680f, 120f));
            occupied.Add(new Vector2(-280f, -2660f));
            occupied.Add(new Vector2(-2660f, 140f));
            for (int s = 0; s < FrontierSettlementCenters.Length; s++)
                occupied.Add(FrontierSettlementCenters[s]);

            var tData = terrain.terrainData;
            Vector3 tPos = terrain.transform.position;
            float baseY = tPos.y;
            float invX = 1f / tData.size.x;
            float invZ = 1f / tData.size.z;

            int sectors = 0, barrels = 0, updrafts = 0, rings = 0, springs = 0, trees = 0;
            Random.InitState(17202688);

            // V26 3-Pass Mega-Continent Sweeper (ZERO empty plains across 52.71 km2 + disciplined perf budget!):
            // Pass 0: Inner Core (±576m) on 96m grid (minExcl 62m)
            // Pass 1: Mid Continent (±1480m) on 148m grid (minExcl 86m)
            // Pass 2: V26 Outer Continent (±3200m) on 320m grid (minExcl 205m, camps capped to 4/10 archetypes)
            for (int pass = 0; pass < 3; pass++)
            {
                int gridMax = pass == 0 ? 6 : 10;
                float stepM = pass == 0 ? 96f : (pass == 1 ? 148f : 320f);
                float minExcl = pass == 0 ? 62f : (pass == 1 ? 86f : 205f);

                for (int gz = -gridMax; gz <= gridMax; gz++)
                {
                    for (int gx = -gridMax; gx <= gridMax; gx++)
                    {
                        float wx = gx * stepM + Random.Range(-28f, 28f);
                        float wz = gz * stepM + Random.Range(-28f, 28f);

                        if (pass == 1 && Mathf.Abs(wx) < 580f && Mathf.Abs(wz) < 580f) continue;
                        if (pass == 2 && Mathf.Abs(wx) < 1480f && Mathf.Abs(wz) < 1480f) continue;
                        if (wx > -62f && wx < 62f && wz > -86f && wz < 48f) continue;

                        float nu = (wx - tPos.x) * invX;
                        float nv = (wz - tPos.z) * invZ;
                        if (nu < 0.04f || nu > 0.96f || nv < 0.04f || nv > 0.96f) continue;

                        float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + baseY;
                        if (wy < GameCatalog.WaterLevel + 2.2f || wy > 168f) continue;
                        if (tData.GetSteepness(nu, nv) > 25.5f) continue;

                        bool nearExisting = false;
                        for (int k = 0; k < occupied.Count; k++)
                        {
                            float dx = wx - occupied[k].x, dz = wz - occupied[k].y;
                            if (dx * dx + dz * dz < minExcl * minExcl) { nearExisting = true; break; }
                        }
                        if (nearExisting) continue;

                        occupied.Add(new Vector2(wx, wz));
                        Vector3 pos = new Vector3(wx, wy, wz);
                        BiomeId biome = GameCatalog.GetBiome(pos);
                        int lv = GetBiomeLevel(biome);
                        Color wTint = GetBiomeWolfTint(biome);
                        string bShort = GetBiomeShortTag(biome);

                        int archetype = Mathf.Abs(gx * 3 + gz * 5 + sectors) % 10;
                        sectors++;

                        if (archetype == 0)
                        {
                            BuildBanditStockadeProps(terrain, funRoot, pos, Random.Range(0f, 360f), false);
                            SpawnExplosiveBarrelCluster(terrain, funRoot, pos + new Vector3(1.6f, 0f, 1.4f), 3);
                            barrels += 3;
                            ZhongshengWorldBuilder.BuildEnemyCamp(campsRoot, terrain,
                                $"v17_outpost_{sectors}", $"{bShort}火药强盗哨", $"tr_v17_{sectors}", $"{bShort}火药哨金箱", 160 + lv * 10, wx, wz,
                                new (bool, string, int, float, float, int, int, Color)[]
                                {
                                    (false, $"{bShort}爆破头目", lv + 1, -2.5f,  2.2f, 4, (lv % 5) + 1, Color.white),
                                    (false, $"{bShort}劫匪刀手", lv,      2.8f,  2.0f, 1, lv % 5,       Color.white),
                                    (true,  $"{bShort}荒原猎狼", lv,     -2.8f, -2.5f, 0, 0,            wTint),
                                    (true,  $"{bShort}凶悍恶狼", lv,      2.5f, -2.4f, 0, 0,            wTint),
                                }, malePrefab, femalePrefab, wolfPrefab, weapons);
                        }
                        else if (archetype == 1)
                        {
                            BuildWindUpdraftAndSkyRings(terrain, funRoot, $"{bShort}御风气流", pos, Random.Range(0f, 360f), $"v17_sec_{sectors}");
                            updrafts++; rings += 3;
                            if (pass < 2)
                            {
                                ZhongshengWorldBuilder.BuildEnemyCamp(campsRoot, terrain,
                                    $"v17_wind_{sectors}", $"{bShort}风环守护群", $"tr_v17_{sectors}", $"{bShort}御风宝箱", 150 + lv * 10, wx + 11f, wz + 6f,
                                    new (bool, string, int, float, float, int, int, Color)[]
                                    {
                                        (false, $"{bShort}游侠伏兵", lv, -2.2f,  2.0f, 2, 1, Color.white),
                                        (true,  $"{bShort}疾风荒狼", lv,  2.4f, -1.8f, 0, 0, wTint),
                                        (true,  $"{bShort}迅捷猎狼", lv, -2.0f, -2.4f, 0, 0, wTint),
                                    }, malePrefab, femalePrefab, wolfPrefab, weapons);
                            }
                        }
                        else if (archetype == 2)
                        {
                            BuildMiniBossStoneArena(terrain, funRoot, pos, biome);
                            SpawnExplosiveBarrelCluster(terrain, funRoot, pos + new Vector3(-3.8f, 0f, 2.2f), 2);
                            barrels += 2;
                            ZhongshengWorldBuilder.BuildEnemyCamp(campsRoot, terrain,
                                $"v17_elite_{sectors}", $"{bShort}霸主石阵", $"tr_v17_{sectors}", $"{bShort}霸主王冠宝箱", 240 + lv * 15, wx, wz,
                                new (bool, string, int, float, float, int, int, Color)[]
                                {
                                    (false, $"👑 {bShort}精英战将", lv + 2,  0.0f,  2.6f, 4, 2, Color.white),
                                    (false, $"{bShort}重甲护卫",    lv + 1, -3.4f, -1.8f, 3, 5, Color.white),
                                    (true,  $"{bShort}巨型狼首",    lv + 1,  3.4f, -1.8f, 0, 0, wTint),
                                }, malePrefab, femalePrefab, wolfPrefab, weapons);
                        }
                        else if (archetype == 3)
                        {
                            BuildHealingSpiritSpringShrine(terrain, funRoot, chestRoot, $"{bShort}治愈灵泉", pos, $"tr_sp_{sectors}");
                            springs++;
                            if (pass < 2)
                            {
                                ZhongshengWorldBuilder.BuildEnemyCamp(campsRoot, terrain,
                                    $"v17_spring_{sectors}", $"{bShort}灵泉劫匪队", $"tr_v17_{sectors}", $"{bShort}灵泉战利箱", 160 + lv * 10, wx + 13f, wz - 8f,
                                    new (bool, string, int, float, float, int, int, Color)[]
                                    {
                                        (false, $"{bShort}掠夺者",   lv, -2.0f,  2.0f, 1, 0, Color.white),
                                        (false, $"{bShort}狂暴斧手", lv,  2.4f,  1.6f, 4, 5, Color.white),
                                        (true,  $"{bShort}嗜血野狼", lv,  0.0f, -2.6f, 0, 0, wTint),
                                    }, malePrefab, femalePrefab, wolfPrefab, weapons);
                            }
                        }
                        else if (archetype == 4)
                        {
                            BuildWildSignalBrazierSite(terrain, funRoot, pos, $"bz_v17_{sectors}", $"{bShort}荒野烽火台");
                            SpawnExplosiveBarrelCluster(terrain, funRoot, pos + new Vector3(3.4f, 0f, -2.6f), 2);
                            barrels += 2;
                            ZhongshengWorldBuilder.BuildEnemyCamp(campsRoot, terrain,
                                $"v17_brazier_{sectors}", $"{bShort}烽火狼盗巢", $"tr_v17_{sectors}", $"{bShort}烽火密宝箱", 170 + lv * 10, wx - 7f, wz + 7f,
                                new (bool, string, int, float, float, int, int, Color)[]
                                {
                                    (false, $"{bShort}守火恶徒", lv + 1, -2.4f,  2.0f, 3, 4, Color.white),
                                    (true,  $"{bShort}荒原头狼", lv + 1,  2.4f,  1.8f, 0, 0, wTint),
                                    (true,  $"{bShort}奔袭恶狼", lv,     -2.2f, -2.2f, 0, 0, wTint),
                                    (true,  $"{bShort}荒野狡狼", lv,      2.2f, -2.4f, 0, 0, wTint),
                                }, malePrefab, femalePrefab, wolfPrefab, weapons);
                        }
                        else if (archetype == 5)
                        {
                            BuildBanditStockadeProps(terrain, funRoot, pos, Random.Range(0f, 360f), true);
                            SpawnExplosiveBarrelCluster(terrain, funRoot, pos + new Vector3(-2.6f, 0f, -1.8f), 3);
                            barrels += 3;
                            ZhongshengWorldBuilder.BuildEnemyCamp(campsRoot, terrain,
                                $"v17_fort_{sectors}", $"{bShort}边陲木寨", $"tr_v17_{sectors}", $"{bShort}木寨金库箱", 185 + lv * 10, wx, wz,
                                new (bool, string, int, float, float, int, int, Color)[]
                                {
                                    (false, $"{bShort}寨主悍将", lv + 1, -2.2f,  2.4f, 4, 5, Color.white),
                                    (false, $"{bShort}木寨弓刀", lv,      2.8f,  2.0f, 2, 1, Color.white),
                                    (false, $"{bShort}巡寨狂徒", lv,     -2.8f, -2.2f, 1, 0, Color.white),
                                    (true,  $"{bShort}看寨猎犬", lv,      2.6f, -2.5f, 0, 0, wTint),
                                }, malePrefab, femalePrefab, wolfPrefab, weapons);
                        }
                        else if (archetype == 6)
                        {
                            // V20 NEW: Cozy Traveler Rest Waystation Pavilion + Crates + Lanterns + Treasure Chest!
                            BuildTravelerWaystationSite(funRoot, chestRoot, pos, Random.Range(0f, 360f), biome, $"tr_v20_ws_{sectors}", $"{bShort}荒野驿亭");
                        }
                        else if (archetype == 7)
                        {
                            // V20 NEW: Ancient Ruined Colonnade & Obelisk Shrine + Treasure Chest!
                            BuildAncientRuinColonnadeSite(funRoot, chestRoot, pos, Random.Range(0f, 360f), biome, $"tr_v20_rn_{sectors}", $"{bShort}古迹柱廊");
                        }
                        else if (archetype == 8)
                        {
                            // V20 NEW: Biome Crystal / Megalith Crag Outcrop + Glowing Core + Treasure Chest!
                            BuildBiomeCrystalCragSite(funRoot, chestRoot, pos, Random.Range(0f, 360f), biome, $"tr_v20_cr_{sectors}", $"{bShort}灵晶怪石");
                        }
                        else
                        {
                            // V20 NEW: Frontier Homestead Cabin w/ Warm Window, Fence & Hay Bales + Treasure Chest!
                            BuildFrontierHomesteadSite(funRoot, chestRoot, pos, Random.Range(0f, 360f), biome, $"tr_v20_hm_{sectors}", $"{bShort}边陲木屋");
                        }

                        int tCount = pass == 0 ? 5 : pass == 1 ? 6 : 4;
                        for (int t = 0; t < tCount; t++)
                        {
                            float ang = t * (Mathf.PI * 2f / tCount) + Random.Range(-0.4f, 0.4f);
                            float rad = Random.Range(16f, 34f);
                            float tx = wx + Mathf.Cos(ang) * rad;
                            float tz = wz + Mathf.Sin(ang) * rad;
                            float ty = terrain.SampleHeight(new Vector3(tx, 0f, tz)) + baseY;
                            if (ty < GameCatalog.WaterLevel + 1.5f || ty > 152f) continue;
                            if (new Vector2(tx + 240f, tz + 1120f).magnitude < 52f) continue;
                            if ((biome == BiomeId.GlacierCrown || biome == BiomeId.SnowPeaks || biome == BiomeId.AbyssalGlacier) && ty > 82f) continue;
                            Material tMat = biome == BiomeId.BlossomValley ? ZhongshengWorldBuilder._treeBlossomMat
                                          : (biome == BiomeId.AncientRuins || biome == BiomeId.SunkenColossus || biome == BiomeId.Dragonspine || biome == BiomeId.CrimsonCaldera || biome == BiomeId.JadeSwordPeaks) ? ZhongshengWorldBuilder._treeAutumnMat
                                          : (biome == BiomeId.SnowPeaks || biome == BiomeId.GlacierCrown || biome == BiomeId.MirrorSea || biome == BiomeId.CelestialSea || biome == BiomeId.AbyssalGlacier) ? ZhongshengWorldBuilder._treeJadeMat
                                          : (t % 3 == 0 ? ZhongshengWorldBuilder._treeAutumnMat : ZhongshengWorldBuilder._treeEmeraldMat);
                            ZhongshengWorldBuilder.PlaceBOTWTree(groveRoot, new Vector3(tx, ty - 0.35f, tz), Random.Range(0f, 360f), Random.Range(1.3f, 2.3f), tMat);
                            if (t % 3 == 0)
                                ZhongshengWorldBuilder.PlaceBOTWBush(groveRoot, new Vector3(tx + Random.Range(-3f, 3f), ty - 0.1f, tz + Random.Range(-3f, 3f)), Random.Range(0f, 360f), Random.Range(0.8f, 1.3f));
                            trees++;
                        }
                    }
                }
            }
            return (sectors, barrels, updrafts, rings, springs, trees);
        }

        private static void SpawnExplosiveBarrelCluster(Terrain terrain, Transform parent, Vector3 anchor, int count)
        {
            const string barrelPbrPath = "Assets/Art/TownProps/wooden_barrels_01/wooden_barrels_01.fbx";
            float baseY = terrain.transform.position.y;
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.15f;
                float r = (i == 0) ? 0f : 0.92f;
                float bx = anchor.x + Mathf.Cos(a) * r;
                float bz = anchor.z + Mathf.Sin(a) * r;
                float by = terrain.SampleHeight(new Vector3(bx, 0f, bz)) + baseY;

                var go = new GameObject("Explosive_Fire_Barrel");
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(bx, by, bz);

                var rends = new List<Renderer>(4);
                var fitted = MasterModelLibrary.PlaceFittedModel(
                    barrelPbrPath, go.transform, Vector3.zero, a * Mathf.Rad2Deg,
                    1.12f, 0.95f, 0.02f,
                    addCollider: true, useMeshCollider: false, castShadow: true, lodCullRelH: 0.012f,
                    tintOverride: new Color(0.84f, 0.28f, 0.20f, 1f));
                if (fitted != null)
                {
                    foreach (var mr in fitted.GetComponentsInChildren<Renderer>(true))
                        if (mr != null) rends.Add(mr);
                }
                else
                {
                    rends.Add(AddCustomMesh(go.transform, "BarrelBody", _cylMesh, _barrelRedMat, new Vector3(0f, 0.58f, 0f), Quaternion.identity, new Vector3(0.42f, 0.58f, 0.42f), true, false));
                }
                rends.Add(AddBox(go.transform, "FuseGlow", new Vector3(0f, 1.15f, 0f), new Vector3(0.14f, 0.14f, 0.14f), _amberGlowMat ?? _lanternGlowMat, 1f, false));
                go.AddComponent<ExplosiveBarrel>();
                if (fitted == null) AttachLOD(go, rends, 0.012f);
            }
        }

        private static void BuildWindUpdraftAndSkyRings(Terrain terrain, Transform parent, string label, Vector3 pos, float dirDeg, string idPrefix)
        {
            var root = new GameObject($"WindUpdraft_{label}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var rends = new List<Renderer>();

            // Low weathered dark-stone shrine plinth (no pale-grey saucer pad!)
            var darkPlinthMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Density_DarkWindPlinth.mat")
                ?? FallbackMat("Density_DarkWindPlinth", new Color(0.24f, 0.22f, 0.20f), null, false);
            rends.Add(AddCustomMesh(root.transform, "WindPedestal", _cylMesh, darkPlinthMat ?? _stoneMat, new Vector3(0f, -0.14f, 0f), Quaternion.identity, new Vector3(2.1f, 0.28f, 2.1f), true, true));
            // Soft rising spirit motes on stone wind-shrine base (no wireframe torus gizmo meshes!)
            var swirl = new GameObject("SwirlRings");
            swirl.transform.SetParent(root.transform, false);
            ZhongshengWorldBuilder.AddSoftParticles(root.transform, new Vector3(0f, 2.5f, 0f), new Color(0.32f, 1.5f, 1.05f), 2.0f, 10f);

            var zone = root.AddComponent<WindUpdraftZone>();
            zone.updraftName = label;
            zone.radius = 4.4f;
            zone.columnHeight = 32f;
            root.AddComponent<GrassExclusionZone>().radius = 3.8f;
            AttachLOD(root, rends, 0.006f);

            // Spawn 3 Spirit Glide Ring triggers with soft rising wind motes (no 1px wireframe torus gizmo!)
            Vector3 dir = Quaternion.Euler(0f, dirDeg, 0f) * Vector3.forward;
            float baseY = terrain.transform.position.y;
            float[] dists = { 19f, 40f, 62f };
            float[] heights = { 20f, 16f, 12f };
            for (int k = 0; k < 3; k++)
            {
                Vector3 rp = pos + dir * dists[k];
                float gy = terrain.SampleHeight(rp) + baseY;
                rp.y = Mathf.Max(pos.y + heights[k], gy + 9.5f);
                var rGo = new GameObject($"SkyGlideRing_{idPrefix}_{k}");
                rGo.transform.SetParent(parent, false);
                rGo.transform.position = rp;
                rGo.transform.rotation = Quaternion.LookRotation(dir);
                ZhongshengWorldBuilder.AddSoftParticles(rGo.transform, Vector3.zero, new Color(0.45f, 1.25f, 0.95f), 1.4f, 6f);
                var comp = rGo.AddComponent<ExplorationRing>();
                comp.ringId = $"{idPrefix}_r{k}";
                comp.ringName = $"{label} · 空中环 {k + 1}";
                comp.rewardStones = 60 + k * 20;
            }
        }

        private static void BuildMiniBossStoneArena(Terrain terrain, Transform parent, Vector3 pos, BiomeId biome)
        {
            var root = new GameObject("POI_MiniBossArena");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            for (int i = 0; i < 6; i++)
            {
                float a = i * (Mathf.PI * 2f / 6f);
                Vector3 lp = new Vector3(Mathf.Cos(a) * 9.5f, 0f, Mathf.Sin(a) * 9.5f);
                string col = (i % 2 == 0) ? $"{MasterModelLibrary.Dungeon}/Column_Broken.glb" : $"{MasterModelLibrary.Dungeon}/Column_Broken2.glb";
                MasterModelLibrary.PlaceFittedModel(col, root.transform, lp, i * 60f, i % 2 == 0 ? 5.2f : 3.8f, 2.8f, 0.25f, true, false, true, 0.008f);
                if (i % 2 == 0)
                    MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Tomb}/FireTorch01_Art.glb", root.transform, lp * 0.82f, 0f, 2.4f, 1.4f, 0.1f, true, false, false, 0.012f);
            }
            root.AddComponent<GrassExclusionZone>().radius = 5.5f;
        }

        private static void BuildHealingSpiritSpringShrine(Terrain terrain, Transform parent, Transform chestParent, string label, Vector3 pos, string chestId)
        {
            var root = new GameObject($"POI_SpiritSpring_{label}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var rends = new List<Renderer>();

            rends.Add(AddCustomMesh(root.transform, "SpringBasin", _cylMesh, _stoneMat,       new Vector3(0f, -0.45f, 0f), Quaternion.identity, new Vector3(4.6f, 0.70f, 4.6f), true, true));
            rends.Add(AddCustomMesh(root.transform, "SpringWater", _cylMesh, _springWaterMat, new Vector3(0f,  0.22f, 0f), Quaternion.identity, new Vector3(3.8f, 0.08f, 3.8f), false, false));
            for (int i = 0; i < 4; i++)
            {
                float a = i * (Mathf.PI * 0.5f) + 0.4f;
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Dungeon}/Column_Broken.glb", root.transform, new Vector3(Mathf.Cos(a) * 4.5f, 0f, Mathf.Sin(a) * 4.5f), i * 90f, 4.2f, 2.2f, 0.2f, true, false, true, 0.01f);
            }
            ZhongshengWorldBuilder.AddSoftParticles(root.transform, new Vector3(0f, 0.7f, 0f), new Color(0.25f, 2.2f, 1.85f), 2.0f, 9f);
            root.AddComponent<HealingSpiritSpring>().springName = label;
            SpawnBonusChest(chestParent, pos + new Vector3(4.2f, 0.25f, 4.2f), chestId, $"{label}秘宝");
            root.AddComponent<GrassExclusionZone>().radius = 5.2f;
            AttachLOD(root, rends, 0.008f);
        }

        private static void BuildWildSignalBrazierSite(Terrain terrain, Transform parent, Vector3 pos, string id, string label)
        {
            var root = new GameObject($"POI_WildBrazier_{id}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_Base.glb", root.transform, Vector3.zero, 0f, 1.35f, 2.6f, 0.15f, true, false, true, 0.009f, new Color(0.34f, 0.44f, 0.46f, 1f));
            var flame = new GameObject("FlameVFX");
            flame.transform.SetParent(root.transform, false);
            flame.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            ZhongshengWorldBuilder.AddSoftParticles(flame.transform, Vector3.zero, new Color(2.4f, 0.95f, 0.2f), 0.75f, 14f);
            var lt = flame.AddComponent<Light>();
            lt.type = LightType.Point; lt.color = new Color(1f, 0.62f, 0.2f); lt.range = 16f; lt.intensity = 3.2f; lt.shadows = LightShadows.None;

            var bz = root.AddComponent<SpiritBrazier>();
            bz.brazierId = id;
            bz.brazierName = label;
            bz.flameVfx = flame;
            bz.flameLight = lt;
            bz.SetIgnited(false);

            root.AddComponent<GrassExclusionZone>().radius = 4.2f;
        }

        private static void BuildBanditStockadeProps(Terrain terrain, Transform parent, Vector3 pos, float yaw, bool withTower)
        {
            var root = new GameObject(withTower ? "POI_FrontierStockade" : "POI_BanditBarricade");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Survival}/Tent.glb", root.transform, new Vector3(-3.8f, 0f, -3.5f), 35f, 3.2f, 5.2f, 0.2f, true, false, true, 0.01f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Fence.glb", root.transform, new Vector3(-4.2f, 0f, -5.2f), 0f, 1.8f, 6.2f, 0.1f, true, false, false, 0.01f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Modular}/Banner.glb", root.transform, new Vector3(-6.8f, 0f, -4.4f), 0f, 4.2f, 1.8f, 0.05f, false, false, false, 0.01f);

            if (withTower)
            {
                MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.RTS}/WatchTower_FirstAge_Level3.glb", root.transform, new Vector3(-5.6f, 0f, -2.8f), 0f, 7.6f, 4.4f, 0.25f, true, false, true, 0.008f);
            }

            root.AddComponent<GrassExclusionZone>().radius = 5.2f;
        }

        // ==================== V20 4 NEW NON-COMBAT EXPLORATION ARCHETYPES ====================
        private static void BuildTravelerWaystationSite(Transform parent, Transform chestParent, Vector3 pos, float yaw, BiomeId b, string chestId, string label)
        {
            var root = new GameObject($"POI_Waystation_{chestId}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Gazebo.glb", root.transform, Vector3.zero, 0f, 4.8f, 5.6f, 0.2f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Crate.glb",  root.transform, new Vector3(-2.6f, 0f, 1.6f), 20f, 1.0f, 1.3f, 0.04f, true, false, false, 0.012f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Bonfire_Lit.glb", root.transform, new Vector3(2.4f, 0f, 1.8f), 0f, 0.65f, 1.4f, 0.04f, false, false, false, 0.015f);
            SpawnBonusChest(chestParent, pos + root.transform.rotation * new Vector3(1.8f, 0.15f, 1.0f), chestId, $"{label}行囊箱");
            root.AddComponent<GrassExclusionZone>().radius = 4.2f;
        }

        private static void BuildAncientRuinColonnadeSite(Transform parent, Transform chestParent, Vector3 pos, float yaw, BiomeId b, string chestId, string label)
        {
            var root = new GameObject($"POI_RuinColonnade_{chestId}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Dungeon}/Entrance2.glb", root.transform, new Vector3(0f, 0f, -1.5f), 0f, 7.8f, 10.5f, 0.3f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Dungeon}/Column_Broken.glb", root.transform, new Vector3(-4.2f, 0f, 1.2f), 25f, 4.4f, 2.5f, 0.2f, true, false, true, 0.01f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_Small_01.glb", root.transform, new Vector3(0f, 0f, 0.6f), 0f, 2.4f, 2.2f, 0.1f, true, true, false, 0.01f, new Color(0.34f, 0.44f, 0.46f, 1f));
            SpawnBonusChest(chestParent, pos + root.transform.rotation * new Vector3(2.2f, 0.15f, 1.4f), chestId, $"{label}遗迹宝箱");
            root.AddComponent<GrassExclusionZone>().radius = 5.4f;
        }

        private static void BuildBiomeCrystalCragSite(Transform parent, Transform chestParent, Vector3 pos, float yaw, BiomeId b, string chestId, string label)
        {
            var root = new GameObject($"POI_CrystalCrag_{chestId}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Crystal}/Crystal_ClusterSurrounded.glb", root.transform, Vector3.zero, 15f, 6.2f, 5.2f, 0.25f, true, true, true, 0.008f, new Color(0.34f, 0.44f, 0.46f, 1f));
            SpawnBonusChest(chestParent, pos + root.transform.rotation * new Vector3(3.4f, 0.15f, 2.2f), chestId, $"{label}灵矿秘箱");
            root.AddComponent<GrassExclusionZone>().radius = 4.2f;
        }

        private static void BuildFrontierHomesteadSite(Transform parent, Transform chestParent, Vector3 pos, float yaw, BiomeId b, string chestId, string label)
        {
            var root = new GameObject($"POI_Homestead_{chestId}");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            string cabin = (b == BiomeId.Dragonspine || b == BiomeId.BlossomValley)
                ? $"{MasterModelLibrary.Village}/House_4.glb"
                : $"{MasterModelLibrary.Village}/House_2.glb";
            MasterModelLibrary.PlaceFittedModel(cabin, root.transform, Vector3.zero, 0f, 6.8f, 7.6f, 0.25f, true, false, true, 0.008f);
            MasterModelLibrary.PlaceFittedModel($"{MasterModelLibrary.Village}/Hay.glb", root.transform, new Vector3(-4.2f, 0f, 0.8f), 14f, 1.4f, 2.2f, 0.05f, true, false, false, 0.012f);
            SpawnBonusChest(chestParent, pos + root.transform.rotation * new Vector3(3.8f, 0.15f, 2.0f), chestId, $"{label}农舍宝箱");
            root.AddComponent<GrassExclusionZone>().radius = 4.6f;
        }

        private static int GetBiomeLevel(BiomeId b) => b switch
        {
            BiomeId.CrimsonCaldera => 14,
            BiomeId.AbyssalGlacier => 14,
            BiomeId.JadeSwordPeaks => 13,
            BiomeId.CelestialSea => 13,
            BiomeId.GlacierCrown => 11,
            BiomeId.SunkenColossus => 11,
            BiomeId.Dragonspine => 10,
            BiomeId.MirrorSea => 9,
            BiomeId.ObsidianHighlands => 8,
            BiomeId.SnowPeaks => 7,
            BiomeId.EmeraldCanyon => 7,
            BiomeId.BlossomValley => 6,
            BiomeId.AncientRuins => 6,
            BiomeId.LanxiLake => 5,
            _ => 4
        };

        private static string GetBiomeShortTag(BiomeId b) => b switch
        {
            BiomeId.CelestialSea => "沧溟",
            BiomeId.JadeSwordPeaks => "青岚",
            BiomeId.AbyssalGlacier => "永冻",
            BiomeId.CrimsonCaldera => "赤渊",
            BiomeId.MirrorSea => "镜海",
            BiomeId.Dragonspine => "龙脊",
            BiomeId.GlacierCrown => "冰冠",
            BiomeId.SunkenColossus => "焚天",
            BiomeId.ObsidianHighlands => "黑曜",
            BiomeId.SnowPeaks => "霜雪",
            BiomeId.EmeraldCanyon => "风鸣",
            BiomeId.BlossomValley => "落樱",
            BiomeId.AncientRuins => "赤砂",
            BiomeId.LanxiLake => "蓝溪",
            BiomeId.GiantForest => "苍翠",
            _ => "荒野"
        };

        private static Color GetBiomeWolfTint(BiomeId b) => b switch
        {
            BiomeId.CelestialSea => new Color(0.24f, 0.78f, 0.98f),
            BiomeId.JadeSwordPeaks => new Color(0.32f, 0.90f, 0.62f),
            BiomeId.AbyssalGlacier => new Color(0.76f, 0.92f, 1.00f),
            BiomeId.CrimsonCaldera => new Color(0.96f, 0.28f, 0.16f),
            BiomeId.MirrorSea => new Color(0.26f, 0.88f, 0.94f),
            BiomeId.Dragonspine => new Color(0.95f, 0.72f, 0.24f),
            BiomeId.GlacierCrown => new Color(0.84f, 0.96f, 1.0f),
            BiomeId.SunkenColossus => new Color(0.94f, 0.36f, 0.22f),
            BiomeId.ObsidianHighlands => new Color(0.88f, 0.32f, 0.18f),
            BiomeId.SnowPeaks => new Color(0.86f, 0.94f, 1.0f),
            BiomeId.EmeraldCanyon => new Color(0.45f, 0.86f, 0.58f),
            BiomeId.BlossomValley => new Color(0.95f, 0.58f, 0.66f),
            BiomeId.AncientRuins => new Color(0.92f, 0.58f, 0.34f),
            BiomeId.LanxiLake => new Color(0.46f, 0.78f, 0.88f),
            _ => new Color(0.74f, 0.64f, 0.48f)
        };

        // ==================== SHARED MESH & MATERIAL HELPERS ====================
        private static void AttachLOD(GameObject root, List<Renderer> rends, float relH)
        {
            if (rends == null || rends.Count == 0) return;
            var lg = root.AddComponent<LODGroup>();
            lg.SetLODs(new[] { new LOD(relH, rends.ToArray()) });
            lg.RecalculateBounds();
        }

        private static Renderer AddBox(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat, float uvM, bool col, Quaternion? rot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = GetBox(size, uvM);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = (size.y >= 1.8f || size.x >= 3.5f) ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            if (col) go.AddComponent<BoxCollider>().size = size;
            return mr;
        }

        private static Renderer AddCustomMesh(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Quaternion rot, Vector3 scale, bool col, bool shadow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            if (col)
            {
                if (mesh == _pyramidMesh || mesh == _crystalMesh || mesh == _cylMesh)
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
            _pyramidMesh = SaveMesh("Density_Pyramid", BuildPyramidMesh());
            _cylMesh = SaveMesh("Density_Cylinder", BuildCylinderMesh(12));
            _torusMesh = SaveMesh("Density_TorusRing", BuildTorusMesh(1.0f, 0.11f, 20, 8));
            _crystalMesh = SaveMesh("Density_Crystal", BuildCrystalMesh());
        }

        private static Mesh BuildCrystalMesh()
        {
            Vector3 top = new(0, 1.0f, 0), bot = new(0, -1.0f, 0);
            Vector3 e0 = new(0.55f, 0, 0), e1 = new(0, 0, 0.55f), e2 = new(-0.55f, 0, 0), e3 = new(0, 0, -0.55f);
            Vector3[] v = { e1, e0, top, e2, e1, top, e3, e2, top, e0, e3, top, e0, e1, bot, e1, e2, bot, e2, e3, bot, e3, e0, bot };
            var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++) uv[i] = new Vector2((i % 3) * 0.5f, i % 3 == 2 ? 1f : 0f);
            var t = new int[v.Length];
            for (int i = 0; i < t.Length; i++) t[i] = i;
            return new Mesh { vertices = v, uv = uv, triangles = t };
        }

        private static Mesh SaveMesh(string key, Mesh m)
        {
            m.name = key; m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            if (_meshLibRoot == null) { AssetDatabase.CreateAsset(m, MeshLibPath); _meshLibRoot = m; }
            else AssetDatabase.AddObjectToAsset(m, _meshLibRoot);
            _meshCache[key] = m;
            return m;
        }

        private static Mesh GetBox(Vector3 s, float uvM)
        {
            string k = $"DBox_{s.x:F2}_{s.y:F2}_{s.z:F2}_{uvM:F1}";
            if (_meshCache.TryGetValue(k, out var c)) return c;
            float hx = s.x * 0.5f, hy = s.y * 0.5f, hz = s.z * 0.5f, inv = 1f / Mathf.Max(0.25f, uvM);
            float ux = s.x * inv, uy = s.y * inv, uz = s.z * inv;
            Vector3[] v =
            {
                new(-hx,-hy, hz), new( hx,-hy, hz), new( hx, hy, hz), new(-hx, hy, hz),
                new( hx,-hy,-hz), new(-hx,-hy,-hz), new(-hx, hy,-hz), new( hx, hy,-hz),
                new( hx,-hy, hz), new( hx,-hy,-hz), new( hx, hy,-hz), new( hx, hy, hz),
                new(-hx,-hy,-hz), new(-hx,-hy, hz), new(-hx, hy, hz), new(-hx, hy,-hz),
                new(-hx, hy, hz), new( hx, hy, hz), new( hx, hy,-hz), new(-hx, hy,-hz),
                new(-hx,-hy,-hz), new( hx,-hy,-hz), new( hx,-hy, hz), new(-hx,-hy, hz),
            };
            Vector2[] uv =
            {
                new(0,0),new(ux,0),new(ux,uy),new(0,uy), new(0,0),new(ux,0),new(ux,uy),new(0,uy),
                new(0,0),new(uz,0),new(uz,uy),new(0,uy), new(0,0),new(uz,0),new(uz,uy),new(0,uy),
                new(0,0),new(ux,0),new(ux,uz),new(0,uz), new(0,0),new(ux,0),new(ux,uz),new(0,uz),
            };
            int[] tris = new int[36];
            for (int f = 0; f < 6; f++) { int b = f * 4, t = f * 6; tris[t] = b; tris[t + 1] = b + 1; tris[t + 2] = b + 2; tris[t + 3] = b; tris[t + 4] = b + 2; tris[t + 5] = b + 3; }
            return SaveMesh(k, new Mesh { vertices = v, uv = uv, triangles = tris });
        }

        private static Mesh BuildPyramidMesh()
        {
            Vector3 apex = Vector3.up, bl = new(-0.5f, 0, -0.5f), br = new(0.5f, 0, -0.5f), fr = new(0.5f, 0, 0.5f), fl = new(-0.5f, 0, 0.5f);
            Vector3[] v = { br, bl, apex, fr, br, apex, fl, fr, apex, bl, fl, apex, bl, br, fr, fl };
            Vector2[] uv = { new(0,0),new(2,0),new(1,2), new(0,0),new(2,0),new(1,2), new(0,0),new(2,0),new(1,2), new(0,0),new(2,0),new(1,2), new(0,0),new(1,0),new(1,1),new(0,1) };
            return new Mesh { vertices = v, uv = uv, triangles = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 12, 14, 15 } };
        }

        private static Mesh BuildCylinderMesh(int segs)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int r = 0; r <= 1; r++) for (int s = 0; s <= segs; s++) { float u = (float)s / segs; float a = u * Mathf.PI * 2f; v.Add(new(Mathf.Cos(a), r == 0 ? -1f : 1f, Mathf.Sin(a))); uv.Add(new(u * 2f, r * 2f)); }
            int st = segs + 1;
            for (int s = 0; s < segs; s++) { int a = s, b = s + 1, c = st + s, d = st + s + 1; t.AddRange(new[] { a, c, d, a, d, b }); }
            // Cap top & bottom discs so rolled hay bales and columns have solid textured end caps!
            int botCenter = v.Count; v.Add(new(0, -1f, 0)); uv.Add(new(0.5f, 0.5f));
            int topCenter = v.Count; v.Add(new(0,  1f, 0)); uv.Add(new(0.5f, 0.5f));
            for (int s = 0; s < segs; s++)
            {
                t.AddRange(new[] { botCenter, s, s + 1 });
                t.AddRange(new[] { topCenter, st + s + 1, st + s });
            }
            return new Mesh { vertices = v.ToArray(), uv = uv.ToArray(), triangles = t.ToArray() };
        }

        private static Mesh BuildTorusMesh(float majorR, float minorR, int segMajor, int segMinor)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int i = 0; i <= segMajor; i++)
            {
                float u = (float)i / segMajor;
                float a = u * Mathf.PI * 2f;
                Vector3 c = new Vector3(Mathf.Cos(a) * majorR, Mathf.Sin(a) * majorR, 0f);
                Vector3 rad = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                for (int j = 0; j <= segMinor; j++)
                {
                    float w = (float)j / segMinor;
                    float b = w * Mathf.PI * 2f;
                    v.Add(c + (rad * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b)) * minorR);
                    uv.Add(new Vector2(u * 4f, w));
                }
            }
            int st = segMinor + 1;
            for (int i = 0; i < segMajor; i++)
                for (int j = 0; j < segMinor; j++)
                {
                    int a = i * st + j, b = a + 1, c = a + st, d = c + 1;
                    t.AddRange(new[] { a, c, d, a, d, b });
                }
            return new Mesh { vertices = v.ToArray(), uv = uv.ToArray(), triangles = t.ToArray() };
        }

        private static void PrepareMaterials()
        {
            _stoneMat       = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Landmark_StoneLight.mat")  ?? FallbackMat("Density_Stone",   new Color(0.84f, 0.82f, 0.76f), null);
            _sandStoneMat   = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Landmark_StoneSand.mat")   ?? FallbackMat("Density_Sand",    new Color(0.84f, 0.70f, 0.52f), null);
            _obsidianMat    = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Landmark_Obsidian.mat")    ?? FallbackMat("Density_Obs",     new Color(0.16f, 0.14f, 0.22f), null);
            _timberMat      = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Landmark_Timber.mat")      ?? FallbackMat("Density_Timber",  new Color(0.74f, 0.54f, 0.34f), null);
            _darkWoodMat    = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Landmark_DarkWood.mat")    ?? FallbackMat("Density_DWood",   new Color(0.36f, 0.23f, 0.14f), null);
            _roofRedMat     = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Landmark_RoofRed.mat")     ?? FallbackMat("Density_RoofR",   new Color(0.64f, 0.26f, 0.18f), null);
            _roofBlueMat    = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Landmark_RoofBlue.mat")    ?? FallbackMat("Density_RoofB",   new Color(0.24f, 0.32f, 0.44f), null);
            _lanternGlowMat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Landmark_LanternGlow.mat") ?? FallbackMat("Density_Glow",    new Color(1.0f, 0.90f, 0.55f), null, true);

            // Real Procedural Woven Straw Hay Texture + Warm Linen Canvas Sail Texture + Glowing Cyan Rune Material!
            Texture2D strawTex = CreateProceduralWeaveTexture("Tex_Density_Straw", new Color(0.73f, 0.55f, 0.23f), new Color(0.56f, 0.39f, 0.15f), 0.14f, true);
            Texture2D linenTex = CreateProceduralWeaveTexture("Tex_Density_Linen", new Color(0.91f, 0.87f, 0.78f), new Color(0.80f, 0.75f, 0.65f), 0.06f, false);
            _strawBaleMat = FallbackMat("Density_StrawBale", Color.white, strawTex);
            _sailLinenMat = FallbackMat("Density_WindmillSail", Color.white, linenTex);
            _runeCyanMat  = FallbackMat("Density_RuneCyan", new Color(0.22f, 0.88f, 1.0f), null, true);
            _barrelRedMat   = FallbackMat("Density_ExplosiveBarrelRed", new Color(0.84f, 0.14f, 0.10f), null, false);
            _ironBandMat    = FallbackMat("Density_IronBand",           new Color(0.18f, 0.20f, 0.24f), null, false);
            _updraftWindMat  = MakeTranslucentRingMat("Density_UpdraftEmerald", new Color(0.45f, 0.68f, 0.64f, 0.12f));
            _skyGlideHaloMat = MakeTranslucentRingMat("Density_SkyGlideHalo",   new Color(0.55f, 0.72f, 0.66f, 0.09f));
            _springWaterMat = FallbackMat("Density_SpiritSpringCyan",   new Color(0.05f, 0.10f, 0.12f), null, false);
            if (_springWaterMat != null)
            {
                _springWaterMat.SetFloat("_Smoothness", 0.28f);
                _springWaterMat.SetFloat("_Metallic", 0.04f);
                EditorUtility.SetDirty(_springWaterMat);
            }
            _snowCapMat     = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Landmark_SnowCap.mat")    ?? FallbackMat("Density_SnowCap",   new Color(0.92f, 0.95f, 0.99f), null);
            _vermilionMat   = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Landmark_Vermilion.mat")  ?? FallbackMat("Density_Vermilion", new Color(0.76f, 0.16f, 0.12f), null);
            _goldMat        = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Landmark_GoldAccent.mat") ?? FallbackMat("Density_Gold",      new Color(0.92f, 0.72f, 0.24f), null);
            _amberGlowMat   = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Landmark_AmberGlow.mat")  ?? FallbackMat("Density_AmberGlow", new Color(1.0f, 0.62f, 0.18f), null, true);
            _iceCrystalMat  = FallbackMat("Density_GlacierIceCrystal",  new Color(0.56f, 0.88f, 1.0f), null, true);
        }

        private static Texture2D CreateProceduralWeaveTexture(string name, Color baseCol, Color darkCol, float grain, bool strawStreaks)
        {
            string texPath = $"{MatDir}/{name}.png";
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, true);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float n = Mathf.PerlinNoise(x * (strawStreaks ? 0.38f : 0.18f) + 3.1f, y * (strawStreaks ? 0.08f : 0.18f) + 7.4f);
                    float weave = strawStreaks
                        ? (Mathf.Sin(x * 0.85f + n * 5f) * 0.5f + 0.5f)
                        : (((x / 4 + y / 4) % 2 == 0) ? 0.65f : 0.35f);
                    float t = Mathf.Clamp01(n * 0.65f + weave * 0.35f + (Mathf.PerlinNoise(x * 0.7f, y * 0.7f) - 0.5f) * grain);
                    px[y * S + x] = Color.Lerp(darkCol, baseCol, t);
                }
            }
            tex.SetPixels(px); tex.Apply(true);
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        private static Material FallbackMat(string name, Color col, Texture2D mainTex, bool emissive = false)
        {
            string p = $"{MatDir}/{name}.mat";
            if (File.Exists(p)) AssetDatabase.DeleteAsset(p);
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { enableInstancing = true };
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Smoothness", emissive ? 0.4f : 0.10f);
            if (mainTex != null) m.SetTexture("_BaseMap", mainTex);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", col * 2.2f);
            }
            AssetDatabase.CreateAsset(m, p);
            return m;
        }

        private static Material MakeTranslucentRingMat(string name, Color col)
        {
            string p = $"{MatDir}/{name}.mat";
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            bool created = false;
            if (m == null)
            {
                m = new Material(unlit) { enableInstancing = true };
                created = true;
            }
            else if (unlit != null && m.shader != unlit)
            {
                m.shader = unlit;
            }
            m.enableInstancing = true;
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3050;
            m.SetColor("_BaseColor", col);
            m.color = col;
            if (created) AssetDatabase.CreateAsset(m, p);
            else EditorUtility.SetDirty(m);
            return m;
        }

        // ==================== R16: 12 FRONTIER TAVERN-FAIRS & 32 CANON WILDERNESS NPCs ====================
        private static (int outposts, int npcs) BuildWildernessFrontierOutpostsAndNpcs(
            Terrain terrain, Transform archRoot, GameObject[] weapons)
        {
            if (terrain == null || archRoot == null) return (0, 0);

            var npcRoot = new GameObject("Wilderness_Canon_NPCs_32");
            npcRoot.transform.SetParent(archRoot.parent, false);

            var pBlacksmith = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyBlacksmithPath);
            var pAlchemist  = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyAlchemistPath);
            var pCommander  = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyCommanderPath);
            var pInnkeeper  = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyInnkeeperPath);
            var pVillager   = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyVillagerPath);
            var pMaleAdv    = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyMaleAdvPath);
            var pFemaleAdv  = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasyFemaleAdvPath);
            var pSoldier    = AssetDatabase.LoadAssetAtPath<GameObject>(ZhongshengWorldBuilder.FantasySoldierPath);

            float RelY(Vector3 basePos, float dx, float dz)
            {
                Vector3 wp = new Vector3(basePos.x + dx, 0f, basePos.z + dz);
                return terrain.SampleHeight(wp) + terrain.transform.position.y - basePos.y;
            }

            var outposts = new (string label, float x, float z, float yaw, bool isGarrison,
                string npcA, string titleA, TownNpcRole roleA, string greetA, int wpnA,
                string npcB, string titleB, TownNpcRole roleB, string greetB, int wpnB)[]
            {
                ("柏思科南官道驿站",   32f,  -88f,   15f, false,
                    "驿站掌柜 · 周平", "官道行脚旅掌", TownNpcRole.Innkeeper, "南来北往的修者先歇口气，15金币吃顿热饭补满状态再赶路。", -1,
                    "会馆斥候 · 沈青", "官道巡防斥候", TownNpcRole.Guard, "前方荒野多有妖兽出没，注意领地边界的灵质压制效果。", 1),
                ("蓝溪东岸渡口市集",  128f,  178f,  -45f, false,
                    "行商 · 顾海", "渡口货商", TownNpcRole.Villager, "蓝溪湖对岸水路开阔，收购兽皮矿石，补给完备再渡湖。", -1,
                    "采药师 · 白薇", "水岸药师", TownNpcRole.Alchemist, "湖畔湿气重，备些回复药水与磨刀石以防不测。", -1),
                ("绯云落樱社道茶肆",  360f,  290f, -120f, false,
                    "茶肆掌柜 · 柳娘", "绯云山道茶肆", TownNpcRole.Innkeeper, "山道坡陡，进了茶肆喝碗热汤恢复体力再上绯云神社。", -1,
                    "游方剑客 · 陆沉", "寻剑行者", TownNpcRole.Villager, "顺着朱红鸟居往上便是绯云神社，周边木系灵质十分浓郁。", 0),
                ("忘剑峰山麓剑道驿",  210f,  480f,  -20f, true,
                    "铁匠 · 鲁山", "山麓铸剑匠", TownNpcRole.Blacksmith, "上忘剑峰前先把灵器淬炼锋利，金铁精矿我这里都能收。", 5,
                    "剑道守备 · 程锋", "忘剑峰外哨", TownNpcRole.Guard, "山顶圣殿试炼凶险，切记灵质耗尽前及时退回驿站整备。", 1),
                ("赤渊火山远征前营", -460f,  140f,   75f, true,
                    "前营锻造师 · 耿烈", "赤渊铁匠", TownNpcRole.Blacksmith, "赤渊熔岩一带妖兽甲壳坚硬，记得强化武器与护甲再来挑战。", 5,
                    "势力斥候 · 韩震", "红名悬赏联络员", TownNpcRole.GuildMaster, "此地红名通缉者与原生霸主盘踞，击败首领可夺取领地增益。", 1),
                ("黑曜高地灵矿哨营", -320f, -210f,   55f, true,
                    "炼金师 · 墨云", "黑曜药师", TownNpcRole.Alchemist, "高地陨石坑附近火灵炙烈，多带生命药水再靠近晶簇祭坛。", -1,
                    "矿脉守卫 · 石岩", "灵矿护卫", TownNpcRole.Guard, "开采黑曜晶矿时留意四周巡逻的原生魔物。", 1),
                ("极北雪岭御寒营地", -180f, -390f,   25f, true,
                    "营地主事 · 温雪", "雪岭行营掌柜", TownNpcRole.Innkeeper, "雪原寒气刺骨，进屋暖身休整后再往冰冠深处探索。", -1,
                    "冰原哨兵 · 贺兰", "极地侦察兵", TownNpcRole.Guard, "前方风雪能见度低，遇敌切莫孤军深入。", 1),
                ("巨树之森伐木行营",  290f, -140f,  -60f, false,
                    "林场商贩 · 宋木", "巨森货商", TownNpcRole.Villager, "林中木材与兽皮销路最好，顺着东边木桥可上高塔瞭望。", -1,
                    "游侠 · 叶青", "森林巡林客", TownNpcRole.Villager, "密林深处木系妖灵活跃，善用上升气流能越过峭壁。", 0),
                ("翠玉峡谷桥头关隘",  440f,  -60f,  -90f, true,
                    "关隘校尉 · 严武", "峡谷守备", TownNpcRole.Guard, "跨过翠玉吊桥便是东境腹地，桥下深谷切勿失足。", 1,
                    "行脚铁匠 · 铁手", "桥头修械匠", TownNpcRole.Blacksmith, "长途跋涉磨损刀锋，我帮你重新开刃淬火。", 5),
                ("龙脊山脉行商驻地",  780f,  180f, -135f, false,
                    "驼队主事 · 裴远", "龙脊商旅", TownNpcRole.Villager, "龙脊山势险峻，驻地备足了干粮与药水供往来修者采买。", -1,
                    "随队药师 · 素心", "驻地炼金师", TownNpcRole.Alchemist, "山脉高处魔物等级颇高，备好磨刀石与大瓶药水再出发。", -1),
                ("镜海港湾渔市码头",  120f,  740f,  165f, false,
                    "海港掌柜 · 冯涛", "镜海客栈", TownNpcRole.Innkeeper, "镜海风浪大，下水寻宝前先在港湾补满体力吧。", -1,
                    "海湾水手 · 阿海", "渔市向导", TownNpcRole.Villager, "海上尖塔与沉船周边藏有遗物，游泳时注意体力条。", -1),
                ("古遗迹荒原驼队营", -580f, -360f,   40f, true,
                    "遗址学者 · 沈砚", "遗迹考据员", TownNpcRole.GuildMaster, "西域古神庙石柱林立，清理守卫营地即可开启封印宝箱。", 0,
                    "荒原铁匠 · 齐川", "行商锻造师", TownNpcRole.Blacksmith, "荒原风沙磨刃，顺手帮你修整一下趁手兵器。", 5),
            };

            int builtOutposts = 0;
            int spawnedNpcs = 0;

            GameObject PickNpcPrefab(TownNpcRole role, int idx)
            {
                switch (role)
                {
                    case TownNpcRole.Blacksmith: return pBlacksmith ?? pCommander;
                    case TownNpcRole.Alchemist:  return pAlchemist ?? pFemaleAdv;
                    case TownNpcRole.GuildMaster:return pCommander ?? pMaleAdv;
                    case TownNpcRole.Innkeeper:  return pInnkeeper ?? pFemaleAdv;
                    case TownNpcRole.Guard:      return (idx % 2 == 0) ? (pCommander ?? pSoldier) : (pSoldier ?? pCommander);
                    default:                     return (idx % 3 == 0) ? (pVillager ?? pMaleAdv) : ((idx % 2 == 0) ? pMaleAdv : pFemaleAdv);
                }
            }

            void PlaceOutpostProp(Transform root, Vector3 basePos, float rotDeg, string assetPath, float lx, float lz, float yaw, float h, float maxW, float sink = 0.15f, bool col = true, Color? tint = null)
            {
                Vector3 wp = basePos + Quaternion.Euler(0f, rotDeg, 0f) * new Vector3(lx, 0f, lz);
                float ly = terrain.SampleHeight(wp) + terrain.transform.position.y - basePos.y;
                MasterModelLibrary.PlaceFittedModel(assetPath, root, new Vector3(lx, ly, lz), yaw, h, maxW, sink, true, false, col, 0.008f, tint);
            }

            Color weatheredTabernTint = new Color(0.76f, 0.72f, 0.68f);
            Color weatheredBoothTint  = new Color(0.72f, 0.68f, 0.62f);
            Color harshBiomeTentTint  = new Color(0.58f, 0.50f, 0.44f);

            for (int i = 0; i < outposts.Length; i++)
            {
                var o = outposts[i];
                Vector3 basePos = ZhongshengWorldBuilder.FindSafeDryLand(terrain, o.x, o.z);
                var root = new GameObject($"POI_Outpost_{o.label}");
                root.transform.SetParent(archRoot, false);
                root.transform.position = basePos;
                root.transform.rotation = Quaternion.Euler(0f, o.yaw, 0f);

                bool isHarshBiome = o.label.Contains("赤渊") || o.label.Contains("黑曜") || o.label.Contains("雪岭") || o.label.Contains("遗迹");

                if (o.isGarrison)
                {
                    PlaceOutpostProp(root.transform, basePos, o.yaw, $"{MasterModelLibrary.Modular}/SmallSquareTowerBricks.glb", -6.5f, 4.5f, 0f, 9.8f, 5.2f, 0.25f, true);
                    if (isHarshBiome)
                        PlaceOutpostProp(root.transform, basePos, o.yaw, $"{MasterModelLibrary.Survival}/Tent.glb", 4.5f, 3.8f, -20f, 3.4f, 5.4f, 0.18f, true, harshBiomeTentTint);
                    else
                        PlaceOutpostProp(root.transform, basePos, o.yaw, $"{MasterModelLibrary.Village}/House_4.glb", 4.5f, 3.8f, -20f, 7.6f, 8.8f, 0.25f, true, weatheredTabernTint);
                    PlaceOutpostProp(root.transform, basePos, o.yaw, $"{MasterModelLibrary.Modular}/Dummy.glb", -4.2f, -3.5f, 25f, 1.85f, 1.2f, 0.05f, true);
                    PlaceOutpostProp(root.transform, basePos, o.yaw, $"{MasterModelLibrary.Modular}/TargetWithArrows.glb", -1.8f, -4.2f, 10f, 1.95f, 1.3f, 0.05f, true);
                }
                else
                {
                    PlaceOutpostProp(root.transform, basePos, o.yaw, $"{MasterModelLibrary.Village}/House_4.glb", 0f, 4.8f, 0f, 7.8f, 9.2f, 0.25f, true, weatheredTabernTint);
                    PlaceOutpostProp(root.transform, basePos, o.yaw, $"{MasterModelLibrary.Fair}/Fair_Entry.glb", 0f, -7.8f, 0f, 5.4f, 6.8f, 0.20f, true, weatheredBoothTint);
                }

                string booth = (i % 3 == 0) ? $"{MasterModelLibrary.Fair}/Booth_Food01.glb" : (i % 3 == 1 ? $"{MasterModelLibrary.Fair}/Booth_Food02.glb" : $"{MasterModelLibrary.Fair}/Booth_Wearables.glb");
                PlaceOutpostProp(root.transform, basePos, o.yaw, booth, -7.2f, -1.2f, 55f, 3.8f, 4.2f, 0.12f, true, weatheredBoothTint);
                PlaceOutpostProp(root.transform, basePos, o.yaw, $"{MasterModelLibrary.Fair}/Fair_Cart.glb", 7.4f, -1.8f, -45f, 2.3f, 3.4f, 0.08f, true, weatheredBoothTint);
                PlaceOutpostProp(root.transform, basePos, o.yaw, $"{MasterModelLibrary.Fair}/Table_Dinner.glb", 2.8f, -1.5f, 12f, 1.15f, 2.4f, 0.05f, true, weatheredBoothTint);
                PlaceOutpostProp(root.transform, basePos, o.yaw, $"{MasterModelLibrary.Fair}/SignPost.glb", -3.4f, -6.4f, 15f, 2.6f, 1.2f, 0.06f, true, weatheredBoothTint);
                PlaceOutpostProp(root.transform, basePos, o.yaw, $"{MasterModelLibrary.Fair}/Fair_Lamp.glb", 3.6f, -6.2f, 0f, 3.2f, 1.0f, 0.06f, false);

                root.AddComponent<GrassExclusionZone>().radius = 14f;
                builtOutposts++;

                Quaternion q = Quaternion.Euler(0f, o.yaw, 0f);
                Vector3 posA = basePos + q * new Vector3(1.8f, 0f, 0.2f);
                Vector3 posB = basePos + q * new Vector3(-4.5f, 0f, -2.6f);

                TownHubBuilder.SpawnTownNpc(npcRoot.transform, terrain, PickNpcPrefab(o.roleA, i), weapons,
                    o.npcA, o.titleA, o.roleA, o.greetA, i % 4, o.wpnA, posA.x, posA.z, o.yaw + 180f, 0f);
                spawnedNpcs++;

                TownHubBuilder.SpawnTownNpc(npcRoot.transform, terrain, PickNpcPrefab(o.roleB, i + 1), weapons,
                    o.npcB, o.titleB, o.roleB, o.greetB, (i + 1) % 4, o.wpnB, posB.x, posB.z, o.yaw + 150f, 4.2f);
                spawnedNpcs++;
            }

            // Plus 8 Canon NPCs stationed directly at Iconic Landmarks (Lake Lighthouse, Blossom Shrine, Crimson Caldera, Jade Sword Citadel)
            Vector3 FindLandmarkOrFallback(string goName, float fx, float fz)
            {
                var found = GameObject.Find(goName);
                return found != null ? found.transform.position : ZhongshengWorldBuilder.FindSafeDryLand(terrain, fx, fz);
            }

            var landmarkNpcs = new (string lmName, float fx, float fz, float dx, float dz,
                string name, string title, TownNpcRole role, string greet, int wpn)[]
            {
                ("Landmark_Lanxi_Lighthouse", 82f, 148f, -6.5f, 2.0f,
                    "渡口酒馆老板 · 唐伯", "蓝溪渡口酒馆", TownNpcRole.Innkeeper, "蓝溪灯塔旁备有热酒菜肴，出海游泳前先补充体力。", -1),
                ("Landmark_Lanxi_Lighthouse", 82f, 148f, 2.2f, -3.8f,
                    "渔市货商 · 阿水", "蓝溪鱼市商贩", TownNpcRole.Villager, "湖心岛上有宝箱遗迹，需要的话我这里有补给药材。", -1),
                ("Landmark_BlossomValley_Pagoda_Shrine", 460f, 290f, 11.2f, -7.2f,
                    "社前茶商 · 樱子", "绯云神社茶摊", TownNpcRole.Alchemist, "参拜神社后若需补充灵药与磨刀石，随时来摊位选购。", -1),
                ("Landmark_BlossomValley_Pagoda_Shrine", 460f, 290f, -10.5f, -7.5f,
                    "神社守备 · 苍木", "绯云巡山护卫", TownNpcRole.Guard, "神社钟楼两侧林间常有妖兽潜行，切勿大意。", 1),
                ("Landmark_V26_Crimson_Pyramid_City", -940f, 220f, 26.5f, -20.5f,
                    "远征铁匠 · 炎锤", "赤渊前营锻造师", TownNpcRole.Blacksmith, "火山遗迹守卫凶悍，出战前把兵刃再淬一次火。", 5),
                ("Landmark_V26_Crimson_Pyramid_City", -940f, 220f, 23.0f, -24.5f,
                    "远征向导 · 秦越", "赤渊势力斥候", TownNpcRole.GuildMaster, "前方赤渊金字塔内盘踞强敌，占领领地可获4倍灵质增幅。", 0),
                ("Landmark_V26_JadeSword_Citadel", 220f, 540f, 12.0f, -18.0f,
                    "圣殿剑侍 · 凌风", "忘剑峰外殿接引", TownNpcRole.Guard, "忘剑峰寻剑圣殿庄严肃穆，请保持敬意并做好战斗整备。", 1),
                ("Landmark_V26_JadeSword_Citadel", 220f, 540f, -12.0f, -16.0f,
                    "圣殿药师 · 清竹", "寻剑峰灵药师", TownNpcRole.Alchemist, "登峰挑战前备齐回复药剂，以防灵质枯竭。", -1),
            };

            for (int j = 0; j < landmarkNpcs.Length; j++)
            {
                var ln = landmarkNpcs[j];
                Vector3 anchor = FindLandmarkOrFallback(ln.lmName, ln.fx, ln.fz);
                Vector3 pos = ZhongshengWorldBuilder.FindSafeDryLand(terrain, anchor.x + ln.dx, anchor.z + ln.dz);
                TownHubBuilder.SpawnTownNpc(npcRoot.transform, terrain, PickNpcPrefab(ln.role, j), weapons,
                    ln.name, ln.title, ln.role, ln.greet, j % 4, ln.wpn, pos.x, pos.z, (j * 45f) % 360f, 3.0f);
                spawnedNpcs++;
            }

            return (builtOutposts, spawnedNpcs);
        }

        // ==================== R24/R25: 120+ BOTW ARCHERY TARGETS, ICE-SEALED CHESTS & CRYSTAL RELICS ====================
        private static (int targets, int iceChests, int collectibles) PopulateBOTWCollectiblesAndPuzzles(
            Terrain terrain, Transform funRoot, Transform chestParent)
        {
            if (terrain == null || funRoot == null || chestParent == null) return (0, 0, 0);

            var puzzleRoot = new GameObject("BOTW_R24_Archery_IceChests_Collectibles").transform;
            puzzleRoot.SetParent(funRoot, false);

            var iceShellMat = MakeTranslucentRingMat("BOTW_IceChestShell", new Color(0.55f, 0.88f, 1.0f, 0.55f));
            var chestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChestPath);

            int targets = 0, iceChests = 0, collectibles = 0;
            Random.InitState(20261206);

            bool TryFindWildDrySpot(float reqX, float reqZ, float minWaterClearance, out Vector3 outPos)
            {
                outPos = ZhongshengWorldBuilder.FindSafeDryLand(terrain, reqX, reqZ);
                if (outPos.y < GameCatalog.WaterLevel + minWaterClearance) return false;
                if (new Vector2(outPos.x, outPos.z).magnitude < 95f) return false; // Never pile into TownHub/Gate Plaza!
                if (Vector2.Distance(new Vector2(outPos.x, outPos.z), new Vector2(reqX, reqZ)) > 65f) return false; // Reject origin fallback!
                return true;
            }

            // 1. 36 BOTW Archery Puzzle Targets (real TargetWithArrows.glb on grounded wooden posts -> unlock nearby chest!)
            // 1. 64 BOTW Archery Puzzle Targets (36 inner + 28 outer-ring across 16200m world!)
            for (int i = 0; i < 96 && targets < 64; i++)
            {
                float ang = i * (Mathf.PI * 2f / 48f) + (i >= 48 ? 0.21f : 0.08f);
                float rad = i >= 48 ? (1850f + (i % 7) * 780f) : (125f + (i % 6) * 255f);
                if (!TryFindWildDrySpot(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad, 1.5f, out Vector3 basePos)) continue;

                GameObject chestGo = chestPrefab != null
                    ? (GameObject)PrefabUtility.InstantiatePrefab(chestPrefab)
                    : GameObject.CreatePrimitive(PrimitiveType.Cube);
                chestGo.name = $"ArcheryPuzzleChest_{targets}";
                chestGo.transform.SetParent(chestParent, false);
                chestGo.transform.position = basePos + Vector3.up * 0.10f;
                chestGo.transform.rotation = Quaternion.Euler(0f, (i * 47f) % 360f, 0f);
                if (chestGo.GetComponent<Collider>() == null) chestGo.AddComponent<BoxCollider>();
                var st = chestGo.AddComponent<SpiritTreasure>();
                st.treasureId = $"tr_archery_{targets}";
                st.treasureName = $"箭道试炼宝箱 #{targets + 1}";
                st.lore = "射中附近靶架箭靶即可解封的宝藏！";
                st.lockedByCamp = false;
                st.lockType = TreasureLockType.Archery;

                Vector3 postBase = basePos + Quaternion.Euler(0f, i * 65f, 0f) * new Vector3(5.8f, 0f, 0f);
                postBase.y = terrain.SampleHeight(postBase) + terrain.transform.position.y;
                if (postBase.y < GameCatalog.WaterLevel + 0.8f) postBase = basePos + new Vector3(4.5f, 0f, 0f);

                var standRoot = new GameObject($"BOTW_ArcheryTarget_{targets}");
                standRoot.transform.SetParent(puzzleRoot, false);
                standRoot.transform.position = postBase;
                standRoot.transform.LookAt(new Vector3(basePos.x, postBase.y, basePos.z));

                // Grounded wooden post so target never hovers in mid-air
                var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.name = "WoodenPost";
                post.transform.SetParent(standRoot.transform, false);
                post.transform.localPosition = new Vector3(0f, 1.35f, 0f);
                post.transform.localScale = new Vector3(0.16f, 1.35f, 0.16f);
                var postMr = post.GetComponent<MeshRenderer>();
                if (postMr != null && MasterModelLibrary.BarkNormal != null) postMr.sharedMaterial = MasterModelLibrary.BarkNormal;

                Color targetTint = (targets % 3 == 2) ? new Color(0.88f, 0.45f, 0.25f) : new Color(0.62f, 0.48f, 0.34f);
                var targetModel = MasterModelLibrary.PlaceFittedModel(
                    $"{MasterModelLibrary.Modular}/TargetWithArrows.glb",
                    standRoot.transform, new Vector3(0f, 1.95f, 0.08f), 0f,
                    1.35f, 1.35f, 0f, true, false, true, 0.01f, targetTint);
                if (targetModel == null)
                {
                    var disk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    disk.transform.SetParent(standRoot.transform, false);
                    disk.transform.localPosition = new Vector3(0f, 2.35f, 0.08f);
                    disk.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    disk.transform.localScale = new Vector3(1.1f, 0.10f, 1.1f);
                }

                var pt = standRoot.AddComponent<BOTWArcheryPuzzleTarget>();
                pt.linkedChest = st;
                if (targets % 3 == 1) pt.moveAmplitude = 1.5f;
                if (targets % 3 == 2)
                {
                    pt.requiredElement = BOTWElement.Fire;
                    ZhongshengWorldBuilder.AddSoftParticles(standRoot.transform, new Vector3(0f, 2.35f, 0f), new Color(2.0f, 0.65f, 0.12f), 0.55f, 10f);
                }
                targets++;
            }

            // 2. 48 BOTW Ice-Sealed Treasure Shrines (24 inner + 24 outer-ring across 16200m world!)
            for (int i = 0; i < 80 && iceChests < 48; i++)
            {
                float ang = (i + 0.5f) * (Mathf.PI * 2f / 36f) + (i >= 36 ? 0.14f : 0f);
                float rad = i >= 36 ? (1900f + (i % 7) * 760f) : (165f + (i % 5) * 305f);
                if (!TryFindWildDrySpot(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad, 1.5f, out Vector3 basePos)) continue;

                GameObject chestGo = chestPrefab != null
                    ? (GameObject)PrefabUtility.InstantiatePrefab(chestPrefab)
                    : GameObject.CreatePrimitive(PrimitiveType.Cube);
                chestGo.name = $"IceSealedChest_{iceChests}";
                chestGo.transform.SetParent(chestParent, false);
                chestGo.transform.position = basePos + Vector3.up * 0.10f;
                if (chestGo.GetComponent<Collider>() == null) chestGo.AddComponent<BoxCollider>();
                var st = chestGo.AddComponent<SpiritTreasure>();
                st.treasureId = $"tr_ice_{iceChests}";
                st.treasureName = $"玄冰封印宝箱 #{iceChests + 1}";
                st.lore = "被玄冰晶簇封住的宝箱，用火焰箭或火系灵技融化即可开启！";
                st.lockedByCamp = false;
                st.lockType = TreasureLockType.IceSeal;

                var shell = MasterModelLibrary.PlaceFittedModel(
                    $"{MasterModelLibrary.Crystal}/Crystal_Cluster.glb",
                    chestGo.transform, Vector3.zero, (i * 53f) % 360f,
                    2.15f, 2.35f, 0.12f, true, false, false, 0.01f, new Color(0.55f, 0.88f, 1.0f));
                if (shell == null)
                {
                    shell = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    shell.transform.SetParent(chestGo.transform, false);
                    shell.transform.localPosition = new Vector3(0f, 0.75f, 0f);
                    shell.transform.localScale = new Vector3(1.8f, 1.5f, 1.8f);
                }
                shell.name = $"IceSealShell_{iceChests}";
                foreach (var mr in shell.GetComponentsInChildren<MeshRenderer>(true))
                    if (mr != null && iceShellMat != null) mr.sharedMaterial = iceShellMat;

                var sc = chestGo.AddComponent<BOTWIceSealedChest>();
                sc.targetChest = st;
                sc.iceShell = shell;
                if (iceChests < 6)
                {
                    Vector3 bPos = basePos + new Vector3(2.4f, 0f, 0f);
                    bPos.y = terrain.SampleHeight(bPos) + terrain.transform.position.y;
                    var bzGo = MasterModelLibrary.PlaceFittedModel(
                        $"{MasterModelLibrary.Village}/Bonfire_Lit.glb",
                        puzzleRoot, bPos, iceChests * 35f,
                        0.85f, 1.35f, 0.05f, true, false, false, 0.015f);
                    if (bzGo == null)
                    {
                        bzGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        bzGo.transform.SetParent(puzzleRoot, false);
                        bzGo.transform.position = bPos + Vector3.up * 0.35f;
                        bzGo.transform.localScale = new Vector3(0.75f, 0.38f, 0.75f);
                        var bmr = bzGo.GetComponent<MeshRenderer>();
                        if (bmr != null && _stoneMat != null) bmr.sharedMaterial = _stoneMat;
                    }
                    bzGo.name = $"IcePuzzleBrazier_{iceChests}";
                    var flameGo = new GameObject("BrazierFlameVFX");
                    flameGo.transform.SetParent(bzGo.transform, false);
                    flameGo.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                    ZhongshengWorldBuilder.AddSoftParticles(flameGo.transform, Vector3.zero, new Color(2.2f, 0.72f, 0.16f), 0.45f, 12f);
                    flameGo.SetActive(false);

                    var lightGo = new GameObject("BrazierWarmLight");
                    lightGo.transform.SetParent(bzGo.transform, false);
                    lightGo.transform.localPosition = new Vector3(0f, 0.75f, 0f);
                    var ptLight = lightGo.AddComponent<Light>();
                    ptLight.type = LightType.Point;
                    ptLight.color = new Color(1.0f, 0.58f, 0.18f);
                    ptLight.range = 9f;
                    ptLight.intensity = 2.4f;
                    ptLight.shadows = LightShadows.None;
                    ptLight.enabled = false;

                    var bz = bzGo.AddComponent<SpiritBrazier>();
                    bz.brazierId = $"bz_ice_{iceChests}";
                    bz.brazierName = "玄冰封印篝火";
                    bz.flameVfx = flameGo;
                    bz.flameLight = ptLight;
                    bz.pairedIceChest = sc;
                }
                iceChests++;
            }

            // 2b. 6 Cryonis Water-Island Amber Relics (placed in shallow lake water, reachable via Ice Arrow BOTWIcePlatform!)
            for (int w = 0; w < 6; w++)
            {
                float wx = -18f + w * 14f;
                float wz = 128f + (w % 2) * 18f;
                float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
                if (wy >= GameCatalog.WaterLevel - 0.5f) continue;

                var crate = MasterModelLibrary.PlaceFittedModel(
                    $"{MasterModelLibrary.Village}/Crate.glb",
                    puzzleRoot, new Vector3(wx, GameCatalog.WaterLevel - 0.12f, wz), w * 27f,
                    0.75f, 1.1f, 0f, true, false, false, 0.015f);
                var relicGo = MasterModelLibrary.PlaceFittedModel(
                    $"{MasterModelLibrary.Crystal}/Crystal_Small_01.glb",
                    puzzleRoot, new Vector3(wx, GameCatalog.WaterLevel + 0.55f, wz), w * 43f,
                    0.75f, 0.75f, 0.02f, true, false, false, 0.015f, new Color(0.85f, 0.62f, 0.24f));
                if (relicGo != null)
                {
                    relicGo.name = $"BOTW_CryonisLakeRelic_{w}";
                    var cn = relicGo.AddComponent<CollectibleItemNode>();
                    cn.itemId = ItemId.AncientAmber;
                    cn.grantsIronOre = false;
                    cn.amount = 2;
                    collectibles++;
                }
            }

            // 3. 60 High-Value Elevated Crystal Amber Relics along steep ridges & mountain perches
            for (int i = 0; i < 160 && collectibles < 60; i++)
            {
                float ang = i * (Mathf.PI * 2f / 160f) + 0.17f;
                float rad = 160f + (i % 9) * 235f;
                float minClear = (collectibles < 16) ? 18.0f : 8.0f;
                if (!TryFindWildDrySpot(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad, minClear, out Vector3 pos)) continue;

                var nodeGo = MasterModelLibrary.PlaceFittedModel(
                    $"{MasterModelLibrary.Crystal}/Crystal_Small_01.glb",
                    puzzleRoot, pos, (i * 37f) % 360f,
                    0.85f, 0.85f, 0.04f, true, false, false, 0.015f, new Color(0.85f, 0.62f, 0.24f));
                if (nodeGo == null)
                {
                    nodeGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    nodeGo.transform.SetParent(puzzleRoot, false);
                    nodeGo.transform.position = pos + Vector3.up * 0.35f;
                    nodeGo.transform.localScale = new Vector3(0.4f, 0.55f, 0.4f);
                }
                nodeGo.name = $"BOTW_ExplorationRelic_{collectibles}";
                var cn = nodeGo.AddComponent<CollectibleItemNode>();
                cn.itemId = ItemId.AncientAmber;
                cn.grantsIronOre = false;
                cn.amount = 1;
                collectibles++;
            }

            return (targets, iceChests, collectibles);
        }
    }
}
#endif
