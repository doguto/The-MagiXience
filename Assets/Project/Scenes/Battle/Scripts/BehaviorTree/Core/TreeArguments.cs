using System;
using System.Collections.Generic;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.BehaviorTree
{
    // 渡す先のツリーが宣言するパラメータへ入れる値。入力欄はツリーのパラメータに合わせてエディタが揃える
    [Serializable]
    public sealed class TreeArguments
    {
        [SerializeField] List<TreeParameter> values = new();

        public List<TreeParameter> Values => values;
    }
}
