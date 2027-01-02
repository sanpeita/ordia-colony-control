using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ordia.T4.Editor
{
    /// <summary>
    /// 実行時構築（OrdiaT4App.BuildWorld）をエディタのバッチで起こし、
    /// 外周壁・区画仕切り・L1/L2 の部屋化・シャッター・無酸素域・SOL 待機ベイ・
    /// 壁越しワイヤーフレームを静止画で確認するためのプレビュー。
    /// 実行: Unity.exe -batchmode -quit -projectPath D:/ToolProjects/ordia-t4
    ///        -executeMethod Ordia.T4.Editor.OrdiaT4ScenePreview.BatchCaptureLayout
    ///        -logFile Logs/preview-layout.log   （-nographics は付けない）
    /// </summary>
    public static class OrdiaT4ScenePreview
    {
        [MenuItem("Ordia/T4/Preview Layout (batch)")]
        public static void BatchCaptureLayout()
        {
            try
            {
                string dir = Environment.GetEnvironmentVariable("ORDIA_PREVIEW_DIR");
                if (string.IsNullOrEmpty(dir)) dir = "D:/ToolProjects/tmp/t4-layout-preview";
                Directory.CreateDirectory(dir);

                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                var lightGo = new GameObject("Directional Light");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(0.84f, 0.90f, 1f);
                light.intensity = 1.35f;
                lightGo.transform.rotation = Quaternion.Euler(48f, -30f, 0f);

                var appGo = new GameObject("OrdiaT4App");
                var app = appGo.AddComponent<OrdiaT4App>();
                MethodInfo build = typeof(OrdiaT4App).GetMethod("BuildWorld", BindingFlags.Instance | BindingFlags.NonPublic);
                if (build == null) throw new InvalidOperationException("BuildWorld not found");
                build.Invoke(app, null);

                // ---- put the world into a representative mid-run state ----
                var shutter = UnityEngine.Object.FindFirstObjectByType<ShutterDoor>();
                if (shutter != null) shutter.Snap(false);
                Debug.Log("ORDIA_PREVIEW: shutter=" + (shutter != null ? "found" : "MISSING"));

                // move one agent onto the L2 deck so the wire ghost can be demonstrated through the control block wall
                foreach (var am in UnityEngine.Object.FindObjectsByType<AgentMachine>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (am.agentName == "FILLA")
                    {
                        am.transform.position = new Vector3(-13.5f, 4.4f, -6.0f);
                        am.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                    }
                }

                // activate cascade FX (and the no-oxygen hazard zone) and pose them deterministically
                foreach (var site in UnityEngine.Object.FindObjectsByType<IncidentSite>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (!site.isCascade) continue;
                    var fx = site.GetComponentInChildren<IncidentFx>(true);
                    if (fx != null) fx.gameObject.SetActive(true);
                }
                foreach (var fx in UnityEngine.Object.FindObjectsByType<IncidentFx>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (fx.gameObject.activeInHierarchy) fx.Tick(2.35f);
                }
                foreach (var hz in UnityEngine.Object.FindObjectsByType<HazardZoneFx>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (hz.gameObject.activeInHierarchy) hz.Tick(2.35f);
                }

                var camGo = new GameObject("PreviewCam");
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.nearClipPlane = 0.08f;
                cam.farClipPlane = 200f;
                cam.fieldOfView = 72f;
                AgentWireGhost.Viewer = camGo.transform;

                // 1) ground level, Ingress looking north at the gates
                Shot(cam, dir + "/01_ingress_north.png", new Vector3(0f, 1.7f, -20.5f), new Vector3(0f, 2.2f, -2f));
                // 2) ground level, Ingress looking at the SOL standby bay
                Shot(cam, dir + "/02_sol_bay.png", new Vector3(3.5f, 1.7f, -15.5f), new Vector3(8.5f, 1.2f, -18.4f));
                // 3) Central hall, ground, looking at the L1 block
                Shot(cam, dir + "/03_central_L1block.png", new Vector3(-3.5f, 1.7f, -2.5f), new Vector3(6f, 3.0f, 12f));
                // 4) Central hall, ground, looking at the L2 control block across the partition (wire ghost demo)
                Shot(cam, dir + "/04_wire_through_wall.png", new Vector3(-2.6f, 1.7f, -6.0f), new Vector3(-13.5f, 5.2f, -6.0f));
                // 5) West sector: shutter lowered in the ramp approach
                if (shutter != null) shutter.Snap(true);
                Shot(cam, dir + "/05_shutter_lowered.png", new Vector3(-13f, 1.7f, 14.5f), new Vector3(-13f, 1.6f, 9.0f));
                if (shutter != null) shutter.Snap(false);
                // 6) Smoke test: hazard zone at C4
                Shot(cam, dir + "/06_no_oxygen_zone.png", new Vector3(-4.2f, 1.7f, 8.0f), new Vector3(2f, 1.2f, 12f));
                // 7) L1 interior room
                Shot(cam, dir + "/07_L1_room.png", new Vector3(1.5f, 4.5f, 9.6f), new Vector3(6f, 3.4f, 14.5f));
                // 8) L2 interior room (agent + incidents)
                Shot(cam, dir + "/08_L2_room.png", new Vector3(-10.2f, 6.0f, -1.5f), new Vector3(-14f, 5.0f, -7f));
                // 9) overview from above (partition layout)
                Shot(cam, dir + "/09_overview.png", new Vector3(4f, 26f, -30f), new Vector3(-2f, 0f, 2f));
                // 10) ground-level view of the east sector gate
                Shot(cam, dir + "/10_east_gate.png", new Vector3(6f, 1.7f, -7f), new Vector3(17f, 1.8f, -5.5f));
                // 11) L2 ramp corridor mouth (from the west sector, shutter raised)
                Shot(cam, dir + "/11_corridor_l2_mouth.png", new Vector3(-13f, 1.7f, 14.0f), new Vector3(-13f, 1.6f, 9.0f));
                // 12) inside the L2 ramp corridor looking up
                Shot(cam, dir + "/12_corridor_l2_inside.png", new Vector3(-13f, 1.9f, 8.4f), new Vector3(-13f, 4.2f, 1.0f));
                // 13) L1 ramp corridor mouth
                Shot(cam, dir + "/13_corridor_l1_mouth.png", new Vector3(6f, 1.7f, 0.2f), new Vector3(6f, 2.6f, 6.0f));
                // 14) V_W gate arch (x=-7.5 wall → arch must span Z)
                Shot(cam, dir + "/14_gate_vw.png", new Vector3(-4.6f, 1.7f, 14.75f), new Vector3(-7.5f, 1.5f, 14.75f));
                // 15) H1 west gate arch (z=-11.5 wall → arch must span X)
                Shot(cam, dir + "/15_gate_h1_west.png", new Vector3(-19.95f, 1.7f, -15.0f), new Vector3(-19.95f, 1.5f, -11.2f));
                // 16) INGRESS props (locker / crates / console)
                Shot(cam, dir + "/16_props_ingress.png", new Vector3(-10.5f, 1.7f, -15.8f), new Vector3(-13.2f, 1.0f, -19.6f));
                // 17) POWER props (generators)
                Shot(cam, dir + "/17_props_power.png", new Vector3(16.2f, 1.7f, 8.6f), new Vector3(20f, 1.0f, 5.0f));
                // 18) CONTROL props (server racks on L2)
                Shot(cam, dir + "/18_props_control.png", new Vector3(-13.4f, 6.2f, -4.9f), new Vector3(-17f, 5.2f, -4.9f));
                // 19) command room (looking south from the room centre toward spawn/desks/screens)
                Shot(cam, dir + "/19_command_room.png", new Vector3(0f, 1.7f, -12.6f), new Vector3(0.5f, 1.4f, -21f));
                // 20) ceiling view
                Shot(cam, dir + "/20_ceiling.png", new Vector3(0f, 1.7f, -6f), new Vector3(0f, 9.5f, 8f));
                // 21) wall decor (central hall, V_E wall & H1 corner)
                Shot(cam, dir + "/21_wall_decor.png", new Vector3(4f, 1.7f, -6.5f), new Vector3(11.5f, 4.2f, -4.0f));
                // 22) treadmill close-up
                Shot(cam, dir + "/22_treadmill.png", new Vector3(1.8f, 1.7f, -15.4f), new Vector3(4.4f, 0.7f, -18.3f));

                Debug.Log("ORDIA_PREVIEW: PASS -> " + dir);
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_PREVIEW: FAIL / " + e);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Ordia/T4/Preview New Tripo Prefabs")]
        public static void BatchCaptureNewPrefabs()
        {
            try
            {
                string dir = Environment.GetEnvironmentVariable("ORDIA_PREVIEW_DIR");
                if (string.IsNullOrEmpty(dir)) dir = "D:/ToolProjects/tmp/t4-layout-preview";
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
                floor.transform.localScale = new Vector3(30f, 0.1f, 12f);

                string[] keys = { "agent_sol", "shutter_housing", "hazard_o2_sign", "sector_gate" };
                float[] heights = { 1.7f, 0.85f, 1.7f, 2.8f };
                for (int i = 0; i < keys.Length; i++)
                {
                    GameObject go = OrdiaT4StageBuilder.EnvVisual(keys[i], new Vector3(-6.5f + i * 4.3f, 0f, 1.5f), 0f, heights[i]);
                    var rs = go.GetComponentsInChildren<Renderer>();
                    Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.zero);
                    for (int r = 1; r < rs.Length; r++) b.Encapsulate(rs[r].bounds);
                    Debug.Log("ORDIA_NEWPREFAB: " + keys[i] + " renderers=" + rs.Length + " boundsSize=" + b.size.ToString("F2") + " min=" + b.min.ToString("F2"));
                }

                var camGo = new GameObject("PreviewCam");
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.07f, 0.09f, 0.12f, 1f);
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 100f;
                cam.fieldOfView = 50f;
                Shot(cam, dir + "/prefabs_front.png", new Vector3(0.5f, 2.4f, 10.5f), new Vector3(0.5f, 1.2f, 1.5f));
                Shot(cam, dir + "/prefabs_diag.png", new Vector3(7f, 4.5f, 8.5f), new Vector3(0.5f, 1.0f, 1.5f));
                Debug.Log("ORDIA_NEWPREFAB: PASS");
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_NEWPREFAB: FAIL / " + e);
                EditorApplication.Exit(1);
            }
        }

        private static void Shot(Camera cam, string path, Vector3 pos, Vector3 lookAt)
        {
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt, Vector3.up);
            AgentWireGhost.Viewer = cam.transform;
            // occlusion test for every wire ghost from this camera
            foreach (var ghost in UnityEngine.Object.FindObjectsByType<AgentWireGhost>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                ghost.Refresh();
            }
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
            Debug.Log("ORDIA_PREVIEW: shot " + Path.GetFileName(path) + " bytes=" + png.Length);
        }
    }
}
