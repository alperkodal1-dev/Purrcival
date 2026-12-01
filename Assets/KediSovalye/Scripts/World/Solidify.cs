using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Sahnedeki katı objeler (ev, kaya, fıçı, sandık, heykel, sütun, ağaç gövdesi...) için otomatik engel:
    /// karakterler içlerinden geçmez. Ayrıca kamera bu objelerin içine girmesin diye listesi tutulur (CameraRig.AvoidSolids).
    /// Oyun mantığı olan objeler (kapı, sandık etkileşimi, köprü, dere, birim...) atlanır: açılan kapı vb. kilitlenmesin.
    /// </summary>
    public static class Solidify
    {
        public static readonly List<Bounds> Solids = new List<Bounds>();

        public static void Clear() => Solids.Clear();

        public static void Run(Transform root, Vector3 heroSpawn)
        {
            if (root == null) return;
            var rends = new List<MeshRenderer>(root.GetComponentsInChildren<MeshRenderer>());
            rends.Sort((a, b) => Area(b.bounds).CompareTo(Area(a.bounds)));   // büyükler önce: parçaları tekrar engellenmesin
            int added = 0;
            foreach (var r in rends)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                bool foliage = r.GetComponentInParent<Props.Foliage>() != null;
                if (b.size.y < 0.55f || b.max.y < 0.5f) continue;                    // yassı: zemin, yol, birikinti, çim
                if (b.extents.x > 9f || b.extents.z > 9f) continue;                  // dev: zemin/arena/ufuk
                if (b.min.y > 1.6f && !foliage) continue;                           // havada: çatı süsü, ışık
                if (Skip(r.transform, root)) continue;
                string n = r.name.ToLowerInvariant();
                if (n.Contains("zemin") || n.Contains("ground") || n.Contains("su") && n.Length <= 3 || n.Contains("grass") || n.Contains("cim") || n.Contains("isik") || n.Contains("hale")) continue;
                var c = new Vector3(b.center.x, 0, b.center.z);
                if (KS.FlatDist(c, heroSpawn) < 4f + Mathf.Max(b.extents.x, b.extents.z)) continue;   // başlangıçta kahramanı kıstırmasın
                if (foliage)
                {
                    // Ağaç: sadece gövde (taç değil)
                    if (World.Blocked(c, 0.05f)) continue;
                    World.Add(c, Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z) * 0.22f, 0.3f, 0.7f));
                    Solids.Add(new Bounds(b.center, b.size * 0.8f));
                    AddCamCollider(r);   // ağaç tacı da kameraya yüzey: kahramanı gizlemesin, kamera önüne gelsin
                    added++; continue;
                }
                float ex = b.extents.x, ez = b.extents.z;
                if (World.Blocked(c, 0.05f) && Mathf.Max(ex, ez) < 2.5f) { Solids.Add(b); continue; }
                float rad = Mathf.Clamp(Mathf.Min(ex, ez) * 0.85f, 0.25f, 3.5f);
                if (Mathf.Max(ex, ez) > Mathf.Min(ex, ez) * 2.2f)
                {
                    // Uzun obje (duvar, çit, tezgâh): ekseni boyunca çizgi
                    var axis = ex > ez ? Vector3.right * (ex - rad) : Vector3.forward * (ez - rad);
                    World.AddLine(c - axis, c + axis, rad);
                }
                else World.Add(c, rad);
                Solids.Add(b);
                AddCamCollider(r);
                added++;
            }
            Debug.Log($"[Solidify] {added} obje engeli eklendi ({rends.Count} renderer tarandı)");
        }

        /// <summary>Arkadan kameranın çarpacağı yüzey (sadece kamera katmanı; karakterler fizik kullanmaz).
        /// Okunabilir mesh → gerçek şekil (MeshCollider), değilse yerel kutu. Kahraman büyük bir objenin (çadır, ev) sınır kutusu
        /// içinde dururken kutu testi objeyi yok sayıyordu; kamera çadırın arkasında kalıyordu.</summary>
        public const int CamLayer = 2;   // "Ignore Raycast": oyunun diğer ışın testlerini (zemin oturtma, arena duvarı) etkilemesin
        static void AddCamCollider(MeshRenderer r)
        {
            if (r.GetComponent<Collider>() != null) return;
            var mf = r.GetComponent<MeshFilter>();
            var go = new GameObject("kameraYuzey");
            go.layer = CamLayer;
            go.transform.SetParent(r.transform, false);
            if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable && mf.sharedMesh.vertexCount < 60000)
                go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            else
            {
                var bc = go.AddComponent<BoxCollider>();
                var lb = r.localBounds; bc.center = lb.center; bc.size = lb.size * 0.85f;
            }
        }

        static float Area(Bounds b) => b.size.x * b.size.z;

        /// <summary>Oyun mantığı olan ya da yürünebilen objeleri atla (KediSovalye bileşeni taşıyan herhangi bir üst).</summary>
        static bool Skip(Transform t, Transform root)
        {
            for (var p = t; p != null && p != root; p = p.parent)
                foreach (var mb in p.GetComponents<MonoBehaviour>())
                {
                    if (mb == null || mb is Props.Foliage) continue;
                    var ns = mb.GetType().Namespace;
                    if (ns == "KediSovalye") return true;
                }
            return false;
        }

        /// <summary>Nokta katı bir objenin içinde mi (kamera için).</summary>
        public static bool Inside(Vector3 p, out Bounds hit)
        {
            foreach (var b in Solids) { var e = b; e.Expand(0.4f); if (e.Contains(p)) { hit = e; return true; } }
            hit = default; return false;
        }
    }
}
