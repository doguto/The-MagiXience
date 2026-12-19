using System;
using System.Collections.Generic;
using System.Linq;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using UnityEditor;

namespace Project.Scenes.Battle.Editor.BehaviorTree
{
    public static class ParameterUtility
    {
        public const string DragKey = "BehaviorTree.Parameter";

        public sealed class DragPayload
        {
            public string Name;
            public TreeParameterKind Kind;
        }

        // BtXxx 型が受け付けるパラメータの型。先頭が新規作成時の型。
        public static TreeParameterKind[] AcceptedKinds(Type btType)
        {
            if (btType == typeof(BtInt)) return new[] { TreeParameterKind.Int, TreeParameterKind.Float };
            if (btType == typeof(BtFloat)) return new[] { TreeParameterKind.Float, TreeParameterKind.Int };
            if (btType == typeof(BtBool)) return new[] { TreeParameterKind.Bool };
            if (btType == typeof(BtVector2)) return new[] { TreeParameterKind.Vector2 };
            if (btType.IsGenericType && btType.GetGenericTypeDefinition() == typeof(BtObject<>)) return new[] { TreeParameterKind.Object };
            if (btType == typeof(BtMotion)) return new[] { TreeParameterKind.Motion };
            return Array.Empty<TreeParameterKind>();
        }

        public static string ValuePropertyName(TreeParameterKind kind) => kind switch
        {
            TreeParameterKind.Float => "floatValue",
            TreeParameterKind.Int => "intValue",
            TreeParameterKind.Bool => "boolValue",
            TreeParameterKind.Vector2 => "vector2Value",
            TreeParameterKind.Motion => "motionValue",
            _ => "objectValue",
        };

        public static IEnumerable<SerializedProperty> Parameters(SerializedObject so)
        {
            var array = so.FindProperty("parameters");
            if (array == null) yield break;
            for (var i = 0; i < array.arraySize; i++) yield return array.GetArrayElementAtIndex(i);
        }

        public static SerializedProperty Find(SerializedObject so, string name) =>
            Parameters(so).FirstOrDefault(p => p.FindPropertyRelative("name").stringValue == name);

        // ノード側の参照(BtXxx.param)と SubTree の親引き継ぎ(bindToParent)のプロパティパスを列挙する
        public static List<string> FindReferencePaths(SerializedObject so, string name)
        {
            var result = new List<string>();
            if (string.IsNullOrEmpty(name)) return result;

            var it = so.GetIterator();
            while (it.Next(true))
            {
                if (it.propertyType != SerializedPropertyType.String) continue;
                if (it.name != "param" && it.name != "bindToParent" && !it.name.EndsWith("Param")) continue;
                if (it.propertyPath.StartsWith("parameters.")) continue;
                if (it.stringValue == name) result.Add(it.propertyPath);
            }
            return result;
        }

        public static int CountUsages(SerializedObject so, string name) => FindReferencePaths(so, name).Count;

        public static void Rename(SerializedObject so, string oldName, string newName)
        {
            if (oldName == newName || string.IsNullOrEmpty(oldName)) return;
            // SubTree の overrides の bindToParent はこのツリーのパラメータを指すので一緒に書き換える
            foreach (var path in FindReferencePaths(so, oldName))
            {
                so.FindProperty(path).stringValue = newName;
            }
        }

        public static string UniqueName(SerializedObject so, string baseName)
        {
            var names = new HashSet<string>(Parameters(so).Select(p => p.FindPropertyRelative("name").stringValue));
            if (!names.Contains(baseName)) return baseName;
            for (var i = 2; ; i++)
            {
                var candidate = baseName + i;
                if (!names.Contains(candidate)) return candidate;
            }
        }

        public static SerializedProperty Add(SerializedObject so, string name, TreeParameterKind kind, Type objectType = null)
        {
            var array = so.FindProperty("parameters");
            array.arraySize++;
            var p = array.GetArrayElementAtIndex(array.arraySize - 1);
            p.FindPropertyRelative("name").stringValue = UniqueName(so, string.IsNullOrEmpty(name) ? "param" : name);
            p.FindPropertyRelative("kind").enumValueIndex = (int)kind;
            ResetValues(p);
            p.FindPropertyRelative("objectType").stringValue = AssetPicker.TypeName(objectType);
            return p;
        }

        // 配列を伸ばした要素は直前の要素の値を引き継ぐため、値を空に戻す
        public static void ResetValues(SerializedProperty parameter)
        {
            parameter.FindPropertyRelative("floatValue").floatValue = 0f;
            parameter.FindPropertyRelative("intValue").intValue = 0;
            parameter.FindPropertyRelative("boolValue").boolValue = false;
            parameter.FindPropertyRelative("vector2Value").vector2Value = default;
            parameter.FindPropertyRelative("objectValue").objectReferenceValue = null;
            parameter.FindPropertyRelative("objectType").stringValue = "";
            parameter.FindPropertyRelative("bindToParent").stringValue = "";
            var motion = parameter.FindPropertyRelative("motionValue");
            motion.FindPropertyRelative("source").enumValueIndex = 0;
            motion.FindPropertyRelative("preset").objectReferenceValue = null;
            motion.FindPropertyRelative("steps").arraySize = 0;
            parameter.FindPropertyRelative("arguments").arraySize = 0;
        }

