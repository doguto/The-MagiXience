using Project.Scenes.Battle.Scripts.Model.Entity;
using Project.Scenes.Battle.Scripts.View;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Presenter.Entity
{
    /// <summary>
    /// 円形ボムの当たり判定と寿命。予告 → 爆発 → 消滅を 1 つのオブジェクトで進める。
    /// Prefab は半径 1 で作り、localScale で半径を決める。
    /// 爆発中は触れている自機へ毎フレーム衝突を伝え、連続ヒットは自機の無敵時間が防ぐ。
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class SpriteBombPresenter : MonoBehaviour, IEntityPresenter
    {
        [SerializeField] SpriteBombView view;
        [SerializeField] CircleCollider2D bombCollider;
        [SerializeField, Min(0)] int contactDamage = 15;
        [SerializeField, Min(0f), Tooltip("爆発から当たり判定が出るまで (秒)")] float hitDelay = 0.08f;
        [SerializeField, Min(0f), Tooltip("消える何秒前に当たり判定を切るか")] float hitEndMargin = 0.15f;

        EnemyEntityModel model;
        float warningDuration;
        float bodyDuration;
        float elapsed;

        void Awake()
        {
            // 撃破されないので HP は使わない
            model = new EnemyEntityModel(1, contactDamage);
            bombCollider.enabled = false;
        }

        public void Configure(float radius, float warningDuration, float bodyDuration)
        {
            this.warningDuration = warningDuration;
            this.bodyDuration = bodyDuration;
            transform.localScale = new Vector3(radius, radius, 1f);
            view.Configure(warningDuration, bodyDuration);
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            view.Apply(elapsed);

            var bodyElapsed = elapsed - warningDuration;
            bombCollider.enabled = bodyElapsed >= hitDelay && bodyElapsed < bodyDuration - hitEndMargin;
            if (bodyElapsed >= bodyDuration) Destroy(gameObject);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!bombCollider.enabled) return;
            if (other.TryGetComponent<IEntityPresenter>(out var entity)) entity.GetModel().OnCollision(model);
        }

        public EntityBase GetModel() => model;

        void OnDestroy() => model?.Dispose();
    }
}
