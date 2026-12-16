using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("扇状に 1 発ずつ置き、一斉に動かす", "Action/Attack")]
    public sealed class SequentialFanShot : ShotNode
    {
        [SerializeField] SequentialFanPattern pattern = new();
        protected override ShotPattern Pattern => pattern;
    }
}
