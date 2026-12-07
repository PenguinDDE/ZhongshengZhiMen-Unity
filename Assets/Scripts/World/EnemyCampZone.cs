using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    public class EnemyCampZone : MonoBehaviour
    {
        public static readonly List<EnemyCampZone> All = new List<EnemyCampZone>();

        public string campId;
        public string campName;
        public bool isCleared;
        public List<AAAEnemyAgent> guards = new List<AAAEnemyAgent>();
        public SpiritTreasure rewardChest;
        public int bountyStones = 100;

        private float _checkTimer;

        private void Awake() { if (!All.Contains(this)) All.Add(this); }
        private void OnDestroy() { All.Remove(this); }

        public int AliveCount
        {
            get
            {
                int alive = 0;
                for (int i = 0; i < guards.Count; i++)
                {
                    if (guards[i] != null && !guards[i].isDead) alive++;
                }
                return alive;
            }
        }

        private void Update()
        {
            if (isCleared || guards.Count == 0) { enabled = false; return; }
            _checkTimer -= Time.deltaTime;
            if (_checkTimer > 0f) return;
            _checkTimer = 0.55f;

            var player = AAACombatController.Instance;
            if (player != null)
            {
                Vector3 d = player.transform.position - transform.position;
                if (d.x * d.x + d.z * d.z > 12100f) return; // Skip distant camps (>110m)
            }

            if (AliveCount == 0)
            {
                isCleared = true;
                enabled = false;
                if (rewardChest != null) rewardChest.lockedByCamp = false;
                if (player != null && !player.Save.clearedCamps.Contains(campId))
                {
                    player.Save.clearedCamps.Add(campId);
                    int goldReward = bountyStones * 2;
                    player.Save.gold += goldReward;
                    player.Save.spiritStones += bountyStones;
                    player.Save.ironOre += 2;
                    player.Save.xp += 180f;
                    CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.5f, 12f, new Color(1.0f, 0.85f, 0.25f), 0.7f);
                    AAAAudioEngine.Instance?.PlayChime();
                    AAACanvasHUD.Instance?.PushNotification($"⚔ 营地清剿成功！【{campName}】+{goldReward} 金币 · +2 精铁矿，宝箱已解锁！");
                    GameCatalog.WriteSave(player.Save);
                }
            }
        }
    }
}
