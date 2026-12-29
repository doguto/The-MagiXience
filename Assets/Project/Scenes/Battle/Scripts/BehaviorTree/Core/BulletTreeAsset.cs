using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 弾を動かすツリー。Self は BulletAgent。移動などの値は、撃つ側がパラメータに渡す
    [CreateAssetMenu(fileName = "BulletTree", menuName = "Battle/Behavior Tree/Bullet")]
    public sealed class BulletTreeAsset : BehaviorTreeAsset
    {
        public override bool Accepts(Type nodeType) => !RequiresEnemy(nodeType);
    }
}
