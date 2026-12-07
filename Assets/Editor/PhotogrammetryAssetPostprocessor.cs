#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// Precision PBR & Photogrammetry Material Upgrader for Unity 6 URP:
    /// - Enables mipMapsPreserveCoverage on all foliage alpha/mask maps so distant forests stay LUSH & FULL!
    /// - Binds exact per-submesh textures (trunk vs branches vs leaves/needles/twigs vs glass!)
    /// - Uses custom ZhongshengAAA/PhotorealFoliage shader for crisp backlit foliage cutouts + soft shadows!
    /// - Forces double-sided rendering on cliff walls (rock_face_01/02) so photogrammetry shells never vanish!
    /// - Turns lantern glass into warm glowing amber candle glass!
    /// </summary>
    public class PhotogrammetryAssetPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Art/", StringComparison.OrdinalIgnoreCase)) return;
            var importer = assetImporter as ModelImporter;
            if (importer == null) return;

            importer.optimizeMeshPolygons = false;
            importer.optimizeMeshVertices = false;
            importer.generateSecondaryUV = false;
            importer.importBlendShapes = false;
            importer.meshCompression = ModelImporterMeshCompression.Low;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/", StringComparison.OrdinalIgnoreCase)) return;
            var importer = assetImporter as TextureImporter;
            if (importer == null) return;

            string lower = assetPath.ToLowerInvariant();
            string fileName = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            bool isNormalMap = fileName.Contains("_nor_") || fileName.EndsWith("_nor") ||
                               fileName.Contains("_normal") || fileName.Contains("-normal") ||
                               fileName.Contains("_nrm") || fileName.EndsWith("normal");
            if (isNormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
            }
            else if (lower.Contains("_alpha") || lower.Contains("_mask"))
            {
                importer.sRGBTexture = false;
                importer.mipMapsPreserveCoverage = true;
                importer.alphaTestReferenceValue = 0.28f;
            }
            else if (lower.Contains("_rough") || lower.Contains("_arm") || lower.Contains("_ao") || lower.Contains("_disp"))
            {
                importer.sRGBTexture = false;
            }
            else if (lower.EndsWith(".hdr"))
            {
                importer.textureShape = TextureImporterShape.TextureCube;
                importer.maxTextureSize = 2048;
            }
            else
            {
                if (importer.textureType == TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = true;
                }
                if (lower.Contains("leaf") || lower.Contains("leaves") || lower.Contains("twig") || lower.Contains("needle") || lower.Contains("fern") || lower.Contains("shrub") || lower.Contains("bush") || lower.Contains("petal") || lower.Contains("flower"))
                {
                    importer.mipMapsPreserveCoverage = true;
                    importer.alphaTestReferenceValue = 0.28f;
                }
                importer.maxTextureSize = 2048;
            }
        }

        public static void ApplyPhotogrammetryURPMaterials(GameObject instance, string fbxAssetPath, bool isFoliageModel)
        {
            if (instance == null || string.IsNullOrEmpty(fbxAssetPath)) return;
            string dir = Path.GetDirectoryName(fbxAssetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(dir)) return;

            var urpLit = Shader.Find("Universal Render Pipeline/Lit");
            var foliageShader = Shader.Find("ZhongshengAAA/PhotorealFoliage") ?? urpLit;
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (urpLit == null) return;

            string modelId = Path.GetFileNameWithoutExtension(fbxAssetPath).ToLowerInvariant();
            string[] texPaths = AssetDatabase.FindAssets("t:Texture2D", new[] { dir })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(p => p.Length)
                .ToArray();

            bool isCliffWall = modelId.Contains("rock_face");

            foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials;
                var upgraded = new Material[shared.Length];
                for (int i = 0; i < shared.Length; i++)
                {
                    var srcMat = shared[i];
                    string matName = srcMat != null ? srcMat.name.ToLowerInvariant() : $"slot{i}";

                    string matKey = $"{modelId}_{Sanitize(matName)}";
                    string matAssetPath = $"Assets/Generated/PBRMats/{matKey}.mat";

                    var urpMat = AssetDatabase.LoadAssetAtPath<Material>(matAssetPath);

                    // 1. Lantern Glass -> warm candle-lit frosted amber glass (always update in-place to replace old HDR yellow!)
                    if (matName.Contains("glass"))
                    {
                        if (urpMat == null)
                        {
                            urpMat = new Material(urpLit);
                            AssetDatabase.CreateAsset(urpMat, matAssetPath);
                        }
                        else if (urpMat.shader != urpLit)
                        {
                            urpMat.shader = urpLit;
                        }
                        urpMat.SetColor("_BaseColor", new Color(0.92f, 0.76f, 0.46f, 1f));
                        urpMat.SetFloat("_Smoothness", 0.58f);
                        urpMat.SetFloat("_Metallic", 0.05f);
                        urpMat.EnableKeyword("_EMISSION");
                        urpMat.SetColor("_EmissionColor", new Color(0.75f, 0.44f, 0.14f, 1f));
                        EditorUtility.SetDirty(urpMat);
                        upgraded[i] = urpMat;
                        continue;
                    }

                    if (urpMat == null)
                    {
                        if (!Directory.Exists("Assets/Generated/PBRMats")) Directory.CreateDirectory("Assets/Generated/PBRMats");

                        // Determine exact sub-part token for multi-material trees/piers/roots
                        string subHint = ExtractSubHint(matName, modelId);

                        Texture2D diff = FindBestTex(texPaths, subHint, new[] { "_diff_" });
                        Texture2D alpha = FindBestTex(texPaths, subHint, new[] { "_alpha_", "_mask_" });
                        Texture2D norm = FindBestTex(texPaths, subHint, new[] { "_nor_gl_", "_nor_" });

                        bool isWoodOrBark = subHint == "bark" || subHint == "trunk" || subHint == "branches" || subHint == "planks" || subHint == "poles" || subHint == "wood";
                        bool useFoliageShader = !isWoodOrBark && (alpha != null || subHint == "leaves" || subHint == "leaf" || subHint == "twig" || subHint == "needle" || subHint == "needles" || (isFoliageModel && subHint == ""));

                        if (useFoliageShader && foliageShader != null)
                        {
                            urpMat = new Material(foliageShader);
                            if (diff != null) urpMat.SetTexture("_BaseMap", diff);
                            else if (srcMat != null && srcMat.HasProperty("_BaseMap") && srcMat.GetTexture("_BaseMap") != null)
                                urpMat.SetTexture("_BaseMap", srcMat.GetTexture("_BaseMap"));
                            else if (srcMat != null && srcMat.HasProperty("_MainTex") && srcMat.mainTexture != null)
                                urpMat.SetTexture("_BaseMap", srcMat.mainTexture);

                            if (alpha != null) urpMat.SetTexture("_AlphaMap", alpha);
                            if (norm != null) urpMat.SetTexture("_BumpMap", norm);

                            bool isConifer = modelId.Contains("fir") || modelId.Contains("pine");
                            urpMat.SetColor("_BaseColor", isConifer ? new Color(0.84f, 0.94f, 0.80f, 1f) : new Color(0.92f, 0.98f, 0.88f, 1f));
                            urpMat.SetFloat("_Cutoff", 0.24f);
                            urpMat.SetFloat("_Translucency", 0.45f);
                            urpMat.SetFloat("_WindStrength", modelId.Contains("tree") || isConifer ? 0.055f : 0.11f);
                        }
                        else
                        {
                            urpMat = new Material(urpLit);
                            if (diff != null) urpMat.SetTexture("_BaseMap", diff);
                            else if (srcMat != null && srcMat.HasProperty("_BaseMap") && srcMat.GetTexture("_BaseMap") != null)
                                urpMat.SetTexture("_BaseMap", srcMat.GetTexture("_BaseMap"));
                            else if (srcMat != null && srcMat.HasProperty("_MainTex") && srcMat.mainTexture != null)
                                urpMat.SetTexture("_BaseMap", srcMat.mainTexture);

                            urpMat.SetColor("_BaseColor", Color.white);
                            if (norm != null)
                            {
                                urpMat.SetTexture("_BumpMap", norm);
                                urpMat.SetFloat("_BumpScale", 1.25f);
                                urpMat.EnableKeyword("_NORMALMAP");
                            }

                            bool isMetal = modelId.Contains("iron") || modelId.Contains("gate") || matName.Contains("metal");
                            urpMat.SetFloat("_Metallic", isMetal ? 0.78f : 0.0f);
                            urpMat.SetFloat("_Smoothness", isMetal ? 0.45f : isWoodOrBark ? 0.10f : 0.16f);

                            if (isCliffWall)
                            {
                                urpMat.SetFloat("_Cull", 0f);
                            }
                        }

                        AssetDatabase.CreateAsset(urpMat, matAssetPath);
                    }
                    upgraded[i] = urpMat;
                }
                r.sharedMaterials = upgraded;
            }
        }

        private static string ExtractSubHint(string matName, string modelId)
        {
            if (matName.Contains("leaves")) return "leaves";
            if (matName.Contains("leaf")) return "leaf";
            if (matName.Contains("needles")) return "needles";
            if (matName.Contains("needle")) return "needle";
            if (matName.Contains("twig")) return "twig";
            if (matName.Contains("branches") || matName.Contains("branch")) return "branches";
            if (matName.Contains("bark")) return "bark";
            if (matName.Contains("trunk") || (modelId == "quiver_tree_01" && matName == "lit") || (modelId == "island_tree_01" && matName == "island_tree_01") || (modelId == "island_tree_02" && matName == "island_tree_02")) return "trunk";
            if (matName.Contains("planks")) return "planks";
            if (matName.Contains("poles")) return "poles";
            if (matName.EndsWith("_a")) return "_a_";
            if (matName.EndsWith("_b")) return "_b_";
            return "";
        }

        private static Texture2D FindBestTex(string[] paths, string subHint, string[] mapTokens)
        {
            if (paths == null || paths.Length == 0) return null;

            if (!string.IsNullOrEmpty(subHint))
            {
                foreach (var p in paths)
                {
                    string fn = Path.GetFileName(p).ToLowerInvariant();
                    if (fn.Contains(subHint) && mapTokens.Any(tok => fn.Contains(tok)))
                        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                }
                // For "trunk" on island_tree_01/02, the trunk diffuse is simply `island_tree_01_diff_1k.jpg` without "trunk" in name!
                if (subHint == "trunk")
                {
                    foreach (var p in paths)
                    {
                        string fn = Path.GetFileName(p).ToLowerInvariant();
                        if (!fn.Contains("leaves") && !fn.Contains("leaf") && !fn.Contains("branches") && !fn.Contains("twig") && !fn.Contains("needle") && mapTokens.Any(tok => fn.Contains(tok)))
                            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                    }
                }
            }

            if (string.IsNullOrEmpty(subHint))
            {
                foreach (var p in paths)
                {
                    string fn = Path.GetFileName(p).ToLowerInvariant();
                    if (!fn.Contains("leaves") && !fn.Contains("branches") && !fn.Contains("twig") && !fn.Contains("needle") && !fn.Contains("glass") && mapTokens.Any(tok => fn.Contains(tok)))
                        return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                }
            }

            foreach (var p in paths)
            {
                string fn = Path.GetFileName(p).ToLowerInvariant();
                if (mapTokens.Any(tok => fn.Contains(tok)))
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }
            return null;
        }

        private static string Sanitize(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Replace(' ', '_').Replace('.', '_');
        }
    }
}
#endif
