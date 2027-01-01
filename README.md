# Ordia T4 — Operational Test Sector 04 (Tripothon S1.5 Game Jam 作業場所)

T4 は Tripothon S1.5（Chapter Zero）向けの**新規プロジェクト**。`D:\ToolProjects\ordia-t4` が作業場所。
T1〜T3（Vault / `vtuber-ted-project-ordia-unity-*` worktree）とはコードを共有しない独立プロジェクト。

## 現在地（2026-12-31 マルコス実測）

- **公開リポジトリ**：https://github.com/sanpeita/ordia-colony-control （public。Library/Builds/Logs/Data と内部メモは .gitignore 済み）

- **エディタ**：Unity 6000.7.0f1 / URP 17.7.0。`BatchValidateAll` → `ORDIA_T4_VALIDATION: PASS / VALIDATE_ONLY`（12/31 実測）。
- **シーン**：`Assets/Scenes/OrdiaT4.unity`（ライト＋`OrdiaT4App`）。実行時生成方式で v0.2 仕様が全部入り。
- **アセット**：Tripo prefab 12点（agent_filla/terra/luna/sola ＋ 環境8点）、FBX 12点、STL 4点。
  本人作ロボ `tripo_convert_adf36a25-…fbx` は保留のまま残置（未差し替え）。
- **WebGL**：**6000.7.0f1 でビルド成功（12/31、33.3MB）**。`Builds/WebGL` は 6000.7 版、Day3 の 6000.6 版は `Builds/WebGL_day3_20261218` に退避。
  12/31 に http.server + ブラウザで実測：タイトル→Enter で開始→HUD（B RESOLVED / C WORKING 85% / D EN ROUTE SOL-TEMP、C1〜C6 遷移）まで動く。
  タイトル画面は Day3 ビルドとピクセル一致（平均差 0.01）＝見た目の退行なし。Tripo prefab 12点すべて `Resources.Load` 成功・FitHeight スケール正常（`[ORDIA_VIS]` ログで実測）。
