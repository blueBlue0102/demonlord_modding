using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;

namespace SlimeKingGuard
{
    /// <summary>
    /// 史萊姆王的戰鬥行為。場上有敵人時接管原本的行動，每回合擇一執行：
    /// 敵人在上下左右相鄰格就橫掃周圍 8 格，否則繞過障礙朝最近（依步行距離）的敵人走一格。
    /// 場上沒有敵人時還原，交回原本的行為。
    /// </summary>
    public class SlimeKingChaser
    {
        private static readonly Vector2Int[] Directions =
            { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        /// <summary>接管時的移動間隔，大到原本的隨機走動不會發生</summary>
        private const int NeverMoveDullTime = 99999;

        /// <summary>攻擊動畫等待上限（秒），避免沒收到結束通知而卡住</summary>
        private const float AttackTimeout = 1f;

        /// <summary>橫掃特效的顯示時間（秒）</summary>
        private const float SweepEffectDuration = 1f;

        private readonly UnitObjectAbility _king;
        private readonly Action<string> _log;

        private int _lastTurn;

        /// <summary>這回合還沒行動</summary>
        private bool _pending;

        /// <summary>攻擊動畫的等待期限；已結束時為 0</summary>
        private float _attackDeadline;

        /// <summary>發生例外後停用，避免每幀重複出錯</summary>
        private bool _disabled;

        /// <summary>特效播放失敗後停用，不影響攻擊</summary>
        private bool _effectDisabled;

        // 接管前的原始設定，場上沒有敵人時還原
        private bool _takenOver;
        private int _originalMoveDullTime;
        private int _originalAtkDistance;
        private List<int>? _originalAtkDisList;

        public SlimeKingChaser(UnitObjectAbility king, int currentTurn, Action<string> log)
        {
            _king = king;
            _lastTurn = currentTurn;
            _log = log;
        }

        /// <summary>每幀呼叫。回合數改變時行動一次，並等前一個動作結束</summary>
        public void Tick(BattleObject bo)
        {
            if (_disabled || _king.hasDead) return;

            int turn = bo.currentTurn;
            if (turn != _lastTurn)
            {
                _lastTurn = turn;
                _pending = true;
            }

            if (!_pending || IsBusy()) return;
            _pending = false;

            try
            {
                Act(bo);
            }
            catch (Exception e)
            {
                _disabled = true;
                Release();
                _log($"戰鬥行為發生錯誤，本關停用：{e}");
            }
        }

        private bool IsBusy()
        {
            if (Time.time < _attackDeadline) return true;
            var tween = _king.currentMoveTween;
            return tween != null && tween.IsActive() && tween.IsPlaying();
        }

        private void Act(BattleObject bo)
        {
            var lattice = SingletonData<LatticeObject>.Instance;
            if (lattice == null) return;

            var targets = new HashSet<UnitObject>(
                Alive(bo.enemyObjects)
                    .Concat(Alive(bo.enemy2Objects))
                    .Concat(Alive(bo.bossObjects))
                    .Where(e => e != _king && !e.cantbeAtk));

            if (targets.Count == 0)
            {
                Release();
                return;
            }

            TakeOver();

            foreach (var dir in Directions)
            {
                if (!HasTarget(bo, targets, _king.unitPos + dir)) continue;
                Sweep(bo, targets, dir);
                return;
            }

            var step = FindStep(bo, lattice, targets);
            if (step != Vector2Int.zero)
                _king.MoveToPos(step, 1, 1f, default, "move", "default");
        }

        /// <summary>橫掃：正面用原本的攻擊，周圍 8 格的其他敵人各受到一次等同攻擊力的傷害</summary>
        private void Sweep(BattleObject bo, HashSet<UnitObject> targets, Vector2Int dir)
        {
            // 正面的敵人由 Attack 造成傷害，排除以免打兩次；占多格的單位也只算一次
            var front = UnitsAt(bo, _king.unitPos + dir);
            var others = new HashSet<UnitObject>();
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    if (x != 0 || y != 0)
                        others.UnionWith(UnitsAt(bo, _king.unitPos + new Vector2Int(x, y)).Where(targets.Contains));
            others.ExceptWith(front);

            Attack(dir);
            PlaySweepEffect();

            foreach (var enemy in others)
                if (!enemy.hasDead) enemy.TakeDamage(_king.unitAtk, _king);
        }

        /// <summary>在周圍 8 格播放遊戲內建的打擊特效；播放失敗不影響攻擊</summary>
        private void PlaySweepEffect()
        {
            if (_effectDisabled) return;

            try
            {
                var lattice = SingletonData<LatticeObject>.Instance;
                var prefab = PrefabManager.Instance.pengEffectPrefab;

                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                    {
                        var cell = _king.unitPos + new Vector2Int(x, y);
                        if ((x == 0 && y == 0) || !lattice.CheckInMap(cell)) continue;
                        EffectManager.Instance.PlayEffect("SlimeKingSweepHit", prefab, SweepEffectDuration,
                            null, lattice.GetWorldPosition(cell));
                    }
            }
            catch (Exception e)
            {
                _effectDisabled = true;
                _log($"橫掃特效播放失敗，本關停用：{e}");
            }
        }

        private void Attack(Vector2Int dir)
        {
            _king.aimDir = dir;
            _attackDeadline = Time.time + AttackTimeout;
            _king.Attack(dir, 1, 1f, default, () => _attackDeadline = 0f, "atk", "default");
        }

        /// <summary>
        /// 廣度優先搜尋，障礙物與其他單位都視為不可通過。
        /// 回傳朝最近敵人的第一步；到不了任何敵人時，朝離敵人直線距離最近的可達位置走。
        /// </summary>
        private Vector2Int FindStep(BattleObject bo, LatticeObject lattice, HashSet<UnitObject> targets)
        {
            var start = _king.unitPos;
            var cameFrom = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);

            var best = start;
            int bestDistance = DistanceToTargets(start, targets);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();

                int distance = DistanceToTargets(current, targets);
                if (distance < bestDistance)
                {
                    best = current;
                    bestDistance = distance;
                }

                foreach (var dir in Directions)
                {
                    var next = current + dir;
                    if (cameFrom.ContainsKey(next) || !lattice.CheckInMap(next)) continue;

                    // current 旁邊就是敵人，走到 current 即可攻擊
                    if (HasTarget(bo, targets, next)) return FirstStep(cameFrom, start, current);

                    if (!CanStep(bo, lattice, next)) continue;
                    cameFrom[next] = current;
                    queue.Enqueue(next);
                }
            }

