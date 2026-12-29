# よく使う組み方

ノードの細かい設定項目はソース（`Assets/Project/Scenes/Battle/Scripts/BehaviorTree/`）を参照する。ここでは実データ（`DataStore/Stage{1-4}/BT/`）で使っている形と、避けるべき書き方をまとめる。

## 基本の考え方

- **フェーズ = `Until`**: 「条件を満たすまで中身を実行する」。中身が先に終わったときの扱いは `Until` のモードで決める（Finish: 終了 / Restart: やり直す / Hold: 条件まで待つ）。
- **時刻つきの出来事 = `Sequence` + `Wait`**: 撃つ・出すなど即時に終わる出来事は `Sequence[Wait a, X, Wait b, Y]` と間隔で並べる。同じ時刻のものは Wait を挟まずに並べる。BT エディタでは各子に開始からのフレーム数（`@150f`）が出る。
- **時間のかかるものを重ねる = `Parallel` + `Delay`**: `Repeat` / `Move` / `SubTree` など終わるまで時間がかかる子を同時に走らせるときだけ使う。Policy `Duration` でその長さで打ち切る（子が先に終わっても長さまで待つ）。
- **一定周期の繰り返し = `Repeat`**: 子を N 回（0 で無限）、k フレームの周期で直列に繰り返す。子が早く終われば周期まで待ち、最後の回の後は待たない。回が重なることはない。
- **周回 = `Loop`**: 子が終わるたびにやり直す。「1 周 = 最後に余りの `Wait` を置いた `Sequence`（重ねるなら `Parallel(Duration)`）」と組み合わせて、周期の決まった攻撃に使う。

## 道中（ステージツリー）

```
Sequence
  Until #Phase1 (NoActiveEnemies / FrameElapsed / BgmSamples …)
    Sequence
      Wait 60
      Spawn 敵A (Tree = Enemy, position / motion / attack)   … @60f
      Wait 60
      Spawn 敵B                           … @120f
  Until #Phase2 …
```
- 「全滅したら次へ」は `Sequence[Wait, Spawn …, WaitUntil(NoActiveEnemies)]` でも書ける。
- 弾消しは `ClearBullets`、背景などの一時オブジェクトは `WithPrefab`。
- 道中で風を使う区間は `WithWind` で囲む（ステージに `WindService` の宣言が必要）。

## 雑魚（共通ツリー `Commons/BT/Enemy` + Spawn から渡す値）

