---
description: PRをレビューし、バグ・規約違反から設計・パフォーマンス・可読性の改善提案まで重要度付きで指摘する（単一エージェントで完結、サブエージェントは使わない）
argument-hint: [owner/repo/pull/number] [--comment]
allowed-tools: Bash(gh pr view:*), Bash(gh pr diff:*), Bash(gh pr comment:*), Bash(gh api:*), Read, Glob, Grep
---

$ARGUMENTS で指定された Pull Request をレビューする。

**重要な設計方針:** このコマンドは `Task`（サブエージェント起動）を一切使わない。理由: ヘッドレスCI実行（`claude-code-action`）では `allowed-tools` は「自動承認リスト」に過ぎず、リストに無いツールを呼ぶと人間の確認が取れず自動的に拒否される（`permission_denials_count` が増える）。`Task` は非対話環境で信頼できないため、このコマンド自身の中で完結するステップだけを使う。

## 手順

1. **事前チェック**
   `gh pr view <PR> --json state,isDraft,title,body,comments,headRefOid,files` で以下を確認し、該当すれば即座に終了する（以降の処理をしない）。
   - PR が closed である
   - PR が draft である
   - 明らかにレビュー不要（自動生成PR、typo修正など自明に問題ない変更）
   - 取得した `headRefOid` に対して、既に `<!-- claude-review-sha: <headRefOid> -->` を含む claude (bot) のコメントが存在する（＝この commit は既にレビュー済み）
     - **注意:** 「claude (bot) がコメント済みかどうか」だけで判定しないこと。新しい commit が push されると `headRefOid` が変わるため、過去のレビュー時のマーカーとは一致せず、正しく再レビューされる

2. **規約と文脈の把握**
   ルートの CLAUDE.md（`@AGENTS.md` 経由で AGENTS.md を含む）はセッション開始時に自動で読み込まれている。これを規約の正とする。`WARP.md` は古い資料なので規約として参照しない。
   差分の範囲に応じて、以下も `Read` で読み規約として使う。
   - レイヤ構成・責務に関わる変更: `Document/Architecture.md`, `Document/Directory-Structure.md`
   - `Assets/Project/Scenes/Battle/` や `Assets/Project/Scripts/` 配下の BehaviorTree・弾・敵・ステージ: `Document/Battle/BehaviorTree.md`, `Document/Battle/BehaviorTree-Nodes.md`, `Document/Battle/DataStore.md`, `Document/Battle/Tips.md`
   - Battle のアセット作業手順に関わる変更: `.claude/skills/msw-battle-stage-builder/SKILL.md` と `references/`

3. **差分の把握**
   `gh pr diff <PR>` で差分を取得する。差分だけで判断せず、変更されたクラス・メソッドについて以下を `Read` / `Grep` / `Glob` で確認する。
   - 変更したメソッド・プロパティの呼び出し元と呼び出し先（シグネチャや前提の変更が既存の呼び出し側を壊していないか）
   - 変更したクラスの基底クラス・インターフェイス・派生クラス（`override` 漏れ、契約の破壊）
   - 購読・非同期処理・Addressables ハンドルの生成箇所と破棄箇所の対応
   - シリアライズ対象のフィールド（`[SerializeField]`、`public` フィールド、`[SerializeReference]`、`[Serializable]` 型のフィールド）を改名・型変更・削除した場合は、旧フィールド名で `Assets/` 配下の `.asset` / `.prefab` / `.unity` を `Grep` し、保存データが残っていないか（＝値が失われないか）

