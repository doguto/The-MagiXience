using System;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("")]
    public sealed class ForceSuccess : DecoratorNode
    {
        protected override NodeStatus OnTick(BattleContext ctx) => Child.Tick(ctx) == NodeStatus.Running ? NodeStatus.Running : NodeStatus.Success;
        protected override void OnAbort(BattleContext ctx) => Child.Abort(ctx);
    }
}
