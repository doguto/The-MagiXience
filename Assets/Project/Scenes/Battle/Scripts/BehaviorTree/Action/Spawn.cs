using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.Runtime;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("", "Action/Spawn")]
    public sealed class Spawn : ActionNode
    {
        [SerializeField] GameObject prefab;
        [SerializeField] EnemyTreeAsset tree;
        [SerializeField] TreeArguments arguments = new();

        [NonSerialized] List<TreeParameter> resolved;

        public override string Summary => (prefab ? prefab.name : "(未設定)") + (tree ? $" / {tree.name}" : " / (ツリー未設定)");

        protected override void OnSetup(TreeScope scope)
        {
            resolved = new List<TreeParameter>(arguments.Values.Count);
            foreach (var a in arguments.Values) resolved.Add(a.ResolveAgainst(scope));
        }

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            var spawner = ctx.Services.Spawner;
            if (spawner == null) return NodeStatus.Success;

            // 位置と向きはツリーが最初の Tick で決める。それまでは出した敵の位置に置いておく
            var origin = ctx.Self != null ? ctx.Self.Body.Position : Vector3.zero;
            spawner.Spawn(new EnemySpawn
            {
                Prefab = prefab,
                Position = origin,
                Rotation = Quaternion.identity,
                Behavior = tree,
                Overrides = resolved,
                Owner = ctx.Self,
            });
            return NodeStatus.Success;
        }
    }
}
