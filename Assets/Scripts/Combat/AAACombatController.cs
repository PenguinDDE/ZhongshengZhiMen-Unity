using System.Collections.Generic;
using UnityEngine;

namespace ZhongshengZhiMen
{
    /// <summary>
    /// Brand-new AAA Action-RPG Open World Controller (Genshin / Wuthering Waves / Black Myth inspired):
    /// - Live 3D Cinematic Title Vista before entering world
    /// - Cursor-Locked Free-Look Action Camera + Spring-Arm Collision + Dynamic FOV + Camera Shake
    /// - Left-Click 4-Hit Spirit Blade Combo with HDR Slash Arcs, Hit-Stop Freeze Frames & Soft Target Magnetism
    /// - Right-Click / Shift Perfect Dodge Bullet-Time (极限闪避·灵觉时停 0.22x slow-mo + +35 Domain charge!)
    /// - Mid-Air Space Gliding (御风灵翼) + Circular Stamina System
    /// - Tab Target Lock-On, E Elemental Skill, Q 3D Entity Domain Expansion, 1-6 Instant Six-Element Stances!
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class AAACombatController : MonoBehaviour
    {
        public static AAACombatController Instance { get; private set; }

        public OpenWorldSaveData Save { get; private set; }
        public GameObject companionPrefab;

        [Header("AAA Live Combat State")]
        public bool hasEnteredWorld = false;
        public float hp = 200f;
        public float maxHp = 200f;
        public float displayHp = 200f; // Smooth ghost damage trail bar!
        public float stamina = 100f;
        public float maxStamina = 100f;
        public float spiritEnergy = 120f;
        public float maxSpiritEnergy = 120f;
        public bool IsInOwnedTerritory { get; private set; }
        [System.NonSerialized] public bool suppressSaveWrite = false;
        private float _emergencyReviveCd = 0f;
        public float shield = 0f;
        public float domainCharge = 50f;
        public float domainActiveLeft = 0f;
        public ElementClassId activeDomainClass = ElementClassId.Kongjian;
        public float shenglingAwakenLeft = 0f; // 生灵系[Q] 生灵强化·破限觉醒 12s!
        public float skillECooldown = 0f;
        public float skillEMaxCooldown = 4.6f;
        public float atkBuffLeft = 0f;
        public float defBuffLeft = 0f;
        public float speedBuffLeft = 0f;
        public float staminaBuffLeft = 0f;
        public bool isGliding = false;
        public bool isSwimming = false;
        public bool isClimbing = false;
        public Vector2 ClimbInput { get; private set; }
        public bool IsClimbLeaping => _climbLeapTimer > 0.01f;

        // V35 硬核动作战斗状态：灵力弹反 · 蓄力破韧 · 下落斩 · 破防处决 · 灵技阶位 (D~SSS)
        public float parryCooldown = 0f;
        public float parryActiveTimer = 0f;
        public float counterSlashReadyTimer = 0f;
        public bool IsParryActive => parryActiveTimer > 0.005f;
        public bool HasCounterSlashReady => counterSlashReadyTimer > 0.01f || _empoweredCounter;
        public float HeavyChargeProgress => _isChargingAttack ? Mathf.Clamp01((_attackHoldDuration - 0.14f) / 0.46f) : 0f;
        public float StyleScore { get; private set; }
        private static readonly string[] StyleRankNames = { "D", "C", "B", "A", "S", "SS", "SSS" };
        public int StyleRankIndex => StyleScore >= 92f ? 6 : StyleScore >= 72f ? 5 : StyleScore >= 52f ? 4 : StyleScore >= 36f ? 3 : StyleScore >= 22f ? 2 : StyleScore >= 10f ? 1 : 0;
        public string StyleRankLabel => StyleRankNames[StyleRankIndex];
        public float StyleDamageMultiplier => StyleRankIndex switch { 6 => 1.30f, 5 => 1.20f, 4 => 1.12f, _ => 1.0f };

        [Header("Developer Mode (F1 Panel / F2 Flight / F3 NoClip / F4 GodMode)")]
        public bool devModeEnabled = false;
        public bool isDevFlying = false;
        public bool devNoClip = false;
        public bool devGodMode = false;
        public bool devOneHitKill = false;
        public int devFlightSpeedIndex = 1; // 0: 18m/s, 1: 52m/s, 2: 150m/s, 3: 450m/s (52.7km2 mega-continent supersonic!)
        public static readonly float[] DevFlightSpeeds = { 18f, 52f, 150f, 450f };
        public static readonly string[] DevFlightSpeedNames = { "巡航 18m/s", "疾飞 52m/s", "音速 150m/s", "超音速 450m/s" };
        public float CurrentDevFlightSpeed => DevFlightSpeeds[Mathf.Clamp(devFlightSpeedIndex, 0, DevFlightSpeeds.Length - 1)];
        public string CurrentDevFlightSpeedName => DevFlightSpeedNames[Mathf.Clamp(devFlightSpeedIndex, 0, DevFlightSpeedNames.Length - 1)];
        public bool isDowned = false;
        public float downedTimer = 30f;
        public float reviveProgress = 0f;
        public float combatExitTimer = 0f;
        public bool isBossMode = false;
        public float bossModeLeft = 0f;
        public bool bossInviteActive = false;
        public string bossInviteName = "巨树原生妖王 · 苍牙";
        public float bossInviteExpire = 0f;
        public int comboStep = 0;
        public bool isWardrobePreview = false;

        public float Hunger => Save != null ? Save.hunger : 100f;
        public bool IsWellFed => Hunger >= 70f;
        public bool IsHungry => Hunger < 25f;
        public CookingPotStation NearbyCookingPot { get; private set; }

        private float _wardrobeYaw = 22f;

        public AAAEnemyAgent LockedTarget { get; private set; }
        public string NearbyInteractLabel { get; private set; } = "";
        public bool IsGrounded => _cc != null && _cc.isGrounded;
        public float VerticalVelocity => _vy;
        public bool IsDodging => _dodgeTimer > 0.01f;
        public float HorizontalSpeed => _cc != null ? new Vector2(_cc.velocity.x, _cc.velocity.z).magnitude : 0f;

        private CharacterController _cc;
        private Camera _cam;
        private ProceduralAnimeRigDriver _rig;
        public BOTWArcherySystem Archery { get; private set; }

        // Action camera state
        private float _camYaw = 180f; // Facing North toward the monumental Gate of All Beings!
        private float _camPitch = 16f;
        private float _camDist = 7.2f;
        private float _smoothCamDist = 7.2f;
        private float _shakeAmp = 0f;
        private float _targetFov = 58f;
        private float _updraftBoostTimer = 0f;

        // Physics & Action timers
        private float _vy = 0f;
        private float _attackLockTimer = 0f;
        private float _comboResetTimer = 0f;
        // WebGL：Pointer Lock 被浏览器 ESC 夺走后的提示节流 / 上一帧锁定状态
        private bool _webglWasCursorLocked = false;
        private float _webglCursorHintCd = 0f;
        private float _dodgeTimer = 0f;
        private float _dodgeCooldown = 0f;
        private Vector3 _dodgeDir;
        private float _hitStopTimer = 0f;
        private float _bulletTimeTimer = 0f;
        private float _domainTickTimer = 0f;
        private float _bossInviteCountdown = 55f;
        private float _saveTimer = 0f;
        private float _swimRippleTimer = 0f;
        private float _swimStrokeTimer = 0f;
        private float _waterExitGrace = 0f;
        private Vector3 _climbNormal = Vector3.back;
        private float _climbCooldown = 0f;
        private float _climbLeapTimer = 0f;
        private float _mantleTimer = 0f;
        private Vector3 _mantleStart, _mantleEnd;
        private Vector3 _devFlyVelocity;
        private float _lastSpaceTapTime = -10f;
        private readonly RaycastHit[] _climbHits = new RaycastHit[12];
        private readonly RaycastHit[] _camHits = new RaycastHit[12];
        private float _actualCamDist = 7.2f;
        private float _boundaryToastCd = 0f;
        public const float WorldHalfLimit = GameCatalog.WorldHalfSize - 60f;
        private const float SkyCeilingY = 528f;
        private BiomeId _lastAnnouncedBiome = BiomeId.GatePlaza;
        private bool _empoweredCounter = false;
        private float _lastPerfectDodgeAt = -99f;
        private GameObject _lockReticleGo;
        private Material _lockReticleMat;
        private float _interactScanTimer = 0f;
        private float _footstepTimer = 0f;
        private bool _wasGroundedPrev = true;
        private float _prevAirVy = 0f;
        private GameObject _activeDomainObj;
        private float _enterTransitionT = 0f;
        private Vector3 _enterCamStartPos;
        private Quaternion _enterCamStartRot;
        private float _fovKick = 0f;
        private bool _isChargingAttack = false;
        private float _attackHoldDuration = 0f;
        private bool _chargeReadyVfxSpawned = false;
        private bool _plungeActive = false;
        private float _finisherInvulnTimer = 0f;
        private float _styleDecayDelay = 0f;

        public bool IsTouchControlActive => PerformanceQualityDirector.Instance != null
            ? PerformanceQualityDirector.Instance.IsMobileTouchModeActive
            : Application.isMobilePlatform;

        private void Awake()
        {
            Instance = this;
            _cc = GetComponent<CharacterController>();
            _cam = Camera.main;
            _rig = GetComponent<ProceduralAnimeRigDriver>();
            Save = GameCatalog.LoadSave();
            RecalcStats(true);
        }

        private void Start()
        {
            SanitizeWaterSurfaceColliders();
            Archery = GetComponent<BOTWArcherySystem>() ?? gameObject.AddComponent<BOTWArcherySystem>();
            BOTWChemistryEngine.EnsureInstance();
            // Canon lock: Protagonist is strictly Human in 《众生之门》.
            if (Save != null && Save.race != RaceId.Human)
            {
                Save.race = RaceId.Human;
                RecalcStats(false);
            }
            Vector3 spawn = AAAEnemyAgent.SnapToTerrain(Save.lastPosition);
            _cc.enabled = false;
            transform.position = spawn + Vector3.up * 0.25f;
            _cc.enabled = true;

            SyncLandmarks();
            _lastAnnouncedBiome = GameCatalog.GetBiome(transform.position);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private static void SanitizeWaterSurfaceColliders()
        {
            string[] waterSheetNames = { "Lanxi_Realistic_Lake", "MirrorSea_Realistic_Water", "CelestialSea_Realistic_Water" };
            for (int i = 0; i < waterSheetNames.Length; i++)
            {
                var waterGo = GameObject.Find(waterSheetNames[i]);
                if (waterGo == null) continue;
                var cols = waterGo.GetComponents<Collider>();
                if (cols == null) continue;
                for (int c = 0; c < cols.Length; c++)
                {
                    if (cols[c] != null) Destroy(cols[c]);
                }
            }
        }

        public static bool ShouldEnterSwimming(float posY, float groundY)
        {
            return groundY < GameCatalog.WaterLevel - 0.85f && posY <= GameCatalog.WaterLevel - 0.80f;
        }

        public static bool ShouldExitSwimming(float posY, float groundY, bool isGrounded)
        {
            return groundY >= GameCatalog.WaterLevel - 0.68f || (isGrounded && posY >= GameCatalog.WaterLevel - 0.70f);
        }

        public void EnterWorldFromTitle()
        {
            if (_cam != null)
            {
                _enterCamStartPos = _cam.transform.position;
                _enterCamStartRot = _cam.transform.rotation;
                _enterTransitionT = 1.0f;
            }
            hasEnteredWorld = true;
            SetCursorLocked(!IsTouchControlActive);
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.TriggerArrivalBanner("众 生 之 门", "二百六十二平方公里十七境域 · 灵质开放世界已启程");
            AAACanvasHUD.Instance?.PushNotification(IsTouchControlActive
                ? "◈ 欢迎踏入《众生之门》！左摇杆移动推满疾跑 · 右滑屏旋转视角 · 右手弧形键释放战技与领域！"
                : "◈ 欢迎踏入《众生之门》！按 [ESC] 打开系统设置 · [M] 十六区域大地图 · [B] 旷野背包 · [F1] 开发者模式！");
        }

        public void ReturnToTitleScreen()
        {
            SaveNow();
            hasEnteredWorld = false;
            isDevFlying = false;
            isWardrobePreview = false;
            SetCursorLocked(false);
            AAACanvasHUD.Instance?.ShowTitleScreenOverlay();
        }

        public void UnstuckToNearestWaypoint()
        {
            SpiritWaypoint best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < SpiritWaypoint.All.Count; i++)
            {
                var wp = SpiritWaypoint.All[i];
                if (wp == null) continue;
                float d = Vector3.Distance(transform.position, wp.transform.position);
                if (d < bestD) { bestD = d; best = wp; }
            }
            if (best != null)
            {
                FastTravel(best);
            }
            else
            {
                Vector3 safePos = AAAEnemyAgent.SnapToTerrain(new Vector3(0f, 12f, 16f));
                _cc.enabled = false;
                transform.position = safePos + Vector3.up * 0.5f;
                _cc.enabled = true;
                AAACanvasHUD.Instance?.PushNotification("◈ 已安全脱离卡死并返回众生城门广场！");
            }
        }

        public void SetCursorLocked(bool locked)
        {
            // WebGL：iframe 缺少 allow="pointer-lock" 时浏览器不允许锁定鼠标，此时保留自由光标，
            // 由「按住右键拖拽转视角 + 左键直接出刀」的降级方案接管（见 Update 中的 pointerLockUnavailable 分支）。
            bool effectiveLock = locked && !IsTouchControlActive && WebGLPlatform.PointerLockSupported;
            Cursor.lockState = effectiveLock ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !effectiveLock;
        }

        public void TriggerTouchAttack()
        {
            if (!hasEnteredWorld) return;
            if (isDowned) { TrySelfReviveWithSpiritOrStones(); return; }
            if (TryExecuteFinisher()) return;
            if ((isGliding || (!IsGrounded && GetHeightAboveGround() > 1.8f)) && !isSwimming && !isClimbing && !isDevFlying)
            {
                PerformAerialPlunge();
                return;
            }
            if (_attackLockTimer > 0.04f || isGliding || isSwimming || isClimbing || isDevFlying) return;
            PerformLightComboAttack();
        }

        public void TriggerTouchHeavyAttack()
        {
            if (!hasEnteredWorld || isDowned) return;
            if (TryExecuteFinisher()) return;
            TriggerHeavyChargeAttack(1.0f);
        }

        public void TriggerTouchParry()
        {
            if (!hasEnteredWorld || isDowned) return;
            TriggerParry();
        }

        public void TriggerTouchDodge()
        {
            if (!hasEnteredWorld || isDowned || isDevFlying) return;
            if (isClimbing)
            {
                isClimbing = false;
                _climbCooldown = 0.48f;
                _vy = -1.2f;
                _cc.Move(_climbNormal * 0.35f);
                return;
            }
            if (_dodgeCooldown <= 0f && stamina >= (staminaBuffLeft > 0f ? 9f : 18f) && !isSwimming)
            {
                PerformDodgeDash();
            }
        }

        public void TriggerTouchLockOn()
        {
            if (!hasEnteredWorld || isDowned) return;
            ToggleLockOn();
        }

        public void RecalcStats(bool refill)
        {
            maxHp = GameCatalog.GetDerivedMaxHp(Save);
            maxStamina = GameCatalog.GetDerivedMaxStamina(Save);
            maxSpiritEnergy = GameCatalog.GetDerivedMaxSpirit(Save);
            if (refill)
            {
                hp = maxHp; displayHp = maxHp;
                stamina = maxStamina;
                spiritEnergy = maxSpiritEnergy;
            }
            else
            {
                hp = Mathf.Min(hp, maxHp);
                stamina = Mathf.Min(stamina, maxStamina);
                spiritEnergy = Mathf.Min(spiritEnergy, maxSpiritEnergy);
            }
        }

        // =================== BOTW DIET, COOKING, BAG & TOWN ECONOMY ===================
        public bool EatItem(ItemId id)
        {
            if (isDowned || Save == null) return false;
            if (GameCatalog.GetBagCount(Save, id) <= 0) return false;
            var def = GameCatalog.GetItemDef(id);
            if (def.category == BagCategory.Material)
            {
                AAACanvasHUD.Instance?.PushNotification($"【{def.name}】是矿石素材，不可食用，可在城内药房出售换取高额金币！");
                return false;
            }

            GameCatalog.AddBagItem(Save, id, -1);
            if (def.healHp > 0) hp = Mathf.Min(maxHp, hp + def.healHp);
            if (def.restoreHunger > 0f) Save.hunger = Mathf.Clamp(Save.hunger + def.restoreHunger, 0f, 100f);
            if (def.restoreStamina > 0f) stamina = Mathf.Min(maxStamina, stamina + def.restoreStamina);

            string buffNote = "";
            if (def.buffDuration > 0f && def.buffType != FoodBuffType.None)
            {
                switch (def.buffType)
                {
                    case FoodBuffType.AttackUp:
                        atkBuffLeft = Mathf.Max(atkBuffLeft, def.buffDuration);
                        buffNote = $" · ⚔ 强攻+35% ({def.buffDuration:F0}s)";
                        break;
                    case FoodBuffType.DefenseUp:
                        defBuffLeft = Mathf.Max(defBuffLeft, def.buffDuration);
                        buffNote = $" · 🛡 铁壁-30%伤 ({def.buffDuration:F0}s)";
                        break;
                    case FoodBuffType.SpeedUp:
                        speedBuffLeft = Mathf.Max(speedBuffLeft, def.buffDuration);
                        buffNote = $" · ⚡ 疾行+28% ({def.buffDuration:F0}s)";
                        break;
                    case FoodBuffType.StaminaUp:
                        staminaBuffLeft = Mathf.Max(staminaBuffLeft, def.buffDuration);
                        buffNote = $" · 💚 耐力减半 ({def.buffDuration:F0}s)";
                        break;
                }
            }

            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.3f, 4.2f, def.tint * 1.55f, 0.38f);
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"🍽 享用【{def.name}】：+{def.healHp}生命 / +{def.restoreHunger:F0}饱食{buffNote}");
            SaveNow();
            return true;
        }

        public void QuickEatBestFood()
        {
            if (isDowned || Save == null) return;
            // 1. Prefer best cooked BOTW dish in backpack!
            ItemId bestDish = ItemId.Apple;
            bool foundDish = false;
            float bestScore = -1f;
            bool needHp = hp < maxHp * 0.86f;
            for (int i = 0; i < Save.bagItems.Count; i++)
            {
                var st = Save.bagItems[i];
                if (st.count <= 0) continue;
                var def = GameCatalog.GetItemDef((ItemId)st.itemId);
                if (def.category != BagCategory.Food) continue;
                float score = needHp ? def.healHp : (def.restoreHunger + (def.buffDuration > 0f ? 20f : 0f));
                if (score > bestScore) { bestScore = score; bestDish = def.id; foundDish = true; }
            }
            if (foundDish) { EatItem(bestDish); return; }

            // 2. Fallback to HP Potion when injured
            if (Save.hpPotions > 0 && hp < maxHp * 0.98f) { UseHealthPotion(); return; }

            // 3. Fallback to raw wild ingredient (Apple / WildBerry / Honey / etc.)
            for (int i = 0; i < Save.bagItems.Count; i++)
            {
                var st = Save.bagItems[i];
                if (st.count <= 0) continue;
                var def = GameCatalog.GetItemDef((ItemId)st.itemId);
                if (def.category == BagCategory.Ingredient)
                {
                    EatItem(def.id);
                    return;
                }
            }

            AAACanvasHUD.Instance?.PushNotification("背包里没有料理或食材了！去树上摘红苹果、草地采蘑菇，并在篝火烹饪锅烹制料理吧！");
        }

        public (ItemId dish, int portions)? CookAtPot(List<ItemId> ingredients, CookingPotStation pot)
        {
            if (Save == null || ingredients == null || ingredients.Count == 0 || ingredients.Count > 5) return null;

            var needed = new Dictionary<ItemId, int>();
            for (int i = 0; i < ingredients.Count; i++)
            {
                ItemId it = ingredients[i];
                needed[it] = needed.TryGetValue(it, out int cur) ? cur + 1 : 1;
            }
            foreach (var kv in needed)
            {
                if (GameCatalog.GetBagCount(Save, kv.Key) < kv.Value)
                {
                    AAACanvasHUD.Instance?.PushNotification($"食材【{GameCatalog.GetItemDef(kv.Key).name}】数量不足！");
                    return null;
                }
            }

            foreach (var kv in needed) GameCatalog.AddBagItem(Save, kv.Key, -kv.Value);
            var result = GameCatalog.EvaluateCooking(ingredients);
            GameCatalog.AddBagItem(Save, result.dish, result.portions);
            Save.cookedTotal += result.portions;

            var dDef = GameCatalog.GetItemDef(result.dish);
            pot?.PlayCookSuccessVfx();
            AAACanvasHUD.Instance?.PushNotification($"🍳 篝火烹饪大成功！出锅【{dDef.name} x{result.portions}】（按 B 打开背包或 H 快捷享用）");
            SaveNow();
            return result;
        }

        public bool SellBagItem(ItemId id, int count = 1)
        {
            if (Save == null || count <= 0) return false;
            int owned = GameCatalog.GetBagCount(Save, id);
            if (owned < count) return false;
            var def = GameCatalog.GetItemDef(id);
            GameCatalog.AddBagItem(Save, id, -count);
            int gain = def.sellGold * count;
            Save.gold += gain;
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"💰 出售【{def.name} x{count}】，获得 +{gain} 金币！");
            SaveNow();
            return true;
        }

        public bool BuildPortableCampfirePot()
        {
            if (isDowned || isSwimming || isClimbing || Save == null)
            {
                AAACanvasHUD.Instance?.PushNotification("需在平地上才能使用木柴生火搭锅！");
                return false;
            }
            if (GameCatalog.GetBagCount(Save, ItemId.Firewood) < 3)
            {
                AAACanvasHUD.Instance?.PushNotification("原木柴薪不足 3 根！挥剑/挥斧砍倒任意 1 棵野外树木即可获得 3 根木柴！");
                return false;
            }
            GameCatalog.AddBagItem(Save, ItemId.Firewood, -3);

            Vector3 spawnPos = AAAEnemyAgent.SnapToTerrain(transform.position + transform.forward * 2.4f);
            var potGo = new GameObject("Portable_Campfire_CookingPot");
            potGo.transform.position = spawnPos;

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var woodMat = new Material(lit) { color = new Color(0.38f, 0.24f, 0.14f) };
            var ironMat = new Material(lit) { color = new Color(0.12f, 0.13f, 0.15f) };
            var emberMat = new Material(lit) { color = new Color(0.95f, 0.34f, 0.08f) };
            emberMat.EnableKeyword("_EMISSION"); emberMat.SetColor("_EmissionColor", new Color(1.6f, 0.45f, 0.06f));

            // Glowing ember base + 3 crossed logs
            var ember = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ember.GetComponent<Collider>());
            ember.transform.SetParent(potGo.transform, false);
            ember.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            ember.transform.localScale = new Vector3(0.85f, 0.08f, 0.85f);
            ember.GetComponent<Renderer>().material = emberMat;

            for (int i = 0; i < 3; i++)
            {
                float ang = i * (Mathf.PI * 2f / 3f);
                var leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(leg.GetComponent<Collider>());
                leg.transform.SetParent(potGo.transform, false);
                Vector3 foot = new Vector3(Mathf.Cos(ang) * 0.85f, 0f, Mathf.Sin(ang) * 0.85f);
                Vector3 apex = new Vector3(0f, 1.95f, 0f);
                Vector3 dir = apex - foot;
                leg.transform.localPosition = foot + dir * 0.54f;
                leg.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
                leg.transform.localScale = new Vector3(0.08f, dir.magnitude * 0.55f, 0.08f);
                leg.GetComponent<Renderer>().material = woodMat;
            }

            var potBody = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(potBody.GetComponent<Collider>());
            potBody.transform.SetParent(potGo.transform, false);
            potBody.transform.localPosition = new Vector3(0f, 0.82f, 0f);
            potBody.transform.localScale = new Vector3(0.76f, 0.54f, 0.76f);
            potBody.GetComponent<Renderer>().material = ironMat;

            var lGo = new GameObject("PortableFireLight");
            lGo.transform.SetParent(potGo.transform, false);
            lGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            var pt = lGo.AddComponent<Light>();
            pt.type = LightType.Point; pt.color = new Color(1.0f, 0.58f, 0.20f); pt.range = 11f; pt.intensity = 2.4f; pt.shadows = LightShadows.None;

            var bc = potGo.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.7f, 0f); bc.size = new Vector3(1.4f, 1.4f, 1.4f);

            var station = potGo.AddComponent<CookingPotStation>();
            station.stationName = "行者便携篝火烹饪锅";

            CombatVFXSystem.Instance?.SpawnShockwaveRing(spawnPos + Vector3.up * 0.3f, 4.5f, new Color(2.2f, 1.1f, 0.25f), 0.45f);
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification("🔥 消耗 3 根木柴成功生火搭锅！靠近按 [F] 即可现场烹饪增益料理！");
            SaveNow();
            return true;
        }

        public void UseHealthPotion()
        {
            if (isDowned) return;
            if (Save.hpPotions <= 0)
            {
                AAACanvasHUD.Instance?.PushNotification("生命药水不足！回城内【炼金药房 · 苏婉】处可用金币购买！");
                return;
            }
            if (hp >= maxHp * 0.99f)
            {
                AAACanvasHUD.Instance?.PushNotification("生命值已满，无需饮用药水。");
                return;
            }
            Save.hpPotions--;
            float heal = maxHp * 0.45f;
            hp = Mathf.Min(maxHp, hp + heal);
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.2f, 4.5f, new Color(0.25f, 2.2f, 0.75f), 0.4f);
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"🧪 饮用生命药水，恢复 +{Mathf.RoundToInt(heal)} HP（剩余 {Save.hpPotions} 瓶）");
            SaveNow();
        }

        public void UseAttackTonic()
        {
            if (isDowned) return;
            if (Save.atkTonics <= 0)
            {
                AAACanvasHUD.Instance?.PushNotification("狂暴磨刀石不足！回城内【炼金药房】处可用金币购买！");
                return;
            }
            Save.atkTonics--;
            atkBuffLeft = 30f;
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.2f, 5.2f, new Color(2.4f, 0.75f, 0.22f), 0.45f);
            AAAAudioEngine.Instance?.PlaySkill();
            AAACanvasHUD.Instance?.PushNotification($"🔥 使用狂暴磨刀石！30 秒内全伤害提升 +35%（剩余 {Save.atkTonics} 个）");
            SaveNow();
        }

        public bool BuyOrEquipWeapon(int weaponId)
        {
            weaponId = Mathf.Clamp(weaponId, 0, GameCatalog.WeaponNames.Length - 1);
            var def = GameCatalog.GetWeaponDef(weaponId);
            bool owned = Save.ownedWeapons.Contains(weaponId);
            if (!owned)
            {
                if (Save.gold < def.priceGold)
                {
                    AAACanvasHUD.Instance?.PushNotification($"金币不足！购买【{def.name}】需要 {def.priceGold} 金币（当前 {Save.gold} 金币）。");
                    return false;
                }
                Save.gold -= def.priceGold;
                Save.ownedWeapons.Add(weaponId);
                AAACanvasHUD.Instance?.PushNotification($"⚔ 购入神兵【{def.name}】（攻击 +{def.atkBonus} / 暴击 +{Mathf.RoundToInt(def.critBonus * 100)}%），已自动装备！");
            }
            else
            {
                AAACanvasHUD.Instance?.PushNotification($"已切换装备武器：【{def.name}】+{Save.weaponUpgradeLevel}");
            }
            HeroWardrobeManager.Instance?.ApplyHumanLoadout(Save.outfitId, weaponId, true);
            SaveNow();
            return true;
        }

        public bool BuyOrEquipOutfit(int outfitId)
        {
            outfitId = Mathf.Clamp(outfitId, 0, GameCatalog.Outfits.Length - 1);
            var def = GameCatalog.Outfits[outfitId];
            bool owned = Save.ownedOutfits.Contains(outfitId);
            if (!owned)
            {
                if (Save.gold < def.priceGold)
                {
                    AAACanvasHUD.Instance?.PushNotification($"金币不足！购买【{def.name}】需要 {def.priceGold} 金币（当前 {Save.gold} 金币）。");
                    return false;
                }
                Save.gold -= def.priceGold;
                Save.ownedOutfits.Add(outfitId);
                AAACanvasHUD.Instance?.PushNotification($"🛡 购入护甲【{def.name}】（生命 +{def.hpBonus} / 减伤 {Mathf.RoundToInt(def.defPercent * 100)}%），已穿戴！");
            }
            else
            {
                AAACanvasHUD.Instance?.PushNotification($"已更换穿戴护甲：【{def.name}】");
            }
            HeroWardrobeManager.Instance?.ApplyHumanLoadout(outfitId, Save.weaponId, true);
            RecalcStats(false);
            hp = Mathf.Min(maxHp, hp + 40f);
            SaveNow();
            return true;
        }

        public bool ForgeUpgradeWeapon()
        {
            if (Save.weaponUpgradeLevel >= 10)
            {
                AAACanvasHUD.Instance?.PushNotification("武器锻造已达满级 +10！");
                return false;
            }
            int costG = GameCatalog.GetForgeCostGold(Save.weaponUpgradeLevel);
            int costOre = GameCatalog.GetForgeCostOre(Save.weaponUpgradeLevel);
            if (Save.gold < costG || Save.ironOre < costOre)
            {
                AAACanvasHUD.Instance?.PushNotification($"强化 +{Save.weaponUpgradeLevel + 1} 需要 {costG} 金币 与 {costOre} 精铁矿（当前 {Save.gold} 金币 / {Save.ironOre} 矿）！");
                return false;
            }
            Save.gold -= costG;
            Save.ironOre -= costOre;
            Save.weaponUpgradeLevel++;
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.4f, 6.5f, new Color(2.4f, 1.55f, 0.25f), 0.55f);
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"🔨 锻造成功！武器强化至 +{Save.weaponUpgradeLevel}（总攻击加成 +{GameCatalog.GetTotalAttackBonus(Save)}）！");
            SaveNow();
            return true;
        }

        public bool BuyHpPotion()
        {
            const int price = 45;
            if (Save.gold < price) { AAACanvasHUD.Instance?.PushNotification($"金币不足！生命药水售价 {price} 金币。"); return false; }
            Save.gold -= price;
            Save.hpPotions++;
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"🧪 购入生命药水 x1（当前 {Save.hpPotions} 瓶，战斗中按 H 快捷饮用）");
            SaveNow();
            return true;
        }

        public bool BuyAtkTonic()
        {
            const int price = 75;
            if (Save.gold < price) { AAACanvasHUD.Instance?.PushNotification($"金币不足！狂暴磨刀石售价 {price} 金币。"); return false; }
            Save.gold -= price;
            Save.atkTonics++;
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"🔥 购入狂暴磨刀石 x1（当前 {Save.atkTonics} 个，按 V 获得30秒+35%攻击）");
            SaveNow();
            return true;
        }

        public bool BuyIronOre()
        {
            const int price = 60;
            if (Save.gold < price) { AAACanvasHUD.Instance?.PushNotification($"金币不足！精铁矿售价 {price} 金币。"); return false; }
            Save.gold -= price;
            Save.ironOre++;
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"⛏ 购入精铁矿 x1（当前 {Save.ironOre} 块，可用于铁匠铺强化武器）");
            SaveNow();
            return true;
        }

        public int SellAllMaterials()
        {
            int amber = GameCatalog.GetBagCount(Save, ItemId.AncientAmber);
            int earned = Save.wolfFangs * 25 + Save.monsterPelts * 35 + amber * 55;
            if (earned <= 0)
            {
                AAACanvasHUD.Instance?.PushNotification("背包中没有可出售的狼牙、兽皮或古琥珀（出城狩猎或开采矿脉即可获得）！");
                return 0;
            }
            int f = Save.wolfFangs, p = Save.monsterPelts;
            Save.wolfFangs = 0;
            Save.monsterPelts = 0;
            if (amber > 0) GameCatalog.AddBagItem(Save, ItemId.AncientAmber, -amber);
            Save.gold += earned;
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"💰 出售战利品（狼牙x{f} · 兽皮x{p} · 古琥珀x{amber}），共获得 +{earned} 金币！");
            SaveNow();
            return earned;
        }

        public bool ClaimGuildQuest(int qIndex)
        {
            var st = GameCatalog.GetQuestStatus(Save, qIndex);
            var q = GameCatalog.GuildQuests[Mathf.Clamp(qIndex, 0, GameCatalog.GuildQuests.Length - 1)];
            if (st.claimed || !st.ready) return false;
            Save.claimedQuests.Add(q.id);
            Save.gold += q.rewardGold;
            GrantXp(q.rewardXp);
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.4f, 8f, new Color(2.4f, 2.0f, 0.35f), 0.6f);
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"🏆 交付悬赏【{q.title}】成功！获得 +{q.rewardGold} 金币 / +{q.rewardXp} 经验！");
            SaveNow();
            return true;
        }

        public void RestAtInn(bool toggleDayNight)
        {
            const int cost = 15;
            if (Save.gold >= cost) Save.gold -= cost;
            hp = maxHp;
            displayHp = maxHp;
            stamina = maxStamina;
            spiritEnergy = maxSpiritEnergy;
            Save.hunger = 100f;
            domainCharge = Mathf.Min(100f, domainCharge + 40f);
            if (toggleDayNight) DynamicAtmosphereSystem.Instance?.ToggleDayNight();
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.2f, 7f, new Color(0.35f, 2.2f, 1.35f), 0.55f);
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification("🛏 在众生旅馆饱餐休整完毕！生命、灵力、饱食度与耐力已全部回满！");
            SaveNow();
        }

        public void GrantXp(float xpGain)
        {
            Save.xp += xpGain;
            float need = 100f * Mathf.Pow(1.25f, Save.level - 1);
            while (Save.xp >= need)
            {
                Save.xp -= need;
                Save.level++;
                Save.freeAttrPoints += 3;
                RecalcStats(true);
                need = 100f * Mathf.Pow(1.25f, Save.level - 1);
                CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 12f, new Color(2.4f, 2.0f, 0.35f), 0.7f);
                AAAAudioEngine.Instance?.PlayLevelUp();
                AAACanvasHUD.Instance?.PushNotification($"✦ 等级提升至 Lv.{Save.level}！获赠 +3 灵质属性点（按属性面板自由分配）！");
            }
        }

        public void SwitchElement(ElementClassId next)
        {
            if (Save == null) return;
            if (Save.elementClass == next)
            {
                // 御灵系特色：在官方五行（金/木/冰/火/土）之间无缝流转！
                if (next == ElementClassId.Yuling)
                {
                    Save.yulingElement = (YulingSubElement)(((int)Save.yulingElement + 1) % 5);
                    Color yc = GameCatalog.GetClassColor(ElementClassId.Yuling, Save.yulingElement);
                    CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 4.2f, yc, 0.32f);
                    AAAAudioEngine.Instance?.PlaySkill();
                    string tip = IsTouchControlActive ? "再点【御灵】切五行" : "再按 2 可继续切换金/木/冰/火/土";
                    AAACanvasHUD.Instance?.PushNotification($"御灵系·五行流转：【{GameCatalog.GetYulingSubName(Save.yulingElement)}】（{tip}）");
                    SaveNow();
                }
                return;
            }
            Save.elementClass = next;
            var def = GameCatalog.GetSystemDef(next);
            skillEMaxCooldown = def.skillECooldown;
            skillECooldown = Mathf.Min(skillECooldown, skillEMaxCooldown);
            Color col = GameCatalog.GetClassColor(next, Save.yulingElement);
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 4.8f, col, 0.36f);
            AAAAudioEngine.Instance?.PlaySkill();
            string yTip = IsTouchControlActive ? "再点【御灵】切五行" : "再按2切五行";
            string extra = next == ElementClassId.Yuling ? $"（当前：{GameCatalog.GetYulingSubName(Save.yulingElement)}，{yTip}）" : $" · {def.branchTag}";
            AAACanvasHUD.Instance?.PushNotification($"切换【{def.name}】{extra} | 战技:{GameCatalog.GetSkillEName(next, Save.yulingElement)}");
            SaveNow();
        }

        public void FastTravel(SpiritWaypoint wp)
        {
            if (wp == null || !Save.unlockedWaypoints.Contains(wp.waypointId)) return;
            Vector3 dst = AAAEnemyAgent.SnapToTerrain(wp.transform.position + new Vector3(3.5f, 0f, 3.5f));
            _cc.enabled = false;
            transform.position = dst + Vector3.up * 0.3f;
            _cc.enabled = true;
            isDowned = false;
            isGliding = false;
            isSwimming = false;
            isClimbing = false;
            _mantleTimer = 0f;
            downedTimer = 30f;
            _lastAnnouncedBiome = GameCatalog.GetBiome(dst);
            CombatVFXSystem.Instance?.SpawnShockwaveRing(dst, 9f, new Color(0.25f, 2.0f, 1.4f), 0.6f);
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"传送抵达：【{wp.waypointName}】");
            SaveNow();
        }

        public void RecruitCompanion()
        {
            int count = 0;
            foreach (var a in AAAEnemyAgent.AllAgents) if (a.role == BotRole.Companion && !a.isDead) count++;
            if (count >= 2)
            {
                AAACanvasHUD.Instance?.PushNotification("3人人类冒险小队已满员（你 + 2名人类伙伴）！");
                return;
            }

            Vector3 pos = AAAEnemyAgent.SnapToTerrain(transform.position + transform.right * (count == 0 ? 3.0f : -3.0f));
            var wardrobe = HeroWardrobeManager.Instance;
            GameObject prefab = (wardrobe != null && wardrobe.humanPrefab != null) ? wardrobe.humanPrefab : companionPrefab;

            GameObject go = new GameObject(count == 0 ? "人类伙伴·青锋剑士" : "人类伙伴·苍岚游侠");
            go.transform.position = pos;
            if (prefab != null)
            {
                var holder = new GameObject("Hero_Visual_Root");
                holder.transform.SetParent(go.transform, false);
                var vis = Instantiate(prefab, holder.transform);
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                vis.transform.localScale = Vector3.one * 0.96f;
                var outfit = GameCatalog.Outfits[count == 0 ? 2 : 3];
                HeroWardrobeManager.ApplyHumanMaterials(vis, new Color(0.14f, 0.14f, 0.16f), new Color(0.24f, 0.32f, 0.40f), outfit.topColor, outfit.bottomColor);
                Animator mocap = HumanAvatarBuilder.SetupHumanoidMocapAnimator(holder);
                Transform rHand = HeroWardrobeManager.FindRightHandBone(vis.transform);
                if (mocap == null) rHand = ProceduralAnimeRigDriver.ApplyNaturalHeroStance(vis, true);
                if (wardrobe != null && wardrobe.weaponPrefabs != null)
                    HeroWardrobeManager.AttachWeaponStatic(rHand, wardrobe.weaponPrefabs, count == 0 ? 1 : 2);
            }
            go.AddComponent<ProceduralAnimeRigDriver>();
            var compCap = go.AddComponent<CapsuleCollider>();
            compCap.center = new Vector3(0f, 0.88f, 0f);
            compCap.radius = 0.34f;
            compCap.height = 1.72f;

            var agent = go.GetComponent<AAAEnemyAgent>() ?? go.AddComponent<AAAEnemyAgent>();
            agent.agentName = go.name;
            agent.role = BotRole.Companion;
            agent.race = RaceId.Human;
            agent.faction = "player";
            agent.level = Save.level;
            agent.maxHp = 220f + Save.level * 24f;
            agent.hp = agent.maxHp;
            agent.damage = 18f + Save.level * 3f;
            agent.moveSpeed = 7.4f;

            CombatVFXSystem.Instance?.SpawnShockwaveRing(pos, 5.5f, new Color(0.2f, 2.0f, 1.3f), 0.45f);
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification(count == 1 ? $"【{go.name}】入队！3人小队已成型！" : $"【{go.name}】入队！再按一次 G 凑齐 3 人小队！");
        }

        public void AcceptBossPossession()
        {
            if (!bossInviteActive) return;
            bossInviteActive = false;
            isBossMode = true;
            bossModeLeft = 50f;
            hp = maxHp;
            isDowned = false;
            transform.localScale = Vector3.one * 2.0f;
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 15f, new Color(2.4f, 0.3f, 0.45f), 0.7f);
            AAAAudioEngine.Instance?.PlayBossRoar();
            AddCameraShake(0.65f);
            AAACanvasHUD.Instance?.PushNotification($"👑 妖王附身成功！50秒无双爆发模式开启，结束无损回归并领 150 灵石！");
        }

        public void DeclineBossPossession() => bossInviteActive = false;

        public void ApplyWindUpdraftImpulse(float targetUpVel)
        {
            if (isDowned || isDevFlying) return;
            isSwimming = false;
            isClimbing = false;
            _mantleTimer = 0f;
            isGliding = true;
            stamina = Mathf.Min(maxStamina, stamina + 45f * Time.deltaTime);
            _vy = Mathf.Max(_vy, targetUpVel);
            _updraftBoostTimer = 0.25f;
        }

        public void AddCameraShake(float amp) => _shakeAmp = Mathf.Max(_shakeAmp, amp);

        public void TakeDamage(float raw, string src) => TakeDamage(raw, src, null, false);

        public void TakeDamage(float raw, string src, AAAEnemyAgent attacker, bool parryable)
        {
            if (parryable && IsParryActive && !isDowned)
            {
                OnParryMelee(attacker);
                return;
            }
            if (!isDowned && _dodgeTimer > 0.06f && Time.unscaledTime - _lastPerfectDodgeAt >= 0.45f)
            {
                TriggerPerfectDodge(attacker);
                return;
            }
            if (devGodMode || isDowned || _dodgeTimer > 0.06f || _finisherInvulnTimer > 0f) return;

            float defMult = (1f - GameCatalog.GetDerivedDamageReduction(Save)) * (defBuffLeft > 0f ? 0.70f : 1f) * (shenglingAwakenLeft > 0f ? 0.60f : 1f) * (IsInOwnedTerritory ? 0.50f : 1f);
            float dmg = raw * defMult * (isBossMode ? 0.5f : 1f);
            // 原著「狼族10米内共享血条」共鸣：若10米内有友方伙伴或狼族同胞分担，减免35%伤害
            if (Save != null && Save.race == RaceId.WolfYaoguai)
            {
                bool packNear = false;
                for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                {
                    var a = AAAEnemyAgent.AllAgents[i];
                    if (a != null && !a.isDead && (a.faction == "player" || a.race == RaceId.WolfYaoguai) && (a.transform.position - transform.position).sqrMagnitude <= 100f)
                    {
                        packNear = true;
                        break;
                    }
                }
                if (packNear) dmg *= 0.65f;
            }
            combatExitTimer = 120f;
            if (shield > 0f)
            {
                float abs = Mathf.Min(shield, dmg);
                shield -= abs;
                dmg -= abs;
            }
            hp = Mathf.Max(0f, hp - dmg);
            AddCameraShake(0.35f);
            AAAAudioEngine.Instance?.PlayHit(false);
            AAACanvasHUD.Instance?.FlashDamageVignette();

            if (hp <= 0f)
            {
                if (isBossMode) { EndBossMode(false); return; }
                isDowned = true;
                isGliding = false;
                isClimbing = false;
                _mantleTimer = 0f;
                downedTimer = 30f;
                reviveProgress = 0f;
                string revHint = IsTouchControlActive
                    ? $"被【{src}】击倒！30秒内无人救援将注销账号归零！点击【攻击键】或【灵力复苏】立即自救！"
                    : $"被【{src}】击倒！30秒内无人救援将触发删号重开！等待伙伴救援，或按 [F/左键] 消耗20灵石或35灵力自救！";
                AAACanvasHUD.Instance?.PushNotification(revHint);
            }
        }

        public bool TrySelfReviveWithSpiritOrStones()
        {
            if (!isDowned || Save == null) return false;
            if (Save.spiritStones >= 20)
            {
                Save.spiritStones -= 20;
                isDowned = false;
                downedTimer = 30f;
                reviveProgress = 0f;
                hp = maxHp * 0.78f;
                spiritEnergy = Mathf.Max(spiritEnergy, maxSpiritEnergy * 0.75f);
                CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 8f, new Color(0.25f, 2.2f, 1.4f), 0.5f);
                AAAAudioEngine.Instance?.PlayChime();
                AAACanvasHUD.Instance?.PushNotification("✦ 消耗 20 灵石灵丹引灵，原地满气复苏！");
                SaveNow();
                return true;
            }
            if (spiritEnergy >= 35f)
            {
                spiritEnergy = Mathf.Max(0f, spiritEnergy - 35f);
                isDowned = false;
                downedTimer = 30f;
                reviveProgress = 0f;
                hp = maxHp * 0.65f;
                CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 8f, new Color(0.28f, 2.0f, 2.3f), 0.5f);
                AAAAudioEngine.Instance?.PlayChime();
                AAACanvasHUD.Instance?.PushNotification("✦ 燃动灵质空间！消耗 35 灵力原地复苏！");
                return true;
            }
            if (_emergencyReviveCd <= 0f)
            {
                _emergencyReviveCd = 12f;
                isDowned = false;
                downedTimer = 30f;
                reviveProgress = 0f;
                hp = maxHp * 0.45f;
                spiritEnergy = maxSpiritEnergy * 0.35f;
                CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 7f, new Color(0.95f, 0.82f, 0.35f), 0.5f);
                AAAAudioEngine.Instance?.PlayChime();
                AAACanvasHUD.Instance?.PushNotification("✦ 灵质余烬回溯！强行凝聚 45% 气血原地复苏！");
                return true;
            }
            AAACanvasHUD.Instance?.PushNotification("灵石与灵力暂未回充，可点击【立即回石碑复活】或等待伙伴救援！");
            return false;
        }

        public void ForceRespawnAtWaypointNow()
        {
            if (!isDowned) return;
            RespawnAtNearestWaypoint();
        }

        public void ContributeCompanionRevive(float dt)
        {
            if (!isDowned) return;
            reviveProgress = Mathf.Min(100f, reviveProgress + dt * 42f);
            if (reviveProgress >= 100f)
            {
                isDowned = false;
                downedTimer = 30f;
                reviveProgress = 0f;
                hp = maxHp * 0.78f;
                CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 8f, new Color(0.25f, 2.2f, 1.4f), 0.55f);
                AAAAudioEngine.Instance?.PlayChime();
                AAACanvasHUD.Instance?.PushNotification("伙伴在 30 秒内成功将你拉起复活！");
            }
        }

        public void OnKilledAgent(AAAEnemyAgent bot)
        {
            if (LockedTarget == bot) LockedTarget = null;
            bool isRedBounty = bot.isRedName || bot.role == BotRole.RedHunter;
            int xpGain = bot.role == BotRole.WorldBoss ? 240 : isRedBounty ? 120 : 42 + bot.level * 12;
            int goldGain = bot.role == BotRole.WorldBoss ? 380 : isRedBounty ? 180 : 32 + bot.level * 12;
            int stones = bot.role == BotRole.WorldBoss ? 180 : isRedBounty ? 95 : 18 + bot.level * 5;
            Save.gold += goldGain;
            Save.spiritStones += stones;
            Save.kills++;
            if (isRedBounty)
                AAACanvasHUD.Instance?.PushNotification("◈ 击杀红名通缉者 · 获悬赏金 +180");

            string lootTag = "";
            if (bot.role == BotRole.WorldBoss)
            {
                Save.bossKills++;
                Save.wolfFangs += 3; Save.monsterPelts += 2; Save.ironOre += 3;
                GameCatalog.AddBagItem(Save, ItemId.RawMeat, 3);
                lootTag = " · 掉落 狼牙x3 / 兽皮x2 / 精铁矿x3 / 新鲜兽肉x3";
            }
            else if (bot.race == RaceId.WolfYaoguai)
            {
                Save.wolfFangs++;
                GameCatalog.AddBagItem(Save, ItemId.RawMeat, 1);
                lootTag = " · 狼牙x1 / 新鲜兽肉x1";
            }
            else
            {
                Save.monsterPelts++;
                if (Random.value < 0.45f) { Save.ironOre++; lootTag = " · 兽皮x1 / 精铁矿x1"; }
                else lootTag = " · 兽皮x1";
            }

            domainCharge = Mathf.Min(100f, domainCharge + (bot.role == BotRole.WorldBoss ? 70f : 22f));
            spiritEnergy = Mathf.Min(maxSpiritEnergy, spiritEnergy + 25f);
            if (Save.systemMasteryXp == null || Save.systemMasteryXp.Length != 6) Save.systemMasteryXp = new int[6];
            Save.systemMasteryXp[(int)Save.elementClass] += (bot.role == BotRole.WorldBoss ? 45 : 18);
            GrantXp(xpGain);
            AAACanvasHUD.Instance?.PushNotification($"击败 Lv.{bot.level} {bot.agentName} (+{goldGain}金币 / +{xpGain}经验{lootTag})");
            SaveNow();
        }

        private void EndBossMode(bool survived)
        {
            isBossMode = false;
            bossModeLeft = 0f;
            transform.localScale = Vector3.one;
            int reward = survived ? 150 : 75;
            Save.spiritStones += reward;
            hp = maxHp;
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 11f, new Color(0.3f, 2.2f, 1.5f), 0.6f);
            AAACanvasHUD.Instance?.PushNotification($"【妖王试炼圆满结束】回归本体无损！获得 +{reward} 灵石！");
            SaveNow();
        }

        private void Update()
        {
            // Hit-Stop & Perfect Dodge Slow-Mo TimeScale recovery!
            if (_hitStopTimer > 0f)
            {
                _hitStopTimer -= Time.unscaledDeltaTime;
                Time.timeScale = _hitStopTimer > 0f ? 0.05f : (_bulletTimeTimer > 0f ? 0.32f : 1f);
            }
            else if (_bulletTimeTimer > 0f)
            {
                _bulletTimeTimer -= Time.unscaledDeltaTime;
                Time.timeScale = _bulletTimeTimer > 0f ? 0.32f : 1f;
            }
            else if (!(Archery != null && Archery.isAirBulletTime) && Time.timeScale < 0.99f)
            {
                Time.timeScale = Mathf.Lerp(Time.timeScale, 1f, Time.unscaledDeltaTime * 12f);
            }

            // Smooth ghost HP trail & canon 2-minute combat exit timer
            displayHp = Mathf.Lerp(displayHp, hp, Time.unscaledDeltaTime * 5f);
            if (combatExitTimer > 0f) combatExitTimer = Mathf.Max(0f, combatExitTimer - Time.deltaTime);

            // Live 3D Cinematic Title Camera orbit before player clicks Enter!
            if (!hasEnteredWorld)
            {
                UpdateCinematicTitleCamera();
                return;
            }

            float dt = Time.deltaTime;
            _boundaryToastCd = Mathf.Max(0f, _boundaryToastCd - dt);
            bool uiBlocking = AAACanvasHUD.Instance != null && AAACanvasHUD.Instance.IsAnyModalOpen;

            // Alt key temporarily releases mouse cursor to click HUD buttons (PC Mode only; Touch Mode keeps cursor free!)
            if (!IsTouchControlActive)
            {
                if (Input.GetKeyDown(KeyCode.LeftAlt) && !uiBlocking) SetCursorLocked(false);
                if (Input.GetKeyUp(KeyCode.LeftAlt) && !uiBlocking) SetCursorLocked(true);
                if (!uiBlocking && Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked && !Input.GetKey(KeyCode.LeftAlt)
                    && WebGLPlatform.PointerLockSupported
                    && (UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
                {
                    SetCursorLocked(true);
                }

                // WebGL：浏览器按 ESC 会直接抢走 Pointer Lock（Unity 收不到这次 ESC），这里给出可操作提示
                if (WebGLPlatform.IsWebGL && hasEnteredWorld)
                {
                    _webglCursorHintCd = Mathf.Max(0f, _webglCursorHintCd - dt);
                    bool nowLocked = Cursor.lockState == CursorLockMode.Locked;
                    if (_webglWasCursorLocked && !nowLocked && _webglCursorHintCd <= 0f && !uiBlocking)
                    {
                        _webglCursorHintCd = 6f;
                        AAACanvasHUD.Instance?.PushNotification("◈ 视角已解锁：点击画面重新锁定 · 再按 [ESC] 打开系统设置");
                    }
                    _webglWasCursorLocked = nowLocked;
                }
            }

            bool inOwnSpatialDomain = domainActiveLeft > 0f && activeDomainClass == ElementClassId.Kongjian && _activeDomainObj != null
                && Vector3.Distance(transform.position, _activeDomainObj.transform.position) <= 22.5f;
            float cdRate = inOwnSpatialDomain ? 2.0f : 1.0f;
            skillECooldown = devGodMode ? 0f : Mathf.Max(0f, skillECooldown - dt * cdRate);
            shenglingAwakenLeft = Mathf.Max(0f, shenglingAwakenLeft - dt);
            if (inOwnSpatialDomain) stamina = maxStamina;
            atkBuffLeft = Mathf.Max(0f, atkBuffLeft - dt);
            defBuffLeft = Mathf.Max(0f, defBuffLeft - dt);
            speedBuffLeft = Mathf.Max(0f, speedBuffLeft - dt);
            staminaBuffLeft = Mathf.Max(0f, staminaBuffLeft - dt);
            _attackLockTimer = Mathf.Max(0f, _attackLockTimer - dt);
            _comboResetTimer = Mathf.Max(0f, _comboResetTimer - dt);
            if (_comboResetTimer <= 0f) comboStep = 0;
            _dodgeCooldown = Mathf.Max(0f, _dodgeCooldown - dt);
            _dodgeTimer = Mathf.Max(0f, _dodgeTimer - dt);
            _emergencyReviveCd = Mathf.Max(0f, _emergencyReviveCd - dt);
            parryCooldown = Mathf.Max(0f, parryCooldown - dt);
            parryActiveTimer = Mathf.Max(0f, parryActiveTimer - dt);
            counterSlashReadyTimer = Mathf.Max(0f, counterSlashReadyTimer - dt);
            _finisherInvulnTimer = Mathf.Max(0f, _finisherInvulnTimer - dt);
            if (_styleDecayDelay > 0f) _styleDecayDelay -= dt;
            else if (StyleScore > 0f) StyleScore = Mathf.Max(0f, StyleScore - 9.5f * dt);

            // Global Developer Mode quick hotkeys (work anytime once entered world!)
            if (Input.GetKeyDown(KeyCode.F2)) ToggleDevFlight();
            if (Input.GetKeyDown(KeyCode.F3)) ToggleDevNoClip();
            if (Input.GetKeyDown(KeyCode.F4)) ToggleDevGodMode();
            if (Input.GetKeyDown(KeyCode.F5)) CycleDevFlightSpeed();

            if (devGodMode)
            {
                hp = maxHp;
                stamina = maxStamina;
                spiritEnergy = maxSpiritEnergy;
                domainCharge = 100f;
                if (Save != null) Save.hunger = 100f;
                isDowned = false;
            }

            bool inSafe = GameCatalog.IsInsideSafeTown(transform.position);
            if (!isDowned)
            {
                if (inSafe) hp = Mathf.Min(maxHp, hp + 32f * dt);
                float spRegen = GameCatalog.GetDerivedSpiritRegen(Save) * (inSafe ? 2.6f : 1f) * (IsWellFed ? 1.25f : 1f) * (IsInOwnedTerritory ? 4.0f : 1f);
                spiritEnergy = Mathf.Min(maxSpiritEnergy, spiritEnergy + spRegen * dt);
                if (!uiBlocking)
                {
                    if (!inSafe && !devGodMode && !isDevFlying)
                    {
                        float drainRate = (isSwimming || Input.GetKey(KeyCode.LeftShift)) ? 0.90f : (HorizontalSpeed > 0.6f ? 0.42f : 0.16f);
                        Save.hunger = Mathf.Max(0f, Save.hunger - drainRate * dt);
                    }
                    if (IsWellFed && hp < maxHp)
                    {
                        hp = Mathf.Min(maxHp, hp + 2.4f * dt);
                    }
                }
            }

            // Movement MUST run before Camera (which now runs in LateUpdate) to guarantee ZERO high-speed jitter!
            UpdateMovementAndGlide(dt, uiBlocking);
            if (!uiBlocking) HandleCombatInputs();
            UpdateDomainBossStrongholds(dt, inSafe);
            _interactScanTimer -= dt;
            if (_interactScanTimer <= 0f)
            {
                _interactScanTimer = 0.10f; // 10 Hz throttled interact scan across 8,000+ cached world positions!
                ScanNearbyInteractable();
            }

            // Regional Discovery Banner whenever crossing into a new named region!
            BiomeId curBiome = GameCatalog.GetBiome(transform.position);
            if (curBiome != _lastAnnouncedBiome)
            {
                _lastAnnouncedBiome = curBiome;
                AAACanvasHUD.Instance?.PushNotification($"◈ 抵达【{GameCatalog.GetBiomeName(curBiome)}】 · {GameCatalog.GetBiomeFeature(curBiome)}");
                AAAAudioEngine.Instance?.PlayChime();
            }

            if (isDowned)
            {
                downedTimer -= dt;
                if (downedTimer <= 0f) RespawnAtNearestWaypoint();
            }

            _saveTimer += dt;
            if (_saveTimer >= 12f) { _saveTimer = 0f; SaveNow(); }
        }

        private void UpdateCinematicTitleCamera()
        {
            if (_cam == null) return;
            // Grand sweeping cinematic crane showcase over 《众生之门》 Sanctuary Gatehouse, Lanterns, Sakura & Peaks!
            float t = Time.unscaledTime * 0.11f;
            Vector3 focus = new Vector3(-2.5f + Mathf.Sin(t * 0.7f) * 2.2f, 16.4f, -4.5f);
            Vector3 pos = focus + new Vector3(
                10.5f + Mathf.Sin(t) * 14.5f,
                5.4f + Mathf.Sin(t * 1.4f) * 1.6f,
                28.5f + Mathf.Cos(t * 0.85f) * 4.5f);
            _cam.transform.position = pos;
            _cam.transform.LookAt(focus);
            _cam.fieldOfView = 46f + Mathf.Sin(t * 0.9f) * 2.0f;
        }

        private void LateUpdate()
        {
            if (!hasEnteredWorld) return;
            bool uiBlocking = AAACanvasHUD.Instance != null && AAACanvasHUD.Instance.IsAnyModalOpen;
            UpdateCamera(Time.unscaledDeltaTime, uiBlocking);
            UpdateLockReticle();
            MobileTouchControlsUI.Instance?.ClearFrameEdges();
        }

        private void UpdateCamera(float dt, bool uiBlocking)
        {
            if (_cam == null) return;
            float safeDt = Mathf.Min(dt, 0.05f);
            var cfg = PerformanceQualityDirector.Instance != null ? PerformanceQualityDirector.Instance.Settings : null;
            float sens = cfg != null ? Mathf.Clamp(cfg.cameraSensitivity, 0.4f, 2.2f) : 1.0f;
            float ySign = (cfg != null && cfg.invertY) ? -1f : 1f;
            float baseFov = cfg != null ? Mathf.Clamp(cfg.cameraFov, 48f, 72f) : 58f;

            // Live 3D Wardrobe Close-up Turntable Camera (C key)!
            if (isWardrobePreview)
            {
                if (Input.GetMouseButton(0) && Input.mousePosition.x < Screen.width * 0.62f)
                {
                    _wardrobeYaw += Input.GetAxis("Mouse X") * 4.5f;
                }
                else
                {
                    _wardrobeYaw += safeDt * 8f; // Gentle showcase drift
                }
                Quaternion orbit = Quaternion.Euler(7f, transform.eulerAngles.y + 180f + _wardrobeYaw, 0f);
                Vector3 heroChest = transform.position + Vector3.up * 1.05f;
                Vector3 camPos = heroChest - orbit * Vector3.forward * 3.15f;
                Vector3 rightOffset = (orbit * Vector3.right) * 0.62f;
                float wLerp = 1f - Mathf.Exp(-9f * safeDt);
                _cam.transform.position = Vector3.Lerp(_cam.transform.position, camPos + rightOffset, wLerp);
                _cam.transform.LookAt(heroChest + rightOffset);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, 44f, 1f - Mathf.Exp(-8f * safeDt));
                return;
            }

            float minPitch = isDevFlying ? -65f : -8f;
            float maxPitch = isDevFlying ? 82f : 62f;

            if (!uiBlocking && !IsTouchControlActive && (Cursor.lockState == CursorLockMode.Locked || Input.GetMouseButton(1)))
            {
                _camYaw += Input.GetAxis("Mouse X") * 2.6f * sens;
                _camPitch = Mathf.Clamp(_camPitch - Input.GetAxis("Mouse Y") * 2.1f * sens * ySign, minPitch, maxPitch);
            }
            // Seamless multi-touch right-half camera drag look (Mobile & Touch Preview!)
            if (!uiBlocking && MobileTouchControlsUI.Instance != null)
            {
                Vector2 touchLook = MobileTouchControlsUI.Instance.ConsumeLookDelta();
                if (touchLook.sqrMagnitude > 0.0001f)
                {
                    _camYaw += touchLook.x * sens;
                    _camPitch = Mathf.Clamp(_camPitch - touchLook.y * 0.82f * sens * ySign, minPitch, maxPitch);
                }
            }
            float scroll = (Archery != null && Archery.isAiming) ? 0f : Input.GetAxis("Mouse ScrollWheel");
            if (!uiBlocking && Mathf.Abs(scroll) > 0.001f)
            {
                _camDist = Mathf.Clamp(_camDist - scroll * 6f, 4.2f, isDevFlying ? 28f : 16f);
            }

            // Soft camera framing toward Locked Target!
            if (LockedTarget != null && !LockedTarget.isDead)
            {
                Vector3 toTarget = LockedTarget.transform.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 1f)
                {
                    float targetYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
                    _camYaw = Mathf.LerpAngle(_camYaw, targetYaw, 1f - Mathf.Exp(-7f * safeDt));
                }
            }

            float targetDist = (Archery != null && Archery.isAiming) ? 3.2f : (isBossMode ? _camDist + 4.5f : (isDevFlying && Input.GetKey(KeyCode.LeftShift) ? _camDist + 2.4f : _camDist));
            _smoothCamDist = Mathf.Lerp(_smoothCamDist, targetDist, 1f - Mathf.Exp(-10f * safeDt));

            Quaternion rot = Quaternion.Euler(_camPitch, _camYaw, 0f);
            Vector3 shoulderOffset = (Archery != null && Archery.isAiming) ? (rot * Vector3.right * 0.62f + Vector3.up * 0.22f) : Vector3.zero;
            Vector3 focus = transform.position + Vector3.up * (isBossMode ? 3.2f : 1.65f) + shoulderOffset;
            Vector3 backDir = -(rot * Vector3.forward);

            float wantedDist = _smoothCamDist;
            if (!(isDevFlying && devNoClip))
            {
                int hitCount = Physics.SphereCastNonAlloc(focus, 0.28f, backDir, _camHits, _smoothCamDist, ~0, QueryTriggerInteraction.Ignore);
                float bestHitDist = _smoothCamDist;
                for (int i = 0; i < hitCount; i++)
                {
                    var h = _camHits[i];
                    if (h.collider == null || h.distance <= 0.05f) continue;
                    if (ShouldIgnoreCameraObstacle(h.collider.transform)) continue;
                    if (h.distance < bestHitDist) bestHitDist = h.distance;
                }
                if (bestHitDist < _smoothCamDist)
                {
                    wantedDist = Mathf.Clamp(bestHitDist - 0.18f, 1.35f, _smoothCamDist);
                }
            }
            float distSpeed = wantedDist < _actualCamDist ? 22f : 8f;
            _actualCamDist = Mathf.Lerp(_actualCamDist, wantedDist, 1f - Mathf.Exp(-distSpeed * safeDt));
            Vector3 desired = focus + backDir * _actualCamDist;

            if (Terrain.activeTerrain != null && !(isDevFlying && devNoClip))
            {
                float g = Terrain.activeTerrain.SampleHeight(desired) + Terrain.activeTerrain.transform.position.y + 0.8f;
                desired.y = Mathf.Max(desired.y, g);
            }

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeAmp > 0.01f)
            {
                shakeOffset = Random.insideUnitSphere * _shakeAmp;
                _shakeAmp = Mathf.Lerp(_shakeAmp, 0f, 1f - Mathf.Exp(-14f * safeDt));
            }

            Vector3 finalPos = desired + shakeOffset;
            Quaternion finalRot = Quaternion.LookRotation((focus + shakeOffset * 0.35f) - finalPos);

            // Silky 1.35s cubic ease-out transition when stepping out of 《众生之门》 Cinematic Opening!
            if (_enterTransitionT > 0.001f)
            {
                _enterTransitionT = Mathf.Max(0f, _enterTransitionT - safeDt / 1.35f);
                float u = 1f - _enterTransitionT;
                float ease = 1f - Mathf.Pow(1f - u, 3f);
                _cam.transform.position = Vector3.Lerp(_enterCamStartPos, finalPos, ease);
                _cam.transform.rotation = Quaternion.Slerp(_enterCamStartRot, finalRot, ease);
            }
            else
            {
                _cam.transform.position = finalPos;
                _cam.transform.rotation = finalRot;
            }

            // Dynamic AAA FOV punch relative to player's Settings FOV!
            _fovKick = Mathf.Lerp(_fovKick, 0f, 1f - Mathf.Exp(-10f * safeDt));
            float wantFov = ((Archery != null && Archery.isAiming) ? 38f : isDevFlying ? (Input.GetKey(KeyCode.LeftShift) ? baseFov + 18f : baseFov + 10f)
                : isGliding ? baseFov + 10f : isClimbing ? baseFov + 4f : _dodgeTimer > 0f ? baseFov + 9f : (Input.GetKey(KeyCode.LeftShift) && !isDowned) ? baseFov + 6f : baseFov)
                + _fovKick;
            _targetFov = Mathf.Lerp(_targetFov, wantFov, 1f - Mathf.Exp(-8f * safeDt));
            _cam.fieldOfView = _targetFov;
        }

        private void UpdateMovementAndGlide(float dt, bool uiBlocking)
        {
            if (isDowned || uiBlocking)
            {
                _rig?.SetGlidingVisual(false, Color.white);
                return;
            }

            if (_waterExitGrace > 0f) _waterExitGrace -= dt;
            if (_climbCooldown > 0f) _climbCooldown -= dt;
            if (_climbLeapTimer > 0f) _climbLeapTimer -= dt;
            if (_updraftBoostTimer > 0f) _updraftBoostTimer -= dt;

            // Double-tap Space to toggle Flight Mode when Developer Mode is active (Minecraft Creative feel!)
            if (devModeEnabled && !isClimbing && Input.GetKeyDown(KeyCode.Space))
            {
                float now = Time.unscaledTime;
                if (now - _lastSpaceTapTime <= 0.28f)
                {
                    _lastSpaceTapTime = -10f;
                    ToggleDevFlight();
                    return;
                }
                _lastSpaceTapTime = now;
            }

            // =================== DEVELOPER 3D FREE FLIGHT MODE (F2 / Double-Space) ===================
            if (isDevFlying)
            {
                isGliding = false;
                isSwimming = false;
                isClimbing = false;
                _mantleTimer = 0f;
                _vy = 0f;
                stamina = maxStamina;

                var touchFly = MobileTouchControlsUI.Instance;
                float fh = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + (touchFly != null ? touchFly.MoveAxis.x : 0f), -1f, 1f);
                float fv = Mathf.Clamp(Input.GetAxisRaw("Vertical") + (touchFly != null ? touchFly.MoveAxis.y : 0f), -1f, 1f);
                float fUp = ((Input.GetKey(KeyCode.Space) || (touchFly != null && touchFly.FlyUpHeld)) ? 1f : 0f)
                          - ((Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.Z) || (touchFly != null && touchFly.FlyDownHeld)) ? 1f : 0f);

                Vector3 camFwd = _cam.transform.forward; camFwd.y = 0f;
                if (camFwd.sqrMagnitude > 0.001f) camFwd.Normalize(); else camFwd = transform.forward;
                Vector3 camRight = _cam.transform.right; camRight.y = 0f;
                if (camRight.sqrMagnitude > 0.001f) camRight.Normalize(); else camRight = transform.right;

                // Full 3D directional flight + dedicated Space/Ctrl vertical thrust!
                Vector3 horizWish = camFwd * fv + camRight * fh;
                if (horizWish.sqrMagnitude > 1f) horizWish.Normalize();

                float turbo = Input.GetKey(KeyCode.LeftShift) ? 2.4f : 1.0f;
                float speed = CurrentDevFlightSpeed * turbo;
                Vector3 targetVel = horizWish * speed + Vector3.up * (fUp * speed * 0.78f);
                _devFlyVelocity = Vector3.Lerp(_devFlyVelocity, targetVel, 1f - Mathf.Exp(-11f * dt));

                if (horizWish.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(horizWish), 1f - Mathf.Exp(-12f * dt));

                if (devNoClip)
                {
                    if (_cc.enabled) _cc.enabled = false;
                    transform.position += _devFlyVelocity * dt;
                }
                else
                {
                    if (!_cc.enabled) _cc.enabled = true;
                    _cc.Move(_devFlyVelocity * dt);
                }

                EnforceWorldBoundsAndVoidSafety();
                _rig?.SetGlidingVisual(true, new Color(0.28f, 0.92f, 1.0f));
                return;
            }
            if (!_cc.enabled) _cc.enabled = true;
            _devFlyVelocity = Vector3.zero;

            // =================== AUTOMATIC LEDGE MANTLE (CLIMB-TOP VAULT) ===================
            if (_mantleTimer > 0f)
            {
                _mantleTimer = Mathf.Max(0f, _mantleTimer - dt);
                float t = 1f - (_mantleTimer / 0.28f);
                Vector3 pos = Vector3.Lerp(_mantleStart, _mantleEnd, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.35f);
                _cc.enabled = false;
                transform.position = pos;
                _cc.enabled = true;
                if (_mantleTimer <= 0.001f)
                {
                    isClimbing = false;
                    _vy = -1.5f;
                    _climbCooldown = 0.35f;
                }
                return;
            }

            var touchIn = MobileTouchControlsUI.Instance;
            float h = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + (touchIn != null ? touchIn.MoveAxis.x : 0f), -1f, 1f);
            float v = Mathf.Clamp(Input.GetAxisRaw("Vertical") + (touchIn != null ? touchIn.MoveAxis.y : 0f), -1f, 1f);
            bool jumpDown = Input.GetKeyDown(KeyCode.Space) || (touchIn != null && touchIn.JumpDown);
            bool sprintHeld = Input.GetKey(KeyCode.LeftShift) || (touchIn != null && touchIn.SprintHeld);
            Vector3 fwd = _cam.transform.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 right = _cam.transform.right; right.y = 0f; right.Normalize();
            Vector3 inputDir = (fwd * v + right * h);
            if (inputDir.sqrMagnitude > 1f) inputDir.Normalize();

            bool inSpatialDom = domainActiveLeft > 0f && activeDomainClass == ElementClassId.Kongjian && _activeDomainObj != null
                && Vector3.Distance(transform.position, _activeDomainObj.transform.position) <= 22.5f;
            float speedBuffMult = (speedBuffLeft > 0f ? 1.28f : 1.0f) * (shenglingAwakenLeft > 0f ? 1.35f : 1.0f) * (inSpatialDom ? 1.35f : 1.0f) * GameCatalog.GetDerivedMoveSpeedMult(Save);
            float stamDrainMult = inSpatialDom ? 0f : (staminaBuffLeft > 0f ? 0.50f : 1.0f);
            float stamRegenMult = IsWellFed ? 1.35f : (IsHungry ? 0.55f : 1.0f);

            // =================== BOTW FREE CLIMBING SYSTEM ===================
            if (isClimbing)
            {
                _rig?.SetGlidingVisual(false, Color.white);
                ClimbInput = new Vector2(h, v);

                // Drop off with LeftControl or Right-Click
                if (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetMouseButtonDown(1))
                {
                    isClimbing = false;
                    _climbCooldown = 0.48f;
                    _vy = -1.2f;
                    _cc.Move(_climbNormal * 0.35f);
                    return;
                }

                // Re-probe along -_climbNormal so hero wraps smoothly around sloped cliffs, curved boulders, towers & vertical walls!
                Vector3 probeNormalDir = -_climbNormal.normalized;
                if (probeNormalDir.sqrMagnitude < 0.01f) probeNormalDir = transform.forward;
                Vector3 horizFace = new Vector3(probeNormalDir.x, 0f, probeNormalDir.z);
                Vector3 wallDir = horizFace.sqrMagnitude > 0.01f ? horizFace.normalized : transform.forward;

                Vector3 chestOrigin = transform.position + Vector3.up * 0.85f;
                bool hitClimb = TryFindClimbWall(chestOrigin, probeNormalDir, 1.45f, out RaycastHit wallHit, allowGentle: true);
                if (!hitClimb)
                    hitClimb = TryFindClimbWall(chestOrigin, (wallDir - Vector3.up * 0.55f).normalized, 1.45f, out wallHit, allowGentle: true);

                if (!hitClimb)
                {
                    // Check if we climbed past the top lip -> smooth auto ledge mantle!
                    if (v > 0.05f && TryStartLedgeMantle(wallDir)) return;
                    isClimbing = false;
                    _climbCooldown = 0.42f;
                    _vy = 1.2f;
                    return;
                }

                // Smoothly walk off onto gentle walkable terrain (< ~35 deg) when climbing upward!
                if (v > 0.05f && wallHit.normal.y > 0.81f)
                {
                    isClimbing = false;
                    _climbCooldown = 0.30f;
                    _vy = 0.5f;
                    _cc.Move(wallDir * 0.45f + Vector3.up * 0.25f);
                    return;
                }

                _climbNormal = Vector3.Slerp(_climbNormal, wallHit.normal, Mathf.Clamp01(dt * 12f)).normalized;
                Vector3 faceDir = new Vector3(-_climbNormal.x, 0f, -_climbNormal.z);
                if (faceDir.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(faceDir.normalized), dt * 14f);

                // Check automatic Ledge Mantle only on steep/vertical walls when climbing up near crest!
                if (v > 0.1f && Mathf.Abs(_climbNormal.y) < 0.45f && !TryFindClimbWall(transform.position + Vector3.up * 1.66f, wallDir, 0.95f, out _, allowGentle: true))
                {
                    if (TryStartLedgeMantle(wallDir)) return;
                }

                // BOTW Climb-Leap with Space or Touch Jump!
                if (jumpDown && _climbLeapTimer <= 0f)
                {
                    float leapCost = 16f * stamDrainMult;
                    if (stamina >= leapCost)
                    {
                        stamina = Mathf.Max(0f, stamina - leapCost);
                        _climbLeapTimer = 0.22f;
                        AAAAudioEngine.Instance?.PlaySlash(0);
                        CombatVFXSystem.Instance?.SpawnHitSparks(transform.position + Vector3.up * 1.0f + wallDir * 0.35f, new Color(0.85f, 0.78f, 0.62f), 8);
                    }
                }

                // True 3D surface tangent basis (works identically on 40° slopes AND 90° vertical walls!)
                Vector3 wallRight = Vector3.Cross(Vector3.up, -_climbNormal);
                if (wallRight.sqrMagnitude < 0.001f) wallRight = transform.right;
                wallRight.Normalize();
                Vector3 wallUp = Vector3.Cross(-_climbNormal, wallRight).normalized;
                if (wallUp.y < 0f) wallUp = -wallUp;

                float climbUpSpeed = (_climbLeapTimer > 0f ? 9.8f : v * 3.8f) * speedBuffMult;
                float climbSideSpeed = h * 3.1f * speedBuffMult;
                bool movingOnWall = Mathf.Abs(h) > 0.08f || Mathf.Abs(v) > 0.08f || _climbLeapTimer > 0f;

                float climbDrain = movingOnWall ? (11.2f * stamDrainMult) : (1.1f * stamDrainMult);
                stamina = Mathf.Max(0f, stamina - climbDrain * dt);

                // Exhaustion -> slip off!
                if (stamina <= 0.4f)
                {
                    isClimbing = false;
                    _climbCooldown = 0.85f;
                    _vy = -1.5f;
                    _cc.Move(_climbNormal * 0.45f);
                    AAACanvasHUD.Instance?.PushNotification("耐力耗尽滑落！吃【金蜜果香糕】可瞬间回满体力且耐力消耗减半！");
                    return;
                }

                // 3D surface adhesion along _climbNormal keeps hero 0.44m off BOTH sloped hills & vertical walls
                Vector3 desiredWallSnap = wallHit.point + _climbNormal * 0.44f;
                Vector3 snapPull = Vector3.Project(desiredWallSnap - (transform.position + Vector3.up * 0.85f), _climbNormal) * 9f;
                Vector3 climbMove = (wallUp * climbUpSpeed + wallRight * climbSideSpeed + snapPull) * dt;
                _cc.Move(climbMove);

                // Climbing downward onto flat ground dismounts cleanly!
                if (v < -0.15f && _cc.isGrounded && wallHit.normal.y > 0.65f)
                {
                    isClimbing = false;
                    _climbCooldown = 0.35f;
                    _vy = -2f;
                }
                return;
            }
            ClimbInput = Vector2.zero;

            float groundY = Terrain.activeTerrain != null
                ? Terrain.activeTerrain.SampleHeight(transform.position) + Terrain.activeTerrain.transform.position.y
                : 0f;

            // Detect seamless entry into Lanxi Lake / Mirror Sea / Celestial Sea (ignores walking on top of Wooden Pier!)
            if (!isSwimming && _waterExitGrace <= 0f && ShouldEnterSwimming(transform.position.y, groundY))
            {
                isSwimming = true;
                isGliding = false;
                isClimbing = false;
                _dodgeTimer = 0f;
                _vy = 0f;
                _rig?.SetGlidingVisual(false, Color.white);
                CombatVFXSystem.Instance?.SpawnWaterSplash(new Vector3(transform.position.x, GameCatalog.WaterLevel + 0.06f, transform.position.z), true);
                AAAAudioEngine.Instance?.PlayWaterSplash();
            }

            // =================== FULL SWIMMING SYSTEM ===================
            if (isSwimming)
            {
                bool fastSwim = sprintHeld && inputDir.sqrMagnitude > 0.05f && stamina > 5f;
                if (fastSwim) stamina = Mathf.Max(0f, stamina - 18f * stamDrainMult * dt);
                else stamina = Mathf.Min(maxStamina, stamina + 14f * stamRegenMult * dt);

                float hydroMult = (BiomeGameplayDirector.Instance != null && BiomeGameplayDirector.Instance.IsHydroResonance) ? 1.35f : 1.0f;
                float swimSpeed = (fastSwim ? 8.6f : 5.4f) * speedBuffMult * hydroMult;
                if (inputDir.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(inputDir), dt * 9f);
                }

                // Water-hop onto shore/island/pier with Space or Touch Jump!
                if (jumpDown)
                {
                    isSwimming = false;
                    _waterExitGrace = 0.42f;
                    _vy = 8.4f;
                    CombatVFXSystem.Instance?.SpawnWaterSplash(new Vector3(transform.position.x, GameCatalog.WaterLevel + 0.06f, transform.position.z), false);
                    AAAAudioEngine.Instance?.PlayWaterSplash();
                    _cc.Move((inputDir * swimSpeed + Vector3.up * _vy) * dt);
                    EnforceWorldBoundsAndVoidSafety();
                    return;
                }

                // Buoyancy keeps head & upper shoulders cleanly above realistic water surface with gentle wave bobbing!
                float targetY = GameCatalog.WaterLevel - 1.12f + Mathf.Sin(Time.time * 2.8f) * 0.05f;
                float yCorrection = (targetY - transform.position.y) * 7.5f;
                _cc.Move((inputDir * swimSpeed + Vector3.up * yCorrection) * dt);
                EnforceWorldBoundsAndVoidSafety();

                // Expanding wake ripples & water-stroke audio!
                _swimRippleTimer -= dt;
                if (_swimRippleTimer <= 0f)
                {
                    _swimRippleTimer = inputDir.sqrMagnitude > 0.05f ? (fastSwim ? 0.28f : 0.44f) : 0.95f;
                    Vector3 ripplePos = transform.position - transform.forward * 0.25f;
                    CombatVFXSystem.Instance?.SpawnWaterRipple(ripplePos, fastSwim ? 3.2f : 2.2f);
                    if (fastSwim) CombatVFXSystem.Instance?.SpawnWaterSplash(new Vector3(ripplePos.x, GameCatalog.WaterLevel + 0.05f, ripplePos.z), false);
                }
                if (inputDir.sqrMagnitude > 0.05f)
                {
                    _swimStrokeTimer -= dt;
                    if (_swimStrokeTimer <= 0f)
                    {
                        _swimStrokeTimer = fastSwim ? 0.46f : 0.72f;
                        AAAAudioEngine.Instance?.PlaySwimStroke();
                    }
                }

                // Smoothly walk out onto shallow shoreline, island beach, or pier ramp!
                float newGroundY = Terrain.activeTerrain != null
                    ? Terrain.activeTerrain.SampleHeight(transform.position) + Terrain.activeTerrain.transform.position.y
                    : 0f;
                if (ShouldExitSwimming(transform.position.y, newGroundY, _cc.isGrounded))
                {
                    isSwimming = false;
                    _vy = 0f;
                    CombatVFXSystem.Instance?.SpawnWaterRipple(transform.position, 2.0f);
                }
                return;
            }

            // Active Dash / Dodge motion!
            if (_dodgeTimer > 0f)
            {
                _cc.Move((_dodgeDir * 19.5f + Vector3.up * _vy) * dt);
                EnforceWorldBoundsAndVoidSafety();
                return;
            }

            bool sprinting = sprintHeld && inputDir.sqrMagnitude > 0.05f && stamina > 5f && _cc.isGrounded;
            if (sprinting) stamina = Mathf.Max(0f, stamina - 16f * stamDrainMult * dt);
            else if (isGliding) stamina = Mathf.Max(0f, stamina - 12f * stamDrainMult * dt);
            else stamina = Mathf.Min(maxStamina, stamina + 24f * stamRegenMult * dt);

            // Natural RPG speed tiers: LeftCtrl (or gentle stick tilt) = Walk (3.4 m/s), Run (6.8 m/s), Shift/Full Stick = Sprint (11.2 m/s)
            bool walking = Input.GetKey(KeyCode.LeftControl) && _cc.isGrounded;
            float moveSpeed = (_attackLockTimer > 0f ? 2.8f : isGliding ? 11.8f : walking ? 3.4f : sprinting ? 11.2f : 6.8f) * (isBossMode ? 1.2f : 1f) * speedBuffMult;

            if (inputDir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(inputDir), dt * 13f);
            }

            if (_cc.isGrounded && _updraftBoostTimer <= 0f)
            {
                if (_plungeActive)
                {
                    _plungeActive = false;
                    OnAerialPlungeLand();
                }
                else if (!_wasGroundedPrev && _prevAirVy < -7.2f)
                {
                    AAAAudioEngine.Instance?.PlayLand();
                    CombatVFXSystem.Instance?.SpawnFootstepDust(transform.position, GetSurfaceDustColor(transform.position, groundY));
                }
                isGliding = false;
                _vy = -2f;
                if (jumpDown)
                {
                    _vy = 10.6f;
                    _rig?.TriggerJump();
                    AAAAudioEngine.Instance?.PlayJump();
                    CombatVFXSystem.Instance?.SpawnFootstepDust(transform.position, GetSurfaceDustColor(transform.position, groundY));
                }
                else if (inputDir.sqrMagnitude > 0.04f && _attackLockTimer <= 0f)
                {
                    _footstepTimer -= dt * (sprinting ? 1.52f : walking ? 0.68f : 1.05f);
                    if (_footstepTimer <= 0f)
                    {
                        _footstepTimer = 0.36f;
                        int surf = GetSurfaceSoundType(transform.position, groundY);
                        AAAAudioEngine.Instance?.PlayFootstep(surf);
                        if (sprinting) CombatVFXSystem.Instance?.SpawnFootstepDust(transform.position, GetSurfaceDustColor(transform.position, groundY));
                    }
                }
            }
            else
            {
                if (_plungeActive)
                {
                    isGliding = false;
                    _vy = -34f;
                }
                else
                {
                    // Mid-air Space or Touch Jump unfurls Spirit Glider Wings (御风灵翼)!
                    if (jumpDown && _vy < 3f && stamina > 10f)
                    {
                        isGliding = !isGliding;
                        if (isGliding) AAAAudioEngine.Instance?.PlayGliderOpen();
                    }
                    if (isGliding && stamina <= 1f && _updraftBoostTimer <= 0f) isGliding = false;

                    if (_updraftBoostTimer > 0f) _vy = Mathf.Max(_vy, 16f);
                    else if (isGliding) _vy = Mathf.Max(_vy - 6f * dt, -2.6f);
                    else _vy -= 25f * dt;
                }
            }
            _wasGroundedPrev = _cc.isGrounded;
            _prevAirVy = _vy;

            _rig?.SetGlidingVisual(isGliding, GameCatalog.GetClassColor(Save.elementClass, Save.yulingElement));
            _cc.Move((inputDir * moveSpeed + Vector3.up * _vy) * dt);
            EnforceWorldBoundsAndVoidSafety();

            // Auto-grab climbable steep slopes (~38°+), cliffs, castle walls, watchtowers, ruin pillars & tree trunks (BOTW style!)
            if (_climbCooldown <= 0f && stamina > 10f && _attackLockTimer <= 0f && inputDir.sqrMagnitude > 0.22f)
            {
                Vector3 probeDir = inputDir.normalized;
                bool grabbed = TryFindClimbWall(transform.position + Vector3.up * 0.95f, probeDir, 0.92f, out RaycastHit grabHit);
                if (!grabbed)
                    grabbed = TryFindClimbWall(transform.position + Vector3.up * 0.55f, (probeDir - Vector3.up * 0.42f).normalized, 1.25f, out grabHit);

                if (grabbed)
                {
                    Vector3 horizN = new Vector3(grabHit.normal.x, 0f, grabHit.normal.z);
                    float dotCheck = horizN.sqrMagnitude > 0.01f ? Vector3.Dot(probeDir, -horizN.normalized) : 1f;
                    if (dotCheck > 0.40f)
                    {
                        bool isSteepTerrainSlope = grabHit.collider is TerrainCollider && grabHit.normal.y <= 0.78f;
                        bool wallTallEnough = isSteepTerrainSlope
                                           || TryFindClimbWall(transform.position + Vector3.up * 1.48f, -grabHit.normal, 1.65f, out _, allowGentle: true);
                        if (wallTallEnough || !_cc.isGrounded)
                        {
                            isClimbing = true;
                            isGliding = false;
                            _vy = 0f;
                            _climbNormal = grabHit.normal;
                            _rig?.SetGlidingVisual(false, Color.white);
                            AAAAudioEngine.Instance?.PlaySlash(0);
                        }
                    }
                }
            }
        }

        private static bool IsVirtualBarrier(Transform tf)
        {
            if (tf == null) return false;
            string n = tf.name;
            return n.StartsWith("WorldBoundary_") || n.StartsWith("GuardrailWall_");
        }

        private bool ShouldIgnoreCameraObstacle(Transform tf)
        {
            if (tf == null) return true;
            if (tf == transform || tf.IsChildOf(transform)) return true;
            if (IsVirtualBarrier(tf)) return true;
            return tf.GetComponentInParent<AAAEnemyAgent>() != null
                || tf.GetComponentInParent<TownNpcAgent>() != null
                || tf.GetComponentInParent<CollectibleItemNode>() != null;
        }

        private void EnforceWorldBoundsAndVoidSafety()
        {
            Vector3 p = transform.position;
            bool hitBoundary = false;

            if (p.x < -WorldHalfLimit) { p.x = -WorldHalfLimit; hitBoundary = true; }
            else if (p.x > WorldHalfLimit) { p.x = WorldHalfLimit; hitBoundary = true; }

            if (p.z < -WorldHalfLimit) { p.z = -WorldHalfLimit; hitBoundary = true; }
            else if (p.z > WorldHalfLimit) { p.z = WorldHalfLimit; hitBoundary = true; }

            if (p.y > SkyCeilingY) { p.y = SkyCeilingY; _vy = Mathf.Min(_vy, 0f); hitBoundary = true; }

            bool voidRescued = false;
            if (!(isDevFlying && devNoClip) && Terrain.activeTerrain != null)
            {
                float ty = Terrain.activeTerrain.SampleHeight(p) + Terrain.activeTerrain.transform.position.y;
                if (p.y < ty - 4.2f)
                {
                    p.y = Mathf.Max(ty + 0.55f, GameCatalog.WaterLevel + 0.5f);
                    _vy = 0f;
                    isClimbing = false;
                    voidRescued = true;
                }
            }

            if (hitBoundary || voidRescued)
            {
                bool restoreCc = !(isDevFlying && devNoClip);
                if (_cc != null && _cc.enabled) _cc.enabled = false;
                transform.position = p;
                if (_cc != null && restoreCc) _cc.enabled = true;

                if (voidRescued)
                {
                    AAACanvasHUD.Instance?.PushNotification("❖ 灵域庇护：检测到地形异常跌落，已自动传回安全地面");
                }
                else if (_boundaryToastCd <= 0f)
                {
                    _boundaryToastCd = 3.5f;
                    AAACanvasHUD.Instance?.PushNotification("❖ 已抵达众生大陆界域迷雾边缘，灵风已将你引回安全空域");
                }
            }
        }

        public bool TryFindClimbWall(Vector3 origin, Vector3 dir, float dist, out RaycastHit bestHit, bool allowGentle = false)
        {
            bestHit = default;
            if (dir.sqrMagnitude < 0.001f) return false;
            int count = Physics.SphereCastNonAlloc(origin, 0.22f, dir.normalized, _climbHits, dist, ~0, QueryTriggerInteraction.Ignore);
            float bestD = float.MaxValue;
            bool found = false;
            float maxY = allowGentle ? 0.84f : 0.78f; // ~38° slope up to 105° overhang!
            for (int i = 0; i < count; i++)
            {
                var h = _climbHits[i];
                if (h.collider == null) continue;
                Transform tf = h.collider.transform;
                if (tf == transform || tf.IsChildOf(transform)) continue;
                if (IsVirtualBarrier(tf)) continue;
                if (tf.GetComponentInParent<AAAEnemyAgent>() != null) continue;
                if (tf.GetComponentInParent<TownNpcAgent>() != null) continue;
                if (h.normal.y > maxY || h.normal.y < -0.35f) continue;
                if (h.distance < bestD)
                {
                    bestD = h.distance;
                    bestHit = h;
                    found = true;
                }
            }
            return found;
        }

        private bool TryStartLedgeMantle(Vector3 wallForward)
        {
            Vector3 topProbe = transform.position + Vector3.up * 2.18f + wallForward * 0.78f;
            int count = Physics.RaycastNonAlloc(topProbe, Vector3.down, _climbHits, 2.35f, ~0, QueryTriggerInteraction.Ignore);
            float bestD = float.MaxValue;
            RaycastHit bestTop = default;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                var h = _climbHits[i];
                if (h.collider == null) continue;
                Transform tf = h.collider.transform;
                if (tf == transform || tf.IsChildOf(transform)) continue;
                if (IsVirtualBarrier(tf)) continue;
                if (h.normal.y > 0.55f && h.distance < bestD)
                {
                    bestD = h.distance;
                    bestTop = h;
                    found = true;
                }
            }
            if (found)
            {
                _mantleStart = transform.position;
                _mantleEnd = bestTop.point + Vector3.up * 0.14f;
                _mantleTimer = 0.28f;
                AAAAudioEngine.Instance?.PlayChime();
                return true;
            }
            return false;
        }

        private void HandleCombatInputs()
        {
            if (isDowned)
            {
                if (Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(0))
                    TrySelfReviveWithSpiritOrStones();
                return;
            }

            // 1-6 Instant Six-Element Stance Switch!
            if (Input.GetKeyDown(KeyCode.Alpha1)) SwitchElement(ElementClassId.Kongjian);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SwitchElement(ElementClassId.Yuling);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SwitchElement(ElementClassId.Shengling);
            if (Input.GetKeyDown(KeyCode.Alpha4)) SwitchElement(ElementClassId.Suoyu);
            if (Input.GetKeyDown(KeyCode.Alpha5)) SwitchElement(ElementClassId.Zaowu);
            if (Input.GetKeyDown(KeyCode.Alpha6)) SwitchElement(ElementClassId.Xinling);

            // Target Lock-On (Middle Mouse or X, keeping B / Tab free for BOTW Backpack!)
            if (Input.GetMouseButtonDown(2) || Input.GetKeyDown(KeyCode.X)) ToggleLockOn();

            // [R] Spirit Parry / Deflect (breaks enemy poise + reflects projectiles back 2.2x!)
            if (Input.GetKeyDown(KeyCode.R)) TriggerParry();

            bool bowBusy = Archery != null && Archery.isBowMode;

            // Left-Click: Mid-air Plunge Slam / Guard-Break Finisher / Hold-LMB Heavy Charge / Tap 4-Hit Light Combo!
            bool pointerLockedNow = Cursor.lockState == CursorLockMode.Locked;
            bool pointerLockUnavailable = !pointerLockedNow && !IsTouchControlActive && !WebGLPlatform.PointerLockSupported;
            bool pointerOverUI = UnityEngine.EventSystems.EventSystem.current != null
                                 && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            bool validLeftClick = pointerLockedNow || (pointerLockUnavailable && !pointerOverUI);

            if (!bowBusy && Input.GetMouseButtonDown(0) && validLeftClick && !isSwimming && !isClimbing && !isDevFlying)
            {
                if (isGliding || (!IsGrounded && GetHeightAboveGround() > 1.8f))
                {
                    PerformAerialPlunge();
                }
                else if (_attackLockTimer <= 0.04f)
                {
                    if (TryExecuteFinisher())
                    {
                        _isChargingAttack = false;
                    }
                    else
                    {
                        _isChargingAttack = true;
                        _attackHoldDuration = 0f;
                        _chargeReadyVfxSpawned = false;
                    }
                }
            }

            if (_isChargingAttack)
            {
                if (Input.GetMouseButton(0))
                {
                    _attackHoldDuration += Time.unscaledDeltaTime;
                    if (_attackHoldDuration >= 0.24f && !_chargeReadyVfxSpawned)
                    {
                        _chargeReadyVfxSpawned = true;
                        AAAAudioEngine.Instance?.PlayHeavyCharge();
                        CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.4f, 2.2f, GameCatalog.GetClassColor(Save.elementClass, Save.yulingElement), 0.28f);
                    }
                    if (_attackHoldDuration >= 0.65f)
                    {
                        _isChargingAttack = false;
                        TriggerHeavyChargeAttack(1.0f);
                    }
                }
                else
                {
                    _isChargingAttack = false;
                    if (_attackHoldDuration >= 0.28f)
                        TriggerHeavyChargeAttack(Mathf.Clamp01((_attackHoldDuration - 0.28f) / 0.36f));
                    else if (_attackLockTimer <= 0.04f && !isGliding && !isSwimming && !isClimbing && !isDevFlying)
                        PerformLightComboAttack();
                }
            }

            // Right-Click Perfect Dodge / Dash (PC Mode)!
            if (!bowBusy && !IsTouchControlActive && Input.GetMouseButtonDown(1) && _dodgeCooldown <= 0f && stamina >= (staminaBuffLeft > 0f ? 9f : 18f) && !isSwimming && !isClimbing && !isDevFlying)
            {
                PerformDodgeDash();
            }

            // E Elemental Skill & Q 3D Entity Domain!
            if (Input.GetKeyDown(KeyCode.E)) CastElementalSkillE();
            if (Input.GetKeyDown(KeyCode.Q)) UnleashEntityDomainQ();

            // F Interact (Gather / Cook / Shop), G Companion, H Quick-Eat Dish or Potion, V Attack Tonic!
            if (Input.GetKeyDown(KeyCode.F)) TriggerInteract();
            if (Input.GetKeyDown(KeyCode.G)) RecruitCompanion();
            if (Input.GetKeyDown(KeyCode.H)) QuickEatBestFood();
            if (Input.GetKeyDown(KeyCode.V)) UseAttackTonic();
        }

        private void ToggleLockOn()
        {
            if (LockedTarget != null) { LockedTarget = null; return; }
            AAAEnemyAgent best = null;
            float bestD = 32f;
            for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
            {
                var e = AAAEnemyAgent.AllAgents[i];
                if (e.isDead || e.isDowned || e.faction == "player") continue;
                float d = Vector3.Distance(transform.position, e.transform.position);
                if (d < bestD) { bestD = d; best = e; }
            }
            LockedTarget = best;
        }

        private void PerformLightComboAttack()
        {
            int step = comboStep;
            comboStep = (comboStep + 1) % 4;
            _comboResetTimer = 1.15f;
            _attackLockTimer = step == 3 ? 0.36f : 0.22f;

            // Soft magnetism toward locked or nearest enemy (respects Settings Auto-Lock Assist!)
            bool assist = PerformanceQualityDirector.Instance == null || PerformanceQualityDirector.Instance.Settings == null || PerformanceQualityDirector.Instance.Settings.autoLockAssist;
            AAAEnemyAgent target = LockedTarget != null && !LockedTarget.isDead ? LockedTarget : (assist ? FindNearestHostile(9.5f) : null);
            if (target != null)
            {
                Vector3 toT = target.transform.position - transform.position;
                toT.y = 0f;
                if (toT.sqrMagnitude > 0.1f) transform.rotation = Quaternion.LookRotation(toT.normalized);
            }
            else
            {
                Vector3 camFwd = _cam.transform.forward; camFwd.y = 0f;
                if (camFwd.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(camFwd.normalized);
            }

            // Crisp forward combat lunge
            _cc.Move(transform.forward * (step == 3 ? 2.4f : 1.15f));
            _rig?.TriggerAttack(step);
            AAAAudioEngine.Instance?.PlaySlash(step);

            Color col = GameCatalog.GetClassColor(Save.elementClass, Save.yulingElement);
            Color elemCol = GameCatalog.GetAuraColor(GameCatalog.GetAuraFromPlayer(Save.elementClass, Save.yulingElement));
            if (_empoweredCounter) col = new Color(1f, 0.92f, 0.3f);

            float[] rolls = { -16f, 165f, -38f, 0f };
            float arcScale = (step == 3 ? 1.55f : 1.05f) * (isBossMode ? 1.75f : 1f) * (shenglingAwakenLeft > 0f ? 1.35f : 1f);
            float range = (step == 3 ? 6.2f : 4.6f) * (isBossMode ? 1.6f : 1f) * (shenglingAwakenLeft > 0f ? 1.25f : 1f);
            CombatVFXSystem.Instance?.SpawnElementalSlashArc(
                transform.position + Vector3.up * 1.25f + transform.forward * 0.6f,
                transform.rotation * Quaternion.Euler(0f, 0f, rolls[step]),
                range * 0.65f, col, elemCol, step == 3 ? 0.32f : 0.22f);

            float baseAtk = GameCatalog.GetDerivedAttack(Save);
            float buffMult = (atkBuffLeft > 0f ? 1.35f : 1.0f) * (shenglingAwakenLeft > 0f ? 1.65f : 1.0f) * (IsInOwnedTerritory ? 2.50f : 1.0f);
            // Official Six-System combo passive infusions:
            float sysMult = 1.0f;
            if (Save.elementClass == ElementClassId.Kongjian && step == 3) sysMult = 1.28f; // 空间系终结破防斩
            else if (Save.elementClass == ElementClassId.Yuling && Save.yulingElement == YulingSubElement.Huo) sysMult = 1.15f; // 御灵·火炽焰加成
            float dmg = baseAtk * buffMult * sysMult * (step == 3 ? 1.75f : 1.0f + step * 0.12f) * (_empoweredCounter ? 1.85f : 1f) * (isBossMode ? 2.0f : 1f);
            bool usedEmpower = _empoweredCounter;
            _empoweredCounter = false;

            bool forceCounter = counterSlashReadyTimer > 0f;
            if (forceCounter) { dmg *= 1.15f; counterSlashReadyTimer = 0f; }
            TryWeaponHarvestCollectibles(transform.position + transform.forward * 1.4f, 3.8f);
            float poiseDmg = (step == 3 ? 34f : 18f) + ((usedEmpower || forceCounter) ? 45f : 0f);
            bool hitSomething = DealAoEDamage(transform.position + transform.forward * 1.8f, range, dmg, step == 3 ? 0.45f : 0f, col, step == 3 || shenglingAwakenLeft > 0f, poiseDmg, true);
            if (hitSomething)
            {
                spiritEnergy = Mathf.Min(maxSpiritEnergy, spiritEnergy + (step == 3 ? 14f : 5f));
                // 生灵系被动（生机豪夺）与御灵五行连招特效
                if (Save.elementClass == ElementClassId.Shengling)
                {
                    float leechPct = shenglingAwakenLeft > 0f ? 0.18f : 0.06f;
                    hp = Mathf.Min(maxHp, hp + maxHp * leechPct);
                }
                else if (Save.elementClass == ElementClassId.Yuling && step == 3)
                {
                    if (Save.yulingElement == YulingSubElement.Tu) shield = Mathf.Min(maxHp * 0.6f, shield + maxHp * 0.08f);
                    else if (Save.yulingElement == YulingSubElement.Mu) hp = Mathf.Min(maxHp, hp + maxHp * 0.06f);
                }
                domainCharge = Mathf.Min(100f, domainCharge + (step == 3 ? 14f : 7f));
                if (step == 3)
                {
                    TriggerHitstop(0.052f);
                    _fovKick = -2.8f;
                    AddCameraShake(0.32f);
                }
                else
                {
                    TriggerHitstop(0.024f);
                    AddCameraShake(0.12f);
                }
            }
        }

        public void TriggerHitstop(float sec) => _hitStopTimer = Mathf.Max(_hitStopTimer, sec);

        public void AddStyleScore(float pts)
        {
            if (pts <= 0f) return;
            StyleScore = Mathf.Min(120f, StyleScore + pts);
            _styleDecayDelay = 5.5f;
        }

        public void RestoreFromReaction(float hpPct, float sp)
        {
            if (hpPct > 0f) hp = Mathf.Min(maxHp, hp + maxHp * hpPct);
            if (sp > 0f) spiritEnergy = Mathf.Min(maxSpiritEnergy, spiritEnergy + sp);
        }

        public void GrantReactionShield(float shieldPct)
        {
            if (shieldPct > 0f) shield = Mathf.Min(maxHp * 0.75f, shield + maxHp * shieldPct);
        }

        public void SpawnReactionSpaceBlades(Vector3 targetPos, float bladeDmg, int count)
        {
            Color col = new Color(0.45f, 0.90f, 1.0f);
            for (int i = 0; i < count; i++)
            {
                float ang = i * (Mathf.PI * 2f / Mathf.Max(1, count));
                Vector3 origin = targetPos + new Vector3(Mathf.Cos(ang) * 4.5f, 2.6f, Mathf.Sin(ang) * 4.5f);
                Vector3 vel = ((targetPos + Vector3.up * 1.1f) - origin).normalized * 32f;
                SpawnSpiritBlade(origin, vel, bladeDmg, col, 3.2f, 0.35f);
            }
        }

        public bool TriggerParry()
        {
            if (isDowned || isSwimming || isClimbing || isDevFlying || parryCooldown > 0.01f) return false;
            float window = 0.32f + (Save != null ? Mathf.Min(0.08f, Save.statPerception * 0.01f) : 0f);
            parryCooldown = 0.65f;
            parryActiveTimer = window;
            _attackLockTimer = 0.14f;
            _rig?.TriggerAttack(1);
            AAAAudioEngine.Instance?.PlaySlash(1);
            CombatVFXSystem.Instance?.SpawnParryGuardRing(transform.position, new Color(0.95f, 0.88f, 0.44f));

            // Proactive deflect for already nearby incoming projectiles or melee windups within tight timing!
            var projs = FindObjectsByType<EnemySpiritProjectile>(FindObjectsSortMode.None);
            Vector3 pCenter = transform.position + Vector3.up * 1.0f;
            for (int i = 0; i < projs.Length; i++)
            {
                var p = projs[i];
                if (p != null && !p.IsDeflected && (p.transform.position - pCenter).sqrMagnitude <= 7.84f)
                {
                    if (OnParryProjectile(p)) return true;
                }
            }
            return true;
        }

        public void OnParryMelee(AAAEnemyAgent attacker)
        {
            parryActiveTimer = 0f;
            parryCooldown = 0f;
            counterSlashReadyTimer = 3.2f;
            _empoweredCounter = true;
            spiritEnergy = Mathf.Min(maxSpiritEnergy, spiritEnergy + 28f);
            domainCharge = Mathf.Min(100f, domainCharge + 18f);
            stamina = Mathf.Min(maxStamina, stamina + 25f);
            if (Save != null) Save.perfectParries++;

            if (attacker != null) attacker.OnParriedByPlayer(transform.position);
            TriggerHitstop(0.085f);
            _fovKick = -6.0f;
            AddCameraShake(0.36f);
            AddStyleScore(28f);
            AAAAudioEngine.Instance?.PlayParryClang();
            CombatVFXSystem.Instance?.SpawnParrySparkBurst(transform.position + Vector3.up * 1.15f + transform.forward * 0.7f, new Color(0.45f, 1.0f, 0.90f));
            AAACanvasHUD.Instance?.FlashParryVignette();
            AAACanvasHUD.Instance?.PushNotification("⚔ 灵力弹反·完美卸力！敌方破韧 +55%，下击必爆 +28 灵力！");
        }

        public bool OnParryProjectile(EnemySpiritProjectile proj)
        {
            if (proj == null || !proj.DeflectBack(transform.position + Vector3.up * 1.1f, this)) return false;
            parryActiveTimer = 0f;
            parryCooldown = 0f; // Instant reset lets players ding-ding-ding deflect boss 5-orb barrages!
            counterSlashReadyTimer = 3.2f;
            _empoweredCounter = true;
            spiritEnergy = Mathf.Min(maxSpiritEnergy, spiritEnergy + 24f);
            domainCharge = Mathf.Min(100f, domainCharge + 15f);
            if (Save != null) Save.perfectParries++;

            TriggerHitstop(0.065f);
            _fovKick = -4.5f;
            AddCameraShake(0.28f);
            AddStyleScore(26f);
            AAAAudioEngine.Instance?.PlayParryClang();
            AAACanvasHUD.Instance?.FlashParryVignette();
            AAACanvasHUD.Instance?.PushNotification("⚔ 灵弹反弹！2.2倍伤害奉还原主！");
            return true;
        }

        public bool TriggerHeavyChargeAttack(float chargeRatio = 1.0f)
        {
            if (isDowned || isSwimming || isClimbing || isDevFlying) return false;
            float cr = Mathf.Clamp01(chargeRatio);
            float stamCost = staminaBuffLeft > 0f ? 8f : 16f;
            stamina = Mathf.Max(0f, stamina - stamCost);
            _attackLockTimer = 0.40f;
            _comboResetTimer = 1.1f;

            AAAEnemyAgent target = LockedTarget != null && !LockedTarget.isDead ? LockedTarget : FindNearestHostile(10.5f);
            if (target != null)
            {
                Vector3 toT = target.transform.position - transform.position; toT.y = 0f;
                if (toT.sqrMagnitude > 0.1f) transform.rotation = Quaternion.LookRotation(toT.normalized);
            }
            else if (_cam != null)
            {
                Vector3 f = _cam.transform.forward; f.y = 0f;
                if (f.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(f.normalized);
            }

            if (_cc != null && _cc.enabled) _cc.Move(transform.forward * 2.8f);
            _rig?.TriggerAttack(3);
            AAAAudioEngine.Instance?.PlaySlash(3);
            Color col = GameCatalog.GetClassColor(Save.elementClass, Save.yulingElement);
            Color elemCol = GameCatalog.GetAuraColor(GameCatalog.GetAuraFromPlayer(Save.elementClass, Save.yulingElement));
            CombatVFXSystem.Instance?.SpawnElementalSlashArc(
                transform.position + Vector3.up * 1.25f + transform.forward * 0.7f,
                transform.rotation * Quaternion.Euler(0f, 0f, -12f),
                (3.2f + cr * 0.65f), col, elemCol, 0.34f);

            float mult = Mathf.Lerp(1.55f, 1.95f, cr) * (_empoweredCounter ? 1.85f : 1f);
            _empoweredCounter = false;
            float baseAtk = GameCatalog.GetDerivedAttack(Save)
                          * (atkBuffLeft > 0f ? 1.35f : 1f)
                          * (shenglingAwakenLeft > 0f ? 1.65f : 1f)
                          * (IsInOwnedTerritory ? 1.45f : 1f)
                          * (isBossMode ? 2.0f : 1f);
            float dmg = baseAtk * mult;
            float poiseDmg = Mathf.Lerp(42f, 58f, cr);

            TryWeaponHarvestCollectibles(transform.position + transform.forward * 1.6f, 4.2f);
            bool hit = DealAoEDamage(transform.position + transform.forward * 2.2f, 6.5f, dmg, 0.65f, col, true, poiseDmg, true);
            if (hit)
            {
                TriggerHitstop(0.060f);
                _fovKick = -4.0f;
                AddCameraShake(0.38f);
                AddStyleScore(16f);
                spiritEnergy = Mathf.Min(maxSpiritEnergy, spiritEnergy + 18f);
                domainCharge = Mathf.Min(100f, domainCharge + 16f);
            }
            return true;
        }

        public float GetHeightAboveGround()
        {
            if (Terrain.activeTerrain != null)
            {
                float gy = Terrain.activeTerrain.SampleHeight(transform.position) + Terrain.activeTerrain.transform.position.y;
                if (transform.position.y - gy > 1.8f) return transform.position.y - gy;
            }
            if (Physics.Raycast(transform.position + Vector3.up * 0.25f, Vector3.down, out RaycastHit h, 24f, ~0, QueryTriggerInteraction.Ignore))
                return h.distance;
            return _cc != null && _cc.isGrounded ? 0f : 3.0f;
        }

        public void PerformAerialPlunge()
        {
            if (_plungeActive || isDowned || isSwimming || isClimbing || isDevFlying) return;
            _plungeActive = true;
            isGliding = false;
            _vy = -34f;
            _rig?.SetGlidingVisual(false, Color.white);
            _rig?.TriggerAttack(2);
            AAAAudioEngine.Instance?.PlaySlash(2);
        }

        public bool OnAerialPlungeLand()
        {
            Color col = GameCatalog.GetClassColor(Save.elementClass, Save.yulingElement);
            float baseAtk = GameCatalog.GetDerivedAttack(Save)
                          * (atkBuffLeft > 0f ? 1.35f : 1f)
                          * (shenglingAwakenLeft > 0f ? 1.65f : 1f)
                          * (IsInOwnedTerritory ? 1.45f : 1f);
            float dmg = baseAtk * 1.80f;
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.2f, 6.0f, col, 0.45f);
            CombatVFXSystem.Instance?.SpawnHitSparks(transform.position + Vector3.up * 0.6f, col * 1.3f, 28);
            AAAAudioEngine.Instance?.PlayLand();
            AddCameraShake(0.42f);
            _fovKick = -5.0f;
            bool hit = DealAoEDamage(transform.position, 5.5f, dmg, 0.75f, col, true, 48f, true);
            if (hit)
            {
                TriggerHitstop(0.065f);
                AddStyleScore(22f);
                domainCharge = Mathf.Min(100f, domainCharge + 18f);
            }
            return hit;
        }

        public AAAEnemyAgent TryFindFinisherTarget(float maxDist = 4.8f)
        {
            AAAEnemyAgent best = null;
            float bestD = maxDist;
            for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
            {
                var e = AAAEnemyAgent.AllAgents[i];
                if (e == null || !e.IsGuardBroken || e.faction == "player") continue;
                float d = Vector3.Distance(transform.position, e.transform.position);
                if (d <= bestD) { bestD = d; best = e; }
            }
            return best;
        }

        public bool TryExecuteFinisher()
        {
            var target = TryFindFinisherTarget(4.8f);
            if (target == null || isDowned) return false;

            Vector3 dir = target.transform.position - transform.position;
            dir.y = 0f;
            Vector3 fwd = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(fwd);

            Vector3 snapPos = AAAEnemyAgent.SnapToTerrain(target.transform.position - fwd * 1.55f);
            if (_cc != null)
            {
                bool was = _cc.enabled;
                _cc.enabled = false;
                transform.position = snapPos + Vector3.up * 0.12f;
                _cc.enabled = was;
            }
            else
            {
                transform.position = snapPos + Vector3.up * 0.12f;
            }

            _finisherInvulnTimer = 0.55f;
            _attackLockTimer = 0.45f;
            _rig?.TriggerAttack(3);

            Color col = GameCatalog.GetClassColor(Save.elementClass, Save.yulingElement);
            float baseAtk = GameCatalog.GetDerivedAttack(Save)
                          * (atkBuffLeft > 0f ? 1.35f : 1f)
                          * (shenglingAwakenLeft > 0f ? 1.65f : 1f)
                          * StyleDamageMultiplier;
            float dmg = (devOneHitKill ? 99999f : baseAtk * 3.20f);
            float dealt = target.TakeFinisherDamage(dmg, fwd * 8.5f);

            hp = Mathf.Min(maxHp, hp + maxHp * 0.10f);
            spiritEnergy = Mathf.Min(maxSpiritEnergy, spiritEnergy + 35f);
            stamina = Mathf.Min(maxStamina, stamina + 35f);
            domainCharge = Mathf.Min(100f, domainCharge + 25f);
            if (Save != null) Save.finishersExecuted++;

            TriggerHitstop(0.095f);
            _fovKick = -7.5f;
            AddCameraShake(0.48f);
            AddStyleScore(34f);
            AAAAudioEngine.Instance?.PlayGuardBreak();
            AAAAudioEngine.Instance?.PlayHit(true);
            CombatVFXSystem.Instance?.SpawnFinisherXSlash(target.transform.position, fwd, col);
            AAACanvasHUD.Instance?.SpawnDamageNumber(target.transform.position + Vector3.up * 2.4f, Mathf.RoundToInt(dealt), true, "★破防处决 ", new Color(1.0f, 0.88f, 0.28f));
            AAACanvasHUD.Instance?.RegisterCombatHit(true);
            AAACanvasHUD.Instance?.PushNotification($"✦ 破防处决 · 灵质绝斩！-{Mathf.RoundToInt(dealt)}（回复生命/灵力/耐力）");
            return true;
        }

        private void PerformDodgeDash()
        {
            stamina = Mathf.Max(0f, stamina - (staminaBuffLeft > 0f ? 9f : 18f));
            _dodgeCooldown = 0.55f;
            _dodgeTimer = 0.28f;

            var touchD = MobileTouchControlsUI.Instance;
            float h = Mathf.Clamp(Input.GetAxisRaw("Horizontal") + (touchD != null ? touchD.MoveAxis.x : 0f), -1f, 1f);
            float v = Mathf.Clamp(Input.GetAxisRaw("Vertical") + (touchD != null ? touchD.MoveAxis.y : 0f), -1f, 1f);
            Vector3 fwd = _cam != null ? _cam.transform.forward : transform.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = transform.forward; fwd.Normalize();
            Vector3 right = _cam != null ? _cam.transform.right : transform.right; right.y = 0f; right.Normalize();
            Vector3 dir = fwd * v + right * h;
            _dodgeDir = dir.sqrMagnitude > 0.05f ? dir.normalized : transform.forward;
            transform.rotation = Quaternion.LookRotation(_dodgeDir);

            // CHECK PERFECT DODGE WINDOW against ANY winding-up enemy (心灵系·读心洞察 + 洞察属性放宽预判窗口!)
            float mindBonus = Save != null ? ((Save.elementClass == ElementClassId.Xinling ? 2.2f : 0f) + Save.statPerception * 0.25f) : 0f;
            AAAEnemyAgent windupAttacker = null;
            for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
            {
                var e = AAAEnemyAgent.AllAgents[i];
                if (e != null && !e.isDead && e.IsWindingUp && Vector3.Distance(transform.position, e.TelegraphCenter) <= e.TelegraphRadius + 2.5f + mindBonus)
                {
                    windupAttacker = e;
                    break;
                }
            }

            if (windupAttacker != null)
            {
                TriggerPerfectDodge(windupAttacker);
            }
            else
            {
                AAAAudioEngine.Instance?.PlaySlash(0);
                Color dashCol = Save != null ? GameCatalog.GetClassColor(Save.elementClass, Save.yulingElement) : new Color(0.45f, 0.85f, 1f);
                CombatVFXSystem.Instance?.SpawnHitSparks(transform.position + Vector3.up * 0.8f, dashCol, 10);
            }
        }

        public bool TriggerPerfectDodge(AAAEnemyAgent attacker = null)
        {
            if (isDowned) return false;
            _lastPerfectDodgeAt = Time.unscaledTime;
            if (Save != null) Save.perfectDodges++;
            _bulletTimeTimer = 1.05f;
            Time.timeScale = 0.32f;
            _empoweredCounter = true;
            counterSlashReadyTimer = Mathf.Max(counterSlashReadyTimer, 3.2f);
            domainCharge = Mathf.Min(100f, domainCharge + 35f);
            stamina = Mathf.Min(maxStamina, stamina + 35f);
            spiritEnergy = Mathf.Min(maxSpiritEnergy, spiritEnergy + 22f);
            _fovKick = -4.2f;
            AddCameraShake(0.28f);
            AddStyleScore(18f);
            AAAAudioEngine.Instance?.PlayPerfectDodge();
            CombatVFXSystem.Instance?.SpawnPerfectDodgeAfterimage(transform.position, transform.forward);
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 9.5f, new Color(0.8f, 0.5f, 2.5f), 0.5f);
            AAACanvasHUD.Instance?.FlashPerfectDodge();
            AAACanvasHUD.Instance?.PushNotification("✦ 极限闪避·灵域时停！+35耐力 +22灵力，强化反击斩就绪！");
            return true;
        }

        /// <summary>
        /// 《罗小黑战记》官方六大灵质系别 [E] 战技完整实现！
        /// </summary>
        public void CastElementalSkillE()
        {
            if (isDowned || skillECooldown > 0f) return;

            bool inOwnDom = domainActiveLeft > 0f && activeDomainClass == ElementClassId.Kongjian && _activeDomainObj != null
                && Vector3.Distance(transform.position, _activeDomainObj.transform.position) <= 22.5f;
            float spiritCost = (devGodMode || inOwnDom) ? 0f : (Save.elementClass == Save.innateSystem ? 14f : 18f);
            if (spiritCost > 0f)
            {
                if (spiritEnergy < 6f)
                {
                    AAACanvasHUD.Instance?.PushNotification("✦ 灵力不足！普攻连招或极限闪避可快速回灵！");
                    return;
                }
                spiritEnergy = Mathf.Max(0f, spiritEnergy - spiritCost);
            }

            var sysDef = GameCatalog.GetSystemDef(Save.elementClass);
            skillEMaxCooldown = sysDef.skillECooldown;
            skillECooldown = devGodMode ? 0f : skillEMaxCooldown;

            if (Save.systemMasteryXp == null || Save.systemMasteryXp.Length != 6) Save.systemMasteryXp = new int[6];
            Save.systemMasteryXp[(int)Save.elementClass] += 12;

            Color col = GameCatalog.GetClassColor(Save.elementClass, Save.yulingElement);
            float skillMult = GameCatalog.GetDerivedSkillPowerMult(Save, Save.elementClass, Save.yulingElement) * (IsInOwnedTerritory ? 2.5f : 1f);
            float baseDmg = (34f + GameCatalog.GetDerivedAttack(Save) * 1.15f) * skillMult
                * (atkBuffLeft > 0f ? 1.35f : 1f) * (shenglingAwakenLeft > 0f ? 1.65f : 1f) * (isBossMode ? 1.8f : 1f);
            Vector3 dir = _cam.transform.forward; dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = transform.forward; else dir.Normalize();
            transform.rotation = Quaternion.LookRotation(dir);

            BOTWElement botwElem = Save.elementClass == ElementClassId.Yuling
                ? (Save.yulingElement == YulingSubElement.Huo ? BOTWElement.Fire
                  : Save.yulingElement == YulingSubElement.ShuiBing ? BOTWElement.Ice
                  : Save.yulingElement == YulingSubElement.Jin ? BOTWElement.Shock
                  : BOTWElement.Wind)
                : Save.elementClass == ElementClassId.Shengling
                    ? BOTWElement.Water
                    : BOTWElement.Wind;
            BOTWChemistryEngine.EnsureInstance()?.TriggerElementAt(transform.position + dir * 2.8f, botwElem, 5.0f, baseDmg * 0.55f, gameObject, dir);
            _rig?.TriggerAttack(3);
            AAAAudioEngine.Instance?.PlaySkill();

            switch (Save.elementClass)
            {
                case ElementClassId.Kongjian:
                {
                    // 【空间系 · 传送·虚空吞噬】（罗小黑传送 + 无限吞噬）
                    Vector3 startPos = transform.position;
                    CombatVFXSystem.Instance?.SpawnSpaceVortex(startPos, 5.5f, 0.9f);
                    Vector3 dest;
                    if (LockedTarget != null && !LockedTarget.isDead && Vector3.Distance(startPos, LockedTarget.transform.position) <= 24f)
                        dest = AAAEnemyAgent.SnapToTerrain(LockedTarget.transform.position - (LockedTarget.transform.position - startPos).normalized * 2.2f);
                    else
                        dest = AAAEnemyAgent.SnapToTerrain(startPos + dir * 15f);

                    bool ccWas = _cc.enabled;
                    _cc.enabled = false; transform.position = dest + Vector3.up * 0.25f; _cc.enabled = ccWas;
                    CombatVFXSystem.Instance?.SpawnSpiritBeam(startPos + Vector3.up * 1.2f, transform.position + Vector3.up * 1.2f, col, 0.32f);
                    CombatVFXSystem.Instance?.SpawnSpaceVortex(transform.position, 10.0f, 1.35f);
                    CombatVFXSystem.Instance?.SpawnSlashArc(transform.position + Vector3.up * 1.2f, transform.rotation, 0f, 1.95f, col, 0.32f);

                    // Gravitational Space Devour: pull enemies inward + rend damage + convert energy into shield!
                    int pulled = 0;
                    for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                    {
                        var e = AAAEnemyAgent.AllAgents[i];
                        if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                        if (Vector3.Distance(transform.position, e.transform.position) <= 10.5f)
                        {
                            e.PullToward(transform.position, 6.5f);
                            pulled++;
                        }
                    }
                    DealAoEDamage(transform.position, 9.8f, baseDmg * 1.15f, 1.0f, col, false);
                    shield = Mathf.Min(maxHp * 0.65f, shield + maxHp * (0.20f + Mathf.Min(0.20f, pulled * 0.05f)));
                    AddCameraShake(0.36f);
                    AAACanvasHUD.Instance?.PushNotification($"🌌 【空间系·传送吞噬】折跃裂隙牵引 {pulled} 敌并化能为盾！");
                    break;
                }

                case ElementClassId.Yuling:
                {
                    // 【御灵系 · 五行御灵术】（金/木/冰/火/土 5种截然不同的招式！）
                    switch (Save.yulingElement)
                    {
                        case YulingSubElement.Jin:
                            // 无限/小黑流 · 五连追踪御金飞刃!
                            for (int i = -2; i <= 2; i++)
                            {
                                Vector3 sDir = Quaternion.Euler(0f, i * 8f, 0f) * dir;
                                SpawnSpiritBlade(transform.position + Vector3.up * 1.35f + sDir * 1.2f, sDir * 38f, baseDmg * 0.56f, col, 4.0f, 0.35f);
                            }
                            AAACanvasHUD.Instance?.PushNotification(IsTouchControlActive
                                ? "⚔ 【御灵·金】五连玄铁飞刃破空齐射！（再点【御灵】切换五行）"
                                : "⚔ 【御灵·金】五连玄铁飞刃破空齐射！（再按 2 切换五行）");
                            break;

                        case YulingSubElement.Mu:
                        {
                            // 风息/洛竹流 · 巨木灵藤缠绕禁锢 + 生机回复!
                            Vector3 center = AAAEnemyAgent.SnapToTerrain(transform.position + dir * 6.5f);
                            CombatVFXSystem.Instance?.SpawnElementalSpikes(center, 9.0f, 10, col, 4.2f, 2.8f);
                            DealAoEDamage(center, 9.2f, baseDmg * 0.95f, 2.8f, col, false);
                            hp = Mathf.Min(maxHp, hp + maxHp * 0.18f);
                            AAACanvasHUD.Instance?.PushNotification("🌿 【御灵·木】巨木灵藤破土缠绕 2.8 秒，并回复 18% 生命！");
                            break;
                        }

                        case YulingSubElement.ShuiBing:
                        {
                            // 虚淮/玄离流 · 极寒冰锥冻结!
                            Vector3 center = AAAEnemyAgent.SnapToTerrain(transform.position + dir * 7.5f);
                            for (int i = -1; i <= 1; i++)
                            {
                                Vector3 sDir = Quaternion.Euler(0f, i * 10f, 0f) * dir;
                                SpawnSpiritBlade(transform.position + Vector3.up * 1.3f + sDir, sDir * 35f, baseDmg * 0.5f, col, 4.5f, 2.0f);
                            }
                            CombatVFXSystem.Instance?.SpawnElementalSpikes(center, 10.0f, 9, col, 3.8f, 3.0f);
                            DealAoEDamage(center, 10.2f, baseDmg * 1.0f, 3.0f, col, false);
                            for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                            {
                                var e = AAAEnemyAgent.AllAgents[i];
                                if (e != null && !e.isDead && e.faction != "player" && Vector3.Distance(center, e.transform.position) <= 11f)
                                    e.ApplySlow(0.50f, 6.0f);
                            }
                            AAACanvasHUD.Instance?.PushNotification("❄ 【御灵·冰】极寒冰锥封冻敌军 3 秒并深寒减速！");
                            break;
                        }

                        case YulingSubElement.Huo:
                        {
                            // 哪吒/天虎流 · 三昧赤焰焚天!
                            Vector3 center = transform.position + dir * 4.5f;
                            CombatVFXSystem.Instance?.SpawnShockwaveRing(center, 12.2f, col, 0.52f);
                            CombatVFXSystem.Instance?.SpawnHitSparks(center + Vector3.up * 1.2f, col, 42);
                            DealAoEDamage(center, 12.2f, baseDmg * 1.48f, 0.9f, col, false);
                            AddCameraShake(0.42f);
                            AAACanvasHUD.Instance?.PushNotification("🔥 【御灵·火】赤焰火浪轰燃 12m（高倍率爆发并引爆周围火药桶）！");
                            break;
                        }

                        case YulingSubElement.Tu:
                        {
                            // 兆岳/叶子流 · 大地岩刺震击 + 厚重岩盾!
                            CombatVFXSystem.Instance?.SpawnElementalSpikes(transform.position, 9.5f, 10, col, 3.6f, 2.5f);
                            DealAoEDamage(transform.position, 9.8f, baseDmg * 1.05f, 1.4f, col, false);
                            shield = Mathf.Min(maxHp * 0.75f, shield + maxHp * 0.36f);
                            AddCameraShake(0.38f);
                            AAACanvasHUD.Instance?.PushNotification("⛰ 【御灵·土】岩石地刺震飞敌军，凝聚 36% 最大生命玄岩护盾！");
                            break;
                        }
                    }
                    break;
                }

                case ElementClassId.Shengling:
                {
                    // 【生灵系 · 治愈·灵力豪夺】（清凝治愈 + 风息豪夺！）
                    int drained = 0;
                    for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                    {
                        var e = AAAEnemyAgent.AllAgents[i];
                        if (e == null || e.isDead || e.isDowned) continue;
                        if (e.faction == "player" && Vector3.Distance(transform.position, e.transform.position) <= 18f)
                        {
                            e.hp = e.maxHp; // Heal companions!
                            continue;
                        }
                        if (Vector3.Distance(transform.position, e.transform.position) <= 10.8f)
                        {
                            e.ApplySlow(0.72f, 3.2f);
                            CombatVFXSystem.Instance?.SpawnSpiritBeam(e.transform.position + Vector3.up * 1.2f, transform.position + Vector3.up * 1.2f, col, 0.35f);
                            drained++;
                        }
                    }
                    DealAoEDamage(transform.position, 10.8f, baseDmg * 0.85f, 0.5f, col, true);
                    float healPct = Mathf.Min(0.85f, 0.36f + drained * 0.10f);
                    hp = Mathf.Min(maxHp, hp + maxHp * healPct);
                    stamina = Mathf.Min(maxStamina, stamina + 50f);
                    if (Save != null) Save.hunger = Mathf.Min(100f, Save.hunger + 20f);
                    AAACanvasHUD.Instance?.PushNotification($"💚 【生灵系·治愈豪夺】汲取 {drained} 名敌军灵力，回复 {Mathf.RoundToInt(healPct * 100)}% 生命并同步治愈伙伴！");
                    break;
                }

                case ElementClassId.Suoyu:
                {
                    // 【锁御系 · 制灵·八方锁阵】（若水制灵 + 禁制灵阵！）
                    Vector3 center = AAAEnemyAgent.SnapToTerrain(transform.position + dir * 7.2f);
                    CombatVFXSystem.Instance?.SpawnSpiritLockSeal(center, 10.5f, 3.6f);
                    int locked = 0;
                    for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                    {
                        var e = AAAEnemyAgent.AllAgents[i];
                        if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                        if (Vector3.Distance(center, e.transform.position) <= 10.8f)
                        {
                            e.ApplySpiritLock(6.5f, 3.6f); // 3.6s硬禁锢 + 6.5s 40%锁灵易伤!
                            locked++;
                        }
                    }
                    DealAoEDamage(center, 10.8f, baseDmg * 0.92f, 0f, col, false);
                    AAACanvasHUD.Instance?.PushNotification($"⛓ 【锁御系·八方锁阵】封锁 {locked} 名敌军 3.6 秒并挂上「锁灵易伤」(+40%承伤 / 攻击必暴)！");
                    break;
                }

                case ElementClassId.Zaowu:
                {
                    // 【造物系 · 造物·灵体剑傀】（坛九灵体分身 + 画灵仿生！）
                    // Cap at 2 E-summoned clones so screen stays crisp
                    int clones = 0;
                    SpiritConstructAgent oldest = null;
                    for (int i = 0; i < SpiritConstructAgent.All.Count; i++)
                    {
                        var sc = SpiritConstructAgent.All[i];
                        if (sc != null && !sc.isTurret) { clones++; if (oldest == null || sc.lifetime < oldest.lifetime) oldest = sc; }
                    }
                    if (clones >= 2 && oldest != null) Destroy(oldest.gameObject);

                    Vector3 spawnP = AAAEnemyAgent.SnapToTerrain(transform.position + dir * 3.0f);
                    SpiritConstructAgent.SpawnConstruct(spawnP, false, baseDmg * 0.58f, 18f, col);
                    shield = Mathf.Min(maxHp * 0.70f, shield + maxHp * 0.22f);
                    DealAoEDamage(spawnP, 6.2f, baseDmg * 0.72f, 0.6f, col, false);
                    AAACanvasHUD.Instance?.PushNotification("🗿 【造物系·灵体剑傀】无中生有具象化金珀分身（18秒自动冲锋斩敌），并重构 22% 造物护盾！");
                    break;
                }

                case ElementClassId.Xinling:
                {
                    // 【心灵系 · 心灵·傀儡操纵】（阿赫招牌傀儡术：策反敌人自相残杀！）
                    Vector3 center = transform.position + dir * 6.5f;
                    CombatVFXSystem.Instance?.SpawnShockwaveRing(center, 11.5f, col, 0.55f);
                    int charmed = 0;
                    int bossHit = 0;
                    for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                    {
                        var e = AAAEnemyAgent.AllAgents[i];
                        if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                        if (Vector3.Distance(center, e.transform.position) <= 11.8f)
                        {
                            if (charmed < 2 && e.TryApplyMindPuppet(10.0f))
                            {
                                charmed++;
                                CombatVFXSystem.Instance?.SpawnSpiritBeam(transform.position + Vector3.up * 1.6f, e.transform.position + Vector3.up * 1.5f, col, 0.45f);
                                CombatVFXSystem.Instance?.SpawnHitSparks(e.transform.position + Vector3.up * 1.7f, col, 22);
                            }
                            else if (e.role == BotRole.WorldBoss)
                            {
                                bossHit++;
                                e.ApplyStun(2.2f);
                                float bd = e.TakeDamage(baseDmg * 1.85f, "player", e.transform.position - center);
                                AAACanvasHUD.Instance?.SpawnDamageNumber(e.transform.position + Vector3.up * 2.6f, Mathf.RoundToInt(bd), true);
                            }
                            else
                            {
                                e.ApplySlow(0.55f, 4.0f);
                            }
                        }
                    }
                    DealAoEDamage(center, 11.8f, baseDmg * 0.78f, 0.5f, col, false);
                    if (charmed > 0)
                        AAACanvasHUD.Instance?.PushNotification($"👁 【心灵系·傀儡操纵】成功策反 {charmed} 名敌人化为傀儡倒戈 10 秒，互相厮杀！");
                    else if (bossHit > 0)
                        AAACanvasHUD.Instance?.PushNotification("👁 【心灵系·精神震慑】对世界首领造成双倍精神穿刺重创并眩晕 2.2 秒！");
                    else
                        AAACanvasHUD.Instance?.PushNotification("👁 【心灵系·精神涟漪】释放绯紫心念冲击震慑周围目标！");
                    break;
                }
            }
            domainCharge = Mathf.Min(100f, domainCharge + 18f);
        }

        /// <summary>
        /// 《罗小黑战记》官方六大灵质系别 [Q] 终极奥义实现（严守官方设定：仅空间系拥有真正的「领域」！）
        /// </summary>
        public void UnleashEntityDomainQ()
        {
            if (isDowned || (domainCharge < 100f && !devGodMode))
            {
                AAACanvasHUD.Instance?.PushNotification("灵力奥义未满 100%（四段连招、战技与极限闪避可极速充能！）");
                return;
            }
            domainCharge = 0f;
            activeDomainClass = Save.elementClass;
            Color col = GameCatalog.GetClassColor(Save.elementClass, Save.yulingElement);
            if (_activeDomainObj != null) Destroy(_activeDomainObj);
            AAAAudioEngine.Instance?.PlayDomain();
            AddCameraShake(0.58f);

            switch (Save.elementClass)
            {
                case ElementClassId.Kongjian:
                    // 空间系独有：真正的「灵质空间·绝对领域展开」！
                    domainActiveLeft = 12f;
                    _domainTickTimer = 0.2f;
                    _activeDomainObj = CombatVFXSystem.Instance?.SpawnTrueSpatialDomain(transform.position, 22f, 12f);
                    stamina = maxStamina;
                    skillECooldown = 0f;
                    AAACanvasHUD.Instance?.PushNotification("🌌 【空间系·绝对领域展开】22m 灵质空间主宰降临（敌军减速55% / 裂隙穿刺 / 自身零耐力高频瞬移）！");
                    break;

                case ElementClassId.Yuling:
                    // 御灵系：五行归元·万刃天倾（环境御灵天陨风暴，非领域）
                    domainActiveLeft = 9f;
                    _domainTickTimer = 0.15f;
                    _activeDomainObj = CombatVFXSystem.Instance?.SpawnEntityDomain(transform.position, 20f, col, 9f);
                    AAACanvasHUD.Instance?.PushNotification("⚔ 【御灵系·五行归元】调动天地金木水火土灵力，9 秒万刃天倾轰炸战场！");
                    break;

                case ElementClassId.Shengling:
                    // 生灵系：生灵强化·破限觉醒（肉身极限爆发，非领域）
                    shenglingAwakenLeft = 12f;
                    domainActiveLeft = 0f;
                    hp = Mathf.Min(maxHp, hp + maxHp * 0.50f);
                    stamina = maxStamina;
                    if (Save != null) Save.hunger = 100f;
                    CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 14f, col, 0.6f);
                    DealAoEDamage(transform.position, 12f, 55f + GameCatalog.GetTotalAttackBonus(Save) * 1.4f, 1.2f, col, false);
                    AAACanvasHUD.Instance?.PushNotification("💚 【生灵系·破限觉醒】12 秒肉身强化开启（攻+65% / 减伤40% / 移速+35% / 普攻吸血18%）！");
                    break;

                case ElementClassId.Suoyu:
                    // 锁御系：灵御天罗·万锁镇魂（6座悬浮法宝飞轮封锁阵）
                    domainActiveLeft = 10f;
                    _domainTickTimer = 0.25f;
                    _activeDomainObj = CombatVFXSystem.Instance?.SpawnSuoyuFloatingRelics(transform.position, 20f, 10f);
                    for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                    {
                        var e = AAAEnemyAgent.AllAgents[i];
                        if (e != null && !e.isDead && e.faction != "player" && Vector3.Distance(transform.position, e.transform.position) <= 20.5f)
                            e.ApplySpiritLock(8.0f, 2.5f);
                    }
                    AAACanvasHUD.Instance?.PushNotification("⛓ 【锁御系·灵御天罗】6 座法宝飞轮升空封锁 20m 战场，持续发射封灵射线镇压敌军！");
                    break;

                case ElementClassId.Zaowu:
                {
                    // 造物系：万象造物·百器兵团（3 剑傀 + 1 玄金灵炮 + 65% 超级护盾！）
                    domainActiveLeft = 0f;
                    float cDmg = 28f + GameCatalog.GetTotalAttackBonus(Save) * 0.72f + Save.level * 6f;
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * (Mathf.PI * 2f / 3f);
                        Vector3 cp = AAAEnemyAgent.SnapToTerrain(transform.position + new Vector3(Mathf.Cos(a) * 3.8f, 0f, Mathf.Sin(a) * 3.8f));
                        SpiritConstructAgent.SpawnConstruct(cp, false, cDmg, 14f, col);
                    }
                    Vector3 tp = AAAEnemyAgent.SnapToTerrain(transform.position + transform.forward * 4.5f);
                    SpiritConstructAgent.SpawnConstruct(tp, true, cDmg * 1.15f, 14f, new Color(1f, 0.85f, 0.30f));
                    shield = Mathf.Min(maxHp, shield + maxHp * 0.65f);
                    AAACanvasHUD.Instance?.PushNotification("🗿 【造物系·百器兵团】具象化 3 具灵体剑傀 + 1 座玄金灵炮齐射 14 秒，附赠 65% 超级护盾！");
                    break;
                }

                case ElementClassId.Xinling:
                {
                    // 心灵系：心灵潮汐·万念崩毁（22m 大规模傀儡策反 + 持续精神崩毁）
                    domainActiveLeft = 10f;
                    _domainTickTimer = 0.35f;
                    _activeDomainObj = CombatVFXSystem.Instance?.SpawnEntityDomain(transform.position, 22f, col, 10f);
                    int massCharmed = 0;
                    for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                    {
                        var e = AAAEnemyAgent.AllAgents[i];
                        if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                        if (Vector3.Distance(transform.position, e.transform.position) <= 22f)
                        {
                            if (massCharmed < 4 && e.TryApplyMindPuppet(12.0f))
                            {
                                massCharmed++;
                                CombatVFXSystem.Instance?.SpawnSpiritBeam(transform.position + Vector3.up * 1.6f, e.transform.position + Vector3.up * 1.6f, col, 0.55f);
                            }
                            else e.ApplySlow(0.40f, 6.0f);
                        }
                    }
                    AAACanvasHUD.Instance?.PushNotification($"👁 【心灵系·万念崩毁】22m 精神潮汐瞬间策反 {massCharmed} 名傀儡混战，并重创其余敌军心智！");
                    break;
                }
            }
        }

        private void TryWeaponHarvestCollectibles(Vector3 origin, float radius)
        {
            float rSqr = radius * radius;
            for (int i = 0; i < CollectibleItemNode.All.Count; i++)
            {
                var node = CollectibleItemNode.All[i];
                if (node == null || node.isCollected) continue;
                Vector3 diff = node.transform.position - origin;
                float horizSqr = diff.x * diff.x + diff.z * diff.z;
                float maxVert = node.isTreeFruit ? 6.2f : 3.2f;
                if (horizSqr <= rSqr && Mathf.Abs(diff.y) <= maxVert)
                {
                    node.TryCollect(this, true);
                }
            }

            // BOTW Woodcutting: chop nearest standing tree within blade/axe reach!
            ChoppableTreeNode nearestTree = null;
            float bestTreeSqr = (radius + 0.6f) * (radius + 0.6f);
            for (int i = 0; i < ChoppableTreeNode.All.Count; i++)
            {
                var tree = ChoppableTreeNode.All[i];
                if (tree == null || tree.isFelled) continue;
                Vector3 diff = tree.transform.position - origin;
                if (Mathf.Abs(diff.y) > 4.2f) continue;
                float horizSqr = diff.x * diff.x + diff.z * diff.z;
                if (horizSqr < bestTreeSqr) { bestTreeSqr = horizSqr; nearestTree = tree; }
            }
            if (nearestTree != null)
            {
                // Heavy Axe (5) & Greatsword (2) chop twice as fast!
                int chopDmg = (Save != null && (Save.weaponId == 5 || Save.weaponId == 2)) ? 2 : 1;
                nearestTree.TakeChopHit(this, transform.position, chopDmg);
            }
        }

        public void TriggerInteract()
        {
            if (isDowned)
            {
                TrySelfReviveWithSpiritOrStones();
                return;
            }
            if (TryExecuteFinisher()) return;

            foreach (var a in AAAEnemyAgent.AllAgents)
            {
                if (a.isDowned && a.faction == "player" && Vector3.Distance(transform.position, a.transform.position) < 6f)
                {
                    a.isDowned = false;
                    a.hp = a.maxHp * 0.8f;
                    Save.spiritStones += 25;
                    AAAAudioEngine.Instance?.PlayChime();
                    AAACanvasHUD.Instance?.PushNotification($"成功拉起复活伙伴【{a.agentName}】(+25灵石)！");
                    return;
                }
            }

            // 1. BOTW Wild Foraging (Tree Apples, Honeycombs, Ground Mushrooms, Berries, Herbs, Fish & Ore!)
            CollectibleItemNode nearestNode = FindNearestCollectible(3.9f);
            if (nearestNode != null)
            {
                nearestNode.TryCollect(this, false);
                return;
            }

            // 2. BOTW 3D Tripod Campfire Cooking Pot!
            CookingPotStation nearestPot = FindNearestCookingPot(4.4f);
            if (nearestPot != null)
            {
                AAACanvasHUD.Instance?.OpenCookingModal(nearestPot);
                return;
            }

            // 3. Check nearby Town Merchants / Guild Master / Innkeeper / Villagers!
            for (int i = 0; i < TownNpcAgent.All.Count; i++)
            {
                var npc = TownNpcAgent.All[i];
                if (npc != null && (transform.position - npc.transform.position).sqrMagnitude < 21f)
                {
                    AAACanvasHUD.Instance?.OpenTownNpcService(npc);
                    return;
                }
            }

            for (int i = 0; i < SpiritBrazier.All.Count; i++)
            {
                var bz = SpiritBrazier.All[i];
                if (bz != null && !bz.isIgnited && (transform.position - bz.transform.position).sqrMagnitude < 36f)
                {
                    bz.SetIgnited(true);
                    if (!Save.ignitedBraziers.Contains(bz.brazierId)) Save.ignitedBraziers.Add(bz.brazierId);
                    Save.gold += 120;
                    Save.spiritStones += 60;
                    GrantXp(120f);
                    hp = maxHp;
                    stamina = maxStamina;
                    domainCharge = Mathf.Min(100f, domainCharge + 35f);
                    CombatVFXSystem.Instance?.SpawnShockwaveRing(bz.transform.position + Vector3.up * 0.4f, 9f, new Color(2.4f, 1.1f, 0.25f), 0.6f);
                    AAAAudioEngine.Instance?.PlayChime();
                    AAACanvasHUD.Instance?.PushNotification($"✦ 点燃古迹篝火【{bz.brazierName}】({Save.ignitedBraziers.Count}/5)！+120 金币 · 生命耐力全满！");
                    SaveNow();
                    return;
                }
            }

            for (int i = 0; i < SpiritTreasure.All.Count; i++)
            {
                var tr = SpiritTreasure.All[i];
                if (tr != null && !tr.collected && (transform.position - tr.WorldPos).sqrMagnitude < 36f)
                {
                    if (tr.IsLocked)
                    {
                        string lockMsg = tr.lockType == TreasureLockType.Archery
                            ? $"❖ 宝箱【{tr.treasureName}】被箭道机关封印，请用弓箭射中附近箭靶解封！"
                            : tr.lockType == TreasureLockType.IceSeal
                                ? $"❖ 宝箱【{tr.treasureName}】被玄冰封印，请用火焰箭或火系灵技融化坚冰！"
                                : $"❖ 宝箱【{tr.treasureName}】被营地守卫封印，请先击败附近营地怪物！";
                        AAACanvasHUD.Instance?.PushNotification(lockMsg);
                        return;
                    }
                    tr.SetCollected(true);
                    if (!Save.collectedTreasures.Contains(tr.treasureId)) Save.collectedTreasures.Add(tr.treasureId);
                    Save.gold += 150;
                    Save.ironOre += 1;
                    Save.spiritStones += 70;
                    Archery?.AddArrows(ArrowType.Fire, 2);
                    Archery?.AddArrows(ArrowType.Ice, 2);
                    Archery?.AddArrows(ArrowType.Shock, 2);
                    Archery?.AddArrows(ArrowType.Water, 2);
                    Archery?.AddArrows(ArrowType.Bomb, 1);
                    domainCharge = Mathf.Min(100f, domainCharge + 30f);
                    CombatVFXSystem.Instance?.SpawnShockwaveRing(tr.WorldPos, 7f, new Color(2.4f, 2.0f, 0.35f), 0.55f);
                    AAAAudioEngine.Instance?.PlayChime();
                    AAACanvasHUD.Instance?.PushNotification($"✦ 开启宝箱【{tr.treasureName}】({Save.collectedTreasures.Count}/{Mathf.Max(1, SpiritTreasure.All.Count)})：+150 金币 · +1 精铁矿 · 箭矢补给！");
                    SaveNow();
                    return;
                }
            }

            for (int i = 0; i < SpiritWaypoint.All.Count; i++)
            {
                var wp = SpiritWaypoint.All[i];
                if (wp != null && (transform.position - wp.WorldPos).sqrMagnitude < 56.25f)
                {
                    if (!Save.unlockedWaypoints.Contains(wp.waypointId))
                    {
                        Save.unlockedWaypoints.Add(wp.waypointId);
                        wp.SetUnlocked(true);
                        Save.gold += 80;
                        Save.spiritStones += 45;
                        stamina = maxStamina;
                        domainCharge = Mathf.Min(100f, domainCharge + 25f);
                        GrantXp(80f);
                        CombatVFXSystem.Instance?.SpawnShockwaveRing(wp.WorldPos + Vector3.up * 0.4f, 13f, new Color(0.24f, 2.2f, 1.85f), 0.65f);
                        AAAAudioEngine.Instance?.PlayChime();
                        AAACanvasHUD.Instance?.PushNotification($"◈ 传送锚点【{wp.waypointName}】解锁成功（{Save.unlockedWaypoints.Count}/{SpiritWaypoint.All.Count}）！+80金币 · 按 [M] 随时传送！");
                        SaveNow();
                    }
                    else
                    {
                        AAACanvasHUD.Instance?.ToggleMap();
                    }
                    return;
                }
            }
        }

        public bool DealAoEDamage(Vector3 center, float radius, float dmg, float stun, Color color, bool spawnRing, float poiseDmg = 24f, bool applyAura = true)
        {
            if (spawnRing) CombatVFXSystem.Instance?.SpawnShockwaveRing(center, radius, color, 0.45f);
            bool anyHit = false;

            // Ignite any Explosive Fire Barrels caught inside melee/skill AoE!
            for (int b = 0; b < ExplosiveBarrel.All.Count; b++)
            {
                var barrel = ExplosiveBarrel.All[b];
                if (barrel != null && !barrel.isExploded && !barrel.isIgnited && Vector3.Distance(center, barrel.transform.position) <= radius + 1.2f)
                {
                    barrel.Ignite(0.12f);
                    anyHit = true;
                }
            }
            ElementAuraId playerAura = applyAura && Save != null
                ? GameCatalog.GetAuraFromPlayer(Save.elementClass, Save.yulingElement)
                : ElementAuraId.None;

            for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
            {
                var e = AAAEnemyAgent.AllAgents[i];
                if (e.isDead || e.isDowned || e.faction == "player") continue;
                if (Save.race == RaceId.WolfYaoguai && e.race == RaceId.WolfYaoguai) continue;
                if (Vector3.Distance(center, e.transform.position) <= radius + (e.role == BotRole.WorldBoss ? 2.4f : 0.8f))
                {
                    // Official System Passive Crits & Derived Attributes + Canonical Counter Evaluation + Style Multiplier:
                    float extraCrit = Save.elementClass == ElementClassId.Xinling ? 0.15f
                        : (Save.elementClass == ElementClassId.Yuling && Save.yulingElement == YulingSubElement.Jin) ? 0.12f : 0f;
                    bool suoyuBonus = Save.elementClass == ElementClassId.Suoyu && (e.IsStunned || e.IsSpiritLocked);
                    bool crit = devOneHitKill || suoyuBonus || HasCounterSlashReady || Random.value < (GameCatalog.GetDerivedCritChance(Save) + extraCrit);
                    float finalMult = (suoyuBonus ? 1.45f : 1.0f) * StyleDamageMultiplier;
                    float critMult = GameCatalog.GetDerivedCritDamageMult(Save);
                    float effectiveDmg = devOneHitKill ? 99999f : (crit ? dmg * critMult : dmg) * finalMult;
                    float dealt = e.TakeDamageWithAttribute(effectiveDmg, "player", e.transform.position - center, Save.elementClass, Save.yulingElement, out var matchup);
                    if (stun > 0f) e.ApplyStun(stun);
                    if (Save.elementClass == ElementClassId.Yuling && Save.yulingElement == YulingSubElement.ShuiBing) e.ApplySlow(0.65f, 1.8f);
                    if (crit && Save.elementClass == ElementClassId.Shengling) stamina = Mathf.Min(maxStamina, stamina + 12f);
                    if (dealt > 0f)
                    {
                        anyHit = true;
                        e.ApplyPoiseDamage(poiseDmg, center);
                        if (applyAura && playerAura != ElementAuraId.None)
                        {
                            e.ApplyElementalAura(playerAura, effectiveDmg, this, out var reaction);
                            if (reaction.IsTriggered) AddStyleScore(14f);
                        }
                        AddStyleScore(crit ? 9f : 6f);
                        string prefix = matchup.isAdvantage ? $"⚡{matchup.tag} " : (matchup.isResisted ? "抵抗 " : "");
                        Color? numCol = matchup.isAdvantage ? matchup.color : (matchup.isResisted ? (Color?)matchup.color : null);
                        CombatVFXSystem.Instance?.SpawnHitSparks(e.transform.position + Vector3.up * 1.2f, crit ? new Color(1f, 0.88f, 0.2f) : color, crit ? 28 : 16);
                        AAACanvasHUD.Instance?.SpawnDamageNumber(e.transform.position + Vector3.up * 2.2f, Mathf.RoundToInt(dealt), crit, prefix, numCol);
                        AAACanvasHUD.Instance?.RegisterCombatHit(crit);
                        AAAAudioEngine.Instance?.PlayHit(crit);
                    }
                }
            }
            if (anyHit) combatExitTimer = 120f;
            return anyHit;
        }

        private void SpawnSpiritBlade(Vector3 origin, Vector3 velocity, float dmg, Color color, float aoe, float stun)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = origin;
            go.transform.rotation = Quaternion.LookRotation(velocity);
            go.transform.localScale = new Vector3(0.18f, 0.14f, 1.85f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.color = color * 2.8f;
            go.GetComponent<Renderer>().material = mat;

            var proj = go.AddComponent<SpiritBladeProjectile>();
            proj.velocity = velocity;
            proj.damage = dmg;
            proj.aoeRadius = aoe;
            proj.stunSec = stun;
            proj.color = color;
            proj.owner = this;
        }

        private AAAEnemyAgent FindNearestHostile(float maxDist)
        {
            AAAEnemyAgent best = null;
            float bestD = maxDist;
            for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
            {
                var e = AAAEnemyAgent.AllAgents[i];
                if (e.isDead || e.isDowned || e.faction == "player") continue;
                float d = Vector3.Distance(transform.position, e.transform.position);
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        private void UpdateDomainBossStrongholds(float dt, bool inSafe)
        {
            if (domainActiveLeft > 0f)
            {
                domainActiveLeft -= dt;
                _domainTickTimer -= dt;
                if (_domainTickTimer <= 0f)
                {
                    Vector3 domCenter = _activeDomainObj != null ? _activeDomainObj.transform.position : transform.position;
                    float tickDmg = 34f + GameCatalog.GetTotalAttackBonus(Save) * 0.65f + Save.level * 7f;

                    if (activeDomainClass == ElementClassId.Kongjian)
                    {
                        _domainTickTimer = 0.75f;
                        Color kc = GameCatalog.GetClassColor(ElementClassId.Kongjian);
                        for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                        {
                            var e = AAAEnemyAgent.AllAgents[i];
                            if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                            if (Vector3.Distance(domCenter, e.transform.position) <= 22.5f)
                            {
                                e.ApplySlow(0.45f, 1.2f);
                                Vector3 riftTop = e.transform.position + new Vector3(Random.Range(-1.5f, 1.5f), 8.5f, Random.Range(-1.5f, 1.5f));
                                CombatVFXSystem.Instance?.SpawnSpiritBeam(riftTop, e.transform.position + Vector3.up * 1.0f, kc, 0.28f);
                            }
                        }
                        DealAoEDamage(domCenter, 22.0f, tickDmg * 1.15f, 0.25f, kc, false);
                    }
                    else if (activeDomainClass == ElementClassId.Yuling)
                    {
                        _domainTickTimer = 0.70f;
                        // Cycle all 5 WuXing colors on sky-rain strikes!
                        YulingSubElement rainSub = (YulingSubElement)(Mathf.FloorToInt(Time.time * 2f) % 5);
                        Color yc = GameCatalog.GetYulingSubColor(rainSub);
                        int strikes = 0;
                        for (int i = 0; i < AAAEnemyAgent.AllAgents.Count && strikes < 5; i++)
                        {
                            var e = AAAEnemyAgent.AllAgents[i];
                            if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                            if (Vector3.Distance(domCenter, e.transform.position) <= 20.5f)
                            {
                                Vector3 skyStart = e.transform.position + new Vector3(Random.Range(-2f, 2f), 14f, Random.Range(-2f, 2f));
                                CombatVFXSystem.Instance?.SpawnSpiritBeam(skyStart, e.transform.position + Vector3.up * 0.8f, yc, 0.30f);
                                CombatVFXSystem.Instance?.SpawnShockwaveRing(e.transform.position, 4.5f, yc, 0.35f);
                                strikes++;
                            }
                        }
                        DealAoEDamage(domCenter, 20.5f, tickDmg * 1.22f, 0.25f, yc, strikes == 0);
                    }
                    else if (activeDomainClass == ElementClassId.Suoyu)
                    {
                        _domainTickTimer = 0.75f;
                        Color sc = GameCatalog.GetClassColor(ElementClassId.Suoyu);
                        for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                        {
                            var e = AAAEnemyAgent.AllAgents[i];
                            if (e == null || e.isDead || e.isDowned || e.faction == "player") continue;
                            if (Vector3.Distance(domCenter, e.transform.position) <= 20.5f)
                            {
                                e.ApplySpiritLock(2.5f, 0.35f);
                                Vector3 relicTop = domCenter + Quaternion.Euler(0f, i * 60f + Time.time * 48f, 0f) * new Vector3(10f, 5.2f, 0f);
                                CombatVFXSystem.Instance?.SpawnSpiritBeam(relicTop, e.transform.position + Vector3.up * 1.1f, sc, 0.32f);
                            }
                        }
                        DealAoEDamage(domCenter, 20.5f, tickDmg * 1.05f, 0f, sc, false);
                    }
                    else if (activeDomainClass == ElementClassId.Xinling)
                    {
                        _domainTickTimer = 0.85f;
                        Color xc = GameCatalog.GetClassColor(ElementClassId.Xinling);
                        for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
                        {
                            var e = AAAEnemyAgent.AllAgents[i];
                            if (e == null || e.isDead || e.isDowned || e.faction == "player" || e.IsCharmed) continue;
                            if (Vector3.Distance(domCenter, e.transform.position) <= 22f) e.ApplySlow(0.42f, 1.5f);
                        }
                        DealAoEDamage(domCenter, 22f, tickDmg * 1.10f, 0.2f, xc, true);
                    }
                }
            }

            if (isBossMode)
            {
                bossModeLeft -= dt;
                if (bossModeLeft <= 0f) EndBossMode(true);
            }
            else if (!inSafe && !isDowned && !bossInviteActive)
            {
                _bossInviteCountdown -= dt;
                if (_bossInviteCountdown <= 0f)
                {
                    _bossInviteCountdown = 95f;
                    bossInviteActive = true;
                    bossInviteExpire = Time.time + 16f;
                }
            }
            if (bossInviteActive && Time.time > bossInviteExpire) bossInviteActive = false;

            bool ownedTerrNow = false;
            for (int si = 0; si < FactionStronghold.All.Count; si++)
            {
                var sh = FactionStronghold.All[si];
                if (sh != null && Vector3.Distance(transform.position, sh.transform.position) <= sh.radius && !isDowned)
                {
                    if (sh.ownerFaction == "player")
                    {
                        ownedTerrNow = true;
                        hp = Mathf.Min(maxHp, hp + 14f * dt);
                    }
                    else
                    {
                        bool enemyNear = false;
                        for (int ai = 0; ai < AAAEnemyAgent.AllAgents.Count; ai++)
                        {
                            var a = AAAEnemyAgent.AllAgents[ai];
                            if (!a.isDead && !a.isDowned && a.faction != "player" && Vector3.Distance(a.transform.position, sh.transform.position) <= sh.radius + 4f)
                            { enemyNear = true; break; }
                        }
                        if (!enemyNear)
                        {
                            sh.captureProgress = Mathf.Min(100f, sh.captureProgress + 28f * dt);
                            if (sh.captureProgress >= 100f)
                            {
                                sh.ownerFaction = "player";
                                sh.ownerName = $"{Save.nickname}的势力";
                                sh.UpdateVisuals();
                                CombatVFXSystem.Instance?.SpawnShockwaveRing(sh.transform.position, sh.radius, new Color(0.25f, 2.2f, 1.4f), 0.7f);
                                AAAAudioEngine.Instance?.PlayChime();
                                AAACanvasHUD.Instance?.PushNotification($"🚩 势力据点【{sh.strongholdName}】占领成功！领地内享持续回血增益！");
                            }
                        }
                    }
                }
            }
            IsInOwnedTerritory = ownedTerrNow;
        }

        private CollectibleItemNode FindNearestCollectible(float maxHorizDist)
        {
            Vector3 p = transform.position;
            float bestSqr = maxHorizDist * maxHorizDist;
            CollectibleItemNode best = null;
            for (int i = 0; i < CollectibleItemNode.All.Count; i++)
            {
                var node = CollectibleItemNode.All[i];
                if (node == null || node.isCollected) continue;
                Vector3 d = node.WorldPos - p;
                float maxVert = node.isTreeFruit ? 5.8f : 3.0f;
                if (Mathf.Abs(d.y) > maxVert) continue;
                float sqr = d.x * d.x + d.z * d.z;
                if (sqr < bestSqr) { bestSqr = sqr; best = node; }
            }
            return best;
        }

        private CookingPotStation FindNearestCookingPot(float maxDist)
        {
            Vector3 p = transform.position;
            float bestSqr = maxDist * maxDist;
            CookingPotStation best = null;
            for (int i = 0; i < CookingPotStation.All.Count; i++)
            {
                var pot = CookingPotStation.All[i];
                if (pot == null) continue;
                float sqr = (pot.WorldPos - p).sqrMagnitude;
                if (sqr < bestSqr) { bestSqr = sqr; best = pot; }
            }
            return best;
        }

        private void ScanNearbyInteractable()
        {
            NearbyInteractLabel = "";
            NearbyCookingPot = null;
            if (isDowned)
            {
                NearbyInteractLabel = IsTouchControlActive ? "✦ 灵力复苏自救（或点攻击键）" : "[F / 左键] 灵力复苏自救";
                return;
            }
            var finisherTarget = TryFindFinisherTarget(4.8f);
            if (finisherTarget != null)
            {
                NearbyInteractLabel = IsTouchControlActive
                    ? $"✦ 【{finisherTarget.agentName}】已破防！点攻击键发动处决！"
                    : $"[左键 / F] ★ 破防处决 · {finisherTarget.agentName}";
                return;
            }
            Vector3 p = transform.position;
            for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
            {
                var a = AAAEnemyAgent.AllAgents[i];
                if (a != null && a.isDowned && a.faction == "player" && (p - a.transform.position).sqrMagnitude < 36f)
                { NearbyInteractLabel = $"[F] 拉起复活 {a.agentName}"; return; }
            }
            var node = FindNearestCollectible(3.9f);
            if (node != null)
            {
                NearbyInteractLabel = node.GetPromptLabel();
                return;
            }
            var pot = FindNearestCookingPot(4.4f);
            if (pot != null)
            {
                NearbyCookingPot = pot;
                NearbyInteractLabel = $"[F] 烹饪锅 · {pot.stationName}（投入食材烹制增益料理）";
                return;
            }
            for (int i = 0; i < TownNpcAgent.All.Count; i++)
            {
                var npc = TownNpcAgent.All[i];
                if (npc != null && (p - npc.transform.position).sqrMagnitude < 21f)
                { NearbyInteractLabel = npc.GetInteractPrompt(); return; }
            }
            for (int i = 0; i < SpiritBrazier.All.Count; i++)
            {
                var bz = SpiritBrazier.All[i];
                if (bz != null && !bz.isIgnited && (p - bz.WorldPos).sqrMagnitude < 36f)
                { NearbyInteractLabel = $"[F] 点燃古迹篝火 · {bz.brazierName}"; return; }
            }
            for (int i = 0; i < SpiritTreasure.All.Count; i++)
            {
                var tr = SpiritTreasure.All[i];
                if (tr != null && !tr.collected && (p - tr.WorldPos).sqrMagnitude < 36f)
                {
                    if (tr.IsLocked)
                    {
                        NearbyInteractLabel = tr.lockType == TreasureLockType.Archery
                            ? $"◆ 射中附近箭靶解锁宝箱 · {tr.treasureName}"
                            : tr.lockType == TreasureLockType.IceSeal
                                ? $"◆ 火焰融化玄冰解锁宝箱 · {tr.treasureName}"
                                : $"◆ 击败营地怪物解锁宝箱 · {tr.treasureName}";
                    }
                    else
                    {
                        NearbyInteractLabel = $"[F] 开启宝箱 · {tr.treasureName}";
                    }
                    return;
                }
            }
            for (int i = 0; i < SpiritWaypoint.All.Count; i++)
            {
                var wp = SpiritWaypoint.All[i];
                if (wp != null && (p - wp.WorldPos).sqrMagnitude < 56.25f)
                {
                    bool u = Save.unlockedWaypoints.Contains(wp.waypointId);
                    string mapHint = IsTouchControlActive ? "点击【地图】传送" : "按 M 传送";
                    NearbyInteractLabel = u ? $"[F] 传送锚点 · {wp.waypointName}（{mapHint}）" : $"[F] 点亮解锁传送锚点 · {wp.waypointName} (+80金币)";
                    return;
                }
            }
            for (int i = 0; i < ExplosiveBarrel.All.Count; i++)
            {
                var b = ExplosiveBarrel.All[i];
                if (b == null || b.isExploded || b.isIgnited) continue;
                Vector3 d = p - b.WorldPos;
                if (d.x * d.x + d.z * d.z < 12.25f && Mathf.Abs(d.y) < 3.0f)
                {
                    NearbyInteractLabel = IsTouchControlActive ? "⚔ 攻击或战技引爆烈焰炸药桶！" : "⚔ [左键挥砍 / E战技] 引爆烈焰炸药桶（连锁轰炸周围怪物！）";
                    return;
                }
            }
            for (int i = 0; i < ChoppableTreeNode.All.Count; i++)
            {
                var tree = ChoppableTreeNode.All[i];
                if (tree == null || tree.isFelled) continue;
                Vector3 d = p - tree.WorldPos;
                if (d.x * d.x + d.z * d.z < 6.25f && Mathf.Abs(d.y) < 3.2f)
                {
                    NearbyInteractLabel = IsTouchControlActive ? $"⚔ 点击攻击键砍伐树木（耐久 {tree.hp}/{tree.maxHp}）" : $"⚔ [左键挥砍] 砍伐树木获取原木柴薪（耐久 {tree.hp}/{tree.maxHp}）";
                    return;
                }
            }
        }

        private static int GetSurfaceSoundType(Vector3 p, float groundY)
        {
            var b = GameCatalog.GetBiome(p);
            if (b == BiomeId.TownHub || b == BiomeId.GatePlaza) return 1;
            if ((b == BiomeId.SnowPeaks || b == BiomeId.GlacierCrown) && groundY > 28f) return 2;
            return 0;
        }

        private static Color GetSurfaceDustColor(Vector3 p, float groundY)
        {
            int surf = GetSurfaceSoundType(p, groundY);
            if (surf == 1) return new Color(0.76f, 0.72f, 0.64f, 0.36f);
            if (surf == 2) return new Color(0.92f, 0.96f, 1.0f, 0.44f);
            return new Color(0.62f, 0.68f, 0.44f, 0.34f);
        }

        private void RespawnAtNearestWaypoint()
        {
            SpiritWaypoint best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < SpiritWaypoint.All.Count; i++)
            {
                var wp = SpiritWaypoint.All[i];
                if (wp == null || !Save.unlockedWaypoints.Contains(wp.waypointId)) continue;
                float d = (transform.position - wp.transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = wp; }
            }
            Vector3 dst = AAAEnemyAgent.SnapToTerrain(best != null ? best.transform.position + Vector3.forward * 3.5f : new Vector3(0f, 12f, 22f));
            if (_cc != null) _cc.enabled = false;
            transform.position = dst + Vector3.up * 0.25f;
            if (_cc != null) _cc.enabled = true;
            isDowned = false; isSwimming = false; isGliding = false; isClimbing = false; _mantleTimer = 0f; downedTimer = 30f; hp = maxHp; stamina = maxStamina;
            CombatVFXSystem.Instance?.SpawnShockwaveRing(dst, 9f, new Color(0.25f, 2.2f, 1.5f), 0.6f);
            AAACanvasHUD.Instance?.PushNotification("石碑无损复活完成（不掉级、不丢进度！）");
        }

        private void SyncLandmarks()
        {
            for (int i = 0; i < SpiritWaypoint.All.Count; i++)
                SpiritWaypoint.All[i].SetUnlocked(Save.unlockedWaypoints.Contains(SpiritWaypoint.All[i].waypointId));
            for (int i = 0; i < SpiritTreasure.All.Count; i++)
                SpiritTreasure.All[i].SetCollected(Save.collectedTreasures.Contains(SpiritTreasure.All[i].treasureId));
            for (int i = 0; i < SpiritBrazier.All.Count; i++)
                SpiritBrazier.All[i].SetIgnited(Save.ignitedBraziers.Contains(SpiritBrazier.All[i].brazierId));
            for (int i = 0; i < EnemyCampZone.All.Count; i++)
            {
                var camp = EnemyCampZone.All[i];
                if (Save.clearedCamps.Contains(camp.campId))
                {
                    camp.isCleared = true;
                    if (camp.rewardChest != null) camp.rewardChest.lockedByCamp = false;
                }
            }
            for (int i = 0; i < ExplorationRing.All.Count; i++)
            {
                var ring = ExplorationRing.All[i];
                if (Save.completedRings.Contains(ring.ringId))
                {
                    ring.completed = true;
                    ring.gameObject.SetActive(false);
                }
            }
        }

        // =================== DEVELOPER MODE COMMANDS ===================
        public void ToggleDevFlight()
        {
            devModeEnabled = true;
            isDevFlying = !isDevFlying;
            if (isDevFlying)
            {
                isGliding = false; isSwimming = false; isClimbing = false; isDowned = false;
                _mantleTimer = 0f; _vy = 0f;
                // Gentle lift-off impulse so hero smoothly detaches from ground!
                if (_cc.enabled && _cc.isGrounded) _cc.Move(Vector3.up * 0.65f);
                CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position + Vector3.up * 0.4f, 6.5f, new Color(0.28f, 0.92f, 1.0f), 0.42f);
                AAAAudioEngine.Instance?.PlaySkill();
                AAACanvasHUD.Instance?.PushNotification($"🕊 开发者飞行模式已开启 [{CurrentDevFlightSpeedName}] · Space上升 / Ctrl下降 / Shift极速 / F3穿墙 / F5变速");
            }
            else
            {
                if (!_cc.enabled)
                {
                    _cc.enabled = true;
                    // Safety clamp above terrain when landing out of underground NoClip!
                    if (Terrain.activeTerrain != null)
                    {
                        float g = Terrain.activeTerrain.SampleHeight(transform.position) + Terrain.activeTerrain.transform.position.y;
                        if (transform.position.y < g + 0.1f)
                        {
                            _cc.enabled = false;
                            transform.position = new Vector3(transform.position.x, g + 0.35f, transform.position.z);
                            _cc.enabled = true;
                        }
                    }
                }
                _vy = -1.5f;
                _rig?.SetGlidingVisual(false, Color.white);
                AAACanvasHUD.Instance?.PushNotification("🕊 开发者飞行模式已关闭，恢复正常重力行动。");
            }
        }

        public void ToggleDevNoClip()
        {
            devModeEnabled = true;
            devNoClip = !devNoClip;
            if (devNoClip && !isDevFlying) ToggleDevFlight();
            else if (!devNoClip && !_cc.enabled) _cc.enabled = true;
            AAACanvasHUD.Instance?.PushNotification(devNoClip ? "👻 开发者穿墙模式 (NoClip) 已开启！可自由穿越山体、城墙与水底！" : "👻 穿墙模式已关闭，恢复碰撞检测。");
        }

        public void ToggleDevGodMode()
        {
            devModeEnabled = true;
            devGodMode = !devGodMode;
            if (devGodMode) { hp = maxHp; stamina = maxStamina; domainCharge = 100f; if (Save != null) Save.hunger = 100f; isDowned = false; }
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification(devGodMode ? "🛡 开发者无敌模式已开启（免伤 / 无限体力与饱食 / 战技零冷却 / 满领域）！" : "🛡 无敌模式已关闭。");
        }

        public void ToggleDevOneHitKill()
        {
            devModeEnabled = true;
            devOneHitKill = !devOneHitKill;
            AAACanvasHUD.Instance?.PushNotification(devOneHitKill ? "⚡ 一击必杀测试模式已开启（每次攻击 99999 伤害）！" : "⚡ 一击必杀已关闭。");
        }

        public void SetDevFlightSpeedTier(int tier)
        {
            devModeEnabled = true;
            devFlightSpeedIndex = Mathf.Clamp(tier, 0, DevFlightSpeeds.Length - 1);
            AAACanvasHUD.Instance?.PushNotification($"🚀 飞行速度已切换为：【{CurrentDevFlightSpeedName}】（按住 Shift 再 ×2.4 倍）");
        }

        public void CycleDevFlightSpeed() => SetDevFlightSpeedTier((devFlightSpeedIndex + 1) % DevFlightSpeeds.Length);

        public void DevGrantResources()
        {
            if (Save == null) return;
            Save.gold += 5000;
            Save.spiritStones += 1500;
            Save.ironOre += 25;
            Save.hpPotions += 10;
            Save.atkTonics += 10;
            hp = maxHp; stamina = maxStamina; Save.hunger = 100f; domainCharge = 100f;
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification("💰 开发者补给：+5000 金币 / +1500 灵石 / +25 精铁矿 / +10 药水与磨刀石，全状态回满！");
            SaveNow();
        }

        public void DevGrantAllBagItems()
        {
            if (Save == null) return;
            for (int i = 0; i < GameCatalog.BagCatalog.Length; i++)
                GameCatalog.AddBagItem(Save, GameCatalog.BagCatalog[i].id, 20);
            Save.wolfFangs += 20;
            Save.monsterPelts += 20;
            Save.ironOre += 20;
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification("🍎 开发者背包补满：所有食材、料理、原木柴薪与矿石全部 +20！");
            SaveNow();
        }

        public void DevUnlockAllGear()
        {
            if (Save == null) return;
            for (int i = 0; i < GameCatalog.WeaponNames.Length; i++)
                if (!Save.ownedWeapons.Contains(i)) Save.ownedWeapons.Add(i);
            for (int i = 0; i < GameCatalog.Outfits.Length; i++)
                if (!Save.ownedOutfits.Contains(i)) Save.ownedOutfits.Add(i);
            Save.weaponUpgradeLevel = 10;
            RecalcStats(true);
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification("⚔ 已解锁全套 6 把武器 + 5 套护甲，武器锻造拉满至 +10！");
            SaveNow();
        }

        public void DevLevelUp(int levels = 5)
        {
            if (Save == null) return;
            Save.level += levels;
            Save.freeAttrPoints += levels * 3;
            RecalcStats(true);
            stamina = maxStamina; Save.hunger = 100f; domainCharge = 100f;
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 10f, new Color(2.4f, 2.0f, 0.35f), 0.55f);
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"⬆ 开发者升级：角色直达 Lv.{Save.level}（+ {levels * 3} 灵质属性点 · 最大生命 {Mathf.CeilToInt(maxHp)}）！");
            SaveNow();
        }

        // ==================== 《罗小黑战记 / 众生之门》原版属性加点与灵质空间 API ====================
        public bool AllocateAttributePoint(int statIndex)
        {
            if (Save == null || Save.freeAttrPoints <= 0) return false;
            switch (statIndex)
            {
                case 0: Save.statVitality++; break;
                case 1: Save.statMight++; break;
                case 2: Save.statSpirit++; break;
                case 3: Save.statAgility++; break;
                case 4: Save.statPerception++; break;
                case 5: Save.statTenacity++; break;
                default: return false;
            }
            Save.freeAttrPoints--;
            Save.totalAllocatedPoints++;
            float oldMaxHp = maxHp;
            float oldMaxSp = maxSpiritEnergy;
            RecalcStats(false);
            if (maxHp > oldMaxHp) hp = Mathf.Min(maxHp, hp + (maxHp - oldMaxHp));
            if (maxSpiritEnergy > oldMaxSp) spiritEnergy = Mathf.Min(maxSpiritEnergy, spiritEnergy + (maxSpiritEnergy - oldMaxSp));
            AAAAudioEngine.Instance?.PlayChime();
            SaveNow();
            return true;
        }

        public void ResetAttributePoints()
        {
            if (Save == null) return;
            int spent = Mathf.Max(0, Save.statVitality - 2) + Mathf.Max(0, Save.statMight - 2) +
                        Mathf.Max(0, Save.statSpirit - 2) + Mathf.Max(0, Save.statAgility - 2) +
                        Mathf.Max(0, Save.statPerception - 2) + Mathf.Max(0, Save.statTenacity - 2);
            Save.statVitality = 2;
            Save.statMight = 2;
            Save.statSpirit = 2;
            Save.statAgility = 2;
            Save.statPerception = 2;
            Save.statTenacity = 2;
            Save.freeAttrPoints += spent;
            Save.totalAllocatedPoints = 0;
            RecalcStats(false);
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"↺ 已免费重置六维属性！返还 {spent} 点自由属性点！");
            SaveNow();
        }

        public void SelectRace(RaceId nextRace)
        {
            if (Save == null) return;
            // Canon lock: protagonist in 《众生之门》 is strictly Human.
            Save.race = RaceId.Human;
            RecalcStats(false);
            if (nextRace != RaceId.Human)
            {
                AAACanvasHUD.Instance?.PushNotification("❖ 原著设定：主角为【人类行者】，不可切换为妖族血脉！");
            }
            SaveNow();
        }

        public void SetInnateAffinity(ElementClassId sys, YulingSubElement ySub)
        {
            if (Save == null) return;
            Save.innateSystem = sys;
            Save.innateYuling = ySub;
            RecalcStats(false);
            AAAAudioEngine.Instance?.PlaySkill();
            string tag = sys == ElementClassId.Yuling ? $"御灵·{GameCatalog.GetYulingSubName(ySub)}" : GameCatalog.GetClassName(sys);
            AAACanvasHUD.Instance?.PushNotification($"✦ 先天灵质共鸣锁定为【{tag}】：伤害 +20% / 灵力消耗 -20%！");
            SaveNow();
        }

        public bool TryAwakenDualSpiritSpace()
        {
            if (Save == null) return false;
            if (Save.hasDualSpiritSpace)
            {
                AAACanvasHUD.Instance?.PushNotification("◈ 你已觉醒罗小黑/玄离同款【双灵质空间】！");
                return true;
            }
            if (Save.level < 3 && Save.spiritStones < 120)
            {
                AAACanvasHUD.Instance?.PushNotification("❖ 觉醒双灵质空间需达到 Lv.3 或消耗 120 灵石（先收集灵石或升至3级即可觉醒）！");
                return false;
            }
            if (Save.level < 3) Save.spiritStones -= 120;
            Save.hasDualSpiritSpace = true;
            RecalcStats(true);
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 14f, new Color(0.32f, 2.2f, 2.4f), 0.7f);
            AAAAudioEngine.Instance?.PlayLevelUp();
            AAACanvasHUD.Instance?.PushNotification("🌌 觉醒罕见【双灵质空间】！化解属性冲突，灵力上限+45，全灵术威力 +12%！");
            SaveNow();
            return true;
        }

        public void CycleDualYulingElement()
        {
            if (Save == null) return;
            Save.dualYuling = (YulingSubElement)(((int)Save.dualYuling + 1) % 5);
            AAAAudioEngine.Instance?.PlaySkill();
            AAACanvasHUD.Instance?.PushNotification($"◈ 副灵质空间属性切换为：【{GameCatalog.GetYulingSubName(Save.dualYuling)}】");
            SaveNow();
        }

        public void DevUnlockAllWaypoints()
        {
            if (Save == null) return;
            int unlocked = 0;
            for (int i = 0; i < SpiritWaypoint.All.Count; i++)
            {
                var wp = SpiritWaypoint.All[i];
                if (wp == null) continue;
                if (!Save.unlockedWaypoints.Contains(wp.waypointId)) Save.unlockedWaypoints.Add(wp.waypointId);
                wp.SetUnlocked(true);
                unlocked++;
            }
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"📍 开发者解锁：全境 {unlocked} 座传送锚点已全部激活！按 [M] 任意传送！");
            SaveNow();
        }

        public void DevClearNearbyEnemies(float radius = 65f)
        {
            int cleared = 0;
            for (int i = 0; i < AAAEnemyAgent.AllAgents.Count; i++)
            {
                var e = AAAEnemyAgent.AllAgents[i];
                if (e == null || e.isDead || e.faction == "player") continue;
                if (Vector3.Distance(transform.position, e.transform.position) <= radius)
                {
                    e.TakeDamage(99999f, "player", e.transform.position - transform.position);
                    cleared++;
                }
            }
            CombatVFXSystem.Instance?.SpawnShockwaveRing(transform.position, 22f, new Color(0.95f, 0.35f, 0.45f), 0.5f);
            AAACanvasHUD.Instance?.PushNotification($"💀 开发者清场：已瞬间清除周围 {radius:F0}m 内 {cleared} 名敌人！");
        }

        public void DevSpawnFreeCampfirePot()
        {
            if (Save == null) return;
            GameCatalog.AddBagItem(Save, ItemId.Firewood, 3);
            bool prevFly = isDevFlying;
            if (isDevFlying) isDevFlying = false;
            bool ok = BuildPortableCampfirePot();
            isDevFlying = prevFly;
            if (!ok) GameCatalog.AddBagItem(Save, ItemId.Firewood, -3);
        }

        public void DevTeleportTo(string placeName, float x, float z, float? overrideY = null, bool enableFlightAfter = false)
        {
            devModeEnabled = true;
            Vector3 dst;
            if (overrideY.HasValue)
                dst = new Vector3(x, overrideY.Value, z);
            else
                dst = AAAEnemyAgent.SnapToTerrain(new Vector3(x, 0f, z)) + Vector3.up * (isDevFlying ? 14f : 0.4f);

            bool wasCc = _cc.enabled;
            _cc.enabled = false;
            transform.position = dst;
            if (!devNoClip) _cc.enabled = wasCc || true;

            isDowned = false; isSwimming = false; isGliding = false; isClimbing = false; _mantleTimer = 0f; _vy = 0f;
            if (enableFlightAfter && !isDevFlying) ToggleDevFlight();
            _lastAnnouncedBiome = GameCatalog.GetBiome(dst);
            CombatVFXSystem.Instance?.SpawnShockwaveRing(dst, 10f, new Color(0.28f, 0.92f, 1.0f), 0.55f);
            AAAAudioEngine.Instance?.PlayChime();
            AAACanvasHUD.Instance?.PushNotification($"✈ 开发者直飞抵达：【{placeName}】 ({Mathf.RoundToInt(dst.x)}, {Mathf.RoundToInt(dst.y)}, {Mathf.RoundToInt(dst.z)})");
            SaveNow();
        }

        public void SaveNow()
        {
            if (suppressSaveWrite || Save == null) return;
            Save.lastPosition = transform.position;
            GameCatalog.WriteSave(Save);
        }

        private void UpdateLockReticle()
        {
            // Keep single crisp 2D AAACanvasHUD._lockReticle; disable duplicate 3D wireframe ring
            if (_lockReticleGo != null && _lockReticleGo.activeSelf) _lockReticleGo.SetActive(false);
        }

        private void OnDisable()
        {
            Time.timeScale = 1f;
            if (_lockReticleGo != null) _lockReticleGo.SetActive(false);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (_lockReticleGo != null) Destroy(_lockReticleGo);
            if (_lockReticleMat != null) Destroy(_lockReticleMat);
        }

        private void OnApplicationQuit()
        {
            Time.timeScale = 1f;
            SaveNow();
        }
    }
}
