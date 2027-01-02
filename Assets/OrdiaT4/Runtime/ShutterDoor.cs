using UnityEngine;
using UnityEngine.AI;

namespace Ordia.T4
{
    /// <summary>
    /// 通路を物理的に塞ぐ非常シャッター。パネルが上方のハウジングから降下し、
    /// BoxCollider（プレイヤー）と NavMeshObstacle（エージェント）の両方で侵入を止める。
    /// 視線の通り道ではなく「通路（ランプ入口）」に置くこと。
    /// </summary>
    public class ShutterDoor : MonoBehaviour
    {
        public float slide = 2.95f;
        public float lowerSeconds = 0.9f;
        public float raiseSeconds = 0.85f;
        public float panelHeight = 3.0f;
        public float panelWidth = 3.9f;

        private enum State { Open, Lowering, Closed, Raising }
        private State state = State.Open;
        private float timer;
        private Transform panel;
        private BoxCollider col;
        private NavMeshObstacle obstacle;

        public bool IsClosed { get { return state == State.Closed; } }
        public bool IsOpen { get { return state == State.Open; } }
        public float PanelY { get { return panel != null ? panel.localPosition.y : -1f; } }
        public bool BlockerEnabled { get { return col != null && col.enabled; } }

        public static ShutterDoor Create(Transform parent, Vector3 groundCenter, float width, float height)
        {
            GameObject root = new GameObject("ShutterDoor");
            root.transform.SetParent(parent, false);
            root.transform.position = groundCenter;
            root.transform.rotation = Quaternion.identity;
            var d = root.AddComponent<ShutterDoor>();
            d.panelWidth = width;
            d.panelHeight = height;
            d.slide = Mathf.Max(0.5f, height - 0.05f);
            d.Build();
            return d;
        }

        private void Build()
        {
            float w = panelWidth;
            float h = panelHeight;
            float towerH = h + slide + 0.5f;

            // ---- static frame ----
            OrdiaT4StageBuilder.Cube(transform, "RailW", new Vector3(-(w * 0.5f + 0.11f), towerH * 0.5f, 0f),
                new Vector3(0.22f, towerH, 0.5f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(transform, "RailE", new Vector3(w * 0.5f + 0.11f, towerH * 0.5f, 0f),
                new Vector3(0.22f, towerH, 0.5f), Quaternion.identity, "Cover");
            OrdiaT4StageBuilder.Cube(transform, "Header", new Vector3(0f, h + slide + 0.25f, 0f),
                new Vector3(w + 0.66f, 0.5f, 0.62f), Quaternion.identity, "Cover");
            // back plate only covers the upper part (where the panel parks) so it never blocks the passage
            float plateH = slide + 0.15f;
            GameObject backPlate = OrdiaT4StageBuilder.Cube(transform, "BackPlate", new Vector3(0f, h + 0.15f + plateH * 0.5f, -0.26f),
                new Vector3(w, plateH, 0.10f), Quaternion.identity, "Wall");
            StripCollider(backPlate);
            GameObject threshold = OrdiaT4StageBuilder.Cube(transform, "Threshold", new Vector3(0f, 0.09f, 0.21f),
                new Vector3(w - 0.1f, 0.18f, 0.05f), Quaternion.identity, "AccentAmber");
            StripCollider(threshold);

            // ---- moving panel ----
            GameObject pgo = new GameObject("Panel");
            pgo.transform.SetParent(transform, false);
            pgo.transform.localPosition = new Vector3(0f, slide, 0f);
            panel = pgo.transform;

            int slats = 8;
            float slatH = (h - slats * 0.015f) / slats;
            for (int i = 0; i < slats; i++)
            {
                float y = 0.015f + i * (slatH + 0.015f) + slatH * 0.5f;
                OrdiaT4StageBuilder.Cube(panel, "Slat" + i, new Vector3(0f, y, 0f),
                    new Vector3(w - 0.08f, slatH, 0.30f), Quaternion.identity, (i % 2 == 0) ? "Cover" : "Platform");
            }
            OrdiaT4StageBuilder.Cube(panel, "BottomBar", new Vector3(0f, 0.06f, 0f),
                new Vector3(w - 0.02f, 0.12f, 0.38f), Quaternion.identity, "AccentAmber");
            OrdiaT4StageBuilder.Cube(panel, "MidStripe", new Vector3(0f, h * 0.5f, 0.17f),
                new Vector3(w - 0.06f, 0.20f, 0.03f), Quaternion.identity, "AccentAmber");

            col = pgo.AddComponent<BoxCollider>();
            col.size = new Vector3(w - 0.02f, h, 0.40f);
            col.center = new Vector3(0f, h * 0.5f, 0f);
            col.enabled = false;

            obstacle = pgo.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(w - 0.02f, h, 0.40f);
            obstacle.center = new Vector3(0f, h * 0.5f, 0f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            obstacle.enabled = false;
        }

        public void Lower()
        {
            if (state == State.Lowering || state == State.Closed) return;
            state = State.Lowering;
            timer = 0f;
            col.enabled = true;
            obstacle.enabled = true;
            Debug.Log("ORDIA_SHUTTER: lowering at " + transform.position.ToString("F1"));
        }

        public void Raise()
        {
            if (state == State.Open || state == State.Raising) return;
            state = State.Raising;
            timer = 0f;
            Debug.Log("ORDIA_SHUTTER: raising");
        }

        /// <summary>検証・プレビュー用に即時状態を再現する。</summary>
        public void Snap(bool lowered)
        {
            timer = 0f;
            if (lowered)
            {
                state = State.Closed;
                col.enabled = true;
                obstacle.enabled = true;
                SetPanelY(0f);
            }
            else
            {
                state = State.Open;
                col.enabled = false;
                obstacle.enabled = false;
                SetPanelY(slide);
            }
        }

        /// <summary>装飾キューブのコライダーを外す（通行を塞がないため）。</summary>
        private static void StripCollider(GameObject go)
        {
            if (go == null) return;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
        }

        private void SetPanelY(float y)
        {
            if (panel == null) return;
            Vector3 p = panel.localPosition;
            p.y = y;
            panel.localPosition = p;
        }

        void Update()
        {
            if (panel == null) return;
            float dt = Time.deltaTime;
            switch (state)
            {
                case State.Lowering:
                    timer += dt;
                    {
                        float u = Mathf.Clamp01(timer / lowerSeconds);
                        SetPanelY(Mathf.Lerp(slide, 0f, u * u));
                        if (u >= 1f) { state = State.Closed; timer = 0f; SetPanelY(0f); }
                    }
                    break;
                case State.Closed:
                    timer += dt;
                    {
                        float b = timer < 0.45f ? Mathf.Sin(timer * 24f) * 0.05f * Mathf.Max(0f, 1f - timer / 0.45f) : 0f;
                        SetPanelY(b);
                    }
                    break;
                case State.Raising:
                    timer += dt;
                    {
                        float v = Mathf.Clamp01(timer / raiseSeconds);
                        SetPanelY(Mathf.Lerp(0f, slide, v * v * (3f - 2f * v)));
                        if (v >= 1f)
                        {
                            state = State.Open;
                            SetPanelY(slide);
                            col.enabled = false;
                            obstacle.enabled = false;
                        }
                    }
                    break;
            }
        }
    }
}
