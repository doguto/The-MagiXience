---
name: msw-battle-stage-builder
description: Magic-science-world（Unity製2Dシューティング）のBattle Sceneで、ステージ（道中・会話・ボス戦）や敵・ボスの攻撃/移動を BehaviorTree で実装・修正するためのスキル。BattleStageAsset・BehaviorTree（Stage / Enemy / Bullet / Common）・MotionPreset の作成、ステージ固有サービス（風など）の宣言、StageData/Addressables への登録、BGM・会話の接続、再生確認までをガイドする。ユーザーが「新ステージ」「ステージ3を実装」「道中を追加」「ボス戦を作りたい」「弾幕を追加」「敵の攻撃パターンを作りたい」「中ボスを作る」「発狂(Strong)フェーズを追加」「BT/ツリーを組みたい」「ビームを撃たせたい」のように言った場合、たとえ「ステージ」という単語を使っていなくても必ずこのスキルを参照すること。Battle Scene 関連のアセット作業だと判断したら真っ先にこのスキルを読むこと。
---

# Battle Stage Builder（BehaviorTree 版）

Battle Scene のステージ進行・敵/ボス/弾の行動は BehaviorTree（以下 BT）で記述する。
敵の移動と攻撃はすべて BT で書く。

設計の詳細はリポジトリのドキュメント、各ノードの設定項目はソースを正とする。

- 開発方針（汎用ノードと専用ノードの分け方、ツリーの組み方、移動）: `Document/Battle/BehaviorTree.md`。ノードを追加・拡張する前と、移動を組む前に必ず読む
- 汎用ノード（Sequence / Repeat / Until / SubTree / 条件など）: `Document/Battle/BehaviorTree-Nodes.md`
- バトル固有のノード・部品・MotionStep: `Assets/Project/Scenes/Battle/Scripts/BehaviorTree/` と `Scripts/Runtime/Motion/` のソース（フィールドの Tooltip、`Summary`）
- データ配置: `Document/Battle/DataStore.md`

## 大原則

1. **Unity 形式のファイル（`.asset` / `.prefab` / `.unity` / `.meta`）をテキストとして直接書き換えない。** 作成・変更は Unity Editor 上で行う（ユーザーへの手順案内、または Unity MCP の `execute_code` で Editor API を使う）。詳細は [authoring.md](references/authoring.md)。
2. **新しい C# ファイルを作る前に必ずユーザーの許可を取る**（`AGENTS.md`）。既存ノードの組み合わせで書けるならコードを足さない。足すときは `Document/Battle/BehaviorTree.md` の開発方針に従い、汎用ノードに特殊用のパラメータを足さず専用ノードに隔離する。
3. ユーザーが「〜したい」と操作方法を聞いている場合は、実装せずに BT エディタでの手順を案内する。
4. **機械的に展開しない。** 同じ攻撃を Delay で並べる、向きだけ違うアセットを量産する、といった書き方はしない。繰り返しは `Repeat`、本数と角度は `ShotPattern`、共通の攻撃は `SubTree` で表す。[patterns.md](references/patterns.md) の「やってはいけない書き方」を必ず確認する。
5. **ステージ固有の機能は自機や Presenter に直接実装しない。** `StageServiceDefinition` / `IStageService` としてカプセル化し、使うステージの `BattleStageAsset.Services` にだけ宣言する。サービス側から自機・弾へ働きかけ、自機は汎用の受け口（`IMoveModifier` など）だけを持つ。
6. ユーザーが Inspector で調整した値を、想定値で上書きしない。

## 仕組みの要点

