using System;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Runtime.Motion
{
    // 旧 AcceleratedMovementConfig。通常 / ワールド加速度 の 2 モード
    [Serializable]
    public sealed class AcceleratedMotion : MotionStep
    {
        [SerializeField] Vector2 direction = Vector2.left;
        [SerializeField, Tooltip("発射方向より優先")] bool useConfiguredDirection;
        [SerializeField] BtFloat initialSpeed = 2f;
        [SerializeField, Tooltip("負の値で減速")] BtFloat acceleration = 1f;
        [SerializeField, Min(0f)] float maxSpeed = 10f;
        [SerializeField, Min(0f)] float minSpeed;
        [SerializeField, Min(0f), Tooltip("0 で無限")] float duration;
        [SerializeField, Tooltip("放物運動")] bool useWorldAcceleration;
        [SerializeField] Vector2 worldAcceleration = Vector2.down;

        // 発射方向に加速する直線移動をコードから作る (maxSpeed 0 で上限なし)
        public static AcceleratedMotion Create(float initialSpeed, float acceleration, float maxSpeed = 0f) =>
            new() { initialSpeed = initialSpeed, acceleration = acceleration, maxSpeed = maxSpeed };

        public override string Summary =>
            useWorldAcceleration ? $"放物運動 初速 {initialSpeed}" : $"加速 {initialSpeed} → {(string.IsNullOrEmpty(acceleration.param) ? acceleration.value.ToString("+0.##;-0.##") : acceleration.ToString())}/s";

        public override MotionStep Bind(TreeScope scope)
        {
            if (string.IsNullOrEmpty(initialSpeed.param) && string.IsNullOrEmpty(acceleration.param)) return this;
            var copy = (AcceleratedMotion)MemberwiseClone();
            copy.initialSpeed = initialSpeed.Resolve(scope);
            copy.acceleration = acceleration.Resolve(scope);
            return copy;
        }

        public override MotionRunner CreateRunner()
        {
            var initialSpeed = this.initialSpeed.value;
            var acceleration = this.acceleration.value;
            var v = Vector3.zero;
            var dir = Vector3.zero;
            // 発射方向に沿った符号付きの速さ。ベクトルを正規化し直すと誤差で向きがずれるので、通常モードはスカラーで持つ
            var speed = 0f;
            return new DelegatePullRunner(duration, false, (r, dt) =>
            {
                if (useWorldAcceleration)
                {
                    Vector3 g = worldAcceleration;
                    r.Target.Position += v * dt + 0.5f * g * dt * dt;
                    v += g * dt;
                    return;
                }
                speed += acceleration * dt;
                if (maxSpeed > 0f && Mathf.Abs(speed) > maxSpeed) speed = Mathf.Sign(speed) * maxSpeed;
                if (Mathf.Abs(speed) < minSpeed) speed = speed < 0f ? -minSpeed : minSpeed;
                r.Target.Position += dir * speed * dt;
            }, r =>
            {
                dir = ((Vector3)(!useConfiguredDirection && r.LaunchDirection != Vector2.zero ? r.LaunchDirection : direction)).normalized;
                v = dir * initialSpeed;
                speed = initialSpeed;
            });
        }
    }
}
