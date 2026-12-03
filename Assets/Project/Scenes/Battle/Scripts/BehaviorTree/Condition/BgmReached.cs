using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable]
    public sealed class BgmReached : Condition
    {
        [SerializeField, Tooltip("ループ込みの累計秒")] BtFloat seconds;

        [NonSerialized] float target;

        public override string Summary => $"BGM {seconds}s 到達";

        protected override void OnSetup(TreeScope scope) => target = seconds.Resolve(scope);
        public override bool Evaluate(BattleContext ctx) => ctx.BgmTime >= target;
    }
}
