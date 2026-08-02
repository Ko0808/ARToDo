# HanaLark Simple 実装計画書

- 文書版: 2.2
- 更新日: 2026-07-20
- 対象プロジェクト: `EXDesignFinal`
- 対象Unity: Unity 6000.2.7f2
- AR基盤: Vuforia Engine 11.4.4
- 現在地: Phase 3Eコード実装・検証完了。シーンUI設定と操作確認待ち

## 1. 文書の目的

本書は、AR空間リマインダー「HanaLark Simple」を本制作へ移行するための、最新のプロダクト仕様、データ構造、画面構成、実装順序、テスト項目、完了条件を定義する。

今回の更新では、従来の「マーカーを認識して、その場でARタスクを作る」構成を、次の3点へ拡張する。

1. タスクに期限を設定できる
2. マーカーを認識していない状態でも場所を選んでタスクを作成できる
3. AR画面とは別に、すべてのタスクを確認・管理できる一覧画面を持つ

## 2. プロダクトの目的

HanaLark Simpleは、従来のタスク管理ツールにおける「通知される時間・GPS範囲」と「実際に行動する場所」のずれを、場所と視覚的な手掛かりによって解消する。

中心となる体験は次の一文で表す。

> いつでもタスクを登録でき、その場所へ行くと必要な行動がARで思い出される。

ARはタスク登録の必須条件ではなく、「場所で思い出すための表示手段」と位置付ける。ユーザーは通常のToDoアプリと同じように一覧画面からタスクを登録でき、必要な場所ではAR表示を利用できる。

## 3. 今回確定する基本仕様

### 3.1 タスク

各タスクは次の情報を持つ。

- タスク名
- 所属する場所
- 期限（任意）
- 完了状態
- 作成日時
- 完了日時
- AR配置状態
- ARローカル座標（配置済みの場合のみ有効）

期限未設定も許可する。期限切れは保存せず、現在時刻と期限から表示時に判定する。

### 3.2 場所

「場所」はマーカーそのものではなく、ユーザーがタスクをまとめる論理単位とする。

例:

- Desk
- Kitchen
- Entrance

場所は以下の状態を持てる。

- マーカー登録済み: 一覧とARの両方で利用できる
- マーカー未登録: 一覧では利用でき、後からマーカーを紐付けられる

既存のDesk／Entranceなど、登録済みの場所はマーカーをカメラに映していなくてもタスク作成時に選択できる。

### 3.3 AR配置状態

タスクのAR配置状態を明示的に分ける。

| 状態 | 意味 |
|---|---|
| `Unplaced` | 場所は選択済みだが、AR上の正確な位置は未設定 |
| `MarkerLocal` | Image Target基準のローカル座標へ配置済み |

一覧画面から作成したタスクは、初期状態を`Unplaced`とする。

対象マーカーを認識したとき、`Unplaced`タスクは既定のAR位置へ自動整列して表示する。ユーザーが任意位置へ置き直した時点で`MarkerLocal`へ変更し、その座標を保存する。

## 4. 画面構成

### 4.1 ARページ

目的は、現在見ている場所で必要なタスクを空間上に表示・完了・配置すること。

主な要素:

- Vuforiaカメラ映像
- 認識中の場所名
- 認識中の場所に属するタスクピン
- 未配置タスクの既定レイアウト
- AR上での新規配置／再配置
- タスク完了操作
- Tasksページへ移動するナビゲーション

### 4.2 Tasksページ

目的は、マーカーやカメラに依存せず、すべてのタスクを確認・管理すること。

主な要素:

- 全場所の未完了タスク一覧
- タスク名、場所名、期限、期限超過表示
- 完了操作
- 新規タスク作成ボタン
- タスク編集／削除
- ARページへ移動するナビゲーション

初期フィルター:

- All
- Today
- Upcoming
- No Due Date
- Completed

初期ソート順:

1. 期限超過
2. 今日が期限
3. 将来の期限が近い順
4. 期限なし（作成日時が新しい順）

### 4.3 タスク作成・編集画面

ARページとTasksページの両方から開ける共通UIとする。

入力項目:

- Task name（必須、最大80文字）
- Location（必須）
- Due date（任意）
- Due time（任意。未指定時の扱いは後述）

ARページから開いた場合は認識中の場所を初期選択する。Tasksページから開いた場合は最後に選んだ場所、または場所一覧の先頭を初期選択する。

### 4.4 ナビゲーション

初期版は画面下部の2タブ構成とする。

