using System;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Runtime.Motion
{
    // 中の移動を仮の体で動かし、その軌道を開始位置を中心に一定の角速度で回して本体に反映する (回転座標系)。
    // NWay の円に使うと、全弾が同じ角度だけ回るので円の形を保ったまま回転する
    [Serializable]
    public sealed class RotatingFrameMotion : MotionStep
    {
        [SerializeField, Tooltip("回転させる移動")] MotionValue inner = new();
        [SerializeField, Tooltip("度/秒。正で反時計回り")] float angularSpeed = 60f;
        [SerializeField, Tooltip("弾の向きも回転させる")] bool rotateBody = true;

        public override string Summary => $"回転 {angularSpeed:+0.##;-0.##}°/s [{Describe(inner.Steps)}]";

        public override MotionRunner CreateRunner() => new Runner(this);

        sealed class ProxyBody : IMotionBody
        {
            public ProxyBody(Transform transform) => Transform = transform;
            public Vector3 Position { get; set; }
            public Quaternion Rotation { get; set; }
            public Transform Transform { get; }
        }

        sealed class Runner : MotionRunner
        {
            readonly RotatingFrameMotion def;
            ProxyBody proxy;
            MotionSequence sequence;
            Vector3 origin;
            float elapsed;

            public Runner(RotatingFrameMotion def) => this.def = def;

            protected override void OnBegin()
            {
                origin = Body.Position;
                proxy = new(Body.Transform) { Position = Body.Position, Rotation = Body.Rotation };
                sequence = new(def.inner.Steps, proxy, new MotionLaunch { Direction = Direction, AttackTime = AttackTime });
            }

            public override bool Tick(float dt)
            {
                sequence.Tick(dt);
                if (sequence.Rejected)
                {
                    Rejected = true;
                    return true;
                }
                elapsed += dt;

                var rotation = Quaternion.Euler(0f, 0f, def.angularSpeed * elapsed);
                Body.Position = origin + rotation * (proxy.Position - origin);
                if (def.rotateBody) Body.Rotation = rotation * proxy.Rotation;
                return sequence.IsFinished;
            }

            public override void Stop() => sequence?.Stop();
        }
    }
}
