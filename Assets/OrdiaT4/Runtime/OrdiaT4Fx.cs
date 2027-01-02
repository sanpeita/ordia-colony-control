using System.Collections.Generic;
using UnityEngine;

namespace Ordia.T4
{
    /// <summary>
    /// 発光・ハス用の手続きマテリアル / メッシュ（リング・円筒シェル・ワイヤーメッシュ）をまとめる。
    /// シェーダは Resources/Shaders/OrdiaFx.shader（URP・WebGL 対応、ライティング非依存）。
    /// </summary>
    public static class OrdiaT4Fx
    {
        private static Shader fxShader;
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static Shader FxShader
        {
            get
            {
                if (fxShader == null) fxShader = Shader.Find("Ordia/Fx");
                return fxShader;
            }
        }

        private static string Key(Color c)
        {
            return Mathf.RoundToInt(c.r * 255f) + "_" + Mathf.RoundToInt(c.g * 255f) + "_"
                + Mathf.RoundToInt(c.b * 255f) + "_" + c.a.ToString("F2");
        }

        private static Material Build(Color c, float intensity, float srcBlend, float dstBlend, float zTest, float vertexAlpha)
        {
            Shader sh = FxShader;
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            Material m = new Material(sh);
            m.name = "OrdiaFx_runtime";
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Intensity")) m.SetFloat("_Intensity", intensity);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", srcBlend);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", dstBlend);
            if (m.HasProperty("_ZTest")) m.SetFloat("_ZTest", zTest);
            if (m.HasProperty("_VertexAlpha")) m.SetFloat("_VertexAlpha", vertexAlpha);
            m.renderQueue = 3100;
            return m;
        }

