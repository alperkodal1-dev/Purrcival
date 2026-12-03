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
        Transform holder;
        Camera cam;
        public float yaw = -20f;

        public static ArenaModelPreview Create(Champion c, ArenaWeapon weapon, float slot = 0f, int rtW = 560, int rtH = 760)
        {
            var go = new GameObject("KarakterOnizleme");
            go.transform.position = new Vector3(slot * 40f, -800f, 0f);   // birden çok önizleme (lobi kartları) birbirini görmesin
            var p = go.AddComponent<ArenaModelPreview>();
            p.holder = new GameObject("model").transform;
            p.holder.SetParent(go.transform, false);
            bool rogue = c == Champion.Rogue;
            Rig rig;
            if (c == Champion.Hunter)
            {
                rig = Models.TryCustomPublic(p.holder, "Hunter_Gnasher", 2.5f);
                if (rig != null && rig.weapon != null) { ArenaFighter.BuildRifleStatic(rig.weapon); rig.gameObject.AddComponent<RifleGrip>().rifle = rig.weapon.GetChild(rig.weapon.childCount - 1); var fg = rig.GetComponent<WeaponFingerGrip>(); if (fg != null) fg.twoHanded = true; }
            }
            else if (c == Champion.Warlock)
            {
                rig = Models.TryCustomPublic(p.holder, "Warlock_RatKing", 2.7f);
                if (rig != null && rig.weapon != null) Models.RatWeapon(rig.weapon, Models.RatKind.Kral);
            }
            else rig = rogue ? Models.CatKnight(p.holder, new Models.CatOpts { swordId = "patikoy" }) : Models.Arslan(p.holder);
            if (rig != null && !ChampInfo.Ranged(c))
            {
                rig.SetSheathed(false, true);
                ArenaFighter.ApplyWeaponVisual(rig, rogue, weapon);
            }
            float h = rogue ? 1.8f : c == Champion.Warrior ? 3.0f : c == Champion.Hunter ? 2.5f : 2.7f;
            // Zemin: yumuşak koyu disk (model havada durmasın)
            KS.Part(go.transform, MeshGen.Ring(0f, h * 0.45f, 48, true), Mat.FxAlpha(new Color(0.05f, 0.04f, 0.08f, 0.55f)), Vector3.up * 0.01f, Vector3.one, new Vector3(90, 0, 0), shadows: false, name: "golge");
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

        // ---- Canlı portre (hikâyedeki PortraitStudio gibi): kamera kafaya yakın, karakter Idle'da nefes alır, göz kırpar
        float modelH;
        public static ArenaModelPreview CreatePortrait(Champion c, ArenaWeapon weapon, float slot, int size = 256, bool mirror = false)
        {
            var p = Create(c, weapon, slot, size, size);
            p.yaw = mirror ? 28f : -28f;
            p.FrameHead(c);
            return p;
        }
        void FrameHead(Champion c)
        {
            float h = c == Champion.Rogue ? 1.8f : c == Champion.Warrior ? 3.0f : c == Champion.Hunter ? 2.5f : 2.7f;
            modelH = h;
            Transform head = FindDeep(holder, "Head");
            var hp = head != null ? head.position : holder.position + Vector3.up * h * 0.82f;
            cam.fieldOfView = 26f;
            cam.transform.position = hp + new Vector3(0f, h * 0.03f, h * 0.5f);
            cam.transform.LookAt(hp + Vector3.up * h * 0.01f);
            cam.backgroundColor = new Color(0.05f, 0.045f, 0.07f, 1f);
        }
        static Transform FindDeep(Transform t, string suffix)
        {
            if (t.name.EndsWith(suffix)) return t;
            foreach (Transform ch in t) { var r = FindDeep(ch, suffix); if (r != null) return r; }
            return null;
        }

        void Update()
        {
            if (holder != null) holder.localRotation = Quaternion.Slerp(holder.localRotation, Quaternion.Euler(0f, yaw, 0f), 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));
            // Sonradan eklenen parçacıklar (silah parıltısı) da önizleme katmanında kalsın
            if (Time.frameCount % 30 == 0) KS.SetLayerRecursive(gameObject, KS.LayerPortrait);
        }

        void OnDestroy()
        {
            if (cam != null) cam.targetTexture = null;
            if (rt != null) { rt.Release(); Destroy(rt); }
        }
    }
}
