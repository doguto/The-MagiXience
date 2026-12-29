using System;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Runtime.Motion
{
    // 発射方向へ進み、duration ちょうどで distance に着いて止まる。途中で戻ることはない
    [Serializable]
    public sealed class GlideMotion : MotionStep
    {
        [SerializeField] BtFloat distance = 5f;
        [SerializeField] BtFloat initialSpeed = 10f;
        [SerializeField, Tooltip("秒")] BtFloat duration = 1f;

        public override string Summary => $"滑走 {distance} / 初速 {initialSpeed} / {duration} 秒";

        public override MotionStep Bind(TreeScope scope)
        {
            if (string.IsNullOrEmpty(distance.param) && string.IsNullOrEmpty(initialSpeed.param) && string.IsNullOrEmpty(duration.param)) return this;
            var copy = (GlideMotion)MemberwiseClone();
            copy.distance = distance.Resolve(scope);
            copy.initialSpeed = initialSpeed.Resolve(scope);
            copy.duration = duration.Resolve(scope);
            return copy;
        }

        public override MotionRunner CreateRunner()
        {
            // 時間 0 は無限の扱いになる
            var time = Mathf.Max(0.0001f, duration.value);
            var length = Mathf.Max(0.0001f, distance.value);
            // 平均の速さに対する初速の倍率
            var ratio = Mathf.Max(0f, initialSpeed.value) * time / length;
            var origin = Vector3.zero;
            var forward = Vector3.left;
            return new DelegatePullRunner(time, false, (r, _) =>
            {
                var u = r.Time / time;
                var rest = 1f - u;
                // 3 次エルミート曲線は倍率 3 を超えると行き過ぎて戻るため、そこからは戻らない曲線にする。倍率 3 で両者は一致する
                var progress = ratio <= 3f
                    ? u * u * (3f - 2f * u) + ratio * u * rest * rest
                    : 1f - Mathf.Pow(rest, ratio);
                r.Target.Position = origin + forward * (length * progress);
            }, r =>
            {
                origin = r.Target.Position;
                if (r.LaunchDirection != Vector2.zero) forward = ((Vector3)r.LaunchDirection).normalized;
            });
        }
    }
}
