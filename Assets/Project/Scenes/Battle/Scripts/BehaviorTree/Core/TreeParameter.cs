using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // ツリーが公開するパラメータ。SubTree 側では同じ型で上書き値を持つ。
    [Serializable]
    public class TreeParameter
    {
        [SerializeField] string name;
        [SerializeField] TreeParameterKind kind;
        [SerializeField] float floatValue;
        [SerializeField] int intValue;
        [SerializeField] bool boolValue;
        [SerializeField] Vector2 vector2Value;
        [SerializeField] UnityEngine.Object objectValue;
        [SerializeField] string objectType;
        [SerializeField] MotionValue motionValue = new();
        // Tree のとき、objectValue のツリーへ渡す引数。入れ子にできるよう参照で持つ
        [SerializeReference] List<TreeParameter> arguments = new();
        [SerializeField, Tooltip("親ツリーのパラメータ名")]
        string bindToParent;

        public string Name => name;
        public TreeParameterKind Kind => kind;
        public float FloatValue => floatValue;
        public int IntValue => intValue;
        public bool BoolValue => boolValue;
        public Vector2 Vector2Value => vector2Value;
        public UnityEngine.Object ObjectValue => objectValue;
        public string ObjectType => objectType;
        public MotionValue MotionValue => motionValue;
        public IReadOnlyList<TreeParameter> Arguments => arguments;
        public string BindToParent => bindToParent;

        public TreeParameter() { }

        public TreeParameter(string name, TreeParameterKind kind)
        {
            this.name = name;
            this.kind = kind;
        }

        public TreeParameter(string name, UnityEngine.Object value) : this(name, TreeParameterKind.Object)
        {
            objectValue = value;
        }

        internal TreeParameter ResolveAgainst(TreeScope parentScope)
        {
            if (string.IsNullOrEmpty(bindToParent) || parentScope == null) return this;
            return parentScope.TryGet(bindToParent, out var p) ? p : this;
        }

        // 弾のツリーは撃つ側のスコープを引き継がないため、撃つ側のパラメータを参照する値を先に埋めた複製を返す
        internal TreeParameter Detach(TreeScope scope)
        {
            var source = ResolveAgainst(scope);
            var steps = kind == TreeParameterKind.Motion ? source.motionValue.Steps : null;
            var bound = MotionStep.Bind(steps, scope);
            var number = 0f;
            var vector = Vector2.zero;
            var isBound = scope != null && !string.IsNullOrEmpty(bindToParent);
            var hasNumber = isBound && scope.TryGetVariable(bindToParent, out number);
            var hasVector = isBound && scope.TryGetVectorVariable(bindToParent, out vector);
            if (source == this && ReferenceEquals(bound, steps) && !hasNumber && !hasVector) return this;

            var copy = (TreeParameter)source.MemberwiseClone();
            copy.name = name;
            copy.bindToParent = "";
            if (!ReferenceEquals(bound, steps)) copy.motionValue = new MotionValue(bound);
            if (hasNumber)
            {
                copy.floatValue = number;
                copy.intValue = Mathf.RoundToInt(number);
            }
            if (hasVector) copy.vector2Value = vector;
            return copy;
        }
    }
}
