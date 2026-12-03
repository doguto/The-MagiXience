using System;
using System.Collections.Generic;
using System.Linq;
using Project.Scenes.Battle.Scripts.Model.Entity;
using UniRx;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    public enum HpSectionSwitch
    {
        [Tooltip("すぐ進む")] Immediate,
        [Tooltip("次の Phase 開始で進む")] NextPhase,
    }

    // 子が 1 つなら段階が進んでも同じ子を続け、段階は indexParam で子に伝える。子が複数なら段階ごとに子を切り替える
    [Serializable, NodeInfo("HP の区切りで子を切り替え")]
    public sealed class HpSections : CompositeNode
    {
        [SerializeField] HpTarget target = HpTarget.Self;
        [SerializeField, Tooltip("HP %。大きい順")] List<float> breaks = new() { 50f };
        [SerializeField] HpSectionSwitch switchAt = HpSectionSwitch.Immediate;
        [SerializeField, ShowWhen(nameof(switchAt), HpSectionSwitch.NextPhase), Tooltip("区切り後、次の段階までの被ダメージ倍率")]
        float pendingDamageScale = 1f;
        [SerializeField, Tooltip("段階 (0 始まり) を書き込む")] string indexParam;

        [NonSerialized] float[] ratios;
        [NonSerialized] EnemyEntityModel model;
        [NonSerialized] int stage;
        [NonSerialized] int running;
        [NonSerialized] bool holding;
        [NonSerialized] IDisposable phaseSubscription;

        public override string Summary =>
            "HP " + string.Join(" / ", breaks.Select(b => $"{b:0.#}%"))
            + (switchAt == HpSectionSwitch.NextPhase
                ? "  次の Phase から" + (Mathf.Approximately(pendingDamageScale, 1f) ? "" : $" (待機中の被ダメ ×{pendingDamageScale:0.##})")
                : "")
            + (string.IsNullOrEmpty(indexParam) ? "" : " → $" + indexParam);

        protected override void OnSetup(TreeScope scope) =>
            ratios = breaks.Select(b => Mathf.Clamp01(b / 100f)).OrderByDescending(r => r).ToArray();

        protected override void OnEnter(BattleContext ctx)
        {
            model = HpTargets.Resolve(ctx, target);
            (model as BossEntityModel)?.SetHpBreaks(ratios);
            LowerHpToChild(JumpTarget(ctx));
            SetStage(Reached());
            running = ChildIndex();
            holding = false;
            if (switchAt == HpSectionSwitch.NextPhase)
            {
                phaseSubscription = ctx.Services.OnPhaseStarted.Subscribe(_ => OnPhaseStarted());
            }
        }

        protected override NodeStatus OnTick(BattleContext ctx)
        {
            if (Children.Count == 0) return NodeStatus.Success;

            var reached = Reached();
            if (reached > stage)
            {
                if (switchAt == HpSectionSwitch.Immediate) SetStage(reached);
                else SetDamageScale(pendingDamageScale);
            }

            var want = ChildIndex();
            if (want != running)
            {
                Children[running].Abort(ctx);
                running = want;
                holding = false;
            }
            if (holding) return NodeStatus.Running;

            var status = Children[running].Tick(ctx);
            if (status != NodeStatus.Success) return status;
            if (running >= Children.Count - 1) return NodeStatus.Success;
            holding = true;
            return NodeStatus.Running;
        }

        protected override void OnAbort(BattleContext ctx)
        {
            if (Children.Count > 0) Children[running].Abort(ctx);
        }

        protected override void OnExit(BattleContext ctx)
        {
            phaseSubscription?.Dispose();
            phaseSubscription = null;
            SetDamageScale(1f);
        }

        // 子の Phase の開始 (= 子の Tick の途中) に呼ばれるため、子の切り替えは次の Tick で行う
        void OnPhaseStarted()
        {
            var reached = Reached();
            if (reached <= stage) return;
            SetStage(reached);
            SetDamageScale(1f);
        }

        int Reached()
        {
            if (model == null) return 0;
            var count = 0;
            foreach (var r in ratios)
            {
                if (model.CurrentHp.Value <= Mathf.CeilToInt(model.MaxHp * r)) count++;
            }
            return count;
        }

        // デバッグ起動で child 番目の子から始めるとき、その段階に入る区切りまで HP を下げる。既に下回っていればそのまま
        void LowerHpToChild(int child)
        {
            if (child <= 0 || model is not BossEntityModel boss || ratios.Length == 0) return;
            var ratio = ratios[Mathf.Min(child, ratios.Length) - 1];
            if (boss.CurrentHp.Value > Mathf.CeilToInt(boss.MaxHp * ratio)) boss.SetHpPercent(ratio * 100f);
        }

        int ChildIndex() =>Mathf.Clamp(stage, 0, Mathf.Max(0, Children.Count - 1));

        void SetStage(int value)
        {
            stage = value;
            Scope?.Set(indexParam, value);
        }

        void SetDamageScale(float scale)
        {
            if (model is BossEntityModel boss) boss.DamageMultiplier = scale;
        }
    }
}
