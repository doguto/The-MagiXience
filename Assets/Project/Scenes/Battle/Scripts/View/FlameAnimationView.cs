using UnityEngine;

namespace Project.Scenes.Battle.Scripts.View
{
    // 弾の位置は BulletSystem が毎フレーム決めるので、見た目だけの子に付けて揺らす
    public class FlameAnimationView : SpriteAnimationView
    {
        [SerializeField, Range(0f, 0.5f), Tooltip("コマの表示時間の個体差。並んだ炎のコマ送りが揃わないようにする")]
        float frameDurationJitter = 0.2f;
        [SerializeField, Min(1f), Tooltip("スプライト 1 枚の縦のドット数")] float dotsPerSprite = 32f;
        [SerializeField, Min(0f), Tooltip("ドット")] float sway = 1f;
        [SerializeField, Min(0.01f), Tooltip("1 秒あたりの揺らぎの細かさ")] float swaySpeed = 2f;
        [SerializeField, Min(0f), Tooltip("ドット")] float stretch = 2f;
        [SerializeField, Min(0.01f), Tooltip("1 秒あたりの揺らぎの細かさ")] float stretchSpeed = 3f;
        [SerializeField] bool randomFlip = true;

        float flickerElapsed;
        float swaySeed;
        float stretchSeed;

        protected override void OnEnable()
        {
            flickerElapsed = 0f;
            swaySeed = Random.Range(0f, 1000f);
            stretchSeed = Random.Range(0f, 1000f);
            if (randomFlip) SpriteRenderer.flipX = Random.value < 0.5f;
            base.OnEnable();
            ApplyFlicker();
        }

        protected override void Update()
        {
            base.Update();
            flickerElapsed += Time.deltaTime;
            ApplyFlicker();
        }

        protected override float ResolveFrameDuration(float baseDuration) =>
            baseDuration * Random.Range(1f - frameDurationJitter, 1f + frameDurationJitter);

        void ApplyFlicker()
        {
            var sprite = SpriteRenderer.sprite;
            if (sprite == null) return;

            var dot = sprite.bounds.size.y / dotsPerSprite;
            var swayDots = sway * Noise(swaySeed, swaySpeed);
            var scaleY = 1f + stretch * Noise(stretchSeed, stretchSpeed) / dotsPerSprite;
            // 根元を動かさずに縦へ伸び縮みさせる
            var bottom = sprite.bounds.min.y;
            transform.localScale = new Vector3(1f, scaleY, 1f);
            transform.localPosition = new Vector3(swayDots * dot, bottom - bottom * scaleY, 0f);
        }

        float Noise(float seed, float speed) => Mathf.PerlinNoise(seed, flickerElapsed * speed) * 2f - 1f;
    }
}
