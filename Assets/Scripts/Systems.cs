using System.Collections.Generic;
using UnityEngine;

namespace GuixuMo
{
    /// <summary>洞府功能：炼器、炼丹、功法、法宝、传送、图鉴与每日。</summary>
    public partial class Game
    {
        public float forgeFeedbackUntil = 0f;
        public string forgeFeedback = "";
        public int refineTargetSlot = -1;
        public int bagPage = 0;
        public string dailyKey()
        {
            return System.DateTime.Now.ToString("yyyy-MM-dd");
        }

        public void RefreshDaily()
        {
            string k = dailyKey();
            if (Data.dailyDate != k) { Data.dailyDate = k; Data.dailySpiritUsed = 0; }
        }

        public int ForgeCost() { return 40 + Data.forgeLevel * 30; }
        public int FurnaceCost() { return 80 + Data.furnaceLevel * 100; }

        public void UpgradeForge()
        {
            if (Data.forgeLevel >= 2) { Feedback("器坊已至玄阶"); return; }
            int c = ForgeCost();
            if (Data.stones < c) { Feedback("灵石不足（需 " + c + "）"); return; }
            Data.stones -= c; Data.forgeLevel++; Feedback("器坊升级成功，淬炼与洗练更省灵尘");
            ApplyStats(false); SaveAll();
        }

        public void UpgradeFurnace()
        {
            if (Data.furnaceLevel >= 2) { Feedback("丹炉已至玄阶"); return; }
            int c = FurnaceCost();
            if (Data.stones < c) { Feedback("灵石不足（需 " + c + "）"); return; }
            Data.stones -= c; Data.furnaceLevel++; Feedback("丹炉升级成功，高品质丹药概率提升"); SaveAll();
        }

        public void Feedback(string msg)
        {
            forgeFeedback = msg; forgeFeedbackUntil = Time.unscaledTime + 3f;
            Toast(msg);
        }

        public void ForgeBlueprint(int quality)
        {
            int ilvl = CurrentIlvl();
            int stoneCost = (quality + 1) * 45 + Data.forgeLevel * 10;
            int oreCost = quality + 1;
            int dustCost = (quality + 1) * 12;
            if (Data.stones < stoneCost || Data.ore < oreCost || Data.dust < dustCost)
            { Feedback("材料不足：灵石" + stoneCost + " 矿材" + oreCost + " 灵尘" + dustCost); return; }
            Data.stones -= stoneCost; Data.ore -= oreCost; Data.dust -= dustCost;
            int maxQ = Mathf.Min(4, quality + (Random.value < 0.18f + Data.forgeLevel * 0.06f ? 1 : 0));
            var it = Items.Generate(Data, ilvl, Data.forgeLevel, maxQ);
            if (Data.inventory.Count >= 80) { Data.dust += 20; Feedback("背包已满，图谱化为灵尘 +20"); SaveAll(); return; }
            Items.AddItem(Data, it);
            Feedback("炼制出 " + Items.QualityLabel(it) + "「" + it.name + "」");
            SaveAll();
        }

        /// <summary>炼器·材料随机炼器：投入矿材/灵尘，随机部位、随机品质，产出可重铸词缀的装备。</summary>
        public void ForgeRandomFromMaterials()
        {
            int oreCost = 3 + Data.forgeLevel, dustCost = 18 + Data.forgeLevel * 8;
            if (Data.ore < oreCost || Data.dust < dustCost) { Feedback("材料不足：矿材" + oreCost + " 灵尘" + dustCost); return; }
            Data.ore -= oreCost; Data.dust -= dustCost;
            int q = 0;
            float r = Random.value * 100f - Data.forgeLevel * 6f;
            q = r < 6f ? 4 : r < 22f ? 3 : r < 50f ? 2 : r < 82f ? 1 : 0;
            var it = Items.Generate(Data, CurrentIlvl(), Data.forgeLevel, q, -1, -1);
            if (Data.inventory.Count >= 80) { Data.dust += 20; Feedback("背包已满，装备分解为灵尘 +20"); SaveAll(); return; }
            Items.AddItem(Data, it);
            Feedback("炼器炉开：得 " + Items.QualityLabel(it) + "「" + it.name + "」，可在器坊重铸词缀");
            SaveAll();
        }

