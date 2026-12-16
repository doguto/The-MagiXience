using System;
using Project.Scenes.Battle.Scripts.Runtime;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    public enum PlaceOrigin
    {
        World,
        Owner,
    }

    [Serializable, NodeInfo("", "Action/Move")]
    public sealed class Place : ActionNode
    {
        [SerializeField] BtVector2 position;
        [SerializeField, Tooltip("Owner = 出した敵からの相対")] PlaceOrigin origin;
        [SerializeReference, SubclassSelector, Tooltip("空 = 変えない")] RotationSource rotation;

        public override string Summary =>
            (origin == PlaceOrigin.Owner ? "出した敵から " : "") + (string.IsNullOrEmpty(position.param) ? position.value.ToString() : "$" + position.param)
            + (rotation != null ? $" / {rotation.GetType().Name.Replace("Rotation", "")}" : "");

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            var self = ctx.Self;
            if (self == null) return NodeStatus.Failure;

            IAgent owner = null;
            if (origin == PlaceOrigin.Owner)
            {
                if (self.Owner == null || self.Owner.Serial != self.OwnerSerial)
                {
                    self.Despawn();
                    return NodeStatus.Failure;
                }
                owner = self.Owner;
            }

            var e = new EmitContext(new BattleContext(ctx.World, owner), position.Resolve(Scope), Scope);
            var z = self.Body.Position.z;
            self.Body.Position = new Vector3(e.Origin.x, e.Origin.y, z);
            if (rotation != null) self.Body.Rotation = rotation.GetRotation(e);
            return NodeStatus.Success;
        }
    }
}
