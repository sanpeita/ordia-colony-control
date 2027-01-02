using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Ordia.T4.Editor
{
    public static class OrdiaT4ProjectBuilder
    {
        private const string ScenePath = "Assets/Scenes/OrdiaT4.unity";
        private const string MaterialDir = "Assets/OrdiaT4/Resources/Materials";
        private const string TripoDir = "Assets/OrdiaT4/Resources/Tripo";

        [MenuItem("Ordia/T4/Prepare Scene and Validate")]
        public static void PrepareMenu()
        {
            EnsureMaterials();
            CreateOrRepairScene();
            ValidateAll();
        }

        public static void BatchPrepareAndValidate()
        {
            RunBatch("PREPARE_AND_VALIDATE", () =>
            {
                EnsureMaterials();
                CreateOrRepairScene();
                ValidateAll();
            });
        }

        public static void BatchValidateAll()
        {
            RunBatch("VALIDATE_ONLY", () => ValidateAll());
        }

        public static void BatchBuildWindows()
        {
            RunBatch("BUILD_WINDOWS", () =>
            {
                EnsureMaterials();
                CreateOrRepairScene();
                ValidateAll();
                string projectRoot = ProjectRoot();
                string buildDir = Path.Combine(projectRoot, "Builds", "Windows");
                Directory.CreateDirectory(buildDir);
                string exe = Path.Combine(buildDir, "OrdiaT4.exe");
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = exe,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                Assert(report.summary.result == BuildResult.Succeeded, "Windows build failed: " + report.summary.result);
                Assert(File.Exists(exe), "Windows exe missing");
                Debug.Log("ORDIA_T4_BUILD_WINDOWS: PASS / " + exe);
            });
        }

        public static void BatchBuildWebGL()
        {
            RunBatch("BUILD_WEBGL", () =>
            {
                bool webglModuleVersion = Application.unityVersion.StartsWith("6000.6.", StringComparison.Ordinal)
                    || Application.unityVersion.StartsWith("6000.7.", StringComparison.Ordinal);
                Assert(webglModuleVersion,
                    "WebGL build requires Unity 6000.6.x or 6000.7.x with the Web Build Support module. actual=" + Application.unityVersion);
                EnsureMaterials();
                CreateOrRepairScene();
                ValidateAll();
                string projectRoot = ProjectRoot();
                string buildDir = Path.Combine(projectRoot, "Builds", "WebGL");
                Directory.CreateDirectory(buildDir);
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = buildDir,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None,
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                Assert(report.summary.result == BuildResult.Succeeded,
                    "WebGL build failed: " + report.summary.result + " / errors=" + report.summary.totalErrors);
                Assert(File.Exists(Path.Combine(buildDir, "index.html")), "WebGL index.html missing");
                long total = 0;
                foreach (string f in Directory.EnumerateFiles(buildDir, "*", SearchOption.AllDirectories))
                    total += new FileInfo(f).Length;
                Assert(total < 100L * 1024 * 1024, "WebGL build over 100MB: " + (total / 1048576.0).ToString("0.0"));
                Debug.Log("ORDIA_T4_BUILD_WEBGL: PASS / " + buildDir + " / sizeMB=" + (total / 1048576.0).ToString("0.0"));
            });
        }

        // ------------------------------------------------------------- scene

        public static void CreateOrRepairScene()
        {
            EnsureFolder("Assets", "Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.84f, 0.90f, 1f);
            light.intensity = 1.35f;
            lightGo.transform.rotation = Quaternion.Euler(48f, -30f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.36f, 0.42f, 0.52f, 1f);

            var appGo = new GameObject("OrdiaT4App");
            appGo.AddComponent<OrdiaT4App>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "Unotchi Universe";
            PlayerSettings.productName = "OrdiaT4";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            AssetDatabase.SaveAssets();
            Debug.Log("ORDIA_T4_SCENE: READY / " + ScenePath);
        }

        // ---------------------------------------------------------- materials

        private static void EnsureMaterials()
        {
            EnsureFolder("Assets", "OrdiaT4");
            EnsureFolder("Assets/OrdiaT4", "Resources");
            EnsureFolder("Assets/OrdiaT4/Resources", "Materials");
            EnsureFolder("Assets/OrdiaT4/Resources", "Tripo");

            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            Assert(sh != null, "URP/Lit shader not found");

            MakeMat(sh, "Floor", new Color(0.10f, 0.13f, 0.17f), null);
            MakeMat(sh, "Platform", new Color(0.17f, 0.21f, 0.28f), null);
            MakeMat(sh, "Ramp", new Color(0.42f, 0.36f, 0.14f), null);
            MakeMat(sh, "Wall", new Color(0.07f, 0.09f, 0.13f), null);
            MakeMat(sh, "Cover", new Color(0.22f, 0.26f, 0.33f), null);
            MakeMat(sh, "AccentCyan", new Color(0.10f, 0.85f, 0.95f), new Color(0.10f, 0.75f, 0.85f));
            MakeMat(sh, "AccentOrange", new Color(1.00f, 0.55f, 0.15f), new Color(0.85f, 0.40f, 0.08f));
            MakeMat(sh, "AccentViolet", new Color(0.65f, 0.45f, 1.00f), new Color(0.50f, 0.30f, 0.85f));
            MakeMat(sh, "AccentAmber", new Color(1.00f, 0.85f, 0.30f), new Color(0.85f, 0.65f, 0.15f));
            MakeMat(sh, "AccentWhite", new Color(0.95f, 0.97f, 1.00f), null);
            MakeMat(sh, "AccentGreen", new Color(0.35f, 0.95f, 0.45f), new Color(0.20f, 0.70f, 0.30f));
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Assert(unlit != null, "URP/Unlit shader not found");
            MakeUnlitMat(unlit, "LineGreen", new Color(0.25f, 1.00f, 0.40f));
            MakeUnlitMat(unlit, "LineYellow", new Color(1.00f, 0.90f, 0.25f));
            MakeUnlitMat(unlit, "LineRed", new Color(1.00f, 0.25f, 0.15f));
            AssetDatabase.SaveAssets();
        }

        private static void MakeUnlitMat(Shader sh, string name, Color color)
        {
            string path = MaterialDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = sh;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            EditorUtility.SetDirty(m);
        }

        private static void MakeMat(Shader sh, string name, Color baseColor, Color? emission)
        {
            string path = MaterialDir + "/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = sh;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseColor);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(m);
        }

        // --------------------------------------------------------- validation

        private static void ValidateAll()
        {
            Assert(File.Exists(ScenePath), "Scene missing: " + ScenePath);
            Assert(EditorBuildSettings.scenes.Length == 1 && EditorBuildSettings.scenes[0].path == ScenePath,
                "Build settings must contain only " + ScenePath);
            Assert(PlayerSettings.productName == "OrdiaT4", "productName mismatch: " + PlayerSettings.productName);
            Assert(PlayerSettings.companyName == "Unotchi Universe", "companyName mismatch");

            string[] mats = { "Floor", "Platform", "Ramp", "Wall", "Cover", "AccentCyan", "AccentOrange", "AccentViolet", "AccentAmber", "AccentWhite", "AccentGreen", "LineGreen", "LineYellow", "LineRed" };
            foreach (string name in mats)
            {
                Assert(File.Exists(MaterialDir + "/" + name + ".mat"), "Material missing: " + name);
            }

            string[] runtime =
            {
                "Assets/OrdiaT4/Runtime/OrdiaT4App.cs",
                "Assets/OrdiaT4/Runtime/OrdiaT4StageBuilder.cs",
                "Assets/OrdiaT4/Runtime/PlayerFpsController.cs",
                "Assets/OrdiaT4/Runtime/AgentMachine.cs",
                "Assets/OrdiaT4/Runtime/IncidentSite.cs",
                "Assets/OrdiaT4/Runtime/OrdiaT4Types.cs",
                "Assets/OrdiaT4/Runtime/OrdiaT4Loc.cs",
                "Assets/OrdiaT4/Runtime/IncidentFx.cs",
                "Assets/OrdiaT4/Runtime/OrdiaT4Fx.cs",
                "Assets/OrdiaT4/Runtime/HazardZoneFx.cs",
                "Assets/OrdiaT4/Runtime/ShutterDoor.cs",
                "Assets/OrdiaT4/Runtime/AgentWireGhost.cs",
            };
            foreach (string p in runtime) Assert(File.Exists(p), "Runtime script missing: " + p);

            // no tutorial content anywhere in T4 assets
            string[] hits = Directory.GetFiles("Assets/OrdiaT4", "*", SearchOption.AllDirectories);
            foreach (string f in hits)
            {
                if (f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) && Path.GetFileName(f).IndexOf("Tutorial", StringComparison.OrdinalIgnoreCase) >= 0)
                    throw new InvalidOperationException("Tutorial file must not exist: " + f);
            }

            Debug.Log("ORDIA_T4_VALIDATE: scene/materials/runtime/notutorial OK");
        }

        private static string ProjectRoot()
        {
            return Directory.GetParent(Application.dataPath)?.FullName
                   ?? throw new InvalidOperationException("Project root could not be resolved.");
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        private static void RunBatch(string mode, Action body)
        {
            try
            {
                body();
                Debug.Log("ORDIA_T4_VALIDATION: PASS / " + mode);
            }
            catch (Exception e)
            {
                Debug.LogError("ORDIA_T4_VALIDATION: FAIL / " + mode + " / " + e.Message);
                EditorApplication.Exit(1);
                throw;
            }
        }
    }
}
