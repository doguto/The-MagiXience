using System;
using Project.Scripts.Extensions;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // ---------- BGM ----------

    [Serializable, NodeInfo("", "Action/Stage")]
    public sealed class PlayBgm : ActionNode
    {
        [SerializeField] BgmType bgm = BgmType.BattleWay;

        public override string Summary => bgm.ToString();

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            ctx.Services.PlayBgm?.Invoke(bgm);
            return NodeStatus.Success;
        }

        public override void FastForward(BattleContext ctx) => ctx.Services.PlayBgm?.Invoke(bgm);
    }
}
