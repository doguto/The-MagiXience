using System;
using System.Collections.Generic;
using System.Linq;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Runtime.Motion
{
    [Serializable]
    public abstract class MotionStep
    {
        public abstract MotionRunner CreateRunner();
        public virtual bool GrantsInvincibility => false;
        public virtual string Summary => null;

        // 定義は共有されるので、パラメータを参照するときは値を埋めた複製を返す
        public virtual MotionStep Bind(TreeScope scope) => this;

        public static IReadOnlyList<MotionStep> Bind(IReadOnlyList<MotionStep> steps, TreeScope scope)
        {
            if (steps == null) return null;
            MotionStep[] bound = null;
            for (var i = 0; i < steps.Count; i++)
            {
                var b = steps[i]?.Bind(scope);
                if (bound == null && ReferenceEquals(b, steps[i])) continue;
                bound ??= steps.ToArray();
                bound[i] = b;
            }
            return bound ?? steps;
        }

        public static string Describe(IReadOnlyList<MotionStep> steps) =>
            steps == null ? "" : string.Join(" → ", steps.Where(s => s != null).Select(s => s.Summary ?? s.GetType().Name.Replace("Motion", "")));
    }
}
