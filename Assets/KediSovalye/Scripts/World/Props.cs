using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Mekân parçaları. Her parça için Resources/Props/{isim} prefabı varsa (KayKit, Quaternius, Tripo modeli) onu kullanır,
    /// yoksa koddan stilize versiyonunu kurar.
    /// </summary>
    public static class Props
    {
        static GameObject Custom(string name, Transform parent, Vector3 pos, float yaw, float scale)
        {
            var prefab = Resources.Load<GameObject>("Props/" + name);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, parent);
            Models.ApplyTextures(go, name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            go.transform.localScale *= scale;
            return go;
        }

        /// <summary>Tripo dekor modeli (Resources/Props/{name}). Dosya yoksa hiçbir şey koymaz.</summary>
        public static GameObject Decor(string name, Transform parent, Vector3 pos, float yaw, float scale, float blockRadius = 0f)
        {
            var go = Custom(name, parent, pos, yaw, scale);
            if (go != null && blockRadius > 0) World.Add(pos, blockRadius);
            return go;
        }

        /// <summary>
        /// Tripo modeli (Resources/Props/{name}) koyar ve boyunu 'height' metreye ölçekler, tabanını zemine oturtur.
        /// Tripo modelleri ~1 birim boyunda geldiği için ölçü modelden bağımsızdır. Dosya yoksa null döner.
        /// </summary>
        public static GameObject Fit(string name, Transform parent, Vector3 pos, float yaw, float height)
        {
            var prefab = Resources.Load<GameObject>("Props/" + name);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, parent);
            go.name = name;
            Models.ApplyTextures(go, name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var b = BoundsOf(go);
            if (b.size.y > 0.0001f)
            {
                go.transform.localScale *= height / b.size.y;
                b = BoundsOf(go);
                go.transform.position += Vector3.up * (pos.y - b.min.y);
            }
            return go;
        }

        /// <summary>
        /// Modeli verilen kutuya sığdırır (eşit olmayan ölçek): taban ortası 'center'da, yerel x/z genişlik/derinlik 'size'.x/z,
        /// boy 'size'.y. Model yaw 0'da yerel +z'ye bakar sayılır. Döndürür: ölçeklenen kap düğümü (dosya yoksa null).
        /// </summary>
        public static Transform FitBox(string name, Transform parent, Vector3 center, float yaw, Vector3 size)
        {
            var box = new GameObject(name + "_kutu").transform;
            box.SetParent(parent, true); box.position = center; box.rotation = Quaternion.identity;
            var go = Fit(name, box, center, 0f, size.y);
            if (go == null) { Object.Destroy(box.gameObject); return null; }
            var b = BoundsOf(go);
            go.transform.position += new Vector3(center.x - b.center.x, 0f, center.z - b.center.z);
            box.localScale = new Vector3(size.x / Mathf.Max(0.01f, b.size.x), 1f, size.z / Mathf.Max(0.01f, b.size.z));
            box.rotation = Quaternion.Euler(0, yaw, 0);
            return box;
        }

        /// <summary>
        /// Ay Taşı modeli (Meshy hilal kristal): t'nin konumunda ORTALANMIŞ, içten mavi parlar, gölge düşürmez.
        /// Model yoksa false (çağıran eski koddan kristali çizer). Hale/ışık/kıvılcım çağırana kalır.
        /// </summary>
        public static bool Moonstone(Transform t, float height, float glow = 1.4f)
        {
            var go = Fit("Moonstone", t, t.position, t.eulerAngles.y, height);
            if (go == null) return false;
            var b = BoundsOf(go);
            go.transform.position += t.position - b.center;
            Glow(go, new Color(0.6f, 0.85f, 1f) * glow, false);
            return true;
        }

        /// <summary>Modelin kendi dokusunu ışık olarak kullanır (açık renkli yerler parlar: kristal, rün, çatlak).
        /// Malzeme model adına göre paylaşılır, bir kez ayarlanır.</summary>
        public static void Glow(GameObject go, Color emission, bool shadows = true)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (!shadows) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || m.IsKeywordEnabled("_EMISSION")) continue;
                    m.EnableKeyword("_EMISSION");
                    var tex = m.GetTexture("_BaseMap");
                    if (tex != null) m.SetTexture("_EmissionMap", tex);
                    m.SetColor("_EmissionColor", emission);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
            }
        }

        /// <summary>
        /// Büyük sahne modelini (arena/diorama) zeminine göre oturtur: merkez çevresine yukarıdan ışın atar,
        /// ortanca yüksekliği targetY'ye taşır. Sabit ofsetle yerleştirmenin aksine her modelde doğru çalışır.
        /// </summary>
        public static void SnapFloor(GameObject go, Vector3 center, float radius, float targetY = 0f)
        {
            var cols = new System.Collections.Generic.List<MeshCollider>();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh != null) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; cols.Add(mc); }
            Physics.SyncTransforms();
            var hs = new System.Collections.Generic.List<float>();
            float top = BoundsOf(go).max.y + 5f;
            for (int i = 0; i < 17; i++)
            {
                var p = center + (i == 0 ? Vector3.zero : Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * radius * (i % 2 == 0 ? 1f : 0.5f));
                p.y = top;
                if (Physics.Raycast(p, Vector3.down, out var hit, top + 500f)) hs.Add(hit.point.y);
            }
            foreach (var c in cols) Object.Destroy(c);
            if (hs.Count == 0) return;
            hs.Sort();
            go.transform.position += Vector3.up * (targetY - hs[hs.Count / 2]);
        }

        public static Bounds BoundsOf(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>Duvar/çit parçası modelini a→b hattı boyunca uç uca dizer (uzun kenarı hatta hizalanır, boşluk kalmaz).</summary>
        public static bool Segmented(string name, Transform parent, Vector3 a, Vector3 b, float height)
        {
            var probe = Fit(name, parent, Vector3.zero, 0, height);
            if (probe == null) return false;
            var pb = BoundsOf(probe);
            bool alongX = pb.size.x > pb.size.z;
            float segLen = Mathf.Max(0.3f, alongX ? pb.size.x : pb.size.z);
            Object.Destroy(probe);
            float len = KS.FlatDist(a, b);
            var dir = (b - a).Flat().normalized;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg + (alongX ? 90f : 0f);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / segLen));
            float stretch = len / (n * segLen);   // parçalar hattı tam doldursun
            for (int i = 0; i < n; i++)
            {
                var p = Vector3.Lerp(a, b, (i + 0.5f) / n);
                var go = Fit(name, parent, p, yaw, height);
                var s = go.transform.localScale;
                go.transform.localScale = alongX ? new Vector3(s.x * stretch, s.y, s.z) : new Vector3(s.x, s.y, s.z * stretch);
            }
            return true;
        }

        // ------------------------------------------------------------------ Bölgeye göre serpiştirilen dekor
        struct DecorItem { public string name; public float height, block, weight; public DecorItem(string n, float h, float b, float w) { name = n; height = h; block = b; weight = w; } }

        static readonly System.Collections.Generic.Dictionary<string, DecorItem[]> DecorSets = new System.Collections.Generic.Dictionary<string, DecorItem[]>
        {
            ["Village"] = new[] { new DecorItem("Bush", 1.2f, 0.6f, 3), new DecorItem("GrassClump", 0.5f, 0, 4), new DecorItem("Stump", 0.6f, 0.4f, 1.5f),
                                  new DecorItem("Haystack", 1.6f, 1.0f, 1), new DecorItem("Cart", 1.6f, 1.2f, 0.7f), new DecorItem("Lantern", 2.4f, 0.25f, 1.2f),
                                  new DecorItem("MarketStall", 3.0f, 1.8f, 0.5f) },
            ["Forest"] = new[] { new DecorItem("Bush", 1.3f, 0.6f, 3), new DecorItem("GrassClump", 0.5f, 0, 4), new DecorItem("Stump", 0.6f, 0.4f, 2),
                                 new DecorItem("RuinedWall", 2.6f, 1.2f, 1), new DecorItem("TempleArch", 4.5f, 0, 0.5f) },
            ["Mountain"] = new[] { new DecorItem("GrassClump", 0.45f, 0, 2), new DecorItem("Bush", 1.0f, 0.5f, 1), new DecorItem("Stump", 0.6f, 0.4f, 1) },
            ["Castle"] = new[] { new DecorItem("Bones", 0.5f, 0, 2), new DecorItem("Chains", 2.8f, 0.4f, 1), new DecorItem("CheeseCrates", 1.2f, 0.9f, 1.5f),
                                 new DecorItem("RatBanner", 3.8f, 0.2f, 1) },
            ["Volcano"] = new[] { new DecorItem("LavaRock", 1.4f, 0.8f, 3), new DecorItem("Bones", 0.5f, 0, 1) },
        };

        static readonly System.Collections.Generic.Dictionary<string, int> DecorCounts = new System.Collections.Generic.Dictionary<string, int>
        { ["Village"] = 40, ["Forest"] = 36, ["Mountain"] = 22, ["Castle"] = 24, ["Volcano"] = 22 };

        /// <summary>
        /// Bölüm kurulduktan sonra boş alanlara bölgeye uygun Tripo dekorları serpiştirir.
        /// Yollara, kahramanın başlangıç noktasına ve mevcut engellere girmez. Hiç model yoksa hiçbir şey yapmaz.
        /// </summary>
        public static void Scatter(Transform parent, string region, float size, System.Collections.Generic.List<Vector2[]> paths, float pathWidth, Vector3 heroSpawn, int seed)
        {
            if (string.IsNullOrEmpty(region) || !DecorSets.TryGetValue(region, out var set)) return;
            var avail = new System.Collections.Generic.List<DecorItem>();
            foreach (var it in set) if (Resources.Load<GameObject>("Props/" + it.name) != null) avail.Add(it);
            PathEdges(parent, paths, pathWidth, seed);
            if (avail.Count == 0) return;
            float total = 0; foreach (var it in avail) total += it.weight;
            var r = new KS.Rng(seed);
            var placed = new System.Collections.Generic.List<Vector3>();
            var bounds = World.Bounds;
            int want = DecorCounts.TryGetValue(region, out var c) ? c : 16;
            for (int attempt = 0; attempt < want * 25 && placed.Count < want; attempt++)
            {
                var p = new Vector3(r.Range(bounds.xMin + 4f, bounds.xMax - 4f), 0, r.Range(bounds.yMin + 4f, bounds.yMax - 4f));
                if (KS.FlatDist(p, heroSpawn) < 6f) continue;
                if (PathDist(p, paths) < pathWidth + 2.2f) continue;
                bool ok = true;
                foreach (var o in World.Obstacles) if (o.active && KS.FlatDist(p, o.p) < o.r + 1.8f) { ok = false; break; }
                if (!ok) continue;
                foreach (var q in placed) if (KS.FlatDist(p, q) < 3f) { ok = false; break; }
                if (!ok) continue;
                float pick = r.Range(0, total);
                var item = avail[0];
                foreach (var it in avail) { pick -= it.weight; if (pick <= 0) { item = it; break; } }
                var dg = Fit(item.name, parent, p, r.Range(0, 360), item.height * r.Range(0.85f, 1.15f));
                if (dg != null && (item.name.Contains("Tree") || item.name.Contains("Pine"))) dg.AddComponent<Foliage>();
                if (item.block > 0) World.Add(p, item.block);
                placed.Add(p);
            }
        }

        /// <summary>
        /// Mekan süsleme: yol kenarlarına bölgeye özgü küçük sahneler (fener, çiçek tarhı, fıçı-sandık yığını,
        /// sancak, kaya kümesi...). Yollara ve engellere girmez; birkaç fenerde gerçek ışık yanar.
        /// </summary>
        public static void Dress(Transform parent, string region, System.Collections.Generic.List<Vector2[]> paths, float pathWidth, Vector3 heroSpawn, int seed)
        {
            if (paths == null) return;
            var r = new KS.Rng(seed + 911);
            int lights = 0;
            Color banner = region == "Castle" ? KS.Hex("4b1d6b") : region == "Forest" ? KS.Hex("2d5a8a") : KS.Hex("9a2a2a");
            foreach (var path in paths)
                for (int i = 0; i < path.Length - 1; i++)
                {
                    Vector2 a = path[i], b = path[i + 1];
                    float len = Vector2.Distance(a, b);
                    var d = (b - a).normalized; var n = new Vector2(-d.y, d.x);
                    for (float s = 3f; s < len - 2f; s += r.Range(6.5f, 9.5f))
                    {
                        float side = ((int)(s / 7f) % 2 == 0) ? 1 : -1;
                        var q = a + d * s + n * side * (pathWidth + 1.6f);
                        var p = new Vector3(q.x, 0, q.y);
                        if (Mathf.Abs(p.x) > World.Bounds.xMax - 3 || Mathf.Abs(p.z) > World.Bounds.yMax - 3) continue;
                        if (KS.FlatDist(p, heroSpawn) < 4f || World.Blocked(p, 1.2f)) continue;
                        float pick = r.Next();
                        switch (region)
                        {
                            case "Village":
                                if (pick < 0.3f) { Torch(parent, p, lights++ % 3 == 0); }
                                else if (pick < 0.6f) { for (int k = 0; k < 6; k++) Flower(parent, p + new Vector3(r.Range(-1f, 1f), 0, r.Range(-1f, 1f)), r); }
                                else if (pick < 0.85f) { Barrel(parent, p, r); Crate(parent, p + new Vector3(0.9f, 0, 0.4f), r, 0.8f); }
                                else Banner(parent, p, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg + 90, banner);
                                break;
                            case "Forest":
                                if (pick < 0.45f) { for (int k = 0; k < 7; k++) Flower(parent, p + new Vector3(r.Range(-1.2f, 1.2f), 0, r.Range(-1.2f, 1.2f)), r); }
                                else if (pick < 0.75f) { Rock(parent, p, r, 0.7f, false); Rock(parent, p + new Vector3(0.8f, 0, 0.5f), r, 0.45f, false); }
                                else Torch(parent, p, lights++ % 2 == 0);
                                break;
                            case "Castle":
                                if (pick < 0.4f) Torch(parent, p, lights++ % 2 == 0);
                                else if (pick < 0.7f) Banner(parent, p, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg + 90, banner);
                                else { Barrel(parent, p, r); Crate(parent, p + new Vector3(0.8f, 0, -0.4f), r, 0.9f); }
                                break;
                            default: // Dağ, Yanardağ
                                if (pick < 0.6f) { Rock(parent, p, r, 0.8f, false); Rock(parent, p + new Vector3(-0.9f, 0, 0.4f), r, 0.5f, false); }
                                else Torch(parent, p, lights++ % 2 == 0);
                                break;
                        }
                    }
                }
        }

        /// <summary>Yol kenarlarına aralıklı taş kümeleri (PathEdgeStones): çim/yol geçişini doğal gösterir.</summary>
        /// <summary>
        /// Yol boyu yeşillik: yolun iki kenarına sık aralıklarla çiçek tarhları, çimen öbekleri, biraz dışına çalılar
        /// (Meshy modelleri: FlowerPatch, GrassClump, Bush) ve ara ara kenar taşları. Engellere girmez.
        /// </summary>
        static void PathEdges(Transform parent, System.Collections.Generic.List<Vector2[]> paths, float pathWidth, int seed)
        {
            if (paths == null) return;
            bool stones = Resources.Load<GameObject>("Props/PathEdgeStones") != null;
            bool flowers = Resources.Load<GameObject>("Props/FlowerPatch") != null;
            bool grass = Resources.Load<GameObject>("Props/GrassClump") != null;
            bool bush = Resources.Load<GameObject>("Props/Bush") != null;
            if (!stones && !flowers && !grass && !bush) return;
            string region = LevelBuilder.Current != null ? LevelBuilder.Current.name : "";
            if (region == "Castle" || region == "Volcano") return;   // kale/volkan: çiçek olmaz
            var r = new KS.Rng(seed + 5);
            foreach (var path in paths)
                for (int i = 0; i < path.Length - 1; i++)
                {
                    Vector2 a = path[i], b = path[i + 1];
                    float len = Vector2.Distance(a, b);
                    var d = (b - a).normalized; var n = new Vector2(-d.y, d.x);
                    for (float s = 1.2f; s < len - 0.8f; s += r.Range(1.3f, 2.2f))
                        foreach (var side in new[] { -1f, 1f })
                        {
                            if (r.Next() < 0.25f) continue;
                            float pick = r.Next();
                            string m; float h, off;
                            if (pick < 0.42f && flowers) { m = "FlowerPatch"; h = r.Range(0.35f, 0.55f); off = r.Range(0.2f, 0.8f); }
                            else if (pick < 0.75f && grass) { m = "GrassClump"; h = r.Range(0.4f, 0.65f); off = r.Range(0.1f, 0.9f); }
                            else if (pick < 0.92f && bush) { m = "Bush"; h = r.Range(0.8f, 1.3f); off = r.Range(1.4f, 2.6f); }
                            else if (stones) { m = "PathEdgeStones"; h = r.Range(0.28f, 0.42f); off = r.Range(0.2f, 0.6f); }
                            else continue;
                            var q = a + d * s + n * side * (pathWidth + off);
                            var p = new Vector3(q.x, 0, q.y);
                            if (Mathf.Abs(p.x) > World.Bounds.xMax - 2 || Mathf.Abs(p.z) > World.Bounds.yMax - 2) continue;
                            if (World.Blocked(p, 0.6f)) continue;
                            if (PathDist(p, paths) < pathWidth * 0.9f) continue;   // kesişen başka yolun üstüne düşmesin
                            Fit(m, parent, p, r.Range(0, 360), h);
                            if (m == "Bush") World.Add(p, 0.45f);
                        }
                }
        }

        static float PathDist(Vector3 p, System.Collections.Generic.List<Vector2[]> paths)
        {
            float best = 999f;
            if (paths == null) return best;
            var q = new Vector2(p.x, p.z);
            foreach (var path in paths)
                for (int i = 0; i < path.Length - 1; i++)
                {
                    var ab = path[i + 1] - path[i];
                    float t = Mathf.Clamp01(Vector2.Dot(q - path[i], ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                    best = Mathf.Min(best, Vector2.Distance(q, path[i] + ab * t));
                }
            return best;
        }

        static Transform Root(string name, Transform parent, Vector3 pos, float yaw, float scale = 1f)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = pos;
            t.rotation = Quaternion.Euler(0, yaw, 0);
            t.localScale = Vector3.one * scale;
            return t;
        }

        /// <summary>Bölüm mevsimi: "" (yaz), "fall" (sonbahar), "snowy" (karlı). Paket modellerinin çeşidini seçer.</summary>
        public static string Season = "";

        /// <summary>Paketteki doğa modelinden birini koyar (mevsim çeşidi varsa onu). Yoksa null.</summary>
        public static GameObject PackProp(string kind, Transform parent, Vector3 pos, float yaw, float height, KS.Rng r)
        {
            var list = Season != "" ? PackLinks.Props(kind + "_" + Season) : null;
            if (list == null || list.Count == 0) list = PackLinks.Props(kind);
            if (list.Count == 0) return null;
            var go = Object.Instantiate(list[Mathf.Min(list.Count - 1, (int)(r.Next() * list.Count))], parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var b = BoundsOf(go);
            if (b.size.y > 0.0001f)
            {
                go.transform.localScale *= height / b.size.y;
                b = BoundsOf(go);
                go.transform.position += Vector3.up * (pos.y - b.min.y);
            }
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);   // Çarpışmayı World sistemi yönetir
            return go;
        }

        /// <summary>Kamera önüne girince gizlenebilen obje (sadece ağaçlar; evler/kayalar gizlenmez).</summary>
        public class Foliage : MonoBehaviour { }

        public static void Tree(Transform parent, Vector3 pos, KS.Rng r, bool pine = false, Color? leafTint = null)
        {
            int n0 = parent.childCount;
            TreeInner(parent, pos, r, pine, leafTint);
            for (int i = n0; i < parent.childCount; i++) parent.GetChild(i).gameObject.AddComponent<Foliage>();
        }

        static void TreeInner(Transform parent, Vector3 pos, KS.Rng r, bool pine, Color? leafTint)
        {
            float s = r.Range(0.85f, 1.35f);
            World.Add(pos, 0.45f * s);
            // Paket varsa: yarısı paket ağaçları (çeşitlilik + mevsim), dibine bazen çalı/kütük
            if (PackLinks.Props(pine ? "pine" : "tree").Count > 0 && (Season != "" || r.Next() < 0.5f))
            {
                if (PackProp(pine ? "pine" : "tree", parent, pos, r.Range(0, 360), (pine ? 5.6f : 4.8f) * s, r) != null)
                {
                    if (r.Next() < 0.35f) PackProp(r.Next() < 0.7f ? "bush" : "stump", parent, pos + new Vector3(r.Range(-1.4f, 1.4f), 0, r.Range(-1.4f, 1.4f)), r.Range(0, 360), r.Range(0.6f, 1.1f), r);
                    return;
                }
            }
            if (Fit(pine ? "Pine" : "Tree", parent, pos, r.Range(0, 360), (pine ? 5.6f : 4.6f) * s) != null) return;
            var t = Root(pine ? "Cam" : "Agac", parent, pos, r.Range(0, 360), s);
            var bark = Mat.Lit(KS.Hex("5b3b24"), 0, 0.2f);
            KS.Part(t, KS.Cylinder, bark, new Vector3(0, 0.9f, 0), new Vector3(0.32f, 0.9f, 0.32f), new Vector3(r.Range(-4, 4), 0, r.Range(-4, 4)));
            var baseCol = leafTint ?? KS.Hex(pine ? "2f5e3a" : "4f8a3c");
            if (pine)
            {
                for (int i = 0; i < 4; i++)
                {
                    var leaf = Mat.Lit(Color.Lerp(baseCol, baseCol * 1.35f, i / 4f), 0, 0.15f);
                    KS.Part(t, MeshGen.Cone(7, 1.3f - i * 0.25f, 1.4f), leaf, new Vector3(0, 1.3f + i * 0.75f, 0), Vector3.one, new Vector3(0, i * 25, 0));
                }
            }
            else
            {
                for (int i = 0; i < 4; i++)
                {
                    var leaf = Mat.Lit(Color.Lerp(baseCol, baseCol * 1.3f, r.Next()), 0, 0.15f);
                    var off = new Vector3(r.Range(-0.5f, 0.5f), 2.1f + r.Range(0, 0.9f), r.Range(-0.5f, 0.5f));
                    KS.Part(t, KS.Sphere, leaf, off, Vector3.one * r.Range(1.2f, 1.7f));
                }
            }
        }

        public static void Rock(Transform parent, Vector3 pos, KS.Rng r, float size = 1f, bool block = true)
        {
            float s = size * r.Range(0.7f, 1.3f);
            if (block) World.Add(pos, 0.55f * s);
            if ((Season != "" || r.Next() < 0.5f) && PackProp("rock", parent, pos, r.Range(0, 360), 1.0f * s, r) != null) return;
            if (Fit("Rock", parent, pos, r.Range(0, 360), 1.0f * s) != null) return;
            var t = Root("Kaya", parent, pos, r.Range(0, 360), s);
            var m = Mat.Lit(Color.white, 0, 0.25f, default, Tex.Stone(11, KS.Hex("6d6a66"), KS.Hex("a19c95")));
            KS.Part(t, KS.Sphere, m, new Vector3(0, 0.25f, 0), new Vector3(1.3f, 0.75f, 1.05f), new Vector3(r.Range(-10, 10), 0, r.Range(-10, 10)));
            KS.Part(t, KS.Sphere, m, new Vector3(0.4f, 0.15f, 0.2f), new Vector3(0.6f, 0.45f, 0.6f));
        }

        public static void House(Transform parent, Vector3 pos, float yaw, KS.Rng r, Color roof)
        {
            World.Add(pos, 2.3f);
            if (Fit("House", parent, pos, yaw, 4.6f) != null) return;
            var t = Root("Ev", parent, pos, yaw);
            var plaster = Mat.Lit(KS.Hex("e8dcc4"), 0, 0.1f);
            var beam = Mat.Lit(KS.Hex("4a3020"), 0, 0.2f);
            var stone = Mat.Lit(Color.white, 0, 0.2f, default, Tex.Stone(2, KS.Hex("6e6b67"), KS.Hex("9d9891"), 4));
            var roofM = Mat.Lit(roof, 0, 0.25f);
            var window = Mat.Lit(KS.Hex("ffcf7a"), 0, 0.5f, KS.Hex("ff9a2e") * 1.6f);
            KS.Part(t, KS.Cube, stone, new Vector3(0, 0.3f, 0), new Vector3(4.2f, 0.6f, 3.4f));
            KS.Part(t, KS.Cube, plaster, new Vector3(0, 1.75f, 0), new Vector3(4f, 2.3f, 3.2f));
            // Ahşap çatkı
            foreach (var x in new[] { -1.95f, 1.95f })
                foreach (var z in new[] { -1.55f, 1.55f })
                    KS.Part(t, KS.Cube, beam, new Vector3(x, 1.75f, z), new Vector3(0.18f, 2.35f, 0.18f));
            KS.Part(t, KS.Cube, beam, new Vector3(0, 2.85f, 1.62f), new Vector3(4.1f, 0.15f, 0.1f));
            KS.Part(t, KS.Cube, beam, new Vector3(-1f, 1.75f, 1.62f), new Vector3(0.12f, 2.2f, 0.08f), new Vector3(0, 0, 30));
            KS.Part(t, KS.Cube, beam, new Vector3(1f, 1.75f, 1.62f), new Vector3(0.12f, 2.2f, 0.08f), new Vector3(0, 0, -30));
            KS.Part(t, MeshGen.Prism(4.7f, 3.9f, 1.9f), roofM, new Vector3(0, 2.9f, 0), Vector3.one);
            // Kapı ve pencereler
            KS.Part(t, KS.Cube, beam, new Vector3(0, 1.2f, 1.62f), new Vector3(0.9f, 1.4f, 0.08f));
            KS.Part(t, KS.Cube, window, new Vector3(-1.3f, 1.8f, 1.62f), new Vector3(0.5f, 0.55f, 0.06f), shadows: false);
            KS.Part(t, KS.Cube, window, new Vector3(1.3f, 1.8f, 1.62f), new Vector3(0.5f, 0.55f, 0.06f), shadows: false);
            // Baca
            KS.Part(t, KS.Cube, stone, new Vector3(1.2f, 3.6f, -0.6f), new Vector3(0.5f, 1.4f, 0.5f));
            Fx.Loop(t, new Vector3(1.2f, 4.4f, -0.6f), new Color(0.55f, 0.55f, 0.6f, 0.35f), 3, 0.6f, 0.9f, 3.5f, -0.05f, 0.15f);
        }

        public static void Fence(Transform parent, Vector3 a, Vector3 b)
        {
            World.AddLine(a, b, 0.25f);
            if (Segmented("FenceSegment", parent, a, b, 1.0f)) return;
            var wood = Mat.Lit(KS.Hex("6b4a30"), 0, 0.2f);
            float len = KS.FlatDist(a, b);
            int posts = Mathf.Max(2, Mathf.CeilToInt(len / 1.6f) + 1);
            var dir = (b - a).Flat().normalized;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            var t = Root("Cit", parent, (a + b) * 0.5f, yaw);
            for (int i = 0; i < posts; i++)
            {
                float z = -len / 2 + len * i / (posts - 1);
                KS.Part(t, KS.Cube, wood, new Vector3(0, 0.5f, z), new Vector3(0.14f, 1f, 0.14f));
            }
            KS.Part(t, KS.Cube, wood, new Vector3(0, 0.7f, 0), new Vector3(0.07f, 0.1f, len));
            KS.Part(t, KS.Cube, wood, new Vector3(0, 0.35f, 0), new Vector3(0.07f, 0.1f, len));
        }

        public static void Torch(Transform parent, Vector3 pos, bool light = true)
        {
            World.Add(pos, 0.2f);
            var t = Root("Mesale", parent, pos, 0);
            if (Fit("Torch", t, pos, 0, 2.1f) == null)
            {
                KS.Part(t, KS.Cylinder, Mat.Lit(KS.Hex("3e2a1a"), 0, 0.2f), new Vector3(0, 0.9f, 0), new Vector3(0.1f, 0.9f, 0.1f));
                KS.Part(t, MeshGen.Cone(6, 0.16f, 0.25f), Mat.Lit(KS.Hex("2b2b2b"), 0.7f, 0.4f), new Vector3(0, 1.95f, 0), Vector3.one, new Vector3(180, 0, 0));
            }
            // Gerçek alev (Unity Particle Pack); yoksa eski parlayan top + parçacık
            if (PackFx.Ambient("torch_flame", t, new Vector3(0, 1.98f, 0), 0.55f) == null)
            {
                KS.Part(t, KS.Sphere, Mat.Lit(KS.Hex("ffb347"), 0, 0.5f, KS.Hex("ff7a1a") * 3f), new Vector3(0, 2f, 0), Vector3.one * 0.22f, shadows: false);
                Fx.Loop(t, new Vector3(0, 2.05f, 0), new Color(1f, 0.55f, 0.15f), 18, 0.9f, 0.3f, 0.6f, -0.4f, 0.07f);
            }
            if (light)
            {
                var l = new GameObject("isik").AddComponent<Light>();
                l.transform.SetParent(t, false);
                l.transform.localPosition = new Vector3(0, 2.4f, 0);
                l.type = LightType.Point; l.color = new Color(1f, 0.62f, 0.3f); l.range = 7f; l.intensity = 1.8f; l.shadows = LightShadows.None;
                l.gameObject.AddComponent<Flicker>();
            }
        }

        public static void Barrel(Transform parent, Vector3 pos, KS.Rng r)
        {
            World.Add(pos, 0.4f);
            if (Fit("Barrel", parent, pos, r.Range(0, 360), 1.0f) != null) return;
            var t = Root("Varil", parent, pos, r.Range(0, 360));
            KS.Part(t, KS.Cylinder, Mat.Lit(Color.white, 0, 0.25f, default, Tex.Wood()), new Vector3(0, 0.5f, 0), new Vector3(0.7f, 0.5f, 0.7f));
            var iron = Mat.Lit(KS.Hex("3a3a3a"), 0.8f, 0.4f);
            KS.Part(t, MeshGen.Torus(0.36f, 0.025f), iron, new Vector3(0, 0.2f, 0), Vector3.one);
            KS.Part(t, MeshGen.Torus(0.36f, 0.025f), iron, new Vector3(0, 0.8f, 0), Vector3.one);
        }

        public static void Crate(Transform parent, Vector3 pos, KS.Rng r, float s = 1f)
        {
            World.Add(pos, 0.45f * s);
            if (Fit("Crate", parent, pos, r.Range(0, 90), 0.8f * s) != null) return;
            var t = Root("Sandik", parent, pos, r.Range(0, 90), s);
            KS.Part(t, KS.Cube, Mat.Lit(Color.white, 0, 0.25f, default, Tex.Wood()), new Vector3(0, 0.4f, 0), Vector3.one * 0.8f);
        }

        public static void Well(Transform parent, Vector3 pos)
        {
            World.Add(pos, 1.1f);
            if (Fit("Well", parent, pos, 0, 2.4f) != null) return;
            var t = Root("Kuyu", parent, pos, 0);
            var stone = Mat.Lit(Color.white, 0, 0.2f, default, Tex.Stone(4, KS.Hex("6e6b67"), KS.Hex("a29d96"), 3));
            KS.Part(t, KS.Cylinder, stone, new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.45f, 1.8f));
            KS.Part(t, KS.Cylinder, Mat.Lit(KS.Hex("1c3a52"), 0.2f, 0.95f), new Vector3(0, 0.88f, 0), new Vector3(1.5f, 0.02f, 1.5f));
            var wood = Mat.Lit(KS.Hex("5a3b25"), 0, 0.2f);
            KS.Part(t, KS.Cube, wood, new Vector3(-0.85f, 1.4f, 0), new Vector3(0.14f, 1.2f, 0.14f));
            KS.Part(t, KS.Cube, wood, new Vector3(0.85f, 1.4f, 0), new Vector3(0.14f, 1.2f, 0.14f));
            KS.Part(t, MeshGen.Prism(2.1f, 1.4f, 0.6f), Mat.Lit(KS.Hex("8a3b2a"), 0, 0.2f), new Vector3(0, 2f, 0), Vector3.one);
        }

        public static void Pillar(Transform parent, Vector3 pos, KS.Rng r, float h, bool broken)
        {
            World.Add(pos, 0.55f);
            if (Fit(broken ? "PillarBroken" : "Pillar", parent, pos, r.Range(0, 360), broken ? h * 0.6f : h + 0.35f) != null) return;
            var t = Root("Sutun", parent, pos, r.Range(0, 360));
            var stone = Mat.Lit(Color.white, 0, 0.2f, default, Tex.Stone(8, KS.Hex("8c8a80"), KS.Hex("bcb8ad")));
            KS.Part(t, KS.Cube, stone, new Vector3(0, 0.15f, 0), new Vector3(1.1f, 0.3f, 1.1f));
            KS.Part(t, KS.Cylinder, stone, new Vector3(0, h / 2, 0), new Vector3(0.75f, h / 2, 0.75f), new Vector3(broken ? r.Range(-6, 6) : 0, 0, 0));
            if (!broken) KS.Part(t, KS.Cube, stone, new Vector3(0, h + 0.1f, 0), new Vector3(1f, 0.25f, 1f));
            else KS.Part(t, KS.Cylinder, stone, new Vector3(r.Range(0.5f, 1.2f), 0.3f, r.Range(-1, 1)), new Vector3(0.7f, 0.5f, 0.7f), new Vector3(90, r.Range(0, 180), 0));
            // Sarmaşık
            if (r.Next() < 0.6f)
                KS.Part(t, KS.Sphere, Mat.Lit(KS.Hex("3d6b34"), 0, 0.1f), new Vector3(0.3f, h * 0.4f, 0.3f), new Vector3(0.5f, h * 0.5f, 0.3f));
        }

        public static void Wall(Transform parent, Vector3 a, Vector3 b, float h, Material m, bool crenel = false)
        {
            World.AddLine(a, b, 0.7f);
            // Bölüm I (Pawhaven): köy duvarı modeli; diğer bölgeler kale/tapınak duvarı
            int ch = GameManager.I != null ? GameManager.I.Chapter : -1;
            string model = crenel ? "WallSegment" : ch == 0 ? "VillageWall" : ch == 1 ? "TempleWall" : "WallSegment";
            if (Segmented(model, parent, a, b, h + (crenel ? 0.7f : 0f))) return;
            if (model == "WallSegment") { CastleKit.Wall(parent, a, b, h, crenel); return; }   // kale duvarı modeli yok: koddan detaylı sur
            float len = KS.FlatDist(a, b);
            var dir = (b - a).Flat().normalized;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            var t = Root("Duvar", parent, (a + b) * 0.5f, yaw);
            KS.Part(t, KS.Cube, m, new Vector3(0, h / 2, 0), new Vector3(1.2f, h, len + 1f));
            if (crenel)
                for (float z = -len / 2; z <= len / 2; z += 1.4f)
                    KS.Part(t, KS.Cube, m, new Vector3(0, h + 0.35f, z), new Vector3(1.3f, 0.7f, 0.7f));
        }

        public static void Tower(Transform parent, Vector3 pos, float h, Material m, Color roof)
        {
            World.Add(pos, 2f);
            if (Fit("Tower", parent, pos, 0, h + 3.2f) != null) return;
            CastleKit.Tower(parent, pos, h, roof); return;   // koddan detaylı kule (eski basit silindir aşağıda kalsın diye)
#pragma warning disable CS0162
            var t = Root("Kule", parent, pos, 0);
            KS.Part(t, KS.Cylinder, m, new Vector3(0, h / 2, 0), new Vector3(3.6f, h / 2, 3.6f));
            KS.Part(t, MeshGen.Cone(12, 2.3f, 3.2f), Mat.Lit(roof, 0, 0.3f), new Vector3(0, h, 0), Vector3.one);
            KS.Part(t, KS.Cube, Mat.Lit(KS.Hex("ffb347"), 0, 0.5f, KS.Hex("ff7a1a") * 2f), new Vector3(0, h * 0.7f, 1.78f), new Vector3(0.4f, 0.7f, 0.1f), shadows: false);
#pragma warning restore CS0162
        }

        public static void Banner(Transform parent, Vector3 pos, float yaw, Color c, string model = "Banner")
        {
            if (Fit(model, parent, pos, yaw, 3.8f) != null) return;
            var t = Root("Sancak", parent, pos, yaw);
            KS.Part(t, KS.Cylinder, Mat.Lit(KS.Hex("3a2a1a"), 0, 0.2f), new Vector3(0, 1.8f, 0), new Vector3(0.08f, 1.8f, 0.08f));
            KS.Part(t, KS.Cube, Mat.Lit(c, 0, 0.15f), new Vector3(0, 2.6f, 0.2f), new Vector3(0.05f, 1.3f, 0.75f));
            KS.Part(t, KS.Sphere, Mat.Lit(Pal.Gold, 0.9f, 0.7f), new Vector3(0, 3.65f, 0), Vector3.one * 0.15f);
        }

        /// <summary>Taş kedi heykeli (kahraman modelinin taş versiyonu).</summary>
        public static void CatStatue(Transform parent, Vector3 pos, float yaw, float scale = 1.8f)
        {
            World.Add(pos, 1f);
            if (Fit("CatStatue", parent, pos, yaw, 0.8f + 1.65f * scale) != null) return;
            var t = Root("Heykel", parent, pos, yaw);
            var stone = Mat.Lit(Color.white, 0.05f, 0.25f, default, Tex.Stone(12, KS.Hex("8f8c84"), KS.Hex("c2beb4")));
            KS.Part(t, KS.Cube, stone, new Vector3(0, 0.4f, 0), new Vector3(1.6f, 0.8f, 1.6f));
            var holder = KS.Node("heykel", t, new Vector3(0, 0.8f, 0));
            holder.localScale = Vector3.one * scale;
            var rig = Models.CatKnight(holder, new Models.CatOpts { overrideMat = stone, bow = false });
            if (rig != null) Object.Destroy(rig); // Heykel hareket etmez
            foreach (var c in holder.GetComponentsInChildren<Cape>()) Object.Destroy(c);
        }

        public static void GrassTuft(Transform parent, Vector3 pos, KS.Rng r, Color c)
        {
            if (Fit("GrassClump", parent, pos, r.Range(0, 360), r.Range(0.35f, 0.6f)) != null) return;
            var t = Root("Ot", parent, pos, r.Range(0, 360), r.Range(0.6f, 1.1f));
            var m = Mat.Lit(c, 0, 0.1f);
            for (int i = 0; i < 3; i++)
                KS.Part(t, MeshGen.Cone(3, 0.06f, 0.45f), m, new Vector3(r.Range(-0.1f, 0.1f), 0, r.Range(-0.1f, 0.1f)), Vector3.one, new Vector3(r.Range(-20, 20), 0, r.Range(-20, 20)), false);
        }

        public static void Flower(Transform parent, Vector3 pos, KS.Rng r)
        {
            var cols = new[] { KS.Hex("ffd84d"), KS.Hex("ff8fb1"), KS.Hex("ffffff"), KS.Hex("b48cff") };
            var t = Root("Cicek", parent, pos, 0, r.Range(0.7f, 1.1f));
            KS.Part(t, KS.Cylinder, Mat.Lit(KS.Hex("3f7a2f"), 0, 0.1f), new Vector3(0, 0.15f, 0), new Vector3(0.025f, 0.15f, 0.025f), shadows: false);
            KS.Part(t, KS.Sphere, Mat.Lit(KS.Pick(cols, r), 0, 0.3f), new Vector3(0, 0.32f, 0), new Vector3(0.14f, 0.06f, 0.14f), shadows: false);
        }

        public static void Altar(Transform parent, Vector3 pos)
        {
            World.Add(pos, 1.2f);
            if (Fit("Altar", parent, pos, 0, 1.5f) != null) return;
            var t = Root("Sunak", parent, pos, 0);
            var stone = Mat.Lit(Color.white, 0, 0.25f, default, Tex.Stone(14, KS.Hex("7e7b74"), KS.Hex("b5b0a6")));
            KS.Part(t, KS.Cylinder, stone, new Vector3(0, 0.2f, 0), new Vector3(2.6f, 0.2f, 2.6f));
            KS.Part(t, KS.Cylinder, stone, new Vector3(0, 0.55f, 0), new Vector3(1.8f, 0.2f, 1.8f));
            KS.Part(t, KS.Cube, stone, new Vector3(0, 1f, 0), new Vector3(1.2f, 0.7f, 0.8f));
            KS.Part(t, MeshGen.Torus(1.2f, 0.05f), Mat.Lit(KS.Hex("bfe0ff"), 0, 1, KS.Hex("3d8cff") * 2f), new Vector3(0, 0.67f, 0), Vector3.one, shadows: false);
        }

        public static void Tablet(Transform parent, Vector3 pos, float yaw)
        {
            World.Add(pos, 0.6f);
            if (Fit("Tablet", parent, pos, yaw, 2.3f) != null) return;
            var t = Root("Tablet", parent, pos, yaw);
            var stone = Mat.Lit(Color.white, 0, 0.2f, default, Tex.Stone(6, KS.Hex("6f6c66"), KS.Hex("a7a29a")));
            KS.Part(t, KS.Cube, stone, new Vector3(0, 1f, 0), new Vector3(1.4f, 2f, 0.35f), new Vector3(-5, 0, 0));
            KS.Part(t, KS.Cylinder, stone, new Vector3(0, 2f, -0.08f), new Vector3(1.4f, 0.175f, 1.4f), new Vector3(90, 0, 0));
            var glow = Mat.Lit(KS.Hex("9fe3ff"), 0, 1, KS.Hex("38b6ff") * 1.6f);
            for (int i = 0; i < 4; i++)
                KS.Part(t, KS.Cube, glow, new Vector3(0, 1.6f - i * 0.32f, 0.19f), new Vector3(0.9f - (i % 2) * 0.2f, 0.06f, 0.02f), new Vector3(-5, 0, 0), false);
        }
    }

    public class Flicker : MonoBehaviour
    {
        Light l; float baseI; float seed;
        void Start() { l = GetComponent<Light>(); baseI = l.intensity; seed = Random.value * 10; }
        void Update() { l.intensity = baseI * (0.85f + 0.1f * Mathf.Sin(Time.time * 11f + seed) + 0.05f * Mathf.Sin(Time.time * 23f + seed)); }
    }
}
