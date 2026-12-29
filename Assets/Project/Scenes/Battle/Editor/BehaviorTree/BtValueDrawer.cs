using System;
using System.Collections;
using System.Linq;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Project.Scenes.Battle.Editor.BehaviorTree
{
    // BtInt / BtFloat などの値欄。固定値のときは通常の入力欄、パラメータ参照のときはチップで表示する。
    // ▾ のメニュー、またはパラメータ一覧からのドラッグで結びつける。
    [CustomPropertyDrawer(typeof(BtInt))]
    [CustomPropertyDrawer(typeof(BtFloat))]
    [CustomPropertyDrawer(typeof(BtBool))]
    [CustomPropertyDrawer(typeof(BtVector2))]
    [CustomPropertyDrawer(typeof(BtObject<>))]
    [CustomPropertyDrawer(typeof(BtMotion))]
    public class BtValueDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var so = property.serializedObject;
            var path = property.propertyPath;
            var accepted = ParameterUtility.AcceptedKinds(ValueType());

            var row = new VisualElement();
            row.AddToClassList("bt-value");
            row.AddToClassList(BaseField<int>.alignedFieldUssClassName);

            var label = new Label(property.displayName);
            label.AddToClassList("bt-value__label");
            row.Add(label);

            var valueProp = property.FindPropertyRelative("value");
            var valueField = new PropertyField(valueProp, "");
            valueField.AddToClassList("bt-value__field");
            valueField.BindProperty(valueProp);
            row.Add(valueField);

            var boundLabel = new Label();
            boundLabel.AddToClassList("bt-value__bound");
            row.Add(boundLabel);

            var menuButton = new Button { text = "▾", tooltip = "パラメータに結びつける" };
            menuButton.AddToClassList("bt-value__menu");
            row.Add(menuButton);

            SerializedProperty Prop() => so.FindProperty(path);
            string CurrentParam() => Prop()?.FindPropertyRelative("param").stringValue ?? "";

            void Refresh()
            {
                if (Prop() == null) return;
                var param = CurrentParam();
                var isBound = !string.IsNullOrEmpty(param);
                valueField.style.display = isBound ? DisplayStyle.None : DisplayStyle.Flex;
                boundLabel.style.display = isBound ? DisplayStyle.Flex : DisplayStyle.None;
                if (!isBound) return;

                var declared = ParameterUtility.Find(so, param);
                var valid = declared != null && accepted.Contains((TreeParameterKind)declared.FindPropertyRelative("kind").enumValueIndex);
                boundLabel.text = param;
                boundLabel.EnableInClassList("bt-value__bound--missing", !valid);
                boundLabel.tooltip = BoundTooltip(param, valid);
            }

            void Bind(string name)
            {
                SetParam(so, path, name);
                Refresh();
            }

            menuButton.clicked += () => ShowMenu(menuButton.worldBound, so, path, accepted, ObjectType(), Refresh);

            row.RegisterCallback<DragUpdatedEvent>(e =>
            {
                if (DragAndDrop.GetGenericData(ParameterUtility.DragKey) is not ParameterUtility.DragPayload payload) return;
                var ok = accepted.Contains(payload.Kind);
                DragAndDrop.visualMode = ok ? DragAndDropVisualMode.Link : DragAndDropVisualMode.Rejected;
                row.EnableInClassList("bt-value--drop", ok);
                e.StopPropagation();
            });
            row.RegisterCallback<DragLeaveEvent>(_ => row.RemoveFromClassList("bt-value--drop"));
            row.RegisterCallback<DragPerformEvent>(e =>
            {
                row.RemoveFromClassList("bt-value--drop");
                if (DragAndDrop.GetGenericData(ParameterUtility.DragKey) is not ParameterUtility.DragPayload payload) return;
                if (!accepted.Contains(payload.Kind)) return;
                DragAndDrop.AcceptDrag();
                Bind(payload.Name);
                e.StopPropagation();
            });

            // ツリー全体ではなく自分の値だけを監視する (大きなツリーで毎フレーム重くなるため)
            row.TrackPropertyValue(property, _ => Refresh());
            Refresh();
            return row;
        }

        // SubclassSelector の中身 (条件など) は IMGUI で描かれ、CreatePropertyGUI が使われないため
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
            string.IsNullOrEmpty(property.FindPropertyRelative("param").stringValue)
                ? EditorGUI.GetPropertyHeight(property.FindPropertyRelative("value"), label, true)
                : EditorGUIUtility.singleLineHeight;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            const float menuWidth = 20f;
            var fieldRect = new Rect(position) { width = position.width - menuWidth - 2f };
            var menuRect = new Rect(position.xMax - menuWidth, position.y, menuWidth, EditorGUIUtility.singleLineHeight);
            var param = property.FindPropertyRelative("param").stringValue;

            label = EditorGUI.BeginProperty(position, label, property);
            if (string.IsNullOrEmpty(param))
            {
                EditorGUI.PropertyField(fieldRect, property.FindPropertyRelative("value"), label, true);
            }
            else
            {
                var declared = ParameterUtility.Find(property.serializedObject, param);
                var valid = declared != null && ParameterUtility.AcceptedKinds(ValueType()).Contains((TreeParameterKind)declared.FindPropertyRelative("kind").enumValueIndex);
                DrawBound(EditorGUI.PrefixLabel(fieldRect, label), param, valid);
            }

            if (GUI.Button(menuRect, new GUIContent("▾", "パラメータに結びつける"), EditorStyles.miniButton))
            {
                ShowMenu(menuRect, property.serializedObject, property.propertyPath, ParameterUtility.AcceptedKinds(ValueType()), ObjectType(), null);
            }
            EditorGUI.EndProperty();
        }

        // IMGUI には USS が効かないため、.bt-value__bound と同じ色をここにも持つ
        static readonly Color BoundBackground = new Color32(0x24, 0x24, 0x24, 0xff);
        static readonly Color BoundBorder = new Color32(0x1c, 0x1c, 0x1c, 0xff);
        static readonly Color BoundText = new Color32(0xc9, 0xa6, 0xff, 0xff);
        static readonly Color MissingBorder = new Color32(0x7a, 0x30, 0x30, 0xff);
        static readonly Color MissingText = new Color32(0xff, 0x8a, 0x80, 0xff);

        static GUIStyle boundStyle;

        static void DrawBound(Rect rect, string param, bool valid)
        {
            boundStyle ??= new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(5, 5, 0, 0) };
            var text = valid ? BoundText : MissingText;
            boundStyle.normal.textColor = text;
            boundStyle.hover.textColor = text;

            const float radius = 3f;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, BoundBackground, 0f, radius);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, valid ? BoundBorder : MissingBorder, 1f, radius);

            var indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            EditorGUI.LabelField(rect, new GUIContent(param, BoundTooltip(param, valid)), boundStyle);
            EditorGUI.indentLevel = indent;
        }

        static string BoundTooltip(string param, bool valid) =>
            valid ? $"パラメータ '{param}' を参照" : $"パラメータ '{param}' が未宣言、または型が合いません";

        static void SetParam(SerializedObject so, string path, string name)
        {
            so.Update();
            so.FindProperty(path).FindPropertyRelative("param").stringValue = name ?? "";
            so.ApplyModifiedProperties();
        }

        static void ShowMenu(Rect rect, SerializedObject so, string path, TreeParameterKind[] accepted, Type objectType, Action onChanged)
        {
            void Bind(string name)
            {
                SetParam(so, path, name);
                onChanged?.Invoke();
            }

            so.Update();
            var property = so.FindProperty(path);
            var menu = new GenericMenu();
            var current = property.FindPropertyRelative("param").stringValue;
            menu.AddItem(new GUIContent("固定値を使う"), string.IsNullOrEmpty(current), () => Bind(""));
            menu.AddSeparator("");

            var any = false;
            foreach (var p in ParameterUtility.Parameters(so))
            {
                var name = p.FindPropertyRelative("name").stringValue;
                var kind = (TreeParameterKind)p.FindPropertyRelative("kind").enumValueIndex;
                if (!accepted.Contains(kind) || string.IsNullOrEmpty(name)) continue;
                any = true;
                menu.AddItem(new GUIContent($"{name}    ({ParameterUtility.KindLabel(kind)})"), name == current, () => Bind(name));
            }
            if (!any) menu.AddDisabledItem(new GUIContent("(型が合うパラメータがありません)"));

            if (accepted.Length > 0 && so.FindProperty("parameters") != null)
            {
                var baseName = property.name;
                menu.AddSeparator("");
                menu.AddItem(new GUIContent("今の値で新しいパラメータを作成"), false, () =>
                {
                    so.Update();
                    var created = ParameterUtility.Add(so, baseName, accepted[0], accepted[0] == TreeParameterKind.Object ? objectType : null);
                    ParameterUtility.CopyValue(so.FindProperty(path).FindPropertyRelative("value"), created, accepted[0]);
                    so.FindProperty(path).FindPropertyRelative("param").stringValue = created.FindPropertyRelative("name").stringValue;
                    so.ApplyModifiedProperties();
                    onChanged?.Invoke();
                });
            }
            menu.DropDown(rect);
        }

        // BtObject<T> の T。新しく作る Object パラメータの型にする
        Type ObjectType()
        {
            var t = ValueType();
            return t.IsGenericType && t.GetGenericTypeDefinition() == typeof(BtObject<>) ? t.GetGenericArguments()[0] : null;
        }

        Type ValueType()
        {
            var t = fieldInfo.FieldType;
            if (t.IsArray) return t.GetElementType();
            if (typeof(IList).IsAssignableFrom(t) && t.IsGenericType) return t.GetGenericArguments()[0];
            return t;
        }
    }
}
