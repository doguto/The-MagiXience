using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Runtime
{
    // ステージの間だけ自機の大きさを変え、終了時に元へ戻す
    public sealed class PlayerScaleService : IStageService
    {
        readonly float scale;
        Transform target;
        Vector3 original;

        public PlayerScaleService(float scale) => this.scale = scale;

        public void Begin(StageContext stage)
        {
            var player = stage.World.Services.Player;
            if (!player) return;
            target = player.transform;
            original = target.localScale;
            target.localScale = new(original.x * scale, original.y * scale, original.z);
        }

        public void Tick(float dt) { }

        public void End()
        {
            if (target) target.localScale = original;
            target = null;
        }
    }
}
