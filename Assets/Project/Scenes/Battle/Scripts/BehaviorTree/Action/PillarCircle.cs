using System;
using Project.Scenes.Battle.Scripts.Runtime;
using Project.Scripts.Extensions;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("動かない弾を円周に沿って順に生やす", "Action/Attack")]
    public sealed class PillarCircle : ActionNode
    {
        [SerializeField, Tooltip("motion に Wait を入れる")] BulletConfig bullet = new();
        [SerializeField] BtFloat radius = 3f;
        [SerializeField, Tooltip("度。0 = 右、90 = 上")] BtFloat startAngle = 90f;
        [SerializeField] bool clockwise;
        [SerializeField, Tooltip("距離/秒")] BtFloat speed = 10f;
        [SerializeField, Tooltip("1 周で割り切れるように調整される")] BtFloat spacing = 0.8f;
        [SerializeField, Tooltip("生え終わってから消えるまで")] BtInt holdFrames = 60;
        [SerializeField] SeType se;

        [NonSerialized] BulletConfig resolvedBullet;

        public override string Summary =>
            $"{bullet} 半径 {radius} / 開始 {startAngle}° {(clockwise ? "時計回り" : "反時計回り")} / 速さ {speed} 間隔 {spacing} 維持 {holdFrames.ToFrameString()}";

        protected override void OnSetup(TreeScope scope) => resolvedBullet = bullet.Resolve(scope);

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            Emitter.PlaySe(ctx, se);
            // 生やしている間に撃ち手が動いても円が歪まないよう、中心はここで決める
            var center = new EmitContext(ctx, Vector2.zero, Scope).Origin;
            var r = Mathf.Max(0f, radius.Resolve(Scope));
            var start = startAngle.Resolve(Scope);
            var circumference = 2f * Mathf.PI * r;
            var count = Mathf.Max(1, Mathf.RoundToInt(circumference / Mathf.Max(0.01f, spacing.Resolve(Scope))));
            var framesPerPillar = circumference / count / Mathf.Max(0.01f, speed.Resolve(Scope)) * BattleWorld.FramesPerSecond;
            var angleStep = (clockwise ? -360f : 360f) / count;
            var lastFrame = Mathf.RoundToInt((count - 1) * framesPerPillar);
            var hold = Mathf.Max(1, holdFrames.Resolve(Scope));

            for (var i = 0; i < count; i++)
            {
                var frame = Mathf.RoundToInt(i * framesPerPillar);
                var direction = ShotPattern.Rotate(start + angleStep * i);
                var at = center + direction * r;
                Emitter.Spawn(ctx, resolvedBullet, Vector2.zero, _ => at, direction, Quaternion.identity, frame, 0,
                    lifetimeOverride: lastFrame - frame + hold);
            }
            return NodeStatus.Success;
        }
    }
}