- `AR`
- `Tasks`

シーンを分割せず、同一シーン内のページルートを切り替える。Vuforiaの再初期化を避け、画面遷移を軽量にする。

Tasksページ表示中は、必要に応じてAR描画用UIを非表示にする。カメラ／Vuforiaを停止するか継続するかは、バッテリー消費を実機測定して決定する。

## 5. データ設計

### 5.1 保存データ

```csharp
[Serializable]
public sealed class HanaLarkSaveData
{
    public int schemaVersion;
    public List<SpaceData> spaces;
}
```

既存構造への影響を抑えるため、当面は`SpaceData`というクラス名を維持する。UIと仕様上は「Location」と表記する。

### 5.2 場所データ

```csharp
[Serializable]
public sealed class SpaceData
{
    public string spaceId;
    public string targetName;
    public string displayName;
    public long createdAtUnixTime;
    public List<TaskData> tasks;
}
```

変更点:

- `targetName`は空を許可する
- `spaceId`を場所の主キーとして使う
- タスク作成時は、現在認識中のImage Targetではなく、選択した`spaceId`へ追加する
- 後から`targetName`を設定・変更できるRepository APIを追加する

### 5.3 タスクデータ Version 2

```csharp
[Serializable]
public sealed class TaskData
{
    public string taskId;
    public string text;
    public SerializableVector3 localPosition;
    public TaskPlacementMode placementMode;
    public long dueAtUnixTime;
    public bool isCompleted;
    public long createdAtUnixTime;
    public long completedAtUnixTime;
}

public enum TaskPlacementMode
{
    Unplaced = 0,
    MarkerLocal = 1
}
```

| フィールド | 用途 |
|---|---|
| `taskId` | タスクを識別するUUID |
| `text` | タスク名 |
| `localPosition` | Image Target基準のローカル座標 |
| `placementMode` | AR位置が未設定か、配置済みか |
| `dueAtUnixTime` | UTCの期限。期限なしは`0` |
| `isCompleted` | 完了状態 |
| `createdAtUnixTime` | 作成日時 |
| `completedAtUnixTime` | 未完了時は`0`、完了時に記録 |

### 5.4 期限の扱い

- 保存時はUTCのUnix Timeを使用する
- 表示時は端末のローカルタイムゾーンへ変換する
- 期限なしは`dueAtUnixTime = 0`
- 日付だけを指定した場合は、その日の23:59を期限として保存する
- 日時を指定した場合は、その時刻を期限として保存する
- 期限切れ状態は`!isCompleted && dueAtUnixTime > 0 && dueAtUnixTime < now`から計算する

### 5.5 セーブデータ移行

- `schemaVersion`を`1`から`2`へ更新する
- Version 1のタスクには`dueAtUnixTime = 0`を設定する
- 既存タスクは`placementMode = MarkerLocal`へ移行する
- 既存の場所／タスクIDと完了状態を維持する
- 移行完了後にVersion 2として保存する
- 移行失敗時に既存データを即座に上書きしない

## 6. Repository APIの更新

追加・変更する主な操作:

```csharp
TaskData AddTask(
    string spaceId,
    string text,
    long dueAtUnixTime,
    TaskPlacementMode placementMode,
    Vector3 localPosition);

IReadOnlyList<TaskData> GetAllTasks(bool includeCompleted);
IReadOnlyList<SpaceData> GetAllSpaces();
bool UpdateTask(string taskId, string text, string spaceId, long dueAtUnixTime);
bool AssignPlacement(string taskId, Vector3 localPosition);
bool ClearPlacement(string taskId);
bool DeleteTask(string taskId);
bool CompleteTask(string taskId);
bool ReopenTask(string taskId);
bool BindTarget(string spaceId, string targetName);
```

実装上、タスクは引き続き`SpaceData.tasks`へ格納する。場所変更時は元のリストから対象タスクを除き、新しい場所のリストへ移動する。

画面表示用には、TaskData単体ではなく場所名を組み合わせた読み取り専用モデルを用意する。

```csharp
public sealed class TaskListItemData
{
    public TaskData Task;
    public string SpaceId;
    public string LocationName;
}
```

## 7. ソフトウェア構成

### 7.1 新規または更新する主なクラス

