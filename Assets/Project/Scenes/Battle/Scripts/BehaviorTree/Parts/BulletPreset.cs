using Project.Scenes.Battle.Scripts.Presenter.Entity;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    [CreateAssetMenu(fileName = "Bullet", menuName = "Battle/Bullet Preset")]
    public sealed class BulletPreset : ScriptableObject
    {
        [SerializeField] BulletEntityPresenter prefab;
        [SerializeField, Min(0)] int damage = 10;
        [SerializeField, Tooltip("0 = 無制限")] float range;
        [SerializeField, Min(0), Tooltip("フレーム。0 = 無制限")] int lifetime;
        [SerializeField, Tooltip("風など")] bool affectedByForce = true;

        public BulletEntityPresenter Prefab => prefab;
        public int Damage => damage;
        public float Range => range;
        public int Lifetime => lifetime;
        public bool AffectedByForce => affectedByForce;
    }
}