        private static Material Get(string key, Color c, float intensity, float srcBlend, float dstBlend, float zTest, float vertexAlpha)
        {
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null) return m;
            m = Build(c, intensity, srcBlend, dstBlend, zTest, vertexAlpha);
            Cache[key] = m;
            return m;
        }

        /// <summary>加算発光（ビーム・リング・パーティクル用）。throughWalls=true で壁越しに描画。</summary>
        public static Material Glow(Color c, float intensity, bool throughWalls = false)
        {
            return Get("glow|" + Key(c) + "|" + intensity.ToString("F2") + "|" + (throughWalls ? "x" : "n"),
                c, intensity, 5f, 1f, throughWalls ? 8f : 4f, 0f);
        }

        /// <summary>半透明ハス（無酸素域のシェルなど）。頂点カラーのアルファを乗算する。</summary>
        public static Material Haze(Color c, float alpha, float intensity = 1f, bool vertexAlpha = true)
        {
            Color cc = new Color(c.r, c.g, c.b, alpha);
            return Get("haze|" + Key(cc) + "|" + intensity.ToString("F2") + "|" + (vertexAlpha ? "v" : "f"),
                cc, intensity, 5f, 10f, 4f, vertexAlpha ? 1f : 0f);
        }

        /// <summary>アニメーション用に共有マテリアルからインスタンスを作る（色・アルファを毎フレーム動かす用）。</summary>
        public static Material Instance(Material src)
        {
            if (src == null) return null;
            Material m = new Material(src);
            m.renderQueue = src.renderQueue;
            return m;
        }

        /// <summary>XZ 平面のリング（内径 inner / 外径 outer、y=0）。</summary>
        public static Mesh RingMesh(float inner, float outer, int segments = 48)
        {
            segments = Mathf.Max(3, segments);
            Vector3[] verts = new Vector3[segments * 2];
            int[] tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                float cs = Mathf.Cos(a);
                float sn = Mathf.Sin(a);
                verts[i * 2] = new Vector3(cs * inner, 0f, sn * inner);
                verts[i * 2 + 1] = new Vector3(cs * outer, 0f, sn * outer);
            }
            int t = 0;
            for (int i = 0; i < segments; i++)
            {
                int a0 = i * 2;
                int a1 = i * 2 + 1;
                int b0 = ((i + 1) % segments) * 2;
                int b1 = ((i + 1) % segments) * 2 + 1;
                tris[t++] = a0; tris[t++] = b0; tris[t++] = a1;
                tris[t++] = a1; tris[t++] = b0; tris[t++] = b1;
            }
            Mesh m = new Mesh();
            m.name = "OrdiaRing";
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateBounds();
            return m;
        }

        /// <summary>両端のない円筒シェル。頂点カラーは下端 alpha=1 → 上端 alpha=0 のグラデーション。</summary>
        public static Mesh CylinderShellMesh(float radius, float height, int segments = 40)
        {
            segments = Mathf.Max(3, segments);
            Vector3[] verts = new Vector3[segments * 2];
            Color[] cols = new Color[segments * 2];
            int[] tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                float cs = Mathf.Cos(a);
                float sn = Mathf.Sin(a);
                verts[i * 2] = new Vector3(cs * radius, 0f, sn * radius);
                verts[i * 2 + 1] = new Vector3(cs * radius, height, sn * radius);
                cols[i * 2] = new Color(1f, 1f, 1f, 1f);
                cols[i * 2 + 1] = new Color(1f, 1f, 1f, 0.05f);
            }
            int t = 0;
            for (int i = 0; i < segments; i++)
            {
                int a0 = i * 2;
                int a1 = i * 2 + 1;
                int b0 = ((i + 1) % segments) * 2;
                int b1 = ((i + 1) % segments) * 2 + 1;
                tris[t++] = a0; tris[t++] = a1; tris[t++] = b0;
                tris[t++] = b0; tris[t++] = a1; tris[t++] = b1;
            }
            Mesh m = new Mesh();
            m.name = "OrdiaShell";
            m.vertices = verts;
            m.colors = cols;
            m.triangles = tris;
            m.RecalculateBounds();
            return m;
        }

        /// <summary>メッシュの全三角形から重複辺を除いた LINE トポロジのワイヤーメッシュを作る。</summary>
        public static Mesh BuildWireMesh(Mesh src, int maxTriangles = 30000)
        {
            if (src == null) return null;
            int[] tris;
            try
            {
                // 非 Readable のメッシュ（FBX 既定）はプレイヤービルドで例外になる → 呼び出し元で無視できるよう null を返す
                if (!src.isReadable) return null;
                tris = src.triangles;
            }
            catch (System.Exception)
            {
                return null;
            }
            if (tris.Length == 0 || tris.Length / 3 > maxTriangles) return null;
            Vector3[] verts = src.vertices;
            HashSet<long> seen = new HashSet<long>();
            List<Vector3> outVerts = new List<Vector3>(tris.Length * 2);
            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                int a = tris[i];
                int b = tris[i + 1];
                int c = tris[i + 2];
                AddEdge(seen, outVerts, verts, a, b);
                AddEdge(seen, outVerts, verts, b, c);
                AddEdge(seen, outVerts, verts, c, a);
            }
            if (outVerts.Count == 0) return null;
            int[] idx = new int[outVerts.Count];
            for (int i = 0; i < idx.Length; i++) idx[i] = i;
            Mesh m = new Mesh();
            m.name = src.name + "_wire";
            if (outVerts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(outVerts);
            m.SetIndices(idx, MeshTopology.Lines, 0);
            m.RecalculateBounds();
            return m;
        }

        private static void AddEdge(HashSet<long> seen, List<Vector3> outVerts, Vector3[] verts, int a, int b)
        {
            if (a == b) return;
            int lo = Mathf.Min(a, b);
            int hi = Mathf.Max(a, b);
            long key = ((long)lo << 32) | (uint)hi;
            if (!seen.Add(key)) return;
            outVerts.Add(verts[lo]);
            outVerts.Add(verts[hi]);
        }
    }
}