```
Commons/BT/Enemy (EnemyTreeAsset。パラメータ: position / motion / attack)
  Sequence
    Place ($position)               … ワールド座標。出たフレームに置く
    Parallel (All)
      Move ($motion)                … 空なら動かない
      SubTree ($attack)             … 空なら攻撃しない

Commons/BT/EnemyFromOwner           … Enemy と同じ。Place の Origin = Owner (出した敵からの相対)

Commons/BT/BombEnemy (EnemyTreeAsset。パラメータ: position / motion / attack / death)
  Sequence
    SetDespawnBehavior ($death)     … 撃破時のツリー (Triggers = Defeated)
    SubTree (Enemy)                 … position / motion / attack を引き継ぐ

Stage{N}/BT/Attack/S{N}_xxx (攻撃ツリー。CommonTreeAsset)
  Sequence
    Wait 75
    Repeat ∞ / 15f おき
      NWayShot など (弾 / 撃ち方の設定 / 向き)
```
- 雑魚は敵ごとのツリーを作らない。Wave の entries / Spawn で Tree = `Enemy` とし、出てくる入力欄の `position` に位置、`motion` に移動（Preset で `Motion/` の MotionPreset を選ぶか、カスタムでその場で組む）、`attack` に攻撃ツリー（`Attack/`）を入れる。撃破時に何かする敵は Tree = `BombEnemy` にして `death` に撃破時のツリーを入れる。
- ボス・中ボスが自分の位置から相対で出すときは Tree = `EnemyFromOwner`。自機の方を向けて出すなど置き方が違うときは `Place` を変えたツリーを作り、移動・攻撃はそこに直接書く（例: `Stage1/BT/Enemy/S1_StaffNotation`）。Spawn に欄を足さない。
- 複数体を並べて出すときは、Wave の同じフレームに行を並べる（例: `Stage4/BT/Attack/S4_UshitoraMidBoss_Attack` の壁）。
- 攻撃ツリーは中身が同じなら 1 つを使い回す。移動だけが違う敵は `motion` だけ変える。
- 敵の移動は `Move`（`$motion` を結びつければ Spawn から渡された移動）で行う。ツリーの外で流れる移動はない。攻撃と同時に動かすときは `Parallel{ Move, 攻撃 }`、移動してから一定時間待つときは `Parallel{ Move, Wait N }` と並べる（`Sequence[Move, Wait]` は移動の長さぶん後ろがずれる）。
- 攻撃の途中で移動を変える、HP で行動を変えるなど、共通ツリーの形に収まらない敵だけ `Enemy/` に専用ツリーを作る（例: `Stage2/BT/Enemy/S2_2_WayAzuma`）。専用ツリーでも攻撃部分は `Attack/` を `SubTree` で参照し、中身を複製しない。
- ツリーのパラメータ（`$名前`）を使えるのは、移動では `Move.motion`（Motion 型）と `Place.position`（Vec2）、数値では `Parallel`（Duration）/ `Loop` / `Repeat` / `Delay` / `Wait` / `FrameElapsed` / `BgmReached` と `ChargeEffect` / `MovePath` / `PlaceAlongPath` の一部、弾の移動・向きでは `VertexParabolaMotion`（頂点・揺れ幅・角速度）と `ScreenEdgeDirection`（角速度・時刻オフセット）、アセット参照では `*Param` 欄（`ChargeEffect.prefabParam` / `SubTree.treeParam` / `SetDespawnBehavior.treeParam` / `BulletConfig.prefabParam`）だけ。それ以外の弾を撃つノードの向きや本数などはパラメータにできない（必要になったらフィールドを `BtFloat` などにする）。
- 撃破時のツリー（`SetDespawnBehavior`）は 1 フレームだけ実行される。`NWayShot` などの発射や `Spawn` など、即時に終わるものだけを書く。撃破の次の Step で実行される（撃破から最大 1 フレーム遅れる）。撃破以外（寿命 `Expired` / 画面外 `OutOfScreen` / Despawn ノード `Despawned`）でも実行したいときは `Triggers` に足す。一括消去（`Cleared`）は普通は含めない。
- 撃破時のツリーは敵からも弾からも使えるよう `CommonTreeAsset` で作る。
- ツリーが終わっても雑魚は消えない。撃破・寿命・画面外（一度画面に入ってから出たとき）で消える。

## ボスツリー（`SpawnBoss.tree`、ボス自身が実行）

BGM の区切りでフェーズを進める例:
```
Sequence
  Until #Intro (BgmSamples)
    Parallel (All)
      Move BossIntro
      Repeat ∞ / 60f おき → NWayShot …
  Until #MelodyA (BgmSamples) …
```

発狂（Strong）版を持つフェーズ（区切りは `HpSections` 1 か所。詳細は `Composite/HpSections.cs`）:
```
HpSections 25% 次の Phase から → $stage
  …
    Phase [Hold] (BgmSamples)
      Parallel
        Move (フェーズの移動)
        If (cond: $stage ≧ 1)
          1: 発狂版の中身
          2: 通常版の中身
```

