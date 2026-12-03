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
            if (string.IsNullOrEmpty(param) || scope == null || !scope.TryGet(param, out var p)) return value?.Steps;
            return p.MotionValue?.Steps;
        }

        public override string ToString() => string.IsNullOrEmpty(param) ? value?.Summary ?? "(移動なし)" : "$" + param;
    }
}
