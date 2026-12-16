using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // Wait と同じ数え方: frames 目のフレームで子を始める
    [Serializable, NodeInfo("")]
    public sealed class Delay : DecoratorNode
    {
        [SerializeField] BtInt frames;

        [NonSerialized] int target;
        [NonSerialized] int elapsed;

        public override string Summary => "+" + frames.ToFrameString();

        protected override void OnSetup(TreeScope scope) => target = Mathf.Max(0, frames.Resolve(scope));
        protected override void OnEnter(BattleContext ctx) => elapsed = 0;

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            if (elapsed < target)
            {
                elapsed++;
                return NodeStatus.Running;
            }
            return Child.Tick(ctx);
        }

        protected override void OnAbort(BattleContext ctx) => Child.Abort(ctx);
    }
}
