# Tripo 生成エビデンス 2027-01-03（Ordia T4: 区画ごとの情景小物4点）

フロー: **H3.5（HD `v3.5-20261108`, texture=true）→ リトポ（`tripo_smart_low_poly_model` do_bake=true / P-v3.0-20260909）→ FBX export（texture_packaging=embedded, 1024）→ `Ordia.T4.Editor.OrdiaT4TripoImport.BatchImport`**

| key | 用途（区画） | 生成 task_id | HD model_id | リトポ task_id | リトポ model_id | export task_id | export_id | tri |
|---|---|---|---|---|---|---|---|---|
| prop_locker | INGRESS: 乗員ロッカー | 01a2d60a-538b-74c5-9dbc-b850d94d7c3a | 01a2d60b-961f-7c4c-940d-06c8b90b0d02 | 01a2d60f-64a8-7e12-9ca5-9bbc8dc89188 | 01a2d60f-c3f5-7d4b-9763-91633170f885 | 01a2d610-26b8-765e-ac2f-d513a3aaebeb | 01a2d610-393a-71d6-9137-1dda101ddc3c | 2208 |
| prop_planter | CENTRAL: 水耕プランター | 01a2d60a-5614-7328-af86-d6c190147e1f | 01a2d60b-55ac-704e-ae64-995603c4dafa | 01a2d60f-6721-7987-8e13-d75daf40d03e | 01a2d60f-e17a-711c-8a31-6737c27665e9 | 01a2d610-2976-781d-a1d7-86998993e167 | 01a2d610-3b05-7b9e-b06a-ae4a9a27aee4 | 2384 |
| prop_server_rack | CONTROL: サーバーラック | 01a2d60a-5106-7972-8efe-15584a699a5a | 01a2d60b-5b1d-7b18-bd4e-635b5fae15a6 | 01a2d60f-6224-7928-84fc-68c585c5eb22 | 01a2d60f-b426-73d1-84bf-f9f3150efdcb | 01a2d610-2398-7445-8e31-52b7191e5a37 | 01a2d610-38e2-7e0e-9277-349cc964d498 | 3215 |
| prop_generator | POWER: 発電機 | 01a2d60a-4e9c-7704-8164-ab064b33a358 | 01a2d60b-cede-7b3e-8420-eedc8f4e23c5 | 01a2d60f-5fdd-7b39-be01-57d0fd3d3cff | 01a2d60f-df22-7c3a-ab75-94f9cd4ac233 | 01a2d610-207f-7362-93e8-c626364f0a00 | 01a2d610-328c-703a-aa43-364d6597ad00 | 3270 |

- プレハブ: `Assets/OrdiaT4/Resources/Tripo/<key>.prefab`、テクスチャ: `.../Textures/<key>/`、FBX: `Assets/Resources/Generated/<key>.fbx`
- 取り込みログ: `Logs/import-2027-01-02b.log`（`ORDIA_TRIPO_IMPORT: PASS / prop_generator,prop_server_rack,prop_locker,prop_planter`）
- 同じバッチで全 FBX（36本）の **Read/Write を ON** に再インポート（`Logs/readable-2027-01-02.log`, `ORDIA_TRIPO_READABLE: PASS count=36`）。非 Readable メッシュの `triangles` 参照が WebGL のコンソールエラー `tripo_node_… isReadable is false` の原因だった
