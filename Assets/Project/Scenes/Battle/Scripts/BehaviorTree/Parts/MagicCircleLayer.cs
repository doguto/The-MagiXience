using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // ---------- 魔法陣の図形 ----------

    public readonly struct MagicCirclePiece
    {
        public MagicCirclePiece(Vector2 offset, float heading)
        {
            Offset = offset;
            Heading = heading;
        }

        public Vector2 Offset { get; }
        // 度。ピースの先端の向き
        public float Heading { get; }
    }

    [Serializable]
    public abstract class MagicCircleLayer
    {
        [SerializeField, Tooltip("度/秒。正で反時計回り")] BtFloat angularSpeed;

        public float ResolveAngularSpeed(TreeScope scope) => angularSpeed.Resolve(scope);

        // 描く順に追加する
        public abstract void AddPieces(TreeScope scope, List<MagicCirclePiece> pieces);

        public virtual string Summary => GetType().Name.Replace("Layer", "");

        protected static Vector2 Polar(float radius, float degrees)
        {
            var rad = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius;
        }
    }

    [Serializable]
    public sealed class RingLayer : MagicCircleLayer
    {
        [SerializeField] BtFloat radius = 2f;
        [SerializeField] BtInt count = 48;
        [SerializeField] bool clockwise;
        [SerializeField, Tooltip("描き始め。0 = 右、90 = 上")] BtFloat angle = 90f;

        public override void AddPieces(TreeScope scope, List<MagicCirclePiece> pieces)
        {
            var r = radius.Resolve(scope);
            var n = Mathf.Max(1, count.Resolve(scope));
            var a0 = angle.Resolve(scope);
            var sign = clockwise ? -1f : 1f;
            for (var i = 0; i < n; i++)
            {
                var a = a0 + sign * 360f * i / n;
                pieces.Add(new MagicCirclePiece(Polar(r, a), a + sign * 90f));
            }
        }

        public override string Summary => $"輪 r{radius} ×{count}";
    }

    [Serializable]
    public sealed class StarLayer : MagicCircleLayer
    {
        [SerializeField] BtFloat radius = 2f;
        [SerializeField, Min(2)] int points = 6;
        [SerializeField, Min(1), Tooltip("頂点をいくつ飛ばして結ぶか。{6/2} で六芒星")] int step = 2;
        [SerializeField] BtInt piecesPerEdge = 10;
        [SerializeField, Tooltip("最初の頂点。0 = 右、90 = 上")] BtFloat angle = 90f;

        public override void AddPieces(TreeScope scope, List<MagicCirclePiece> pieces)
        {
            var r = radius.Resolve(scope);
            var perEdge = Mathf.Max(1, piecesPerEdge.Resolve(scope));
            var a0 = angle.Resolve(scope);
            var n = Mathf.Max(2, points);
            var k = Mathf.Clamp(step, 1, n - 1);
            var loops = Gcd(n, k);
            for (var l = 0; l < loops; l++)
            {
                for (var e = 0; e < n / loops; e++)
                {
                    var i0 = l + e * k;
                    var p = Polar(r, a0 + 360f * i0 / n);
                    var q = Polar(r, a0 + 360f * (i0 + k) / n);
                    var d = q - p;
                    var heading = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    for (var j = 0; j < perEdge; j++)
                        pieces.Add(new MagicCirclePiece(p + d * ((j + 0.5f) / perEdge), heading));
                }
            }
        }

        static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);

        public override string Summary => $"星 {{{points}/{step}}} r{radius}";
    }

    [Serializable]
    public sealed class RadialLayer : MagicCircleLayer
    {
        [SerializeField] BtFloat radius = 1f;
        [SerializeField] BtInt count = 12;
        [SerializeField] bool inward = true;
        [SerializeField, Tooltip("最初の位置。0 = 右、90 = 上")] BtFloat angle = 90f;

        public override void AddPieces(TreeScope scope, List<MagicCirclePiece> pieces)
        {
            var r = radius.Resolve(scope);
            var n = Mathf.Max(1, count.Resolve(scope));
            var a0 = angle.Resolve(scope);
            for (var i = 0; i < n; i++)
            {
                var a = a0 + 360f * i / n;
                pieces.Add(new MagicCirclePiece(Polar(r, a), inward ? a + 180f : a));
            }
        }

        public override string Summary => $"放射 r{radius} ×{count}";
    }
}
