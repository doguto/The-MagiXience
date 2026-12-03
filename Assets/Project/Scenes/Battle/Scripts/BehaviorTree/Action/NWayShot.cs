using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("偶数は中央を空ける", "Action/Attack")]
    public sealed class NWayShot : ShotNode
    {
        [SerializeField] NWayPattern pattern = new();
        protected override ShotPattern Pattern => pattern;
    }
}
