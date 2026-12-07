using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    public class ExplorationRing : MonoBehaviour
    {
        public static readonly List<ExplorationRing> All = new List<ExplorationRing>();

        public string ringId;
        public string ringName;
        public int rewardStones = 75;
        public bool completed;

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        private void Update()
        {
            if (completed) return;
            var player = AAACombatController.Instance;
            if (player == null || !player.hasEnteredWorld) return;
            float dSqr = (transform.position - (player.transform.position + Vector3.up * 1.0f)).sqrMagnitude;
            if (dSqr > 14400f) return; // Distance early-out beyond 120m across 10.5km2 continent!
            transform.Rotate(0f, 45f * Time.deltaTime, 0f);
            if (dSqr < 12.96f)
            {
                completed = true;
                if (!player.Save.completedRings.Contains(ringId))
                {
                    player.Save.completedRings.Add(ringId);
                    player.Save.gold += rewardStones + 45;
                    player.Save.spiritStones += rewardStones;
                    player.stamina = player.maxStamina;
                    CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 8f, new Color(1.0f, 0.86f, 0.35f), 0.55f);
                    AAAAudioEngine.Instance?.PlayChime();
                    AAACanvasHUD.Instance?.PushNotification($"✦ 穿过探索风环【{ringName}】！+{rewardStones + 45} 金币 & 耐力全满！");
                    GameCatalog.WriteSave(player.Save);
                }
                gameObject.SetActive(false);
            }
        }
    }
}
