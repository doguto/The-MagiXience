using System.Collections.Generic;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // ノードの「〜Param」欄 (パラメータ名) から Object パラメータの値を引く。名前が空なら固定値を使う
    public static class ParamObjects
    {
        public static T Resolve<T>(TreeScope scope, string param, T fallback) where T : UnityEngine.Object
        {
            if (string.IsNullOrEmpty(param)) return fallback;
            if (scope != null && scope.TryGet(param, out var p)) return p.ObjectValue as T;
            Debug.LogWarning($"[BehaviorTree] パラメータ '{param}' が見つかりません");
            return fallback;
        }

        public static IReadOnlyList<TreeParameter> Arguments(TreeScope scope, string param) =>
            !string.IsNullOrEmpty(param) && scope != null && scope.TryGet(param, out var p) ? p.Arguments : null;

        // 呼び出し側のスコープを引き継がないツリーへ渡すため、呼び出し側のパラメータを参照する値を先に埋める。
        // 差し替えがなければ元のリストを返す。TreePool はリストの同一性で使い回すツリーを決める
        public static List<TreeParameter> Detach(TreeScope scope, List<TreeParameter> overrides)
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
    }
}
