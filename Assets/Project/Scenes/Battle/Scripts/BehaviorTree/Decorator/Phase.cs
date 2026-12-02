using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("フェーズ 1 つ分。開始を通知し、終了条件が成立するまで子を実行する (Until と同じ)。実行中は終了条件の進み具合を進行ゲージへ流す")]
    public sealed class Phase : Until
    {
        [SerializeField] string phaseId;
        [SerializeField, Tooltip("子の発射時刻をこのフェーズの開始から数える。弾の頂点や発射位置の揺らぎに使用する")] bool usePhaseAttackTime;

        [NonSerialized] int startFrame;

        public string PhaseId => phaseId;

        public override string Summary => $"«{phaseId}» 〜 {base.Summary}";

        protected override void OnEnter(BattleContext ctx)
        {
            base.OnEnter(ctx);
            startFrame = ctx.Frame;
            ctx.Services.NotifyPhase(phaseId);
        }

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            ctx.Services.SetPhaseProgress(Condition?.Progress(ctx));
            if (!usePhaseAttackTime) return base.OnTick(ctx);

            var previousOrigin = ctx.AttackTimeOriginFrame;
            ctx.AttackTimeOriginFrame = startFrame;
            try
            {
                return base.OnTick(ctx);
            }
            finally
            {
                ctx.AttackTimeOriginFrame = previousOrigin;
            }
        }

        protected override void OnExit(BattleContext ctx) => ctx.Services.SetPhaseProgress(null);
    }
}