- **WebGL モジュール**：6000.7.0f1 に `webgl` を導入済み（12/31、DL 1.09GB／展開 5.87GB）。`BatchBuildWebGL` の版ガードは 6000.6.x / 6000.7.x を許容、`webGLDecompressionFallback: 1`。
- **UI（2026-12-31 追加、WebGL 実機確認済み）**：`Tab` 設定パネル（開いている間は入力オフ＋タイマー停止）／`L` で JP/EN 切替（文字列は `OrdiaT4Loc` に集約、初期言語はシステム言語）／Noto Sans JP Regular・Bold を `Assets/OrdiaT4/Resources/Fonts/` に同梱（SIL OFL）／波及ラインに三角形の矢印2個（起点→波及先、カメラ向きビルボード、ラインと同色）／エージェントロボの頭上に名前タグ（FILLA / TERRA / LUNA / SOL-TEMP）。WebGL ビルドは 40.2MB（フォント +約7MB）。
- **2027-01-01 改訂（4点）**：①エージェントロボの浮きを解消（ドック y=1.2→0、`IncidentSite.StandPoint` を `+up*1.5` から **レイで実測した地面の立ち位置**へ。`ComputeStandPoint` が中心方向へ 1.4m オフセットし、段差 ±0.75m 以内の候補を8方向から選ぶ）②移動は **Transform の直線 MoveTowards（NavMesh 未使用）**＝障害物は貫通する（現状仕様）③アイテムパッド上に名前タグ（黄色）、`Tab` で 設定→インベントリ→閉じる を循環（`[1]`/`[2]`/`←→`/`Q E` でも切替）、インベントリに所持3枠と全6種の効果一覧 ④右上リストの文字を拡大（`fs = max(16, Screen.h/40)`、ルートは _label 16px、パネル幅 400px）
- **2027-01-01 追加改訂（6点）**：
  - **NavMesh 導入**：`BuildNavMesh()` がステージの PhysicsCollider からランタイムでベイク（`NavMeshBuilder.CollectSources` → `BuildNavMeshData` → `NavMesh.AddNavMeshData`、agent radius .45 / height 1.7 / slope 45 / climb .5、built-in AI モジュールのみ・パッケージ不要）。`AgentMachine` は `NavMeshAgent` に置換（`SetDestination`、到着は remainingDistance<=1.0、回転は手動 Slerp、NavMesh が無い時は旧 MoveTowards にフォールバック）。ボブは visual 子の localPosition に移動。
  - **アイテム取得は [E]**：近く（2.2m・高低差2.5m以内）のパッドに `[E] <名前> を取得` プロンプト → E で取得。満杯時は「インベントリ満杯」バナー。自動取得は廃止。
  - **階層の明示**：インシデントを `[L0]（地上）/ [L1]（PlatformL1, 2.2m）/ [L2]（PlatformL2, 4.4m）` で表示（HUD右リスト・カスケード行・ワールドタグ）。高所マーカーには床まで伸びる縦線（LevelShaft）と床面リングを追加。
  - **タイトル画面のシミュレーション停止**：`AgentMachine.SimulationRunning` を Title/結果画面で false にし、初回出動は `StartRun()` で実行。Space キーは開始トリガーから外した（Enter かクリックのみ）。
  - **Tripo 新アセット12点**（`docs/tripo-evidence-2027-01-01.md` に task_id/model_id/export 記録）：アイテム6点 `item_extinguisher / item_coldsuit / item_oxygen / item_wrench / item_cardkey / item_energycan`、ステージ6点 `stage_pillar / stage_railing / stage_console / stage_pipes / stage_gantry / stage_crates`。`Assets/Resources/Generated/*.fbx` → `OrdiaT4TripoImport.BatchImport`（env `ORDIA_IMPORT_KEYS`）で `Resources/Tripo/<key>.prefab` 化。
  - アイテムパッドは Tripo prefab を 0.6m 高で表示し 45°/s で回転、名前タグ付き。ステージは支柱8本・手すり12本・コンソール・配管4本・ガントリー・クレート3組を追加（**コライダーなしの装飾**なのでゲーム進行には影響しない）。
  - ワールドタグは右上HUD領域と重ならないよう `tagBlock` で除外。
- **2027-01-01 夜改訂（設計: Kimi / 実装: DeepSeek Flash / 検証: MiniMax）**：設計書は `docs/design-2027-01-01-kimi.md`。
  - **PlatformL1 を 2.2→2.8m 上面**（下面 2.4m、身長1.8＋余裕 0.6）に上げて下を通れるように。RampL1 は center(6,1.27,5.5) size(4,0.3,6.0)（勾配 28.8°維持）。L1 のマーカー C/C1 は y=2.85、L1 上/下の装飾物も +0.6（支柱 2.45、手すり 2.8、L1Box 3.4、ガントリー 5.5）。
  - **起点中心の Tripo モデル4点**：`incident_pump_a`(A,1.4m) / `incident_panel_b`(B,1.8m, yaw180) / `incident_vent_c`(C,1.0m) / `incident_console_d`(D,1.3m, yaw90)。マーカーの円柱は Tripo モデルに置換、ビーコンは頭上（H+0.35）に残す。
  - **起点エリア演出4点**：`fx_coolant_spill_a` / `fx_scorch_b` / `fx_broken_duct_c` / `fx_cable_bundle_d` を StandPoint と逆側（外側 1.3〜1.6m）に、フットプリント基準で拡縮（`GroundPropVisual`、底面を床に合わせる）。コライダー無し。
  - **スカイボックス**：`Assets/Resources/Sky/colony_equirect.png`（2048x1024, ComfyUI SDXL 生成＋PIL で色相/彩度/継ぎ目/上下フェード処理）→ `Sky/ColonySkybox.mat`（Skybox/Panoramic, LatLong 360, Clamp, Always Included Shaders 追加）→ `RenderSettings.skybox`。巨大閉域（メガストラクチャー）の内部・円天井リングの遠景。
  - デバッグログ：`ORDIA_LAYOUT: PlatformL1 top=2.80 bottom=2.40 …` と `ORDIA_AGENT_ARRIVED: <name> pos=… remaining=… target=…`。
