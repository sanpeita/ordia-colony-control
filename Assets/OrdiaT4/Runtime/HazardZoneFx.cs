using UnityEngine;

namespace Ordia.T4
{
    /// <summary>
    /// 無酸素域のような「危険区域そのもの」を見せるエフェクト。
    /// 半透明の円筒ハス + 床面の靄 + 脈動する境界リング + 上昇する浮遊片 + 紫の点光源。
    /// 区域の外から見ても「ここは入れない」と読めることを優先している。
    /// </summary>
    public class HazardZoneFx : MonoBehaviour
    {
        private float radius;
        private float height;
        private Color tint;
        private Material shellMat;
        private Material floorMat;
        private Material pulseMat;
        private Material edgeMat;
        private Transform pulseRing;
        private Transform edgeRing;
        private Light glow;

        private Transform[] motes;
        private Vector4[] moteSeed; // x=angle, y=radiusFrac, z=phase, w=speed
        private float[] moteSize;

        public static HazardZoneFx Create(Transform parent, float radius, float height, Color tint, int moteCount = 18)
        {
            GameObject go = new GameObject("HazardZoneFx");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            var fx = go.AddComponent<HazardZoneFx>();
            fx.Build(radius, height, tint, moteCount);
            return fx;
        }

        private void Build(float r, float h, Color c, int moteCount)
        {
            radius = r;
            height = h;
            tint = c;

            // ---- translucent shell ----
            GameObject shell = new GameObject("Shell");
            shell.transform.SetParent(transform, false);
            shell.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            shell.AddComponent<MeshFilter>().sharedMesh = OrdiaT4Fx.CylinderShellMesh(radius, height, 56);
            var shellMr = shell.AddComponent<MeshRenderer>();
            shellMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shellMr.receiveShadows = false;
            shellMat = OrdiaT4Fx.Instance(OrdiaT4Fx.Haze(tint, 0.20f, 1.15f, true));
            shellMr.sharedMaterial = shellMat;

            // ---- floor haze ----
            GameObject floor = new GameObject("FloorHaze");
            floor.transform.SetParent(transform, false);
            floor.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            floor.AddComponent<MeshFilter>().sharedMesh = OrdiaT4Fx.RingMesh(0.02f, radius, 56);
            var floorMr = floor.AddComponent<MeshRenderer>();
            floorMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            floorMr.receiveShadows = false;
            floorMat = OrdiaT4Fx.Instance(OrdiaT4Fx.Haze(tint, 0.30f, 1.1f, false));
            floorMr.sharedMaterial = floorMat;

            // ---- fixed boundary ring ----
            GameObject edge = new GameObject("EdgeRing");
            edge.transform.SetParent(transform, false);
            edge.transform.localPosition = new Vector3(0f, 0.075f, 0f);
            edge.AddComponent<MeshFilter>().sharedMesh = OrdiaT4Fx.RingMesh(Mathf.Max(0.2f, radius - 0.16f), radius + 0.04f, 56);
            var edgeMr = edge.AddComponent<MeshRenderer>();
            edgeMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            edgeMr.receiveShadows = false;
            edgeMat = OrdiaT4Fx.Instance(OrdiaT4Fx.Glow(tint, 2.4f));
            edgeMr.sharedMaterial = edgeMat;
            edgeRing = edge.transform;

            // ---- expanding pulse ring ----
            GameObject pulse = new GameObject("PulseRing");
            pulse.transform.SetParent(transform, false);
            pulse.transform.localPosition = new Vector3(0f, 0.085f, 0f);
            pulse.AddComponent<MeshFilter>().sharedMesh = OrdiaT4Fx.RingMesh(0.9f, 1f, 48);
            var pulseMr = pulse.AddComponent<MeshRenderer>();
            pulseMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pulseMr.receiveShadows = false;
            pulseMat = OrdiaT4Fx.Instance(OrdiaT4Fx.Glow(tint, 2.0f));
            pulseMr.sharedMaterial = pulseMat;
            pulseRing = pulse.transform;

            // ---- floating motes (heavy gas look) ----
            moteCount = Mathf.Clamp(moteCount, 4, 40);
            motes = new Transform[moteCount];
            moteSeed = new Vector4[moteCount];
            moteSize = new float[moteCount];
            Material moteMat = OrdiaT4Fx.Glow(tint, 2.2f);
            for (int i = 0; i < moteCount; i++)
            {
                GameObject m = GameObject.CreatePrimitive(PrimitiveType.Cube);
                m.name = "mote";
                Collider col = m.GetComponent<Collider>();
                if (col != null) Destroy(col);
                m.transform.SetParent(transform, false);
                var mr = m.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sharedMaterial = moteMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
                motes[i] = m.transform;
                moteSeed[i] = new Vector4(Random.value * Mathf.PI * 2f, 0.25f + Random.value * 0.7f, Random.value, 0.10f + Random.value * 0.14f);
                moteSize[i] = 0.09f + Random.value * 0.12f;
            }

            GameObject lgo = new GameObject("Glow");
            lgo.transform.SetParent(transform, false);
            lgo.transform.localPosition = new Vector3(0f, Mathf.Min(1.1f, height * 0.55f), 0f);
            glow = lgo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = tint;
            glow.range = Mathf.Max(6f, radius * 2.4f);
            glow.intensity = 1.6f;
            glow.shadows = LightShadows.None;
        }

