using Project.Scenes.Battle.Scripts.BehaviorTree;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Project.Scenes.Battle.Editor.BehaviorTree
{
    // Wave の 1 行。開いた状態で始め、閉じても何が出るか分かるよう見出しにフレームと Prefab / Tree を出す
    [CustomPropertyDrawer(typeof(WaveEntry))]
    public class WaveEntryDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var foldout = new Foldout { value = true };

            var frame = property.FindPropertyRelative("frame");
            foldout.Add(new PropertyField(frame));

            var spawn = property.FindPropertyRelative("spawn");
            var it = spawn.Copy();
            var end = spawn.GetEndProperty();
            if (it.NextVisible(true))
            {
                do
                {
                    if (SerializedProperty.EqualContents(it, end)) break;
                    foldout.Add(new PropertyField(it.Copy()));
                } while (it.NextVisible(false));
            }

            void Refresh(SerializedProperty p)
            {
                var prefab = p.FindPropertyRelative("spawn.prefab")?.objectReferenceValue;
                var tree = p.FindPropertyRelative("spawn.tree")?.objectReferenceValue;
                foldout.text = $"{p.FindPropertyRelative("frame").intValue}f  {(prefab ? prefab.name : "(未設定)")} / {(tree ? tree.name : "(ツリー未設定)")}";
            }

            Refresh(property);
            foldout.TrackPropertyValue(property, Refresh);
            return foldout;
        }
    }
}
