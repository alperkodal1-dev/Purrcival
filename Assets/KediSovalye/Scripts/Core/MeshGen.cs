using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>Koddan stilize mesh üretimi (koni, kılıç ağzı, çatı, halka, pelerin...).</summary>
    public static class MeshGen
    {
        class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<int> t = new List<int>();
            public readonly List<Color> c = new List<Color>();
            public readonly List<Vector2> uv = new List<Vector2>();

            // Düz gölgeli üçgen; yönü "içerideki" referans noktasına göre otomatik düzeltilir.
            public void TriIn(Vector3 a, Vector3 b, Vector3 d, Vector3 inside)
            {
                var n = Vector3.Cross(b - a, d - a);
                if (Vector3.Dot(n, (a + b + d) / 3f - inside) < 0) { var tmp = b; b = d; d = tmp; }
                Add(a, b, d);
            }

            public void TriDir(Vector3 a, Vector3 b, Vector3 d, Vector3 outward, Color col = default, bool useCol = false)
            {
                var n = Vector3.Cross(b - a, d - a);
                if (Vector3.Dot(n, outward) < 0) { var tmp = b; b = d; d = tmp; }
                Add(a, b, d);
                if (useCol) { c.Add(col); c.Add(col); c.Add(col); }
            }

            void Add(Vector3 a, Vector3 b, Vector3 d)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(d);
                uv.Add(new Vector2(a.x, a.y)); uv.Add(new Vector2(b.x, b.y)); uv.Add(new Vector2(d.x, d.y));
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
            }

            public Mesh Build(string name, bool recalcNormals = true)
            {
                var m = new Mesh { name = name };
                m.SetVertices(v);
                m.SetTriangles(t, 0);
                m.SetUVs(0, uv);
                if (c.Count == v.Count) m.SetColors(c);
                if (recalcNormals) m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }

        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = make();
            cache[key] = m;
            return m;
        }

        /// <summary>Taban y=0, tepe y=h olan koni (düz gölgeli).</summary>
        public static Mesh Cone(int segs = 8, float r = 0.5f, float h = 1f) => Cached($"cone{segs}{r}{h}", () =>
        {
            var b = new Builder();
            var apex = new Vector3(0, h, 0);
            var inside = new Vector3(0, h * 0.3f, 0);
            for (int i = 0; i < segs; i++)
            {
                float a0 = i * Mathf.PI * 2 / segs, a1 = (i + 1) * Mathf.PI * 2 / segs;
                var p0 = new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r);
                var p1 = new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r);
                b.TriIn(p0, p1, apex, inside);
                b.TriIn(p0, p1, Vector3.zero, inside + Vector3.up * 0.01f);
            }
            return b.Build("Cone");
        });

        /// <summary>Elmas kesitli kılıç ağzı. y=0 kabza tarafı, y=len uç.</summary>
        public static Mesh Blade(float len = 1f, float w = 0.08f, float th = 0.022f) => Cached($"blade{len}{w}{th}", () =>
        {
            var b = new Builder();
            float yMid = len * 0.86f;
            Vector3[] r0 = { new Vector3(w / 2, 0, 0), new Vector3(0, 0, th / 2), new Vector3(-w / 2, 0, 0), new Vector3(0, 0, -th / 2) };
            Vector3[] r1 = new Vector3[4];
            for (int i = 0; i < 4; i++) r1[i] = new Vector3(r0[i].x * 0.82f, yMid, r0[i].z * 0.9f);
            var tip = new Vector3(0, len, 0);
            var inside = new Vector3(0, len * 0.45f, 0);
            for (int i = 0; i < 4; i++)
            {
                int j = (i + 1) % 4;
                b.TriIn(r0[i], r0[j], r1[j], new Vector3(0, r0[i].y * 0.5f + r1[j].y * 0.5f, 0));
                b.TriIn(r0[i], r1[j], r1[i], new Vector3(0, r0[i].y * 0.5f + r1[j].y * 0.5f, 0));
                b.TriIn(r1[i], r1[j], tip, new Vector3(0, yMid, 0));
            }
            b.TriIn(r0[0], r0[1], r0[2], inside);
            b.TriIn(r0[0], r0[2], r0[3], inside);
            return b.Build("Blade");
        });

        /// <summary>Üçgen çatı prizması: x genişlik, z derinlik, y yükseklik. Taban merkezde.</summary>
        public static Mesh Prism(float w = 1f, float d = 1f, float h = 0.6f) => Cached($"prism{w}{d}{h}", () =>
        {
            var b = new Builder();
            float x = w / 2, z = d / 2;
            var inside = new Vector3(0, h * 0.3f, 0);
            Vector3 a = new Vector3(-x, 0, -z), bb = new Vector3(x, 0, -z), c = new Vector3(x, 0, z), dd = new Vector3(-x, 0, z);
            Vector3 r0 = new Vector3(-x, h, 0), r1 = new Vector3(x, h, 0);
            b.TriIn(a, bb, r1, inside); b.TriIn(a, r1, r0, inside);
            b.TriIn(dd, c, r1, inside); b.TriIn(dd, r1, r0, inside);
            b.TriIn(a, dd, r0, inside); b.TriIn(bb, c, r1, inside);
            b.TriIn(a, bb, c, inside); b.TriIn(a, c, dd, inside);
            return b.Build("Prism");
        });

        /// <summary>Simit (taç, yaka, halka). XZ düzleminde yatar.</summary>
        public static Mesh Torus(float R = 0.5f, float r = 0.1f, int segU = 24, int segV = 10) => Cached($"torus{R}{r}{segU}{segV}", () =>
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= segU; i++)
            {
                float u = i * Mathf.PI * 2 / segU;
                var center = new Vector3(Mathf.Cos(u) * R, 0, Mathf.Sin(u) * R);
                for (int j = 0; j <= segV; j++)
                {
                    float vv = j * Mathf.PI * 2 / segV;
                    var dir = new Vector3(Mathf.Cos(u) * Mathf.Cos(vv), Mathf.Sin(vv), Mathf.Sin(u) * Mathf.Cos(vv));
                    verts.Add(center + dir * r);
                    norms.Add(dir);
                }
            }
            int row = segV + 1;
            for (int i = 0; i < segU; i++)
                for (int j = 0; j < segV; j++)
                {
                    int a = i * row + j, b = (i + 1) * row + j, c = (i + 1) * row + j + 1, d = i * row + j + 1;
                    AddQuadOutward(verts, norms, tris, a, b, c, d);
                }
            var m = new Mesh { name = "Torus" };
            m.SetVertices(verts); m.SetNormals(norms); m.SetTriangles(tris, 0); m.RecalculateBounds();
            return m;
        });

        static void AddQuadOutward(List<Vector3> v, List<Vector3> n, List<int> t, int a, int b, int c, int d)
        {
            var nn = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            var avgN = n[a] + n[b] + n[c];
            if (Vector3.Dot(nn, avgN) >= 0) { t.Add(a); t.Add(b); t.Add(c); t.Add(a); t.Add(c); t.Add(d); }
            else { t.Add(a); t.Add(c); t.Add(b); t.Add(a); t.Add(d); t.Add(c); }
        }

        /// <summary>Yerde yatan, iki yüzlü, renk geçişli yay (kılıç izi). Açı derece.</summary>
        public static Mesh Arc(float r1, float r2, float a0, float a1, int segs = 24) => Cached($"arc{r1}{r2}{a0}{a1}{segs}", () =>
        {
            var b = new Builder();
            for (int i = 0; i < segs; i++)
            {
                float t0 = (float)i / segs, t1 = (float)(i + 1) / segs;
                float x0 = Mathf.Lerp(a0, a1, t0) * Mathf.Deg2Rad, x1 = Mathf.Lerp(a0, a1, t1) * Mathf.Deg2Rad;
                // Açılar: 0 = ileri (+z)
                var i0 = new Vector3(Mathf.Sin(x0) * r1, 0, Mathf.Cos(x0) * r1);
                var o0 = new Vector3(Mathf.Sin(x0) * r2, 0, Mathf.Cos(x0) * r2);
                var i1 = new Vector3(Mathf.Sin(x1) * r1, 0, Mathf.Cos(x1) * r1);
                var o1 = new Vector3(Mathf.Sin(x1) * r2, 0, Mathf.Cos(x1) * r2);
                var c0 = new Color(1, 1, 1, t0 * t0);
                var c1 = new Color(1, 1, 1, t1 * t1);
                foreach (var up in new[] { Vector3.up, Vector3.down })
                {
                    AddColTri(b, i0, o0, o1, up, new[] { c0 * 0.3f, c0, c1 });
                    AddColTri(b, i0, o1, i1, up, new[] { c0 * 0.3f, c1, c1 * 0.3f });
                }
            }
            return b.Build("Arc");
        });

        static void AddColTri(Builder b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 outward, Color[] cols)
        {
            var n = Vector3.Cross(p1 - p0, p2 - p0);
            if (Vector3.Dot(n, outward) < 0)
            {
                var tp = p1; p1 = p2; p2 = tp;
                var tc = cols[1]; cols = new[] { cols[0], cols[2], tc };
            }
            int i = b.v.Count;
            b.v.Add(p0); b.v.Add(p1); b.v.Add(p2);
            b.uv.Add(Vector2.zero); b.uv.Add(Vector2.zero); b.uv.Add(Vector2.zero);
            b.c.Add(cols[0]); b.c.Add(cols[1]); b.c.Add(cols[2]);
            b.t.Add(i); b.t.Add(i + 1); b.t.Add(i + 2);
        }

        /// <summary>Yerde yatan halka (uyarı dairesi, şok dalgası). İç kısım saydam.</summary>
        public static Mesh Ring(float r1, float r2, int segs = 48, bool filledCenter = false) => Cached($"ring{r1}{r2}{segs}{filledCenter}", () =>
        {
            var b = new Builder();
            for (int i = 0; i < segs; i++)
            {
                float x0 = i * Mathf.PI * 2 / segs, x1 = (i + 1) * Mathf.PI * 2 / segs;
                var i0 = new Vector3(Mathf.Cos(x0) * r1, 0, Mathf.Sin(x0) * r1);
                var o0 = new Vector3(Mathf.Cos(x0) * r2, 0, Mathf.Sin(x0) * r2);
                var i1 = new Vector3(Mathf.Cos(x1) * r1, 0, Mathf.Sin(x1) * r1);
                var o1 = new Vector3(Mathf.Cos(x1) * r2, 0, Mathf.Sin(x1) * r2);
                Color ci = new Color(1, 1, 1, 0.25f), co = Color.white;
                AddColTri(b, i0, o0, o1, Vector3.up, new[] { ci, co, co });
                AddColTri(b, i0, o1, i1, Vector3.up, new[] { ci, co, ci });
                if (filledCenter)
                {
                    var cc = new Color(1, 1, 1, 0.08f);
                    AddColTri(b, Vector3.zero, i0, i1, Vector3.up, new[] { cc, ci, ci });
                }
            }
            return b.Build("Ring");
        });

        /// <summary>Pelerin için ızgara (iki yüzlü). Üst kenar y=0, aşağı doğru uzar.</summary>
        public static Mesh ClothGrid(int cols, int rows, float wTop, float wBottom, float len, out Vector3[] basePositions)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<Vector2>();
            for (int side = 0; side < 2; side++)
            {
                for (int y = 0; y <= rows; y++)
                {
                    float fy = (float)y / rows;
                    float w = Mathf.Lerp(wTop, wBottom, fy);
                    for (int x = 0; x <= cols; x++)
                    {
                        float fx = (float)x / cols - 0.5f;
                        // Hafif kavisli (sırtı sarar)
                        float curve = -Mathf.Cos(fx * Mathf.PI) * 0.06f * (1f - fy * 0.5f);
                        verts.Add(new Vector3(fx * w, -fy * len, curve));
                        uvs.Add(new Vector2(fx + 0.5f, 1f - fy));
                    }
                }
            }
            int rowLen = cols + 1, sideOff = (rows + 1) * rowLen;
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                {
                    int a = y * rowLen + x, b = a + 1, c = a + rowLen + 1, d = a + rowLen;
                    // Arka yüz (-z yönüne bakar)
                    tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(a); tris.Add(d); tris.Add(c);
                    // Ön yüz
                    a += sideOff; b += sideOff; c += sideOff; d += sideOff;
                    tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(a); tris.Add(c); tris.Add(d);
                }
            var m = new Mesh { name = "Cloth" };
            m.MarkDynamic();
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            basePositions = verts.ToArray();
            return m;
        }

        /// <summary>Yer düzlemi (UV: 0..1, dünya boyutu size).</summary>
        public static Mesh Ground(float sizeX, float sizeZ, int seg = 40)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            for (int z = 0; z <= seg; z++)
                for (int x = 0; x <= seg; x++)
                {
                    float fx = (float)x / seg, fz = (float)z / seg;
                    verts.Add(new Vector3((fx - 0.5f) * sizeX, 0, (fz - 0.5f) * sizeZ));
                    uvs.Add(new Vector2(fx, fz));
                }
            int row = seg + 1;
            for (int z = 0; z < seg; z++)
                for (int x = 0; x < seg; x++)
                {
                    int a = z * row + x, b = a + 1, c = a + row + 1, d = a + row;
                    tris.Add(a); tris.Add(d); tris.Add(c); tris.Add(a); tris.Add(c); tris.Add(b);
                }
            var m = new Mesh { name = "Ground" };
            if (verts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetTriangles(tris, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
