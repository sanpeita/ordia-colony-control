using UnityEngine;

namespace Ordia.T4
{
    /// <summary>
    /// 事故エフェクト。Tripo 素材やパーティクルシェーダに依存せず、
    /// 小さな発光片（キューブ）とポイントライトを手続き的に動かす。WebGL でも確実に描画される。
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

        public static IncidentFx Create(Transform parent, AccidentKind kind, float radius, float height, Material mat, int count = 0)
        {
            GameObject go = new GameObject("Fx_" + kind);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            var fx = go.AddComponent<IncidentFx>();
            fx.Build(kind, radius, height, mat, count);
            return fx;
        }

        private void Build(AccidentKind kind, float radius, float height, Material mat, int count)
        {
            this.radius = radius;
            this.height = height;

            switch (kind)
            {
                case AccidentKind.Fire:
                    motion = Motion.Rise; tint = new Color(1f, 0.55f, 0.15f); glowBase = 2.4f; glowFreq = 9f; break;
                case AccidentKind.Cold:
                    motion = Motion.Fall; tint = new Color(0.35f, 0.9f, 1f); glowBase = 1.0f; glowFreq = 1.4f; break;
                case AccidentKind.NoOxygen:
                    motion = Motion.Orbit; tint = new Color(0.7f, 0.45f, 1f); glowBase = 1.2f; glowFreq = 1.8f; break;
                case AccidentKind.Shutter:
                    motion = Motion.Burst; tint = new Color(1f, 0.8f, 0.3f); glowBase = 1.3f; glowFreq = 11f; break;
                case AccidentKind.SystemLock:
                    motion = Motion.Orbit; tint = new Color(1f, 0.75f, 0.25f); glowBase = 1.5f; glowFreq = 6f; break;
                case AccidentKind.AgentDown:
                    motion = Motion.Burst; tint = new Color(0.9f, 0.95f, 1f); glowBase = 1.4f; glowFreq = 8f; break;
                default:
                    motion = Motion.Rise; tint = new Color(0.6f, 0.9f, 1f); glowBase = 0.9f; glowFreq = 2f; break;
            }

            if (count <= 0) count = motion == Motion.Orbit ? 12 : 14;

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
                if (mr != null && mat != null) mr.sharedMaterial = mat;
                bits[i] = bit.transform;
                seed[i] = new Vector4(Random.value * Mathf.PI * 2f, 0.35f + Random.value * 0.65f, Random.value, 0.5f + Random.value * 0.9f);
                size[i] = (motion == Motion.Rise ? 0.16f : 0.10f) + Random.value * 0.14f;
            }

            GameObject lgo = new GameObject("Glow");
            lgo.transform.SetParent(transform, false);
            lgo.transform.localPosition = new Vector3(0f, height * 0.45f, 0f);
            glow = lgo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = tint;
            glow.range = Mathf.Max(4.5f, radius * 2.2f);
            glow.intensity = glowBase;
            glow.shadows = LightShadows.None;
        }

        void Update()
        {
            if (bits == null) return;
            float t0 = Time.time;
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
                glow.intensity = glowBase * f;
            }
        }
    }
}
