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
        [Tooltip("インラインより優先")] public MotionPreset motionPreset;
        [Tooltip("Motion Preset の代わりの Object パラメータ")] public string motionPresetParam;
        [SerializeReference, SubclassSelector] public List<MotionStep> motion = new();
        [Tooltip("0 = 無制限")] public float range;
        [Min(0), Tooltip("フレーム。0 = 無制限")] public int lifetime;
        [Tooltip("風など")] public bool affectedByForce = true;
        [Tooltip("空 = 移動だけ")] public BulletTreeAsset behavior;
        public List<TreeParameter> overrides = new();
        [Tooltip("合図の宛先グループ")] public string group;

        public IReadOnlyList<MotionStep> Motion => motionPreset != null ? motionPreset.Steps : motion;
        public override string ToString()
        {
            var basePrefab = preset != null ? preset.Prefab : prefab;
            var name = !string.IsNullOrEmpty(prefabParam) ? "$" + prefabParam : basePrefab ? basePrefab.name : "(弾未設定)";
            var motion = !string.IsNullOrEmpty(motionPresetParam) ? "$" + motionPresetParam : MotionStep.Describe(Motion);
            var text = string.IsNullOrEmpty(motion) ? name : $"{name} ({motion})";
            return behavior != null ? $"{text} [{behavior.name}]" : text;
        }

        // 定義は共有されるので、パラメータで差し替えるときは複製を返す
        public BulletConfig Resolve(TreeScope scope)
        {
            var resolvedPrefab = ResolvePrefab(scope);
            var resolvedMotion = ResolveMotionPreset(scope);
            if (preset == null && resolvedPrefab == prefab && resolvedMotion == motionPreset) return this;

            var copy = (BulletConfig)MemberwiseClone();
            if (preset != null)
            {
                copy.damage = preset.Damage;
                copy.range = preset.Range;
                copy.lifetime = preset.Lifetime;
                copy.affectedByForce = preset.AffectedByForce;
            }
            copy.prefab = resolvedPrefab;
            copy.motionPreset = resolvedMotion;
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

        MotionPreset ResolveMotionPreset(TreeScope scope)
        {
            if (string.IsNullOrEmpty(motionPresetParam) || scope == null || !scope.TryGet(motionPresetParam, out var p)) return motionPreset;
            return p.ObjectValue as MotionPreset ?? motionPreset;
        }
    }
}
