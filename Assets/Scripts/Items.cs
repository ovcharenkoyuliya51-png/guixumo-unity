using System;
using System.Collections.Generic;
using UnityEngine;

namespace GuixuMo
{
    /// <summary>装备生成、属性计算、穿戴/分解/强化与掉落规则。</summary>
    public static class Items
    {
        public static readonly string[] SlotNames = { "兵刃", "法冠", "法袍", "履", "佩饰" };

        public static int AddItem(SaveData d, ItemData it)
        {
            it.uid = d.nextUid++;
            d.inventory.Add(it);
            return it.uid;
        }

        public static ItemData FindItem(SaveData d, int uid)
        {
            for (int i = 0; i < d.inventory.Count; i++) if (d.inventory[i].uid == uid) return d.inventory[i];
            for (int i = 0; i < 6; i++) if (d.equipment[i] != null && d.equipment[i].uid == uid) return d.equipment[i];
            return null;
        }

        public static void RemoveItem(SaveData d, int uid)
        {
            for (int i = d.inventory.Count - 1; i >= 0; i--) if (d.inventory[i].uid == uid) { d.inventory.RemoveAt(i); return; }
            for (int i = 0; i < 6; i++) if (d.equipment[i] != null && d.equipment[i].uid == uid) { d.equipment[i] = null; return; }
        }

        public static string ItemName(ItemData it)
        {
            string refine = it.refine > 0 ? " +" + it.refine : "";
            return it.name + refine;
        }

        public static string QualityLabel(ItemData it)
        {
            return GD.QualityNames[Mathf.Clamp(it.quality, 0, GD.QualityNames.Length - 1)];
        }

        public static Color QualityColor(ItemData it)
        {
            return GD.QualityColors[Mathf.Clamp(it.quality, 0, GD.QualityColors.Length - 1)];
        }

        static string Pick(SaveData d, int rng, string[] arr)
        {
            return arr[(int)(InkMath.Hash(rng, 31, 7) * arr.Length) % arr.Length];
        }

        static readonly string[] Prefix =
        {
            "青冥", "玄铁", "离火", "寒潭", "枯木", "磐石", "流云", "白霜", "归墟", "墨渊",
            "赤霄", "幽篁", "太清", "无极", "素纱", "星陨", "雷泽", "秋水", "长夜", "空山",
            "沧澜", "碧落", "紫霄", "霜华", "丹霞", "碧水", "青岚", "踏雪", "听风", "观澜"
        };
        static readonly string[][] Nouns =
        {
            new[] { "剑", "刀", "枪", "尺", "刺", "笔" },
            new[] { "冠", "巾", "簪", "笠", "额饰" },
            new[] { "袍", "衣", "衫", "氅", "道衣" },
            new[] { "履", "靴", "履", "踏云鞋", "鹿皮靴" },
            new[] { "佩", "玉", "环", "坠", "令" }
        };

        public static int RollQuality(SaveData d, int region, bool boss, bool isElite, bool treasure)
        {
            // 基础权重 白55 绿28 蓝11.5 紫4.5 橙0.95 红0.05
            float regionBonus = Mathf.Clamp(region, 0, 5) * 0.35f;
            float luck = 1f + (d.bonusLuck + (IsLuckBuff(d) ? 20 : 0)) * 0.01f;
            if (luck > 2f) luck = 2f;
            float[] w = new float[6];
            w[0] = 55f; w[1] = 28f * luck + regionBonus * 4f; w[2] = 11.5f * luck + regionBonus * 6f;
            w[3] = 4.5f * luck + regionBonus * 4f; w[4] = 0.95f * luck + regionBonus * 1.4f + (boss ? 1.2f : 0f) + (treasure ? 0.8f : 0f);
            w[5] = 0.05f * luck + regionBonus * 0.15f + (boss ? 0.15f : 0f);
            // 大境界保底
            int major = GD.Major(d.stage);
            if (major == 0) { w[4] *= 0.1f; w[5] = 0f; }
            if (major == 1) { w[4] *= 0.35f; w[5] *= 0.15f; }
            if (region >= 4) { w[4] *= 1.3f; }
            if (isElite) { w[2] += 4f; w[3] += 0.8f; }
            int total = 0; for (int i = 0; i < 6; i++) total += Mathf.Max(1, Mathf.RoundToInt(w[i] * 100f));
            int roll = Mathf.FloorToInt(InkMath.Hash(boss ? 17 : 13, UnityEngine.Random.Range(0, 100000), 5) * total);
            if (roll < 0) roll = 0;
            int acc = 0;
            for (int i = 0; i < 6; i++)
            {
                acc += Mathf.Max(1, Mathf.RoundToInt(w[i] * 100f));
                if (roll < acc) return i;
            }
            return 0;
        }

