using Project.Scenes.Battle.Scripts.Runtime;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 発射時点の情報。撃つ敵がいなければ (ステージ直下の発射) Self は null
    public readonly struct EmitContext
    {
        public EmitContext(BattleContext ctx, Vector2 muzzleOffset, TreeScope scope = null)
            : this(ctx, muzzleOffset, scope, ctx.AttackTimeOriginFrame) { }

        internal EmitContext(BattleContext ctx, Vector2 muzzleOffset, TreeScope scope, int? attackTimeOriginFrame)
        {
            Scope = scope;
            Context = ctx;
            Self = ctx.Self;
            Origin = (Self != null ? (Vector2)Self.Body.Position : Vector2.zero) + muzzleOffset;
            SelfRotation = Self != null ? Self.Body.Rotation : Quaternion.identity;
            AttackTime = ctx.GetAttackTime(attackTimeOriginFrame);
        }

        public BattleContext Context { get; }
        // パラメータを撃つ時点の値で読むためのもの
        public TreeScope Scope { get; }
        public IAgent Self { get; }
        public Vector2 Origin { get; }
        public Quaternion SelfRotation { get; }
        public float AttackTime { get; }

        public Vector2 PlayerOrDefault(Vector2 fallback) =>
            BattleTargets.TryGetPlayerPosition(out var p) ? (Vector2)p : fallback;
    }
}