HP が閾値を切るまでフェーズをランダムに回す例:
```
Sequence
  Until #Group0 (HpBelow Self 40%)
    Loop ∞
      RandomSelect
        Sequence [Until #PhaseA (FrameElapsed), Until #Interlude …]
        Sequence [Until #PhaseB (FrameElapsed), Until #Interlude …]
  Until #Interlude (FrameElapsed) → Move 定位置へ戻る
  …次のグループ
```
- HP の判定は外側の `Until` 1 か所に置く。各フェーズの条件に同じ `HpBelow` を `Or` で重ねない。
- 移動はフェーズの中で `Parallel{ Move, 攻撃 }` と並べる。いくつかのフェーズにまたがって同じ移動を続けるときは、そのフェーズをまとめた外側に `Parallel{ Move, Sequence[フェーズ…] }` と置く（Stage3 ボスの横揺れ）。フェーズごとに同じ Move を書くと、フェーズが変わるたびに移動が最初からやり直しになる。
- 移動と攻撃の周期をきっちり揃えたいときは `Loop{ Parallel(Duration 1 周){ Move 1 周分, 攻撃 } }` と書き、両方を毎周同じフレームから始める。無限に繰り返す移動プリセットと `Repeat` を別々に流すと、周期は手で合わせるしかない。
- 進行ゲージ（`BossPhaseProgressGauge`）を持つボスは、各フェーズを `Phase`（Until + フェーズ開始の通知と進み具合）で書く。

## 攻撃ツリー（`Attack/`）

- 攻撃ツリーは `Create > Battle > Behavior Tree > Common`（`CommonTreeAsset`）で作る。Enemy で作るとステージツリーや弾のツリーの SubTree から参照できない。Common のツリーには `SetInvincible` / `BossWindCue` を置けず、SubTree で参照できるのも Common だけ。
- 雑魚の攻撃は必ず `Attack/` に置き、Spawn の `Attack` で参照する。
- ボスで複数のフェーズから使う攻撃も `Attack/` に切り出し、`SubTree` で参照する。既存の攻撃をコピーして別アセットにしない（元を直せば全体に効くようにする）。
- 逆に、ボスのツリーで 1 か所でしか使わない攻撃や、数ノードで書ける小さな攻撃は SubTree にしない。ツリーを開いたときに中身が見えている方が読みやすい。SubTree にするのは「複数のツリーから使う」か「名前の付いたひとまとまりの攻撃として調整する」ものだけ。
- 値だけ変えたいときは、攻撃ツリーにパラメータを作り、`SubTree` の overrides で上書きする。弾だけ変えたいときは `BulletConfig.prefabParam` を使う。

## 弾のツリーと合図

ほとんどの弾は共通ツリー `Commons/BT/Bullet` を使い、`motion` に移動を入れる。撃つ側のツリーのパラメータを渡すときは `$` で結び付ける。弾が途中で動きを変える・分裂するなど、移動の列で書けないときだけ弾のツリーを作る。
```
撃つ側 (攻撃ツリー)
  Sequence
    NWayShot  (Bullet.Tree = 弾のツリー, その motion = 移動, Bullet.Group = "petal")
    Wait 60
    SendSignal "split" → Group "petal"

弾のツリー (BulletTreeAsset。Create > Battle > Behavior Tree > Bullet。パラメータ motion)
  Sequence
    Until [Finish] (Signaled "split")
      Move($motion)          … 撃つ側から渡された移動
    NWayShot …               … 合図の後に分裂
    Despawn
```
- 弾のツリーで移動させたいときは Motion 型のパラメータ `motion` を宣言し、`Move($motion)` を置く。置かないと弾は動かない。
- 弾の寿命は `BulletConfig.lifetime`（フレーム、0 で無制限）。弾 Prefab には寿命を持たせない。
- 合図は送った次のフレームの頭に届き、そのフレームに `Signaled` が評価されたときだけ成立する。宛先は `Spawned`（自分が出したものと、その子孫。ステージツリーから送ると全部）/ `Group`（`BulletConfig.group` / `JoinGroup` ノードで入った名前）/ `All`（自分以外の全部）。
- 合図は会話のコマンド（`OnCommand`）とは別物。会話からの指示は OnCommand、ツリー同士の連絡は合図を使う。
- 弾が消えるときに子弾を撃つなら、弾のツリーの先頭で `SetDespawnBehavior`（`Triggers` に `Expired` など）を設定する。

## ビーム

