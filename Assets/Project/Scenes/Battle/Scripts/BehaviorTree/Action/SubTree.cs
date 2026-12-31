using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("")]
    public sealed class SubTree : ActionNode
    {
        [SerializeField] BehaviorTreeAsset tree;
        [SerializeField, ShowWhen(nameof(tree), null), Tooltip("ツリーの代わりのパラメータ")] string treeParam;
        [SerializeField, TreeOverrides(nameof(tree))] List<TreeParameter> overrides = new();

        [NonSerialized] Node root;

        public BehaviorTreeAsset Tree
        {
            get => tree;
            set => tree = value;
        }

        public string TreeParam
        {
            get => tree ? "" : treeParam;
            set => treeParam = value;
        }

        public List<TreeParameter> Overrides => overrides;

        public override string Summary =>
            (!string.IsNullOrEmpty(TreeParam) ? "$" + TreeParam : tree ? tree.name : "(未設定)") + (overrides.Count > 0 ? $"  ({overrides.Count} override)" : "");

        protected override void OnSetup(TreeScope scope)
        {
            var resolved = ParamObjects.Resolve(scope, TreeParam, tree);
            if (resolved == null && string.IsNullOrEmpty(TreeParam)) Debug.LogWarning("[BehaviorTree] SubTree asset is not assigned.");
            var arguments = string.IsNullOrEmpty(TreeParam) ? overrides : ParamObjects.Arguments(scope, TreeParam);
            root = resolved != null ? resolved.Instantiate(scope, arguments) : null;
        }

        protected override NodeStatus OnTick(BattleContext ctx) => root?.Tick(ctx) ?? NodeStatus.Success;
        protected override void OnAbort(BattleContext ctx) => root?.Abort(ctx);
        protected override void OnRecycle() => root?.Recycle();
        public override void FastForward(BattleContext ctx) => root?.FastForward(ctx);
    }
}