- **未着手**：新規レベル「First Shift」（コード・docs に文字列が出てこない＝骨格はこれから）。
- **git**：このフォルダは public リポジトリ（上記）。大きな変更前は `git status` で戻り先を確認できる。

## コンセプト（うのっち指定 2026-12-15）

- プレイヤーは**Administrator**。**FPS**視点。
- **1プレイ完結**（TGS 試遊想定）。フルオートではなく、プレイヤーの手で1回遊ぶ。**チュートリアルなし**。
- ステージは**立体**（高低差のある 3D 区画）。
- **エージェントマシン3体＋臨時エージェントマシン1体**を活用してステージ内のインシデントを解決する。
- エージェントが力不足の能力は、**プレイヤー（Administrator）がサポート**してインシデント解決を時短できる。
- ステージプロップ・エージェントマシンは **Tripo 製**（無い間はプリミティブのグレーボックスで動く）。

## 現在の実装（v0.2 — 2026-12-15 差し込み済み）

v0.2 で「仮想マルチプレイ体験」仕様を反映：
- **起点インシデント A–D**（冷却材減少・電力負荷増大・換気停止・制御系停止）→ 解決で配下の波及を未然防止
- **波及アクシデント C1–C6**：冷凍庫 / 火災 / シャッター / 無酸素 / システムロック / エージェントマシン停止
- **特攻アイテム 6種・最大3所持**（スポーン前にパッド、Fで使用）：消化器 / 耐寒スーツ / 酸素ボンベ / レンチ / カードキー / エナジー缶
- **波及ライン**：起点→波及先への蛍光アーチ。残り時間で 緑→黄→赤
- **演算余力 COMPUTE（暫定・T0〜T3の流れ）**：初期70/上限100、+0.4/秒回復。出動コスト FILLA20 / TERRA10 / LUNA5 / SOL40。不足なら出動不可→アイテム対応
- HP制（火災で減少、0で ADMIN DOWN）、無酸素は押し戻し、冷凍庫は移動速度×0.35、シャッターはランプのバリア
- エージェント属性：FILLA(低速・高推論)、TERRA(中)、LUNA(高速・低推論)、SOL-TEMP(45秒で出動・60秒稼働)

詳細は `docs/DESIGN.md` の 7 章。

## 環境とレンダーパイプライン（2026-12-17 20:05 時点）

- **Unity 6000.7.0f1（6.7 LTS）/ URP 17.7.0**。エディタは `C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe`。
- T4 は最初から URP。**BRP ではない**。`ProjectSettings/QualitySettings.asset` の `customRenderPipeline` で PC→`PC_RPAsset`、Mobile→`Mobile_RPAsset`（`GraphicsSettings.m_CustomRenderPipeline` は 0 で正常）。
- Built-in RP は Unity 6.5 で非推奨、**6.7 LTS のライフサイクル中はサポート継続**、削除は Unity 7。6.7 化で移行が必要になったわけではない。
- マテリアル: `Assets/OrdiaT4/Resources/Materials/` の14個は URP/Lit または URP/Unlit（12/16 21:12 の6.7アップグレード時に全ファイル書き換え）。Tripo 用 `Assets/OrdiaT4/Resources/Tripo/Materials/agent_{filla,terra,luna,sola}_lit.mat`（URP Lit）を 12/17 16:32 追加、テクスチャ `Tripo/Textures/agent_*/…basecolor.jpg` は 16:42、prefab は 17:18 更新。
- `Assets/Editor/OrdiaT4AgentTools.cs`（12/17 17:15）: Tripo エージェント検証・修復用。メニュー `Ordia/T4/Agents/…`（Diagnose FBX / Capture Preview / Fix Visuals / Verify Prefabs / Capture Cardinal / Probe Lighting）。ゲームロジックは未変更。
- WebGL ビルド: `Builds/WebGL/` を 12/17 18:57 に再生成（`Build/WebGL.data.br` 16.1MB、`WebGL.wasm.br` 6.99MB、`index.html` 6.4KB）。
- 20:05 時点で Unity エディタは終了中。Editor.log の最終は 12/16 22:47（6.7 昇格時のインポート）。

