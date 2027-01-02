using UnityEngine;

namespace Ordia.T4
{
    /// <summary>
    /// 事故エフェクト。Tripo 素材やパーティクルシェーダに依存せず、
    /// 小さな発光片（キューブ）とポイントライトを手続き的に動かす。WebGL でも確実に描画される。
    /// big=true（波及アクシデント用）では数を増やし、光柱・地面リング・強い光源を足して派手にする。
    /// </summary>
    public class IncidentFx : MonoBehaviour
    {
        private enum Motion { Rise, Fall, Orbit, Burst }

        private Transform[] bits;
        private Vector4[] seed;   // x=angle, y=radiusFrac, z=phase, w=speed
        private float[] size;
        private float radius;
        private float height;
        private Motion motion;
        private Light glow;
        private float glowBase;
        private float glowFreq;
        private Color tint;
        private bool big;

        private Transform beam;
        private Material beamMat;
        private float beamAlpha;
        private Transform ringPulseA;
        private Transform ringPulseB;
        private Transform ringEdge;
        private Material ringPulseMatA;
        private Material ringPulseMatB;
        private Material ringEdgeMat;
        private float ringEdgeAlpha;

        public static IncidentFx Create(Transform parent, AccidentKind kind, float radius, float height, Material mat, int count = 0, bool big = false)
        {
            GameObject go = new GameObject("Fx_" + kind);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            var fx = go.AddComponent<IncidentFx>();
            fx.Build(kind, radius, height, mat, count, big);
            return fx;
        }

        private void Build(AccidentKind kind, float radius, float height, Material mat, int count, bool bigMode)
        {
            this.radius = radius;
            this.height = height;
            this.big = bigMode;
            float glowMul = big ? 1.9f : 1f;

            switch (kind)
            {
                case AccidentKind.Fire:
                    motion = Motion.Rise; tint = new Color(1f, 0.50f, 0.12f); glowBase = 2.4f; glowFreq = 9f; break;
                case AccidentKind.Cold:
                    motion = Motion.Fall; tint = new Color(0.35f, 0.90f, 1f); glowBase = 1.0f; glowFreq = 1.4f; break;
                case AccidentKind.NoOxygen:
                    motion = Motion.Orbit; tint = new Color(0.70f, 0.45f, 1f); glowBase = 1.2f; glowFreq = 1.8f; break;
                case AccidentKind.Shutter:
                    motion = Motion.Burst; tint = new Color(1f, 0.78f, 0.25f); glowBase = 1.3f; glowFreq = 11f; break;
                case AccidentKind.SystemLock:
                    motion = Motion.Orbit; tint = new Color(1f, 0.72f, 0.22f); glowBase = 1.5f; glowFreq = 6f; break;
                case AccidentKind.AgentDown:
                    motion = Motion.Burst; tint = new Color(0.85f, 0.92f, 1f); glowBase = 1.4f; glowFreq = 8f; break;
                default:
                    motion = Motion.Rise; tint = new Color(0.6f, 0.9f, 1f); glowBase = 0.9f; glowFreq = 2f; break;
            }

            if (count <= 0) count = big ? 26 : (motion == Motion.Orbit ? 12 : 14);

            Material bitMat = OrdiaT4Fx.Glow(tint, big ? 2.4f : 1.5f);
            bits = new Transform[count];
            seed = new Vector4[count];
            size = new float[count];

            for (int i = 0; i < count; i++)
            {
                GameObject bit = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bit.name = "bit";
                Collider col = bit.GetComponent<Collider>();
                if (col != null) Destroy(col);
                bit.transform.SetParent(transform, false);
                var mr = bit.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sharedMaterial = bitMat != null ? bitMat : mat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
                bits[i] = bit.transform;
                seed[i] = new Vector4(Random.value * Mathf.PI * 2f, 0.35f + Random.value * 0.65f, Random.value, 0.5f + Random.value * 0.9f);
                size[i] = (motion == Motion.Rise ? 0.16f : 0.10f) + Random.value * 0.14f + (big ? 0.08f : 0f);
            }

            if (big)
            {
                // ---- light pillar ----
                GameObject bgo = new GameObject("Beam");
                bgo.transform.SetParent(transform, false);
                bgo.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                var bmf = bgo.AddComponent<MeshFilter>();
                bmf.sharedMesh = OrdiaT4Fx.CylinderShellMesh(Mathf.Max(0.28f, radius * 0.10f), height + 7.5f, 28);
                var bmr = bgo.AddComponent<MeshRenderer>();
                bmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bmr.receiveShadows = false;
                beamMat = OrdiaT4Fx.Instance(OrdiaT4Fx.Haze(tint, 0.55f, 1.5f, true));
                bmr.sharedMaterial = beamMat;
                beam = bgo.transform;

                // ---- expanding pulse rings (2, offset phase) ----
                Mesh ringMesh = OrdiaT4Fx.RingMesh(0.86f, 1f, 48);
                ringPulseMatA = OrdiaT4Fx.Instance(OrdiaT4Fx.Glow(tint, 2.0f));
                ringPulseMatB = OrdiaT4Fx.Instance(OrdiaT4Fx.Glow(tint, 2.0f));
                ringPulseA = MakeRing("PulseRingA", ringMesh, ringPulseMatA, 0.09f);
                ringPulseB = MakeRing("PulseRingB", ringMesh, ringPulseMatB, 0.09f);

                // ---- fixed boundary ring ----
                Mesh edgeMesh = OrdiaT4Fx.RingMesh(Mathf.Max(0.2f, radius - 0.14f), radius, 48);
                ringEdgeMat = OrdiaT4Fx.Instance(OrdiaT4Fx.Glow(tint, 2.2f));
                ringEdge = MakeRing("EdgeRing", edgeMesh, ringEdgeMat, 0.07f);
                ringEdge.localScale = Vector3.one;
            }

            GameObject lgo = new GameObject("Glow");
            lgo.transform.SetParent(transform, false);
            lgo.transform.localPosition = new Vector3(0f, height * 0.45f, 0f);
            glow = lgo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = tint;
            glow.range = big ? Mathf.Max(7f, radius * 2.6f) : Mathf.Max(4.5f, radius * 2.2f);
            glow.intensity = glowBase * glowMul;
            glow.shadows = LightShadows.None;
        }

