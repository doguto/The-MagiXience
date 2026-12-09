using Project.Scenes.Battle.Scripts.Model.Entity;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Runtime
{
    // ボスの HP を毎秒一定量ずつ回復する。回復量が 0 の間は何もしない (BT の WithBossRegen が切り替える)
    public sealed class BossRegenService : IStageService
    {
        readonly float initialHpPerSecond;
        StageContext stage;
        float pending;

        public BossRegenService(float initialHpPerSecond, bool capAtHpBreak)
        {
            this.initialHpPerSecond = initialHpPerSecond;
            CapAtHpBreak = capAtHpBreak;
        }

        // 毎秒回復する HP
        public float HpPerSecond { get; private set; }

        // true なら今いる HP 区間の上端 (HpSections の区切り) より上には回復しない
        public bool CapAtHpBreak { get; }

        public void Begin(StageContext context)
        {
            stage = context;
            SetHpPerSecond(initialHpPerSecond);
        }

        public void SetHpPerSecond(float value)
        {
            HpPerSecond = Mathf.Max(0f, value);
            pending = 0f;
        }

        public void Tick(float dt)
        {
            if (stage == null || HpPerSecond <= 0f || dt <= 0f) return;
            var boss = stage.World.Services.Boss;
            var model = boss != null ? boss.BossModel : null;
            if (model == null || !model.IsAlive) return;

            // HP は int なので、1 未満の回復量は溜めておき整数分だけ反映する
            pending += HpPerSecond * dt;
            var amount = Mathf.FloorToInt(pending);
            if (amount <= 0) return;
            pending -= amount;

            var ceiling = CapAtHpBreak ? SectionCeiling(model) : model.MaxHp;
            var room = ceiling - model.CurrentHp.Value;
            if (room <= 0) return;
            model.Heal(Mathf.Min(amount, room));
        }

        public void End()
        {
            stage = null;
            pending = 0f;
        }

        // 今の HP が属する区間の上端。HpSections と同じく「HP <= CeilToInt(MaxHp * r)」で区切りを越えたと判定する
        static int SectionCeiling(BossEntityModel model)
        {
            var hp = model.CurrentHp.Value;
            var ceiling = model.MaxHp;
            foreach (var r in model.HpBreaks.Value)
            {
                var threshold = Mathf.CeilToInt(model.MaxHp * r);
                if (hp <= threshold && threshold < ceiling) ceiling = threshold;
            }
            return ceiling;
        }
    }
}