        /// <summary>炼器·重铸全部词缀：消耗灵尘与矿材，重新随机洗出全部词缀（品质与基础属性不变）。</summary>
        public void RerollAllAffixes(int uid)
        {
            var it = Items.FindItem(Data, uid); if (it == null) { Feedback("未选择装备"); return; }
            if (it.affixes == null || it.affixes.Count == 0) { Feedback("该装备没有可重铸词缀"); return; }
            int cost = 18 + it.quality * 8 + it.ilvl * 2;
            int oreCost = 1 + it.quality / 2;
            if (Data.dust < cost || Data.ore < oreCost) { Feedback("材料不足：灵尘" + cost + " 矿材" + oreCost); return; }
            Data.dust -= cost; Data.ore -= oreCost;
            for (int i = 0; i < it.affixes.Count; i++)
            {
                int t = Random.Range(0, 16);
                float v = Items.RandValue(t, it.quality, it.ilvl, Random.Range(0, 99999));
                it.affixes[i] = new Affix { type = t, value = v };
            }
            ApplyStats(false);
            Feedback("词缀已重铸：" + it.name + " 重新获得 " + it.affixes.Count + " 条随机词缀");
            SaveAll();
        }

        public int RefineCost(ItemData it) { return 8 + it.refine * 3 + (Data.forgeLevel == 0 ? 4 : Data.forgeLevel == 1 ? 2 : 0); }
        public void RefineItem(int uid)
        {
            var it = Items.FindItem(Data, uid); if (it == null) { Feedback("未选择装备"); return; }
            if (it.refine >= 15) { Feedback("已达 +15 上限"); return; }
            if (!CanUseRealm(it)) { Feedback("境界不足，无法淬炼"); return; }
            int c = RefineCost(it);
            if (Data.dust < c) { Feedback("灵尘不足（需 " + c + "）"); return; }
            Data.dust -= c; it.refine++;
            ApplyStats(false); Feedback(it.name + " 淬炼至 +" + it.refine); SaveAll();
        }

        public bool CanUseRealm(ItemData it)
        {
            return GD.Major(Data.stage) >= it.realmReq || it.realmReq <= 0;
        }

        public void RerollAffix(int uid, int affixIndex)
        {
            var it = Items.FindItem(Data, uid); if (it == null) { Feedback("未选择装备"); return; }
            if (it.affixes == null || it.affixes.Count == 0) { Feedback("该装备没有可洗练词缀"); return; }
            if (affixIndex < 0 || affixIndex >= it.affixes.Count) affixIndex = 0;
            int cost = 6 + it.quality * 4 + (Data.forgeLevel == 0 ? 6 : 0);
            if (Data.dust < cost) { Feedback("灵尘不足（需 " + cost + "）"); return; }
            Data.dust -= cost;
            var old = it.affixes[affixIndex];
            int t = Random.Range(0, 14);
            float v = Items.RandValue(t, it.quality, it.ilvl, Random.Range(0, 99999));
            it.affixes[affixIndex] = new Affix { type = t, value = v };
            ApplyStats(false);
            Feedback("洗练：" + GD.StatNames[old.type] + " → " + GD.StatNames[t] + " +" + v.ToString("0.#") + "%");
            SaveAll();
        }

        public void TransferRefine(int fromUid, int toUid)
        {
            var from = Items.FindItem(Data, fromUid); var to = Items.FindItem(Data, toUid);
            if (from == null || to == null || from.uid == to.uid) { Feedback("选择两件装备"); return; }
            if (from.slot != to.slot) { Feedback("只能转移到同部位装备"); return; }
            if (from.refine <= 0) { Feedback("来源装备没有淬炼等级"); return; }
            if (to.refine >= from.refine) { Feedback("目标已有更高或同等淬炼"); return; }
            int cost = 10 + from.refine * 2;
            if (Data.dust < cost) { Feedback("灵尘不足（需 " + cost + "）"); return; }
            Data.dust -= cost; to.refine = from.refine; from.refine = 0;
            ApplyStats(false); Feedback("淬炼等级已转移至 " + to.name); SaveAll();
        }

