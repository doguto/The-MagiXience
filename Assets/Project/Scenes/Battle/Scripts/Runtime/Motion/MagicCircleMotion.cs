using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Runtime.Motion
{
    // MagicCircle がピースごとに作る。単体では魔法陣にならないので [Serializable] を付けない
    public sealed class MagicCircleMotion : MotionStep
    {
        // 素材の先端は -Y 向きなので、向きの角度に足して先端を進行方向へ向ける
        public const float SpriteHeadingOffset = 90f;

        readonly Vector2 center;
        readonly Vector2 offset;
        readonly float heading;
        readonly float startAngle;
        readonly float angularSpeed;

        public MagicCircleMotion(Vector2 center, Vector2 offset, float heading, float startAngle, float angularSpeed)
        {
            this.center = center;
            this.offset = offset;
            this.heading = heading;
            this.startAngle = startAngle;
            this.angularSpeed = angularSpeed;
        }

        public static Quaternion PieceRotation(float heading, float angle) =>
            Quaternion.Euler(0f, 0f, heading + angle + SpriteHeadingOffset);

        public override MotionRunner CreateRunner()
        {
            var z = 0f;
            return new DelegatePullRunner(0f, false, (r, _) =>
            {
                var angle = startAngle + angularSpeed * r.Time;
                var p = center + (Vector2)(Quaternion.Euler(0f, 0f, angle) * offset);
                r.Target.Position = new Vector3(p.x, p.y, z);
                r.Target.Rotation = PieceRotation(heading, angle);
            }, r => z = r.Target.Position.z);
        }
    }
}
