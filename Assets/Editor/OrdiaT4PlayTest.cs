using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ordia.T4.Editor
{
    /// <summary>
    /// プレイモードの自動検証（バッチ）。ORDIA_PLAYTEST=1 のときだけ動く。
    /// 実行: Unity.exe -batchmode -nographics -projectPath D:/ToolProjects/ordia-t4
    ///        -executeMethod Ordia.T4.Editor.OrdiaT4PlayTest.Mark   （環境変数 ORDIA_PLAYTEST=1）
    /// 確認する内容: 区画ゲート経由の NavMesh 経路、シャッターの物理的な遮蔽（IsClosed / BlockerEnabled / PanelY）、
    /// SOL の待機ベイからの出動、各エージェントの到着。
    /// </summary>
    [InitializeOnLoad]
    public static class OrdiaT4PlayTest
    {
        private const string StepKey = "ordiaPlayTestStep";
        private const string TimeKey = "ordiaPlayTestTime";

        public static void Mark() { /* エントリポイント（静的 ctor が走らせる） */ }

        static OrdiaT4PlayTest()
        {
            if (Environment.GetEnvironmentVariable("ORDIA_PLAYTEST") != "1") return;
            EditorApplication.update += Tick;
        }

        private static void SetStep(int s)
        {
            SessionState.SetInt(StepKey, s);
            SessionState.SetFloat(TimeKey, (float)EditorApplication.timeSinceStartup);
        }

        private static void Tick()
        {
            int step = SessionState.GetInt(StepKey, 0);
            float since = (float)EditorApplication.timeSinceStartup - SessionState.GetFloat(TimeKey, 0f);

            if (step == 0)
            {
                EditorSceneManager.OpenScene("Assets/Scenes/OrdiaT4.unity");
                SetStep(1);
                return;
            }
            if (step == 1)
            {
                if (since > 1.2f)
                {
                    EditorApplication.EnterPlaymode();
                    SetStep(2);
                }
                return;
            }
            if (step == 2)
            {
                if (!EditorApplication.isPlaying) return;
                var app = UnityEngine.Object.FindFirstObjectByType<OrdiaT4App>();
                if (app == null) return;
                if (Time.time < 0.4f) return;

                var t = typeof(OrdiaT4App);
                OrdiaT4App.DebugAutoRun = true;
                MethodInfo startRun = t.GetMethod("StartRun", BindingFlags.Instance | BindingFlags.NonPublic);
                if (startRun != null) startRun.Invoke(app, null);
                Debug.Log("ORDIA_TEST: started run (DebugAutoRun=true)");

                List<IncidentSite> all = CollectSites(app);
                List<AgentMachine> agents = GetList<AgentMachine>(app, "agents");
                AgentMachine sol = (AgentMachine)t.GetField("tempAgent", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(app);
                Vector3 solBay = sol != null ? sol.transform.position : Vector3.zero;
                for (int i = 0; i < all.Count; i++)
                {
                    // Phase 1: reachability from the SOL bay / agents' docks
                    Vector3 from = i % 2 == 0 && agents.Count > 0 ? agents[0].transform.position : solBay;
                    Vector3 to = all[i].StandPoint;
                    NavMeshPath path = new NavMeshPath();
                    bool ok = NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path);
                    float len = 0f;
                    for (int k = 1; k < path.corners.Length; k++) len += Vector3.Distance(path.corners[k - 1], path.corners[k]);
                    Debug.Log("ORDIA_TEST PATH " + all[i].id + " ok=" + ok + " status=" + path.status + " len=" + len.ToString("F1")
                        + " from=" + from.ToString("F1") + " to=" + to.ToString("F1"));
                }
                SetStep(3);
                return;
            }
            if (step == 3)
            {
                if (!EditorApplication.isPlaying) return;
                var app = UnityEngine.Object.FindFirstObjectByType<OrdiaT4App>();
                if (app == null) return;
                float el = app.elapsed;
                bool f1 = SessionState.GetBool("ordiaF1", false);
                bool f2 = SessionState.GetBool("ordiaF2", false);
                bool f3 = SessionState.GetBool("ordiaF3", false);
                bool f4 = SessionState.GetBool("ordiaF4", false);
                bool f5 = SessionState.GetBool("ordiaF5", false);
                bool f6 = SessionState.GetBool("ordiaF6", false);

                if (!f5 && el >= 39.0f)
                {
                    SessionState.SetBool("ordiaF5", true);
                    // 無酸素域（C4）の中心へプレイヤーを置き、押し戻しが効くかを検証する
                    var pc = UnityEngine.Object.FindFirstObjectByType<PlayerFpsController>();
                    if (pc != null)
                    {
                        pc.Teleport(new Vector3(2f, 0.1f, 12f), 0f);
                        Debug.Log("ORDIA_TEST: teleported player into C4 centre at elapsed=" + el.ToString("F1"));
                    }
                    else Debug.Log("ORDIA_TEST: PlayerFpsController not found");
                }
                if (!f6 && el >= 41.0f)
                {
                    SessionState.SetBool("ordiaF6", true);
                    var pc = UnityEngine.Object.FindFirstObjectByType<PlayerFpsController>();
                    if (pc != null)
                    {
                        Vector3 p = pc.transform.position;
                        float dz = Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(2f, 0f, 12f));
                        Debug.Log("ORDIA_TEST: player after C4 push pos=" + p.ToString("F2") + " distXZ=" + dz.ToString("F2") + " pushedOut=" + (dz >= 4.4f));
                    }
                }

                if (!f1 && el >= 33.5f)
                {
                    SessionState.SetBool("ordiaF1", true);
                    // make sure the shutter cascade actually fires even if root B was already resolved
                    var cascades = GetList<IncidentSite>(app, "cascades");
                    foreach (var c in cascades)
                    {
                        if (c.id != "C3") continue;
                        if (!c.cascadeActive && !c.prevented && !c.resolved)
                        {
                            MethodInfo act = typeof(OrdiaT4App).GetMethod("ActivateCascade", BindingFlags.Instance | BindingFlags.NonPublic);
                            act.Invoke(app, new object[] { c });
                            Debug.Log("ORDIA_TEST: forced C3 activation at elapsed=" + el.ToString("F1"));
                        }
                        else
                        {
                            Debug.Log("ORDIA_TEST: C3 state active=" + c.cascadeActive + " prevented=" + c.prevented + " at elapsed=" + el.ToString("F1"));
                        }
                    }
                }
                if (!f2 && el >= 37.0f)
                {
                    SessionState.SetBool("ordiaF2", true);
                    Dump(app, "t37");
                }
                if (!f3 && el >= 48.0f)
                {
                    SessionState.SetBool("ordiaF3", true);
                    Dump(app, "t48");
                }
                if (!f4 && el >= 60.0f)
                {
                    SessionState.SetBool("ordiaF4", true);
                    Dump(app, "t60");
                    SessionState.SetInt(StepKey, 98);
                    EditorApplication.ExitPlaymode();
                }
                return;
            }
            if (step == 98)
            {
                // play mode exit triggers a domain reload; finish here
                EditorApplication.Exit(0);
            }
        }

        private static List<IncidentSite> CollectSites(OrdiaT4App app)
        {
            List<IncidentSite> all = new List<IncidentSite>();
            all.AddRange(GetList<IncidentSite>(app, "roots"));
            all.AddRange(GetList<IncidentSite>(app, "cascades"));
            return all;
        }

        private static List<T> GetList<T>(OrdiaT4App app, string field)
        {
            FieldInfo fi = typeof(OrdiaT4App).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            if (fi == null) return new List<T>();
            object v = fi.GetValue(app);
            var list = v as System.Collections.IEnumerable;
            var res = new List<T>();
            if (list == null) return res;
            foreach (object o in list) if (o is T) res.Add((T)o);
            return res;
        }

        private static void Dump(OrdiaT4App app, string tag)
        {
            var t = typeof(OrdiaT4App);
            Debug.Log("ORDIA_TEST " + tag + ": elapsed=" + app.elapsed.ToString("F1") + " phase=" + app.phase
                + " clearedRoots=" + app.clearedRoots + " prevented=" + app.preventedCount + " clearedCascades=" + app.clearedCascades);

            foreach (var r in GetList<IncidentSite>(app, "roots"))
                Debug.Log("ORDIA_TEST " + tag + " ROOT " + r.id + " resolved=" + r.resolved + " progress=" + r.progress.ToString("F0")
                    + " agent=" + (r.assignedAgent != null ? r.assignedAgent.agentName + "/" + r.assignedAgent.phase : "-"));
            foreach (var c in GetList<IncidentSite>(app, "cascades"))
                Debug.Log("ORDIA_TEST " + tag + " CASCADE " + c.id + " " + c.kind + " active=" + c.cascadeActive + " prevented=" + c.prevented
                    + " resolved=" + c.resolved + " progress=" + c.progress.ToString("F0")
                    + " agent=" + (c.assignedAgent != null ? c.assignedAgent.agentName + "/" + c.assignedAgent.phase : "-"));

            ShutterDoor sd = UnityEngine.Object.FindFirstObjectByType<ShutterDoor>();
            if (sd != null)
                Debug.Log("ORDIA_TEST " + tag + " SHUTTER closed=" + sd.IsClosed + " open=" + sd.IsOpen
                    + " panelY=" + sd.PanelY.ToString("F2") + " blocker=" + sd.BlockerEnabled);
            else
                Debug.Log("ORDIA_TEST " + tag + " SHUTTER missing");

            AgentMachine sol = (AgentMachine)t.GetField("tempAgent", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(app);
            Debug.Log("ORDIA_TEST " + tag + " SOL phase=" + (sol != null ? sol.phase.ToString() : "-")
                + " pos=" + (sol != null ? sol.transform.position.ToString("F1") : "-")
                + " target=" + (sol != null && sol.target != null ? sol.target.id : "-"));

            foreach (var a in GetList<AgentMachine>(app, "agents"))
                Debug.Log("ORDIA_TEST " + tag + " AGENT " + a.agentName + " phase=" + a.phase + " arrived=" + a.hasArrived
                    + " pos=" + a.transform.position.ToString("F1") + " target=" + (a.target != null ? a.target.id : "-"));
        }
    }
}