        // 別の SerializedObject のパラメータからでも値を写せる
        public static void CopyParameterValue(SerializedProperty from, SerializedProperty to, TreeParameterKind kind)
        {
            var name = ValuePropertyName(kind);
            var source = from.FindPropertyRelative(name);
            var target = to.FindPropertyRelative(name);
            switch (kind)
            {
                case TreeParameterKind.Float: target.floatValue = source.floatValue; break;
                case TreeParameterKind.Int: target.intValue = source.intValue; break;
                case TreeParameterKind.Bool: target.boolValue = source.boolValue; break;
                case TreeParameterKind.Vector2: target.vector2Value = source.vector2Value; break;
                case TreeParameterKind.Motion: CopyMotion(source, target); break;
                case TreeParameterKind.Tree:
                    target.objectReferenceValue = source.objectReferenceValue;
                    CopyArguments(from.FindPropertyRelative("arguments"), to.FindPropertyRelative("arguments"));
                    break;
                default: target.objectReferenceValue = source.objectReferenceValue; break;
            }
        }

        public static void CopyMotion(SerializedProperty from, SerializedProperty to)
        {
            to.FindPropertyRelative("source").enumValueIndex = from.FindPropertyRelative("source").enumValueIndex;
            to.FindPropertyRelative("preset").objectReferenceValue = from.FindPropertyRelative("preset").objectReferenceValue;
            var fromSteps = from.FindPropertyRelative("steps");
            var toSteps = to.FindPropertyRelative("steps");
            toSteps.arraySize = fromSteps.arraySize;
            for (var i = 0; i < fromSteps.arraySize; i++)
            {
                toSteps.GetArrayElementAtIndex(i).managedReferenceValue = CloneManaged(fromSteps.GetArrayElementAtIndex(i).managedReferenceValue);
            }
        }

        public static void CopyArguments(SerializedProperty from, SerializedProperty to)
        {
            to.arraySize = from.arraySize;
            for (var i = 0; i < from.arraySize; i++)
            {
                to.GetArrayElementAtIndex(i).managedReferenceValue = CloneManaged(from.GetArrayElementAtIndex(i).managedReferenceValue);
            }
        }

        // [SerializeReference] の値は参照を共有すると片方の編集がもう片方に効くため、複製して渡す
        public static object CloneManaged(object source)
        {
            if (source == null) return null;
            var copy = Activator.CreateInstance(source.GetType(), true);
            EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(source), copy);
            return copy;
        }

        // 現在の値をそのままパラメータの既定値にコピーする
        public static void CopyValue(SerializedProperty from, SerializedProperty toParameter, TreeParameterKind kind)
        {
            var target = toParameter.FindPropertyRelative(ValuePropertyName(kind));
            switch (from.propertyType)
            {
                case SerializedPropertyType.Integer:
                    if (kind == TreeParameterKind.Float) target.floatValue = from.intValue; else target.intValue = from.intValue;
                    break;
                case SerializedPropertyType.Float:
                    if (kind == TreeParameterKind.Int) target.intValue = (int)Math.Round(from.floatValue); else target.floatValue = from.floatValue;
                    break;
                case SerializedPropertyType.Boolean:
                    target.boolValue = from.boolValue;
                    break;
                case SerializedPropertyType.Vector2:
                    target.vector2Value = from.vector2Value;
                    break;
                case SerializedPropertyType.ObjectReference:
                    target.objectReferenceValue = from.objectReferenceValue;
                    break;
                case SerializedPropertyType.Generic when kind == TreeParameterKind.Motion:
                    CopyMotion(from, target);
                    break;
            }
        }

        // 宣言された Object パラメータに入れられる型。未指定なら null
        public static Type ObjectTypeOf(SerializedProperty parameter) =>
            AssetPicker.ResolveType(parameter.FindPropertyRelative("objectType").stringValue);

        public static Type TreeTypeOf(SerializedProperty parameter) => ObjectTypeOf(parameter) ?? typeof(BehaviorTreeAsset);

        public static bool Compatible(TreeParameterKind a, TreeParameterKind b) =>
            a == b || (a is TreeParameterKind.Int or TreeParameterKind.Float && b is TreeParameterKind.Int or TreeParameterKind.Float);

        public static string KindLabel(TreeParameterKind kind) => kind switch
        {
            TreeParameterKind.Vector2 => "Vec2",
            TreeParameterKind.Object => "Obj",
            _ => kind.ToString(),
        };
    }
}
