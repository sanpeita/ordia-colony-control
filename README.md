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

## 2027-01-02 改修（8点：区画・壁・ワイヤーフレーム・無酸素域・派手化・物理シャッター・SOL・Tripo）

| # | 依頼 | 実装（実測値） |
|---|---|---|
| 1 | 2F/3Fが地上から見えないよう壁を高く | 外周壁 **6m → 10.5m**（旧6m線にギャラリートリム）。加えて **L1/L2 を部屋として完全に囲い込み**：L1はデッキ上の壁 2.8→5.4m＋スラブ下スカート 0→2.4m（西面だけ地上トンネル開口）、L2は 4.4→7.2m＋スカート 0→4.0m（南のランプ下だけ開口）。古いパラペット（1.05m）と欄干12本は撤去 |
| 2 | 各エリアを区画に区切る | 5.5m の仕切り壁＋2.8m ゲート（まぐさ付き）で **4区画**：INGRESS（南）/ CENTRAL（中央=L1・A/C・C1/C4）/ CONTROL（西=L2・D/C5/C6・ランプ）/ POWER（東=B・C2）。ゲートは H1 の3つ（西 x -21.5..-18.4 / 中央 x -4..4 / 東 x 15..19.5）、V_W（x=-7.5, z 13..16.5）、V_E（x=13.25, z -8..-4.5 と z 18.6..22）。側扉4か所に Tripo `sector_gate` アーチ。**区画壁はゾーン効果を遮蔽**（火災・冷凍・無酸素の判定に Linecast のLOSを追加） |
| 3 | 壁の向こうのエージェントロボをワイヤーフレーム表示 | `AgentWireGhost.cs`。Tripo メッシュの三角形から重複辺を除き LINE トポロジのワイヤーメッシュを生成、カメラ→ロボの Linecast が遮蔽された時だけ `Ordia/Fx`（ZTest Always・加算）で重ね描き。ロボのアクセント色（FILLA青/TERRA橙/LUNA紫/SOL琥珀）。ネームタグは従来通り |
| 4 | 無酸素空間がわかりづらい | `HazardZoneFx.cs` を C4 に追加（zoneRadius+0.25、高さ2.3）：半透明紫の円筒ハス＋床の靄＋脈動する境界リング＋拡散パルスリング＋浮遊片18＋紫ライト。HUDに点滅タグ `NO OXYGEN ZONE - KEEP OUT`、C4入口に Tripo `hazard_o2_sign` |
| 5 | 波及を全体的にわかりやすく派手に | `IncidentFx` に big モード：粒 14→26、サイズ増、**加算発光マテリアル**、**光柱（高さ9.5m）**、拡散リング2枚＋境界リング、光源 1.9倍。HUD：発症時に赤枠フラッシュ＋`CASCADE ALERT // C2 FIRE` を3.4秒、画面外の波及へ赤バッジ＋距離表示。波及ラインは太さ 0.14→据置のまま矢印と色は従来 |
| 6 | シャッターは通路内に物理的に降ろす | `ShutterDoor.cs`：L2ランプ入口 (x -13, z 9.2) にガイドレール付きの8枚スラット・シャッター（幅3.9m×高さ3.0m、格納時は上部へ2.95m後退）。C3発症で **0.9秒かけて降下**（着地バウンス）、`BoxCollider`＋`NavMeshObstacle(carve)` でプレイヤーとエージェント双方を実遮蔽、解決で上昇。C3マーカーは入口前 (-13, 0.05, 11.2) へ移動。上部に Tripo `shutter_housing` |
| 7 | SOLの居場所がわからない／待機場所 | 入口ホール東 (8.5, 0, -18.2) に **SOL 待機ベイ**（パッド・背面パネル・支柱・アンバー灯・点光源・HUDタグ `SOL STANDBY BAY`）。SOL は隠さず常にベイに立ち、HUD左のAGENT ROBOTS欄にも常時表示。45秒で出動（CP40）、60秒稼働後にベイへ帰投。見た目は Tripo `agent_sol`（旧 `agent_temp` は存在せずグレーボックスのままだった） |
| 8 | モデリングは Tripo MCP（H3.5→リトポ） | `agent_sol` / `shutter_housing` / `hazard_o2_sign` / `sector_gate` の4点を **H3.5（v3.5-20261108）→ smart low-poly（do_bake）→ FBX embedded export** で生成。IDとtri数は `docs/tripo-evidence-2027-01-02.md` |

追加ログ: `ORDIA_SHUTTER: lowering at …` / `ORDIA_SHUTTER: raising` / `ORDIA_SOL: deployed from standby bay to …` / `ORDIA_SOL: shift over, returning to standby bay` / `ORDIA_WIRE: ghost built for <name> meshes=N` / `ORDIA_LAYOUT: outerWallH=10.5 partitionH=5.5 gateH=2.8; L1roomTop=5.40 L2roomTop=7.20; shutter=(-13,0,9.2); solBay=(8.5, 0.0, -18.2)`

