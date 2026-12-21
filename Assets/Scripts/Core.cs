using System.Collections.Generic;
using UnityEngine;

namespace GuixuMo
{
    [System.Serializable]
    public class Affix
    {
        public int type;
        public float value;
    }

    [System.Serializable]
    public class ItemData
    {
        public int uid;
        public string name = "";
        public int slot;
        public int quality;
        public int ilvl;
        public int realmReq;
        public int refine;
        public int setId = -1;
        public bool locked;
        public int baseAtk, baseHp, baseDef;
        public List<Affix> affixes = new List<Affix>();
        public List<int> legendary = new List<int>();

        public ItemData Clone()
        {
            var c = new ItemData();
            c.uid = uid; c.name = name; c.slot = slot; c.quality = quality; c.ilvl = ilvl;
            c.realmReq = realmReq; c.refine = refine; c.setId = setId; c.locked = locked;
            c.baseAtk = baseAtk; c.baseHp = baseHp; c.baseDef = baseDef;
            c.affixes = new List<Affix>();
            if (affixes != null) for (int i = 0; i < affixes.Count; i++) c.affixes.Add(new Affix { type = affixes[i].type, value = affixes[i].value });
            c.legendary = new List<int>();
            if (legendary != null) for (int i = 0; i < legendary.Count; i++) c.legendary.Add(legendary[i]);
            return c;
        }
    }

    [System.Serializable]
    public class SaveData
    {
        public int version = 2;
        public bool hasSave = false;
        public int mainRoot = 0;
        public int mainPurity = 80;
        public int[] subRoots = new int[2];
        public int[] subPurity = new int[2];
        public int subCount = 0;
        public int stage = 0;
        public float qi = 0f;
        public int stones = 120, dust = 60, celestial = 0, ore = 6, herb = 6, essences = 0, pages = 2, tokens = 1;
        public int[] pills = new int[10 * 4];
        public int poison = 0;
        public int attrPillsTaken = 0;
        public int bonusAtk = 0, bonusHp = 0;
        public float bonusCrit = 0f, bonusCdr = 0f;
        public int bonusLuck = 0;
        public float[] bonusElem = new float[5];
        public int attrTakenRealm = 0;
        public int qualityTier = 1;
        public long luckBuffUntil = 0;
        public ItemData[] equipment = new ItemData[6];
        public List<ItemData> inventory = new List<ItemData>();
        public int artifactMask = 0;
        public int[] artifactLevels = new int[6];
        public int artifactMain = -1;
        public int artifactSub = -1;
        public int[] activeSlots = new int[3] { 0, -1, -1 };
        public int[] passiveSlots = new int[4] { 5, -1, -1, -1 };
        public int[] skillLevels = new int[9];
        public int furnaceLevel = 0, forgeLevel = 0;
        public int eliteCounter = 0, bossPurpleCounter = 0, bossOrangeCounter = 0;
        public int unlockedTier = 1;
        public string dailyDate = "";
        public int dailySpiritUsed = 0;
        public bool[] teleportsActivated = new bool[12];
        public bool[] veinsActivated = new bool[18];
        public bool[] stelesRead = new bool[12];
        public bool[] portalsFound = new bool[12];
        public bool[] chestsOpened = new bool[24];
        public bool[] worldBossDead = new bool[6];
        public bool autoPill = true;
        public bool vibrate = true;
        public float volume = 0.8f;
        public bool muted = false;
        public int nextUid = 1;
        public bool tutorialSeen = false;

