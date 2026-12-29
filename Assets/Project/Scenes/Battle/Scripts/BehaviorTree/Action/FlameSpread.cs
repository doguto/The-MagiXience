using System;
using Project.Scenes.Battle.Scripts.Runtime;
using Project.Scripts.Extensions;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("中心から輪の順に炎を置く", "Action/Attack")]
    public sealed class FlameSpread : ActionNode
    {
        [SerializeField, Tooltip("motion に Wait を入れる")] BulletConfig bullet = new();
        [SerializeField, Tooltip("中心を除く")] BtInt ringCount = 2;
        [SerializeField, Tooltip("炎 1 個分の距離")] BtFloat spacing = 0.8f;
        [SerializeField, Tooltip("次の輪が出るまで")] BtInt ringIntervalFrames = 6;
        [SerializeField, Tooltip("広がり終わってから消えるまで")] BtInt holdFrames = 120;
        [SerializeField, Tooltip("一番外の輪の大きさ")] BtFloat outerScale = 0.6f;
        [SerializeField] SeType se;

        [NonSerialized] BulletConfig resolvedBullet;

        public override string Summary =>
            $"{bullet} 輪 {ringCount} / 間隔 {spacing} / 外側 {outerScale}倍 / 維持 {holdFrames.ToFrameString()}";

        protected override void OnSetup(TreeScope scope) => resolvedBullet = bullet.Resolve(scope);

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            Emitter.PlaySe(ctx, se);
            // 後から出す輪は撃ち手が消えた後になるため、中心はここで決める
            var center = new EmitContext(ctx, Vector2.zero, Scope).Origin;
            var rings = Mathf.Max(0, ringCount.Resolve(Scope));
            var distance = spacing.Resolve(Scope);
            var interval = Mathf.Max(0, ringIntervalFrames.Resolve(Scope));
            var hold = Mathf.Max(1, holdFrames.Resolve(Scope));
            var outer = outerScale.Resolve(Scope);

            for (var ring = 0; ring <= rings; ring++)
            {
                var scale = rings == 0 ? 1f : Mathf.Lerp(1f, outer, (float)ring / rings);
                var delay = ring * interval;
                var lifetime = (rings - ring) * interval + hold;
                // 円周 2πr に間隔どおり並ぶ数
                var count = ring == 0 ? 1 : ring * 6;
                for (var i = 0; i < count; i++)
                {
                    var direction = ShotPattern.Rotate(90f + 360f / count * i);
                    var at = center + direction * (distance * ring);
                    Emitter.Spawn(ctx, resolvedBullet, Vector2.zero, _ => at, direction, Quaternion.identity, delay, 0,
                        lifetimeOverride: lifetime, scale: scale);
                }
            }
            return NodeStatus.Success;
        }
    }
}
