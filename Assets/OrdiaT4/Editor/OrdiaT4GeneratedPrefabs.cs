using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ordia.T4.Editor
{
    /// <summary>
    /// Tripo 生成物（Assets/Resources/Generated/*.fbx）から Resources/Tripo/<name>.prefab を作る。
    /// 実行時は OrdiaT4StageBuilder.AgentVisual が Resources.Load&lt;GameObject&gt;("Tripo/" + key) を読む。
    /// </summary>
    public static class OrdiaT4GeneratedPrefabs
    {
        private const string GeneratedDir = "Assets/Resources/Generated";
        private const string PrefabDir = "Assets/OrdiaT4/Resources/Tripo";
        private static readonly string[] Keys = { "agent_filla", "agent_terra", "agent_luna", "agent_sola" };

        [MenuItem("Ordia/T4/Create Generated Prefabs")]
        public static void BatchCreatePrefabs()
        {
            try
            {
                Directory.CreateDirectory(PrefabDir);
                AssetDatabase.Refresh();
                foreach (string key in Keys)
                {
                    string fbxPath = GeneratedDir + "/" + key + ".fbx";
                    GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                    if (model == null)
                    {
                        Debug.LogError("ORDIA_T4_GEN_PREFABS: FAIL / missing model " + fbxPath);
                        EditorApplication.Exit(1);
                        return;
                    }
                    string prefabPath = PrefabDir + "/" + key + ".prefab";
                    GameObject prefab = PrefabUtility.SaveAsPrefabAsset(model, prefabPath, out bool ok);
                    if (!ok || prefab == null)
                    {
                        Debug.LogError("ORDIA_T4_GEN_PREFABS: FAIL / save " + prefabPath);
                        EditorApplication.Exit(1);
                        return;
                    }
                    Debug.Log("ORDIA_T4_GEN_PREFABS: saved " + prefabPath + " size=" + (new FileInfo(prefabPath).Length));
                }
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("ORDIA_T4_GEN_PREFABS: PASS");
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_T4_GEN_PREFABS: FAIL / " + e);
                EditorApplication.Exit(1);
            }
        }
    }
}
