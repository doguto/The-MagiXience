using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Runtime
{
    // ボスの生成とボス戦の開始。生成は会話の途中、戦闘開始は会話の後になるので分けている
    public interface IBossHost
    {
        bool Spawn(GameObject prefab, Vector2 position, IReadOnlyList<MotionStep> entrance, EnemyTreeAsset tree);
        EnemyAgent StartBattle();
        // 撃破演出まで終わったら true
        bool IsDefeated { get; }
    }
}