4. **レビュー観点**
   以下の観点で指摘を洗い出し、各指摘に重要度ラベルを付ける。「確実なバグ」に限らず、レビュアーとして伝える価値がある指摘は積極的に挙げる。

   | ラベル | 対象 |
   | --- | --- |
   | `[必須]` | マージ前に直すべきもの |
   | `[推奨]` | 直した方がよいもの |
   | `[提案]` | 任意の改善 |

   **正しさ**
   - コンパイルが確実に失敗するコード（構文エラー、型エラー、未解決の参照、asmdef の参照不足）→ `[必須]`
   - ロジックエラー、off-by-one、条件の反転、null / 破棄済みオブジェクト（`MissingReferenceException`）の扱い漏れ → 再現条件を書けるなら `[必須]`、特定の状態でのみ起きるなら `[推奨]`
   - シリアライズ対象の改名・型変更で `.asset` / `.prefab` / `.unity` の保存値が移行されていない → `[必須]`
   - Unity のライフサイクル順序（`Awake` / `OnEnable` / `Start` / `OnDestroy`、シーンの加算ロード順）に依存した初期化の取り違え
   - フレーム基準の処理と秒基準の処理の混在、`Time.deltaTime` の扱い誤り
   - リトライ・シーン遷移・ポーズ時に状態がリセットされない、または二重に初期化される

   **リソース・非同期**
   - UniRx の購読の破棄漏れ（`AddTo` / `CompositeDisposable` が無い、破棄タイミングがオブジェクトの寿命と合っていない）
   - UniTask の `CancellationToken` 未指定（`GetCancellationTokenOnDestroy` 等が無く、破棄後に処理が続く）、`async void`、`Forget()` で例外が握りつぶされる
   - Addressables のロードハンドルの `Release` 漏れ、二重 `Release`
   - DOTween の Tween の `Kill` 漏れ・`SetLink` 不足
   - `Instantiate` したオブジェクトやプールから取り出したオブジェクトの返却・破棄漏れ

   **パフォーマンス（弾幕シューティングなので毎フレーム大量に走る経路を特に重視する）**
   - `Update` / `FixedUpdate` / BehaviorTree の Tick / 弾・敵ごとの処理の中でのアロケーション（LINQ、クロージャ、`new` したコレクション、ボックス化、`string` 結合（ZString を使う）、`foreach` による列挙子の生成）
   - 毎フレームの `GetComponent` / `Find` 系 / `Camera.main`
   - 弾・敵の生成で `Instantiate` / `Destroy` を直接繰り返している（プールの有無を確認する）
   - 計算量が弾数・敵数に対して二乗以上になる処理

   **設計（CLAUDE.md / `Document/Architecture.md` に照らす）**
   - MVP の責務違反: Model が MonoBehaviour や View に依存している、View がロジックを持っている、Presenter を介さず Model と View が直接つながっている
   - asmdef の依存の向きが逆になっている、または循環している
   - 責務が大きすぎるクラス・メソッド、同じ処理の重複、既存の共通部品（`Commons/`, `Scripts/Extensions/` など）を使わない再実装
   - ステージ固有の仕組みを共通部品に入れている
   - 「未指定なら別の場所の値を使う」といったフォールバックで設定の出どころが 2 か所以上になっている
   - 改名時に `FormerlySerializedAs` や旧名のエイリアスを残している（保存データのキー名まで書き換えるのがこのプロジェクトの方針）
   - BehaviorTree のノードを汎用ノード＋種類選択で作っている（種類ごとに別のノード型に分けるのが方針）、1 か所でしか使わない処理を SubTree にしている

   **規約（CLAUDE.md の「コードスタイル」「注意事項」）**
   - 名前空間・ファイル名の規則、`private` 修飾子の省略、`new()` の使用、文字列結合は ZString / 非同期は UniTask / イベントは UniRx
   - What や How を説明するだけの冗長なコメント（Why が必要な箇所にだけ簡潔に書くのが方針）
   - 規約違反は該当ルールを引用し、ルールの適用範囲（ファイルパス・スコープ）であることを確認してから指摘する

   **ドキュメントとの整合**
   - BehaviorTree のノード・部品の追加・改名・仕様変更に対して `Document/Battle/*.md` や `.claude/skills/msw-battle-stage-builder/` が更新されていない
   - コードの実態とドキュメントの記述が食い違っている

   指摘の書き方:
   - 「何が」「なぜ問題か（起きうる具体的な状況）」「どう直すか」を書く。`[推奨]` 以上で不具合を指摘する場合は、再現する操作・状態を具体的に示す
   - 既存コードを `Read` / `Grep` で確認してから指摘する。確認できない推測は「〜の可能性がある（未確認）」と明記する

   以下は **指摘しない**:
   - `[SerializeField]` フィールドに `readonly` を付けるべきという指摘（Unity がシリアライズで値を設定するため誤り）
   - Inspector で設定される値が未設定かもしれない、という確認できない推測
   - `.editorconfig` やフォーマッタで直る体裁の問題
   - コード中で明示的に抑制されている問題（警告の抑制コメントがある等）
   - 今回の差分と関係しない既存の問題（差分の行やその呼び出し元・呼び出し先に影響するものは対象）
   - 自動テストが無いこと（このプロジェクトは Play による動作確認が前提）
   - `Assets/Plugins/` や `Assets/Scripts/ZString/` など外部ライブラリのコード

   件数の目安: インラインコメントは合計 15 件まで。超える場合は重要度の高いものを優先し、残りはサマリコメントに一覧で載せる。

   **学びのポイント（任意）**
   修正を求める指摘とは別枠で、次の3カテゴリそれぞれ最大2件まで「学びのポイント」を添えてよい。断定調ではなく説明調で書く（「〜が誤り」ではなく「〜という理由でこの書き方になっていると思われる」）。該当箇所が無いカテゴリは無理に書かない。
   - **ソフトウェア設計**: MVP の責務分離、抽象化の粒度、依存の向き、BehaviorTree のノード設計など
   - **パフォーマンス**: GC アロケーション、毎フレーム処理の重さ、プーリングなど
   - **その他**: Unity のライフサイクルやシリアライズの仕組みなど、上記に当てはまらないが学びになる点

