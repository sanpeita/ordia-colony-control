using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ordia.T4.Editor
{
    /// <summary>
    /// T4 エージェント4体の表示検証（修正前後のスクリーンショット）と、
    /// prefab 2段構成＋URP Lit マテリアルへの作り替えをバッチで行う作業用スクリプト。
    /// ゲームロジック（AgentMachine 等）は一切変更しない。
    /// </summary>
    public static class OrdiaT4AgentTools
    {
        private const string GeneratedDir = "Assets/Resources/Generated";
        private const string TripoDir = "Assets/OrdiaT4/Resources/Tripo";
        private const string TexRoot = "Assets/OrdiaT4/Resources/Tripo/Textures";
        private const string MatDir = "Assets/OrdiaT4/Resources/Tripo/Materials";
        private static readonly string[] Keys = { "agent_filla", "agent_terra", "agent_luna", "agent_sola" };
        private static readonly string[] Accents = { "AccentCyan", "AccentOrange", "AccentViolet", "AccentAmber" };

        // ------------------------------------------------------------ diagnose

        [MenuItem("Ordia/T4/Agents/Diagnose FBX")]
        public static void BatchDiagnose()
        {
            try
            {
                foreach (string key in Keys)
                {
                    string fbxPath = GeneratedDir + "/" + key + ".fbx";
                    var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                    Debug.Log("ORDIA_AGENT_DIAG: " + key + " importer=" + (imp == null ? "null" : ("matMode=" + imp.materialImportMode + " matLoc=" + imp.materialLocation + " bakeAxis=" + imp.bakeAxisConversion + " globalScale=" + imp.globalScale)));
                    foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                    {
                        if (o is Material mm)
                        {
                            string s = "  MAT " + mm.name + " shader=" + (mm.shader == null ? "null" : mm.shader.name);
                            foreach (string pn in mm.GetTexturePropertyNames())
                            {
                                Texture t = mm.GetTexture(pn);
                                s += " | " + pn + "=" + (t == null ? "null" : (t.name + "(" + t.GetType().Name + ")"));
                            }
                            Debug.Log("ORDIA_AGENT_DIAG: " + key + s);
                        }
                        else if (o is Texture2D t2)
                        {
                            Debug.Log("ORDIA_AGENT_DIAG: " + key + "  TEX " + t2.name + " " + t2.width + "x" + t2.height + " fmt=" + t2.format);
                        }
                        else if (o is Mesh me)
                        {
                            Debug.Log("ORDIA_AGENT_DIAG: " + key + "  MESH " + me.name + " verts=" + me.vertexCount + " sub=" + me.subMeshCount + " bounds=" + me.bounds);
                        }
                        else
                        {
                            Debug.Log("ORDIA_AGENT_DIAG: " + key + "  OTHER " + o.GetType().Name + " " + o.name);
                        }
                    }
                    // prefab structure
                    string prefabPath = TripoDir + "/" + key + ".prefab";
                    GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    if (pf != null)
                    {
                        Debug.Log("ORDIA_AGENT_DIAG: " + key + " PREFAB root rot=" + pf.transform.localEulerAngles + " children=" + pf.transform.childCount);
                        foreach (var r in pf.GetComponentsInChildren<Renderer>(true))
                        {
                            var mats = r.sharedMaterials;
                            Debug.Log("ORDIA_AGENT_DIAG: " + key + "  RENDERER " + r.name + " mats=" + string.Join(",", mats.Select(m => m == null ? "null" : m.name)));
                        }
                    }
                }
                Debug.Log("ORDIA_AGENT_DIAG: PASS");
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_AGENT_DIAG: FAIL / " + e);
                EditorApplication.Exit(1);
            }
        }

        // ------------------------------------------------------------- capture

        [MenuItem("Ordia/T4/Agents/Capture Preview")]
        public static void BatchCapturePreview()
        {
            try
            {
                string dir = Environment.GetEnvironmentVariable("ORDIA_PREVIEW_DIR");
                if (string.IsNullOrEmpty(dir)) dir = "D:/ToolProjects/tmp/day3-fix-2026-12-17";
                string tag = Environment.GetEnvironmentVariable("ORDIA_PREVIEW_TAG");
                if (string.IsNullOrEmpty(tag)) tag = "shot";
                Directory.CreateDirectory(dir);

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                var lightGo = new GameObject("Directional Light");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(0.84f, 0.90f, 1f);
                light.intensity = 1.35f;
                // 既定はゲームと同じ向き (48,-30,0)。ORDIA_LIGHT=front で正面側 (45,160,0) に切替（比較用）。
                string lightMode = Environment.GetEnvironmentVariable("ORDIA_LIGHT");
                lightGo.transform.rotation = lightMode == "front" ? Quaternion.Euler(45f, 160f, 0f) : Quaternion.Euler(48f, -30f, 0f);

                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.36f, 0.42f, 0.52f, 1f);
                Debug.Log("ORDIA_T4_PREVIEW: lightMode=" + (lightMode ?? "(null)") + " lightRot=" + lightGo.transform.rotation.eulerAngles
                          + " lightForward=" + lightGo.transform.forward + " intensity=" + light.intensity
                          + " ambient=" + RenderSettings.ambientLight + " ambientMode=" + RenderSettings.ambientMode
                          + " lights=" + UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Length);

                GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "PreviewFloor";
                floor.transform.position = new Vector3(0f, -0.05f, 0f);
                floor.transform.localScale = new Vector3(14f, 0.1f, 10f);
                var fr = floor.GetComponent<MeshRenderer>();
                Material floorMat = OrdiaT4StageBuilder.Mat("Floor");
                if (floorMat != null) fr.sharedMaterial = floorMat;

                float[] xs = { -2.7f, -0.9f, 0.9f, 2.7f };
                for (int i = 0; i < Keys.Length; i++)
                {
                    string key = Keys[i];
                    Vector3 dock = new Vector3(xs[i], 0f, 0f);
                    var go = new GameObject("Agent_" + key);
                    go.transform.position = dock;
                    var agent = go.AddComponent<AgentMachine>();
                    GameObject visual = OrdiaT4StageBuilder.AgentVisual(key, Accents[i], 1.7f);
                    // 実行時と同じ経路（AgentMachine.Init が visual の localPosition/localRotation を触る）
                    agent.Init(key.ToUpperInvariant(), "CAP", 3f, 3f, false, dock, visual);

                    // 記録
                    var mfLog = visual.GetComponentInChildren<MeshFilter>();
                    var mrLog = visual.GetComponentInChildren<MeshRenderer>();
                    Mesh mLog = mfLog != null ? mfLog.sharedMesh : null;
                    Debug.Log("ORDIA_T4_PREVIEW: " + key + " visualRootLocalRot=" + visual.transform.localEulerAngles
                              + " visualRootScale=" + visual.transform.localScale
                              + " children=" + visual.transform.childCount
                              + " bounds=" + (visual.GetComponentInChildren<Renderer>() != null ? visual.GetComponentInChildren<Renderer>().bounds.ToString() : "none")
                              + " | uv0=" + (mLog != null && mLog.uv != null ? mLog.uv.Length : -1)
                              + " uv1=" + (mLog != null && mLog.uv2 != null ? mLog.uv2.Length : -1)
                              + " verts=" + (mLog != null ? mLog.vertexCount : -1)
                              + " sub=" + (mLog != null ? mLog.subMeshCount : -1)
                              + " mat=" + (mrLog != null && mrLog.sharedMaterial != null ? mrLog.sharedMaterial.name : "null")
                              + " baseMap=" + (mrLog != null && mrLog.sharedMaterial != null && mrLog.sharedMaterial.GetTexture("_BaseMap") != null ? mrLog.sharedMaterial.GetTexture("_BaseMap").name : "null")
                              + " childRot=" + (visual.transform.childCount > 0 ? visual.transform.GetChild(0).localEulerAngles.ToString() : "none"));
                }

                var camGo = new GameObject("PreviewCamera");
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.08f, 0.10f, 0.13f, 1f);
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 100f;
                cam.fieldOfView = 32f;
                cam.allowMSAA = true;

                Capture(cam, dir + "/" + tag + "_front.png", new Vector3(0f, 1.05f, 8.0f), new Vector3(0f, 0.85f, 0f), tag + "_front");
                Capture(cam, dir + "/" + tag + "_diag.png", new Vector3(5.6f, 2.7f, 6.6f), new Vector3(0f, 0.8f, 0f), tag + "_diag");

                Debug.Log("ORDIA_T4_PREVIEW: PASS / " + tag + " -> " + dir);
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_T4_PREVIEW: FAIL / " + e);
                EditorApplication.Exit(1);
            }
        }

        private static void Capture(Camera cam, string path, Vector3 pos, Vector3 lookAt, string label)
        {
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt, Vector3.up);
            const int W = 1600, H = 900;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            cam.targetTexture = rt;
            // 1回目の Render ではライト設定が反映されないことがあるため2回描画する
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
            byte[] png = tex.EncodeToPNG();
            File.WriteAllBytes(path, png);
            Color32[] px = tex.GetPixels32();
            double sum = 0;
            for (int i = 0; i < px.Length; i++) sum += (px[i].r + px[i].g + px[i].b) / 3.0;
            double mean = sum / px.Length / 255.0;
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log("ORDIA_T4_PREVIEW: " + label + " path=" + path + " bytes=" + png.Length + " meanLum=" + mean.ToString("0.0000"));
            if (mean < 0.02) throw new InvalidOperationException("Preview image is nearly black: " + path);
        }

        // ----------------------------------------------------------------- fix

        [MenuItem("Ordia/T4/Agents/Fix Visuals")]
        public static void BatchFixVisuals()
        {
            try
            {
                float yaw = 0f;
                string yawEnv = Environment.GetEnvironmentVariable("ORDIA_AGENT_YAW");
                if (!string.IsNullOrEmpty(yawEnv)) float.TryParse(yawEnv, out yaw);

                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                if (urpLit == null) throw new InvalidOperationException("URP/Lit shader not found");

                Directory.CreateDirectory(TexRoot);
                Directory.CreateDirectory(MatDir);

                foreach (string key in Keys)
                {
                    string fbxPath = GeneratedDir + "/" + key + ".fbx";
                    string texFolderRel = TexRoot + "/" + key;
                    Directory.CreateDirectory(texFolderRel);
                    AssetDatabase.Refresh();

                    // --- 1) extract embedded textures
                    var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                    if (imp == null) throw new InvalidOperationException("ModelImporter not found: " + fbxPath);
                    bool extracted = ExtractTextures(imp, fbxPath, texFolderRel);
                    AssetDatabase.Refresh();
                    Debug.Log("ORDIA_AGENT_FIX: " + key + " extract=" + extracted + " folder=" + texFolderRel + " files=" + string.Join(",", Directory.GetFiles(texFolderRel).Select(Path.GetFileName).ToArray()));

                    // --- 2) inspect FBX sub assets
                    Mesh mesh = null;
                    Material srcMat = null;
                    foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                    {
                        if (o is Mesh && mesh == null) mesh = (Mesh)o;
                        if (o is Material && srcMat == null) srcMat = (Material)o;
                    }
                    if (mesh == null) throw new InvalidOperationException("Mesh not found in " + fbxPath);

                    Texture baseTex = FindExtracted(texFolderRel, new[] { "basecol", "albedo", "diffuse", "color" }, exclude: new[] { "normal", "rough", "metal", "emission", "ao" });
                    Texture normalTex = FindExtracted(texFolderRel, new[] { "normal" }, exclude: null);
                    if (baseTex == null) throw new InvalidOperationException("Basecolor texture not found in " + texFolderRel);
                    Debug.Log("ORDIA_AGENT_FIX: " + key + " baseTex=" + AssetDatabase.GetAssetPath(baseTex) + " normalTex=" + (normalTex == null ? "none" : AssetDatabase.GetAssetPath(normalTex)) + " srcMat=" + (srcMat == null ? "none" : srcMat.name + "/" + (srcMat.shader == null ? "null" : srcMat.shader.name)));

                    // texture import settings: base = sRGB default, normal = NormalMap
                    ConfigureTexture(baseTex, false);
                    if (normalTex != null) ConfigureTexture(normalTex, true);

                    // --- 3) new URP Lit material
                    string matPath = MatDir + "/" + key + "_lit.mat";
                    Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (mat == null)
                    {
                        mat = new Material(urpLit);
                        AssetDatabase.CreateAsset(mat, matPath);
                    }
                    mat.shader = urpLit;
                    mat.SetTexture("_BaseMap", baseTex);
                    mat.SetColor("_BaseColor", Color.white);
                    mat.SetFloat("_Metallic", 0f);
                    mat.SetFloat("_Smoothness", 0.2f);
                    mat.SetFloat("_Surface", 0f); // opaque
                    mat.SetFloat("_Cull", 2f);    // back
                    mat.renderQueue = -1;
                    if (normalTex != null)
                    {
                        mat.SetTexture("_BumpMap", normalTex);
                        mat.SetFloat("_BumpScale", 1f);
                        mat.EnableKeyword("_NORMALMAP");
                    }
                    else
                    {
                        mat.DisableKeyword("_NORMALMAP");
                    }
                    EditorUtility.SetDirty(mat);

                    // --- 4) rebuild prefab: root(identity) -> child(mesh, correction rotation)
                    var root = new GameObject(key);
                    var child = new GameObject(key + "_mesh");
                    child.transform.SetParent(root.transform, false);
                    var mf = child.AddComponent<MeshFilter>();
                    mf.sharedMesh = mesh;
                    var mr = child.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    mr.receiveShadows = true;
                    Quaternion rot = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.Euler(-90f, 0f, 0f);
                    child.transform.localRotation = rot;
                    child.transform.localPosition = Vector3.zero;
                    child.transform.localScale = Vector3.one;
                    root.transform.localRotation = Quaternion.identity;
                    root.transform.localPosition = Vector3.zero;
                    root.transform.localScale = Vector3.one;

                    string prefabPath = TripoDir + "/" + key + ".prefab";
                    bool ok;
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out ok);
                    UnityEngine.Object.DestroyImmediate(root);
                    if (!ok) throw new InvalidOperationException("Prefab save failed: " + prefabPath);
                    Debug.Log("ORDIA_AGENT_FIX: " + key + " saved=" + prefabPath + " childRot=" + rot.eulerAngles + " size=" + new FileInfo(prefabPath).Length);
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                VerifyPrefabs();
                Debug.Log("ORDIA_AGENT_FIX: PASS / yaw=" + yaw);
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_AGENT_FIX: FAIL / " + e);
                EditorApplication.Exit(1);
            }
        }

        private static bool ExtractTextures(ModelImporter imp, string fbxPath, string folderRel)
        {
            Type t = typeof(ModelImporter);
            MethodInfo inst = t.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == "ExtractTextures" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(string));
            if (inst != null)
            {
                return (bool)inst.Invoke(imp, new object[] { folderRel });
            }
            MethodInfo stat = t.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.Name == "ExtractTextures" && m.GetParameters().Length == 2);
            if (stat != null)
            {
                return (bool)stat.Invoke(null, new object[] { fbxPath, folderRel });
            }
            throw new InvalidOperationException("ModelImporter.ExtractTextures not found");
        }

        private static Texture FindExtracted(string folderRel, string[] include, string[] exclude)
        {
            string[] files = Directory.GetFiles(folderRel);
            var cands = new List<string>();
            foreach (string f in files)
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext != ".png" && ext != ".jpg" && ext != ".jpeg" && ext != ".tga" && ext != ".tif" && ext != ".tiff" && ext != ".exr") continue;
                string n = Path.GetFileNameWithoutExtension(f).ToLowerInvariant();
                bool hit = include.Any(s => n.Contains(s));
                if (!hit) continue;
                if (exclude != null && exclude.Any(s => n.Contains(s))) continue;
                cands.Add(f.Replace('\\', '/'));
            }
            if (cands.Count == 0) return null;
            cands.Sort((a, b) => new FileInfo(b).Length.CompareTo(new FileInfo(a).Length));
            string assetPath = cands[0].Substring(cands[0].IndexOf("Assets/", StringComparison.Ordinal));
            return AssetDatabase.LoadAssetAtPath<Texture>(assetPath);
        }

        private static void ConfigureTexture(Texture tex, bool isNormal)
        {
            string p = AssetDatabase.GetAssetPath(tex);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) return;
            bool changed = false;
            if (isNormal)
            {
                if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; changed = true; }
            }
            else
            {
                if (ti.textureType != TextureImporterType.Default) { ti.textureType = TextureImporterType.Default; changed = true; }
                if (ti.sRGBTexture != true) { ti.sRGBTexture = true; changed = true; }
            }
            if (ti.maxTextureSize < 2048) { ti.maxTextureSize = 2048; changed = true; }
            if (changed) ti.SaveAndReimport();
        }

        [MenuItem("Ordia/T4/Agents/Verify Prefabs")]
        public static void BatchVerifyPrefabs()
        {
            try
            {
                VerifyPrefabs();
                Debug.Log("ORDIA_AGENT_VERIFY: PASS");
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_AGENT_VERIFY: FAIL / " + e);
                EditorApplication.Exit(1);
            }
        }

        private static void VerifyPrefabs()
        {
            foreach (string key in Keys)
            {
                string prefabPath = TripoDir + "/" + key + ".prefab";
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (pf == null) throw new InvalidOperationException("Prefab missing: " + prefabPath);
                if (pf.transform.childCount != 1) throw new InvalidOperationException(key + " root must have exactly 1 child, has " + pf.transform.childCount);
                if (pf.GetComponents<Renderer>().Length != 0) throw new InvalidOperationException(key + " root must not have Renderer");
                if (pf.transform.localEulerAngles != Vector3.zero) throw new InvalidOperationException(key + " root rotation not identity: " + pf.transform.localEulerAngles);
                Transform child = pf.transform.GetChild(0);
                var mf = child.GetComponent<MeshFilter>();
                var mr = child.GetComponent<MeshRenderer>();
                if (mf == null || mf.sharedMesh == null) throw new InvalidOperationException(key + " child MeshFilter/Mesh missing");
                if (mr == null || mr.sharedMaterial == null) throw new InvalidOperationException(key + " child MeshRenderer/Material missing");
                Material m = mr.sharedMaterial;
                if (m.shader == null || m.shader.name != "Universal Render Pipeline/Lit") throw new InvalidOperationException(key + " material shader=" + (m.shader == null ? "null" : m.shader.name));
                Texture bt = m.GetTexture("_BaseMap");
                if (bt == null) throw new InvalidOperationException(key + " _BaseMap not assigned");
                Debug.Log("ORDIA_AGENT_VERIFY: " + key + " rootRot=" + pf.transform.localEulerAngles + " childRot=" + child.localEulerAngles + " mat=" + AssetDatabase.GetAssetPath(m) + " shader=" + m.shader.name + " baseMap=" + AssetDatabase.GetAssetPath(bt) + " sizes=" + bt.width + "x" + bt.height + " verts=" + mf.sharedMesh.vertexCount);
            }
        }
        // ------------------------------------------------------ cardinal check

        [MenuItem("Ordia/T4/Agents/Capture Cardinal")]
        public static void BatchCaptureCardinal()
        {
            try
            {
                string dir = Environment.GetEnvironmentVariable("ORDIA_PREVIEW_DIR");
                if (string.IsNullOrEmpty(dir)) dir = "D:/ToolProjects/tmp/day3-fix-2026-12-17";
                string key = Environment.GetEnvironmentVariable("ORDIA_CARDINAL_KEY");
                if (string.IsNullOrEmpty(key)) key = "agent_filla";
                Directory.CreateDirectory(dir);

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var lightGo = new GameObject("Directional Light");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(0.84f, 0.90f, 1f);
                light.intensity = 1.35f;
                lightGo.transform.rotation = Quaternion.Euler(48f, -30f, 0f);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.36f, 0.42f, 0.52f, 1f);

                var go = new GameObject("Agent_" + key);
                var agent = go.AddComponent<AgentMachine>();
                GameObject visual = OrdiaT4StageBuilder.AgentVisual(key, "AccentCyan", 1.7f);
                agent.Init(key, "CAP", 3f, 3f, false, Vector3.zero, visual);

                var camGo = new GameObject("CardinalCamera");
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.08f, 0.10f, 0.13f, 1f);
                cam.fieldOfView = 20f;

                float d = 5.6f;
                Vector3 look = new Vector3(0f, 0.85f, 0f);
                Capture(cam, dir + "/card_" + key + "_posZ.png", new Vector3(0f, 0.85f, d), look, key + "_posZ");
                Capture(cam, dir + "/card_" + key + "_negZ.png", new Vector3(0f, 0.85f, -d), look, key + "_negZ");
                Capture(cam, dir + "/card_" + key + "_posX.png", new Vector3(d, 0.85f, 0f), look, key + "_posX");
                Capture(cam, dir + "/card_" + key + "_negX.png", new Vector3(-d, 0.85f, 0f), look, key + "_negX");
                Debug.Log("ORDIA_T4_CARDINAL: PASS / " + key);
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_T4_CARDINAL: FAIL / " + e);
                EditorApplication.Exit(1);
            }
        }
        // ------------------------------------------------------------- probes

        [MenuItem("Ordia/T4/Agents/Probe Lighting")]
        public static void BatchProbeLighting()
        {
            try
            {
                string dir = Environment.GetEnvironmentVariable("ORDIA_PREVIEW_DIR");
                if (string.IsNullOrEmpty(dir)) dir = "D:/ToolProjects/tmp/day3-fix-2026-12-17";
                Directory.CreateDirectory(dir);

                // A: 床なし・主ライトのみ（cardinal と同条件相当）
                BuildProbeScene(false, false);
                RenderOne(dir + "/probe_A_nofloor_front.png", "probe_A");

                // B: 床あり・主ライトのみ
                BuildProbeScene(true, false);
                RenderOne(dir + "/probe_B_floor_front.png", "probe_B");

                // C: 床あり・主ライトを正面側へ (Euler 45,160,0)
                BuildProbeScene(true, true);
                RenderOne(dir + "/probe_C_frontlight_front.png", "probe_C");

                // D: 床あり・主ライトのみ・カメラを近づける（cardinal相当）
                BuildProbeScene(true, false);
                RenderOneAt(dir + "/probe_D_close_front.png", "probe_D", new Vector3(0f, 0.85f, 5.6f), new Vector3(0f, 0.85f, 0f), 20f);

                Debug.Log("ORDIA_T4_PROBE: PASS");
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_T4_PROBE: FAIL / " + e);
                EditorApplication.Exit(1);
            }
        }

        private static void BuildProbeScene(bool withFloor, bool frontLight)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.84f, 0.90f, 1f);
            light.intensity = 1.35f;
            lightGo.transform.rotation = frontLight ? Quaternion.Euler(45f, 160f, 0f) : Quaternion.Euler(48f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.42f, 0.52f, 1f);
            if (withFloor)
            {
                GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.transform.position = new Vector3(0f, -0.05f, 0f);
                floor.transform.localScale = new Vector3(14f, 0.1f, 10f);
                Material fm = OrdiaT4StageBuilder.Mat("Floor");
                if (fm != null) floor.GetComponent<MeshRenderer>().sharedMaterial = fm;
            }
            float[] xs = { -2.7f, -0.9f, 0.9f, 2.7f };
            for (int i = 0; i < Keys.Length; i++)
            {
                Vector3 dock = new Vector3(xs[i], 0f, 0f);
                var go = new GameObject("Agent_" + Keys[i]);
                go.transform.position = dock;
                var agent = go.AddComponent<AgentMachine>();
                GameObject visual = OrdiaT4StageBuilder.AgentVisual(Keys[i], Accents[i], 1.7f);
                agent.Init(Keys[i], "CAP", 3f, 3f, false, dock, visual);
            }
            var camGo = new GameObject("ProbeCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.10f, 0.13f, 1f);
            cam.fieldOfView = 32f;
        }

        private static void RenderOne(string path, string label)
        {
            RenderOneAt(path, label, new Vector3(0f, 1.05f, 8.0f), new Vector3(0f, 0.85f, 0f), 32f);
        }

        private static void RenderOneAt(string path, string label, Vector3 pos, Vector3 lookAt, float fov)
        {
            Camera cam = UnityEngine.Object.FindFirstObjectByType<Camera>();
            cam.fieldOfView = fov;
            Capture(cam, path, pos, lookAt, label);
        }
    }
}