        void Update()
        {
            Tick(Time.time);
        }

        public void Tick(float t)
        {
            if (shellMat != null)
            {
                Color sc = shellMat.GetColor("_Color");
                sc.a = 0.15f + 0.09f * (0.5f + 0.5f * Mathf.Sin(t * 1.9f));
                shellMat.SetColor("_Color", sc);
            }
            if (floorMat != null)
            {
                Color fc = floorMat.GetColor("_Color");
                fc.a = 0.16f + 0.10f * (0.5f + 0.5f * Mathf.Sin(t * 2.6f + 1.1f));
                floorMat.SetColor("_Color", fc);
            }
            if (edgeMat != null)
            {
                Color ec = edgeMat.GetColor("_Color");
                ec.a = 0.55f + 0.45f * Mathf.Sin(t * 4.0f);
                edgeMat.SetColor("_Color", ec);
            }
            if (pulseRing != null && pulseMat != null)
            {
                float u = Mathf.Repeat(t * 0.55f, 1f);
                float s = Mathf.Lerp(0.35f, radius * 1.05f, u);
                pulseRing.localScale = new Vector3(s, 1f, s);
                Color pc = pulseMat.GetColor("_Color");
                pc.a = Mathf.Clamp01(1f - u) * 0.9f;
                pulseMat.SetColor("_Color", pc);
            }
            if (glow != null)
            {
                glow.intensity = 1.3f + 0.7f * (0.5f + 0.5f * Mathf.Sin(t * 2.4f));
            }
            if (motes != null)
            {
                for (int i = 0; i < motes.Length; i++)
                {
                    if (motes[i] == null) continue;
                    float ang = moteSeed[i].x;
                    float rad = moteSeed[i].y * radius * 0.94f;
                    float ph = moteSeed[i].z;
                    float spd = moteSeed[i].w;
                    float t2 = Mathf.Repeat(t * spd + ph, 1f);
                    float a2 = ang + t * 0.22f * (0.5f + spd * 3f);
                    Vector3 p = new Vector3(Mathf.Cos(a2) * rad, 0.12f + t2 * (height - 0.3f), Mathf.Sin(a2) * rad);
                    motes[i].localPosition = p;
                    float s = moteSize[i] * (0.6f + 0.4f * Mathf.Sin(t2 * Mathf.PI));
                    motes[i].localScale = Vector3.one * Mathf.Max(0.001f, s);
                    motes[i].localRotation = Quaternion.Euler(t * 40f + ph * 360f, t * 30f + ang * 57f, 0f);
                }
            }
        }
    }
}
