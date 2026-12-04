using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Karakter modelleri. Önce Resources/Models altında gerçek model (FBX/GLB prefab) arar;
    /// yoksa referans figüre göre koddan stilize 3D model kurar.
    /// </summary>
    public static class Models
    {
        public class CatOpts
        {
            public Color fur = KS.Hex("e08a3c");   // Turuncu tekir
            public bool elder;          // Elder Moonwhisker (cüppeli, asalı)
            public Material overrideMat; // Taş heykel vb.
            public string swordId = "patikoy";
            public bool bow = true;
        }

        static Material M(CatOpts o, Material m) => o != null && o.overrideMat != null ? o.overrideMat : m;

        // ---------------------------------------------------------------- Ortak parçalar
        static Transform Limb(Transform parent, string name, Vector3 pos, float len, float thick, Material mat, Material joint, bool boot = false)
        {
            var p = KS.Node(name, parent, pos);
            KS.Part(p, KS.Capsule, mat, new Vector3(0, -len * 0.25f, 0), new Vector3(thick, len * 0.28f, thick));
            KS.Part(p, KS.Sphere, joint, new Vector3(0, -len * 0.5f, thick * 0.25f), Vector3.one * thick * 0.95f);
            KS.Part(p, KS.Capsule, mat, new Vector3(0, -len * 0.72f, 0), new Vector3(thick * 0.92f, len * 0.25f, thick * 0.92f));
            if (boot)
                KS.Part(p, KS.Sphere, joint, new Vector3(0, -len * 0.94f, thick * 0.35f), new Vector3(thick * 1.1f, thick * 0.6f, thick * 1.55f));
            else
                KS.Part(p, KS.Sphere, joint, new Vector3(0, -len * 0.95f, 0), new Vector3(thick * 1.05f, thick * 0.95f, thick * 1.1f));
            return p;
        }

        static Cape AddCape(Transform parent, Rig rig, Vector3 pos, float wTop, float wBottom, float len, Material mat)
        {
            var go = new GameObject("Pelerin");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.layer = parent.gameObject.layer;
            var mesh = MeshGen.ClothGrid(6, 9, wTop, wBottom, len, out var basePos);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var c = go.AddComponent<Cape>();
            c.rig = rig; c.length = len;
            c.Init(mesh, basePos);
            return c;
        }

        // ---------------------------------------------------------------- Kılıç
        /// <summary>Kabza başlangıçta (0,0,0), ağız +Y yönünde.</summary>
        /// <summary>Kedi iki elde birer hançer taşır: kılıç modeli hançer boyuna küçülür, sol ele aynası; savaş dışında iki kalçada.</summary>
        public const float DaggerScale = 0.62f;   // detay görünsün
        public static void CatDaggers(Rig rig, Transform parent, SwordDef equipped, bool hipSheaths = false)
        {
            // Görünüm her zaman mor parlayan kavisli hançer (Models/Sword_dagger; kullanıcı 3.12: yeşil yerine mor, doku tonu da mor);
            // hasar/özellik kuşanılan kılıçtan gelir
            // Kullanıcı (6.12): "kedinin kullandığı silah bu olsun" — Meshy Crimson Wraithblade (kara bıçak, kızıl duman şeritleri).
            // Blender'da dikleştirildi (uç aşağıda, kabza yukarıda; Sword_dagger düzeni); kabza ortası tepeden %15.5'te.
            var d = Resources.Load<GameObject>("Models/Sword_wraith") != null
                ? new SwordDef { id = "wraith", name = equipped.name, rarity = equipped.rarity, bladeColor = KS.Hex("2a1418"), glow = KS.Hex("ff2a3a") * 1.1f,
                                 guardColor = KS.Hex("1a1a1a"), bladeLength = 1.0f, bladeWidth = 0.09f, modelGripFrac = 0.155f, modelHiltLength = 0.35f, flame = new Color(1f, 0.15f, 0.2f, 0.12f) }
                : Resources.Load<GameObject>("Models/Sword_dagger") != null
                ? new SwordDef { id = "dagger", name = equipped.name, rarity = equipped.rarity, bladeColor = KS.Hex("d6a8ff"), glow = KS.Hex("a15cff") * 1.25f,
                                 guardColor = KS.Hex("2a2a22"), bladeLength = 1.05f, bladeWidth = 0.09f, flame = new Color(0.66f, 0.38f, 1f, 0.18f) }   // alev hafif: bıçak işlemesi ve kabza görünsün
                : equipped;
            // Rogue tutuşu: hançerin ucu ileri bakar (kılıç modelinin +Y'si = bıçak yönü). Bağlama pozunda bir kez.
            if (rig.offhand == null && rig.weapon != null && rig.weapon.parent != null)
            {
                rig.weapon.rotation = Quaternion.LookRotation(-parent.up, parent.forward);
                rig.SetWeaponHome(rig.weapon.parent);
            }
            BuildSword(rig.weapon, d, DaggerScale);
            var inst = rig.model;
            if (rig.offhand == null && inst != null)
            {
                var lh = FindDeep(inst, "mixamorig:LeftHand") ?? FindDeep(inst, "LeftHand");
                var hips = FindDeep(inst, "mixamorig:Spine2") ?? FindDeep(inst, "Spine2") ?? FindDeep(inst, "mixamorig:Hips") ?? FindDeep(inst, "Hips");
                if (lh != null && hips != null)
                {
                    float sc(Transform t) => 1f / Mathf.Max(0.0001f, t.lossyScale.y);
                    var off = new GameObject("SolHancerSoketi").transform;
                    off.position = lh.position;
                    off.rotation = Quaternion.LookRotation(-parent.up, parent.forward);   // sol hançerin de ucu ileri
                    off.SetParent(lh, true); off.localScale = Vector3.one * sc(lh);
                    // Sırt yuvaları: iki hançer sırtta çapraz (X), kabzalar omuzların üstünde, bıçaklar aşağıda;
                    // pelerinin dışında kalsın diye biraz geride
                    float h = 1.75f;
                    Transform Hip(float side)
                    {
                        var t = new GameObject(side > 0 ? "SagSirt" : "SolSirt").transform;
                        // Üst sırtta çapraz, kabza omzun üstünde; zırhın/gövdenin içine gömülmesin diye sırttan boşluklu
                        // (yakın çekimde bıçak işlemesi ve kabza görünsün)
                        t.position = hips.position - parent.forward * (h * 0.1f + CatBackGap) + parent.up * 0.24f + parent.right * 0.17f * side;   // kabza sağ omzun üstünde dışarıda (bel hizasına sarkıyordu, bacaklarda kayboluyordu)
                        t.rotation = parent.rotation * Quaternion.Euler(10f, 0, 180f - side * 42f);   // bıçak sırtın üstünden sol aşağıya çapraz
                        t.SetParent(hips, true); t.localScale = Vector3.one * sc(hips);
                        return t;
                    }
                    // Biri sırtta çapraz (kabza sağ omuzda), öbürü sağ belde: birbirini kapatmasın, ikisi de belli olsun
                    var pelvis = FindDeep(inst, "mixamorig:Hips") ?? FindDeep(inst, "Hips") ?? hips;
                    if (hipSheaths)
                    {
                        // Yeni Purrcival: modelin iki yanındaki kalça kınları. Kabza yukarıda-önde, bıçak aşağı-geriye.
                        Transform Sheath(float side)
                        {
                            var t = new GameObject(side > 0 ? "SagKin" : "SolKin").transform;
                            t.position = pelvis.position + parent.right * side * h * 0.125f + parent.forward * h * 0.015f - parent.up * h * 0.035f;
                            t.rotation = parent.rotation * Quaternion.Euler(-18f, 0, 180f - side * 12f);
                            t.SetParent(pelvis, true); t.localScale = Vector3.one * sc(pelvis);
                            return t;
                        }
                        rig.backSocket = Sheath(1f);         // sağ el hançeri → sağ kalça
                        rig.SetOffhand(off, Sheath(-1f));    // sol el hançeri → sol kalça
                        goto socketsDone;
                    }
                    rig.backSocket = Hip(1f);
                    var belt = new GameObject("SagBel").transform;
                    belt.position = pelvis.position + parent.right * h * 0.11f - parent.forward * h * 0.02f + parent.up * h * 0.02f;
                    belt.rotation = parent.rotation * Quaternion.Euler(-15f, 0, 170f);   // kabza yukarıda, ağız aşağı-geriye
                    belt.SetParent(pelvis, true); belt.localScale = Vector3.one * sc(pelvis);
                    rig.SetOffhand(off, belt);
                    socketsDone:;
                }
            }
            if (rig.offhand != null) BuildSword(rig.offhand, d, DaggerScale);
            rig.dualWield = rig.offhand != null;   // vuruşlar sırayla sağ / sol hançer (aynalı poz)
            // Hançer ışığı: iki ayrı güçlü nokta ışığı kediyi ve zemini yeşile boyuyordu → tek, zayıf ışık
            foreach (var lg in rig.weapon.GetComponentsInChildren<Light>(true)) { lg.intensity = 0.55f; lg.range = 1.8f; }
            if (rig.offhand != null) foreach (var lg in rig.offhand.GetComponentsInChildren<Light>(true)) Object.Destroy(lg.gameObject);
            // Savuruş izi: her hançerin ucunda, kılıç renginde; sadece saldırırken çizilir
            var c = d.glow.maxColorComponent > 0.3f ? d.glow / d.glow.maxColorComponent : d.RarityColor;
            foreach (var p in new[] { rig.weapon, rig.offhand })
            {
                if (p == null) continue;
                var tip = new GameObject("iz").transform;
                tip.SetParent(p, false);
                tip.localPosition = Vector3.up * (d.bladeLength * 0.55f) * DaggerScale / Mathf.Max(0.0001f, p.lossyScale.y) * p.lossyScale.y;
                var tr = tip.gameObject.AddComponent<TrailRenderer>();
                tr.time = 0.16f; tr.minVertexDistance = 0.02f;
                tr.widthCurve = new AnimationCurve(new Keyframe(0, 0.09f), new Keyframe(1, 0f));
                tr.material = Mat.FxAdd(new Color(c.r, c.g, c.b, 0.7f));
                tr.colorGradient = new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(c, 1) }, alphaKeys = new[] { new GradientAlphaKey(0.8f, 0), new GradientAlphaKey(0f, 1) } };
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tr.emitting = false;
                var st = tip.gameObject.AddComponent<SwingTrail>(); st.rig = rig; st.left = p == rig.offhand;
            }
        }

        public static Transform BuildSword(Transform pivot, SwordDef d, float s = 1f, Material over = null)
        {
            for (int i = pivot.childCount - 1; i >= 0; i--) Object.Destroy(pivot.GetChild(i).gameObject);
            var root = KS.Node("Kilic_" + d.id, pivot, Vector3.zero);
            root.localScale = Vector3.one * s;
            // Tripo modeli varsa (Resources/Models/Sword_{id}) onu kullan
            var customSword = over == null ? Resources.Load<GameObject>("Models/Sword_" + d.id) : null;
            if (customSword != null)
            {
                PlaceCustomSword(root, customSword, d);
                AddSwordEffects(root, d);
                return root;
            }
            var steel = over ?? Mat.Lit(d.bladeColor, 0.9f, 0.82f, d.glow);
            var guard = over ?? Mat.Lit(d.guardColor, 0.35f, 0.5f);
            var grip = over ?? Mat.Lit(Pal.Leather, 0f, 0.3f);
            KS.Part(root, KS.Cylinder, grip, new Vector3(0, -0.02f, 0), new Vector3(0.045f, 0.12f, 0.045f), name: "kabza");
            KS.Part(root, KS.Sphere, guard, new Vector3(0, -0.15f, 0), Vector3.one * 0.07f, name: "topuz");
            if (d.id == "patikoy" && over == null)
            {
                // Topuza ve balçağın ortasına kazınmış pati izi
                var engrave = Mat.Lit(d.guardColor * 0.45f, 0.6f, 0.3f);
                foreach (var (y, z, ps) in new[] { (-0.15f, 0.033f, 0.6f), (0.11f, 0.029f, 0.75f) })
                {
                    KS.Part(root, KS.Sphere, engrave, new Vector3(0, y - 0.006f * ps, z), new Vector3(0.026f, 0.022f, 0.008f) * ps, shadows: false);
                    for (int i = 0; i < 4; i++)
                        KS.Part(root, KS.Sphere, engrave, new Vector3((i - 1.5f) * 0.012f * ps, y + (0.016f + (i == 1 || i == 2 ? 0.004f : 0f)) * ps, z), new Vector3(0.009f, 0.011f, 0.006f) * ps, shadows: false);
                }
            }
            KS.Part(root, KS.Cube, guard, new Vector3(0, 0.11f, 0), new Vector3(0.42f, 0.04f, 0.055f), name: "balcak");
            KS.Part(root, KS.Sphere, guard, new Vector3(0.21f, 0.11f, 0), new Vector3(0.05f, 0.06f, 0.06f));
            KS.Part(root, KS.Sphere, guard, new Vector3(-0.21f, 0.11f, 0), new Vector3(0.05f, 0.06f, 0.06f));
            var blade = KS.Part(root, MeshGen.Blade(d.bladeLength, d.bladeWidth, 0.022f * d.bladeWidth / 0.085f), steel, new Vector3(0, 0.13f, 0), Vector3.one, name: "agiz");
            if (d.bladeWidth > 0.1f && over == null)
            {
                // Büyük kılıç: hilal şeklinde balçak + ay taşı
                foreach (var sx in new[] { -1f, 1f })
                    KS.Part(root, MeshGen.Torus(0.13f, 0.025f), guard, new Vector3(0.2f * sx, 0.17f, 0), Vector3.one, new Vector3(90, 0, 0));
                KS.Part(root, KS.Sphere, Mat.Lit(KS.Hex("bfe4ff"), 0.1f, 0.95f, d.glow), new Vector3(0, 0.12f, 0.03f), new Vector3(0.11f, 0.11f, 0.06f), shadows: false);
                KS.Part(root, KS.Cylinder, Mat.Lit(KS.Hex("1f3a8a"), 0.1f, 0.4f), new Vector3(0, -0.1f, 0), new Vector3(0.05f, 0.12f, 0.05f));
            }
            if (d.flame.a > 0 && over == null)
            {
                // Ağız boyunca yükselen mavi alevler
                var ps = Fx.Loop(root, new Vector3(0, 0.13f + d.bladeLength * 0.5f, 0), d.flame, 55, 0.5f, 0.22f, 0.55f, -0.6f, 0.05f, false, false);
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(d.bladeWidth, d.bladeLength * 0.9f, 0.02f);
                var ps2 = Fx.Loop(root, new Vector3(0, 0.13f + d.bladeLength * 0.5f, 0), Color.Lerp(d.flame, Color.white, 0.5f), 12, 0.9f, 0.08f, 0.9f, -0.5f, 0.05f, true, false);
                var sh2 = ps2.shape; sh2.shapeType = ParticleSystemShapeType.Box; sh2.scale = new Vector3(d.bladeWidth * 1.5f, d.bladeLength, 0.05f);
            }
            // Oluk (fuller)
            KS.Part(root, KS.Cube, over ?? Mat.Lit(d.bladeColor * 0.75f, 0.9f, 0.7f, d.glow * 0.6f), new Vector3(0, 0.13f + d.bladeLength * 0.38f, 0),
                new Vector3(0.018f, d.bladeLength * 0.7f, 0.024f));
            if (d.glow.maxColorComponent > 0.5f && over == null)
            {
                var lg = new GameObject("isik").AddComponent<Light>();
                lg.transform.SetParent(root, false);
                lg.transform.localPosition = new Vector3(0, 0.6f, 0);
                lg.type = LightType.Point;
                lg.color = d.glow.linear.maxColorComponent > 0 ? (d.glow / d.glow.maxColorComponent) : Color.white;
                lg.intensity = 1.6f;
                lg.range = 3f;
                lg.shadows = LightShadows.None;
            }
            blade.name = "agiz";
            return root;
        }

        /// <summary>
        /// Tripo kılıç modelini hizala: Tripo kılıçları ucu aşağıda, kabzası yukarıda gelir (yükseklik 0..1).
        /// Ters çevirip kabzayı pivot noktasına (ellerin tuttuğu yere) getiriyoruz.
        /// </summary>
        static void PlaceCustomSword(Transform root, GameObject prefab, SwordDef d)
        {
            var inst = Object.Instantiate(prefab, root);
            inst.name = "TripoKilic";
            ApplyTextures(inst, "Sword_" + d.id);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            var rends = inst.GetComponentsInChildren<Renderer>();
            if (rends.Length == 0) return;
            // Ölçüleri kılıcın kendi (yerel) uzayında hesapla: animasyon sırasında takılsa bile doğru çıkar
            var lb = LocalBounds(root, inst);
            float k = (d.bladeLength + d.modelHiltLength) / Mathf.Max(0.0001f, lb.size.y);
            inst.transform.localScale = Vector3.one * k;
            inst.transform.localRotation = d.modelTipDown ? Quaternion.Euler(0, 0, 180) : Quaternion.identity;
            lb = LocalBounds(root, inst);
            // Ters çevrildikten sonra kabza ucu altta (min.y), kılıç ucu üstte (max.y)
            var grip = new Vector3(lb.center.x, Mathf.Lerp(lb.min.y, lb.max.y, d.modelGripFrac), lb.center.z);
            inst.transform.localPosition -= grip;
            foreach (var r in rends)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.gameObject.layer = root.gameObject.layer;
            }
        }

        static Bounds LocalBounds(Transform root, GameObject inst)
        {
            bool any = false;
            var bb = new Bounds();
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = root.InverseTransformPoint(mf.transform.TransformPoint(c));
                    if (!any) { bb = new Bounds(p, Vector3.zero); any = true; } else bb.Encapsulate(p);
                }
            }
            return bb;
        }

        /// <summary>Işık + alev efektleri (hem prosedürel hem Tripo kılıçlarda).</summary>
        static void AddSwordEffects(Transform root, SwordDef d)
        {
            if (d.flame.a > 0)
            {
                float fy = 0.13f + d.bladeLength * 0.5f + d.fxShift, fl = d.bladeLength * d.fxLen;
                var ps = Fx.Loop(root, new Vector3(0, fy, 0), d.flame, 55, 0.5f, 0.22f, 0.55f, -0.6f, 0.05f, false, false);
                var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(d.bladeWidth, fl * 0.9f, 0.02f);
                var ps2 = Fx.Loop(root, new Vector3(0, fy, 0), Color.Lerp(d.flame, Color.white, 0.5f), 12, 0.9f, 0.08f, 0.9f, -0.5f, 0.05f, true, false);
                var sh2 = ps2.shape; sh2.shapeType = ParticleSystemShapeType.Box; sh2.scale = new Vector3(d.bladeWidth * 1.5f, fl, 0.05f);
            }
            if (d.glow.maxColorComponent > 0.5f)
            {
                var lg = new GameObject("isik").AddComponent<Light>();
                lg.transform.SetParent(root, false);
                lg.transform.localPosition = new Vector3(0, 0.6f, 0);
                lg.type = LightType.Point;
                lg.color = d.glow / d.glow.maxColorComponent;
                lg.intensity = 1.6f;
                lg.range = 3f;
                lg.shadows = LightShadows.None;
            }
        }

        // ---------------------------------------------------------------- Kedi Şövalye
        /// <summary>Oynanan Purrcival modeli (Resources/Models/{HeroModel}.fbx). Boy: chibi 1.75 m ile aynı oyun ölçüsü.</summary>
        public const string HeroModel = "CatRogue";
        public const float HeroHeight = 1.8f;

        public static Rig CatKnight(Transform parent, CatOpts o = null)
        {
            o ??= new CatOpts();
            if (o.overrideMat == null)
            {
                // Yeni Purrcival (Meshy rogue, 2.12): CatRogue; yoksa eski chibi CatKnight (pelerini koddan silinir)
                bool rogue = false;
                Rig custom = null;
                if (o.elder) custom = TryCustom(parent, "Elder", 1.75f);
                else
                {
                    custom = TryCustom(parent, HeroModel, HeroHeight);
                    rogue = custom != null;
                    if (custom == null) custom = TryCustom(parent, "CatKnight", 1.75f);
                }
                if (custom != null)
                {
                    if (custom.weapon != null && !o.elder) { CatDaggers(custom, parent, Items.Get(o.swordId), rogue); var fg = custom.GetComponent<WeaponFingerGrip>(); if (fg != null) fg.left = true; }
                    if (custom.weapon != null && o.elder) NpcWeapon(custom.weapon, "Elder");
                    // Kullanıcı (2.12 gece): "çok garip yürüyor" → kedi Mixamo'da riglendi, klipler doğal; koddan çömelme/eğilme/kol açma kapalı
                    if (rogue) { custom.gaitScale = 0f; custom.strideMul = 1.0f; custom.runRef = 5.75f; custom.backRef = 2.1f; custom.sneakRef = 2.82f; custom.strafeRef = 2.0f; }   // 5.12: adım eşitleme hikâyede de (kayma yok)
                    if (!o.elder && !rogue) custom.gameObject.AddComponent<CapeStrip>();   // eski chibi kedi: mavi pelerin üçgenleri silinir (yeni modelde pelerin yok)
                    return custom;
                }
            }

            var rig = parent.gameObject.AddComponent<Rig>();
            var model = KS.Node("Model", parent, Vector3.zero);
            rig.model = model;

            var fur = M(o, Mat.Lit(o.fur, 0f, 0.28f));
            var furLight = M(o, Mat.Lit(Color.Lerp(o.fur, Color.white, 0.35f), 0f, 0.28f));
            var armor = M(o, Mat.Lit(Pal.Armor, 0.85f, 0.58f));
            var armorDark = M(o, Mat.Lit(Pal.ArmorDark, 0.85f, 0.5f));
            var chain = M(o, Mat.Lit(KS.Hex("8b9096"), 0.8f, 0.45f, default, Tex.ChainMail(), new Vector2(4, 2)));
            var cloth = M(o, Mat.Lit(Pal.Cape, 0f, 0.15f));
            var leather = M(o, Mat.Lit(Pal.Leather, 0.1f, 0.35f));
            var pink = M(o, Mat.Lit(Pal.Pink, 0f, 0.4f));
            var eye = M(o, Mat.Lit(Pal.EyeBlack, 0.2f, 0.95f));
            var white = M(o, Mat.Lit(Color.white, 0f, 0.8f, new Color(0.6f, 0.6f, 0.6f)));

            var robe = M(o, Mat.Lit(KS.Hex("4b5d3a"), 0f, 0.2f));
            var robeTrim = M(o, Mat.Lit(Pal.Gold, 0.6f, 0.5f));

            var hips = KS.Node("Kalca", model, new Vector3(0, 0.52f, 0));
            rig.hips = hips;

            // Bacaklar
            rig.legL = Limb(hips, "BacakL", new Vector3(-0.13f, 0, 0), 0.5f, 0.17f, o.elder ? robe : armor, o.elder ? leather : armorDark, true);
            rig.legR = Limb(hips, "BacakR", new Vector3(0.13f, 0, 0), 0.5f, 0.17f, o.elder ? robe : armor, o.elder ? leather : armorDark, true);

            if (o.elder)
            {
                // Uzun cüppe
                KS.Part(hips, MeshGen.Cone(14, 0.36f, 1.0f), robe, new Vector3(0, -0.5f, 0), new Vector3(1, 0.85f, 1));
                KS.Part(hips, MeshGen.Torus(0.3f, 0.025f), robeTrim, new Vector3(0, -0.47f, 0), Vector3.one);
            }
            else
            {
                // Zincir zırh eteği + bel plakaları
                KS.Part(hips, KS.Cylinder, chain, new Vector3(0, -0.04f, 0), new Vector3(0.52f, 0.13f, 0.47f), name: "zincirEtek");
                KS.Part(hips, KS.Cube, armorDark, new Vector3(-0.1f, -0.06f, 0.215f), new Vector3(0.17f, 0.2f, 0.035f), new Vector3(-8, 0, 4));
                KS.Part(hips, KS.Cube, armorDark, new Vector3(0.1f, -0.06f, 0.215f), new Vector3(0.17f, 0.2f, 0.035f), new Vector3(-8, 0, -4));
            }

            var torso = KS.Node("Govde", hips, new Vector3(0, 0.05f, 0));
            rig.torso = torso;
            if (o.elder)
            {
                KS.Part(torso, KS.Sphere, robe, new Vector3(0, 0.28f, 0), new Vector3(0.56f, 0.6f, 0.48f));
                KS.Part(torso, KS.Cube, robeTrim, new Vector3(0, 0.25f, 0.22f), new Vector3(0.06f, 0.42f, 0.04f));
                KS.Part(torso, KS.Cylinder, leather, new Vector3(0, 0.08f, 0), new Vector3(0.52f, 0.03f, 0.46f));
            }
            else
            {
                KS.Part(torso, KS.Sphere, armor, new Vector3(0, 0.3f, 0), new Vector3(0.56f, 0.54f, 0.46f), name: "gogusZirhi");
                KS.Part(torso, KS.Cube, armorDark, new Vector3(0, 0.32f, 0.2f), new Vector3(0.05f, 0.34f, 0.07f), new Vector3(-12, 0, 0));
                KS.Part(torso, KS.Cylinder, leather, new Vector3(0, 0.08f, 0), new Vector3(0.53f, 0.035f, 0.47f), name: "kemer");
                KS.Part(torso, KS.Cube, armorDark, new Vector3(0, 0.08f, 0.235f), new Vector3(0.08f, 0.07f, 0.03f), name: "toka");
                // Çapraz kılıç kemeri (referanstaki gibi)
                KS.Part(torso, KS.Cube, leather, new Vector3(0.02f, 0.0f, 0.19f), new Vector3(0.05f, 0.34f, 0.025f), new Vector3(0, 0, 35));
                // Omuzluklar (katmanlı)
                foreach (var sx in new[] { -1f, 1f })
                {
                    KS.Part(torso, KS.Sphere, armor, new Vector3(0.27f * sx, 0.47f, 0), new Vector3(0.3f, 0.2f, 0.32f), new Vector3(0, 0, -28 * sx));
                    KS.Part(torso, KS.Sphere, armorDark, new Vector3(0.31f * sx, 0.39f, 0), new Vector3(0.26f, 0.15f, 0.29f), new Vector3(0, 0, -38 * sx));
                }
            }
            // Beyaz yaka
            KS.Part(torso, MeshGen.Torus(0.15f, 0.06f), cloth, new Vector3(0, 0.58f, 0), Vector3.one, name: "yaka");
            // Pelerin
            rig.cape = AddCape(torso, rig, new Vector3(0, 0.56f, -0.2f), 0.4f, 0.62f, 0.8f, o.elder ? robe : cloth);

            // Kollar
            var armMat = o.elder ? robe : armor;
            var handMat = o.elder ? fur : armorDark;
            rig.armL = Limb(torso, "KolL", new Vector3(-0.25f, 0.44f, 0.02f), 0.42f, 0.13f, armMat, handMat);
            rig.armR = Limb(torso, "KolR", new Vector3(0.25f, 0.44f, 0.02f), 0.42f, 0.13f, armMat, handMat);
            rig.armLength = 0.42f;

            // Silah: kılıç (ya da asa)
            var weapon = KS.Node("Silah", torso, new Vector3(0, 0.22f, 0.32f));
            rig.weapon = weapon;
            rig.gripTarget = weapon;
            rig.weaponIdlePos = new Vector3(0, 0.22f, 0.32f);
            if (o.elder)
            {
                var staff = KS.Node("Asa", weapon, Vector3.zero);
                KS.Part(staff, KS.Cylinder, M(o, Mat.Lit(KS.Hex("6b4423"), 0, 0.3f)), new Vector3(0, 0.25f, 0), new Vector3(0.05f, 0.7f, 0.05f));
                KS.Part(staff, KS.Sphere, M(o, Mat.Lit(KS.Hex("9fe3ff"), 0.2f, 0.9f, KS.Hex("3aa0ff") * 1.5f)), new Vector3(0, 0.98f, 0), Vector3.one * 0.14f);
                rig.weaponIdlePos = new Vector3(0.16f, -0.05f, 0.28f);
                weapon.localPosition = rig.weaponIdlePos;
                rig.aimL = false;
            }
            else
            {
                BuildSword(weapon, Items.Get(o.swordId), 1f, o.overrideMat);
                // Sırt soketi: kabza sağ omuzun üstünde, ağız sol kalçaya doğru (pelerinin üstünde)
                rig.backSocket = KS.Node("SirtSoketi", torso, new Vector3(0.2f, 0.62f, -0.31f), new Vector3(0, 0, 150));
            }

            // Kafa
            var head = KS.Node("Kafa", torso, new Vector3(0, 0.6f, 0));
            rig.head = head;
            KS.Part(head, KS.Sphere, fur, new Vector3(0, 0.27f, 0), new Vector3(0.64f, 0.56f, 0.58f), name: "kafatasi");
            KS.Part(head, KS.Sphere, fur, new Vector3(-0.12f, 0.17f, 0.13f), new Vector3(0.34f, 0.27f, 0.3f), name: "yanak");
            KS.Part(head, KS.Sphere, fur, new Vector3(0.12f, 0.17f, 0.13f), new Vector3(0.34f, 0.27f, 0.3f), name: "yanak");
            var whiteFur = M(o, Mat.Lit(KS.Hex("f7f1e8"), 0f, 0.25f));
            var stripe = M(o, Mat.Lit(o.elder ? o.fur * 0.8f : KS.Hex("b8561c"), 0f, 0.25f));
            KS.Part(head, KS.Sphere, o.elder ? furLight : whiteFur, new Vector3(0, 0.165f, 0.245f), new Vector3(0.22f, 0.14f, 0.12f), name: "agizCevresi");
            KS.Part(head, KS.Sphere, pink, new Vector3(0, 0.215f, 0.305f), new Vector3(0.05f, 0.033f, 0.035f), name: "burun");
            // Küçük gülümseyen ağız
            KS.Part(head, KS.Cube, M(o, Mat.Lit(KS.Hex("5a2a1c"), 0, 0.3f)), new Vector3(-0.02f, 0.15f, 0.3f), new Vector3(0.04f, 0.008f, 0.01f), new Vector3(0, 0, -25), false);
            KS.Part(head, KS.Cube, M(o, Mat.Lit(KS.Hex("5a2a1c"), 0, 0.3f)), new Vector3(0.02f, 0.15f, 0.3f), new Vector3(0.04f, 0.008f, 0.01f), new Vector3(0, 0, 25), false);
            if (!o.elder && o.overrideMat == null)
                for (int i = 0; i < 3; i++) // Alında tekir çizgileri
                    KS.Part(head, KS.Cube, stripe, new Vector3((i - 1) * 0.07f, 0.47f - Mathf.Abs(i - 1) * 0.03f, 0.2f), new Vector3(0.03f, 0.1f, 0.03f), new Vector3(-35, 0, (i - 1) * -15), false);
            var eyeGreen = M(o, Mat.Lit(o.elder ? KS.Hex("8fb6d8") : KS.Hex("3fbf5a"), 0.1f, 0.9f, o.elder ? default : KS.Hex("0d3a14")));
            foreach (var sx in new[] { -1f, 1f })
            {
                // Parlak yeşil gözler + siyah göz bebeği + parıltı
                KS.Part(head, KS.Sphere, eyeGreen, new Vector3(0.13f * sx, 0.285f, 0.25f), new Vector3(0.11f, 0.13f, 0.05f), new Vector3(0, -24 * sx, 0), name: "goz");
                KS.Part(head, KS.Sphere, eye, new Vector3(0.135f * sx, 0.283f, 0.268f), new Vector3(0.05f, 0.09f, 0.03f), new Vector3(0, -24 * sx, 0), name: "gozBebegi");
                KS.Part(head, KS.Sphere, white, new Vector3(0.115f * sx, 0.315f, 0.28f), Vector3.one * 0.028f, name: "parilti");
                // Kulaklar
                KS.Part(head, MeshGen.Cone(4, 0.12f, 0.22f), fur, new Vector3(0.19f * sx, 0.45f, -0.02f), new Vector3(1f, 1f, 0.55f), new Vector3(0, 45, -22 * sx), name: "kulak");
                KS.Part(head, MeshGen.Cone(4, 0.075f, 0.15f), o.elder ? pink : whiteFur, new Vector3(0.188f * sx, 0.46f, 0.012f), new Vector3(1f, 1f, 0.3f), new Vector3(0, 45, -22 * sx), name: "icKulak");
                // Yanak çizgileri ve bıyık
                if (!o.elder && o.overrideMat == null)
                    KS.Part(head, KS.Cube, stripe, new Vector3(0.27f * sx, 0.24f, 0.12f), new Vector3(0.08f, 0.025f, 0.03f), new Vector3(0, -50 * sx, 10 * sx), false);
                if (o.overrideMat == null)
                    for (int w = 0; w < 2; w++)
                        KS.Part(head, KS.Cube, M(o, Mat.Lit(KS.Hex("f4efe6"), 0, 0.3f)), new Vector3(0.17f * sx, 0.17f - w * 0.03f, 0.25f),
                            new Vector3(0.14f, 0.006f, 0.006f), new Vector3(0, -15 * sx, (w == 0 ? 6 : -6) * sx), false);
            }
            if (o.bow && !o.elder)
            {
                // Gümüş taç bandı + ay taşı + kırmızı tüy
                var silver = M(o, Mat.Lit(KS.Hex("cfd6df"), 0.9f, 0.75f));
                KS.Part(head, MeshGen.Torus(0.3f, 0.018f), silver, new Vector3(0, 0.36f, 0.0f), new Vector3(1.04f, 1f, 0.97f), new Vector3(-12, 0, 0), name: "tac");
                var gem = KS.Part(head, KS.Sphere, M(o, Mat.LitUnique(KS.Hex("bfe4ff"), 0.1f, 0.95f, KS.Hex("1a4a80"))), new Vector3(0, 0.42f, 0.27f), new Vector3(0.06f, 0.07f, 0.035f), name: "ayTasi");
                rig.crownGem = gem.GetComponent<MeshRenderer>();
                var feather = KS.Node("tuy", head, new Vector3(0.24f, 0.42f, -0.05f), new Vector3(-30, 0, -35));
                var red = M(o, Mat.Lit(KS.Hex("c8202a"), 0, 0.3f));
                for (int i = 0; i < 4; i++)
                    KS.Part(feather, KS.Sphere, red, new Vector3(0, 0.05f + i * 0.06f, -i * 0.012f), new Vector3(0.05f, 0.07f, 0.02f) * (1f - i * 0.12f));
            }
            if (o.elder)
            {
                // Beyaz sakal ve kapüşon
                KS.Part(head, MeshGen.Cone(8, 0.12f, 0.26f), M(o, Mat.Lit(KS.Hex("f4f1ea"), 0, 0.2f)), new Vector3(0, 0.1f, 0.24f), new Vector3(1, 1, 0.6f), new Vector3(180, 0, 0));
                KS.Part(head, KS.Sphere, robe, new Vector3(0, 0.33f, -0.06f), new Vector3(0.7f, 0.55f, 0.6f));
            }

            // Kuyruk (pelerinin altından çıkar)
            var tails = new Transform[5];
            Transform prev = KS.Node("Kuyruk", hips, new Vector3(0, -0.02f, -0.2f));
            for (int i = 0; i < tails.Length; i++)
            {
                var seg = KS.Node("k" + i, prev, i == 0 ? Vector3.zero : new Vector3(0, 0, -0.085f));
                KS.Part(seg, KS.Sphere, fur, new Vector3(0, 0, -0.045f), Vector3.one * Mathf.Lerp(0.1f, 0.075f, i / 4f));
                tails[i] = seg;
                prev = seg;
            }
            rig.tail = tails;

            rig.CaptureBase();
            return rig;
        }

        // ---------------------------------------------------------------- Aldric the Undying
        /// <summary>Aldric'in kılıcı (elde, sırtta ve giriş ekranında yere saplı hali aynı).</summary>
        /// <summary>Aldric'in taşıdığı kılıç: çantadan verilen efsanevi kılıç, yoksa kendi alevli iblis kılıcı.</summary>
        public static SwordDef AldricWeapon => !string.IsNullOrEmpty(SaveSystem.Data.aldricSword) && Items.Swords.ContainsKey(SaveSystem.Data.aldricSword) ? Items.Get(SaveSystem.Data.aldricSword) : AldricSword;
        public const float CatBackGap = 0.25f;      // kedinin sırt hançeri ile sırt arası (m)
        public const float AldricCapeGap = 0.24f;   // sırt soketi ile pelerin arası (m)
        /// <summary>Kullanıcı (6.12): arenada Aldric'in kılıcı Meshy Celestial Aegis Blade (gümüş ağız, altın-mavi taşlı balçak).
        /// Blender'da uç aşağı, taban y=0'a getirildi; kabza ortası pommel ucundan %10.5'te. Hikâye modunun lav kılıcı değişmez.</summary>
        public static SwordDef ArenaAegis => new SwordDef { id = "aegis", name = "Celestial Aegis", bladeColor = KS.Hex("e8eef8"), glow = KS.Hex("9fd8ff") * 1.1f, guardColor = Pal.Gold,
            bladeLength = 1.6f, modelGripFrac = 0.105f, modelHiltLength = 0.32f, flame = new Color(0.6f, 0.85f, 1f, 0.1f) };
        /// <summary>Kullanıcı (6.12): satın alınan efsanevi (Wrathful Gladiator's Moonbrand) = Meshy Dawnbound Blade.</summary>
        public static SwordDef ArenaDawnbound => new SwordDef { id = "dawnbound", name = "Wrathful Gladiator's Dawnbound", rarity = Rarity.Efsanevi, bladeColor = KS.Hex("f2d9a0"), glow = KS.Hex("ffd36b") * 1.3f, guardColor = KS.Hex("2a2420"),
            bladeLength = 1.6f, modelGripFrac = 0.15f, modelHiltLength = 0.32f, flame = new Color(1f, 0.8f, 0.4f, 0.14f) };
        public const float AldricSwordScale = 1.15f;   // Aldric'in boyuna göre (1.55 fazla iriydi, garip tutuyordu)
        // Kullanıcı (3.12): Aldric'in kılıcı Tripo lav kılıcı (Resources/Models/Sword_aldric.glb). Modelde ağız boyun ~%50'si, balçak iri →
        // toplam boy büyütüldü (1.67 → 1.92 m model, ×1.15), alev yalnız ağız boyunca.
        public static SwordDef AldricSword => new SwordDef { id = "aldric", bladeColor = KS.Hex("ffb070"), glow = KS.Hex("ff3a00") * 2.0f, guardColor = Pal.Gold, bladeLength = 1.6f, flame = KS.Hex("ff5a14"), fxShift = 0.26f, fxLen = 0.62f };

        public static Rig Arslan(Transform parent)
        {
            var custom = TryCustom(parent, "Aldric", 3.0f);
            if (custom != null)
            {
                if (custom.weapon != null)
                {
                    // Kabza ekseni (Blender'da ölçüldü, 3.12): Mixamo büyük kılıç kliplerinde iki el arasındaki kabza, dinlenme pozunda
                    // sağ elde tam yukarı değil, yukarı-geri-sağa eğik. Bu eksenle Idle %98, saldırı %95 uyum (dik yuva %78'de kalıyordu,
                    // kılıç elde yamuk ve kola/gövdeye giriyordu). Bıçak yüzü yine karakterin önüne bakar.
                    var blade = parent.TransformDirection(new Vector3(0.17f, 0.833f, -0.527f)).normalized;
                    var edge = Vector3.ProjectOnPlane(parent.forward, blade).normalized;
                    custom.weapon.rotation = Quaternion.LookRotation(edge, blade);
                    custom.SetWeaponHome(custom.weapon.parent);
                    BuildSword(custom.weapon, AldricWeapon, AldricSwordScale);
                    // Sırttaki kılıç pelerinin içinde kalıyordu: soket pelerinin dışına (arkaya) alınır, kılıç pelerinin üstünde görünür
                    if (custom.backSocket != null) custom.backSocket.position += -parent.forward * AldricCapeGap + Vector3.up * 0.35f;   // kullanıcı (5.12): sırtta aşağıda duruyordu, yukarı alındı
                    // İki elle tutuş (sol el kabzada); sol el hedefi göğse çok yaklaşırsa o karede devre dışı (kol gövdeye gömülmesin)
                    custom.gameObject.AddComponent<TwoHandedGrip>();
                    var fg = custom.GetComponent<WeaponFingerGrip>(); if (fg != null) fg.twoHanded = true;
                }
                return custom;
            }

            var rig = parent.gameObject.AddComponent<Rig>();
            var model = KS.Node("Model", parent, Vector3.zero);
            rig.model = model;
            rig.scale = 1.6f;

            var steel = Mat.Lit(KS.Hex("3c4350"), 0.9f, 0.68f);
            var steelLight = Mat.Lit(KS.Hex("5d6675"), 0.9f, 0.7f);
            var gold = Mat.Lit(Pal.Gold, 0.95f, 0.75f, KS.Hex("402800"));
            var red = Mat.Lit(KS.Hex("8e1420"), 0f, 0.25f);
            var glow = Mat.Lit(KS.Hex("bff6ff"), 0, 1, KS.Hex("38e1ff") * 3.5f);

            var hips = KS.Node("Kalca", model, new Vector3(0, 1.15f, 0));
            rig.hips = hips;
            rig.legL = Limb(hips, "BacakL", new Vector3(-0.2f, 0, 0), 1.12f, 0.27f, steel, steelLight, true);
            rig.legR = Limb(hips, "BacakR", new Vector3(0.2f, 0, 0), 1.12f, 0.27f, steel, steelLight, true);
            KS.Part(hips, MeshGen.Cone(10, 0.5f, 0.55f), steelLight, new Vector3(0, -0.4f, 0), new Vector3(1, 1, 0.85f));
            KS.Part(hips, MeshGen.Torus(0.4f, 0.04f), gold, new Vector3(0, 0.02f, 0), new Vector3(1, 1, 0.85f));
            // Tabard
            KS.Part(hips, KS.Cube, red, new Vector3(0, -0.3f, 0.3f), new Vector3(0.36f, 0.7f, 0.03f), new Vector3(-6, 0, 0));

            var torso = KS.Node("Govde", hips, new Vector3(0, 0.08f, 0));
            rig.torso = torso;
            KS.Part(torso, KS.Sphere, steel, new Vector3(0, 0.45f, 0), new Vector3(0.82f, 0.9f, 0.6f));
            KS.Part(torso, KS.Cube, gold, new Vector3(0, 0.5f, 0.27f), new Vector3(0.06f, 0.5f, 0.08f), new Vector3(-10, 0, 0));
            KS.Part(torso, KS.Cube, gold, new Vector3(0, 0.58f, 0.27f), new Vector3(0.3f, 0.06f, 0.08f), new Vector3(-10, 0, 0));
            foreach (var sx in new[] { -1f, 1f })
            {
                KS.Part(torso, KS.Sphere, steelLight, new Vector3(0.45f * sx, 0.8f, 0), new Vector3(0.48f, 0.34f, 0.5f), new Vector3(0, 0, -25 * sx));
                KS.Part(torso, MeshGen.Torus(0.2f, 0.03f), gold, new Vector3(0.45f * sx, 0.8f, 0), new Vector3(1.1f, 1, 1.15f), new Vector3(0, 0, -25 * sx));
                KS.Part(torso, MeshGen.Cone(5, 0.07f, 0.25f), gold, new Vector3(0.52f * sx, 0.95f, 0), Vector3.one, new Vector3(0, 0, -30 * sx));
            }
            rig.cape = AddCape(torso, rig, new Vector3(0, 0.9f, -0.3f), 0.8f, 1.2f, 1.9f, red);
            rig.cape.flutter = 1.4f;
            rig.armL = Limb(torso, "KolL", new Vector3(-0.42f, 0.72f, 0.02f), 0.8f, 0.22f, steel, steelLight);
            rig.armR = Limb(torso, "KolR", new Vector3(0.42f, 0.72f, 0.02f), 0.8f, 0.22f, steel, steelLight);
            rig.armLength = 0.8f;

            var weapon = KS.Node("Silah", torso, new Vector3(0, 0.32f, 0.55f));
            rig.weapon = weapon; rig.gripTarget = weapon; rig.weaponIdlePos = weapon.localPosition;
            BuildSword(weapon, new SwordDef
            {
                id = "arslan", bladeColor = KS.Hex("e9fbff"), glow = KS.Hex("2fd5ff") * 2.2f, guardColor = Pal.Gold, bladeLength = 1.25f
            }, 1.55f);

            var head = KS.Node("Kafa", torso, new Vector3(0, 0.95f, 0));
            rig.head = head;
            // Miğfer + parlayan vizör yarığı + tüy
            KS.Part(head, KS.Sphere, steel, new Vector3(0, 0.24f, 0), new Vector3(0.44f, 0.5f, 0.46f));
            KS.Part(head, KS.Cylinder, steelLight, new Vector3(0, 0.15f, 0.02f), new Vector3(0.46f, 0.12f, 0.48f));
            KS.Part(head, KS.Cube, glow, new Vector3(0, 0.27f, 0.215f), new Vector3(0.3f, 0.035f, 0.05f), name: "vizor");
            KS.Part(head, KS.Cube, gold, new Vector3(0, 0.3f, 0.2f), new Vector3(0.04f, 0.28f, 0.06f));
            KS.Part(head, MeshGen.Torus(0.215f, 0.025f), gold, new Vector3(0, 0.36f, 0), Vector3.one);
            for (int i = 0; i < 6; i++)
                KS.Part(head, KS.Sphere, red, new Vector3(0, 0.52f - i * 0.02f, 0.05f - i * 0.08f), new Vector3(0.1f, 0.12f, 0.14f), new Vector3(30 + i * 10, 0, 0));
            // Aslan yelesi gibi altın arma
            KS.Part(torso, KS.Sphere, gold, new Vector3(0, 0.42f, 0.29f), new Vector3(0.16f, 0.16f, 0.05f));

            rig.CaptureBase();
            return rig;
        }

        // ---------------------------------------------------------------- Fareler
        /// <summary>Kullanıcı (2.12 gece): bosslar normalden belirgin iri görünsün (Gnasher, Kral, Muhafız).</summary>
        public const float BossGrow = 1.3f;
        public enum RatKind { Asker, Sapanci, Iri, Kral, Kaptan, Buyucu, Okcu, Kalkan }

        public static Rig Rat(Transform parent, RatKind kind)
        {
            string mdl = kind == RatKind.Okcu ? "Rat_Archer" : kind == RatKind.Kalkan ? "Rat_Shield" : "Rat_" + (kind == RatKind.Buyucu ? RatKind.Sapanci : kind);
            var custom = TryCustom(parent, mdl, kind == RatKind.Kral ? 3.0f * BossGrow : kind == RatKind.Kaptan ? 3.2f * BossGrow : kind == RatKind.Iri ? 1.7f : kind == RatKind.Kalkan ? 1.45f : kind == RatKind.Okcu ? 1.3f : 1.25f);
            if (custom != null)
            {
                if (custom.weapon != null) RatWeapon(custom.weapon, kind);
                return custom;
            }

            var rig = parent.gameObject.AddComponent<Rig>();
            var model = KS.Node("Model", parent, Vector3.zero);
            rig.model = model;
            float s = kind == RatKind.Iri ? 1.35f : kind == RatKind.Kral ? 3f : kind == RatKind.Kaptan ? 3.4f : 1f;
            model.localScale = Vector3.one * s;
            rig.scale = s;

            var fur = Mat.Lit(kind == RatKind.Kral ? KS.Hex("5c5160") : kind == RatKind.Iri ? KS.Hex("4a3d33") : KS.Hex("776a5e"), 0, 0.25f);
            var furLight = Mat.Lit(KS.Hex("b3a597"), 0, 0.25f);
            var pinkSkin = Mat.Lit(KS.Hex("e39aa0"), 0, 0.45f);
            var leather = Mat.Lit(kind == RatKind.Kral ? KS.Hex("4b1d6b") : KS.Hex("4d3220"), 0.05f, 0.3f);
            var rust = Mat.Lit(KS.Hex("8c5a3b"), 0.7f, 0.35f);
            var eyeMat = Mat.Lit(KS.Hex("ff2a2a"), 0, 0.9f, KS.Hex("ff1a1a") * 2.5f);
            var gold = Mat.Lit(Pal.Gold, 0.95f, 0.75f, KS.Hex("402800"));

            var hips = KS.Node("Kalca", model, new Vector3(0, 0.36f, 0));
            rig.hips = hips;
            rig.legL = Limb(hips, "BacakL", new Vector3(-0.1f, 0, 0), 0.36f, 0.13f, fur, pinkSkin, true);
            rig.legR = Limb(hips, "BacakR", new Vector3(0.1f, 0, 0), 0.36f, 0.13f, fur, pinkSkin, true);

            var torso = KS.Node("Govde", hips, new Vector3(0, 0.02f, 0));
            rig.torso = torso;
            KS.Part(torso, KS.Sphere, fur, new Vector3(0, 0.22f, -0.02f), new Vector3(0.44f, 0.5f, 0.42f), new Vector3(18, 0, 0));
            KS.Part(torso, KS.Sphere, furLight, new Vector3(0, 0.2f, 0.12f), new Vector3(0.3f, 0.38f, 0.2f), new Vector3(18, 0, 0));
            if (kind == RatKind.Kral)
            {
                KS.Part(hips, MeshGen.Cone(14, 0.36f, 0.75f), leather, new Vector3(0, -0.36f, 0), new Vector3(1, 0.9f, 1));
                KS.Part(torso, KS.Sphere, leather, new Vector3(0, 0.24f, -0.02f), new Vector3(0.5f, 0.52f, 0.46f), new Vector3(18, 0, 0));
                KS.Part(torso, KS.Cube, gold, new Vector3(0, 0.25f, 0.2f), new Vector3(0.05f, 0.4f, 0.04f), new Vector3(18, 0, 0));
                rig.cape = AddCape(torso, rig, new Vector3(0, 0.45f, -0.18f), 0.4f, 0.7f, 0.75f, Mat.Lit(KS.Hex("2a0f3d"), 0, 0.2f));
            }
            else
            {
                // Deri yelek + kemer
                KS.Part(torso, KS.Sphere, leather, new Vector3(0, 0.24f, -0.03f), new Vector3(0.46f, 0.4f, 0.43f), new Vector3(18, 0, 0));
                KS.Part(torso, KS.Cylinder, Mat.Lit(KS.Hex("2b1d12"), 0, 0.3f), new Vector3(0, 0.05f, 0), new Vector3(0.42f, 0.03f, 0.4f));
                if (kind == RatKind.Iri || kind == RatKind.Kaptan)
                    foreach (var sx in new[] { -1f, 1f })
                        KS.Part(torso, KS.Sphere, rust, new Vector3(0.2f * sx, 0.38f, 0), new Vector3(0.22f, 0.15f, 0.24f), new Vector3(0, 0, -30 * sx));
            }
            rig.armL = Limb(torso, "KolL", new Vector3(-0.2f, 0.34f, 0.06f), 0.3f, 0.1f, fur, pinkSkin);
            rig.armR = Limb(torso, "KolR", new Vector3(0.2f, 0.34f, 0.06f), 0.3f, 0.1f, fur, pinkSkin);
            rig.armLength = 0.3f;

            // Silah
            var weapon = KS.Node("Silah", torso, new Vector3(0.22f, 0.12f, 0.28f));
            rig.weapon = weapon; rig.gripTarget = weapon;
            rig.weaponIdlePos = weapon.localPosition;
            rig.weaponIdleEuler = new Vector3(40, 0, -10);
            rig.aimL = false;
            var w = KS.Node("w", weapon, Vector3.zero);
            switch (kind)
            {
                case RatKind.Asker:
                    KS.Part(w, KS.Cylinder, Mat.Lit(KS.Hex("3a2516"), 0, 0.3f), new Vector3(0, 0, 0), new Vector3(0.035f, 0.07f, 0.035f));
                    KS.Part(w, KS.Cube, rust, new Vector3(0, 0.07f, 0), new Vector3(0.16f, 0.025f, 0.04f));
                    KS.Part(w, MeshGen.Blade(0.42f, 0.07f, 0.02f), rust, new Vector3(0, 0.08f, 0), Vector3.one);
                    break;
                case RatKind.Sapanci:
                    KS.Part(w, KS.Cylinder, Mat.Lit(KS.Hex("6b4423"), 0, 0.3f), new Vector3(0, 0.08f, 0), new Vector3(0.03f, 0.12f, 0.03f));
                    KS.Part(w, KS.Cube, Mat.Lit(KS.Hex("6b4423"), 0, 0.3f), new Vector3(0, 0.22f, 0), new Vector3(0.14f, 0.03f, 0.03f));
                    KS.Part(w, KS.Sphere, Mat.Lit(KS.Hex("7d7d7d"), 0, 0.3f), new Vector3(0, 0.24f, -0.03f), Vector3.one * 0.06f);
                    // Başında başlık
                    break;
                case RatKind.Iri:
                    KS.Part(w, KS.Cylinder, Mat.Lit(KS.Hex("5a3a22"), 0, 0.3f), new Vector3(0, 0.22f, 0), new Vector3(0.06f, 0.3f, 0.06f));
                    KS.Part(w, KS.Sphere, rust, new Vector3(0, 0.55f, 0), new Vector3(0.2f, 0.26f, 0.2f));
                    for (int i = 0; i < 4; i++)
                        KS.Part(w, MeshGen.Cone(4, 0.03f, 0.1f), Mat.Lit(KS.Hex("9a9a9a"), 0.8f, 0.5f), new Vector3(0, 0.55f, 0), Vector3.one, new Vector3(90, i * 90, 0));
                    break;
                case RatKind.Kaptan:
                    // Dev satır
                    KS.Part(w, KS.Cylinder, Mat.Lit(KS.Hex("3a2516"), 0, 0.3f), new Vector3(0, 0.05f, 0), new Vector3(0.05f, 0.12f, 0.05f));
                    KS.Part(w, KS.Cube, rust, new Vector3(0.06f, 0.55f, 0), new Vector3(0.26f, 0.8f, 0.03f));
                    KS.Part(w, KS.Cube, Mat.Lit(KS.Hex("c9c9c9"), 0.9f, 0.6f), new Vector3(0.19f, 0.55f, 0), new Vector3(0.02f, 0.8f, 0.035f));
                    break;
                case RatKind.Buyucu:
                    // Kemik asa + zehir yeşili parlayan kafatası küre
                    KS.Part(w, KS.Cylinder, Mat.Lit(KS.Hex("5a3a22"), 0, 0.3f), new Vector3(0, 0.3f, 0), new Vector3(0.035f, 0.45f, 0.035f));
                    KS.Part(w, KS.Sphere, Mat.Lit(KS.Hex("ddd6c4"), 0, 0.4f), new Vector3(0, 0.78f, 0), new Vector3(0.13f, 0.11f, 0.13f));
                    KS.Part(w, KS.Sphere, Mat.Lit(KS.Hex("7dff4a"), 0, 0.9f, KS.Hex("4dff1a") * 3f), new Vector3(0, 0.9f, 0), Vector3.one * 0.1f, shadows: false);
                    Fx.Loop(w, new Vector3(0, 0.9f, 0), new Color(0.45f, 1f, 0.3f), 10, 0.3f, 0.12f, 0.8f, -0.3f, 0.06f, true);
                    break;
                case RatKind.Kral:
                    KS.Part(w, KS.Cylinder, gold, new Vector3(0, 0.3f, 0), new Vector3(0.04f, 0.42f, 0.04f));
                    KS.Part(w, KS.Sphere, Mat.Lit(KS.Hex("c27bff"), 0.1f, 0.95f, KS.Hex("9b30ff") * 3f), new Vector3(0, 0.78f, 0), Vector3.one * 0.13f);
                    KS.Part(w, MeshGen.Torus(0.09f, 0.015f), gold, new Vector3(0, 0.78f, 0), Vector3.one, new Vector3(90, 0, 0));
                    break;
            }

            // Kafa: sivri burun, büyük pembe kulaklar, kırmızı gözler
            var head = KS.Node("Kafa", torso, new Vector3(0, 0.48f, 0.1f));
            rig.head = head;
            KS.Part(head, KS.Sphere, fur, new Vector3(0, 0.1f, 0), new Vector3(0.32f, 0.28f, 0.32f));
            KS.Part(head, MeshGen.Cone(10, 0.13f, 0.28f), fur, new Vector3(0, 0.07f, 0.1f), new Vector3(1, 1, 0.9f), new Vector3(90, 0, 0));
            KS.Part(head, KS.Sphere, pinkSkin, new Vector3(0, 0.07f, 0.38f), Vector3.one * 0.05f);
            foreach (var sx in new[] { -1f, 1f })
            {
                KS.Part(head, KS.Sphere, fur, new Vector3(0.15f * sx, 0.27f, -0.02f), new Vector3(0.19f, 0.2f, 0.05f), new Vector3(0, 20 * sx, -20 * sx));
                KS.Part(head, KS.Sphere, pinkSkin, new Vector3(0.15f * sx, 0.27f, 0.0f), new Vector3(0.13f, 0.14f, 0.03f), new Vector3(0, 20 * sx, -20 * sx));
                KS.Part(head, KS.Sphere, eyeMat, new Vector3(0.08f * sx, 0.15f, 0.13f), Vector3.one * 0.045f, shadows: false);
                for (int wi = 0; wi < 2; wi++)
                    KS.Part(head, KS.Cube, Mat.Lit(KS.Hex("222222"), 0, 0.3f), new Vector3(0.09f * sx, 0.07f, 0.32f),
                        new Vector3(0.16f, 0.005f, 0.005f), new Vector3(0, -10 * sx, (wi == 0 ? 8 : -8) * sx), false);
            }
            if (kind == RatKind.Kral)
            {
                // Taç
                KS.Part(head, MeshGen.Torus(0.12f, 0.025f), gold, new Vector3(0, 0.25f, -0.02f), Vector3.one);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f * Mathf.Deg2Rad;
                    KS.Part(head, MeshGen.Cone(4, 0.035f, 0.12f), gold, new Vector3(Mathf.Cos(a) * 0.12f, 0.26f, Mathf.Sin(a) * 0.12f - 0.02f), Vector3.one);
                }
                KS.Part(head, KS.Sphere, Mat.Lit(KS.Hex("ff3355"), 0.1f, 0.95f, KS.Hex("ff0033")), new Vector3(0, 0.29f, 0.1f), Vector3.one * 0.04f);
            }
            else if (kind == RatKind.Kaptan)
            {
                // Kırmızı bandana + göz bandı
                KS.Part(head, KS.Sphere, Mat.Lit(KS.Hex("a3141e"), 0, 0.25f), new Vector3(0, 0.19f, -0.02f), new Vector3(0.35f, 0.2f, 0.35f));
                KS.Part(head, KS.Cube, Mat.Lit(KS.Hex("111111"), 0, 0.3f), new Vector3(0.08f, 0.15f, 0.15f), new Vector3(0.08f, 0.07f, 0.02f));
            }
            else if (kind == RatKind.Buyucu)
            {
                // Sivri büyücü kukuletası
                KS.Part(head, MeshGen.Cone(10, 0.2f, 0.42f), Mat.Lit(KS.Hex("3b2450"), 0, 0.2f), new Vector3(0, 0.22f, -0.04f), Vector3.one, new Vector3(-15, 0, 0));
            }
            else if (kind == RatKind.Sapanci)
            {
                KS.Part(head, KS.Sphere, Mat.Lit(KS.Hex("3d5a2a"), 0, 0.2f), new Vector3(0, 0.18f, -0.04f), new Vector3(0.36f, 0.2f, 0.36f));
            }
            else
            {
                // Paslı miğfer
                KS.Part(head, KS.Sphere, rust, new Vector3(0, 0.19f, -0.02f), new Vector3(0.34f, 0.2f, 0.34f));
            }

            // Uzun pembe kuyruk
            var tails = new Transform[7];
            Transform prev = KS.Node("Kuyruk", hips, new Vector3(0, 0.02f, -0.2f));
            for (int i = 0; i < tails.Length; i++)
            {
                var seg = KS.Node("k" + i, prev, i == 0 ? Vector3.zero : new Vector3(0, 0, -0.09f));
                KS.Part(seg, KS.Capsule, pinkSkin, new Vector3(0, 0, -0.045f), new Vector3(0.05f, 0.05f, 0.05f) * Mathf.Lerp(1f, 0.5f, i / 6f), new Vector3(90, 0, 0));
                tails[i] = seg;
                prev = seg;
            }
            rig.tail = tails;

            rig.CaptureBase();
            return rig;
        }

        // ---------------------------------------------------------------- Ejderhalar
        /// <summary>Kullanıcı (2.12 akşam): ejderler biraz daha büyük.</summary>
        public const float DragonGrow = 1.25f;
        /// <summary>Nyxmaw: dört ayaklı dev gölge ejderha (Tripo modeli yoksa basit yer tutucu).</summary>
        public static Rig Wyrm(Transform parent, float size = 1f)
        {
            var custom = TryCustom(parent, "Nyxmaw", 7.5f * DragonGrow * size);
            if (custom != null) return custom;
            return DragonPlaceholder(parent, 3.2f, KS.Hex("2a1840"), KS.Hex("b35cff"));
        }

        /// <summary>Bozulmuş Muhafız (Bölüm II boss'u). Model yoksa null: taş kedi heykeli yedeği kullanılır.</summary>
        public static Rig Guardian(Transform parent)
        {
            // Kullanıcı (2.12 gece): Muhafız ve ejderler silahsız kalır
            return TryCustom(parent, "Guardian", 4.6f * BossGrow);   // boss: normallerden belirgin iri
        }

        /// <summary>Shadewing: Nyxmaw'ın iki ayaklı ejderha muhafızı.</summary>
        public static Rig Shadewing(Transform parent)
        {
            var custom = TryCustom(parent, "Shadewing", 9.0f * DragonGrow);   // kullanıcı (2.12 öğleden sonra): ejderler daha büyük, uçarken okunur olsun
            if (custom != null) return custom;
            return DragonPlaceholder(parent, 1.6f, KS.Hex("2b1a52"), KS.Hex("9b6bff"));
        }

        /// <summary>Ejderha yavrusu (Aldric bölümü düşmanı).</summary>
        public static Rig Whelp(Transform parent)
        {
            var custom = TryCustom(parent, "Whelp", 1.5f);
            if (custom != null) return custom;
            return DragonPlaceholder(parent, 0.55f, KS.Hex("2f1d4a"), KS.Hex("c07bff"));
        }

        static Rig DragonPlaceholder(Transform parent, float s, Color body, Color glow)
        {
            var rig = parent.gameObject.AddComponent<Rig>();
            var model = KS.Node("Model", parent, Vector3.zero);
            rig.model = model; rig.scale = s;
            var m = Mat.Lit(body, 0.3f, 0.45f);
            var g = Mat.Lit(glow, 0, 1, glow * 3f);
            var hips = KS.Node("Kalca", model, new Vector3(0, 0.9f * s, 0)); rig.hips = hips;
            var torso = KS.Node("Govde", hips, Vector3.zero); rig.torso = torso;
            KS.Part(torso, KS.Sphere, m, new Vector3(0, 0.1f * s, 0.2f * s), new Vector3(1.2f, 0.9f, 1.8f) * s);
            KS.Part(torso, KS.Sphere, g, new Vector3(0, 0.05f * s, 1.0f * s), new Vector3(0.5f, 0.4f, 0.1f) * s, shadows: false);
            var head = KS.Node("Kafa", torso, new Vector3(0, 0.6f * s, 1.3f * s)); rig.head = head;
            KS.Part(head, KS.Sphere, m, Vector3.zero, new Vector3(0.6f, 0.5f, 0.9f) * s);
            foreach (var sx in new[] { -1f, 1f })
            {
                KS.Part(head, KS.Sphere, g, new Vector3(0.18f * sx, 0.1f * s, 0.35f * s), Vector3.one * 0.1f * s, shadows: false);
                KS.Part(head, MeshGen.Cone(6, 0.08f * s, 0.6f * s), m, new Vector3(0.2f * sx * s, 0.2f * s, -0.1f * s), Vector3.one, new Vector3(-50, 0, -20 * sx));
                KS.Part(torso, MeshGen.Prism(1.8f * s, 0.05f * s, 1.2f * s), Mat.Lit(body * 1.3f, 0, 0.3f), new Vector3(1.1f * sx * s, 0.5f * s, 0), Vector3.one, new Vector3(0, 0, -30 * sx));
            }
            rig.legL = Limb(hips, "BacakL", new Vector3(-0.45f * s, 0, 0), 0.9f * s, 0.35f * s, m, m, true);
            rig.legR = Limb(hips, "BacakR", new Vector3(0.45f * s, 0, 0), 0.9f * s, 0.35f * s, m, m, true);
            var tails = new Transform[6]; Transform prev = KS.Node("Kuyruk", hips, new Vector3(0, 0, -0.8f * s));
            for (int i = 0; i < tails.Length; i++)
            {
                var seg = KS.Node("k" + i, prev, i == 0 ? Vector3.zero : new Vector3(0, 0, -0.35f * s));
                KS.Part(seg, KS.Sphere, m, new Vector3(0, 0, -0.18f * s), Vector3.one * Mathf.Lerp(0.45f, 0.15f, i / 5f) * s);
                tails[i] = seg; prev = seg;
            }
            rig.tail = tails;
            rig.CaptureBase();
            return rig;
        }

        /// <summary>Tripo fare modellerinin eline silah: paslı kılıç, dikenli sopa, satır, asa.</summary>
        public static void RatWeapon(Transform socket, RatKind kind)
        {
            var rust = Mat.Lit(KS.Hex("8c5a3b"), 0.7f, 0.35f);
            var wood = Mat.Lit(KS.Hex("5a3a22"), 0, 0.3f);
            var w = KS.Node("silah", socket, Vector3.zero);
            switch (kind)
            {
                case RatKind.Asker:
                    KS.Part(w, KS.Cylinder, wood, Vector3.zero, new Vector3(0.035f, 0.07f, 0.035f));
                    KS.Part(w, KS.Cube, rust, new Vector3(0, 0.07f, 0), new Vector3(0.16f, 0.025f, 0.04f));
                    KS.Part(w, MeshGen.Blade(0.45f, 0.07f, 0.02f), rust, new Vector3(0, 0.08f, 0), Vector3.one);
                    break;
                case RatKind.Iri:
                    KS.Part(w, KS.Cylinder, wood, new Vector3(0, 0.25f, 0), new Vector3(0.07f, 0.35f, 0.07f));
                    KS.Part(w, KS.Sphere, rust, new Vector3(0, 0.62f, 0), new Vector3(0.22f, 0.3f, 0.22f));
                    for (int i = 0; i < 4; i++)
                        KS.Part(w, MeshGen.Cone(4, 0.035f, 0.12f), Mat.Lit(KS.Hex("9a9a9a"), 0.8f, 0.5f), new Vector3(0, 0.62f, 0), Vector3.one, new Vector3(90, i * 90, 0));
                    break;
                case RatKind.Kaptan:
                    KS.Part(w, KS.Cylinder, wood, new Vector3(0, 0.05f, 0), new Vector3(0.05f, 0.12f, 0.05f));
                    KS.Part(w, KS.Cube, rust, new Vector3(0.07f, 0.6f, 0), new Vector3(0.3f, 0.9f, 0.03f));
                    KS.Part(w, KS.Cube, Mat.Lit(KS.Hex("c9c9c9"), 0.9f, 0.6f), new Vector3(0.22f, 0.6f, 0), new Vector3(0.02f, 0.9f, 0.035f));
                    break;
                case RatKind.Buyucu:
                    // Kemik asa + zehir yeşili parlayan kafatası küre
                    KS.Part(w, KS.Cylinder, wood, new Vector3(0, 0.3f, 0), new Vector3(0.035f, 0.45f, 0.035f));
                    KS.Part(w, KS.Sphere, Mat.Lit(KS.Hex("ddd6c4"), 0, 0.4f), new Vector3(0, 0.78f, 0), new Vector3(0.13f, 0.11f, 0.13f));
                    KS.Part(w, KS.Sphere, Mat.Lit(KS.Hex("7dff4a"), 0, 0.9f, KS.Hex("4dff1a") * 3f), new Vector3(0, 0.9f, 0), Vector3.one * 0.1f, shadows: false);
                    Fx.Loop(w, new Vector3(0, 0.9f, 0), new Color(0.45f, 1f, 0.3f), 10, 0.3f, 0.12f, 0.8f, -0.3f, 0.06f, true);
                    break;
                case RatKind.Kral:
                    var gold = Mat.Lit(Pal.Gold, 0.95f, 0.75f, KS.Hex("402800"));
                    KS.Part(w, KS.Cylinder, gold, new Vector3(0, 0.3f, 0), new Vector3(0.04f, 0.42f, 0.04f));
                    KS.Part(w, KS.Sphere, Mat.Lit(KS.Hex("c27bff"), 0.1f, 0.95f, KS.Hex("9b30ff") * 3f), new Vector3(0, 0.78f, 0), Vector3.one * 0.13f);
                    break;
                // Kullanıcı (2.12 gece): elinde silah olmayan NPC kalmasın
                case RatKind.Sapanci:   // çatal sapan + deri kayış, kemerde taş
                    KS.Part(w, KS.Cylinder, wood, new Vector3(0, 0.08f, 0), new Vector3(0.03f, 0.1f, 0.03f));
                    foreach (var sx in new[] { -1f, 1f })
                        KS.Part(w, KS.Cylinder, wood, new Vector3(0.05f * sx, 0.24f, 0), new Vector3(0.025f, 0.08f, 0.025f), new Vector3(0, 0, -22f * sx));
                    KS.Part(w, KS.Cube, Mat.Lit(KS.Hex("4a2f1c"), 0, 0.2f), new Vector3(0, 0.3f, -0.03f), new Vector3(0.13f, 0.015f, 0.05f));
                    break;
                case RatKind.Okcu:      // kısa av yayı (dik) + gergin kiriş
                    for (int i = -3; i <= 3; i++)
                    {
                        float a = i * 13f, y = Mathf.Sin(a * Mathf.Deg2Rad) * 0.36f, z = (1f - Mathf.Cos(a * Mathf.Deg2Rad)) * 0.36f;
                        KS.Part(w, KS.Cylinder, wood, new Vector3(0, y, z), new Vector3(0.028f, 0.055f, 0.028f), new Vector3(-a, 0, 0));
                    }
                    KS.Part(w, KS.Cylinder, Mat.Lit(KS.Hex("ddd6c4"), 0, 0.3f), new Vector3(0, 0, 0.2f), new Vector3(0.006f, 0.34f, 0.006f), shadows: false);
                    break;
                case RatKind.Kalkan:    // kısa paslı kılıç (kalkan sırtta)
                    KS.Part(w, KS.Cylinder, wood, Vector3.zero, new Vector3(0.035f, 0.07f, 0.035f));
                    KS.Part(w, KS.Cube, rust, new Vector3(0, 0.07f, 0), new Vector3(0.18f, 0.03f, 0.045f));
                    KS.Part(w, MeshGen.Blade(0.5f, 0.08f, 0.022f), Mat.Lit(KS.Hex("a7a39b"), 0.8f, 0.5f), new Vector3(0, 0.08f, 0), Vector3.one);
                    break;
            }
        }

        /// <summary>
        /// Silahsız modellerin eline silah (kullanıcı, 2.12 gece): Pawhaven muhafızı mızrak, porsuk savaşçı balta,
        /// Porsuk Kral savaş çekici, Bilge asa, Muhafız boss'u dev ay gürzü. Ölçü metre; soket el kemiğinde, +Y silah yönü.
        /// </summary>
        public static void NpcWeapon(Transform socket, string kind)
        {
            if (socket == null) return;
            var w = KS.Node("silah", socket, Vector3.zero);
            var wood = Mat.Lit(KS.Hex("5a3a22"), 0, 0.3f);
            var steel = Mat.Lit(KS.Hex("b9bcc2"), 0.85f, 0.6f);
            var iron = Mat.Lit(KS.Hex("4b4d52"), 0.8f, 0.45f);
            var gold = Mat.Lit(Pal.Gold, 0.95f, 0.75f, KS.Hex("402800"));
            switch (kind)
            {
                case "CatGuard":       // uzun mızrak, mavi flama
                    KS.Part(w, KS.Cylinder, wood, new Vector3(0, 0.55f, 0), new Vector3(0.035f, 1.0f, 0.035f));
                    KS.Part(w, MeshGen.Cone(4, 0.06f, 0.3f), steel, new Vector3(0, 1.55f, 0), Vector3.one);
                    KS.Part(w, KS.Cube, Mat.Lit(KS.Hex("3a6fd8"), 0, 0.3f), new Vector3(0, 1.38f, -0.09f), new Vector3(0.01f, 0.14f, 0.16f));
                    break;
                case "Badger_Warrior": // tek elli savaş baltası
                    KS.Part(w, KS.Cylinder, wood, new Vector3(0, 0.25f, 0), new Vector3(0.04f, 0.38f, 0.04f));
                    KS.Part(w, KS.Cube, steel, new Vector3(0, 0.56f, 0.1f), new Vector3(0.03f, 0.22f, 0.2f));
                    KS.Part(w, KS.Cube, iron, new Vector3(0, 0.56f, -0.05f), new Vector3(0.05f, 0.07f, 0.08f));
                    break;
                case "Badger_King":    // iki elli savaş çekici, altın şeritli
                    KS.Part(w, KS.Cylinder, wood, new Vector3(0, 0.35f, 0), new Vector3(0.045f, 0.55f, 0.045f));
                    KS.Part(w, KS.Cube, iron, new Vector3(0, 0.88f, 0), new Vector3(0.36f, 0.2f, 0.2f));
                    KS.Part(w, KS.Cube, gold, new Vector3(0, 0.88f, 0), new Vector3(0.37f, 0.05f, 0.21f));
                    break;
                case "Elder":          // eğri ağaç asa, ucunda ay taşı
                    KS.Part(w, KS.Cylinder, wood, new Vector3(0, 0.4f, 0), new Vector3(0.03f, 0.75f, 0.03f));
                    KS.Part(w, KS.Sphere, Mat.Lit(KS.Hex("bfe4ff"), 0.1f, 0.95f, KS.Hex("6fb8ff") * 2.2f), new Vector3(0, 1.18f, 0), Vector3.one * 0.09f, shadows: false);
                    break;
                case "Guardian":       // dev taş-ay gürzü (iki elli ezme/yere vurma)
                    KS.Part(w, KS.Cylinder, iron, new Vector3(0, 0.9f, 0), new Vector3(0.13f, 1.4f, 0.13f));
                    KS.Part(w, KS.Cube, Mat.Lit(KS.Hex("6c6a73"), 0.1f, 0.3f), new Vector3(0, 2.45f, 0), new Vector3(1.1f, 0.75f, 0.75f));
                    KS.Part(w, KS.Cube, Mat.Lit(KS.Hex("b35cff"), 0, 0.9f, KS.Hex("8a2be2") * 2.5f), new Vector3(0, 2.45f, 0), new Vector3(1.12f, 0.12f, 0.77f), shadows: false);
                    break;
            }
        }

        // ---------------------------------------------------------------- Özel modeller
        /// <summary>
        /// Resources/Models/{name} altında bir prefab varsa onu kullanır (Tripo/Meshy/Mixamo modeli).
        /// Prefabın içinde Animator varsa "Speed" (float), "Attack", "Cast", "Spin", "Hit", "Die" (trigger) parametreleri beklenir.
        /// </summary>
        public static Rig TryCustomPublic(Transform parent, string name, float height) => TryCustom(parent, name, height);

        static Rig TryCustom(Transform parent, string name, float height = 1.75f)
        {
            var prefab = Resources.Load<GameObject>("Models/" + name);
            if (prefab == null) return null;
            var rig = parent.gameObject.AddComponent<Rig>();
            var model = KS.Node("Model", parent, Vector3.zero);
            var inst = Object.Instantiate(prefab, model);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            // Boyu oyundaki ölçüye getir (Tripo modelleri 1 birim boyunda gelir)
            var rends = inst.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                float h = b.size.y / Mathf.Max(0.0001f, model.lossyScale.y);
                if (h > 0.01f) inst.transform.localScale = Vector3.one * (height / h);
                foreach (var r in rends) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.updateWhenOffscreen = true;
            }
            ApplyTextures(inst, name);
            rig.model = model;
            rig.animator = inst.GetComponentInChildren<Animator>();
            if (rig.animator == null) rig.animator = inst.AddComponent<Animator>();
            var ctrl = Resources.Load<RuntimeAnimatorController>("Models/" + name + "_Anim");
            if (ctrl != null) rig.animator.runtimeAnimatorController = ctrl;
            rig.animator.applyRootMotion = false;
            rig.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Silah soketi: "WeaponSocket" varsa o, yoksa Mixamo sağ el kemiği.
            // Model T-pozdayken kılıcı dik tutacak şekilde yönü ayarlanır, sonra el kemiğini takip eder.
            var socket = FindDeep(inst.transform, "WeaponSocket");
            if (socket == null)
            {
                var hand = FindDeep(inst.transform, "mixamorig:RightHand") ?? FindDeep(inst.transform, "RightHand");
                if (hand != null)
                {
                    socket = new GameObject("WeaponSocket").transform;
                    socket.position = hand.position;
                    socket.rotation = Quaternion.LookRotation(parent.forward, Vector3.up);
                    socket.SetParent(hand, true);
                    socket.localScale = Vector3.one * (1f / Mathf.Max(0.0001f, hand.lossyScale.y));
                }
            }
            if (socket != null)
            {
                rig.weapon = socket;
                rig.externalWeapon = true;
                rig.SetWeaponHome(socket.parent);
                // Sırt soketi (büyük kılıçlar için): üst omurga kemiğine, kabza sağ omuzda
                var spine = FindDeep(inst.transform, "mixamorig:Spine2") ?? FindDeep(inst.transform, "Spine2");
                if (spine != null)
                {
                    var back = new GameObject("SirtSoketi").transform;
                    back.position = spine.position - parent.forward * height * 0.14f + parent.right * height * 0.1f + Vector3.up * height * 0.06f;
                    back.rotation = parent.rotation * Quaternion.Euler(0, 0, 150);
                    back.SetParent(spine, true);
                    back.localScale = Vector3.one * (1f / Mathf.Max(0.0001f, spine.lossyScale.y));
                    rig.backSocket = back;
                }
            }
            rig.aimL = rig.aimR = false;
            rig.CaptureBase();
            if (socket != null) rig.gameObject.AddComponent<WeaponFingerGrip>();   // 5.12: silahı kavrasın (parmaklar yumruk)
            return rig;
        }

        static readonly System.Collections.Generic.Dictionary<string, Material> charMats = new System.Collections.Generic.Dictionary<string, Material>();

        /// <summary>
        /// FBX içine gömülü dokular Unity'de her zaman bağlanmadığı için karakter materyalini kendimiz kurarız:
        /// Resources/Models/Tex/{ad}_Base ve {ad}_Normal dokularıyla URP/Lit.
        /// </summary>
        public static void ApplyTextures(GameObject inst, string name)
        {
            if (!charMats.TryGetValue(name, out var mat) || mat == null)
            {
                var baseTex = Resources.Load<Texture2D>("Models/Tex/" + name + "_Base");
                if (baseTex == null) return;
                mat = Mat.LitUnique(Color.white, 0.15f, 0.42f, default, baseTex);
                var normal = Resources.Load<Texture2D>("Models/Tex/" + name + "_Normal");
                if (normal != null)
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.SetFloat("_BumpScale", 1f);
                    mat.EnableKeyword("_NORMALMAP");
                }
                // Işıma dokusu (ör. Aldric'in lav kılıcının çatlakları): varsa parlar
                var emis = Resources.Load<Texture2D>("Models/Tex/" + name + "_Emission");
                if (emis != null)
                {
                    mat.SetTexture("_EmissionMap", emis);
                    mat.SetColor("_EmissionColor", Color.white * 2.2f);
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                mat.name = "KS_" + name;
                charMats[name] = mat;
            }
            foreach (var r in inst.GetComponentsInChildren<Renderer>())
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++) arr[i] = mat;
                r.sharedMaterials = arr;
            }
        }

        public static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