            return FirstStep(cameFrom, start, best);
        }

        private static Vector2Int FirstStep(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int start, Vector2Int end)
        {
            if (end == start) return Vector2Int.zero;
            while (cameFrom[end] != start) end = cameFrom[end];
            return end - start;
        }

        /// <summary>停用原本的隨機走動與攻擊，改由本類別控制</summary>
        private void TakeOver()
        {
            if (!_takenOver)
            {
                _takenOver = true;
                _originalMoveDullTime = _king.moveDullTime;
                _originalAtkDistance = _king.atkDistance;
                _originalAtkDisList = _king.unitAtkDisList;
                _log($"接管史萊姆王行動（原本：移動間隔={_king.moveDullTime}，攻擊距離={_king.atkDistance}，" +
                     $"瞄準={_king.aimTime}，硬直={_king.dullTime}，狀態={_king.stateMachine?.CurrentState?.GetType().Name}）");
            }

            // 原本的行為可能會改寫這些值，所以每回合都重設。
            // 距離清單換成新的，不能直接改內容，否則可能動到同類單位共用的設定
            _king.moveDullTime = NeverMoveDullTime;
            _king.atkDistance = 0;
            if (_originalAtkDisList != null)
                _king.unitAtkDisList = _originalAtkDisList.Select(_ => 0).ToList();

            // 仍在原本的瞄準或硬直中：切回移動狀態，避免重複攻擊
            var machine = _king.stateMachine;
            if (machine != null && (machine.CurrentState is UnitAtkState || machine.CurrentState is UnitDullState))
                machine.ChangeState(new UnitMoveState(_king, machine));
        }

        /// <summary>還原成原本的行為</summary>
        private void Release()
        {
            if (!_takenOver) return;
            _takenOver = false;
            _king.moveDullTime = _originalMoveDullTime;
            _king.atkDistance = _originalAtkDistance;
            _king.unitAtkDisList = _originalAtkDisList;
        }

        private static bool HasTarget(BattleObject bo, HashSet<UnitObject> targets, Vector2Int cell) =>
            UnitsAt(bo, cell).Any(targets.Contains);

        /// <summary>目標格可走、不是水，而且沒有被其他單位占住</summary>
        private static bool CanStep(BattleObject bo, LatticeObject lattice, Vector2Int cell) =>
            lattice.CheckPosCanMove(cell)
            && !lattice.CheckWater(cell)
            && !UnitsAt(bo, cell).Any(u => u != null && u.isOcuupied && !u.hasDead);

        private static List<UnitObject> UnitsAt(BattleObject bo, Vector2Int cell) =>
            bo.GetUnitOnPos(new List<Vector2Int> { cell }, true);

        private static IEnumerable<UnitObject> Alive(List<UnitObject>? units) =>
            units == null ? Enumerable.Empty<UnitObject>() : units.Where(u => u != null && !u.hasDead);

        private static int DistanceToTargets(Vector2Int pos, HashSet<UnitObject> targets) =>
            targets.Min(t => Mathf.Abs(pos.x - t.unitPos.x) + Mathf.Abs(pos.y - t.unitPos.y));
    }
}
