---
name: msw-battle-stage-builder
description: Magic-science-world（Unity製2Dシューティング）のBattle Sceneで、ステージ（道中・会話・ボス戦）や敵・ボスの攻撃/移動を BehaviorTree で実装・修正するためのスキル。BattleStageAsset・BehaviorTree（Stage / Enemy / Bullet / Common）・MotionPreset の作成、BT ノードの追加・拡張、ステージ固有サービス（風など）の宣言、StageData/Addressables への登録、再生確認までをガイドする。「新ステージ」「道中を追加」「ボス戦を作りたい」「弾幕を追加」「敵の攻撃パターンを作りたい」「BT/ツリーを組みたい」「ノードを追加したい」「移動を作りたい」のような依頼では、必ずこのスキルを参照すること。
---

# Battle Stage Builder（BehaviorTree 版）

本体は Claude Code 向けのスキルと共通。次の順に読んでから作業する。

1. `.claude/skills/msw-battle-stage-builder/SKILL.md`（手順と大原則）
2. 作業に応じて `.claude/skills/msw-battle-stage-builder/references/` の各ファイル
    - `authoring.md`: アセットの作り方・Unity MCP での編集・動作確認
    - `patterns.md`: 組み方の定石と、やってはいけない書き方
    - `stage-registration.md`: ステージ登録・BGM・会話の接続

## ドキュメント

- 開発方針（汎用ノードと専用ノードの分け方、ツリーの組み方、移動）: `Document/Battle/BehaviorTree.md`。ノードを追加・拡張する前と、移動を組む前に必ず読む
- 汎用ノード: `Document/Battle/BehaviorTree-Nodes.md`
- データ配置: `Document/Battle/DataStore.md`
- バトル固有のノード・部品・MotionStep: `Assets/Project/Scenes/Battle/Scripts/BehaviorTree/` と `Scripts/Runtime/Motion/` のソース（Tooltip、`Summary`）
