using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("動き出すのは StartBossPhase から", "Action/Boss")]
    public sealed class SpawnBoss : ActionNode
    {
        [SerializeField, Tooltip("BossEntityPresenter 付き")] GameObject prefab;
        [SerializeField] Vector2 position;
        [SerializeReference, SubclassSelector, Tooltip("戦闘開始で未完なら終点へ")] List<MotionStep> entrance = new();
        [SerializeField, Tooltip("StartBossPhase で開始")] EnemyTreeAsset tree;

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
