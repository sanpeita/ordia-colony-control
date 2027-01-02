using System.Collections.Generic;
using UnityEngine;

namespace Ordia.T4
{
    /// <summary>
    /// 壁の向こう（遮蔽物の裏）にいるエージェントロボをワイヤーフレームで見せる。
    /// ソリッド表示はそのままに、遮蔽されている間だけ LINE トポロジのゴーストを ZTest Always で描く。
    /// メッシュは Tripo モデルの三角形から重複辺を除いて作るので、見た目はモデルそのままのエッジ。
    /// </summary>
    public class AgentWireGhost : MonoBehaviour
    {
        public static Transform Viewer;
        public float maxDistance = 70f;
        public Vector3 sampleOffset = new Vector3(0f, 1.0f, 0f);

        private readonly List<Renderer> ghosts = new List<Renderer>();
        private bool shown;
        private bool forced;

        public static AgentWireGhost Attach(GameObject owner, GameObject visualRoot, Color color)
        {
            var ghost = owner.AddComponent<AgentWireGhost>();
            ghost.Build(visualRoot, color);
            return ghost;
        }

        private void Build(GameObject visualRoot, Color color)
        {
            if (visualRoot == null) return;
            Material mat = OrdiaT4Fx.Glow(color, 1.7f, true);
            var filters = visualRoot.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                Mesh src = filters[i].sharedMesh;
                if (src == null) continue;
                Mesh wire = OrdiaT4Fx.BuildWireMesh(src, 60000);
                if (wire == null) continue;
                GameObject go = new GameObject("WireGhost");
                go.transform.SetParent(filters[i].transform, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
                go.AddComponent<MeshFilter>().sharedMesh = wire;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.enabled = false;
                ghosts.Add(mr);
            }
            if (ghosts.Count > 0)
                Debug.Log("ORDIA_WIRE: ghost built for " + name + " meshes=" + ghosts.Count);
        }

        public int GhostMeshCount { get { return ghosts.Count; } }

        void Update()
        {
            if (forced) return;
            Refresh();
        }

        /// <summary>遮蔽判定を1回実行する（プレビュー撮影からも呼ぶ）。</summary>
        public void Refresh()
        {
            if (ghosts.Count == 0 || forced) return;
            bool occ = false;
            if (Viewer != null)
            {
                Vector3 eye = Viewer.position;
                Vector3 target = transform.position + sampleOffset;
                float dist = Vector3.Distance(eye, target);
                if (dist <= maxDistance && dist > 0.6f)
                {
                    RaycastHit hit;
                    if (Physics.Linecast(eye, target, out hit, ~0, QueryTriggerInteraction.Ignore))
                    {
                        occ = hit.collider.transform.root != transform.root;
                    }
                }
            }
            Apply(occ);
        }

        private void Apply(bool on)
        {
            if (on == shown) return;
            shown = on;
            for (int i = 0; i < ghosts.Count; i++)
            {
                if (ghosts[i] != null) ghosts[i].enabled = on;
            }
        }

        /// <summary>検証用：遮蔽判定を無視して強制的に表示/非表示。</summary>
        public void ForceVisible(bool on)
        {
            forced = true;
            shown = on;
            for (int i = 0; i < ghosts.Count; i++)
            {
                if (ghosts[i] != null) ghosts[i].enabled = on;
            }
        }
    }
}