| クラス | 役割 |
|---|---|
| `TaskData` | 期限とAR配置状態を含む保存モデル |
| `TaskPlacementMode` | 未配置／マーカー基準配置の区別 |
| `SaveDataMigrator` | schemaVersion 1から2への移行 |
| `TaskRepository` | 全件取得、期限更新、場所変更、配置更新 |
| `AppNavigationController` | ARページとTasksページの切り替え |
| `TaskEditorView` | タスク名、場所、期限の共通入力UI |
| `LocationPickerView` | マーカー認識に依存しない場所選択 |
| `GlobalTaskListView` | 全場所のタスク一覧、フィルター、ソート |
| `GlobalTaskListItemView` | タスク名、場所、期限、完了操作 |
| `UnplacedTaskLayout` | 未配置タスクをAR上の既定位置へ整列 |
| `TaskPlacementController` | AR位置の新規設定・再配置 |
| `MobileInputDiagnostics` | 保留中の実機タッチ問題を画面上で診断 |

### 7.2 依存方向

```text
AR Page / Tasks Page / Task Editor
              ↓
      Controllers / ViewModels
              ↓
         TaskRepository
              ↓
          SaveManager
              ↓
     PlayerPrefs / JSON
```

ViewからPlayerPrefsを直接操作しない。AR表示とTasks一覧は同じRepositoryを参照し、保存後に更新イベントを受け取って再描画する。

## 8. シーンとPrefab構成

```text
HanaLarkMain
├─ App
│  ├─ AppNavigationController
│  ├─ SaveManager
│  ├─ TaskRepositoryHost
│  └─ MultiSpaceController
├─ ARCamera
├─ ImageTargets
├─ ScreenSpaceCanvas
│  ├─ ARPage
│  │  ├─ RecognitionStatus
│  │  └─ ARTaskControls
│  ├─ TasksPage
│  │  ├─ FilterBar
│  │  ├─ TaskScrollView
│  │  └─ AddTaskButton
│  ├─ TaskEditorModal
│  │  ├─ TaskNameInput
│  │  ├─ LocationDropdown
│  │  ├─ DueDateControls
│  │  └─ SaveCancelButtons
│  └─ BottomNavigation
│     ├─ ARButton
│     └─ TasksButton
└─ EventSystem
```

TasksページはARページと別のGameObjectルートにし、両ページのUIが重なってRaycastを奪わない構造にする。非表示ページは`SetActive(false)`または`CanvasGroup`で完全に入力対象外へする。

## 9. ユーザーフロー

### 9.1 マーカーなしでタスクを追加

1. Tasksページを開く
2. `Add Task`を押す
3. タスク名を入力する
4. Desk／Kitchen／Entranceなどの場所を選ぶ
5. 必要なら期限を設定する
6. 保存する
7. タスクが一覧へ表示される
8. AR配置状態は`Unplaced`として保存される

### 9.2 ARページからタスクを追加

1. マーカーを認識する
2. 認識中の場所を初期選択したTask Editorを開く
3. タスク名と期限を入力する
4. その場で配置する場合はマーカー面をタップする
5. `MarkerLocal`とローカル座標を保存する
6. 後で配置する場合は`Unplaced`として保存する

### 9.3 未配置タスクをARで表示

1. 対応する場所のマーカーを認識する
2. `MarkerLocal`タスクを保存座標へ復元する
3. `Unplaced`タスクを既定の縦並びレイアウトへ表示する
4. ユーザーが再配置操作を行った場合、ローカル座標を保存して`MarkerLocal`へ変更する

### 9.4 Tasksページで管理

1. 全場所のタスクを期限順で表示する
2. フィルターまたは場所名で絞り込む
3. 完了、再開、編集、削除を行う
4. 変更内容を即時保存する
5. ARページにも同じ状態を反映する

## 10. 更新版ロードマップ

### 完了済み

- Phase 2A: Task Pinと表示モデルの分離
- Phase 2B: JSON／PlayerPrefs永続化
- Phase 2C: Desk／Entranceの複数場所対応
- Phase 3A: Raycastとローカル座標による動的配置
- Phase 3B: タスク作成UI
- Phase 3C: 場所別2D一覧と完了状態の同期
- Phase 3D: データ構造Version 2、期限、配置状態、旧データ移行

### Phase 3D: データ構造Version 2と期限（完了: 2026-07-20）

作業:

- `TaskPlacementMode`を追加
- `dueAtUnixTime`を追加
- `TaskData`コンストラクターを更新
- Repositoryの追加／更新APIを実装
- schemaVersion 1から2への移行処理を実装
- 期限の表示用フォーマッターを実装
- EditModeテストを追加

受け入れ条件:

