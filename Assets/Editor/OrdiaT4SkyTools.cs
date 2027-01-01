using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ordia.T4.Editor
{
    /// <summary>colony スカイボックス（Skybox/Panoramic）のマテリアルとテクスチャ設定を作る。</summary>
    public static class OrdiaT4SkyTools
    {
        private const string TexPath = "Assets/Resources/Sky/colony_equirect.png";
        private const string MatPath = "Assets/Resources/Sky/ColonySkybox.mat";

        [MenuItem("Ordia/T4/Sky/Build Skybox Material")]
        public static void BatchBuildSkybox()
        {
            try
            {
                if (!File.Exists(TexPath)) throw new InvalidOperationException("Texture missing: " + TexPath);
                AssetDatabase.Refresh();

                var ti = AssetImporter.GetAtPath(TexPath) as TextureImporter;
                if (ti == null) throw new InvalidOperationException("TextureImporter missing");
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();

                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
                if (tex == null) throw new InvalidOperationException("Texture2D load failed");

                Shader sh = Shader.Find("Skybox/Panoramic");
                if (sh == null) throw new InvalidOperationException("Skybox/Panoramic shader not found");

                Material mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
                if (mat == null)
                {
                    mat = new Material(sh);
                    AssetDatabase.CreateAsset(mat, MatPath);
                }
                mat.shader = sh;
                mat.SetTexture("_MainTex", tex);
                mat.SetFloat("_Mapping", 1f);   // Latitude Longitude (Cylindrical)
                mat.SetFloat("_ImageType", 0f); // 360 Degrees
                mat.SetFloat("_Exposure", 1.0f);
                mat.SetFloat("_Rotation", 0f);
                EditorUtility.SetDirty(mat);

                // Always Included Shaders に追加（strip 対策）
                var gsAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
                if (gsAssets != null && gsAssets.Length > 0)
                {
                    var so = new SerializedObject(gsAssets[0]);
                    var arr = so.FindProperty("m_AlwaysIncludedShaders");
                    bool found = false;
                    for (int i = 0; i < arr.arraySize; i++)
                    {
                        if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) { found = true; break; }
                    }
                    if (!found)
                    {
                        arr.InsertArrayElementAtIndex(arr.arraySize);
                        arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
                        so.ApplyModifiedProperties();
                        AssetDatabase.SaveAssets();
                    }
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("ORDIA_SKY: PASS / tex=" + tex.width + "x" + tex.height + " mat=" + MatPath + " shader=" + sh.name);
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_SKY: FAIL / " + e);
                EditorApplication.Exit(1);
            }
        }
    }
}
