using System;
using System.Collections.Generic;
using Project.Scripts.Extensions;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 弾ごとに移動 (加速度) が違うので ShotNode を使わず、Emitter.Spawn の motionOverride で 1 発ずつ移動を渡す
    [Serializable, NodeInfo("一列に撃ち、指定距離で重なるよう加速を変える", "Action/Attack")]
    public sealed class ConvergingRowShot : ActionNode
    {
        [SerializeField] BulletConfig bullet = new();
        [SerializeReference, SubclassSelector] DirectionSource direction = new FixedDirection();
        [SerializeReference, SubclassSelector] RotationSource rotation = new InheritRotation();
        [SerializeField] Vector2 muzzleOffset;
        [SerializeField] SeType se;
        [SerializeField] ConvergingRowPattern pattern = new();

        [NonSerialized] BulletConfig resolvedBullet;
        [NonSerialized] ConvergingRowPattern resolvedPattern;
        [NonSerialized] List<ConvergingRowPattern.Entry> entries;

        public override string Summary => $"{pattern?.Summary ?? "?"} / {direction?.Summary ?? "?"} / {bullet}";

        protected override void OnSetup(TreeScope scope)
        {
            resolvedBullet = bullet.Resolve(scope);
            resolvedPattern = pattern?.Resolve(scope);
            entries = new List<ConvergingRowPattern.Entry>();
        }

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            var e = new EmitContext(ctx, muzzleOffset, Scope);
            var dirSource = direction ?? new FixedDirection();
            var baseDirection = dirSource.GetDirection(e);
            var worldOrigin = dirSource.GetOrigin(e);
            var rot = rotation?.GetRotation(e) ?? Quaternion.identity;

            entries.Clear();
            resolvedPattern?.Build(baseDirection, entries);
            Emitter.PlaySe(ctx, se);

            foreach (var entry in entries)
            {
                var offset = entry.Offset;
                Func<EmitContext, Vector2> position = worldOrigin.HasValue
                    ? _ => worldOrigin.Value + offset
                    : at => at.Origin + offset;
                Emitter.Spawn(ctx, resolvedBullet, muzzleOffset, position, baseDirection, rot, 0, 0, entry.Motion);
            }
            return NodeStatus.Success;
        }
    }
}