        public void Normalize()
        {
            if (equipment == null || equipment.Length != 6) { var a = new ItemData[6]; if (equipment != null) for (int i = 0; i < Mathf.Min(6, equipment.Length); i++) a[i] = equipment[i]; equipment = a; }
            if (bonusElem == null || bonusElem.Length != 5) bonusElem = new float[5];
            if (qualityTier < 0 || qualityTier > 2) qualityTier = 1;
            if (inventory == null) inventory = new List<ItemData>();
            if (subRoots == null || subRoots.Length != 2) subRoots = new int[2];
            if (subPurity == null || subPurity.Length != 2) subPurity = new int[2];
            if (pills == null || pills.Length != 40) pills = new int[40];
            if (artifactLevels == null || artifactLevels.Length != 6) artifactLevels = new int[6];
            if (activeSlots == null || activeSlots.Length != 3) activeSlots = new int[3] { 0, -1, -1 };
            if (passiveSlots == null || passiveSlots.Length != 4) passiveSlots = new int[4] { 5, -1, -1, -1 };
            if (skillLevels == null || skillLevels.Length != 9) skillLevels = new int[9];
            FixBool(ref teleportsActivated, 12); FixBool(ref veinsActivated, 18); FixBool(ref stelesRead, 12);
            FixBool(ref portalsFound, 12); FixBool(ref chestsOpened, 24); FixBool(ref worldBossDead, 6);
            for (int i = 0; i < 6; i++)
            {
                if (equipment[i] != null && equipment[i].uid == 0) equipment[i] = null;
                if (equipment[i] != null) FixItem(equipment[i]);
            }
            for (int i = inventory.Count - 1; i >= 0; i--)
            {
                if (inventory[i] == null || inventory[i].uid == 0) inventory.RemoveAt(i);
                else FixItem(inventory[i]);
            }
            if (stage < 0) stage = 0; if (stage > 19) stage = 19;
            if (nextUid < 1) nextUid = 1;
        }
        static void FixBool(ref bool[] arr, int len) { if (arr == null || arr.Length != len) arr = new bool[len]; }
        static void FixItem(ItemData it)
        {
            if (it.name == null) it.name = "";
            if (it.affixes == null) it.affixes = new List<Affix>();
            if (it.legendary == null) it.legendary = new List<int>();
        }
    }

