using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    public enum EnemyArchetype
    {
        MeleeBruiser = 0,
        AgileStriker = 1,
        RangedCaster = 2,
        BossSovereign = 3
    }

    /// <summary>
    /// AAA Action-RPG Ecology Agent (Wild Beasts, 10m Wolf Pack Spirit Tether, 3-Bot Faction Squads,
    /// Red-Name Bounty Hunters, 2-Phase World Bosses, Ranged Casters, Agile Strikers, Poise/Finisher & Elemental Auras).
    /// </summary>
    public class AAAEnemyAgent : MonoBehaviour
    {
        public static readonly List<AAAEnemyAgent> AllAgents = new List<AAAEnemyAgent>();

        public string agentName = "灵妖";
        public string titleTag = "";
        public BotRole role = BotRole.WildBeast;
        public RaceId race = RaceId.Human;
        public string faction = "wild";
        public int level = 1;
        public float maxHp = 220f;
        public float hp = 220f;
        public float damage = 14f;
        public float moveSpeed = 5.4f;
        public bool isRedName = false;
        public bool isDowned = false;
        public float downedTimer = 30f;
        public bool isDead = false;

        // 《罗小黑战记》原版五行与六大系属性归属
        public ElementClassId spiritSystem = ElementClassId.Yuling;
        public YulingSubElement yulingElement = YulingSubElement.Mu;
        public bool attributeInitialized = false;

        // V35 战斗原型 · 韧性破防处决 · 动态元素附着 · 世界首领二阶段
        public EnemyArchetype archetype = EnemyArchetype.MeleeBruiser;
        public bool stayElevatedOnStructure = false;
        public float maxPoise = 110f;
        public float poise = 110f;
        public float guardBrokenTimer = 0f;
        public int bossPhase = 1;
        public ElementAuraId activeAura = ElementAuraId.None;
        public float auraTimer = 0f;

        // Perfect Dodge & Parry Telegraph Window!
        public bool IsWindingUp { get; private set; }
        public bool IsParryableWindup { get; private set; }
        public Vector3 TelegraphCenter { get; private set; }
        public float TelegraphRadius { get; private set; }

        private Vector3 _homePos;
        private float _attackCd = 1.2f;
        private float _windupTimer = 0f;
        private bool _windupIsAoE = false;
        private int _pendingBossPattern = 0; // 0=OrbBarrage, 1=ChargeSlam, 2=NovaAoE
        private int _bossAttackIndex = 0;
        private bool _pendingRangedShot = false;
        private bool _pendingHeavySlam = false;
        private bool _archetypeInitialized = false;
        private float _strafeTimer = 1.5f;
        private float _strafeSign = 1f;
        private float _burnTimer = 0f;
        private float _burnDps = 0f;
        private float _burnTickAcc = 0f;
        private float _hitFlashTimer = 0f;
        private bool _hadWindupGlow = false;
        private MaterialPropertyBlock _flashMpb;
        private static readonly int EmissionColorPropId = Shader.PropertyToID("_EmissionColor");
        private float _stunTimer = 0f;
        private float _slowTimer = 0f;
        private float _slowFactor = 1f;
        private float _spiritLockTimer = 0f; // 锁御系·锁灵易伤 (+40% 承伤)
        private float _charmTimer = 0f;      // 心灵系·傀儡操纵 (倒戈攻击其他怪物!)
        private float _respawnTimer = 0f;

        // BOTW Chemistry States (Wet / Frozen)
        public bool isWet = false;
        public float wetTimer = 0f;
        public bool isFrozen = false;
        public float freezeTimer = 0f;
        private GameObject _iceBlockVis;
        private float _wanderTimer = 2f;
        private Vector3 _wanderDir = Vector3.forward;
        private Vector3 _knockbackVel = Vector3.zero;
        private LineRenderer _wolfLinkLine;
        private Renderer[] _cachedRenderers;
        private ProceduralAnimeRigDriver _cachedRig;
        private Collider _bodyCol;
        private bool _isCulled;

        public bool IsCulled => _isCulled;
        public bool IsStunned => _stunTimer > 0.01f;
        public bool IsSpiritLocked => _spiritLockTimer > 0.01f;
        public bool IsCharmed => _charmTimer > 0.01f;
        public bool IsGuardBroken => guardBrokenTimer > 0.01f && !isDead && !isDowned;

        private void Awake()
        {
            if (!AllAgents.Contains(this)) AllAgents.Add(this);
        }

        private void OnDestroy()
        {
            AllAgents.Remove(this);
        }

        private void Start()
        {
            _homePos = transform.position;
            hp = maxHp;
            EnsureCanonicalAttribute();
            EnsureArchetype();
            _cachedRenderers = GetComponentsInChildren<Renderer>(true);
            _cachedRig = GetComponent<ProceduralAnimeRigDriver>();
            _bodyCol = GetComponent<Collider>();
            if (_bodyCol != null) _bodyCol.enabled = !isDead && !_isCulled;
            _strafeSign = (GetInstanceID() & 1) == 0 ? 1f : -1f;

            if (race == RaceId.WolfYaoguai)
            {
                _wolfLinkLine = gameObject.AddComponent<LineRenderer>();
                _wolfLinkLine.startWidth = 0.14f;
                _wolfLinkLine.endWidth = 0.14f;
                _wolfLinkLine.positionCount = 0;
                // 空的 LineRenderer 保持启用会给出非有限包围盒（见 PhotorealAndPerfUpgradeTool 的 V24 清理），没连上同伴时一律关掉。
                _wolfLinkLine.enabled = false;
                var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                mat.color = new Color(0.22f, 2.2f, 1.9f, 0.92f);
                _wolfLinkLine.material = mat;
            }
        }

        public void EnsureArchetype()
        {
            if (_archetypeInitialized) return;
            _archetypeInitialized = true;

            if (role == BotRole.WorldBoss)
            {
                archetype = EnemyArchetype.BossSovereign;
                maxPoise = 320f;
                poise = maxPoise;
                return;
            }

            string hint = (agentName ?? "").ToLowerInvariant();
            var tfs = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < tfs.Length && i < 24; i++)
            {
                if (tfs[i] != null) hint += " " + tfs[i].name.ToLowerInvariant();
            }

            if (hint.Contains("mage") || hint.Contains("creep") || hint.Contains("巫") || hint.Contains("法") || hint.Contains("术") || hint.Contains("灵弓"))
            {
                archetype = EnemyArchetype.RangedCaster;
                maxPoise = 85f;
            }
            else if (race == RaceId.WolfYaoguai || hint.Contains("rogue") || hint.Contains("狐") || hint.Contains("狼") || hint.Contains("刺客") || hint.Contains("斥候") || hint.Contains("猎手"))
            {
                archetype = EnemyArchetype.AgileStriker;
                maxPoise = 95f;
            }
            else
            {
                archetype = EnemyArchetype.MeleeBruiser;
                maxPoise = (isRedName || hint.Contains("督军") || hint.Contains("头领")) ? 150f : 110f;
            }
            poise = maxPoise;
        }

        public void ApplyPoiseDamage(float amount, Vector3 sourcePos)
        {
            EnsureArchetype();
            if (isDead || isDowned || faction == "player" || amount <= 0f || IsGuardBroken) return;
            poise = Mathf.Max(0f, poise - amount);
            if (poise <= 0f)
            {
                guardBrokenTimer = 4.2f;
                IsWindingUp = false;
                IsParryableWindup = false;
                _windupTimer = 0f;
                ApplyStun(0.65f);
                AAAAudioEngine.Instance?.PlayGuardBreak();
                CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.35f, role == BotRole.WorldBoss ? 8.5f : 5.2f, new Color(1.0f, 0.86f, 0.28f), 0.48f);
                if (AAACombatController.Instance != null && Vector3.Distance(transform.position, AAACombatController.Instance.transform.position) <= 22f)
                {
                    AAACanvasHUD.Instance?.PushNotification($"✦ 【{agentName}】灵质架势破防！4秒内承伤+65%，靠近攻击可发动【破防处决】！");
                }
            }
        }

        public void OnParriedByPlayer(Vector3 playerPos)
        {
            IsWindingUp = false;
            IsParryableWindup = false;
            _windupTimer = 0f;
            _attackCd = Mathf.Max(_attackCd, 1.5f);
            Vector3 push = transform.position - playerPos;
            push.y = 0f;
            if (push.sqrMagnitude > 0.01f && role != BotRole.WorldBoss)
                _knockbackVel = push.normalized * 7.8f;
            ApplyStun(1.55f);
            ApplyPoiseDamage(maxPoise * 0.55f, playerPos);
        }

        public float TakeFinisherDamage(float rawDmg, Vector3 knockDir)
        {
            guardBrokenTimer = 0f;
            poise = maxPoise;
            float dealt = TakeDamage(rawDmg, "player", knockDir);
            if (!isDead) ApplyStun(0.55f);
            return dealt;
        }

        public void EnterBossPhaseTwo()
        {
            if (bossPhase >= 2 || role != BotRole.WorldBoss) return;
            bossPhase = 2;
            IsWindingUp = false;
            IsParryableWindup = false;
            _windupTimer = 0f;
            _attackCd = 0.75f;
            Color pCol = GameCatalog.GetClassColor(spiritSystem, yulingElement);
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.4f, 12.5f, pCol, 0.65f);
            AAAAudioEngine.Instance?.PlayBossRoar();
            AAACanvasHUD.Instance?.PushNotification($"🔥 世界首领【{agentName}】进入二阶段·灵域狂暴！多发灵球齐射均可按 [R] 连环弹反！");
        }

        public void ApplyElementalAura(ElementAuraId incoming, float hitBaseDamage, AAACombatController attacker, out ElementReactionResult reaction)
        {
            reaction = default;
            if (isDead || isDowned || incoming == ElementAuraId.None) return;

            if (activeAura == ElementAuraId.None || activeAura == incoming)
            {
                activeAura = incoming;
                auraTimer = 6.5f;
                return;
            }

            reaction = GameCatalog.EvaluateElementReaction(activeAura, incoming);
            if (!reaction.IsTriggered)
            {
                activeAura = incoming;
                auraTimer = 6.5f;
                return;
            }

            activeAura = ElementAuraId.None;
            auraTimer = 0f;

            CombatVFXSystem.Instance?.SpawnReactionBurst(transform.position, reaction.color, reaction.aoeRadius);
            AAAAudioEngine.Instance?.PlayReactionBurst();
            ApplyPoiseDamage(reaction.poiseDamage, attacker != null ? attacker.transform.position : transform.position);

            if (reaction.burnDps > 0f)
            {
                _burnDps = Mathf.Max(_burnDps, reaction.burnDps);
                _burnTimer = 4.0f;
            }
            if (reaction.rootDuration > 0f)
            {
                ApplySlow(0.18f, reaction.rootDuration);
                ApplyStun(0.45f);
            }

            float reactionExtraDmg = Mathf.Max(14f, hitBaseDamage * Mathf.Max(0.28f, reaction.damageMult - 1.0f));
            if (reaction.type == ElementReactionType.BingHuoRongBao || reaction.type == ElementReactionType.JiHanSuiLie || reaction.type == ElementReactionType.XuanYanJingHua)
            {
                for (int i = 0; i < AllAgents.Count; i++)
                {
                    var e = AllAgents[i];
                    if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                    if (Vector3.Distance(transform.position, e.transform.position) <= reaction.aoeRadius)
                    {
                        e.TakeDamage(reactionExtraDmg, "player", e.transform.position - transform.position);
                        if (e != this) e.ApplyPoiseDamage(reaction.poiseDamage * 0.65f, transform.position);
                    }
                }
            }
            else
            {
                TakeDamage(reactionExtraDmg, "player", Vector3.zero);
            }

            if (reaction.type == ElementReactionType.FengLingGongZhen)
            {
                ApplySpiritLock(5.0f, 0.35f);
                int chained = 0;
                for (int i = 0; i < AllAgents.Count && chained < reaction.chainTargets; i++)
                {
                    var e = AllAgents[i];
                    if (e == null || e == this || e.isDead || e.isDowned || e.faction == "player") continue;
                    if (Vector3.Distance(transform.position, e.transform.position) <= reaction.aoeRadius)
                    {
                        e.ApplySpiritLock(4.0f, 0.25f);
                        e.TakeDamage(reactionExtraDmg * 0.85f, "player", e.transform.position - transform.position);
                        CombatVFXSystem.Instance?.SpawnSpiritBeam(transform.position + Vector3.up * 1.2f, e.transform.position + Vector3.up * 1.2f, reaction.color, 0.35f);
                        chained++;
                    }
                }
            }

            if (attacker != null)
            {
                if (reaction.healPlayerPct > 0f || reaction.restoreSpirit > 0f)
                    attacker.RestoreFromReaction(reaction.healPlayerPct, reaction.restoreSpirit);
                if (reaction.grantShieldPct > 0f)
                    attacker.GrantReactionShield(reaction.grantShieldPct);
                if (reaction.spawnSpaceBlades > 0)
                    attacker.SpawnReactionSpaceBlades(transform.position, Mathf.Max(22f, hitBaseDamage * 0.42f), reaction.spawnSpaceBlades);
                if (attacker.Save != null) attacker.Save.reactionsTriggered++;
                attacker.AddStyleScore(18f);
            }

            AAACanvasHUD.Instance?.SpawnDamageNumber(transform.position + Vector3.up * 2.5f, Mathf.RoundToInt(reactionExtraDmg), true, $"✦{reaction.displayName} ", reaction.color);
        }

        public void SetCulled(bool culled)
        {
            if (_isCulled == culled) return;
            _isCulled = culled;
            if (_cachedRenderers == null) _cachedRenderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < _cachedRenderers.Length; i++)
            {
                if (_cachedRenderers[i] != null) _cachedRenderers[i].enabled = !culled && !isDead;
            }
            if (_bodyCol == null) _bodyCol = GetComponent<Collider>();
            if (_bodyCol != null) _bodyCol.enabled = !culled && !isDead;
            if (_cachedRig != null) _cachedRig.SetCulled(culled);
            if (culled && _wolfLinkLine != null) { _wolfLinkLine.positionCount = 0; _wolfLinkLine.enabled = false; }
            // V21 TRUE ZERO-CPU CULLING: Actually pause MonoBehaviour Update() on all ~850 distant enemies!
            if (role != BotRole.Companion) enabled = !culled;
        }

        public void ApplyStun(float sec)
        {
            _stunTimer = Mathf.Max(_stunTimer, sec);
            IsWindingUp = false;
            _windupTimer = 0f;
        }

        public void ApplySlow(float factor, float sec)
        {
            _slowFactor = Mathf.Min(_slowFactor, Mathf.Clamp(factor, 0.22f, 1f));
            _slowTimer = Mathf.Max(_slowTimer, sec);
        }

        public void ApplySpiritLock(float vulnSec, float stunSec = 0f)
        {
            _spiritLockTimer = Mathf.Max(_spiritLockTimer, vulnSec);
            if (stunSec > 0f) ApplyStun(stunSec);
        }

        public void ApplyBOTWWet(float duration)
        {
            isWet = true;
            wetTimer = Mathf.Max(wetTimer, duration);
            _burnTimer = 0f;
        }

        public void ApplyBOTWBurn(float duration, float dps)
        {
            if (isWet) return;
            _burnTimer = Mathf.Max(_burnTimer, duration);
            _burnDps = Mathf.Max(_burnDps, dps);
        }

        public void ApplyBOTWFreeze(float duration)
        {
            isFrozen = true;
            freezeTimer = Mathf.Max(freezeTimer, duration);
            _burnTimer = 0f;
            if (_iceBlockVis == null)
            {
                _iceBlockVis = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _iceBlockVis.name = "BOTW_EnemyIceBlock";
                DestroyImmediate(_iceBlockVis.GetComponent<Collider>());
                _iceBlockVis.transform.SetParent(transform, false);
                _iceBlockVis.transform.localPosition = new Vector3(0f, 1.0f, 0f);
                _iceBlockVis.transform.localScale = new Vector3(1.1f, 1.9f, 1.1f);
                var mr = _iceBlockVis.GetComponent<MeshRenderer>();
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh != null && mr != null)
                {
                    var mat = new Material(sh) { color = new Color(0.55f, 0.88f, 1.0f, 0.48f) };
                    AmbientAtmosphereFX.MakeSoftTransparent(mat, null);
                    mat.renderQueue = 3050;
                    mr.sharedMaterial = mat;
                }
            }
        }

        public void UnfreezeFromMelt()
        {
            isFrozen = false;
            freezeTimer = 0f;
            if (_iceBlockVis != null)
            {
                if (Application.isPlaying) Destroy(_iceBlockVis);
                else DestroyImmediate(_iceBlockVis);
                _iceBlockVis = null;
            }
        }

        public bool TryApplyMindPuppet(float sec)
        {
            if (isDead || isDowned || faction == "player" || role == BotRole.WorldBoss) return false;
            _charmTimer = Mathf.Max(_charmTimer, sec);
            IsWindingUp = false;
            _windupTimer = 0f;
            return true;
        }

        public void PullToward(Vector3 targetCenter, float strength)
        {
            if (isDead || isDowned || role == BotRole.WorldBoss) return;
            Vector3 delta = targetCenter - transform.position;
            delta.y = 0f;
            if (delta.magnitude > 1.8f)
            {
                transform.position = SnapToTerrain(transform.position + delta.normalized * Mathf.Min(delta.magnitude - 1.6f, strength));
            }
        }

        public void EnsureCanonicalAttribute()
        {
            if (attributeInitialized) return;
            attributeInitialized = true;

            string n = agentName ?? "";
            if (n.Contains("霜") || n.Contains("冰") || n.Contains("雪") || n.Contains("寒") || n.Contains("溪"))
            {
                spiritSystem = ElementClassId.Yuling; yulingElement = YulingSubElement.ShuiBing; return;
            }
            if (n.Contains("焰") || n.Contains("炎") || n.Contains("火") || n.Contains("烬") || n.Contains("焚"))
            {
                spiritSystem = ElementClassId.Yuling; yulingElement = YulingSubElement.Huo; return;
            }
            if (n.Contains("岩") || n.Contains("土") || n.Contains("沙") || n.Contains("石") || n.Contains("遗迹") || n.Contains("巨像"))
            {
                spiritSystem = ElementClassId.Yuling; yulingElement = YulingSubElement.Tu; return;
            }
            if (n.Contains("金") || n.Contains("铁") || n.Contains("剑") || n.Contains("龙脊"))
            {
                spiritSystem = ElementClassId.Yuling; yulingElement = YulingSubElement.Jin; return;
            }
            if (n.Contains("林") || n.Contains("木") || n.Contains("樱") || n.Contains("苍"))
            {
                spiritSystem = ElementClassId.Yuling; yulingElement = YulingSubElement.Mu; return;
            }
            if (n.Contains("影") || n.Contains("星") || n.Contains("幽") || n.Contains("镜") || n.Contains("沧溟") || n.Contains("星穹") || n.Contains("鲲"))
            {
                spiritSystem = ElementClassId.Kongjian; yulingElement = YulingSubElement.ShuiBing; return;
            }
            if (n.Contains("青岚") || n.Contains("凌霄"))
            {
                spiritSystem = ElementClassId.Yuling; yulingElement = YulingSubElement.Jin; return;
            }
            if (n.Contains("永冻") || n.Contains("极夜"))
            {
                spiritSystem = ElementClassId.Yuling; yulingElement = YulingSubElement.ShuiBing; return;
            }
            if (n.Contains("赤渊") || n.Contains("焚星") || n.Contains("灼天"))
            {
                spiritSystem = ElementClassId.Yuling; yulingElement = YulingSubElement.Huo; return;
            }
            if (n.Contains("执") || n.Contains("护") || n.Contains("卫"))
            {
                spiritSystem = ElementClassId.Suoyu; yulingElement = YulingSubElement.Jin; return;
            }
            if (n.Contains("魂") || n.Contains("巫") || n.Contains("魇") || isRedName)
            {
                spiritSystem = role == BotRole.RedHunter ? ElementClassId.Xinling : ElementClassId.Yuling;
                yulingElement = YulingSubElement.Jin;
                if (spiritSystem == ElementClassId.Xinling) return;
            }

            BiomeId b = GameCatalog.GetBiome(transform.position);
            switch (b)
            {
                case BiomeId.SnowPeaks:
                case BiomeId.GlacierCrown:
                case BiomeId.AbyssalGlacier:
                case BiomeId.LanxiLake:
                    spiritSystem = ElementClassId.Yuling; yulingElement = YulingSubElement.ShuiBing; break;
                case BiomeId.ObsidianHighlands:
                case BiomeId.SunkenColossus:
                case BiomeId.CrimsonCaldera:
                    spiritSystem = ElementClassId.Yuling; yulingElement = YulingSubElement.Huo; break;
                case BiomeId.AncientRuins:
                case BiomeId.EmeraldCanyon:
                    spiritSystem = ElementClassId.Yuling; yulingElement = YulingSubElement.Tu; break;
                case BiomeId.Dragonspine:
                case BiomeId.JadeSwordPeaks:
                    spiritSystem = ElementClassId.Yuling; yulingElement = YulingSubElement.Jin; break;
                case BiomeId.MirrorSea:
                case BiomeId.CelestialSea:
                    spiritSystem = (Mathf.Abs(Mathf.RoundToInt(transform.position.x)) % 2 == 0) ? ElementClassId.Kongjian : ElementClassId.Suoyu;
                    yulingElement = YulingSubElement.ShuiBing; break;
                default:
                    spiritSystem = ElementClassId.Yuling;
                    yulingElement = role == BotRole.FactionSquad ? YulingSubElement.Jin : YulingSubElement.Mu;
                    break;
            }
        }

        public float TakeDamage(float rawDamage, string attackerFaction, Vector3 hitDir)
            => TakeDamageWithAttributeInternal(rawDamage, attackerFaction, hitDir, false, ElementClassId.Yuling, YulingSubElement.Jin, out _);

        public float TakeDamageWithAttribute(
            float rawDamage, string attackerFaction, Vector3 hitDir,
            ElementClassId atkClass, YulingSubElement atkSub,
            out AttributeMatchupResult matchup)
            => TakeDamageWithAttributeInternal(rawDamage, attackerFaction, hitDir, true, atkClass, atkSub, out matchup);

        private float TakeDamageWithAttributeInternal(
            float rawDamage, string attackerFaction, Vector3 hitDir,
            bool applyMatchup, ElementClassId atkClass, YulingSubElement atkSub,
            out AttributeMatchupResult matchup)
        {
            matchup = new AttributeMatchupResult { multiplier = 1f, tag = "", color = Color.white };
            if (isDead || isDowned || (attackerFaction == faction && !IsCharmed)) return 0f;

            EnsureCanonicalAttribute();
            float dmg = rawDamage;
            if (applyMatchup)
            {
                matchup = GameCatalog.EvaluateAttributeMatchup(atkClass, atkSub, spiritSystem, yulingElement, race, role);
                dmg *= matchup.multiplier;
            }
            if (_spiritLockTimer > 0f) dmg *= 1.40f; // 锁御系·锁灵易伤 +40%!
            if (IsGuardBroken) dmg *= 1.65f;         // 韧性破防虚弱 +65%!
            if (isFrozen)
            {
                UnfreezeFromMelt();
                dmg *= 3.0f; // BOTW 3x Shatter Bonus!
                CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.9f, 3.2f, new Color(0.55f, 0.92f, 1.0f), 0.40f);
                AAACanvasHUD.Instance?.SpawnDamageNumber(transform.position + Vector3.up * 2.4f, Mathf.RoundToInt(dmg), true, "碎冰 3×! ", new Color(0.45f, 0.92f, 1.0f));
            }

            _hitFlashTimer = 0.14f;

            // Iconic Lao Jun Rule: 10m Wolf Pack Spirit Tether (15% DR per ally + safe HP sharing!)
            if (race == RaceId.WolfYaoguai)
            {
                AAAEnemyAgent healthiest = null;
                int linkedCount = 0;
                for (int i = 0; i < AllAgents.Count; i++)
                {
                    var other = AllAgents[i];
                    if (other == this || other.isDead || other.isDowned) continue;
                    if (other.race == RaceId.WolfYaoguai && other.faction == faction)
                    {
                        if (Vector3.Distance(transform.position, other.transform.position) <= 10.5f)
                        {
                            linkedCount++;
                            if (healthiest == null || other.hp > healthiest.hp) healthiest = other;
                        }
                    }
                }
                if (linkedCount > 0)
                {
                    dmg *= 1f - Mathf.Min(0.45f, linkedCount * 0.15f);
                    if (healthiest != null && healthiest.hp > 1f)
                    {
                        float shared = dmg * 0.4f;
                        healthiest.hp = Mathf.Max(1f, healthiest.hp - shared);
                        dmg *= 0.6f;
                    }
                }
            }

            hp = Mathf.Max(0f, hp - dmg);

            if (role == BotRole.WorldBoss && bossPhase == 1 && hp > 0f && hp <= maxHp * 0.55f)
            {
                EnterBossPhaseTwo();
            }

            // Visceral hit recoil knockback!
            if (role != BotRole.WorldBoss)
            {
                hitDir.y = 0f;
                _knockbackVel = hitDir.normalized * 6.5f;
            }

            if (hp <= 0f)
            {
                IsWindingUp = false;
                if (role == BotRole.FactionSquad || role == BotRole.Companion)
                {
                    isDowned = true;
                    downedTimer = 30f;
                }
                else
                {
                    Die(attackerFaction == "player");
                }
            }
            return dmg;
        }

        private void Die(bool byPlayer)
        {
            isDead = true;
            isDowned = false;
            IsWindingUp = false;
            _respawnTimer = role == BotRole.WorldBoss ? 55f : 22f;
            SetVisualActive(false);
            if (_bodyCol != null) _bodyCol.enabled = false;
            if (byPlayer && AAACombatController.Instance != null)
            {
                AAACombatController.Instance.OnKilledAgent(this);
            }
        }

        private void SetVisualActive(bool active)
        {
            foreach (Transform child in transform) child.gameObject.SetActive(active);
            if (_bodyCol == null) _bodyCol = GetComponent<Collider>();
            if (_bodyCol != null) _bodyCol.enabled = active && !_isCulled;
            if (_wolfLinkLine != null && !active) { _wolfLinkLine.positionCount = 0; _wolfLinkLine.enabled = false; }
        }

        private void Update()
        {
            if (_isCulled && role != BotRole.Companion) return;
            if (AAACanvasHUD.Instance != null && AAACanvasHUD.Instance.IsAnyModalOpen) return;
            float dt = Time.deltaTime;

            if (isDead)
            {
                _respawnTimer -= dt;
                if (_respawnTimer <= 0f)
                {
                    isDead = false;
                    isDowned = false;
                    hp = maxHp;
                    poise = maxPoise;
                    guardBrokenTimer = 0f;
                    bossPhase = 1;
                    activeAura = ElementAuraId.None;
                    auraTimer = 0f;
                    _burnTimer = 0f;
                    transform.position = stayElevatedOnStructure
                        ? _homePos
                        : SnapToTerrain(_homePos + new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f)));
                    SetVisualActive(true);
                }
                return;
            }

            // Apply damped knockback recoil
            if (_knockbackVel.sqrMagnitude > 0.05f)
            {
                if (!stayElevatedOnStructure)
                    transform.position = SnapToTerrain(transform.position + _knockbackVel * dt);
                _knockbackVel = Vector3.Lerp(_knockbackVel, Vector3.zero, dt * 10f);
            }

            _attackCd = Mathf.Max(0f, _attackCd - dt);
            _stunTimer = Mathf.Max(0f, _stunTimer - dt);
            _spiritLockTimer = Mathf.Max(0f, _spiritLockTimer - dt);
            _charmTimer = Mathf.Max(0f, _charmTimer - dt);
            if (guardBrokenTimer > 0f)
            {
                guardBrokenTimer = Mathf.Max(0f, guardBrokenTimer - dt);
                if (guardBrokenTimer <= 0f) poise = maxPoise;
            }
            else if (!IsWindingUp && poise < maxPoise && _attackCd <= 0f)
            {
                poise = Mathf.Min(maxPoise, poise + 8f * dt);
            }

            if (auraTimer > 0f)
            {
                auraTimer -= dt;
                if (auraTimer <= 0f) activeAura = ElementAuraId.None;
            }
            if (transform.position.y <= GameCatalog.WaterLevel + 0.35f)
            {
                isWet = true;
                wetTimer = Mathf.Max(wetTimer, 2.0f);
            }
            else if (wetTimer > 0f)
            {
                wetTimer -= dt;
                if (wetTimer <= 0f) isWet = false;
            }
            if (isFrozen)
            {
                freezeTimer -= dt;
                if (freezeTimer <= 0f) UnfreezeFromMelt();
                return;
            }
            if (_burnTimer > 0f)
            {
                _burnTimer -= dt;
                _burnTickAcc += dt;
                if (_burnTickAcc >= 0.5f)
                {
                    _burnTickAcc = 0f;
                    float bDmg = _burnDps * 0.5f;
                    TakeDamage(bDmg, "player", Vector3.zero);
                    AAACanvasHUD.Instance?.SpawnDamageNumber(transform.position + Vector3.up * 1.9f, Mathf.RoundToInt(bDmg), false, "灼烧 ", new Color(1.0f, 0.48f, 0.16f));
                    if (isDead) return;
                }
            }
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - dt);
            }
            if (_hitFlashTimer > 0f || IsWindingUp)
            {
                UpdateHitFlashVisual();
            }
            else if (_hadWindupGlow)
            {
                _hadWindupGlow = false;
                UpdateHitFlashVisual();
            }

            if (_slowTimer > 0f) { _slowTimer -= dt; if (_slowTimer <= 0f) _slowFactor = 1f; }
            UpdateWolfTether();

            var player = AAACombatController.Instance;
            if (player == null || !player.hasEnteredWorld) return;

            if (isDowned)
            {
                downedTimer -= dt;
                if (downedTimer <= 0f)
                {
                    if (role == BotRole.Companion)
                    {
                        isDowned = false;
                        hp = maxHp * 0.72f;
                        transform.position = SnapToTerrain(player.transform.position + Vector3.right * 3f);
                    }
                    else
                    {
                        Die(true);
                    }
                }
                return;
            }

            if (_stunTimer > 0f || IsGuardBroken) return;

            // Active attack telegraph windup!
            if (IsWindingUp)
            {
                _windupTimer -= dt;
                if (_windupTimer <= 0f)
                {
                    IsWindingUp = false;
                    IsParryableWindup = false;
                    ExecuteTelegraphedStrike(player);
                }
                return;
            }

            Vector3 moveDir = Vector3.zero;
            float distPlayer = Vector3.Distance(transform.position, player.transform.position);
            bool playerSafe = GameCatalog.IsInsideSafeTown(player.transform.position);

            if (role == BotRole.Companion || IsCharmed)
            {
                if (role == BotRole.Companion && player.isDowned)
                {
                    if (distPlayer > 2.8f) moveDir = (player.transform.position - transform.position).normalized;
                    else player.ContributeCompanionRevive(dt);
                }
                else
                {
                    // Mind-Control Puppet (心灵系·傀儡操纵): defect and savagely attack neighboring hostiles!
                    AAAEnemyAgent enemy = FindNearestEnemy(24f, IsCharmed ? transform.position : player.transform.position, false);
                    if (enemy != null)
                    {
                        float d = Vector3.Distance(transform.position, enemy.transform.position);
                        if (d > 2.6f) moveDir = (enemy.transform.position - transform.position).normalized;
                        else if (_attackCd <= 0f)
                        {
                            _attackCd = 1.05f;
                            GetComponent<ProceduralAnimeRigDriver>()?.TriggerAttack(0);
                            Color slashCol = IsCharmed ? new Color(0.96f, 0.36f, 0.84f) : new Color(0.2f, 0.95f, 0.7f);
                            CombatVFXSystem.Instance?.SpawnSlashArc(transform.position + Vector3.up * 1.2f, transform.rotation, 12f, 0.95f, slashCol);
                            float hitDmg = IsCharmed ? damage * 1.65f : damage;
                            float dealt = enemy.TakeDamage(hitDmg, "player", transform.forward);
                            if (IsCharmed && dealt > 0f)
                                AAACanvasHUD.Instance?.SpawnDamageNumber(enemy.transform.position + Vector3.up * 2.1f, Mathf.RoundToInt(dealt), true);
                        }
                    }
                    else if (role == BotRole.Companion && distPlayer > 4.5f)
                    {
                        if (distPlayer > 46f) transform.position = SnapToTerrain(player.transform.position + Vector3.left * 3f);
                        else moveDir = (player.transform.position - transform.position).normalized;
                    }
                }
            }
            else
            {
                AAAEnemyAgent downedAlly = role == BotRole.FactionSquad ? FindDownedSquadmate() : null;
                bool friendlyWolf = race == RaceId.WolfYaoguai && player.Save.race == RaceId.WolfYaoguai;
                float aggro = role == BotRole.WorldBoss ? 30f : role == BotRole.RedHunter ? 26f : 19f;
                float distHome = Vector3.Distance(transform.position, _homePos);

                if (downedAlly != null)
                {
                    float d = Vector3.Distance(transform.position, downedAlly.transform.position);
                    if (d > 2.5f) moveDir = (downedAlly.transform.position - transform.position).normalized;
                    else
                    {
                        downedAlly.isDowned = false;
                        downedAlly.hp = downedAlly.maxHp * 0.65f;
                        AAACanvasHUD.Instance?.PushNotification($"【{agentName}】在 30 秒内成功拉起复活了队友【{downedAlly.agentName}】！");
                    }
                }
                else if (!playerSafe && !player.isDowned && !friendlyWolf && distPlayer < aggro && distHome < 48f)
                {
                    EnsureArchetype();
                    if (archetype == EnemyArchetype.RangedCaster)
                    {
                        if (distPlayer > 14.5f)
                            moveDir = (player.transform.position - transform.position).normalized;
                        else if (distPlayer < 6.2f)
                            moveDir = (transform.position - player.transform.position).normalized * 0.85f;
                        else if (_attackCd <= 0f)
                        {
                            Vector3 look = player.transform.position - transform.position; look.y = 0f;
                            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
                            IsWindingUp = true;
                            IsParryableWindup = false;
                            _windupIsAoE = false;
                            _pendingRangedShot = true;
                            _pendingHeavySlam = false;
                            _windupTimer = 0.65f;
                            TelegraphCenter = transform.position + transform.forward * 1.4f;
                            TelegraphRadius = 2.2f;
                            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.3f, 2.4f, GameCatalog.GetClassColor(spiritSystem, yulingElement), 0.45f);
                            CombatVFXSystem.Instance?.SpawnParryTelegraphGlint(transform.position + Vector3.up * 1.45f, false);
                            AAAAudioEngine.Instance?.PlayTelegraphChime(false);
                            _attackCd = 2.3f;
                            return;
                        }
                        else
                        {
                            _strafeTimer -= dt;
                            if (_strafeTimer <= 0f) { _strafeTimer = Random.Range(1.2f, 2.4f); _strafeSign = -_strafeSign; }
                            Vector3 toP = (player.transform.position - transform.position); toP.y = 0f;
                            if (toP.sqrMagnitude > 0.01f)
                            {
                                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toP.normalized), dt * 8f);
                                moveDir = Vector3.Cross(Vector3.up, toP.normalized) * _strafeSign * 0.55f;
                            }
                        }
                    }
                    else if (archetype == EnemyArchetype.BossSovereign)
                    {
                        float atkRange = (_bossAttackIndex % 3) == 0 ? 18f : 7.5f;
                        if (distPlayer > atkRange)
                        {
                            moveDir = (player.transform.position - transform.position).normalized;
                        }
                        else if (_attackCd <= 0f)
                        {
                            Vector3 look = player.transform.position - transform.position; look.y = 0f;
                            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);

                            _pendingBossPattern = (_bossAttackIndex++) % 3;
                            IsWindingUp = true;
                            _pendingRangedShot = false;
                            _pendingHeavySlam = _pendingBossPattern == 1;
                            _windupIsAoE = _pendingBossPattern == 2;
                            IsParryableWindup = _pendingBossPattern == 1;
                            _windupTimer = _pendingBossPattern == 2 ? (bossPhase == 2 ? 0.88f : 1.05f) : _pendingBossPattern == 1 ? 0.72f : 0.68f;
                            TelegraphCenter = _pendingBossPattern == 2 ? transform.position : transform.position + transform.forward * 2.2f;
                            TelegraphRadius = _pendingBossPattern == 2 ? 9.5f : _pendingBossPattern == 1 ? 5.2f : 3.2f;
                            GetComponent<ProceduralAnimeRigDriver>()?.TriggerAttack(0);
                            CombatVFXSystem.Instance?.SpawnDangerTelegraph(TelegraphCenter, TelegraphRadius, _windupTimer, IsParryableWindup);
                            CombatVFXSystem.Instance?.SpawnParryTelegraphGlint(transform.position + Vector3.up * 2.15f, !_windupIsAoE && IsParryableWindup ? false : _windupIsAoE);
                            AAAAudioEngine.Instance?.PlayTelegraphChime(true);
                            _attackCd = bossPhase == 2 ? 1.85f : 2.4f;
                            return;
                        }
                    }
                    else
                    {
                        float atkRange = archetype == EnemyArchetype.AgileStriker ? 4.4f : 3.2f;
                        if (distPlayer > atkRange)
                        {
                            moveDir = (player.transform.position - transform.position).normalized;
                            if (archetype == EnemyArchetype.AgileStriker && distPlayer < 9f)
                            {
                                Vector3 flank = Vector3.Cross(Vector3.up, moveDir) * _strafeSign * 0.45f;
                                moveDir = (moveDir + flank).normalized;
                            }
                        }
                        else if (_attackCd <= 0f)
                        {
                            Vector3 look = player.transform.position - transform.position; look.y = 0f;
                            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
                            IsWindingUp = true;
                            _windupIsAoE = false;
                            _pendingRangedShot = false;
                            _pendingHeavySlam = (archetype == EnemyArchetype.AgileStriker) || Random.value < 0.35f;
                            IsParryableWindup = true;
                            _windupTimer = archetype == EnemyArchetype.MeleeBruiser ? 0.50f : 0.40f;
                            TelegraphCenter = transform.position + transform.forward * 1.8f;
                            TelegraphRadius = _pendingHeavySlam ? 4.0f : 3.4f;
                            GetComponent<ProceduralAnimeRigDriver>()?.TriggerAttack(0);
                            CombatVFXSystem.Instance?.SpawnDangerTelegraph(TelegraphCenter, TelegraphRadius, _windupTimer, IsParryableWindup);
                            CombatVFXSystem.Instance?.SpawnParryTelegraphGlint(transform.position + Vector3.up * 1.45f, _pendingHeavySlam || archetype == EnemyArchetype.MeleeBruiser);
                            AAAAudioEngine.Instance?.PlayTelegraphChime(_pendingHeavySlam || archetype == EnemyArchetype.MeleeBruiser);
                            _attackCd = archetype == EnemyArchetype.AgileStriker ? 1.55f : 1.85f;
                            return;
                        }
                        else if (archetype == EnemyArchetype.AgileStriker)
                        {
                            _strafeTimer -= dt;
                            if (_strafeTimer <= 0f) { _strafeTimer = Random.Range(0.9f, 1.8f); _strafeSign = -_strafeSign; }
                            Vector3 toP = (player.transform.position - transform.position); toP.y = 0f;
                            if (toP.sqrMagnitude > 0.01f)
                                moveDir = Vector3.Cross(Vector3.up, toP.normalized) * _strafeSign * 0.68f;
                        }
                    }
                }
                else
                {
                    _wanderTimer -= dt;
                    if (_wanderTimer <= 0f)
                    {
                        _wanderTimer = Random.Range(2.5f, 5.5f);
                        if (distHome > 20f) _wanderDir = (_homePos - transform.position).normalized;
                        else _wanderDir = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized;
                    }
                    moveDir = _wanderDir * 0.42f;
                    hp = Mathf.Min(maxHp, hp + maxHp * 0.02f * dt);
                }
            }

            moveDir.y = 0f;
            if (moveDir.sqrMagnitude > 0.01f)
            {
                Vector3 dirNorm = moveDir.normalized;
                float probeDist = role == BotRole.WorldBoss ? 1.55f : 0.88f;
                Vector3 chosenMove = moveDir;
                if (Physics.Raycast(transform.position + Vector3.up * 0.9f, dirNorm, out RaycastHit wallHit, probeDist, ~0, QueryTriggerInteraction.Ignore)
                    && wallHit.collider != null
                    && Mathf.Abs(wallHit.normal.y) < 0.55f
                    && !IsActorCollider(wallHit.collider))
                {
                    Vector3 slide = Vector3.ProjectOnPlane(moveDir, wallHit.normal);
                    slide.y = 0f;
                    if (slide.sqrMagnitude < 0.01f)
                    {
                        chosenMove = Vector3.zero;
                    }
                    else
                    {
                        Vector3 slideDir = slide.normalized;
                        if (Physics.Raycast(transform.position + Vector3.up * 0.9f, slideDir, out RaycastHit slideHit, probeDist * 0.8f, ~0, QueryTriggerInteraction.Ignore)
                            && slideHit.collider != null
                            && Mathf.Abs(slideHit.normal.y) < 0.55f
                            && !IsActorCollider(slideHit.collider))
                        {
                            chosenMove = Vector3.zero;
                        }
                        else
                        {
                            chosenMove = slide;
                        }
                    }
                }

                if (chosenMove.sqrMagnitude > 0.01f && !stayElevatedOnStructure)
                {
                    Vector3 next = transform.position + chosenMove * (moveSpeed * _slowFactor) * dt;
                    float bound = GameCatalog.WorldHalfSize - 42f;
                    next.x = Mathf.Clamp(next.x, -bound, bound);
                    next.z = Mathf.Clamp(next.z, -bound, bound);
                    float rawTerrY = Terrain.activeTerrain != null
                        ? Terrain.activeTerrain.SampleHeight(next) + Terrain.activeTerrain.transform.position.y
                        : GameCatalog.WaterLevel + 1f;
                    bool dryLand = rawTerrY >= GameCatalog.WaterLevel - 0.10f;
                    if (dryLand && (role == BotRole.Companion || !GameCatalog.IsInsideSafeTown(next)))
                    {
                        transform.position = SnapToTerrain(next);
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(chosenMove.normalized), dt * 9f);
                    }
                }
            }
        }

        private bool IsActorCollider(Collider c)
        {
            Transform tf = c.transform;
            if (tf == transform || tf.IsChildOf(transform)) return true;
            return c.GetComponentInParent<AAAEnemyAgent>() != null
                || c.GetComponentInParent<AAACombatController>() != null
                || c.GetComponentInParent<TownNpcAgent>() != null;
        }

        private void UpdateHitFlashVisual()
        {
            if (_cachedRenderers == null) _cachedRenderers = GetComponentsInChildren<Renderer>(true);
            if (_flashMpb == null) _flashMpb = new MaterialPropertyBlock();
            float k = Mathf.Clamp01(_hitFlashTimer / 0.14f);
            Color c = Color.Lerp(Color.black, new Color(0.85f, 0.85f, 0.85f, 1f), k);
            if (IsWindingUp && k < 0.05f)
            {
                _hadWindupGlow = true;
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 18f);
                c = IsParryableWindup
                    ? new Color(1.0f, 0.72f, 0.16f, 1f) * (0.45f * pulse)
                    : new Color(1.0f, 0.18f, 0.14f, 1f) * (0.55f * pulse);
            }
            for (int i = 0; i < _cachedRenderers.Length; i++)
            {
                var r = _cachedRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_flashMpb);
                _flashMpb.SetColor(EmissionColorPropId, c);
                r.SetPropertyBlock(_flashMpb);
            }
        }

        private void ExecuteTelegraphedStrike(AAACombatController player)
        {
            GetComponent<ProceduralAnimeRigDriver>()?.TriggerAttack(0);
            ElementAuraId aura = GameCatalog.GetAuraFromEntity(spiritSystem, yulingElement);
            Color elemCol = GameCatalog.GetClassColor(spiritSystem, yulingElement);

            if (_pendingRangedShot)
            {
                _pendingRangedShot = false;
                Vector3 origin = transform.position + Vector3.up * 1.35f + transform.forward * 0.8f;
                EnemySpiritProjectile.Spawn(this, origin, player.transform.position + Vector3.up * 1.0f, 16.5f, damage * 1.05f, aura, elemCol);
                AAAAudioEngine.Instance?.PlaySkill();
                return;
            }

            if (archetype == EnemyArchetype.BossSovereign && _pendingBossPattern == 0)
            {
                int count = bossPhase == 2 ? 5 : 3;
                float spread = bossPhase == 2 ? 15f : 18f;
                int half = count / 2;
                Vector3 baseDir = (player.transform.position - transform.position); baseDir.y = 0f;
                if (baseDir.sqrMagnitude < 0.01f) baseDir = transform.forward;
                baseDir.Normalize();
                Vector3 origin = transform.position + Vector3.up * 1.85f + transform.forward * 1.2f;
                for (int i = -half; i <= half; i++)
                {
                    Vector3 d = Quaternion.Euler(0f, i * spread, 0f) * baseDir;
                    EnemySpiritProjectile.Spawn(this, origin, origin + d * 14f, bossPhase == 2 ? 17.5f : 15f, damage * 0.85f, aura, elemCol);
                }
                AAAAudioEngine.Instance?.PlayBossRoar();
                return;
            }

            if (_windupIsAoE)
            {
                CombatVFXSystem.Instance?.SpawnShockwaveRing(TelegraphCenter, TelegraphRadius, new Color(1f, 0.2f, 0.35f), 0.6f);
                AAAAudioEngine.Instance?.PlayBossRoar();
                if (Vector3.Distance(player.transform.position, TelegraphCenter) <= TelegraphRadius)
                {
                    player.TakeDamage(damage * 1.45f, agentName, this, false);
                }
                return;
            }

            if (archetype == EnemyArchetype.AgileStriker)
            {
                Vector3 lunge = (player.transform.position - transform.position); lunge.y = 0f;
                if (lunge.sqrMagnitude > 0.25f)
                {
                    Vector3 dst = SnapToTerrain(transform.position + lunge.normalized * Mathf.Min(2.8f, lunge.magnitude - 1.2f));
                    if (!GameCatalog.IsInsideSafeTown(dst)) transform.position = dst;
                    TelegraphCenter = transform.position + transform.forward * 1.5f;
                }
            }

            float mult = _pendingHeavySlam ? 1.40f : 1.0f;
            _pendingHeavySlam = false;
            CombatVFXSystem.Instance?.SpawnSlashArc(transform.position + Vector3.up * 1.3f, transform.rotation, 0f, role == BotRole.WorldBoss ? 1.85f : 1.05f, new Color(1f, 0.28f, 0.32f));
            if (Vector3.Distance(player.transform.position, TelegraphCenter) <= TelegraphRadius + 0.6f)
            {
                player.TakeDamage(damage * mult, agentName, this, true);
            }
        }

        private AAAEnemyAgent FindNearestEnemy(float range, Vector3 anchor, bool ignoreWolves)
        {
            AAAEnemyAgent best = null;
            float bestD = range;
            for (int i = 0; i < AllAgents.Count; i++)
            {
                var other = AllAgents[i];
                if (other == this || other.isDead || other.isDowned || other.faction == "player" || other.IsCharmed) continue;
                if (ignoreWolves && other.race == RaceId.WolfYaoguai) continue;
                float d = Vector3.Distance(transform.position, other.transform.position);
                if (d < bestD && Vector3.Distance(anchor, other.transform.position) < range + 6f)
                {
                    bestD = d;
                    best = other;
                }
            }
            return best;
        }

        private AAAEnemyAgent FindDownedSquadmate()
        {
            for (int i = 0; i < AllAgents.Count; i++)
            {
                var other = AllAgents[i];
                if (other != this && !other.isDead && other.isDowned && other.faction == faction) return other;
            }
            return null;
        }

        private void UpdateWolfTether()
        {
            if (_wolfLinkLine == null) return;
            AAAEnemyAgent partner = null;
            float bestD = 10.5f;
            for (int i = 0; i < AllAgents.Count; i++)
            {
                var other = AllAgents[i];
                if (other == this || other.isDead || other.isDowned || other.race != RaceId.WolfYaoguai) continue;
                float d = Vector3.Distance(transform.position, other.transform.position);
                if (d < bestD) { bestD = d; partner = other; }
            }
            if (partner != null)
            {
                _wolfLinkLine.positionCount = 2;
                _wolfLinkLine.SetPosition(0, transform.position + Vector3.up * 1.1f);
                _wolfLinkLine.SetPosition(1, partner.transform.position + Vector3.up * 1.1f);
            }
            else _wolfLinkLine.positionCount = 0;
            _wolfLinkLine.enabled = partner != null;
        }

        public static Vector3 SnapToTerrain(Vector3 pos)
        {
            if (Terrain.activeTerrain != null)
            {
                float y = Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y;
                pos.y = Mathf.Max(GameCatalog.WaterLevel + 0.05f, y);
            }
            return pos;
        }
    }
}
