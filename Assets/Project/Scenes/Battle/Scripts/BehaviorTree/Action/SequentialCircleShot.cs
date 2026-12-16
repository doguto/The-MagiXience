using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("円周に 1 発ずつ置き、一斉に動かす", "Action/Attack")]
    public sealed class SequentialCircleShot : ShotNode
    {
        [SerializeField] SequentialCirclePattern pattern = new();
        protected override ShotPattern Pattern => pattern;
    }
}
