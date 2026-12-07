using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// V38 火山熔岩池元素化学交互组件：
    /// - 玩家踩入灼烧扣血并触发 HUD 灼热警报；
    /// - 水矢 / 冰矢射入熔岩产生蒸汽上升气流（10s）并凝结临时玄武岩踏石（12s）供玩家跨越！
    /// </summary>
    public class VolcanicLavaPool : MonoBehaviour
    {
        public static readonly List<VolcanicLavaPool> All = new List<VolcanicLavaPool>();
        private static Material _cooledBasaltMat;

        private float _burnCooldown;
        private float _coolCooldown;

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        private void OnTriggerStay(Collider other)
        {
            if (_burnCooldown > 0f) { _burnCooldown -= Time.deltaTime; return; }
            var ctrl = other.GetComponentInParent<AAACombatController>();
            if (ctrl != null && !ctrl.isDowned && !ctrl.devGodMode)
            {
                _burnCooldown = 0.65f;
                ctrl.hp = Mathf.Max(1f, ctrl.hp - 6f);
                AAACanvasHUD.Instance?.PushNotification("🔥 踏入炽热熔岩！HP -6（可用冰矢/水矢冷却凝石或御风滑翔通过）");
            }
        }

        public static bool NotifyElementalImpact(BOTWElement elem, Vector3 pos)
        {
            if (elem != BOTWElement.Water && elem != BOTWElement.Ice) return false;
            bool hitAny = false;
            for (int i = 0; i < All.Count; i++)
            {
                var pool = All[i];
                if (pool == null) continue;
                float r = Mathf.Max(10f, pool.transform.localScale.x * 0.52f);
                if (Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(pool.transform.position.x, pool.transform.position.z)) <= r
                    && Mathf.Abs(pos.y - pool.transform.position.y) < 10f)
                {
                    pool.OnElementalArrowHit(elem, new Vector3(pos.x, pool.transform.position.y + 0.18f, pos.z));
                    hitAny = true;
                    break;
                }
            }
            return hitAny;
        }

        public void OnElementalArrowHit(BOTWElement elem, Vector3 hitPos)
        {
            if (_coolCooldown > 0f) return;
            _coolCooldown = 0.8f;

            // Spawn steam burst + temporary 10s updraft thermal
            CombatVFXSystem.Instance?.SpawnShockwaveRing(hitPos + Vector3.up * 0.35f, 4.5f, new Color(0.88f, 0.94f, 0.98f), 0.45f);
            var steamGo = new GameObject("LavaSteamUpdraft");
            steamGo.transform.position = hitPos;
            var up = steamGo.AddComponent<WindUpdraftZone>();
            up.updraftName = "熔岩冷却蒸汽气流";
            up.radius = 4.2f;
            up.columnHeight = 22f;
            Destroy(steamGo, 10f);

            // Spawn cooled dark basalt stepping stone (12s)
            var stone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stone.name = "CooledBasaltSteppingStone";
            stone.transform.position = hitPos;
            stone.transform.localScale = new Vector3(3.4f, 0.48f, 3.4f);
            stone.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 90f), 0f);
            var mr = stone.GetComponent<Renderer>();
            if (mr != null)
            {
                if (_cooledBasaltMat == null)
                {
                    _cooledBasaltMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    _cooledBasaltMat.color = new Color(0.16f, 0.14f, 0.15f, 1f);
                }
                mr.sharedMaterial = _cooledBasaltMat;
            }
            Destroy(stone, 12f);
            AAACanvasHUD.Instance?.PushNotification("💨 水/冰遇熔岩化作蒸汽上升气流与黑曜踏石！");
        }
    }
}
