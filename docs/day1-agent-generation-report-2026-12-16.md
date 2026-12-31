# Tripothon S1.5 Day1 エージェントマシン4体 生成・配置レポート（2026-12-16）

実行者: マルコス / Tripo Studio MCP（OAuth・Studioクレジット） / T4プロジェクト: `D:\ToolProjects\ordia-t4`（Unity 6000.6.0f1、2026-12-15生成の本人プロジェクト）
APIクレジット課金経路は未使用。

## 1. 生成パラメータ（4体共通）

family=hd / model_version=v3.5-20261108 / texture=true / texture_quality=standard / geometry_quality=standard / face_limit=6000（三角のみ＝quad未指定）
プロンプトは指定文をそのまま使用（安定平底指定込み）。アイドル再送なし・失敗なし。

## 2. 生成結果

| アセット | 生成日時 (JST) | 生成秒 | task_id | model_id | 実tri | STL |
| --- | --- | --- | --- | --- | --- | --- |
| agent_filla | 19:58:30 → 19:59:14 | 44s | 01a27e80-f4fe-7663-9e9b-b7aa439269fa | 01a27e81-a246-72fb-a358-8ba24f54522a | 5,888 | 294,484 B |
| agent_terra | 19:58:31 → 19:59:34 | 63s | 01a27e80-f853-779b-ac5f-494b59718d0a | 01a27e81-f25e-7316-9050-a79a47ad063a | 5,768 | 288,484 B |
| agent_luna | 20:00:28 → 20:01:11 | 43s | 01a27e82-c134-7686-a8f0-fb17003f95aa | 01a27e83-6b59-7dcf-b585-d420ca441e1b | 5,844 | 292,284 B |
| agent_sola | 20:00:29 → 20:01:27 | 58s | 01a27e82-c423-7b04-a46d-942856fa0f8a | 01a27e83-a939-7178-bbe5-2bacdf067064 | 5,712 | 285,684 B |

### FBX / STL エクスポート（format=fbx, texture_packaging=embedded, fbx_preset=blender / 別タスクで format=stl）

| アセット | FBX task / export_id | FBX サイズ | STL task / export_id |
| --- | --- | --- | --- |
| agent_filla | `01a27e82-f0fb-7579-9982-dc715715d052` / `01a27e83-0631-7e78-9f24-59cf03873629` | 1,021,804 B | `01a27e84-ee08-7d19-8274-d90f5e06e7ce` / `01a27e84-fe56-7d06-ad53-64e198c34787` |
| agent_terra | `01a27e82-f37a-7dbf-9149-6ecf9f666f5e` / `01a27e83-01b7-7262-b23b-2590b1cc29fa` | 787,820 B | `01a27e84-f027-7a57-acb9-ccf04ab34f8d` / `01a27e85-042e-757e-82cb-8b95d01f68d6` |
| agent_luna | `01a27e84-ea3a-7a41-be34-acdb826281d0` / `01a27e84-f9c0-7f0a-a04d-a9a7f4fb9bb3` | 812,956 B | `01a27e85-8714-7b8a-90dd-a9bb8edd71bc` / `01a27e85-93a1-76b7-af05-1bde5a77e2bc` |
| agent_sola | `01a27e84-ec13-755d-bbf7-c27349b05024` / `01a27e84-fc8f-7291-9c8d-7ca32e091195` | 899,228 B | `01a27e85-89da-7c38-a4c9-38ed9184bf6b` / `01a27e85-9e31-72e8-8d81-c358f0cad17f` |

STL書き出しで追加クレジット請求・拒否は発生しなかった（4本とも success、追加クレジットの有無は残高照会手段がないため未確認）。

## 3. 配置先

