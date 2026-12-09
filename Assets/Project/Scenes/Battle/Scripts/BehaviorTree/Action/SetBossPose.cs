using System;
using Project.Scenes.Battle.Scripts.Model;
using Project.Scenes.Battle.Scripts.Runtime;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // ボスの絵を通常時／攻撃時で切り替える (IBossPoseReceiver を持つ敵のみ)
    [Serializable, NodeInfo("ボスの絵を切り替え", "Action/Boss")]
    public sealed class SetBossPose : EnemyActionNode
    {
        [SerializeField] BossPose pose = BossPose.Attack;
        [SerializeField] float holdSeconds; // 0 なら自動では戻さない

        public override string Summary => holdSeconds > 0f ? $"絵: {pose} ({holdSeconds:0.##}s)" : $"絵: {pose}";

        protected override NodeStatus OnTick(BattleContext ctx, EnemyAgent enemy)
        {
            if (enemy.TryGetComponent<IBossPoseReceiver>(out var receiver)) receiver.SetPose(pose, holdSeconds);
            return NodeStatus.Success;
        }
    }
}