        private Transform MakeRing(string name, Mesh mesh, Material mat, float y)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.sharedMaterial = mat;
            return go.transform;
        }

        void Update()
        {
            Tick(Time.time);
        }

        /// <summary>t は秒。プレビュー撮影でも同じポーズを再現できるよう時刻を引数にする。</summary>
        public void Tick(float t0)
        {
            if (bits == null) return;
            for (int i = 0; i < bits.Length; i++)
            {
                if (bits[i] == null) continue;
                float ang = seed[i].x;
                float rad = seed[i].y * radius;
                float ph = seed[i].z;
                float spd = seed[i].w;
                float t = Mathf.Repeat(t0 * spd * 0.6f + ph, 1f);
                Vector3 p;
                float s = size[i];
                switch (motion)
                {
                    case Motion.Rise:
                        p = new Vector3(Mathf.Cos(ang + t0 * 0.7f * spd) * rad * (0.35f + 0.65f * t),
                                        t * height,
                                        Mathf.Sin(ang + t0 * 0.7f * spd) * rad * (0.35f + 0.65f * t));
                        s *= Mathf.Sin(Mathf.Clamp(t, 0.02f, 0.98f) * Mathf.PI);
                        break;
                    case Motion.Fall:
                        p = new Vector3(Mathf.Cos(ang) * rad * (0.4f + 0.6f * t),
                                        (1f - t) * height,
                                        Mathf.Sin(ang) * rad * (0.4f + 0.6f * t));
                        s *= 0.65f + 0.35f * Mathf.Sin(t * Mathf.PI);
                        break;
                    case Motion.Orbit:
                        {
                            float a2 = ang + t0 * 1.4f * spd;
                            p = new Vector3(Mathf.Cos(a2) * rad,
                                            height * 0.35f + Mathf.Sin(t0 * 2f + ph * 6f) * height * 0.3f,
                                            Mathf.Sin(a2) * rad);
                            s *= 0.7f + 0.3f * Mathf.Sin(t0 * 3f + ph * 6f);
                        }
                        break;
                    default: // Burst
                        p = new Vector3(Mathf.Cos(ang) * rad * (0.15f + t),
                                        0.15f + Mathf.Sin(t * Mathf.PI) * height * 0.45f,
                                        Mathf.Sin(ang) * rad * (0.15f + t));
                        s *= (1f - t);
                        break;
                }
                bits[i].localPosition = p;
                bits[i].localScale = Vector3.one * Mathf.Max(0.001f, s);
                bits[i].localRotation = Quaternion.Euler(t0 * 90f + ph * 360f, t0 * 60f + ang * 57f, 0f);
            }

            if (glow != null)
            {
                float f = 0.55f + 0.45f * Mathf.Sin(t0 * glowFreq + 0.7f) * Mathf.Sin(t0 * glowFreq * 0.41f + 1.9f);
                glow.intensity = glowBase * (big ? 1.9f : 1f) * Mathf.Max(0.25f, f);
            }

            if (big)
            {
                if (beam != null && beamMat != null)
                {
                    beamAlpha = 0.30f + 0.35f * (0.5f + 0.5f * Mathf.Sin(t0 * 5.5f));
                    Color bc = beamMat.GetColor("_Color");
                    bc.a = beamAlpha;
                    beamMat.SetColor("_Color", bc);
                    beam.localRotation = Quaternion.Euler(0f, t0 * 24f, 0f);
                }
                PulseRing(ringPulseA, ringPulseMatA, t0, 0f);
                PulseRing(ringPulseB, ringPulseMatB, t0, 0.5f);
                if (ringEdge != null && ringEdgeMat != null)
                {
                    ringEdgeAlpha = 0.55f + 0.45f * Mathf.Sin(t0 * 4.2f);
                    Color ec = ringEdgeMat.GetColor("_Color");
                    ec.a = ringEdgeAlpha;
                    ringEdgeMat.SetColor("_Color", ec);
                }
            }
        }

        private void PulseRing(Transform ring, Material mat, float t0, float phase)
        {
            if (ring == null || mat == null) return;
            float u = Mathf.Repeat(t0 * 0.75f + phase, 1f);
            float s = Mathf.Lerp(0.55f, radius * 1.65f, u);
            ring.localScale = new Vector3(s, 1f, s);
            Color c = mat.GetColor("_Color");
            c.a = Mathf.Clamp01(1f - u) * 0.95f;
            mat.SetColor("_Color", c);
        }
    }
}