- 期限あり／なしのタスクを保存・復元できる
- 既存のDesk／Entranceタスクが消えない
- 既存タスクが配置済みとして復元される
- 期限超過を正しく計算できる

実装・検証結果:

- `schemaVersion = 2`へ更新
- Version 1の既存タスクを`MarkerLocal`／期限なしへ安全に移行
- 移行前JSONのバックアップと、読み込み失敗時の上書き防止を追加
- 期限付き／未配置タスク追加、全件取得、編集、場所移動、完了再開、削除、再配置APIを追加
- Unityコンパイル成功
- Phase 3Dデータ検証 4件すべて成功

### Phase 3E: マーカー非依存のタスク作成（コード実装完了: 2026-07-20）

作業:

- 実装済みの全場所取得Repository APIを場所選択UIへ接続
- `LocationPickerView`を実装
- `TaskEditorView`を共通化
- 現在マーカーが見えていなくても場所を選択して保存可能にする
- `Unplaced`タスクの保存を実装
- 場所未登録時の空状態と場所作成導線を追加

受け入れ条件:

- カメラにマーカーが映っていなくてもタスクを作成できる
- DeskとEntranceを明示的に選び分けられる
- 選択した場所にだけタスクが所属する
- AR座標がないタスクでも一覧から確認・編集・完了できる

実装・検証結果:

- シーンに設定されたDesk／Entranceを、マーカー認識前に場所として事前登録
- `LocationPickerView`で場所一覧を選択可能
- `TaskEditorView`でタスク名、場所、期限日、期限時刻を入力可能
- `Save Task`で`Unplaced`タスクとして保存
- 選択場所のマーカー認識中のみ`Place in AR`を有効化
- 既存の配置済みタスク作成フローとの互換性を維持
- 未配置タスクはPhase 3GまでAR原点へ生成しない
- `HanaLark/Setup Phase 3E Task Editor`でシーンUIを自動設定可能
- Unityコンパイル成功、Phase 3Eデータ検証3件すべて成功

### Phase 3F: 独立したTasksページ（4〜6日）

作業:

- `AppNavigationController`を実装
- AR／Tasksの下部ナビゲーションを作成
- 全場所横断の`GlobalTaskListView`を実装
- タスク項目Prefabを作成
- 期限、場所、期限超過を表示
- All／Today／Upcoming／No Due Date／Completedを実装
- 完了、再開、編集、削除を実装
- 縦長画面とSafe Areaへ対応

受け入れ条件:

- ARページとTasksページを相互に移動できる
- Tasksページではカメラやマーカーに依存せず全タスクを確認できる
- 期限順とフィルター結果が正しい
- 一覧の変更がAR表示にも反映される
- 非表示ページのUIがタップを遮らない

### Phase 3G: 未配置タスクのAR統合（3〜5日）

作業:

- `UnplacedTaskLayout`を実装
- 未配置タスクをマーカー基準の既定位置へ整列
- 再配置操作を追加
- `TaskPlacementController`をEnhanced TouchまたはInput Action方式へ変更
- AR表示とTasks一覧の更新通知を統一

受け入れ条件:

- Tasksページで作ったタスクが対象場所のARに現れる
- 複数の未配置タスクが重ならない
- 配置後にアプリを再起動しても同じ位置へ復元される
- マウスとスマホタッチの両方で配置できる

### Phase 4A: Android実機入力問題の解決（2〜4日、リリース前必須）

現状、Android APKでは画像認識と場所判定は動作するが、UIタップが反応しない端末問題が残っている。機能追加中はいったん保留するが、リリース条件からは外さない。

作業:

- Activity／GameActivityの比較結果を記録
- 画面内入力診断オーバーレイを追加
- Touchscreen、Input Action、EventSystem、Raycast対象を実機画面へ表示
- 端末機種、Android版、Pen／Fold対応を確認
- Input Systemの端末依存問題を切り分け
- Vuforiaが正式対応するUnity 6 LTSで必要に応じて比較

受け入れ条件:

- 対象Android端末でボタン、入力欄、スクロール、AR配置が操作できる
- Editorと実機で同じ操作結果になる
- 入力不能時に原因を画面上の情報で特定できる

### Phase 4B: 実機UXとリリース準備（1〜2週間）

作業:

- Android／iOSビルド
- Safe Area、縦長画面、キーボード表示への対応
- 期限表示と一覧密度の調整
- AR文字サイズ、距離、視差、重なりの調整
- カメラ停止／継続によるバッテリー比較
- 数日間の生活空間テスト

