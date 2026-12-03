using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.Runtime;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 1 ステージ分の定義。StageData のアドレスから読み込む。
    // Tree の一番上は Stage ノードにし、道中・会話・ボス戦をその下の Section として並べる。
    [CreateAssetMenu(fileName = "BattleStage", menuName = "Battle/Battle Stage")]
    public class BattleStageAsset : ScriptableObject
    {
        [SerializeReference, SubclassSelector, Tooltip("ステージ固有の機能 (風など)")]
        List<StageServiceDefinition> services = new();

        [SerializeField, Tooltip("完了でクリア")] StageTreeAsset tree;

        public IReadOnlyList<StageServiceDefinition> Services => services;
        public StageTreeAsset Tree => tree;
    }
}
