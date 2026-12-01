using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Köyü boydan boya kesen zehirli dere: akan parlak yeşil su (kayan doku), çamurlu kıyılar, kaya, saz, sis ve kabarcık.
    /// Köprü olan yerler (gaps) geçilebilir; kıyıya çok yaklaşan zehir hasarı alır.
    /// Tripo modelleri varsa kullanılır: Props/CreekRock, Props/SwampReeds, Props/DeadTree.
    /// </summary>
    public class PoisonCreek : MonoBehaviour
    {
        Vector3 a, b;
        float width, tick;
        readonly List<(float from, float to)> gaps = new List<(float, float)>();
        Material water, foam;

        /// <summary>a→b boyunca dere. gapsX: köprü merkezleri (x), gapW: köprü genişliği.</summary>
        public static PoisonCreek Create(Transform parent, Vector3 a, Vector3 b, float width, float gapW, params float[] gapsX)
        {
            var go = new GameObject("ZehirliDere");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<PoisonCreek>();
            c.a = a; c.b = b; c.width = width;
            foreach (var gx in gapsX) c.gaps.Add((gx - gapW / 2f, gx + gapW / 2f));
            c.Build(parent);
            return c;
        }

        void Build(Transform parent)
        {
            var dir = (b - a).Flat().normalized;
            var side = new Vector3(-dir.z, 0, dir.x);
            float len = Vector3.Distance(a, b);
            var mid = (a + b) / 2f;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            var rot = Quaternion.Euler(0, yaw, 0);

            // Akan su: tek uzun düzlem, akış yönünde kayan gürültü dokusu, içten parlayan zehir yeşili
            var tex = FlowTex();
            water = Mat.Lit(KS.Hex("3d7a16"), 0.25f, 0.92f, KS.Hex("7cff2a") * 0.7f);
            water.mainTexture = tex; water.mainTextureScale = new Vector2(width / 4f, len / 4f);
            if (water.HasProperty("_BaseMap")) { water.SetTexture("_BaseMap", tex); water.SetTextureScale("_BaseMap", water.mainTextureScale); }
            if (water.HasProperty("_EmissionMap")) { water.SetTexture("_EmissionMap", tex); water.SetTextureScale("_EmissionMap", water.mainTextureScale); }
            KS.Part(transform, KS.Quad, water, mid - parent.position + Vector3.up * 0.05f, new Vector3(width, len, 1), new Vector3(90, yaw, 0), shadows: false, name: "su");
            // Köpük şeridi (daha hızlı akar)
            foam = Mat.FxAdd(new Color(0.65f, 1f, 0.35f, 0.35f), tex);
            foam.mainTextureScale = new Vector2(width / 6f, len / 3f);
            KS.Part(transform, KS.Quad, foam, mid - parent.position + Vector3.up * 0.07f, new Vector3(width * 0.8f, len, 1), new Vector3(90, yaw, 0), shadows: false, name: "kopuk");

            // Tripo dere parçası varsa (Props/CreekSegment): akış boyunca uç uca dizilir (kıyılar, taşlar, saz modelin içinde)
            var segProto = Resources.Load<GameObject>("Props/CreekSegment");
            if (segProto != null)
            {
                // Kıyı parçaları köprü girişlerinde kesilir (kıyı duvarı köprünün önünü kapatmasın):
                // köprüler arasındaki her aralık 8 m'lik parçalarla döşenir, son parça boyuna kısaltılır
                const float segLen = 8f;
                var spans = new List<(float s, float e)>();
                float start = 0f;
                var cutList = new List<(float, float)>();
                foreach (var g in gaps)
                {
                    float t0 = Vector3.Dot(new Vector3(g.from, 0, a.z) - a, dir), t1 = Vector3.Dot(new Vector3(g.to, 0, a.z) - a, dir);
                    cutList.Add((Mathf.Min(t0, t1) + 0.6f, Mathf.Max(t0, t1) - 0.6f));   // köprü genişliği kadar (kenarlar köprünün altında kalsın)
                }
                cutList.Sort((x, y) => x.Item1.CompareTo(y.Item1));
                foreach (var cu in cutList) { if (cu.Item1 > start) spans.Add((start, cu.Item1)); start = Mathf.Max(start, cu.Item2); }
                if (start < len) spans.Add((start, len));
                int idx = 0;
                foreach (var sp in spans)
                {
                    for (float t = sp.s; t < sp.e - 0.3f; t += segLen, idx++)
                    {
                        float piece = Mathf.Min(segLen, sp.e - t);
                        var p = a + dir * (t + piece / 2f);
                        var seg = Props.Decor("CreekSegment", transform, p, yaw + (idx % 2 == 0 ? 0 : 180), segLen);
                        if (seg == null) continue;
                        foreach (var c in seg.GetComponentsInChildren<Collider>()) Destroy(c);
                        if (piece < segLen - 0.01f)
                        {
                            // Uzun ekseni (yerel z) kısalt; konumu parçanın ortasında kalır
                            var ls = seg.transform.localScale; seg.transform.localScale = new Vector3(ls.x, ls.y, ls.z * piece / segLen);
                            var bb = Props.BoundsOf(seg); seg.transform.position += new Vector3(p.x - bb.center.x, 0, p.z - bb.center.z);
                        }
                    }
                }
            }
            // Kıyılar: koyu çamur şeritleri (suyun zemin altında kalan kenarını örter)
            var mud = Mat.Lit(KS.Hex("2a2416"), 0f, 0.15f);
            foreach (var s in new[] { -1f, 1f })
                KS.Part(transform, KS.Cube, mud, mid - parent.position + side * s * (width / 2f + 0.2f) + Vector3.up * -0.08f, new Vector3(0.9f, 0.2f, len), new Vector3(0, yaw, 0), shadows: false, name: "kiyi");

            // Kıyı süsü: kaya, saz, ölü ağaç (Tripo varsa), yoksa basit şekiller
            var r = new KS.Rng(733);
            var reed = Mat.Lit(KS.Hex("5d6b2a"), 0f, 0.3f);
            var rock = Mat.Lit(KS.Hex("4b4a44"), 0f, 0.2f);
            for (float t = 1f; segProto == null && t < len - 1f; t += r.Range(1.6f, 2.8f))
            {
                var p0 = a + dir * t;
                if (InGap(p0, 2.5f)) continue;
                float s = r.Next() < 0.5f ? -1f : 1f;
                var p = p0 + side * s * (width / 2f + r.Range(0.3f, 1.1f));
                float pick = r.Next();
                if (pick < 0.4f)
                {
                    if (Props.Fit("SwampReeds", transform, p, r.Range(0, 360), r.Range(0.9f, 1.4f)) == null)
                        for (int k = 0; k < 5; k++)
                            KS.Part(transform, KS.Cylinder, reed, p - parent.position + new Vector3(r.Range(-0.3f, 0.3f), 0.45f, r.Range(-0.3f, 0.3f)), new Vector3(0.05f, r.Range(0.4f, 0.7f), 0.05f), new Vector3(r.Range(-12, 12), 0, r.Range(-12, 12)));
                }
                else if (pick < 0.75f)
                {
                    if (Props.Fit("CreekRock", transform, p, r.Range(0, 360), r.Range(0.4f, 0.8f)) == null)
                        KS.Part(transform, KS.Sphere, rock, p - parent.position + Vector3.up * 0.1f, new Vector3(r.Range(0.5f, 1f), r.Range(0.3f, 0.5f), r.Range(0.5f, 0.9f)));
                }
                else if (pick < 0.8f) Props.Fit("DeadTree", transform, p + side * s * 1.2f, r.Range(0, 360), r.Range(3.5f, 5f));
            }

            // Engel: köprü aralıkları hariç
            float cur = 0f;
            var cuts = new List<(float, float)>();
            foreach (var g in gaps)
            {
                float t0 = Vector3.Dot(new Vector3(g.from, 0, 0) - a, dir), t1 = Vector3.Dot(new Vector3(g.to, 0, 0) - a, dir);
                cuts.Add((Mathf.Min(t0, t1), Mathf.Max(t0, t1)));
            }
            cuts.Sort((x, y) => x.Item1.CompareTo(y.Item1));
            float rr = width / 2f + 0.3f;
            foreach (var cu in cuts) { if (cu.Item1 - rr > cur) World.AddLine(a + dir * cur, a + dir * (cu.Item1 - rr), rr, this); cur = cu.Item2 + rr; }
            if (cur < len) World.AddLine(a + dir * cur, b, rr, this);

            // Sis + kabarcıklar + ışıklar
            for (float t = 2f; t < len; t += 4f)
            {
                var p = a + dir * t - parent.position;
                Fx.Loop(transform, p + Vector3.up * 0.3f, new Color(0.35f, 0.6f, 0.25f, 0.25f), 3, 0.35f, 1.4f, 3f, -0.1f, 1.2f, false);
                Fx.Loop(transform, p + Vector3.up * 0.02f, new Color(0.6f, 0.95f, 0.35f, 0.8f), 3, 0.3f, 0.09f, 0.8f, -0.4f, 0.8f, true);
            }
            for (float t = len * 0.15f; t < len; t += len * 0.35f)
            {
                var l = new GameObject("dereIsigi").AddComponent<Light>();
                l.transform.SetParent(transform, false); l.transform.position = a + dir * t + Vector3.up * 1.5f;
                l.type = LightType.Point; l.color = new Color(0.45f, 0.9f, 0.3f); l.range = 9; l.intensity = 0.6f; l.shadows = LightShadows.None;
            }
        }

        /// <summary>Köprü aralığını köprünün kendi genişliğine daraltır (yanından suya girilmesin).</summary>
        public void NarrowGap(float x, float w)
        {
            var dir = (b - a).Flat().normalized;
            float r = width / 2f + 0.2f;
            for (int i = 0; i < gaps.Count; i++)
            {
                if (x < gaps[i].from || x > gaps[i].to) continue;
                foreach (var s in new[] { -1f, 1f })
                {
                    var edge = new Vector3(x + s * (w / 2f + r), 0, a.z);
                    var outer = new Vector3(x + s * (w / 2f + r + 2.5f), 0, a.z);
                    World.AddLine(edge, outer, r, this);
                }
                gaps[i] = (x - w / 2f, x + w / 2f);
                return;
            }
        }

        bool InGap(Vector3 p, float pad) { foreach (var g in gaps) if (p.x > g.from - pad && p.x < g.to + pad) return true; return false; }

        /// <summary>Köprü yıkılınca o aralık da kapanır.</summary>
        public void CloseGapAt(float x)
        {
            for (int i = 0; i < gaps.Count; i++)
                if (x >= gaps[i].from && x <= gaps[i].to)
                {
                    var dir = (b - a).Flat().normalized;
                    float t0 = Vector3.Dot(new Vector3(gaps[i].from, 0, 0) - a, dir), t1 = Vector3.Dot(new Vector3(gaps[i].to, 0, 0) - a, dir);
                    World.AddLine(a + dir * (Mathf.Min(t0, t1) - 0.5f), a + dir * (Mathf.Max(t0, t1) + 0.5f), width / 2f + 0.3f, this);
                    gaps.RemoveAt(i); return;
                }
        }

        static Texture2D flowTex;
        static Texture2D FlowTex()
        {
            if (flowTex) return flowTex;
            const int N = 128;
            flowTex = Tex.New(N, N);
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    // Periyodik gürültü (dikişsiz): akış yönünde uzatılmış damarlar
                    float n = 0;
                    for (int o = 0; o < 3; o++)
                    {
                        float f = 2 << o;
                        n += (Mathf.Sin((u * f + Mathf.Sin(v * Mathf.PI * 2 * f) * 0.15f) * Mathf.PI * 2) * 0.5f + 0.5f) / (o + 1.5f);
                    }
                    float g = Mathf.Lerp(0.55f, 1.15f, n * 0.75f);
                    px[y * N + x] = new Color(g, g, g, Mathf.Clamp01(n - 0.35f));
                }
            flowTex.SetPixels(px); flowTex.Apply();
            return flowTex;
        }

        void Update()
        {
            // Akış: dokular yönünde kayar
            if (water) { var o = new Vector2(0, -Time.time * 0.12f); water.mainTextureOffset = o; if (water.HasProperty("_BaseMap")) water.SetTextureOffset("_BaseMap", o); if (water.HasProperty("_EmissionMap")) water.SetTextureOffset("_EmissionMap", o); }
            if (foam) foam.mainTextureOffset = new Vector2(Time.time * 0.02f, -Time.time * 0.3f);
            var h = Hero.I;
            if (h == null || h.unit.Dead) return;
            var p = h.unit.Pos;
            if (InGap(p, -0.2f)) return;   // köprü üstü güvenli
            var ab = (b - a).Flat(); float t = Mathf.Clamp01(Vector3.Dot((p - a).Flat(), ab) / ab.sqrMagnitude);
            float d = KS.FlatDist(p, a + ab * t);
            tick -= Time.deltaTime;
            if (d < width / 2f + 1.2f && tick <= 0)
            {
                tick = 0.6f;
                h.unit.TakeDamage(6f, null);
                FloatingText.Show(p + Vector3.up * 2.2f, "Poison!", new Color(0.5f, 1f, 0.3f), 0.8f);
            }
        }
    }

    /// <summary>
    /// Dere üstündeki tahta köprü. Tripo modeli varsa (Props/WoodBridge) o, yoksa koddan tahtalar + korkuluk.
    /// Collapse(): tahtalar kırılıp zehirli dereye düşer ve batar, geçiş kapanır.
    /// </summary>
    public class CreekBridge : MonoBehaviour
    {
        public static readonly List<CreekBridge> All = new List<CreekBridge>();
        PoisonCreek creek;
        float length; bool isModel; bool broken;
        void OnDestroy() { All.Remove(this); }

        /// <summary>Köprü üstündeyse güverte yüksekliği (yukarıdan ışınla, en alçak yüzey = güverte; korkuluk değil).</summary>
        public static bool DeckHeight(Vector3 p, out float h)
        {
            h = 0;
            foreach (var br in All)
            {
                if (br == null || br.broken) continue;
                if (Mathf.Abs(p.x - br.transform.position.x) > 2.2f || Mathf.Abs(p.z - br.transform.position.z) > br.length / 2f + 0.3f) continue;
                float best = float.MaxValue;
                foreach (var hit in Physics.RaycastAll(new Vector3(p.x, 6f, p.z), Vector3.down, 8f))
                    if (hit.collider.GetComponentInParent<CreekBridge>() == br && hit.point.y > -0.3f) best = Mathf.Min(best, hit.point.y);
                if (best < float.MaxValue) { h = best; return true; }
            }
            return false;
        }
        readonly List<Transform> pieces = new List<Transform>();

        public static CreekBridge Create(Transform parent, PoisonCreek creek, Vector3 center, float length, float width, bool small = false)
        {
            var go = new GameObject(small ? "YayaKoprusu" : "Kopru");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var br = go.AddComponent<CreekBridge>(); br.creek = creek; br.length = length;
            var model = Props.Fit(small ? "FootBridge" : "WoodBridge", go.transform, center, 0, small ? 1.2f : 1.8f);
            bool narrowed = false;
            if (model == null && small) { model = Props.Fit("WoodBridge", go.transform, center, 0, 1.4f); narrowed = model != null; }
            if (model != null)
            {
                // Modeli dereye dik olacak şekilde boyutlandır: en uzun kenar = köprü boyu
                var bb = Props.BoundsOf(model);
                if (bb.size.x > bb.size.z) model.transform.rotation = Quaternion.Euler(0, 90, 0) * model.transform.rotation;
                bb = Props.BoundsOf(model);
                float s = length / Mathf.Max(0.01f, Mathf.Max(bb.size.x, bb.size.z));
                model.transform.localScale *= s;
                if (narrowed) { var ls = model.transform.localScale; model.transform.localScale = new Vector3(ls.x * 0.6f, ls.y * 0.8f, ls.z); }   // dar, alçak yaya köprüsü
                br.pieces.Add(model.transform);
                br.isModel = true;
                foreach (var mf in model.GetComponentsInChildren<MeshFilter>())
                    if (mf.sharedMesh != null) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; }
                All.Add(br);
                return br;
            }
            var wood = Mat.Lit(KS.Hex("7a5434"), 0f, 0.25f);
            var dark = Mat.Lit(KS.Hex("4a3020"), 0f, 0.2f);
            int n = Mathf.CeilToInt(length / 0.45f);
            for (int i = 0; i < n; i++)
            {
                float z = -length / 2f + (i + 0.5f) * length / n;
                float arch = Mathf.Sin((i + 0.5f) / n * Mathf.PI) * 0.35f;
                br.pieces.Add(KS.Part(go.transform, KS.Cube, i % 3 == 0 ? dark : wood, new Vector3(Random.Range(-0.05f, 0.05f), 0.12f + arch, z), new Vector3(width, 0.1f, length / n * 0.9f), new Vector3(0, Random.Range(-3f, 3f), 0)).transform);
            }
            foreach (var sx in new[] { -1f, 1f })
            {
                for (int i = 0; i <= 4; i++)
                {
                    float z = -length / 2f + i * length / 4f;
                    float arch = Mathf.Sin(i / 4f * Mathf.PI) * 0.35f;
                    br.pieces.Add(KS.Part(go.transform, KS.Cylinder, dark, new Vector3(sx * width / 2f, 0.55f + arch, z), new Vector3(0.12f, 0.45f, 0.12f)).transform);
                }
                br.pieces.Add(KS.Part(go.transform, KS.Cube, wood, new Vector3(sx * width / 2f, 1f + 0.25f, 0), new Vector3(0.1f, 0.1f, length), new Vector3(0, 0, 0)).transform);
            }
            return br;
        }

        GameObject barricade; World.Obstacle barObs;
        /// <summary>Fareler köprüyü kazıklı kütük ve sandıklarla kapatmış: geçilmez.</summary>
        public void AddBarricade()
        {
            barricade = new GameObject("FareBarikati");
            barricade.transform.SetParent(transform, false);
            var wood = Mat.Lit(KS.Hex("5a3a22"), 0f, 0.2f); var crate = Mat.Lit(KS.Hex("8a6436"), 0f, 0.25f);
            var cloth = Mat.Lit(KS.Hex("5b2a7a"), 0f, 0.3f);
            for (int i = 0; i < 3; i++)
                KS.Part(barricade.transform, KS.Cylinder, wood, new Vector3(0, 0.45f + i * 0.35f, -0.3f + i * 0.1f), new Vector3(0.28f, 1.3f, 0.28f), new Vector3(0, 0, 90 + Random.Range(-8, 8)));
            for (int i = -2; i <= 2; i++)
                KS.Part(barricade.transform, KS.Cylinder, wood, new Vector3(i * 0.45f, 0.9f, 0.15f), new Vector3(0.1f, 0.6f, 0.1f), new Vector3(35, 0, Random.Range(-10, 10)));   // sivri kazıklar
            KS.Part(barricade.transform, KS.Cube, crate, new Vector3(-0.8f, 0.45f, 0.6f), Vector3.one * 0.7f, new Vector3(0, 20, 0));
            KS.Part(barricade.transform, KS.Cube, crate, new Vector3(0.7f, 0.4f, 0.7f), Vector3.one * 0.6f, new Vector3(0, -15, 0));
            KS.Part(barricade.transform, KS.Cube, cloth, new Vector3(0, 1.5f, 0.1f), new Vector3(0.9f, 0.6f, 0.03f));   // mor fare sancağı
            barObs = World.Add(transform.position, 1.4f, this);
        }

        /// <summary>Kutsal ışık köprü çevresindeki zehri arındırır: dere üstünde parıldayan altın su, sıcak ışık, yükselen zerreler.</summary>
        public void Purify(float radius)
        {
            var gold = new Color(1f, 0.85f, 0.4f);
            var m = Mat.FxAdd(new Color(1f, 0.82f, 0.35f, 0.75f), Tex.SoftDot());
            var patch = KS.Part(transform, KS.Quad, m, new Vector3(0, 0.12f, 0), new Vector3(radius * 2.4f, radius * 2f, 1), new Vector3(90, 0, 0), shadows: false, name: "altinSu");
            patch.AddComponent<PurifyGlow>();
            var l = new GameObject("kutsalIsik").AddComponent<Light>();
            l.transform.SetParent(transform, false); l.transform.localPosition = Vector3.up * 2f;
            l.type = LightType.Point; l.color = gold; l.range = radius * 2.5f; l.intensity = 2.2f; l.shadows = LightShadows.None;
            Fx.Loop(transform, Vector3.up * 0.2f, gold, 16, radius * 0.6f, 0.1f, 1.8f, -0.8f, 1f, true);
        }

        /// <summary>Barikat altın ışıkta erir: parçalar küçülüp yükselir, kıvılcımlar saçar; engel kalkar.</summary>
        public void DissolveBarricade()
        {
            if (barObs != null) World.Obstacles.Remove(barObs);
            if (barricade == null) return;
            foreach (Transform c in barricade.transform) c.gameObject.AddComponent<MeltAway>();
            Destroy(barricade, 2.2f);
        }

        /// <summary>Barikat parçalanır: parçalar savrulur, engel kalkar.</summary>
        public void BreakBarricade()
        {
            if (barObs != null) World.Obstacles.Remove(barObs);
            if (barricade == null) return;
            foreach (Transform c in barricade.transform) c.gameObject.AddComponent<FlyAway>();
            Destroy(barricade, 2.5f);
        }

        /// <summary>Kıyılarda kopuk köprü uçları: kısa, kırık uzunlukta, dereye doğru aşağı eğik tahtalar + direkler.</summary>
        void Stubs(Vector3 c)
        {
            var wood = Mat.Lit(KS.Hex("7a5434"), 0f, 0.25f); var dark = Mat.Lit(KS.Hex("4a3020"), 0f, 0.2f);
            foreach (var end in new[] { -1f, 1f })
            {
                var basePos = c + new Vector3(0, 0, end * (length / 2f - 0.3f));
                for (int i = 0; i < 6; i++)
                {
                    float x = -1.1f + i * 0.44f;
                    float l = Random.Range(0.6f, 1.5f);   // kırık, düzensiz boylar
                    var pos = basePos + new Vector3(x, 0.15f - l * 0.25f, -end * l * 0.45f);
                    KS.Part(transform.parent, KS.Cube, i % 3 == 0 ? dark : wood, pos - transform.parent.position, new Vector3(0.38f, 0.08f, l), new Vector3(end * -22f + Random.Range(-6, 6), Random.Range(-10, 10), Random.Range(-8, 8)));
                }
                foreach (var sx in new[] { -1.3f, 1.3f })
                    KS.Part(transform.parent, KS.Cylinder, dark, basePos + new Vector3(sx, 0.35f, 0) - transform.parent.position, new Vector3(0.16f, 0.4f, 0.16f), new Vector3(Random.Range(-15, 15), 0, Random.Range(-15, 15)));
            }
        }

        /// <summary>Kırık tahtalar dere boyunca yüzer, ağır ağır akar ve sallanır.</summary>
        void Debris(Vector3 c)
        {
            var wood = Mat.Lit(KS.Hex("6e4a2c"), 0f, 0.25f);
            for (int i = 0; i < 9; i++)
            {
                var pl = KS.Part(transform.parent, KS.Cube, wood, c - transform.parent.position + new Vector3(Random.Range(-length / 2f, length / 2f), 0.08f, Random.Range(-1.2f, 1.2f)),
                    new Vector3(Random.Range(0.7f, 1.4f), 0.08f, 0.28f), new Vector3(Random.Range(-8, 8), Random.Range(0, 360), Random.Range(-8, 8)));
                pl.AddComponent<FloatingPlank>();
            }
        }

        /// <summary>Köprü çöker: parçalar savrulup dereye düşer ve batar, aralık engellenir.</summary>
        public IEnumerator Collapse()
        {
            this.broken = true;
            creek?.CloseGapAt(transform.position.x);
            var green = new Color(0.5f, 1f, 0.3f);
            Fx.Burst(transform.position + Vector3.up * 0.6f, KS.Hex("8a6a40"), 40, 6f, 0.25f, 1f, 3f, false, 0.6f);
            Fx.Burst(transform.position + Vector3.up * 0.3f, green, 40, 5f, 0.3f, 0.9f, 2f, true, 0.4f);
            CameraRig.I?.Shake(0.4f, 0.7f);
            AudioFX.Play("slam", 0.9f);
            if (isModel && pieces.Count > 0 && pieces[0])
            {
                var m = pieces[0]; var p0 = m.position; var r0 = m.rotation;
                for (float k = 0; k < 0.35f; k += Time.deltaTime) { m.position = p0 + Random.insideUnitSphere * 0.08f; yield return null; }   // çatırdama
                float tilt = Random.value < 0.5f ? -1f : 1f;
                for (float k = 0; k < 1f; k += Time.deltaTime / 1.3f)
                {
                    float e = k * k;
                    m.position = p0 + Vector3.down * 1.6f * e;
                    m.rotation = Quaternion.Euler(18f * tilt * e, 0, 10f * tilt * e) * r0;
                    if (Random.value < 0.15f) Fx.Burst(p0 + new Vector3(Random.Range(-1.5f, 1.5f), 0, Random.Range(-length / 2f, length / 2f)), green, 8, 3f, 0.2f, 0.6f, 1.5f, true);
                    yield return null;
                }
                for (int i = 0; i < 6; i++) Fx.Burst(p0 + new Vector3(Random.Range(-1.5f, 1.5f), 0, Random.Range(-2f, 2f)), green, 12, 3.5f, 0.25f, 0.7f, 1.8f, true);
                // Üstten bakınca da yıkık okunsun: köprü tamamen kaybolur, iki kıyıda kopuk, aşağı sarkan tahta uçları kalır,
                // ortada zehirli su görünür (Tripo kırık köprü modeli üstten sağlam köprü gibi göründüğü için kullanılmıyor)
                m.gameObject.SetActive(false);
                Stubs(p0);
                Debris(p0);
                yield break;
            }
            var vel = new List<Vector3>(); var spin = new List<Vector3>();
            foreach (var p in pieces) { vel.Add(new Vector3(Random.Range(-2f, 2f), Random.Range(2f, 5f), Random.Range(-2f, 2f))); spin.Add(Random.insideUnitSphere * 360f); }
            float t = 0;
            while (t < 2.2f)
            {
                t += Time.deltaTime;
                for (int i = 0; i < pieces.Count; i++)
                {
                    if (!pieces[i]) continue;
                    vel[i] += Vector3.down * 12f * Time.deltaTime;
                    var pos = pieces[i].position + vel[i] * Time.deltaTime;
                    if (pos.y < -0.15f) { vel[i] *= 0.2f; pos.y = Mathf.Max(pos.y, -1.5f); if (Random.value < 0.02f) Fx.Burst(pos, green, 6, 2f, 0.15f, 0.5f, 1f, true); }   // zehirde batar
                    pieces[i].position = pos;
                    pieces[i].Rotate(spin[i] * Time.deltaTime * (pos.y < 0 ? 0.2f : 1f), Space.World);
                }
                yield return null;
            }
            foreach (var p in pieces) if (p) p.gameObject.SetActive(p.position.y > -0.6f);   // batanlar kaybolur, kıyıda kalan kırık tahtalar durur
            // Tripo kırık köprü kalıntısı varsa (Props/BrokenBridge): iki kıyıda kopuk uçlar, ortası dereye çökmüş
            var broken = Props.Fit("BrokenBridge", transform.parent, transform.position, 0, 1.6f);
            if (broken != null)
            {
                foreach (var p in pieces) if (p) p.gameObject.SetActive(false);
                var bb = Props.BoundsOf(broken);
                if (bb.size.x > bb.size.z) broken.transform.rotation = Quaternion.Euler(0, 90, 0) * broken.transform.rotation;
                bb = Props.BoundsOf(broken);
                broken.transform.localScale *= length / Mathf.Max(0.01f, Mathf.Max(bb.size.x, bb.size.z));
                Fx.Burst(transform.position, green, 20, 3f, 0.25f, 0.8f, 1.5f, true);
            }
        }
    }
}


