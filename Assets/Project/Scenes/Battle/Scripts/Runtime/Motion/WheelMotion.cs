using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Runtime.Motion
{
    // WheelShot が弾ごとに作る。輪の中心が発射方向へ直進し、弾は中心の周りを回る。
    // 単体では輪にならないので [Serializable] を付けず、移動の選択肢に出さない
    public sealed class WheelMotion : MotionStep
    {
        readonly Vector3 arm;
        readonly float angularSpeed;
        readonly float speed;

        public WheelMotion(Vector2 arm, float angularSpeed, float speed)
        {
            this.arm = arm;
            this.angularSpeed = angularSpeed;
            this.speed = speed;
        }

        public override MotionRunner CreateRunner()
        {
            var center = Vector3.zero;
            var velocity = Vector3.zero;
            return new DelegatePullRunner(0f, false, (r, _) =>
            {
                var t = r.Time;
                r.Target.Position = center + velocity * t + Quaternion.Euler(0f, 0f, angularSpeed * t) * arm;
            }, r =>
            {
                center = r.Target.Position - arm;
                velocity = (Vector3)r.LaunchDirection.normalized * speed;
            });
        }
    }
}
