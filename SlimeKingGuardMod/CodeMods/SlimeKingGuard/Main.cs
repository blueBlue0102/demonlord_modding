using System.Collections.Generic;
using UnityEngine;

namespace SlimeKingGuard
{
    /// <summary>
    /// 史萊姆王守護 Mod 入口
    /// 史萊姆島事件中要保護的史萊姆王（單位 1131「史莱姆王战斗」）：
    /// 1. 一出現就給予永久無敵（回合數極大的 InvincibleBuff，並隱藏倒數數字）；
    /// 2. 受傷時點燃周圍的「敵人」（自訂邏輯，不會燒到玩家與友方）；
    /// 3. 掛上 19501：受傷時隨機落下 15 道閃電（本 Mod 的 AbilityConfigs/ModSkillConfigs.csv）。
    /// 4. 有敵人時每回合攻擊一次或朝最近的敵人走一格（SlimeKingChaser）。
    /// 血量維持原版，不會自動回血。
    /// </summary>
    public class Main : SimpleModBehaviour
    {
        /// <summary>要保護的單位 ID：史莱姆王战斗（史萊姆島）</summary>
        private const int SlimeKingUnitType = 1131;

        /// <summary>史萊姆島的章節編號；一般地圖（例如第 1 章）也有同 ID 的史萊姆王，要排除</summary>
        private const int SlimeIslandChapter = 12;

        /// <summary>
        /// 額外掛給史萊姆王的能力 ID（能力表 SkillConfigs）：
        /// 19501 史萊姆王閃電反擊：受傷時隨機落下 15 道閃電（本 Mod 的 ModSkillConfigs.csv）
        /// </summary>
        private static readonly int[] ExtraSkillIds = { 19501 };

        /// <summary>永久無敵的回合數（夠大即可視為永久）</summary>
        private const int PermanentInvincibleTurns = 99999;

        /// <summary>燃燒反擊範圍（以史萊姆王為中心的方形格數）</summary>
        private const int BurnRange = 4;

        /// <summary>已經處理過的單位，避免重複掛能力與訂閱事件</summary>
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
                    AddExtraSkills(unit);

                    var king = unit;
                    king.OnHurt += _ => OnKingHurt(king);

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
                var buff = new InvincibleBuff(unit, PermanentInvincibleTurns);
                unit.buffManager.AddBuff(buff);
                Log($"已給予永久無敵（{PermanentInvincibleTurns} 回合），目前是否無敵={unit.buffManager.HasBuff(BuffType.Invincible)}");
                HideInvincibleCountdown(buff);
            }
            catch (System.Exception e)
            {
                Log($"給予無敵失敗：{e.Message}");
            }
        }

        /// <summary>隱藏無敵狀態的倒數數字，保留無敵特效；失敗時只是照常顯示數字，不影響無敵</summary>
        private void HideInvincibleCountdown(InvincibleBuff buff)
        {
            const System.Reflection.BindingFlags flags =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;

            // 這些欄位不一定公開，用反射讀取
            var node = typeof(InvincibleBuff).GetField("invincibleNode", flags)?.GetValue(buff) as BuffTextNode;
            var text = node == null ? null : typeof(BuffTextNode).GetField("buffText", flags)?.GetValue(node) as Behaviour;

            if (text != null)
            {
                // 只關文字元件；關掉整個 GameObject 會連無敵特效一起消失
                text.enabled = false;
                Log("已隱藏無敵倒數數字。");
            }
            else
            {
                Log("找不到無敵倒數數字，無法隱藏。");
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

            BurnEnemiesNear(bo.enemyObjects, king.unitPos, bo.burnTime);
            BurnEnemiesNear(bo.enemy2Objects, king.unitPos, bo.burnTime);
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
