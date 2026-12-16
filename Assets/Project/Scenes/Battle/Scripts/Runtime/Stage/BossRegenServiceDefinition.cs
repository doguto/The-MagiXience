using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Runtime
{
    [Serializable]
    public sealed class BossRegenServiceDefinition : StageServiceDefinition
    {
        [SerializeField, Min(0f), Tooltip("ステージ開始時に毎秒回復する HP。0 なら BT の WithBossRegen で有効にするまで回復しない")]
        float initialHpPerSecond;
        [SerializeField, Tooltip("今いる HP 区間の上端 (HpSections の区切り) より上には回復しない")]
        bool capAtHpBreak = true;

        public override IStageService Create() => new BossRegenService(initialHpPerSecond, capAtHpBreak);
    }
}
