using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("Until + 進行ゲージ")]
    public sealed class Phase : Until
    {
        [SerializeField] string phaseId;
        [SerializeField, Tooltip("発射時刻をフェーズ開始から数える")] bool usePhaseAttackTime;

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
