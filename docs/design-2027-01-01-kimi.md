設計書のみ返します（ツール・ファイル操作なし）。実装者はこの数値をそのままコードに写してください。

══════════════════════════════════════════════
Ordia T4 改訂設計書 (Kimi → DeepSeek Flash 実装 / MiniMax 検証)
対象: D:\ToolProjects\ordia-t4, Unity 6000.7.0f1, URP, WebGL
══════════════════════════════════════════════

1. プラットフォーム修正

方針: PlatformL1 上面を 2.2 → 2.8m に引き上げる（採用案d）。
根拠: 下面 = 2.8 - 0.4 = 2.4m。必要クリアランス = 身長1.8 + skin width 0.08 + 余裕0.52 = 2.40m でちょうど確保。さらに NavMesh エージェント height 1.7 に対し +0.7m の余裕ができる（現行1.8m 下面だと 1.7m エージェントに対し 0.1m しかなく、ベイクのボクセル分解能で PlatformL1 下が歩行不可になり、A の StandPoint が生成されない可能性が高い。A(10,0.05,19) は PlatformL1 南端 z=18 より 1m 外だが、StandPoint は中心方向オフセットのため z<18 側に入りうる）。

変更定数（BuildWorld 内の該当行のみ）:

  対象          現行                          改訂
  PlatformL1    center(6, 2.0, 13)            center(6, 2.6, 13)
                size(14, 0.4, 10) 維持        → 上面2.8 / 下面2.4
  RampL1        center(6, 1.02, 6)            center(6, 1.27, 5.5)
                size(4, 0.3, 4.9)             size(4, 0.3, 6.0)
                Euler(-28.8, 0, 0) 維持

RampL1 計算根拠: 勾配 28.8° 維持で 2.8m 上昇 → 斜面長 2.8/sin28.8 = 5.81m、板厚投影 +0.14 → size z = 6.0。水平投影 6.0×cos28.8 = 5.26m → z 範囲 2.87〜8.13 で上端が PlatformL1 前端 z=8 に 0.13m 食い込み接続。下端 z=2.87（現行3.85 から 0.98m 手前に延長、Ground 内・他構造物と非干渉）。center y = 上面中心 1.4 - 板厚分 0.13 = 1.27。

整合確認（変更不要だが検証必須）:
- 勾配 28.8° < slopeLimit 52° / agentSlope 45° → 歩行・ベイクとも余裕維持
- LevelOf 閾値: <1.0→L0, <3.2→L1, else→L2。新 L1 上面 2.8 は閾値 3.2 に対し余裕 0.4 で L1 判定継続。閾値変更なし
- NavMesh: bounds(0,4,0) size(52,16,52) のまま再ベイクで自動追従。コード変更不要

L1 関連座標の +0.6 更新（表）:

  キー/要素     現行 y        改訂 y
  C マーカー    (5,2.25,14)   (5,2.85,14)
  C1 マーカー   (8,2.25,12)   (8,2.85,12)
  L1Box         現行 y        +0.6（上面に乗る配置なら y=2.85 基準）
  高所マーカー縦線・Lバッジ   マーカー y 追随のため自動（コード変更なし）

無変更: PlatformL2 / RampL2 / C3(斜路) / C5 / C6 / D / ShutterBarrier 発症ロジック。
注意: GantryBox が PlatformL1 に 0.6m 範囲で近接・貫通していないか、実装時にエディタ Play で目視確認。貫通があれば GantryBox 側も +0.6 または縮小で回避し、採用した値をコミットメッセージに記録。

代替案（1行比較）:
- (a) Ground 掘り込み: Ground 厚 0.5m で底が抜ける。却下
- (b) プレイヤー身長 1.6m 化: 目線 1.62 と矛盾、全段差設計に波及。却下
- (c) PlatformL1 に開口: NavMesh/StandPoint 8方向探索が複雑化。却下
- (d) 上面 2.8m 化（採用）: 変更が RampL1 のみに閉じ、閾値・L2 側に無影響


2. 起点中心モデル

共通規約: Tripo hd v3.5、face_limit 5000-6000、texture=true → fbx embedded 1024 → BatchImport → Resources/Tripo/<key>（2段 prefab、子 <key>_mesh に -90°X）。コライダー無し（装飾）。NavMesh は PhysicsColliders 由来のため影響ゼロ、プレイヤー通過も妨げない。配置は現行マーカー位置と同一座標（マーカー＝直す場所＝モデル中心）。

  key                用途           配置座標           想定サイズ WxDxH(m)   英語プロンプト
  incident_pump_a    冷却材低下(A)   (10, 0.05, 19)   1.2 x 1.0 x 1.4      "industrial coolant circulation pump unit, sci-fi facility, heavy metal housing with pipes and valve wheel, hazard stripes, weathered, PBR game asset, single object"
  incident_panel_b   電力負荷(B)     (17, 0.05, 0)    1.4 x 0.5 x 1.8      "sci-fi power distribution cabinet, breaker panel with glowing status indicators and cable conduits, industrial, weathered metal, PBR game asset, single object"
  incident_vent_c    換気停止(C)     (5, 2.85, 14)    1.6 x 1.6 x 1.0      "rooftop ventilation fan unit, sci-fi HVAC with large fan grille and short duct base, weathered metal, PBR game asset, single object"
  incident_console_d 制御系停止(D)   (-13, 4.45, -8)  1.2 x 0.7 x 1.3      "sci-fi control console terminal, angled operator desk with screen and small holographic projector, industrial, PBR game asset, single object"