受け入れ条件:

- Desk、Kitchen、Entranceなど3場所以上で継続利用できる
- 期限付きタスクを一覧とARの両方で正しく確認できる
- 1.5〜2mから主要なARタスクを読める
- 30分連続使用で致命的な発熱、クラッシュ、データ損失がない

## 11. テスト計画

### 11.1 EditMode

- Version 1から2へのデータ移行
- 期限あり／なしのJSON往復
- UTCとローカル時刻の変換
- 今日、将来、期限超過の判定
- 期限順ソート
- 場所変更時のタスク移動
- `Unplaced`と`MarkerLocal`の保存・復元
- 完了、再開、編集、削除

### 11.2 PlayMode

- AR／Tasksページ切り替え
- 非表示ページがRaycastを奪わないこと
- マーカーなしでのタスク作成
- 場所選択内容の反映
- フィルター切り替え
- 一覧とARの完了状態同期
- 未配置タスクの自動整列
- 再配置後の座標保存

### 11.3 実機

- 通常スマホのタップ、入力、スクロール
- 20:9以上の縦長画面
- Safe Areaとノッチ
- ソフトウェアキーボード表示中のレイアウト
- アプリ中断／再開後の保存
- タイムゾーン変更、日付変更、期限超過
- マーカー認識中／未認識中のページ遷移

## 12. リスクと対策

| リスク | 影響 | 対策 |
|---|---|---|
| 旧JSONに新フィールドがない | タスク消失、配置状態の誤判定 | schemaVersion 2移行処理と移行テスト |
| 日付だけの期限が時差でずれる | 日付表示の不一致 | 保存はUTC、入力と表示はローカル時刻 |
| 未配置タスクがAR上で重なる | 読めない | 既定レイアウトと最大表示数を設定 |
| TasksページとARページが重なる | タップ不能 | ページルート単位で入力対象外にする |
| 一覧更新とAR表示が不一致 | 完了済みタスクが残る | Repository更新イベントを単一の情報源にする |
| 場所名変更でタスクを失う | データ不整合 | `displayName`ではなく`spaceId`を主キーにする |
| マーカー未登録場所はAR表示できない | ユーザーの混乱 | 一覧に`AR not linked`を表示し、後から紐付け可能にする |
| Androidタッチ無反応 | 実機利用不能 | Phase 4Aをリリース前の必須ゲートにする |
| Unity 6000.2とVuforiaの互換性 | 端末依存不具合 | Unity 6 LTSで比較可能な状態を維持する |

## 13. 開発分担

### Codex側

- データモデルVersion 2
- セーブデータ移行
- Repository API
- 期限計算とソート
- ナビゲーションと画面ロジック
- タスク一覧、場所選択、編集UI用スクリプト
- 未配置タスクのARレイアウト
- 自動テスト
- 実装計画書の更新

### ユーザー側

- Unity Editor上での最終的な見た目、余白、色、文字サイズの確認
- Date／Location入力UIの操作感確認
- Desk／Entranceマーカーを使った体験確認
- Android実機へのAPKインストールと結果報告
- 期限表示、一覧順、AR配置のUX判断

Inspector設定やPrefab接続が必要な場合は、Codexが対象GameObject、Component、設定値を明示する。

## 14. 次の着手順

次はPhase 3Eから開始する。

1. Repositoryの場所一覧をUI向けモデルへ変換する
2. `LocationPickerView`を実装する
3. 既存のTask Composerを共通`TaskEditorView`へ拡張する
4. タスク名、場所、期限を入力できるようにする
5. マーカー未認識時は`Unplaced`として保存する
6. ARページから開いた場合は認識中の場所を初期選択する
7. マーカーなしでDesk／Entranceへ追加できることを確認する

Phase 3Eでは、現在のAR配置フローを残したまま、タスク作成とマーカー認識の依存を外す。

## 15. 完了の定義

本計画の完了条件は以下とする。

- タスク名、場所、期限を保存・編集できる
- マーカーを映していなくても場所を選択してタスクを作成できる
- ARとは別のTasksページですべてのタスクを確認できる
- 一覧とARで完了状態、期限、場所が一致する
- 未配置タスクを対象場所のARで確認し、任意位置へ再配置できる
- 旧セーブデータを破壊せずVersion 2へ移行できる
- Android実機でタップ、入力、スクロール、AR配置が動作する
- アプリ再起動後も期限、場所、完了状態、AR位置が復元される
