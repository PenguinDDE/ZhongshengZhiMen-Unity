using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// Breath-of-the-Wild style Wild Collectible Node (hanging tree apples, wild honeycombs, ground mushrooms,
    /// berry shrubs, sky herbs, shallow lake fish, and glowing ore veins):
    /// - Static All registry -> ZERO per-frame FindObjectsByType!
    /// - Can be picked with [F] OR knocked off trees / mined by swinging your weapon nearby!
    /// - Automatically respawns after 180 seconds so the open world always stays lush and rewarding.
    /// </summary>
    public class CollectibleItemNode : MonoBehaviour
    {
        public static readonly List<CollectibleItemNode> All = new List<CollectibleItemNode>();

        public ItemId itemId = ItemId.Apple;
        public bool grantsIronOre = false;
        public int amount = 1;
        public bool isTreeFruit = false;
        public float respawnSeconds = 180f;
        public bool isCollected = false;

        public Vector3 WorldPos { get; private set; }

        private float _respawnTimer;
        private Renderer[] _rends;
        private Collider[] _cols;
        private Vector3 _baseLocalPos;
        private float _bobSeed;

        private void Awake()
        {
            WorldPos = transform.position;
            if (!All.Contains(this)) All.Add(this);
        }

        private void OnDestroy()
        {
            All.Remove(this);
        }

        private void Start()
        {
            _rends = GetComponentsInChildren<Renderer>(true);
            _cols = GetComponentsInChildren<Collider>(true);
            _baseLocalPos = transform.localPosition;
            _bobSeed = (transform.position.x * 0.7f + transform.position.z * 1.1f);
            // V21 ZERO-CPU IDLE OPTIMIZATION: Disable Update() on all 2,000+ static plants/fruits/ores until collected!
            if (itemId != ItemId.LakeFish && !isCollected) enabled = false;
        }

        private void Update()
        {
            if (isCollected)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    isCollected = false;
                    SetVisualsActive(true);
                    if (itemId != ItemId.LakeFish) enabled = false;
                }
                return;
            }

            // Gentle shimmering swim motion ONLY for lake fish within 42m (zero GC, distance-culled!)
            if (itemId == ItemId.LakeFish)
            {
                var player = AAACombatController.Instance;
                if (player != null)
                {
                    Vector3 d = player.transform.position - transform.position;
                    if (d.x * d.x + d.z * d.z > 1764f) return;
                }
                float t = Time.time * 2.2f + _bobSeed;
                transform.localPosition = _baseLocalPos + new Vector3(Mathf.Sin(t) * 0.18f, Mathf.Sin(t * 1.7f) * 0.03f, Mathf.Cos(t) * 0.18f);
                transform.localRotation = Quaternion.Euler(0f, Mathf.Atan2(Mathf.Cos(t), -Mathf.Sin(t)) * Mathf.Rad2Deg, 0f);
                WorldPos = transform.position;
            }
        }

        public string GetPromptLabel()
        {
            if (grantsIronOre) return "[F] 开采 · 精铁矿脉";
            var def = GameCatalog.GetItemDef(itemId);
            string verb = isTreeFruit ? "摘取" : itemId == ItemId.LakeFish ? "捕捞" : itemId == ItemId.AncientAmber ? "开采" : "采集";
            return $"[F] {verb} · {def.name}";
        }

        public bool TryHarvestFromProjectile()
        {
            var player = AAACombatController.Instance;
            return TryCollect(player, true);
        }

        public bool TryCollect(AAACombatController player, bool byWeaponStrike = false)
        {
            if (isCollected || player == null || player.Save == null) return false;
            isCollected = true;
            _respawnTimer = respawnSeconds;
            enabled = true; // Re-enable Update() ONLY for respawn countdown!
            SetVisualsActive(false);

            player.Save.gatheredTotal += amount;
            if (grantsIronOre)
            {
                player.Save.ironOre += amount;
                CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 2.2f, new Color(1.0f, 0.78f, 0.30f), 0.28f);
                AAAAudioEngine.Instance?.PlayGather();
                AAACanvasHUD.Instance?.PushNotification($"◆ {(byWeaponStrike ? "挥砍震落" : "开采")}获得【精铁矿 x{amount}】（总计 {player.Save.ironOre} 块）");
            }
            else
            {
                GameCatalog.AddBagItem(player.Save, itemId, amount);
                var def = GameCatalog.GetItemDef(itemId);
                int total = GameCatalog.GetBagCount(player.Save, itemId);
                CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 1.9f, def.tint * 1.4f, 0.25f);
                AAAAudioEngine.Instance?.PlayGather();
                string how = byWeaponStrike ? (isTreeFruit ? "挥剑震落" : "劈砍采集") : (isTreeFruit ? "摘下" : itemId == ItemId.LakeFish ? "捕获" : "采集");
                AAACanvasHUD.Instance?.PushNotification($"✦ {how}【{def.name} x{amount}】（背包现有 {total} · 按 B 查看/烹饪）");
            }
            player.SaveNow();
            return true;
        }

        private void SetVisualsActive(bool active)
        {
            if (_rends == null) _rends = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < _rends.Length; i++)
                if (_rends[i] != null) _rends[i].enabled = active;
            if (_cols == null) _cols = GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < _cols.Length; i++)
                if (_cols[i] != null) _cols[i].enabled = active;
        }
    }
}
