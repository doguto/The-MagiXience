using System.Collections.Generic;
using System.Linq;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Project.Scenes.Battle.Editor.BehaviorTree
{
    // 同じ階層の tree が宣言するパラメータを入力欄として並べる。値は宣言と常に揃え、ツリーから消えたものは捨てる
    [CustomPropertyDrawer(typeof(TreeArguments))]
    public class TreeArgumentsDrawer : PropertyDrawer
    {
        const string TreeField = "tree";

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var so = property.serializedObject;
            var valuesPath = property.propertyPath + ".values";
            var treePath = SiblingPath(property.propertyPath, TreeField);

            var root = new VisualElement();
            root.AddToClassList("bt-arguments");

            void Rebuild()
            {
                root.Clear();
                so.Update();
                if (so.FindProperty(treePath)?.objectReferenceValue is not BehaviorTreeAsset asset) return;

                var declared = new List<SerializedProperty>();
                var names = new HashSet<string>();
                foreach (var p in ParameterUtility.Parameters(new SerializedObject(asset)))
                {
                    var name = p.FindPropertyRelative("name").stringValue;
                    if (!string.IsNullOrEmpty(name) && names.Add(name)) declared.Add(p);
                }

                if (Sync(so.FindProperty(valuesPath), declared)) so.ApplyModifiedPropertiesWithoutUndo();

                if (declared.Count == 0)
                {
                    var note = new Label("(このツリーにパラメータはありません)");
                    note.AddToClassList("bt-overrides__note");
                    root.Add(note);
                    return;
                }

                var array = so.FindProperty(valuesPath);
                foreach (var d in declared)
                {
                    var name = d.FindPropertyRelative("name").stringValue;
                    var index = IndexOf(array, name);
                    root.Add(Row(so, array.GetArrayElementAtIndex(index).propertyPath, name, KindOf(d), ParameterUtility.ObjectTypeOf(d)));
                }
            }

            var treeProp = so.FindProperty(treePath);
            if (treeProp != null) root.TrackPropertyValue(treeProp, _ => Rebuild());
            Rebuild();
            return root;
        }

        static bool Sync(SerializedProperty array, List<SerializedProperty> declared)
        {
            var changed = false;
            for (var i = array.arraySize - 1; i >= 0; i--)
            {
                var e = array.GetArrayElementAtIndex(i);
                var name = e.FindPropertyRelative("name").stringValue;
                var d = declared.Find(p => p.FindPropertyRelative("name").stringValue == name);
                if (d != null && KindOf(d) == KindOf(e) && IndexOf(array, name) == i) continue;
                array.DeleteArrayElementAtIndex(i);
                changed = true;
            }

            foreach (var d in declared)
            {
                var name = d.FindPropertyRelative("name").stringValue;
                if (IndexOf(array, name) >= 0) continue;
                array.arraySize++;
                var e = array.GetArrayElementAtIndex(array.arraySize - 1);
                e.FindPropertyRelative("name").stringValue = name;
                e.FindPropertyRelative("kind").enumValueIndex = (int)KindOf(d);
                ParameterUtility.ResetValues(e);
                ParameterUtility.CopyParameterValue(d, e, KindOf(d));
                changed = true;
            }
            return changed;
        }

        static VisualElement Row(SerializedObject so, string entryPath, string name, TreeParameterKind kind, System.Type objectType)
        {
            var wrapper = new VisualElement();
            var row = new VisualElement();
            wrapper.Add(row);
            row.AddToClassList("bt-value");
            row.AddToClassList(BaseField<int>.alignedFieldUssClassName);
            row.EnableInClassList("bt-value--tall", kind == TreeParameterKind.Motion);

            var label = new Label(name) { tooltip = ParameterUtility.KindLabel(kind) };
            label.AddToClassList("bt-value__label");
            row.Add(label);

            var entry = so.FindProperty(entryPath);
            var valueProp = entry.FindPropertyRelative(ParameterUtility.ValuePropertyName(kind));
            VisualElement field;
            VisualElement arguments = null;
            if (kind == TreeParameterKind.Object)
            {
                field = AssetPicker.ObjectField(valueProp, objectType);
            }
            else if (kind == TreeParameterKind.Tree)
            {
                field = AssetPicker.ObjectField(valueProp, objectType ?? typeof(BehaviorTreeAsset));
                arguments = SubTreeOverridesField.CreateArguments(entry, null);
                wrapper.Add(arguments);
            }
            else
            {
                var propertyField = new PropertyField(valueProp, "");
                propertyField.BindProperty(valueProp);
                field = propertyField;
            }
            field.AddToClassList("bt-value__field");
            row.Add(field);

            var boundLabel = new Label();
            boundLabel.AddToClassList("bt-value__bound");
            row.Add(boundLabel);

            var menuButton = new Button { text = "▾", tooltip = "出す側のツリーのパラメータを渡す" };
            menuButton.AddToClassList("bt-value__menu");
            row.Add(menuButton);

            void Refresh()
            {
                so.Update();
                var bound = so.FindProperty(entryPath)?.FindPropertyRelative("bindToParent").stringValue ?? "";
                var isBound = !string.IsNullOrEmpty(bound);
                field.style.display = isBound ? DisplayStyle.None : DisplayStyle.Flex;
                if (arguments != null) arguments.style.display = field.style.display;
                boundLabel.style.display = isBound ? DisplayStyle.Flex : DisplayStyle.None;
                boundLabel.text = bound;
                var valid = !isBound || ParameterUtility.Find(so, bound) is { } p && ParameterUtility.Compatible(kind, KindOf(p));
                boundLabel.EnableInClassList("bt-value__bound--missing", !valid);
                boundLabel.tooltip = valid ? $"出す側のパラメータ '{bound}' を渡す" : $"パラメータ '{bound}' が未宣言、または型が合いません";
            }

            void Bind(string parent)
            {
                so.Update();
                so.FindProperty(entryPath).FindPropertyRelative("bindToParent").stringValue = parent;
                so.ApplyModifiedProperties();
                Refresh();
            }

            menuButton.clicked += () =>
            {
                so.Update();
                var current = so.FindProperty(entryPath).FindPropertyRelative("bindToParent").stringValue;
                var menu = new GenericMenu();
                menu.AddItem(new UnityEngine.GUIContent("値を直接入れる"), string.IsNullOrEmpty(current), () => Bind(""));
                menu.AddSeparator("");
                var any = false;
                foreach (var p in ParameterUtility.Parameters(so))
                {
                    var parent = p.FindPropertyRelative("name").stringValue;
                    var parentKind = KindOf(p);
                    if (string.IsNullOrEmpty(parent) || !ParameterUtility.Compatible(kind, parentKind)) continue;
                    any = true;
                    menu.AddItem(new UnityEngine.GUIContent($"{parent}    ({ParameterUtility.KindLabel(parentKind)})"), parent == current, () => Bind(parent));
                }
                if (!any) menu.AddDisabledItem(new UnityEngine.GUIContent("(型が合うパラメータがありません)"));
                menu.DropDown(menuButton.worldBound);
            };

            row.TrackPropertyValue(entry, _ => Refresh());
            Refresh();
            return wrapper;
        }

        static TreeParameterKind KindOf(SerializedProperty parameter) => (TreeParameterKind)parameter.FindPropertyRelative("kind").enumValueIndex;

        static int IndexOf(SerializedProperty array, string name)
        {
            for (var i = 0; i < array.arraySize; i++)
            {
                if (array.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name) return i;
            }
            return -1;
        }

        static string SiblingPath(string path, string sibling)
        {
            var dot = path.LastIndexOf('.');
            return dot < 0 ? sibling : path.Substring(0, dot + 1) + sibling;
        }
    }
}