検証（実測）:
- `BatchValidateAll` → `ORDIA_T4_VALIDATION: PASS / VALIDATE_ONLY`（`Logs/validate-2027-01-02c.log`）
- レイアウト静止画10枚（`OrdiaT4ScenePreview.BatchCaptureLayout`、`Logs/preview-layout-2.log` / `D:/ToolProjects/tmp/t4-layout-preview/`）。地上から2F/3Fデッキが見えない、4区画＋ゲート、壁越しワイヤーフレーム、シャッター閉、無酸素域の円筒ハズ、SOLベイを目視確認
- プレイモード自動検証（`OrdiaT4PlayTest`、`ORDIA_PLAYTEST=1`、`Logs/playtest-2027-01-02c.log`）: 全10サイトの NavMesh 経路が **PathComplete**（D/C5/C6 の L2 も含む）、C3強制発症→ `SHUTTER closed=True panelY=0.00 blocker=True`、FILLA/TERRA/LUNA が区画ゲート経由で A/B/C に到着（t37 で FILLA A Walking/86%, LUNA C 63%）、45秒で SOL がベイから出動（t48 SOL EnRoute (-3.1,0.1,-14.5) target=D）
- WebGL ビルド再生成 PASS（`Logs/build-webgl-2027-01-02b.log`）：`ORDIA_T4_BUILD_WEBGL: PASS / sizeMB=59.6`（data 54.6MB / wasm 7.7MB / loader 119KB）。ブラウザ実機（`http.server 8143` + CDP、1280x800）：タイトル→Enter→SPAWN→W歩行でゲート通過、HUD の `エージェントロボ` に **SOL が常時表示（待機/担当なし）**、C3発症時に赤枠フラッシュ＋`波及警報 // C3 非常シャッター`、画面外波及の赤バッジ（`C3 非常シャッター 18m` 等）、無酸素域の紫ハスが局所表示されることを実機スクショで確認（`D:/ToolProjects/tmp/t4-webgl-2027-01-02/`）。旧ビルドは `Builds/WebGL_20270101_backup` に退避
- 実機で見つけて直した点: 無酸素域の見た目シェルが押し戻し境界より外側（+0.25m）にあり、境界に立つと紫の膜が画面全体を覆った → シェル半径を `zoneRadius - 0.25`、アルファ 0.20→0.15 に下げて再ビルドで解消
- 既知の挙動: シャッターが閉まっている間、SOL は D へ行けず EnRoute のままデッキ下付近で待機（`AgentMachine` の到着判定に高さ差 <1.5m を要求して「デッキ下で到着扱い」を防止）。プレイヤーが C3 をレンチで解決すれば通れる
## 2027-01-03 改修（スロープの通路化・ゲート向き・コンソールエラー・当たり判定・小物10個）

| 指摘 | 実装（実測値） |
|---|---|
| スロープの壁を高くして天井を設けて通路化 | `AddRampCorridor()`：RampL1 / RampL2 にスロープと同ピッチで回転した**側壁（厚0.4・地上まで伸ばす）＋天井スラブ（厚0.25）**、天井縁にアンバーライン、内部灯2灯。内幅3.8m・垂直クリアランス L1≒2.28m / L2≒2.34m（L1まぐさ5.15・L2まぐさ6.9に収まる）。旧0.9mカーブ（RampKerbL1/L2）は撤去。シャッターはトンネルに収まる**幅3.3m×高さ2.4m**（ハウジング y=5.25）に変更 |
| ゲート的プロップの向きズレ | `sector_gate` の間口は yaw0 で Z 方向。**x=const 壁（V_W・V_E の3本）を yaw 0**、z=const 壁（H1 西ゲート）は yaw 90 へ修正（前版は3本が90°ずれて壁を突き抜けていた） |
| 終了時コンソールエラー `isReadable is false` | `ModelImporter.isReadable = true` を全 FBX 36本へ適用（`OrdiaT4TripoImport.BatchMakeReadable` / `Logs/readable-2027-01-02.log`）＋`BuildWireMesh` は非Readable/例外で null 返し。さらに WebGL 実行時の `class 'CapsuleCollider' doesn't exist!`（`CreatePrimitive(Cylinder)` が実行時に CapsuleCollider を要求）を**円柱の自前メッシュ化**＋`Assets/link.xml`（Box/Sphere/Capsule/MeshCollider を preserve）で解消 → 新ビルドで **error系コンソールログ 0件** |
| プロップに当たり判定 | `OrdiaT4StageBuilder.AddFitCollider()`（見た目 bounds → visual ローカルの AABB、XZ 0.88倍）を `AddEnvProp` 全件と起点インシデントモデルへ適用。**ゲートアーチ4本のみ collider 無し**（AABB だと開口が塞がり NavMesh が PathPartial になったため） |
| 情景小物 +10個（区画の特色） | `AddSectorProps()`：INGRESS=`prop_locker`(-8.6,-20.6)/`stage_crates`(-14.2,-18.4)/`stage_console`(-18.4,-20.4)、CENTRAL=`prop_planter`(5.6,21.0)/`oxygen_tank`(-2.6,16.2)/`stage_pipes`(-3.0,20.2)、CONTROL(L2)=`prop_server_rack`×2(-17.0,-3.2/-6.6)、POWER=`prop_generator`×2(20.0,5.0/-7.0)。新規 Tripo 4点は H3.5→リトポ（`docs/tripo-evidence-2027-01-03.md`） |