### 未確認（次にやること）

- **6.7 化＋Tripo 差し替え後のマテリアルが見た目どおり生きているかは未検証**。Unity 起動 → `Ordia/T4/Agents/Capture Preview`（または `OrdiaT4AgentTools.BatchCapturePreview`）と `OrdiaT4ProjectBuilder.BatchValidateAll` で、URP Lit の色・発光・Tripo テクスチャ表示を実測する。

## 以前の実装（T4 v0.1 グレーボックス）

- Unity **6000.6.0f1**（URP / WebGL モジュールあり）+ Input System 1.20
- Scene: `Assets/Scenes/OrdiaT4.unity`（`OrdiaT4App` が起動時にステージを実行時構築）
- 実行時コード: `Assets/OrdiaT4/Runtime/`
  - `OrdiaT4App.cs` — 進行管理・支援判定・HUD（OnGUI）・リスタート
  - `PlayerFpsController.cs` — CharacterController FPS（WASD / マウス / Space / Shift）
  - `AgentMachine.cs` — エージェントの飛行移動（ドック→現場→帰投）・状態
  - `IncidentSite.cs` — インシデントの進捗・支援ゲート
  - `OrdiaT4StageBuilder.cs` — マテリアル解決・プリミティブ生成・Tripo プレハブの読込
  - `OrdiaT4Types.cs`
- エディタ: `Assets/OrdiaT4/Editor/OrdiaT4ProjectBuilder.cs`
  - `Ordia.T4.Editor.OrdiaT4ProjectBuilder.BatchPrepareAndValidate`
  - `... BatchValidateAll` / `BatchBuildWindows` / `BatchBuildWebGL`

## ゲームルール（v0.1）

| 項目 | 値 |
| --- | --- |
| セッション | 150秒（`OrdiaT4App.SessionSeconds`） |
| インシデント | 4件（A/B/C/D）。作業量 60/件、進捗50%で**支援ゲート** |
| エージェント3体 | FILLA→A / TERRA→B / LUNA→C に自動出動 |
| 臨時エージェント | SOL-TEMP。45秒経過で出動、D（未割当）へ。稼働60秒 |
| プレイヤー支援 | 現場から半径5m以内で **E 長押し**。ゲート前: 支援メーター2.5秒で突破 / 作業中: 作業速度×2.2 |
| 操作 | WASD / マウス / Space / Shift / E / R(リスタート) / Esc(カーソル) |
| 終了 | 4件解決で SECTOR CLEAR（クリアタイム表示）／150秒で TIME UP |

インシデント位置: A=(10,0,19) / B=(17,0,0) / C=(5,2.2,14) プラットフォーム上 / D=(-13,4.4,-8) ガントリー上。
プレイヤー初期位置 (0,0.3,-17)。

## 2027-01-01 深夜改訂（6点）

