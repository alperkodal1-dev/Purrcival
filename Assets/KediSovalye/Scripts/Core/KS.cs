using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>Genel yardımcılar: ilkel meshler, parça oluşturma, matematik.</summary>
    public static class KS
    {
        public const int LayerHeroXRay = 29;   // kahraman/dostlar: engel arkasında siluet (URP HeroXRay)
        public const int LayerPortrait = 30;
        public const int LayerMinimap = 31;

        static Mesh _sphere, _cube, _cyl, _capsule, _quad;

        static Mesh Prim(PrimitiveType t)
        {
            var go = GameObject.CreatePrimitive(t);
            var m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return m;
        }

        public static Mesh Sphere => _sphere != null ? _sphere : (_sphere = Prim(PrimitiveType.Sphere));
        public static Mesh Cube => _cube != null ? _cube : (_cube = Prim(PrimitiveType.Cube));
        public static Mesh Cylinder => _cyl != null ? _cyl : (_cyl = Prim(PrimitiveType.Cylinder));
        public static Mesh Capsule => _capsule != null ? _capsule : (_capsule = Prim(PrimitiveType.Capsule));
        public static Mesh Quad => _quad != null ? _quad : (_quad = Prim(PrimitiveType.Quad));

        public static Transform Node(string name, Transform parent, Vector3 pos, Vector3 euler = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localEulerAngles = euler;
            return t;
        }

        public static GameObject Part(Transform parent, Mesh mesh, Material mat, Vector3 pos, Vector3 scale,
            Vector3 euler = default, bool shadows = true, string name = "part")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
            go.layer = parent != null ? parent.gameObject.layer : 0;
            return go;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) SetLayerRecursive(c.gameObject, layer);
        }

        public static Vector3 Flat(this Vector3 v) => new Vector3(v.x, 0f, v.z);

        public static float FlatDist(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var c);
            return c;
        }

        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        public static float EaseInOut(float t) => t * t * (3f - 2f * t);

        public static float Smooth01(float a, float b, float t) => Mathf.Clamp01((t - a) / Mathf.Max(0.0001f, b - a));

        /// <summary>Sabit tohumlu basit rastgele üreteç: bölümler her seferinde aynı görünür.</summary>
        public class Rng
        {
            uint s;
            public Rng(int seed) { s = (uint)(seed * 747796405 + 2891336453); if (s == 0) s = 1; }
            public float Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s & 0xFFFFFF) / (float)0x1000000; }
            public float Range(float a, float b) => a + (b - a) * Next();
            public int Range(int a, int b) => a + (int)(Next() * (b - a)) % Mathf.Max(1, b - a);
        }

        public static T Pick<T>(IList<T> list, Rng r) => list[Mathf.Min(list.Count - 1, (int)(r.Next() * list.Count))];
    }
}
