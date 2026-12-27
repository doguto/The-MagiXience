using Project.Scenes.Battle.Scripts.BehaviorTree;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Project.Scenes.Battle.Editor.BehaviorTree
{
    // Preset かカスタムかを選び、Preset なら中身を編集不可で見せる。カスタムへ切り替えると Preset の値を写して編集を始める
    [CustomPropertyDrawer(typeof(BulletConfig))]
    public class BulletConfigDrawer : PropertyDrawer
    {
        // BulletPreset と BulletConfig で同じ名前の欄
        static readonly string[] PresetFields =
        {
            nameof(BulletConfig.prefab), nameof(BulletConfig.damage), nameof(BulletConfig.range), nameof(BulletConfig.lifetime), nameof(BulletConfig.affectedByForce),
        };

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            property = property.Copy();
            SerializedProperty Prop(string name) => property.FindPropertyRelative(name);

            var foldout = new Foldout { text = preferredLabel, tooltip = property.tooltip, value = property.isExpanded };
            foldout.RegisterValueChangedCallback(e =>
            {
                if (e.target == foldout) property.isExpanded = e.newValue;
            });

            foldout.Add(PresetSection(property));
            foldout.Add(Field(Prop(nameof(BulletConfig.motion))));
            foldout.Add(Field(Prop(nameof(BulletConfig.keepOffScreen))));
            foldout.Add(Field(Prop(nameof(BulletConfig.behavior))));
            // 弾のツリーは撃つ側のスコープを引き継がないので canBind は false
            foldout.Add(SubTreeOverridesField.Create(Prop(nameof(BulletConfig.overrides)), Prop(nameof(BulletConfig.behavior)), null, false));
            foldout.Add(Field(Prop(nameof(BulletConfig.group))));

            // 独自の欄は PropertyField に変更を伝えないので、ノードの要約などが追従するよう自分で知らせる
            foldout.TrackPropertyValue(property, p =>
            {
                using var e = SerializedPropertyChangeEvent.GetPooled(p);
                e.target = foldout;
                foldout.SendEvent(e);
            });
            return foldout;
        }

        static VisualElement PresetSection(SerializedProperty bullet)
        {
            var so = bullet.serializedObject;
            var presetProp = bullet.FindPropertyRelative(nameof(BulletConfig.preset));
            var prefabParamProp = bullet.FindPropertyRelative(nameof(BulletConfig.prefabParam));

            var root = new VisualElement();
            var row = new VisualElement();
            row.AddToClassList("bt-value");
            var label = new Label("Preset");
            label.AddToClassList("bt-value__label");
            row.Add(label);
            var picker = new AssetPickerField("弾", () =>
            {
                var entries = AssetPicker.AssetEntries(typeof(BulletPreset));
                entries.Insert(0, new PickerEntry { Name = "カスタム", Value = PickerEntry.Custom });
                return entries;
            }, e => Select(e.Value as BulletPreset));
            picker.AddToClassList("bt-value__field");
            row.Add(picker);
            root.Add(row);

            var values = new VisualElement();
            root.Add(values);
            var prefabParam = Field(prefabParamProp);
            root.Add(prefabParam);

            void Rebuild()
            {
                var preset = presetProp.objectReferenceValue as BulletPreset;
                picker.SetText(preset != null ? preset.name : "カスタム");
                var presetSo = preset != null ? new SerializedObject(preset) : null;
                values.Clear();
                foreach (var name in PresetFields) values.Add(Field(presetSo != null ? presetSo.FindProperty(name) : bullet.FindPropertyRelative(name)));
                values.SetEnabled(preset == null);
                RefreshPrefabParam();
            }

            // Preset と併用しているツリーでは効いているので、値があれば出す
            void RefreshPrefabParam()
            {
                var visible = presetProp.objectReferenceValue == null || !string.IsNullOrEmpty(prefabParamProp.stringValue);
                prefabParam.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }

            void Select(BulletPreset next)
            {
                so.Update();
                if (next == null && presetProp.objectReferenceValue is BulletPreset current)
                {
                    var from = new SerializedObject(current);
                    foreach (var name in PresetFields) bullet.FindPropertyRelative(name).boxedValue = from.FindProperty(name).boxedValue;
                }
                presetProp.objectReferenceValue = next;
                so.ApplyModifiedProperties();
            }

            root.TrackPropertyValue(presetProp, _ => Rebuild());
            prefabParam.TrackPropertyValue(prefabParamProp, _ => RefreshPrefabParam());
            Rebuild();
            return root;
        }

        static PropertyField Field(SerializedProperty property)
        {
            var field = new PropertyField(property);
            field.BindProperty(property);
            return field;
        }
    }
}
