using System;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using Project.Scripts.Extensions;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("弾の輪が回りながら直進", "Action/Attack")]
    public sealed class WheelShot : ActionNode
    {
        [SerializeField] BtObject<BulletPreset> bullet;
        [SerializeReference, SubclassSelector] DirectionSource direction = new FixedDirection();
        [SerializeField] BtInt count = 8;
        [SerializeField] BtFloat radius = 1.5f;
        [SerializeField, Tooltip("度/秒。正で反時計回り")] BtFloat angularSpeed = 180f;
        [SerializeField] BtFloat speed = 3f;
        [SerializeField] SeType se;

        [NonSerialized] BulletConfig resolvedBullet;
        [NonSerialized] int resolvedCount;
        [NonSerialized] float resolvedRadius;
        [NonSerialized] float resolvedAngularSpeed;
        [NonSerialized] float resolvedSpeed;

        public override string Summary =>
            $"{count} 発 半径 {radius} / {angularSpeed}°/s / 速さ {speed} / {direction?.Summary ?? "?"} / {(!string.IsNullOrEmpty(bullet.param) ? "$" + bullet.param : bullet.value != null ? bullet.value.name : "(弾未設定)")}";

        protected override void OnSetup(TreeScope scope)
        {
            // 輪の一部が画面外に出ても欠けないよう、寿命まで消さない
            resolvedBullet = new BulletConfig { preset = bullet.Resolve(scope), keepOffScreen = true }.Resolve(scope);
            resolvedCount = Mathf.Max(1, count.Resolve(scope));
            resolvedRadius = radius.Resolve(scope);
            resolvedAngularSpeed = angularSpeed.Resolve(scope);
            resolvedSpeed = speed.Resolve(scope);
        }

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            var e = new EmitContext(ctx, Vector2.zero, Scope);
            var dirSource = direction ?? new FixedDirection();
            var forward = dirSource.GetDirection(e);
            var worldOrigin = dirSource.GetOrigin(e);
            var baseAngle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;

            Emitter.PlaySe(ctx, se);
            for (var i = 0; i < resolvedCount; i++)
            {
                var arm = (Vector2)(Quaternion.Euler(0f, 0f, baseAngle + 360f * i / resolvedCount) * Vector3.right) * resolvedRadius;
                Func<EmitContext, Vector2> position = worldOrigin.HasValue
                    ? _ => worldOrigin.Value + arm
                    : at => at.Origin + arm;
                Emitter.Spawn(ctx, resolvedBullet, Vector2.zero, position, forward, Quaternion.identity, 0, 0,
                    new MotionStep[] { new WheelMotion(arm, resolvedAngularSpeed, resolvedSpeed) });
            }
            return NodeStatus.Success;
        }
    }
}
