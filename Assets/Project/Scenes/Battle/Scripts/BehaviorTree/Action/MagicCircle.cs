using System;
using System.Collections.Generic;
using System.Linq;
using Project.Scenes.Battle.Scripts.Presenter.Entity;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using Project.Scripts.Extensions;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("魔法陣", "Action/Effect")]
    public sealed class MagicCircle : ActionNode
    {
        [SerializeField] BulletEntityPresenter prefab;
        [SerializeField, Tooltip("Prefab の代わりの Object パラメータ")] string prefabParam;
        [SerializeField, Tooltip("ワールド座標")] BtVector2 center;
        [SerializeReference, SubclassSelector] List<MagicCircleLayer> layers = new();
        [SerializeField, Tooltip("上の図形から順に描き終わるまで")] BtInt drawFrames = 60;
        [SerializeField, Tooltip("描き終えてから消えるまで")] BtInt holdFrames = 60;
        [SerializeField] SeType se;

        readonly struct ResolvedLayer
        {
            public ResolvedLayer(List<MagicCirclePiece> pieces, float angularSpeed)
            {
                Pieces = pieces;
                AngularSpeed = angularSpeed;
            }

            public List<MagicCirclePiece> Pieces { get; }
            public float AngularSpeed { get; }
        }

        [NonSerialized] BulletConfig spec;
        [NonSerialized] ResolvedLayer[] resolvedLayers;
        [NonSerialized] int resolvedDrawFrames;
        [NonSerialized] int totalFrames;

        public override string Summary =>
            $"魔法陣 {string.Join(" + ", layers.Where(l => l != null).Select(l => l.Summary))} / 描画 {drawFrames.ToFrameString()} / 維持 {holdFrames.ToFrameString()} / {(string.IsNullOrEmpty(prefabParam) ? (prefab ? prefab.name : "(弾未設定)") : "$" + prefabParam)}";

        protected override void OnSetup(TreeScope scope)
        {
            spec = new BulletConfig { prefab = prefab, prefabParam = prefabParam, damage = 0, affectedByForce = false, keepOffScreen = true }.Resolve(scope);
            resolvedDrawFrames = Mathf.Max(0, drawFrames.Resolve(scope));
            totalFrames = resolvedDrawFrames + Mathf.Max(1, holdFrames.Resolve(scope));
            resolvedLayers = layers.Where(l => l != null).Select(l =>
            {
                var pieces = new List<MagicCirclePiece>();
                l.AddPieces(scope, pieces);
                return new ResolvedLayer(pieces, l.ResolveAngularSpeed(scope));
            }).ToArray();
        }

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            Emitter.PlaySe(ctx, se);
            var origin = center.Resolve(Scope);
            var total = Mathf.Max(1, resolvedLayers.Sum(l => l.Pieces.Count));
            var drawn = 0;
            foreach (var layer in resolvedLayers)
            {
                foreach (var piece in layer.Pieces)
                {
                    var delay = resolvedDrawFrames * drawn++ / total;
                    var startAngle = layer.AngularSpeed * delay / BattleContext.FramesPerSecond;
                    var start = origin + (Vector2)(Quaternion.Euler(0f, 0f, startAngle) * piece.Offset);
                    Emitter.Spawn(ctx, spec, Vector2.zero, _ => start, Vector2.zero,
                        MagicCircleMotion.PieceRotation(piece.Heading, startAngle), delay, 0,
                        new MotionStep[] { new MagicCircleMotion(origin, piece.Offset, piece.Heading, startAngle, layer.AngularSpeed) },
                        lifetimeOverride: totalFrames - delay);
                }
            }
            return NodeStatus.Success;
        }
    }
}
