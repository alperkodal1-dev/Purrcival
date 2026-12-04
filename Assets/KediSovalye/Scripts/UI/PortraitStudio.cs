using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>3.12 performans: RenderTexture'a çizen kameralar yalnız RT ekranda (etkin bir RawImage'da) görünürken çalışsın.
    /// Ekrandaki RawImage'lar 0.2 sn'de bir taranır (tek tarama bütün sorgulara yeter).</summary>
    public static class RtVisibility
    {
        static readonly HashSet<Texture> used = new HashSet<Texture>();
        static float nextScan = -1f;
        public static bool Shown(Texture t)
        {
            if (t == null) return false;
            if (Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + 0.2f;
                used.Clear();
                foreach (var raw in Object.FindObjectsByType<UnityEngine.UI.RawImage>(FindObjectsSortMode.None))
                    if (raw.texture != null && raw.isActiveAndEnabled && raw.canvas != null && raw.canvas.isActiveAndEnabled) used.Add(raw.texture);
            }
            return used.Contains(t);
        }
    }

    /// <summary>
    /// Oyun alanından uzakta küçük bir "stüdyo": konuşan karakterlerin canlı 3D portrelerini RenderTexture'a çizer
    /// (Warcraft 3'teki hareketli portreler gibi).
    /// </summary>
    public class PortraitStudio : MonoBehaviour
    {
        public static PortraitStudio I;
        public RenderTexture heroRT;
        public RenderTexture heroFullRT;   // Çanta: karakterin tamamı (ekipmanla)
        Camera fullCam;
        readonly Dictionary<string, RenderTexture> speakerRT = new Dictionary<string, RenderTexture>();
        readonly Dictionary<string, Transform> slots = new Dictionary<string, Transform>();
        Transform heroSlot;
        Camera heroCam;
        bool heroIsAldric;
        /// <summary>RenderTexture → onu çizen kamera. 3.12 performans: 12 kamera (her biri SSAO + derinlik geçişiyle) arenada da
        /// her kare çiziliyordu; artık yalnız RT'si ekranda bir RawImage'da görünen kameralar açık (RtVisibility).</summary>
        readonly Dictionary<RenderTexture, Camera> camOf = new Dictionary<RenderTexture, Camera>();
        static readonly Vector3 Origin = new Vector3(-3000, 0, 0);

        void LateUpdate()
        {
            foreach (var kv in camOf) if (kv.Value != null) kv.Value.enabled = RtVisibility.Shown(kv.Key);
        }

        public static void Create()
        {
            if (I != null) return;
            var go = new GameObject("PortraitStudio");
            DontDestroyOnLoad(go);
            go.transform.position = Origin;
            I = go.AddComponent<PortraitStudio>();
            I.Build();
        }

        void Build()
        {
            var key = new GameObject("isik").AddComponent<Light>();
            key.transform.SetParent(transform, false);
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(35, 150, 0);
            key.intensity = 1.1f; key.color = KS.Hex("ffe9cf");
            key.cullingMask = 1 << KS.LayerPortrait;
            key.shadows = LightShadows.None;
            heroRT = MakeRT();
            heroSlot = MakeSlot("hero", 0, heroRT, out heroCam);
            heroFullRT = new RenderTexture(512, 768, 16) { name = "TamBoy", antiAliasing = 2 };
            var fgo = new GameObject("tamBoyKamera");
            fgo.transform.SetParent(heroSlot, false);
            fullCam = fgo.AddComponent<Camera>();
            fullCam.cullingMask = 1 << KS.LayerPortrait;
            fullCam.clearFlags = CameraClearFlags.SolidColor;
            fullCam.backgroundColor = new Color(0, 0, 0, 0);
            fullCam.fieldOfView = 24f; fullCam.nearClipPlane = 0.1f; fullCam.farClipPlane = 30f;
            fullCam.targetTexture = heroFullRT; fullCam.depth = -10;
            camOf[heroFullRT] = fullCam;
            BuildHero();
            string[] ids = { "hero", "elder", "king", "aldric", "rat", "nyxmaw", "gnasher", "guardian", "shadewing", "bromgar" };
            for (int i = 0; i < ids.Length; i++)
            {
                var rt = MakeRT();
                speakerRT[ids[i]] = rt;
                var slot = MakeSlot("s_" + ids[i], i + 1, rt, out _);
                slots[ids[i]] = slot;
                BuildSpeaker(ids[i], slot);
            }
            // İlk görüntü: kameralar kapalı başlar, RT'ler boş kalmasın diye her biri bir kez çizilir
            foreach (var kv in camOf) if (kv.Value != null) kv.Value.Render();
        }

        static RenderTexture MakeRT() => new RenderTexture(256, 256, 16) { name = "Portre", antiAliasing = 2 };

        Transform MakeSlot(string name, int i, RenderTexture rt, out Camera cam)
        {
            var slot = new GameObject(name).transform;
            slot.SetParent(transform, false);
            slot.localPosition = new Vector3(i * 20f, 0, 0);
            var cgo = new GameObject("kamera");
            cgo.transform.SetParent(slot, false);
            cam = cgo.AddComponent<Camera>();
            cam.cullingMask = 1 << KS.LayerPortrait;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = KS.Hex("1c1a24");
            cam.fieldOfView = 24f;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 30f;
            cam.targetTexture = rt;
            cam.depth = -10;
            camOf[rt] = cam;
            cam.enabled = false;
            return slot;
        }

        static void Frame(Transform slot, float headHeight, float dist)
        {
            // Gerçek (Tripo) modellerin boyu farklı: görünen sınırlardan baş yüksekliğini bul
            var model = slot.Find("model");
            if (model != null)
            {
                bool any = false; var b = new Bounds();
                var rends = model.GetComponentsInChildren<SkinnedMeshRenderer>();
                var list = rends.Length > 0 ? (Renderer[])rends : model.GetComponentsInChildren<Renderer>();
                foreach (var r in list)
                {
                    if (r is ParticleSystemRenderer) continue;
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
                if (any && b.size.y > 0.1f)
                {
                    float top = b.max.y - slot.position.y;
                    float scale = headHeight / Mathf.Max(0.01f, top);
                    headHeight = top * 0.84f;
                    dist = dist / Mathf.Max(0.01f, scale) * 1.05f;
                }
            }
            var cam = slot.Find("kamera");
            // En sağlam yol: kafa kemiği varsa kamerayı doğrudan yüze hizala (yüz ortada, kafa sığar)
            var headBone = model != null ? (Models.FindDeep(model, "mixamorig:Head") ?? Models.FindDeep(model, "Head")) : null;
            if (headBone != null)
            {
                float H = Mathf.Max(0.3f, headBone.position.y - slot.position.y) * 1.3f;   // karakter boyu tahmini
                var face = headBone.position + Vector3.up * H * 0.08f;                     // kafanın ortası (kulaklar dahil)
                // Yüz yönü ayaktan (bazı modellerde kök ters dönük: kamera pelerine bakıyordu)
                var fwd = model.forward.Flat().normalized;
                // Ayak → parmak yönü (sol/sağ adlandırması modelden modele ters olabiliyor, ayak yönü değişmez)
                var ft = Models.FindDeep(model, "mixamorig:LeftFoot"); var toe = Models.FindDeep(model, "mixamorig:LeftToeBase");
                if (ft != null && toe != null) { var f2 = (toe.position - ft.position).Flat(); if (f2.sqrMagnitude > 1e-6f) fwd = f2.normalized; }
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                // Baş + omuzlar kadraja girsin (eskiden sadece göz görünüyordu)
                var look = face - Vector3.up * H * 0.06f;
                cam.position = look + fwd * H * 1.55f + Vector3.up * H * 0.06f;
                cam.LookAt(look);
                return;
            }
            cam.localPosition = new Vector3(0, headHeight, dist);
            cam.LookAt(slot.position + Vector3.up * headHeight * 0.97f);
        }

        /// <summary>Tam boy kamera: modelin gövdesini (kılıç hariç) baştan ayağa sığdırır, hafif açıyla.</summary>
        void FrameFull(Transform model)
        {
            if (fullCam == null) return;
            var rends = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            Bounds b = new Bounds(model.position + Vector3.up * 0.7f, Vector3.one * 1.4f);
            bool any = false;
            foreach (var r in rends) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            float h = Mathf.Max(0.5f, b.size.y) * 1.15f;
            float dist = h * 0.5f / Mathf.Tan(fullCam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.05f;
            var dir = Quaternion.Euler(8f, -20f, 0) * Vector3.forward;   // Hafif yandan, hafif yukarıdan
            fullCam.transform.position = b.center + dir * dist;
            fullCam.transform.LookAt(b.center);
        }

        void Clear(Transform slot)
        {
            for (int i = slot.childCount - 1; i >= 0; i--)
            {
                var c = slot.GetChild(i);
                if (c.name == "kamera" || c.name == "tamBoyKamera") continue;
                c.SetParent(null, false);   // Destroy kare sonunda: yeni model kadrajlanırken Find("model") eskisini bulmasın
                Destroy(c.gameObject);
            }
        }

        void BuildHero()
        {
            Clear(heroSlot);
            var holder = new GameObject("model").transform;
            holder.SetParent(heroSlot, false);
            if (heroIsAldric) { Models.Arslan(holder); Frame(heroSlot, 2.55f, 1.9f); GearVisuals.Refresh(holder.gameObject, true); }
            else
            {
                Models.CatKnight(holder, new Models.CatOpts { swordId = SaveSystem.Data.equipped });
                Frame(heroSlot, 1.45f, 1.6f);
                GearVisuals.Refresh(holder.gameObject);   // Kuşanılan miğfer/zırh/çizme önizlemede de görünsün
            }
            KS.SetLayerRecursive(holder.gameObject, KS.LayerPortrait);
            FrameFull(holder);
        }

        void BuildSpeaker(string id, Transform slot)
        {
            var holder = new GameObject("model").transform;
            holder.SetParent(slot, false);
            switch (id)
            {
                case "hero":
                    Models.CatKnight(holder, new Models.CatOpts { swordId = SaveSystem.Data.equipped });
                    GearVisuals.Refresh(holder.gameObject);   // diyalog portresinde de kuşanılan miğfer görünsün
                    Frame(slot, 1.45f, 1.6f); break;
                case "elder": Models.CatKnight(holder, new Models.CatOpts { elder = true, fur = KS.Hex("c9c4bd") }); Frame(slot, 1.45f, 1.6f); break;
                case "king": Models.Rat(holder, Models.RatKind.Kral); Frame(slot, 1.55f, 1.8f); break;
                case "aldric": Models.Arslan(holder); GearVisuals.Refresh(holder.gameObject, true); Frame(slot, 2.55f, 1.9f); break;
                case "nyxmaw": Models.Wyrm(holder); Frame(slot, 4f, 4.5f); break;
                case "gnasher": Models.Rat(holder, Models.RatKind.Kaptan); Frame(slot, 2.2f, 2.2f); break;
                case "shadewing": Models.Shadewing(holder); Frame(slot, 2.6f, 3f); break;
                case "bromgar": Folk.Model(holder, "Badger_King"); Frame(slot, 1.45f, 1.6f); break;
                case "guardian":
                    if (Models.Guardian(holder) == null)
                        Models.CatKnight(holder, new Models.CatOpts { overrideMat = Mat.Lit(Color.white, 0.05f, 0.25f, default, Tex.Stone(12, KS.Hex("6f6a7a"), KS.Hex("a49eb0"))), bow = false });
                    Frame(slot, 1.45f, 1.6f); break;
                default: Models.Rat(holder, Models.RatKind.Asker); Frame(slot, 0.95f, 1.3f); break;
            }
            KS.SetLayerRecursive(holder.gameObject, KS.LayerPortrait);
        }

        public RenderTexture Speaker(string id) => speakerRT.TryGetValue(id, out var rt) ? rt : speakerRT["rat"];

        public void SetHero(bool aldric)
        {
            if (heroIsAldric == aldric) return;
            heroIsAldric = aldric;
            BuildHero();
        }

        public void RefreshHeroSword()
        {
            if (!heroIsAldric) BuildHero();
            if (slots.TryGetValue("hero", out var s)) { Clear(s); BuildSpeaker("hero", s); }
        }
    }
}