        public static bool IsLuckBuff(SaveData d)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            return d.luckBuffUntil > now;
        }

        public static float RandValue(int type, int quality, int ilvl, int rng)
        {
            float baseV;
            switch (type)
            {
                case 0: baseV = 6f + ilvl * 1.8f; break;
                case 1: baseV = 28f + ilvl * 9f; break;
                case 2: baseV = 5f + ilvl * 1.3f; break;
                case 3: baseV = 1.5f + ilvl * 0.12f; break;
                case 4: baseV = 4f + ilvl * 0.25f; break;
                case 5: baseV = 0.8f + ilvl * 0.06f; break;
                case 6: baseV = 6f + ilvl * 0.4f; break;
                case 7: baseV = 2f + ilvl * 0.15f; break;
                default: baseV = 1.2f + ilvl * 0.10f; break;
            }
            float spread = 0.8f + InkMath.Hash(rng, 3, 11) * 0.4f;
            float qMult = 1f + quality * 0.16f;
            float cap = type == 5 ? 12f : (type == 3 ? 8f : 999f);
            return Mathf.Min(cap, Mathf.Round(baseV * spread * qMult * 10f) / 10f);
        }

        public static ItemData Generate(SaveData d, int ilvl, int ilvlBonus, int quality)
        {
            int major = GD.Major(d.stage);
            int slot = UnityEngine.Random.Range(0, 6);
            int fixedSlot = slot >= 4 ? 4 : slot;
            var it = new ItemData();
            it.slot = slot; it.ilvl = ilvl; it.quality = Mathf.Clamp(quality, 0, 5);
            it.realmReq = major;
            it.setId = -1;
            it.name = Pick(d, UnityEngine.Random.Range(0, 9999), Prefix) + Pick(d, UnityEngine.Random.Range(0, 9999), Nouns[slot >= 4 ? 4 : slot]);
            it.baseAtk = Mathf.RoundToInt((fixedSlot == 0 ? 12f : 5f) * (1f + ilvl * 0.16f)) + UnityEngine.Random.Range(0, 3);
            it.baseHp = Mathf.RoundToInt((fixedSlot == 2 ? 80f : 36f) * (1f + ilvl * 0.15f));
            it.baseDef = Mathf.RoundToInt((fixedSlot == 1 || fixedSlot == 3 ? 8f : 4f) * (1f + ilvl * 0.14f));
            int randomCount = it.quality == 0 ? 0 : it.quality == 1 ? 1 : it.quality == 2 ? 2 : it.quality == 3 ? 3 : it.quality == 4 ? 3 : 4;
            if (it.quality >= 5) randomCount = 4;
            // 主灵根偏向：约一半随机词缀偏主灵根
            int mainElem = d.mainRoot;
            for (int i = 0; i < randomCount; i++)
            {
                int t;
                float r = InkMath.Hash(it.ilvl + i * 13, UnityEngine.Random.Range(3, 7777), 5);
                if (r < 0.5f)
                {
                    int choice = UnityEngine.Random.Range(0, 4);
                    if (choice == 0) t = 9 + mainElem;
                    else if (choice == 1) t = UnityEngine.Random.Range(0, 3);
                    else if (choice == 2) t = UnityEngine.Random.Range(3, 9);
                    else t = UnityEngine.Random.Range(9, 14);
                }
                else t = UnityEngine.Random.Range(0, 14);
                // 去重（元素伤害可重复但不同）
                bool dup = false;
                for (int k = 0; k < it.affixes.Count; k++) if (it.affixes[k].type == t) dup = true;
                if (dup && t < 9) { t = UnityEngine.Random.Range(0, 9); }
                it.affixes.Add(new Affix { type = t, value = RandValue(t, it.quality, ilvl, UnityEngine.Random.Range(0, 99999)) });
            }
            if (it.quality >= 3 && UnityEngine.Random.value < (it.quality == 3 ? 0.45f : 0.85f))
            {
                int sid = UnityEngine.Random.Range(0, GD.Sets.Length);
                it.setId = sid;
            }
            if (it.quality >= 4)
            {
                int lid = UnityEngine.Random.Range(0, 5);
                AddLegendary(it, lid);
            }
            if (it.quality >= 5)
            {
                int lid = UnityEngine.Random.Range(0, 5);
                if (!it.legendary.Contains(lid)) AddLegendary(it, lid);
            }
            return it;
        }

