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

        // 移動をコードで計算して撃つ弾は、アセットのツリーを使わずこのノードに直接渡す
        internal void SetSteps(IReadOnlyList<MotionStep> steps) => resolvedSteps = steps;

        protected override void OnEnter(BattleContext ctx)
        {
            if (ctx.Self == null || resolvedSteps == null || resolvedSteps.Count == 0) return;
            sequence = new MotionSequence(resolvedSteps, ctx.Self.Body, new MotionLaunch { Direction = ctx.Self.Direction, AttackTime = ctx.Self.AttackTime });
        }

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            if (ctx.Self == null) return NodeStatus.Failure;
            if (sequence == null) return NodeStatus.Success;
            sequence.Tick(BattleWorld.DeltaTime);
            // 開始できない設定の移動 (頂点が発射位置と同じ放物線など) の弾は、その場で消す
            if (sequence.Rejected && ctx.Self is BulletAgent)
            {
                ctx.Self.Despawn();
                return NodeStatus.Failure;
            }
            return sequence.IsFinished ? NodeStatus.Success : NodeStatus.Running;
        }

        protected override void OnExit(BattleContext ctx)
        {
            sequence?.Stop();
            sequence = null;
        }
    }
}