namespace KediSovalye
{
    public class MeltAway : UnityEngine.MonoBehaviour
    {
        float t; UnityEngine.Vector3 s0;
        void Start() { s0 = transform.localScale; t = -UnityEngine.Random.value * 0.4f; }
        void Update()
        {
            t += UnityEngine.Time.deltaTime;
            if (t < 0) return;
            float k = UnityEngine.Mathf.Clamp01(t / 1.4f);
            transform.localScale = s0 * (1f - k);
            transform.position += UnityEngine.Vector3.up * 0.8f * UnityEngine.Time.deltaTime;
            if (UnityEngine.Random.value < 0.2f) Fx.Burst(transform.position, new UnityEngine.Color(1f, 0.85f, 0.4f), 3, 1.2f, 0.1f, 0.8f, -0.8f, true);
        }
    }

    public class PurifyGlow : UnityEngine.MonoBehaviour
    {
        float t; UnityEngine.Vector3 s0;
        void Start() { s0 = transform.localScale; transform.localScale = UnityEngine.Vector3.zero; }
        void Update()
        {
            t += UnityEngine.Time.deltaTime;
            float grow = UnityEngine.Mathf.Clamp01(t / 1.2f);
            transform.localScale = s0 * grow * (1f + 0.04f * UnityEngine.Mathf.Sin(t * 2.5f));
        }
    }

