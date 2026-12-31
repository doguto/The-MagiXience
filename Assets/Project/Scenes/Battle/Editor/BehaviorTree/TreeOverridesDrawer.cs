using Project.Scenes.Battle.Scripts.BehaviorTree;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Project.Scenes.Battle.Editor.BehaviorTree
{
    [CustomPropertyDrawer(typeof(TreeOverridesAttribute))]
    public class TreeOverridesDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var path = property.propertyPath;
            var treePath = path.Substring(0, path.LastIndexOf('.') + 1) + ((TreeOverridesAttribute)attribute).TreeField;
            var tree = property.serializedObject.FindProperty(treePath);
            var canBind = property.serializedObject.targetObject is BehaviorTreeAsset;

            var root = new VisualElement();
            root.Add(SubTreeOverridesField.Create(property, tree, null, canBind));

            // 独自の欄は PropertyField に変更を伝えないので、ノードの要約などが追従するよう自分で知らせる
            root.TrackPropertyValue(property, p =>
            {
                using var e = SerializedPropertyChangeEvent.GetPooled(p);
                e.target = root;
                root.SendEvent(e);
            });
            return root;
        }
    }
}
