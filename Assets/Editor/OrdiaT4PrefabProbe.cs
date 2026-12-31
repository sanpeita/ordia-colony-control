using UnityEngine;

namespace Ordia.T4.Editor
{
    /// <summary>Tripo prefab の bounds と FitHeight の結果を計測する診断（読み取り専用）。</summary>
    public static class OrdiaT4PrefabProbe
    {
        private static readonly string[] Keys =
        {
            "agent_filla", "agent_terra", "agent_luna", "agent_sola",
            "greenhouse_dome", "oxygen_tank", "workstation", "comm_antenna"
        };

        public static void Run()
        {
            foreach (string key in Keys)
            {
                GameObject pf = Resources.Load<GameObject>("Tripo/" + key);
                if (pf == null)
                {
                    Debug.Log("ORDIA_PROBE " + key + ": prefab=NULL");
                    continue;
                }

                GameObject inst = Object.Instantiate(pf);
                Renderer[] rs = inst.GetComponentsInChildren<Renderer>();
                Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds();
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                Debug.Log("ORDIA_PROBE " + key + ": renderers=" + rs.Length
                    + " rawSize=" + b.size.ToString("F3") + " rawCenter=" + b.center.ToString("F3")
                    + " rootScale=" + inst.transform.localScale.ToString("F3"));

                GameObject fitted = OrdiaT4StageBuilder.FitHeight(inst, 1.7f);
                Renderer[] rs2 = fitted.GetComponentsInChildren<Renderer>();
                Bounds b2 = rs2.Length > 0 ? rs2[0].bounds : new Bounds();
                for (int i = 1; i < rs2.Length; i++) b2.Encapsulate(rs2[i].bounds);
                Debug.Log("ORDIA_PROBE " + key + ": fittedScale=" + fitted.transform.localScale.ToString("F3")
                    + " fittedSize=" + b2.size.ToString("F3"));

                Object.DestroyImmediate(fitted);
            }

            Debug.Log("ORDIA_PROBE: DONE");
        }
    }
}
