using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("乱数をパラメータへ")]
    public sealed class RandomVector2 : ActionNode
    {
        [SerializeField] string resultParam;
        [SerializeField] BtVector2 min;
        [SerializeField] BtVector2 max;

        public override string Summary => $"${resultParam} = {min} 〜 {max}";

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            var from = min.Resolve(Scope);
            var to = max.Resolve(Scope);
            Scope?.Set(resultParam, new Vector2(
                Mathf.Lerp(from.x, to.x, (float)ctx.Random.NextDouble()),
                Mathf.Lerp(from.y, to.y, (float)ctx.Random.NextDouble())));
            return NodeStatus.Success;
        }
    }
}