        public static void AddLegendary(ItemData it, int lid)
        {
            if (lid < 0 || lid > 4) return;
            if (!it.legendary.Contains(lid)) it.legendary.Add(lid);
        }

        public static float RefineMult(ItemData it) { return 1f + it.refine * 0.03f; }

        public static void ItemStats(ItemData it, out int atk, out int hp, out int def, out Dictionary<int, float> extra)
        {
            float m = RefineMult(it);
            atk = Mathf.RoundToInt(it.baseAtk * m);
            hp = Mathf.RoundToInt(it.baseHp * m);
            def = Mathf.RoundToInt(it.baseDef * m);
            if (it.refine > 0)
            {
                int bonusPer5 = it.refine / 5;
                if (bonusPer5 > 0) { atk = Mathf.RoundToInt(atk * (1f + bonusPer5 * 0.02f)); hp = Mathf.RoundToInt(hp * (1f + bonusPer5 * 0.02f)); def = Mathf.RoundToInt(def * (1f + bonusPer5 * 0.02f)); }
            }
            extra = new Dictionary<int, float>();
            // 满淬炼强化首词缀
            float extraBoost = it.refine >= 10 ? 1f + (it.refine / 10) * 0.05f : 1f;
            for (int i = 0; i < it.affixes.Count; i++)
            {
                var a = it.affixes[i];
                float v = a.value * extraBoost;
                if (!extra.ContainsKey(a.type)) extra[a.type] = 0f;
                extra[a.type] += v;
            }
        }

