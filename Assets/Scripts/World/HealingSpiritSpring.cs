using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// V17 Ancient Healing Spirit Spring:
    /// Placed inside wild ruined shrines! Stepping into the glowing cyan spring water rapidly restores HP,
    /// stamina, satiety & domain charge while granting a 25s swift-wind movement buff!
    /// </summary>
    public class HealingSpiritSpring : MonoBehaviour
    {
        public static readonly List<HealingSpiritSpring> All = new List<HealingSpiritSpring>();

        public string springName = "荒野治愈灵泉";
        public float radius = 4.6f;
        private float _notifyCooldown;
        private float _fxTimer;

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        private void Update()
        {
            var player = AAACombatController.Instance;
            if (player == null || !player.hasEnteredWorld || player.isDowned) return;

            Vector3 d = player.transform.position - transform.position;
            float hSqr = d.x * d.x + d.z * d.z;
            if (hSqr > 10000f) return; // Early-out beyond 100m!

            float dt = Time.deltaTime;
            if (_notifyCooldown > 0f) _notifyCooldown -= dt;
            if (_fxTimer > 0f) _fxTimer -= dt;

            if (hSqr <= radius * radius && Mathf.Abs(d.y) < 3.2f)
            {
                player.hp = Mathf.Min(player.maxHp, player.hp + 60f * dt);
                player.stamina = Mathf.Min(player.maxStamina, player.stamina + 45f * dt);
                player.domainCharge = Mathf.Min(100f, player.domainCharge + 18f * dt);
                if (player.Save != null) player.Save.hunger = Mathf.Min(100f, player.Save.hunger + 15f * dt);
                player.speedBuffLeft = Mathf.Max(player.speedBuffLeft, 25f);

                if (_fxTimer <= 0f)
                {
                    _fxTimer = 0.75f;
                    CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.25f, 4.8f, new Color(0.25f, 2.2f, 1.8f), 0.55f);
                }
                if (_notifyCooldown <= 0f)
                {
                    _notifyCooldown = 8f;
                    AAAAudioEngine.Instance?.PlayChime();
                    AAACanvasHUD.Instance?.PushNotification($"✦ 沐浴【{springName}】：生命/耐力/饱食快速回满，获得 25 秒▸疾行加速！");
                }
            }
        }
    }
}
