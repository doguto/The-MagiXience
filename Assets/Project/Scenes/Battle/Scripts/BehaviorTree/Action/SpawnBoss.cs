using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("ボスを出して登場の移動を流す。ツリーは StartBossPhase で動き始める", "Action/Boss")]
    public sealed class SpawnBoss : ActionNode
    {
        [SerializeField, Tooltip("BossEntityPresenter を持つ Prefab")] GameObject prefab;
        [SerializeField] Vector2 position;
        [SerializeReference, SubclassSelector, Tooltip("登場の移動。戦闘開始時に終わっていなければ終点まで進める")] List<MotionStep> entrance = new();
        [SerializeField, Tooltip("StartBossPhase で動き始めるツリー")] EnemyTreeAsset tree;

        public EnemyTreeAsset Tree => tree;

        public override string Summary =>
            (prefab ? prefab.name : "(未設定)") + (tree ? $" / {tree.name}" : " / (ツリー未設定)")
            + (entrance.Count > 0 ? $" / 登場: {MotionStep.Describe(entrance)}" : "");

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            var host = ctx.Services.BossHost;
            if (host == null)
            {
                Debug.LogWarning("[BehaviorTree] SpawnBoss: BossHost がありません");
                return NodeStatus.Failure;
            }
            return host.Spawn(prefab, position, entrance, tree) ? NodeStatus.Success : NodeStatus.Failure;
        }

        // 後の StartBossPhase が出ているボスを前提にするため、飛ばしても出しておく
        public override void FastForward(BattleContext ctx) => OnTick(ctx);
    }
}
