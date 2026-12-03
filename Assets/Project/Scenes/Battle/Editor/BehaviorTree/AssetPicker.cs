using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Project.Scenes.Battle.Editor.BehaviorTree
{
    public sealed class PickerEntry
    {
        // 「カスタム」など、アセット以外の選択肢の値
        public static readonly object Custom = new();

        public string Group;
        public string Name;
        public object Value;
    }

    // アセットをフォルダごとにまとめ、名前で絞り込んで選ぶ
    public static class AssetPicker
    {
        static readonly string[] Roots = { "Assets/Project/DataStore/", "Assets/Project/Scenes/Battle/Prefabs/", "Assets/Project/", "Assets/" };

        public static Type ResolveType(string typeName) => string.IsNullOrEmpty(typeName) ? null : Type.GetType(typeName);

        public static string TypeName(Type type) => type == null ? "" : $"{type.FullName}, {type.Assembly.GetName().Name}";

        public static List<PickerEntry> AssetEntries(Type type)
        {
            var entries = new List<PickerEntry>();
            if (type == typeof(GameObject) || typeof(Component).IsAssignableFrom(type))
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab"))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    Object value = type == typeof(GameObject) ? go : go != null ? go.GetComponent(type) : null;
                    if (value != null) entries.Add(new PickerEntry { Group = GroupOf(path), Name = go.name, Value = value });
                }
            }
            else
            {
                foreach (var guid in AssetDatabase.FindAssets("t:" + type.Name))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    var value = AssetDatabase.LoadAssetAtPath(path, type);
                    if (value != null) entries.Add(new PickerEntry { Group = GroupOf(path), Name = value.name, Value = value });
                }
            }
            return entries.OrderBy(e => e.Group, StringComparer.Ordinal).ThenBy(e => e.Name, StringComparer.Ordinal).ToList();
        }

        public static List<PickerEntry> WithNone(List<PickerEntry> entries)
        {
            entries.Insert(0, new PickerEntry { Name = "(なし)" });
            return entries;
        }

        public static string Label(Object value) => value != null ? value.name : "(なし)";

        static string GroupOf(string path)
        {
            var root = Roots.First(path.StartsWith);
            var rel = path.Substring(root.Length);
            var slash = rel.IndexOf('/');
            return slash < 0 ? "" : rel.Substring(0, slash);
        }

        public static void Show(Rect rect, string title, List<PickerEntry> entries, Action<PickerEntry> onSelected) =>
            new Dropdown(title, entries, onSelected).Show(rect);

        // 型が決まっていればその型のアセットだけを並べる。型が未指定の Parameter は従来どおり何でも入る欄にする
        public static VisualElement ObjectField(SerializedProperty prop, Type type, Action onChanged = null)
        {
            if (type == null)
            {
                var any = new PropertyField(prop, "");
                any.BindProperty(prop);
                return any;
            }

            var so = prop.serializedObject;
            var path = prop.propertyPath;
            var field = new AssetPickerField(type.Name, () => WithNone(AssetEntries(type)), e =>
            {
                so.Update();
                so.FindProperty(path).objectReferenceValue = e.Value as Object;
                so.ApplyModifiedProperties();
                onChanged?.Invoke();
            });
            field.SetText(Label(prop.objectReferenceValue));
            if (!TreeOpenButton.IsTreeType(type))
            {
                field.TrackPropertyValue(prop, p => field.SetText(Label(p.objectReferenceValue)));
                return field;
            }

            var container = new VisualElement();
            container.AddToClassList("bt-picker-row");
            container.Add(field);
            var open = new TreeOpenButton();
            open.SetTree(prop.objectReferenceValue as Scripts.BehaviorTree.BehaviorTreeAsset);
            container.Add(open);
            container.TrackPropertyValue(prop, p =>
            {
                field.SetText(Label(p.objectReferenceValue));
                open.SetTree(p.objectReferenceValue as Scripts.BehaviorTree.BehaviorTreeAsset);
            });
            return container;
        }

        sealed class Dropdown : AdvancedDropdown
        {
            readonly string title;
            readonly List<PickerEntry> entries;
            readonly Action<PickerEntry> onSelected;

            public Dropdown(string title, List<PickerEntry> entries, Action<PickerEntry> onSelected) : base(new AdvancedDropdownState())
            {
                this.title = title;
                this.entries = entries;
                this.onSelected = onSelected;
                minimumSize = new Vector2(280, 360);
            }

            protected override AdvancedDropdownItem BuildRoot()
            {
                var root = new AdvancedDropdownItem(title);
                var groups = new Dictionary<string, AdvancedDropdownItem>();
                for (var i = 0; i < entries.Count; i++)
                {
                    var e = entries[i];
                    var item = new AdvancedDropdownItem(e.Name) { id = i };
                    if (string.IsNullOrEmpty(e.Group))
                    {
                        root.AddChild(item);
                        continue;
                    }
                    if (!groups.TryGetValue(e.Group, out var group))
                    {
                        group = new AdvancedDropdownItem(e.Group);
                        groups[e.Group] = group;
                        root.AddChild(group);
                    }
                    group.AddChild(item);
                }
                return root;
            }

            protected override void ItemSelected(AdvancedDropdownItem item) => onSelected(entries[item.id]);
        }
    }

    // 押すと AssetPicker を開くボタン。候補は開くたびに集め直す
    public sealed class AssetPickerField : VisualElement
    {
        readonly Button button;

        public AssetPickerField(string title, Func<List<PickerEntry>> entries, Action<PickerEntry> onSelected)
        {
            AddToClassList("bt-picker");
            button = new Button();
            button.AddToClassList("bt-picker__button");
            button.clicked += () => AssetPicker.Show(button.worldBound, title, entries(), onSelected);
            Add(button);
        }

        public void SetText(string text) => button.text = text + "  ▾";
    }
}