配置補足: B は回転 Euler(0, 180, 0) で盤面をステージ中心側へ。D も Euler(0, 90, 0) で中心側向き。y は床面基準（モデル原点を底面に揃える。Tripo 出力の原点が中心の場合は import 後に子メッシュを -H/2 ではなく +H/2 側へ補正。いずれにせよ「底面がマーカー y」に統一）。


3. 起点エリア演出

共通規約: 2と同じ Tripo パイプライン。コライダー無し・高さ 0.6m 以下で NavMesh を塞がず、プレイヤー移動の障害にしない。オフセット方向の規則: StandPoint は「マーカーからステージ中心 (0,*,0) 方向へ 1.4m」に来るため、演出物は必ず中心と反対側（外方向）へオフセットし、StandPoint との重なりを回避する。発光色は Tripo テクスチャ内で表現（追加ライト・Emission マテリアルは使わない: WebGL 負荷対策）。

  key                  起点   フットプリント WxDxH(m)   中心からのオフセット   英語プロンプト
  fx_coolant_spill_a   A      2.0 x 1.5 x 0.05        (+0.5, 0, +1.2) 南東側  "shallow puddle of glowing blue-green coolant liquid spilled on metal floor with a small leaking pipe joint, flat decal-like, sci-fi game asset"
  fx_scorch_b          B      1.6 x 1.2 x 0.15        (-1.1, 0, -0.8) 南西側  "burnt scorch mark on metal floor with damaged electrical cable bundle and a small broken junction box, charred, sci-fi game asset"
  fx_broken_duct_c     C      2.2 x 1.0 x 0.6         (-1.3, 0, -0.9) 南西側  "fallen broken ventilation duct segment, bent sheet metal and scattered bolts, low profile debris, sci-fi game asset"
  fx_cable_bundle_d    D      1.8 x 1.4 x 0.3         (+1.1, 0, -1.0) 南東側  "tangled bundle of disconnected thick data cables with connector plugs lying flat on floor, sci-fi game asset"

オフセット検算: 各オフセットの水平距離は 1.30〜1.62m。StandPoint（中心側 1.4m ± 8方向探索 ±0.75m 段差内）とは反対側のため非重複。D では C6 マーカーが D と同座標のため、fx_cable_bundle_d は D/C6 両方の演出を兼ねる（配置は 1 個のみ）。

HUD/視認性: 既存のワールドタグはマーカー位置のまま（モデル頭上 H+0.3m にタグを出している場合は H が変わるため、タグ高さをモデル高さ + 0.3m に追随するよう実装で確認）。


4. スカイボックス

比較（1行ずつ）:
- (a) SDXL equirect 2:1 + Skybox/Panoramic: 現チェックポイントで生成可能、1枚で完結、継ぎ目は後処理で潰せる。採用
- (b) numpy/PIL 手続き生成: 継ぎ目なし・色調完全一致だが絵として弱く没入感不足。フォールバックに留める
- (c) Tripo 巨大構造物: face 5000-6000 上限で「閉域全体」は表現不可、WebGL 描画負荷増。却下
- (d) 6面 cubemap: SDXL 単体で面間の整合が取れず角に破綻。却下

推奨案 (a) の手順:

生成（ComfyUI, WAI-Nsfw-Illustrious-17 / SDXL）:
- プロンプト: "interior view of a colossal cylindrical space colony megastructure, distant habitation rings and massive support struts on the inner surface, hazy industrial atmosphere, dim teal-blue ambient lighting, faint scattered city lights far away, equirectangular panorama, 360 degrees, seamless, no people, sci-fi concept art"
- ネガティブ: "blue sky, clouds, sun, outdoor scenery, ocean, mountains, people, character, text, watermark, logo"
- 1024x512 で生成（SDXL の安定範囲。シードは採用時に記録）

後処理（numpy/PIL）:
1. 左右継ぎ目: 両端 128px を wrap クロスフェードでブレンド
2. 上下極: 上 1/5 と下 1/4 を fogColor(0.05,0.07,0.10) へグラデーションフェード（skybox に fog は掛からないため画像側で溶かす）
3. 色調整合: 全体を fogColor 方向へ 20% ティント + 輝度 multiply 0.75（ambient 0.36/0.42/0.52 の暗めトーンに合わせる）
4. 2048x1024 へ Lanczos リサイズ（遠景のぼけは fog 演出と相性がよく許容）
5. PNG 保存。WebGL サイズ目安: 圧縮後 1〜2MB（35-48MB 予算内）