```
StageData.asset (stageNumber ごとに stageAddress)
  └─ BattleStageAsset (Stage{N}_BT)          … 1 ステージ = 1 アセット
       ├─ Services: [WindService など]       … このステージでだけ有効な機能
       └─ Tree: Stage{N}_Tree                … ステージツリー。Success で完了するとステージクリア
            Stage
              ├─ Section "Way"  [Way]  : Sequence[ PlayBgm(BattleWay), Wave..., Wait 120 ]
              └─ Section "Boss" [Boss] : Sequence[ PlayScenario(ボス前の会話, skipOnResume=ON)
                                                     ├─ OnCommand "SpawnBoss"   → SpawnBoss(Prefab / 出現位置 / 登場移動 / Stage{N}Boss_Tree)
                                                     └─ OnCommand "PlayBossBgm" → PlayBgm(BattleBoss)
                                                  , StartBossPhase, Wait 120
                                                  , PlayScenario(撃破後の会話, skipOnResume=OFF, restorePlayerControl=OFF) ]

Commons/BT/Enemy  … 全ステージ共通の雑魚ツリー (EnemyTreeAsset。パラメータは position / motion / attack)
  Sequence[ Place($position), Parallel(All)[ Move($motion), SubTree($attack) ] ]   position はワールド座標
Commons/BT/BombEnemy … 撃破時に何かする雑魚。Sequence[ SetDespawnBehavior($death), SubTree(Enemy) ] (パラメータに death が増える)
Commons/BT/EnemyFromOwner … Enemy と同じだが position は出した敵からの相対 (ボス・中ボスが出す雑魚)
  … Spawn は Prefab と Tree だけを持ち、Tree のパラメータがそのまま入力欄になる (値を DI する)

BehaviorTreeAsset (抽象。実体は種類ごとに作る)
  ├─ StageTreeAsset  … Create > Battle > Behavior Tree > Stage   (BattleStageAsset.tree)
  ├─ EnemyTreeAsset  … Create > Battle > Behavior Tree > Enemy   (Spawn.tree / SpawnBoss.tree)
  ├─ BulletTreeAsset … Create > Battle > Behavior Tree > Bullet  (BulletConfig.tree)
  └─ CommonTreeAsset … Create > Battle > Behavior Tree > Common  (Attack/ の攻撃、撃破時のツリーなど SubTree で使い回すもの)
  中身: Root: Node / Parameters: $名前 で参照できる値 (SubTree・BulletConfig から上書き可。Spawn では Tree のパラメータが入力欄になる)
```

