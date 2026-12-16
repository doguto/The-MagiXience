using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [Serializable, NodeInfo("一列に撃ち、指定距離で重なるよう加速を変える", "Action/Attack")]
    public sealed class ConvergingRowShot : ShotNode
    {
        [SerializeField] ConvergingRowPattern pattern = new();
        protected override ShotPattern Pattern => pattern;
    }
}
