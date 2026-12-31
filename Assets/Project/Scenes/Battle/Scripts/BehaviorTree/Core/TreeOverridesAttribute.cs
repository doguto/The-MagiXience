using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // List<TreeParameter> に付けると、同じ階層のツリーが宣言するパラメータの上書き欄になる
    public sealed class TreeOverridesAttribute : PropertyAttribute
    {
        public TreeOverridesAttribute(string treeField) : base(true) => TreeField = treeField;

        public string TreeField { get; }
    }
}
