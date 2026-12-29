using System;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 自分と自機の中心どうしの距離で判定する。どちらかがいなければ不成立
    [Serializable]
    public sealed class PlayerInRange : Condition
    {
        [SerializeField, Tooltip("この距離以下で成立")] BtFloat distance = 3f;

        [NonSerialized] float threshold;

        public override string Summary => $"自機との距離 ≦ {distance}";

        protected override void OnSetup(TreeScope scope) => threshold = Mathf.Max(0f, distance.Resolve(scope));

        public override bool Evaluate(BattleContext ctx)
        {
            if (ctx.Self == null || !BattleTargets.TryGetPlayerPosition(out var player)) return false;
            var offset = (Vector2)player - (Vector2)ctx.Self.Body.Position;
            return offset.sqrMagnitude <= threshold * threshold;
        }
    }
}
