using System;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Runtime.Motion
{
    // 中の移動をしながら、本体だけをその場で回す。軌道は回さない (軌道ごと回すのは RotatingFrameMotion)
    [Serializable]
    public sealed class SpinMotion : MotionStep
    {
        [SerializeField, Tooltip("回りながら行う移動")] MotionValue inner = new();
        [SerializeField, Tooltip("度/秒。正で反時計回り")] float angularSpeed = 60f;

        public override string Summary => $"自転 {angularSpeed:+0.##;-0.##}°/s [{Describe(inner.Steps)}]";

        public override MotionRunner CreateRunner() => new Runner(this);

        sealed class Runner : MotionRunner
        {
            readonly SpinMotion def;
            MotionSequence sequence;

            public Runner(SpinMotion def) => this.def = def;

            public override bool GrantsInvincibility => sequence != null && sequence.GrantsInvincibility;

            protected override void OnBegin() =>
                sequence = new(def.inner.Steps, Body, new MotionLaunch { Direction = Direction, AttackTime = AttackTime });

            public override bool Tick(float dt)
            {
                sequence.Tick(dt);
                if (sequence.Rejected)
                {
                    Rejected = true;
                    return true;
                }
                Body.Rotation = Quaternion.Euler(0f, 0f, def.angularSpeed * dt) * Body.Rotation;
                return sequence.IsFinished;
            }

            public override void Stop() => sequence?.Stop();
        }
    }
}
