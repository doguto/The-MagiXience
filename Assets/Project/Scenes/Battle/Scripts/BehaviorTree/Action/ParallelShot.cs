using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("向きと直角に並べて同時に", "Action/Attack")]
    public sealed class ParallelShot : ShotNode
    {
        [SerializeField] ParallelPattern pattern = new();
        protected override ShotPattern Pattern => pattern;
    }
}
