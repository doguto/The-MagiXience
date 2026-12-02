using UnityEngine;

namespace Project.Scenes.Battle.Scripts.View
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteAnimationView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField, Tooltip("再生順のスプライト。最後まで再生したら Loop Start に戻る")]
        Sprite[] sprites;
        [SerializeField, Min(0.01f), Tooltip("1枚あたりの表示時間(秒)")]
        float frameDuration = 0.1f;
        [SerializeField, Min(0), Tooltip("繰り返しの先頭。これより前は最初の1回だけ再生する")]
        int loopStart;

        float elapsed;

        void Reset()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        // プールから再利用されたときも先頭から再生する
        void OnEnable()
        {
            elapsed = 0f;
            ApplyFrame();
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            ApplyFrame();
        }

        void ApplyFrame()
        {
            if (sprites == null || sprites.Length == 0) return;

            var introDuration = frameDuration * Mathf.Min(loopStart, sprites.Length - 1);
            var total = frameDuration * sprites.Length;
            if (elapsed >= total) elapsed = introDuration + Mathf.Repeat(elapsed - introDuration, total - introDuration);
            var index = Mathf.Min((int)(elapsed / frameDuration), sprites.Length - 1);
            spriteRenderer.sprite = sprites[index];
        }
    }
}
