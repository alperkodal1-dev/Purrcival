using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KediSovalye
{
    /// <summary>
    /// Tüm arayüz: Warcraft 3 tarzı HUD (portre, can/mana, yetenekler, minimap), diyaloglar, menüler.
    /// Telefon (dokunmatik) ve bilgisayar (klavye/fare) için birlikte çalışır.
    /// </summary>
    public partial class UI : MonoBehaviour
    {
        public static UI I;
        Canvas canvas;
        RectTransform root, hud, menuLayer, overlayLayer;
        Hero hero;

        // HUD parçaları
        Image hpFill, mpFill, xpFill, bossFill;
        Text hpText, mpText, levelText, nameText, objectiveText, goldText, potionText, bossName, toastText, interactText;
        public string ObjectiveText => objectiveText ? objectiveText.text : "";
        RectTransform bossBar, interactBtn, toastBox;
        RawImage portrait, minimap;
        readonly List<AbilityButton> abilityButtons = new List<AbilityButton>();
        public List<AbilityButton> AbilityButtons => abilityButtons;
        float toastT;
        Unit boss;
        Image fade;
        readonly List<Image> enemyBars = new List<Image>();
        GameObject pausePanel;

        public static void Create()
        {
            if (I != null) return;
            UISkin.Init();
            var go = new GameObject("UI");
            DontDestroyOnLoad(go);
            I = go.AddComponent<UI>();
            I.Build();
        }

        void Build()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.6f;
            gameObject.AddComponent<GraphicRaycaster>();
            if (FindEventSystem() == null)
            {
                var es = new GameObject("EventSystem");
                DontDestroyOnLoad(es);
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
            root = UISkin.Stretch("SafeArea", transform);
            root.gameObject.AddComponent<SafeArea>();
            hud = UISkin.Stretch("HUD", root);
            menuLayer = UISkin.Stretch("Menus", root);
            overlayLayer = UISkin.Stretch("Overlay", transform);
            fade = UISkin.Img(overlayLayer, UISkin.Square, new Color(0, 0, 0, 0), "fade");
            fade.raycastTarget = false;
            hud.gameObject.SetActive(false);
            BuildToast();
        }

        static EventSystem FindEventSystem() => EventSystem.current;

        // ================================================================== HUD
        public void ShowHUD(Hero h)
        {
            hero = h;
            ClearMenus();
            foreach (Transform c in hud) Destroy(c.gameObject);
            abilityButtons.Clear();
            enemyBars.Clear();
            hud.gameObject.SetActive(true);
            BuildHeroFrame();
            BuildTopLeft();
            BuildMinimap();
            BuildAbilities();
            BuildBossBar();
            if (Application.isMobilePlatform || Input.touchSupported) Joystick.Build(hud);
            BuildToast();
            Update();   // ilk karede varsayılan durum ("Kilitli", her yetenekte "+", boş altın) görünmesin
            if (dlgDepth > 0) { dlgDepth--; BottomHud(false); }   // diyalog sürerken yeniden kurulduysa alt HUD gizli kalsın
        }

        static RectTransform Norm(string name, Transform parent, float x0, float y0, float x1, float y1, float W = 1774, float H = 887)
        {
            var rt = UISkin.Stretch(name, parent);
            rt.anchorMin = new Vector2(x0 / W, 1 - y1 / H);
            rt.anchorMax = new Vector2(x1 / W, 1 - y0 / H);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        Image ArtBar(Transform parent, float x0, float y0, float x1, float y1, Color c, out Text label, bool withText = true)
        {
            var bg = Norm("bar", parent, x0, y0, x1, y1);
            UISkin.Img(bg, UISkin.Bar, new Color(0, 0, 0, 0.85f));
            var f = UISkin.Stretch("dolum", bg, 1).gameObject.AddComponent<Image>();
            f.sprite = UISkin.Bar; f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; f.color = c; f.raycastTarget = false;
            var gl = UISkin.Img(f.transform, UISkin.Bar, new Color(1, 1, 1, 0.15f)); gl.rectTransform.anchorMin = new Vector2(0, 0.55f);
            label = withText ? UISkin.Label(bg, "", 22, Color.white) : null;
            return f;
        }

        /// <summary>Kahraman çerçevesinin (portre + can/mana) ekrandaki boyutu.</summary>
        const float HeroFrameScale = 0.5f;

        void BuildHeroFrame()
        {
            var art = Resources.Load<Texture2D>("UI/HeroFrame");
            if (art != null)
            {
                var fr = UISkin.Rect("KahramanCercevesi", hud, new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -8), new Vector2(780, 390));
                fr.localScale = Vector3.one * HeroFrameScale;
                var apr = Norm("portre", fr, 110, 195, 590, 675);
                apr.gameObject.AddComponent<Image>().sprite = UISkin.Round;
                apr.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                portrait = UISkin.Stretch("rt", apr).gameObject.AddComponent<RawImage>();
                portrait.texture = PortraitStudio.I != null ? PortraitStudio.I.heroRT : null;
                portrait.gameObject.AddComponent<PortraitMood>();
                portrait.raycastTarget = false;
                hpFill = ArtBar(fr, 690, 312, 1655, 408, KS.Hex("2fbf4d"), out hpText);
                mpFill = ArtBar(fr, 690, 474, 1655, 573, KS.Hex("3b7bff"), out mpText);
                xpFill = ArtBar(fr, 822, 628, 1595, 655, KS.Hex("e2bd6a"), out _, false);
                var frameImg = UISkin.Stretch("cerceve", fr).gameObject.AddComponent<Image>();
                frameImg.sprite = Sprite.Create(art, new Rect(0, 0, art.width, art.height), new Vector2(0.5f, 0.5f));
                frameImg.raycastTarget = false;
                nameText = UISkin.Label(Norm("ad", fr, 700, 60, 1700, 180), "", 28, UISkin.Gold, TextAnchor.MiddleLeft, true);
                var alv = Norm("seviye", fr, 280, 700, 420, 840);
                UISkin.Img(alv, UISkin.Round, UISkin.Gold);
                UISkin.Img(UISkin.Stretch("i", alv, 4), UISkin.Round, UISkin.Ink);
                levelText = UISkin.Label(alv, "1", 26, UISkin.Gold, TextAnchor.MiddleCenter, true);
                return;
            }
            var frame = UISkin.Rect("KahramanCercevesi", hud, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -16), new Vector2(660, 190));
            frame.localScale = Vector3.one * HeroFrameScale;
            UISkin.Img(frame, UISkin.Panel, Color.white);
            var pr = UISkin.Rect("portre", frame, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(162, 162));
            UISkin.Img(pr, UISkin.Round, UISkin.GoldDark);
            var prIn = UISkin.Stretch("p", pr, 6);
            prIn.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            prIn.gameObject.AddComponent<Image>().sprite = UISkin.Round;
            portrait = UISkin.Stretch("rt", prIn).gameObject.AddComponent<RawImage>();
            portrait.texture = PortraitStudio.I != null ? PortraitStudio.I.heroRT : null;
            portrait.gameObject.AddComponent<PortraitMood>();
            portrait.raycastTarget = false;
            var lvl = UISkin.Rect("seviye", frame, new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(150, 30), new Vector2(64, 64));
            UISkin.Img(lvl, UISkin.Round, UISkin.Gold);
            UISkin.Img(UISkin.Stretch("i", lvl, 5), UISkin.Round, UISkin.Ink);
            levelText = UISkin.Label(lvl, "1", 30, UISkin.Gold, TextAnchor.MiddleCenter, true);
            var info = UISkin.Rect("bilgi", frame, new Vector2(0, 0), new Vector2(0, 0), new Vector2(196, 18), new Vector2(446, 156));
            nameText = UISkin.Label(UISkin.Rect("ad", info, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 0), new Vector2(446, 44)), "", 30, UISkin.Gold, TextAnchor.MiddleLeft, true);
            hpFill = MakeBar(info, new Vector2(0, -52), 40, KS.Hex("2fbf4d"), out hpText);
            mpFill = MakeBar(info, new Vector2(0, -98), 30, KS.Hex("3b7bff"), out mpText);
            xpFill = MakeBar(info, new Vector2(0, -136), 10, KS.Hex("e2bd6a"), out _);
        }

        Image MakeBar(Transform parent, Vector2 pos, float h, Color c, out Text label)
        {
            var bg = UISkin.Rect("bar", parent, new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(446, h));
            UISkin.Img(bg, UISkin.Bar, new Color(0, 0, 0, 0.7f));
            var fillRt = UISkin.Stretch("dolum", bg, 3);
            var fill = fillRt.gameObject.AddComponent<Image>();
            fill.sprite = UISkin.Bar; fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.color = c;
            fill.raycastTarget = false;
            var gloss = UISkin.Img(fillRt, UISkin.Bar, new Color(1, 1, 1, 0.12f));
            gloss.rectTransform.anchorMin = new Vector2(0, 0.5f);
            label = h >= 26 ? UISkin.Label(bg, "", (int)(h * 0.6f), Color.white) : null;
            return fill;
        }

        void BuildTopLeft()
        {
            // WoW görev takipçisi: sağda mini haritanın altında, yarı saydam şerit, altın başlık + beyaz metin
            var box = UISkin.Rect("Hedef", hud, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -338), new Vector2(440, 110));
            box.sizeDelta = new Vector2(440, 130);
            var qbg = UISkin.Img(box, UISkin.Radial, new Color(0, 0, 0, 0.55f)); qbg.raycastTarget = false; qbg.rectTransform.localScale = new Vector3(1.15f, 1.3f, 1);
            var hdr = UISkin.Rect("baslik", box, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -4), new Vector2(424, 34));
            var bang = UISkin.Rect("unlem", hdr, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(30, 30));
            UISkin.Img(bang, UISkin.Round, new Color(1f, 0.8f, 0.2f)).raycastTarget = false;
            UISkin.Label(bang, "!", 24, new Color(0.25f, 0.12f, 0), TextAnchor.MiddleCenter, true);
            var ht = UISkin.Label(UISkin.Rect("yazi", hdr, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(380, 34)), Loc.T("Quest:").TrimEnd(':').ToUpperInvariant(), 22, new Color(1f, 0.82f, 0.25f), TextAnchor.MiddleLeft, true);
            ht.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.08f, 0, 1f);
            var hl2 = UISkin.Rect("cizgi", box, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(8, -42), new Vector2(380, 2));
            UISkin.Img(hl2, UISkin.Square, new Color(1f, 0.8f, 0.3f, 0.7f)).raycastTarget = false;
            objectiveText = UISkin.Label(UISkin.Rect("t", box, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -50), new Vector2(416, 76)), "", 22, Color.white, TextAnchor.UpperLeft);
            objectiveText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
            objectiveBox = box.gameObject; objectiveBox.SetActive(false);
            // Çanta ve menü: kahraman çerçevesinin altında küçük düğmeler
            // Çanta sağ altta, saldırı düğmesinin üstünde (başparmak erişimi); duraklat sol üstte çerçevenin altında
            var bag = UISkin.Button(hud, "Bag", BagAnchor, BagPos, new Vector2(150, 68), ShowInventory, 24);   // dokunmatik: en az ~68 px
            bagButton = (RectTransform)bag.transform;
            UISkin.Button(hud, "II", new Vector2(0, 1), new Vector2(60, -240), new Vector2(72, 72), () => GameManager.I.Pause(true), 26);
        }

        void BuildMinimap()
        {
            var mm = UISkin.Rect("Minimap", hud, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -16), new Vector2(240, 240));
            UISkin.Img(mm, UISkin.Round, UISkin.Gold);
            var inner = UISkin.Stretch("ic", mm, 8);
            inner.gameObject.AddComponent<Image>().sprite = UISkin.Round;
            inner.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            minimap = UISkin.Stretch("rt", inner).gameObject.AddComponent<RawImage>();
            minimap.texture = CameraRig.I.minimapRT;
            minimap.raycastTarget = false;
            // WoW mini harita çerçevesi: içe gölge, kalın bronz halka + parlak altın iç kenar, 12 perçin, kuzey işareti, bölge adı şeridi
            UISkin.Img(UISkin.Stretch("icGolge", inner, 0), UISkin.Ring, new Color(0, 0, 0, 0.55f)).raycastTarget = false;
            UISkin.Img(UISkin.Stretch("bronz", mm, -6), UISkin.Ring, KS.Hex("6b4a1e")).raycastTarget = false;
            UISkin.Img(UISkin.Stretch("halka", mm, -2), UISkin.Ring, UISkin.Gold).raycastTarget = false;
            UISkin.Img(UISkin.Stretch("icKenar", mm, 6), UISkin.Ring, new Color(0.25f, 0.15f, 0.05f, 0.9f)).raycastTarget = false;
            for (int i = 0; i < 12; i++)
            {
                float ang = i * 30f * Mathf.Deg2Rad;
                var rv = UISkin.Rect("percin", mm, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * 124f, new Vector2(i % 3 == 0 ? 14 : 9, i % 3 == 0 ? 14 : 9));
                rv.localRotation = Quaternion.Euler(0, 0, 45);
                UISkin.Img(rv, UISkin.Square, i % 3 == 0 ? KS.Hex("ffe08a") : KS.Hex("c9a24a")).raycastTarget = false;
            }
            var north = UISkin.Rect("kuzey", mm, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(34, 34));
            UISkin.Img(north, UISkin.Round, KS.Hex("8a1a12")).raycastTarget = false;
            UISkin.Img(UISkin.Stretch("k", north, -2), UISkin.Ring, UISkin.Gold).raycastTarget = false;
            UISkin.Label(north, "N", 20, KS.Hex("ffe08a"), TextAnchor.MiddleCenter, true);
            // Bölge adı (kırmızı WoW şeridi, haritanın altında)
            var zone = UISkin.Rect("bolge", mm, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, -2), new Vector2(270, 34));
            var zi = UISkin.Img(zone, UISkin.WowRed, Color.white); zi.type = Image.Type.Sliced; zi.raycastTarget = false;
            string zn = GameManager.I != null && GameManager.I.current != null ? GameManager.I.current.Subtitle : "";
            var zt = UISkin.Label(UISkin.Stretch("ad", zone, 4), Loc.T(zn), 17, KS.Hex("ffd870"), TextAnchor.MiddleCenter, true);
            zt.resizeTextForBestFit = true; zt.resizeTextMaxSize = 17; zt.resizeTextMinSize = 8;
            zt.gameObject.AddComponent<Outline>().effectColor = new Color(0.15f, 0.02f, 0, 1f);
            // Altın / iksir: mini haritanın altında tek satır, panelsiz
            var res = UISkin.Rect("Kaynaklar", hud, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-20, -280), new Vector2(300, 40));
            var coinI = UISkin.Rect("altinSimge", res, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(30, 30));
            UISkin.Img(coinI, UISkin.Coin, Color.white).raycastTarget = false;
            goldText = UISkin.Label(UISkin.Rect("altin", res, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(120, 40)), "", 22, UISkin.Gold, TextAnchor.MiddleLeft, true);
            goldText.horizontalOverflow = HorizontalWrapMode.Overflow;
            goldText.gameObject.AddComponent<Outline>().effectColor = Color.black;
            potionText = UISkin.Label(UISkin.Rect("iksir", res, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(110, 40)), "", 22, KS.Hex("ff8a9a"), TextAnchor.MiddleRight, true);
            var potI = UISkin.Rect("iksirSimge", res, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-114, 0), new Vector2(32, 32));
            UISkin.Img(potI, UISkin.AbilityIcon("potion", KS.Hex("e2405a")), Color.white).raycastTarget = false;
            potionText.horizontalOverflow = HorizontalWrapMode.Overflow;
            potionText.gameObject.AddComponent<Outline>().effectColor = Color.black;
        }

        /// <summary>İksir yuvası: koyu yuvarlak zemin + altın halka + paket şişe simgesi (oranı korunur).</summary>
        static void PotionSlot(RectTransform rt, string id, Color c)
        {
            var bg = rt.gameObject.AddComponent<Image>(); bg.sprite = UISkin.Round; bg.color = new Color(0.07f, 0.05f, 0.09f, 0.92f);
            UISkin.Img(UISkin.Stretch("hale", rt, 6), UISkin.Soft ?? UISkin.Round, new Color(c.r, c.g, c.b, 0.35f)).raycastTarget = false;
            var ic = UISkin.Img(UISkin.Stretch("simge", rt, 9), UISkin.AbilityIcon(id, c), Color.white); ic.preserveAspect = true; ic.raycastTarget = false;
            UISkin.Img(UISkin.Stretch("halka", rt, -2), UISkin.Ring, UISkin.GoldDark).raycastTarget = false;
        }

        void BuildAbilities()
        {
            // WoW eylem çubuğu: altta ortada eşit boy kareler (tuşu köşede) + iksir; sağ altta büyük saldırı
            int n = Mathf.Min(hero.abilities.Length, 7);
            const float S = 100, G = 12;
            float W = (n + 2) * (S + G) - G;   // yetenekler + can iksiri + mana iksiri (WC3 eşya yuvaları)
            var bar = UISkin.Rect("EylemCubugu", hud, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(W + 28, S + 28));
            UISkin.Img(bar, UISkin.Square, new Color(0, 0, 0, 0.42f)).raycastTarget = false;
            for (int i = 0; i < n; i++)
            {
                var a = hero.abilities[i];
                abilityButtons.Add(new AbilityButton(bar, i, a.id, a.color, new Vector2(-W - 14 + S / 2 + i * (S + G), S / 2 + 14), S, a.key, hero));
            }
            var pot = UISkin.Rect("iksirBtn", bar, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-14 - S / 2 - (S + G), S / 2 + 14), new Vector2(S, S));
            PotionSlot(pot, "potion", KS.Hex("e2405a"));
            if (!Input.touchSupported)
            {
                var pk = UISkin.Rect("tus", pot, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-4, 4), new Vector2(34, 26));
                UISkin.Label(pk, "H", 18, Color.white, TextAnchor.LowerRight, true).gameObject.AddComponent<Outline>().effectColor = Color.black;
            }
            pot.gameObject.AddComponent<Button>().onClick.AddListener(() => hero.DrinkPotion());
            pot.gameObject.AddComponent<ButtonPop>();
            potCount = UISkin.Label(UISkin.Rect("adet", pot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -4), new Vector2(50, 30)), "", 20, Color.white, TextAnchor.UpperLeft, true);
            potCount.gameObject.AddComponent<Outline>().effectColor = Color.black;
            // Mana iksiri (WC3 eşya yuvası): çubuğun en sağında, can iksirinin yanında
            var mp = UISkin.Rect("manaIksirBtn", bar, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-14 - S / 2, S / 2 + 14), new Vector2(S, S));
            PotionSlot(mp, "mana_potion", KS.Hex("3b6bff"));
            mp.gameObject.AddComponent<Button>().onClick.AddListener(() => hero.DrinkManaPotion());
            mp.gameObject.AddComponent<ButtonPop>();
            manaPotCount = UISkin.Label(UISkin.Rect("adet", mp, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -4), new Vector2(50, 30)), "", 20, Color.white, TextAnchor.UpperLeft, true);
            manaPotCount.gameObject.AddComponent<Outline>().effectColor = Color.black;
            if (!Input.touchSupported) UISkin.Label(UISkin.Rect("tus", mp, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-4, 4), new Vector2(34, 26)), "J", 18, Color.white, TextAnchor.LowerRight, true);
            var atkArea = UISkin.Rect("Saldiri", hud, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 24), new Vector2(210, 210));
            abilityButtons.Add(new AbilityButton(atkArea, -1, "attack", KS.Hex("e2bd6a"), new Vector2(-105, 105), 190, "Attack", hero));
            // Etkileşim: eylem çubuğunun hemen üstünde ortada küçük şerit ("F   Meşaleyi yak")
            interactBtn = UISkin.Rect("etkilesim", hud, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, S + 62), new Vector2(440, 60));
            UISkin.Img(interactBtn, UISkin.Square, new Color(0, 0, 0, 0.6f)).raycastTarget = true;
            interactBtn.gameObject.AddComponent<Button>().onClick.AddListener(() => hero.Interact());
            interactBtn.gameObject.AddComponent<ButtonPop>();
            interactText = UISkin.Label(interactBtn, "", 24, Color.white, TextAnchor.MiddleCenter, true);
            interactBtn.gameObject.SetActive(false);
        }

        Image bossTrail; Text bossPct; RawImage bossPortrait; RectTransform bossPortraitBox;
        Text potCount, manaPotCount;
        RectTransform castBar; Image castFill; Text castText, bossPhase; BossAI bossAI;

        /// <summary>
        /// WoW boss çerçevesi: solda altın halkalı canlı boss portresi, kızıl hale; süslü koyu çerçeve, Cinzel isim,
        /// kırmızı degrade can çubuğu (cam parlaması + açık renkli hasar izi gecikmeli iner), sağda yüzde, çubuk üstünde evre çentikleri.
        /// </summary>
        void BuildBossBar()
        {
            bossBar = UISkin.Rect("BossBar", hud, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(40, -20), new Vector2(820, 96));
            var bgI = UISkin.Img(bossBar, UISkin.Square, new Color(0.05f, 0.02f, 0.03f, 0.88f)); bgI.raycastTarget = false;
            UISkin.Img(UISkin.Stretch("cerceve", bossBar, -3), UISkin.GoldSlot, Color.white).type = Image.Type.Sliced;
            // Portre (sol, çerçeveden taşar)
            bossPortraitBox = UISkin.Rect("portre", bossBar, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-30, -4), new Vector2(124, 124));
            UISkin.Img(UISkin.Stretch("hale", bossPortraitBox, -26), UISkin.Radial, new Color(1f, 0.15f, 0.1f, 0.55f)).raycastTarget = false;
            UISkin.Img(bossPortraitBox, UISkin.Round, KS.Hex("2a0a0a")).raycastTarget = false;
            var pin = UISkin.Stretch("ic", bossPortraitBox, 6);
            pin.gameObject.AddComponent<Image>().sprite = UISkin.Round;
            pin.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            bossPortrait = UISkin.Stretch("rt", pin).gameObject.AddComponent<RawImage>(); bossPortrait.raycastTarget = false;
            UISkin.Img(UISkin.Stretch("halka", bossPortraitBox, -2), UISkin.Ring, UISkin.Gold).raycastTarget = false;
            // Kafatası süsü portrenin altında
            var skull = UISkin.Label(UISkin.Rect("kafatasi", bossPortraitBox, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(40, 34)), "☠", 26, KS.Hex("ffd27a"), TextAnchor.MiddleCenter, true);
            skull.gameObject.AddComponent<Outline>().effectColor = Color.black;
            // İsim
            bossName = UISkin.Label(UISkin.Rect("ad", bossBar, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -8), new Vector2(740, 40)), "", 28, KS.Hex("ffb36a"), TextAnchor.MiddleLeft, true);
            bossName.gameObject.AddComponent<Outline>().effectColor = new Color(0.25f, 0.02f, 0, 1f);
            var ng = bossName.gameObject.AddComponent<Shadow>(); ng.effectColor = new Color(1f, 0.2f, 0.05f, 0.6f); ng.effectDistance = new Vector2(0, 0);
            // Can çubuğu
            var bg = UISkin.Rect("bar", bossBar, new Vector2(0, 0), new Vector2(0, 0), new Vector2(60, 14), new Vector2(740, 34));
            UISkin.Img(bg, UISkin.Square, new Color(0.02f, 0, 0, 0.95f)).raycastTarget = false;
            bossTrail = UISkin.Stretch("iz", bg, 3).gameObject.AddComponent<Image>();
            bossTrail.sprite = UISkin.Square; bossTrail.type = Image.Type.Filled; bossTrail.fillMethod = Image.FillMethod.Horizontal; bossTrail.color = new Color(1f, 0.85f, 0.6f, 0.85f); bossTrail.raycastTarget = false;
            bossFill = UISkin.Stretch("d", bg, 3).gameObject.AddComponent<Image>();
            bossFill.sprite = UISkin.Square; bossFill.type = Image.Type.Filled; bossFill.fillMethod = Image.FillMethod.Horizontal; bossFill.color = KS.Hex("b3122a"); bossFill.raycastTarget = false;
            var gloss = UISkin.Img(UISkin.Stretch("cam", bg, 3), UISkin.Square, new Color(1f, 0.6f, 0.5f, 0.18f)); gloss.rectTransform.anchorMin = new Vector2(0, 0.55f); gloss.raycastTarget = false;
            var shade = UISkin.Img(UISkin.Stretch("golge", bg, 3), UISkin.Square, new Color(0, 0, 0, 0.25f)); shade.rectTransform.anchorMax = new Vector2(1, 0.3f); shade.raycastTarget = false;
            // Evre çentikleri (%70, %40)
            foreach (var at in new[] { 0.7f, 0.4f })
            {
                var n = UISkin.Rect("centik", bg, new Vector2(at, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(3, 0));
                n.anchorMax = new Vector2(at, 1); n.sizeDelta = new Vector2(3, 0);
                UISkin.Img(n, UISkin.Square, new Color(1f, 0.85f, 0.45f, 0.85f)).raycastTarget = false;
            }
            UISkin.Img(UISkin.Stretch("kenar", bg, -2), UISkin.GoldSlot, new Color(1, 1, 1, 0.8f)).type = Image.Type.Sliced;
            bossPct = UISkin.Label(UISkin.Stretch("yuzde", bg, 6), "", 20, Color.white, TextAnchor.MiddleRight, true);
            bossPct.gameObject.AddComponent<Outline>().effectColor = Color.black;
            // Evre etiketi (isim satırının sağında)
            bossPhase = UISkin.Label(UISkin.Rect("evre", bossBar, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -8), new Vector2(220, 40)), "", 20, KS.Hex("ffd27a"), TextAnchor.MiddleRight, true);
            bossPhase.gameObject.AddComponent<Outline>().effectColor = Color.black;
            // Büyü çubuğu (WoW): boss bir yetenek başlatınca altında adı ve dolum
            // 3.12: ChatGPT kit büyü çubuğu (arenadakiyle aynı); yoksa eski düz çubuk
            var kcf = UISkin.WowPart("kit_cast_frame", new Vector4(110, 0, 110, 0));
            var kfill = UISkin.WowPart("kit_fill_gold", Vector4.zero);
            if (kcf != null && kfill != null)
            {
                const float H = 54f, s = H / 107f;
                castBar = UISkin.Rect("buyuCubugu", bossBar, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(30, 0), new Vector2(500, H));
                var cfi = UISkin.Img(castBar, kcf, Color.white); cfi.type = Image.Type.Sliced; cfi.pixelsPerUnitMultiplier = 1f / s; cfi.raycastTarget = false;
                var inn = UISkin.Stretch("ic", castBar); inn.offsetMin = new Vector2(96 * s, 26 * s); inn.offsetMax = new Vector2(-92 * s, -33 * s);
                castFill = inn.gameObject.AddComponent<Image>();
                castFill.sprite = kfill; castFill.type = Image.Type.Filled; castFill.fillMethod = Image.FillMethod.Horizontal; castFill.color = Color.white; castFill.raycastTarget = false;
                castText = UISkin.Label(UISkin.Stretch("ad", inn, 0), "", 18, Color.white, TextAnchor.MiddleCenter, true);
            }
            else
            {
            castBar = UISkin.Rect("buyuCubugu", bossBar, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(30, -6), new Vector2(460, 30));
            UISkin.Img(castBar, UISkin.Square, new Color(0.02f, 0.01f, 0.03f, 0.92f)).raycastTarget = false;
            castFill = UISkin.Stretch("dolum", castBar, 3).gameObject.AddComponent<Image>();
            castFill.sprite = UISkin.Square; castFill.type = Image.Type.Filled; castFill.fillMethod = Image.FillMethod.Horizontal; castFill.color = KS.Hex("e0a02a"); castFill.raycastTarget = false;
            UISkin.Img(UISkin.Stretch("kenar", castBar, -2), UISkin.GoldSlot, Color.white).type = Image.Type.Sliced;
            castText = UISkin.Label(UISkin.Stretch("ad", castBar, 4), "", 18, Color.white, TextAnchor.MiddleCenter, true);
            }
            castText.gameObject.AddComponent<Outline>().effectColor = Color.black;
            castBar.gameObject.SetActive(false);
            bossBar.gameObject.SetActive(boss != null);
        }

        static string BossSpeaker(Unit b)
        {
            var n = b.displayName.ToLowerInvariant();
            if (n.Contains("gnasher")) return "gnasher";
            if (n.Contains("guardian")) return "guardian";
            if (n.Contains("shadewing")) return "shadewing";
            if (n.Contains("nyxmaw")) return "nyxmaw";
            if (n.Contains("gnawrath") || n.Contains("king")) return "king";
            return "rat";
        }

        void BuildToast()
        {
            if (toastBox != null) Destroy(toastBox.gameObject);
            toastBox = UISkin.Rect("Toast", overlayLayer, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -178), new Vector2(900, 56));
            toastBox.sizeDelta = new Vector2(760, 44);
            toastBox.gameObject.AddComponent<CanvasGroup>();
            var band = UISkin.Img(toastBox, UISkin.Radial, new Color(0, 0, 0, 0.92f)); band.raycastTarget = false;
            band.rectTransform.localScale = new Vector3(1f, 1.6f, 1f);
            foreach (var y in new[] { 0f, 1f })
            {
                var ln = UISkin.Rect("cizgi", toastBox, new Vector2(0.5f, y), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700, 2));
                UISkin.Img(ln, UISkin.Radial, new Color(1f, 0.82f, 0.4f, 0.9f)).raycastTarget = false;
            }
            toastText = UISkin.Label(toastBox, "", 21, new Color(1f, 0.9f, 0.45f), TextAnchor.MiddleCenter, true);
            toastText.gameObject.AddComponent<Outline>().effectColor = new Color(0.15f, 0.06f, 0, 1f);
            toastText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            toastBox.gameObject.SetActive(false);
        }

        RectTransform barTop, barBottom; Coroutine barsCo;
        /// <summary>Warcraft tarzı ara sahne: üstte ve altta siyah sinema bantları kayarak gelir.</summary>
        public void Letterbox(bool on)
        {
            if (barTop == null)
            {
                barTop = UISkin.Rect("bantUst", overlayLayer, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(4000, 0));
                barBottom = UISkin.Rect("bantAlt", overlayLayer, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(4000, 0));
                foreach (var b in new[] { barTop, barBottom }) { var im = b.gameObject.AddComponent<Image>(); im.color = Color.black; im.raycastTarget = false; b.SetAsFirstSibling(); }
            }
            if (barsCo != null) StopCoroutine(barsCo);
            barsCo = StartCoroutine(AnimBars(on ? 120f : 0f));
            hud.gameObject.SetActive(!on);
        }
        IEnumerator AnimBars(float h)
        {
            float from = barTop.sizeDelta.y;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.6f)
            {
                float y = Mathf.Lerp(from, h, Mathf.SmoothStep(0, 1, t));
                barTop.sizeDelta = barBottom.sizeDelta = new Vector2(4000, y);
                yield return null;
            }
            barTop.sizeDelta = barBottom.sizeDelta = new Vector2(4000, h);
        }

        GameObject objectiveBox;
        public void SetObjective(string text)
        {
            if (!objectiveText) return;
            bool on = !string.IsNullOrEmpty(text);
            if (objectiveBox) objectiveBox.SetActive(on);
            string nt = on ? "<color=#ffd24a>•</color> " + Loc.T(text) : "";

            if (on && objectiveText.text != nt && objectiveBox != null) objectiveBox.AddComponent<QuestFlash>();   // yeni görev: altın parlama

            objectiveText.text = nt;

        }

        public void Toast(string text)
        {
            if (toastBox == null) return;
            toastText.text = Loc.T(text);
            toastBox.gameObject.SetActive(true);
            toastT = 2.6f;
        }

        public void SetBoss(Unit b)
        {
            boss = b;
            CameraRig.BossFocus = b;   // her boss dövüşünde geniş açı arena kamerası
            if (b == null) { BossAI.SafeSpots.Clear(); BossAI.MarkOn = false; }
            if (bossBar) bossBar.gameObject.SetActive(b != null);
            if (b != null && bossName) bossName.text = Loc.T(b.displayName);
            bossAI = b != null ? b.GetComponent<BossAI>() : null;
            if (b != null && bossPortrait != null && PortraitStudio.I != null) bossPortrait.texture = PortraitStudio.I.Speaker(BossSpeaker(b));
            if (b != null && bossFill != null) { bossFill.fillAmount = bossTrail.fillAmount = b.hp / b.maxHp; }
        }

        void Update()
        {
            if (toastT > 0)
            {
                toastT -= Time.unscaledDeltaTime;
                if (toastBox && toastBox.TryGetComponent<CanvasGroup>(out var tcg)) tcg.alpha = Mathf.Clamp01(toastT / 0.6f) * Mathf.Clamp01((2.6f - toastT) / 0.2f);
                if (toastT <= 0 && toastBox) toastBox.gameObject.SetActive(false);
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Geliştirici: ana menüde F2 = bölüm seçimi (sürüm yazısına 5 dokunuşun klavye karşılığı)
            // PC: B / I çantayı açar-kapar (WoW)
            if ((Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.I)) && bagButton != null && bagButton.gameObject.activeInHierarchy) bagButton.GetComponent<Button>()?.onClick.Invoke();
            if (Input.GetKeyDown(KeyCode.F2) && GameManager.I != null && GameManager.I.state == GameManager.State.Title) ShowChapterSelect();
#endif
            if (hero == null || !hud.gameObject.activeSelf) return;
            var u = hero.unit;
            var d = SaveSystem.Data;
            hpFill.fillAmount = Mathf.Lerp(hpFill.fillAmount, u.hp / u.maxHp, Time.unscaledDeltaTime * 10f);
            mpFill.fillAmount = hero.mana / hero.maxMana;
            xpFill.fillAmount = (float)d.xp / hero.XpNext;
            hpText.text = $"{Mathf.CeilToInt(u.hp)} / {Mathf.CeilToInt(u.maxHp)}";
            mpText.text = $"{Mathf.FloorToInt(hero.mana)} / {Mathf.FloorToInt(hero.maxMana)}";
            levelText.text = d.level.ToString();
            nameText.text = Loc.T(u.displayName);
            goldText.text = d.gold.ToString();
            potionText.text = "x" + d.potions;
            if (potCount) potCount.text = d.potions.ToString();
            if (manaPotCount) manaPotCount.text = d.manaPotions.ToString();
            foreach (var b in abilityButtons) b.Refresh();
            bool near = hero.nearInteract != null && GameManager.CanControl;
            interactBtn.gameObject.SetActive(near);
            if (near) interactText.text = (Input.touchSupported ? "" : "<color=#e2bd6a>F</color>   ") + Loc.T(hero.nearInteract.label);
            if (boss != null)
            {
                float bp = boss.hp / boss.maxHp;
                bossFill.fillAmount = Mathf.Lerp(bossFill.fillAmount, bp, Time.unscaledDeltaTime * 10f);
                bossTrail.fillAmount = bossTrail.fillAmount > bp ? Mathf.MoveTowards(bossTrail.fillAmount, bp, Time.unscaledDeltaTime * 0.25f) : bp;   // hasar izi gecikmeli iner
                bossPct.text = Mathf.CeilToInt(bp * 100f) + "%";
                if (bossAI != null && bossPhase != null)
                    bossPhase.text = bossAI.Enraged ? "<color=#ff5a3a>" + Loc.T("ENRAGED") + "</color>" : Loc.T("Phase") + " " + (bossAI.Phase + 1);
                if (castBar != null)
                {
                    float ct = bossAI != null && !string.IsNullOrEmpty(bossAI.castName) ? Time.time - bossAI.castStart : 99f;
                    float cd = bossAI != null ? bossAI.castDur : 1.6f;
                    bool show = ct < cd + 0.6f;
                    castBar.gameObject.SetActive(show);
                    if (show)
                    {
                        castFill.fillAmount = Mathf.Clamp01(ct / cd);
                        // WoW: kesilebilir büyü mor (kalkansız), diğerleri turuncu; bitince kızıl
                        castText.text = Loc.T(bossAI.castName) + (ct < cd ? "  " + (cd - ct).ToString("0.0") : "");
                        if (castFill.sprite != UISkin.Square)
                        {
                            var want = UISkin.WowPart(ct >= cd ? "kit_fill_red" : bossAI.castInterruptible ? "kit_fill_purple" : "kit_fill_gold", Vector4.zero);
                            if (want != null) castFill.sprite = want;
                        }
                        else castFill.color = ct >= cd ? KS.Hex("ff5a3a") : bossAI.castInterruptible ? KS.Hex("b45cff") : KS.Hex("e0a02a");
                    }
                }
                if (bp < 0.25f) bossPortraitBox.localScale = Vector3.one * (1f + 0.05f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)));   // can azalınca portre nabız atar
                if (boss.Dead) SetBoss(null);
            }
            UpdateBossTimer();
            UpdateEnemyBars();
            HandleWorldTap();
        }

        /// <summary>Düşmanların üstündeki küçük can barları.</summary>
        void UpdateEnemyBars()
        {
            int n = 0;
            var cam = CameraRig.I.cam;
            foreach (var e in Unit.All)
            {
                if (e.Dead || !e.showHpBar || e.team != Team.Enemy || (e.hp >= e.maxHp && !e.isElite && !e.Casting)) continue;
                var sp = cam.WorldToScreenPoint(e.Pos + Vector3.up * e.hpBarHeight);
                if (sp.z < 0) continue;
                if (n >= enemyBars.Count)
                {
                    var bg = UISkin.Rect("dbar", hud, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90, 12));
                    UISkin.Img(bg, UISkin.Bar, new Color(0, 0, 0, 0.75f));
                    var f = UISkin.Stretch("f", bg, 2).gameObject.AddComponent<Image>();
                    f.sprite = UISkin.Bar; f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; f.color = KS.Hex("e0383a");
                    enemyBars.Add(f);
                    var crown = UISkin.Rect("elit", bg, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(-2, 0), new Vector2(30, 30));
                    crown.gameObject.AddComponent<Image>().sprite = UISkin.AbilityIcon("elite", UISkin.Gold);
                    // WoW isim çubuğu büyüsü: can barının altında dolan çubuk + büyü adı (kesilebilir = mor)
                    var cb = UISkin.Rect("buyu", bg, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -3), new Vector2(110, 12));
                    UISkin.Img(cb, UISkin.Bar, new Color(0, 0, 0, 0.8f)).raycastTarget = false;
                    var cf = UISkin.Stretch("f", cb, 2).gameObject.AddComponent<Image>();
                    cf.sprite = UISkin.Bar; cf.type = Image.Type.Filled; cf.fillMethod = Image.FillMethod.Horizontal; cf.raycastTarget = false;
                    var ct = UISkin.Label(UISkin.Rect("ad", cb, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -1), new Vector2(200, 22)), "", 15, Color.white, TextAnchor.UpperCenter, false);
                    ct.gameObject.AddComponent<Outline>().effectColor = Color.black;
                    cb.gameObject.SetActive(false);
                }
                var bar = enemyBars[n++];
                var brt = (RectTransform)bar.transform.parent;
                brt.gameObject.SetActive(true);
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)hud, sp, null, out var lp);
                brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
                brt.anchoredPosition = lp;
                bar.fillAmount = e.hp / e.maxHp;
                var bgImg = brt.GetComponent<Image>();
                if (bgImg == null) bgImg = brt.GetComponentInChildren<Image>();
                brt.sizeDelta = e.isElite ? new Vector2(120, 16) : new Vector2(90, 12);
                brt.Find("elit").gameObject.SetActive(e.isElite);
                bar.color = e.isElite ? KS.Hex("ff9a2e") : KS.Hex("e0383a");
                brt.GetChild(0).GetComponent<Image>().color = e.isElite ? UISkin.Gold : new Color(0, 0, 0, 0.75f);
                var castT = brt.Find("buyu");
                if (castT != null)
                {
                    bool casting = e.Casting;
                    castT.gameObject.SetActive(casting);
                    if (casting)
                    {
                        var cfi = castT.Find("f").GetComponent<Image>();
                        cfi.fillAmount = e.CastPct;
                        cfi.color = e.castInterruptible ? KS.Hex("b45cff") : KS.Hex("e0a02a");
                        castT.Find("ad").GetComponentInChildren<Text>().text = Loc.T(e.castName);
                    }
                }
            }
            for (int i = n; i < enemyBars.Count; i++) enemyBars[i].transform.parent.gameObject.SetActive(false);
        }

        Vector2 tapDownPos;

        /// <summary>Dünyaya dokunma/tıklama: düşmana dokun → saldır, yere dokun → yürü (WC3 tarzı).</summary>
        void HandleWorldTap()
        {
            if (!GameManager.CanControl || Joystick.Active) return;
            Vector2 pos; bool tap = false; int id = -1;
            bool chase = CameraRig.Chase;
            if (!chase && Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Began) { pos = Input.GetTouch(0).position; tap = true; id = Input.GetTouch(0).fingerId; }
            else if (chase && Input.touchCount == 1)
            {
                // Arkadan kamerada parmak kaydırma kamerayı döndürür: dokunuş, parmak kalkınca ve neredeyse hiç kaymadıysa sayılır
                var t0 = Input.GetTouch(0);
                if (t0.phase == TouchPhase.Began) { tapDownPos = t0.position; return; }
                if (t0.phase != TouchPhase.Ended || (t0.position - tapDownPos).magnitude > 25f * Screen.height / 1080f) return;
                pos = t0.position; tap = true; id = t0.fingerId;
            }
            else if (Input.GetMouseButtonDown(0) || (!chase && Input.GetMouseButtonDown(1))) { pos = Input.mousePosition; tap = true; }
            else return;
            if (!tap) return;
            if (EventSystem.current != null && (id >= 0 ? EventSystem.current.IsPointerOverGameObject(id) : EventSystem.current.IsPointerOverGameObject())) return;
            var cam = CameraRig.I.cam;
            // Yerdeki ganimet simgesine dokunma: al ve hemen kuşan (uzaktan da olur)
            float lr = 80f * Screen.height / 1080f; LootDrop lb = null;
            foreach (var ld in LootDrop.All)
            {
                var sp = cam.WorldToScreenPoint(ld.IconPos);
                float dd = Vector2.Distance(sp, pos);
                if (sp.z > 0 && dd < lr) { lr = dd; lb = ld; }
            }
            if (lb != null) { lb.Pick(true); return; }
            // Etkileşimli obje (tablet, sandık, kaide, kapı...): dikey objenin yüzüne dokunmak da sayılır (ekran mesafesi)
            Interactable ib = null; float ir = 110f * Screen.height / 1080f;
            foreach (var it in Interactable.All)
            {
                if (!it.available) continue;
                foreach (float hgt in new[] { 0.3f, 1.2f })
                {
                    var sp = cam.WorldToScreenPoint(it.transform.position + Vector3.up * hgt);
                    float dd = Vector2.Distance(sp, pos);
                    if (sp.z > 0 && dd < ir) { ir = dd; ib = it; }
                }
            }
            if (ib != null) { hero.CommandInteract(ib); return; }
            // Önce yakındaki düşmanı ara (ekran mesafesine göre)
            Unit best = null; float bd = 90f * Screen.height / 1080f;
            foreach (var e in Unit.All)
            {
                if (e.Dead || e.team != Team.Enemy) continue;
                var sp = cam.WorldToScreenPoint(e.Pos + Vector3.up * e.hpBarHeight * 0.5f);
                float dd = Vector2.Distance(sp, pos);
                if (sp.z > 0 && dd < bd) { bd = dd; best = e; }
            }
            if (best != null) { hero.CommandAttack(best); return; }
            var ray = cam.ScreenPointToRay(pos);
            var plane = new Plane(Vector3.up, Vector3.zero);
            if (plane.Raycast(ray, out float t))
            {
                var p = ray.GetPoint(t);
                foreach (var it in Interactable.All)
                    if (it.available && KS.FlatDist(it.transform.position, p) < 1.2f && KS.FlatDist(it.transform.position, hero.unit.Pos) <= it.range) { it.Use(); return; }
                hero.CommandMove(p);
            }
        }

        // ================================================================== Diyalog
        public void Dialogue(Line[] lines, Action onDone) => StartCoroutine(DialogueCo(lines, onDone));

        // Skip'e basılınca hemen ardından gelen konuşma blokları da atlanır (sahnede peş peşe Say çağrıları)
        float skipUntil = -1f;

        IEnumerator DialogueCo(Line[] lines, Action onDone)
        {
            var gm = GameManager.I;
            var prev = gm.state;
            gm.SetState(GameManager.State.Dialogue);
            BottomHud(false);   // diyalog metni eylem çubuğunun, "Geç" de Çanta düğmesinin üstüne biniyordu
            // ---- RPG ara sahne diyaloğu: ekranın altında kararan şerit, konuşanın büyük portresi (dostlar solda,
            // düşmanlar sağda) renkli hale ile, süslü isim şeridi, daktilo metin, zıplayan devam oku.
            var panel = UISkin.Rect("Diyalog", overlayLayer, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(4000, 330));
            panel.SetAsLastSibling();
            var cg = panel.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0;
            // Alttan yukarı kararan zemin (birkaç katman → yumuşak geçiş)
            for (int i = 0; i < 6; i++)
            {
                var band = UISkin.Rect("zemin" + i, panel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(4000, 330 - i * 40));
                UISkin.Img(band, UISkin.Square, new Color(0.02f, 0.015f, 0.03f, 0.2f)).raycastTarget = i == 0;
            }
            // Üstte ince altın çizgi + ortada küçük elmas süs
            var pk = PackLinks.I;
            var line1 = UISkin.Rect("altinCizgi", panel, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(1500, 3));
            UISkin.Img(line1, UISkin.Square, new Color(UISkin.Gold.r, UISkin.Gold.g, UISkin.Gold.b, 0.6f)).raycastTarget = false;
            if (pk != null && pk.uiDivider != null)
            {
                // GUI Fantasy Kit: ortada sarmaşıklı taş ayraç (oranı korunur, 904x190)
                var dv = UISkin.Rect("ayrac", panel, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(440, 92));
                var di = dv.gameObject.AddComponent<RawImage>(); di.texture = pk.uiDivider; di.raycastTarget = false;
            }
            else
            {
                var gem = UISkin.Rect("elmas", line1, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(18, 18));
                gem.localRotation = Quaternion.Euler(0, 0, 45);
                UISkin.Img(gem, UISkin.Square, UISkin.Gold).raycastTarget = false;
            }

            // Portre: renkli hale + altın halka + kahraman görüntüsü
            var prt = UISkin.Rect("portre", panel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-620, 175), new Vector2(270, 270));
            var halo = UISkin.Img(UISkin.Stretch("hale", prt, -46), UISkin.Soft ?? UISkin.Round, Color.white); halo.raycastTarget = false;
            UISkin.Img(prt, UISkin.Round, UISkin.GoldDark).raycastTarget = false;
            var pin = UISkin.Stretch("p", prt, 7);
            pin.gameObject.AddComponent<Image>().sprite = UISkin.Round;
            pin.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            UISkin.Img(pin, UISkin.Square, new Color(0.05f, 0.04f, 0.07f)).raycastTarget = false;
            var raw = UISkin.Stretch("rt", pin).gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            UISkin.Img(UISkin.Stretch("halka", prt, -3), UISkin.Ring, UISkin.Gold).raycastTarget = false;

            // İsim şeridi: koyu kurdele, üst/alt altın çizgi, isim konuşanın renginde
            var plate = UISkin.Rect("isimSeridi", panel, new Vector2(0.5f, 1), new Vector2(0, 0.5f), new Vector2(-460, -86), new Vector2(480, 66));
            if (pk != null && pk.uiNamePlate != null)
            {
                // GUI Fantasy Kit: taş isim plakası (9 dilim; kenarlar esner, ortası koyu)
                var t = pk.uiNamePlate; float bd = t.height * 0.32f;
                var sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(bd, bd, bd, bd));
                var pi = UISkin.Img(plate, sp, Color.white); pi.type = Image.Type.Sliced; pi.pixelsPerUnitMultiplier = 1.5f; pi.raycastTarget = false;
            }
            else
            {
                UISkin.Img(plate, UISkin.Square, new Color(0.08f, 0.06f, 0.1f, 0.92f)).raycastTarget = false;
                foreach (var yy in new[] { 0f, 1f })
                {
                    var l = UISkin.Rect("c", plate, new Vector2(0.5f, yy), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480, 2));
                    UISkin.Img(l, UISkin.Square, UISkin.GoldDark).raycastTarget = false;
                }
            }
            var nameT = UISkin.Label(UISkin.Stretch("ad", plate, 10), "", 30, UISkin.Gold, TextAnchor.MiddleCenter, true);
            nameT.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
            var nameGlow = nameT.gameObject.AddComponent<Shadow>(); nameGlow.effectDistance = new Vector2(0, 0);
            var body = UISkin.Label(UISkin.Rect("metin", panel, new Vector2(0.5f, 1), new Vector2(0, 1), new Vector2(-460, -128), new Vector2(1100, 190)), "", 34, new Color(0.98f, 0.94f, 0.85f), TextAnchor.UpperLeft);
            if (UISkin.Story != null) body.font = UISkin.Story;
            body.lineSpacing = 1.05f;
            body.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
            var hint = UISkin.Label(UISkin.Rect("ipucu", panel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(700, 30), new Vector2(60, 50)), "▼", 34, UISkin.Gold, TextAnchor.MiddleCenter, true);
            hint.gameObject.AddComponent<UIBob>();
            bool skipAll = Time.unscaledTime < skipUntil;
            // Atla: sağ üst köşede küçük, şeffaf
            var skipRt = UISkin.Rect("atla", panel, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(820, 44), new Vector2(220, 70));   // dokunmatik: büyük "Geç" (altın çizginin üstünde: sağdaki düşman portresine binmesin)
            var skipBg = UISkin.Img(skipRt, UISkin.Square, new Color(0, 0, 0, 0.45f)); skipBg.raycastTarget = true;
            UISkin.Label(skipRt, Loc.T("Skip") + "  ▸▸", 22, new Color(1, 1, 1, 0.8f), TextAnchor.MiddleCenter, true);
            skipRt.gameObject.AddComponent<Button>().onClick.AddListener(() => skipAll = true);
            // ---- WC3 tarzı konuşma balonu: konuşan karakterin başının üstünde, onu takip eder (alt şerit gizlenir)
            var bubble = UISkin.Rect("KonusmaBalonu", overlayLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(560, 150));
            bubble.SetAsLastSibling();
            var bubbleCg = bubble.gameObject.AddComponent<CanvasGroup>(); bubbleCg.alpha = 0; bubbleCg.blocksRaycasts = false;
            var bBorder = UISkin.Img(UISkin.Stretch("kenar", bubble, -3), UISkin.Square, UISkin.GoldDark); bBorder.raycastTarget = false;
            UISkin.Img(bubble, UISkin.Square, new Color(0.05f, 0.04f, 0.07f, 0.9f)).raycastTarget = false;
            var tail = UISkin.Rect("kuyruk", bubble, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, -2), new Vector2(26, 26));
            tail.localRotation = Quaternion.Euler(0, 0, 45); tail.SetAsFirstSibling();
            var tailImg = UISkin.Img(tail, UISkin.Square, UISkin.GoldDark); tailImg.raycastTarget = false;
            var bName = UISkin.Label(UISkin.Rect("ad", bubble, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -8), new Vector2(524, 34)), "", 24, UISkin.Gold, TextAnchor.UpperLeft, true);
            bName.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
            var bText = UISkin.Label(UISkin.Rect("metin", bubble, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -42), new Vector2(524, 200)), "", 26, new Color(0.98f, 0.94f, 0.85f), TextAnchor.UpperLeft);
            if (UISkin.Story != null) bText.font = UISkin.Story;
            bText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
            // Alt şeridin süsleri (balon modunda gizlenir; "Geç" kalır)
            var chrome = new System.Collections.Generic.List<GameObject>();
            foreach (Transform ch in panel) if (ch != skipRt) chrome.Add(ch.gameObject);
            Transform spk = null, prevSpk = null; float spkH = 2.1f; bool camUsed = false;
            // Konuşan kadrajda değilse (kameranın arkasında / ekran dışında) yazı alttaki portreli şeride geçer:
            // eskiden balon gizleniyor, şerit de kapalı kaldığı için replik hiç görünmüyordu (kullanıcı, 2.12 gece: farenin diyalogları)
            bool bubbleOff = false;
            void SetBubbleOff(bool off)
            {
                if (off == bubbleOff) return;
                bubbleOff = off;
                foreach (var go in chrome) if (go) go.SetActive(off);
                if (off) bubbleCg.alpha = 0f;
            }
            void PlaceBubble()
            {
                if (spk == null || CameraRig.I == null || CameraRig.I.cam == null) return;
                var sp = CameraRig.I.cam.WorldToScreenPoint(spk.position + Vector3.up * (spkH + 0.35f));
                var vp = CameraRig.I.cam.WorldToViewportPoint(spk.position + Vector3.up * (spkH * 0.6f));
                bool onScreen = sp.z > 0 && vp.x > 0.04f && vp.x < 0.96f && vp.y > 0.04f && vp.y < 0.96f;
                SetBubbleOff(!onScreen);
                if (!onScreen) return;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(overlayLayer, sp, null, out var lp);
                var half = overlayLayer.rect.size * 0.5f;
                float w = bubble.sizeDelta.x * 0.5f + 20f;
                lp.x = Mathf.Clamp(lp.x, -half.x + w, half.x - w);
                lp.y = Mathf.Clamp(lp.y + 18f, -half.y + 40f, half.y - bubble.sizeDelta.y - 60f);
                bubble.anchoredPosition = Vector2.Lerp(bubble.anchoredPosition, lp, bubbleCg.alpha < 0.05f ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));
                if (bubbleCg.alpha < 1f) bubbleCg.alpha = Mathf.Min(1f, bubbleCg.alpha + Time.unscaledDeltaTime * 6f);
            }
            // İlk satırın portresi belirmeden önce kurulsun (yoksa giriş sırasında boş beyaz portre + boş isim şeridi görünüyordu)
            if (lines.Length > 0)
            {
                bool n0 = string.IsNullOrEmpty(lines[0].who);
                prt.gameObject.SetActive(!n0); plate.gameObject.SetActive(!n0);
                if (!n0 && PortraitStudio.I != null) raw.texture = PortraitStudio.I.Speaker(lines[0].who);
                if (raw.texture == null) prt.gameObject.SetActive(false);
            }
            // Yumuşak giriş
            for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.25f) { cg.alpha = k; panel.anchoredPosition = new Vector2(0, -30 * (1 - k)); yield return null; }
            cg.alpha = 1; panel.anchoredPosition = Vector2.zero;
            string lastWho = null;
            foreach (var line in lines)
            {
                if (skipAll) break;
                bool narrator = string.IsNullOrEmpty(line.who);
                prevSpk = spk ?? prevSpk;
                spk = narrator ? null : Speakers.Find(line.who, out spkH);
                if (spk != null && CameraRig.I != null && CameraRig.I.cam != null)
                {
                    // Kullanıcı (2.12 gece): konuşan karakter önden görünsün; karşılıklı konuşmada ikisi kadrajda.
                    // Dinleyen yakındaysa konuşan ona döner, kamera dinleyenin omzunun arkasından konuşanın yüzüne bakar.
                    var su = spk.GetComponent<Unit>();
                    if (su != null) spkH = Mathf.Max(spkH, su.hpBarHeight * 0.85f);   // gerçek boy (Muhafız/ejder iri)
                    var face = spk.position + Vector3.up * (spkH * 0.78f);
                    bool pair = prevSpk != null && prevSpk != spk && (prevSpk.position - spk.position).sqrMagnitude < 14f * 14f;
                    Vector3 from, to;
                    if (pair)
                    {
                        var toL = (prevSpk.position - spk.position); toL.y = 0;
                        // Birbirine dönsünler (dev ejder/boss sahne düzeni bozulmasın: sadece insan boyundakiler döner)
                        var pu = prevSpk.GetComponent<Unit>();
                        if (toL.sqrMagnitude > 0.04f)
                        {
                            if (su == null || su.radius < 1.5f) spk.rotation = Quaternion.LookRotation(toL.normalized);
                            if (pu == null || pu.radius < 1.5f) prevSpk.rotation = Quaternion.LookRotation(-toL.normalized);
                        }
                        var dir = toL.normalized; var sideV = Vector3.Cross(Vector3.up, dir);
                        float back = 2.2f + spkH * 0.9f;
                        from = prevSpk.position + dir * back + sideV * (1.2f + spkH * 0.35f) + Vector3.up * (spkH * 0.95f + 0.6f);
                        to = prevSpk.position + dir * (back * 0.85f) + sideV * (1.1f + spkH * 0.3f) + Vector3.up * (spkH * 0.9f + 0.55f);
                    }
                    else
                    {
                        var fwd = spk.forward; fwd.y = 0; if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward; fwd.Normalize();
                        var sideV = Vector3.Cross(Vector3.up, fwd);
                        float dist = 3.2f + spkH * 1.9f, pitch = 15f * Mathf.Deg2Rad;
                        from = face + (fwd * Mathf.Cos(pitch) + sideV * 0.35f).normalized * dist + Vector3.up * Mathf.Sin(pitch) * dist;
                        to = face + (fwd * Mathf.Cos(pitch) + sideV * 0.25f).normalized * (dist * 0.92f) + Vector3.up * Mathf.Sin(pitch) * dist * 0.92f;   // hafif dolly
                    }
                    CameraRig.I.Shot(from, to, face, 7f, closeUp: true);
                    camUsed = true;
                }
                bool bubbleMode = spk != null;
                bubbleOff = !bubbleMode;
                foreach (var go in chrome) if (go) go.SetActive(!bubbleMode);
                if (!bubbleMode) bubbleCg.alpha = 0f;
                else
                {
                    var bsc = Speakers.Color(line.who);
                    bName.text = Loc.T(Speakers.Name(line.who)).ToUpperInvariant(); bName.color = bsc;
                    bBorder.color = new Color(bsc.r * 0.6f, bsc.g * 0.6f, bsc.b * 0.6f, 1f); tailImg.color = bBorder.color;
                    bText.text = Loc.T(line.text);
                    float hgt = Mathf.Clamp(bText.preferredHeight, 30f, 300f);
                    bubble.sizeDelta = new Vector2(560, 56 + hgt);
                    bText.text = "";
                    if (line.who != lastWho) bubbleCg.alpha = 0f;   // yeni konuşan: balon onun başında belirir
                }
                var outText = bubbleMode ? bText : body;
                bool foe = line.who == "gnasher" || line.who == "guardian" || line.who == "king" || line.who == "rat" || line.who == "shadewing" || line.who == "nyxmaw";
                prt.gameObject.SetActive(!narrator);
                plate.gameObject.SetActive(!narrator);
                if (!narrator && PortraitStudio.I != null) raw.texture = PortraitStudio.I.Speaker(line.who);
                var sc = Speakers.Color(line.who);
                nameT.text = Loc.T(narrator ? "" : Speakers.Name(line.who));
                nameT.color = sc;
                halo.color = new Color(sc.r, sc.g, sc.b, 0.45f);
                // Dostlar solda, düşmanlar sağda; metin karşı tarafa yaslanır. Anlatıcı: ortada italik.
                float side = foe ? 1f : -1f;
                prt.anchoredPosition = new Vector2(620 * side, 175);
                plate.pivot = new Vector2(foe ? 1 : 0, 0.5f);
                plate.anchoredPosition = new Vector2(foe ? 460 : -460, -86);
                var bodyRt = (RectTransform)body.transform.parent;
                bodyRt.pivot = new Vector2(foe ? 1 : 0, 1);
                bodyRt.anchoredPosition = narrator ? new Vector2(-550, -96) : new Vector2(foe ? 460 : -460, -128);
                bodyRt.sizeDelta = new Vector2(narrator ? 1100 : 940, 200);
                body.alignment = narrator ? TextAnchor.UpperCenter : foe ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
                // Anlatıcı: gerçek italik yazı tipi, soluk altın; konuşma: düz, krem
                body.font = narrator && UISkin.StoryItalic != null ? UISkin.StoryItalic : (UISkin.Story ?? UISkin.Body);
                body.fontStyle = narrator && UISkin.StoryItalic == null ? FontStyle.Italic : FontStyle.Normal;
                body.color = narrator ? new Color(0.95f, 0.86f, 0.62f) : new Color(0.98f, 0.94f, 0.85f);
                // İsim: harfler arası boşluk (Cinzel büyük harf, daha asil durur)
                if (!narrator) nameT.text = Loc.T(Speakers.Name(line.who)).ToUpperInvariant();
                nameGlow.effectColor = new Color(sc.r, sc.g, sc.b, 0.5f);
                if (narrator) bodyRt.pivot = new Vector2(0, 1);
                // Konuşan değişince portre kayarak gelir
                if (!narrator && line.who != lastWho) prt.gameObject.AddComponent<PortraitSlide>().from = 60f * side;
                lastWho = line.who;
                hint.gameObject.SetActive(false);
                // Daktilo efekti
                string full = Loc.T(line.text);
                float t = 0; int shown = 0;
                yield return null;
                while (shown < full.Length)
                {
                    t += Time.unscaledDeltaTime * 55f;
                    shown = Mathf.Min(full.Length, (int)t);
                    outText.text = full.Substring(0, shown);
                    if (bubbleMode) body.text = outText.text;
                    PlaceBubble();
                    if (Input.GetKeyDown(KeyCode.Escape)) skipAll = true;
                    if (Advance() || skipAll) { shown = full.Length; outText.text = full; if (bubbleMode) body.text = full; }
                    yield return null;
                }
                hint.gameObject.SetActive(true);
                PlaceBubble();
                yield return null;
                while (!Advance() && !skipAll) { PlaceBubble(); if (Input.GetKeyDown(KeyCode.Escape)) skipAll = true; yield return null; }
                AudioFX.Play("click", 0.3f, 0);
            }
            Destroy(panel.gameObject);
            Destroy(bubble.gameObject);
            // Oynanış sırasındaki konuşmadan sonra kamera kahramana döner (ara sahnede bölüm kendi çekimini sürdürür)
            if (camUsed && prev != GameManager.State.Cutscene && CameraRig.I != null) CameraRig.I.EndOrbit();
            BottomHud(true);
            if (skipAll) skipUntil = Time.unscaledTime + 6f;    // kısa ara ile gelen sonraki blok da atlansın
            if (gm.state == GameManager.State.Dialogue) gm.SetState(prev == GameManager.State.Dialogue ? GameManager.State.Playing : prev);
            onDone?.Invoke();
        }

        /// <summary>Alt HUD (eylem çubuğu, saldırı, Çanta, etkileşim şeridi) diyalog sırasında yumuşakça gizlenir.</summary>
        int dlgDepth;
        void BottomHud(bool show)
        {
            dlgDepth = Mathf.Max(0, dlgDepth + (show ? -1 : 1));
            if (show && dlgDepth > 0) return;   // iç içe diyaloglar: sonuncusu bitince geri gelsin
            if (hud == null) return;
            foreach (var n in new[] { "EylemCubugu", "Saldiri", "etkilesim" })
            {
                var t = hud.Find(n); if (t != null) FadeHud(t.gameObject, show);
            }
            if (bagButton != null) FadeHud(bagButton.gameObject, show);
        }

        static void FadeHud(GameObject go, bool show)
        {
            var g = go.GetComponent<CanvasGroup>() ?? go.AddComponent<CanvasGroup>();
            g.alpha = show ? 1f : 0f; g.blocksRaycasts = show; g.interactable = show;
        }

        public static bool AutoAdvance;   // Otomatik test botu: diyalogları kendiliğinden geçer
        static float autoNext;
        static bool Advance() =>
            (AutoAdvance && Time.unscaledTime > autoNext && (autoNext = Time.unscaledTime + 0.6f) > 0) ||
            Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
            (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);

        // ================================================================== Ödül pencereleri
        public void ShowLoot(string swordId, int gold, int potions, bool newSword)
        {
            var panel = Modal("Treasure!", 820, 460);
            string body = "";
            if (swordId != null)
            {
                var s = Items.Get(swordId);
                body += $"<size=40><color=#{ColorUtility.ToHtmlStringRGB(s.RarityColor)}>{s.name}</color></size>\n<color=#{ColorUtility.ToHtmlStringRGB(s.RarityColor)}>{s.RarityName}</color>  ·  +{s.bonusDamage} damage  ·  +{Mathf.RoundToInt(s.bonusCrit * 100)}% crit\n<i>{s.lore}</i>\n";
            }
            if (gold > 0) body += $"\n+{gold} gold";
            if (potions > 0) body += $"   +{potions} potions";
            UISkin.Label(UISkin.Rect("m", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(740, 280)), body, 28, UISkin.Parchment);
            if (swordId != null && newSword)
                UISkin.Button(panel, "Equip", new Vector2(0.5f, 0), new Vector2(-170, 70), new Vector2(300, 80), () => { hero?.Equip(swordId); CloseModal(panel); });
            UISkin.Button(panel, "OK", new Vector2(0.5f, 0), new Vector2(swordId != null && newSword ? 170 : 0, 70), new Vector2(300, 80), () => CloseModal(panel));
        }

        /// <summary>Sandıktan çıkan eşya: büyük simge (nadirlik halesi + altın çerçeve), ad, nadirlik, özellikler; Kuşan / Çantaya Koy.</summary>
        public void ShowItemLoot(string id, System.Action done)
        {
            var gd = Gear.Get(id); var sw = gd == null ? Items.Get(id) : null;
            Color rc = Loot.ColorOf(id);
            var panel = Modal("Treasure!", 900, 560);
            var box = UISkin.Rect("simge", panel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(150, 150));
            UISkin.Img(UISkin.Stretch("hale", box, -40), UISkin.Radial, new Color(rc.r, rc.g, rc.b, 0.7f)).raycastTarget = false;
            UISkin.Img(box, UISkin.GoldSlot, Color.white).type = Image.Type.Sliced;
            var ri = UISkin.Stretch("i", box, 8).gameObject.AddComponent<RawImage>(); ri.texture = ItemIcons.Get(id); ri.raycastTarget = false;
            box.gameObject.AddComponent<UIPulse>();
            string rarity = gd != null ? Items.RarityName(gd.rarity) : sw.RarityName;
            string stats = gd != null ? gd.StatLine() : $"+{sw.bonusDamage} {Loc.T("damage")}, +{Mathf.RoundToInt(sw.bonusCrit * 100)}% {Loc.T("crit")}";
            string lore = Loc.T(gd != null ? gd.lore : sw.lore);
            var t = UISkin.Label(UISkin.Rect("m", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(800, 190)),
                $"<size=38><color=#{ColorUtility.ToHtmlStringRGB(rc)}>{Loc.T(Loot.NameOf(id))}</color></size>\n<size=22><color=#{ColorUtility.ToHtmlStringRGB(rc)}>{Loc.T(rarity)}</color> · {Loc.T(gd != null ? gd.SlotName : "Sword")}</size>\n{stats}\n<size=20><i><color=#d8c890>\"{lore}\"</color></i></size>", 26, UISkin.Parchment);
            UISkin.WowButton(panel, "Equip", new Vector2(0.5f, 0), new Vector2(-170, 66), new Vector2(300, 78), () =>
            {
                if (gd != null) Gear.Equip(id); else hero?.Equip(id);
                CloseModal(panel); done?.Invoke();
            }, 30);
            UISkin.Button(panel, "To Bag", new Vector2(0.5f, 0), new Vector2(170, 66), new Vector2(300, 78), () => { CloseModal(panel); done?.Invoke(); }, 28);
        }

        /// <summary>Seviye atlayınca açılan yetenek: ekran ortasında simge + ad + açıklama, eylem çubuğundaki düğme parlar.</summary>
        public void AbilityUnlocked(Ability a)
        {
            StartCoroutine(AbilityUnlockedCo(a));
        }

        IEnumerator AbilityUnlockedCo(Ability a)
        {
            yield return new WaitForSecondsRealtime(0.3f);
            // WoW: yeni büyü simgesi ekranın üstünde parlar, sonra eylem çubuğundaki yerine uçar (ad/açıklama yazısı yok)
            RectTransform slot = null;
            foreach (var b in abilityButtons) if (b.Index >= 0 && hero != null && b.Index < hero.abilities.Length && hero.abilities[b.Index] == a) slot = b.Rt;
            IconToast(UISkin.AbilityIcon(a.id, a.color), null, a.color, "NEW ABILITY", slot);
        }

        // ---------------------------------------------------------------- WoW tarzı simge bildirimi
        // Yeni yetenek / yeni eşya: üstte ortada dönen ışınlar + renkli hale içinde simge kartı belirir, küçük başlık,
        // kısa süre sonra hedefine (eylem çubuğu yuvası / Çanta) uçarak kaybolur. Birden fazlası sırayla gelir.
        readonly Queue<IEnumerator> iconToasts = new Queue<IEnumerator>();
        bool iconToastBusy;

        public void IconToast(Sprite sprite, Texture tex, Color glow, string header, RectTransform flyTo)
        {
            iconToasts.Enqueue(IconToastCo(sprite, tex, glow, header, flyTo));
            if (!iconToastBusy) StartCoroutine(RunIconToasts());
        }

        /// <summary>Yeni eşya: nadirlik renginde parlayan simge, Çanta düğmesine uçar.</summary>
        public void ItemToast(string id)
        {
            var c = Loot.ColorOf(id);
            var g = Gear.Get(id);
            bool legend = g != null ? g.rarity == Rarity.Efsanevi : Items.Swords.ContainsKey(id) && Items.Get(id).rarity == Rarity.Efsanevi;
            string head = legend ? Loc.T("LEGENDARY") + "\n" + Loc.T(Loot.NameOf(id)) : Loc.T(Loot.NameOf(id));
            IconToast(null, ItemIcons.Get(id), c, head, bagButton);
        }

        IEnumerator RunIconToasts()
        {
            iconToastBusy = true;
            while (iconToasts.Count > 0) { yield return StartCoroutine(iconToasts.Dequeue()); yield return new WaitForSecondsRealtime(0.15f); }
            iconToastBusy = false;
        }

        IEnumerator IconToastCo(Sprite sprite, Texture tex, Color glow, string header, RectTransform flyTo)
        {
            bool twoLine = header.Contains("\n");
            float S = twoLine ? 104f : 64f;   // efsanevi eşya: büyük simge + ad   // küçük ve sade: ekranın ortasını kapatmasın
            var root = UISkin.Rect("SimgeBildirim", overlayLayer, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -150), new Vector2(S, S));
            var cg = root.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false;
            // Koyu yumuşak zemin: renkli hale her arka planda (ör. turuncu lavda turuncu efsanevi) seçilsin
            UISkin.Img(UISkin.Stretch("golge", root, -30), UISkin.Radial, new Color(0, 0, 0, 0.5f)).raycastTarget = false;
            var gl = Color.Lerp(glow, Color.white, 0.25f);
            // Arkada yavaş dönen ışınlar + yumuşak hale
            var rays = UISkin.Stretch("isinlar", root, -95);
            for (int i = 0; i < 6; i++)
            {
                var ray = UISkin.Rect("isin", rays, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 330));
                ray.localRotation = Quaternion.Euler(0, 0, i * 30f);
                UISkin.Img(ray, UISkin.Radial, new Color(gl.r, gl.g, gl.b, 0.45f)).raycastTarget = false;
            }
            rays.gameObject.AddComponent<SpinUI>();
            rays.gameObject.SetActive(false);
            var halo = UISkin.Img(UISkin.Stretch("hale", root, -18), UISkin.Radial, new Color(gl.r, gl.g, gl.b, 0.9f)); halo.raycastTarget = false;
            // Çerçeve: altın kenar + koyu iç, içinde simge
            UISkin.Img(UISkin.Stretch("kenar", root, -5), UISkin.Square, Color.Lerp(UISkin.Gold, glow, 0.35f)).raycastTarget = false;
            UISkin.Img(UISkin.Stretch("ic", root, 0), UISkin.Square, new Color(0.04f, 0.03f, 0.05f, 1f)).raycastTarget = false;
            var iconRt = UISkin.Stretch("simge", root, 6);
            if (sprite != null) UISkin.Img(iconRt, sprite, Color.white).raycastTarget = false;
            else { var ri = iconRt.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false; }
            var flash = UISkin.Img(UISkin.Stretch("parilti", root, 0), UISkin.Square, new Color(1, 1, 1, 0.9f)); flash.raycastTarget = false;
            // Küçük başlık (WoW "New Spell" gibi); adı/açıklaması yok
            var hdrRt = UISkin.Rect("baslik", root, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, twoLine ? 32 : 18), new Vector2(420, twoLine ? 56 : 28));
            var hdr = UISkin.Label(hdrRt, Loc.T(header), twoLine ? 21 : 17, Color.Lerp(glow, Color.white, 0.3f), TextAnchor.MiddleCenter, true);
            hdr.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
            var hcg = hdrRt.gameObject.AddComponent<CanvasGroup>();
            AudioFX.Play("magic", 0.35f, 0);
            // Belir: aşağı kayarak büyür, beyaz parıltı söner
            var basePos = root.anchoredPosition;
            for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.4f)
            {
                cg.alpha = Mathf.Clamp01(k * 2f);
                root.localScale = Vector3.one * Mathf.LerpUnclamped(0.35f, 1f, KS.EaseOutBack(k));
                root.anchoredPosition = basePos + new Vector2(0, 40f * (1f - k));
                flash.color = new Color(1, 1, 1, 0.9f * (1f - k));
                yield return null;
            }
            cg.alpha = 1; root.localScale = Vector3.one; root.anchoredPosition = basePos; flash.color = Color.clear;
            // Bekle: hale nefes alır
            for (float t = 0, hold = twoLine ? 2.6f : 0.9f; t < hold; t += Time.unscaledDeltaTime)
            {
                halo.color = new Color(gl.r, gl.g, gl.b, 0.7f + 0.25f * Mathf.Sin(t * 5f));
                yield return null;
            }
            if (flyTo != null && flyTo.gameObject.activeInHierarchy)
            {
                // Hedefe uç: başlık söner, kart küçülerek yay çizerek yuvaya iner
                Vector3 from = root.position, to = flyTo.position;
                float endScale = Mathf.Clamp(flyTo.rect.width * flyTo.lossyScale.x / Mathf.Max(1f, S * root.lossyScale.x), 0.3f, 1f);
                for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.6f)
                {
                    float e = k * k * (3f - 2f * k);
                    hcg.alpha = 1f - Mathf.Clamp01(k * 3f);
                    rays.localScale = Vector3.one * (1f - e);
                    root.position = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 60f * root.lossyScale.y;
                    root.localScale = Vector3.one * Mathf.Lerp(1f, endScale, e);
                    yield return null;
                }
                StartCoroutine(PulseRect(flyTo, glow));
                AudioFX.Play("equip", 0.5f, 0);
            }
            else for (float k = 1; k > 0f; k -= Time.unscaledDeltaTime / 0.45f) { cg.alpha = k; yield return null; }
            Destroy(root.gameObject);
        }

        /// <summary>Yuvaya inen simge: hedef düğme kısa bir an büyüyüp parlar.</summary>
        IEnumerator PulseRect(RectTransform rt, Color glow)
        {
            if (rt == null) yield break;
            var ring = UISkin.Img(UISkin.Stretch("inis", rt, -22), UISkin.Radial, new Color(glow.r, glow.g, glow.b, 0.9f)); ring.raycastTarget = false;
            var s0 = rt.localScale;
            for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.45f)
            {
                if (rt == null) yield break;
                rt.localScale = s0 * (1f + 0.18f * Mathf.Sin(k * Mathf.PI));
                ring.color = new Color(glow.r, glow.g, glow.b, 0.9f * (1f - k));
                yield return null;
            }
            if (rt != null) rt.localScale = s0;
            if (ring != null) Destroy(ring.gameObject);
        }

        /// <summary>
        /// Yeni güç (kalıntı): WoW efsanevi eşya gibi: arkasında dönen ışın halesi, büyük parlayan simge (altın çerçeve),
        /// kalıntının renginde ad, "Efsanevi Kalıntı", güç ve hikâye satırı.
        /// </summary>
        public void ShowRelic(RelicDef r)
        {
            var panel = Modal("New Power!", 960, 620);
            var c = r.color;
            var box = UISkin.Rect("simge", panel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(170, 170));
            var rays = UISkin.Stretch("isinlar", box, -110);
            for (int i = 0; i < 8; i++)
            {
                var ray = UISkin.Rect("isin", rays, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26, 380));
                ray.localRotation = Quaternion.Euler(0, 0, i * 22.5f);
                UISkin.Img(ray, UISkin.Radial, new Color(c.r, c.g, c.b, 0.35f)).raycastTarget = false;
            }
            rays.gameObject.AddComponent<SpinUI>();
            rays.gameObject.SetActive(false);
            UISkin.Img(UISkin.Stretch("hale", box, -50), UISkin.Radial, new Color(c.r, c.g, c.b, 0.9f)).raycastTarget = false;
            UISkin.Img(box, UISkin.GoldSlot, Color.white).type = Image.Type.Sliced;
            var ri = UISkin.Stretch("i", box, 9).gameObject.AddComponent<RawImage>(); ri.texture = ItemIcons.Relic(r); ri.raycastTarget = false;
            box.gameObject.AddComponent<UIPulse>();
            string hex = ColorUtility.ToHtmlStringRGB(c);
            var t = UISkin.Label(UISkin.Rect("m", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(860, 230)),
                $"<size=44><color=#{hex}>{Loc.T(r.name)}</color></size>\n<size=22><color=#ff9a2e>{Loc.T("Legendary Relic")}</color></size>\n{Loc.T(r.power)}\n<size=20><i><color=#d8c890>\"{Loc.T(r.lore)}\"</color></i></size>", 27, UISkin.Parchment);
            t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
            AudioFX.Play("levelup", 0.8f, 0);
            UISkin.WowButton(panel, "Awesome!", new Vector2(0.5f, 0), new Vector2(0, 62), new Vector2(320, 80), () => { CloseModal(panel); ShowHUD(hero); }, 32);
        }

        RectTransform Modal(string title, float w, float h)
        {
            GameManager.Paused = true; Time.timeScale = 0f;
            var dim = UISkin.Stretch("modalKarartma", menuLayer);
            UISkin.Img(dim, UISkin.Square, new Color(0, 0, 0, 0.55f)).raycastTarget = true;
            var panel = UISkin.Rect("modal", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            var pimg = UISkin.Img(panel, UISkin.Panel, Color.white);
            if (UISkin.ApplyWowPanel(pimg) && UISkin.WowBanner != null)
            {
                // Başlık el çizimi kırmızı-altın şerit üstünde, panelin üst kenarına oturur
                var bn = UISkin.Rect("serit", panel, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(Mathf.Min(w - 80, 720), 104));
                var bi = UISkin.Img(bn, UISkin.WowBanner, Color.white); bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = 157f / 104f; bi.raycastTarget = false;
                var tl = UISkin.Label(UISkin.Rect("baslik", panel, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(Mathf.Min(w - 200, 560), 70)), title, 40, new Color(1f, 0.86f, 0.4f), TextAnchor.MiddleCenter, true);
                var to = tl.gameObject.AddComponent<Outline>(); to.effectColor = new Color(0.15f, 0.02f, 0, 0.95f); to.effectDistance = new Vector2(2, -2);
                UISkin.AutoArt(tl, title, 70f, 44f);   // Arena176: başlık da altın yazı görseli
            }
            else
                UISkin.Label(UISkin.Rect("baslik", panel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(w - 40, 70)), title, 46, UISkin.Gold, TextAnchor.MiddleCenter, true);
            panel.gameObject.AddComponent<PopIn>();
            return panel;
        }

        void CloseModal(RectTransform panel)
        {
            Destroy(panel.parent.gameObject);
            GameManager.Paused = false; Time.timeScale = GameManager.Speed;
        }

        // ================================================================== Envanter
        void ShowInventory()
        {
            if (!GameManager.CanControl) return;
            ShowCharacterSheet(); return;   // WoW tarzı karakter + çanta sayfası (UI/CharacterSheet.cs)
#pragma warning disable CS0162
            var art = Resources.Load<Texture2D>("UI/InventoryPanel");
            if (art != null) { ShowInventoryArt(art); return; }
            var panel = Modal("Bag", 1200, 760);
            var d = SaveSystem.Data;
            float y = -110;
            foreach (var id in d.swords)
            {
                var s = Items.Get(id);
                var row = UISkin.Rect("k_" + id, panel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(1100, 86));
                UISkin.Img(row, UISkin.PanelLight, id == d.equipped ? new Color(1.1f, 1.05f, 0.8f) : Color.white);
                UISkin.Label(UISkin.Rect("ad", row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(760, 80)),
                    $"<color=#{ColorUtility.ToHtmlStringRGB(s.RarityColor)}>{s.name}</color>  <size=22>({s.RarityName}) +{s.bonusDamage} damage, +{Mathf.RoundToInt(s.bonusCrit * 100)}% crit{(s.burnDps > 0 ? ", burns" : "")}{(s.flame.a > 0 ? ", blue flame" : "")}</size>", 28, UISkin.Parchment, TextAnchor.MiddleLeft, true);
                if (id == d.equipped) UISkin.Label(UISkin.Rect("k", row, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-30, 0), new Vector2(220, 70)), "Equipped", 26, UISkin.Gold, TextAnchor.MiddleRight, true);
                else
                {
                    string cap = id;
                    UISkin.Button(row, "Equip", new Vector2(1, 0.5f), new Vector2(-130, 0), new Vector2(200, 64), () => { hero.Equip(cap); CloseModal(panel); ShowInventory(); }, 26);
                }
                y -= 96;
            }
            string relics = "";
            foreach (var r in Relics.All) if (Relics.Has(r.id)) relics += $"<color=#{ColorUtility.ToHtmlStringRGB(r.color)}>{Loc.T(r.name)}</color>: {Loc.T(r.power)}\n";
            if (relics != "")
                UISkin.Label(UISkin.Rect("esyalar", panel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(1100, 170)), relics, 22, UISkin.Parchment, TextAnchor.UpperLeft);
            UISkin.Button(panel, "Close", new Vector2(0.5f, 0), new Vector2(0, 54), new Vector2(280, 74), () => CloseModal(panel));
            BagToggle((RectTransform)panel.parent, () => CloseModal(panel));
#pragma warning restore CS0162
        }

        /// <summary>Çanta açıkken karartma HUD'daki Bag düğmesini örter: aynı yere aynı düğme konur, tekrar basınca çanta kapanır.</summary>
        static readonly Vector2 BagAnchor = new Vector2(1, 0), BagPos = new Vector2(-115, 262);
        void BagToggle(RectTransform dim, System.Action close)
        {
            var b = UISkin.Button(dim, "Bag", BagAnchor, BagPos, new Vector2(150, 68), () => close(), 24);
            b.transform.SetAsLastSibling();
        }

        /// <summary>El çizimi çanta ekranı: solda 3D kahraman, ortada ekipman yuvaları (kılıç, pelerin, mühür), sağda 4x3 eşya ızgarası.</summary>
        int invPage; string invSelected;
        bool invReopen;   // Çanta içinden yenileniyorsa açılış sesi çalmasın

        void ShowInventoryArt(Texture2D art)
        {
            const float W = 1536, H = 1024;
            if (!invReopen) AudioFX.Play("bag_open", 0.8f, 0.05f);
            invReopen = false;
            GameManager.Paused = true; Time.timeScale = 0f;
            var dim = UISkin.Stretch("modalKarartma", menuLayer);
            UISkin.Img(dim, UISkin.Square, new Color(0, 0, 0, 0.6f)).raycastTarget = true;
            var panel = UISkin.Rect("canta", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1380, 920));
            panel.gameObject.AddComponent<PopIn>();
            var bg = UISkin.Stretch("arka", panel).gameObject.AddComponent<Image>();
            bg.sprite = Sprite.Create(art, new Rect(0, 0, art.width, art.height), new Vector2(0.5f, 0.5f)); bg.raycastTarget = true;
            var d = SaveSystem.Data;
            UISkin.Label(Norm("baslik", panel, 735, 85, 1245, 175, W, H), "Bag", 40, UISkin.Gold, TextAnchor.MiddleCenter, true);
            // Kahraman önizlemesi (canlı 3D)
            var prev = Norm("onizleme", panel, 115, 160, 505, 830, W, H);
            var raw = prev.gameObject.AddComponent<RawImage>(); raw.texture = PortraitStudio.I != null ? (PortraitStudio.I.heroFullRT ?? PortraitStudio.I.heroRT) : null; raw.uvRect = new Rect(0, 0, 1, 1);
            var sw = Items.Get(d.equipped);
            UISkin.Label(Norm("istat", panel, 215, 730, 505, 830, W, H),
                $"<color=#{ColorUtility.ToHtmlStringRGB(sw.RarityColor)}>{sw.name}</color>\nLevel {d.level} · Damage {Mathf.RoundToInt(hero.unit.damage)} · Health {Mathf.RoundToInt(hero.unit.maxHp)}", 22, UISkin.Parchment);
            // Eşya ızgarası: kılıçlar + ekipman, 12'lik sayfalar
            var items = new List<string>(d.swords); items.AddRange(d.gear);
            int pages = Mathf.Max(1, (items.Count + 11) / 12);
            invPage = Mathf.Clamp(invPage, 0, pages - 1);
            float[] xs = { 742, 925, 1108, 1290 }; float[] ys = { 252, 435, 618 };
            // Alt bilgi kartı: seçilen eşyanın adı, statları, karşılaştırması ve büyük "Kuşan" düğmesi
            var card = Norm("bilgiKarti", panel, 560, 840, 1480, 975, W, H);
            Text info = UISkin.Label(UISkin.Rect("yazi", card, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(card.rect.width > 10 ? card.rect.width - 230 : 640, 120)),
                "Tap an item to see it. Drag it onto your hero, or press Equip.", 21, UISkin.Parchment, TextAnchor.MiddleLeft);
            var equipBtn = UISkin.Button(card, "Equip", new Vector2(1, 0.5f), new Vector2(-105, 0), new Vector2(200, 76), () => { }, 28);
            equipBtn.gameObject.SetActive(false);

            // ---- Warcraft tarzı karakter paneli: yuvalar karakterin etrafında, silah ortada ayak hizasında
            void ShowCard(string text, string btn, bool active, System.Action act)
            {
                info.text = text;
                equipBtn.gameObject.SetActive(btn != null);
                if (btn == null) return;
                equipBtn.interactable = active;
                equipBtn.GetComponentInChildren<Text>().text = Loc.T(btn);
                equipBtn.onClick.RemoveAllListeners();
                equipBtn.onClick.AddListener(() => act?.Invoke());
            }
            void Reopen() { invReopen = true; invReopen = true; Destroy(dim.gameObject); GameManager.Paused = false; Time.timeScale = GameManager.Speed; ShowInventory(); }
            void EquipSlot(float x0, float y0, float size, string slotName, string itemId, bool isSword)
            {
                var sc = Norm("yuva_" + slotName, panel, x0, y0, x0 + size, y0 + size, W, H);
                var si = sc.gameObject.AddComponent<Image>(); si.sprite = UISkin.Slot ?? UISkin.Panel; si.type = Image.Type.Sliced;
                GearDef g = isSword ? null : Gear.Get(itemId);
                SwordDef swd = isSword ? Items.Get(itemId) : null;
                bool has = itemId != null && (isSword || g != null);
                Color rc = !has ? Color.white : isSword ? swd.RarityColor : g.RarityColor;
                si.color = has ? Color.white : new Color(1, 1, 1, 0.55f);
                if (has)
                {
                    UISkin.Img(UISkin.Stretch("kenar", sc, 2), UISkin.Ring, rc);
                    var ic = PackLinks.Icon(itemId);
                    if (ic != null) { var ri = UISkin.Stretch("simge", sc, size * 0.09f).gameObject.AddComponent<RawImage>(); ri.texture = ic; ri.raycastTarget = false; }
                    else UISkin.Label(sc, isSword ? swd.name : g.name, 13, rc, TextAnchor.MiddleCenter, true);
                }
                else UISkin.Label(sc, Loc.T(slotName), 15, new Color(1, 1, 1, 0.45f), TextAnchor.MiddleCenter, true);
                var bt = sc.gameObject.AddComponent<Button>();
                bt.onClick.AddListener(() =>
                {
                    AudioFX.Play("click", 0.5f);
                    if (!has) { ShowCard($"<b>{Loc.T(slotName)}</b>: " + Loc.T("empty. Drag an item here or tap one on the right."), null, false, null); return; }
                    string nm = isSword ? swd.name : g.name;
                    string stats = isSword ? $"+{swd.bonusDamage} {Loc.T("damage")}, +{Mathf.RoundToInt(swd.bonusCrit * 100)}% {Loc.T("crit")}" : g.StatLine();
                    string txt = $"<color=#{ColorUtility.ToHtmlStringRGB(rc)}>{Loc.T(nm)}</color>  {stats}";
                    if (isSword) ShowCard(txt, null, false, null);   // Kılıç çıkarılamaz, sadece değiştirilir
                    else ShowCard(txt, "Unequip", true, () => { Gear.Unequip(itemId); Reopen(); });
                });
                sc.gameObject.AddComponent<ButtonPop>();
            }
            string Eq(GearSlot sl) { var g = Gear.EquippedIn(sl); return g != null ? g.id : null; }
            // Sol sütun: Miğfer, Kolye, Zırh — Sağ sütun (çerçevedeki halkalar): Yüzük, Çizme — Orta alt: Silah
            EquipSlot(122, 200, 84, "Helm", Eq(GearSlot.Helm), false);
            EquipSlot(122, 300, 84, "Amulet", Eq(GearSlot.Amulet), false);
            EquipSlot(122, 400, 84, "Armor", Eq(GearSlot.Armor), false);
            EquipSlot(585, 285, 92, "Ring", Eq(GearSlot.Ring), false);
            EquipSlot(585, 470, 92, "Boots", Eq(GearSlot.Boots), false);
            // Kalıntılar (bölüm ödülleri): sahip olunanların renkli halkası; dokununca güçleri
            {
                var rs = Norm("yuva_Relic", panel, 585, 655, 677, 747, W, H);
                var ri = rs.gameObject.AddComponent<Image>(); ri.sprite = UISkin.Slot ?? UISkin.Panel; ri.type = Image.Type.Sliced;
                string powers = ""; RelicDef last = null;
                foreach (var r in Relics.All) if (Relics.Has(r.id)) { last = r; powers += $"<color=#{ColorUtility.ToHtmlStringRGB(r.color)}>{Loc.T(r.name)}</color>: {Loc.T(r.power)}\n"; }
                ri.color = last != null ? Color.white : new Color(1, 1, 1, 0.55f);
                if (last != null) UISkin.Img(UISkin.Stretch("kenar", rs, 2), UISkin.Ring, last.color);
                UISkin.Label(rs, last != null ? Loc.T(last.name) : Loc.T("Relic"), 13, last != null ? last.color : new Color(1, 1, 1, 0.45f), TextAnchor.MiddleCenter, true);
                rs.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                    ShowCard(powers != "" ? "<size=17>" + powers.TrimEnd('\n') + "</size>" : Loc.T("Relics are earned by defeating chapter bosses."), null, false, null));
            }
            EquipSlot(268, 838, 92, "Sword", d.equipped, true);
            var dropZone = Norm("takmaAlani", panel, 100, 140, 720, 860, W, H);   // Karakter + yuvalar: buraya bırakılan eşya kuşanılır
            for (int i = 0; i < 12 && invPage * 12 + i < items.Count; i++)
            {
                string id = items[invPage * 12 + i];
                var gd = Gear.Get(id);
                var s2 = gd == null ? Items.Get(id) : null;
                Color rc = gd != null ? gd.RarityColor : s2.RarityColor;
                string nm = gd != null ? gd.name : s2.name;
                bool on = gd != null ? Gear.IsEquipped(id) : id == d.equipped;
                float x = xs[i % 4], y = ys[i / 4];
                var cell = Norm("yuva_" + id, panel, x + 10, y + 10, x + 150, y + 150, W, H);
                var im = cell.gameObject.AddComponent<Image>(); im.sprite = UISkin.Slot ?? UISkin.Panel; im.type = Image.Type.Sliced;
                im.color = on ? new Color(1.2f, 1.1f, 0.7f) : new Color(1, 1, 1, 0.9f);
                UISkin.Img(UISkin.Stretch("kenar", cell, 2), UISkin.Ring, new Color(rc.r, rc.g, rc.b, on ? 1f : 0.6f));
                var icon = PackLinks.Icon(id);
                if (icon != null)
                {
                    var ir = UISkin.Stretch("simge", cell, 14).gameObject.AddComponent<RawImage>();
                    ir.texture = icon; ir.raycastTarget = false;
                    UISkin.Label(UISkin.Rect("ad", cell, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(136, 22)), nm, 12, rc, TextAnchor.MiddleCenter, true);
                }
                else UISkin.Label(cell, nm, 17, rc, TextAnchor.MiddleCenter, true);
                UISkin.Label(UISkin.Rect("tur", cell, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(130, 24)),
                    gd != null ? gd.SlotName : "Sword", 13, new Color(1, 1, 1, 0.6f));
                // Kuşanılandan iyiyse yeşil yukarı ok, kötüyse soluk kırmızı aşağı ok
                int cmp = Gear.Compare(id);
                if (cmp != 0)
                {
                    var arrow = UISkin.Label(UISkin.Rect("ok", cell, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-6, -6), new Vector2(40, 40)),
                        cmp > 0 ? "▲" : "▼", cmp > 0 ? 34 : 22, cmp > 0 ? new Color(0.36f, 1f, 0.42f) : new Color(1f, 0.4f, 0.35f, 0.7f), TextAnchor.UpperRight, true);
                    var ol = arrow.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0, 0, 0, 0.8f);
                }
                string diff = Gear.DiffLine(id);
                string detail = (gd != null
                    ? $"<color=#{ColorUtility.ToHtmlStringRGB(rc)}>{Loc.T(nm)}</color>  {gd.StatLine()}"
                    : $"<color=#{ColorUtility.ToHtmlStringRGB(rc)}>{Loc.T(nm)}</color>  +{s2.bonusDamage} {Loc.T("damage")}, +{Mathf.RoundToInt(s2.bonusCrit * 100)}% {Loc.T("crit")}")
                    + (diff != "" ? "\n<size=20>" + diff + "</size>" : "\n<size=18><i>" + Loc.T(gd != null ? gd.lore : s2.lore) + "</i></size>");
                if (on)
                {
                    // Kuşanılı: yeşil onay rozeti
                    var chk = UISkin.Label(UISkin.Rect("kusanili", cell, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -6), new Vector2(40, 40)), "✓", 30, new Color(0.4f, 1f, 0.45f), TextAnchor.UpperLeft, true);
                    chk.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
                }
                var b = cell.gameObject.AddComponent<Button>();
                b.onClick.AddListener(() =>
                {
                    // Tek dokunuş: bilgi kartı + Kuşan düğmesi (kuşanılıysa "Kuşanıldı")
                    invSelected = id;
                    info.text = detail;
                    AudioFX.Play("click", 0.5f);
                    equipBtn.gameObject.SetActive(true);
                    equipBtn.interactable = !on;
                    equipBtn.GetComponentInChildren<Text>().text = Loc.T(on ? "Equipped" : "Equip");
                    equipBtn.onClick.RemoveAllListeners();
                    equipBtn.onClick.AddListener(() =>
                    {
                        if (gd != null) Gear.Equip(id); else hero.Equip(id);
                        invReopen = true; Destroy(dim.gameObject); GameManager.Paused = false; Time.timeScale = GameManager.Speed; ShowInventory();
                    });
                });
                cell.gameObject.AddComponent<ButtonPop>();
                // Sürükle-bırak: eşyayı sol taraftaki karaktere/yuvalara sürükleyince kuşanır
                var drag = cell.gameObject.AddComponent<ItemDrag>();
                drag.dropZone = dropZone; drag.icon = icon; drag.label = nm; drag.color = rc;
                drag.onDrop = () =>
                {
                    if (gd != null) Gear.Equip(id); else hero.Equip(id);
                    invReopen = true; Destroy(dim.gameObject); GameManager.Paused = false; Time.timeScale = GameManager.Speed; ShowInventory();
                };
            }
            if (pages > 1)
            {
                UISkin.Button(panel, "◀", new Vector2(0.5f, 0), new Vector2(120, 150), new Vector2(80, 64), () => { invPage = (invPage + pages - 1) % pages; invReopen = true; Destroy(dim.gameObject); GameManager.Paused = false; Time.timeScale = GameManager.Speed; ShowInventory(); }, 30);
                UISkin.Label(UISkin.Rect("sayfa", panel, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(220, 150), new Vector2(120, 50)), $"{invPage + 1}/{pages}", 24, UISkin.Parchment);
                UISkin.Button(panel, "▶", new Vector2(0.5f, 0), new Vector2(320, 150), new Vector2(80, 64), () => { invPage = (invPage + 1) % pages; invReopen = true; Destroy(dim.gameObject); GameManager.Paused = false; Time.timeScale = GameManager.Speed; ShowInventory(); }, 30);
            }
            void CloseBag() { AudioFX.Play("bag_close", 0.8f, 0.05f); Destroy(dim.gameObject); GameManager.Paused = false; Time.timeScale = GameManager.Speed; }
            UISkin.Button(dim, "Close", new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(260, 70), CloseBag, 26);
            BagToggle(dim, CloseBag);
        }

        // ================================================================== Menüler
        /// <summary>Başka bir mod (Arena) kendi arayüzünü açarken: hikâye HUD'u ve menüler kapanır.</summary>
        public void HideForMode()
        {
            hud.gameObject.SetActive(false);
            hero = null;
            ClearMenus();
            SetBoss(null);
        }

        void ClearMenus()
        {
            foreach (Transform c in menuLayer) Destroy(c.gameObject);
            pausePanel = null;
        }

        /// <summary>
        /// Ana menü: sadece Hikâye Modu (kaldığı yerden devam eder) ve Ayarlar.
        /// slam = giriş sinematiğinin sonunda logo büyük bir darbeyle iner.
        /// </summary>
        public void ShowTitle(bool slam = false)
        {
            hud.gameObject.SetActive(false);
            hero = null;
            ClearMenus();
            var t = UISkin.Stretch("Baslik", menuLayer);
            var anim = t.gameObject.AddComponent<TitleAnim>();
            anim.slam = slam;

            // Logo + parıltı katmanı + alt başlık
            var logo = UISkin.Rect("logo", t, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(570, -190), new Vector2(900, 170));   // Arena174: sol kenara sabit (geniş ekranda "M" kesiliyordu)
            // Kullanıcı (3.12): oyunun adı MOONCLAW — ChatGPT ile üretilen logo görseli (Resources/UI/Wow/logo_moonclaw); yoksa yazı
            var logoTex = Resources.Load<Texture2D>("UI/Wow/logo_moonclaw");
            Image logoImg = null;
            if (logoTex != null)
            {
                logo.sizeDelta = new Vector2(1000, 1000f * logoTex.height / logoTex.width);
                logoImg = UISkin.Img(logo, Sprite.Create(logoTex, new Rect(0, 0, logoTex.width, logoTex.height), new Vector2(0.5f, 0.5f)), Color.white, "logoResim");
                logoImg.preserveAspect = true; logoImg.raycastTarget = false;
            }
            var lt = UISkin.Label(logo, logoTex != null ? "" : "MOONCLAW", 110, UISkin.Gold, TextAnchor.MiddleCenter, true);
            var o = lt.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.2f, 0.1f, 0, 0.9f); o.effectDistance = new Vector2(4, -4);
            var shadow = lt.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color(0, 0, 0, 0.6f); shadow.effectDistance = new Vector2(0, -10);
            var shine = UISkin.Label(logo, logoTex != null ? "" : "MOONCLAW", 110, new Color(1, 1, 1, 0), TextAnchor.MiddleCenter, true, "parilti");
            var sub = UISkin.Rect("alt", t, new Vector2(0.2f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -300), new Vector2(900, 64));
            var subText = UISkin.Label(sub, "", 42, UISkin.Parchment, TextAnchor.MiddleCenter, true);
            anim.logo = logo; anim.logoImg = logoImg; anim.logoText = lt; anim.logoOutline = o; anim.shine = shine; anim.sub = sub; anim.subText = subText;

            // Kullanıcı (3.12): önce şampiyon seçilir → menü kaybolur, seçilen şampiyon sahnede tek başına gösteriş klibini oynar →
            // sonra solda Story/Arena, sağda ranked bilgisi (tıklayınca lig ayrıntıları).
            var pickTitle = UISkin.Rect("secBaslik", t, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 552), new Vector2(900, 50));
            var pt = UISkin.Label(pickTitle, "Choose your champion", 34, UISkin.Gold, TextAnchor.MiddleCenter, true);
            pt.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
            if (Loc.Code == "en") UISkin.ArtText(pt, "choose_champion", new Vector2(0, -4));   // Arena176: altın yazı görseli
            anim.items.Add(pickTitle);
            var lastPick = PvP.ChampInfo.FromKey(PvP.ArenaSave.Data.champion);
            for (int i = 0; i < PvP.ChampInfo.All.Length; i++)
            {
                var c = PvP.ChampInfo.All[i];
                bool last = c == lastPick;
                var card = UISkin.Rect("sampiyon" + c, t, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2((i - 1.5f) * 262f, 280), new Vector2(244, 480));   // 3.12 (kullanıcı: "tanıtımda full boyutunu koy 3D"): tam boy kart
                // Arena174 (kullanıcı: gri kalanlar): kartın gri taş zemini çerçevenin üstünden şerit gibi taşıyordu → görünmez tıklama alanı +
                // çerçevenin içinde kalan lacivert zemin; seçili kartın sınıf ışığı hafif (Rogue sarısı kartı soluk sarıya boyuyordu)
                var bg = UISkin.Img(card, UISkin.Square, new Color(1, 1, 1, 0.001f)); bg.raycastTarget = true;
                UISkin.Img(UISkin.Stretch("zemin", card, 14), UISkin.Square, last ? new Color(0.07f, 0.09f, 0.18f, 0.96f) : new Color(0.04f, 0.05f, 0.1f, 0.94f)).raycastTarget = false;
                var cc = PvP.ChampInfo.ClassColor(c);
                if (last) UISkin.Img(UISkin.Stretch("parilti", card, -14), UISkin.Soft, new Color(cc.r, cc.g, cc.b, 0.16f)).raycastTarget = false;
                // Tam boy canlı 3D karakter (bekleme klibinde nefes alır, silahıyla): yuvarlak portre yerine kartın üst 3/4'ü
                var por = UISkin.Rect("portre", card, new Vector2(0.5f, 1), new Vector2(0.5f, 1f), new Vector2(0, -26), new Vector2(200, 330));
                var mask = UISkin.Img(por, UISkin.Square, new Color(0.04f, 0.035f, 0.06f, 0.85f)); mask.gameObject.AddComponent<RectMask2D>(); mask.raycastTarget = false;
                UISkin.Img(UISkin.Stretch("isik", por, 0), UISkin.Soft, new Color(0.35f, 0.42f, 0.7f, 0.28f)).raycastTarget = false;   // ay ışığı mavisi (sınıf rengi zeytin yeşili duruyordu)
                var pvw = PvP.ArenaModelPreview.Create(c, PvP.ArenaShop.Equipped(PvP.ChampInfo.Key(c)), 70f + i, 312, 534);
                var raw = UISkin.Stretch("rt", por, 0).gameObject.AddComponent<RawImage>(); raw.texture = pvw.rt; raw.raycastTarget = false;
                card.gameObject.AddComponent<PvP.PreviewOwner>().preview = pvw;
                // Kart çerçevesi kenarları kapladığı için ad daha dar alana tek satır sığdırılır (Arena62: "ral Gnawrat")
                var adT = UISkin.Label(UISkin.Rect("ad", card, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 112), new Vector2(228, 34)), PvP.ChampInfo.Name(c), PvP.ChampInfo.Name(c).Length > 13 ? 19 : 22, last ? UISkin.Gold : UISkin.Parchment, TextAnchor.MiddleCenter, true);
                adT.horizontalOverflow = HorizontalWrapMode.Wrap; adT.resizeTextForBestFit = true; adT.resizeTextMinSize = 13; adT.resizeTextMaxSize = 22;
                var snT = UISkin.Label(UISkin.Rect("sinif", card, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 82), new Vector2(220, 28)), PvP.ChampInfo.Class(c), 20, cc, TextAnchor.MiddleCenter, true);
                UISkin.ArtAuto(adT, new Vector2(-24, -5)); UISkin.ArtAuto(snT, new Vector2(0, -5));   // Arena176: kart adları altın yazı görseli
                var frameArt = PvP.ArenaBuffRow.RankCard;
                if (frameArt != null) { var fi = UISkin.Img(UISkin.Stretch("kartCerceve", card, -14), frameArt, last ? Color.white : new Color(0.8f, 0.78f, 0.75f)); fi.raycastTarget = false; }
                var b = card.gameObject.AddComponent<Button>(); b.targetGraphic = bg;
                var cb = b.colors; cb.highlightedColor = new Color(1.2f, 1.15f, 1.05f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); b.colors = cb;
                var pick = c;
                b.onClick.AddListener(() => { if (!picking) StartCoroutine(PickChampionCo(pick)); });
                card.gameObject.AddComponent<ButtonPop>();
                anim.items.Add(card);
            }
            var settings = UISkin.WowButton(t, "Settings", new Vector2(0, 0), new Vector2(170, 60), new Vector2(260, 64), () => ShowSettings(true), 26);
            anim.items.Add((RectTransform)settings.transform);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var ver = UISkin.Label(UISkin.Rect("surum", t, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 10), new Vector2(600, 40)), "Development build 0.1", 20, new Color(1, 1, 1, 0.4f), TextAnchor.LowerRight);
            // Test: sürüm yazısına 5 kez dokun → geliştirici bölüm seçimi. Sadece editör/Development Build; mağaza sürümünde yok.
            int taps = 0;
            ver.raycastTarget = true;
            ver.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (++taps >= 5) { taps = 0; ShowChapterSelect(); } });
