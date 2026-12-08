using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    public enum BOTWElement
    {
        None = 0,
        Fire = 1,
        Water = 2,
        Ice = 3,
        Shock = 4,
        Wind = 5,
        Bomb = 6
    }

    public struct ChemistryReactionReport
    {
        public bool ignitedGrass;
        public bool createdUpdraft;
        public bool createdIceBlock;
        public bool meltedIce;
        public bool extinguishedFire;
        public bool wetShockAoe;
        public bool metalShockChain;
        public int enemiesFrozen;
        public int enemiesBurned;
        public int enemiesShocked;
        public int chestsUnsealed;
    }

    /// <summary>
    /// BOTW-Exact Elemental Chemistry Engine:
    /// - Fire ignites dry grass -> creates BurningGrassPatch + real WindUpdraftZone for gliding,
    ///   ignites ExplosiveBarrels, melts IcePlatforms/IceSealedChests/Frozen enemies, extinguished by Water.
    /// - Water wets enemies, extinguishes fire -> steam, and primes wide Shock conduction.
    /// - Shock expands into a 9.5m Electric Shock Sphere on Wet enemies or Water, and chains through Metal/Barrels.
    /// - Ice freezes water into walkable BOTWIcePlatform blocks (with BoxCollider) and freezes enemies solid (3x Shatter).
    /// - Wind spreads BurningGrassPatch fire downwind and knocks back enemies.
    /// - Bomb blasts AoE, shatters frozen targets, detonates barrels, and ignites grass.
    /// </summary>
    public class BOTWChemistryEngine : MonoBehaviour
    {
        public static BOTWChemistryEngine Instance { get; private set; }

        public static BOTWChemistryEngine EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<BOTWChemistryEngine>();
            if (existing != null) { Instance = existing; return existing; }
            var go = new GameObject("BOTW_Chemistry_Engine");
            Instance = go.AddComponent<BOTWChemistryEngine>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public ChemistryReactionReport TriggerElementAt(
            Vector3 pos, BOTWElement elem, float radius, float baseDamage,
            GameObject instigator = null, Vector3 dir = default)
        {
            var report = new ChemistryReactionReport();
            if (elem == BOTWElement.None) return report;

            bool nearWater = pos.y <= GameCatalog.WaterLevel + 0.85f;
            float r2 = radius * radius;

            if (elem == BOTWElement.Fire)
            {
                if (pos.y <= GameCatalog.WaterLevel + 0.35f)
                {
                    SpawnSteamBurst(pos);
                    return report;
                }

                // Ignite nearby ExplosiveBarrels
                for (int i = 0; i < ExplosiveBarrel.All.Count; i++)
                {
                    var b = ExplosiveBarrel.All[i];
                    if (b == null || b.isExploded || b.isIgnited) continue;
                    if (Vector3.Distance(pos, b.transform.position) <= radius + 1.5f)
                        b.Ignite(0.12f);
                }

                // Ignite nearby SpiritBraziers
                for (int i = 0; i < SpiritBrazier.All.Count; i++)
                {
                    var bz = SpiritBrazier.All[i];
                    if (bz == null || bz.isIgnited) continue;
                    if (Vector3.Distance(pos, bz.transform.position) <= radius + 1.8f)
                        bz.SetIgnited(true);
                }

                // Melt IcePlatforms
                for (int i = BOTWIcePlatform.All.Count - 1; i >= 0; i--)
                {
                    var ice = BOTWIcePlatform.All[i];
                    if (ice != null && Vector3.Distance(pos, ice.transform.position) <= radius + 2.5f)
                    {
                        ice.Melt();
                        report.meltedIce = true;
                    }
                }

                // Melt IceSealedChests
                for (int i = 0; i < BOTWIceSealedChest.All.Count; i++)
                {
                    var sc = BOTWIceSealedChest.All[i];
                    if (sc != null && !sc.isMelted && Vector3.Distance(pos, sc.transform.position) <= radius + 2.5f)
                    {
                        sc.MeltSeal();
                        report.meltedIce = true;
                        report.chestsUnsealed++;
                    }
                }

                // Burn / Melt enemies
                for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                {
                    var e = AAAEnemyAgent.AllAgents[i];
                    if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                    if ((e.transform.position - pos).sqrMagnitude <= r2)
                    {
                        if (e.isFrozen)
                        {
                            e.UnfreezeFromMelt();
                            e.TakeDamage(Mathf.Max(20f, baseDamage * 2.0f), "player", (e.transform.position - pos).normalized);
                            e.ApplyBOTWWet(4.0f);
                            report.meltedIce = true;
                        }
                        else if (!e.isWet)
                        {
                            e.ApplyBOTWBurn(4.5f, Mathf.Max(14f, baseDamage * 0.35f));
                            report.enemiesBurned++;
                        }
                    }
                }

                // Ignite ground -> BurningGrassPatch + real WindUpdraftZone (ONLY on grassy terrain!)
                if (pos.y > GameCatalog.WaterLevel + 0.6f && BurningGrassPatch.All.Count < 18 && IsFlammableGrassAt(pos))
                {
                    SpawnBurningGrassPatch(pos);
                    report.ignitedGrass = true;
                    report.createdUpdraft = true;
                }
            }
            else if (elem == BOTWElement.Water)
            {
                // Extinguish burning grass
                for (int i = BurningGrassPatch.All.Count - 1; i >= 0; i--)
                {
                    var bg = BurningGrassPatch.All[i];
                    if (bg != null && Vector3.Distance(pos, bg.transform.position) <= radius + 2.2f)
                    {
                        bg.Extinguish(true);
                        report.extinguishedFire = true;
                    }
                }

                VolcanicLavaPool.NotifyElementalImpact(BOTWElement.Water, pos);
                for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                {
                    var e = AAAEnemyAgent.AllAgents[i];
                    if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                    if ((e.transform.position - pos).sqrMagnitude <= r2)
                        e.ApplyBOTWWet(8.0f);
                }
            }
            else if (elem == BOTWElement.Ice)
            {
                VolcanicLavaPool.NotifyElementalImpact(BOTWElement.Ice, pos);
                if (nearWater && pos.y >= GameCatalog.WaterLevel - 1.5f)
                {
                    SpawnIcePlatform(new Vector3(pos.x, GameCatalog.WaterLevel + 0.12f, pos.z));
                    report.createdIceBlock = true;
                }

                for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                {
                    var e = AAAEnemyAgent.AllAgents[i];
                    if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                    if ((e.transform.position - pos).sqrMagnitude <= r2)
                    {
                        float freezeDur = e.role == BotRole.WorldBoss ? 2.0f : (e.isWet ? 6.5f : 4.5f);
                        e.ApplyBOTWFreeze(freezeDur);
                        report.enemiesFrozen++;
                    }
                }
            }
            else if (elem == BOTWElement.Shock)
            {
                bool hasWetTarget = nearWater;
                if (!hasWetTarget)
                {
                    for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                    {
                        var e = AAAEnemyAgent.AllAgents[i];
                        if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                        if (e.isWet && (e.transform.position - pos).sqrMagnitude <= r2)
                        {
                            hasWetTarget = true;
                            break;
                        }
                    }
                }

                float shockRadius = hasWetTarget ? 9.5f : radius;
                float shockDmg = hasWetTarget ? Mathf.Max(28f, baseDamage * 1.65f) : Mathf.Max(18f, baseDamage * 1.15f);
                if (hasWetTarget)
                {
                    report.wetShockAoe = true;
                    CombatVFXSystem.Instance?.SpawnShockwaveRing(pos + Vector3.up * 0.35f, shockRadius, new Color(0.35f, 0.92f, 1.0f), 0.50f);
                }

                for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                {
                    var e = AAAEnemyAgent.AllAgents[i];
                    if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                    if (Vector3.Distance(pos, e.transform.position) <= shockRadius)
                    {
                        e.TakeDamage(shockDmg, "player", (e.transform.position - pos).normalized);
                        e.ApplyStun(hasWetTarget ? 2.2f : 1.25f);
                        report.enemiesShocked++;
                    }
                }

                // Metal barrel & metal treasure chest conduction chain
                for (int i = 0; i < ExplosiveBarrel.All.Count; i++)
                {
                    var b = ExplosiveBarrel.All[i];
                    if (b == null || b.isExploded) continue;
                    if (Vector3.Distance(pos, b.transform.position) <= 8.0f)
                    {
                        report.metalShockChain = true;
                        CombatVFXSystem.Instance?.SpawnSpiritBeam(pos + Vector3.up * 0.6f, b.transform.position + Vector3.up * 0.6f, new Color(0.45f, 0.95f, 1.0f), 0.32f);
                        b.Ignite(0.18f);
                    }
                }
                for (int i = 0; i < SpiritTreasure.All.Count; i++)
                {
                    var tr = SpiritTreasure.All[i];
                    if (tr == null || (tr.lockType == TreasureLockType.IceSeal && tr.IsLocked)) continue;
                    if (Vector3.Distance(pos, tr.WorldPos) <= 8.0f)
                    {
                        report.metalShockChain = true;
                        CombatVFXSystem.Instance?.SpawnSpiritBeam(pos + Vector3.up * 0.6f, tr.WorldPos + Vector3.up * 0.6f, new Color(0.45f, 0.95f, 1.0f), 0.32f);
                        for (int k = 0; k < AAAEnemyAgent.AllAgents.Count; k++)
                        {
                            var e = AAAEnemyAgent.AllAgents[k];
                            if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                            if (Vector3.Distance(tr.WorldPos, e.transform.position) <= 5.0f)
                            {
                                e.TakeDamage(shockDmg * 0.75f, "player", (e.transform.position - tr.WorldPos).normalized);
                                e.ApplyStun(1.4f);
                                report.enemiesShocked++;
                            }
                        }
                    }
                }
            }
            else if (elem == BOTWElement.Wind)
            {
                Vector3 fwd = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
                for (int i = 0; i < BurningGrassPatch.All.Count; i++)
                {
                    var bg = BurningGrassPatch.All[i];
                    if (bg != null && Vector3.Distance(pos, bg.transform.position) <= radius + 3.0f && BurningGrassPatch.All.Count < 18)
                    {
                        Vector3 spreadPos = bg.transform.position + fwd * 4.2f;
                        if (Terrain.activeTerrain != null)
                            spreadPos.y = Terrain.activeTerrain.SampleHeight(spreadPos) + Terrain.activeTerrain.transform.position.y;
                        if (spreadPos.y > GameCatalog.WaterLevel + 0.6f && IsFlammableGrassAt(spreadPos))
                        {
                            SpawnBurningGrassPatch(spreadPos);
                            report.ignitedGrass = true;
                            report.createdUpdraft = true;
                        }
                    }
                }
                for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                {
                    var e = AAAEnemyAgent.AllAgents[i];
                    if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                    if ((e.transform.position - pos).sqrMagnitude <= r2)
                    {
                        e.TakeDamage(Mathf.Max(14f, baseDamage * 0.7f), "player", fwd * 3.0f);
                    }
                }

                // Temporary gust updraft if player is gliding nearby
                var player = AAACombatController.Instance;
                if (player != null && !player.IsGrounded && Vector3.Distance(pos, player.transform.position) <= radius + 4.5f)
                {
                    var gustGo = new GameObject("BOTW_WindGust");
                    gustGo.transform.position = player.transform.position - Vector3.up * 1.0f;
                    var uz = gustGo.AddComponent<WindUpdraftZone>();
                    uz.radius = 5.0f;
                    uz.columnHeight = 14.0f;
                    uz.liftVelocity = 15.5f;
                    Destroy(gustGo, 2.2f);
                    report.createdUpdraft = true;
                }
            }
            else if (elem == BOTWElement.Bomb)
            {
                float bRad = Mathf.Max(6.5f, radius);
                CombatVFXSystem.Instance?.SpawnShockwaveRing(pos + Vector3.up * 0.3f, bRad, new Color(1.0f, 0.55f, 0.16f), 0.45f);
                CombatVFXSystem.Instance?.SpawnHitSparks(pos + Vector3.up * 0.4f, new Color(2.6f, 0.9f, 0.2f), 28);
                for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                {
                    var e = AAAEnemyAgent.AllAgents[i];
                    if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                    if (Vector3.Distance(pos, e.transform.position) <= bRad)
                    {
                        float dmg = e.isFrozen ? Mathf.Max(90f, baseDamage * 3.0f) : Mathf.Max(45f, baseDamage * 1.5f);
                        e.TakeDamage(dmg, "player", (e.transform.position - pos).normalized * 2.5f);
                    }
                }
                // Bomb blasts also mine nearby ore nodes!
                for (int i = CollectibleItemNode.All.Count - 1; i >= 0; i--)
                {
                    var node = CollectibleItemNode.All[i];
                    if (node != null && !node.isCollected && node.grantsIronOre && Vector3.Distance(pos, node.WorldPos) <= bRad)
                        node.TryHarvestFromProjectile();
                }
                var fireSub = TriggerElementAt(pos, BOTWElement.Fire, bRad * 0.7f, baseDamage * 0.5f, instigator, dir);
                report.ignitedGrass = fireSub.ignitedGrass;
                report.createdUpdraft = fireSub.createdUpdraft;
                report.meltedIce = fireSub.meltedIce;
                report.chestsUnsealed += fireSub.chestsUnsealed;
            }

            return report;
        }

        public static bool IsFlammableGrassAt(Vector3 pos)
        {
            Terrain t = Terrain.activeTerrain;
            if (t == null || t.terrainData == null) return true;
            TerrainData td = t.terrainData;
            Vector3 rel = pos - t.transform.position;
            int ax = Mathf.Clamp(Mathf.RoundToInt((rel.x / td.size.x) * (td.alphamapWidth - 1)), 0, td.alphamapWidth - 1);
            int az = Mathf.Clamp(Mathf.RoundToInt((rel.z / td.size.z) * (td.alphamapHeight - 1)), 0, td.alphamapHeight - 1);
            float[,,] alpha = td.GetAlphamaps(ax, az, 1, 1);
            int layers = td.alphamapLayers;
            float grassWeight = 0f;
            if (layers > 0) grassWeight += alpha[0, 0, 0];
            if (layers > 5) grassWeight += alpha[0, 0, 5];
            if (layers > 6) grassWeight += alpha[0, 0, 6];
            return grassWeight >= 0.25f;
        }

        public static void SpawnSteamBurst(Vector3 pos)
        {
            CombatVFXSystem.Instance?.SpawnShockwaveRing(pos + Vector3.up * 0.3f, 3.2f, new Color(0.88f, 0.93f, 0.98f), 0.40f);
            var steamGo = new GameObject("BOTW_SteamVFX");
            steamGo.transform.position = pos + Vector3.up * 0.2f;
            var ps = steamGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.8f;
            main.loop = false;
            main.startLifetime = 1.1f;
            main.startSpeed = 2.6f;
            main.startSize = 0.85f;
            main.startColor = new Color(0.92f, 0.96f, 1.0f, 0.45f);
            main.gravityModifier = -0.35f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.1f;
            var psr = steamGo.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh != null && psr != null) psr.sharedMaterial = AmbientAtmosphereFX.SoftParticleMaterial(sh, new Color(0.92f, 0.96f, 1.0f, 0.4f));
            if (Application.isPlaying) Destroy(steamGo, 2.2f);
            else DestroyImmediate(steamGo);
        }

        public static BurningGrassPatch SpawnBurningGrassPatch(Vector3 pos)
        {
            if (Terrain.activeTerrain != null)
                pos.y = Terrain.activeTerrain.SampleHeight(pos) + Terrain.activeTerrain.transform.position.y;

            var go = new GameObject("BOTW_BurningGrassPatch");
            go.transform.position = pos;
            var patch = go.AddComponent<BurningGrassPatch>();
            if (!BurningGrassPatch.All.Contains(patch)) BurningGrassPatch.All.Add(patch);

            // Real BOTW Thermal Updraft Zone so gliding players catch upward wind!
            var updraft = go.AddComponent<WindUpdraftZone>();
            updraft.radius = 4.2f;
            updraft.columnHeight = 16.0f;
            updraft.liftVelocity = 14.5f;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 0.9f;
            main.startSpeed = 3.2f;
            main.startSize = 0.28f;
            main.startColor = new Color(1.0f, 0.48f, 0.10f, 0.85f);
            main.gravityModifier = -0.4f;
            var em = ps.emission;
            em.rateOverTime = 24f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 2.1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var psr = go.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh != null && psr != null)
            {
                psr.sharedMaterial = AmbientAtmosphereFX.SoftParticleMaterial(sh, new Color(1.8f, 0.65f, 0.15f, 0.75f));
                psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return patch;
        }

        public static BOTWIcePlatform SpawnIcePlatform(Vector3 pos)
        {
            while (BOTWIcePlatform.All.Count >= 8)
            {
                var oldest = BOTWIcePlatform.All[0];
                if (oldest != null) oldest.Melt();
                else BOTWIcePlatform.All.RemoveAt(0);
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "BOTW_CryoIcePlatform";
            go.transform.position = pos;
            go.transform.localScale = new Vector3(3.6f, 0.45f, 3.6f);
            var mr = go.GetComponent<MeshRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh != null && mr != null)
            {
                var mat = new Material(sh);
                mat.color = new Color(0.62f, 0.88f, 0.98f, 1.0f);
                mat.SetFloat("_Smoothness", 0.82f);
                mr.sharedMaterial = mat;
            }
            var plat = go.AddComponent<BOTWIcePlatform>();
            if (!BOTWIcePlatform.All.Contains(plat)) BOTWIcePlatform.All.Add(plat);
            return plat;
        }
    }

    public class BOTWIcePlatform : MonoBehaviour
    {
        public static readonly List<BOTWIcePlatform> All = new List<BOTWIcePlatform>();
        public float lifetime = 25f;

        private void Awake() { if (!All.Contains(this)) All.Add(this); }
        private void OnDestroy() { All.Remove(this); }
        private void Update()
        {
            lifetime -= Time.deltaTime;
            if (lifetime <= 0f) Melt();
        }
        public void Melt()
        {
            All.Remove(this);
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 2.5f, new Color(0.75f, 0.92f, 1.0f), 0.35f);
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
    }

    public class BurningGrassPatch : MonoBehaviour
    {
        public static readonly List<BurningGrassPatch> All = new List<BurningGrassPatch>();
        public float lifetime = 12f;
        private float _tickAcc;

        private void Awake() { if (!All.Contains(this)) All.Add(this); }
        private void OnDestroy() { All.Remove(this); }
        private void Update()
        {
            lifetime -= Time.deltaTime;
            _tickAcc += Time.deltaTime;
            if (_tickAcc >= 0.75f)
            {
                _tickAcc = 0f;
                for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                {
                    var e = AAAEnemyAgent.AllAgents[i];
                    if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                    if (Vector3.Distance(transform.position, e.transform.position) <= 3.6f)
                        e.ApplyBOTWBurn(2.5f, 12f);
                }
            }
            if (lifetime <= 0f) Extinguish(false);
        }
        public void Extinguish(bool byWater = false)
        {
            All.Remove(this);
            if (byWater) BOTWChemistryEngine.SpawnSteamBurst(transform.position);
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
    }

    public class BOTWIceSealedChest : MonoBehaviour
    {
        public static readonly List<BOTWIceSealedChest> All = new List<BOTWIceSealedChest>();
        public SpiritTreasure targetChest;
        public GameObject iceShell;
        public bool isMelted;

        private void Awake() { if (!All.Contains(this)) All.Add(this); }
        private void OnDestroy() { All.Remove(this); }

        public void MeltSeal()
        {
            if (isMelted) return;
            isMelted = true;
            if (targetChest != null) targetChest.Unlock();
            if (iceShell != null)
            {
                if (Application.isPlaying) Destroy(iceShell);
                else DestroyImmediate(iceShell);
            }
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.5f, 4.0f, new Color(0.55f, 0.90f, 1.0f), 0.45f);
        }
    }

    public class BOTWArcheryPuzzleTarget : MonoBehaviour
    {
        public static readonly List<BOTWArcheryPuzzleTarget> All = new List<BOTWArcheryPuzzleTarget>();
        public SpiritTreasure linkedChest;
        public BOTWElement requiredElement = BOTWElement.None;
        public float moveAmplitude = 0f;
        public float moveSpeed = 1.4f;
        public bool isSolved;

        private Vector3 _originPos;
        private float _seed;

        private void Awake()
        {
            if (!All.Contains(this)) All.Add(this);
            _originPos = transform.position;
            _seed = (_originPos.x * 0.3f + _originPos.z * 0.7f);
        }

        private void OnDestroy() { All.Remove(this); }

        private void Update()
        {
            if (isSolved || moveAmplitude <= 0.01f) return;
            transform.position = _originPos + transform.right * (Mathf.Sin(Time.time * moveSpeed + _seed) * moveAmplitude);
        }

        private static string GetLocalizedElementName(BOTWElement elem)
        {
            switch (elem)
            {
                case BOTWElement.Fire:  return "火焰";
                case BOTWElement.Water: return "水流";
                case BOTWElement.Ice:   return "寒冰";
                case BOTWElement.Shock: return "雷电";
                case BOTWElement.Wind:  return "飓风";
                case BOTWElement.Bomb:  return "爆裂";
                default:                return "普通";
            }
        }

        public void OnArrowHit(BOTWElement arrowElem)
        {
            if (isSolved) return;
            if (requiredElement != BOTWElement.None && arrowElem != requiredElement)
            {
                AAACanvasHUD.Instance?.PushNotification($"❖ 此机关靶需要【{GetLocalizedElementName(requiredElement)}】属性箭矢激活！");
                return;
            }
            isSolved = true;
            if (linkedChest != null) linkedChest.Unlock();
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 4.5f, new Color(1.0f, 0.85f, 0.25f), 0.45f);
            AAAAudioEngine.Instance?.PlayChime();
            var rends = GetComponentsInChildren<MeshRenderer>(true);
            var mpb = new MaterialPropertyBlock();
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null || rends[i].name == "WoodenPost") continue;
                rends[i].GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", new Color(0.25f, 0.95f, 0.45f, 1f));
                mpb.SetColor("_Color", new Color(0.25f, 0.95f, 0.45f, 1f));
                rends[i].SetPropertyBlock(mpb);
            }
        }
    }
}
