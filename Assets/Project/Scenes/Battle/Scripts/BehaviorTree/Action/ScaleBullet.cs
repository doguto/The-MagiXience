using System;
using Project.Scenes.Battle.Scripts.Runtime;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 弾のツリーで使う。今の大きさから scale まで frames フレームかけて変える。0 なら即 Success
    [Serializable, NodeInfo("弾の大きさを変える", "Action/Bullet")]
    public sealed class ScaleBullet : ActionNode
    {
        [SerializeField, Tooltip("Prefab の大きさに対する倍率")] BtFloat scale = 1f;
        [SerializeField, Tooltip("変わりきるまで。0 = 即時")] BtInt frames;

        [NonSerialized] float targetScale;
        [NonSerialized] int targetFrames;
        [NonSerialized] float startScale;
        [NonSerialized] int elapsed;

        public override string Summary => $"× {scale} / {frames.ToFrameString()}";

        protected override void OnSetup(TreeScope treeScope)
        {
            targetScale = Mathf.Max(0.01f, scale.Resolve(treeScope));
            targetFrames = Mathf.Max(0, frames.Resolve(treeScope));
        }

        protected override void OnEnter(BattleContext ctx)
        {
            elapsed = 0;
            if (ctx.Self is BulletAgent bullet) startScale = bullet.Scale;
        }

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            if (ctx.Self is not BulletAgent bullet) return NodeStatus.Failure;

            elapsed++;
            if (elapsed >= targetFrames)
            {
                bullet.SetScale(targetScale);
                return NodeStatus.Success;
            }
            bullet.SetScale(Mathf.Lerp(startScale, targetScale, (float)elapsed / targetFrames));
            return NodeStatus.Running;
        }
    }
}
