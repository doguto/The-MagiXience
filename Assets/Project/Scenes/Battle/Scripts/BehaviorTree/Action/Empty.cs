using System;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 子が無いデコレータや、ツリーが空のときの代わりにも使う
    [Serializable, NodeInfo("")]
    public sealed class Empty : ActionNode
    {
        protected override NodeStatus OnTick(BattleContext ctx) => NodeStatus.Success;
    }
}
