using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 走りながら弾を置く攻撃の経路。MovePath と PlaceAlongPath が同じアセットを読むので、移動と弾の位置がずれない
    [CreateAssetMenu(fileName = "TrailPath", menuName = "Battle/Trail Path")]
    public class TrailPath : ScriptableObject
    {
        [Serializable]
        public struct Segment
        {
            [Tooltip("Relative なら直前の点から")] public Vector2 position;
            [Tooltip("置いた弾の向き")] public Vector2 direction;
            [Tooltip("隣との角度")] public float spread;
            public int extraFireDelayFrames;
        }

        [SerializeField, Tooltip("直前の点からの移動量")] bool relative = true;
        [SerializeField, Min(1), Tooltip("経路全体の移動")] int frames = 30;
        [SerializeField] List<Segment> segments = new();

        public bool Relative => relative;
        public int Frames => Mathf.Max(1, frames);
        public IReadOnlyList<Segment> Segments => segments;
    }
}
