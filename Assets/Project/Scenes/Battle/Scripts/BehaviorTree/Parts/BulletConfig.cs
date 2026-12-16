using System;
using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.Presenter.Entity;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using Project.Scripts.Extensions;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // ---------- 弾の設定 ----------

    // 撃つ側が弾に渡す設定一式。弾の Prefab は見た目と当たり判定だけを持ち、動きと振る舞いはここから渡す
    [Serializable]
    public sealed class BulletConfig
    {
        [Tooltip("Prefab・ダメージ・飛距離・寿命・外力を代わりに使う")] public BulletPreset preset;
        public BulletEntityPresenter prefab;
        [Tooltip("Prefab の代わりの Object パラメータ")] public string prefabParam;
        [Min(0)] public int damage = 10;
        public BtMotion motion;
        [Tooltip("0 = 無制限")] public float range;
        [Min(0), Tooltip("フレーム。0 = 無制限")] public int lifetime;
        [Tooltip("風など")] public bool affectedByForce = true;
        [Tooltip("画面外に出ても消さず、寿命で消す。画面に戻ってくる弾用。寿命 0 のときは無効")] public bool keepOffScreen;
        [Tooltip("空 = 移動だけ")] public BulletTreeAsset behavior;
        public List<TreeParameter> overrides = new();
        [Tooltip("合図の宛先グループ")] public string group;

        [NonSerialized] IReadOnlyList<MotionStep> resolvedMotion;

        public IReadOnlyList<MotionStep> Motion => resolvedMotion ?? motion.value?.Steps ?? Array.Empty<MotionStep>();
        public override string ToString()
        {
            var basePrefab = preset != null ? preset.Prefab : prefab;
            var name = !string.IsNullOrEmpty(prefabParam) ? "$" + prefabParam : basePrefab ? basePrefab.name : "(弾未設定)";
            var motionText = !string.IsNullOrEmpty(motion.param) ? "$" + motion.param : MotionStep.Describe(Motion);
            var text = string.IsNullOrEmpty(motionText) ? name : $"{name} ({motionText})";
            return behavior != null ? $"{text} [{behavior.name}]" : text;
        }

        // 定義は共有されるので、パラメータで差し替えるときは複製を返す
        public BulletConfig Resolve(TreeScope scope)
        {
            var resolvedPrefab = ResolvePrefab(scope);
            var boundMotion = motion.Resolve(scope);
            var bindsMotion = !ReferenceEquals(boundMotion, motion.value?.Steps);
            if (preset == null && resolvedPrefab == prefab && !bindsMotion) return this;

            var copy = (BulletConfig)MemberwiseClone();
            if (preset != null)
            {
                copy.damage = preset.Damage;
                copy.range = preset.Range;
                copy.lifetime = preset.Lifetime;
                copy.affectedByForce = preset.AffectedByForce;
            }
            copy.prefab = resolvedPrefab;
            if (bindsMotion) copy.resolvedMotion = boundMotion;
            return copy;
        }

        BulletEntityPresenter ResolvePrefab(TreeScope scope)
        {
            var fallback = preset != null ? preset.Prefab : prefab;
            if (string.IsNullOrEmpty(prefabParam) || scope == null || !scope.TryGet(prefabParam, out var p)) return fallback;
            return p.ObjectValue as BulletEntityPresenter
                ?? (p.ObjectValue is GameObject go ? go.GetComponent<BulletEntityPresenter>() : null)
                ?? fallback;
        }
    }
}