        public void RerollLegendary(int uid, int lid)
        {
            var it = Items.FindItem(Data, uid); if (it == null) { Feedback("未选择装备"); return; }
            if (it.legendary == null || it.legendary.Count == 0) { Feedback("该装备没有传奇词缀"); return; }
            if (Data.celestial < 1) { Feedback("天工石不足"); return; }
            Data.celestial--;
            // 重铸只提升词缀携带的确定性，目前传奇效果不随数值浮动，因此给一个临时说明和小幅补偿
            Data.dust += 15;
            Feedback("传奇重铸：词缀已稳固，返还灵尘 +15"); SaveAll();
        }

        public int PillRecipeCost(int pill, int quality)
        {
            var r = GD.Recipes[pill];
            return r.herb;
        }

        public int PillQualityChance(float furnaceBoost)
        {
            float a = Random.value - furnaceBoost;
            if (a < 0.02f) return 3;
            if (a < 0.12f) return 2;
            if (a < 0.38f) return 1;
            return 0;
        }

        public void MakePill(int pill, bool manual)
        {
            var r = GD.Recipes[pill];
            if (Data.herb < r.herb || Data.stones < r.stones || Data.ore < r.ore || Data.celestial < r.celestial)
            { Feedback("材料不足：药材" + r.herb + " 灵石" + r.stones + (r.ore > 0 ? " 矿材" + r.ore : "") + (r.celestial > 0 ? " 天工石" + r.celestial : "")); return; }
            Data.herb -= r.herb; Data.stones -= r.stones; Data.ore -= r.ore; Data.celestial -= r.celestial;
            float boost = Data.furnaceLevel * 0.06f + (manual ? 0.12f : 0f) + (Data.mainRoot == 1 ? 0.05f : 0f);
            // 手动火候：做一次简单时机判定，自动取标准
            if (manual)
            {
                float rhythm = Mathf.PingPong(Time.time * 1.7f, 1f);
                if (rhythm < 0.28f || rhythm > 0.72f) boost += 0.12f;
            }
            int q = PillQualityChance(boost);
            if (Random.value < 0.08f && !manual) q = 0; // 自动炼制保底标准
            Data.pills[pill * 4 + q]++;
            Feedback("炼成 " + GD.PillNames[pill] + "·" + GD.PillQualityNames[q]);
            SaveAll();
        }

        public int PillOwnedOnPage(int pill)
        {
            int n = 0; for (int q = 0; q < 4; q++) n += Data.pills[pill * 4 + q];
            return n;
        }

        public void UseSkillBook(int id)
        {
            if (!GD.SkillUnlocked(id, Data.stage)) { Feedback("境界不足，尚未参悟此功法"); return; }
            int cap = GD.SkillCap(Data.stage);
            if (Data.skillLevels[id] >= cap) { Feedback("已达当前境界层数上限"); return; }
            if (Data.pages < 1) { Feedback("缺少功法残页"); return; }
            Data.pages--; Data.skillLevels[id]++;
            ApplyStats(false);
            Feedback(StatCalc.SkillName(id) + " 升至 " + Data.skillLevels[id] + " 层");
            SaveAll();
        }

        public void AssignSkill(int id, int slot, bool active)
        {
            if (!GD.SkillUnlocked(id, Data.stage)) { Feedback("境界不足，无法装备"); return; }
            if (active)
            {
                if (slot < 0 || slot >= GD.ActiveSlots(Data.stage)) return;
                for (int i = 0; i < Data.activeSlots.Length; i++) if (Data.activeSlots[i] == id) Data.activeSlots[i] = -1;
                Data.activeSlots[slot] = id;
            }
            else
            {
                if (slot < 0 || slot >= GD.PassiveSlots(Data.stage)) return;
                for (int i = 0; i < Data.passiveSlots.Length; i++) if (Data.passiveSlots[i] == id) Data.passiveSlots[i] = -1;
                Data.passiveSlots[slot] = id;
            }
            ApplyStats(false); SaveAll();
        }

