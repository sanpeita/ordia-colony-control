# Tripo 生成エビデンス 2027-01-02（Ordia T4: 区画ゲート / 非常シャッター / 無酸素警告灯 / SOL）

フロー: **H3.5（HD `v3.5-20261108`, texture=true, auto face）→ リトポ（`tripo_smart_low_poly_model` do_bake=true / P-v3.0-20260909）→ FBX export（texture_packaging=embedded, 1024）→ `Ordia.T4.Editor.OrdiaT4TripoImport.BatchImport`**

| key | 用途 | 生成 task_id | HD model_id | リトポ task_id | リトポ model_id | export task_id | export_id | tri |
|---|---|---|---|---|---|---|---|---|
| agent_sol | 臨時エージェント SOL 本体（待機ベイ常駐） | 01a2d589-7ab0-792e-aea8-9f5c32c93107 | 01a2d58b-0c82-725d-aaad-a101de043c03 | 01a2d592-559b-7251-857c-a74e05b238b8 | 01a2d592-b55a-73aa-a41f-827c0b2a5644 | 01a2d595-8994-7f01-929f-339661e0be34 | 01a2d595-a8dc-7b6d-9763-5ed93940058f | 6212 |
| shutter_housing | 非常シャッター上部ハウジング（装飾） | 01a2d589-7d62-74e0-acaa-0f1b4a4aa878 | 01a2d58a-afb9-76d4-a799-45c2ec0c5b85 | 01a2d592-57ee-7e85-a6bd-6f6c481c140b | 01a2d592-9bbb-7620-b219-aa16cdfbe1cc | 01a2d595-8c49-7062-a069-250e25e168e6 | 01a2d595-af82-719e-922f-d992fc22d40d | 2611 |
| hazard_o2_sign | 無酸素域アプローチの警告ビーコン | 01a2d589-8006-7452-8cdb-1eef17a98503 | 01a2d58a-b1d0-76db-b4b8-a924969072c4 | 01a2d592-5a56-7f1e-8f9e-4a94f7e989e8 | 01a2d592-bd04-7db0-aa7d-18a689aa4c36 | 01a2d595-8ec7-78a3-8e97-2f5eb0afd531 | 01a2d595-a380-7d76-bf81-9db9ea2a3e84 | 2570 |
| sector_gate | 区画ゲートのアーチ枠（装飾） | 01a2d589-8280-7e9e-a2d7-52e6af1ca1e6 | 01a2d58b-0efe-7b86-ab03-f44bd5425df5 | 01a2d592-5cab-7128-b2cc-7fa0f2177026 | 01a2d592-c1b5-71de-99c1-996ed250bad1 | 01a2d595-91e3-7703-8d51-9074251e60a3 | 01a2d595-ae26-789b-9cbf-721a7bf8481d | 4490 |

- プレハブ: `Assets/OrdiaT4/Resources/Tripo/<key>.prefab`（2段構成・子 `<key>_mesh` に -90°X 補正）
- テクスチャ: `Assets/OrdiaT4/Resources/Tripo/Textures/<key>/<key>_{basecolor,normal}.jpg`（1024px）
- FBX原本: `Assets/Resources/Generated/<key>.fbx`（agent_sol 1.07MB / shutter_housing 0.79MB / hazard_o2_sign 0.88MB / sector_gate 1.02MB）
- 実測 bounds（FitHeight 後）: agent_sol (0.43, 1.70, 0.99) 正面=+X → visualYaw -90 で +Z 向き / shutter_housing (0.46, 0.85, 2.27) → yaw 90 で長辺を X へ / hazard_o2_sign (0.93, 1.70, 1.11) / sector_gate (0.74, 2.80, 3.14) → yaw 90 で間口 3.14m
- 取り込みログ: `Logs/import-2027-01-02.log`（`ORDIA_TRIPO_IMPORT: PASS / agent_sol,shutter_housing,hazard_o2_sign,sector_gate`）
- プレハブ単体プレビュー: `Logs/preview-prefabs.log` + `D:/ToolProjects/tmp/t4-layout-preview/prefabs_{front,diag}.png`
