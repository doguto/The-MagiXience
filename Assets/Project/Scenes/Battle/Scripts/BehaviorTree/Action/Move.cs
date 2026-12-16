using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.Runtime;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using Project.Scripts.Extensions;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("", "Action/Move")]
    public sealed class Move : ActionNode
    {
        [SerializeField] BtMotion motion;

        [NonSerialized] IReadOnlyList<MotionStep> resolvedSteps;
        [NonSerialized] MotionSequence sequence;

        public override string Summary => motion.ToString();

        protected override void OnSetup(TreeScope scope) => resolvedSteps = motion.Resolve(scope);

        protected override void OnEnter(BattleContext ctx)
        {
            if (ctx.Self == null || resolvedSteps == null || resolvedSteps.Count == 0) return;
            sequence = new MotionSequence(resolvedSteps, ctx.Self.Body, new MotionLaunch { AttackTime = ctx.Self.AttackTime });
        }

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            if (ctx.Self == null) return NodeStatus.Failure;
            if (sequence == null) return NodeStatus.Success;
            sequence.Tick(BattleWorld.DeltaTime);
            return sequence.IsFinished ? NodeStatus.Success : NodeStatus.Running;
        }

        protected override void OnExit(BattleContext ctx)
        {
            sequence?.Stop();
            sequence = null;
        }
    }
}