        public void LearnArtifact(int id)
        {
            if ((Data.artifactMask & (1 << id)) != 0) { Feedback("已获得者法宝"); return; }
            int costStone = 200 + id * 150;
            int costCel = 2 + id;
            if (Data.stones < costStone || Data.celestial < costCel) { Feedback("材料不足：灵石" + costStone + " 天工石" + costCel); return; }
            Data.stones -= costStone; Data.celestial -= costCel; Data.artifactMask |= (1 << id);
            if (Data.artifactMain < 0 && GD.Artifacts[id].active) Data.artifactMain = id;
            if (Data.artifactSub < 0 && !GD.Artifacts[id].active) Data.artifactSub = id;
            ApplyStats(false); Feedback("获得法宝「" + GD.Artifacts[id].name + "」"); SaveAll();
        }

        public void UpgradeArtifact(int id)
        {
            if ((Data.artifactMask & (1 << id)) == 0) { Feedback("尚未拥有此法宝"); return; }
            if (Data.artifactLevels[id] >= 9) { Feedback("法宝已满级"); return; }
            int cost = 20 + Data.artifactLevels[id] * 15;
            if (Data.dust < cost) { Feedback("灵尘不足（需 " + cost + "）"); return; }
            Data.dust -= cost; Data.artifactLevels[id]++;
            ApplyStats(false); Feedback(GD.Artifacts[id].name + " 升至 " + Data.artifactLevels[id] + " 级"); SaveAll();
        }

        public void SetArtifact(bool main, int id)
        {
            if ((Data.artifactMask & (1 << id)) == 0) return;
            if (main) { if (!GD.Artifacts[id].active) { Feedback("主法宝槽仅可装备主动法宝"); return; } Data.artifactMain = id; }
            else { if (GD.Artifacts[id].active) { Feedback("副法宝槽仅可装备被动法宝"); return; } Data.artifactSub = id; }
            ApplyStats(false); SaveAll(); Toast("法宝已装备");
        }

        public void TeleportTo(int index)
        {
            if (index < 0 || index >= 12) return;
            if (!Data.teleportsActivated[index]) { Toast("该传送阵尚未激活"); return; }
            Vector3 p = World.TeleportPos(index);
            if (inSecret) ExitSecret(false);
            player.transform.position = new Vector3(p.x, 0.2f, p.z);
            panel = ""; subTab = "";
            Toast("传送至 " + GD.RegionNames[index / 2]);
            Fx.Ring(p, new Color(0.55f, 0.78f, 0.72f), 5f, 0.7f);
            SaveAll();
        }

        public void GoHome()
        {
            if (inSecret) ExitSecret(false);
            panel = ""; subTab = "";
            player.transform.position = new Vector3(0, 0.2f, 6f);
            Toast("返回洞府");
        }

        public void ReturnToSplash()
        {
            SaveAll();
            panel = ""; subTab = "";
            State = GameState.Splash;
            if (secretRoot != null) { Destroy(secretRoot.gameObject); secretRoot = null; }
            inSecret = false; secretRunning = false; dead = false;
        }

        public void ReturnToMenu()
        {
            SaveAll();
            panel = ""; subTab = "";
            if (secretRoot != null) { Destroy(secretRoot.gameObject); secretRoot = null; }
            inSecret = false; secretRunning = false; dead = false;
            State = GameState.Menu;
        }

        public void BeginRootSelect() { State = GameState.RootSelect; }
        public void CancelRootSelect() { State = State == GameState.RootSelect && Data.hasSave ? GameState.Menu : GameState.Menu; }

        public void StartNewFromSelect(int main, int sub1, int sub2, int subCount)
        {
            NewGame(main, sub1, sub2, subCount);
            Toast("降生竹海 · 主灵根「" + GD.ElemNames[main] + "」");
        }
    }
}
