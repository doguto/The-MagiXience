using Project.Scenes.Battle.Scripts.Model;
using Project.Scenes.Battle.Scripts.Runtime;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Presenter.Entity
{
    /// <summary>SetBossPose ノードに合わせてボスの絵を通常時／攻撃時で切り替える。</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(BossEntityPresenter))]
    public class BossPoseController : MonoBehaviour, IBossPoseReceiver
    {
        [SerializeField] Sprite attackSprite;

        BossEntityPresenter boss;
        SpriteRenderer spriteRenderer;
        Sprite idleSprite;
        float remainingSeconds;

        void Awake()
        {
            boss = GetComponent<BossEntityPresenter>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            idleSprite = spriteRenderer.sprite;
        }

        public void SetPose(BossPose pose, float holdSeconds)
        {
            if (attackSprite == null || spriteRenderer == null) return;
            if (pose == BossPose.Attack)
            {
                spriteRenderer.sprite = attackSprite;
                remainingSeconds = holdSeconds;
                return;
            }
            RestoreIdle();
        }

        void Update()
        {
            if (remainingSeconds <= 0f || boss.Model == null || !boss.Model.IsAlive) return;
            remainingSeconds -= Time.deltaTime;
            if (remainingSeconds <= 0f) RestoreIdle();
        }

        // 自分が設定した attackSprite のときだけ戻す (他コンポーネントが差し替えた sprite は触らない)
        void RestoreIdle()
        {
            remainingSeconds = 0f;
            if (spriteRenderer.sprite == attackSprite) spriteRenderer.sprite = idleSprite;
        }
    }
}