Unity 側:
1. Assets/Resources/Sky/colony_equirect.png に配置（Texture: sRGB, Wrap=Clamp, Mipmaps 有効）
2. マテリアル Assets/Resources/Sky/ColonySkybox.mat を作成、Shader = "Skybox/Panoramic"、Mapping = Latitude Longitude Layout、Image Type = 360 Degrees、Texture に上記を設定
3. OrdiaT4App.BuildWorld() 内で `RenderSettings.skybox = Resources.Load<Material>("Sky/ColonySkybox");` を RenderSettings 設定ブロックに追加
4. カメラ clearFlags = Skybox（現状維持のはず。確認のみ）
5. WebGL シェーダ同梱: Project Settings > Graphics > Always Included Shaders に Skybox/Panoramic を明示追加（Resources 経由なら通常自動収集されるが、strip によるピンク化防止の保険）
6. fog Linear 28→90 / ambient Flat は現行値のまま（画像側で整合済みのため変更しない）


5. 検証チェックリスト（MiniMax 向け・WebGL 実機）

実装者への前提依頼: 以下のデバッグ出力を入れること。
- Awake 完了時に `Debug.Log($"T4 PlatformL1 bottom={bottomY:F2}")`
- 各 agent 到着時に `Debug.Log($"T4 agent arrived {key} dist={remaining:F2}")`

  #  項目                          合否基準                                        証拠
  1  ビルド                        ビルドログに "Build succeeded"、BatchValidateAll が "VALIDATE: OK"、error 0 件                      ビルドログ保存
  2  PlatformL1 クリアランス       コンソールに "PlatformL1 bottom=2.40"           コンソールのスクショ
  3  A 到達                        プレイヤーが (10,*,19) まで歩行到達、頭をぶつけない。PlatformL1 真下からカメラ上向きで隙間が視認できる      スクショ 2 枚（真下上向き・A 地点）
  4  C4 到達                       (2,*,12) PlatformL1 真下まで歩行到達           スクショ 1 枚
  5  RampL1 登坂                   z≈3 側から歩いて L1 上面 (y=2.8) へ到達。途中で滑り落ちない             スクショ（L1 上から俯瞰）
  6  NavMesh/StandPoint            4 起点すべてで agent が移動完了し dist<0.30。A の agent が PlatformL1 下を通過して停止     コンソール + スクショ
  7  レベルバッジ                  C/C1 が "L1"、D/C5/C6 が "L2" 表示             スクショ
  8  起点モデル 4 件               各マーカー中心 ±0.5m 内に表示、マテリアルがピンクでない                   スクショ 4 枚（各起点）
  9  エリア演出 4 件               各起点の外方向 1.3〜1.7m に配置、agent の StandPoint と非重複、通行阻害なし  スクショ
  10 スカイボックス                青空でないこと。360° 振り返りで明瞭な縦継ぎ目がない。地平線付近が fog 色に溶ける    東西南北 4 方向スクショ
  11 HUD 整合                      右上 HUD と重なるタグ非表示が従来通り機能      スクショ
  12 性能/サイズ                   DevTools で 30fps 以上。.data+.wasm 合計 ≤ 48MB  DevTools 表示 + ファイルサイズ記録

不合格時の扱い: 1〜6 の不合格は実装者へ差し戻し。7〜12 のみの軽微不合格は別タスク化して本線は通してよい（判断はうのっち）。


6. リスクとロールバック

- RampL1 寸法変更でベイク崩壊: NavMesh 再ベイクは Play 前に自動実行。ベイク面が 0 の場合はコンソールに出るため検証 #6 で捕捉。ロールバックは BuildWorld 内 5 行（PlatformL1 center y、RampL1 center/size）を元に戻すだけ → 変更は独立した 1 コミットに閉じ込めること
- GantryBox と PlatformL1 の干渉: 実装時に目視確認。干渉時は GantryBox 側を調整し、値をコミットメッセージに記録
- Tripo 生成失敗・品質不良: 該当 key を既存 item_* prefab の暫定差し替えで先行実装し、後日再生成で差替（コードは key 参照のみなので無修正で入替可能）
- スカイボックスでサイズ超過: 2048x1024 → 1024x512 にダウン、またはテクスチャ圧縮を ETC2/ASTC に変更。それでも超過なら案(b) 手続き生成へ切替
- StandPoint が演出物に視覚的に埋まる: コライダー無しのため機能影響なし。気になる場合のみ演出オフセットを +0.3m 外側へ

実装順序:
1. PlatformL1/RampL1 定数 + L1 マーカー y(+0.6) 変更 → エディタ Play で NavMesh 再ベイクと A/C4 到達を確認（1コミット）
2. Tripo 8 件（incident_* 4 + fx_* 4）生成 → BatchImport → 配置コード追加 → エディタ確認
3. スカイボックス生成・後処理・Resources 配置・ロード 1 行 + Always Included Shaders 設定
4. WebGL バッチビルド（エディタは閉じること）+ BatchValidateAll
5. MiniMax 実機検証（チェックリスト #1〜#12）→ 合否をうのっちへ報告

以上。数値の前提で不明点があれば実装着手前に聞いてください。
