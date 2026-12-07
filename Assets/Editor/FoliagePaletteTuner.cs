#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V27 树冠配色调校：把现有 .mat 的叶色同步成生成器里的新配色（樱花去紫、秋叶降橙）。
    /// 只改材质资源，不动场景与地形；下次重跑 BuildFullOpenWorld 也会得到同一套颜色。
    /// </summary>
    public static class FoliagePaletteTuner
    {
        [MenuItem("众生之门 (Zhongsheng)/V27 统一树冠配色（樱花去紫/秋叶降橙）")]
        public static void Apply()
        {
            ApplyTo("Assets/Generated/PBRMats/BOTW_Tree_SoftSakura.mat",
                new Color(0.90f, 0.73f, 0.75f), new Color(0.71f, 0.50f, 0.55f),
                new Color(0.40f, 0.30f, 0.34f), new Color(0.97f, 0.85f, 0.86f));

            ApplyTo("Assets/Generated/PBRMats/BOTW_Tree_AutumnAmber.mat",
                new Color(0.72f, 0.55f, 0.26f), new Color(0.52f, 0.34f, 0.18f),
                new Color(0.24f, 0.17f, 0.16f), new Color(0.86f, 0.72f, 0.42f));

            AssetDatabase.SaveAssets();
            Debug.Log("[V27-FOLIAGE] 树冠配色已统一（樱花去紫 / 秋叶降橙）");
        }

        private static void ApplyTo(string path, Color lit, Color mid, Color shadow, Color rim)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { Debug.LogWarning("[V27-FOLIAGE] 找不到材质 " + path); return; }
            if (m.HasProperty("_LitColor")) m.SetColor("_LitColor", lit);
            if (m.HasProperty("_MidColor")) m.SetColor("_MidColor", mid);
            if (m.HasProperty("_ShadowColor")) m.SetColor("_ShadowColor", shadow);
            if (m.HasProperty("_RimColor")) m.SetColor("_RimColor", rim);
            EditorUtility.SetDirty(m);
        }
    }
}
#endif
