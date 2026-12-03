using Project.Scenes.Battle.Scripts.BehaviorTree;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Project.Scenes.Battle.Editor.BehaviorTree
{
    // Preset かカスタムかを選び、Preset なら中身を編集不可で見せる。カスタムへ切り替えると Preset の中身を写して編集を始める
    [CustomPropertyDrawer(typeof(MotionValue))]
    public class MotionValueDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var so = property.serializedObject;
            var path = property.propertyPath;

            var root = new VisualElement();
            root.AddToClassList("bt-motion");

            SerializedProperty Prop() => so.FindProperty(path);

            var body = new VisualElement();
            MotionSource? shownSource = null;
            MotionPreset shownPreset = null;
            AssetPickerField picker = null;
            picker = new AssetPickerField("移動", () =>
            {
                var entries = AssetPicker.WithNone(AssetPicker.AssetEntries(typeof(MotionPreset)));
                entries.Insert(1, new PickerEntry { Name = "カスタム", Value = PickerEntry.Custom });
                return entries;
            }, e => Select(e.Value));
            root.Add(picker);
            root.Add(body);

            void Rebuild()
            {
                so.Update();
                var p = Prop();
                if (p == null) return;

                var source = (MotionSource)p.FindPropertyRelative("source").enumValueIndex;
                var preset = p.FindPropertyRelative("preset").objectReferenceValue as MotionPreset;
                picker.SetText(source == MotionSource.Custom ? "カスタム" : AssetPicker.Label(preset));
                // 移動の中身を編集するたびに作り直すと入力中の欄が消えるため、表示が変わるときだけ作り直す
                if (shownSource == source && shownPreset == preset) return;
                shownSource = source;
                shownPreset = preset;
                body.Clear();

                if (source == MotionSource.Preset)
                {
                    if (preset == null) return;
                    var presetSo = new SerializedObject(preset);
                    var steps = new PropertyField(presetSo.FindProperty("steps"), "Preset の中身");
                    steps.Bind(presetSo);
                    steps.SetEnabled(false);
                    body.Add(steps);
                }
                else
                {
                    var stepsProp = p.FindPropertyRelative("steps");
                    var steps = new PropertyField(stepsProp, "移動");
                    steps.BindProperty(stepsProp);
                    body.Add(steps);
                }
            }

            void Select(object value)
            {
                so.Update();
                var p = Prop();
                if (value == PickerEntry.Custom)
                {
                    if ((MotionSource)p.FindPropertyRelative("source").enumValueIndex == MotionSource.Custom) return;
                    if (p.FindPropertyRelative("preset").objectReferenceValue is MotionPreset preset) CopySteps(preset, p.FindPropertyRelative("steps"));
                    p.FindPropertyRelative("source").enumValueIndex = (int)MotionSource.Custom;
                    p.FindPropertyRelative("preset").objectReferenceValue = null;
                }
                else
                {
                    p.FindPropertyRelative("source").enumValueIndex = (int)MotionSource.Preset;
                    p.FindPropertyRelative("preset").objectReferenceValue = value as MotionPreset;
                    p.FindPropertyRelative("steps").arraySize = 0;
                }
                so.ApplyModifiedProperties();
                Rebuild();
            }

            root.TrackPropertyValue(property, _ => Rebuild());
            Rebuild();
            return root;
        }

        static void CopySteps(MotionPreset preset, SerializedProperty steps)
        {
            steps.arraySize = 0;
            foreach (var step in preset.Steps)
            {
                steps.arraySize++;
                steps.GetArrayElementAtIndex(steps.arraySize - 1).managedReferenceValue = ParameterUtility.CloneManaged(step);
            }
        }

        // SubclassSelector の中など IMGUI で描かれる場所向け
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var line = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            var custom = property.FindPropertyRelative("source").enumValueIndex == (int)MotionSource.Custom;
            return line + (custom ? EditorGUI.GetPropertyHeight(property.FindPropertyRelative("steps"), true) : line);
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var line = EditorGUIUtility.singleLineHeight;
            var rect = new Rect(position) { height = line };
            EditorGUI.PropertyField(rect, property.FindPropertyRelative("source"), label);
            rect.y += line + EditorGUIUtility.standardVerticalSpacing;
            var custom = property.FindPropertyRelative("source").enumValueIndex == (int)MotionSource.Custom;
            if (!custom)
            {
                EditorGUI.PropertyField(rect, property.FindPropertyRelative("preset"), new GUIContent(" "));
                return;
            }
            rect.height = EditorGUI.GetPropertyHeight(property.FindPropertyRelative("steps"), true);
            EditorGUI.PropertyField(rect, property.FindPropertyRelative("steps"), new GUIContent("移動"), true);
        }
    }
}
