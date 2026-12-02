using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Kuşanılan özel ekipmanı karakterin üstünde gösterir (Tripo modelleri, kemiklere takılı):
    /// Boynuzlu Savaş Miğferi → kafa, Yemin Bekçisi Zırhı → göğüs, Ayadım Çizmeleri → iki ayak.
    /// Efsanevi parçalar nadirlik renginde parlar. Diğer eşyalar sadece stat verir.
    /// Ayar: aşağıdaki tablodaki boy oranı (karakter boyuna göre), yükseklik ofseti ve dönüş.
    /// </summary>
    public class AuraPulse : MonoBehaviour
    {
        Light l; float baseI, t;
        public void Init(Light light, float intensity) { l = light; baseI = intensity; t = Random.value * 6f; }
        void Update() { t += Time.deltaTime; if (l) l.intensity = baseI * (0.75f + 0.25f * Mathf.Sin(t * 3f)); }
    }

    public class GearVisuals : MonoBehaviour
    {
        class Piece
        {
            public string item, model, bone; public float size, up, fwd, yaw; public bool glow;
        }

        // item: eşya kimliği, model: Resources/Props/{model}, size: karakter boyuna oranla parça boyu,
        // up/fwd: karakter boyuna oranla kemikten kaydırma, yaw: modelin yön düzeltmesi (derece)
        static readonly Piece[] Pieces =
        {
            new Piece { item = "h_horned",     model = "Gear_Helm",  bone = "Head",      size = 0.62f, up = 0.19f, fwd = 0.02f, yaw = 0f,   glow = true },   // berserker kurt miğferi: ağzı +Z (öne), boynuzlarla başı sarar
            new Piece { item = "a_oath",       model = "Gear_Armor", bone = "Spine2",    size = 0.56f, up = -0.03f, fwd = 0.02f, yaw = 180f, glow = true },
            new Piece { item = "b_moonstride", model = "Gear_BootL", bone = "LeftFoot",  size = 0.23f, up = -0.03f, fwd = 0.02f, yaw = 180f, glow = true },
            new Piece { item = "b_moonstride", model = "Gear_BootR", bone = "RightFoot", size = 0.23f, up = -0.03f, fwd = 0.02f, yaw = 180f, glow = true },
        };

        // Aldric (insan oranları, ~2.3 m): aynı parçalar, kafasına/gövdesine göre ölçü
        static readonly Piece[] AldricPieces =
        {
            new Piece { item = "h_horned",     model = "Gear_Helm",  bone = "Head",      size = 0.205f, up = 0.06f, fwd = 0.01f, yaw = 0f,   glow = true },
            new Piece { item = "a_oath",       model = "Gear_Armor", bone = "Spine2",    size = 0.30f, up = 0.0f,   fwd = 0.02f, yaw = 180f, glow = true },
            new Piece { item = "b_moonstride", model = "Gear_BootL", bone = "LeftFoot",  size = 0.13f, up = 0.0f,   fwd = 0.02f, yaw = 180f, glow = true },
            new Piece { item = "b_moonstride", model = "Gear_BootR", bone = "RightFoot", size = 0.13f, up = 0.0f,   fwd = 0.02f, yaw = 180f, glow = true },
        };
        bool forAldric;
        // Ekipmanı sadece Aldric giyer: eski kayıtta kediye kuşanılı kalan zırh/miğfer kedide görünmesin
        // (kullanıcı, 2.12 gece: "kafasındaki ne" — kedinin kafasında kurt miğferi, sırtında ejder zırhı çıkıyordu)
        bool Wears(string id) => forAldric ? Gear.IsOnAldric(id) : !Gear.OnlyAldricWearsGear && Gear.IsEquipped(id);

        readonly List<GameObject> spawned = new List<GameObject>();
        float charHeight;

        public static void Refresh(GameObject character) => Refresh(character, false);
        /// <summary>aldric: Aldric'e takılan eşyalar (SaveData.aldricGear) ve insan ölçüleri.</summary>
        public static void Refresh(GameObject character, bool aldric)
        {
            if (character == null) return;
            var gv = character.GetComponent<GearVisuals>() ?? character.AddComponent<GearVisuals>();
            gv.forAldric = aldric;
            gv.Rebuild();
        }

        void Rebuild()
        {
            foreach (var g in spawned) if (g) Destroy(g);
            spawned.Clear();
            if (charHeight <= 0f)
            {
                // Sadece karakterin kendi gövdesi (ışık sütunu, parçacık, iz, kılıç efekti boyu büyütmesin: zırh devleşiyordu)
                Bounds b = default; bool any = false;
                foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>())
                { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                if (!any) { b = Props.BoundsOf(gameObject); }
                charHeight = Mathf.Clamp(b.size.y > 0.1f ? b.size.y / Mathf.Max(0.01f, transform.lossyScale.y) : 1.4f, 1.0f, 3.2f);
            }
            foreach (var p in forAldric ? AldricPieces : Pieces)
            {
                if (!Wears(p.item)) continue;
                var bone = Models.FindDeep(transform, "mixamorig:" + p.bone) ?? Models.FindDeep(transform, p.bone);
                if (bone == null) continue;
                var prefab = Resources.Load<GameObject>("Props/" + p.model);
                if (prefab == null) continue;
                var go = Instantiate(prefab);
                go.name = "Ekipman_" + p.model;
                Models.ApplyTextures(go, p.model);
                foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
                // Boyutlandır: en uzun kenar = karakter boyu × oran
                var bb = Props.BoundsOf(go);
                float longest = Mathf.Max(bb.size.x, Mathf.Max(bb.size.y, bb.size.z));
                if (longest > 0.0001f) go.transform.localScale *= charHeight * p.size / longest;
                // Kemiğe tak: karakterin yönüne bakacak şekilde, sonra kemikle birlikte hareket eder
                var holder = new GameObject("tutucu_" + p.model).transform;
                holder.SetParent(bone, false);
                holder.position = bone.position + transform.up * charHeight * p.up + transform.forward * charHeight * p.fwd;
                holder.rotation = transform.rotation * Quaternion.Euler(0, p.yaw, 0);
                var worldScale = go.transform.localScale;   // hedef dünya ölçeği (yukarıda karakter boyuna göre hesaplandı)
                go.transform.SetParent(holder, false);
                // Kemiğin kendi ölçeği (FBX birim çevirisi) eşyayı büyütmesin: dünya boyutu korunur
                go.transform.localScale = worldScale / Mathf.Max(0.0001f, holder.lossyScale.x);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                // Modeli tutucunun merkezine ortala
                bb = Props.BoundsOf(go);
                go.transform.position += holder.position - bb.center;
                if (p.glow) Glow(go, Items.RarityColor(Gear.Get(p.item).rarity));
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                spawned.Add(holder.gameObject);
            }
            // Modeli olmayan destansı/efsanevi eşyalar: takıldığı yerde parıltı (zırh → göğüs ışıldar, miğfer → baş, ...)
            foreach (var g in forAldric ? Gear.AldricEquipped() : Gear.Equipped())
            {
                if (g.rarity < Rarity.Destansi) continue;
                bool hasModel = false; foreach (var p in forAldric ? AldricPieces : Pieces) if (p.item == g.id) hasModel = true;
                if (hasModel) continue;
                string[] bones = g.slot switch
                {
                    GearSlot.Helm => new[] { "Head" }, GearSlot.Armor => new[] { "Spine2" }, GearSlot.Amulet => new[] { "Neck" },
                    GearSlot.Ring => new[] { "RightHand" }, _ => new[] { "LeftFoot", "RightFoot" }
                };
                foreach (var bn in bones)
                {
                    var bone = Models.FindDeep(transform, "mixamorig:" + bn) ?? Models.FindDeep(transform, bn);
                    if (bone == null) continue;
                    spawned.Add(Aura(bone, Items.RarityColor(g.rarity), g.rarity == Rarity.Efsanevi, g.slot == GearSlot.Armor ? 1.6f : 1f));
                }
            }
        }

        /// <summary>Kemiğe bağlı parıltı: nabız gibi atan ışık + yükselen kıvılcımlar. Efsanevide daha güçlü.</summary>
        GameObject Aura(Transform bone, Color c, bool legendary, float size)
        {
            var go = new GameObject("NadirlikParilti");
            go.transform.SetParent(bone, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.shadows = LightShadows.None;
            l.range = charHeight * (legendary ? 1.1f : 0.8f) * size;
            go.AddComponent<AuraPulse>().Init(l, legendary ? 1.6f : 0.9f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = 1.1f; main.startSpeed = 0.15f * charHeight;
            main.startSize = 0.05f * charHeight * (legendary ? 1.3f : 1f);
            main.startColor = new Color(c.r, c.g, c.b, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.05f; main.maxParticles = 60;
            var em = ps.emission; em.rateOverTime = (legendary ? 14f : 7f) * size;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.12f * charHeight * size;
            var col = ps.colorOverLifetime; col.enabled = true;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(c, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0, 1) });
            col.color = gr;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Mat.FxAdd(Color.white, Tex.SoftDot());
            ps.Play();
            return go;
        }

        static void Glow(GameObject go, Color c)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                foreach (var m in r.materials)
                {
                    if (!m.HasProperty("_EmissionColor")) continue;
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", c * 0.35f);
                }
            // Hafif nabız gibi atan ışık
            var l = new GameObject("parilti").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.type = LightType.Point; l.color = c; l.range = 1.6f; l.intensity = 0.8f; l.shadows = LightShadows.None;
        }
    }
}
