using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    public enum MotionSource
    {
        Preset,
        Custom,
    }

    // 移動の値。Preset を選ぶとその中身を使い、カスタムならその場で組んだ移動を使う
    [Serializable]
    public sealed class MotionValue
    {
        [SerializeField] MotionSource source;
        [SerializeField] MotionPreset preset;
        [SerializeReference, SubclassSelector] List<MotionStep> steps = new();

        public MotionValue() { }

        public MotionValue(IEnumerable<MotionStep> steps)
        {
            source = MotionSource.Custom;
            this.steps = new List<MotionStep>(steps);
        }

        public MotionSource Source => source;

        public IReadOnlyList<MotionStep> Steps => source == MotionSource.Preset
            ? preset != null ? preset.Steps : Array.Empty<MotionStep>()
            : steps;

        public string Summary => source == MotionSource.Preset
            ? preset != null ? preset.name : "(移動なし)"
            : steps.Count == 0 ? "(移動なし)" : MotionStep.Describe(steps);
    }
}
