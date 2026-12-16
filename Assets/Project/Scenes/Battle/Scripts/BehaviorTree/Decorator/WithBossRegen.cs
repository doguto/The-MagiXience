using System;
using Project.Scenes.Battle.Scripts.Runtime;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 子の実行中だけボスを自動回復させる。抜けたら (中断も含めて) 入る前の回復量に戻す
    [Serializable, NodeInfo("子の実行中だけボス回復", "Decorator")]
    public sealed class WithBossRegen : DecoratorNode
    {
        [SerializeField, Min(0f), Tooltip("毎秒回復する HP")] float hpPerSecond;

        [NonSerialized] BossRegenService service;
        [NonSerialized] float previous;

        public override string Summary => $"ボス回復 {hpPerSecond:0.##} HP/s";

        protected override void OnEnter(BattleContext ctx)
        {
            service = ctx.Stage?.Get<BossRegenService>();
            if (service == null)
            {
                ctx.Stage?.WarnMissing<BossRegenService>(nameof(WithBossRegen));
                return;
            }
            previous = service.HpPerSecond;
            service.SetHpPerSecond(hpPerSecond);
        }

        protected override NodeStatus OnTick(BattleContext ctx) => Child.Tick(ctx);
        protected override void OnAbort(BattleContext ctx) => Child.Abort(ctx);

        protected override void OnExit(BattleContext ctx)
        {
            service?.SetHpPerSecond(previous);
            service = null;
        }
    }
}