- **時間**: BT のノードは **フレーム（60fps 固定）**。移動（`MotionStep`）の時間は **秒**。
- **進行**: 道中・会話・ボス戦の順序はすべてステージツリーに書く。Section はリトライ地点。会話中のコマンド（`SpawnBoss` など）は PlayScenario ノードの子の OnCommand で処理する。
- **ツリーの種類**: 種類ごとに置けるノードと SubTree で参照できるツリーが決まる。SubTree は Common か同じ種類だけ（Common からは Common だけ）。`SetInvincible` / `BossWindCue` は Enemy のツリーにだけ置ける。**攻撃ツリー（`Attack/`）は必ず Common で作る。**
- **敵**: `Wave` の entries（または `Spawn` ノード）で Prefab と Tree を指定して出す。Spawn の欄は Prefab と Tree だけで、Tree が宣言するパラメータがその下に入力欄として並ぶ。雑魚の Tree は共通ツリー `Commons/BT/Enemy` にし、`position`（出した敵からの相対。ステージから出すならワールド座標）、`motion`（Preset を選ぶか、カスタムでその場で組む）、`attack`（`Attack/` の攻撃ツリー）を入れる。撃破時に何かする敵は Tree を `Commons/BT/BombEnemy` にして `death` も入れる。motion / attack などはドロップダウンから Preset・アセットの名前で選ぶ（Object 型の Parameter は宣言に型を持ち、その型のアセットだけが候補に出る）。位置・向き・グループはツリー側のノード（`Place` / `JoinGroup`）で決めるので、Spawn に欄を足さない。攻撃中に移動を変えるなど、この形に収まらない特殊な敵だけ `Enemy/` に専用ツリーを作る。雑魚 Prefab は `EnemyPool` で使い回される（使い回せない Prefab には `NoEnemyPool` を付ける）。
- **弾**: `BulletSystem` が弾 1 発ごとにツリーを実行する（自機の弾も同じ）。普通は BT から `NWayShot` などの弾を撃つノード（撃ち方ごとに別ノード）や `BulletBeam` で撃つだけで、弾の `tree` は共通ツリー `Commons/BT/Bullet`（`Move($motion)` だけ）にし、その下に出る `motion` に移動を入れる。途中で動きを変える弾だけ専用の `BulletTreeAsset` を作って `BulletConfig.tree` に指定する。`tree` が空の弾は出ない（移動を自分で計算する `ConvergingRowShot` を除く）。弾の寿命は `BulletConfig.lifetime`（フレーム、0 で無制限）。
- **消えるとき**: 敵・弾が消えたときの行動は `SetDespawnBehavior`（実行する条件 `triggers` の既定は撃破 `Defeated`。一括消去 `Cleared` は普通は含めない）。消えるときのツリーは 1 フレームだけ実行されるので、発射や Spawn など即時に終わるものだけを書く。
- **合図**: ツリー間の連絡は `SendSignal`（宛先 Spawned / Group / All）と `Signaled` 条件（`Until` / `If` で受ける）。次のフレームの頭に届き、そのフレームに判定しないと取りこぼす。会話のコマンド（OnCommand）とは別物。
- **割り込み・フェーズ**: `Until(条件)` で表す。BGM 同期は `BgmSamples`、HP の区切りは `HpSections`、発狂は `HpSections`（`NextPhase`）+ `If($stage ≧ 1)`。
- **再利用**: 攻撃は `Attack/` の別ツリーにして参照する（コピーしない）。雑魚は `Enemy` の `attack` パラメータ、ボスは `SubTree` で参照する。どちらからも参照できるよう、攻撃ツリーは `CommonTreeAsset` にする。

## ワークフロー

1. **要件確認**: ステージ番号、道中 / ボス、敵構成・弾幕、BGM の区切り、会話（ボス前・撃破後）、既存アセットとの関係（`StageData.asset` のエントリ）を確認する。
2. **参照実装を読む**: `Assets/Project/DataStore/Stage{1-4}/BT/` の近いツリーを BT エディタ（`Window/Battle/Behavior Tree Editor`、またはアセットをダブルクリック）で開き、構成と粒度を掴む。YAML を読む場合は読み取りのみ。
3. **下から作る**（[authoring.md](references/authoring.md)）:
   1. `MotionPreset` / `EaseCurve`（必要なものだけ）
   2. 攻撃ツリー（`Attack/`、`CommonTreeAsset`）。特殊な敵がいるときだけ専用ツリー（`Enemy/`、`EnemyTreeAsset`）
   3. ボスのツリー（`Stage/Stage{N}Boss_Tree`、`EnemyTreeAsset`）
   4. ステージツリー（`Stage/Stage{N}_Tree`、`StageTreeAsset`）。Stage → Section を組み、会話は PlayScenario ノードで参照して OnCommand を付ける
   5. `BattleStageAsset`（`Stage{N}_BT`）。必要ならサービスを宣言する
4. **登録**: `StageData.stageAddress` と Addressables を設定し、BGM の登録を確認する → [stage-registration.md](references/stage-registration.md)
5. **検証**: コンパイルエラーとコンソールを確認し、`Tools/Battle Debug Launcher` でステージと開始 Section を選んで再生する。検証のコツは [authoring.md](references/authoring.md) の「動作確認」を参照。

## reference 一覧

- [authoring.md](references/authoring.md): アセットの作り方（エディタ操作の案内、MCP `execute_code` での組み立て）、命名、動作確認の方法
- [patterns.md](references/patterns.md): 道中・ボス・敵・攻撃のよく使う組み方と、やってはいけない書き方
- [stage-registration.md](references/stage-registration.md): DataStore の配置、StageData / Addressables、BGM、会話の接続
