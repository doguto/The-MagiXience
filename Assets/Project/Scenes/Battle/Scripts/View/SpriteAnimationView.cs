using UnityEngine;

namespace Project.Scenes.Battle.Scripts.View
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteAnimationView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField, Tooltip("再生順のスプライト。最後まで再生したら先頭に戻る")]
        Sprite[] sprites;
        [SerializeField, Min(0.01f), Tooltip("1枚あたりの表示時間(秒)")]
        float frameDuration = 0.1f;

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

            elapsed = Mathf.Repeat(elapsed, frameDuration * sprites.Length);
            var index = Mathf.Min((int)(elapsed / frameDuration), sprites.Length - 1);
            spriteRenderer.sprite = sprites[index];
        }
    }
}
