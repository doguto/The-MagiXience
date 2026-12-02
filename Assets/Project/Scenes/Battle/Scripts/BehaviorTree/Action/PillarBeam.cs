using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.Runtime;
using Project.Scripts.Extensions;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 弾を飛ばすのではなく、向きに沿って手前から順に置いていく。位置・向きは開始時に 1 回だけ決める
    [Serializable, NodeInfo("指定した向きへ、動かない弾 (火柱など) を一定の速さで順に生やし、最後にまとめて消す。予測線は WarningLine で包んで出す", "Action/Attack")]
    public sealed class PillarBeam : ActionNode, IBeam
    {
        [SerializeField, Tooltip("Self: 撃つ敵の位置 + Position (狙いを決めた時点の位置で固定) / World: Position をワールド座標として使う")]
        BeamOrigin origin = BeamOrigin.Self;
        [SerializeField] Vector2 position;
        [SerializeReference, SubclassSelector] DirectionSource direction = new FixedDirection();
        [SerializeReference, SubclassSelector, Tooltip("ビームの本数と角度")] ShotPattern pattern = new SinglePattern();
        [SerializeReference, SubclassSelector] RotationSource rotation = new FixedRotation();
        [SerializeField, Min(0f), Tooltip("生やす距離と予測線の長さ")] float length = 14f;
        [SerializeField, Min(0.01f), Tooltip("伸びる速さ (距離/秒)")] float speed = 10f;
        [SerializeField, Min(0.01f), Tooltip("隣り合う弾の間隔 (距離)")] float spacing = 0.4f;
        [SerializeField, Min(1), Tooltip("生え終わってから全部まとめて消えるまでのフレーム数 (弾の寿命の代わりに使う)")] int holdFrames = 60;
        [SerializeField, Tooltip("並べる弾。動かさないので Motion に Wait を入れる (空だと飛んでいく)")] BulletConfig bullet = new();
        [SerializeField, Tooltip("撃ち始めに 1 回鳴らす")] SeType se;

        [NonSerialized] BulletConfig resolvedBullet;
        [NonSerialized] ShotPattern resolvedPattern;
        [NonSerialized] BeamAim presetAim;

        public override string Summary =>
            $"{pattern?.Summary ?? "?"} / {direction?.Summary ?? "?"} / {bullet} 長さ {length:0.##} 速さ {speed:0.##} 間隔 {spacing:0.##} 維持 {holdFrames}f";

        sealed class Aim : BeamAim
        {
            public Shot[] Shots;
            public Vector2 Origin;
            public Quaternion Rotation;
        }

        protected override void OnSetup(TreeScope scope)
        {
            resolvedBullet = bullet.Resolve(scope);
            resolvedPattern = (pattern ?? new SinglePattern()).Resolve(scope);
        }

        public BeamAim CreateAim(BattleContext ctx)
        {
            var e = new EmitContext(ctx, origin == BeamOrigin.Self ? position : Vector2.zero, Scope);
            var shots = new List<Shot>();
            (resolvedPattern ?? pattern ?? new SinglePattern()).Build((direction ?? new FixedDirection()).GetDirection(e), shots);
            var aim = new Aim
            {
                Shots = shots.ToArray(),
                Origin = origin == BeamOrigin.World ? position : e.Origin,
                Rotation = rotation?.GetRotation(e) ?? Quaternion.identity,
            };
            foreach (var shot in aim.Shots)
            {
                aim.Lines.Add(new BeamLine { Start = aim.Origin + shot.Offset, Direction = shot.Direction, Length = length });
            }
            return aim;
        }

        public void UseAim(BeamAim aim) => presetAim = aim;

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            var aim = presetAim as Aim ?? (Aim)CreateAim(ctx);
            presetAim = null;
            Emitter.PlaySe(ctx, se);
            foreach (var shot in aim.Shots) Grow(ctx, aim, shot);
            return NodeStatus.Success;
        }

        void Grow(BattleContext ctx, Aim aim, Shot shot)
        {
            var step = Mathf.Max(0.01f, spacing);
            var framesPerUnit = BattleWorld.FramesPerSecond / Mathf.Max(0.01f, speed);
            var direction = shot.Direction.normalized;
            var count = Mathf.FloorToInt(length / step + 1e-4f) + 1;
            var lastFrame = Mathf.RoundToInt((count - 1) * step * framesPerUnit);
            for (var i = 0; i < count; i++)
            {
                var distance = i * step;
                var frame = Mathf.RoundToInt(distance * framesPerUnit);
                var at = aim.Origin + shot.Offset + direction * distance;
                Emitter.Spawn(ctx, resolvedBullet, Vector2.zero, _ => at, shot.Direction, aim.Rotation,
                    shot.SpawnDelayFrames + frame, shot.StartDelayFrames, null, -1f, lastFrame - frame + holdFrames);
            }
        }
    }
}
