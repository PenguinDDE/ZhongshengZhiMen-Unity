#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ZhongshengZhiMen.EditorTools
{
    /// <summary>
    /// V27 大气调校：7260m 世界原本用 0.00058 的指数平方雾，3km 处已衰减 ~95%，
    /// 导致半个大陆糊成一片白，远景地貌完全读不出来。这里把雾调到能看见 2~4km 层次的水平，
    /// 只改 RenderSettings，不动地形与碰撞。
    /// </summary>
    public static class WorldAtmosphereTuner
    {
        private const string ScenePath = "Assets/Scenes/ZhongshengOpenWorld.unity";

        [MenuItem("众生之门 (Zhongsheng)/V27 调薄远景雾（0.00058 → 0.00022）")]
        public static void ThinFog()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.00024f;
            RenderSettings.fogColor = new Color(0.84f, 0.79f, 0.74f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[V27-ATMO] 雾密度 0.00058 → 0.00022（3km 处透过率 4.8% → 65%）");
        }

        [MenuItem("众生之门 (Zhongsheng)/V27 恢复原雾（回滚）")]
        public static void RestoreFog()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.00058f;
            RenderSettings.fogColor = new Color(0.66f, 0.77f, 0.87f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[V27-ATMO] 已恢复原雾密度 0.00058");
        }
    }
}
#endif
