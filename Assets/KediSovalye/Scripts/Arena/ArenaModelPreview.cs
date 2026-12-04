using UnityEngine;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Karakter penceresi (WoW "Character Info") için 3D model önizlemesi: dünyanın uzağında (y = -800) şampiyon modeli,
    /// silahları elde, kendi kamerasıyla (portre katmanı) bir RenderTexture'a çizilir. Fareyle döndürülür.
    /// Ana kamera bu katmanı görmez; arena sahnesini etkilemez.
    /// </summary>
    public class ArenaModelPreview : MonoBehaviour
    {
        public RenderTexture rt;
        public Transform holder;
        Camera cam;
        public float yaw = -20f;

        /// <summary>Şampiyon modeli + silahı (efsanevi görünüm dahil): önizleme, giriş ekranı vitrini aynı kurulumu kullanır.</summary>
        public static Rig BuildChampion(Transform holder, Champion c, ArenaWeapon weapon)
        {
            bool rogue = c == Champion.Rogue;
            Rig rig;
            if (c == Champion.Hunter)
            {
                rig = Models.TryCustomPublic(holder, "Hunter_Gnasher", 2.5f);
                if (rig != null && rig.weapon != null) { ArenaFighter.BuildRifleStatic(rig.weapon); rig.gameObject.AddComponent<RifleGrip>().rifle = rig.weapon.GetChild(rig.weapon.childCount - 1); var fg = rig.GetComponent<WeaponFingerGrip>(); if (fg != null) fg.twoHanded = true; }
            }
            else if (c == Champion.Warlock)
            {
                rig = Models.TryCustomPublic(holder, "Warlock_RatKing", 2.7f);
                if (rig != null && rig.weapon != null && !StaffWalk.Build(rig, 2.7f)) { Models.RatWeapon(rig.weapon, Models.RatKind.Kral); var fgw = rig.GetComponent<WeaponFingerGrip>(); if (fgw != null) { fgw.alignRod = true; fgw.scepter = true; } }
            }
            else
            {
                rig = rogue ? Models.CatKnight(holder, new Models.CatOpts { swordId = "patikoy" }) : Models.Arslan(holder);
                // oyundaki gibi: Aldric'in varsayılan kılıcı Celestial Aegis (6.12)
                if (!rogue && rig != null && rig.weapon != null && Resources.Load<GameObject>("Models/Sword_aegis") != null) Models.BuildSword(rig.weapon, Models.ArenaAegis, Models.AldricSwordScale);
                WeaponFingerGrip.EnableAlign(rig);
            }
            if (rig != null && !ChampInfo.Ranged(c)) rig.SetSheathed(false, true);
            if (rig != null) ArenaFighter.ApplyWeaponVisual(rig, rogue, weapon);
            return rig;
        }

        public static float Height(Champion c) => c == Champion.Rogue ? 1.8f : c == Champion.Warrior ? 3.0f : c == Champion.Hunter ? 2.5f : 2.7f;

        public static ArenaModelPreview Create(Champion c, ArenaWeapon weapon, float slot = 0f, int rtW = 560, int rtH = 760) => Create(c, weapon, slot, rtW, rtH, true);
        public static ArenaModelPreview Create(Champion c, ArenaWeapon weapon, float slot, int rtW, int rtH, bool stance)
        {
            var go = new GameObject("KarakterOnizleme");
            go.transform.position = new Vector3(slot * 40f, -800f, 0f);   // birden çok önizleme (lobi kartları) birbirini görmesin
            var p = go.AddComponent<ArenaModelPreview>();
            p.holder = new GameObject("model").transform;
            p.holder.SetParent(go.transform, false);
            bool rogue = c == Champion.Rogue;
            var rig = BuildChampion(p.holder, c, weapon);
            p.modelHeightGuess = Height(c);
            // Kullanıcı (Arena178): "karakter seçme ekranındaki duruşunu da değiştir" — Aldric bütün önizlemelerde (kartlar, lobi,
            // Legendary, Dressing Room, portre) giriş ekranındaki gibi ayakta, kılıcı iki eliyle yüzünün önünde dik tutar
            if (stance && c == Champion.Warrior)
            {
                var tk = p.holder.gameObject.AddComponent<TitleKnight>();
                tk.plainStand = true; tk.eyes = false; tk.height = Height(c);   // Arena178: "stand modunda, düz" — kılıç sırtta, kollar yanda
            }
            float h = rogue ? 1.8f : c == Champion.Warrior ? 3.0f : c == Champion.Hunter ? 2.5f : 2.7f;
            // Zemin: yumuşak koyu disk (model havada durmasın)
            KS.Part(go.transform, MeshGen.Ring(0f, h * 0.45f, 48, true), Mat.FxAlpha(new Color(0.05f, 0.04f, 0.08f, 0.55f)), Vector3.up * 0.01f, Vector3.one, Vector3.zero, shadows: false, name: "golge");
            p.rt = new RenderTexture(rtW, rtH, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "KarakterRT" };
            p.cam = new GameObject("kamera").AddComponent<Camera>();
            p.cam.transform.SetParent(go.transform, false);
            p.cam.transform.localPosition = new Vector3(0f, h * 0.56f, h * 2.55f);
            p.cam.transform.LookAt(go.transform.position + Vector3.up * h * 0.5f);
            p.cam.fieldOfView = 32f;
            p.cam.nearClipPlane = 0.1f; p.cam.farClipPlane = 40f;
            p.cam.clearFlags = CameraClearFlags.SolidColor;
            p.cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            p.cam.cullingMask = 1 << KS.LayerPortrait;
            p.cam.targetTexture = p.rt;
            // Işıklar (sadece önizleme katmanı): sıcak ana ışık, soğuk kenar ışığı, alttan dolgu
            void Light(Vector3 pos, Color col, float inten, LightType type)
            {
                var l = new GameObject("isik").AddComponent<Light>();
                l.transform.SetParent(go.transform, false);
                l.transform.localPosition = pos; l.transform.LookAt(go.transform.position + Vector3.up * h * 0.5f);
                l.type = type; l.color = col; l.intensity = inten; l.range = h * 6f; l.shadows = LightShadows.None;
                l.cullingMask = 1 << KS.LayerPortrait;
            }
            Light(new Vector3(h * 1.2f, h * 1.4f, h * 1.6f), new Color(1f, 0.92f, 0.8f), 1.4f, LightType.Directional);
            Light(new Vector3(-h * 1.4f, h * 1.1f, -h * 1.2f), new Color(0.55f, 0.65f, 1f), 3.5f, LightType.Point);
            Light(new Vector3(0f, h * 0.2f, h * 1.5f), new Color(0.9f, 0.75f, 0.6f), 1.2f, LightType.Point);
            KS.SetLayerRecursive(go, KS.LayerPortrait);
            return p;
        }

        public void Rotate(float deg) { yaw += deg; }

        // ---- Efsanevi vitrin (kullanıcı 4.12: "sağ tarafta 3D silahın modeli dönsün etrafında"): yalnız silah, kendi ekseninde döner.
        // Silah oyundaki kurulumla (ApplyWeaponVisual) şampiyonun elinde kurulur, sonra kopyalanıp karakter silinir — böylece
        // efsanevi görünüm (Aethercoil, StormSpear, altın Moonfangs, Dawnbound) birebir aynı kalır.
        public float spinSpeed;
        public static ArenaModelPreview CreateWeapon(Champion c, ArenaWeapon weapon, float slot, int rtW = 500, int rtH = 640)
        {
            var p = Create(c, weapon, slot, rtW, rtH, false);
            p.spinSpeed = 38f; p.yaw = 0f;
            var g = p.transform.Find("golge"); if (g != null) Destroy(g.gameObject);
            p.StartCoroutine(p.IsolateWeapon(c));
            return p;
        }

        System.Collections.IEnumerator IsolateWeapon(Champion c)
        {
            yield return null;   // silah parçaları (Meshy modelleri, parıltılar) otursun
            var rig = holder != null ? holder.GetComponentInChildren<Rig>(true) : null;
            if (rig == null) yield break;
            var nodes = new System.Collections.Generic.List<Transform>();
            if (rig.weapon != null) nodes.Add(rig.weapon);
            if (c == Champion.Rogue && rig.offhand != null) nodes.Add(rig.offhand);
            var pivot = new GameObject("silahVitrini").transform;
            pivot.SetParent(holder, false);
            float h = Height(c);
            pivot.localPosition = Vector3.up * h * 0.5f;
            var copies = new System.Collections.Generic.List<Transform>();
            foreach (var n in nodes)
            {
                var cp = Instantiate(n.gameObject, pivot).transform;
                cp.name = "silah";
                foreach (var mb in cp.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(mb);
                foreach (var tr in cp.GetComponentsInChildren<TrailRenderer>(true)) Destroy(tr);
                cp.localPosition = Vector3.zero; cp.localRotation = Quaternion.identity; cp.localScale = n.lossyScale;
                copies.Add(cp);
            }
            // Arena170: Rig bazı modellerde doğrudan "model" düğümünün üstünde; Destroy(rig.gameObject) kopyaları da siliyordu
            // (NullReference, boş vitrin). Karakteri silmek yerine yalnız görünmez yap.
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true)) if (!r.transform.IsChildOf(pivot)) r.enabled = false;
            foreach (var ps in holder.GetComponentsInChildren<ParticleSystem>(true)) if (!ps.transform.IsChildOf(pivot) && !pivot.IsChildOf(ps.transform)) ps.gameObject.SetActive(false);
            bodies = new SkinnedMeshRenderer[0]; portrait = false;
            yield return null;
            copies.RemoveAll(x => x == null);
            if (copies.Count == 0) yield break;
            // Her silahı dik çevir (en uzun ekseni yukarı) ve ortala; hançer çiftini yan yana koy
            float maxLen = 0.1f;
            for (int i = 0; i < copies.Count; i++)
            {
                var cp = copies[i];
                var b = VisualBounds(cp);
                var e = b.size;
                if (e.x >= e.y && e.x >= e.z) cp.rotation = Quaternion.Euler(0, 0, 90f) * cp.rotation;
                else if (e.z >= e.y && e.z >= e.x) cp.rotation = Quaternion.Euler(90f, 0, 0) * cp.rotation;
                b = VisualBounds(cp);
                cp.position += pivot.position - b.center;
                maxLen = Mathf.Max(maxLen, b.size.y);
            }
            if (copies.Count == 2)
            {
                float gap = maxLen * 0.16f;
                copies[0].position += pivot.right * -gap; copies[1].position += pivot.right * gap;
                copies[0].RotateAround(copies[0].position, pivot.forward, 12f); copies[1].RotateAround(copies[1].position, pivot.forward, -12f);
            }
            // Kamera: silah boyunun ~%80'i kadrajı doldursun
            float dist = maxLen * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.25f;
            cam.transform.position = pivot.position + transform.forward * dist;
            cam.transform.LookAt(pivot.position);
            cam.farClipPlane = dist * 4f + 10f;
            foreach (var l in GetComponentsInChildren<Light>(true)) { l.range = Mathf.Max(l.range, dist * 3f); }
            KS.SetLayerRecursive(gameObject, KS.LayerPortrait);
        }

        static Bounds VisualBounds(Transform t)
        {
            bool any = false; var b = new Bounds(t.position, Vector3.zero);
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        // ---- Canlı portre (hikâyedeki PortraitStudio gibi): kamera kafaya yakın, karakter Idle'da nefes alır, göz kırpar
        float modelH;
        public static ArenaModelPreview CreatePortrait(Champion c, ArenaWeapon weapon, float slot, int size = 256, bool mirror = false)
        {
            var p = Create(c, weapon, slot, size, size, false);   // portre: kılıç yüzün önüne gelmesin
            p.yaw = mirror ? 28f : -28f;
            p.FrameHead(c);
            return p;
        }
        void FrameHead(Champion c)
        {
            float h = c == Champion.Rogue ? 1.8f : c == Champion.Warrior ? 3.0f : c == Champion.Hunter ? 2.5f : 2.7f;
            modelH = h;
            portraitHead = FindBone(holder, "Head") ?? FindDeep(holder, "Head");
            portraitTop = FindBone(holder, "HeadTop_End");
            cam.fieldOfView = 26f;
            cam.backgroundColor = new Color(0.05f, 0.045f, 0.07f, 1f);
            portrait = true; camInit = false;
            // Yüz ışığı: gece sahnesinde (giriş ekranı) ortam ışığı çok düşük; siyah tüylü Purrcival portrede görünmüyordu (Arena58)
            var fl = new GameObject("yuzIsigi").AddComponent<Light>();
            fl.transform.SetParent(cam.transform, false); fl.transform.localPosition = new Vector3(h * 0.12f, h * 0.08f, 0f);
            fl.type = LightType.Point; fl.color = new Color(1f, 0.93f, 0.85f); fl.intensity = 2.2f; fl.range = h * 1.6f; fl.shadows = LightShadows.None;
            fl.cullingMask = 1 << KS.LayerPortrait;
            fl.gameObject.layer = KS.LayerPortrait;
            AimPortrait(1f);
        }

        // Arena40: kafa kemiği model oluşturulur oluşturulmaz (animasyon daha bir kare oynamadan) okunuyordu →
        // Aldric'te kask tepesi, kedide boyun kürkü görünüyordu. Artık her kare animasyondan sonra yüzün ortası
        // (Head ile HeadTop_End arası) izlenir.
        bool portrait, camInit;
        Transform portraitHead, portraitTop;
        Vector3 camCenter;
        void AimPortrait(float k)
        {
            if (cam == null) return;
            float h = modelH;
            Vector3 c;
            if (portraitHead != null && portraitTop != null) c = Vector3.Lerp(portraitHead.position, portraitTop.position, 0.4f);
            else if (portraitHead != null) c = portraitHead.position + Vector3.up * h * 0.05f;
            else c = transform.position + Vector3.up * h * 0.86f;
            // Kafa kemiği dönen gövdeyle yana kayabilir; kamera yalnız yüksekliği ve ileri-geri izler, model ortada kalır
            // Arena62 teşhisi: kedinin kafası bekleme duruşunda merkezden ~0.4 m yanda; x'i merkeze kilitlemek kafayı kadraj dışına atıyordu
            c.x = Mathf.Lerp(transform.position.x, c.x, 0.9f); c.z = Mathf.Lerp(transform.position.z, c.z, 0.5f);
            // Arena58-60: giriş ekranında Rogue portresi boştu (kamera kafanın üstüne bakıyordu). Kafa noktası gövde
            // sınırlarının dışındaysa ya da tepeye çok uzaksa, kadraj gövdenin üst kısmına göre kurulur.
            if (TryBodyBounds(out var bb))
            {
                float topY = bb.max.y;
                bool off = c.y > topY + h * 0.02f || c.y < topY - h * 0.35f || Mathf.Abs(c.x - bb.center.x) > bb.extents.x + 0.1f;
                if (off) c = new Vector3(bb.center.x, topY - h * 0.13f, bb.center.z);
            }
            camCenter = camInit ? Vector3.Lerp(camCenter, c, k) : c; camInit = true;
            cam.transform.position = camCenter + new Vector3(0f, h * 0.025f, h * 0.55f);
            cam.transform.LookAt(camCenter);
        }
        void LateUpdate()
        {
            if (portrait) AimPortrait(1f - Mathf.Exp(-Time.unscaledDeltaTime * 6f));
            else if (inspectable) AimInspect();
        }

        // ---- Silah inceleme (kullanıcı, Arena178: "legendary kısmında oyuncu silahı karakterin elinde 3D görünümle inceleyebilsin"):
        // tekerlek / çift tık / büyüteç düğmesiyle kamera gövdeden eldeki silaha yaklaşır; sürükleyince karakter döner (silah da).
        public bool inspectable;
        public float zoomTarget;
        float zoom; bool homeInit; Vector3 camHome, lookHome; Transform inspectWeapon;
        public void Zoom(float d) { zoomTarget = Mathf.Clamp01(zoomTarget + d); }
        public void ToggleInspect() { zoomTarget = zoomTarget > 0.5f ? 0f : 1f; }
        public bool Inspecting => zoomTarget > 0.5f;
        void AimInspect()
        {
            if (cam == null || holder == null) return;
            if (!homeInit)
            {
                homeInit = true; camHome = cam.transform.position; lookHome = camHome + cam.transform.forward * Vector3.Distance(camHome, transform.position + Vector3.up * modelHeightGuess * 0.5f);
                var rg = holder.GetComponentInChildren<Rig>(true); inspectWeapon = rg != null ? rg.weapon : null;
            }
            var tkn = holder.GetComponent<TitleKnight>();
            if (tkn != null && tkn.Blade != null) inspectWeapon = tkn.Blade;   // Aldric: kılıç iki elde (kopya), eldeki asıl silah gizli
            zoom = Mathf.Lerp(zoom, zoomTarget, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 7f));
            if (zoom < 0.002f && zoomTarget <= 0f) { cam.transform.position = camHome; cam.transform.LookAt(lookHome); return; }
            Vector3 wc = lookHome; float wl = modelHeightGuess * 0.4f;
            if (inspectWeapon != null) { var b = VisualBounds(inspectWeapon); if (b.size.sqrMagnitude > 1e-4f) { wc = b.center; wl = b.size.magnitude; } }
            float e = Mathf.SmoothStep(0f, 1f, zoom);
            var look = Vector3.Lerp(lookHome, wc, e);
            var dir = (camHome - lookHome).normalized;
            float d0 = Vector3.Distance(camHome, lookHome);
            float d1 = Mathf.Clamp(wl * 0.62f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), modelHeightGuess * 0.35f, d0 * 0.8f);   // silahın tamamı kadrajda
            cam.transform.position = look + dir * Mathf.Lerp(d0, d1, e);
            cam.transform.LookAt(look);
        }
        float modelHeightGuess = 2.5f;

        public string DebugInfo => $"head={(portraitHead != null ? portraitHead.name + portraitHead.position : "yok")} top={(portraitTop != null ? portraitTop.name + portraitTop.position : "yok")} center={camCenter} body={(TryBodyBounds(out var bb) ? bb.ToString() : "yok")}";
        SkinnedMeshRenderer[] bodies;
        bool TryBodyBounds(out Bounds b)
        {
            b = default;
            if (bodies == null && holder != null) bodies = holder.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (bodies == null) return false;
            bool any = false;
            foreach (var r in bodies)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return any;
        }

        static Transform FindBone(Transform t, string name)
        {
            // Tam ad eşleşmesi (mixamorig:Head / Head); "AxeHead" gibi parçalar yanlışlıkla seçilmesin
            if (t.name == name || t.name.EndsWith(":" + name)) return t;
            foreach (Transform ch in t) { var r = FindBone(ch, name); if (r != null) return r; }
            return null;
        }
        static Transform FindDeep(Transform t, string suffix)
        {
            if (t.name.EndsWith(suffix)) return t;
            foreach (Transform ch in t) { var r = FindDeep(ch, suffix); if (r != null) return r; }
            return null;
        }

        void Update()
        {
            if (cam != null) cam.enabled = RtVisibility.Shown(rt);   // 3.12 performans: ekranda değilse çizme
            if (spinSpeed != 0f) yaw += spinSpeed * Time.unscaledDeltaTime;
            if (holder != null) holder.localRotation = Quaternion.Slerp(holder.localRotation, Quaternion.Euler(0f, yaw, 0f), 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));
            // Sonradan eklenen parçacıklar (silah parıltısı) da önizleme katmanında kalsın
            if (Time.frameCount % 30 == 0)
            {
                KS.SetLayerRecursive(gameObject, KS.LayerPortrait);
                // Kafa portresinde silah parıltısı/dumanı kameranın önünü kapatıyordu (Arena48: oyuncu Rogue portresi simsiyah)
                if (portrait) foreach (var pr in GetComponentsInChildren<ParticleSystemRenderer>()) pr.enabled = false;
            }
        }

        void OnDestroy()
        {
            if (cam != null) cam.targetTexture = null;
            if (rt != null) { rt.Release(); Destroy(rt); }
        }
    }
}
