using System.Reflection;
using UnityEngine;

namespace SlimeKingGuard
{
    /// <summary>
    /// 永久無敵：不倒數、不顯示回合數，任何單位都能使用。
    /// 特效是從一般無敵複製出來的獨立物件。遊戲的無敵特效會回收給其他單位重複使用，
    /// 直接修改會影響到玩家的無敵顯示。
    /// </summary>
    public class PermanentInvincibleBuff : Buff
    {
        private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly GameObject? _effect;

        private PermanentInvincibleBuff(UnitObject owner, GameObject? effect) : base(owner, int.MaxValue)
        {
            Type = BuffType.Invincible;
            _effect = effect;
        }

        /// <summary>給予單位永久無敵，回傳是否有特效</summary>
        public static bool Give(UnitObject unit)
        {
            // 先套用一般無敵以取得特效並複製，再換成永久無敵
            var normal = new InvincibleBuff(unit, 1);
            unit.buffManager.AddBuff(normal);
            var effect = CloneEffect(normal);
            unit.buffManager.RemoveBuff(BuffType.Invincible);

            unit.buffManager.AddBuff(new PermanentInvincibleBuff(unit, effect));
            return effect != null;
        }

        private static GameObject? CloneEffect(InvincibleBuff source)
        {
            var node = typeof(InvincibleBuff).GetField("invincibleNode", AnyInstance)?.GetValue(source) as BuffTextNode;
            if (node == null) return null;

            // 取包含整個特效的那一層
            var obj = typeof(InvincibleBuff).GetField("invincibleObj", AnyInstance)?.GetValue(source) as GameObject;
            var root = obj != null && node.transform.IsChildOf(obj.transform) ? obj : node.gameObject;

            var clone = Object.Instantiate(root, root.transform.parent);

            // 出現動畫可能從 0 開始放大，複製品不會播放該動畫
            if (clone.transform.localScale.sqrMagnitude < 0.01f) clone.transform.localScale = Vector3.one;

            var cloneNode = clone.GetComponentInChildren<BuffTextNode>(true);
            if (cloneNode != null && typeof(BuffTextNode).GetField("buffText", AnyInstance)?.GetValue(cloneNode) is Behaviour text)
                text.enabled = false;

            return clone;
        }

        public override bool OnApply() => true;

        // 永久有效：不倒數，再獲得一般無敵時也維持永久
        public override void Tick() { }
        public override void OnTurnStart() { }
        public override void OnStack(Buff newBuff) { }

        public override void OnRemove()
        {
            if (_effect != null) Object.Destroy(_effect);
        }
    }
}
