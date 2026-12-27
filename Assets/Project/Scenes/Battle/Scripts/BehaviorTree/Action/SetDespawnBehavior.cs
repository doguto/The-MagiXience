using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.Runtime;
using Project.Scripts.Extensions;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("消えるときに実行するツリー", "Action")]
    public sealed class SetDespawnBehavior : ActionNode
    {
        [SerializeField] BehaviorTreeAsset tree;
        [SerializeField, ShowWhen(nameof(tree), null), Tooltip("ツリーの代わりのパラメータ")] string treeParam;
        [SerializeField, Tooltip("Cleared は普通含めない")] DespawnReason triggers = DespawnReason.Defeated;

        [NonSerialized] BehaviorTreeAsset resolved;
        [NonSerialized] IReadOnlyList<TreeParameter> arguments;

        string TreeParam => tree ? "" : treeParam;

        public override string Summary
        {
            get
            {
                var target = !string.IsNullOrEmpty(TreeParam) ? "$" + TreeParam : tree ? tree.name : null;
                return target != null ? $"消えるとき ({triggers}): {target}" : "消えるときの行動なし";
            }
        }

        protected override void OnSetup(TreeScope scope)
        {
            resolved = ParamObjects.Resolve(scope, TreeParam, tree);
            arguments = ParamObjects.Arguments(scope, TreeParam);
        }

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            ctx.Self?.SetDespawnBehavior(resolved, arguments, triggers);
            return NodeStatus.Success;
        }
    }
}
