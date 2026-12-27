using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.BehaviorTree;

namespace Project.Scenes.Battle.Scripts.Runtime
{
    // 消えるときに 1 回だけ実行するツリー (敵・弾で共通)
    public struct DespawnBehavior
    {
        public BehaviorTreeAsset Tree;
        public IReadOnlyList<TreeParameter> Arguments;
        public DespawnReason Triggers;

        public void Run(IAgent self, DespawnReason reason)
        {
            var world = self.World;
            if (Tree == null || world == null || (Triggers & reason) == 0) return;
            var ctx = new BattleContext(world, self);
            var root = world.Trees.Get(Tree, Arguments);
            try
            {
                root.Tick(ctx);
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogException(e);
            }
            world.Trees.Return(Tree, Arguments, root, ctx);
        }
    }
}