弾を同じ向きに連射してビームにする場合は `BulletBeam` 1 つで書く。予測線は `WarningLine` で包んで出す（予測線とビームの位置・向きは WarningLine が 1 回だけ決めて揃えるので、ビーム側にだけ設定すればよい）。
```
WarningLine  Prefab: 2_WarningLine / Frames 78 (撃ち始めまで) / Display Frames 60 (表示の長さ)
  └─ BulletBeam
       Origin: Self (撃つ敵の位置) / World (Position をワールド座標として使う)
       Direction: Fixed 180°        Pattern: NWay 9本 40°おき   … 本数と角度
       Bullets: [TriUp, TriDown]    … 同じ位置・向きに重ねる弾
       Shot Count 36 / Interval 5f
```
画像 1 枚のビームは `SpriteBeam` を使う。予測線の付け方は同じ（`WarningLine{ SpriteBeam }`）。
溜めと同時に予測線を出すときは `Parallel{ 溜め, WarningLine{ ビーム } }` と並べる。

## ステージ固有の機能（サービス）

- 風のように一部のステージだけが使う機能は、`BattleStageAsset` の `Services` に宣言する。宣言がないステージでは存在しない扱いになり、ノードから使うと警告が 1 回出る。
- 既存のサービス: `WindService`。開始時に自機の移動補正（`IMoveModifier`）、弾の外力（`IBulletForce`）、風向きの矢印表示を自分で登録し、終了時に外す。
- 新しいサービスを足すときは `StageServiceDefinition`（アセットに置く設定）と `IStageService`（実行時の状態）を作る。自機や Presenter にサービス専用の `SetXxx` を足さない。汎用の受け口で足りない場合は、受け口の設計をユーザーと相談する。新しい C# ファイルになるので、作る前に許可を取る。

## やってはいけない書き方

| 書き方 | 代わりに |
|---|---|
| 同じ攻撃を `Delay 0, 5, 10, …` と並べる | `Repeat`（回数と間隔） |
| `Loop` → `Parallel(Duration k)` → 攻撃 1 つ | `Repeat ∞ / k フレームおき` |
| 向きだけ違う攻撃アセットを方向の数だけ作る | `ShotPattern`（NWay など）か、向きをパラメータにする |
| 弾の種類違いでノードを 2 つ並べる（ビーム） | `BulletBeam` の Bullets に並べる |
| 子のない `Parallel` / `Sequence`、子 1 つだけの `Sequence` | 取り除く |
| 即時に終わる子だけの `Parallel` に `Delay` を並べる | `Sequence` + `Wait` |
| `Sequence` の中にコメントなしの `Sequence` を入れる | 外側に展開する |
| `Inverter` + `ForceSuccess` で Loop をわざと失敗させて抜ける | `Until(条件)` で Loop を囲む |
| 同じ終了条件を外側と各フェーズの両方に書く | 外側の `Until` 1 か所にまとめる |
| 成立しない条件の `Until`（`HpBelow 0%`、極端に長い `FrameElapsed` など） | 取り除く。撃破でツリーごと止まる |
| 移動 × 攻撃の組み合わせごとに敵ツリーを作る | 共通ツリー `Enemy` に、Spawn の入力欄 `motion` / `attack` で渡す |
| 攻撃ツリーを Enemy の種類で作る | `CommonTreeAsset` で作る |
| 敵・弾を消すために Prefab 側のスクリプトで `Destroy` する / 寿命を Prefab に持たせる | `Despawn` ノード（`Self.Despawn()`。敵はプール品ならプールへ戻る）。弾の寿命は `BulletConfig.lifetime` |
| `SetDespawnBehavior` の `Triggers` に `Cleared` を入れる | 入れない（一括消去やリトライで子弾が出る） |
| ステージ固有の処理を全ステージのツリーに入れる（例: 風を使わないステージで風を設定） | サービスとして、使うステージにだけ宣言する |
| 自機や Presenter にステージ固有の処理を書く | サービス側から汎用の受け口へ働きかける |