検証（実測）:
- `BatchValidateAll` → `ORDIA_T4_VALIDATION: PASS`（`Logs/validate-2027-01-03.log`）
- プレビュー18枚（`Logs/preview-layout-4.log` / `D:/ToolProjects/tmp/t4-layout-preview2/`・`3/`）：L2通路の入口と内部（側壁＋天井＋照明で完全閉鎖）、L1通路入口、V_Wアーチ整列、シャッターが通路を完全に塞ぐ、小物3区画が床上に接地、SOLパッドの円柱メッシュ正常
- プレイモード自動検証（`Logs/playtest-2027-01-03b.log`）：**全10サイト PathComplete**（当たり判定追加後も）、C3強制発症→ `SHUTTER closed=True panelY=0.00 blocker=True`、SOL 45秒出動、FILLA/TERRA/LUNA 到着
- WebGL 再ビルド PASS（`Logs/build-webgl-2027-01-03b.log`、sizeMB=65.8）。ブラウザ実機（`http.server 8145` + CDP、`D:/ToolProjects/tmp/t4-webgl-2027-01-03/`）：世界描画・HUD・C1警報を確認、**コンソールの error/exception ログ 0件**

## 2027-01-04 改修（無酸素侵入バグ・壁装飾・司令室・ルームランナー・小物+20・天井化）

| 指摘 | 実装（実測値） |
|---|---|
| 無酸素発生時に入れてしまう | 原因：ゾーン効果のLOS判定が**プロップの当たり判定**まで遮蔽扱いにしていた（前回コライダー追加の副作用で、柱・タンクの陰で押し戻しがスキップ）。`IsSightBlocker()` を追加し、遮るのは Stage 直下の壁・構造物（Wall/H1_/VW_/VE_/L1Room/L2Room/L1Skirt/L2Skirt/RampL*_Cor/PlatformL*）だけに限定。プレイ検証：C4中心 (2,0.1,12) へテレポート→次チェックで (2.00,0.10,7.10) distXZ=4.90 **pushedOut=True** |
| 壁の情景装飾 | `AddWallDecor()`：外周4面に配管2本（自前円柱メッシュ）＋巾木＋壁パネル7枚/面＋導管＋上部ハイライト発光ストリップ(y=8.15)。H1/V_W/V_E に巾木・パネル、ゲート/ドア上にアンバーのライン灯（`AddGlowBar`） |
| スタート地点を司令室に | `AddCommandRoom()`：司令卓 `prop_command_table`×2、`workstation`、ケーブルリール、壁モニタ `prop_wall_screen` 計6枚（メインゲート上1・H1南面4（z=-11.88）・南壁大型1）。区画名を `COMMAND ROOM / 司令室` に変更 |
| ルームランナー | `prop_treadmill` (4.4,0,-18.3)。踏んでいる間（±1.25×±1.6・y±0.8）**CP充填 ×3**（`ComputeRegenMulOnTreadmill=3`）。HUD `ENERGY RUNNER - CP FILL x3`、ワールドタグ `ENERGY RUNNER` |
| 情景プロップ +20個 | `AddWorldProps()`：INGRESS3 / WEST3 / CONTROL(L2)2 / POWER4 / CENTRAL地上4 / CENTRAL(L1)2 / CENTRAL北1 / WEST北1（cable_spool・crates・comm_antenna・pipes・console で構成）。新規 Tripo 4点は H3.5→リトポ（`docs/tripo-evidence-2027-01-04.md`） |
| skybox廃止＋天井 | `RenderSettings.skybox=null`・カメラ SolidColor。`AddCeiling()`：外壁頂部 y=10.5 に密閉デッキ(46.6角)＋パネル4＋リブ7(X,6.6間隔)＋梁5(Z,8.8間隔)＋天井発光ストリップ4＋点光源4(range32)。fog 22→72m、ambient 0.30/0.36/0.46 |

検証（実測）:
- `BatchValidateAll` PASS（`Logs/validate-2027-01-04.log`）
- プレビュー22枚（`D:/ToolProjects/tmp/t4-layout-preview4/`）：天井は完全密閉（空なし・リブ/梁/発光ストリップ）、ランナーが正縮尺で床上に接地、司令卓・壁モニタ配置確認
- プレイ検証（`Logs/playtest-2027-01-04a.log`）：**全10サイト PathComplete**、C4押し戻し pushedOut=True、`SHUTTER closed=True panelY=0.00 blocker=True`、SOL 45秒出動
- WebGL 再ビルド PASS（`Logs/build-webgl-2027-01-04c.log`、sizeMB=71.4）。ブラウザ実機（`http.server 8147` + CDP、`D:/ToolProjects/tmp/t4-webgl-2027-01-04/`）：天井・壁装飾・HUD表示、**コンソール error/exception 0件**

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
