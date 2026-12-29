using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 実行した時点の自機への角度を書き込む。FixedDirection で読めば、続けて撃つ弾の向きを揃えられる
    [Serializable, NodeInfo("自機への角度をパラメータへ")]
    public sealed class AimAngle : ActionNode
    {
        [SerializeField, Tooltip("0 = 右、90 = 上")] string resultParam;
        [SerializeField, Tooltip("撃つノードと同じ値にする")] Vector2 muzzleOffset;

        public override string Summary => $"${resultParam} = 自機への角度";

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            var e = new EmitContext(ctx, muzzleOffset, Scope);
            var to = e.PlayerOrDefault(e.Origin + Vector2.left) - e.Origin;
            if (to.sqrMagnitude < 1e-8f) to = Vector2.left;
            Scope?.Set(resultParam, ShotPattern.Angle(to));
            return NodeStatus.Success;
        }
    }
}
