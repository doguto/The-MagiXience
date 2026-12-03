using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("SpawnBoss で出したボスのツリーを動かして戦闘を始め、撃破演出が終わるまで待つ", "Action/Boss")]
    public sealed class BossBattle : ActionNode
    {
        [NonSerialized] bool started;

        protected override void OnEnter(BattleContext ctx)
        {
            var host = ctx.Services.BossHost;
            started = host != null && host.StartBattle() != null;
            if (!started) Debug.LogWarning("[BehaviorTree] BossBattle: ボスが出ていないか、ツリーがありません");
        }

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            if (!started) return NodeStatus.Failure;
            return ctx.Services.BossHost.IsDefeated ? NodeStatus.Success : NodeStatus.Running;
        }

        public override void FastForward(BattleContext ctx) =>
            Debug.LogWarning("[NodeJump] BossBattle より後のノードからは始められません。ボスが残ったまま進みます");
    }
}
