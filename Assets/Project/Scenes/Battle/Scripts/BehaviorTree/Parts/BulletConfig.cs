using System;
using System.Collections.Generic;
using System.Linq;
using Project.Scenes.Battle.Scripts.Presenter.Entity;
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
        [Tooltip("0 = 無制限")] public float range;
        [Min(0), Tooltip("フレーム。0 = 無制限")] public int lifetime;
        [Tooltip("風など")] public bool affectedByForce = true;
        [Tooltip("画面外に出ても消さず、寿命で消す。画面に戻ってくる弾用。寿命 0 のときは無効")] public bool keepOffScreen;
        public BulletTreeAsset tree;
        public List<TreeParameter> overrides = new();
        [Tooltip("合図の宛先グループ")] public string group;

        public override string ToString()
        {
            var basePrefab = preset != null ? preset.Prefab : prefab;
            var name = !string.IsNullOrEmpty(prefabParam) ? "$" + prefabParam : basePrefab ? basePrefab.name : "(弾未設定)";
            var motions = string.Join(", ", overrides.Where(o => o.Kind == TreeParameterKind.Motion)
                .Select(o => !string.IsNullOrEmpty(o.BindToParent) ? "$" + o.BindToParent : o.MotionValue.Summary));
            var text = motions.Length == 0 ? name : $"{name} ({motions})";
            return tree != null ? $"{text} [{tree.name}]" : text;
        }

        // 定義は共有されるので、パラメータで差し替えるときは複製を返す
        public BulletConfig Resolve(TreeScope scope)
        {
            var resolvedPrefab = ResolvePrefab(scope);
            var arguments = DetachArguments(scope);
            if (preset == null && resolvedPrefab == prefab && arguments == overrides) return this;

            var copy = (BulletConfig)MemberwiseClone();
            if (preset != null)
            {
                copy.damage = preset.Damage;
                copy.range = preset.Range;
                copy.lifetime = preset.Lifetime;
                copy.affectedByForce = preset.AffectedByForce;
            }
            copy.prefab = resolvedPrefab;
            copy.overrides = arguments;
            return copy;
        }

        // 1 発ごとに引数が変わりうる弾。引数の組ごとに使い回す TreePool に戻すと溜まり続けるので、ツリーを使い捨てる
        internal bool HasOneShotArguments { get; private set; }

        // 実行中に書き込まれた値に結び付いた引数があれば、撃つ瞬間の値で作り直す。なければ resolved をそのまま使う
        public BulletConfig ResolveForShot(TreeScope scope, BulletConfig resolved)
        {
            if (!BindsVariable(scope)) return resolved;
            var shot = Resolve(scope);
            shot.HasOneShotArguments = true;
            return shot;
        }

        bool BindsVariable(TreeScope scope)
        {
            if (scope == null) return false;
            foreach (var o in overrides)
            {
                if (!string.IsNullOrEmpty(o.BindToParent) && scope.HasVariable(o.BindToParent)) return true;
            }
            return false;
        }

        // 差し替えがなければ元のリストを返す。TreePool はリストの同一性で使い回すツリーを決める
        List<TreeParameter> DetachArguments(TreeScope scope)
        {
            List<TreeParameter> detached = null;
            for (var i = 0; i < overrides.Count; i++)
            {
                var argument = overrides[i].Detach(scope);
                if (detached == null && argument == overrides[i]) continue;
                detached ??= new List<TreeParameter>(overrides);
                detached[i] = argument;
            }
            return detached ?? overrides;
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
