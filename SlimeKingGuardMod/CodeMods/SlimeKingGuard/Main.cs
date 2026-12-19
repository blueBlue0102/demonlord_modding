using System.Collections.Generic;
using UnityEngine;

namespace SlimeKingGuard
{
    /// <summary>
    /// 史萊姆王守護 Mod 入口
    /// 史萊姆島事件中要保護的史萊姆王（單位 1131「史莱姆王战斗」）變成無敵：
    /// 1. 發現它時把血量上限拉到極大值，任何單次攻擊都打不死；
    /// 2. 每幀把血量補滿，傷害不會累積。
    /// </summary>
    public class Main : SimpleModBehaviour
    {
        /// <summary>要保護的單位 ID：史莱姆王战斗（史萊姆島）</summary>
        private const int SlimeKingUnitType = 1131;

        /// <summary>無敵時的血量上限，遠大於任何正常傷害</summary>
        private const int GuardHp = 999999;

        /// <summary>已經處理並記錄過日誌的單位，避免每幀重複印日誌</summary>
        private readonly HashSet<UnitObject> _guarded = new HashSet<UnitObject>();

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

                if (unit.unitHPMAX < GuardHp) unit.unitHPMAX = GuardHp;
                if (unit.unitHP < unit.unitHPMAX) unit.unitHP = unit.unitHPMAX;

                if (_guarded.Add(unit))
                    Log($"找到史萊姆王（{SlimeKingUnitType}），已設為無敵。");
            }
        }
    }
}
