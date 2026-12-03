using System;
using Project.Scenes.Battle.Scripts.Runtime;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("", "Action")]
    public sealed class JoinGroup : EnemyActionNode
    {
        [SerializeField] string group;

        public override string Summary => string.IsNullOrEmpty(group) ? "(未設定)" : group;

        protected override NodeStatus OnTick(BattleContext ctx, EnemyAgent enemy)
        {
            enemy.Group = group;
            return NodeStatus.Success;
        }
    }
}
