using System.Collections.Generic;
using Project.Scenes.Battle.Scripts.BehaviorTree;
using Project.Scenes.Battle.Scripts.Presenter.Entity;
using Project.Scenes.Battle.Scripts.Runtime.Motion;
using UnityEngine;

namespace Project.Scenes.Battle.Scripts.Runtime
{
    public struct BulletSpawn
    {
        public BulletEntityPresenter Prefab;
        public int Damage;
        public Vector3 Position;
        public Vector2 Direction;
        // Prefab 本来の回転に対するオフセット
        public Quaternion Rotation;
        // Prefab 本来の大きさに対する倍率。0 以下で等倍
        public float Scale;
        // 飛距離の上限 (発射方向への進捗)。0 以下で無制限
        public float Range;
        // 消えるまでのフレーム数。0 以下で無制限
        public int LifetimeFrames;
        // 出現してから動き出すまでのフレーム数
        public int StartDelayFrames;
        // 弾を動かすツリー。移動をコードで計算する弾は、代わりに Motion だけを渡す
        public BulletTreeAsset Tree;
        public IReadOnlyList<TreeParameter> Overrides;
        // ツリーを使い回さない
        public bool DiscardTree;
        public IReadOnlyList<MotionStep> Motion;
        // 撃った敵・弾 (合図の宛先「自分が出したもの」の判定に使う)
        public IAgent Owner;
        public string Group;
        public float AttackTime;
        public bool AffectedByForce;
        // 画面外に出ても消さない (寿命があるときだけ有効)
        public bool KeepOffScreen;
        // 自機のチャージ弾。敵の「チャージ攻撃のみ有効」の判定に使う
        public bool IsPlayerChargeBullet;
    }
}