#else
            UISkin.Label(UISkin.Rect("surum", t, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 10), new Vector2(600, 40)), "v" + Application.version, 20, new Color(1, 1, 1, 0.4f), TextAnchor.LowerRight);
#endif
        }

        bool picking;
        public void ProbePick(PvP.Champion c) { if (!picking) StartCoroutine(PickChampionCo(c)); }
        public void ProbeLeague() => ShowLeagueDetails();
        public void ProbeStoryPick() { var t = menuLayer.Find("Baslik"); if (t != null) ShowStoryPick(t); }

        /// <summary>Şampiyon seçildi: menü kaybolur, sahnede yalnız o kalır ve gösteriş klibini oynar, sonra mod menüsü belirir.</summary>
        IEnumerator PickChampionCo(PvP.Champion c)
        {
            picking = true;
            AudioFX.Play("click");
            var ad = PvP.ArenaSave.Data; ad.champion = PvP.ChampInfo.Key(c); PvP.ArenaSave.Save();
            yield return HideTitleMenu(0.4f);
            ClearMenus();
            yield return GameManager.I.ShowcaseChampion(c);
            ShowTitleModes(c);
            picking = false;
        }

        /// <summary>Vitrin sonrası: solda Story / Arena, sağda ranked özeti (tıklayınca lig ayrıntıları).</summary>
        void ShowTitleModes(PvP.Champion c)
        {
            ClearMenus();
            var t = UISkin.Stretch("Baslik", menuLayer);
            var items = new List<RectTransform>();
            var cc = PvP.ChampInfo.ClassColor(c);

            // Sol: şampiyonun adı + modlar
            var nm = UISkin.Rect("ad", t, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(110, 330), new Vector2(620, 70));
            var nt = UISkin.Label(nm, PvP.ChampInfo.Name(c), 56, UISkin.Gold, TextAnchor.MiddleLeft, true);
            nt.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
            UISkin.ArtAuto(nt, new Vector2(0, -6));   // Arena176: ana menü kahraman adı altın yazı
            items.Add(nm);
            var cl = UISkin.Rect("sinif", t, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(112, 276), new Vector2(620, 40));
            var clT = UISkin.Label(cl, PvP.ChampInfo.Class(c), 28, cc, TextAnchor.MiddleLeft, true); clT.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
            UISkin.ArtAuto(clT, new Vector2(0, -6));
            items.Add(cl);

            var d = SaveSystem.Data;
            bool prog = SaveSystem.HasProgress;
            float y = 150;
            var story = UISkin.WowButton(t, "Story", new Vector2(0, 0.5f), new Vector2(360, y), new Vector2(500, 110), () => ShowStoryPick(t), 46);
            items.Add((RectTransform)story.transform);
            if (prog)
            {
                int ch = Mathf.Clamp(d.currentChapter, 0, GameManager.ChapterNames.Length - 1);
                var cap = UISkin.Rect("devam", t, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(360, y - 76), new Vector2(700, 36));
                UISkin.Label(cap, "Continue · " + GameManager.ChapterNames[ch], 24, new Color(1f, 0.86f, 0.5f), TextAnchor.MiddleCenter, true).gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
                items.Add(cap);
                y -= 40;
            }
            y -= 150;
            var arena = UISkin.WowButton(t, "Arena", new Vector2(0, 0.5f), new Vector2(360, y), new Vector2(500, 110), () => GameManager.I.StartArena(), 46);
            items.Add((RectTransform)arena.transform);
            y -= 120;
            if (prog)
            {
                var ng = UISkin.WowButton(t, "New Game", new Vector2(0, 0.5f), new Vector2(240, y), new Vector2(260, 70), () => ConfirmRestart(true), 26);
                items.Add((RectTransform)ng.transform);
            }
            var change = UISkin.WowButton(t, "Change Champion", new Vector2(0, 0.5f), new Vector2(prog ? 520 : 360, y), new Vector2(prog ? 280 : 500, 70), () =>
            {
                if (picking) return;
                GameManager.I.ResetTitleChampions(); ShowTitle();
            }, 24);
            items.Add((RectTransform)change.transform);
            var settings = UISkin.WowButton(t, "Settings", new Vector2(0, 0.5f), new Vector2(360, y - 86), new Vector2(300, 62), () => ShowSettings(true), 24);
            items.Add((RectTransform)settings.transform);

            // Sağ: ranked özeti
            items.Add(RankedPanel(t));
            StartCoroutine(SlideInCo(items));
        }

        /// <summary>
        /// Kullanıcı (3.12): "Story seçeneğinde ilk hikâye Purrcival'ın hikâyesi olsun, sonra aşama aşama ilerleriz" —
        /// Story'ye basınca hikâye seçimi açılır: Purrcival · The Moonstone Oath (kaldığı yerden), diğerleri yakında.
        /// </summary>
        void ShowStoryPick(Transform t)
        {
            var old = t.Find("hikayeSec"); if (old != null) { Destroy(old.gameObject); return; }
            var p = UISkin.Rect("hikayeSec", t, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(760, 520));
            var dim = UISkin.Img(UISkin.Stretch("karart", p, -4000), UISkin.Square, new Color(0, 0, 0, 0.55f)); dim.raycastTarget = true;
            var bg = UISkin.Img(p, UISkin.Panel, new Color(0.9f, 0.88f, 0.95f, 0.97f)); bg.type = Image.Type.Sliced; bg.raycastTarget = true;
            UISkin.ApplyWowPanel(bg, 44f);
            var head = UISkin.Label(UISkin.Rect("b", p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(700, 60)), "Choose a Story", 44, UISkin.Gold, TextAnchor.MiddleCenter, true);
            head.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
            // 1) Purrcival
            var card = UISkin.Rect("purrcival", p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(660, 190));
            var cbg = UISkin.Img(card, UISkin.Panel, new Color(1.1f, 1.02f, 0.85f)); cbg.type = Image.Type.Sliced; cbg.raycastTarget = true;
            var por = UISkin.Rect("portre", card, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(150, 150));
            var mask = UISkin.Img(por, UISkin.Round, new Color(0.06f, 0.05f, 0.08f)); mask.gameObject.AddComponent<Mask>().showMaskGraphic = true; mask.raycastTarget = false;
            var pvw = PvP.ArenaModelPreview.CreatePortrait(PvP.Champion.Rogue, PvP.ArenaShop.Equipped(PvP.ChampInfo.Key(PvP.Champion.Rogue)), 90f, 256);
            if (pvw != null) { var raw = UISkin.Stretch("rt", mask.transform, 3).gameObject.AddComponent<RawImage>(); raw.texture = pvw.rt; raw.raycastTarget = false; card.gameObject.AddComponent<PvP.PreviewOwner>().preview = pvw; }
            UISkin.Img(UISkin.Stretch("halka", por, -5), UISkin.Ring, UISkin.Gold).raycastTarget = false;
            var nmT = UISkin.Label(UISkin.Rect("ad", card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(200, -22), new Vector2(440, 56)), "Purrcival", 44, UISkin.Gold, TextAnchor.MiddleLeft, true);
            nmT.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
            UISkin.Label(UISkin.Rect("alt", card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(200, -78), new Vector2(440, 36)), "The Moonstone Oath", 26, UISkin.Parchment, TextAnchor.MiddleLeft, true);
            var d = SaveSystem.Data;
            string cap = SaveSystem.HasProgress ? "Continue · " + GameManager.ChapterNames[Mathf.Clamp(d.currentChapter, 0, GameManager.ChapterNames.Length - 1)] : "A young cat knight swears an oath to the Moonstone.";
            var capT = UISkin.Label(UISkin.Rect("devam", card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(200, -122), new Vector2(440, 50)), cap, 20, new Color(0.85f, 0.85f, 0.9f), TextAnchor.UpperLeft, true);
            capT.horizontalOverflow = HorizontalWrapMode.Wrap;
            var b = card.gameObject.AddComponent<Button>(); b.targetGraphic = cbg;
            b.onClick.AddListener(() => { Destroy(p.gameObject); GameManager.I.PlayStory(); });
            // 2) Yakında
            var soon = UISkin.Rect("yakinda", p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -318), new Vector2(660, 80));
            UISkin.Img(soon, UISkin.Panel, new Color(0.5f, 0.6f, 0.95f, 0.85f)).type = Image.Type.Sliced;   // Arena176: gri şerit yerine lacivert
            UISkin.Label(soon, "More stories coming soon", 26, new Color(0.75f, 0.75f, 0.8f), TextAnchor.MiddleCenter, true);
            UISkin.WowButton(p, "Back", new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(240, 66), () => Destroy(p.gameObject), 26);
        }

        /// <summary>Sağdaki ranked kartı: rank amblemi/adı, puan, G/M, seri ve bir sonraki ranka çubuk. Tıklayınca lig ayrıntıları.</summary>
        RectTransform RankedPanel(Transform t)
        {
            var ad = PvP.ArenaSave.Data;
            var rank = PvP.ArenaRanks.Of(ad.rating); var next = PvP.ArenaRanks.Next(ad.rating);
            var p = UISkin.Rect("ranked", t, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-90, 60), new Vector2(480, 400));
            var bg = UISkin.Img(p, UISkin.Panel, new Color(0.9f, 0.88f, 0.95f, 0.96f)); bg.type = Image.Type.Sliced; bg.raycastTarget = true;
            UISkin.ApplyWowPanel(bg, 44f);   // Arena176: rank-renkli parıltı kaldırıldı (Novice beyazı lacivert paneli griye çekiyordu)
            var rkHead = UISkin.Label(UISkin.Rect("b", p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(480, 40)), "RANKED ARENA · SEASON 1", 22, UISkin.GoldDark + new Color(0.25f, 0.25f, 0.2f), TextAnchor.MiddleCenter, true);
            if (UISkin.AutoArt(rkHead, "Ranked Arena", 40f, 30f)) rkHead.rectTransform.anchoredPosition += new Vector2(0, -4);
            // Amblem: rank renginde halka + kılıç ikonu
            var em = UISkin.Rect("amblem", p, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -138), new Vector2(150, 150));
            if (PvP.ArenaBuffRow.PlaceEmblem(em, PvP.ArenaRanks.IndexOf(ad.rating)))
            {
                UISkin.Img(UISkin.Stretch("isik", em, -26), UISkin.Soft, new Color(rank.color.r, rank.color.g, rank.color.b, 0.35f)).transform.SetAsFirstSibling();
            }
            else
            {
            UISkin.Img(em, UISkin.Round, new Color(0.06f, 0.05f, 0.08f)).raycastTarget = false;
            var trophy = PvP.ArenaBuffRow.Art("ui_trophy");
            if (trophy != null) { var tm = UISkin.Img(UISkin.Stretch("kupaMaske", em, 8), UISkin.Round, Color.white); tm.raycastTarget = false; tm.gameObject.AddComponent<Mask>().showMaskGraphic = false; UISkin.Img(UISkin.Stretch("kupa", tm.transform, 0), trophy, new Color(0.75f, 0.75f, 0.75f)).raycastTarget = false; }
            else UISkin.Img(UISkin.Stretch("ic", em, 14), UISkin.Soft, new Color(rank.color.r, rank.color.g, rank.color.b, 0.75f)).raycastTarget = false;
            UISkin.Img(UISkin.Stretch("halka", em, -4), UISkin.Ring, rank.color).raycastTarget = false;
            UISkin.Label(UISkin.Stretch("no", em), RomanRank(PvP.ArenaRanks.IndexOf(ad.rating)), 44, Color.white, TextAnchor.MiddleCenter, true).gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
            }
            // Arena176 (kullanıcı: "o kadar fazla yazıya gerek yok, lig sembolü altında ürettiğimiz fontlarla rank puanı yazsın"):
            // sembolün altında yalnız rank adı + puan, ChatGPT altın yazı görselleriyle; sonraki rank çizgisi ince çubuk (yazısız)
            var words = rank.name.ToLowerInvariant().Split(' ');
            if (UISkin.ArtLine(p, "rk", words, new Vector2(0, -246), 40f, 420f, 14f) == null)
                UISkin.Label(UISkin.Rect("rk", p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -226), new Vector2(460, 48)), rank.name, 36, rank.color, TextAnchor.MiddleCenter, true).gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
            if (UISkin.ArtNumber(p, "pu", ad.rating, new Vector2(0, -306), 54f, 300f) == null)
                UISkin.Label(UISkin.Rect("pu", p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -282), new Vector2(460, 50)), ad.rating.ToString("N0"), 40, UISkin.Gold, TextAnchor.MiddleCenter, true);
            float k = next == null ? 1f : Mathf.Clamp01((ad.rating - rank.min) / (float)(next.min - rank.min));
            var bar = UISkin.Rect("cubuk", p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -350), new Vector2(340, 12));
            UISkin.Img(bar, UISkin.Square, new Color(0, 0, 0, 0.6f)).raycastTarget = false;
            var fill = UISkin.Img(UISkin.Stretch("dolu", bar, 2), UISkin.Square, new Color(1f, 0.78f, 0.3f)); fill.raycastTarget = false;
            var fr = fill.rectTransform; fr.anchorMax = new Vector2(k, 1);
            var b = p.gameObject.AddComponent<Button>(); b.targetGraphic = bg;
            var cb = b.colors; cb.highlightedColor = new Color(1.15f, 1.12f, 1.05f); b.colors = cb;
            b.onClick.AddListener(() => { AudioFX.Play("click"); ShowLeagueDetails(); });
            p.gameObject.AddComponent<ButtonPop>();
            return p;
        }

        static string RomanRank(int i) => new[] { "I", "II", "III", "IV", "V", "VI", "VII" }[Mathf.Clamp(i, 0, 6)];

        /// <summary>Lig ayrıntıları: tüm ranklar ve eşikleri (şimdiki vurgulu), puan kuralları, efsanevi şartı, istatistikler.</summary>
        void ShowLeagueDetails()
        {
            var ad = PvP.ArenaSave.Data;
            var panel = Modal("Ranked League", 1320, 900);
            int cur = PvP.ArenaRanks.IndexOf(ad.rating), best = PvP.ArenaRanks.BestIndex;
            // Sol sütun: rank merdiveni (en üstte Wrathful)
            UISkin.Label(UISkin.Rect("ls", panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -100), new Vector2(600, 40)), "Ranks", 30, UISkin.Gold, TextAnchor.MiddleLeft, true);
            int n = PvP.ArenaRanks.All.Length;
            for (int i = n - 1; i >= 0; i--)
            {
                var r = PvP.ArenaRanks.All[i];
                int row = n - 1 - i;
                var rr = UISkin.Rect("rank" + i, panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -150 - row * 92), new Vector2(600, 82));
                // Arena174: gri taş satırlar yerine lacivert-altın satır (btn_navy); bulunduğun rank parlak, diğerleri hafif sönük
                var rowSp = UISkin.WowPart("btn_navy", new Vector4(80, 24, 80, 24));
                var rb = UISkin.Img(rr, rowSp ?? UISkin.Panel, rowSp != null ? (i == cur ? Color.white : new Color(0.72f, 0.72f, 0.78f, 0.92f)) : i == cur ? new Color(1.25f, 1.15f, 0.85f) : new Color(0.6f, 0.6f, 0.66f, 0.85f)); rb.type = Image.Type.Sliced;
                if (rowSp != null) rb.pixelsPerUnitMultiplier = rowSp.rect.height / 82f;
                if (i == cur)
                {
                    // Arena176: rank rengi (Novice beyazı) satırı griye boyuyordu → altın parıltı, satırın ARKASINDA
                    var gl = UISkin.Img(UISkin.Stretch("parilti", rr, -12), UISkin.Soft, new Color(1f, 0.78f, 0.3f, 0.45f)); gl.raycastTarget = false;
                    gl.transform.SetParent(panel, true); gl.transform.SetSiblingIndex(rr.GetSiblingIndex());
                }
                var ic = UISkin.Rect("ic", rr, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(70, 70));
                var emb = PvP.ArenaBuffRow.RankEmblem(i);
                if (emb != null)
                {
                    // Ulaşılmamış ranklar soluk (WoW'daki kilitli unvan gibi)
                    var ei = UISkin.Img(ic, emb, i <= best ? Color.white : new Color(0.32f, 0.32f, 0.36f, 0.85f)); ei.preserveAspect = true;
                }
                else
                {
                    UISkin.Img(ic, UISkin.Round, new Color(0.06f, 0.05f, 0.08f));
                    UISkin.Img(UISkin.Stretch("halka", ic, -2), UISkin.Ring, i <= best ? r.color : new Color(0.35f, 0.35f, 0.38f));
                    UISkin.Label(UISkin.Stretch("no", ic), RomanRank(i), 24, i <= best ? Color.white : new Color(0.55f, 0.55f, 0.58f), TextAnchor.MiddleCenter, true);
                }
                UISkin.Label(UISkin.Rect("ad", rr, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(90, 10), new Vector2(380, 40)), r.name, 28, i <= best ? r.color : new Color(0.6f, 0.6f, 0.62f), TextAnchor.MiddleLeft, true);
                string tag = i == cur ? "<color=#ffd36b>◄ You are here</color>" : i == n - 1 ? "<color=#ff8000>Legendary weapons</color>" : i <= best ? "Reached" : "";
                UISkin.Label(UISkin.Rect("not", rr, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(90, -20), new Vector2(380, 28)), tag, 18, new Color(0.85f, 0.82f, 0.75f), TextAnchor.MiddleLeft);
                UISkin.Label(UISkin.Rect("min", rr, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(150, 40)), r.min.ToString("N0") + "+", 26, UISkin.Parchment, TextAnchor.MiddleRight, true);
            }
            // Sağ sütun: kurallar + istatistik
            string R(string col, string s) => "<color=#" + col + ">" + s + "</color>";
            var rules =
                R("e2bd6a", "<b>Rating</b>") + "\n" +
                "• A win earns <b>+" + PvP.ArenaRewards.MinGain + " to +" + PvP.ArenaRewards.MaxGain + "</b> (more against stronger foes).\n" +
                "• A loss costs " + PvP.ArenaRewards.MinGain + "–" + PvP.ArenaRewards.MaxGain + ".\n" +
                "• Win streaks grow the gain: the <b>" + PvP.ArenaRewards.StreakFull + "th win in a row</b> earns " + R("ffb347", "+" + PvP.ArenaRewards.StreakGain) + ".\n" +
                "• Your title keeps your best rank reached.\n\n" +
                R("ff8000", "<b>Legendary Weapons</b>") + "\n" +
                "• One per class (Rogue: a pair of daggers).\n" +
                "• Requires " + R("ff3a3a", "Wrathful Gladiator") + " and " + R("ffd36b", PvP.ArenaShop.LegendaryRating.ToString("N0") + " rating") + ".\n" +
                "• Found in the Legendary vault (Arena → Legendary).";
            UISkin.Label(UISkin.Rect("kurallar", panel, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-50, -100), new Vector2(560, 440)), rules, 24, UISkin.Parchment, TextAnchor.UpperLeft);
            var stats =
                R("e2bd6a", "<b>Your Record</b>") + "\n" +
                "Rating: <b>" + ad.rating.ToString("N0") + "</b>    Best: <b>" + ad.bestRating.ToString("N0") + "</b>\n" +
                R("7fe07f", ad.wins + " wins") + "  ·  " + R("ff7070", ad.losses + " losses") + "\n" +
                "Win streak: <b>" + ad.winStreak + "</b>    Best streak: <b>" + ad.bestStreak + "</b>";
            UISkin.Label(UISkin.Rect("kayit", panel, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-50, -560), new Vector2(560, 170)), stats, 24, UISkin.Parchment, TextAnchor.UpperLeft);
            UISkin.WowButton(panel, "Close", new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(260, 70), () => CloseModal(panel), 28);
        }

        /// <summary>Mod menüsü öğeleri sırayla kayarak belirir.</summary>
        IEnumerator SlideInCo(List<RectTransform> items)
        {
            var rows = new List<(RectTransform rt, CanvasGroup cg, Vector2 home, float dir)>();
            foreach (var it in items)
            {
                if (it == null) continue;
                var cg = it.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0; cg.blocksRaycasts = false;
                rows.Add((it, cg, it.anchoredPosition, it.anchorMin.x > 0.5f ? 1f : -1f));
            }
            float t = 0;
            while (true)
            {
                t += Time.unscaledDeltaTime; bool all = true;
                for (int i = 0; i < rows.Count; i++)
                {
                    var r = rows[i]; if (r.rt == null) continue;
                    float k = KS.EaseOutBack(Mathf.Clamp01((t - i * 0.1f) / 0.5f));
                    r.rt.anchoredPosition = r.home + new Vector2(r.dir * 380f * (1 - k), 0);
                    r.cg.alpha = Mathf.Clamp01(k * 1.4f);
                    r.cg.blocksRaycasts = k > 0.6f;
                    if (k < 1f) all = false;
                }
                if (all) yield break;
                yield return null;
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Sadece geliştirici testi: herhangi bir bölüme atla.</summary>
        void ShowChapterSelect()
        {
            var panel = Modal("Chapters (dev)", 1000, 760);
            GameManager.Paused = false; Time.timeScale = GameManager.Speed;
            for (int i = 0; i < GameManager.ChapterNames.Length; i++)
            {
                int idx = i;
                UISkin.Button(panel, GameManager.ChapterNames[i], new Vector2(0.5f, 1), new Vector2(0, -140 - i * 104), new Vector2(860, 88), () => { CloseModal(panel); GameManager.I.StartChapter(idx, true); }, 30);
            }
            // Test: görünümü değişen ekipmanı ver ve kuşan
            UISkin.Button(panel, "Test: Legendary Gear", new Vector2(0.5f, 0), new Vector2(-300, 56), new Vector2(300, 74), () =>
            {
                foreach (var id in new[] { "h_horned", "a_oath", "r_swift" }) { Loot.Give(id); Gear.Equip(id); }
                UI.I.Toast("Legendary gear equipped (test)");
            }, 22);
            UISkin.Button(panel, "Back", new Vector2(0.5f, 0), new Vector2(120, 56), new Vector2(260, 74), () => CloseModal(panel));
        }
#endif

        void ShowSettings() => ShowSettings(false);

        /// <summary>Ayarlar. Ana menüden açılınca hikâyeyi baştan başlatma seçeneği de vardır.</summary>
        void ShowSettings(bool fromTitle)
        {
            bool canRestart = fromTitle && SaveSystem.HasProgress;
            var panel = Modal("Settings", 820, canRestart ? 960 : 870);
            var d = SaveSystem.Data;
            Text sTxt = null, mTxt = null, qTxt = null;
            string[] q = { "Low", "Medium", "High" };
            string OnOff(bool b) => b ? "On" : "Off";
            sTxt = UISkin.Button(panel, "", new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(620, 88), () => { d.sound = !d.sound; SaveSystem.Save(); sTxt.text = Loc.T("Sound: " + OnOff(d.sound)); }).GetComponentInChildren<Text>();
            mTxt = UISkin.Button(panel, "", new Vector2(0.5f, 1), new Vector2(0, -260), new Vector2(620, 88), () => { d.music = !d.music; SaveSystem.Save(); AudioFX.RefreshMute(); mTxt.text = Loc.T("Music: " + OnOff(d.music)); }).GetComponentInChildren<Text>();
            qTxt = UISkin.Button(panel, "", new Vector2(0.5f, 1), new Vector2(0, -370), new Vector2(620, 88), () => { d.quality = (d.quality + 1) % 3; SaveSystem.Save(); PostFX.I?.ApplyQuality(); qTxt.text = Loc.T("Graphics: " + q[d.quality]); }).GetComponentInChildren<Text>();
            sTxt.text = Loc.T("Sound: " + OnOff(d.sound));
            mTxt.text = Loc.T("Music: " + OnOff(d.music));
            qTxt.text = Loc.T("Graphics: " + q[d.quality]);
            float NextVol(float v) => v <= 0.01f ? 1f : Mathf.Round((v - 0.25f) * 4f) / 4f;
            Text mvTxt = null, svTxt = null;
            mvTxt = UISkin.Button(panel, "", new Vector2(0.5f, 1), new Vector2(-160, -590), new Vector2(300, 80), () => { d.musicVol = NextVol(d.musicVol); SaveSystem.Save(); AudioFX.RefreshMute(); mvTxt.text = Loc.T("Music volume") + $" {d.musicVol * 100:0}%"; }, 26).GetComponentInChildren<Text>();
            svTxt = UISkin.Button(panel, "", new Vector2(0.5f, 1), new Vector2(160, -590), new Vector2(300, 80), () => { d.sfxVol = NextVol(d.sfxVol); SaveSystem.Save(); AudioFX.RefreshMute(); AudioFX.Play("click"); svTxt.text = Loc.T("Effects volume") + $" {d.sfxVol * 100:0}%"; }, 26).GetComponentInChildren<Text>();
            mvTxt.text = Loc.T("Music volume") + $" {d.musicVol * 100:0}%";
            svTxt.text = Loc.T("Effects volume") + $" {d.sfxVol * 100:0}%";
            Text cmTxt = null;
            cmTxt = UISkin.Button(panel, "", new Vector2(0.5f, 1), new Vector2(-160, -700), new Vector2(300, 80), () => { d.combatMusic = !d.combatMusic; SaveSystem.Save(); cmTxt.text = Loc.T("Combat music: " + OnOff(d.combatMusic)); }, 24).GetComponentInChildren<Text>();
            cmTxt.text = Loc.T("Combat music: " + OnOff(d.combatMusic));
            // Kamera: klasik yukarıdan (WC3) ya da arkadan takip (WoW)
            Text camTxt = null;
            camTxt = UISkin.Button(panel, "", new Vector2(0.5f, 1), new Vector2(160, -700), new Vector2(300, 80), () => { CameraRig.Chase = !CameraRig.Chase; camTxt.text = Loc.T(CameraRig.Chase ? "Camera: Behind" : "Camera: Classic"); }, 24).GetComponentInChildren<Text>();
            camTxt.text = Loc.T(CameraRig.Chase ? "Camera: Behind" : "Camera: Classic");
            UISkin.Button(panel, Loc.T("Language: ") + Loc.LanguageName, new Vector2(0.5f, 1), new Vector2(0, -480), new Vector2(620, 88), () =>
            {
                Loc.Next();
                CloseModal(panel);
                if (fromTitle) ShowTitle();
                ShowSettings(fromTitle);
            });
            if (canRestart)
                UISkin.Button(panel, "Restart Story", new Vector2(0.5f, 1), new Vector2(0, -810), new Vector2(620, 88), () => { CloseModal(panel); ConfirmRestart(); }, 32);
            UISkin.Button(panel, "Close", new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(260, 74), () => CloseModal(panel));
        }

        void ConfirmRestart() => ConfirmRestart(false);

        /// <summary>Hikâyeyi sıfırlar. startNow: onaylanınca doğrudan Bölüm I'e başlar (giriş aksiyonuyla).</summary>
        void ConfirmRestart(bool startNow)
        {
            var panel = Modal(startNow ? "New Game?" : "Restart Story?", 900, 460);
            UISkin.Label(UISkin.Rect("m", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(800, 180)),
                "The story will start again from Chapter I.\nYour level, gold and swords will be reset.", 30, UISkin.Parchment);
            UISkin.Button(panel, startNow ? "Start" : "Restart", new Vector2(0.5f, 0), new Vector2(-170, 70), new Vector2(300, 84), () =>
            {
                CloseModal(panel); SaveSystem.NewGame();
                if (startNow) GameManager.I.PlayStory(); else ShowTitle();
            });
            UISkin.Button(panel, "Cancel", new Vector2(0.5f, 0), new Vector2(170, 70), new Vector2(300, 84), () => CloseModal(panel));
        }

        /// <summary>Ana menü yumuşakça kaybolur (Story Mode'a basınca giriş aksiyonu sırasında).</summary>
        public IEnumerator HideTitleMenu(float dur = 0.35f)
        {
            var t = menuLayer.Find("Baslik");
            if (t == null) yield break;
            if (!t.TryGetComponent<CanvasGroup>(out var cg)) cg = t.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false; cg.interactable = false;
            float time = 0;
            while (time < dur && cg != null) { time += Time.unscaledDeltaTime; cg.alpha = 1 - time / dur; yield return null; }
            if (cg != null) cg.alpha = 0;
        }

        public void ShowPause(bool on)
        {
            if (pausePanel != null) { Destroy(pausePanel); pausePanel = null; }
            if (!on) return;
            var dim = UISkin.Stretch("Duraklat", menuLayer);
            pausePanel = dim.gameObject;
            UISkin.Img(dim, UISkin.Square, new Color(0, 0, 0, 0.6f)).raycastTarget = true;
            var p = UISkin.Rect("p", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 600));
            UISkin.Img(p, UISkin.Panel, Color.white);
            UISkin.Label(UISkin.Rect("b", p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(560, 80)), "Paused", 48, UISkin.Gold, TextAnchor.MiddleCenter, true);
            UISkin.Button(p, "Resume", new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(460, 88), () => GameManager.I.Pause(false));
            if (GameManager.I.current != null)   // Arena modunda hikâye bölümü yok
                UISkin.Button(p, "Restart Chapter", new Vector2(0.5f, 1), new Vector2(0, -280), new Vector2(460, 88), () => { GameManager.I.Pause(false); GameManager.I.RetryChapter(); }, 28);
            UISkin.Button(p, "Settings", new Vector2(0.5f, 1), new Vector2(0, -390), new Vector2(460, 88), ShowSettings);
            UISkin.Button(p, "Main Menu", new Vector2(0.5f, 1), new Vector2(0, -500), new Vector2(460, 88), () => { GameManager.I.Pause(false); GameManager.I.ShowTitle(); });
        }

        public IEnumerator ChapterCard(string title, string subtitle)
        {
            var card = UISkin.Stretch("BolumKarti", overlayLayer);
            var bg = UISkin.Img(card, UISkin.Square, new Color(0, 0, 0, 1));
            var t1 = UISkin.Label(UISkin.Rect("t1", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1600, 90)), title, 60, UISkin.Gold, TextAnchor.MiddleCenter, true);
            var t2 = UISkin.Label(UISkin.Rect("t2", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(1600, 90)), subtitle, 72, UISkin.Parchment, TextAnchor.MiddleCenter, true);
            float t = 0;
            while (t < 3.2f)
            {
                t += Time.unscaledDeltaTime;
                float a = t < 0.6f ? t / 0.6f : t > 2.4f ? 1 - (t - 2.4f) / 0.8f : 1;
                t1.color = new Color(UISkin.Gold.r, UISkin.Gold.g, UISkin.Gold.b, a);
                t2.color = new Color(UISkin.Parchment.r, UISkin.Parchment.g, UISkin.Parchment.b, a);
                bg.color = new Color(0, 0, 0, t > 2.2f ? Mathf.Clamp01(1 - (t - 2.2f) / 1f) : 1);
                yield return null;
            }
            Destroy(card.gameObject);
        }

        /// <summary>Sahne geçişi için ekranı karart/aç.</summary>
        public IEnumerator FadeTo(float alpha, float dur, Color? color = null)
        {
            var c = color ?? Color.black;
            var start = fade.color; float t = 0;
            if (start.a < 0.01f) start = new Color(c.r, c.g, c.b, 0f);   // görünmezken renk geçişi gerekmez
            var end = new Color(c.r, c.g, c.b, alpha);
            fade.raycastTarget = alpha > 0.5f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                fade.color = Color.Lerp(start, end, t / dur);   // renk de yumuşak geçer (beyaz → siyah)
                yield return null;
            }
            fade.color = new Color(c.r, c.g, c.b, alpha);
        }

        /// <summary>Ortada büyük, yavaşça beliren yazı (ör. "300 yıl önce...").</summary>
        public IEnumerator BigText(string text, float hold = 2f)
        {
            var rt = UISkin.Rect("buyukYazi", overlayLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1700, 200));
            // Arkada yumuşak koyu şerit: açık zeminde (taş meydan, beyaz parlama) yazı okunaklı kalsın
            var band = UISkin.Img(UISkin.Rect("serit", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 170)), UISkin.Square, new Color(0, 0, 0, 0));
            band.raycastTarget = false;
            var t = UISkin.Label(rt, text, 72, UISkin.Parchment, TextAnchor.MiddleCenter, true);
            float time = 0, total = hold + 1.6f;
            while (time < total)
            {
                time += Time.unscaledDeltaTime;
                float a = time < 0.8f ? time / 0.8f : time > total - 0.8f ? (total - time) / 0.8f : 1;
                t.color = new Color(t.color.r, t.color.g, t.color.b, a);
                band.color = new Color(0, 0, 0, 0.42f * a);
                yield return null;
            }
            Destroy(rt.gameObject);
        }

        public void ShowResults(string title, float seconds, int chests, bool last, Action onContinue)
        {
            var panel = Modal(last ? "Victory!" : "Chapter Complete", 900, 520);
            GameManager.Paused = false; Time.timeScale = GameManager.Speed;
            var d = SaveSystem.Data;
            UISkin.Label(UISkin.Rect("m", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(820, 260)),
                $"{Loc.T(title)}\n\n{Loc.T("Time")}: {Mathf.FloorToInt(seconds / 60)} {Loc.T("min")} {Mathf.FloorToInt(seconds % 60)} {Loc.T("s")}\n{Loc.T("Chests opened")}: {chests}\n{Loc.T("Level")}: {d.level}   ·   {Loc.T("Gold")}: {d.gold}", 30, UISkin.Parchment);
            UISkin.Button(panel, last ? "The End" : "Continue", new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(320, 84), () => { CloseModal(panel); onContinue?.Invoke(); });
        }

        public void ShowGameOver()
        {
            AudioFX.PlayMusic("gameover");
            var panel = Modal("Defeated...", 820, 440);
            UISkin.Label(UISkin.Rect("m", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(740, 160)),
                "A knight may fall, but never his oath.\nTry again!", 30, UISkin.Parchment);
            UISkin.Button(panel, "Try Again", new Vector2(0.5f, 0), new Vector2(-170, 70), new Vector2(300, 84), () => { CloseModal(panel); GameManager.I.RetryChapter(); });
            UISkin.Button(panel, "Main Menu", new Vector2(0.5f, 0), new Vector2(170, 70), new Vector2(300, 84), () => { CloseModal(panel); GameManager.I.ShowTitle(); });
        }

        public IEnumerator Credits()
        {
            yield return FadeTo(1f, 1.2f);
            AudioFX.PlayMusic("ending");
            hud.gameObject.SetActive(false);
            yield return BigText("Purrcival: The Moonstone Oath", 2.5f);
            yield return BigText("The Moonstone shines again.\nPawhaven is safe... for now.", 3f);
            yield return BigText("Animations: Universal Animation Library by Quaternius (CC0)", 2f);
            yield return BigText("Music: glitchart, RandomMind, Juhani Junkala · Sounds: artisticdude (CC0, OpenGameArt), Leohpaz · Effects: Hovl Studio", 2f);
            yield return BigText("To be continued...", 2f);
            yield return FadeTo(0f, 1f);
        }
    }

    /// <summary>Yetenek düğmesi: ikon, bekleme süresi (dairesel), kilit, tuş harfi.</summary>
    public class AbilityButton
    {
        readonly int index;
        readonly Hero hero;
        readonly Image cdFill, lockImg, icon;
        readonly Text cdText; Text lockText; RectTransform learnBtn; Image[] pips;
        readonly GameObject go;

        public int Index => index;
        public RectTransform Rt => go != null ? (RectTransform)go.transform : null;
        public RectTransform LearnRt => learnBtn;

        public AbilityButton(RectTransform parent, int index, string id, Color c, Vector2 pos, float size, string key, Hero hero)
        {
            this.index = index; this.hero = hero;
            var rt = UISkin.Rect("yetenek_" + id, parent, new Vector2(1, 0), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            go = rt.gameObject;
            icon = rt.gameObject.AddComponent<Image>();
            icon.sprite = UISkin.AbilityIcon(id, c);
            if (index >= 0)
            {
                // WC3: yetenek puanı varken sol üstte altın "+" (öğren / güçlendir), altta derece noktaları
                // Dokunmatik: geniş, görünmez dokunma alanı (parmak için ~%85 düğme boyu) yeteneğin ÜSTÜNDE; içinde parlayan "+"
                learnBtn = UISkin.Rect("ogren", rt, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, size * 0.12f), new Vector2(size * 0.85f, size * 0.85f));
                var hit = learnBtn.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0); hit.raycastTarget = true;
                var plus = UISkin.Rect("arti", learnBtn, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, size * 0.12f), new Vector2(size * 0.5f, size * 0.5f));
                UISkin.Img(UISkin.Stretch("hale", plus, -12), UISkin.Soft ?? UISkin.Round, new Color(1f, 0.85f, 0.3f, 0.6f)).raycastTarget = false;
                UISkin.Img(plus, UISkin.Round, KS.Hex("ffd24a")).raycastTarget = false;
                UISkin.Img(UISkin.Stretch("halka", plus, -2), UISkin.Ring, KS.Hex("7a4a00")).raycastTarget = false;
                var pl = UISkin.Label(plus, "+", (int)(size * 0.42f), KS.Hex("3a2000"), TextAnchor.MiddleCenter, true); pl.raycastTarget = false;
                var lb = learnBtn.gameObject.AddComponent<Button>(); lb.targetGraphic = hit; lb.transition = Selectable.Transition.None;
                lb.onClick.AddListener(() => hero.LearnSkill(index));
                plus.gameObject.AddComponent<UIPulse>();
                pips = new Image[3];
                for (int p = 0; p < 3; p++)
                {
                    var pr = UISkin.Rect("derece" + p, rt, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2((p - 1) * size * 0.2f, 6), new Vector2(size * 0.13f, size * 0.13f));
                    pips[p] = UISkin.Img(pr, UISkin.Round, Color.white); pips[p].raycastTarget = false;
                }
            }
            var btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            // Öğrenilmemiş ama öğrenilebilir yeteneğe dokunmak onu öğretir (dokunmatikte "+" aramaya gerek kalmaz)
            btn.onClick.AddListener(() =>
            {
                if (index < 0) { hero.AttackNearest(); return; }
                var ab = hero.abilities[index];
                if (!ab.Unlocked && ab.CanLearn) hero.LearnSkill(index);
                else hero.Cast(index);
            });
            rt.gameObject.AddComponent<ButtonPop>();
            cdFill = UISkin.Img(rt, UISkin.Round, new Color(0, 0, 0, 0.65f), "cd");
            cdFill.type = Image.Type.Filled; cdFill.fillMethod = Image.FillMethod.Radial360; cdFill.fillOrigin = 2; cdFill.fillClockwise = false;
            cdText = UISkin.Label(rt, "", (int)(size * 0.3f), Color.white, TextAnchor.MiddleCenter, true);
            lockImg = UISkin.Img(rt, UISkin.Round, new Color(0.05f, 0.05f, 0.08f, 0.82f), "kilit");
            lockText = UISkin.Label(lockImg.transform, "Locked", (int)(size * 0.16f), new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, true);
            if (index >= 0 && !Input.touchSupported)
            {
                var keyBadge = UISkin.Rect("tus", rt, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-4, 4), new Vector2(size * 0.8f, 26));
                var kt = UISkin.Label(keyBadge, key == "Shift" ? "Sh" : key, 18, Color.white, TextAnchor.LowerRight, true);
                kt.gameObject.AddComponent<Outline>().effectColor = Color.black;
            }
        }

        public void Refresh()
        {
            if (index < 0) { cdFill.fillAmount = 0; cdText.text = ""; lockImg.gameObject.SetActive(false); return; }
            var a = hero.abilities[index];
            bool unlocked = a.Unlocked;
            if (a.id == "combo") go.SetActive(unlocked);
            lockImg.gameObject.SetActive(!unlocked);
            if (!unlocked && lockText != null)
                lockText.text = !a.RelicOk ? Loc.T("Locked") : (a.CanLearn ? Loc.T("Learn") : SaveSystem.Data.level >= a.NextRankLevel ? "" : Loc.T("Lv") + " " + a.NextRankLevel);   // seviye yetiyor ama puan yoksa "Sv 1" yazmak kafa karıştırıyordu
            if (learnBtn != null) { learnBtn.gameObject.SetActive(a.CanLearn); if (a.CanLearn) learnBtn.SetAsLastSibling(); }
            if (pips != null)
                for (int p = 0; p < 3; p++)
                {
                    pips[p].gameObject.SetActive(p < a.MaxRank);
                    pips[p].color = p < a.Rank ? KS.Hex("ffd24a") : new Color(0, 0, 0, 0.6f);
                }
            cdFill.fillAmount = a.cd > 0 ? a.cd / a.cooldown : 0;
            cdText.text = (a.cd > 0 ? Mathf.CeilToInt(a.cd).ToString() : "");
            icon.color = unlocked && hero.mana < a.manaCost ? new Color(0.45f, 0.55f, 1f) : Color.white;
        }
    }

    /// <summary>Diyalogda konuşan değişince portre yandan kayarak ve belirerek gelir.</summary>
    public class PortraitSlide : MonoBehaviour
    {
        public float from;
        float t; Vector2 home; bool init;
        void Update()
        {
            var rt = (RectTransform)transform;
            if (!init) { home = rt.anchoredPosition; init = true; }
            t += Time.unscaledDeltaTime / 0.25f;
            float k = KS.EaseOutBack(Mathf.Clamp01(t));
            rt.anchoredPosition = home + new Vector2(from * (1 - k), 0);
            rt.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, k);
            if (t >= 1f) { rt.anchoredPosition = home; rt.localScale = Vector3.one; Destroy(this); }
        }
    }

    /// <summary>Yavaş dönen UI (efsanevi ışın halesi).</summary>
    public class SpinUI : MonoBehaviour { void Update() => transform.Rotate(0, 0, 25f * Time.unscaledDeltaTime); }

    /// <summary>Görev değişince takipçi kısa bir altın parlama ile belirir.</summary>
    public class QuestFlash : MonoBehaviour
    {
        float t; Image glow;
        void Start() { glow = UISkin.Img(UISkin.Stretch("parlama", (RectTransform)transform, -10), UISkin.Radial, new Color(1f, 0.8f, 0.3f, 0f)); glow.raycastTarget = false; }
        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (glow) glow.color = new Color(1f, 0.8f, 0.3f, 0.6f * Mathf.Sin(Mathf.Clamp01(t / 1.2f) * Mathf.PI));
            if (t > 1.2f) { if (glow) Destroy(glow.gameObject); Destroy(this); }
        }
    }

    /// <summary>Panellerin hafifçe büyüyerek açılması.</summary>
    public class PopIn : MonoBehaviour
    {
        float t;
        void Update()
        {
            t += Time.unscaledDeltaTime;
            float k = KS.EaseOutBack(Mathf.Clamp01(t / 0.25f));
            transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, k);
            if (t > 0.3f) { transform.localScale = Vector3.one; Destroy(this); }
        }
    }

    /// <summary>
    /// Ana menü canlandırması: logo iner (slam modunda büyükten çarparak), altın parıltı soldan sağa geçer,
    /// alt başlık yükselir, düğmeler sırayla soldan kayar. Sonra logo hafifçe süzülür, ara ara parlar.
    /// </summary>
    public class TitleAnim : MonoBehaviour
    {
        public bool slam;
        public RectTransform logo, sub;
        public Text logoText, shine, subText;
        public Image logoImg;
        public Outline logoOutline;
        public readonly List<RectTransform> items = new List<RectTransform>();
        readonly List<(RectTransform rt, CanvasGroup cg, Vector2 home)> rows = new List<(RectTransform, CanvasGroup, Vector2)>();
        Vector2 logoHome, subHome;
        float t;

        void Start()
        {
            logoHome = logo.anchoredPosition; subHome = sub.anchoredPosition;
            foreach (var it in items)
            {
                if (!it.gameObject.TryGetComponent<CanvasGroup>(out var cg)) cg = it.gameObject.AddComponent<CanvasGroup>();   // Unity nesnelerinde ?? çalışmaz
                rows.Add((it, cg, it.anchoredPosition));
            }
            Apply();
        }

        void Update() { t += Time.unscaledDeltaTime; Apply(); }

        void Apply()
        {
            // Logo: slam → 2.6x'ten çarparak iner; normal → yumuşak büyüyerek belirir
            float logoDur = slam ? 0.45f : 0.9f;
            float lk = Mathf.Clamp01(t / logoDur);
            float scale = slam ? Mathf.Lerp(2.6f, 1f, lk * lk) : Mathf.Lerp(0.82f, 1f, KS.EaseOutBack(lk));
            if (slam && lk >= 1f) scale = 1f + Mathf.Sin(Mathf.Clamp01((t - logoDur) / 0.35f) * Mathf.PI) * 0.045f;   // çarpma sonrası esneme
            float bob = Mathf.Sin(t * 1.1f) * 6f * Mathf.Clamp01(t - 1.5f);
            logo.localScale = Vector3.one * scale;
            logo.anchoredPosition = logoHome + new Vector2(0, bob);
            SetA(logoText, slam ? Mathf.Clamp01(lk * 3f) : lk);
            if (logoImg) logoImg.color = new Color(1, 1, 1, slam ? Mathf.Clamp01(lk * 3f) : lk);
            // Kenar ışıması nabız gibi atar
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.2f);
            logoOutline.effectColor = Color.Lerp(new Color(0.2f, 0.1f, 0, 0.9f), new Color(0.55f, 0.32f, 0.05f, 0.95f), pulse * Mathf.Clamp01(t - 1f));

            // Parıltı: ilk inişte ve sonra her 6 saniyede bir kısa beyaz geçiş
            float cycle = (t - (slam ? 0.45f : 0.8f)) % 6f;
            float sa = cycle >= 0 && cycle < 0.5f ? Mathf.Sin(cycle / 0.5f * Mathf.PI) * 0.55f : 0f;
            SetA(shine, sa);
            shine.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-30f, 30f, cycle / 0.5f), 0);

            // Alt başlık
            float sk = KS.EaseInOut(Mathf.Clamp01((t - 0.55f) / 0.7f));
            sub.anchoredPosition = subHome + new Vector2(0, -30f * (1 - sk));
            SetA(subText, sk);

            // Düğmeler: sırayla soldan kayarak
            for (int i = 0; i < rows.Count; i++)
            {
                float k = KS.EaseOutBack(Mathf.Clamp01((t - 0.9f - i * 0.14f) / 0.5f));
                var r = rows[i];
                r.rt.anchoredPosition = r.home + new Vector2(-420f * (1 - k), 0);
                r.cg.alpha = Mathf.Clamp01(k * 1.4f);
                r.cg.interactable = r.cg.blocksRaycasts = k > 0.6f;
            }
        }

        static void SetA(Text x, float a) { if (x) x.color = new Color(x.color.r, x.color.g, x.color.b, a); }
    }

    /// <summary>Çentikli telefon ekranları için güvenli alan.</summary>
    public class SafeArea : MonoBehaviour
    {
        Rect last;
        void Update()
        {
            var sa = Screen.safeArea;
            if (sa == last || Screen.width == 0) return;
            last = sa;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
