using System;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Runtime
{
    [Serializable]
    public sealed class PlayerScaleServiceDefinition : StageServiceDefinition
    {
        [SerializeField, Min(0.01f), Tooltip("自機の元の大きさに対する倍率。当たり判定や子の HP バーも一緒に変わる")]
        float scale = 1f;

        public override IStageService Create() => new PlayerScaleService(scale);
    }
}
