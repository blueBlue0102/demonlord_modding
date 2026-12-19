using System.Collections.Generic;
using UnityEngine;

namespace SlimeKingGuard
{
    /// <summary>
    /// 史萊姆王守護 Mod 入口
    /// 史萊姆島事件中要保護的史萊姆王（單位 1131「史莱姆王战斗」）：
    /// 1. 保留原本的血量上限，每幀把血量補滿，傷害不會累積（不死）；
    /// 2. 掛上 9302 復仇屏障：受傷後無敵 8 回合；
    /// 3. 受傷時點燃周圍的「敵人」（自訂邏輯，不會燒到玩家與友方）。
    /// </summary>
    public class Main : SimpleModBehaviour
    {
        /// <summary>要保護的單位 ID：史莱姆王战斗（史萊姆島）</summary>
        private const int SlimeKingUnitType = 1131;

        /// <summary>
        /// 額外掛給史萊姆王的能力 ID（能力表 SkillConfigs）：
        /// 9302 復仇屏障：受傷後無敵 8 回合
        /// </summary>
        private static readonly int[] ExtraSkillIds = { 9302 };

        /// <summary>燃燒反擊範圍（以史萊姆王為中心的方形格數）</summary>
        private const int BurnRange = 4;

        /// <summary>已經處理過的單位，避免重複掛能力與訂閱事件</summary>
        private readonly HashSet<UnitObject> _guarded = new HashSet<UnitObject>();

        /// <summary>受傷事件計數（測試用日誌）</summary>
        private int _hurtCount;

        public override void OnModLoaded()
        {
            Log("史萊姆王守護 Mod 載入完成，1131 史萊姆王將會無敵。");
            BattleObject.OnLevelStart += OnLevelStart;
        }

        public override void OnModUnloaded()
        {
            BattleObject.OnLevelStart -= OnLevelStart;
            _guarded.Clear();
            Log("史萊姆王守護 Mod 已卸載。");
        }

        private void OnLevelStart(BattleObject bo)
        {
            // 換關時清掉舊的單位參考
            _guarded.Clear();
        }

        private void Update()
        {
            var bo = BattleObject.Instance;
            if (bo == null) return;

            // 1131 歸在哪個清單不確定，常見清單都掃一遍
            Guard(bo.Objects);
            Guard(bo.friendObjects);
            Guard(bo.otherObjects);
            Guard(bo.bossObjects);
            Guard(bo.enemyObjects);
        }

        private void Guard(List<UnitObject>? units)
        {
            if (units == null) return;

            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (unit == null || unit.hasDead || unit.unitType != SlimeKingUnitType) continue;

                // 保留原本的血量上限，只補滿血量
                if (unit.unitHP < unit.unitHPMAX) unit.unitHP = unit.unitHPMAX;

                if (_guarded.Add(unit))
                {
                    Log($"找到史萊姆王（{SlimeKingUnitType}），已設為不死。HP={unit.unitHP}/{unit.unitHPMAX}，陣營={unit.unitCamp}");
                    AddExtraSkills(unit);

                    _hurtCount = 0;
                    var king = unit;
                    king.OnHurt += _ => OnKingHurt(king);
                }
            }
        }

        /// <summary>透過單位的技能管理器掛上額外能力</summary>
        private void AddExtraSkills(UnitObject unit)
        {
            if (!(unit is UnitObjectAbility ua) || ua.skillManager == null)
            {
                Log("史萊姆王沒有技能管理器，無法掛能力。");
                return;
            }

            foreach (var id in ExtraSkillIds)
            {
                if (ua.skillManager.GetSkill(id) != null) continue;
                try
                {
                    ua.skillManager.AddSkill(new SkillData(id), false);
                    Log($"已掛上能力 {id}。");
                }
                catch (System.Exception e)
                {
                    Log($"掛上能力 {id} 失敗：{e.Message}");
                }
            }
        }

        /// <summary>史萊姆王受傷：點燃周圍的敵人</summary>
        private void OnKingHurt(UnitObject king)
        {
            if (king.hasDead) return;
            var bo = BattleObject.Instance;
            if (bo == null) return;

            int burned = BurnEnemiesNear(bo.enemyObjects, king.unitPos, bo.burnTime)
                       + BurnEnemiesNear(bo.enemy2Objects, king.unitPos, bo.burnTime);

            _hurtCount++;
            if (_hurtCount <= 30)
                Log($"史萊姆王受傷事件 #{_hurtCount}（HP {king.unitHP}/{king.unitHPMAX}），點燃 {burned} 個敵人");
        }

        private static int BurnEnemiesNear(List<UnitObject>? enemies, Vector2Int center, int duration)
        {
            if (enemies == null) return 0;

            int count = 0;
            // 先複製一份，避免燃燒造成死亡時清單被修改
            foreach (var enemy in enemies.ToArray())
            {
                if (enemy == null || enemy.hasDead || enemy.buffManager == null) continue;

                var d = enemy.unitPos - center;
                if (Mathf.Abs(d.x) > BurnRange || Mathf.Abs(d.y) > BurnRange) continue;

                enemy.buffManager.AddBuff(new BurnBuff(enemy, duration));
                count++;
            }
            return count;
        }
    }
}
