using UnityEngine;

namespace GuixuMo
{
    /// <summary>
    /// 战斗核心配置表（与策划表一一对应，集中调参，避免在逻辑代码里散落魔法数字）。
    /// 对应文档：Docs/配置表设计.md
    /// </summary>
    public static class GameBalance
    {
        // ===================== 玩家战斗 =====================
        // 移动与输入
        public const float PlayerBaseSpeed = 7.6f;
        public const float InputBufferSeconds = 0.15f;
        public const float ComboTimeout = 1.2f;
        public const float AttackInterval = 0.42f;
        public const float AttackIntervalCdrPerPoint = 0.002f;
        public const float AttackMinInterval = 0.30f;

        // 三段普攻
        public struct ComboStage { public float multiplier; public float radius; public float knockback; }
        public static readonly ComboStage[] Combo =
        {
            new ComboStage { multiplier = 1.00f, radius = 2.6f, knockback = 0.35f }, // 第一段
            new ComboStage { multiplier = 1.15f, radius = 2.6f, knockback = 0.45f }, // 第二段
            new ComboStage { multiplier = 1.55f, radius = 3.3f, knockback = 0.80f }  // 第三段
        };

        // 遁光（闪避/冲刺）
        public const float DashDistance = 5.0f;
        public const float DashInvuln = 0.22f;
        public const float DashGlobalCd = 0.6f;
        public const float DashRechargeBase = 3.5f;
        public const int DashChargesBase = 2;
        public const int DashChargesMax = 3;
        public const float DashCdrCap = 60f; // 百分比上限

        // 资源
        public const float MpRegenBase = 100f;
        public const float MpRegenStagePerLevel = 0.02f;
        public const float OutOfCombatHealDelay = 6f;
        public const float OutOfCombatHealPct = 0.015f;
        public const float AutoPillThreshold = 0.32f;

        // ===================== 技能表 =====================
        // 注意：SkillDef 数据在 Core.cs 的 GD.Actives，伤害倍率与冷却如下
        public static readonly float[] SkillDamageMult = { 1.80f, 2.20f, 0.90f, 1.20f, 1.20f };
        public static readonly float[] SkillCooldown = { 5f, 8f, 10f, 14f, 12f };
        public static readonly float[] SkillMpCost = { 12f, 20f, 18f, 25f, 20f };

        // ===================== 怪物 AI =====================
        public const float EnemyAggroRange = 13f;
        public const float EnemyMeleeRange = 2.0f;
        public const float EnemyRangedKeepMin = 5.5f;
        public const float EnemyRangedKeepMax = 13f;
        public const float EnemyLeashRange = 110f;
        public const float EnemyAttackCdMelee = 2.0f;
        public const float EnemyAttackCdElite = 1.5f;
        public const float EnemyAttackCdBoss = 1.7f;
        public const float EnemyBossSpecialCd = 5.5f;
        public const float EnemyBossTelegraph = 0.85f;
        public const float EnemyHpBase = 58f;
        public const float EnemyAtkBase = 0.72f;
        public const float EnemyHpStagePow = 1.19f;
        public const float EnemyHpElite = 2.4f;
        public const float EnemyHpBoss = 22f;
        public const float EnemyAtkElite = 1.35f;
        public const float EnemyAtkBoss = 1.9f;
        public const float EnemyAffixShieldPct = 0.35f;
        public const float EnemyBossShieldPct = 0.20f;

        // 同屏与刷新（移动端性能预算）
        public static readonly int[] MaxEnemiesByTier = { 9, 14, 18 };
        public const float SpawnIntervalMin = 1.1f;
        public const float SpawnIntervalMax = 2.0f;
        public const float SpawnRangeMin = 22f;
        public const float SpawnRangeMax = 38f;

        // ===================== 掉落与拾取 =====================
        public const float PickupRange = 4.2f;
        public const float PickupMagnetSpeed = 6f;
        public const float PickupCollectRange = 1.6f;
        public const float DropEquipChanceNormal = 0.04f;
        public const float DropEquipChanceElite = 0.35f;
        public const float DropEquipChanceBoss = 1.0f;
        public const int InventorySize = 80;
        public const int AutoDecomposeStartCount = 55;
        public const int WorldDropCap = 40;

        // ===================== 秘境 =====================
        public const int SecretTimeLimitBase = 240;
        public const int SecretTimeLimitFloor = 120;
        public const int SecretTimeReducePerFloor = 10;

        // ===================== 其它 =====================
        public const float TouchButtonMinSize = 96f; // 设计像素
        public const float DesignWidth = 1600f;
        public const float DesignHeight = 720f;
    }
}
