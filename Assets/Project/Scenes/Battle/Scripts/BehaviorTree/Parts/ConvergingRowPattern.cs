using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 撃つ向きに一列に並べ、後ろの弾ほど強く加速させて、先頭が convergeDistance 進んだ地点で全弾を重ねる。
    // 先頭の弾が発射位置、2 発目以降は spacing ずつ後ろに並ぶ。弾の移動は BulletConfig ではなくここで作る。
    // rows > 1 なら同じ列を向きと直角に rowSpacing 間隔で並べ、発射位置を中央にする。
    // 弾ごとに移動が違うので ShotPattern ではなく、ConvergingRowShot 専用の部品にしている
    [Serializable]
    public sealed class ConvergingRowPattern
    {
        public struct Entry
        {
            public Vector2 Offset;
            public IReadOnlyList<MotionStep> Motion;
        }

        [SerializeField] BtInt count = 5;
        [SerializeField, Tooltip("並ぶ間隔")] BtFloat spacing = 0.75f;
        [SerializeField, Tooltip("全弾の初速")] BtFloat initialSpeed = 1f;
        [SerializeField, Tooltip("先頭の弾の加速度。後ろの弾ほど大きくなる")] BtFloat acceleration = 2f;
        [SerializeField, Tooltip("先頭の弾が進んだこの距離で全弾が重なる")] BtFloat convergeDistance = 16f;
        [SerializeField, Tooltip("列の数。向きと直角に並べる")] BtInt rows = 1;
        [SerializeField, Tooltip("列の間隔")] BtFloat rowSpacing = 1f;

        public void Build(Vector2 baseDirection, List<Entry> entries)
        {
            var n = Mathf.Max(1, count.value);
            var gap = spacing.value;
            var v0 = Mathf.Max(0f, initialSpeed.value);
            var a0 = acceleration.value;
            var d = Mathf.Max(0.01f, convergeDistance.value);
            var t = ConvergeTime(v0, a0, d);
            var back = -baseDirection.normalized;
            var side = new Vector2(-back.y, back.x);
            var motions = new IReadOnlyList<MotionStep>[n];
            for (var i = 0; i < n; i++)
            {
                // 距離 d + gap*i を時間 t で進む加速度
                var a = t > 0f ? 2f * (d + gap * i - v0 * t) / (t * t) : a0;
                motions[i] = new MotionStep[] { AcceleratedMotion.Create(v0, a) };
            }

            var rowCount = Mathf.Max(1, rows.value);
            for (var r = 0; r < rowCount; r++)
            {
                var rowOffset = side * ((r - (rowCount - 1) / 2f) * rowSpacing.value);
                for (var i = 0; i < n; i++)
                {
                    entries.Add(new Entry
                    {
                        Offset = rowOffset + back * (gap * i),
                        Motion = motions[i],
                    });
                }
            }
        }

        // v0*t + a0*t²/2 = d を解く。届かないときは 0
        static float ConvergeTime(float v0, float a0, float d)
        {
            if (Mathf.Approximately(a0, 0f)) return v0 > 0f ? d / v0 : 0f;
            var disc = v0 * v0 + 2f * a0 * d;
            if (disc < 0f) return 0f;
            var t = (-v0 + Mathf.Sqrt(disc)) / a0;
            return t > 0f ? t : 0f;
        }

        public string Summary =>
            (rows.value > 1 || !string.IsNullOrEmpty(rows.param) ? $"{rows} 列 (間隔 {rowSpacing}) × " : "") + $"{count} 発一列 間隔 {spacing} / {convergeDistance} 先で重なる";

        public ConvergingRowPattern Resolve(TreeScope scope)
        {
            if (string.IsNullOrEmpty(count.param) && string.IsNullOrEmpty(spacing.param) && string.IsNullOrEmpty(initialSpeed.param)
                && string.IsNullOrEmpty(acceleration.param) && string.IsNullOrEmpty(convergeDistance.param)
                && string.IsNullOrEmpty(rows.param) && string.IsNullOrEmpty(rowSpacing.param)) return this;
            var copy = (ConvergingRowPattern)MemberwiseClone();
            copy.count = count.Resolve(scope);
            copy.spacing = spacing.Resolve(scope);
            copy.initialSpeed = initialSpeed.Resolve(scope);
            copy.acceleration = acceleration.Resolve(scope);
            copy.convergeDistance = convergeDistance.Resolve(scope);
            copy.rows = rows.Resolve(scope);
            copy.rowSpacing = rowSpacing.Resolve(scope);
            return copy;
        }
    }
}
