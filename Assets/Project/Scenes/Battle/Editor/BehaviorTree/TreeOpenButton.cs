using System;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using UnityEngine.UIElements;

namespace Project.Scenes.Battle.Editor.BehaviorTree
{
    public sealed class TreeOpenButton : Button
    {
        BehaviorTreeAsset tree;

        public TreeOpenButton()
        {
            text = "開く";
            tooltip = "新しいウィンドウで開く";
            AddToClassList("bt-tree-open");
            clicked += () => { if (tree != null) BehaviorTreeEditorWindow.OpenInNewWindow(tree); };
        }

        public void SetTree(BehaviorTreeAsset value)
        {
            tree = value;
            SetEnabled(tree != null);
        }

        public static bool IsTreeType(Type type) => type != null && typeof(BehaviorTreeAsset).IsAssignableFrom(type);
    }
}
