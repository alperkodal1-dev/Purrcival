using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Kullanıcı (3.12): "Arenaya mobil kontrol de ekle optimize et oyun mobilde oynanacak".
    /// Telefonda (ya da -mobileUI ile bilgisayarda deneme): sol altta yüzen joystick (kameraya göre yürüme, karakter yürüdüğü yöne döner),
    /// ekranın geri kalanında tek parmak sürükleme = kamera, iki parmak kıstırma = yakınlaştırma, kısa dokunma = hedef seç + saldır / yere yürü.
    /// Sağda Zıpla ve Hedef (Tab) düğmeleri; yetenek çubuğu ve Auto Attack zaten dokunulabilir düğmeler.
    /// Mobil performans: SSAO kapalı, nesne başına 2 ek ışık, gölge mesafesi kısa, 60 FPS hedefi.
    /// </summary>
    public class ArenaMobile : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public static readonly bool Forced = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mobileUI") >= 0;
        public static bool On => Application.isMobilePlatform || Forced;

        /// <summary>Joystick vektörü (-1..1). Sıfırsa joystick bırakılmış.</summary>
        public static Vector2 Move;
        public static bool StickHeld;

        RectTransform area, baseRt, knob;
        int pointerId = -99;
        const float Radius = 120f;
        static readonly Vector2 Home = new Vector2(260, 250);

        public static void Build(RectTransform hud, ArenaMatch m)
        {
            if (!On) return;
            Input.simulateMouseWithTouches = false;   // dokunmayı ArenaCamera kendisi okur (joystick parmağı kamerayı çevirmesin)
            Optimize();

            // Sol alt joystick alanı (ekranın sol %40'ı, alt yarısı) — dokunulan yerde belirir
            var area = UISkin.Rect("MobilJoystick", hud, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(760, 620));
            area.SetAsFirstSibling();   // yetenek çubuğu ve düğmeler üstte kalsın (dokunuşu onlar alır)
            var hit = area.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true;
            var j = area.gameObject.AddComponent<ArenaMobile>();
            j.area = area;
            j.baseRt = UISkin.Rect("taban", area, Vector2.zero, new Vector2(0.5f, 0.5f), Home, new Vector2(Radius * 2, Radius * 2));
            UISkin.Img(j.baseRt, UISkin.Round, new Color(0.05f, 0.04f, 0.08f, 0.35f)).raycastTarget = false;
            UISkin.Img(UISkin.Stretch("halka", j.baseRt, 0), UISkin.Ring, new Color(UISkin.Gold.r, UISkin.Gold.g, UISkin.Gold.b, 0.55f)).raycastTarget = false;
            j.knob = UISkin.Rect("topuz", j.baseRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110, 110));
            UISkin.Img(j.knob, UISkin.Round, new Color(UISkin.Gold.r, UISkin.Gold.g, UISkin.Gold.b, 0.8f)).raycastTarget = false;
            UISkin.Img(UISkin.Stretch("ic", j.knob, 14), UISkin.Round, new Color(0.25f, 0.17f, 0.05f, 0.6f)).raycastTarget = false;

            // Sağda büyük dokunma düğmeleri: Zıpla, Hedef değiştir
            RoundButton(hud, "MobilZipla", new Vector2(-150, 400), 150, "JUMP", () => m.player?.Jump());
            RoundButton(hud, "MobilHedef", new Vector2(-330, 470), 120, "TARGET", () => m.player?.TabTarget());
        }

        static void RoundButton(RectTransform hud, string name, Vector2 pos, float size, string label, System.Action click)
        {
            var rt = UISkin.Rect(name, hud, new Vector2(1, 0), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var bg = UISkin.Img(rt, UISkin.Round, new Color(0.08f, 0.06f, 0.1f, 0.6f));
            UISkin.Img(UISkin.Stretch("halka", rt, -3), UISkin.Ring, UISkin.Gold).raycastTarget = false;
            var t = UISkin.Label(UISkin.Stretch("yazi", rt, 0), label, size > 130 ? 30 : 24, UISkin.Parchment, TextAnchor.MiddleCenter, true);
            t.raycastTarget = false; t.gameObject.AddComponent<Outline>().effectColor = Color.black;
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = bg;
            b.onClick.AddListener(() => click());
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (pointerId != -99) return;
            pointerId = e.pointerId;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var lp);
            baseRt.anchoredPosition = lp + area.rect.size * area.pivot;
            StickHeld = true;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRt, e.position, e.pressEventCamera, out var lp);
            var v = Vector2.ClampMagnitude(lp, Radius);
            knob.anchoredPosition = v;
            Move = v / Radius;
            if (Move.magnitude < 0.12f) Move = Vector2.zero;   // ölü bölge
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != pointerId) return;
            Release();
        }

        void Release()
        {
            pointerId = -99;
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            if (baseRt != null) baseRt.anchoredPosition = Home;
            Move = Vector2.zero; StickHeld = false;
        }

        void OnDisable() => Release();

        /// <summary>Telefon ayarları: SSAO kapalı (tam ekran ek geçiş), 2 ek ışık, kısa gölge, 60 FPS.</summary>
        static bool optimized;
        public static void Optimize()
        {
            if (optimized || !Application.isMobilePlatform) return;
            optimized = true;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            urp.maxAdditionalLightsCount = 2;
            urp.shadowDistance = Mathf.Min(urp.shadowDistance, 40f);
            urp.shadowCascadeCount = 1;
            // Renderer özellikleri: SSAO kapat (telefonda en pahalı geçiş)
            var f = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance);
            if (f?.GetValue(urp) is ScriptableRendererData[] list)
                foreach (var rd in list)
                {
                    if (rd == null) continue;
                    foreach (var feat in rd.rendererFeatures)
                        if (feat != null && feat.GetType().Name.Contains("ScreenSpaceAmbientOcclusion")) feat.SetActive(false);
                }
        }
    }
}
