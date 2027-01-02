using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.Model;
using Project.Scenes.Battle.Scripts.Runtime;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using Project.Scripts.Extensions;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 画面の外まで続く 1 つの格子を、「回る → 止まる → 中心を替えてまた回る」と動かし続ける。
    // 始めに画面と重なる格子点は空けておき、画面の外へ出てから格子に加えるので、弾が画面内に突然現れない。
    // 回っている間に消された弾は、止まっている間に撃ち手から撃ち直して、元の場所を埋める。
    // 撃ち直した弾は、元の場所に着くまで消せない。
    // 最後に止まったあと消え、それまで完了しない
    [Serializable, NodeInfo("1 つの格子を、中心を替えながら回し続ける", "Action/Attack")]
    public sealed class LatticeShot : ActionNode
    {
        // 弾の見た目が画面の端からはみ出さない余白
        const float ScreenMargin = 0.3f;
        // 回り始めと止まり際に、速さを滑らかに変える時間
        const float EaseFrames = 30f;
        // どの格子点が画面に入るかを調べる間隔
        const int ScanFrames = 3;
        // 弾がこのフレーム数より長く動いていなければ、消されたとみなす
        const int LostFrames = 2;
        // 格子に加わる前の弾を置いておく、画面から十分に離れた場所
        static readonly Vector2 WaitingPosition = new(0f, 1000f);

        [Serializable]
        public struct Turn
        {
            [Tooltip("回転の中心 (ワールド座標)")] public Vector2 pivot;
            [Tooltip("回る角度。正で反時計回り")] public float angle;
        }

        [SerializeField, Tooltip("寿命と画面外の扱いはこのノードが決める")] BulletConfig bullet = new();
        [SerializeField, Tooltip("格子の間隔。小さいほど密になる")] BtFloat spacing = 1.4f;
        [SerializeField, Tooltip("格子点からずらして置く範囲の半径。格子の間隔に対する割合で、0 ならきれいな格子になる")] BtFloat jitter = 0.33f;
        [SerializeField, Tooltip("1 回の回転にかかる時間")] BtInt turnFrames = 300;
        [SerializeField, Tooltip("回ったあと止まっている時間。消された弾は、この時間をかけて撃ち手から元の場所へ飛ぶ")] BtInt restFrames = 30;
        [SerializeField, Tooltip("上から順に回る。最初の中心を画面の角にして 90° 以上回すと、画面が埋まる")] Turn[] turns = Array.Empty<Turn>();
        [SerializeField, Tooltip("回る角度のばらつき。10 なら、発動のたびに各回の角度を ±10° の間で決め直す")] BtFloat angleJitter = 10f;
        [SerializeField] SeType se;

        [NonSerialized] BulletConfig resolvedBullet;
        [NonSerialized] float resolvedSpacing;
        [NonSerialized] float jitterRadius;
        [NonSerialized] int resolvedTurnFrames;
        [NonSerialized] int resolvedRestFrames;
        [NonSerialized] float resolvedAngleJitter;
        [NonSerialized] Pose[] poses;
        [NonSerialized] Dictionary<Vector2Int, Vector2> points;
        [NonSerialized] List<Slot> slots;
        [NonSerialized] int elapsed;

        public override string Summary =>
            $"間隔 {spacing} (ばらつき {jitter}) / 中心を替えて {turns.Length} 回 ({turnFrames.ToFrameString()} 回って {restFrames.ToFrameString()} 止まる) / {bullet}";

        protected override void OnSetup(TreeScope scope)
        {
            var source = bullet.Resolve(scope);
            resolvedBullet = new()
            {
                prefab = source.prefab,
                damage = source.damage,
                affectedByForce = source.affectedByForce,
                group = source.group,
                // 画面外の格子点も回って入ってくるので、寿命まで消さない
                keepOffScreen = true,
            };
            resolvedSpacing = Mathf.Max(0.5f, spacing.Resolve(scope));
            // ずらしすぎると、画面に入る弾を調べる範囲から外れる
            jitterRadius = resolvedSpacing * Mathf.Clamp(jitter.Resolve(scope), 0f, 0.5f);
            resolvedTurnFrames = Mathf.Max(1, turnFrames.Resolve(scope));
            resolvedRestFrames = Mathf.Max(0, restFrames.Resolve(scope));
            resolvedAngleJitter = Mathf.Abs(angleJitter.Resolve(scope));
        }

        protected override void OnEnter(BattleContext ctx)
        {
            elapsed = 0;
            poses = CreatePoses(resolvedTurnFrames, resolvedRestFrames, ctx.Random);
            if (poses.Length == 0) return;

            Emitter.PlaySe(ctx, se);
            points = new();
            slots = new();
            foreach (var (cell, joinFrame) in FindVisibleCells(ctx.Random))
            {
                var slot = new Slot(points[cell], joinFrame);
                slots.Add(slot);
                Spawn(ctx, slot, 0, null);
            }
        }

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            if (++elapsed > poses.Length) return NodeStatus.Success;

            // 最後の回転のあとは、もう回らないので埋めない
            var cycle = resolvedTurnFrames + resolvedRestFrames;
            if (elapsed % cycle == resolvedTurnFrames % cycle && elapsed < poses.Length - cycle) Refill(ctx);
            return NodeStatus.Running;
        }

        void Refill(BattleContext ctx)
        {
            foreach (var slot in slots)
            {
                if (elapsed - slot.LastFrame <= LostFrames) continue;
                // 画面の外で消えた弾は見えないので、直接元の場所に置く
                var visible = IsOnScreen(poses[elapsed].Transform(slot.Point));
                Spawn(ctx, slot, elapsed - 1, visible && ctx.Self != null ? (Vector2)ctx.Self.Body.Position : null);
            }
        }

        // from を渡すと、そこから止まっている時間をかけて格子に加わる
        void Spawn(BattleContext ctx, Slot slot, int startFrame, Vector2? from)
        {
            slot.LastFrame = startFrame;
            var motion = new LatticeMotion(poses, slot, startFrame, from, resolvedRestFrames);
            var start = motion.GetPosition(startFrame);
            Emitter.Spawn(ctx, resolvedBullet, Vector2.zero, _ => start, Vector2.left, Quaternion.identity, 0, 0,
                new MotionStep[] { motion }, lifetimeOverride: poses.Length - startFrame);
        }

        // 格子全体の位置と向きを、フレームごとに先に求めておく。格子の原点は最初の中心に置く
        Pose[] CreatePoses(int turn, int rest, System.Random random)
        {
            var result = new Pose[(turn + rest) * turns.Length];
            if (turns.Length == 0) return result;

            var current = new Pose(turns[0].pivot, 0f);
            var frame = 0;
            foreach (var step in turns)
            {
                var angle = step.angle + resolvedAngleJitter * (2f * (float)random.NextDouble() - 1f);
                for (var i = 0; i < turn + rest; i++)
                {
                    result[frame++] = current.RotateAround(step.pivot, angle * TurnRate(i, turn));
                }
                current = current.RotateAround(step.pivot, angle);
            }
            return result;
        }

        static float TurnRate(float frame, float turn)
        {
            if (frame >= turn) return 1f;
            var ease = Mathf.Min(EaseFrames, turn / 2f);
            var speed = 1f / (turn - ease);
            if (frame < ease) return speed * frame * frame / (2f * ease);
            var remaining = turn - frame;
            if (remaining < ease) return 1f - speed * remaining * remaining / (2f * ease);
            return speed * (frame - ease / 2f);
        }

        // 一度でも画面に入る格子点と、格子に加わるフレームを返す
        Dictionary<Vector2Int, int> FindVisibleCells(System.Random random)
        {
            var center = new Vector2(ScreenBoundsCache.MinX + ScreenBoundsCache.MaxX, ScreenBoundsCache.MinY + ScreenBoundsCache.MaxY) / 2f;
            var radius = new Vector2(ScreenBoundsCache.MaxX - center.x + ScreenMargin, ScreenBoundsCache.MaxY - center.y + ScreenMargin).magnitude;
            var range = Mathf.CeilToInt(radius / resolvedSpacing) + 1;

            var holes = new HashSet<Vector2Int>();
            var joinFrames = new Dictionary<Vector2Int, int>();
            var visible = new Dictionary<Vector2Int, int>();
            var left = new List<Vector2Int>();
            for (var frame = 0; frame < poses.Length; frame += ScanFrames)
            {
                var pose = poses[frame];

                left.Clear();
                foreach (var cell in holes)
                {
                    if (!IsOnScreen(pose.Transform(GetPoint(cell, random)))) left.Add(cell);
                }
                foreach (var cell in left)
                {
                    holes.Remove(cell);
                    joinFrames[cell] = frame;
                }

                var origin = Vector2Int.RoundToInt(pose.InverseTransform(center) / resolvedSpacing);
                for (var x = -range; x <= range; x++)
                {
                    for (var y = -range; y <= range; y++)
                    {
                        var cell = origin + new Vector2Int(x, y);
                        if (!IsOnScreen(pose.Transform(GetPoint(cell, random)))) continue;
                        if (frame == 0) holes.Add(cell);
                        else if (!holes.Contains(cell)) visible[cell] = joinFrames.GetValueOrDefault(cell);
                    }
                }
            }
            return visible;
        }

        // 弾を置く場所。格子点のまわりの円の中から選び、発動中は同じ場所を返す
        Vector2 GetPoint(Vector2Int cell, System.Random random)
        {
            if (points.TryGetValue(cell, out var point)) return point;

            // 平方根を取らないと、円の中心に偏る
            var distance = jitterRadius * Mathf.Sqrt((float)random.NextDouble());
            var radian = 2f * Mathf.PI * (float)random.NextDouble();
            point = (Vector2)cell * resolvedSpacing + distance * new Vector2(Mathf.Cos(radian), Mathf.Sin(radian));
            points.Add(cell, point);
            return point;
        }

        static bool IsOnScreen(Vector2 position) =>
            position.x > ScreenBoundsCache.MinX - ScreenMargin && position.x < ScreenBoundsCache.MaxX + ScreenMargin &&
            position.y > ScreenBoundsCache.MinY - ScreenMargin && position.y < ScreenBoundsCache.MaxY + ScreenMargin;

        readonly struct Pose
        {
            readonly Vector2 origin;
            readonly float angle;
            readonly float cos;
            readonly float sin;

            public Pose(Vector2 origin, float angle)
            {
                this.origin = origin;
                this.angle = angle;
                cos = Mathf.Cos(angle * Mathf.Deg2Rad);
                sin = Mathf.Sin(angle * Mathf.Deg2Rad);
            }

            public Vector2 Transform(Vector2 point) =>
                origin + new Vector2(point.x * cos - point.y * sin, point.x * sin + point.y * cos);

            public Vector2 InverseTransform(Vector2 position)
            {
                var offset = position - origin;
                return new Vector2(offset.x * cos + offset.y * sin, offset.y * cos - offset.x * sin);
            }

            public Pose RotateAround(Vector2 pivot, float degrees) =>
                new(new Pose(pivot, degrees).Transform(origin - pivot), angle + degrees);
        }

        // 格子の中の弾 1 発ぶんの場所。弾が消されても残り、撃ち直した弾が引き継ぐ
        sealed class Slot
        {
            public readonly Vector2 Point;
            public readonly int JoinFrame;
            // ここの弾が最後に動いたフレーム
            public int LastFrame;

            public Slot(Vector2 point, int joinFrame)
            {
                Point = point;
                JoinFrame = joinFrame;
            }
        }

        // 単体では格子にならないので [Serializable] を付けず、移動の選択肢に出さない
        sealed class LatticeMotion : MotionStep
        {
            readonly Pose[] poses;
            readonly Slot slot;
            readonly int startFrame;
            readonly Vector2? from;
            readonly int flightFrames;

            public LatticeMotion(Pose[] poses, Slot slot, int startFrame, Vector2? from, int flightFrames)
            {
                this.poses = poses;
                this.slot = slot;
                this.startFrame = startFrame;
                this.from = from;
                this.flightFrames = flightFrames;
            }

            // 撃ち直しの弾が、元の場所へ飛んでいる途中か
            bool IsFlying(int frame) => from.HasValue && frame - startFrame < flightFrames;

            public Vector2 GetPosition(int frame)
            {
                if (frame < slot.JoinFrame) return WaitingPosition;

                var target = poses[frame].Transform(slot.Point);
                if (!IsFlying(frame)) return target;

                // 速く飛び出し、元の場所でゆっくり止まる
                var remaining = 1f - (float)(frame - startFrame) / flightFrames;
                return Vector2.Lerp(from.Value, target, 1f - remaining * remaining);
            }

            public override MotionRunner CreateRunner() => new Runner(this);

            sealed class Runner : PullRunner
            {
                readonly LatticeMotion motion;
                int frame;

                public Runner(LatticeMotion motion)
                {
                    this.motion = motion;
                    frame = motion.startFrame;
                    SetClock(0f, false);
                }

                // 元の場所に着くまでは、チャージショットでも消せない
                public override bool GrantsInvincibility => motion.IsFlying(frame);

                protected override void OnUpdate(float dt)
                {
                    frame = Mathf.Min(motion.startFrame + Mathf.RoundToInt(Elapsed * BattleWorld.FramesPerSecond), motion.poses.Length - 1);
                    motion.slot.LastFrame = frame;
                    Vector3 position = motion.GetPosition(frame);
                    position.z = Body.Position.z;
                    Body.Position = position;
                }
            }
        }
    }
}
