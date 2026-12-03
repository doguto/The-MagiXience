using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable]
    public sealed class AllEnemiesXBelow : Condition
    {
        [SerializeField, Tooltip("ワールド座標")] BtFloat x;

        [NonSerialized] float threshold;

        public override string Summary => $"全ての敵の x ≦ {x}";

        protected override void OnSetup(TreeScope scope) => threshold = x.Resolve(scope);
        public override bool Evaluate(BattleContext ctx) => ctx.Services.Spawner == null || ctx.Services.Spawner.AllEnemiesXBelow(threshold);
    }
}
