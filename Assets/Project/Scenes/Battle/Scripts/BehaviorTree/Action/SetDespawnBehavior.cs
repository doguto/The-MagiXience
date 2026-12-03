using System;
using Project.Scenes.Battle.Scripts.Runtime;
using Project.Scripts.Extensions;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("消えるときに実行するツリー", "Action")]
    public sealed class SetDespawnBehavior : ActionNode
    {
        [SerializeField] BehaviorTreeAsset tree;
        [SerializeField, Tooltip("ツリーの代わりの Object パラメータ")] string treeParam;
        [SerializeField, Tooltip("Cleared は普通含めない")] DespawnReason reasons = DespawnReason.Defeated;

        [NonSerialized] BehaviorTreeAsset resolved;

        public override string Summary
        {
            get
            {
                var target = !string.IsNullOrEmpty(treeParam) ? "$" + treeParam : tree ? tree.name : null;
                return target != null ? $"消えるとき ({reasons}): {target}" : "消えるときの行動なし";
            }
        }

        protected override void OnSetup(TreeScope scope) => resolved = ParamObjects.Resolve(scope, treeParam, tree);

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            ctx.Self?.SetDespawnBehavior(resolved, reasons);
            return NodeStatus.Success;
        }
    }
}
