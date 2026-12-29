using System;
using Project.Scenes.Battle.Scripts.Presenter.Entity;
using Project.Scenes.Battle.Scripts.Runtime;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 中心は予告を出した時点の自分の位置に固定する。予告から爆発までは Prefab 側が進めるので即完了する
    [Serializable, NodeInfo("予告のあと画像の円形ボム", "Action/Attack")]
    public sealed class SpriteBomb : ActionNode
    {
        [SerializeField] SpriteBombPresenter prefab;
        [SerializeField] BtFloat radius = 3f;
        [SerializeField, Tooltip("爆発まで")] BtInt warningFrames = 60;
        [SerializeField, Tooltip("爆発してから消えるまで")] BtInt bodyFrames = 60;

        public override string Summary =>
            $"{(prefab ? prefab.name : "(ボム未設定)")} / 半径 {radius} / 予告 {warningFrames.ToFrameString()} / 爆発 {bodyFrames.ToFrameString()}";

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            var instance = ctx.Services.Spawner?.Spawn(new EnemySpawn
            {
                Prefab = prefab ? prefab.gameObject : null,
                Position = new EmitContext(ctx, Vector2.zero, Scope).Origin,
            });
            if (instance != null && instance.TryGetComponent<SpriteBombPresenter>(out var bomb))
            {
                bomb.Configure(
                    radius.Resolve(Scope),
                    warningFrames.Resolve(Scope) * BattleWorld.DeltaTime,
                    bodyFrames.Resolve(Scope) * BattleWorld.DeltaTime);
            }
            return NodeStatus.Success;
        }
    }
}