    public static class SaveSystem
    {
        const string Key = "guixu_mo_save_v2";
        public static SaveData Load()
        {
            try
            {
                string j = PlayerPrefs.GetString(Key, "");
                if (string.IsNullOrEmpty(j)) return new SaveData();
                var d = JsonUtility.FromJson<SaveData>(j);
                if (d == null) return new SaveData();
                d.Normalize();
                return d;
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError("[GuixuMo] SaveSystem.Load failed, using fresh save: " + e);
                return new SaveData();
            }
        }
        public static void Save(SaveData d)
        {
            if (d == null) return;
            d.Normalize();
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(d));
            PlayerPrefs.Save();
        }
        public static void Clear() { PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save(); }
    }

    public enum StatType { Atk = 0, HP = 1, Def = 2, Crit = 3, CritDmg = 4, CDR = 5, MPRegen = 6, Luck = 7, EliteDmg = 8, ElemJin = 9, ElemMu = 10, ElemShui = 11, ElemHuo = 12, ElemTu = 13 }

    public class SkillDef
    {
        public string name; public int elem; public string desc; public float cd; public float mp; public int unlockMajor; public bool active;
    }
    public class ArtifactDef
    {
        public string name; public string desc; public bool active; public float cd; public int elem;
    }
    public class LegendaryDef
    {
        public string name; public string desc;
    }
    public class SetDef
    {
        public string name; public string bonusDesc;
    }
    public class RecipeDef
    {
        public int pill; public int herb; public int ore; public int celestial; public int stones;
    }

    public static class GD
    {
        public static readonly string[] QualityNames = { "凡品", "灵品", "玄品", "地品", "天品", "仙品" };
        public static readonly Color[] QualityColors =
        {
            new Color(0.90f,0.88f,0.83f), new Color(0.55f,0.70f,0.53f), new Color(0.47f,0.63f,0.75f),
            new Color(0.67f,0.54f,0.78f), new Color(0.86f,0.62f,0.36f), new Color(0.82f,0.38f,0.33f)
        };
        public static readonly string[] SlotNames = { "兵刃", "法冠", "法袍", "履", "佩饰一", "佩饰二" };
        public static readonly string[] SlotBaseNames = { "兵刃", "法冠", "法袍", "履", "佩饰" };
        public static readonly string[] ElemNames = { "金", "木", "水", "火", "土" };
        public static readonly Color[] ElemColors =
        {
            new Color(0.80f,0.74f,0.48f), new Color(0.45f,0.66f,0.45f), new Color(0.42f,0.62f,0.74f),
            new Color(0.78f,0.40f,0.32f), new Color(0.68f,0.58f,0.42f)
        };
        public static readonly string[] RealmMajorNames = { "炼气", "筑基", "金丹", "元婴", "化神" };
        public static readonly string[] MinorNames = { "初期", "中期", "后期", "圆满" };
        public static readonly string[] RegionNames = { "竹海", "寒潭", "废道观", "石窟", "雪岭", "归墟" };
        public static readonly Vector2[] RegionCenters =
        {
            new Vector2(0, 0), new Vector2(430, 0), new Vector2(0, 430),
            new Vector2(0, -430), new Vector2(-430, 0), new Vector2(430, 430)
        };
        public static readonly int[] RegionMajor = { 0, 1, 2, 1, 3, 4 };
        public static readonly int[] RegionElement = { 1, 2, 0, 3, 2, 4 };
        public static readonly string[] RegionBoss = { "墨蛟", "寒潭妖蟒", "无面神像", "石窟山魈王", "冰魄巨灵", "归墟墨影" };
        public static readonly int[] RegionBossKind = { 4, 4, 5, 1, 6, 5 };
        public static readonly Color[] RegionGroundColors =
        {
            new Color(0.55f, 0.63f, 0.56f), new Color(0.52f, 0.60f, 0.62f), new Color(0.55f, 0.54f, 0.50f),
            new Color(0.40f, 0.43f, 0.44f), new Color(0.74f, 0.77f, 0.78f), new Color(0.32f, 0.36f, 0.38f)
        };
        public static readonly Color[] RegionFogColors =
        {
            new Color(0.78f, 0.83f, 0.80f), new Color(0.74f, 0.82f, 0.84f), new Color(0.80f, 0.79f, 0.74f),
            new Color(0.56f, 0.60f, 0.60f), new Color(0.86f, 0.89f, 0.90f), new Color(0.36f, 0.41f, 0.44f)
        };
        public static readonly string[] StatNames = { "攻击", "气血", "防御", "会心", "会伤", "冷却缩减", "回灵", "运势", "对精英伤害", "金系伤害", "木系伤害", "水系伤害", "火系伤害", "土系伤害" };
        public static readonly string[] LegendaryNames = { "遁光充能", "剑阵回响", "浴血归元", "法宝共鸣", "御风墨盾" };
        public static readonly string[] LegendaryDescs =
        {
            "遁光额外获得 1 次充能。", "第三段普攻额外释放一轮剑阵。",
            "击杀敌人回复 5% 气血。", "法宝冷却缩减 20%。", "御风时受到的伤害降低 20%。"
        };
        public static readonly string[] SetNames = { "青冥剑主", "玄水行者", "磐石岳主" };
        public static readonly string[] SetBonuses = { "2件：金系伤害 +12%", "2件：冷却缩减 +8%", "2件：防御 +20%，气血 +10%" };
        public static readonly string[] PillNames = { "回春丹", "聚灵丹", "筑基丹", "金丹丹", "元婴丹", "化神丹", "洗髓丹", "五行丹", "天象丹", "还魂丹" };
        public static readonly string[] PillQualityNames = { "下品", "中品", "上品", "极品" };
        public static readonly float[] PillQualityMult = { 0.8f, 1f, 1.2f, 1.5f };
        public static readonly LegendaryDef[] Legendaries =
        {
            new LegendaryDef { name = LegendaryNames[0], desc = LegendaryDescs[0] },
            new LegendaryDef { name = LegendaryNames[1], desc = LegendaryDescs[1] },
            new LegendaryDef { name = LegendaryNames[2], desc = LegendaryDescs[2] },
            new LegendaryDef { name = LegendaryNames[3], desc = LegendaryDescs[3] },
            new LegendaryDef { name = LegendaryNames[4], desc = LegendaryDescs[4] }
        };
        public static readonly SetDef[] Sets =
        {
            new SetDef { name = SetNames[0], bonusDesc = SetBonuses[0] },
            new SetDef { name = SetNames[1], bonusDesc = SetBonuses[1] },
            new SetDef { name = SetNames[2], bonusDesc = SetBonuses[2] }
        };
        public static readonly SkillDef[] Actives =
        {
            new SkillDef { name = "青冥剑诀", elem = 0, cd = 5f, mp = 12f, unlockMajor = 0, active = true, desc = "向前斩出墨色剑光，对前方扇形范围造成 180% 攻击伤害。" },
            new SkillDef { name = "离火符", elem = 3, cd = 8f, mp = 20f, unlockMajor = 1, active = true, desc = "掷出符箓，短暂延迟后爆炸，造成 220% 伤害并灼烧 3 秒。" },
            new SkillDef { name = "玄水缚", elem = 2, cd = 10f, mp = 18f, unlockMajor = 1, active = true, desc = "在目标处化作水牢，对 5 米内敌人造成 90% 伤害并减速 50% 持续 4 秒。" },
            new SkillDef { name = "万木回春", elem = 1, cd = 14f, mp = 25f, unlockMajor = 2, active = true, desc = "回复 25% 最大气血，并震退周围敌人，造成 120% 伤害。" },
            new SkillDef { name = "磐石印", elem = 4, cd = 12f, mp = 20f, unlockMajor = 2, active = true, desc = "获得 20% 最大气血的护盾 6 秒，震地造成 120% 伤害并眩晕 1 秒。" }
        };
        public static readonly SkillDef[] Passives =
        {
            new SkillDef { name = "剑心通明", elem = 0, unlockMajor = 0, active = false, desc = "每层会心 +1.5%。" },
            new SkillDef { name = "灵息绵长", elem = 2, unlockMajor = 1, active = false, desc = "每层回灵速度 +8%。" },
            new SkillDef { name = "五行归元", elem = 1, unlockMajor = 2, active = false, desc = "每层五行伤害 +2%。" },
            new SkillDef { name = "踏雪无痕", elem = 2, unlockMajor = 3, active = false, desc = "每层遁光充能时间 -3%。" }
        };
        public static readonly ArtifactDef[] Artifacts =
        {
            new ArtifactDef { name = "青冥飞剑", active = true, cd = 30f, elem = 0, desc = "主动：召唤飞剑阵，对周围敌人造成多段伤害。" },
            new ArtifactDef { name = "玄龟盾", active = true, cd = 35f, elem = 4, desc = "主动：凝聚玄龟护盾，吸收 30% 最大气血伤害，持续 8 秒。" },
            new ArtifactDef { name = "镇魂铃", active = true, cd = 28f, elem = 0, desc = "主动：铃声震魂，眩晕 8 米内敌人 3 秒并造成伤害。" },
            new ArtifactDef { name = "乾坤镜", active = false, cd = 0f, elem = 4, desc = "被动：受击时反弹部分伤害给攻击者。" },
            new ArtifactDef { name = "聚灵珠", active = false, cd = 0f, elem = 2, desc = "被动：回灵速度 +20%，每级额外 +4%。" },
            new ArtifactDef { name = "山河尺", active = false, cd = 0f, elem = 0, desc = "被动：对精英与首领伤害 +15%，每级额外 +3%。" }
        };
        public static readonly RecipeDef[] Recipes =
        {
            new RecipeDef { pill = 0, herb = 5, stones = 20 },
            new RecipeDef { pill = 1, herb = 5, stones = 30 },
            new RecipeDef { pill = 2, herb = 10, ore = 5, stones = 100 },
            new RecipeDef { pill = 3, herb = 20, ore = 10, celestial = 2, stones = 300 },
            new RecipeDef { pill = 4, herb = 30, celestial = 5, stones = 800 },
            new RecipeDef { pill = 5, herb = 50, celestial = 10, stones = 1500 },
            new RecipeDef { pill = 6, herb = 15, stones = 200 },
            new RecipeDef { pill = 7, herb = 20, celestial = 3, stones = 300 },
            new RecipeDef { pill = 8, herb = 12, stones = 150 },
            new RecipeDef { pill = 9, herb = 8, celestial = 1, stones = 100 }
        };

        public static int Major(int stage) { return Mathf.Clamp(stage / 4, 0, 4); }
        public static int Minor(int stage) { return Mathf.Clamp(stage % 4, 0, 3); }
        public static string RealmName(int stage) { return RealmMajorNames[Major(stage)] + MinorNames[Minor(stage)]; }
        public static float QiReq(int stage) { return Mathf.Round(60f * Mathf.Pow(1.27f, stage)); }
        public static int ActiveSlots(int stage) { int m = Major(stage); return m >= 2 ? 3 : (m >= 1 ? 2 : 1); }
        public static int PassiveSlots(int stage) { int m = Major(stage); return Mathf.Clamp(m + 1, 1, 4); }
        public static int SkillCap(int stage) { int m = Major(stage); return m == 0 ? 3 : (m == 1 ? 5 : (m == 2 ? 7 : (m == 3 ? 8 : 10))); }
        public static bool SkillUnlocked(int id, int stage)
        {
            int m = Major(stage);
            if (id < 5) return Actives[id].unlockMajor <= m;
            return Passives[id - 5].unlockMajor <= m;
        }
        public static int BreakthroughPill(int major) { return 2 + Mathf.Clamp(major, 0, 3); }
        public static int RegionAt(Vector3 pos)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < RegionCenters.Length; i++)
            {
                float d = (new Vector2(pos.x, pos.z) - RegionCenters[i]).sqrMagnitude;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }
        public static int Beats(int a) { return a == 0 ? 1 : (a == 1 ? 3 : (a == 3 ? 2 : (a == 2 ? 4 : 0))); }
        public static float ElemMultiplier(int atkElem, int defElem)
        {
            if (atkElem < 0 || defElem < 0) return 1f;
            if (atkElem == defElem) return 1f;
            if (Beats(atkElem) == defElem) return 1.25f;
            if (Beats(defElem) == atkElem) return 0.8f;
            return 1f;
        }
        public static int PillCount(SaveData d, int pill)
        {
            int n = 0;
            for (int q = 0; q < 4; q++) n += d.pills[pill * 4 + q];
            return n;
        }
        public static int HighestPillQuality(SaveData d, int pill)
        {
            for (int q = 3; q >= 0; q--) if (d.pills[pill * 4 + q] > 0) return q;
            return -1;
        }
        public static bool ConsumePill(SaveData d, int pill, out int quality)
        {
            quality = HighestPillQuality(d, pill);
            if (quality < 0) return false;
            d.pills[pill * 4 + quality]--;
            return true;
        }
        public static bool IsLuckBuff(SaveData d) { return Items.IsLuckBuff(d); }
        public static string StatValueText(int type, float v)
        {
            switch (type)
            {
                case 0: case 1: case 2: case 6:
                    return StatNames[type] + " +" + v.ToString("0.#");
                default:
                    if (type == 4) return StatNames[type] + " +" + v.ToString("0.#") + "%";
                    return StatNames[type] + " +" + v.ToString("0.#") + "%";
            }
        }
    }

    public static class InkMath
    {
        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }
    }
}
