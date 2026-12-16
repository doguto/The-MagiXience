using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.Runtime.Motion;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable]
    public struct BtMotion
    {
        public MotionValue value;
        public string param;

        public IReadOnlyList<MotionStep> Resolve(TreeScope scope)
        {
            var steps = string.IsNullOrEmpty(param) || scope == null || !scope.TryGet(param, out var p) ? value?.Steps : p.MotionValue?.Steps;
            return MotionStep.Bind(steps, scope);
        }

        public override string ToString() => string.IsNullOrEmpty(param) ? value?.Summary ?? "(移動なし)" : "$" + param;
    }
}
