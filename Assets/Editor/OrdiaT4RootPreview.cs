using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ordia.T4.Editor
{
    /// <summary>新しい起点モデル4点＋エリア演出4点を並べてプレビュー静止画を出す（検証用）。</summary>
    public static class OrdiaT4RootPreview
    {
        [MenuItem("Ordia/T4/Preview Root Models")]
        public static void BatchCaptureRoots()
        {
            try
            {
                string dir = Environment.GetEnvironmentVariable("ORDIA_PREVIEW_DIR");
                if (string.IsNullOrEmpty(dir)) dir = "D:/ToolProjects/tmp/root-preview";
                Directory.CreateDirectory(dir);

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                var lightGo = new GameObject("Sun");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(0.86f, 0.92f, 1f);
                light.intensity = 1.4f;
                lightGo.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.38f, 0.44f, 0.54f, 1f);

                GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.transform.position = new Vector3(0f, -0.05f, 0f);
                floor.transform.localScale = new Vector3(30f, 0.1f, 14f);
                floor.GetComponent<MeshRenderer>().sharedMaterial = OrdiaT4StageBuilder.Mat("Floor");

                string[] roots = { "incident_pump_a", "incident_panel_b", "incident_vent_c", "incident_console_d" };
                float[] rootH = { 1.4f, 1.8f, 1.0f, 1.3f };
                for (int i = 0; i < roots.Length; i++)
                {
                    GameObject go = OrdiaT4StageBuilder.EnvVisual(roots[i], new Vector3(-4.5f + i * 3f, 0f, 1.5f), 0f, rootH[i]);
                    var r = go.GetComponentInChildren<Renderer>();
                    Debug.Log("ORDIA_ROOT_PREVIEW: " + roots[i] + " bounds=" + (r != null ? r.bounds.ToString() : "none") + " children=" + go.transform.childCount);
                }

                string[] fx = { "fx_coolant_spill_a", "fx_scorch_b", "fx_broken_duct_c", "fx_cable_bundle_d" };
                float[] fp = { 2.0f, 1.6f, 2.2f, 1.8f };
                for (int i = 0; i < fx.Length; i++)
                {
                    GameObject go = OrdiaT4StageBuilder.GroundPropVisual(fx[i], new Vector3(-4.5f + i * 3f, 0f, -2.0f), 0f, fp[i]);
                    if (go == null) { Debug.Log("ORDIA_ROOT_PREVIEW: " + fx[i] + " MISSING"); continue; }
                    var r = go.GetComponentInChildren<Renderer>();
                    Debug.Log("ORDIA_ROOT_PREVIEW: " + fx[i] + " bounds=" + (r != null ? r.bounds.ToString() : "none"));
                }

                var camGo = new GameObject("PreviewCam");
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.07f, 0.09f, 0.12f, 1f);
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 100f;
                cam.fieldOfView = 45f;

                Capture(cam, dir + "/roots_front.png", new Vector3(0f, 2.2f, 9.5f), new Vector3(0f, 1.0f, 0.5f), "roots_front");
                Capture(cam, dir + "/roots_diag.png", new Vector3(9f, 5.5f, 8f), new Vector3(0f, 0.6f, -0.3f), "roots_diag");
                Debug.Log("ORDIA_ROOT_PREVIEW: PASS -> " + dir);
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_ROOT_PREVIEW: FAIL / " + e);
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
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log("ORDIA_ROOT_PREVIEW: " + label + " path=" + path + " bytes=" + png.Length);
        }
    }
}
