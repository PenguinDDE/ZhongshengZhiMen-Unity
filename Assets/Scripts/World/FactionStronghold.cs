using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    public class FactionStronghold : MonoBehaviour
    {
        public static readonly List<FactionStronghold> All = new List<FactionStronghold>();

        public string strongholdId;
        public string strongholdName;
        public float radius = 16f;
        public string ownerFaction = "";
        public string ownerName = "无主据点";
        public float captureProgress = 0f;
        public LineRenderer ringLine;
        public Renderer bannerRenderer;

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        public void UpdateVisuals()
        {
            Color c = ownerFaction switch
            {
                "player" => new Color(0.25f, 2.1f, 1.3f),
                "bot_faction_a" => new Color(0.25f, 1.5f, 2.2f),
                "bot_faction_b" => new Color(2.2f, 0.4f, 0.55f),
                _ => new Color(1.4f, 1.45f, 1.5f)
            };
            if (ringLine != null && ringLine.material != null) ringLine.material.color = c;
            if (bannerRenderer != null && bannerRenderer.material != null) bannerRenderer.material.color = c;
        }

        private void Start() => UpdateVisuals();

        public static bool IsInsidePlayerTerritory(Vector3 pos, out FactionStronghold sh)
        {
            for (int i = 0; i < All.Count; i++)
            {
                var cand = All[i];
                if (cand != null && cand.ownerFaction == "player")
                {
                    Vector2 d = new Vector2(pos.x - cand.transform.position.x, pos.z - cand.transform.position.z);
                    if (d.sqrMagnitude <= cand.radius * cand.radius)
                    {
                        sh = cand;
                        return true;
                    }
                }
            }
            sh = null;
            return false;
        }
    }
}
