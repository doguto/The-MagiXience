using UnityEngine;
using Project.Scenes.Battle.Scripts.Presenter.Entity;
using Project.Scenes.Battle.Scripts.Runtime;
using Project.Scenes.Battle.Scripts.View;

namespace Project.Scenes.Battle.Scripts.Presenter
{
    // 弾・警告線・ビーム、または敵を一括で消す。
    // ビームの予告線・本体とボムは敵として数えないため EnemyEntityPresenter を持たず、ここで個別に破壊する
    public class BulletClearReceiver : MonoBehaviour
    {
        BulletSystem bullets;

        // 弾は消えた理由を「一括消去」にするため BulletSystem を通して消す。BattleFlow がバトル開始時に渡す
        public void BindBulletSystem(BulletSystem system) => bullets = system;

        public void ClearAllBullets()
        {
            bullets?.Clear();
            ClearAllBeams();
        }

        public void ClearAllBeams()
        {
            var warningLines = FindObjectsByType<WarningLineView>(FindObjectsSortMode.None);
            foreach (var warningLine in warningLines)
            {
                Destroy(warningLine.gameObject);
            }

            var beams = FindObjectsByType<SpriteBeamPresenter>(FindObjectsSortMode.None);
            foreach (var beam in beams)
            {
                Destroy(beam.gameObject);
            }

            var bombs = FindObjectsByType<SpriteBombPresenter>(FindObjectsSortMode.None);
            foreach (var bomb in bombs)
            {
                Destroy(bomb.gameObject);
            }

            Debug.Log($"[BulletClearReceiver] Cleared {warningLines.Length} warning lines, {beams.Length} beams and {bombs.Length} bombs.", this);
        }

        public void ClearAllEnemies()
        {
            var enemies = FindObjectsByType<EnemyEntityPresenter>(FindObjectsSortMode.None);
            foreach (var enemy in enemies)
            {
                Runtime.EnemyDespawn.Despawn(enemy.gameObject);
            }

            // 物理ボール (1 面ボスの ChorusBall など) は Spawn で出す敵だが EnemyEntityPresenter を持たないので個別に消す
            var balls = FindObjectsByType<PhysicsBallPresenter>(FindObjectsSortMode.None);
            foreach (var ball in balls)
            {
                Runtime.EnemyDespawn.Despawn(ball.gameObject);
            }

            Debug.Log($"[BulletClearReceiver] Cleared {enemies.Length} enemies and {balls.Length} physics balls.", this);
        }
    }
}
