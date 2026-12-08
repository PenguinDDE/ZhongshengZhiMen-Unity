using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ZhongshengZhiMen
{
    public enum RaceId
    {
        Human = 0,
        CatYaoguai = 1,
        WolfYaoguai = 2,
        SpiritElf = 3
    }

    public enum ElementClassId
    {
        Kongjian = 0,  // 空间系（最稀有：传送、吞噬、置换、唯一真·领域）
        Yuling = 1,    // 御灵系（五行：金/木/水冰/火/土）
        Shengling = 2, // 生灵系（治愈、身体强化、豪夺、幻化）
        Suoyu = 3,     // 锁御系（制灵、灵锁禁制、灵御法宝）
        Zaowu = 4,     // 造物系（无中生有、灵体分身、画灵仿生）
        Xinling = 5    // 心灵系（傀儡操纵、读心洞察、精神震慑）
    }

    public enum YulingSubElement
    {
        Jin = 0,       // 金（无限/小黑：御金飞刃）
        Mu = 1,        // 木（风息/洛竹：巨木灵藤缠绕）
        ShuiBing = 2,  // 水·冰（虚淮/玄离/阿根：极寒冰封）
        Huo = 3,       // 火（哪吒/天虎：赤焰焚天）
        Tu = 4         // 土（兆岳/叶子：地刺岩盾）
    }

    public struct SpiritualSystemDef
    {
        public ElementClassId id;
        public string name;
        public string shortName;
        public string branchTag;
        public string passiveName;
        public string passiveDesc;
        public string skillEName;
        public string skillEDesc;
        public float skillECooldown;
        public string ultimateQName;
        public string ultimateQDesc;
        public Color color;
    }

    public struct SpiritRealmInfo
    {
        public string realmName;
        public string scaleDesc;
        public float bonusSpirit;
        public float skillBonus;
    }

    public struct AttributeMatchupResult
    {
        public float multiplier;
        public string tag;
        public Color color;
        public bool isAdvantage;
        public bool isResisted;
    }

    public enum ElementAuraId
    {
        None = 0,
        Kongjian = 1,
        Jin = 2,
        Mu = 3,
        ShuiBing = 4,
        Huo = 5,
        Tu = 6,
        Suoyu = 7,
        Xinling = 8
    }

    public enum ElementReactionType
    {
        None = 0,
        BingHuoRongBao = 1,    // 冰火融爆 (水冰 x 火)
        LieYanFenLin = 2,      // 烈焰焚林 (木 x 火)
        YuJinKongJianZhan = 3, // 御金空间斩 (金 x 空间)
        JiHanSuiLie = 4,       // 极寒碎裂 (水冰 x 金/空间)
        LingMuManSheng = 5,    // 灵木蔓生 (木 x 水冰)
        XuanYanJingHua = 6,    // 玄岩晶化 (土 x 任意五行/空间)
        FengLingGongZhen = 7   // 封灵共振 (锁御/心灵 x 任意他系)
    }

    public struct ElementReactionResult
    {
        public ElementReactionType type;
        public string displayName;
        public float damageMult;
        public float poiseDamage;
        public float aoeRadius;
        public Color color;
        public float healPlayerPct;
        public float restoreSpirit;
        public float grantShieldPct;
        public float burnDps;
        public float rootDuration;
        public int spawnSpaceBlades;
        public int chainTargets;
        public bool IsTriggered => type != ElementReactionType.None;
    }

    public struct RaceTraitDef
    {
        public RaceId id;
        public string name;
        public string repLore;
        public string summary;
        public float hpMult;
        public float atkMult;
        public float spiritMult;
        public float speedMult;
        public float critAdd;
        public float spiritRegenMult;
    }

    public enum BiomeId
    {
        GatePlaza = 0,
        GiantForest = 1,
        LanxiLake = 2,
        AncientRuins = 3,
        SnowPeaks = 4,
        TownHub = 5,
        EmeraldCanyon = 6,
        BlossomValley = 7,
        ObsidianHighlands = 8,
        // V19 5x Continent Outer Frontier Regions (3240m x 3240m = 10.50 km2!)
        MirrorSea = 9,        // 北境 · 镜海群岛与苍穹灯塔海峡
        Dragonspine = 10,     // 东境 · 龙脊金秋山脉与天柱剑阁
        GlacierCrown = 11,    // 南境 · 极寒冰冠圣殿与霜原古堡
        SunkenColossus = 12,  // 西境 · 焚天裂谷与远古巨像神殿
        // V26 5x Mega-Continent Ultra-Frontier Realms (7260m x 7260m = 52.71 km2!)
        CelestialSea = 13,    // 极北沧溟 · 浮空天屿与摘星天阁
        JadeSwordPeaks = 14,  // 东极青岚 · 万剑仙岭与青霄剑阁
        AbyssalGlacier = 15,  // 南极永冻 · 冰渊王城与极夜冰川
        CrimsonCaldera = 16   // 西极赤渊 · 焚星古都与星陨熔原
    }

    public enum BotRole
    {
        WildBeast = 0,
        WolfPack = 1,
        FactionSquad = 2,
        RedHunter = 3,
        WorldBoss = 4,
        FriendlyNpc = 5,
        Companion = 6
    }

    public enum BagCategory
    {
        Ingredient = 0,
        Food = 1,
        Weapon = 2,
        Armor = 3,
        Material = 4
    }

    public enum FoodBuffType
    {
        None = 0,
        AttackUp = 1,
        DefenseUp = 2,
        SpeedUp = 3,
        StaminaUp = 4
    }

    public enum ItemId
    {
        // Gatherable Ingredients (Trees, Ground, Lake, Hunting!)
        Apple = 0,
        WildBerry = 1,
        Sunshroom = 2,
        Ironshroom = 3,
        SkyHerb = 4,
        RawMeat = 5,
        LakeFish = 6,
        WildHoney = 7,

        // Cooked BOTW Dishes & Consumables
        DishFruitSkewer = 10,
        DishMightySteak = 11,
        DishToughStew = 12,
        DishHastyFish = 13,
        DishHoneyCake = 14,
        DishMushroomSkewer = 15,
        DishHeartyFeast = 16,

        // Gatherable Rare Mineral & Chopped Timber
        AncientAmber = 20,
        Firewood = 21
    }

    public struct BagItemDef
    {
        public ItemId id;
        public string name;
        public string iconBadge;
        public BagCategory category;
        public Color tint;
        public int healHp;
        public float restoreHunger;
        public float restoreStamina;
        public FoodBuffType buffType;
        public float buffDuration;
        public int sellGold;
        public string desc;
    }

    public struct WeaponItemDef
    {
        public string name;
        public int priceGold;
        public int atkBonus;
        public float critBonus;
        public string desc;
    }

    public struct WardrobeOutfitDef
    {
        public string name;
        public int priceGold;
        public int hpBonus;
        public float defPercent;
        public Color topColor;
        public Color bottomColor;
        public Color accentColor;
        public string desc;
    }

    public struct GuildQuestDef
    {
        public string id;
        public string title;
        public string desc;
        public int targetCount;
        public int rewardGold;
        public int rewardXp;
    }

    [Serializable]
    public class BagStackEntry
    {
        public int itemId;
        public int count;
    }

    [Serializable]
    public class GameSettingsData
    {
        // Graphics & Performance (5-Tier Cross-Platform!)
        public int qualityTier = -1;          // -1=auto(1 mobile / 3 PC), 0=极低, 1=流畅, 2=均衡, 3=高清, 4=极致
        public float renderScale = 1.00f;     // 0.70 .. 1.50
        public int targetFps = 60;            // 30 / 60 / 120 / 144
        public int shadowQuality = 2;         // 0=关, 1=低, 2=中, 3=高
        public int grassQuality = 2;          // 0=关, 1=低, 2=中, 3=高
        public float viewDistance = 480f;     // 240 .. 850
        public int msaaLevel = 2;             // 1 / 2 / 4
        public bool postProcessing = true;
        public bool showFps = true;

        // Controls & Mobile Touch Adaptation
        public int controlMode = 0;           // 0=自动适配, 1=PC键鼠, 2=手机触控
        public bool dynamicJoystick = false;  // false=固定左下, true=动态浮现
        public float joystickScale = 1.0f;    // 0.75 .. 1.35
        public float touchButtonScale = 1.0f; // 0.75 .. 1.35
        public float touchOpacity = 0.85f;    // 0.35 .. 1.00
        public float cameraSensitivity = 1.0f;// 0.40 .. 2.20
        public bool invertY = false;
        public bool autoLockAssist = true;
        public bool safeAreaPadding = true;

        // Display & Audio
        public float cameraFov = 58f;         // 48 .. 72
        public float uiScale = 1.0f;          // 0.85 .. 1.20
        public float masterVolume = 0.85f;    // 0 .. 1
        public float sfxVolume = 0.90f;       // 0 .. 1
        public float ambientVolume = 0.60f;   // 0 .. 1

        // 0 = 旧版本写下的设置，读档时做一次迁移；当前代码每次应用设置都会写成 CurrentVersion，
        // 之后玩家手选的渲染比例不再被迁移改掉。
        public int settingsVersion = 0;
        public const int CurrentVersion = 1;
    }

    [Serializable]
    public class OpenWorldSaveData
    {
        public string nickname = "众生旅人";
        public int heroModelId = 0;       // Selectable Fantasy Human Hero Model (0..5)
        public int outfitId = 0;          // Equipped armor/outfit index (0..5)
        public int weaponId = 0;          // Equipped 3D weapon index (0..5)
        public int weaponUpgradeLevel = 0; // Forge level (+0 .. +10)
        public int qualityTier = 3;       // 0=极低, 1=流畅, 2=均衡, 3=高清, 4=极致
        public GameSettingsData settings = new GameSettingsData();
        public RaceId race = RaceId.Human;
        public ElementClassId elementClass = ElementClassId.Kongjian;
        public YulingSubElement yulingElement = YulingSubElement.Jin;
        // 《罗小黑战记 / 众生之门》原版灵质空间、先天属性与六维加点体系
        public int statVitality = 2;      // 体魄 (生命上限 + 物理减伤)
        public int statMight = 2;         // 武技 (斩击基础攻击力)
        public int statSpirit = 2;        // 灵力 (灵力上限 + 灵力回复 + 灵术威力)
        public int statAgility = 2;       // 身法 (移速 + 耐力上限 + 暴击)
        public int statPerception = 2;    // 洞察 (暴击 + 暴伤 + 极限闪避时停窗口)
        public int statTenacity = 2;      // 韧性 (全伤减免 + 护盾承伤抗性)
        public int freeAttrPoints = 3;
        public int totalAllocatedPoints = 0;
        public ElementClassId innateSystem = ElementClassId.Kongjian;
        public YulingSubElement innateYuling = YulingSubElement.Jin;
        public bool hasDualSpiritSpace = false;
        public YulingSubElement dualYuling = YulingSubElement.Huo;
        public int[] systemMasteryXp = new int[6];
        public int level = 1;
        public float xp = 0f;
        public float hunger = 100f;       // BOTW Satiety / Diet gauge (0..100)
        public int gold = 220;            // Main Town RPG Currency (Gold Coins!)
        public int spiritStones = 120;
        public int hpPotions = 3;         // [H] Quick-Heal HP Potion
        public int atkTonics = 1;         // [V] Attack Buff Tonic
        public int wolfFangs = 0;         // Monster drop material
        public int monsterPelts = 0;      // Monster drop material
        public int ironOre = 2;           // Forging ore (mined / looted)
        public int gatheredTotal = 0;     // Total wild apples/mushrooms/herbs/fish collected
        public int cookedTotal = 0;       // Total dishes cooked at BOTW Cooking Pots
        public int choppedTrees = 0;      // Total wild trees felled via Woodcutting system!
        public Vector3 lastPosition = new Vector3(0f, 12.0f, 16f);
        public List<BagStackEntry> bagItems = new List<BagStackEntry>
        {
            new BagStackEntry { itemId = (int)ItemId.Apple, count = 4 },
            new BagStackEntry { itemId = (int)ItemId.WildBerry, count = 3 },
            new BagStackEntry { itemId = (int)ItemId.Sunshroom, count = 2 },
            new BagStackEntry { itemId = (int)ItemId.RawMeat, count = 2 },
            new BagStackEntry { itemId = (int)ItemId.DishFruitSkewer, count = 2 }
        };
        public List<int> ownedWeapons = new List<int> { 0 };
        public List<int> ownedOutfits = new List<int> { 0 };
        public List<string> claimedQuests = new List<string>();
        public List<string> unlockedWaypoints = new List<string> { "wp_gate" };
        public List<string> collectedTreasures = new List<string>();
        public List<string> ignitedBraziers = new List<string>();
        public List<string> clearedCamps = new List<string>();
        public List<string> completedRings = new List<string>();
        public int kills = 0;
        public int bossKills = 0;
        public int perfectDodges = 0;
        public int perfectParries = 0;
        public int reactionsTriggered = 0;
        public int finishersExecuted = 0;
    }

    public static class GameCatalog
    {
        public const float SafeZoneRadius = 46f;
        public const float WaterLevel = 8.4f;
        public const float WorldSize = 16200f;    // V37 5.0x mega-continent vs 7260m (16200m x 16200m = 262.44 km2!)
        public const float WorldHalfSize = 8100f;

        public static readonly BagItemDef[] BagCatalog =
        {
            // ---- INGREDIENTS ----
            new BagItemDef { id = ItemId.Apple,       name = "红苹果",     iconBadge = "果", category = BagCategory.Ingredient, tint = new Color(0.92f, 0.24f, 0.22f), healHp = 22, restoreHunger = 16f, restoreStamina = 15f, buffType = FoodBuffType.None,      buffDuration = 0f,  sellGold = 12, desc = "挂在果树与林木枝头的脆甜苹果。可直接生吃，也能投入烹饪锅烤制果串。" },
            new BagItemDef { id = ItemId.WildBerry,   name = "野浆果",     iconBadge = "莓", category = BagCategory.Ingredient, tint = new Color(0.76f, 0.22f, 0.56f), healHp = 16, restoreHunger = 14f, restoreStamina = 12f, buffType = FoodBuffType.None,      buffDuration = 0f,  sellGold = 10, desc = "生长在草原灌木上的酸甜浆果，是绝佳的便携干粮与甜品配料。" },
            new BagItemDef { id = ItemId.Sunshroom,   name = "向阳蘑菇",   iconBadge = "攻", category = BagCategory.Ingredient, tint = new Color(0.98f, 0.48f, 0.16f), healHp = 20, restoreHunger = 15f, restoreStamina = 10f, buffType = FoodBuffType.AttackUp,  buffDuration = 20f, sellGold = 18, desc = "长在森林树根旁的赤红蘑菇，蕴含灼热力量，入锅烹饪可激发强力攻击增益！" },
            new BagItemDef { id = ItemId.Ironshroom,  name = "铁甲蓝菇",   iconBadge = "防", category = BagCategory.Ingredient, tint = new Color(0.32f, 0.62f, 0.92f), healHp = 20, restoreHunger = 15f, restoreStamina = 10f, buffType = FoodBuffType.DefenseUp, buffDuration = 20f, sellGold = 18, desc = "寄生在苔藓岩石边的坚韧蓝菇，烹制成炖菜能大幅提升物理防御。" },
            new BagItemDef { id = ItemId.SkyHerb,     name = "疾风草",     iconBadge = "速", category = BagCategory.Ingredient, tint = new Color(0.32f, 0.88f, 0.58f), healHp = 14, restoreHunger = 10f, restoreStamina = 22f, buffType = FoodBuffType.SpeedUp,   buffDuration = 20f, sellGold = 16, desc = "随微风摇曳的青翠药草，与湖鱼同煮可获得显著的移速与轻身加持。" },
            new BagItemDef { id = ItemId.RawMeat,     name = "新鲜兽肉",   iconBadge = "肉", category = BagCategory.Ingredient, tint = new Color(0.84f, 0.34f, 0.30f), healHp = 26, restoreHunger = 24f, restoreStamina = 14f, buffType = FoodBuffType.None,      buffDuration = 0f,  sellGold = 24, desc = "狩猎荒原野狼获得的厚实鲜肉。在烹饪锅烤熟后恢复效果翻倍！" },
            new BagItemDef { id = ItemId.LakeFish,    name = "蓝溪鲜鱼",   iconBadge = "鱼", category = BagCategory.Ingredient, tint = new Color(0.24f, 0.78f, 0.92f), healHp = 26, restoreHunger = 22f, restoreStamina = 18f, buffType = FoodBuffType.None,      buffDuration = 0f,  sellGold = 22, desc = "栖息在蓝溪灵湖清澈浅滩中的银鳞鲜鱼，烤制后鲜香提神。" },
            new BagItemDef { id = ItemId.WildHoney,   name = "野蜂蜜",     iconBadge = "蜜", category = BagCategory.Ingredient, tint = new Color(0.98f, 0.78f, 0.18f), healHp = 35, restoreHunger = 26f, restoreStamina = 55f, buffType = FoodBuffType.StaminaUp, buffDuration = 25f, sellGold = 32, desc = "悬挂在巨树枝干上的金黄蜂巢蜜，瞬间补充大量体力并让料理口感升华。" },

            // ---- COOKED BOTW DISHES ----
            new BagItemDef { id = ItemId.DishFruitSkewer,    name = "蜜烤鲜果串",   iconBadge = "串", category = BagCategory.Food, tint = new Color(0.96f, 0.44f, 0.28f), healHp = 65,  restoreHunger = 42f,  restoreStamina = 45f,  buffType = FoodBuffType.None,      buffDuration = 0f,  sellGold = 35, desc = "炭火炙烤的香甜鲜果串，外焦里嫩，快速回复生命与饱食度。" },
            new BagItemDef { id = ItemId.DishMightySteak,    name = "炽焰烤肉排",   iconBadge = "焰", category = BagCategory.Food, tint = new Color(0.98f, 0.36f, 0.18f), healHp = 110, restoreHunger = 68f,  restoreStamina = 55f,  buffType = FoodBuffType.AttackUp,  buffDuration = 60f, sellGold = 68, desc = "秘制香辣烤肉排！【强攻料理】60 秒内攻击力提升 +35%！" },
            new BagItemDef { id = ItemId.DishToughStew,      name = "铁壁秘制炖肉", iconBadge = "炖", category = BagCategory.Food, tint = new Color(0.32f, 0.66f, 0.96f), healHp = 125, restoreHunger = 76f,  restoreStamina = 55f,  buffType = FoodBuffType.DefenseUp, buffDuration = 60f, sellGold = 72, desc = "慢火熬制的铁甲菇浓汤炖肉！【铁壁料理】60 秒内受到伤害降低 30%！" },
            new BagItemDef { id = ItemId.DishHastyFish,      name = "疾风烤湖鱼",   iconBadge = "风", category = BagCategory.Food, tint = new Color(0.24f, 0.88f, 0.72f), healHp = 95,  restoreHunger = 58f,  restoreStamina = 70f,  buffType = FoodBuffType.SpeedUp,   buffDuration = 60f, sellGold = 64, desc = "裹着疾风草烘烤的蓝溪湖鱼！【疾行料理】60 秒内移动速度提升 +28%！" },
            new BagItemDef { id = ItemId.DishHoneyCake,      name = "金蜜果香糕",   iconBadge = "糕", category = BagCategory.Food, tint = new Color(0.98f, 0.82f, 0.24f), healHp = 135, restoreHunger = 88f,  restoreStamina = 100f, buffType = FoodBuffType.StaminaUp, buffDuration = 60f, sellGold = 78, desc = "野蜂蜜烘培的松软果糕！【精力料理】瞬满体力，60 秒内耐力消耗减半！" },
            new BagItemDef { id = ItemId.DishMushroomSkewer, name = "香烤蘑菇串",   iconBadge = "菇", category = BagCategory.Food, tint = new Color(0.86f, 0.56f, 0.30f), healHp = 78,  restoreHunger = 50f,  restoreStamina = 40f,  buffType = FoodBuffType.AttackUp,  buffDuration = 35f, sellGold = 45, desc = "香气四溢的炭烤林菇串，35 秒内小幅增强攻击力。" },
            new BagItemDef { id = ItemId.DishHeartyFeast,    name = "众生至尊炖锅", iconBadge = "宴", category = BagCategory.Food, tint = new Color(1.00f, 0.72f, 0.22f), healHp = 260, restoreHunger = 100f, restoreStamina = 100f, buffType = FoodBuffType.AttackUp,  buffDuration = 75f, sellGold = 125, desc = "汇聚山珍湖鲜的豪华料理！瞬满生命、饱食与耐力，并赋予 75 秒强攻增益！" },

            // ---- RARE GATHERABLE MATERIAL & CHOPPED TIMBER ----
            new BagItemDef { id = ItemId.AncientAmber, name = "古琥珀", iconBadge = "珀", category = BagCategory.Material, tint = new Color(0.95f, 0.64f, 0.16f), healHp = 0, restoreHunger = 0f, restoreStamina = 0f, buffType = FoodBuffType.None, buffDuration = 0f, sellGold = 55, desc = "开采自荒野岩壁的晶莹古琥珀，在主城炼金药房可换取高额金币。" },
            new BagItemDef { id = ItemId.Firewood,     name = "原木柴薪", iconBadge = "木", category = BagCategory.Material, tint = new Color(0.64f, 0.42f, 0.22f), healHp = 0, restoreHunger = 0f, restoreStamina = 0f, buffType = FoodBuffType.None, buffDuration = 0f, sellGold = 15, desc = "挥剑或重斧砍伐荒野树木获得的厚实木柴！消耗 3 根木柴可在野外任意地点就地搭起【便携篝火烹饪锅】！" }
        };

        public static BagItemDef GetItemDef(ItemId id)
        {
            for (int i = 0; i < BagCatalog.Length; i++)
                if (BagCatalog[i].id == id) return BagCatalog[i];
            return BagCatalog[0];
        }

        public static int GetBagCount(OpenWorldSaveData s, ItemId id)
        {
            if (s == null || s.bagItems == null) return 0;
            for (int i = 0; i < s.bagItems.Count; i++)
                if (s.bagItems[i].itemId == (int)id) return s.bagItems[i].count;
            return 0;
        }

        public static void AddBagItem(OpenWorldSaveData s, ItemId id, int delta)
        {
            if (s == null) return;
            if (s.bagItems == null) s.bagItems = new List<BagStackEntry>();
            for (int i = 0; i < s.bagItems.Count; i++)
            {
                if (s.bagItems[i].itemId == (int)id)
                {
                    s.bagItems[i].count = Mathf.Max(0, s.bagItems[i].count + delta);
                    if (s.bagItems[i].count <= 0) s.bagItems.RemoveAt(i);
                    return;
                }
            }
            if (delta > 0) s.bagItems.Add(new BagStackEntry { itemId = (int)id, count = delta });
        }

        /// <summary>Breath-of-the-Wild style free-form 1..5 ingredient Cooking Evaluator!</summary>
        public static (ItemId dish, int portions) EvaluateCooking(List<ItemId> pot)
        {
            if (pot == null || pot.Count == 0) return (ItemId.DishFruitSkewer, 1);
            int meat = 0, fish = 0, sun = 0, iron = 0, herb = 0, honey = 0, fruit = 0;
            var distinct = new HashSet<ItemId>();
            foreach (var it in pot)
            {
                distinct.Add(it);
                switch (it)
                {
                    case ItemId.RawMeat: meat++; break;
                    case ItemId.LakeFish: fish++; break;
                    case ItemId.Sunshroom: sun++; break;
                    case ItemId.Ironshroom: iron++; break;
                    case ItemId.SkyHerb: herb++; break;
                    case ItemId.WildHoney: honey++; break;
                    default: fruit++; break;
                }
            }
            int portions = pot.Count >= 4 ? 2 : 1;
            if (pot.Count >= 4 && distinct.Count >= 3 && (meat > 0 || fish > 0))
                return (ItemId.DishHeartyFeast, 1);
            if (iron > 0 && (meat > 0 || iron >= 2))
                return (ItemId.DishToughStew, portions);
            if ((meat > 0 && sun > 0) || meat >= 2 || sun >= 2)
                return (ItemId.DishMightySteak, portions);
            if (fish > 0 || herb >= 2 || (herb > 0 && fruit > 0))
                return (ItemId.DishHastyFish, portions);
            if (honey > 0)
                return (ItemId.DishHoneyCake, portions);
            if (meat > 0)
                return (ItemId.DishMightySteak, portions);
            if (sun > 0 || iron > 0)
                return (ItemId.DishMushroomSkewer, portions);
            return (ItemId.DishFruitSkewer, portions);
        }

        public static readonly WeaponItemDef[] Weapons =
        {
            new WeaponItemDef { name = "玄铁长刀", priceGold = 0,   atkBonus = 18, critBonus = 0.08f, desc = "均衡趁手的冒险者初始佩刀" },
            new WeaponItemDef { name = "游侠长剑", priceGold = 160, atkBonus = 28, critBonus = 0.12f, desc = "精钢锻造，轻盈迅捷的骑士长剑" },
            new WeaponItemDef { name = "暗影短刃", priceGold = 240, atkBonus = 32, critBonus = 0.26f, desc = "高暴击穿刺短匕，擅长弱点致命" },
            new WeaponItemDef { name = "精钢长杖", priceGold = 280, atkBonus = 38, critBonus = 0.15f, desc = "镶嵌灵翠晶核的秘术战杖" },
            new WeaponItemDef { name = "重刃巨剑", priceGold = 360, atkBonus = 48, critBonus = 0.12f, desc = "鎏金重刃大剑，挥斩威力惊人" },
            new WeaponItemDef { name = "重型战斧", priceGold = 520, atkBonus = 64, critBonus = 0.16f, desc = "铁匠镇店之宝·破甲双刃巨斧" }
        };

        public static readonly string[] WeaponNames = { "玄铁长刀", "游侠长剑", "重刃巨剑", "精钢长杖", "暗影短刃", "重型战斧" };

        public static readonly string[] HeroModelNames =
        {
            "无限风御金剑客",
            "青凝灵剑使",
            "洛尘墨行者",
            "墨玄黑衣使",
            "灵叶御木使",
            "疾风荒野游侠"
        };

        public static WeaponItemDef GetWeaponDef(int weaponId) => weaponId switch
        {
            0 => Weapons[0],
            1 => Weapons[1],
            2 => Weapons[4],
            3 => Weapons[3],
            4 => Weapons[2],
            5 => Weapons[5],
            _ => Weapons[0]
        };

        public static readonly WardrobeOutfitDef[] Outfits =
        {
            new WardrobeOutfitDef { name = "墨青行者", priceGold = 0,   hpBonus = 0,   defPercent = 0.00f, topColor = new Color(0.16f, 0.24f, 0.34f), bottomColor = new Color(0.13f, 0.15f, 0.19f), accentColor = new Color(0.28f, 0.85f, 0.65f), desc = "轻便耐磨的初始旅人装束" },
            new WardrobeOutfitDef { name = "玄夜劲装", priceGold = 150, hpBonus = 50,  defPercent = 0.08f, topColor = new Color(0.14f, 0.15f, 0.18f), bottomColor = new Color(0.18f, 0.19f, 0.22f), accentColor = new Color(0.42f, 0.80f, 0.96f), desc = "内衬硬皮护甲，+50生命 / 8%减伤" },
            new WardrobeOutfitDef { name = "月白长衫", priceGold = 240, hpBonus = 85,  defPercent = 0.12f, topColor = new Color(0.84f, 0.88f, 0.92f), bottomColor = new Color(0.26f, 0.32f, 0.40f), accentColor = new Color(0.32f, 0.85f, 0.96f), desc = "城防剑士制式礼服，+85生命 / 12%减伤" },
            new WardrobeOutfitDef { name = "苍林游侠", priceGold = 320, hpBonus = 115, defPercent = 0.16f, topColor = new Color(0.16f, 0.38f, 0.24f), bottomColor = new Color(0.24f, 0.20f, 0.15f), accentColor = new Color(0.42f, 0.92f, 0.50f), desc = "密林猎手轻甲，+115生命 / 16%减伤" },
            new WardrobeOutfitDef { name = "赤焰轻甲", priceGold = 420, hpBonus = 155, defPercent = 0.22f, topColor = new Color(0.58f, 0.16f, 0.16f), bottomColor = new Color(0.16f, 0.14f, 0.16f), accentColor = new Color(1.00f, 0.45f, 0.22f), desc = "精铁锻纹红甲，+155生命 / 22%减伤" },
            new WardrobeOutfitDef { name = "流金旅服", priceGold = 580, hpBonus = 220, defPercent = 0.30f, topColor = new Color(0.68f, 0.54f, 0.24f), bottomColor = new Color(0.20f, 0.18f, 0.14f), accentColor = new Color(1.00f, 0.84f, 0.34f), desc = "古镇宗师级御林重甲，+220生命 / 30%减伤" }
        };

        public static readonly GuildQuestDef[] GuildQuests =
        {
            new GuildQuestDef { id = "q_gather_5",    title = "荒野觅食 · 采集食材",   desc = "在树上摘苹果或在地面采集任意 5 份食材",    targetCount = 5, rewardGold = 180, rewardXp = 120 },
            new GuildQuestDef { id = "q_chop_5",      title = "荒野伐木 · 砍树备柴",   desc = "挥剑或重斧砍倒任意 5 棵野外树木获取木柴",  targetCount = 5, rewardGold = 220, rewardXp = 150 },
            new GuildQuestDef { id = "q_anchors_4",   title = "众生行者 · 解锁锚点",   desc = "探索八大特色区域并自主点亮 4 座传送锚点",  targetCount = 4, rewardGold = 380, rewardXp = 260 },
            new GuildQuestDef { id = "q_hunt_5",      title = "初试锋芒 · 荒野狩猎",   desc = "出城击败任意 5 名野外敌人或野狼",          targetCount = 5, rewardGold = 240, rewardXp = 160 },
            new GuildQuestDef { id = "q_east_camp",   title = "紧急悬赏 · 东林狼匪",   desc = "清剿主城东侧的「东林狼匪前哨」营地",       targetCount = 1, rewardGold = 340, rewardXp = 220 },
            new GuildQuestDef { id = "q_lake_island", title = "跨湖奇袭 · 湖心贼营",   desc = "游泳穿过蓝溪灵湖并清剿「湖心岛贼营」",     targetCount = 1, rewardGold = 460, rewardXp = 280 },
            new GuildQuestDef { id = "q_braziers",    title = "重燃古迹 · 哨站烽火",   desc = "在开放世界点燃 3 座古迹篝火",              targetCount = 3, rewardGold = 360, rewardXp = 240 },
            new GuildQuestDef { id = "q_world_boss",  title = "传说悬赏 · 讨伐巨兽",   desc = "击败任意 1 只荒野巨兽世界首领",            targetCount = 1, rewardGold = 720, rewardXp = 480 }
        };

        public static readonly string[] QualityNames = { "极低·省电", "流畅·手游", "均衡·60帧", "高清·旗舰", "极致·全景" };
        public static readonly string[] QualityShortNames = { "极低", "流畅", "均衡", "高清", "极致" };

        public static int GetTotalAttackBonus(OpenWorldSaveData s)
        {
            if (s == null) return 18;
            return GetWeaponDef(s.weaponId).atkBonus + s.weaponUpgradeLevel * 8;
        }

        public static float GetTotalCritChance(OpenWorldSaveData s)
        {
            if (s == null) return 0.22f;
            return Mathf.Clamp(0.16f + GetWeaponDef(s.weaponId).critBonus + s.weaponUpgradeLevel * 0.01f, 0.16f, 0.65f);
        }

        public static int GetArmorHpBonus(OpenWorldSaveData s)
        {
            if (s == null) return 0;
            return Outfits[Mathf.Clamp(s.outfitId, 0, Outfits.Length - 1)].hpBonus;
        }

        public static float GetArmorDefense(OpenWorldSaveData s)
        {
            if (s == null) return 0f;
            return Outfits[Mathf.Clamp(s.outfitId, 0, Outfits.Length - 1)].defPercent;
        }

        public static int GetForgeCostGold(int curLv) => 100 + curLv * 85;
        public static int GetForgeCostOre(int curLv) => 1 + (curLv / 2);

        public static (int cur, int target, bool ready, bool claimed) GetQuestStatus(OpenWorldSaveData s, int index)
        {
            var q = GuildQuests[Mathf.Clamp(index, 0, GuildQuests.Length - 1)];
            if (s == null) return (0, q.targetCount, false, false);
            bool claimed = s.claimedQuests.Contains(q.id);
            int cur = q.id switch
            {
                "q_gather_5" => s.gatheredTotal,
                "q_chop_5" => s.choppedTrees,
                "q_anchors_4" => s.unlockedWaypoints != null ? s.unlockedWaypoints.Count : 1,
                "q_hunt_5" => s.kills,
                "q_east_camp" => s.clearedCamps.Contains("camp_east_meadow") ? 1 : 0,
                "q_lake_island" => s.clearedCamps.Contains("camp_lake_island") ? 1 : 0,
                "q_braziers" => s.ignitedBraziers.Count,
                "q_world_boss" => s.bossKills,
                _ => 0
            };
            int clamped = Mathf.Min(cur, q.targetCount);
            return (clamped, q.targetCount, !claimed && clamped >= q.targetCount, claimed);
        }

        public static bool IsInsideSafeTown(Vector3 pos)
        {
            if (pos.x >= -38f && pos.x <= 38f && pos.z >= -68f && pos.z <= 32f) return true;
            return new Vector2(pos.x, pos.z).magnitude < SafeZoneRadius;
        }

        // ==================== 《罗小黑战记》官方六大灵质系别完整设定 ====================
        public static readonly SpiritualSystemDef[] SixSystems =
        {
            new SpiritualSystemDef
            {
                id = ElementClassId.Kongjian,
                name = "空间系",
                shortName = "空间",
                branchTag = "传送 · 吞噬 · 唯一真领域",
                passiveName = "双灵质跃迁",
                passiveDesc = "普攻终结段附带空间破防，且仅空间系拥有绝对「领域」能力",
                skillEName = "传送·虚空吞噬",
                skillEDesc = "瞬间空间闪现并展开吞噬漩涡聚怪撕裂，吸收敌方能量化为护盾",
                skillECooldown = 4.6f,
                ultimateQName = "绝对领域·万象主宰",
                ultimateQDesc = "展开22m真实灵质空间领域：压制敌军55%移速、持续裂隙穿刺、自身零耐力高频闪现",
                color = new Color(0.24f, 0.74f, 1.00f)
            },
            new SpiritualSystemDef
            {
                id = ElementClassId.Yuling,
                name = "御灵系",
                shortName = "御灵",
                branchTag = "五行 · 金/木/冰/火/土",
                passiveName = "五行御物",
                passiveDesc = "重复按 [2] 自由切换金/木/冰/火/土五行，实时改变普攻与战技形态",
                skillEName = "五行御灵术",
                skillEDesc = "金-五连追踪飞刃 / 木-灵藤缠绕 / 冰-极寒冰封 / 火-烈焰爆破 / 土-岩刺护盾",
                skillECooldown = 4.5f,
                ultimateQName = "五行归元·万刃天倾",
                ultimateQDesc = "调动天地五行灵力，9秒内连续降下多波五行飞刃与元素天陨轰炸20m敌群",
                color = new Color(0.98f, 0.78f, 0.24f)
            },
            new SpiritualSystemDef
            {
                id = ElementClassId.Shengling,
                name = "生灵系",
                shortName = "生灵",
                branchTag = "治愈 · 强化 · 豪夺",
                passiveName = "生机豪夺",
                passiveDesc = "普攻命中汲取6%生命，暴击额外回复耐力与饱食精力",
                skillEName = "治愈·灵力豪夺",
                skillEDesc = "强夺10.5m敌军生命灵力并绽放清凝级治愈波，大量回复自身与伙伴生命",
                skillECooldown = 6.0f,
                ultimateQName = "生灵强化·破限觉醒",
                ultimateQDesc = "12秒肉身极限强化：攻击+65%、减伤40%、移速+35%、普攻吸血翻倍并附带巨型剑波",
                color = new Color(0.24f, 0.94f, 0.56f)
            },
            new SpiritualSystemDef
            {
                id = ElementClassId.Suoyu,
                name = "锁御系",
                shortName = "锁御",
                branchTag = "制灵 · 封阵 · 灵御法宝",
                passiveName = "锁灵压制",
                passiveDesc = "攻击被禁锢或眩晕的目标时伤害暴增+45%且必定暴击",
                skillEName = "制灵·八方锁阵",
                skillEDesc = "布下禁制灵锁阵强力禁锢10.5m敌军3.6秒，打断蓄力并挂40%易伤",
                skillECooldown = 5.4f,
                ultimateQName = "灵御天罗·万锁镇魂",
                ultimateQDesc = "御使6枚旋转法宝飞轮封锁战场，持续发射封灵射线镇压并重创阵内敌军",
                color = new Color(0.68f, 0.42f, 1.00f)
            },
            new SpiritualSystemDef
            {
                id = ElementClassId.Zaowu,
                name = "造物系",
                shortName = "造物",
                branchTag = "无中生有 · 仿生 · 灵体分身",
                passiveName = "灵体复原",
                passiveDesc = "每次施展造物术自动重构20%最大生命玄金护盾，造物被毁亦可再造",
                skillEName = "造物·灵体剑傀",
                skillEDesc = "无中生有具象化1具独立作战的3D金珀灵体分身（最多2具），自动冲锋斩敌",
                skillECooldown = 6.2f,
                ultimateQName = "万象造物·百器兵团",
                ultimateQDesc = "一次性具象化3具精英灵体剑傀+玄金灵炮齐射14秒，并赋予65%超级护盾",
                color = new Color(1.00f, 0.68f, 0.20f)
            },
            new SpiritualSystemDef
            {
                id = ElementClassId.Xinling,
                name = "心灵系",
                shortName = "心灵",
                branchTag = "傀儡操纵 · 读心 · 精神震慑",
                passiveName = "读心洞察",
                passiveDesc = "预判敌方心念：暴击率永久+15%，极限闪避判定更宽容",
                skillEName = "心灵·傀儡操纵",
                skillEDesc = "释放精神波策反最多2名敌军化为「傀儡」倒戈自相残杀10秒（对Boss造成双倍精神重创）",
                skillECooldown = 6.4f,
                ultimateQName = "心灵潮汐·万念崩毁",
                ultimateQDesc = "展开22m精神幻境，瞬间策反最多4名敌军互相厮杀，并令其余敌军失神减速重创",
                color = new Color(0.96f, 0.38f, 0.84f)
            }
        };

        public static SpiritualSystemDef GetSystemDef(ElementClassId c)
        {
            int idx = Mathf.Clamp((int)c, 0, SixSystems.Length - 1);
            return SixSystems[idx];
        }

        public static string GetYulingSubName(YulingSubElement sub) => sub switch
        {
            YulingSubElement.Jin => "金·御金飞刃",
            YulingSubElement.Mu => "木·巨木灵藤",
            YulingSubElement.ShuiBing => "冰·极寒冻域",
            YulingSubElement.Huo => "火·赤焰焚天",
            YulingSubElement.Tu => "土·岩刺重盾",
            _ => "金·御金飞刃"
        };

        public static string GetYulingShortChar(YulingSubElement sub) => sub switch
        {
            YulingSubElement.Jin => "金",
            YulingSubElement.Mu => "木",
            YulingSubElement.ShuiBing => "冰",
            YulingSubElement.Huo => "火",
            YulingSubElement.Tu => "土",
            _ => "金"
        };

        public static Color GetYulingSubColor(YulingSubElement sub) => sub switch
        {
            YulingSubElement.Jin => new Color(1.00f, 0.82f, 0.24f),
            YulingSubElement.Mu => new Color(0.32f, 0.90f, 0.42f),
            YulingSubElement.ShuiBing => new Color(0.42f, 0.92f, 1.00f),
            YulingSubElement.Huo => new Color(1.00f, 0.40f, 0.16f),
            YulingSubElement.Tu => new Color(0.86f, 0.64f, 0.30f),
            _ => new Color(1.00f, 0.82f, 0.24f)
        };

        public static readonly RaceTraitDef[] RaceTraits =
        {
            new RaceTraitDef
            {
                id = RaceId.Human, name = "人类行者", repLore = "代表：无限 / 李清凝 / 老君",
                summary = "六大灵质系别均衡兼容 · 灵力回复 +10% · 灵力上限 +5% · 暴击 +2%",
                hpMult = 1.00f, atkMult = 1.00f, spiritMult = 1.05f, speedMult = 1.00f, critAdd = 0.02f, spiritRegenMult = 1.10f
            },
            new RaceTraitDef
            {
                id = RaceId.CatYaoguai, name = "猫妖一族", repLore = "代表：罗小黑 / 黑咻",
                summary = "身法轻灵致命追击 · 暴击 +8% · 移速 +8% · 灵力上限 +10%",
                hpMult = 0.96f, atkMult = 1.02f, spiritMult = 1.10f, speedMult = 1.08f, critAdd = 0.08f, spiritRegenMult = 1.05f
            },
            new RaceTraitDef
            {
                id = RaceId.WolfYaoguai, name = "狼妖一族", repLore = "代表：狼族同袍（十米同心）",
                summary = "妖精强健体魄压制 · 生命 +14% · 攻击 +6% · 荒野狼妖视作同族友好",
                hpMult = 1.14f, atkMult = 1.06f, spiritMult = 0.95f, speedMult = 1.03f, critAdd = 0.02f, spiritRegenMult = 0.95f
            },
            new RaceTraitDef
            {
                id = RaceId.SpiritElf, name = "灵植妖精", repLore = "代表：风息 / 洛竹 / 灵木族",
                summary = "天生亲近天地灵质之源 · 灵力上限 +18% · 灵力回复 +22%",
                hpMult = 0.98f, atkMult = 0.98f, spiritMult = 1.18f, speedMult = 1.02f, critAdd = 0.03f, spiritRegenMult = 1.22f
            }
        };

        public static RaceTraitDef GetRaceDef(RaceId r)
        {
            int idx = Mathf.Clamp((int)r, 0, RaceTraits.Length - 1);
            return RaceTraits[idx];
        }

        public static string GetRaceName(RaceId r) => GetRaceDef(r).name;

        public static SpiritRealmInfo GetSpiritRealm(OpenWorldSaveData s)
        {
            int score = s == null ? 0 : (s.level - 1) + Mathf.Max(0, s.statSpirit - 2) + (s.hasDualSpiritSpace ? 6 : 0);
            if (score >= 24) return new SpiritRealmInfo { realmName = "仙境·蓝溪镇级", scaleDesc = "老君山级别无垠灵域 · 灵术暴涨", bonusSpirit = 180f, skillBonus = 0.28f };
            if (score >= 16) return new SpiritRealmInfo { realmName = "绝巅·城域级",   scaleDesc = "足可笼罩城池的浩瀚灵质空间",       bonusSpirit = 125f, skillBonus = 0.20f };
            if (score >= 10) return new SpiritRealmInfo { realmName = "宗师·山谷级",   scaleDesc = "玄离级灵域 · 可化极寒/炎狱场域",     bonusSpirit = 80f,  skillBonus = 0.14f };
            if (score >= 6)  return new SpiritRealmInfo { realmName = "通玄·百米级",   scaleDesc = "阿根级球场规模灵质空间",           bonusSpirit = 48f,  skillBonus = 0.09f };
            if (score >= 3)  return new SpiritRealmInfo { realmName = "启灵·庭院级",   scaleDesc = "众生之门试炼觉醒 · 初成灵域",       bonusSpirit = 24f,  skillBonus = 0.04f };
            return new SpiritRealmInfo { realmName = "凡境·篮球级", scaleDesc = "常人初始灵质空间规模（通过修炼扩展）", bonusSpirit = 0f, skillBonus = 0f };
        }

        public static int GetSystemMasteryLevel(OpenWorldSaveData s, ElementClassId c)
        {
            if (s == null || s.systemMasteryXp == null) return 1;
            int idx = Mathf.Clamp((int)c, 0, 5);
            int xp = idx < s.systemMasteryXp.Length ? Mathf.Max(0, s.systemMasteryXp[idx]) : 0;
            return Mathf.Clamp(1 + xp / 60, 1, 10);
        }

        public static string GetCanonicalReps(ElementClassId c) => c switch
        {
            ElementClassId.Kongjian  => "原著代表：罗小黑(传送/原领域) · 无限(吞噬) · 宿诃",
            ElementClassId.Yuling    => "原著代表：无限(金) · 风息/洛竹(木) · 虚淮/玄离(冰) · 哪吒(火) · 池年(土)",
            ElementClassId.Shengling => "原著代表：李清凝(治愈) · 风息(豪夺) · 鹿野(追毫) · 鸠老(洞察)",
            ElementClassId.Suoyu     => "原著代表：哪吒(灵御) · 若水(制灵) · 青丘(锁灵阵)",
            ElementClassId.Zaowu     => "原著代表：鸠老(仿生) · 画虎(画灵) · 大松大师(流石甲)",
            ElementClassId.Xinling   => "原著代表：老君(精神/洞察) · 阿赫(傀儡) · 潘靖(传音)",
            _ => ""
        };

        public static float GetDerivedMaxHp(OpenWorldSaveData s)
        {
            if (s == null) return 220f;
            float baseHp = 220f + (s.level - 1) * 26f + GetArmorHpBonus(s) + s.statVitality * 22f;
            return Mathf.Round(baseHp * GetRaceDef(s.race).hpMult);
        }

        public static float GetDerivedMaxSpirit(OpenWorldSaveData s)
        {
            if (s == null) return 120f;
            var realm = GetSpiritRealm(s);
            float baseSp = 100f + (s.level - 1) * 14f + s.statSpirit * 18f + realm.bonusSpirit + (s.hasDualSpiritSpace ? 45f : 0f);
            return Mathf.Round(baseSp * GetRaceDef(s.race).spiritMult);
        }

        public static float GetDerivedMaxStamina(OpenWorldSaveData s) => s == null ? 100f : 100f + s.statAgility * 6f;

        public static float GetDerivedAttack(OpenWorldSaveData s)
        {
            if (s == null) return 40f;
            float raw = 16f + GetTotalAttackBonus(s) + s.level * 6f + s.statMight * 4f;
            return raw * GetRaceDef(s.race).atkMult;
        }

        public static float GetDerivedSkillPowerMult(OpenWorldSaveData s, ElementClassId activeClass, YulingSubElement activeSub)
        {
            if (s == null) return 1f;
            var realm = GetSpiritRealm(s);
            int mastery = GetSystemMasteryLevel(s, activeClass);
            float mult = 1f + s.statSpirit * 0.025f + realm.skillBonus + (mastery - 1) * 0.04f;
            bool innateHit = activeClass == s.innateSystem && (activeClass != ElementClassId.Yuling || activeSub == s.innateYuling);
            if (innateHit) mult += 0.20f;
            if (s.hasDualSpiritSpace) mult += 0.12f;
            return mult;
        }

        public static float GetDerivedCritChance(OpenWorldSaveData s)
        {
            if (s == null) return 0.22f;
            float c = GetTotalCritChance(s) + s.statAgility * 0.012f + s.statPerception * 0.018f + GetRaceDef(s.race).critAdd;
            return Mathf.Clamp(c, 0.16f, 0.85f);
        }

        public static float GetDerivedCritDamageMult(OpenWorldSaveData s)
            => s == null ? 1.55f : 1.55f + s.statPerception * 0.04f;

        public static float GetDerivedDamageReduction(OpenWorldSaveData s)
        {
            if (s == null) return 0f;
            return Mathf.Clamp(GetArmorDefense(s) + s.statVitality * 0.012f + s.statTenacity * 0.020f, 0f, 0.72f);
        }

        public static float GetDerivedMoveSpeedMult(OpenWorldSaveData s)
        {
            if (s == null) return 1f;
            return Mathf.Clamp((1f + s.statAgility * 0.022f) * GetRaceDef(s.race).speedMult, 0.90f, 1.55f);
        }

        public static float GetDerivedSpiritRegen(OpenWorldSaveData s)
        {
            if (s == null) return 10f;
            return (10f + s.statSpirit * 0.85f) * GetRaceDef(s.race).spiritRegenMult;
        }

        public static ElementAuraId GetAuraFromPlayer(ElementClassId cls, YulingSubElement sub) => cls switch
        {
            ElementClassId.Kongjian  => ElementAuraId.Kongjian,
            ElementClassId.Yuling    => sub switch
            {
                YulingSubElement.Jin      => ElementAuraId.Jin,
                YulingSubElement.Mu       => ElementAuraId.Mu,
                YulingSubElement.ShuiBing => ElementAuraId.ShuiBing,
                YulingSubElement.Huo      => ElementAuraId.Huo,
                YulingSubElement.Tu       => ElementAuraId.Tu,
                _ => ElementAuraId.Jin
            },
            ElementClassId.Shengling => ElementAuraId.Mu,
            ElementClassId.Suoyu     => ElementAuraId.Suoyu,
            ElementClassId.Zaowu     => ElementAuraId.Jin,
            ElementClassId.Xinling   => ElementAuraId.Xinling,
            _ => ElementAuraId.Kongjian
        };

        public static ElementAuraId GetAuraFromEntity(ElementClassId cls, YulingSubElement sub) => GetAuraFromPlayer(cls, sub);

        public static string GetAuraBadge(ElementAuraId aura) => aura switch
        {
            ElementAuraId.Kongjian => "空",
            ElementAuraId.Jin      => "金",
            ElementAuraId.Mu       => "木",
            ElementAuraId.ShuiBing => "冰",
            ElementAuraId.Huo      => "火",
            ElementAuraId.Tu       => "土",
            ElementAuraId.Suoyu    => "锁",
            ElementAuraId.Xinling  => "心",
            _ => ""
        };

        public static Color GetAuraColor(ElementAuraId aura) => aura switch
        {
            ElementAuraId.Kongjian => new Color(0.28f, 0.80f, 1.00f),
            ElementAuraId.Jin      => new Color(1.00f, 0.84f, 0.28f),
            ElementAuraId.Mu       => new Color(0.32f, 0.92f, 0.50f),
            ElementAuraId.ShuiBing => new Color(0.44f, 0.92f, 1.00f),
            ElementAuraId.Huo      => new Color(1.00f, 0.42f, 0.16f),
            ElementAuraId.Tu       => new Color(0.88f, 0.68f, 0.30f),
            ElementAuraId.Suoyu    => new Color(0.76f, 0.48f, 1.00f),
            ElementAuraId.Xinling  => new Color(1.00f, 0.48f, 0.86f),
            _ => Color.white
        };

        /// <summary>
        /// 《罗小黑战记》六大灵质系别 & 五行元素连锁反应表（与原著设定保持一致）：
        /// 1. 冰火融爆 (水冰×火) 2. 烈焰焚林 (木×火) 3. 御金空间斩 (金×空间)
        /// 4. 极寒碎裂 (水冰×金/空间) 5. 灵木蔓生 (木×水冰) 6. 玄岩晶化 (土×五行/空间) 7. 封灵共振 (锁御/心灵×任意他系)
        /// </summary>
        public static ElementReactionResult EvaluateElementReaction(ElementAuraId existing, ElementAuraId incoming)
        {
            if (existing == ElementAuraId.None || incoming == ElementAuraId.None || existing == incoming)
                return default;

            bool HasPair(ElementAuraId a, ElementAuraId b)
                => (existing == a && incoming == b) || (existing == b && incoming == a);

            // 1. 冰火融爆 (水冰 x 火)
            if (HasPair(ElementAuraId.ShuiBing, ElementAuraId.Huo))
            {
                return new ElementReactionResult
                {
                    type = ElementReactionType.BingHuoRongBao,
                    displayName = "冰火融爆!",
                    damageMult = 2.15f,
                    poiseDamage = 42f,
                    aoeRadius = 4.5f,
                    color = new Color(1.0f, 0.54f, 0.24f)
                };
            }

            // 2. 烈焰焚林 (木 x 火)
            if (HasPair(ElementAuraId.Mu, ElementAuraId.Huo))
            {
                return new ElementReactionResult
                {
                    type = ElementReactionType.LieYanFenLin,
                    displayName = "烈焰焚林!",
                    damageMult = 1.55f,
                    poiseDamage = 28f,
                    aoeRadius = 3.5f,
                    burnDps = 22f,
                    color = new Color(1.0f, 0.44f, 0.14f)
                };
            }

            // 3. 御金空间斩 (金 x 空间 — 无限×小黑招牌组合！)
            if (HasPair(ElementAuraId.Jin, ElementAuraId.Kongjian))
            {
                return new ElementReactionResult
                {
                    type = ElementReactionType.YuJinKongJianZhan,
                    displayName = "御金空间斩!",
                    damageMult = 1.95f,
                    poiseDamage = 45f,
                    aoeRadius = 4.0f,
                    spawnSpaceBlades = 3,
                    color = new Color(0.45f, 0.88f, 1.0f)
                };
            }

            // 4. 极寒碎裂 (水冰 x 金/空间)
            if (HasPair(ElementAuraId.ShuiBing, ElementAuraId.Jin) || HasPair(ElementAuraId.ShuiBing, ElementAuraId.Kongjian))
            {
                return new ElementReactionResult
                {
                    type = ElementReactionType.JiHanSuiLie,
                    displayName = "极寒碎裂!",
                    damageMult = 1.85f,
                    poiseDamage = 40f,
                    aoeRadius = 4.2f,
                    color = new Color(0.55f, 0.95f, 1.0f)
                };
            }

            // 5. 灵木蔓生 (木 x 水冰)
            if (HasPair(ElementAuraId.Mu, ElementAuraId.ShuiBing))
            {
                return new ElementReactionResult
                {
                    type = ElementReactionType.LingMuManSheng,
                    displayName = "灵木蔓生!",
                    damageMult = 1.35f,
                    poiseDamage = 26f,
                    aoeRadius = 3.2f,
                    healPlayerPct = 0.10f,
                    restoreSpirit = 18f,
                    rootDuration = 2.2f,
                    color = new Color(0.32f, 0.96f, 0.58f)
                };
            }

            // 7. 封灵共振 (锁御/心灵 x 任意他系)
            if (existing == ElementAuraId.Suoyu || incoming == ElementAuraId.Suoyu
                || existing == ElementAuraId.Xinling || incoming == ElementAuraId.Xinling)
            {
                return new ElementReactionResult
                {
                    type = ElementReactionType.FengLingGongZhen,
                    displayName = "封灵共振!",
                    damageMult = 1.60f,
                    poiseDamage = 35f,
                    aoeRadius = 9.0f,
                    chainTargets = 3,
                    color = new Color(0.84f, 0.54f, 1.0f)
                };
            }

            // 6. 玄岩晶化 (土 x 任意五行/空间)
            if (existing == ElementAuraId.Tu || incoming == ElementAuraId.Tu)
            {
                return new ElementReactionResult
                {
                    type = ElementReactionType.XuanYanJingHua,
                    displayName = "玄岩晶化!",
                    damageMult = 1.45f,
                    poiseDamage = 32f,
                    aoeRadius = 3.8f,
                    grantShieldPct = 0.18f,
                    color = new Color(0.95f, 0.78f, 0.34f)
                };
            }

            // Remaining combinations (e.g. 金x木 / 金x火 / 火x空间 / 木x空间) map cleanly into canonical reactions
            if (HasPair(ElementAuraId.Jin, ElementAuraId.Mu))
            {
                return new ElementReactionResult
                {
                    type = ElementReactionType.YuJinKongJianZhan,
                    displayName = "御金破木斩!",
                    damageMult = 1.75f,
                    poiseDamage = 38f,
                    aoeRadius = 3.6f,
                    spawnSpaceBlades = 2,
                    color = new Color(0.98f, 0.86f, 0.32f)
                };
            }
            if (HasPair(ElementAuraId.Jin, ElementAuraId.Huo) || HasPair(ElementAuraId.Huo, ElementAuraId.Kongjian))
            {
                return new ElementReactionResult
                {
                    type = ElementReactionType.LieYanFenLin,
                    displayName = "熔金曜爆!",
                    damageMult = 1.65f,
                    poiseDamage = 34f,
                    aoeRadius = 3.8f,
                    burnDps = 20f,
                    color = new Color(1.0f, 0.50f, 0.18f)
                };
            }

            return new ElementReactionResult
            {
                type = ElementReactionType.LingMuManSheng,
                displayName = "双灵涌生!",
                damageMult = 1.45f,
                poiseDamage = 28f,
                aoeRadius = 3.2f,
                healPlayerPct = 0.08f,
                restoreSpirit = 14f,
                rootDuration = 1.6f,
                color = new Color(0.38f, 0.94f, 0.72f)
            };
        }

        public static string GetElementBadge(ElementClassId cls, YulingSubElement sub) => cls switch
        {
            ElementClassId.Yuling => GetYulingShortChar(sub),
            ElementClassId.Kongjian => "空",
            ElementClassId.Shengling => "生",
            ElementClassId.Suoyu => "锁",
            ElementClassId.Zaowu => "造",
            ElementClassId.Xinling => "心",
            _ => "灵"
        };

        /// <summary>《罗小黑战记》官方五行相克 + 六大系制衡实时克制评估</summary>
        public static AttributeMatchupResult EvaluateAttributeMatchup(
            ElementClassId atkClass, YulingSubElement atkSub,
            ElementClassId defClass, YulingSubElement defSub,
            RaceId defRace, BotRole defRole)
        {
            if (atkClass == ElementClassId.Yuling && defClass == ElementClassId.Yuling)
            {
                if (atkSub == YulingSubElement.Huo && defSub == YulingSubElement.ShuiBing)
                    return new AttributeMatchupResult { multiplier = 1.45f, tag = "焚焰克冰", color = new Color(1.00f, 0.56f, 0.20f), isAdvantage = true };
                if (atkSub == YulingSubElement.Huo && defSub == YulingSubElement.Jin)
                    return new AttributeMatchupResult { multiplier = 1.40f, tag = "火克金", color = new Color(1.00f, 0.54f, 0.22f), isAdvantage = true };
                if (atkSub == YulingSubElement.Jin && defSub == YulingSubElement.Mu)
                    return new AttributeMatchupResult { multiplier = 1.40f, tag = "御金断木", color = new Color(1.00f, 0.84f, 0.26f), isAdvantage = true };
                if (atkSub == YulingSubElement.Mu && defSub == YulingSubElement.Tu)
                    return new AttributeMatchupResult { multiplier = 1.40f, tag = "巨木破土", color = new Color(0.32f, 0.94f, 0.48f), isAdvantage = true };
                if (atkSub == YulingSubElement.Tu && defSub == YulingSubElement.ShuiBing)
                    return new AttributeMatchupResult { multiplier = 1.35f, tag = "厚土截冰", color = new Color(0.92f, 0.72f, 0.34f), isAdvantage = true };
                if (atkSub == YulingSubElement.ShuiBing && defSub == YulingSubElement.Huo)
                    return new AttributeMatchupResult { multiplier = 1.40f, tag = "极寒制焰", color = new Color(0.42f, 0.94f, 1.00f), isAdvantage = true };

                if ((atkSub == YulingSubElement.Jin && defSub == YulingSubElement.Huo) ||
                    (atkSub == YulingSubElement.Mu && defSub == YulingSubElement.Jin) ||
                    (atkSub == YulingSubElement.Tu && defSub == YulingSubElement.Mu) ||
                    (atkSub == YulingSubElement.ShuiBing && defSub == YulingSubElement.Tu))
                {
                    return new AttributeMatchupResult { multiplier = 0.80f, tag = "五行受制", color = new Color(0.68f, 0.72f, 0.78f), isResisted = true };
                }
            }

            if (atkClass == ElementClassId.Kongjian)
                return new AttributeMatchupResult { multiplier = 1.18f, tag = "空间穿刺", color = new Color(0.32f, 0.86f, 1.00f), isAdvantage = true };
            if (atkClass == ElementClassId.Suoyu && (defClass == ElementClassId.Yuling || defClass == ElementClassId.Kongjian))
                return new AttributeMatchupResult { multiplier = 1.30f, tag = "制灵压制", color = new Color(0.76f, 0.52f, 1.00f), isAdvantage = true };
            if (atkClass == ElementClassId.Xinling && (defRace == RaceId.Human || defRole == BotRole.RedHunter || defRole == BotRole.FactionSquad))
                return new AttributeMatchupResult { multiplier = 1.30f, tag = "心灵震慑", color = new Color(1.00f, 0.46f, 0.88f), isAdvantage = true };
            if (atkClass == ElementClassId.Shengling && (defRole == BotRole.WildBeast || defRole == BotRole.WolfPack || defRole == BotRole.WorldBoss))
                return new AttributeMatchupResult { multiplier = 1.25f, tag = "生灵威压", color = new Color(0.32f, 0.96f, 0.62f), isAdvantage = true };
            if (atkClass == ElementClassId.Zaowu && (defClass == ElementClassId.Suoyu || defClass == ElementClassId.Xinling))
                return new AttributeMatchupResult { multiplier = 1.22f, tag = "造物破阵", color = new Color(1.00f, 0.72f, 0.24f), isAdvantage = true };

            return new AttributeMatchupResult { multiplier = 1.00f, tag = "", color = Color.white };
        }

        public static string GetClassName(ElementClassId c) => GetSystemDef(c).name;
        public static string GetSkillEName(ElementClassId c, YulingSubElement ySub = YulingSubElement.Jin)
            => c == ElementClassId.Yuling ? $"御灵·{GetYulingSubName(ySub)}" : GetSystemDef(c).skillEName;
        public static string GetDomainName(ElementClassId c) => GetSystemDef(c).ultimateQName;
        public static Color GetClassColor(ElementClassId c, YulingSubElement ySub = YulingSubElement.Jin)
            => c == ElementClassId.Yuling ? GetYulingSubColor(ySub) : GetSystemDef(c).color;

        private static readonly (float x, float z, BiomeId biome, float weight)[] VoronoiBiomeSeeds =
        {
            // Inner Core Ring (within ~900m, anchored near starting landmarks)
            (  260f,    20f, BiomeId.GiantForest,       1.05f),
            ( -180f,  -150f, BiomeId.GiantForest,       0.92f),
            (    6f,   265f, BiomeId.LanxiLake,         1.10f),
            ( -240f,    55f, BiomeId.AncientRuins,      1.02f),
            (  420f,   415f, BiomeId.BlossomValley,     1.04f),
            ( -220f,  -330f, BiomeId.SnowPeaks,         1.04f),
            (  290f,  -300f, BiomeId.EmeraldCanyon,     1.04f),
            ( -380f,   360f, BiomeId.ObsidianHighlands, 1.02f),

            // Mid-Continent Interleaved Mosaic (1200m..3600m — zero giant 4-quadrant slabs!)
            (   40f,  1550f, BiomeId.MirrorSea,         1.05f),
            ( 1550f,  1250f, BiomeId.BlossomValley,     0.98f),
            ( 1750f,  -180f, BiomeId.Dragonspine,       1.05f),
            ( 1450f, -1550f, BiomeId.EmeraldCanyon,     0.98f),
            (  -60f, -1650f, BiomeId.GlacierCrown,      1.05f),
            (-1550f, -1450f, BiomeId.AncientRuins,      0.98f),
            (-1750f,   120f, BiomeId.SunkenColossus,    1.05f),
            (-1450f,  1550f, BiomeId.GiantForest,       1.00f),

            // Outer 262 km2 Frontier Mosaic (3600m..7200m — diverse interconnected regions!)
            (  200f,  5200f, BiomeId.CelestialSea,      1.08f),
            (-3600f,  5100f, BiomeId.GiantForest,       1.02f),
            ( 3700f,  5100f, BiomeId.BlossomValley,     1.00f),
            ( 5500f,  1600f, BiomeId.JadeSwordPeaks,    1.06f),
            ( 5400f, -2400f, BiomeId.Dragonspine,       1.02f),
            ( 3600f, -5200f, BiomeId.EmeraldCanyon,     1.00f),
            ( -180f, -5300f, BiomeId.AbyssalGlacier,    1.08f),
            (-3700f, -5100f, BiomeId.SnowPeaks,         1.00f),
            (-5500f, -1600f, BiomeId.CrimsonCaldera,    1.06f),
            (-5400f,  2300f, BiomeId.ObsidianHighlands, 1.00f),
            ( 2800f,  2900f, BiomeId.LanxiLake,         0.86f),
            (-2800f, -2900f, BiomeId.GiantForest,       0.92f)
        };

        public static BiomeId GetBiome(Vector3 pos)
        {
            if (pos.x >= -36f && pos.x <= 36f && pos.z <= -6f && pos.z >= -68f) return BiomeId.TownHub;
            if (new Vector2(pos.x, pos.z).magnitude < 58f) return BiomeId.GatePlaza;

            // Organic 3-octave domain warp scaled across the 16,200m continent so every biome border curves like BOTW/TOTK
            float dist = new Vector2(pos.x, pos.z).magnitude;
            float warpAmp = Mathf.Lerp(110f, 1680f, Mathf.Clamp01((dist - 260f) / 3400f));
            float wx = pos.x + (Mathf.PerlinNoise(pos.x * 0.00038f + 13.7f, pos.z * 0.00038f + 41.2f) - 0.5f) * warpAmp
                             + (Mathf.PerlinNoise(pos.x * 0.00145f + 71.1f, pos.z * 0.00145f + 19.3f) - 0.5f) * (warpAmp * 0.42f)
                             + (Mathf.PerlinNoise(pos.x * 0.0042f  + 93.4f, pos.z * 0.0042f  + 51.7f) - 0.5f) * (warpAmp * 0.16f);
            float wz = pos.z + (Mathf.PerlinNoise(pos.x * 0.00038f + 77.3f, pos.z * 0.00038f + 8.9f) - 0.5f) * warpAmp
                             + (Mathf.PerlinNoise(pos.x * 0.00145f + 29.5f, pos.z * 0.00145f + 63.8f) - 0.5f) * (warpAmp * 0.42f)
                             + (Mathf.PerlinNoise(pos.x * 0.0042f  + 17.8f, pos.z * 0.0042f  + 84.1f) - 0.5f) * (warpAmp * 0.16f);

            float bestScore = float.MaxValue;
            BiomeId bestBiome = BiomeId.GiantForest;
            for (int i = 0; i < VoronoiBiomeSeeds.Length; i++)
            {
                var seed = VoronoiBiomeSeeds[i];
                float dx = wx - seed.x;
                float dz = wz - seed.z;
                float score = (dx * dx + dz * dz) / (seed.weight * seed.weight);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestBiome = seed.biome;
                }
            }
            return bestBiome;
        }

        public static string GetBiomeName(BiomeId b) => b switch
        {
            BiomeId.TownHub => "柏思科城 · 主城安全区",
            BiomeId.GatePlaza => "柏思科城门 · 安全区边界",
            BiomeId.GiantForest => "苍翠巨林 · 巡林秘境",
            BiomeId.LanxiLake => "蓝溪灵湖 · 望湖灯塔",
            BiomeId.AncientRuins => "赤砂古遗迹 · 日轮神殿",
            BiomeId.SnowPeaks => "霜雪极峰 · 寒域关隘",
            BiomeId.EmeraldCanyon => "风鸣大峡谷 · 悬桥双塔",
            BiomeId.BlossomValley => "落樱灵谷 · 绯云三重阁",
            BiomeId.ObsidianHighlands => "黑曜石荒原 · 星陨祭坛",
            BiomeId.MirrorSea => "北境镜海 · 苍穹群岛",
            BiomeId.Dragonspine => "东境龙脊 · 天柱剑阁",
            BiomeId.GlacierCrown => "南境冰冠 · 霜原圣殿",
            BiomeId.SunkenColossus => "西境焚天 · 巨像裂谷",
            BiomeId.CelestialSea => "极北沧溟 · 浮空天屿",
            BiomeId.JadeSwordPeaks => "忘剑峰 · 寻剑圣殿",
            BiomeId.AbyssalGlacier => "南极永冻 · 冰渊王城",
            BiomeId.CrimsonCaldera => "西极赤渊 · 焚星古都",
            _ => "众生开放大世界"
        };

        public static string GetBiomeFeature(BiomeId b) => b switch
        {
            BiomeId.TownHub => "铁匠锻造 / 药房商店 / 冒险者公会 / 旅馆铁锅",
            BiomeId.GatePlaza => "宏伟城门 / 初始锚点 / 广场三脚架铁锅 / 果树林",
            BiomeId.GiantForest => "巡林高塔树屋 / 红苹果与野蜂蜜 / 苍牙巨兽",
            BiomeId.LanxiLake => "望湖石灯塔 / 湖心贼营 / 自由游泳与银鳞鲜鱼",
            BiomeId.AncientRuins => "日轮神殿十二石柱 / 断桥遗迹 / 铁甲蓝菇与精铁矿",
            BiomeId.SnowPeaks => "霜牙雪峰关隘 / 冰原攀岩崖壁 / 霜牙狼王",
            BiomeId.EmeraldCanyon => "风鸣悬空古桥 / 攀岩双石塔 / 疾风草与滑翔风环",
            BiomeId.BlossomValley => "朱红鸟居大道 / 绯云三重阁神社 / 樱林果园野蜜",
            BiomeId.ObsidianHighlands => "八柱黑曜星陨祭坛 / 古琥珀富矿区 / 烬牙炎狼王",
            BiomeId.MirrorSea => "28m镜海古塔 / 五座群岛跨海滑翔风环 / 群岛渔村",
            BiomeId.Dragonspine => "30m龙脊天柱剑阁 / 金秋阶梯山脉 / 高原风车群",
            BiomeId.GlacierCrown => "26m冰冠双塔圣殿 / 极寒冰川高岭 / 霜帝巨狼王",
            BiomeId.SunkenColossus => "24m远古巨像神殿群 / 黑曜裂谷关口 / 古琥珀矿脉",
            BiomeId.CelestialSea => "42m摘星天阁 / 七座沧溟群岛 / 鲲渊妖王与珊瑚渔村",
            BiomeId.JadeSwordPeaks => "38m四重万剑青霄阁 / 仙岭喀斯特峰林 / 凌霄剑尊巨兽",
            BiomeId.AbyssalGlacier => "36m三塔冰渊王座堡 / 极夜万年冰晶峡 / 永冻帝王兽",
            BiomeId.CrimsonCaldera => "34m五阶焚星金字塔 / 黑曜星陨裂谷 / 灼天炎狱魔君",
            _ => "自由攀爬、滑翔、采集、烹饪与探索"
        };

        public static Color GetBiomeMapColor(BiomeId b) => b switch
        {
            BiomeId.TownHub => new Color(0.84f, 0.72f, 0.44f),
            BiomeId.GatePlaza => new Color(0.56f, 0.74f, 0.44f),
            BiomeId.GiantForest => new Color(0.24f, 0.56f, 0.30f),
            BiomeId.LanxiLake => new Color(0.16f, 0.52f, 0.74f),
            BiomeId.AncientRuins => new Color(0.76f, 0.54f, 0.32f),
            BiomeId.SnowPeaks => new Color(0.78f, 0.86f, 0.94f),
            BiomeId.EmeraldCanyon => new Color(0.46f, 0.64f, 0.36f),
            BiomeId.BlossomValley => new Color(0.88f, 0.54f, 0.66f),
            BiomeId.ObsidianHighlands => new Color(0.36f, 0.28f, 0.48f),
            BiomeId.MirrorSea => new Color(0.12f, 0.62f, 0.82f),
            BiomeId.Dragonspine => new Color(0.86f, 0.62f, 0.22f),
            BiomeId.GlacierCrown => new Color(0.72f, 0.88f, 0.98f),
            BiomeId.SunkenColossus => new Color(0.70f, 0.34f, 0.24f),
            BiomeId.CelestialSea => new Color(0.08f, 0.48f, 0.78f),
            BiomeId.JadeSwordPeaks => new Color(0.20f, 0.68f, 0.50f),
            BiomeId.AbyssalGlacier => new Color(0.62f, 0.82f, 0.96f),
            BiomeId.CrimsonCaldera => new Color(0.74f, 0.24f, 0.18f),
            _ => new Color(0.40f, 0.55f, 0.40f)
        };

        private static string SavePath => Path.Combine(Application.persistentDataPath, "zhongsheng_botw_v7.json");

        // ── V32 WebGL 存档持久化层 ───────────────────────────────────────────────
        // 桌面端仍然是 persistentDataPath/zhongsheng_botw_v7.json；
        // WebGL 端改用 PlayerPrefs（Unity 会自动把 PlayerPrefs 落到浏览器 IndexedDB），
        // 刷新网页后存档不再丢失；同时保留对旧 idbfs 文件的一次性迁移读取。
        private static string ReadSaveText()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                string cached = PlayerPrefs.GetString(WebGLPlatform.WebSaveKey, string.Empty);
                if (!string.IsNullOrEmpty(cached)) return cached;
            }
            catch (Exception) { }
            // 兼容：早期版本可能已把 JSON 写进 Emscripten 虚拟文件系统（未 syncfs 落盘）
            try
            {
                if (File.Exists(SavePath))
                {
                    string legacy = File.ReadAllText(SavePath);
                    if (!string.IsNullOrEmpty(legacy))
                    {
                        PlayerPrefs.SetString(WebGLPlatform.WebSaveKey, legacy);
                        PlayerPrefs.Save();
                        return legacy;
                    }
                }
            }
            catch (Exception) { }
            return null;