`D:\ToolProjects\ordia-t4\Assets\Resources\Generated\`
- agent_filla.fbx / .stl, agent_terra.fbx / .stl, agent_luna.fbx / .stl, agent_sola.fbx / .stl（8ファイル）
- FBXはすべて `Kaydara FBX Binary` ヘッダ確認済み、STLはバイナリヘッダと tri 数整合確認済み。

### STLの形状チェック（印刷流用の下見）
- 4体とも **境界エッジ0 / 非多様体0（watertight）**
- 寸法（単位なし・高さで正規化）:
  - filla 0.1865 × 0.4220 × 1.0000（細身・背が高い）
  - terra 0.4857 × 1.0000 × 0.9376（幅広・低め）
  - luna 0.4194 × 0.4198 × 1.0000（腰リングを含む）
  - sola 0.4198 × 0.7142 × 1.0000（頭が大きく幅広）
- 足元は z=0 に接地（底面がフラット）。

## 4. クレジット・Studioリンク

- **消費クレジット: 未確認**。MCPに残高照会ツールが無く、TV（26,018）との差分も取れない。想定は 30cr×4＝**120cr**（text_to_model 4回）＋ export 8回（FBX4・STL4）。**大きく超えた兆候は無し**（全タスク success、リトライ・追加生成なし）。
- **Studioリンク（プロジェクトURL）: 発行されない**。MCP経由生成物は Studio のWebアセットライブラリに出ないため、識別子は model_id のみ。

## 5. 4体の見た目（Blenderヘッドレスレンダー + 目視）

- agent_filla: 細長い紺×白の胴・頭頂の垂直アンテナ・胸のシアン光線・各関節の装甲。正面・背面とも破綻なし。
- agent_terra: 頑丈な胴・幅広の箱状足・ティール＋スレートのパネル。アンテナが頭頂ではなく肩から斜め上に出ている（プロンプト未指定のため許容範囲）。
- agent_luna: 淡いアイスブルーの胸パネル＋腰のリング。リングが腕の前後をまたぐ位置にあり、腕との前後関係がやや不明瞭（プロンプト由来）。足元に平らな台座。
- agent_sola: 大きなセンサードーム頭＋琥珀の横長バンド＋琥珀/濃灰パネル。短いアンテナは左上に1本のみ見える（「antenna array」は本数として再現されず）。左右の耳状部品あり。

## 6. WebGLビルド（仮差し替え）

1. 実行時ローダが `Resources.Load<GameObject>("Tripo/" + key)` を読むため、`Assets/Resources/Generated/*.fbx` から **`Assets/OrdiaT4/Resources/Tripo/{agent_filla,agent_terra,agent_luna,agent_sola}.prefab`** を作成（Editorスクリプト `Assets/OrdiaT4/Editor/OrdiaT4GeneratedPrefabs.cs`、`ORDIA_T4_GEN_PREFABS: PASS`）。
2. `OrdiaT4ProjectBuilder.BatchBuildWebGL` 実行 → **ORDIA_T4_BUILD_WEBGL: PASS / sizeMB=10.7**（index.html あり、後日15日ビルドの 13MB から縮小）。
3. **見た目スクリーンショットは取得できず**。理由: ローカルhttpサーバ + ブラウザ自動化（browser_harness）でのページ操作が、WebGLページ読み込み中にタイムアウト（CDP Runtime.evaluate / Page.captureScreenshot が応答しない）。Chrome headless も同ページで120秒タイムアウト。サーバログでは index.html / loader.js / framework.js.br までは配信、wasm/data の取得で停止。
   → **画面確認は未実施**。次は実機ブラウザで http://127.0.0.1:8765 を開くか、ビルドしたexeを起動して目視するのが早い。
4. 差し替え前のビルドは `D:\ToolProjects\tmp\ordia-t4-webgl-before-day1`（13MB）に退避済み。

## 7. 既知の課題・判断事項

- **配置先の不整合**: 依頼は `Resources/Generated/` だが、ゲーム側のロードパスは `Resources/Tripo/<key>`（prefab）。今回 Generated にFBX/STLを置き、別途 prefab を作って差し替え確認を実行した。今後は
  - (a) コードのロード先を `Generated/<key>` に変える、または
  - (b) FBXを `OrdiaT4/Resources/Tripo/` に移す
  のどちらかを決める必要がある（現状は (b) の導線として prefab が存在）。
- STL の print 用修正（アンテナ細さ・lunaのリング支柱）は未実施。
- 生成4体のうち terra のアンテナ位置、sola のアンテナ本数はプロンプトの解釈差。