        public static int EquippedIlvlSum(SaveData d)
        {
            int s = 0; for (int i = 0; i < 6; i++) if (d.equipment[i] != null) s += d.equipment[i].ilvl;
            return s;
        }
    }

    public class PlayerStats
    {
        public float atk = 10, hp = 100, def = 0, crit = 5, critDmg = 150, cdr = 0, mpRegen = 100, luck = 0, eliteDmg = 0;
        public float[] elem = new float[5];
        public bool legendDodgeCharge, legendSwordArray, legendBlood, legendArtifact, legendWindShield;
        public bool setJin, setShui, setTu;
    }

    public static class StatCalc
    {
        public static float RealmAtk(int stage) { return 10f * Mathf.Pow(1.17f, stage); }
        public static float RealmHp(int stage) { return 100f * Mathf.Pow(1.19f, stage); }
        public static float RealmDef(int stage) { return 8f * Mathf.Pow(1.15f, stage); }

        public static PlayerStats Compute(SaveData d)
        {
            var s = new PlayerStats();
            int stage = Mathf.Clamp(d.stage, 0, 19);
            int major = GD.Major(stage);
            s.atk = RealmAtk(stage); s.hp = RealmHp(stage); s.def = RealmDef(stage);
            s.crit = 5f; s.critDmg = 150f; s.cdr = 0f; s.mpRegen = 100f; s.luck = 0f; s.eliteDmg = 0f;
            float refineAtk = 0f, refineHp = 0f, refineDef = 0f;
            int[] setCount = new int[3];
            for (int i = 0; i < 6; i++)
            {
                var it = d.equipment[i];
                if (it == null) continue;
                int atk, hp, def; Dictionary<int, float> extra;
                Items.ItemStats(it, out atk, out hp, out def, out extra);
                refineAtk += atk; refineHp += hp; refineDef += def;
                foreach (var kv in extra)
                {
                    int t = kv.Key; float v = kv.Value;
                    switch (t)
                    {
                        case 0: refineAtk += v; break;
                        case 1: refineHp += v; break;
                        case 2: refineDef += v; break;
                        case 3: s.crit += v; break;
                        case 4: s.critDmg += v; break;
                        case 5: s.cdr += v; break;
                        case 6: s.mpRegen += v; break;
                        case 7: s.luck += v; break;
                        case 8: s.eliteDmg += v; break;
                        default: if (t >= 9 && t <= 13) s.elem[t - 9] += v; break;
                    }
                }
                if (it.setId >= 0 && it.setId < 3) setCount[it.setId]++;
                if (it.legendary != null)
                    for (int k = 0; k < it.legendary.Count; k++)
                    {
                        int lid = it.legendary[k];
                        if (lid == 0) s.legendDodgeCharge = true;
                        else if (lid == 1) s.legendSwordArray = true;
                        else if (lid == 2) s.legendBlood = true;
                        else if (lid == 3) s.legendArtifact = true;
                        else if (lid == 4) s.legendWindShield = true;
                    }
            }
            s.atk = s.atk + refineAtk;
            s.hp = s.hp + refineHp;
            s.def = s.def + refineDef;
            // 灵根
            float purityMult = 1f + (d.mainPurity - 80f) / 100f * 0.4f;
            s.elem[d.mainRoot] += 20f * purityMult;
            for (int i = 0; i < 2; i++) if (d.subCount > i) s.elem[d.subRoots[i]] += 10f * (0.6f + d.subPurity[i] / 100f * 0.4f);
            // 灵脉区域加成在 Game 中按区域附加
            // 套装
            if (setCount[0] >= 2) { s.setJin = true; s.elem[0] += 12f; }
            if (setCount[1] >= 2) { s.setShui = true; s.cdr += 8f; }
            if (setCount[2] >= 2) { s.setTu = true; s.def = s.def * 1.2f; s.hp = s.hp * 1.1f; s.elem[4] += 10f; }
            // 属性丹永久属性
            s.atk += d.bonusAtk; s.hp += d.bonusHp; s.crit += d.bonusCrit; s.cdr += d.bonusCdr;
            s.luck += d.bonusLuck;
            for (int i = 0; i < 5; i++) s.elem[i] += d.bonusElem[i];
            // 法宝
            if (d.artifactSub == 4) s.mpRegen += 20f + d.artifactLevels[4] * 4f; // 聚灵珠
            if (d.artifactSub == 5) s.eliteDmg += 15f + d.artifactLevels[5] * 3f; // 山河尺
            // 功法层数
            for (int i = 0; i < 4; i++)
            {
                int id = 5 + i;
                int lv = d.skillLevels[id];
                if (lv <= 0) continue;
                if (i == 0) s.crit += 1.5f * lv;
                else if (i == 1) s.mpRegen *= (1f + 0.08f * lv);
                else if (i == 2) { for (int e = 0; e < 5; e++) s.elem[e] += 2f * lv; }
            }
            // 上限
            if (s.cdr > 40f) s.cdr = 40f;
            if (s.crit > 70f) s.crit = 70f;
            s.mpRegen = Mathf.Max(20f, s.mpRegen);
            return s;
        }

        public static string SkillName(int id) { return id < 5 ? GD.Actives[id].name : GD.Passives[id - 5].name; }
    }
}