#else
            try
            {
                if (File.Exists(SavePath)) return File.ReadAllText(SavePath);
            }
            catch (Exception) { }
            return null;
#endif
        }

        private static void WriteSaveText(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            PlayerPrefs.SetString(WebGLPlatform.WebSaveKey, json);
            PlayerPrefs.Save();
            WebGLPlatform.Notify("onSaveUpdated", "{\"bytes\":" + json.Length + "}");
#else
            File.WriteAllText(SavePath, json);
#endif
        }

        /// <summary>把当前存档序列化成 JSON 字符串（网页端「导出存档」用）。</summary>
        public static string ExportSaveJson()
        {
            try { return JsonUtility.ToJson(LoadSave(), true); } catch (Exception) { return "{}"; }
        }

        /// <summary>导入网页端上传的存档 JSON（网页端「导入存档」用），成功返回 true。</summary>
        public static bool ImportSaveJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return false;
            try
            {
                var d = JsonUtility.FromJson<OpenWorldSaveData>(json);
                if (d == null) return false;
                WriteSaveText(json);
                WebGLPlatform.Notify("onSaveImported", "{\"ok\":true}");
                return true;
            }
            catch (Exception) { return false; }
        }

        public static OpenWorldSaveData LoadSave()
        {
            try
            {
                string rawJson = ReadSaveText();
                if (!string.IsNullOrEmpty(rawJson))
                {
                    var d = JsonUtility.FromJson<OpenWorldSaveData>(rawJson);
                    if (d != null)
                    {
                        d.race = RaceId.Human;
                        d.elementClass = (ElementClassId)Mathf.Clamp((int)d.elementClass, 0, 5);
                        d.yulingElement = (YulingSubElement)Mathf.Clamp((int)d.yulingElement, 0, 4);
                        d.innateSystem = (ElementClassId)Mathf.Clamp((int)d.innateSystem, 0, 5);
                        d.innateYuling = (YulingSubElement)Mathf.Clamp((int)d.innateYuling, 0, 4);
                        d.dualYuling = (YulingSubElement)Mathf.Clamp((int)d.dualYuling, 0, 4);
                        if (d.systemMasteryXp == null || d.systemMasteryXp.Length != 6) d.systemMasteryXp = new int[6];
                        if (d.statVitality <= 0 && d.statMight <= 0 && d.statSpirit <= 0 && d.statAgility <= 0 && d.statPerception <= 0 && d.statTenacity <= 0)
                        {
                            d.statVitality = 2; d.statMight = 2; d.statSpirit = 2;
                            d.statAgility = 2; d.statPerception = 2; d.statTenacity = 2;
                            d.totalAllocatedPoints = 0;
                            d.freeAttrPoints = Mathf.Max(3, d.level * 3);
                        }
                        else
                        {
                            int expected = Mathf.Max(1, d.level) * 3;
                            int sum = (d.statVitality - 2) + (d.statMight - 2) + (d.statSpirit - 2) + (d.statAgility - 2) + (d.statPerception - 2) + (d.statTenacity - 2) + d.freeAttrPoints;
                            if (sum < expected && d.totalAllocatedPoints == 0) d.freeAttrPoints += (expected - sum);
                        }
                        d.heroModelId = Mathf.Clamp(d.heroModelId, 0, HeroModelNames.Length - 1);
                        d.outfitId = Mathf.Clamp(d.outfitId, 0, Outfits.Length - 1);
                        d.weaponId = Mathf.Clamp(d.weaponId, 0, WeaponNames.Length - 1);
                        d.weaponUpgradeLevel = Mathf.Clamp(d.weaponUpgradeLevel, 0, 10);
                        d.hunger = Mathf.Clamp(d.hunger, 0f, 100f);
                        if (d.bagItems == null) d.bagItems = new List<BagStackEntry>();
                        if (d.ownedWeapons == null || d.ownedWeapons.Count == 0) d.ownedWeapons = new List<int> { 0 };
                        if (d.ownedOutfits == null || d.ownedOutfits.Count == 0) d.ownedOutfits = new List<int> { 0 };
                        if (d.claimedQuests == null) d.claimedQuests = new List<string>();
                        if (d.ignitedBraziers == null) d.ignitedBraziers = new List<string>();
                        if (d.clearedCamps == null) d.clearedCamps = new List<string>();
                        if (d.completedRings == null) d.completedRings = new List<string>();
                        if (d.settings == null) d.settings = new GameSettingsData();
                        if (d.settings.renderScale < 0.70f) d.settings.renderScale = Application.isMobilePlatform ? 0.90f : 1.00f;
                        if (!Application.isMobilePlatform && d.settings.settingsVersion < GameSettingsData.CurrentVersion
                            && d.settings.renderScale < 1.0f && d.settings.qualityTier <= 2)
                        {
                            d.settings.renderScale = 1.00f;
                            d.settings.msaaLevel = Mathf.Max(2, d.settings.msaaLevel);
                        }
                        d.settings.settingsVersion = GameSettingsData.CurrentVersion;
                        if (d.settings.targetFps < 24) d.settings.targetFps = Application.isMobilePlatform ? 60 : 120;
                        if (d.settings.viewDistance < 180f) d.settings.viewDistance = Application.isMobilePlatform ? 320f : 480f;
                        if (d.settings.cameraFov < 42f) d.settings.cameraFov = 58f;
                        if (d.settings.uiScale < 0.7f) d.settings.uiScale = 1.0f;
                        if (d.settings.joystickScale < 0.6f) d.settings.joystickScale = 1.0f;
                        if (d.settings.touchButtonScale < 0.6f) d.settings.touchButtonScale = 1.0f;
                        if (d.settings.touchOpacity < 0.25f) d.settings.touchOpacity = 0.85f;
                        if (d.settings.cameraSensitivity < 0.25f) d.settings.cameraSensitivity = 1.0f;
                        return d;
                    }
                }
            }
            catch { }
            return new OpenWorldSaveData();
        }

        public static void WriteSave(OpenWorldSaveData data)
        {
            try { WriteSaveText(JsonUtility.ToJson(data, true)); } catch { }
        }
    }
}
