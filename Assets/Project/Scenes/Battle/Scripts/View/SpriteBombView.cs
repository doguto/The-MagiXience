using UnityEngine;

namespace Project.Scenes.Battle.Scripts.View
{
    /// <summary>
    /// 円形ボムの見た目。予告中は爆発と同じ大きさの円を点滅させ、爆発でフェードイン・フェードアウトする。
    /// 時間は SpriteBombPresenter が進める。
    /// </summary>
    public class SpriteBombView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer spriteRenderer;

        [Header("Warning")]
        [SerializeField] Color warningColor = new(1f, 0.3f, 0.3f, 0.45f);
        [SerializeField, Min(0.01f), Tooltip("点滅の周期 (秒)")] float blinkInterval = 0.3f;
        [SerializeField, Range(0f, 1f), Tooltip("点滅で暗いときの濃さの倍率")] float blinkMinRate = 0.35f;

        [Header("Body")]
        [SerializeField] Color bodyColor = Color.white;
        [SerializeField, Min(0f), Tooltip("秒")] float fadeInDuration = 0.08f;
        [SerializeField, Min(0f), Tooltip("秒")] float fadeOutDuration = 0.15f;

        float warningDuration;
        float bodyDuration;

        public void Configure(float warningDuration, float bodyDuration)
        {
            this.warningDuration = warningDuration;
            this.bodyDuration = bodyDuration;
            Apply(0f);
        }

        public void Apply(float elapsed)
        {
            spriteRenderer.color = elapsed < warningDuration
                ? WithAlphaRate(warningColor, WarningRate(elapsed))
                : WithAlphaRate(bodyColor, BodyRate(elapsed - warningDuration));
        }

        float WarningRate(float elapsed)
        {
            var wave = (1f + Mathf.Cos(elapsed / blinkInterval * 2f * Mathf.PI)) * 0.5f;
            return Mathf.Lerp(blinkMinRate, 1f, wave);
        }

        float BodyRate(float elapsed)
        {
            var fadeIn = fadeInDuration > 0f ? Mathf.Clamp01(elapsed / fadeInDuration) : 1f;
            var fadeOut = fadeOutDuration > 0f ? Mathf.Clamp01((bodyDuration - elapsed) / fadeOutDuration) : 1f;
            return Mathf.Min(fadeIn, fadeOut);
        }

        static Color WithAlphaRate(Color color, float rate)
        {
            color.a *= rate;
            return color;
        }
    }
}
