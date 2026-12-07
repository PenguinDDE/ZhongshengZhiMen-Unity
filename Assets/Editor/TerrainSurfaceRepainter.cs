#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V27 地表质感重绘：
    /// 只改 TerrainData 的 Alphamap（贴图层混合），【完全不动高度场】——因此碰撞、道路坡度、游泳水深全部零影响。
    /// 做法：保留原 5 层里已经画好的石板路 / 沙滩 / 岩壁 / 雪，仅把「草地」这一层拆成
    /// 草甸 / 枯草 / 林下腐殖 三种变体，按低频噪声成大块分布，消除 52.7 km² 一片纯绿的“高尔夫球场”观感。
    /// </summary>
    public static class TerrainSurfaceRepainter
    {
        private const string ScenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";
        private const string TerrainAssetPath = "Assets/Generated/Photoreal_Terrain.asset";
        private static readonly string BackupPath = System.IO.Path.Combine(System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..")), "Backups", "Photoreal_Terrain_V27_before_repaint.asset");

        [MenuItem("众生之门 (Zhongsheng)/V27 重绘地表质感（草甸/枯草/林下）")]
        public static void RepaintFromMenu()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Repaint();
        }

        public static void Repaint()
        {
            var terr = Terrain.activeTerrain;
            if (terr == null || terr.terrainData == null)
            {
                Debug.LogError("[V27-SURFACE] 场景里没有 Terrain，中止。");
                return;
            }
            var td = terr.terrainData;

            // 备份（asset 文件拷到工程外，避免被 Unity 当成资源导入）
            if (File.Exists(TerrainAssetPath))
            {
                string dir = Path.GetDirectoryName(BackupPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.Copy(TerrainAssetPath, BackupPath, true);
                Debug.Log("[V27-SURFACE] 地形资产已备份到 " + BackupPath);
            }

            int res = td.alphamapResolution;
            int layers = td.alphamapLayers;
            if (layers < 5)
            {
                Debug.LogError($"[V27-SURFACE] 图层数异常 {layers}，中止。");
                return;
            }

            var old = td.GetAlphamaps(0, 0, res, res);

            // ---- 新增三层：枯草 / 林下腐殖 / 赤渊玄武火山岩 ----
            var baseLayers = td.terrainLayers;
            var meadowTex = baseLayers[0].diffuseTexture;
            var dryLayer = MakeLayer("Layer5_DryMeadow", "Assets/Generated/Layer5_DryMeadow.terrainlayer",
                meadowTex, new Vector2(22f, 22f), new Color(0.95f, 0.83f, 0.47f), null);
            var floorLayer = MakeLayer("Layer6_ForestFloor", "Assets/Generated/Layer6_ForestFloor.terrainlayer",
                meadowTex, new Vector2(18f, 18f), new Color(0.16f, 0.25f, 0.14f), null);
            var rockDiff = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/RuinsRock/aerial_rocks_01_Diffuse.jpg") ?? baseLayers[3].diffuseTexture;
            var rockNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/RuinsRock/aerial_rocks_01_nor_gl.jpg") ?? baseLayers[3].normalMapTexture;
            var basaltLayer = MakeLayer("Layer7_CrimsonBasalt", "Assets/Generated/Layer7_CrimsonBasalt.terrainlayer",
                rockDiff, new Vector2(54f, 54f), new Color(0.42f, 0.22f, 0.18f), rockNorm);

            // Replace squiggle-patterned snow diffuse texture with a clean subtle-grain alpine snow texture
            if (baseLayers[4] != null)
            {
                string cleanSnowPath = "Assets/Generated/V37_CleanSnowAlbedo.png";
                var snowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(cleanSnowPath);
                if (snowTex == null)
                {
                    snowTex = new Texture2D(128, 128, TextureFormat.RGBA32, true);
                    for (int py = 0; py < 128; py++)
                        for (int px = 0; px < 128; px++)
                        {
                            float g = Mathf.PerlinNoise(px * 0.14f + 3.1f, py * 0.14f + 7.4f);
                            float v = Mathf.Lerp(0.90f, 0.99f, g);
                            snowTex.SetPixel(px, py, new Color(v * 0.96f, v * 0.98f, v, 1f));
                        }
                    snowTex.Apply(true);
                    File.WriteAllBytes(cleanSnowPath, snowTex.EncodeToPNG());
                    AssetDatabase.ImportAsset(cleanSnowPath);
                    snowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(cleanSnowPath);
                }
                baseLayers[4].diffuseTexture = snowTex;
                baseLayers[4].normalMapTexture = null;
                baseLayers[4].tileSize = new Vector2(36f, 36f);
                baseLayers[4].normalScale = 0.10f;
                baseLayers[4].smoothness = 0.08f;
                EditorUtility.SetDirty(baseLayers[4]);
            }
            if (baseLayers[3] != null)
            {
                baseLayers[3].tileSize = new Vector2(34f, 34f);
                baseLayers[3].diffuseRemapMax = new Color(0.36f, 0.41f, 0.48f, 1f);
                EditorUtility.SetDirty(baseLayers[3]);
            }
            if (baseLayers[2] != null)
            {
                baseLayers[2].tileSize = new Vector2(30f, 30f);
                EditorUtility.SetDirty(baseLayers[2]);
            }

            var newLayers = new TerrainLayer[8];
            for (int i = 0; i < 5; i++) newLayers[i] = baseLayers[i];
            newLayers[5] = dryLayer;
            newLayers[6] = floorLayer;
            newLayers[7] = basaltLayer;
            td.terrainLayers = newLayers;

            // ---- 重新分配：草地的份额拆成 草甸 / 枯草 / 林下 / 火山赤渊岩 ----
            var dst = new float[res, res, 8];
            float half = td.size.x * 0.5f;
            float step = td.size.x / (res - 1);

            for (int y = 0; y < res; y++)
            {
                float wz = y * step - half;
                for (int x = 0; x < res; x++)
                {
                    float wx = x * step - half;

                    float wCobble = old[y, x, 1];
                    float wSand = old[y, x, 2];
                    float wCliff = old[y, x, 3];
                    float wSnow = old[y, x, 4];
                    float wGrass = old[y, x, 0];

                    // 生态边界 4 采样噪声抖动，彻底消除生硬的直线割裂感
                    float jx = (ZhongshengWorldBuilder.SampleFbm(wx * 0.0036f + 17.1f, wz * 0.0036f + 83.4f, 3) - 0.5f) * 420f;
                    float jz = (ZhongshengWorldBuilder.SampleFbm(wx * 0.0036f + 61.9f, wz * 0.0036f + 29.7f, 3) - 0.5f) * 420f;
                    var b = GameCatalog.GetBiome(new Vector3(wx + jx, 0f, wz + jz));
                    var bAlt = GameCatalog.GetBiome(new Vector3(wx - jx * 0.7f, 0f, wz - jz * 0.7f));
                    float uNorm = (wx + half) / td.size.x;
                    float vNorm = (wz + half) / td.size.z;
                    float slope = td.GetSteepness(uNorm, vNorm);
                    float wy = td.GetInterpolatedHeight(uNorm, vNorm);
                    // 只有草地份额才细分
                    float dry = 0f, floor = 0f;
                    if (wGrass > 0.001f)
                    {
                        // 枯草大斑块（约 220m 尺度），缓坡更明显
                        float n1 = ZhongshengWorldBuilder.SampleFbm(wx * 0.0046f + 12.3f, wz * 0.0046f + 71.9f, 4);
                        dry = Mathf.Clamp01((n1 - 0.50f) * 2.4f);

                        // 林下腐殖：与成簇森林共用同一套 600m 密度场，深绿底色正好托在树林下方（远看连成森林块）
                        float dens = ZhongshengWorldBuilder.SampleFbm(wx * 0.0016f + 11.3f, wz * 0.0016f + 5.7f, 4);
                        float gaps = ZhongshengWorldBuilder.SampleFbm(wx * 0.0125f + 71f, wz * 0.0125f + 33f, 2);
                        floor = Mathf.Clamp01((dens - 0.50f) * 5.0f - (1f - gaps) * 0.35f);

                        // 极地/荒漠境域不铺枯草
                        bool cold = b == BiomeId.AbyssalGlacier || b == BiomeId.GlacierCrown || b == BiomeId.SnowPeaks
                                 || b == BiomeId.CrimsonCaldera || b == BiomeId.ObsidianHighlands;
                        if (cold) { dry *= 0.25f; floor *= 0.30f; }

                        dry = Mathf.Min(dry, 0.85f) * 0.72f;
                        floor = Mathf.Min(floor, 0.95f) * 0.92f;
                    }

                    float rest = Mathf.Max(0f, 1f - dry - floor);
                    float cGrass = wGrass * rest;
                    float cDry = wGrass * dry;
                    float cFloor = wGrass * floor;
                    float cCliff = wCliff;
                    float cBasalt = 0f;

                    bool isVolc = b == BiomeId.CrimsonCaldera || b == BiomeId.ObsidianHighlands || b == BiomeId.SunkenColossus;
                    bool altVolc = bAlt == BiomeId.CrimsonCaldera || bAlt == BiomeId.ObsidianHighlands || bAlt == BiomeId.SunkenColossus;
                    if (isVolc || altVolc)
                    {
                        float vN = ZhongshengWorldBuilder.SampleFbm(wx * 0.0055f + 29.1f, wz * 0.0055f + 91.3f, 3);
                        float edgeBlend = (isVolc && altVolc) ? 1.0f : 0.45f;
                        float volcanicMix = (b == BiomeId.CrimsonCaldera ? Mathf.Lerp(0.62f, 0.88f, vN) : Mathf.Lerp(0.38f, 0.68f, vN)) * edgeBlend;
                        cBasalt = (cGrass + cCliff) * volcanicMix;
                        cGrass *= (1f - volcanicMix);
                        cCliff *= (1f - volcanicMix);
                    }
                    else if (b == BiomeId.Dragonspine || b == BiomeId.AncientRuins)
                    {
                        float dShift = cGrass * 0.58f;
                        cDry += dShift;
                        cGrass -= dShift;
                    }
                    else if (b == BiomeId.AbyssalGlacier || b == BiomeId.GlacierCrown || b == BiomeId.SnowPeaks)
                    {
                        // 陡坡与山脊直接从积雪中剥离露出深色阿尔卑斯花岗岩悬崖，彻底打破纯白单调感
                        float ridgeN = ZhongshengWorldBuilder.SampleFbm(wx * 0.014f + 3.7f, wz * 0.014f + 11.2f, 3);
                        float expose = Mathf.Clamp01(Mathf.Max((slope - 13f) / 16f, (ridgeN - 0.50f) * 2.6f));
                        float sShift = (cGrass + cDry) * 0.80f;
                        wSnow += sShift;
                        float transfer = wSnow * expose * 0.88f;
                        cCliff += transfer;
                        wSnow -= transfer;
                        cGrass *= 0.20f;
                        cDry *= 0.20f;
                    }

                    // 湖岸鹅卵石与浅滩过渡带：消除陡坡直插蓝色水面
                    if (wy < GameCatalog.WaterLevel + 2.6f && wy > GameCatalog.WaterLevel - 2.2f)
                    {
                        float shoreT = Mathf.Clamp01(1f - Mathf.Abs(wy - GameCatalog.WaterLevel) / 2.6f);
                        float sandAdd = (cGrass + cDry + cFloor) * (shoreT * 0.75f);
                        wSand += sandAdd;
                        cGrass *= (1f - shoreT * 0.75f);
                        cDry *= (1f - shoreT * 0.75f);
                        cFloor *= (1f - shoreT * 0.75f);
                    }

                    if (wCobble > 0.02f)
                    {
                        float mossNoise = ZhongshengWorldBuilder.SampleFbm(wx * 0.095f + 41.2f, wz * 0.095f + 19.8f, 4);
                        float dirtNoise = ZhongshengWorldBuilder.SampleFbm(wx * 0.058f + 83.5f, wz * 0.058f + 64.1f, 3);
                        float edgeFactor = Mathf.Clamp01((0.96f - wCobble) * 3.0f);
                        float cobbleMoss = Mathf.Clamp01((mossNoise - 0.48f) * 2.8f) * (0.34f + 0.36f * edgeFactor);
                        float cobbleDirt = Mathf.Clamp01((dirtNoise - 0.50f) * 2.4f) * (0.22f + 0.28f * edgeFactor);
                        float cobbleKeep = Mathf.Clamp01(1f - cobbleMoss - cobbleDirt);
                        cFloor += wCobble * cobbleMoss;
                        cDry += wCobble * cobbleDirt;
                        wCobble *= cobbleKeep;
                    }

                    dst[y, x, 0] = cGrass;
                    dst[y, x, 1] = wCobble;
                    dst[y, x, 2] = wSand;
                    dst[y, x, 3] = cCliff;
                    dst[y, x, 4] = wSnow;
                    dst[y, x, 5] = cDry;
                    dst[y, x, 6] = cFloor;
                    dst[y, x, 7] = cBasalt;
                }
                if ((y & 255) == 0) Debug.Log($"[V27-SURFACE] 重绘 {y * 100 / res}%");
            }

            td.SetAlphamaps(0, 0, dst);
            EditorUtility.SetDirty(td);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[V27-SURFACE-PASS] 地表重绘完成：8 层（草甸/石板/沙滩/岩壁/雪/枯草/林下/赤渊火山岩），高度场与碰撞未改动。");
        }

        private static TerrainLayer MakeLayer(string name, string path, Texture2D diff, Vector2 tile, Color tint, Texture2D norm)
        {
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            var layer = new TerrainLayer
            {
                tileSize = tile,
                diffuseTexture = diff,
                normalMapTexture = norm,
                normalScale = norm != null ? 1.15f : 1.0f,
                smoothness = 0.04f,
                diffuseRemapMax = tint
            };
            AssetDatabase.CreateAsset(layer, path);
            return layer;
        }
    }
}
#endif
