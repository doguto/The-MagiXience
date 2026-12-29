using Project.Scenes.Battle.Scripts.Model.Entity;
using Project.Scenes.Battle.Scripts.View;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Presenter.Entity
{
    /// <summary>
    /// 円形ボムの当たり判定と寿命。予告 → 爆発 → 消滅を 1 つのオブジェクトで進める。
    /// Prefab は半径 1 で作り、localScale で半径を決める。
    /// 当たり判定は見た目の輪に合わせて広げ、輪の内側の消えた範囲では当てない。
    /// 爆発中は触れている自機へ毎フレーム衝突を伝え、連続ヒットは自機の無敵時間が防ぐ。
    /// IEntityPresenter にすると、自機側の接触処理が消えた範囲を見ずにダメージを与えるので付けない。
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class SpriteBombPresenter : MonoBehaviour
    {
        [SerializeField] SpriteBombView view;
        [SerializeField] CircleCollider2D bombCollider;
        [SerializeField, Min(0)] int contactDamage = 15;

        EnemyEntityModel model;
        float warningDuration;
        float bodyDuration;
        float elapsed;
        float hiddenRadius;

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
            bombCollider.enabled = bodyElapsed > 0f && bodyElapsed < bodyDuration;
            // Prefab は半径 1 なので、広がった割合がそのまま半径になる
            if (bombCollider.enabled) bombCollider.radius = view.RevealRate(bodyElapsed);
            hiddenRadius = view.HideRate(bodyElapsed) * transform.localScale.x;
            if (bodyElapsed >= bodyDuration) Destroy(gameObject);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!bombCollider.enabled) return;
            if (Vector2.Distance(other.bounds.center, transform.position) < hiddenRadius) return;
            if (other.TryGetComponent<IEntityPresenter>(out var entity)) entity.GetModel().OnCollision(model);
        }

        void OnDestroy() => model?.Dispose();
    }
}
