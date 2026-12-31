using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.Runtime;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using Project.Scripts.Extensions;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 自分の位置を囲む各方向から一列ずつ撃ち、全弾を frames ちょうどで自分の位置に集めて消す。
    // 後ろの弾ほど強く加速させる。加速度と寿命は frames から決まるので、集まる時間を変えても合わせ直さなくてよい
    [Serializable, NodeInfo("周囲から自分の位置へ、指定フレームで集める", "Action/Attack")]
    public sealed class GatherShot : ActionNode
    {
        [SerializeField, Tooltip("寿命は Frames で上書きする")] BulletConfig bullet = new();
        [SerializeField, Tooltip("集まって消えるまで")] BtInt frames = 60;
        [SerializeField, Tooltip("方向の数。右から等間隔")] BtInt wayCount = 4;
        [SerializeField, Tooltip("1 方向の弾数")] BtInt count = 5;
        [SerializeField, Tooltip("並ぶ間隔")] BtFloat spacing = 0.75f;
        [SerializeField, Tooltip("先頭の弾が出る、中心からの距離")] BtFloat distance = 16f;
        [SerializeField, Tooltip("遅いほど後半に強く加速する")] BtFloat initialSpeed = 4f;
        [SerializeField] SeType se;

        [NonSerialized] BulletConfig resolvedBullet;
        [NonSerialized] int resolvedFrames;
        [NonSerialized] int resolvedWayCount;
        [NonSerialized] float resolvedSpacing;
        [NonSerialized] float resolvedDistance;
        [NonSerialized] IReadOnlyList<MotionStep>[] motions;

        public override string Summary =>
            $"{wayCount} 方向 × {count} 発 間隔 {spacing} / 距離 {distance} から {frames.ToFrameString()} で集まる / {bullet}";

        protected override void OnSetup(TreeScope scope)
        {
            resolvedBullet = bullet.Resolve(scope);
            resolvedFrames = Mathf.Max(1, frames.Resolve(scope));
            resolvedWayCount = Mathf.Max(1, wayCount.Resolve(scope));
            resolvedSpacing = spacing.Resolve(scope);
            resolvedDistance = distance.Resolve(scope);

            var speed = Mathf.Max(0f, initialSpeed.Resolve(scope));
            motions = new IReadOnlyList<MotionStep>[Mathf.Max(1, count.Resolve(scope))];
            for (var i = 0; i < motions.Length; i++)
            {
                motions[i] = new MotionStep[] { AcceleratedMotion.Create(speed, Acceleration(DistanceOf(i), speed)) };
            }
        }

        float DistanceOf(int index) => resolvedDistance + resolvedSpacing * index;

        // AcceleratedMotion は速さを足してから動かすので、その積み重ねで frames 後にちょうど d 進む加速度にする
        float Acceleration(float d, float speed)
        {
            var t = resolvedFrames * BattleWorld.DeltaTime;
            return 2f * (d - speed * t) / (t * (t + BattleWorld.DeltaTime));
        }

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            Emitter.PlaySe(ctx, se);
            for (var way = 0; way < resolvedWayCount; way++)
            {
                var outward = ShotPattern.Rotate(360f / resolvedWayCount * way);
                for (var i = 0; i < motions.Length; i++)
                {
                    var offset = outward * DistanceOf(i);
                    Emitter.Spawn(ctx, resolvedBullet, Vector2.zero, e => e.Origin + offset, -outward, Quaternion.identity,
                        0, 0, motions[i], lifetimeOverride: resolvedFrames);
                }
            }
            return NodeStatus.Success;
        }
    }
}
