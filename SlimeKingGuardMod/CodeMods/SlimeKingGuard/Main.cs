using System.Collections.Generic;
using UnityEngine;

namespace SlimeKingGuard
{
    /// <summary>
    /// 史萊姆王守護 Mod 入口
    /// 史萊姆島事件中要保護的史萊姆王（單位 1131「史莱姆王战斗」）：
    /// 1. 一出現就給予永久無敵（PermanentInvincibleBuff）；
    /// 2. 有敵人時每回合橫掃周圍 8 格或朝最近的敵人走一格（SlimeKingChaser）。
    /// 血量維持原版，不會自動回血。
    /// </summary>
    public class Main : SimpleModBehaviour
    {
        /// <summary>要保護的單位 ID：史莱姆王战斗（史萊姆島）</summary>
        private const int SlimeKingUnitType = 1131;

        /// <summary>史萊姆島的章節編號；一般地圖（例如第 1 章）也有同 ID 的史萊姆王，要排除</summary>
        private const int SlimeIslandChapter = 12;

        /// <summary>已經處理過的單位，避免重複處理</summary>
        private readonly HashSet<UnitObject> _guarded = new HashSet<UnitObject>();

        /// <summary>本關史萊姆王的戰鬥行為</summary>
        private readonly List<SlimeKingChaser> _chasers = new List<SlimeKingChaser>();

        public override void OnModLoaded()
        {
            Log("史萊姆王守護 Mod 載入完成。");
            BattleObject.OnLevelStart += OnLevelStart;
        }

        public override void OnModUnloaded()
        {
            BattleObject.OnLevelStart -= OnLevelStart;
            _guarded.Clear();
            _chasers.Clear();
            Log("史萊姆王守護 Mod 已卸載。");
        }

        private void OnLevelStart(BattleObject bo)
        {
            // 換關時清掉舊的單位參考
            _guarded.Clear();
            _chasers.Clear();
        }

        private void Update()
        {
            var bo = BattleObject.Instance;
            if (bo == null) return;

            // 只強化史萊姆島上的史萊姆王，一般地圖的維持原版
            if (bo.currentChapter == null || bo.currentChapter != SlimeIslandChapter) return;

            // 1131 歸在哪個清單不確定，常見清單都掃一遍
            Guard(bo.Objects);
            Guard(bo.friendObjects);
            Guard(bo.otherObjects);
            Guard(bo.bossObjects);
            Guard(bo.enemyObjects);

            foreach (var chaser in _chasers) chaser.Tick(bo);
        }

        private void Guard(List<UnitObject>? units)
        {
            if (units == null) return;

            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (unit == null || unit.hasDead || unit.unitType != SlimeKingUnitType) continue;

                if (_guarded.Add(unit))
                {
                    Log($"找到史萊姆王（{SlimeKingUnitType}）。HP={unit.unitHP}/{unit.unitHPMAX}，陣營={unit.unitCamp}");
                    GivePermanentInvincible(unit);
                    if (unit is UnitObjectAbility ability) _chasers.Add(new SlimeKingChaser(ability, BattleObject.Instance.currentTurn, Log));
                }
            }
        }

        /// <summary>給予永久無敵狀態</summary>
        private void GivePermanentInvincible(UnitObject unit)
        {
            if (unit.buffManager == null)
            {
                Log("史萊姆王沒有狀態管理器，無法給予無敵。");
                return;
            }

            try
            {
                bool hasEffect = PermanentInvincibleBuff.Give(unit);
                Log($"已給予永久無敵，目前是否無敵={unit.buffManager.HasBuff(BuffType.Invincible)}，特效={hasEffect}");
            }
            catch (System.Exception e)
            {
                Log($"給予無敵失敗：{e.Message}");
            }
        }
    }
}
