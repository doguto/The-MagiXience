using UnityEngine;

namespace Project.Scenes.Battle.Scripts.View
{
    /// <summary>
    /// 円形ボムの見た目。予告中は爆発と同じ大きさの円を点滅させ、爆発では一定の幅の輪が中心から外側へ駆け抜ける。
    /// 輪の外側と内側の縁はマテリアル (Project/Sprite/RadialReveal) の _Reveal と _Hide で行う。
    /// 予告と爆発は別の SpriteRenderer で、画像をそれぞれ選べる。どちらも絵の半径が 1 になるよう Prefab で大きさを合わせる。
    /// 時間は SpriteBombPresenter が進める。
    /// </summary>
    public class SpriteBombView : MonoBehaviour
    {
        static readonly int RevealId = Shader.PropertyToID("_Reveal");
        static readonly int HideId = Shader.PropertyToID("_Hide");

        [Header("Warning")]
        [SerializeField] SpriteRenderer warningRenderer;
        [SerializeField] Color warningColor = new(1f, 0.3f, 0.3f, 0.45f);
        [SerializeField, Min(0.01f), Tooltip("点滅の周期 (秒)")] float blinkInterval = 0.3f;
        [SerializeField, Range(0f, 1f), Tooltip("点滅で暗いときの濃さの倍率")] float blinkMinRate = 0.35f;

        [Header("Body")]
        [SerializeField] SpriteRenderer bodyRenderer;
        [SerializeField] Color bodyColor = Color.white;
        [SerializeField, Range(0.05f, 1f), Tooltip("輪の幅 (半径に対する割合)")] float ringWidth = 0.4f;

        float warningDuration;
        float bodyDuration;
        MaterialPropertyBlock properties;

        public void Configure(float warningDuration, float bodyDuration)
        {
            this.warningDuration = warningDuration;
            this.bodyDuration = bodyDuration;
            Apply(0f);
        }

        public void Apply(float elapsed)
        {
            var bodyElapsed = elapsed - warningDuration;
            var isWarning = bodyElapsed < 0f;
            warningRenderer.enabled = isWarning;
            bodyRenderer.enabled = !isWarning;
            if (isWarning)
            {
                warningRenderer.color = WithAlphaRate(warningColor, WarningRate(elapsed));
                return;
            }

            bodyRenderer.color = bodyColor;
            SetRates(RevealRate(bodyElapsed), HideRate(bodyElapsed));
        }

        // 輪の外側の縁 (半径に対する割合)。当たり判定にも使う
        public float RevealRate(float bodyElapsed) => Mathf.Clamp01(RingFront(bodyElapsed));

        // 輪の内側の縁 (半径に対する割合)。ここより内側は消えている
        public float HideRate(float bodyElapsed) => Mathf.Clamp01(RingFront(bodyElapsed) - ringWidth);

        // 爆発の終わりに輪の内側の縁がちょうど外周へ届くよう、幅のぶんだけ外周の先まで進める
        float RingFront(float bodyElapsed) =>
            bodyDuration > 0f ? bodyElapsed / bodyDuration * (1f + ringWidth) : 1f + ringWidth;

        void SetRates(float reveal, float hide)
        {
            properties ??= new();
            bodyRenderer.GetPropertyBlock(properties);
            properties.SetFloat(RevealId, reveal);
            properties.SetFloat(HideId, hide);
            bodyRenderer.SetPropertyBlock(properties);
        }

        float WarningRate(float elapsed)
        {
            var wave = (1f + Mathf.Cos(elapsed / blinkInterval * 2f * Mathf.PI)) * 0.5f;
            return Mathf.Lerp(blinkMinRate, 1f, wave);
        }

        static Color WithAlphaRate(Color color, float rate)
        {
            color.a *= rate;
            return color;
        }
    }
}
