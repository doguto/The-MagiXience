using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Project.Scenes.Battle.Editor.BehaviorTree
{
    // SubTree の overrides 欄。呼び出すツリーのパラメータを 1 行ずつ並べ、値を入れたものだけ上書きとして保存する
    public static class SubTreeOverridesField
    {
        // canBind: 呼び出し側にパラメータがない所 (Bullet Lab) では引き継ぎメニューを出さない
        public static VisualElement Create(SerializedProperty overrides, SerializedProperty tree, Action onChanged, bool canBind = true)
        {
            return CreateRows(overrides, tree, onChanged, canBind, true);
        }

        // Tree パラメータの値 (ツリー) へ渡す引数。親の行の下に字下げして並べる
        public static VisualElement CreateArguments(SerializedProperty parameter, Action onChanged)
        {
            var root = CreateRows(parameter.FindPropertyRelative("arguments"), parameter.FindPropertyRelative("objectValue"), onChanged, false, false);
            root.style.marginLeft = 16;
            return root;
        }

        static VisualElement CreateRows(SerializedProperty overrides, SerializedProperty tree, Action onChanged, bool canBind, bool topLevel)
        {
            var so = overrides.serializedObject;
            var overridesPath = overrides.propertyPath;
            var treePath = tree.propertyPath;

            var root = new VisualElement();
            var header = new Label("パラメータ");
            header.AddToClassList("bt-overrides__header");

            void Rebuild()
            {
                root.Clear();
                if (topLevel) root.Add(header);
                so.Update();

                var asset = so.FindProperty(treePath)?.objectReferenceValue as BehaviorTreeAsset;
                var declared = asset != null ? new SerializedObject(asset) : null;
                var names = new HashSet<string>();
                if (declared != null)
                {
                    foreach (var p in ParameterUtility.Parameters(declared))
                    {
                        var name = p.FindPropertyRelative("name").stringValue;
                        if (string.IsNullOrEmpty(name) || !names.Add(name)) continue;
                        root.Add(Row(so, overridesPath, name, (TreeParameterKind)p.FindPropertyRelative("kind").enumValueIndex, p, onChanged, canBind));
                    }
                }
                if (topLevel && declared != null && names.Count == 0) root.Add(Note("(このツリーにパラメータはありません)"));
                if (declared != null)
                {
                    var tracker = new VisualElement { style = { display = DisplayStyle.None } };
                    tracker.TrackPropertyValue(declared.FindProperty("parameters"), _ => Rebuild());
                    root.Add(tracker);
                }

                var array = so.FindProperty(overridesPath);
                for (var i = 0; i < array.arraySize; i++)
                {
                    var name = NameOf(array.GetArrayElementAtIndex(i));
                    if (name == null || names.Contains(name)) continue;
                    root.Add(StaleRow(so, overridesPath, name, () => { onChanged?.Invoke(); Rebuild(); }));
                }
                header.style.display = root.childCount > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            }

            root.TrackPropertyValue(tree, _ => Rebuild());
            Rebuild();
            return root;
        }

        static VisualElement Row(SerializedObject so, string overridesPath, string name, TreeParameterKind kind, SerializedProperty defaultParam, Action onChanged, bool canBind)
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

            var valueName = ParameterUtility.ValuePropertyName(kind);
            Action<SerializedProperty> show = null;

            void Write(Action<SerializedProperty> set)
            {
                so.Update();
                var entry = FindOrAdd(so, overridesPath, name, kind);
                entry.FindPropertyRelative("bindToParent").stringValue = "";
                set(entry.FindPropertyRelative(valueName));
                so.ApplyModifiedProperties();
                onChanged?.Invoke();
            }

            var nested = new VisualElement();
            wrapper.Add(nested);
            var field = kind switch
            {
                TreeParameterKind.Motion => CreateMotionField(so, overridesPath, name, defaultParam, onChanged, out show),
                TreeParameterKind.Tree => CreateTreeField(so, overridesPath, name, defaultParam, onChanged, nested, out show),
                _ => CreateValueField(kind, ParameterUtility.ObjectTypeOf(defaultParam), Write, out show),
            };
            field.AddToClassList("bt-value__field");
            row.Add(field);

            var boundLabel = new Label();
            boundLabel.AddToClassList("bt-value__bound");
            row.Add(boundLabel);

            var resetButton = new Button { text = "↺", tooltip = "ツリーの既定値に戻す" };
            resetButton.AddToClassList("bt-value__menu");
            row.Add(resetButton);

            var menuButton = new Button { text = "▾", tooltip = "呼び出し側のパラメータを引き継ぐ" };
            menuButton.AddToClassList("bt-value__menu");
            if (canBind) row.Add(menuButton);

            void Refresh()
            {
                so.Update();
                var entry = Find(so, overridesPath, name);
                var bound = entry?.FindPropertyRelative("bindToParent").stringValue ?? "";
                var isBound = !string.IsNullOrEmpty(bound);
                var parameter = entry ?? defaultParam;
                show(kind is TreeParameterKind.Motion or TreeParameterKind.Tree ? parameter : parameter.FindPropertyRelative(valueName));
                field.style.display = isBound ? DisplayStyle.None : DisplayStyle.Flex;
                boundLabel.style.display = isBound ? DisplayStyle.Flex : DisplayStyle.None;
                boundLabel.text = bound;
                boundLabel.tooltip = $"呼び出し側のパラメータ '{bound}' を引き継ぐ";
                resetButton.style.visibility = entry != null ? Visibility.Visible : Visibility.Hidden;
                row.EnableInClassList("bt-override--default", entry == null);
            }

            void Bind(string parent)
            {
                so.Update();
                FindOrAdd(so, overridesPath, name, kind).FindPropertyRelative("bindToParent").stringValue = parent;
                so.ApplyModifiedProperties();
                onChanged?.Invoke();
                Refresh();
            }

            resetButton.clicked += () =>
            {
                so.Update();
                Remove(so, overridesPath, name);
                so.ApplyModifiedProperties();
                onChanged?.Invoke();
                Refresh();
            };

            menuButton.clicked += () =>
            {
                so.Update();
                var menu = new GenericMenu();
                var current = Find(so, overridesPath, name)?.FindPropertyRelative("bindToParent").stringValue ?? "";
                var any = false;
                foreach (var p in ParameterUtility.Parameters(so))
                {
                    var parent = p.FindPropertyRelative("name").stringValue;
                    var parentKind = (TreeParameterKind)p.FindPropertyRelative("kind").enumValueIndex;
                    if (string.IsNullOrEmpty(parent) || !ParameterUtility.Compatible(kind, parentKind)) continue;
                    any = true;
                    menu.AddItem(new GUIContent($"{parent}    ({ParameterUtility.KindLabel(parentKind)})"), parent == current, () => Bind(parent));
                }
                if (!any) menu.AddDisabledItem(new GUIContent("(型が合うパラメータがありません)"));
                menu.DropDown(menuButton.worldBound);
            };

            row.TrackPropertyValue(so.FindProperty(overridesPath), _ => Refresh());
            Refresh();
            return wrapper;
        }

        // 上書きするまでは既定のツリー名だけを出し、上書きしたらツリーと引数をその場で編集できるようにする
        static VisualElement CreateTreeField(SerializedObject so, string overridesPath, string name, SerializedProperty defaultParam, Action onChanged,
            VisualElement nested, out Action<SerializedProperty> show)
        {
            var container = new VisualElement();
            var treeType = ParameterUtility.TreeTypeOf(defaultParam);
            string shownPath = null;
            show = parameter =>
            {
                var isOverride = parameter.serializedObject == so;
                var path = isOverride ? parameter.propertyPath : "";
                if (path == shownPath) return;
                shownPath = path;
                container.Clear();
                nested.Clear();
                if (isOverride)
                {
                    container.Add(AssetPicker.ObjectField(parameter.FindPropertyRelative("objectValue"), treeType, onChanged));
                    nested.Add(CreateArguments(parameter, onChanged));
                    return;
                }

                var row = new VisualElement { style = { flexDirection = FlexDirection.Row } };
                row.Add(new Label(AssetPicker.Label(defaultParam.FindPropertyRelative("objectValue").objectReferenceValue)) { style = { flexGrow = 1, unityTextAlign = TextAnchor.MiddleLeft } });
                row.Add(new Button(() =>
                {
                    so.Update();
                    var entry = FindOrAdd(so, overridesPath, name, TreeParameterKind.Tree);
                    ParameterUtility.CopyParameterValue(defaultParam, entry, TreeParameterKind.Tree);
                    so.ApplyModifiedProperties();
                    onChanged?.Invoke();
                }) { text = "上書き" });
                container.Add(row);
            };
            return container;
        }

        // 移動は値が大きいので、上書きしたときだけその場で編集できるようにする
        static VisualElement CreateMotionField(SerializedObject so, string overridesPath, string name, SerializedProperty defaultParam, Action onChanged,
            out Action<SerializedProperty> show)
        {
            var container = new VisualElement();
            var editing = false;
            show = parameter =>
            {
                var isOverride = parameter.serializedObject == so;
                if (isOverride && editing) return;
                editing = isOverride;
                container.Clear();
                if (isOverride)
                {
                    var motion = parameter.FindPropertyRelative("motionValue");
                    var f = new PropertyField(motion, "");
                    f.BindProperty(motion);
                    container.Add(f);
                    return;
                }

                var summary = (defaultParam.FindPropertyRelative("motionValue").boxedValue as MotionValue)?.Summary ?? "";
                var row = new VisualElement { style = { flexDirection = FlexDirection.Row } };
                row.Add(new Label(summary) { style = { flexGrow = 1, unityTextAlign = TextAnchor.MiddleLeft } });
                row.Add(new Button(() =>
                {
                    so.Update();
                    var entry = FindOrAdd(so, overridesPath, name, TreeParameterKind.Motion);
                    ParameterUtility.CopyMotion(defaultParam.FindPropertyRelative("motionValue"), entry.FindPropertyRelative("motionValue"));
                    so.ApplyModifiedProperties();
                    onChanged?.Invoke();
                }) { text = "上書き" });
                container.Add(row);
            };
            return container;
        }

        static VisualElement CreateValueField(TreeParameterKind kind, Type objectType, Action<Action<SerializedProperty>> write, out Action<SerializedProperty> show)
        {
            switch (kind)
            {
                case TreeParameterKind.Int:
                {
                    var f = new IntegerField { isDelayed = true };
                    f.RegisterValueChangedCallback(e => write(p => p.intValue = e.newValue));
                    show = p => f.SetValueWithoutNotify(p.intValue);
                    return f;
                }
                case TreeParameterKind.Float:
                {
                    var f = new FloatField { isDelayed = true };
                    f.RegisterValueChangedCallback(e => write(p => p.floatValue = e.newValue));
                    show = p => f.SetValueWithoutNotify(p.floatValue);
                    return f;
                }
                case TreeParameterKind.Bool:
                {
                    var f = new Toggle();
                    f.RegisterValueChangedCallback(e => write(p => p.boolValue = e.newValue));
                    show = p => f.SetValueWithoutNotify(p.boolValue);
                    return f;
                }
                case TreeParameterKind.Vector2:
                {
                    var f = new Vector2Field();
                    f.RegisterValueChangedCallback(e => write(p => p.vector2Value = e.newValue));
                    show = p => f.SetValueWithoutNotify(p.vector2Value);
                    return f;
                }
                case TreeParameterKind.Object when objectType != null:
                {
                    var f = new AssetPickerField(objectType.Name, () => AssetPicker.WithNone(AssetPicker.AssetEntries(objectType)),
                        e => write(p => p.objectReferenceValue = e.Value as Object));
                    if (!TreeOpenButton.IsTreeType(objectType))
                    {
                        show = p => f.SetText(AssetPicker.Label(p.objectReferenceValue));
                        return f;
                    }
                    var container = new VisualElement();
                    container.AddToClassList("bt-picker-row");
                    container.Add(f);
                    var open = new TreeOpenButton();
                    container.Add(open);
                    show = p =>
                    {
                        f.SetText(AssetPicker.Label(p.objectReferenceValue));
                        open.SetTree(p.objectReferenceValue as BehaviorTreeAsset);
                    };
                    return container;
                }
                default:
                {
                    var f = new ObjectField { objectType = typeof(Object), allowSceneObjects = false };
                    f.RegisterValueChangedCallback(e => write(p => p.objectReferenceValue = e.newValue));
                    show = p => f.SetValueWithoutNotify(p.objectReferenceValue);
                    return f;
                }
            }
        }

        static VisualElement StaleRow(SerializedObject so, string overridesPath, string name, Action onRemoved)
        {
            var row = new VisualElement();
            row.AddToClassList("bt-value");

            var label = new Label(name);
            label.AddToClassList("bt-value__label");
            row.Add(label);

            var note = new Label("ツリーにないパラメータ") { tooltip = "呼び出すツリーにこの名前のパラメータがないため使われません" };
            note.AddToClassList("bt-value__bound");
            note.AddToClassList("bt-value__bound--missing");
            row.Add(note);

            var remove = new Button(() =>
            {
                so.Update();
                Remove(so, overridesPath, name);
                so.ApplyModifiedProperties();
                onRemoved();
            }) { text = "×", tooltip = "削除" };
            remove.AddToClassList("bt-value__menu");
            row.Add(remove);
            return row;
        }

        static Label Note(string text)
        {
            var label = new Label(text);
            label.AddToClassList("bt-overrides__note");
            return label;
        }

        // 引数の配列は [SerializeReference] なので、要素が空のことがある
        static string NameOf(SerializedProperty element) => element.FindPropertyRelative("name")?.stringValue;

        static SerializedProperty Find(SerializedObject so, string overridesPath, string name)
        {
            var array = so.FindProperty(overridesPath);
            for (var i = 0; i < array.arraySize; i++)
            {
                var e = array.GetArrayElementAtIndex(i);
                if (NameOf(e) == name) return e;
            }
            return null;
        }

        static SerializedProperty FindOrAdd(SerializedObject so, string overridesPath, string name, TreeParameterKind kind)
        {
            var entry = Find(so, overridesPath, name);
            if (entry == null)
            {
                var array = so.FindProperty(overridesPath);
                array.arraySize++;
                entry = array.GetArrayElementAtIndex(array.arraySize - 1);
                if (entry.propertyType == SerializedPropertyType.ManagedReference) entry.managedReferenceValue = new TreeParameter();
                entry.FindPropertyRelative("name").stringValue = name;
                ParameterUtility.ResetValues(entry);
            }
            entry.FindPropertyRelative("kind").enumValueIndex = (int)kind;
            return entry;
        }

        static void Remove(SerializedObject so, string overridesPath, string name)
        {
            var array = so.FindProperty(overridesPath);
            for (var i = array.arraySize - 1; i >= 0; i--)
            {
                if (NameOf(array.GetArrayElementAtIndex(i)) == name) array.DeleteArrayElementAtIndex(i);
            }
        }
    }
}
