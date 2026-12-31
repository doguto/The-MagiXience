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
        [SerializeField, TreeOverrides(nameof(tree))] List<TreeParameter> overrides = new();
        [SerializeField, Tooltip("Cleared は普通含めない")] DespawnReason triggers = DespawnReason.Defeated;

        [NonSerialized] BehaviorTreeAsset resolved;

        string TreeParam => tree ? "" : treeParam;

        public override string Summary
        {
            get
            {
                var target = !string.IsNullOrEmpty(TreeParam) ? "$" + TreeParam : tree ? tree.name : null;
                return target != null ? $"消えるとき ({triggers}): {target}" + (overrides.Count > 0 ? $"  ({overrides.Count} override)" : "") : "消えるときの行動なし";
            }
        }

        protected override void OnSetup(TreeScope scope) => resolved = ParamObjects.Resolve(scope, TreeParam, tree);

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            var arguments = string.IsNullOrEmpty(TreeParam) ? ParamObjects.Detach(Scope, overrides) : ParamObjects.Arguments(Scope, TreeParam);
            ctx.Self?.SetDespawnBehavior(new DespawnBehavior
            {
                Tree = resolved,
                Arguments = arguments,
                // 値を埋めた引数は毎回別のリストになり、TreePool に戻すと溜まり続ける
                DiscardTree = string.IsNullOrEmpty(TreeParam) && !ReferenceEquals(arguments, overrides),
                Triggers = triggers,
            });
            return NodeStatus.Success;
        }
    }
}