    public class FlyAway : UnityEngine.MonoBehaviour
    {
        UnityEngine.Vector3 v, spin;
        void Start() { v = new UnityEngine.Vector3(UnityEngine.Random.Range(-4f, 4f), UnityEngine.Random.Range(4f, 8f), UnityEngine.Random.Range(2f, 7f)); spin = UnityEngine.Random.insideUnitSphere * 600f; }
        void Update() { v += UnityEngine.Vector3.down * 14f * UnityEngine.Time.deltaTime; transform.position += v * UnityEngine.Time.deltaTime; transform.Rotate(spin * UnityEngine.Time.deltaTime); }
    }

    public class FloatingPlank : UnityEngine.MonoBehaviour
    {
        float t, speed; UnityEngine.Vector3 home;
        void Start() { home = transform.position; t = UnityEngine.Random.value * 10f; speed = UnityEngine.Random.Range(0.15f, 0.35f) * (UnityEngine.Random.value < 0.5f ? 1 : -1); }
        void Update()
        {
            t += UnityEngine.Time.deltaTime;
            float drift = UnityEngine.Mathf.PingPong(t * speed, 3f) - 1.5f;   // akıntıda gidip gelir (dere boyunca, x)
            transform.position = home + new UnityEngine.Vector3(drift, UnityEngine.Mathf.Sin(t * 2f) * 0.04f, 0);
            transform.Rotate(0, speed * 20f * UnityEngine.Time.deltaTime, 0, UnityEngine.Space.World);
        }
    }
}


namespace KediSovalye
{
    /// <summary>Köprüdeki karakter güverte yüksekliğinde yürür (suyun içinden geçiyormuş gibi görünmesin); inince yere döner.</summary>
    public class BridgeWalker : UnityEngine.MonoBehaviour
    {
        float y;
        void LateUpdate()
        {
            var p = transform.position;
            float target = CreekBridge.DeckHeight(p, out var h) ? h : 0f;
            y = UnityEngine.Mathf.MoveTowards(y, target, UnityEngine.Time.deltaTime * 4f);
            transform.position = new UnityEngine.Vector3(p.x, y, p.z);
        }
    }
}
