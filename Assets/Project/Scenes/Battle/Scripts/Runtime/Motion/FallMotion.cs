using System;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using Project.Scenes.Battle.Scripts.Model;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Project.Scenes.Battle.Scripts.Runtime.Motion
{
    // 撃った位置は使わず、着弾点の真上の画面外から落とす
    [Serializable]
    public sealed class FallMotion : MotionStep
    {
        [SerializeField, Tooltip("ワールド座標")] BtVector2 landing;
        [SerializeField, Tooltip("着弾点を ± この範囲で 1 発ごとにずらす")] BtVector2 landingRange;
        [SerializeField, Tooltip("距離/秒")] BtFloat speed = 8f;
        [SerializeField, Min(0f), Tooltip("画面上端から")] float startMargin = 0.6f;

        public override string Summary => $"落下 → {landing} ± {landingRange} / 速さ {speed}";

        public override MotionStep Bind(TreeScope scope)
        {
            if (string.IsNullOrEmpty(landing.param) && string.IsNullOrEmpty(landingRange.param) && string.IsNullOrEmpty(speed.param)) return this;
            var copy = (FallMotion)MemberwiseClone();
            copy.landing = landing.Resolve(scope);
            copy.landingRange = landingRange.Resolve(scope);
            copy.speed = speed.Resolve(scope);
            return copy;
        }

        public override MotionRunner CreateRunner()
        {
            var range = landingRange.value;
            var target = landing.value + new Vector2(Random.Range(-range.x, range.x), Random.Range(-range.y, range.y));
            var fallSpeed = Mathf.Max(0.01f, speed.value);
            var height = Mathf.Max(0f, ScreenBoundsCache.MaxY + startMargin - target.y);
            // 時間 0 は無限の扱いになる
            var duration = Mathf.Max(0.0001f, height / fallSpeed);
            return new DelegatePullRunner(duration, false, (r, _) =>
                r.Target.Position = new Vector3(target.x, target.y + height * (1f - r.Time / duration), r.Target.Position.z));
        }
    }
}
