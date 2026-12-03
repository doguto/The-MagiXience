using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("", "Action/Attack")]
    public sealed class SingleShot : ShotNode
    {
        [SerializeField] SinglePattern pattern = new();
        protected override ShotPattern Pattern => pattern;
    }
}
