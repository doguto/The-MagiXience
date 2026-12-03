using System;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using UnityEngine.UIElements;
using BtNode = Project.Scenes.Battle.Scripts.BehaviorTree.Node;

namespace Project.Scenes.Battle.Editor.BehaviorTree
{
    // 選んだツリーの中身を、MotionPreset の中身と同じく編集不可で見せる。編集は BT エディタで開いて行う
    public sealed class TreePreview : VisualElement
    {
        readonly VisualElement lines;
        BehaviorTreeAsset shown;
        bool built;

        public TreePreview()
        {
            AddToClassList("bt-tree-preview");
            lines = new VisualElement();
            lines.AddToClassList("bt-tree-preview__lines");
            Add(lines);
            var open = new Button(() => { if (shown != null) BehaviorTreeEditorWindow.Open(shown); }) { text = "BT エディタで開く" };
            open.AddToClassList("bt-tree-preview__open");
            Add(open);
        }

        public void SetTree(BehaviorTreeAsset tree)
        {
            if (built && tree == shown) return;
            built = true;
            shown = tree;
            lines.Clear();
            style.display = tree != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (tree != null) AddLines(tree.Root, 0);
        }

        void AddLines(BtNode node, int depth)
        {
            if (node == null) return;
            var summary = node.Summary;
            var label = new Label(new string(' ', depth * 3) + BehaviorTreeNodeView.DisplayName(node.GetType()) + (string.IsNullOrEmpty(summary) ? "" : "  " + summary));
            label.AddToClassList("bt-tree-preview__line");
            if (!string.IsNullOrEmpty(node.Comment)) label.tooltip = node.Comment;
            lines.Add(label);
            foreach (var child in node.Children) AddLines(child, depth + 1);
        }

        public static bool IsTreeType(Type type) => type != null && typeof(BehaviorTreeAsset).IsAssignableFrom(type);
    }
}
