using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// V16 Breath-of-the-Wild Woodcutting / Tree-Chopping System (砍伐系统):
    /// - Static ChoppableTreeNode.All registry (ZERO per-frame FindObjectsByType!)
    /// - Swing any sword or heavy axe near a tree trunk to chop it (3 HP; Heavy Axe deals 2 dmg/hit!):
    ///   - Hit shakes the tree trunk, bursts wood-chip sparks & shakes down any apples/honeycombs overhead!
    ///   - Final chop smoothly topples the entire tree away from the player, leaves a neat tree stump,
    ///     and grants [原木柴薪 x3] + [+15 XP] directly into your BOTW Backpack!
    ///   - Auto-regrows cleanly after 240 seconds so the forest never permanently empties.
    /// </summary>
    public class ChoppableTreeNode : MonoBehaviour
    {
        public static readonly List<ChoppableTreeNode> All = new List<ChoppableTreeNode>();

        public int maxHp = 3;
        public int hp = 3;
        public float regrowSeconds = 240f;
        public bool isFelled = false;
        public Vector3 WorldPos { get; private set; }

        private Quaternion _baseRot;
        private Vector3 _baseScale;
        private float _shakeTimer;
        private Vector3 _fallAxis;
        private float _fallProgress;
        private bool _isFalling;
        private float _regrowTimer;
        private Renderer[] _rends;
        private Collider _trunkCol;
        private GameObject _stumpObj;

        private void Awake() { WorldPos = transform.position; if (!All.Contains(this)) All.Add(this); }
        private void OnDestroy() { All.Remove(this); }

        private void Start()
        {
            _baseRot = transform.rotation;
            _baseScale = transform.localScale;
            _rends = GetComponentsInChildren<Renderer>(true);
            _trunkCol = GetComponent<Collider>();
            hp = maxHp;
            enabled = false; // Zero-CPU when standing idle across 2,200+ continent trees!
        }

        private void Update()
        {
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                float amp = Mathf.Clamp01(_shakeTimer / 0.25f) * 3.8f;
                float osc = Mathf.Sin(Time.time * 52f) * amp;
                transform.rotation = _baseRot * Quaternion.Euler(osc, 0f, osc * 0.7f);
                if (_shakeTimer <= 0f && !_isFalling && !isFelled)
                {
                    transform.rotation = _baseRot;
                    enabled = false;
                }
            }

            if (_isFalling)
            {
                _fallProgress += Time.deltaTime / 1.15f;
                float eased = _fallProgress * _fallProgress; // Realistic accelerating gravity topple!
                transform.rotation = Quaternion.AngleAxis(Mathf.Min(86f, eased * 86f), _fallAxis) * _baseRot;
                if (_fallProgress >= 1.18f)
                {
                    _isFalling = false;
                    SetTreeVisuals(false);
                    SpawnOrShowStump(true);
                    CombatVFXSystem.Instance?.SpawnHitSparks(transform.position + Vector3.up * 0.8f, new Color(0.72f, 0.56f, 0.34f), 14);
                }
                return;
            }

            if (isFelled)
            {
                _regrowTimer -= Time.deltaTime;
                if (_regrowTimer <= 0f)
                {
                    isFelled = false;
                    hp = maxHp;
                    transform.rotation = _baseRot;
                    transform.localScale = _baseScale;
                    SpawnOrShowStump(false);
                    SetTreeVisuals(true);
                    enabled = false;
                }
            }
        }

        public bool TakeChopHit(AAACombatController player, Vector3 swingOrigin, int chopDamage)
        {
            if (isFelled || _isFalling || player == null || player.Save == null) return false;
            enabled = true;

            hp = Mathf.Max(0, hp - Mathf.Max(1, chopDamage));
            _shakeTimer = 0.26f;

            // Wood-chip hit sparks + tactile hit sound
            CombatVFXSystem.Instance?.SpawnHitSparks(transform.position + Vector3.up * 1.35f, new Color(0.84f, 0.62f, 0.32f), 12);
            AAAAudioEngine.Instance?.PlayHit(chopDamage >= 2);
            player.AddCameraShake(0.14f);

            // Shake down any hanging Red Apples / Wild Honeycombs on this tree!
            Vector3 tp = transform.position;
            for (int i = 0; i < CollectibleItemNode.All.Count; i++)
            {
                var node = CollectibleItemNode.All[i];
                if (node == null || node.isCollected || !node.isTreeFruit) continue;
                Vector3 d = node.transform.position - tp;
                if (d.x * d.x + d.z * d.z <= 12.5f) node.TryCollect(player, true);
            }

            if (hp > 0)
            {
                AAACanvasHUD.Instance?.PushNotification($"⚔ 劈砍树木（耐久 {hp}/{maxHp}）· 继续挥砍可砍倒获取【原木柴薪】！");
                return true;
            }

            // Tree felled!!
            isFelled = true;
            _isFalling = true;
            _fallProgress = 0f;
            _regrowTimer = regrowSeconds;

            Vector3 away = transform.position - swingOrigin;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            _fallAxis = Vector3.Cross(Vector3.up, away.normalized).normalized;
            if (_trunkCol != null) _trunkCol.enabled = false;

            const int woodYield = 3;
            GameCatalog.AddBagItem(player.Save, ItemId.Firewood, woodYield);
            player.Save.choppedTrees++;
            player.GrantXp(15f);
            int totalWood = GameCatalog.GetBagCount(player.Save, ItemId.Firewood);

            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.4f, 3.2f, new Color(0.92f, 0.72f, 0.34f), 0.35f);
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"✦ 伐木成功！树木倒下获得【原木柴薪 ×{woodYield}】（背包现有 {totalWood} · 背包中使用3根可就地搭起篝火烹饪锅！）");
            player.SaveNow();
            return true;
        }

        private void SetTreeVisuals(bool visible)
        {
            if (_rends == null) _rends = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < _rends.Length; i++)
                if (_rends[i] != null && (_stumpObj == null || !_rends[i].transform.IsChildOf(_stumpObj.transform)))
                    _rends[i].enabled = visible;
            if (_trunkCol != null) _trunkCol.enabled = visible;
        }

        private void SpawnOrShowStump(bool show)
        {
            if (show && _stumpObj == null)
            {
                _stumpObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _stumpObj.name = "ChoppedStump";
                _stumpObj.transform.position = transform.position + Vector3.up * 0.24f;
                _stumpObj.transform.localScale = new Vector3(0.56f, 0.26f, 0.56f);
                var mr = _stumpObj.GetComponent<Renderer>();
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = new Color(0.56f, 0.38f, 0.22f);
                mr.material = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (_stumpObj != null) _stumpObj.SetActive(show);
        }
    }
}
