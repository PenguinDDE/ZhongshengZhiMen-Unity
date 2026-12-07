#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V28 荒野增密：世界原本只有 6,582 棵树，靠 200 个「同心圆花束」式林丛撒点，远看像一地彩球。
    /// 这里用噪声密度场做【成簇森林】：林心密、林缘疏、中间有林窗，并避开道路、营地、地标净空区与内圈回归区。
    /// 另外沿陡坡投放岩石，压住「光滑绿馒头」的观感。
    /// </summary>
    public static class WorldWildernessEnrichment
    {
        private const string BoulderPath = "Assets/Art/Models/boulder_01/boulder_01.fbx";
        private const int MaxTrees = 9500;
        private const int MaxRocks = 1400;

        // 内圈 ±700m 与既有物理/截图回归绑定，一律不动
        private const float InnerProtect = 700f;
        private const float WorldLimit = 7600f;

        public static void Enrich(Terrain terrain)
        {
            if (terrain == null || terrain.terrainData == null) return;
            var root = new GameObject("World_V28_WildernessEnrichment");

            int trees = ScatterClusteredForest(terrain, root.transform);
            int rocks = ScatterSlopeRocks(terrain, root.transform);
            int canopy = DistantForestCanopyBuilder.Build(terrain);
            Debug.Log($"[V28-WILD] 成簇森林 +{trees} 棵，坡地岩石 +{rocks} 块，远山林冠 +{canopy}（内圈 ±{InnerProtect:F0}m 保持原样）");
        }

        // ------------------------------------------------------------------

        private static int ScatterClusteredForest(Terrain terrain, Transform parent)
        {
            var td = terrain.terrainData;
            Vector3 tPos = terrain.transform.position;
            float half = td.size.x * 0.5f;

            // 营地净空
            var camps = Object.FindObjectsByType<EnemyCampZone>(FindObjectsSortMode.None);
            var campPos = new List<Vector2>(camps.Length);
            for (int i = 0; i < camps.Length; i++)
                if (camps[i] != null) campPos.Add(new Vector2(camps[i].transform.position.x, camps[i].transform.position.z));

            // 地标与村镇净空
            Vector2[] clearings =
            {
                new Vector2(0f, 1080f), new Vector2(1160f, 60f), new Vector2(-240f, -1120f),
                new Vector2(-1140f, 80f), new Vector2(0f, 2680f), new Vector2(2680f, 120f),
                new Vector2(-280f, -2660f), new Vector2(-2660f, 140f), new Vector2(-1080f, 840f),
                new Vector2(1080f, -760f), new Vector2(520f, -1080f), new Vector2(420f, 415f),
                new Vector2(0f, 1860f), new Vector2(-920f, 2420f), new Vector2(960f, 2460f),
                new Vector2(2420f, 2260f), new Vector2(2420f, -2180f), new Vector2(1980f, -680f),
                new Vector2(1260f, -2520f), new Vector2(-1460f, -2480f), new Vector2(-2360f, 2240f)
            };

            Random.InitState(20281129);
            int placed = 0;
            const float step = 26f;
            int cells = Mathf.FloorToInt(WorldLimit * 2f / step);

            for (int gz = 0; gz <= cells && placed < MaxTrees; gz++)
            {
                for (int gx = 0; gx <= cells && placed < MaxTrees; gx++)
                {
                    float wx = -WorldLimit + gx * step + Random.Range(-11f, 11f);
                    float wz = -WorldLimit + gz * step + Random.Range(-11f, 11f);

                    if (Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz)) < InnerProtect) continue;

                    // 大片林相：600m 尺度的密度场，叠一层细碎林窗（阈值抬高 → 树只长在林区，不再全图撒胡椒面）
                    float dens = ZhongshengWorldBuilder.SampleFbm(wx * 0.0016f + 11.3f, wz * 0.0016f + 5.7f, 4);
                    float gaps = ZhongshengWorldBuilder.SampleFbm(wx * 0.0125f + 71f, wz * 0.0125f + 33f, 2);
                    float p = (dens - 0.55f) * 3.8f - (1f - gaps) * 0.40f;
                    if (p <= 0f || Random.value > p) continue;

                    float u = (wx + half) / td.size.x;
                    float v = (wz + half) / td.size.z;
                    if (u < 0f || u > 1f || v < 0f || v > 1f) continue;

                    float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + tPos.y;
                    if (wy < GameCatalog.WaterLevel + 1.6f || wy > 150f) continue;
                    if (td.GetSteepness(u, v) > 31f) continue;

                    var b = GameCatalog.GetBiome(new Vector3(wx, wy, wz));
                    bool cold = b == BiomeId.GlacierCrown || b == BiomeId.SnowPeaks || b == BiomeId.AbyssalGlacier;
                    if (cold && wy > 78f) continue;
                    // 雪地与熔岩地带树木稀疏
                    if ((cold || b == BiomeId.CrimsonCaldera || b == BiomeId.ObsidianHighlands) && Random.value > 0.45f) continue;

                    if (NearAny(clearings, wx, wz, 74f)) continue;
                    if (NearAny(campPos, wx, wz, 26f)) continue;
                    if (NearRoad(wx, wz, 15f)) continue;

                    Material mat;
                    float r = Random.value;
                    if (b == BiomeId.BlossomValley)
                        mat = r < 0.62f ? ZhongshengWorldBuilder._treeBlossomMat : ZhongshengWorldBuilder._treeAutumnMat;
                    else if (b == BiomeId.AncientRuins || b == BiomeId.SunkenColossus || b == BiomeId.Dragonspine
                          || b == BiomeId.CrimsonCaldera || b == BiomeId.JadeSwordPeaks)
                        mat = r < 0.30f ? ZhongshengWorldBuilder._treeAutumnMat : (r < 0.65f ? ZhongshengWorldBuilder._treeEmeraldMat : ZhongshengWorldBuilder._treeJadeMat);
                    else if (cold || b == BiomeId.LanxiLake || b == BiomeId.MirrorSea || b == BiomeId.CelestialSea)
                        mat = ZhongshengWorldBuilder._treeJadeMat;
                    else
                        mat = r < 0.45f ? ZhongshengWorldBuilder._treeEmeraldMat : ZhongshengWorldBuilder._treeJadeMat;

                    // 每个林位生成 4 棵紧邻树，树冠相互搭接 → 远看是一整片林子而不是散点
                    bool any = false;
                    for (int t = 0; t < 4; t++)
                    {
                        float ox = t == 0 ? 0f : Random.Range(-7f, 7f);
                        float oz = t == 0 ? 0f : Random.Range(-7f, 7f);
                        float px = wx + ox, pz = wz + oz;
                        float uu = (px + half) / td.size.x, vv = (pz + half) / td.size.z;
                        if (uu < 0f || uu > 1f || vv < 0f || vv > 1f) continue;
                        float py = terrain.SampleHeight(new Vector3(px, 0f, pz)) + tPos.y;
                        if (py < GameCatalog.WaterLevel + 1.4f) continue;
                        if (td.GetSteepness(uu, vv) > 34f) continue;
                        var tree = ZhongshengWorldBuilder.PlaceBOTWTree(parent,
                            new Vector3(px, py - 0.35f, pz), Random.Range(0f, 360f), Random.Range(1.55f, 2.65f), mat);
                        if (tree != null) { any = true; placed++; }
                    }
                    if (any && dens > 0.60f && Random.value < 0.5f)
                        ZhongshengWorldBuilder.PlaceBOTWBush(parent,
                            new Vector3(wx + Random.Range(-3.4f, 3.4f), wy - 0.1f, wz + Random.Range(-3.4f, 3.4f)),
                            Random.Range(0f, 360f), Random.Range(0.85f, 1.4f));
                }
            }
            return placed;
        }

        private static int ScatterSlopeRocks(Terrain terrain, Transform parent)
        {
            var td = terrain.terrainData;
            float half = td.size.x * 0.5f;
            Random.InitState(77231129);
            int placed = 0;
            int attempts = 0;

            while (placed < MaxRocks && attempts < MaxRocks * 26)
            {
                attempts++;
                float wx = Random.Range(-WorldLimit, WorldLimit);
                float wz = Random.Range(-WorldLimit, WorldLimit);
                if (Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz)) < InnerProtect) continue;

                float u = (wx + half) / td.size.x;
                float v = (wz + half) / td.size.z;
                if (u < 0f || u > 1f || v < 0f || v > 1f) continue;

                float slope = td.GetSteepness(u, v);
                if (slope < 19f || slope > 62f) continue;

                float wy = terrain.SampleHeight(new Vector3(wx, 0f, wz)) + terrain.transform.position.y;
                if (wy < GameCatalog.WaterLevel + 1.2f) continue;
                if (NearRoad(wx, wz, 13f)) continue;

                float scale = Random.Range(1.15f, 3.1f);
                ZhongshengWorldBuilder.PlaceOptimizedBoulder(BoulderPath, parent,
                    new Vector3(wx, wy - 0.45f, wz),
                    Quaternion.Euler(Random.Range(-9f, 9f), Random.Range(0f, 360f), Random.Range(-9f, 9f)), scale);
                placed++;
            }
            return placed;
        }

        // ------------------------------------------------------------------

        private static bool NearAny(IList<Vector2> pts, float x, float z, float radius)
        {
            float r2 = radius * radius;
            for (int i = 0; i < pts.Count; i++)
            {
                float dx = pts[i].x - x, dz = pts[i].y - z;
                if (dx * dx + dz * dz < r2) return true;
            }
            return false;
        }

        private static bool NearRoad(float x, float z, float radius)
        {
            var roads = ZhongshengWorldBuilder.AdventureRoads;
            for (int r = 0; r < roads.Length; r++)
            {
                var pts = roads[r];
                for (int s = 0; s < pts.Length - 1; s++)
                {
                    // AABB 快速排除
                    if (x < Mathf.Min(pts[s].x, pts[s + 1].x) - radius || x > Mathf.Max(pts[s].x, pts[s + 1].x) + radius) continue;
                    if (z < Mathf.Min(pts[s].y, pts[s + 1].y) - radius || z > Mathf.Max(pts[s].y, pts[s + 1].y) + radius) continue;
                    if (ZhongshengWorldBuilder.DistanceToSegment(new Vector2(x, z), pts[s], pts[s + 1]) < radius) return true;
                }
            }
            return false;
        }
    }
}
#endif
