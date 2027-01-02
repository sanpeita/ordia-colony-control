using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ordia.T4
{
    public static class OrdiaT4StageBuilder
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        public static Material Mat(string name)
        {
            Material m;
            if (Cache.TryGetValue(name, out m) && m != null) return m;
            m = Resources.Load<Material>("Materials/" + name);
            if (m == null)
            {
                m = Fallback(name);
            }
            Cache[name] = m;
            return m;
        }

        private static Material Fallback(string name)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            Material m = new Material(sh);
            Color c = Color.white;
            switch (name)
            {
                case "Floor": c = new Color(0.10f, 0.13f, 0.17f); break;
                case "Platform": c = new Color(0.17f, 0.21f, 0.28f); break;
                case "Ramp": c = new Color(0.42f, 0.36f, 0.14f); break;
                case "Wall": c = new Color(0.07f, 0.09f, 0.13f); break;
                case "Cover": c = new Color(0.22f, 0.26f, 0.33f); break;
                case "AccentCyan": c = new Color(0.10f, 0.85f, 0.95f); break;
                case "AccentOrange": c = new Color(1.00f, 0.55f, 0.15f); break;
                case "AccentViolet": c = new Color(0.65f, 0.45f, 1.00f); break;
                case "AccentAmber": c = new Color(1.00f, 0.85f, 0.30f); break;
                case "AccentWhite": c = new Color(0.95f, 0.97f, 1.00f); break;
                case "AccentGreen": c = new Color(0.35f, 0.95f, 0.45f); break;
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            m.name = name + "_runtime";
            return m;
        }

        /// <summary>アクセント用マテリアル名からワールド表示（ワイヤーフレーム等）の色を得る。</summary>
        public static Color AccentColor(string matName)
        {
            switch (matName)
            {
                case "AccentCyan": return new Color(0.20f, 0.90f, 1.00f);
                case "AccentOrange": return new Color(1.00f, 0.58f, 0.20f);
                case "AccentViolet": return new Color(0.72f, 0.50f, 1.00f);
                case "AccentAmber": return new Color(1.00f, 0.82f, 0.32f);
                case "AccentGreen": return new Color(0.40f, 0.95f, 0.50f);
                default: return Color.white;
            }
        }

        public static GameObject Cube(Transform parent, string name, Vector3 pos, Vector3 scale, Quaternion rot, string matName)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = rot;
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = Mat(matName);
            return go;
        }

        private static Mesh cylinderMesh;

        /// <summary>CreatePrimitive(Cylinder) は実行時に CapsuleCollider を要求し、ストリップされた WebGL ビルドで
        /// "class 'CapsuleCollider' doesn't exist" を出す。自前メッシュの円柱（半径0.5・高さ2・Y中央0）を使う。</summary>
        public static Mesh CylinderMesh()
        {
            if (cylinderMesh != null) return cylinderMesh;
            const int seg = 24;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = (i / (float)seg) * Mathf.PI * 2f;
                float x = Mathf.Cos(a) * 0.5f;
                float z = Mathf.Sin(a) * 0.5f;
                verts.Add(new Vector3(x, -1f, z));
                verts.Add(new Vector3(x, 1f, z));
            }
            for (int i = 0; i < seg; i++)
            {
                int b = i * 2;
                // side
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b + 2); tris.Add(b + 1); tris.Add(b + 3);
            }
            // caps
            int bottomCenter = verts.Count;
            verts.Add(new Vector3(0f, -1f, 0f));
            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, 1f, 0f));
            for (int i = 0; i < seg; i++)
            {
                int b = i * 2;
                int nb = ((i + 1) % seg) * 2;
                tris.Add(bottomCenter); tris.Add(nb); tris.Add(b);        // bottom (CW from below)
                tris.Add(topCenter); tris.Add(b + 1); tris.Add(nb + 1); // top
            }
            cylinderMesh = new Mesh();
            cylinderMesh.name = "OrdiaCylinder";
            cylinderMesh.SetVertices(verts);
            cylinderMesh.SetTriangles(tris, 0);
            cylinderMesh.RecalculateNormals();
            cylinderMesh.RecalculateBounds();
            return cylinderMesh;
        }

        public static GameObject Cylinder(Transform parent, string name, Vector3 pos, Vector3 scale, string matName)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = CylinderMesh();
            var renderer = go.AddComponent<MeshRenderer>();
            if (renderer != null) renderer.sharedMaterial = Mat(matName);
            return go;
        }

        /// <summary>
        /// Tripo prefab（Resources/Tripo/&lt;key&gt;）があればそれを使い、無ければプリミティブで代用する。
        /// </summary>
        /// <summary>波及ライン用の LineRenderer（見た目は毎フレーム App が更新する）。</summary>
        public static LineRenderer CreateLine(Transform parent, string name, float width)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.widthMultiplier = width;
            lr.positionCount = 16;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.alignment = LineAlignment.View;
            lr.numCapVertices = 3;
            lr.startColor = Color.white;
            lr.endColor = Color.white;
            lr.enabled = false;
            return lr;
        }

        public static GameObject AgentVisual(string key, string accentMat, float targetHeight)
        {
            GameObject prefab = Resources.Load<GameObject>("Tripo/" + key);
            if (prefab != null)
            {
                GameObject inst = Object.Instantiate(prefab);
                inst.name = key + "_tripo";
                return FitHeight(inst, targetHeight);
            }

            GameObject root = new GameObject(key + "_greybox");
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.72f, 0.58f, 0.72f);
            body.transform.localPosition = new Vector3(0f, -0.12f, 0f);
            body.GetComponent<MeshRenderer>().sharedMaterial = Mat(accentMat);

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(head.GetComponent<Collider>());
            head.transform.SetParent(root.transform, false);
            head.transform.localScale = new Vector3(0.42f, 0.22f, 0.42f);
            head.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            head.GetComponent<MeshRenderer>().sharedMaterial = Mat("AccentWhite");

            GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(eye.GetComponent<Collider>());
            eye.transform.SetParent(root.transform, false);
            eye.transform.localScale = new Vector3(0.3f, 0.06f, 0.06f);
            eye.transform.localPosition = new Vector3(0f, 0.54f, 0.22f);
            eye.GetComponent<MeshRenderer>().sharedMaterial = Mat("Wall");

            return root;
        }

        /// <summary>
        /// 環境プロップ（Tripo prefab: Resources/Tripo/&lt;key&gt;）。無ければグレーボックスで代用。
        /// prefab は ルート identity → 子 &lt;key&gt;_mesh（補正回転）の2段構成。
        /// </summary>
        public static GameObject EnvVisual(string key, Vector3 pos, float yaw, float targetHeight)
        {
            GameObject prefab = Resources.Load<GameObject>("Tripo/" + key);
            GameObject root;
            if (prefab != null)
            {
                root = Object.Instantiate(prefab);
                root.name = key + "_tripo";
            }
            else
            {
                root = new GameObject(key + "_greybox");
                GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(box.GetComponent<Collider>());
                box.transform.SetParent(root.transform, false);
                box.transform.localScale = new Vector3(0.9f, 0.5f, 0.9f);
                box.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                box.GetComponent<MeshRenderer>().sharedMaterial = Mat("Cover");
            }
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return FitHeight(root, targetHeight);
        }

        /// <summary>アイテムのTripoプレハブ（Resources/Tripo/&lt;key&gt;）。無ければ null。</summary>
        public static GameObject PickupVisual(string key, float targetHeight)
        {
            GameObject prefab = Resources.Load<GameObject>("Tripo/" + key);
            if (prefab == null) return null;
            GameObject inst = Object.Instantiate(prefab);
            inst.name = key + "_tripo";
            return FitHeight(inst, targetHeight);
        }

        /// <summary>地面置きの演出物（フットプリント基準で拡縮し、底面を pos.y に合わせる）。prefab が無ければ null。</summary>
        public static GameObject GroundPropVisual(string key, Vector3 pos, float yaw, float footprint)
        {
            GameObject prefab = Resources.Load<GameObject>("Tripo/" + key);
            if (prefab == null) return null;
            GameObject inst = Object.Instantiate(prefab);
            inst.name = key + "_tripo";
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var renderers = inst.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return inst;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            float flat = Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z));
            inst.transform.localScale *= footprint / flat;
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            inst.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
            return inst;
        }

        /// <summary>プロップに当たり判定（BoxCollider）を付ける。見た目の bounds を visual のローカルに落とし、XZ を少し絞る。</summary>
        public static BoxCollider AddFitCollider(GameObject visual, float shrinkXZ = 0.88f, float heightScale = 1f)
        {
            if (visual == null) return null;
            var renderers = visual.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return null;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            Transform t = visual.transform;
            Vector3 min = Vector3.one * float.MaxValue;
            Vector3 max = Vector3.one * float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = b.center + new Vector3(
                    (i & 1) == 0 ? -b.extents.x : b.extents.x,
                    (i & 2) == 0 ? -b.extents.y : b.extents.y,
                    (i & 4) == 0 ? -b.extents.z : b.extents.z);
                Vector3 l = t.InverseTransformPoint(c);
                min = Vector3.Min(min, l);
                max = Vector3.Max(max, l);
            }
            Vector3 center = (min + max) * 0.5f;
            Vector3 size = max - min;
            size.x *= shrinkXZ;
            size.z *= shrinkXZ;
            size.y *= heightScale;
            if (size.x < 0.05f || size.y < 0.05f || size.z < 0.05f) return null;
            GameObject colGo = new GameObject("Collider");
            colGo.transform.SetParent(t, false);
            colGo.transform.localPosition = Vector3.zero;
            colGo.transform.localRotation = Quaternion.identity;
            colGo.transform.localScale = Vector3.one;
            var bc = colGo.AddComponent<BoxCollider>();
            bc.center = center;
            bc.size = size;
            return bc;
        }

        public static GameObject FitHeight(GameObject inst, float targetHeight)
        {
            var renderers = inst.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return inst;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            float h = Mathf.Max(0.01f, b.size.y);
            float s = targetHeight / h;
            inst.transform.localScale *= s;
            // scale is applied around the instance origin; re-measure and centre horizontally.
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            Vector3 centerOffset = new Vector3(b.center.x - inst.transform.position.x, 0f, b.center.z - inst.transform.position.z);
            inst.transform.position -= centerOffset;
            return inst;
        }
    }
}