| # | 依頼 | 実装 |
|---|---|---|
| 1 | 左上にエージェントロボの名前・担当・ステータス | HUD 左上に `AGENT ROBOTS` パネル。FILLA / TERRA / LUNA（+稼働中の SOL-TEMP）ごとに 名前・担当（`C 冷凍域 [L1]` 等、無しは `担当なし`）・状態（待機 / 現場へ移動中 / 作業中 42% / 帰投中 / 停止 — 要エナジー缶）を色分け表示 |
| 2 | インシデントの事故エフェクト | `IncidentFx.cs` 新規。パーティクルシェーダ/Tripo 依存なしの手続き VFX（発光片14〜12個＋ポイントライト）。系統別：火=立ち昇る炎 / 冷凍・冷却=降る霧 / 無酸素・換気=回るリング / シャッター・電力=散るスパーク / システムロック・制御=瞬くリング。起点4件は常時、波及6件は発症中のみ表示 |
| 3 | 支援・救助で解決したら EN の感謝 | プレイヤーが [E] 支援→起点解決、または [F] アイテムで波及解決・停止ロボ再起動したとき、担当ロボが英語で1言（5種からローテーション）を吹き出し＋ログ `ORDIA_THANKS:` で出す。例 `FILLA: "Thanks, Admin. I couldn't have cleared this one alone."` |
| 4 | 2F/3F と斜面に壁 | PlatformL1（x −1..13, z 8..18, 天面2.8）と PlatformL2（x −18..−8, z −11..1, 天面4.4）の縁に高さ1.05m のパラペット（ランプ口は開口）。RampL1/RampL2 の両側に同じ勾配の側壁（高さ0.9m、x=4.1/7.9 と −14.9/−11.1）。材質 Cover、コライダー有り（通行可はそのまま） |
| 5 | タイトルで D → デバッグ自由歩行 | タイトル画面で D キー。`phase=Playing` だが `elapsed` 停止・インシデント進行/タイマー/押し戻し全部スキップの自由歩行。画面左下に `DEBUG FREE WALK [R] タイトル` バッジ、R でタイトルへ。ログ `ORDIA_DEBUG: free walk mode entered` |
| 6 | 設定画面に「タイトルへ戻る」 | 設定タブに `RETURN TO TITLE / タイトルへ戻る` ボタン（クリック）＋ [T] キー。どちらも `SceneManager.LoadScene` でタイトルへ |

追加ログ: `ORDIA_THANKS: <NAME>: "<line>"` / `ORDIA_DEBUG: free walk mode entered`

## 検証コマンド（PowerShell）

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe'
& $unity -batchmode -nographics -quit -projectPath 'D:\ToolProjects\ordia-t4' `
  -executeMethod Ordia.T4.Editor.OrdiaT4ProjectBuilder.BatchPrepareAndValidate `
  -logFile 'D:\ToolProjects\ordia-t4\Logs\prepare.log'

& $unity -batchmode -nographics -quit -projectPath 'D:\ToolProjects\ordia-t4' `
  -executeMethod Ordia.T4.Editor.OrdiaT4ProjectBuilder.BatchBuildWindows `
  -logFile 'D:\ToolProjects\ordia-t4\Logs\build-win.log'

& $unity -batchmode -nographics -quit -projectPath 'D:\ToolProjects\ordia-t4' `
  -executeMethod Ordia.T4.Editor.OrdiaT4ProjectBuilder.BatchBuildWebGL `
  -logFile 'D:\ToolProjects\ordia-t4\Logs\build-webgl.log'
```

ログに `ORDIA_T4_VALIDATION: PASS` と `Build Finished, Result: Success.` が出れば成功。

## Tripo アセットの差し込み口

- プレハブは `Assets/OrdiaT4/Resources/Tripo/` に置く。
  - `agent_filla` / `agent_terra` / `agent_luna` / `agent_temp`
  - ステージプロップは今のところ未接続（`OrdiaT4StageBuilder.Cube` を置換する形で拡張）
- `OrdiaT4StageBuilder.AgentVisual()` が `Resources.Load<GameObject>("Tripo/<key>")` を試し、無ければプリミティブを生成する。

## ドキュメント

- 設計メモ: `docs/DESIGN.md`
- ビルド: `Builds/Windows/OrdiaT4.exe` / `Builds/WebGL/`
- ログ: `Logs/`
