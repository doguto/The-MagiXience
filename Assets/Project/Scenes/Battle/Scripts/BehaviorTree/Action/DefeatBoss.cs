using System;
using Project.Scenes.Battle.Scripts.Runtime;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // ボスを撃破扱いにする。HP の回復とは関係なく、与えたダメージの累積で決着させたいときにも使う
    [Serializable, NodeInfo("ボスを撃破扱いにする", "Action/Enemy")]
    public sealed class DefeatBoss : EnemyActionNode
    {
        [SerializeField, Min(0), Tooltip("累積ダメージがこの値に達したら撃破。0 = すぐ")] int totalDamage;

        [NonSerialized] bool requested;

        public override string Summary => totalDamage > 0 ? $"累積ダメージ {totalDamage} で撃破" : "すぐ撃破";

        protected override void OnEnter(BattleContext ctx) => requested = false;

        // 撃破するとツリーが止まる。Tick の途中で止めると並列の子がもう一度始まってしまうため、次のフレームにツリーの外で行う
        protected override NodeStatus OnTick(BattleContext ctx, EnemyAgent enemy)
        {
            var boss = enemy.BossModel;
            if (boss == null) return NodeStatus.Failure;
            if (requested || boss.TotalDamage < totalDamage) return NodeStatus.Running;

            requested = true;
            ctx.World.Schedule(1, boss.Defeat, enemy);
            return NodeStatus.Running;
        }
    }
}
