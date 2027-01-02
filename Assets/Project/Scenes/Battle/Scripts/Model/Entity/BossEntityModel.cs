using System;
using System.Collections.Generic;
using UniRx;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Model.Entity
{
    public class BossEntityModel : EnemyEntityModel
    {
        readonly ReactiveProperty<IReadOnlyList<float>> hpBreaks = new(Array.Empty<float>());

        public BossEntityModel(int maxHp, int contactDamage) : base(maxHp, contactDamage) { }

        // HP ゲージの区切り (0〜1、大きい順)。ツリーの HpSections が設定する
        public IReadOnlyReactiveProperty<IReadOnlyList<float>> HpBreaks => hpBreaks;
        public void SetHpBreaks(IReadOnlyList<float> breaks) => hpBreaks.Value = breaks;

        public float DamageMultiplier { get; set; } = 1f;

        // これまでに受けたダメージの累積。回復しても減らない
        public int TotalDamage { get; private set; }

        // デバッグ起動で途中の HP から始めるときに使う
        public void SetHpPercent(float percent) => SetCurrentHp(Mathf.Max(1, Mathf.CeilToInt(MaxHp * Mathf.Clamp(percent, 0f, 100f) / 100f)));

        // HP を amount だけ回復する (MaxHp で頭打ち、撃破後は何もしない)
        public void Heal(int amount)
        {
            if (!IsAlive || amount <= 0) return;
            SetCurrentHp(CurrentHp.Value + amount);
        }

        // HP の残りや無敵に関係なく撃破する
        public void Defeat()
        {
            if (IsAlive) SetCurrentHp(0);
        }

        public override void TakeDamage(int damage)
        {
            if (damage < 0)
            {
                Debug.LogWarning($"Negative damage value: {damage}");
                return;
            }
            var scaled = Mathf.FloorToInt(damage * DamageMultiplier);
            if (IsAlive && !IsInvincible) TotalDamage += scaled;
            base.TakeDamage(scaled);
        }

        public override void Dispose()
        {
            hpBreaks.Dispose();
            base.Dispose();
        }
    }
}
