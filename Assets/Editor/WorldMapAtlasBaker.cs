#if UNITY_EDITOR
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V27 全境地形图烘焙器：
    /// 直接用 7260m×7260m 世界真实高度场 SampleElevation 采样，烘焙一张 2048² 的「手绘地形图」底图，
    /// 包含：平滑境域底色 + 高程分层染色 + 山体阴影(hillshade) + 20m 等高线 + 水深渐变 + 海岸线 + 22 条干道 + 城镇。
    /// 输出 Assets/Resources/WorldMap/WorldMapAtlas.png（Sprite），供 [M] 大地图直接使用。
    /// 该底图与场景地形同源，因此地图永远与现实地形一致。
    /// </summary>
    public static class WorldMapAtlasBaker
    {
        public const int AtlasRes = 2048;
        public const string AtlasFolder = "Assets/Resources/WorldMap";
        public const string AtlasAssetPath = AtlasFolder + "/WorldMapAtlas.png";

        private const float SeaLevel = 8.4f;      // GameCatalog.WaterLevel
        private const float WorldSize = 16200f;
        private const float Half = 8100f;

        [MenuItem("众生之门 (Zhongsheng)/V27 烘焙全境地形图 (2048 手绘风 World Map)")]
        public static void BakeFromMenu() => Bake(true);

        public static void Bake(bool verbose)
        {
            var sw = Stopwatch.StartNew();
            EnsureFolder();

            int n = AtlasRes;
            float cell = WorldSize / (n - 1);
            var heights = new float[n * n];

            // ---------- Pass 1: 真实高度场 ----------
            for (int y = 0; y < n; y++)
            {
                float wz = y * cell - Half;
                for (int x = 0; x < n; x++)
                {
                    float wx = x * cell - Half;
                    heights[y * n + x] = ZhongshengWorldBuilder.SampleElevation(wx, wz);
                }
                if (verbose && (y & 511) == 0)
                    Debug.Log($"[V27-MAP] 高度场 {y * 100 / n}%  ({sw.Elapsed.TotalSeconds:F1}s)");
            }

            // ---------- Pass 2: 平滑境域色场（消除矩形硬边） ----------
            const int bres = 384;
            float bcell = WorldSize / (bres - 1);
            var field = new Color[bres * bres];
            for (int y = 0; y < bres; y++)
            {
                float wz = y * bcell - Half;
                for (int x = 0; x < bres; x++)
                {
                    float wx = x * bcell - Half;
                    Color acc = Color.black;
                    for (int s = 0; s < 5; s++)
                    {
                        // 5 点采样 + 强域扭曲 → 境域边界变成自然曲线
                        float ox = s == 1 ? 140f : s == 2 ? -150f : s == 3 ? 70f : s == 4 ? -60f : 0f;
                        float oz = s == 1 ? 90f : s == 2 ? -120f : s == 3 ? -80f : s == 4 ? 100f : 0f;
                        float sx = wx + ox, sz = wz + oz;
                        float w1 = (ZhongshengWorldBuilder.SampleFbm(sx * 0.0021f + 13.7f, sz * 0.0021f + 41.2f, 3) - 0.5f) * 620f;
                        float w2 = (ZhongshengWorldBuilder.SampleFbm(sx * 0.0021f + 77.3f, sz * 0.0021f + 8.9f, 3) - 0.5f) * 620f;
                        acc += BiomeBase(GameCatalog.GetBiome(new Vector3(sx + w1, 0f, sz + w2)));
                    }
                    field[y * bres + x] = acc / 5f;
                }
            }
            // 两遍盒式模糊
            var blurred = new Color[bres * bres];
            for (int pass = 0; pass < 1; pass++)
            {
                for (int y = 0; y < bres; y++)
                {
                    for (int x = 0; x < bres; x++)
                    {
                        Color acc = Color.black;
                        int cnt = 0;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            int yy = Mathf.Clamp(y + dy, 0, bres - 1);
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int xx = Mathf.Clamp(x + dx, 0, bres - 1);
                                acc += field[yy * bres + xx];
                                cnt++;
                            }
                        }
                        blurred[y * bres + x] = acc / cnt;
                    }
                }
                var tmp = field; field = blurred; blurred = tmp;
            }
            if (verbose) Debug.Log($"[V27-MAP] 境域色场完成 ({sw.Elapsed.TotalSeconds:F1}s)");

            // ---------- Pass 2.5: 高度低通（用于山体阴影，避免噪声把明暗打碎） ----------
            var hSmooth = new float[n * n];
            System.Array.Copy(heights, hSmooth, heights.Length);
            var hTmp = new float[n * n];
            for (int pass = 0; pass < 3; pass++)
            {
                for (int y = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        float acc = 0f;
                        int cnt = 0;
                        for (int d = -2; d <= 2; d++)
                        {
                            int xx = Mathf.Clamp(x + d, 0, n - 1);
                            acc += hSmooth[y * n + xx];
                            cnt++;
                        }
                        hTmp[y * n + x] = acc / cnt;
                    }
                }
                for (int x = 0; x < n; x++)
                {
                    for (int y = 0; y < n; y++)
                    {
                        float acc = 0f;
                        int cnt = 0;
                        for (int d = -2; d <= 2; d++)
                        {
                            int yy = Mathf.Clamp(y + d, 0, n - 1);
                            acc += hTmp[yy * n + x];
                            cnt++;
                        }
                        hSmooth[y * n + x] = acc / cnt;
                    }
                }
            }

            // ---------- Pass 3: 着色 ----------
            var px = new Color32[n * n];
            Vector3 L = new Vector3(-0.55f, 0.79f, 0.34f).normalized; // 西北高光
            const int ShadeSpan = 34;     // ~120m 采样跨度
            const float Exag = 13f;       // 垂直夸张：让平缓地形也能读出起伏

            for (int y = 0; y < n; y++)
            {
                float wz = y * cell - Half;
                int fy = Mathf.Clamp(Mathf.RoundToInt((wz + Half) / bcell), 0, bres - 1);
                for (int x = 0; x < n; x++)
                {
                    float wx = x * cell - Half;
                    float h = heights[y * n + x];
                    int idx = y * n + x;
                    int fx = Mathf.Clamp(Mathf.RoundToInt((wx + Half) / bcell), 0, bres - 1);
                    Color land = field[fy * bres + fx];

                    // --- 真实坡度（用于材质规则）---
                    int ms = 2;
                    float mhL = heights[y * n + Mathf.Max(0, x - ms)];
                    float mhR = heights[y * n + Mathf.Min(n - 1, x + ms)];
                    float mhD = heights[Mathf.Max(0, y - ms) * n + x];
                    float mhU = heights[Mathf.Min(n - 1, y + ms) * n + x];
                    float mspan = 2f * cell * ms;
                    Vector3 mnrm = new Vector3(-(mhR - mhL) / mspan, 1f, -(mhU - mhD) / mspan).normalized;
                    float realSlope = 1f - Mathf.Clamp01(mnrm.y);

                    // --- 夸张法线（用于山体阴影）---
                    int ds = ShadeSpan;
                    float hL = hSmooth[y * n + Mathf.Max(0, x - ds)];
                    float hR = hSmooth[y * n + Mathf.Min(n - 1, x + ds)];
                    float hD = hSmooth[Mathf.Max(0, y - ds) * n + x];
                    float hU = hSmooth[Mathf.Min(n - 1, y + ds) * n + x];
                    float sspan = 2f * cell * ds;
                    Vector3 nrm = new Vector3(-(hR - hL) / sspan * Exag, 1f, -(hU - hD) / sspan * Exag).normalized;
                    float shade = Mathf.Clamp01(Vector3.Dot(nrm, L));

                    BiomeId biome = GameCatalog.GetBiome(new Vector3(wx, h, wz));

                    if (h <= SeaLevel)
                    {
                        // ---- 水体 ----
                        float depth = Mathf.Clamp01((SeaLevel - h) / 7f);
                        Color deep = new Color(0.055f, 0.135f, 0.275f);
                        Color shallow = new Color(0.24f, 0.56f, 0.63f);
                        Color water = Color.Lerp(shallow, deep, Mathf.Pow(depth, 0.80f));

                        float big = ZhongshengWorldBuilder.SampleFbm(wx * 0.0032f + 5.5f, wz * 0.0032f + 2.5f, 3) - 0.5f;
                        water *= 1f + big * 0.16f;
                        float ripple = ZhongshengWorldBuilder.SampleFbm(wx * 0.019f + 5.5f, wz * 0.048f + 2.5f, 2) - 0.5f;
                        water *= 1f + ripple * 0.06f;

                        // 浅滩光晕
                        float shelf = Mathf.Clamp01(1f - (SeaLevel - h) / 4.2f);
                        water = Color.Lerp(water, new Color(0.46f, 0.78f, 0.76f), shelf * shelf * 0.34f);
                        // 海岸墨线
                        float coast = 1f - Mathf.Clamp01(Mathf.Abs(SeaLevel - h) / 1.7f);
                        water = Color.Lerp(water, new Color(0.11f, 0.18f, 0.21f), coast * 0.50f);

                        px[idx] = To32(water);
                        continue;
                    }

                    Color col = land;

                    // 高程分层染色（轻触，保留境域身份）
                    col = Color.Lerp(col, Hypsometric(h), 0.14f);
                    col *= 1f + Mathf.Clamp01(h / 300f) * 0.10f;

                    // 雪线（宽过渡，避免白斑）
                    float snowLine = (biome == BiomeId.AbyssalGlacier || biome == BiomeId.GlacierCrown) ? 132f
                                   : (biome == BiomeId.SnowPeaks) ? 150f
                                   : (biome == BiomeId.CelestialSea) ? 158f : 196f;
                    float jitter = (ZhongshengWorldBuilder.SampleFbm(wx * 0.0085f + 31f, wz * 0.0085f + 17f, 3) - 0.5f) * 32f;
                    float snowW = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(snowLine - 22f + jitter, snowLine + 44f + jitter, h));
                    snowW *= 1f - Mathf.Clamp01((realSlope - 0.42f) * 2.2f);
                    float snowMask = ZhongshengWorldBuilder.SampleFbm(wx * 0.0052f + 71f, wz * 0.0052f + 29f, 4);
                    snowW *= Mathf.Lerp(0.62f, 1f, Mathf.Clamp01(snowMask * 1.35f));
                    Color snowCol = Color.Lerp(new Color(0.58f, 0.70f, 0.86f), new Color(0.93f, 0.972f, 1f), Mathf.Clamp01(shade * 1.18f));
                    col = Color.Lerp(col, snowCol, snowW * 0.90f);

                    // 陡坡露岩
                    float rockW = Mathf.Clamp01((realSlope - 0.36f) * 2.0f) * (1f - snowW * 0.7f);
                    col = Color.Lerp(col, RockTint(biome, wx, wz), rockW * 0.62f);

                    // 植被斑块（只在绿地里）
                    float greenness = col.g - Mathf.Max(col.r, col.b) * 0.82f;
                    if (greenness > 0.02f)
                    {
                        float canopy = ZhongshengWorldBuilder.SampleFbm(wx * 0.0038f + 51.7f, wz * 0.0038f + 22.4f, 4);
                        float canopyW = Mathf.Clamp01((canopy - 0.48f) * 2.2f);
                        col = Color.Lerp(col, col * 0.86f + new Color(0.02f, 0.04f, 0.03f), canopyW * 0.10f);

                        float dry = Mathf.Clamp01((ZhongshengWorldBuilder.SampleFbm(wx * 0.0062f + 19f, wz * 0.0062f + 61f, 3) - 0.56f) * 3.4f);
                        col = Color.Lerp(col, new Color(0.64f, 0.59f, 0.34f), dry * 0.07f);

                        float grain = ZhongshengWorldBuilder.SampleFbm(wx * 0.026f + 7.7f, wz * 0.026f + 90.3f, 2) - 0.5f;
                        col *= 1f + grain * 0.035f;
                    }

                    // 山体阴影（柔和、有方向感；雪面加强明暗）
                    float lum = 0.84f + 0.26f * Mathf.Pow(shade, 0.90f);
                    lum = Mathf.Lerp(lum, 0.70f + 0.42f * Mathf.Pow(shade, 0.95f), snowW);
                    col *= lum;

                    // 脊线提亮：正对光且陡的地方再亮一点，强化山形
                    float ridgeLight = Mathf.Clamp01((shade - 0.72f) * 3.2f) * Mathf.Clamp01(nrm.y < 1f ? (1f - nrm.y) * 6f : 0f);
                    col += new Color(0.05f, 0.045f, 0.03f) * ridgeLight;

                    // 冰裂缝：雪原上拉出细密裂纹，避免大片死白像雾
                    if (snowW > 0.35f)
                    {
                        float cr = Mathf.Abs(ZhongshengWorldBuilder.SampleRidgedFbm(wx * 0.0125f + 3.1f, wz * 0.0125f + 7.7f, 3) - 0.62f);
                        float crack = 1f - Mathf.Clamp01(cr / 0.030f);
                        col *= 1f - crack * 0.30f * snowW;
                        float mottle = ZhongshengWorldBuilder.SampleFbm(wx * 0.018f + 44f, wz * 0.018f + 12f, 2) - 0.5f;
                        col = Color.Lerp(col, new Color(0.62f, 0.74f, 0.88f), Mathf.Clamp01(mottle) * 0.16f * snowW);
                    }

                    // 山脊墨线（陡坡压暗，强化山形边缘）
                    col *= 1f - Mathf.Clamp01((realSlope - 0.24f) * 1.9f) * 0.16f;

                    // 等高线
                    float ch = h / 20f;
                    float frac = ch - Mathf.Floor(ch);
                    float contour = 1f - Mathf.Clamp01(Mathf.Min(frac, 1f - frac) / 0.06f);
                    col *= 1f - 0.070f * contour * Mathf.Clamp01((realSlope - 0.015f) * 16f);

                    // 纸面暖调
                    col = Color.Lerp(col, new Color(0.97f, 0.945f, 0.875f), 0.04f);

                    // 全局分级：提饱和 + 提对比，让境域色重新分明
                    float luma = col.r * 0.299f + col.g * 0.587f + col.b * 0.114f;
                    col = Color.Lerp(new Color(luma, luma, luma), col, 1.30f);
                    col = new Color(
                        Mathf.Clamp01((col.r - 0.5f) * 1.12f + 0.5f),
                        Mathf.Clamp01((col.g - 0.5f) * 1.12f + 0.5f),
                        Mathf.Clamp01((col.b - 0.5f) * 1.12f + 0.5f));
                    px[idx] = To32(col);
                }
                if (verbose && (y & 511) == 0)
                    Debug.Log($"[V27-MAP] 着色 {y * 100 / n}%  ({sw.Elapsed.TotalSeconds:F1}s)");
            }

            // ---------- Pass 4: 道路与城镇 ----------
            StampRoads(px, n, cell);
            StampSettlements(px, n, cell);

            // ---------- 输出 PNG ----------
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false, false);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(AtlasAssetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(AtlasAssetPath, ImportAssetOptions.ForceUpdate);
            ConfigureImporter();

            if (verbose)
                Debug.Log($"[V27-MAP-PASS] 全境地形图已烘焙 {AtlasAssetPath} ({n}×{n})，总耗时 {sw.Elapsed.TotalSeconds:F1}s");
        }

        // ==================== 调色 ====================

        /// <summary>境域基础色（已做去饱和，避免大色块刺眼）。</summary>
        private static Color BiomeBase(BiomeId b)
        {
            Color c;
            switch (b)
            {
                case BiomeId.GatePlaza:         c = new Color(0.48f, 0.60f, 0.34f); break;
                case BiomeId.GiantForest:       c = new Color(0.18f, 0.44f, 0.25f); break;
                case BiomeId.LanxiLake:         c = new Color(0.32f, 0.54f, 0.42f); break;
                case BiomeId.AncientRuins:      c = new Color(0.66f, 0.50f, 0.32f); break;
                case BiomeId.SnowPeaks:         c = new Color(0.72f, 0.78f, 0.84f); break;
                case BiomeId.TownHub:           c = new Color(0.68f, 0.60f, 0.42f); break;
                case BiomeId.EmeraldCanyon:     c = new Color(0.42f, 0.56f, 0.32f); break;
                case BiomeId.BlossomValley:     c = new Color(0.72f, 0.52f, 0.58f); break;
                case BiomeId.ObsidianHighlands: c = new Color(0.30f, 0.26f, 0.31f); break;
                case BiomeId.MirrorSea:         c = new Color(0.20f, 0.48f, 0.48f); break;
                case BiomeId.Dragonspine:       c = new Color(0.70f, 0.54f, 0.26f); break;
                case BiomeId.GlacierCrown:      c = new Color(0.68f, 0.77f, 0.85f); break;
                case BiomeId.SunkenColossus:    c = new Color(0.56f, 0.34f, 0.24f); break;
                case BiomeId.CelestialSea:      c = new Color(0.22f, 0.50f, 0.58f); break;
                case BiomeId.JadeSwordPeaks:    c = new Color(0.20f, 0.48f, 0.38f); break;
                case BiomeId.AbyssalGlacier:    c = new Color(0.64f, 0.76f, 0.86f); break;
                case BiomeId.CrimsonCaldera:    c = new Color(0.48f, 0.23f, 0.18f); break;
                default:                        c = new Color(0.38f, 0.47f, 0.38f); break;
            }
            return c;
        }

        private static Color Hypsometric(float h)
        {
            Color c;
            if (h < 30f)      c = Color.Lerp(new Color(0.40f, 0.50f, 0.32f), new Color(0.47f, 0.52f, 0.32f), h / 30f);
            else if (h < 80f) c = Color.Lerp(new Color(0.47f, 0.52f, 0.32f), new Color(0.53f, 0.48f, 0.31f), (h - 30f) / 50f);
            else if (h < 150f) c = Color.Lerp(new Color(0.53f, 0.48f, 0.31f), new Color(0.48f, 0.42f, 0.35f), (h - 80f) / 70f);
            else              c = Color.Lerp(new Color(0.48f, 0.42f, 0.35f), new Color(0.60f, 0.60f, 0.61f), Mathf.Clamp01((h - 150f) / 90f));
            return c;
        }

        private static Color RockTint(BiomeId b, float wx, float wz)
        {
            float v = ZhongshengWorldBuilder.SampleFbm(wx * 0.012f + 4f, wz * 0.012f + 8f, 2) - 0.5f;
            Color rock;
            switch (b)
            {
                case BiomeId.CrimsonCaldera:    rock = new Color(0.32f, 0.20f, 0.17f); break;
                case BiomeId.ObsidianHighlands: rock = new Color(0.23f, 0.21f, 0.24f); break;
                case BiomeId.AbyssalGlacier:
                case BiomeId.GlacierCrown:      rock = new Color(0.55f, 0.61f, 0.67f); break;
                case BiomeId.JadeSwordPeaks:    rock = new Color(0.35f, 0.41f, 0.36f); break;
                default:                        rock = new Color(0.45f, 0.41f, 0.36f); break;
            }
            rock *= 1f + v * 0.16f;
            return rock;
        }

        // ==================== 矢量叠加 ====================

        private static void StampRoads(Color32[] px, int n, float cell)
        {
            var road = new Color(0.95f, 0.88f, 0.68f);
            var edge = new Color(0.40f, 0.33f, 0.22f);
            var roads = ZhongshengWorldBuilder.AdventureRoads;
            for (int r = 0; r < roads.Length; r++)
            {
                var pts = roads[r];
                // 先压一层暗边，再加亮面，形成「有描边的官道」
                for (int s = 0; s < pts.Length - 1; s++)
                    StampSegment(px, n, cell, pts[s], pts[s + 1], 11.5f, edge, 0.34f, true);
                for (int s = 0; s < pts.Length - 1; s++)
                    StampSegment(px, n, cell, pts[s], pts[s + 1], 6.4f, road, 0.82f, true);
            }
        }

        private static void StampSegment(Color32[] px, int n, float cell, Vector2 a, Vector2 b, float widthM, Color col, float alpha, bool onlyLand)
        {
            int minX = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.x, b.x) - widthM + Half) / cell), 0, n - 1);
            int maxX = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(a.x, b.x) + widthM + Half) / cell), 0, n - 1);
            int minY = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(a.y, b.y) - widthM + Half) / cell), 0, n - 1);
            int maxY = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(a.y, b.y) + widthM + Half) / cell), 0, n - 1);
            Vector2 ab = b - a;
            float len2 = Mathf.Max(0.001f, ab.sqrMagnitude);
            for (int y = minY; y <= maxY; y++)
            {
                float wz = y * cell - Half;
                for (int x = minX; x <= maxX; x++)
                {
                    float wx = x * cell - Half;
                    float t = Mathf.Clamp01(Vector2.Dot(new Vector2(wx, wz) - a, ab) / len2);
                    float dd = Vector2.Distance(new Vector2(wx, wz), a + ab * t);
                    if (dd > widthM) continue;
                    if (onlyLand && ZhongshengWorldBuilder.SampleElevation(wx, wz) <= SeaLevel + 0.2f) continue;
                    float w = 1f - Mathf.Clamp01(dd / widthM);
                    float a2 = Mathf.Clamp01(alpha * w * w);
                    if (a2 <= 0.001f) continue;
                    int i = y * n + x;
                    Color32 cur = px[i];
                    px[i] = new Color32(
                        (byte)Mathf.Lerp(cur.r, col.r * 255f, a2),
                        (byte)Mathf.Lerp(cur.g, col.g * 255f, a2),
                        (byte)Mathf.Lerp(cur.b, col.b * 255f, a2), 255);
                }
            }
        }

        private static void StampSettlements(Color32[] px, int n, float cell)
        {
            StampDisc(px, n, cell, new Vector2(0f, 4f), 52f, new Color(0.80f, 0.71f, 0.52f), 0.60f);
            StampDisc(px, n, cell, new Vector2(0f, 18f), 30f, new Color(0.88f, 0.80f, 0.60f), 0.72f);

            Vector2[] villages =
            {
                new Vector2(0f, 1860f), new Vector2(-920f, 2420f), new Vector2(960f, 2460f),
                new Vector2(2420f, 2260f), new Vector2(2420f, -2180f), new Vector2(1980f, -680f),
                new Vector2(1260f, -2520f), new Vector2(-1460f, -2480f), new Vector2(-2360f, 2240f),
                new Vector2(-1080f, 840f), new Vector2(1080f, -760f), new Vector2(1160f, 60f),
                new Vector2(-240f, -1120f), new Vector2(520f, -1080f), new Vector2(-1140f, 80f),
                new Vector2(365f, 115f), new Vector2(-220f, 48f), new Vector2(420f, 415f)
            };
            for (int i = 0; i < villages.Length; i++)
                StampDisc(px, n, cell, villages[i], 26f, new Color(0.86f, 0.77f, 0.57f), 0.42f);
        }

        private static void StampDisc(Color32[] px, int n, float cell, Vector2 c, float radiusM, Color col, float alpha)
        {
            int r = Mathf.CeilToInt(radiusM / cell) + 1;
            int cx = Mathf.RoundToInt((c.x + Half) / cell);
            int cy = Mathf.RoundToInt((c.y + Half) / cell);
            for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(n - 1, cy + r); y++)
            {
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(n - 1, cx + r); x++)
                {
                    float wx = x * cell - Half, wz = y * cell - Half;
                    float dd = Vector2.Distance(new Vector2(wx, wz), c);
                    if (dd > radiusM) continue;
                    float w = 1f - Mathf.Clamp01(dd / radiusM);
                    float a2 = Mathf.Clamp01(alpha * w * w);
                    int i = y * n + x;
                    Color32 cur = px[i];
                    px[i] = new Color32(
                        (byte)Mathf.Lerp(cur.r, col.r * 255f, a2),
                        (byte)Mathf.Lerp(cur.g, col.g * 255f, a2),
                        (byte)Mathf.Lerp(cur.b, col.b * 255f, a2), 255);
                }
            }
        }

        // ==================== 工具 ====================

        private static Color32 To32(Color c) => new Color32(
            (byte)(Mathf.Clamp01(c.r) * 255f),
            (byte)(Mathf.Clamp01(c.g) * 255f),
            (byte)(Mathf.Clamp01(c.b) * 255f), 255);

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(AtlasFolder)) AssetDatabase.CreateFolder("Assets/Resources", "WorldMap");
        }

        private static void ConfigureImporter()
        {
            var ti = AssetImporter.GetAtPath(AtlasAssetPath) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100f;
            ti.mipmapEnabled = true;
            ti.filterMode = FilterMode.Trilinear;
            ti.anisoLevel = 4;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.alphaIsTransparency = false;
            ti.SaveAndReimport();
        }
    }
}
#endif
