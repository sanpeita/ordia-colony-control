using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ordia.T4.Editor
{
    /// <summary>
    /// Tripo Studio MCP で生成した FBX（Assets/Resources/Generated/&lt;key&gt;.fbx）を
    /// Day2 環境プロップと同じ 2段 prefab（ルート identity → 子 &lt;key&gt;_mesh に -90°X 補正回転）
    /// ＋ URP/Lit（テクスチャ抽出・_BaseMap 結線）に変換する。
    /// 対象キーは環境変数 ORDIA_IMPORT_KEYS（カンマ区切り）。
    /// </summary>
    public static class OrdiaT4TripoImport
    {
        private const string GeneratedDir = "Assets/Resources/Generated";
        private const string TripoDir = "Assets/OrdiaT4/Resources/Tripo";
        private const string TexRoot = "Assets/OrdiaT4/Resources/Tripo/Textures";
        private const string MatDir = "Assets/OrdiaT4/Resources/Tripo/Materials";

        [MenuItem("Ordia/T4/Tripo/Import Batch")]
        public static void BatchImport()
        {
            try
            {
                string keysEnv = Environment.GetEnvironmentVariable("ORDIA_IMPORT_KEYS");
                string[] keys = string.IsNullOrEmpty(keysEnv)
                    ? new string[0]
                    : keysEnv.Split(',').Select(k => k.Trim()).Where(k => k.Length > 0).ToArray();
                if (keys.Length == 0) throw new InvalidOperationException("ORDIA_IMPORT_KEYS is empty");

                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                if (urpLit == null) throw new InvalidOperationException("URP/Lit shader not found");

                Directory.CreateDirectory(TexRoot);
                Directory.CreateDirectory(MatDir);
                AssetDatabase.Refresh();

                foreach (string key in keys)
                {
                    string fbxPath = GeneratedDir + "/" + key + ".fbx";
                    if (!File.Exists(fbxPath)) throw new InvalidOperationException("FBX missing: " + fbxPath);
                    string texFolderRel = TexRoot + "/" + key;
                    Directory.CreateDirectory(texFolderRel);
                    AssetDatabase.Refresh();

                    var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                    if (imp == null) throw new InvalidOperationException("ModelImporter not found: " + fbxPath);
                    // ワイヤーフレーム生成（AgentWireGhost）が triangles を読むため Read/Write を ON にする。
                    // プレイヤービルドでは非 Readable メッシュへの triangles アクセスが例外になる。
                    if (!imp.isReadable)
                    {
                        imp.isReadable = true;
                        imp.SaveAndReimport();
                        AssetDatabase.Refresh();
                        imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                    }
                    bool extracted = ExtractTextures(imp, fbxPath, texFolderRel);
                    AssetDatabase.Refresh();

                    Mesh mesh = null;
                    foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
                    {
                        if (o is Mesh && mesh == null) mesh = (Mesh)o;
                    }
                    if (mesh == null) throw new InvalidOperationException("Mesh not found in " + fbxPath);

                    Texture baseTex = FindExtracted(texFolderRel, new[] { "basecol", "albedo", "diffuse", "color" }, new[] { "normal", "rough", "metal", "emission", "ao" });
                    Texture normalTex = FindExtracted(texFolderRel, new[] { "normal" }, null);

                    string matPath = MatDir + "/" + key + "_lit.mat";
                    Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (mat == null)
                    {
                        mat = new Material(urpLit);
                        AssetDatabase.CreateAsset(mat, matPath);
                    }
                    mat.shader = urpLit;
                    mat.SetColor("_BaseColor", Color.white);
                    mat.SetFloat("_Metallic", 0f);
                    mat.SetFloat("_Smoothness", 0.25f);
                    mat.SetFloat("_Surface", 0f);
                    mat.SetFloat("_Cull", 2f);
                    mat.renderQueue = -1;
                    if (baseTex != null)
                    {
                        ConfigureTexture(baseTex, false);
                        mat.SetTexture("_BaseMap", baseTex);
                    }
                    if (normalTex != null)
                    {
                        ConfigureTexture(normalTex, true);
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
                    child.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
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

                    Debug.Log("ORDIA_TRIPO_IMPORT: " + key + " extract=" + extracted
                        + " baseTex=" + (baseTex == null ? "NONE" : AssetDatabase.GetAssetPath(baseTex))
                        + " normalTex=" + (normalTex == null ? "none" : AssetDatabase.GetAssetPath(normalTex))
                        + " verts=" + mesh.vertexCount + " tris=" + mesh.triangles.Length / 3
                        + " size=" + new FileInfo(prefabPath).Length);
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("ORDIA_TRIPO_IMPORT: PASS / " + string.Join(",", keys));
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_TRIPO_IMPORT: FAIL / " + e);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>既存 FBX 全部の Read/Write を ON に再インポートする（AgentWireGhost の triangles 読み用）。</summary>
        [MenuItem("Ordia/T4/Tripo/Make All Readable")]
        public static void BatchMakeReadable()
        {
            try
            {
                string[] files = Directory.GetFiles(GeneratedDir, "*.fbx");
                foreach (string f in files)
                {
                    string p = f.Replace('\\', '/');
                    var imp = AssetImporter.GetAtPath(p) as ModelImporter;
                    if (imp == null) { Debug.LogWarning("ORDIA_TRIPO_READABLE: no importer " + p); continue; }
                    if (!imp.isReadable)
                    {
                        imp.isReadable = true;
                        imp.SaveAndReimport();
                    }
                    Debug.Log("ORDIA_TRIPO_READABLE: " + p + " readable=" + imp.isReadable);
                }
                AssetDatabase.SaveAssets();
                Debug.Log("ORDIA_TRIPO_READABLE: PASS count=" + files.Length);
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_TRIPO_READABLE: FAIL / " + e);
                EditorApplication.Exit(1);
            }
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
