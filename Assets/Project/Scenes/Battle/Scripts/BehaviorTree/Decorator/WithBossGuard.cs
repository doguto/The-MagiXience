using System;
using Project.Scenes.Battle.Scripts.Presenter.Entity;
using Project.Scenes.Battle.Scripts.Runtime;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 子の実行中だけボスを半透明にして、攻撃を全て弾く。抜けたら (中断も含めて) 元に戻す
    [Serializable, NodeInfo("子の実行中だけボスが攻撃を弾く", "Decorator")]
    public sealed class WithBossGuard : DecoratorNode
    {
        [NonSerialized] BossEntityPresenter boss;

        protected override void OnEnter(BattleContext ctx)
        {
            boss = ctx.Self is EnemyAgent agent ? agent.GetComponent<BossEntityPresenter>() : null;
            if (boss != null) boss.SetGuard(true);
        }

        protected override NodeStatus OnTick(BattleContext ctx) => Child.Tick(ctx);
        protected override void OnAbort(BattleContext ctx) => Child.Abort(ctx);

        protected override void OnExit(BattleContext ctx)
        {
            if (boss != null) boss.SetGuard(false);
            boss = null;
        }
    }
}
