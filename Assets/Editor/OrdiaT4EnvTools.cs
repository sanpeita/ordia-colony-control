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
    /// Day2 環境8点（workstation 等）の FBX を、エージェント4体と同じ 2段 prefab 構成
    /// （ルート identity → 子 &lt;key&gt;_mesh に補正回転）＋ URP/Lit マテリアル（テクスチャ抽出・_BaseMap 結線）
    /// に変換するバッチ作業用スクリプト。ゲームロジックは変更しない。
    /// </summary>
    public static class OrdiaT4EnvTools
    {
        private const string GeneratedDir = "Assets/Resources/Generated";
        private const string TripoDir = "Assets/OrdiaT4/Resources/Tripo";
        private const string TexRoot = "Assets/OrdiaT4/Resources/Tripo/Textures";
        private const string MatDir = "Assets/OrdiaT4/Resources/Tripo/Materials";

        public static readonly string[] Keys =
        {
            "workstation", "incident_beacon", "supply_crate", "cooling_tower",
            "habitat_module", "comm_antenna", "greenhouse_dome", "oxygen_tank"
        };

        private static Quaternion CorrectionRotation(float yaw)
        {
            // エージェント4体と同じ: -90°X で Z-up → Y-up、Y+yaw で正面を +Z へ。
            return Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.Euler(-90f, 0f, 0f);
        }

        [MenuItem("Ordia/T4/Env/Fix Visuals")]
        public static void BatchFixEnvVisuals()
        {
            try
            {
                float yaw = 0f;
                string yawEnv = Environment.GetEnvironmentVariable("ORDIA_ENV_YAW");
                if (!string.IsNullOrEmpty(yawEnv)) float.TryParse(yawEnv, out yaw);

                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                if (urpLit == null) throw new InvalidOperationException("URP/Lit shader not found");

                Directory.CreateDirectory(TexRoot);
                Directory.CreateDirectory(MatDir);
                AssetDatabase.Refresh();

                foreach (string key in Keys)
                {
                    string fbxPath = GeneratedDir + "/" + key + ".fbx";
                    string texFolderRel = TexRoot + "/" + key;
                    Directory.CreateDirectory(texFolderRel);
                    AssetDatabase.Refresh();

                    var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                    if (imp == null) throw new InvalidOperationException("ModelImporter not found: " + fbxPath);
                    bool extracted = ExtractTextures(imp, fbxPath, texFolderRel);
                    AssetDatabase.Refresh();

                    Mesh mesh = null;
                    Material srcMat = null;
                    foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                    {
                        if (o is Mesh && mesh == null) mesh = (Mesh)o;
                        if (o is Material && srcMat == null) srcMat = (Material)o;
                    }
                    if (mesh == null) throw new InvalidOperationException("Mesh not found in " + fbxPath);

                    Texture baseTex = FindExtracted(texFolderRel, new[] { "basecol", "albedo", "diffuse", "color" }, new[] { "normal", "rough", "metal", "emission", "ao" });
                    Texture normalTex = FindExtracted(texFolderRel, new[] { "normal" }, null);
                    if (baseTex == null) throw new InvalidOperationException("Basecolor not found in " + texFolderRel);
                    Debug.Log("ORDIA_ENV_FIX: " + key + " extract=" + extracted + " files=" + string.Join(",", Directory.GetFiles(texFolderRel).Select(Path.GetFileName).ToArray())
                        + " baseTex=" + AssetDatabase.GetAssetPath(baseTex) + " normalTex=" + (normalTex == null ? "none" : AssetDatabase.GetAssetPath(normalTex))
                        + " verts=" + mesh.vertexCount + " tris=" + mesh.triangles.Length / 3 + " subMeshes=" + mesh.subMeshCount);

                    ConfigureTexture(baseTex, false);
                    if (normalTex != null) ConfigureTexture(normalTex, true);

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
                    mat.SetFloat("_Surface", 0f);
                    mat.SetFloat("_Cull", 2f);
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

                    var root = new GameObject(key);
                    var child = new GameObject(key + "_mesh");
                    child.transform.SetParent(root.transform, false);
                    var mf = child.AddComponent<MeshFilter>();
                    mf.sharedMesh = mesh;
                    var mr = child.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = mat;
                    mr.shadowCastingMode = ShadowCastingMode.On;
                    mr.receiveShadows = true;
                    Quaternion rot = CorrectionRotation(yaw);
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
                    Debug.Log("ORDIA_ENV_FIX: " + key + " saved=" + prefabPath + " childRot=" + rot.eulerAngles + " size=" + new FileInfo(prefabPath).Length);
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                VerifyEnvPrefabs();
                Debug.Log("ORDIA_ENV_FIX: PASS / yaw=" + yaw);
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_ENV_FIX: FAIL / " + e);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Ordia/T4/Env/Verify Prefabs")]
        public static void BatchVerifyEnvPrefabs()
        {
            try
            {
                VerifyEnvPrefabs();
                Debug.Log("ORDIA_ENV_VERIFY: PASS");
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_ENV_VERIFY: FAIL / " + e);
                EditorApplication.Exit(1);
            }
        }

        private static void VerifyEnvPrefabs()
        {
            foreach (string key in Keys)
            {
                string prefabPath = TripoDir + "/" + key + ".prefab";
                GameObject pf = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (pf == null) throw new InvalidOperationException("Prefab missing: " + prefabPath);
                if (pf.transform.childCount != 1) throw new InvalidOperationException(key + " root children=" + pf.transform.childCount);
                if (pf.GetComponents<Renderer>().Length != 0) throw new InvalidOperationException(key + " root must not have Renderer");
                if (pf.transform.localEulerAngles != Vector3.zero) throw new InvalidOperationException(key + " root rotation=" + pf.transform.localEulerAngles);
                Transform c = pf.transform.GetChild(0);
                if (c.name != key + "_mesh") throw new InvalidOperationException(key + " child name=" + c.name);
                var mf = c.GetComponent<MeshFilter>();
                var mr = c.GetComponent<MeshRenderer>();
                if (mf == null || mf.sharedMesh == null) throw new InvalidOperationException(key + " child mesh missing");
                if (mr == null || mr.sharedMaterial == null) throw new InvalidOperationException(key + " child renderer/material missing");
                Material m = mr.sharedMaterial;
                if (m.shader == null || m.shader.name != "Universal Render Pipeline/Lit") throw new InvalidOperationException(key + " shader=" + (m.shader == null ? "null" : m.shader.name));
                if (m.GetTexture("_BaseMap") == null) throw new InvalidOperationException(key + " _BaseMap is null");
                float cull = m.GetFloat("_Cull");
                float surf = m.GetFloat("_Surface");
                Vector3 e = c.localEulerAngles;
                Debug.Log("ORDIA_ENV_VERIFY: " + key + " rootRot=(0,0,0) childRot=(" + e.x.ToString("0.0") + "," + e.y.ToString("0.0") + "," + e.z.ToString("0.0")
                    + ") verts=" + mf.sharedMesh.vertexCount + " tris=" + mf.sharedMesh.triangles.Length / 3
                    + " mat=" + m.name + " baseMap=" + AssetDatabase.GetAssetPath(m.GetTexture("_BaseMap"))
                    + " cull=" + cull + " surface=" + surf + " size=" + new FileInfo(prefabPath).Length);
            }
        }

        // ---------------------------------------------------------- capture

        [MenuItem("Ordia/T4/Env/Capture Preview")]
        public static void BatchCaptureEnvPreview()
        {
            try
            {
                string dir = Environment.GetEnvironmentVariable("ORDIA_PREVIEW_DIR");
                if (string.IsNullOrEmpty(dir)) dir = "D:/ToolProjects/tmp/day3-shots-2026-12-18";
                Directory.CreateDirectory(dir);

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                var lightGo = new GameObject("Directional Light");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(0.84f, 0.90f, 1f);
                light.intensity = 1.35f;
                lightGo.transform.rotation = Quaternion.Euler(45f, 160f, 0f);
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.36f, 0.42f, 0.52f, 1f);

                GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "PreviewFloor";
                floor.transform.position = new Vector3(0f, -0.05f, 0f);
                floor.transform.localScale = new Vector3(22f, 0.1f, 12f);
                Material floorMat = OrdiaT4StageBuilder.Mat("Floor");
                if (floorMat != null) floor.GetComponent<MeshRenderer>().sharedMaterial = floorMat;

                float[] xs = { -7.7f, -5.5f, -3.3f, -1.1f, 1.1f, 3.3f, 5.5f, 7.7f };
                float[] heights = { 1.1f, 1.9f, 1.3f, 2.1f, 1.9f, 1.8f, 1.6f, 0.9f };
                for (int i = 0; i < Keys.Length; i++)
                {
                    string key = Keys[i];
                    Vector3 pos = new Vector3(xs[i], 0f, 0f);
                    GameObject go = OrdiaT4StageBuilder.EnvVisual(key, pos, 0f, heights[i]);
                    var r = go.GetComponentInChildren<Renderer>();
                    Debug.Log("ORDIA_ENV_PREVIEW: " + key + " bounds=" + (r != null ? r.bounds.ToString() : "none")
                        + " rootScale=" + go.transform.localScale + " children=" + go.transform.childCount);
                }

                var camGo = new GameObject("PreviewCamera");
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.08f, 0.10f, 0.13f, 1f);
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 100f;
                cam.fieldOfView = 42f;
                cam.allowMSAA = true;

                Capture(cam, dir + "/env_row_front.png", new Vector3(0f, 1.5f, 12.5f), new Vector3(0f, 1.0f, 0f), "env_row_front");
                Capture(cam, dir + "/env_row_diag.png", new Vector3(9f, 4.5f, 9.5f), new Vector3(0f, 0.9f, 0f), "env_row_diag");

                float[] dist = { 3.6f, 3.2f, 3.0f, 4.2f, 4.8f, 3.8f, 4.6f, 3.2f };
                for (int i = 0; i < Keys.Length; i++)
                {
                    string key = Keys[i];
                    Capture(cam, dir + "/env_" + key + ".png", new Vector3(xs[i] - 0.6f, heights[i] * 0.75f, dist[i]), new Vector3(xs[i], heights[i] * 0.5f, 0f), "env_" + key);
                }

                Debug.Log("ORDIA_ENV_PREVIEW: PASS -> " + dir);
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_ENV_PREVIEW: FAIL / " + e);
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
            Debug.Log("ORDIA_ENV_PREVIEW: " + label + " path=" + path + " bytes=" + png.Length + " meanLum=" + mean.ToString("0.0000"));
            if (mean < 0.02) throw new InvalidOperationException("Preview image is nearly black: " + path);
        }

        private static bool ExtractTextures(ModelImporter imp, string fbxPath, string folderRel)
        {
            Type t = typeof(ModelImporter);
            MethodInfo inst = t.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m => m.Name == "ExtractTextures" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(string));
            if (inst != null) return (bool)inst.Invoke(imp, new object[] { folderRel });
            MethodInfo stat = t.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.Name == "ExtractTextures" && m.GetParameters().Length == 2);
            if (stat != null) return (bool)stat.Invoke(null, new object[] { fbxPath, folderRel });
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
                if (!include.Any(s => n.Contains(s))) continue;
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
    }
}
