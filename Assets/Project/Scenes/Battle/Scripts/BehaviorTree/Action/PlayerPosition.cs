using System;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("自機の位置をパラメータへ")]
    public sealed class PlayerPosition : ActionNode
    {
        [SerializeField] string resultParam;

        public override string Summary => $"${resultParam} = 自機の位置";

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            if (BattleTargets.TryGetPlayerPosition(out var position)) Scope?.Set(resultParam, (Vector2)position);
            return NodeStatus.Success;
        }
    }
}