5. **出力**
   まずレビュー結果をターミナルに要約する。重要度ごとに件数と各指摘の要点を示す。`[必須]` が 1 件以上あれば「要修正」、無ければ「マージ可（推奨・提案あり）」または「問題なし」と判定する。

   `--comment` 引数が **無い** 場合はここで終了する。GitHubへのコメント投稿は行わない。

   `--comment` 引数が **ある** 場合:
   - 各指摘を `gh api repos/<owner>/<repo>/pulls/<number>/comments` (POST) でインラインコメントとして投稿する（詳細は後述）。学びのポイントも同様にインラインで投稿する。
   - **最後に、指摘の有無にかかわらず必ず** `gh pr comment <PR> --body "..."` でサマリコメントを1件投稿する。このコメント冒頭の `<!-- claude-review-sha: ... -->` が「この commit はレビュー済み」の目印になり、次回 synchronize 時の事前チェック（手順1）がこれを見て再レビューの要否を判定する。**このマーカーを省略すると次回以降レビューが二度と走らなくなるので、必ず含めること。**

     サマリコメントの形式:
     ```
     <!-- claude-review-sha: <headRefOid> -->
     ## Code review

     **判定: 要修正 / マージ可（推奨・提案あり） / 問題なし**

     | 重要度 | 件数 |
     | --- | --- |
     | 必須 | N |
     | 推奨 | N |
     | 提案 | N |

     ### 概要
     <PR 全体に対する所感を 2〜4 行。変更の妥当性、気になった全体的な傾向、良かった点>

     ### 指摘一覧
     - [必須] `path/to/file:行` <一行要約>
     - [推奨] ...
     （インラインに載せきれなかった指摘もここに含める）

     ### 確認した観点
     <正しさ / リソース・非同期 / パフォーマンス / 設計 / 規約 / ドキュメント のうち確認したもの、シリアライズ変更の移行確認の有無など>
     ```
     指摘が無い場合は「指摘一覧」を省略する。

     各指摘のインラインコメントは以下のコマンドで投稿する:
     ```
     gh api repos/<owner>/<repo>/pulls/<number>/comments \
       -f body="<コメント本文>" \
       -f commit_id="<PRのhead commit SHA>" \
       -f path="<ファイルパス>" \
       -F line=<行番号> \
       -f side="RIGHT"
     ```
     - 本文の先頭に重要度ラベル（`**[必須]**` / `**[推奨]**` / `**[提案]**`）を付ける
     - `commit_id` は `gh pr view <PR> --json headRefOid -q .headRefOid` で取得したPRのhead commitのSHAを使うこと（ベースブランチのSHAではない）
     - 小さく自己完結した修正であれば committable suggestion を含める。修正がその提案だけで完全に完結する場合のみ使うこと（追加対応が必要な場合は提案ブロックを付けない）
     - 1つの問題につき1コメントのみ。同じ問題が複数箇所にある場合は代表箇所に1件投稿し、他の箇所を本文に列挙する
     - 規約違反を指摘する場合は該当ドキュメントへのリンクを含める
     - `gh api` がエラーを返した場合（行が diff の範囲外など）はその行へのインライン投稿を諦め、サマリコメントの指摘一覧に含める（無理にリトライしない）

   - 学びのポイントは本文の先頭にカテゴリラベルを付けて投稿する。committable suggestion は付けない。
     ```
     **[学びのポイント / ソフトウェア設計]** <説明>
     **[学びのポイント / パフォーマンス]** <説明>
     **[学びのポイント / その他]** <説明>
     ```

## 注意事項

- GitHubとのやり取りは `gh` CLI を使うこと。WebFetch は使わない
- コード中のリンク（例: 該当箇所への参照）を貼る場合は、必ずフルの git commit SHA を使うこと。`gh pr view <PR> --json headRefOid -q .headRefOid` で取得できる。省略形やコマンド埋め込みでは Markdown プレビューが正しく描画されない
