using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Project.Scenes.Battle.Editor.BehaviorTree
{
    [CustomPropertyDrawer(typeof(BehaviorTreeAsset), true)]
    [CustomPropertyDrawer(typeof(MotionPreset))]
    [CustomPropertyDrawer(typeof(BulletPreset))]
    public class AssetRefDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var root = new VisualElement();
            root.AddToClassList(BaseField<UnityEngine.Object>.ussClassName);
            root.AddToClassList(BaseField<UnityEngine.Object>.alignedFieldUssClassName);
            root.style.flexDirection = FlexDirection.Row;

            var label = new Label(preferredLabel);
            label.AddToClassList(BaseField<UnityEngine.Object>.labelUssClassName);
            root.Add(label);

            var field = AssetPicker.ObjectField(property, ValueType());
            field.style.flexGrow = 1;
            root.Add(field);

            // 独自の欄は PropertyField に変更を伝えないので、ノードの要約などが追従するよう自分で知らせる
            root.TrackPropertyValue(property, p =>
            {
                using var e = SerializedPropertyChangeEvent.GetPooled(p);
                e.target = root;
                root.SendEvent(e);
            });
            return root;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) =>
            EditorGUI.ObjectField(position, property, ValueType(), label);

        Type ValueType()
        {
            var type = fieldInfo.FieldType;
            if (type.IsArray) return type.GetElementType();
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)) return type.GetGenericArguments()[0];
            return type;
        }
    }
}
