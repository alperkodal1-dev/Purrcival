using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Arena arayüzü (hikâye arayüzünden ayrı tuval): lobi (unvan, puan, Ay Sikkesi, şampiyon seçimi), efsanevi silah dükkânı,
    /// sıra/eşleşme, yükleme ekranı, savaş HUD'u (geri sayım, birim çerçeveleri, yetenek çubuğu, can barları), sonuç.
    /// </summary>
    public class ArenaUI : MonoBehaviour
    {
        ArenaMatch m;
        RectTransform screen, hud, overlay, bars;
        static readonly Color MoonCoin = KS.Hex("bcd4ff");
        static readonly Color Dim = new Color(1f, 1f, 1f, 0.6f);

        public static ArenaUI Create(Transform parent, ArenaMatch m)
        {
            var go = new GameObject("ArenaUI");
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 9;   // hikâye arayüzünün kararma perdesi (10) üstte kalsın
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(2240, 1260);   // arayüz derli toplu (kocaman öğeler olmasın)
            s.matchWidthOrHeight = 0.6f;
            go.AddComponent<GraphicRaycaster>();
            var ui = go.AddComponent<ArenaUI>();
            ui.m = m;
            Inst = ui;
            var root = UISkin.Stretch("SafeArea", go.transform);
            root.gameObject.AddComponent<SafeArea>();
            ui.bars = UISkin.Stretch("Barlar", root);
            ui.hud = UISkin.Stretch("HUD", root);
            ui.screen = UISkin.Stretch("Ekran", root);
            ui.overlay = UISkin.Stretch("Ust", root);
            ui.hud.gameObject.SetActive(false);
            return ui;
        }

        public static ArenaUI Inst;
        ArenaErrorFrame errFrame;
        /// <summary>Kullanıcı (Arena, "kedinin skillerine tıklanmıyor"): yetenek reddedilince WoW gibi ekranın üst ortasında kırmızı hata yazısı
        /// ("Out of range", "Not enough energy"...). Eskiden yalnız karakterin başında küçük soluk yazı çıkıyordu, fark edilmiyordu.</summary>
        public static void Error(string msg)
        {
            var ui = Inst; if (ui == null || ui.hud == null || !ui.hud.gameObject.activeInHierarchy) return;
            if (ui.errFrame == null)
            {
                var r = R(ui.hud, "hataYazisi", new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(1100, 150));
                ui.errFrame = r.gameObject.AddComponent<ArenaErrorFrame>();
            }
            ui.errFrame.Add(msg);
        }

        // ------------------------------------------------------------------ Yardımcılar
        static RectTransform R(Transform p, string n, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
            => UISkin.Rect(n, p, anchor, pivot ?? new Vector2(0.5f, 0.5f), pos, size);
        static Text T(Transform p, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool title = false)
        {
            var t = UISkin.Label(p, s, size, c, a, title);
            t.resizeTextForBestFit = true;
            return t;
        }
        static Text TR(Transform p, string n, Vector2 anchor, Vector2 pos, Vector2 size, string s, int fs, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool title = false)
            => T(R(p, n, anchor, pos, size), s, fs, c, a, title);
        static Image Panel(Transform p, bool light = false) => UISkin.Img(p, light ? UISkin.PanelLight : UISkin.Panel, Color.white);
        // ChatGPT UI seti (kullanıcı 3.12: yükleme/sonuç ekranları ana ekran gibi, sade WoW kalitesi): Resources/UI/Wow/kit_*.png
        static Sprite Kit(string n, Vector4 b) => UISkin.WowPart("kit_" + n, b);
        static Sprite KitPanel => Kit("panel", new Vector4(72, 72, 72, 72));
        static Sprite KitRow(bool mine) => Kit(mine ? "row_gold" : "row_purple", new Vector4(64, 0, 64, 0));
        static Sprite KitBarFrame => Kit("bar_frame", new Vector4(64, 0, 64, 0));
        static Sprite KitBarFill => Kit("bar_fill", Vector4.zero);
        static Sprite KitNameplate => Kit("nameplate", Vector4.zero);
        static Sprite KitVs => Kit("vs", Vector4.zero);
        static Sprite KitDivider => Kit("divider", Vector4.zero);
        static Image KitImg(Transform p, Sprite sp, float ppuMul = 1f, string n = "kit")
        {
            var i = UISkin.Img(p, sp, Color.white, n);
            if (sp != null && sp.border != Vector4.zero) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = ppuMul; }
            i.raycastTarget = false;
            return i;
        }
        static Sprite TitleArt(string n) { var t = Resources.Load<Texture2D>("UI/Wow/title_" + n); return t != null ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f) : null; }
        static Image Fill(Transform p, Color c)
        {
            var bg = UISkin.Img(p, UISkin.Bar, new Color(0, 0, 0, 0.65f), "bg");
            var f = UISkin.Img(p, UISkin.Square, c, "fill");
            f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; f.fillAmount = 1f;
            ((RectTransform)f.transform).offsetMin = new Vector2(3, 3); ((RectTransform)f.transform).offsetMax = new Vector2(-3, -3);
            return f;
        }
        static Button Btn(Transform p, string label, Vector2 anchor, Vector2 pos, Vector2 size, System.Action a, int fs = 32) => UISkin.Button(p, label, anchor, pos, size, a, fs);
        /// <summary>Düğme yazısı sığmazsa küçülsün (taşıp komşu düğmeye binmesin).</summary>
        static void FitLabel(Button b)
        {
            if (b == null) return;
            foreach (var t in b.GetComponentsInChildren<Text>(true))
            {
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 11; t.resizeTextMaxSize = t.fontSize;
                t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
                var r = t.rectTransform; r.offsetMin = new Vector2(Mathf.Max(r.offsetMin.x, 10f), r.offsetMin.y); r.offsetMax = new Vector2(Mathf.Min(r.offsetMax.x, -10f), r.offsetMax.y);
            }
        }
        // Arena172: ChatGPT ile çizilmiş lobi yazıları (Resources/UI/Lobby/txt_*). Yazı alanına oranı korunarak oturur;
        // görsel yoksa düz yazı (font) kalır. pad: yazı alanından taşma (+) / içeri çekme (−), piksel
        static bool ArtText(Text t, string key, Vector2 pad = default) => UISkin.ArtText(t, key, pad);
        static void ArtLabel(Button b, string key, Vector2 pad) => UISkin.ArtLabel(b, key, pad);
        static string ChampName(Champion c) => ChampInfo.Name(c) + " · " + ChampInfo.Class(c);
        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        RectTransform lobbyRoot, joinBtn;

        void Clear()
        {
            lobbyRoot = null; joinBtn = null; queueFrame = null; foundPopup = null;
            foreach (Transform c in screen) Destroy(c.gameObject);
            hud.gameObject.SetActive(false);
            foreach (Transform c in bars) Destroy(c.gameObject);
            barPool.Clear();
        }

        RawImage Backdrop(Transform p, ArenaMapDef map, float darken, bool lobby = false)
        {
            var bg = UISkin.Img(p, UISkin.Square, KS.Hex("070912"), "zemin");
            bg.raycastTarget = true;
            // Arena170: yükleme görsellerinde artık dövüşen karakterler var; lobide 3D modelin arkasında kalabalık duruyordu →
            // lobi karaktersiz arena görselini (Arena/Lobby_{id}) kullanır
            var art = map == null ? null : (lobby ? Resources.Load<Texture2D>("Arena/Lobby_" + map.id) : null) ?? ArenaMaps.LoadingArt(map);
            if (art == null)
            {
                // Görsel yoksa: harita renginde yumuşak ışıma
                var glow = UISkin.Img(R(p, "isima", Mid, new Vector2(0, 80), new Vector2(2600, 1500)), UISkin.Soft, map != null ? new Color(map.accent.r, map.accent.g, map.accent.b, 0.35f) : new Color(0.45f, 0.6f, 1f, 0.25f));
                glow.raycastTarget = false;
                return null;
            }
            var rt = UISkin.Stretch("gorsel", p);
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = art; raw.raycastTarget = false;
            var fit = rt.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;   // görseller 16:9; Unity içe aktarırken 2'nin kuvvetine esnetse de oran bozulmasın
            UISkin.Img(p, UISkin.Square, new Color(0, 0, 0, darken), "karart").raycastTarget = false;
            return raw;
        }

        // ================================================================== Lobi (WoW karakter seçimi + PvP penceresi)
        static string Role(Champion c) => c switch
        {
            Champion.Rogue => "Melee  ·  Stealth  ·  Burst",
            Champion.Warrior => "Melee  ·  Charge  ·  Bruiser",
            Champion.Hunter => "Ranged  ·  Kiting  ·  Traps",
            _ => "Caster  ·  Fear  ·  Drain",
        };
        static string Lore(Champion c) => c switch
        {
            Champion.Rogue => "Strikes from the shadows, stuns, vanishes — and strikes again.",
            Champion.Warrior => "Charges in, shrugs off control and grinds foes down with steel.",
            Champion.Hunter => "Keeps the fight at range with shots, nets and freezing traps.",
            _ => "Bends shadow and plague: fear, drain and burst from afar.",
        };

        /// <summary>
        /// Kullanıcı (5.12): "karakter seçme ekranı daha profesyonel, 3D döndürülebilir modeller, arena queue sekmesi".
        /// Solda canlı portreli sınıf listesi, ortada büyük 3D model (sürükle-döndür), sağda WoW PvP penceresi (rank, puan, sıra).
        /// </summary>
        public void ShowLobby()
        {
            Clear();
            var d = ArenaSave.Data;
            var sel = ChampInfo.FromKey(d.champion);
            Color cc = ChampInfo.ClassColor(sel);
            var s = UISkin.Stretch("Lobi", screen);
            lobbyRoot = s;
            ArenaMatch.Skirmish = false;   // yalnız Arena 1v1 (puanlı)
            Backdrop(s, ArenaMaps.All[Mathf.Abs(d.lastMap) % ArenaMaps.All.Length], 0.5f, true);
            // Sinematik kararma: üst/alt yumuşak koyu şeritler, kenar gölgesi
            UISkin.Img(R(s, "ustSerit", new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(3400, 520)), UISkin.Soft, new Color(0, 0, 0, 0.75f)).raycastTarget = false;
            UISkin.Img(R(s, "altSerit", new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(3400, 560)), UISkin.Soft, new Color(0, 0, 0, 0.8f)).raycastTarget = false;
            UISkin.Img(R(s, "solGolge", new Vector2(0, 0.5f), new Vector2(150, 0), new Vector2(1100, 1800)), UISkin.Soft, new Color(0, 0, 0, 0.7f)).raycastTarget = false;
            UISkin.Img(R(s, "sagGolge", new Vector2(1, 0.5f), new Vector2(-150, 0), new Vector2(1100, 1800)), UISkin.Soft, new Color(0, 0, 0, 0.7f)).raycastTarget = false;

            // Başlık
            var title = TR(s, "baslik", new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(1400, 110), "MOONFALL ARENA", 86, UISkin.Gold, TextAnchor.MiddleCenter, true);
            Fancy(title, true);
            ArtText(title, "moonfall_arena", new Vector2(0, 6));
            DividerLine(s, new Vector2(0.5f, 1), new Vector2(0, -140), 640f);
            // Arena176 (kullanıcı: "çok fazla gereksiz yazıya gerek yok"): sezon/mod satırı, döndür ipucu, açıklama, rol, yetenek listesi ve tuş ipuçları kaldırıldı

            // ---- Sol: şampiyon listesi (canlı portreler)
            ArtText(TR(s, "secBaslik", new Vector2(0, 1), new Vector2(300, -300), new Vector2(460, 44), "CHOOSE YOUR CHAMPION", 26, UISkin.Gold, TextAnchor.MiddleCenter, true), "choose_champion", new Vector2(0, 2));
            for (int ci = 0; ci < ChampInfo.All.Length; ci++) ChampRow(s, ChampInfo.All[ci], new Vector2(300, -400 - ci * 168), ci);

            // ---- Orta: büyük 3D model
            var w = ArenaShop.Equipped(ChampInfo.Key(sel));
            var stage = R(s, "sahne", Mid, new Vector2(-20, 40), new Vector2(820, 1000));
            UISkin.Img(R(stage, "zeminIsik", new Vector2(0.5f, 0), new Vector2(0, 140), new Vector2(760, 220)), UISkin.Soft, new Color(cc.r, cc.g, cc.b, 0.55f)).raycastTarget = false;
            UISkin.Img(R(stage, "arkaIsik", Mid, new Vector2(0, 60), new Vector2(900, 1000)), UISkin.Soft, new Color(cc.r, cc.g, cc.b, 0.18f)).raycastTarget = false;
            var prev = ArenaModelPreview.Create(sel, w, 1f, 820, 1000);
            // Kullanıcı (Arena178): lobide Aldric kılıcı öne doğru kaldırmış duruyordu → "burada da stand konumunda olsun":
            // giriş ekranındaki gibi ayakta, kılıç önünde yere saplı, kollar iki yanda, nefes alır
            if (sel == Champion.Warrior && prev.holder != null)
            {
                var tk = prev.holder.gameObject.AddComponent<TitleKnight>();
                tk.oath = true; tk.startStanding = true; tk.eyes = false; tk.height = ArenaModelPreview.Height(sel);
            }
            var raw = UISkin.Stretch("rt", stage).gameObject.AddComponent<RawImage>();
            raw.texture = prev.rt; raw.raycastTarget = true;
            var po = stage.gameObject.AddComponent<PreviewOwner>(); po.preview = prev; po.area = stage;
            // Arena170: yazı sınıf satırının üstüne biniyordu → ismin hemen üstüne
            // İsim plakası (modelin altında)
            var nm = TR(s, "ad", new Vector2(0.5f, 0), new Vector2(-20, 300), new Vector2(900, 80), ChampInfo.Name(sel), 64, UISkin.Gold, TextAnchor.MiddleCenter, true);
            Fancy(nm, true);
            UISkin.ArtAuto(nm, new Vector2(0, -10));   // Arena176: kahraman adı altın yazı görseli
            UISkin.ArtAuto(TR(s, "sinif", new Vector2(0.5f, 0), new Vector2(-20, 232), new Vector2(900, 40), ChampInfo.Class(sel), 30, cc, TextAnchor.MiddleCenter, true), new Vector2(0, -4));
            // Yetenek şeridi + sınıf buff'ı
            // Arena176 (kullanıcı: "legendary sekmesini Moonshade Venom yazısının yerine koy, turuncu olsun parlasın"):
            // modelin altında turuncu yazılı, arkasında nabız gibi parlayan turuncu ışıkla Legendary düğmesi (efsanevi vitrin)
            var lgGlow = UISkin.Img(R(s, "efsIsik", new Vector2(0.5f, 0), new Vector2(-20, 150), new Vector2(640, 250)), UISkin.Soft, new Color(1f, 0.48f, 0.05f, 0.8f)); lgGlow.raycastTarget = false;
            lgGlow.gameObject.AddComponent<PulseAlpha>().Set(lgGlow, 0.45f, 1f, 2.4f);
            var lgBtn = Btn(s, "Legendary", new Vector2(0.5f, 0), new Vector2(-20, 150), new Vector2(380, 86), ShowShop, 30);
            FitLabel(lgBtn);
            foreach (var lt in lgBtn.GetComponentsInChildren<Text>(true)) lt.color = WowKit.Legendary;
            ArtLabel(lgBtn, "legendary", new Vector2(-10, -20));
            foreach (var im in lgBtn.GetComponentsInChildren<Image>(true)) if (im.name == "yaziGorsel") im.color = new Color(1f, 0.62f, 0.26f);
            lgBtn.gameObject.AddComponent<GlowPulse>();
            // Arena176 (kullanıcı: "legendary simgesini koy"): düğmenin solunda seçili şampiyonun efsanevi silah simgesi, parlayan halkayla
            {
                var lw = ArenaMarket.Legendary(sel);
                var ls = lw != null ? WeaponIcon(ChampInfo.Key(sel), lw) : null;
                if (ls != null)
                {
                    var li = R(lgBtn.transform, "efsSimge", new Vector2(0, 0.5f), new Vector2(-14, 2), new Vector2(104, 104));
                    var lgl = UISkin.Img(UISkin.Stretch("isik", li, -22), UISkin.Soft, new Color(1f, 0.5f, 0.05f, 0.9f)); lgl.raycastTarget = false;
                    lgl.gameObject.AddComponent<PulseAlpha>().Set(lgl, 0.5f, 1f, 2.4f);
                    var lim = UISkin.Img(UISkin.Stretch("ikon", li, 6), ls, Color.white); lim.raycastTarget = false;
                    UISkin.Img(UISkin.Stretch("halka", li, -3), UISkin.Ring, WowKit.Legendary).raycastTarget = false;
                }
            }

            // ---- Sağ: WoW PvP penceresi
            var pv = R(s, "pvp", new Vector2(1, 0.5f), new Vector2(-340, 10), new Vector2(560, 900));
            WowFrame(pv, true);
            ArtText(TR(pv, "pb", new Vector2(0.5f, 1), new Vector2(0, -52), new Vector2(500, 50), "Player vs. Player", 34, UISkin.Gold, TextAnchor.MiddleCenter, true), "pvp", new Vector2(-40, 0));
            // Sekmeler
            // 3.12: Skirmish (WoW: puansız arena) çalışır; 2v2 henüz yok
            void Tab(float x, string label, bool on, bool usable, System.Action click)
            {
                var tb = R(pv, "sekme" + label, new Vector2(0.5f, 1), new Vector2(x, -112), new Vector2(160, 46));
                var bg = UISkin.Img(tb, UISkin.Square, on ? new Color(0.22f, 0.16f, 0.06f, 0.95f) : new Color(0.06f, 0.05f, 0.08f, 0.9f));
                UISkin.Img(UISkin.Stretch("k", tb, -2), UISkin.GoldSlot, new Color(1, 1, 1, on ? 0.95f : usable ? 0.6f : 0.3f)).type = Image.Type.Sliced;
                var tl = T(tb, label, 20, on ? UISkin.Gold : new Color(1, 1, 1, usable ? 0.75f : 0.35f), TextAnchor.MiddleCenter, true);
                if (label == "Arena 1v1") ArtText(tl, "arena1v1", new Vector2(-14, -9));
                if (usable && !on && click != null) { var b = tb.gameObject.AddComponent<Button>(); b.targetGraphic = bg; b.onClick.AddListener(() => { AudioFX.Play("click", 0.5f); click(); }); }
            }
            // Kullanıcı (Arena170): "sadece arena 1v1 seçeneği olsun" → 2v2 ve Skirmish sekmeleri kalktı
            Tab(0, "Arena 1v1", true, true, null);
            // Rank amblemi
            var rank = ArenaRanks.Of(d.rating); var next = ArenaRanks.Next(d.rating);
            var em = R(pv, "amblem", new Vector2(0.5f, 1), new Vector2(0, -262), new Vector2(170, 170));
            UISkin.Img(R(em, "isik", Mid, Vector2.zero, new Vector2(300, 300)), UISkin.Soft, new Color(rank.color.r, rank.color.g, rank.color.b, 0.45f)).raycastTarget = false;
            if (!ArenaBuffRow.PlaceEmblem(em, ArenaRanks.IndexOf(d.rating), false))
            {
                UISkin.Img(em, UISkin.Round, new Color(0.05f, 0.04f, 0.07f, 1f));
                var trophy = ArenaBuffRow.Art("ui_trophy");
                UISkin.Img(UISkin.Stretch("ic", em, 14), trophy ?? UISkin.AbilityIcon("ulti", rank.color), Color.white);
                UISkin.Img(UISkin.Stretch("h1", em, -6), UISkin.Ring, UISkin.Gold);
                UISkin.Img(UISkin.Stretch("h2", em, 2), UISkin.Ring, rank.color);
            }
            em.gameObject.AddComponent<SlowSpinRing>();
            // Arena176 (kullanıcı: "rank kısmında o kadar yazıya gerek yok, sembolün altında bizim fontlarla rank + puan"):
            if (UISkin.ArtLine(pv, "rk", rank.name.ToLowerInvariant().Split(' '), new Vector2(0, -376), 40f, 460f, 14f) == null)
                TR(pv, "rk", new Vector2(0.5f, 1), new Vector2(0, -378), new Vector2(520, 50), rank.name, 38, rank.color, TextAnchor.MiddleCenter, true);
            if (UISkin.ArtNumber(pv, "pu", d.rating, new Vector2(0, -428), 46f, 300f) == null)
                TR(pv, "pu", new Vector2(0.5f, 1), new Vector2(0, -424), new Vector2(520, 40), d.rating.ToString(), 32, UISkin.Gold, TextAnchor.MiddleCenter, true);
            var pb = R(pv, "ilerleme", new Vector2(0.5f, 1), new Vector2(0, -478), new Vector2(400, 18));
            var pf = Fill(pb, next != null ? next.color : rank.color); pf.sprite = GoldGradient;
            pf.color = next != null ? next.color : rank.color;
            pf.fillAmount = next == null ? 1f : Mathf.InverseLerp(rank.min, next.min, d.rating);
            DividerLine(pv, new Vector2(0.5f, 1), new Vector2(0, -545), 400f);
            int games = d.wins + d.losses;
            TR(pv, "rekor", new Vector2(0.5f, 1), new Vector2(0, -585), new Vector2(520, 36),
                "Season  <color=#8fe07a>" + d.wins + " W</color>  ·  <color=#ff8a7a>" + d.losses + " L</color>" + (games > 0 ? "  ·  " + Mathf.RoundToInt(100f * d.wins / games) + "%" : ""), 24, UISkin.Parchment, TextAnchor.MiddleCenter, true);
            var coin = R(pv, "sikke", new Vector2(0.5f, 1), new Vector2(-120, -632), new Vector2(46, 46));
            { var mc = UISkin.MoonCoin; var mci = UISkin.Img(coin, mc ?? UISkin.Coin, mc != null ? Color.white : MoonCoin); mci.preserveAspect = true; }
            TR(pv, "sk", new Vector2(0.5f, 1), new Vector2(42, -632), new Vector2(260, 46), d.moonCoins + " Moon Coins", 28, MoonCoin, TextAnchor.MiddleLeft, true);
            joinBtn = (RectTransform)UISkin.WowButton(pv, "Join Battle", new Vector2(0.5f, 0), new Vector2(0, 178), new Vector2(440, 104), () => m.JoinQueue(), 42).transform;
            joinBtn.gameObject.AddComponent<GlowPulse>();
            ArtLabel(joinBtn.GetComponent<Button>(), "join_battle", new Vector2(-10, -18));
            // Arena170 (kullanıcı ekranı): "Ranked Market" düğmeye sığmıyor, düğmeler üst üste biniyordu → eşit, aralıklı 3 düğme + sığdır
            // Kullanıcı: "Ranked Market mantıksız" → efsanevi vitrine giden sade turuncu "Legendary" düğmesi
            var chBtn = Btn(pv, "Character", new Vector2(0.5f, 0), new Vector2(-112, 74), new Vector2(212, 68), () => ArenaCharacterSheet.Toggle(screen, sel), 20);
            FitLabel(chBtn); ArtLabel(chBtn, "character", new Vector2(8, -13));
            var bagBtn = Btn(pv, "Bags", new Vector2(0.5f, 0), new Vector2(112, 74), new Vector2(212, 68), ToggleBag, 20);
            FitLabel(bagBtn); ArtLabel(bagBtn, "bags", new Vector2(0, -15));

            ArtLabel(Btn(s, "◄  Main Menu", new Vector2(0, 0), new Vector2(170, 60), new Vector2(260, 64), () => GameManager.I.ShowTitle(), 22), "main_menu", new Vector2(-20, -10));
            StartCoroutine(FadeIn(s));
        }

        /// <summary>Sol listedeki şampiyon satırı: canlı portre, ad, sınıf, rol; seçili satır sınıf renginde parlar.</summary>
        void ChampRow(Transform s, Champion c, Vector2 pos, int idx)
        {
            var d = ArenaSave.Data;
            bool sel = ChampInfo.FromKey(d.champion) == c;
            Color cc = ChampInfo.ClassColor(c);
            var row = R(s, "satir" + c, new Vector2(0, 1), pos, new Vector2(470, 150));
            var bg = UISkin.Img(row, UISkin.Square, sel ? new Color(0.06f, 0.08f, 0.16f, 0.95f) : new Color(0.04f, 0.035f, 0.06f, 0.82f));   // Arena174: seçili satır lacivert (Rogue sarısı satırı soluk sarıya boyuyor, yazı okunmuyordu)
            // Arena176 (kullanıcı: "mavi arka temalı"): satır da pencerelerle aynı lacivert-altın panel; seçili olmayan hafif koyu
            if (UISkin.ApplyWowPanel(bg, 30f)) bg.color = sel ? Color.white : new Color(0.62f, 0.64f, 0.72f, 0.95f);
            else UISkin.Img(UISkin.Stretch("k", row, -2), UISkin.GoldSlot, new Color(1, 1, 1, sel ? 1f : 0.35f)).type = Image.Type.Sliced;
            if (sel)
            {
                // Arena176: parıltı satırın ÜSTÜNDE kalıp lacivert zemini zeytin-griye boyuyordu → satırın arkasına, altın
                var gl = UISkin.Img(R(row, "isik", Mid, Vector2.zero, new Vector2(560, 240)), UISkin.Soft, new Color(1f, 0.78f, 0.3f, 0.35f));
                gl.raycastTarget = false; gl.transform.SetParent(s, true); gl.transform.SetSiblingIndex(row.GetSiblingIndex());
                UISkin.Img(R(row, "serit", new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(8, 140)), UISkin.Square, cc);
            }
            var b = row.gameObject.AddComponent<Button>(); b.targetGraphic = bg;
            var cb = b.colors; cb.highlightedColor = new Color(1.25f, 1.2f, 1.1f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); b.colors = cb;
            b.onClick.AddListener(() => { if (m.phase != ArenaMatch.Phase.Lobby) return; d.champion = ChampInfo.Key(c); ArenaSave.Save(); AudioFX.Play("click", 0.5f, 0); ShowLobby(); });
            // Canlı portre
            var por = R(row, "portre", new Vector2(0, 0.5f), new Vector2(84, 0), new Vector2(118, 118));
            var mask = UISkin.Img(por, UISkin.Round, new Color(0.06f, 0.05f, 0.08f)); mask.gameObject.AddComponent<Mask>().showMaskGraphic = true; mask.raycastTarget = false;
            var pvw = ArenaModelPreview.CreatePortrait(c, ArenaShop.Equipped(ChampInfo.Key(c)), 20f + idx, 200);
            var pr = UISkin.Stretch("rt", mask.transform, 3).gameObject.AddComponent<RawImage>(); pr.texture = pvw.rt; pr.raycastTarget = false;
            if (!sel) pr.color = new Color(0.7f, 0.7f, 0.74f);
            row.gameObject.AddComponent<PreviewOwner>().preview = pvw;
            UISkin.Img(UISkin.Stretch("h", por, -5), UISkin.Ring, sel ? UISkin.Gold : new Color(0.55f, 0.45f, 0.25f));
            // Arena176 (kullanıcı: "kahraman adları bizim fontlarla"): ad + sınıf altın yazı görseli, seçili olmayanlar hafif sönük
            var adI = TR(row, "ad", new Vector2(0, 1), new Vector2(300, -52), new Vector2(300, 40), ChampInfo.Name(c), 28, sel ? UISkin.Gold : UISkin.Parchment, TextAnchor.MiddleLeft, true);
            var snI = TR(row, "sinif", new Vector2(0, 1), new Vector2(300, -96), new Vector2(300, 30), ChampInfo.Class(c), 22, cc, TextAnchor.MiddleLeft, true);
            UISkin.ArtAuto(adI, new Vector2(0, -3)); UISkin.ArtAuto(snI, new Vector2(0, -4));
            if (!sel) foreach (var gi in row.GetComponentsInChildren<Image>(true)) if (gi.name == "yaziGorsel") gi.color = new Color(0.78f, 0.76f, 0.74f);
        }

        IEnumerator FadeIn(Transform t)
        {
            var cg = t.gameObject.GetComponent<CanvasGroup>() ?? t.gameObject.AddComponent<CanvasGroup>();
            for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.35f) { if (cg == null) yield break; cg.alpha = k; yield return null; }
            if (cg != null) cg.alpha = 1f;
        }

        /// <summary>
        /// Şampiyon kartı (kullanıcı 4.12: "karakter seçme ekranında görselleriyle ve classlarıyla"): üstte canlı 3D model
        /// (silahı elinde, Idle), sınıf rozeti ve sınıf rengi, altında sınıf buff'ı, yetenekler ve kuşanılan silah.
        /// </summary>
        void ChampionCard(Transform s, Champion c, Vector2 pos)
        {
            var d = ArenaSave.Data;
            bool sel = ChampInfo.FromKey(d.champion) == c;
            Color classCol = ChampInfo.ClassColor(c);   // WoW sınıf renkleri
            var card = R(s, "kart" + c, Mid, pos, new Vector2(262, 690));
            var img = Panel(card, sel);
            var b = card.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            System.Action pick = () => { if (m.phase != ArenaMatch.Phase.Lobby) return; d.champion = ChampInfo.Key(c); ArenaSave.Save(); AudioFX.Play("click", 0.5f, 0); ShowLobby(); };
            b.onClick.AddListener(() => pick());
            if (sel)
            {
                var ol = UISkin.Img(R(card, "secili", Mid, Vector2.zero, new Vector2(300, 730)), UISkin.Soft, new Color(classCol.r, classCol.g, classCol.b, 0.45f));
                ol.transform.SetAsFirstSibling();
            }
            var w = ArenaShop.Equipped(ChampInfo.Key(c));
            // 3D model (sürükleyince döner; sürüklemeden tıklama seçer)
            var ma = R(card, "model", new Vector2(0.5f, 1), new Vector2(0, -186), new Vector2(236, 322));
            UISkin.Img(ma, UISkin.Square, new Color(0.02f, 0.02f, 0.04f, 0.8f)).raycastTarget = true;
            ma.gameObject.AddComponent<ClickNoDrag>().onClick = pick;
            UISkin.Img(UISkin.Stretch("isik", ma, 6), UISkin.Soft, new Color(classCol.r, classCol.g, classCol.b, sel ? 0.45f : 0.22f)).raycastTarget = false;
            var prev = ArenaModelPreview.Create(c, w, 1f + (int)c, 300, 410);
            var raw = UISkin.Stretch("rt", ma).gameObject.AddComponent<RawImage>();
            raw.texture = prev.rt; raw.raycastTarget = false;
            if (!sel) raw.color = new Color(0.62f, 0.62f, 0.66f, 1f);
            var po = card.gameObject.AddComponent<PreviewOwner>(); po.preview = prev; po.area = ma;
            TR(ma, "dondur", new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(220, 22), "Drag to rotate", 14, new Color(1, 1, 1, 0.4f));
            UISkin.Img(UISkin.Stretch("kenar", ma, -2), UISkin.GoldSlot, new Color(1, 1, 1, sel ? 0.9f : 0.45f)).type = Image.Type.Sliced;
            // Sınıf rozeti (sol üst köşe)
            var ic = R(card, "ikon", new Vector2(0, 1), new Vector2(42, -42), new Vector2(60, 60));
            UISkin.Img(ic, UISkin.AbilityIcon(ChampInfo.IconId(c), ChampInfo.IconColor(c)), Color.white);
            UISkin.Img(UISkin.Stretch("halka", ic, -3), UISkin.Ring, classCol);

            UISkin.ArtAuto(TR(card, "ad", new Vector2(0.5f, 1), new Vector2(0, -378), new Vector2(240, 40), ChampInfo.Name(c), 30, sel ? UISkin.Gold : UISkin.Parchment, TextAnchor.MiddleCenter, true), new Vector2(0, -6));
            TR(card, "rol", new Vector2(0.5f, 1), new Vector2(0, -414), new Vector2(240, 28),
                "<color=#" + ChampInfo.ClassHex(c) + ">" + ChampInfo.Class(c) + "</color>  ·  " + ChampInfo.Resource(c) + "  ·  " + ChampInfo.MaxHp(c).ToString("N0") + " HP", 18, Dim);
            TR(card, "buff", new Vector2(0.5f, 1), new Vector2(0, -448), new Vector2(240, 30), ArenaFighter.ClassBuffName(c), 21, classCol, TextAnchor.MiddleCenter, true);
            TR(card, "bd", new Vector2(0.5f, 1), new Vector2(0, -500), new Vector2(236, 66), ArenaFighter.ClassBuffDesc(c), 15, UISkin.Parchment);
            TR(card, "keys", new Vector2(0.5f, 1), new Vector2(0, -576), new Vector2(240, 70), ChampInfo.Keys(c), 14, Dim);
            var cwi = WeaponIcon(ChampInfo.Key(c), w);
            if (cwi != null) { var cw = R(card, "silahIkon", new Vector2(0.5f, 1), new Vector2(-96, -645), new Vector2(44, 44)); UISkin.Img(cw, cwi, Color.white).preserveAspect = true; }
            TR(card, "silah", new Vector2(0.5f, 1), new Vector2(14, -645), new Vector2(200, 28), w != null ? w.name : ChampInfo.DefaultWeapon(c), 17, w != null ? w.color : Dim, TextAnchor.MiddleLeft);
        }

        // ================================================================== Efsanevi Cephanelik
        /// <summary>Ranked Market (kullanıcı 3.12): WoW tüccar penceresi, sınıf sekmeleri, Dressing Room, satın alma onayı.</summary>
        public void ShowShop() => ArenaMarket.Open(screen, this);

        // ================================================================== Sıra / eşleşme
        /// <summary>Silah ikonu (Resources/Arena/Icons, oyundaki modelden Blender'da render: Tools/blender/arena_icons.py).</summary>
        static readonly Dictionary<string, Sprite> weaponIcons = new Dictionary<string, Sprite>();
        public static Sprite WeaponIcon(string champion, ArenaWeapon w)
        {
            string id = w != null ? w.id : champion + "_default";   // rogue/warrior/hunter/warlock_default
            if (weaponIcons.TryGetValue(id, out var s) && s != null) return s;
            var t = Resources.Load<Texture2D>("Arena/Icons/" + id);
            if (t == null) return null;
            return weaponIcons[id] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));
        }

        // ---- Paket görselleri (GUI Fantasy Kit, kullanıcının bilgisayarında; yoksa koddan çizim)
        static readonly Dictionary<Texture2D, Sprite> packSprites = new Dictionary<Texture2D, Sprite>();
        static Sprite PackSprite(Texture2D t, Vector4 border)
        {
            if (t == null) return null;
            if (!packSprites.TryGetValue(t, out var s) || s == null)
                packSprites[t] = s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            return s;
        }
        static Sprite BarFrame => PackSprite(PackLinks.I != null ? PackLinks.I.uiBarFrame : null, new Vector4(70, 30, 70, 30));
        static Sprite VineFrame => PackSprite(PackLinks.I != null ? PackLinks.I.uiVineFrame : null, new Vector4(110, 110, 110, 150));
        static Sprite Divider => PackSprite(PackLinks.I != null ? PackLinks.I.uiDivider : null, Vector4.zero);
        static Sprite goldGrad;
        /// <summary>Yükleme çubuğu dolgusu: üstte parlak, altta koyu altın (WoW yükleme çubuğu).</summary>
        static Sprite GoldGradient
        {
            get
            {
                if (goldGrad != null) return goldGrad;
                var t = new Texture2D(4, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 32; y++)
                {
                    float k = y / 31f;
                    var c = Color.Lerp(KS.Hex("8a5a12"), KS.Hex("ffe08a"), Mathf.SmoothStep(0, 1, k));
                    if (y > 26) c = Color.Lerp(c, Color.white, 0.35f);   // üst parlama çizgisi
                    for (int x = 0; x < 4; x++) t.SetPixel(x, y, c);
                }
                t.Apply();
                return goldGrad = Sprite.Create(t, new Rect(0, 0, 4, 32), new Vector2(0.5f, 0.5f));
            }
        }

        /// <summary>WoW çerçevesi: koyu zemin + altın kenar (paket sarmaşıklı taş çerçevesi varsa o).</summary>
        static void WowFrame(RectTransform r, bool vine)
        {
            if (KitPanel != null) { var kp = KitImg(UISkin.Stretch("cerceve", r, -10), KitPanel, 1.3f); kp.raycastTarget = true; return; }
            var bg = UISkin.Img(r, UISkin.Square, new Color(0.04f, 0.035f, 0.06f, 0.94f), "zemin");
            bg.raycastTarget = true;
            var vf = vine ? VineFrame : null;
            if (vf != null)
            {
                var f = UISkin.Img(UISkin.Stretch("cerceve", r, -26), vf, Color.white);
                f.type = Image.Type.Sliced; f.pixelsPerUnitMultiplier = 1.6f;
            }
            else UISkin.Img(UISkin.Stretch("cerceve", r, -3), UISkin.GoldSlot, Color.white).type = Image.Type.Sliced;
        }

        static void DividerLine(Transform p, Vector2 anchor, Vector2 pos, float width)
        {
            if (KitDivider != null) { KitImg(R(p, "ayrac", anchor, pos, new Vector2(width, width * 75f / 923f)), KitDivider).preserveAspect = true; return; }
            var dv = Divider;
            var r = R(p, "ayrac", anchor, pos, new Vector2(width, dv != null ? width * 0.21f : 4f));
            if (dv != null) { var i = UISkin.Img(r, dv, Color.white); i.preserveAspect = true; }
            else UISkin.Img(r, UISkin.Square, new Color(UISkin.Gold.r, UISkin.Gold.g, UISkin.Gold.b, 0.7f));
        }

        // ================================================================== Sıra (lobi açık kalır, üstte kuyruk çerçevesi — WoW)
        Text queueTime;
        RectTransform queueFrame, foundPopup;
        Image foundTimer; Text foundTimerText;

        public void ShowQueue()
        {
            if (lobbyRoot == null) ShowLobby();
            if (queueFrame) Destroy(queueFrame.gameObject);
            if (joinBtn) joinBtn.gameObject.SetActive(false);
            var d = ArenaSave.Data;
            var f = R(lobbyRoot, "kuyruk", new Vector2(1, 0.5f), new Vector2(-340, -262), new Vector2(560, 128));   // Arena174: Join Battle'ın yerinde (Moon Coins satırını örtüyordu)
            queueFrame = f;
            WowFrame(f, false);
            // WoW kuyruk gözü: dönen ay halkası
            var spin = R(f, "goz", new Vector2(0, 0.5f), new Vector2(72, 0), new Vector2(84, 84));
            UISkin.Img(spin, UISkin.Ring, new Color(0.75f, 0.85f, 1f, 0.9f));
            UISkin.Img(R(spin, "nokta", new Vector2(0.5f, 1), new Vector2(0, -7), new Vector2(18, 18)), UISkin.Round, Color.white);
            spin.gameObject.AddComponent<SpinFast>();
            UISkin.Img(R(f, "ay", new Vector2(0, 0.5f), new Vector2(72, 0), new Vector2(40, 40)), UISkin.AbilityIcon("shadow", KS.Hex("6fb0ff")), Color.white);
            // Arena174: yazılar iki satıra taşıp Leave düğmesinin altına giriyordu → dar sütun, tek satır, sığdır
            var sb = TR(f, "b", new Vector2(0, 1), new Vector2(252, -34), new Vector2(236, 36), "Searching for opponent…", 22, UISkin.Gold, TextAnchor.MiddleLeft, true);
            sb.resizeTextForBestFit = true; sb.resizeTextMinSize = 12; sb.resizeTextMaxSize = 22;
            queueTime = TR(f, "t", new Vector2(0, 1), new Vector2(252, -70), new Vector2(236, 30), "Time in queue: 0:00", 20, UISkin.Parchment, TextAnchor.MiddleLeft);
            TR(f, "c", new Vector2(0, 1), new Vector2(252, -100), new Vector2(236, 26), (ArenaMatch.Skirmish ? "Skirmish  ·  avg. wait 0:04" : "Rated 1v1  ·  avg. wait 0:06"), 17, Dim, TextAnchor.MiddleLeft);
            Btn(f, "Leave", new Vector2(1, 0.5f), new Vector2(-70, 0), new Vector2(112, 58), () => m.LeaveQueue(), 20);
            AudioFX.Play("click", 0.6f, 0);
        }

        public void SetQueueTime(float t)
        {
            if (queueTime) queueTime.text = "Time in queue: " + Mathf.FloorToInt(t / 60f) + ":" + Mathf.FloorToInt(t % 60f).ToString("00");
        }

        /// <summary>WoW "Arena maçın hazır" penceresi: Enter Arena / Leave Queue, süre çubuğu dolunca kendiliğinden girer.</summary>
        public void ShowFound(System.Action enter, System.Action leave)
        {
            if (lobbyRoot == null) ShowLobby();
            if (queueFrame) Destroy(queueFrame.gameObject);
            // Kullanıcı (5.12): derli toplu, profesyonel — arkadaki lobi tamamen kararır, pencere ortada, çakışan yazı yok
            var dim = UISkin.Stretch("Hazir", lobbyRoot);
            UISkin.Img(dim, UISkin.Square, new Color(0, 0, 0, 0.78f)).raycastTarget = true;
            var p = R(dim, "pencere", Mid, new Vector2(0, 20), new Vector2(980, 620));
            foundPopup = p;
            WowFrame(p, true);
            UISkin.Img(R(p, "ustIsik", new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(900, 200)), UISkin.Soft, new Color(1f, 0.75f, 0.3f, 0.18f)).raycastTarget = false;
            var tt = TR(p, "b", new Vector2(0.5f, 1), new Vector2(0, -78), new Vector2(860, 64), "Your Arena Match Is Ready!", 46, UISkin.Gold, TextAnchor.MiddleCenter, true);
            tt.gameObject.AddComponent<Shadow>().effectColor = Color.black;
            UISkin.Img(R(p, "cizgi", new Vector2(0.5f, 1), new Vector2(0, -122), new Vector2(560, 3)), UISkin.Square, new Color(UISkin.Gold.r, UISkin.Gold.g, UISkin.Gold.b, 0.6f));
            TR(p, "alt", new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(760, 34), (ArenaMatch.Skirmish ? "SKIRMISH   ·   1v1   ·   BEST OF 3" : "RATED ARENA   ·   1v1   ·   BEST OF 3"), 22, UISkin.Parchment, TextAnchor.MiddleCenter, true);
            var d = ArenaSave.Data;
            void Side(float x, string name, Champion c, int rating, Color col, bool mirror, float slot)
            {
                var sd = R(p, "taraf" + x, new Vector2(0.5f, 1), new Vector2(x, -300), new Vector2(360, 230));
                var por = R(sd, "portre", new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(130, 130));
                UISkin.Img(R(por, "isik", Mid, Vector2.zero, new Vector2(240, 240)), UISkin.Soft, new Color(col.r, col.g, col.b, 0.35f)).raycastTarget = false;
                var mask = UISkin.Img(por, UISkin.Round, new Color(0.06f, 0.05f, 0.08f)); mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var pvw = ArenaModelPreview.CreatePortrait(c, mirror ? null : ArenaShop.Equipped(ChampInfo.Key(c)), slot, 220, mirror);
                var pr = UISkin.Stretch("rt", mask.transform, 3).gameObject.AddComponent<RawImage>(); pr.texture = pvw.rt; pr.raycastTarget = false;
                sd.gameObject.AddComponent<PreviewOwner>().preview = pvw;
                UISkin.Img(UISkin.Stretch("h", por, -6), UISkin.Ring, UISkin.Gold);
                UISkin.Img(UISkin.Stretch("h2", por, -1), UISkin.Ring, ChampInfo.ClassColor(c));
                TR(sd, "n", new Vector2(0.5f, 1), new Vector2(0, -158), new Vector2(360, 40), name, 30, col, TextAnchor.MiddleCenter, true);
                TR(sd, "k", new Vector2(0.5f, 1), new Vector2(0, -190), new Vector2(360, 28),
                    ChampInfo.Name(c) + "  ·  <color=#" + ChampInfo.ClassHex(c) + ">" + ChampInfo.Class(c) + "</color>", 19, UISkin.Parchment, TextAnchor.MiddleCenter);
                var rk = ArenaRanks.Of(rating);
                TR(sd, "r", new Vector2(0.5f, 1), new Vector2(0, -218), new Vector2(360, 26), rk.name + "  ·  " + rating, 19, rk.color, TextAnchor.MiddleCenter, true);
                ArenaBuffRow.PlaceEmblem(R(sd, "amblem", new Vector2(0.5f, 1), new Vector2(0, -262), new Vector2(64, 64)), ArenaRanks.IndexOf(rating), false);
            }
            Side(-250, "You", m.playerChamp, d.rating, KS.Hex("ffcf6b"), false, 30f);
            Side(250, m.enemyName, m.enemyChamp, m.enemyRating, KS.Hex("c99bff"), true, 31f);
            var vs = TR(p, "vs", new Vector2(0.5f, 1), new Vector2(0, -290), new Vector2(140, 90), "VS", 64, UISkin.Gold, TextAnchor.MiddleCenter, true);
            vs.gameObject.AddComponent<Shadow>().effectColor = Color.black;
            // Süre çubuğu (yazı çubuğun altında, üstüne binmez)
            var tb = R(p, "sure", new Vector2(0.5f, 0), new Vector2(0, 176), new Vector2(620, 18));
            foundTimer = Fill(tb, KS.Hex("d8a63a"));
            foundTimer.sprite = GoldGradient;
            foundTimerText = TR(p, "sureYazi", new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(620, 26), "", 18, Dim);
            UISkin.WowButton(p, "Enter Arena", new Vector2(0.5f, 0), new Vector2(-150, 76), new Vector2(280, 84), () => enter?.Invoke(), 30);
            Btn(p, "Leave Queue", new Vector2(0.5f, 0), new Vector2(150, 76), new Vector2(240, 72), () => leave?.Invoke(), 22);
            AudioFX.Play("gate", 0.7f, 0);
            AudioFX.Play("levelup", 0.5f, 0);
            StartCoroutine(PopIn(p));
        }

        public void SetFoundTimer(float k, float secondsLeft)
        {
            if (foundTimer) foundTimer.fillAmount = Mathf.Clamp01(k);
            if (foundTimerText) foundTimerText.text = "Entering the arena in " + Mathf.CeilToInt(secondsLeft) + " s";
        }

        IEnumerator PopIn(Transform t)
        {
            for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.22f)
            {
                if (t == null) yield break;
                t.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, KS.EaseInOut(k));
                yield return null;
            }
            if (t != null) t.localScale = Vector3.one;
        }

        void Versus(Transform s, Vector2 pos, float scale)
        {
            var d = ArenaSave.Data;
            var v = R(s, "vs", Mid, pos, new Vector2(1500, 260));
            v.localScale = Vector3.one * scale;
            void Side(float x, string name, Champion c, int rating, Color col)
            {
                bool kit = KitNameplate != null;
                var p = R(v, "s" + x, Mid, new Vector2(x, 0), kit ? new Vector2(632, 240) : new Vector2(560, 240));
                if (kit) KitImg(p, KitNameplate); else Panel(p);
                var ic = R(p, "i", new Vector2(0, 0.5f), kit ? new Vector2(105, 0) : new Vector2(95, 0), kit ? new Vector2(150, 150) : new Vector2(140, 140));
                var mk = UISkin.Img(ic, UISkin.Round, new Color(0.06f, 0.05f, 0.08f)); mk.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var pvw = ArenaModelPreview.CreatePortrait(c, x < 0 ? ArenaShop.Equipped(ChampInfo.Key(c)) : null, x < 0 ? 32f : 33f, 220, x > 0);
                var pr = UISkin.Stretch("rt", mk.transform, 3).gameObject.AddComponent<RawImage>(); pr.texture = pvw.rt; pr.raycastTarget = false;
                p.gameObject.AddComponent<PreviewOwner>().preview = pvw;
                if (!kit) UISkin.Img(UISkin.Stretch("h", ic, -6), UISkin.Ring, UISkin.Gold);   // kart setinde yuvanın kendi altın halkası var
                UISkin.Img(UISkin.Stretch("h2", ic, kit ? 2 : -1), UISkin.Ring, ChampInfo.ClassColor(c));
                // Arena158: yazılar kart plakasının koyu şeridine (y 72..200) sığacak şekilde; ad şeridin üstünden taşıyordu
                float tx = kit ? 390 : 370;
                Fancy(TR(p, "n", new Vector2(0, 1), new Vector2(tx, -96), new Vector2(400, 44), name, 36, col, TextAnchor.MiddleLeft, true), false);
                TR(p, "c", new Vector2(0, 1), new Vector2(tx, -136), new Vector2(400, 32), ChampName(c), 25, UISkin.Parchment, TextAnchor.MiddleLeft);
                var rk = ArenaRanks.Of(rating);
                bool em = ArenaBuffRow.PlaceEmblem(R(p, "amblem", new Vector2(0, 1), new Vector2(tx - 182, -172), new Vector2(38, 38)), ArenaRanks.IndexOf(rating), false);
                var rt = TR(p, "r", new Vector2(0, 1), new Vector2(em ? tx + 26 : tx - 20, -172), new Vector2(340, 32), rk.name + "  ·  " + rating, 24, rk.color, TextAnchor.MiddleLeft, true);
                rt.resizeTextForBestFit = true; rt.resizeTextMaxSize = 24; rt.resizeTextMinSize = 14;   // puan plakanın ucuna taşmasın
            }
            Side(-420, "You", m.playerChamp, d.rating, KS.Hex("ffcf6b"));
            Side(420, m.enemyName, m.enemyChamp, m.enemyRating, KS.Hex("c99bff"));
            if (KitVs != null) KitImg(R(v, "vsAmblem", Mid, Vector2.zero, new Vector2(210, 208)), KitVs).preserveAspect = true;
            else TR(v, "vs", Mid, Vector2.zero, new Vector2(200, 120), "VS", 80, UISkin.Gold, TextAnchor.MiddleCenter, true);
        }

        // ================================================================== Yükleme ekranı
        Image loadFill; Text loadPct;
        /// <summary>WoW yükleme ekranı: tam ekran görsel, altta koyulaşan geçiş, arena adı + ayraç, eşleşme satırı, süslü yükleme çubuğu, ipucu.</summary>
        public void ShowLoading(ArenaMapDef map)
        {
            Clear();
            lobbyRoot = null;
            var s = UISkin.Stretch("Yukleme", screen);
            Backdrop(s, map, 0f);
            // Alt kenarda koyulaşan geçiş (görsel okunur kalır, yazılar net)
            var grad = R(s, "gecis", new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(4200, 760));
            UISkin.Img(grad, UISkin.Soft, new Color(0, 0, 0, 0.92f)).raycastTarget = false;
            var top = R(s, "ustGecis", new Vector2(0.5f, 1), new Vector2(0, 60), new Vector2(4200, 300));
            UISkin.Img(top, UISkin.Soft, new Color(0, 0, 0, 0.55f)).raycastTarget = false;

            // Üstte maç türü
            TR(s, "tur", new Vector2(0.5f, 1), new Vector2(0, -48), new Vector2(1400, 40), (ArenaMatch.Skirmish ? "Skirmish  ·  1v1  ·  Best of 3" : "Rated Arena  ·  1v1  ·  Best of 3"), 26, new Color(1f, 0.92f, 0.75f, 0.9f), TextAnchor.MiddleCenter, true);
            // Arena adı + ayraç + alt başlık
            var title = TR(s, "ad", new Vector2(0.5f, 0), new Vector2(0, 345), new Vector2(1600, 100), map.name, 88, UISkin.Gold, TextAnchor.MiddleCenter, true);
            Fancy(title, true);
            // Üstte canlı portreli VS kartları (kim kime karşı, rütbeleri)
            Versus(s, new Vector2(-330, 360), 0.85f);   // sağdaki kurallar paneliyle çakışmasın; Arena158: 0.62 → 0.85 (yazılar okunmuyordu)
            DividerLine(s, new Vector2(0.5f, 0), new Vector2(0, 282), 560f);
            TR(s, "alt", new Vector2(0.5f, 0), new Vector2(0, 232), new Vector2(1600, 40), map.subtitle, 28, UISkin.Parchment);
            // Eşleşme satırı
            var d = ArenaSave.Data;
            string me = ChampInfo.Name(m.playerChamp) + " <color=#bfb49a>(" + ArenaRanks.Of(d.rating).name + " " + d.rating + ")</color>";
            string them = m.enemyName + " <color=#bfb49a>(" + ArenaRanks.Of(m.enemyRating).name + " " + m.enemyRating + ")</color>";
            Fancy(TR(s, "vs", new Vector2(0.5f, 0), new Vector2(0, 186), new Vector2(1600, 36), "<color=#ffcf6b>" + me + "</color>     VS     <color=#c99bff>" + them + "</color>", 24, Color.white, TextAnchor.MiddleCenter, true), false);

            // Süslü yükleme çubuğu (paket çerçevesi varsa o, yoksa altın çerçeve)
            var pb = R(s, "bar", new Vector2(0.5f, 0), new Vector2(0, 112), new Vector2(1240, 64));
            if (KitBarFrame != null && KitBarFill != null)
            {
                // Kit çubuğu: boş oluk (çerçeve) + üstünde aynı boyda kehribar dolgu (soldan dolar)
                KitImg(pb, KitBarFrame, 1f, "cerceve");
                loadFill = UISkin.Img(pb, KitBarFill, Color.white, "dolgu"); loadFill.raycastTarget = false;
                loadFill.type = Image.Type.Filled; loadFill.fillMethod = Image.FillMethod.Horizontal; loadFill.fillAmount = 0f;
                loadPct = T(R(pb, "yuzde", Mid, Vector2.zero, new Vector2(300, 40)), "0%", 22, Color.white, TextAnchor.MiddleCenter, true);
                Fancy(loadPct, false);
            }
            else {
            var frame = BarFrame;
            // Paket çerçevesinin içi opak: önce çerçeve (arkada), altın dolgu iç yuvanın üstünde
            if (frame != null) { var fr = UISkin.Img(pb, frame, Color.white, "cerceve"); fr.type = Image.Type.Sliced; fr.pixelsPerUnitMultiplier = 1.6f; }
            var inner = UISkin.Stretch("ic", pb);
            if (frame != null) { inner.offsetMin = new Vector2(44, 17); inner.offsetMax = new Vector2(-44, -17); }
            else { inner.offsetMin = new Vector2(6, 6); inner.offsetMax = new Vector2(-6, -6); UISkin.Img(inner, UISkin.Square, new Color(0.05f, 0.04f, 0.06f, 0.95f), "bos"); }
            loadFill = UISkin.Img(inner, GoldGradient, Color.white, "dolgu");
            loadFill.type = Image.Type.Filled; loadFill.fillMethod = Image.FillMethod.Horizontal; loadFill.fillAmount = 0f;
            if (frame == null) UISkin.Img(UISkin.Stretch("cerceve", pb, -3), UISkin.GoldSlot, Color.white).type = Image.Type.Sliced;
            loadPct = T(R(pb, "yuzde", Mid, Vector2.zero, new Vector2(300, 40)), "0%", 22, Color.white, TextAnchor.MiddleCenter, true);
            }
            // İpucu (en altta)
            Fancy(TR(s, "ipucu", new Vector2(0.5f, 0), new Vector2(0, 46), new Vector2(1600, 34), "<color=#ffd36b>Tip:</color> " + map.tip, 24, new Color(0.92f, 0.9f, 0.85f), TextAnchor.MiddleCenter), false);
            // Kullanıcı (5.12): Arena kuralları yükleme ekranında WoW görev metni gibi TEK TEK belirir (sarmaşık çerçeve);
            // ekran tüm kurallar okunana kadar kalır (LoadingMinTime)
            var rules = R(s, "kurallar", new Vector2(1, 0.5f), new Vector2(-420, 120), new Vector2(720, 120 + 96 * Rules.Length));
            WowFrame(rules, true);
            UISkin.Img(R(rules, "ustIsik", new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(700, 140)), UISkin.Soft, new Color(1f, 0.8f, 0.4f, 0.12f)).raycastTarget = false;
            Fancy(WowKit.Label(rules, "b", new Vector2(0.5f, 1), new Vector2(0, -46), new Vector2(620, 46), "Arena Rules", 36, WowKit.Title, TextAnchor.MiddleCenter, true), true);
            WowKit.Divider(rules, new Vector2(0.5f, 1), new Vector2(0, -86), 440);
            var rb = R(rules, "liste", new Vector2(0.5f, 1), new Vector2(0, -110 - 48 * Rules.Length), new Vector2(640, 96 * Rules.Length));
            StartCoroutine(RevealRules(rb, 640f, 96f));
        }

        /// <summary>Yükleme ekranı en az bu kadar kalır: her kural okunabilsin.</summary>
        public float LoadingMinTime => 1.6f + RuleRevealGap * Rules.Length + 1.6f;
        const float RuleRevealGap = 1.7f;

        IEnumerator RevealRules(RectTransform root, float width, float lineH)
        {
            yield return new WaitForSecondsRealtime(1.2f);
            for (int i = 0; i < Rules.Length; i++)
            {
                if (root == null) yield break;
                var (_, col, text) = Rules[i];
                float y = lineH * Rules.Length * 0.5f - lineH * (i + 0.5f);
                var row = R(root, "kural" + i, Mid, new Vector2(0, y), new Vector2(width, lineH - 6));
                var cg = row.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0f;
                var gl = UISkin.Img(R(row, "parilti", new Vector2(0, 0.5f), new Vector2(width * 0.5f, 0), new Vector2(width + 80, lineH + 30)), UISkin.Soft, new Color(col.r, col.g, col.b, 0.0f));
                gl.raycastTarget = false;
                var dot = R(row, "tas", new Vector2(0, 0.5f), new Vector2(26, lineH * 0.18f), new Vector2(22, 22));
                UISkin.Img(R(dot, "hale", Mid, Vector2.zero, new Vector2(54, 54)), UISkin.Soft, new Color(col.r, col.g, col.b, 0.6f)).raycastTarget = false;
                UISkin.Img(dot, UISkin.Round, col).raycastTarget = false;
                var lbl = WowKit.Label(row, "k", new Vector2(0, 0.5f), new Vector2(width * 0.5f + 28, 0), new Vector2(width - 70, lineH - 8), text, 23, new Color(0.96f, 0.93f, 0.87f), TextAnchor.MiddleLeft);
                Fancy(lbl, false);
                AudioFX.Play("click", 0.55f, 0.1f);
                for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.45f)
                {
                    if (row == null) yield break;
                    float e = KS.EaseInOut(k);
                    cg.alpha = e;
                    row.anchoredPosition = new Vector2(Mathf.Lerp(60f, 0f, e), y);
                    gl.color = new Color(col.r, col.g, col.b, 0.28f * Mathf.Sin(k * Mathf.PI));
                    yield return null;
                }
                if (row != null) { cg.alpha = 1f; row.anchoredPosition = new Vector2(0, y); gl.color = new Color(col.r, col.g, col.b, 0f); }
                yield return new WaitForSecondsRealtime(RuleRevealGap - 0.45f);
            }
        }

        public void SetLoading(float k)
        {
            if (loadFill) loadFill.fillAmount = k;
            if (loadPct) loadPct.text = Mathf.RoundToInt(k * 100) + "%";
        }

        // ================================================================== HUD
        Text score, timer, countdown, pName, eName, pHp, eHp, pRes, eRes, half;
        CanvasGroup scoreGroup, liveCg; Text liveTxt; int scoreShownRound = -1; float scoreT;
        ArenaBuffRow pBuffs, eBuffs;
        readonly List<ArenaBuff> buffList = new List<ArenaBuff>();
        Image pHpF, eHpF, pResF, eResF;
        RectTransform buffBtn; Image buffGlow;
        Image autoGlow, autoIcon; Text autoLbl;
        // Arena163: PvP madalyonu (oyuncu: çubuğun solunda, 9 tuşu; rakip: çerçevesinin solunda bekleme süreli simge — WoW arena çerçeveleri gibi)
        Image trinketCd, trinketIcon, trinketGlow, eTrinketCd, eTrinketIcon; Text trinketCdt, eTrinketCdt;
        readonly List<(Image cd, Text cdText, Image frame, Text cost)> slots = new List<(Image, Text, Image, Text)>();

        public void ShowHUD()
        {
            Clear();
            foreach (Transform c in hud) Destroy(c.gameObject);
            slots.Clear();
            hud.gameObject.SetActive(true);
            var p = m.player; var e = m.enemy;

            // Üst orta: tur skoru + süre
            // Kullanıcı (5.12): gri kutu yok — sahnenin üstünde yüzen, dikkat çekici altın "ROUND" başlığı (WoW raid başlığı gibi)
            var top = R(hud, "skor", new Vector2(0.5f, 1), new Vector2(0, -62), new Vector2(700, 120));
            // 3.12 (kullanıcı: "ne varsa ChatGPT'den"): altın-mavi taşlı skor levhası (kit_score_banner 1048x326, iç oyuk ~750x145)
            var sb = Kit("score_banner", Vector4.zero);
            // Kullanıcı (6.12): "Round 1-0 yazısı ilk 5 saniye görünüp kaybolsun" → levha + skor ayrı grupta, her tur başında
            // 5 sn görünür sonra söner (süre/kapı yazısı kalır)
            var sg = R(top, "skorGrup", Mid, Vector2.zero, new Vector2(700, 120));
            // Kullanıcı (6.12) "barla birlikte": levha, skor ve altındaki süre yazısı birlikte söner
            scoreGroup = top.gameObject.AddComponent<CanvasGroup>(); scoreGroup.blocksRaycasts = false; scoreShownRound = -1;
            if (sb != null)
            {
                KitImg(R(sg, "levha", Mid, new Vector2(0, 10), new Vector2(580, 580f * 326f / 1048f)), sb).preserveAspect = true;
                score = TR(sg, "s", Mid, new Vector2(0, 12), new Vector2(400, 62), "", 40, UISkin.Gold, TextAnchor.MiddleCenter, true);
            }
            else
            {
                UISkin.Img(R(sg, "hale", Mid, new Vector2(0, 4), new Vector2(760, 190)), UISkin.Soft, new Color(0, 0, 0, 0.55f)).raycastTarget = false;
                score = TR(sg, "s", Mid, new Vector2(0, 16), new Vector2(680, 64), "", 50, UISkin.Gold, TextAnchor.MiddleCenter, true);
            }
            Fancy(score, true);
            timer = TR(top, "t", Mid, new Vector2(0, sb != null ? -82 : -32), new Vector2(680, 34), "", 24, UISkin.Parchment, TextAnchor.MiddleCenter, true);
            Fancy(timer, false);
            // Arena158 (kullanıcı: "süre/skor yok"): büyük levha sönünce üstte küçük, kalıcı skor + süre şeridi belirir (WoW arena sayacı)
            {
                var lv = R(hud, "canliSkor", new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(340, 70));
                liveCg = lv.gameObject.AddComponent<CanvasGroup>(); liveCg.blocksRaycasts = false; liveCg.alpha = 0f;
                if (sb != null) KitImg(R(lv, "levha", Mid, Vector2.zero, new Vector2(340, 340f * 326f / 1048f)), sb).preserveAspect = true;
                else UISkin.Img(R(lv, "hale", Mid, Vector2.zero, new Vector2(380, 90)), UISkin.Soft, new Color(0, 0, 0, 0.6f)).raycastTarget = false;
                liveTxt = TR(lv, "t", Mid, new Vector2(0, 1), new Vector2(250, 40), "", 26, UISkin.Gold, TextAnchor.MiddleCenter, true);
                liveTxt.resizeTextForBestFit = true; liveTxt.resizeTextMaxSize = 26; liveTxt.resizeTextMinSize = 14;
                Fancy(liveTxt, false);
            }
            countdown = TR(hud, "geri", Mid, new Vector2(0, 330), new Vector2(900, 180), "", 130, UISkin.Gold, TextAnchor.MiddleCenter, true);
            Fancy(countdown, true);

            // Birim çerçeveleri
            Frame(new Vector2(0, 1), new Vector2(300, -90), p, KS.Hex("ffcf6b"), out pName, out pHpF, out pHp, out pResF, out pRes, out pBuffs);
            Frame(new Vector2(1, 1), new Vector2(-300, -90), e, KS.Hex("c99bff"), out eName, out eHpF, out eHp, out eResF, out eRes, out eBuffs);
            half = TR(hud, "yari", new Vector2(0, 1), new Vector2(345, -362), new Vector2(560, 32), "", 24, UISkin.Gold, TextAnchor.MiddleCenter, true); Fancy(half, false);
            // WoW mini harita (sağ üst, rakip çerçevesinin altında)
            miniMap = ArenaMiniMap.Create(hud, m, new Vector2(1, 1), new Vector2(-150, -530), 230f);   // yeni süslü çerçevenin altında
            // Büyü çubukları (WoW cast bar): birim çerçevelerinin altında
            pCast = CastBar(new Vector2(0.5f, 0), new Vector2(0, 205));   // kullanıcı (5.12): oyuncunun büyü çubuğu yetenek çubuğunun üstünde (WoW)
            eCast = CastBar(new Vector2(1, 1), new Vector2(-545, -345));   // rakip çerçevesinin altında; Arena158: sola alındı (mini harita başlığına biniyordu)

            // Yetenek çubuğu (WoW eylem çubuğu): taş zemin yuvaları, sarmaşık çerçeve, bekleme süresi saat gibi döner
            // Gizlilik çubuğu (WoW): gizlilik yetenekleri aynı tuşlu normal yeteneğin yuvasına oturur, gizlenince yer değiştirir
            int n = 0; foreach (var ab0 in p.abilities) if (!ab0.stealthOnly) n++;
            var posOf = new int[p.abilities.Length];
            for (int i = 0, k = 0; i < p.abilities.Length; i++)
            {
                if (!p.abilities[i].stealthOnly) { posOf[i] = k++; continue; }
                posOf[i] = 0;
                for (int j = 0, kk = 0; j < p.abilities.Length; j++)
                {
                    if (p.abilities[j].stealthOnly) continue;
                    if (p.abilities[j].k1 == p.abilities[i].k1) { posOf[i] = kk; break; }
                    kk++;
                }
            }
            slotRts.Clear();
            var bar = R(hud, "cubuk", new Vector2(0.5f, 0), new Vector2(0, 92), new Vector2(n * 126 + 50, 150));
            // 3.12 (kullanıcı: "gri kalan HUD'ları da tasarla"): gri taş plaka yerine ChatGPT altın-mavi taşlı levha (skor levhasıyla aynı takım)
            // ChatGPT eylem çubuğu levhası (kit_actionbar 2148x335: uçlarda ve ortada mavi taş, koyu oyma taş oluk; yuvalar oluğa oturur)
            var gold = Kit("actionbar", Vector4.zero);
            var plate = gold ?? PackSprite(PackLinks.I != null ? PackLinks.I.uiBarFrame2 : null, new Vector4(60, 30, 60, 30));
            if (gold != null)
            {
                float pw = (n * 126 + 50) * 2148f / 1768f;
                var pi = UISkin.Img(R(bar, "plakaDis", new Vector2(0.5f, 0.5f), new Vector2(0, -2), new Vector2(pw, pw * 335f / 2148f)), gold, Color.white, "plaka");
                pi.raycastTarget = false;
            }
            else if (plate != null) { var pi = UISkin.Img(bar, plate, Color.white, "plaka"); pi.type = Image.Type.Sliced; pi.pixelsPerUnitMultiplier = 0.75f; }
            else Panel(bar);
            // 3.12: ChatGPT kit yuvası (oyulmuş taş zemin + altın-demir çerçeve); yoksa paket görselleri
            var slotBg = Kit("slot_bg", Vector4.zero) ?? PackSprite(PackLinks.I != null ? PackLinks.I.uiSlotBg : null, Vector4.zero);
            var slotFr = Kit("slot_frame", Vector4.zero) ?? PackSprite(PackLinks.I != null ? PackLinks.I.uiSlotFrame : null, Vector4.zero);
            for (int i = 0; i < p.abilities.Length; i++)   // 4.12: tüm yetenekler (gizlilik yuvaları 6-7. sırada olduğu için Vanish/Kick düşüyordu)
            {
                var a = p.abilities[i]; int idx = i;
                var slot = R(bar, "y" + i, new Vector2(0, 0.5f), new Vector2(88 + posOf[i] * 126, 4), new Vector2(112, 112));
                slotRts.Add(slot);
                if (a.stealthOnly) { UISkin.Img(UISkin.Stretch("gizliIsik", slot, -14), UISkin.Round, new Color(0.55f, 0.35f, 1f, 0.55f)).raycastTarget = false; slot.gameObject.SetActive(false); }
                if (slotBg != null) UISkin.Img(slot, slotBg, Color.white, "zemin");
                var iconRt = UISkin.Stretch("ikon", slot, slotFr != null ? 13 : 4);
                // 3.12: her yeteneğin kendi el çizimi simgesi (Arena/Icons/ab_{id}), yoksa eski ortak simge
                var art = ArenaBuffRow.Art("ab_" + a.id);
                var frame = UISkin.Img(iconRt, art ?? UISkin.AbilityIcon(a.icon, a.color), Color.white);
                frame.raycastTarget = true;
                var b = slot.gameObject.AddComponent<Button>(); b.targetGraphic = frame;
                b.onClick.AddListener(() => m.player?.Cast(idx));
                var cd = UISkin.Img(iconRt, art != null ? UISkin.Square : UISkin.Round, new Color(0, 0, 0, 0.7f), "cd");
                cd.type = Image.Type.Filled; cd.fillMethod = Image.FillMethod.Radial360; cd.fillOrigin = (int)Image.Origin360.Top; cd.fillClockwise = false; cd.fillAmount = 0;
                if (slotFr != null) UISkin.Img(UISkin.Stretch("cerceve", slot, -8), slotFr, Color.white);
                else UISkin.Img(UISkin.Stretch("cerceve", slot, -3), UISkin.Ring, UISkin.Gold);
                var cdt = TR(slot, "cdt", Mid, Vector2.zero, new Vector2(100, 60), "", 38, Color.white, TextAnchor.MiddleCenter, true);
                var key = TR(slot, "k", new Vector2(0, 1), new Vector2(20, -16), new Vector2(40, 30), a.key, 22, UISkin.Parchment, TextAnchor.MiddleLeft, true);
                key.gameObject.AddComponent<Outline>().effectColor = Color.black;
                var cost = TR(slot, "m", new Vector2(1, 0), new Vector2(-24, 16), new Vector2(60, 26), a.cost > 0 ? a.cost.ToString("0") : "", 18, Color.Lerp(ChampInfo.ResourceColor(p.champ), Color.white, 0.35f), TextAnchor.MiddleRight, true);
                cost.gameObject.AddComponent<Outline>().effectColor = Color.black;
                // Arena174: adlar yan yana yuvalara taşıp üst üste biniyordu (yuva aralığı 126) → yuva genişliğinde, sığdır
                var adT = TR(slot, "ad", new Vector2(0.5f, 1), new Vector2(0, 18), new Vector2(122, 26), a.name, 16, new Color(1f, 0.95f, 0.85f, 0.85f));
                adT.resizeTextForBestFit = true; adT.resizeTextMinSize = 10; adT.resizeTextMaxSize = 16; adT.verticalOverflow = VerticalWrapMode.Truncate;
                // WoW yetenek ipucu
                var tipA = new WowItem(a.name, Color.white);
                tipA.L(a.cost > 0 ? a.cost.ToString("0") + " " + p.ResourceName : "No cost", a.cooldown > 0 ? (a.cooldown >= 60 ? (a.cooldown / 60f).ToString("0.#") + " min" : a.cooldown.ToString("0.#") + " sec") + " cooldown" : null);
                tipA.L(a.desc ?? "", null, WowKit.Yellow);
                tipA.footer = "Key: " + a.key + (a.k2 != KeyCode.None ? " / " + a.k2 : "") + (a.prepOk ? "   ·   usable in the waiting room" : "");
                slot.gameObject.AddComponent<WowTipTrigger>().item = tipA;
                slots.Add((cd, cdt, frame, cost));
            }
            // Kullanıcı (6.12): otomatik saldırı düğmesi (Z) — yetenek çubuğunun solunda; açıkken altın ışıkla yanıp söner
            {
                var slot = R(bar, "otoSaldiri", new Vector2(0, 0.5f), new Vector2(-175, 4), new Vector2(112, 112));
                autoGlow = UISkin.Img(UISkin.Stretch("otoIsik", slot, -18), UISkin.Round, new Color(1f, 0.78f, 0.3f, 0f)); autoGlow.raycastTarget = false;
                if (slotBg != null) UISkin.Img(slot, slotBg, Color.white, "zemin");
                var iconRt = UISkin.Stretch("ikon", slot, slotFr != null ? 13 : 4);
                var art = ArenaBuffRow.Art("ab_autoattack");
                autoIcon = UISkin.Img(iconRt, art ?? UISkin.AbilityIcon("attack", KS.Hex("ffd36b")), Color.white); autoIcon.raycastTarget = true;
                var b = slot.gameObject.AddComponent<Button>(); b.targetGraphic = autoIcon;
                b.onClick.AddListener(() => m.player?.ToggleAutoAttack());
                if (slotFr != null) UISkin.Img(UISkin.Stretch("cerceve", slot, -8), slotFr, Color.white);
                else UISkin.Img(UISkin.Stretch("cerceve", slot, -3), UISkin.Ring, UISkin.Gold);
                var key = TR(slot, "k", new Vector2(0, 1), new Vector2(20, -16), new Vector2(40, 30), "Z", 22, UISkin.Parchment, TextAnchor.MiddleLeft, true);
                key.gameObject.AddComponent<Outline>().effectColor = Color.black;
                autoLbl = TR(slot, "ad", new Vector2(0.5f, 1), new Vector2(0, 18), new Vector2(170, 26), "Auto Attack", 16, new Color(1f, 0.95f, 0.85f, 0.85f));
                var tip = new WowItem("Auto Attack", Color.white);
                tip.L("Toggle", null);
                tip.L("Attack your target with your weapon whenever it is in range. Off at the start of every round: turn it on to fight.", null, WowKit.Yellow);
                tip.footer = "Key: Z";
                slot.gameObject.AddComponent<WowTipTrigger>().item = tip;
            }
            // Arena163 (kullanıcı: "PvP trinket ekle"): PvP madalyonu yuvası — otomatik saldırının solunda (sağda mikro menü var), tuş 9
            {
                var tArt = ArenaBuffRow.Art("trinket_medallion");
                var tSpr = tArt ?? UISkin.AbilityIcon("light", ArenaFighter.TrinketColor);
                var slot = R(bar, "madalyon", new Vector2(0, 0.5f), new Vector2(-301, 4), new Vector2(112, 112));
                trinketGlow = UISkin.Img(UISkin.Stretch("madalyonIsik", slot, -18), UISkin.Round, new Color(1f, 0.85f, 0.4f, 0f)); trinketGlow.raycastTarget = false;
                if (slotBg != null) UISkin.Img(slot, slotBg, Color.white, "zemin");
                var iconRt = UISkin.Stretch("ikon", slot, slotFr != null ? 13 : 4);
                trinketIcon = UISkin.Img(iconRt, tSpr, Color.white); trinketIcon.raycastTarget = true;
                var b = slot.gameObject.AddComponent<Button>(); b.targetGraphic = trinketIcon;
                b.onClick.AddListener(() => m.player?.UseTrinket());
                trinketCd = UISkin.Img(iconRt, tArt != null ? UISkin.Square : UISkin.Round, new Color(0, 0, 0, 0.7f), "cd");
                trinketCd.type = Image.Type.Filled; trinketCd.fillMethod = Image.FillMethod.Radial360; trinketCd.fillOrigin = (int)Image.Origin360.Top; trinketCd.fillClockwise = false; trinketCd.fillAmount = 0;
                if (slotFr != null) UISkin.Img(UISkin.Stretch("cerceve", slot, -8), slotFr, Color.white);
                else UISkin.Img(UISkin.Stretch("cerceve", slot, -3), UISkin.Ring, UISkin.Gold);
                trinketCdt = TR(slot, "cdt", Mid, Vector2.zero, new Vector2(100, 60), "", 34, Color.white, TextAnchor.MiddleCenter, true);
                var key = TR(slot, "k", new Vector2(0, 1), new Vector2(20, -16), new Vector2(40, 30), "9", 22, UISkin.Parchment, TextAnchor.MiddleLeft, true);
                key.gameObject.AddComponent<Outline>().effectColor = Color.black;
                TR(slot, "ad", new Vector2(0.5f, 1), new Vector2(0, 18), new Vector2(150, 26), "PvP Trinket", 16, new Color(1f, 0.95f, 0.85f, 0.85f));
                var tip = new WowItem(ArenaFighter.TrinketName, KS.Hex("a335ee"));
                tip.L("Trinket", (ArenaFighter.TrinketCooldown / 60f).ToString("0.#") + " min cooldown");
                tip.L("Use: Removes all stun, fear, freeze, root and blind effects from your character. Does not remove a spell lockout or slows.", null, WowKit.Uncommon);
                tip.L("Resets at the start of every round.", null, WowKit.Yellow);
                tip.footer = "Key: 9";
                slot.gameObject.AddComponent<WowTipTrigger>().item = tip;
            }
            // Rakibin madalyonu: çerçevesinin solunda; hazırken renkli, kullanınca bekleme süresi döner
            {
                var tArt = ArenaBuffRow.Art("trinket_medallion");
                var slot = R(hud, "rakipMadalyon", new Vector2(1, 1), new Vector2(-722, -112), new Vector2(68, 68));
                if (slotBg != null) UISkin.Img(slot, slotBg, Color.white, "zemin");
                var iconRt = UISkin.Stretch("ikon", slot, slotFr != null ? 8 : 3);
                eTrinketIcon = UISkin.Img(iconRt, tArt ?? UISkin.AbilityIcon("light", ArenaFighter.TrinketColor), Color.white);
                eTrinketCd = UISkin.Img(iconRt, tArt != null ? UISkin.Square : UISkin.Round, new Color(0, 0, 0, 0.72f), "cd");
                eTrinketCd.type = Image.Type.Filled; eTrinketCd.fillMethod = Image.FillMethod.Radial360; eTrinketCd.fillOrigin = (int)Image.Origin360.Top; eTrinketCd.fillClockwise = false; eTrinketCd.fillAmount = 0;
                if (slotFr != null) UISkin.Img(UISkin.Stretch("cerceve", slot, -5), slotFr, Color.white);
                else UISkin.Img(UISkin.Stretch("cerceve", slot, -2), UISkin.Ring, UISkin.Gold);
                eTrinketCdt = TR(slot, "cdt", Mid, Vector2.zero, new Vector2(80, 40), "", 24, Color.white, TextAnchor.MiddleCenter, true);
                eTrinketIcon.raycastTarget = true;
                var tip = new WowItem("Enemy PvP Trinket", KS.Hex("a335ee"));
                tip.L("Shows whether your opponent can still break free of crowd control.", null, WowKit.Yellow);
                tip.L("Bait it out before you commit your best stun.", null, WowKit.Uncommon);
                slot.gameObject.AddComponent<WowTipTrigger>().item = tip;
            }
            // WoW mikro menü (sağ alt): karakter (C) ve çanta (Shift+B)
            MicroButton(new Vector2(-196, 70), ArenaBuffRow.Art("ui_character") ?? ArenaGear.SlotSprite("Chest"), new WowItem("Character Info", Color.white).L("Shows your equipment and stats.", null, WowKit.Yellow).L("Key: C"),
                () => ArenaCharacterSheet.Toggle(screen, m.player != null ? m.player.champ : Champion.Rogue));
            MicroButton(new Vector2(-86, 70), ArenaBuffRow.Art("ui_bag") ?? WowKit.UI("sack"), new WowItem("Backpack", Color.white).L("16 slot bag", null, WowKit.Yellow).L("Key: Shift+B"), ToggleBag);
            // Arena158 (kullanıcı: "ESC menüsü yok, sadece 2 düğme"): oyun menüsü (Esc) — ayarlar, maçtan ayrıl, ana menü
            MicroButton(new Vector2(-306, 70), ArenaBuffRow.Art("ui_settings") ?? WowKit.UI("gear"), new WowItem("Game Menu", Color.white).L("Settings, leave the arena or return to the main menu.", null, WowKit.Yellow).L("Key: Esc"),
                () => ArenaGameMenu.Toggle(screen, m));
            ArenaMobile.Build(hud, m);   // 3.12: telefonda joystick + Zıpla/Hedef düğmeleri
            // Bekleme odasında inceleme düğmesi (I) — Arena174: çubuk levhasının sağ ucunun dışında (ucu ve "Stealth / Vanish" adını örtüyordu)
            inspectBtn = (RectTransform)UISkin.WowButton(hud, "Inspect (I)", new Vector2(0.5f, 0), new Vector2((n * 126 + 50) * 0.61f + 128f, 95), new Vector2(230, 84), () => ToggleInspect(m.player), 28).transform;
            // Bekleme odasında sınıf buff'ı düğmesi
            // Kullanıcı (6.12): "Apply venom'a sadece simge ekle, buff tıklama tuşu çıksın ortada" → geniş yazılı düğme yerine
            // ortada tek buff simgesi (sınıfın buff resmi), B tuş etiketi, altın ışıkla yanıp söner; açıklama ipucunda
            {
                string art = p.IsRogue ? "buff_venom" : p.IsWarrior ? "buff_lionheart" : p.IsHunter ? "buff_keeneye" : "buff_pact";
                Color bc = p.IsRogue ? KS.Hex("7dff6a") : p.IsWarrior ? KS.Hex("ff9a4a") : p.IsHunter ? KS.Hex("ffd36b") : KS.Hex("b8a6ff");
                var slot = R(hud, "buffDugmesi", new Vector2(0.5f, 0), new Vector2(0, 232), new Vector2(104, 104));   // bot98: 330 karakterin bacaklarını örtüyordu
                buffGlow = UISkin.Img(UISkin.Stretch("buffIsik", slot, -22), UISkin.Round, new Color(bc.r, bc.g, bc.b, 0f)); buffGlow.raycastTarget = false;
                if (slotBg != null) UISkin.Img(slot, slotBg, Color.white, "zemin");
                var icon = UISkin.Img(UISkin.Stretch("ikon", slot, slotFr != null ? 14 : 4), ArenaBuffRow.Art(art) ?? UISkin.AbilityIcon("shadow", bc), Color.white);
                icon.raycastTarget = true;
                var b = slot.gameObject.AddComponent<Button>(); b.targetGraphic = icon;
                b.onClick.AddListener(() => m.player?.ApplyClassBuff());
                if (slotFr != null) UISkin.Img(UISkin.Stretch("cerceve", slot, -8), slotFr, Color.white);
                else UISkin.Img(UISkin.Stretch("cerceve", slot, -3), UISkin.Ring, UISkin.Gold);
                var key = TR(slot, "k", new Vector2(0, 1), new Vector2(20, -16), new Vector2(40, 30), "B", 22, UISkin.Parchment, TextAnchor.MiddleLeft, true);
                key.gameObject.AddComponent<Outline>().effectColor = Color.black;
                var tip = new WowItem(ArenaFighter.ClassBuffName(p.champ), bc);
                tip.L(ArenaFighter.ClassBuffDesc(p.champ), null, WowKit.Yellow);
                tip.footer = "Click or press B before the gates open";
                slot.gameObject.AddComponent<WowTipTrigger>().item = tip;
                buffBtn = slot;
            }
        }

        void MicroButton(Vector2 pos, Sprite icon, WowItem tip, System.Action click)
        {
            var rt = WowKit.ItemSlot(hud, "mikro" + pos.x, new Vector2(1, 0), pos, 96, icon, KS.Hex("c8b070"), tip, null, null, click);
            // 3.12 (kullanıcı: "gri kalanları tasarla"): yetenek yuvalarıyla aynı ChatGPT taş zemin + altın çerçeve
            var sbg = Kit("slot_bg", Vector4.zero); var sfr = Kit("btn_frame", Vector4.zero) ?? Kit("slot_frame", Vector4.zero);   // ChatGPT kare düğme çerçevesi (köşelerde mavi taş)
            if (rt != null && sbg != null && sfr != null)
            {
                var bg = rt.GetComponent<Image>() ?? (rt.childCount > 0 ? rt.GetChild(0).GetComponent<Image>() : null);
                if (bg != null) { bg.sprite = sbg; bg.type = Image.Type.Simple; bg.color = Color.white; }
                foreach (Transform ch in rt) if (ch.name.StartsWith("cerceve") || ch.name.StartsWith("kenar")) ch.gameObject.SetActive(false);
                UISkin.Img(UISkin.Stretch("altinCerceve", rt, -10), sfr, Color.white).raycastTarget = false;
            }
        }

        ArenaMiniMap miniMap;
        (RectTransform root, Image fill, Text label) pCast, eCast;
        // 3.12 (kullanıcı): "You're frozen / STUNNED" yazısı yerine WoW'daki kontrol kaybı uyarısı: ekranın ortasında rakibin
        // bizi bağlayan yeteneğinin simgesi, üstünde kalan saniye (büyük) + dairesel karartma; altında durum ve yetenek adı.
        RectTransform loc; Image locIcon, locSweep; Text locNum, locLbl; string locKey; float locTotal, locPrev;
        void UpdateLoC(ArenaFighter p)
        {
            float stun = p.unit.stunTime, fear = p.fearT, root = p.rootT, sil = p.silenceT;
            float left = Mathf.Max(Mathf.Max(stun, fear), Mathf.Max(root, sil));
            if (p.unit.Dead || left <= 0.05f) { if (loc) loc.gameObject.SetActive(false); locPrev = 0f; return; }
            string kind = stun > 0f ? (p.dustT > 0f ? "Disoriented" : "Stunned") : fear > 0f ? "Feared" : root > 0f ? "Rooted" : "Silenced";
            if (loc == null)
            {
                loc = R(hud, "kontrolKaybi", new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(104, 104));
                var bg = Kit("slot_bg", Vector4.zero); if (bg != null) UISkin.Img(loc, bg, Color.white, "zemin").raycastTarget = false;
                var fr = Kit("slot_frame", Vector4.zero);
                var ic = UISkin.Stretch("ikon", loc, fr != null ? 12 : 4);
                locIcon = UISkin.Img(ic, UISkin.Square, Color.white); locIcon.raycastTarget = false;
                locSweep = UISkin.Img(ic, UISkin.Square, new Color(0, 0, 0, 0.62f), "sure"); locSweep.raycastTarget = false;
                locSweep.type = Image.Type.Filled; locSweep.fillMethod = Image.FillMethod.Radial360; locSweep.fillOrigin = (int)Image.Origin360.Top; locSweep.fillClockwise = false;
                if (fr != null) UISkin.Img(loc, fr, Color.white, "cerceve").raycastTarget = false;
                locNum = T(UISkin.Stretch("sayi", loc), "", 48, Color.white, TextAnchor.MiddleCenter, true);
                locNum.resizeTextForBestFit = false;
                var ol = locNum.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0, 0, 0, 0.95f); ol.effectDistance = new Vector2(2.5f, -2.5f);
                locLbl = TR(loc, "durum", new Vector2(0.5f, 0f), new Vector2(0, -26), new Vector2(420, 40), "", 26, KS.Hex("ffd36b"), TextAnchor.MiddleCenter, true);
                var ol2 = locLbl.gameObject.AddComponent<Outline>(); ol2.effectColor = new Color(0, 0, 0, 0.9f); ol2.effectDistance = new Vector2(2f, -2f);
            }
            loc.gameObject.SetActive(true);
            if (left > locPrev + 0.05f) locTotal = left;   // yeni (ya da tazelenen) etki: tam süre
            locPrev = left;
            string ab = p.ccAb != null && Time.time - p.ccAt < locTotal + 0.5f ? p.ccAb : null;
            string key = ab + "|" + kind;
            if (key != locKey)
            {
                locKey = key;
                Sprite sp = ab != null ? ArenaBuffRow.Art("ab_" + ab) : null;
                if (sp == null) sp = ArenaBuffRow.Art(kind == "Rooted" ? "debuff_frozen" : "debuff_stun");
                locIcon.sprite = sp ?? UISkin.AbilityIcon("light", KS.Hex("fff07a"));
                string abName = null;
                var foe = m.enemy;
                if (ab != null && foe != null && foe.abilities != null) foreach (var x in foe.abilities) if (x.id == ab) { abName = x.name; break; }
                locLbl.text = abName != null ? kind + " <size=20><color=#e8dcc0>· " + abName + "</color></size>" : kind;
                locLbl.color = kind == "Rooted" ? KS.Hex("8fe8ff") : kind == "Feared" ? KS.Hex("c9a0ff") : kind == "Silenced" ? KS.Hex("9fc4ff") : KS.Hex("ffd36b");
            }
            locNum.text = left >= 2f ? Mathf.CeilToInt(left).ToString() : left.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            locSweep.fillAmount = Mathf.Clamp01(left / Mathf.Max(0.01f, locTotal));
            float pulse = left < 1f ? 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 14f) : 1f;
            loc.localScale = new Vector3(pulse, pulse, 1f);
        }

        (RectTransform, Image, Text) CastBar(Vector2 anchor, Vector2 pos)
        {
            // 3.12: ChatGPT ile üretilen WoW büyü çubuğu (demir-altın çerçeve, taş oluk, parlak dolgu, uçta kıvılcım)
            var cf = Kit("cast_frame", new Vector4(110, 0, 110, 0));
            var cfill = Kit("fill_gold", Vector4.zero);
            if (cf != null && cfill != null)
            {
                const float H = 54f, s = H / 107f;
                var r2 = R(hud, "buyuCubugu", anchor, pos, new Vector2(460, H));
                KitImg(r2, cf, 1f / s, "cerceve");
                var in2 = UISkin.Stretch("ic", r2);
                in2.offsetMin = new Vector2(96 * s, 26 * s); in2.offsetMax = new Vector2(-92 * s, -33 * s);
                var f2 = UISkin.Img(in2, cfill, Color.white, "dolgu"); f2.raycastTarget = false;
                f2.type = Image.Type.Filled; f2.fillMethod = Image.FillMethod.Horizontal; f2.fillAmount = 0f;
                var sp = Kit("spark", Vector4.zero);
                if (sp != null)
                {
                    var sr = UISkin.Rect("kivilcim", f2.transform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(H * 0.62f, H * 1.05f));
                    var si = UISkin.Img(sr, sp, Color.white); si.raycastTarget = false;
                }
                var t2 = T(in2, "", 18, Color.white, TextAnchor.MiddleCenter, true);
                Fancy(t2, false);
                r2.gameObject.SetActive(false);
                return (r2, f2, t2);
            }
            var r = R(hud, "buyuCubugu", anchor, pos, new Vector2(400, 30));
            UISkin.Img(r, UISkin.Square, new Color(0, 0, 0, 0.75f)).raycastTarget = false;
            var inner = UISkin.Stretch("ic", r, 3);
            var fill = UISkin.Img(inner, UISkin.Square, KS.Hex("ffc13a"));
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 0f;
            UISkin.Img(UISkin.Stretch("kenar", r, -2), UISkin.GoldSlot, new Color(0.85f, 0.85f, 0.9f, 0.9f)).type = Image.Type.Sliced;
            var t = T(inner, "", 18, Color.white, TextAnchor.MiddleCenter, true);
            t.gameObject.AddComponent<Outline>().effectColor = Color.black;
            r.gameObject.SetActive(false);
            return (r, fill, t);
        }
        void UpdateCast((RectTransform root, Image fill, Text label) cb, ArenaFighter f)
        {
            if (cb.root == null) return;
            bool on = f != null && !f.unit.Dead && f.unit.Casting;
            if (cb.root.gameObject.activeSelf != on) cb.root.gameObject.SetActive(on);
            if (!on) return;
            float pct = f.unit.CastPct;
            cb.fill.fillAmount = pct;
            var spk = cb.fill.transform.Find("kivilcim") as RectTransform;
            if (spk != null)
            {
                // Kit dolgusu: büyücü mor, diğerleri altın (renk dokuda; tint beyaz)
                var want = Kit(f.IsWarlock ? "fill_purple" : "fill_gold", Vector4.zero);
                if (want != null && cb.fill.sprite != want) cb.fill.sprite = want;
                float w = ((RectTransform)cb.fill.transform).rect.width;
                spk.anchoredPosition = new Vector2(w * pct, 0f);
                spk.gameObject.SetActive(pct > 0.01f && pct < 0.995f);
            }
            else cb.fill.color = f.IsWarlock ? KS.Hex("b77bff") : KS.Hex("ffc13a");
            cb.label.text = f.unit.castName + "  " + Mathf.Max(0f, f.unit.castDur - f.unit.castT).ToString("0.0");
        }

        /// <summary>Taş çerçeveli parlak çubuk (paket varsa GUI Fantasy Kit dolgusu, yoksa düz renk).</summary>
        Image FramedBar(Transform parent, string nm, Vector2 anchor, Vector2 pos, Vector2 size, Texture2D fillTex, Color tint, Color fallback, out Text label, int fs)
        {
            var r = R(parent, nm, anchor, pos, size);
            var frame = PackSprite(PackLinks.I != null ? PackLinks.I.uiBarFrame2 : null, new Vector4(40, 32, 40, 32));
            // Paket çerçevesinin içi koyu ve opak: önce çerçeve (arkada), dolgu onun iç yuvasının üstünde
            if (frame != null) { var fi = UISkin.Img(r, frame, Color.white, "cerceve"); fi.type = Image.Type.Sliced; fi.pixelsPerUnitMultiplier = 103f / size.y; }
            var inner = UISkin.Stretch("ic", r);
            if (frame != null) { inner.offsetMin = new Vector2(size.y * 0.34f, size.y * 0.24f); inner.offsetMax = -inner.offsetMin; }
            else { inner.offsetMin = new Vector2(3, 3); inner.offsetMax = new Vector2(-3, -3); }
            if (frame == null) UISkin.Img(inner, UISkin.Square, new Color(0.04f, 0.04f, 0.05f, 0.92f), "bos");
            var fs2 = PackSprite(fillTex, Vector4.zero);
            var fill = UISkin.Img(inner, fs2 != null ? fs2 : UISkin.Square, fs2 != null ? tint : fallback, "dolgu");
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 1f;
            if (frame == null) UISkin.Img(UISkin.Stretch("cerceve", r, -2), UISkin.GoldSlot, Color.white).type = Image.Type.Sliced;
            label = T(inner, "", fs, Color.white, TextAnchor.MiddleCenter, true);
            label.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
            return fill;
        }

        /// <summary>
        /// Kullanıcı (5.12): "karakter UI'ları WoW tarzı çerçeveli olsun". Ana hikâyedeki süslü altın kahraman çerçevesi
        /// (Resources/UI/HeroFrame, 1774x887): solda canlı 3D portre halkası, sağda can + kaynak yuvaları, altta ince rütbe çubuğu.
        /// Rakip için çerçeve aynalanır (portre sağda); yazılar aynalanmaz. Görsel yoksa eski düz çerçeve.
        /// </summary>
        static readonly string[] RankFrameKeys = { "novice", "combatant", "gladiator", "merciless", "vengeful", "relentless", "wrathful" };
        /// <summary>Lige özel portre halkası (ChatGPT); yoksa null.</summary>
        public static Texture2D RankFrame(int rankIdx) => Resources.Load<Texture2D>("Arena/RankFrames/rank_frame_" + RankFrameKeys[Mathf.Clamp(rankIdx, 0, RankFrameKeys.Length - 1)]);

        void Frame(Vector2 anchor, Vector2 pos, ArenaFighter f, Color nameCol, out Text name, out Image hpF, out Text hp, out Image resF, out Text res, out ArenaBuffRow buffs)
        {
            bool right = anchor.x > 0.5f;
            // 3.12: ChatGPT ile yeniden çizilen birim çerçevesi (HeroFrame2: aynı 1774x887 tuval, yuvalar ölçüldü); yoksa eskisi
            var art2 = Resources.Load<Texture2D>("UI/HeroFrame2");
            bool v2 = art2 != null;
            // Arena159 (kullanıcı: "rank yazıyla değil, her lige özel çerçeve"): portre halkası lige göre değişir (ChatGPT,
            // Arena/RankFrames/rank_frame_{lig}.png); HeroFrame3 = HeroFrame2'nin sabit altın halkası silinmiş hâli
            int rating0 = f.isPlayer ? ArenaSave.Data.rating : m.enemyRating;
            var ring = v2 ? RankFrame(ArenaRanks.IndexOf(rating0)) : null;
            var art3 = ring != null ? Resources.Load<Texture2D>("UI/HeroFrame3") : null;
            if (art3 != null) art2 = art3; else ring = null;
            var art = v2 ? art2 : Resources.Load<Texture2D>("UI/HeroFrame");
            var fr = R(hud, "cerceve", anchor, new Vector2(right ? -345 : 345, -170), new Vector2(660, 330));
            UISkin.Img(R(fr, "hale", Mid, Vector2.zero, new Vector2(820, 440)), UISkin.Soft, new Color(0, 0, 0, 0.5f)).raycastTarget = false;
            const float W = 1774f, H = 887f;
            RectTransform N(string n, Transform par, float x0, float y0, float x1, float y1)
            {
                if (right) { float a0 = W - x1, a1 = W - x0; x0 = a0; x1 = a1; }
                var rt = UISkin.Stretch(n, par);
                rt.anchorMin = new Vector2(x0 / W, 1 - y1 / H); rt.anchorMax = new Vector2(x1 / W, 1 - y0 / H);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                return rt;
            }
            Image Bar(string n, float x0, float y0, float x1, float y1, Color c, out Text label, int fs, string kit = null)
            {
                var bg = N(n, fr, x0, y0, x1, y1);
                UISkin.Img(bg, UISkin.Bar, new Color(0.02f, 0.02f, 0.04f, 0.92f));
                var fi = UISkin.Stretch("dolum", bg, 2).gameObject.AddComponent<Image>();
                // 3.12: ChatGPT kit dolgusu (parlak, dokulu); yoksa düz renk
                var ks = kit != null ? Kit(kit, Vector4.zero) : null;
                fi.sprite = ks != null ? ks : UISkin.Bar; fi.type = Image.Type.Filled; fi.fillMethod = Image.FillMethod.Horizontal;
                fi.fillOrigin = right ? (int)Image.OriginHorizontal.Right : (int)Image.OriginHorizontal.Left;
                fi.color = ks != null ? Color.white : c; fi.raycastTarget = false;
                if (ks == null) { var gl = UISkin.Img(fi.transform, UISkin.Bar, new Color(1, 1, 1, 0.18f)); gl.rectTransform.anchorMin = new Vector2(0, 0.55f); gl.raycastTarget = false; }
                label = fs > 0 ? T(bg, "", fs, Color.white, TextAnchor.MiddleCenter, true) : null;
                if (label != null) Fancy(label, false);
                return fi;
            }
            // Portre: canlı 3D (karakter Idle'da nefes alır)
            var por = v2 ? N("portre", fr, 178, 185, 597, 621) : N("portre", fr, 120, 205, 580, 665);
            var mask = UISkin.Img(por, UISkin.Round, new Color(0.05f, 0.045f, 0.07f)); mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var pv = ArenaModelPreview.CreatePortrait(f.champ, f.isPlayer ? ArenaShop.Equipped(ChampInfo.Key(f.champ)) : null, f.isPlayer ? 10f : 11f, 256, right);
            if (pv != null && pv.rt != null)
            {
                var praw = UISkin.Stretch("canliPortre", mask.transform, 0).gameObject.AddComponent<RawImage>();
                praw.texture = pv.rt; praw.raycastTarget = false;
                fr.gameObject.AddComponent<PreviewOwner>().preview = pv;
            }
            else UISkin.Img(UISkin.Stretch("amblem", mask.transform, 6), UISkin.AbilityIcon(ChampInfo.IconId(f.champ), ChampInfo.IconColor(f.champ)), Color.white);
            // Çubuklar (çerçevenin altında kalır: çerçeve görseli üstte)
            var resCol = ChampInfo.ResourceColor(f.champ);
            hpF = v2 ? Bar("can", 650, 296, 1616, 435, KS.Hex("2fbf4d"), out hp, 24, "fill_green") : Bar("can", 690, 312, 1655, 408, KS.Hex("2fbf4d"), out hp, 22, "fill_green");
            string resKit = f.champ switch { Champion.Rogue => "fill_yellow", Champion.Warrior => "fill_red", Champion.Hunter => "fill_orange", _ => "fill_blue" };
            resF = v2 ? Bar("kaynak", 650, 457, 1616, 556, resCol, out res, 19, resKit) : Bar("kaynak", 690, 474, 1655, 573, resCol, out res, 18, resKit);
            int rating = f.isPlayer ? ArenaSave.Data.rating : m.enemyRating;
            var rk = ArenaRanks.Of(rating);
            var rkBar = v2 ? Bar("rutbe", 640, 582, 1562, 613, rk.color, out _, 0) : Bar("rutbe", 822, 628, 1595, 655, rk.color, out _, 0); rkBar.fillAmount = 1f;
            // Süslü çerçeve görseli (rakipte aynalı)
            if (art != null)
            {
                var ai = UISkin.Stretch("sus", fr).gameObject.AddComponent<Image>();
                ai.sprite = Sprite.Create(art, new Rect(0, 0, art.width, art.height), new Vector2(0.5f, 0.5f));
                ai.raycastTarget = false;
                if (right) ai.rectTransform.localScale = new Vector3(-1, 1, 1);
            }
            // Lig halkası: portrenin ortasına oturur (iç boşluk portreden %3 küçük → kenarı örter); fareyle lig adı
            if (ring != null)
            {
                const float pcx = (178f + 597f) * 0.5f, pcy = (185f + 621f) * 0.5f, pr = 213.75f, hole = 0.5276f;
                float hh = pr * 0.97f / hole;
                var rr = N("ligHalkasi", fr, pcx - hh, pcy - hh, pcx + hh, pcy + hh);
                var ri = rr.gameObject.AddComponent<Image>();
                ri.sprite = Sprite.Create(ring, new Rect(0, 0, ring.width, ring.height), new Vector2(0.5f, 0.5f));
                ri.raycastTarget = true;
                if (right) rr.localScale = new Vector3(-1, 1, 1);   // rakipte aynalı (süsler simetrik)
                var rkTip = new WowItem(rk.name, rk.color).L((f.isPlayer ? "Your" : "Their") + " arena league", null, WowKit.Yellow).L("Personal rating " + rating);
                rr.gameObject.AddComponent<WowTipTrigger>().item = rkTip;
            }
            // Sınıf amblemi rozeti (portre halkasının üst köşesi)
            var em = v2 ? N("amblem", fr, 500, 150, 630, 280) : N("amblem", fr, 470, 130, 610, 270);
            UISkin.Img(em, UISkin.AbilityIcon(ChampInfo.IconId(f.champ), ChampInfo.IconColor(f.champ)), Color.white);
            UISkin.Img(UISkin.Stretch("h", em, -3), UISkin.Ring, ChampInfo.ClassColor(f.champ));
            // İsim (üst süs bandının üstünde)
            name = T(v2 ? N("ad", fr, 700, 160, 1400, 262) : N("ad", fr, 720, 150, 1640, 290), f.displayName, 30, nameCol, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, true);
            Fancy(name, true);
            // Rütbe yazısı (portrenin altında) — lig halkası varsa yok (lig çerçeveden okunur)
            if (ring == null)
            {
                var rt2 = T(v2 ? N("rutbeYazi", fr, 120, 630, 660, 720) : N("rutbeYazi", fr, 60, 700, 640, 800), rk.name, 20, rk.color, TextAnchor.MiddleCenter, true);
                Fancy(rt2, false);
            }
            // Bufflar (çubukların altında)
            // Bufflar: WoW simge satırı (çubukların altında; rakipte sağdan sola)
            buffs = (v2 ? N("b", fr, 660, 630, 1660, 740) : N("b", fr, 700, 690, 1700, 800)).gameObject.AddComponent<ArenaBuffRow>();
            buffs.rightToLeft = right;
        }

        /// <summary>Yapay durmasın (kullanıcı 5.12): başlıklarda koyu kontur + yumuşak gölge + üstten alta altın geçiş; gövde yazısında ince kontur + gölge.</summary>
        static void Fancy(Text t, bool title)
        {
            if (t == null) return;
            var o = t.gameObject.GetComponent<Outline>() ?? t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.95f); o.effectDistance = title ? new Vector2(2.2f, -2.2f) : new Vector2(1.4f, -1.4f);
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.6f); sh.effectDistance = title ? new Vector2(3f, -4f) : new Vector2(2f, -2.5f);
            if (title && t.GetComponent<UIGoldGradient>() == null) t.gameObject.AddComponent<UIGoldGradient>();
        }

        // ---- 3.12: ChatGPT yazı görselleri
        static Sprite TxtArt(string n) => UISkin.WowPart("kit_txt_" + n, Vector4.zero);
        static Sprite DigArt(char d) => UISkin.WowPart("kit_dig_" + d, Vector4.zero);
        /// <summary>Sprite'ları yan yana, verilen yükseklikte ortalı dizer (aralarına boşluk).</summary>
        static void ArtRow(RectTransform p, List<(Sprite sp, float h)> parts, float y, float gap)
        {
            float tw = 0f; foreach (var (sp, h) in parts) tw += sp.rect.width * h / sp.rect.height;
            tw += gap * Mathf.Max(0, parts.Count - 1);
            float x = -tw * 0.5f;
            foreach (var (sp, h) in parts)
            {
                float w = sp.rect.width * h / sp.rect.height;
                var im = UISkin.Img(R(p, "yazi", Mid, new Vector2(x + w * 0.5f, y), new Vector2(w, h)), sp, Color.white);
                im.raycastTarget = false; x += w + gap;
            }
        }
        static bool Digits(string num, float h, List<(Sprite, float)> into)
        {
            foreach (char c in num) { var d = DigArt(c); if (d == null) return false; into.Add((d, h)); }
            return true;
        }
        /// <summary>ArenaMatch pankart metnini ChatGPT yazı görsellerine çevirir; skor gibi ek bilgi alt satıra (sub) düşer.</summary>
        static bool BannerArt(RectTransform rt, string text, out string sub)
        {
            sub = null;
            var parts = new List<(Sprite, float)>();
            string up = text.Trim().ToUpperInvariant();
            string rest = null;
            if (up.StartsWith("ROUND WON") || up.StartsWith("ROUND LOST"))
            {
                var sp = TxtArt(up.StartsWith("ROUND WON") ? "won" : "lost"); if (sp == null) return false;
                parts.Add((sp, 120f)); rest = text.Trim().Substring(up.StartsWith("ROUND WON") ? 9 : 10).Trim();
            }
            else if (up.StartsWith("ROUND "))
            {
                var sp = TxtArt("round"); if (sp == null) return false;
                string tail = up.Substring(6).Trim(); int k = 0; while (k < tail.Length && char.IsDigit(tail[k])) k++;
                if (k == 0) return false;
                parts.Add((sp, 120f)); if (!Digits(tail.Substring(0, k), 116f, parts)) return false;
                rest = tail.Substring(k).Trim();
            }
            else if (up == "FIGHT!") { var sp = TxtArt("fight"); if (sp == null) return false; parts.Add((sp, 160f)); }
            else if (up.StartsWith("THE BARRIER FALLS")) { var sp = TxtArt("barrier"); if (sp == null) return false; parts.Add((sp, 104f)); }
            else if (up.Length > 0 && up.Length <= 2 && char.IsDigit(up[0])) { if (!Digits(up, 150f, parts)) return false; }
            else return false;
            ArtRow(rt, parts, 0f, 34f);
            if (!string.IsNullOrEmpty(rest)) sub = rest.Replace("(time)", "· Time ·").Trim();
            return true;
        }

        RectTransform cdArt;
        public void SetCountdown(int n)
        {
            if (!countdown) return;
            // 3.12: rakamlar ChatGPT görseli; yoksa eski yazı
            if (cdArt == null) { cdArt = R(countdown.transform.parent, "geriSayimArt", Mid, ((RectTransform)countdown.transform).anchoredPosition, new Vector2(900, 180)); }
            foreach (Transform c in cdArt) Destroy(c.gameObject);
            var digs = new List<(Sprite, float)>();
            if (n > 0 && Digits(n.ToString(), n <= 5 ? 170f : 120f, digs))
            {
                countdown.text = "";
                ArtRow(cdArt, digs, 0f, 10f);
                StartCoroutine(Pulse(cdArt));
                return;
            }
            countdown.text = n > 0 ? n.ToString() : "";
            countdown.fontSize = n <= 5 ? 170 : 120;
            if (n > 0) StartCoroutine(Pulse(countdown.transform));
        }

        IEnumerator Pulse(Transform t)
        {
            for (float k = 0; k < 1f; k += Time.unscaledDeltaTime / 0.35f)
            {
                if (t == null) yield break;
                t.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, KS.EaseInOut(k));
                yield return null;
            }
            if (t != null) t.localScale = Vector3.one;
        }

        /// <summary>Buff/debuff listesi (simge dosyaları: Resources/Arena/Icons/{buff_*,debuff_*,ab_*}.png).</summary>
        static void Buffs(ArenaFighter f, bool viewerIsOwner, bool prep, List<ArenaBuff> l)
        {
            l.Clear();
            Color good = KS.Hex("abd473");
            if (prep) l.Add(new ArenaBuff("buff_prep", "light", KS.Hex("b9e4ff"), "Arena Preparation", "Abilities that prepare for battle can be used. The gates open soon."));
            if (f.classBuff)
            {
                if (f.IsRogue) l.Add(new ArenaBuff("buff_venom", "shadow", KS.Hex("7dff6a"), ArenaFighter.ClassBuffName(f.champ), ArenaFighter.ClassBuffDesc(f.champ)));
                else if (f.IsWarrior) l.Add(new ArenaBuff("buff_lionheart", "ulti", KS.Hex("ff9a4a"), ArenaFighter.ClassBuffName(f.champ), ArenaFighter.ClassBuffDesc(f.champ) + (f.SlowImmune ? " Immune to slows." : ""), -1f, f.furyStacks));
                else if (f.IsHunter) l.Add(new ArenaBuff("buff_keeneye", "light", good, ArenaFighter.ClassBuffName(f.champ), ArenaFighter.ClassBuffDesc(f.champ)));
                else l.Add(new ArenaBuff("buff_pact", "shadow", KS.Hex("b8a6ff"), ArenaFighter.ClassBuffName(f.champ), ArenaFighter.ClassBuffDesc(f.champ)));
            }
            if (f.bruteMight) l.Add(new ArenaBuff("buff_might", "ulti", KS.Hex("ffd36b"), "Brute's Might", "Damage increased by 10%.", f.mightT));
            if (f.enrageT > 0f) l.Add(new ArenaBuff("buff_enrage", "ulti", ArenaFighter.EnrageColor, "Enrage", "Damage increased by 15%.", f.enrageT));
            if (f.lockLoad) l.Add(new ArenaBuff("buff_lockload", "light", ArenaFighter.ProcColor, "Lock and Load", "Your next Aimed Shot is instant."));
            if (f.nightfall) l.Add(new ArenaBuff("buff_nightfall", "shadow", KS.Hex("b77bff"), "Nightfall", "Your next Shadow Bolt is instant."));
            if (f.shoutT > 0) l.Add(new ArenaBuff("ab_shout", "ulti", KS.Hex("ff6a4a"), "Battle Shout", "Damage increased by 10%.", f.shoutT));
            if (f.unit.absorb > 0f) l.Add(new ArenaBuff("ab_ward", "ulti", KS.Hex("e8e0ff"), "Bone Ward", "Absorbs " + Mathf.CeilToInt(f.unit.absorb) + " damage."));
            if (f.sightT > 0) l.Add(new ArenaBuff("buff_moonsight", "light", KS.Hex("a6c0ff"), "Moon Sight", "Stealthed enemies are revealed to you.", f.sightT));
            if (f.unit.stealthed && viewerIsOwner) l.Add(new ArenaBuff("ab_stealth", "shadow", KS.Hex("8fb8ff"), "Stealth", "You are hidden. Your next attack from stealth is empowered."));
            // Debufflar (kırmızı kenar)
            if (f.unit.stunTime > 0) l.Add(new ArenaBuff("debuff_stun", "light", KS.Hex("fff07a"), "Stunned", "Cannot move, attack or cast.", f.unit.stunTime, 0, true));
            if (f.fearT > 0f) l.Add(new ArenaBuff("debuff_fear", "shadow", KS.Hex("d070ff"), "Feared", "Running in fear. Direct damage breaks the effect.", f.fearT, 0, true));
            if (f.rootT > 0f) l.Add(new ArenaBuff("debuff_frozen", "spin", KS.Hex("8fe8ff"), "Frozen", "Rooted in place. Attacks and spells still work.", f.rootT, 0, true));
            if (f.silenceT > 0f) l.Add(new ArenaBuff("debuff_locked", "light", KS.Hex("9fd0ff"), "Locked Out", "Cannot cast spells.", f.silenceT, 0, true));
            if (f.dustT > 0) l.Add(new ArenaBuff("ab_dust", "shadow", KS.Hex("cfe8ff"), "Disoriented", "Blinded by moon dust. Any damage breaks the effect.", f.dustT, 0, true));
            if (f.slowT > 0 && !f.SlowImmune) l.Add(new ArenaBuff("debuff_slow", "spin", KS.Hex("9ad0ff"), "Crippled", "Movement speed reduced by " + Mathf.RoundToInt(f.slowPct * 100f) + "%.", f.slowT, 0, true));
            if (f.woundT > 0) l.Add(new ArenaBuff("debuff_wound", "attack", KS.Hex("ff4a3a"), "Mortal Wound", "Healing received reduced by 50%.", f.woundT, 0, true));
            if (f.revealedT > 0) l.Add(new ArenaBuff("debuff_revealed", "light", KS.Hex("ff6a4a"), "Revealed", "Cannot stealth.", f.revealedT, 0, true));
        }

        /// <summary>Bot yakın çekimleri: HUD gizle/göster.</summary>
        public void SetHudVisible(bool v)
        {
            if (hud != null) hud.gameObject.SetActive(v);
            // Yakın çekimde duyuru/raid yazıları da kareyi kapatmasın: bütün kök tuval
            var cv = hud != null ? hud.GetComponentInParent<Canvas>() : null;
            if (cv != null) cv.rootCanvas.enabled = v;
        }

        void OnEscape()
        {
            if (ArenaGameMenu.Open != null) { ArenaGameMenu.Open.Back(); return; }
            if (ArenaCharacterSheet.Open != null) { ArenaCharacterSheet.Open.Close(); return; }
            if (ArenaMarket.TryClose()) return;
            if (ArenaBag.Open != null) { ArenaBag.Open.Close(); return; }
            if (inspected != null) { CloseInspect(); return; }
            var ph = m.phase;
            if (ph == ArenaMatch.Phase.Lobby || ph == ArenaMatch.Phase.Prep || ph == ArenaMatch.Phase.Fight || ph == ArenaMatch.Phase.RoundOver)
                ArenaGameMenu.Toggle(screen, m);
        }

        public void ToggleBag() => ArenaBag.Toggle(screen, () => { if (m.phase == ArenaMatch.Phase.Lobby) ShowLobby(); });

        void Update()
        {
            // Arena158: Esc tek yerde — açık pencere varsa onu kapatır, yoksa WoW oyun menüsünü açar/kapatır
            if (Input.GetKeyDown(KeyCode.Escape)) OnEscape();
            if (hud.gameObject.activeSelf && m.player != null && m.enemy != null) UpdateHUD();
            UpdateInspect();
            // WoW kısayolları: C karakter penceresi (lobide ve maçta), B çanta (lobide; maçta B sınıf buff'ı → çanta HUD düğmesinden ya da Shift+B)
            bool inMatch = m.phase == ArenaMatch.Phase.Prep || m.phase == ArenaMatch.Phase.Fight;
            if ((m.phase == ArenaMatch.Phase.Lobby && lobbyRoot != null) || inMatch)
            {
                var champ = inMatch && m.player != null ? m.player.champ : ChampInfo.FromKey(ArenaSave.Data.champion);
                if (Input.GetKeyDown(KeyCode.C)) ArenaCharacterSheet.Toggle(screen, champ);
                bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                if (Input.GetKeyDown(KeyCode.B) && (m.phase == ArenaMatch.Phase.Lobby || shift)) ToggleBag();
            }
            UpdateBars();
            if (toastT > 0f) { toastT -= Time.unscaledDeltaTime; if (toast) toast.color = new Color(toast.color.r, toast.color.g, toast.color.b, Mathf.Clamp01(toastT / 0.6f)); if (toastT <= 0f && toast) Destroy(toast.transform.parent.gameObject); }
        }

        void UpdateHUD()
        {
            var p = m.player; var e = m.enemy;
            score.text = "ROUND " + m.Round + "   <color=#8fe07a>" + m.PlayerWins + "</color> <size=36>:</size> <color=#ff8a7a>" + m.EnemyWins + "</color>";
            if (scoreGroup != null)
            {
                if (m.Round != scoreShownRound) { scoreShownRound = m.Round; scoreT = 0f; }
                scoreT += Time.unscaledDeltaTime;
                scoreGroup.alpha = 1f - Mathf.Clamp01((scoreT - 5f) / 0.6f);
            }
            string clock;
            if (m.phase == ArenaMatch.Phase.Prep) { int g = Mathf.Max(1, Mathf.CeilToInt(m.PrepLength - m.PrepElapsed)); timer.text = "Gates open in " + g; clock = "Gates " + g; }
            else
            {
                float left = Mathf.Max(0f, ArenaMatch.RoundLimit - m.FightTime);
                clock = Mathf.FloorToInt(left / 60f) + ":" + Mathf.FloorToInt(left % 60f).ToString("00");
                timer.text = m.FightOn && !m.BarrierOpen ? "Slay your Guardian to lower the barrier" : clock;
            }
            if (liveCg != null)
            {
                liveCg.alpha = scoreGroup != null ? 1f - scoreGroup.alpha : 0f;
                liveTxt.text = "<color=#8fe07a>" + m.PlayerWins + "</color> : <color=#ff8a7a>" + m.EnemyWins + "</color>   <color=#e8dcc0>·</color>   " + clock;
            }

            pHpF.fillAmount = p.unit.hp / p.unit.maxHp; pHp.text = Mathf.CeilToInt(p.unit.hp) + " / " + p.unit.maxHp.ToString("0");
            pResF.fillAmount = p.resource / p.maxResource; pRes.text = p.ResourceName + " " + Mathf.FloorToInt(p.resource);
            if (briefingBuff) briefingBuff.text = p.classBuff ? ArenaFighter.ClassBuffName(p.champ) + " is active." : "Apply " + ArenaFighter.ClassBuffName(p.champ) + " before the gates open (B).";
            if (briefingBuff) briefingBuff.color = p.classBuff ? WowKit.Uncommon : KS.Hex("ffb02e");
            bool prep = m.phase == ArenaMatch.Phase.Prep;
            Buffs(p, true, prep, buffList); pBuffs.Set(buffList);
            UpdateCast(pCast, p); UpdateCast(eCast, e);
            UpdateLoC(p);
            if (miniMap) miniMap.gameObject.SetActive(inspected == null);
            bool hidden = e.unit.stealthed;
            eHpF.fillAmount = e.unit.hp / e.unit.maxHp; eHp.text = hidden ? "Hidden" : Mathf.CeilToInt(e.unit.hp) + " / " + e.unit.maxHp.ToString("0");
            eHpF.color = hidden ? new Color(0.3f, 0.35f, 0.5f) : (eHpF.sprite != UISkin.Square ? Color.white : KS.Hex("3fbf4a"));
            eResF.fillAmount = e.resource / e.maxResource; eRes.text = e.ResourceName;
            Buffs(e, false, prep, buffList); eBuffs.Set(buffList);
            half.text = p.bruteMight ? "Brute's Might: " + Mathf.CeilToInt(p.mightT) + " s" : "";

            if (autoGlow != null)
            {
                // Kullanıcı (3.12): "saldırırken yanıp sönsün, combat dışında normal dursun" — WoW: saldırı simgesi savaşta yanıp söner
                bool on = p.AutoAttackOn, swinging = on && p.target != null && p.InCombat;
                float hit = Mathf.Clamp01(1f - (Time.time - p.lastSwingT) / 0.35f);   // her vuruşta kısa parlama
                float blink = swinging ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f) : 0f;
                autoGlow.color = new Color(1f, 0.78f, 0.3f, swinging ? 0.25f + 0.45f * blink + 0.3f * hit : 0f);
                autoIcon.color = !on ? new Color(0.62f, 0.62f, 0.62f) : swinging ? Color.Lerp(new Color(1f, 0.9f, 0.7f), Color.white, blink) : Color.white;
                autoLbl.text = on ? "Auto Attack: ON" : "Auto Attack";
            }
            if (trinketCd != null)
            {
                trinketCd.fillAmount = p.trinketCd > 0f ? p.trinketCd / ArenaFighter.TrinketCooldown : 0f;
                trinketCdt.text = CdText(p.trinketCd);
                bool can = m.FightOn && p.TrinketReady && p.TrinketUseful;   // kontrol kaybındayken hazır madalyon parlar (WoW'daki "kullan" ışığı)
                trinketIcon.color = p.TrinketReady ? Color.white : new Color(0.55f, 0.55f, 0.6f);
                trinketGlow.color = new Color(1f, 0.85f, 0.4f, can ? 0.35f + 0.35f * Mathf.Sin(Time.unscaledTime * 9f) : 0f);
                eTrinketCd.fillAmount = e.trinketCd > 0f ? e.trinketCd / ArenaFighter.TrinketCooldown : 0f;
                eTrinketCdt.text = CdText(e.trinketCd);
                eTrinketIcon.color = e.TrinketReady ? Color.white : new Color(0.55f, 0.55f, 0.6f);
            }
            bool sbar = p.StealthBarActive;
            for (int i = 0; i < slots.Count && i < p.abilities.Length; i++)
            {
                var a = p.abilities[i]; var s = slots[i];
                if (i < slotRts.Count)
                {
                    bool show = a.stealthOnly ? sbar : !(sbar && StealthCovers(p, a));
                    if (slotRts[i].gameObject.activeSelf != show) slotRts[i].gameObject.SetActive(show);
                }
                s.cd.fillAmount = a.cd > 0 ? a.cd / a.cooldown : 0f;
                s.cdText.text = a.cd > 0.05f ? (a.cd >= 1f ? Mathf.CeilToInt(a.cd).ToString() : a.cd.ToString("0.0")) : "";
                bool usable = (m.FightOn || a.prepOk) && p.resource >= a.cost;
                s.frame.color = usable ? Color.white : new Color(0.45f, 0.45f, 0.5f);
                if (a.id == "stealth" && p.unit.stealthed) s.frame.color = new Color(0.6f, 0.8f, 1f);
                if (p.ProcReady(a.id)) s.frame.color = Color.Lerp(Color.white, ArenaFighter.ProcColor, 0.45f + 0.45f * Mathf.Sin(Time.unscaledTime * 8f));   // 4.12: WoW tetik parıltısı
            }
            if (buffBtn) buffBtn.gameObject.SetActive(m.phase == ArenaMatch.Phase.Prep && !p.classBuff && inspected == null);
            if (buffGlow != null && buffBtn != null && buffBtn.gameObject.activeSelf) { var gc = buffGlow.color; gc.a = 0.4f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f); buffGlow.color = gc; }
            if (inspectBtn) inspectBtn.gameObject.SetActive(m.phase == ArenaMatch.Phase.Prep && inspected == null);
            if (m.phase != ArenaMatch.Phase.Prep && countdown.text != "" && m.phase != ArenaMatch.Phase.Loading) countdown.text = "";
            if (cdArt != null && m.phase != ArenaMatch.Phase.Prep && m.phase != ArenaMatch.Phase.Loading && cdArt.childCount > 0) foreach (Transform c in cdArt) Destroy(c.gameObject);
        }

        readonly List<RectTransform> slotRts = new List<RectTransform>();
        static string CdText(float cd) => cd > 0.05f ? (cd >= 100f ? Mathf.CeilToInt(cd / 60f) + "m" : cd >= 1f ? Mathf.CeilToInt(cd).ToString() : cd.ToString("0.0")) : "";
        static bool StealthCovers(ArenaFighter p, ArenaAbility a)
        {
            foreach (var o in p.abilities) if (o.stealthOnly && o.k1 == a.k1) return true;
            return false;
        }

        // ------------------------------------------------------------------ İnceleme (WoW karakter görüntüleyici)
        RectTransform inspectBtn, inspectPanel;
        ArenaFighter inspected;
        public bool Inspecting => inspected != null;

        /// <summary>Bekleme odasında: kamera karaktere yaklaşır, karakter silahlarıyla duruş pozuna geçer, sağda detay paneli.</summary>
        public void ToggleInspect(ArenaFighter f)
        {
            if (inspected != null && (f == null || f == inspected)) { CloseInspect(); return; }
            if (f == null || m.phase != ArenaMatch.Phase.Prep) return;
            if (!f.isPlayer && f.unit.stealthed) { Toast("Your opponent is hidden in the shadows.", new Color(0.7f, 0.8f, 1f)); return; }
            if (inspected != null) inspected.SetInspect(false);
            inspected = f;
            if (briefing) briefing.gameObject.SetActive(false);
            f.SetInspect(true);
            AudioFX.Play("equip", 0.5f, 0);
            // Kamera: karakter odanın geniş tarafına (doğuya) döner, kamera önünden yakın çekim yapar. Eskiden kapıya bakıyordu,
            // kamera kapı/parmaklık ile karakter arasına düşüp karakteri göstermiyordu. Karakter ekranın solunda (sağda panel).
            float h = f.unit.hpBarHeight;
            f.transform.rotation = Quaternion.LookRotation(Vector3.right);
            float dist = f.IsRogue ? 3.0f : f.IsWarrior ? 4.2f : 3.6f;
            var chest = f.unit.Pos + Vector3.up * h * 0.5f;
            var look = chest + Vector3.forward * (f.IsRogue ? 0.7f : f.IsWarrior ? 1.0f : 0.85f);   // bakış biraz sağda → karakter solda
            var to = chest + Vector3.right * dist + Vector3.up * h * 0.08f;
            var from = to + Vector3.right * 1.2f + Vector3.up * 0.9f;
            ArenaCamera.I?.Inspect(from, to, look);
            BuildInspectPanel(f);
        }

        public void CloseInspect()
        {
            if (inspected == null) return;
            inspected.SetInspect(false);
            inspected = null;
            if (briefing) briefing.gameObject.SetActive(true);
            if (inspectPanel) Destroy(inspectPanel.gameObject);
            WowTooltip.Hide();
            if (m.player != null) ArenaCamera.I?.Follow(m.player.transform, true);
        }

        void UpdateInspect()
        {
            if (m.phase == ArenaMatch.Phase.Prep && m.player != null && Input.GetKeyDown(KeyCode.I)) ToggleInspect(inspected != null ? inspected : m.player);
            if (inspected == null) return;
            if (m.phase != ArenaMatch.Phase.Prep || inspected == null || inspected.unit == null) { CloseInspect(); return; }
            // Fareyle sürükleyerek ya da A/D ile karakteri döndür
            bool overUI = UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            float turn = 0f;
            if (Input.GetMouseButton(0) && !overUI) turn -= Input.GetAxis("Mouse X") * 9f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) turn += 140f * Time.unscaledDeltaTime;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) turn -= 140f * Time.unscaledDeltaTime;
            if (Mathf.Abs(turn) > 0.001f) inspected.transform.Rotate(0, turn, 0, Space.World);
        }

        void BuildInspectPanel(ArenaFighter f)
        {
            if (inspectPanel) Destroy(inspectPanel.gameObject);
            WowTooltip.Hide();
            var d = ArenaSave.Data;
            bool mine = f.isPlayer;
            // WoW "Inspect" penceresi: sağda taş pencere; model dünyada (kamera yakın çekim), burada ekipman + bilgiler
            var p = WowKit.Window(overlay, "Inceleme", new Vector2(1, 0.5f), new Vector2(-330, -20), new Vector2(580, 740), f.displayName, CloseInspect);
            inspectPanel = p;
            int rating = mine ? d.rating : m.enemyRating;
            var rk = ArenaRanks.Of(rating);
            WowKit.Label(p, "sinif", new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(520, 30),
                ("<color=#" + ChampInfo.ClassHex(f.champ) + ">" + ChampInfo.Class(f.champ) + "</color>") + "  ·  <color=#" + ColorUtility.ToHtmlStringRGB(rk.color) + ">" + rk.name + "</color>  " + rating, 22, UISkin.Parchment, TextAnchor.MiddleCenter);

            // Silah(lar)
            WowKit.Section(p, new Vector2(0.5f, 1), new Vector2(0, -122), 500, "Weapon");
            var w = f.weapon;
            var wic = WeaponIcon(ChampInfo.Key(f.champ), w);
            Color wq = w != null ? WowKit.Legendary : WowKit.Epic;
            float wy = -205;
            if (f.IsRogue)
            {
                WowKit.ItemSlot(p, "ana", new Vector2(0.5f, 1), new Vector2(-200, wy), 82, wic, wq, ArenaGear.Weapon(f.champ, w, false));
                WowKit.ItemSlot(p, "yan", new Vector2(0.5f, 1), new Vector2(-98, wy), 82, wic, wq, ArenaGear.Weapon(f.champ, w, true));
            }
            else WowKit.ItemSlot(p, "iki", new Vector2(0.5f, 1), new Vector2(-150, wy), 82, wic, wq, ArenaGear.Weapon(f.champ, w));
            WowKit.Label(p, "wn", new Vector2(0.5f, 1), new Vector2(110, wy + 18), new Vector2(300, 34), w != null ? w.name : ChampInfo.DefaultWeapon(f.champ), 24, wq, TextAnchor.MiddleLeft, true);
            WowKit.Label(p, "wt", new Vector2(0.5f, 1), new Vector2(110, wy - 16), new Vector2(300, 28), ChampInfo.WeaponType(f.champ), 18, Dim, TextAnchor.MiddleLeft);

            // Sınıf buff'ı
            WowKit.Section(p, new Vector2(0.5f, 1), new Vector2(0, -290), 500, "Class Buff");
            WowKit.Label(p, "bb", new Vector2(0.5f, 1), new Vector2(0, -326), new Vector2(500, 30), ArenaFighter.ClassBuffName(f.champ) + (f.classBuff ? "  <color=#1eff00>(active)</color>" : "  <color=#9d9d9d>(not applied)</color>"), 22, f.IsRogue ? new Color(0.6f, 1f, 0.5f) : new Color(1f, 0.65f, 0.35f), TextAnchor.MiddleLeft, true);
            WowKit.Label(p, "bd", new Vector2(0.5f, 1), new Vector2(0, -368), new Vector2(500, 50), ArenaFighter.ClassBuffDesc(f.champ), 18, WowKit.Yellow, TextAnchor.UpperLeft);

            // Özet istatistik
            WowKit.Section(p, new Vector2(0.5f, 1), new Vector2(0, -425), 500, "Stats");
            var u = f.unit;
            string[] stats =
            {
                "Health", u.maxHp.ToString("N0"), "Armor", u.armor.ToString("0"),
                "Damage", Mathf.RoundToInt(f.baseDamage * (1f + (w != null ? w.dmgPct : 0f))).ToString(), "Critical", Mathf.RoundToInt(u.critChance * 100) + "%",
            };
            for (int i = 0; i < stats.Length / 2; i++)
            {
                float x = i % 2 == 0 ? -125 : 125, y = -462 - (i / 2) * 34;
                WowKit.Label(p, "sk" + i, new Vector2(0.5f, 1), new Vector2(x - 40, y), new Vector2(160, 30), stats[i * 2], 20, KS.Hex("ffd100"), TextAnchor.MiddleLeft);
                WowKit.Label(p, "sv" + i, new Vector2(0.5f, 1), new Vector2(x + 60, y), new Vector2(120, 30), stats[i * 2 + 1], 20, Color.white, TextAnchor.MiddleRight);
            }
            WowKit.Label(p, "ipucu", new Vector2(0.5f, 0), new Vector2(0, 104), new Vector2(520, 24), "Drag or A/D to rotate  ·  hover the weapon for details", 16, Dim, TextAnchor.MiddleCenter);
            Btn(p, mine ? "Opponent" : "You", new Vector2(0.5f, 0), new Vector2(-125, 56), new Vector2(220, 62), () => ToggleInspect(mine ? m.enemy : m.player), 24);
            Btn(p, "Close (I)", new Vector2(0.5f, 0), new Vector2(125, 56), new Vector2(220, 62), CloseInspect, 24);
        }

        // ------------------------------------------------------------------ Kafa üstü can barları
        class OverBar { public RectTransform rt, frame, inner; public Image fill, frameImg; public Text name; }
        readonly List<OverBar> barPool = new List<OverBar>();

        void UpdateBars()
        {
            int n = 0;
            var cam = CameraRig.I != null ? CameraRig.I.cam : null;
            bool show = cam != null && (m.phase == ArenaMatch.Phase.Prep || m.phase == ArenaMatch.Phase.Fight || m.phase == ArenaMatch.Phase.RoundOver);
            if (show)
                foreach (var u in Unit.All)
                {
                    if (u == null || u.Dead || !u.isActiveAndEnabled) continue;
                    if (u.stealthed && u.team != Team.Player && !(m.player != null && m.player.sightT > 0f)) continue;   // gizli rakip görünmez (Moon Sight hariç)
                    var sp = cam.WorldToScreenPoint(u.Pos + Vector3.up * (u.hpBarHeight + 0.35f));
                    if (sp.z < 0f) continue;
                    if (n >= barPool.Count)
                    {
                        var rt = UISkin.Rect("bar", bars, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 14));
                        var ob = new OverBar { rt = rt };
                        // 3.12: ChatGPT ince altın kafa üstü bar çerçevesi (kit_hpbar_small 1708x96: uçlarda mavi taş, oluk x 90..1618, y 33..61)
                        var hb = Kit("hpbar_small", new Vector4(100, 0, 100, 0));
                        if (hb != null)
                        {
                            var inner = UISkin.Stretch("oluk", rt);
                            UISkin.Img(inner, UISkin.Square, new Color(0.03f, 0.02f, 0.02f, 0.85f), "bg").raycastTarget = false;
                            ob.fill = UISkin.Img(inner, KitBarFill ?? UISkin.Square, Color.white, "fill"); ob.fill.raycastTarget = false;
                            ob.fill.type = Image.Type.Filled; ob.fill.fillMethod = Image.FillMethod.Horizontal;
                            ob.frame = UISkin.Stretch("cerceve", rt);
                            ob.frameImg = KitImg(ob.frame, hb, 1f, "cerceve");
                            ob.inner = inner;
                        }
                        else ob.fill = Fill(rt, Color.white);
                        ob.name = TR(rt, "ad", Mid, new Vector2(0, ob.frame != null ? 27 : 22), new Vector2(260, 28), "", 18, Color.white, TextAnchor.MiddleCenter, true);
                        barPool.Add(ob);
                    }
                    var b = barPool[n++];
                    b.rt.gameObject.SetActive(true);
                    b.rt.position = sp;
                    var f = u.GetComponent<ArenaFighter>();
                    bool big = f != null || u.isElite;
                    b.rt.sizeDelta = new Vector2(big ? 150 : 90, big ? 16 : 11);
                    if (b.frame != null)
                    {
                        // Çerçeve barın etrafına taşar: oluk = bar boyutu; çerçeve yüksekliği oluk/0,29, uç taşları dilimli (ppu ile ölçek)
                        float gh = big ? 9f : 6f, fh = gh * 96f / 28f, sc = fh / 96f;
                        b.rt.sizeDelta = new Vector2(big ? 150 : 90, gh);
                        b.frame.offsetMin = new Vector2(-90f * sc, -35f * sc); b.frame.offsetMax = new Vector2(90f * sc, 33f * sc);
                        b.frameImg.pixelsPerUnitMultiplier = 1f / sc;
                    }
                    b.fill.fillAmount = u.hp / Mathf.Max(1f, u.maxHp);
                    b.fill.color = u.team == Team.Player ? KS.Hex("3fbf4a") : u.team == Team.Enemy ? KS.Hex("d84040") : KS.Hex("e8c040");
                    if (b.frame != null)
                    {
                        var ks = Kit(u.team == Team.Player ? "fill_green" : u.team == Team.Enemy ? "fill_red" : "fill_yellow", Vector4.zero);
                        if (ks != null) { if (b.fill.sprite != ks) b.fill.sprite = ks; b.fill.color = Color.white; }
                    }
                    b.name.text = f != null ? f.displayName : u.isElite ? u.displayName : "";
                    b.name.color = u.team == Team.Player ? KS.Hex("ffe08a") : u.team == Team.Enemy ? KS.Hex("ff9a9a") : KS.Hex("ffe9a0");
                }
            for (int i = n; i < barPool.Count; i++) barPool[i].rt.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ Bildirim / pankart
        Text toast; float toastT;
        public void Toast(string msg, Color c)
        {
            // WoW ekran ortası mesajı: kutusuz, sarı-altın yazı, koyu kontur (eskiden siyah şerit vardı)
            if (toast) Destroy(toast.transform.parent.gameObject);
            var rt = R(overlay, "toast", new Vector2(0.5f, 1), new Vector2(0, -175), new Vector2(1500, 50));
            toast = T(rt, msg, 28, c, TextAnchor.MiddleCenter, true);
            Fancy(toast, false);
            toastT = 3.8f;
        }

        // ------------------------------------------------------------------ Arena kuralları (yalnız maç öncesi: yükleme + bekleme odası)
        public static readonly (string icon, Color col, string text)[] Rules =
        {
            ("gate", KS.Hex("ffd36b"), "Gates open when the countdown reaches 1. A Moonstone Guardian rises in each half."),
            ("brute", KS.Hex("ff9a3c"), "Whoever slays their Guardian first gets <color=#ffd36b>Brute's Might</color>: +10% damage for 20 s (golden ring). The barrier falls and the other Guardian vanishes."),
            ("orb", KS.Hex("9fc2ff"), "If someone stays in stealth for 45 seconds, <color=#9fc2ff>Moon Sight</color> orbs appear on the flanks: take one to see hidden enemies."),
            ("los", KS.Hex("c99bff"), "Break line of sight behind the monuments. Best of 3 rounds."),
        };

        /// <summary>Bekleme odası takipçisi için kısa sürüm (küçük alanda okunur).</summary>
        public static readonly string[] RulesShort =
        {
            "Gates open at 1: a Guardian rises in each half.",
            "First Guardian kill drops the barrier: <color=#ffd36b>Brute's Might</color> (+10% damage, 20 s).",
            "<color=#9fc2ff>Moon Sight</color> orbs appear after 45 s of stealth and reveal it.",
            "Hide behind the monuments to break line of sight.",
        };

        /// <summary>Kural listesi: her satır renkli bir taş + metin (WoW hedef takipçisi / yükleme ipucu görünümü).</summary>
        public static void RulesBlock(Transform parent, Vector2 anchor, Vector2 pos, float width, int fs, float lineH, bool shortText = false)
        {
            var root = R(parent, "kurallar", anchor, pos, new Vector2(width, lineH * Rules.Length));
            for (int i = 0; i < Rules.Length; i++)
            {
                var (_, col, text0) = Rules[i];
                string text = shortText ? RulesShort[i] : text0;
                float y = lineH * Rules.Length * 0.5f - lineH * (i + 0.5f);
                var dot = R(root, "tas" + i, new Vector2(0, 0.5f), new Vector2(14, y + lineH * 0.22f), new Vector2(16, 16));
                UISkin.Img(dot, UISkin.Round, col).raycastTarget = false;
                UISkin.Img(UISkin.Stretch("hale", dot, -6), UISkin.Soft, new Color(col.r, col.g, col.b, 0.5f)).raycastTarget = false;
                WowKit.Label(root, "k" + i, new Vector2(0, 0.5f), new Vector2(width * 0.5f + 18, y), new Vector2(width - 44, lineH - 4), text, fs, new Color(0.95f, 0.92f, 0.86f), TextAnchor.UpperLeft);
            }
        }

        RectTransform briefing;
        /// <summary>Bekleme odasında sağda (rakip çerçevesinin altında) WoW hedef takipçisi gibi "Arena Rules"; kapılar açılınca kaybolur.</summary>
        public static bool RoomRules = false;
        public void ShowBriefing(bool on)
        {
            if (briefing) Destroy(briefing.gameObject);
            // Kullanıcı (6.12): "Arena rules yazısını da kaldır" → bekleme odasında kural paneli yok (kurallar yükleme ekranında
            // tek tek belirmeye devam eder; buff hatırlatması ortadaki buff simge düğmesi)
            if (!on || !RoomRules) return;
            briefing = R(hud, "Brifing", new Vector2(1, 1), new Vector2(-640, -470), new Vector2(600, 430));
            UISkin.Img(briefing, UISkin.Square, new Color(0, 0, 0, 0.45f)).raycastTarget = false;
            WowKit.Label(briefing, "b", new Vector2(0, 1), new Vector2(250, -28), new Vector2(460, 40), "Arena Rules", 30, WowKit.Title, TextAnchor.MiddleLeft, true);
            RulesBlock(briefing, new Vector2(0.5f, 1), new Vector2(0, -212), 570, 23, 78, true);
            var cb = WowKit.Label(briefing, "buff", new Vector2(0, 0), new Vector2(300, 30), new Vector2(560, 34), "", 22, WowKit.Uncommon, TextAnchor.MiddleLeft);
            briefingBuff = cb;
        }
        Text briefingBuff;

        /// <summary>
        /// WoW "Raid Warning" / arena duyurusu: ekranın üst-ortasında büyük turuncu yazı, kısa büyüme + 5 sn sonra solma.
        /// (WotLK arenalarında: "Thirty seconds until the Arena battle begins!", "The Arena battle has begun!")
        /// </summary>
        readonly List<RectTransform> warnings = new List<RectTransform>();
        public void RaidWarning(string text, Color? col = null) => StartCoroutine(RaidWarningCo(text, col ?? KS.Hex("ffb02e")));
        IEnumerator RaidWarningCo(string text, Color col)
        {
            warnings.RemoveAll(w => w == null);
            foreach (var w in warnings) w.anchoredPosition += new Vector2(0, 62);   // eskiler yukarı kayar
            if (warnings.Count >= 2) { Destroy(warnings[0].gameObject); warnings.RemoveAt(0); }
            // bot119: -530 ekranın tam ortasıydı (karakterin başı hizası): "Bone Ward", "Brute's Might" ve geri sayımla üst üste biniyordu
            // → WoW Raid Warning gibi üst üçte bir
            var rt = R(overlay, "raidUyari", new Vector2(0.5f, 1), new Vector2(0, -320), new Vector2(1700, 64));
            warnings.Add(rt);
            var t = T(rt, text, 44, col, TextAnchor.MiddleCenter, true);
            Fancy(t, true);
            AudioFX.Play("click", 0.9f, 0);
            float time = 0, total = 5.5f;
            while (time < total && rt != null)
            {
                time += Time.unscaledDeltaTime;
                float a = time > total - 1.2f ? (total - time) / 1.2f : 1f;
                t.color = new Color(col.r, col.g, col.b, a);
                rt.localScale = Vector3.one * (1f + 0.3f * Mathf.Clamp01(1f - time / 0.18f));
                yield return null;
            }
            if (rt != null) { warnings.Remove(rt); Destroy(rt.gameObject); }
        }

        public void Banner(string text, float hold) => StartCoroutine(BannerCo(text, hold));
        IEnumerator BannerCo(string text, float hold)
        {
            var rt = R(overlay, "pankart", Mid, new Vector2(0, -130), new Vector2(1600, 160));   // geri sayımın altında (üst üste binmesin)
            var band = UISkin.Img(rt, UISkin.Soft, new Color(0, 0, 0, 0));
            // 3.12 (kullanıcı: "round lost yazısı vs onlar da"): ChatGPT oyma altın yazılar (ROUND/FIGHT!/ROUND WON/LOST/THE BARRIER FALLS/rakamlar)
            var cg = rt.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false;
            Text t;
            if (BannerArt(rt, text, out string sub))
            {
                t = sub != null ? TR(rt, "alt", Mid, new Vector2(0, -98), new Vector2(1200, 54), sub, 44, UISkin.Parchment, TextAnchor.MiddleCenter, true) : null;
                if (t != null) Fancy(t, false);
            }
            else { t = T(rt, text, 96, UISkin.Gold, TextAnchor.MiddleCenter, true); Fancy(t, true); }
            float time = 0, total = hold + 0.8f;
            while (time < total)
            {
                time += Time.unscaledDeltaTime;
                float a = time < 0.3f ? time / 0.3f : time > total - 0.5f ? (total - time) / 0.5f : 1f;
                if (rt == null) yield break;   // sonuç ekranı pankartı erken silebilir
                cg.alpha = a;
                band.color = new Color(0, 0, 0, 0.45f * a);
                rt.localScale = Vector3.one * (1f + 0.25f * Mathf.Clamp01(1f - time / 0.3f));
                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
        }

        // ================================================================== Sonuç
        public void ShowResults(bool won, int oldRating, int delta, int coins, bool rankUp)
        {
            Clear();
            foreach (Transform ch in overlay) if (ch.name == "pankart" || ch.name == "raidUyari" || ch.name == "toast") Destroy(ch.gameObject);
            var d = ArenaSave.Data;
            var s = UISkin.Stretch("Sonuc", screen);
            UISkin.Img(s, UISkin.Square, new Color(0, 0, 0, 0.55f)).raycastTarget = true;
            var p = R(s, "p", Mid, Vector2.zero, new Vector2(1400, 900));
            if (KitPanel != null) { var kp = KitImg(p, KitPanel, 1.1f); kp.raycastTarget = true; } else Panel(p);
            var art = TitleArt(won ? "victory" : "defeat");
            if (art != null) { var ti = UISkin.Img(R(p, "b", new Vector2(0.5f, 1), new Vector2(0, -95), new Vector2(720, 175)), art, Color.white); ti.preserveAspect = true; ti.raycastTarget = false; }
            else TR(p, "b", new Vector2(0.5f, 1), new Vector2(0, -75), new Vector2(1200, 100), won ? "VICTORY" : "DEFEAT", 96, won ? UISkin.Gold : KS.Hex("d86060"), TextAnchor.MiddleCenter, true);
            Fancy(TR(p, "r", new Vector2(0.5f, 1), new Vector2(0, -205), new Vector2(1200, 44), m.map != null ? m.map.name + "   ·   Rounds " + m.PlayerWins + " : " + m.EnemyWins : "Rounds " + m.PlayerWins + " : " + m.EnemyWins, 30, UISkin.Parchment), false);
            DividerLine(p, new Vector2(0.5f, 1), new Vector2(0, -240), 560f);

            // WoW arena skor tablosu: takım satırları (altın = biz, mor = rakip)
            var tb = R(p, "tablo", new Vector2(0.5f, 1), new Vector2(0, -385), new Vector2(1260, 260));
            UISkin.Img(tb, UISkin.Soft, new Color(0, 0, 0, 0.5f));
            string[] heads = { "Name", "Champion", "Killing Blows", "Damage Done", "Damage Taken", "Dodges", "Rating" };
            float[] xs = { -450, -215, -45, 125, 295, 440, 560 };
            for (int i = 0; i < heads.Length; i++)
                Fancy(TR(tb, "h" + i, new Vector2(0.5f, 1), new Vector2(xs[i], -40), new Vector2(i == 0 ? 280 : 160, 56), heads[i], 21, UISkin.Gold, TextAnchor.MiddleCenter, true), false);
            int eDelta = -Mathf.RoundToInt(delta * 0.9f);
            void Row(int idx, Color tint, string name, string champ, int kb, float dealt, float taken, int dodges, string rating)
            {
                float y = -100 - idx * 80;
                var band = R(tb, "satir" + idx, new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(1230, 68));
                bool kitRow = KitRow(idx == 0) != null;
                // Kit şeridi: altın/mor plaka biraz koyulaştırılır (üstündeki yazı okunur kalsın: bot 67'de altın satırda altın ad kayboluyordu)
                if (kitRow) KitImg(band, KitRow(idx == 0)).color = idx == 0 ? new Color(0.62f, 0.55f, 0.45f, 1f) : new Color(0.78f, 0.74f, 0.86f, 1f);
                else UISkin.Img(band, UISkin.Square, new Color(tint.r, tint.g, tint.b, 0.16f));
                string[] vals = { name, champ, kb.ToString(), Mathf.RoundToInt(dealt).ToString("N0"), Mathf.RoundToInt(taken).ToString("N0"), dodges.ToString(), rating };
                for (int i = 0; i < vals.Length; i++)
                    Fancy(TR(tb, "v" + idx + "_" + i, new Vector2(0.5f, 1), new Vector2(xs[i], y), new Vector2(i == 0 ? 280 : 150, 40), vals[i], i == 0 ? 28 : 26,
                        i == 0 ? (kitRow ? Color.white : tint) : i == 6 ? (vals[i].StartsWith("+") ? KS.Hex("9dff8f") : KS.Hex("ff9a8a")) : (kitRow ? new Color(0.97f, 0.95f, 0.9f) : UISkin.Parchment), TextAnchor.MiddleCenter, i == 0), false);
            }
            string myName = ChampInfo.Name(m.playerChamp);
            Row(0, KS.Hex("ffcf6b"), myName, ChampInfo.Class(m.playerChamp), m.MatchKillsP, m.MatchDealtP, m.MatchTakenP, m.MatchDodgeP, ArenaMatch.Skirmish ? "—" : (delta >= 0 ? "+" : "") + delta);
            Row(1, KS.Hex("b77bff"), m.enemyName, ChampInfo.Class(m.enemyChamp), m.MatchKillsE, m.MatchDealtE, m.MatchTakenE, m.MatchDodgeE, ArenaMatch.Skirmish ? "—" : (eDelta >= 0 ? "+" : "") + eDelta);

            var rk = ArenaRanks.Of(d.rating);
            TR(p, "rt", new Vector2(0.5f, 1), new Vector2(0, -548), new Vector2(1200, 56), (ArenaMatch.Skirmish ? "Skirmish — rating unchanged (" + d.rating + ")" : "Rating " + oldRating + "  →  " + d.rating + "   (" + (delta >= 0 ? "+" : "") + delta + ")" + (won && d.winStreak >= 2 ? "   <color=#ffb347>Win streak ×" + d.winStreak + "</color>" : "")), 38, delta >= 0 ? KS.Hex("8fe08a") : KS.Hex("ff8a7a"), TextAnchor.MiddleCenter, true);
            TR(p, "rk", new Vector2(0.5f, 1), new Vector2(0, -604), new Vector2(1200, 52), rankUp ? "NEW RANK: " + ArenaRanks.Of(d.bestRating).name + "!" : rk.name, rankUp ? 44 : 34, rk.color, TextAnchor.MiddleCenter, true);
            // Rank amblemi ad yazısının iki yanında (yükselişte büyük, parlayan)
            float es = rankUp ? 110f : 76f, ex = rankUp ? 420f : 300f;
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                var er = R(p, "amblem" + sgn, new Vector2(0.5f, 1), new Vector2(sgn * ex, -604), new Vector2(es, es));
                if (rankUp) UISkin.Img(UISkin.Stretch("isik", er, -30), UISkin.Soft, new Color(rk.color.r, rk.color.g, rk.color.b, 0.5f)).raycastTarget = false;
                ArenaBuffRow.PlaceEmblem(er, ArenaRanks.IndexOf(rankUp ? d.bestRating : d.rating), false);
            }
            // Arena158: sikke yazının soluna, aralarında boşluk (simge "+18"in üstüne biniyordu)
            var coin = R(p, "sikke", new Vector2(0.5f, 1), new Vector2(-185, -668), new Vector2(58, 58));
            { var mc = UISkin.MoonCoin; var mci = UISkin.Img(coin, mc ?? UISkin.Coin, mc != null ? Color.white : MoonCoin); mci.preserveAspect = true; }
            TR(p, "c", new Vector2(0.5f, 1), new Vector2(57, -668), new Vector2(380, 56), "+" + coins + " Moon Coins", 36, MoonCoin, TextAnchor.MiddleLeft, true);
            if (rankUp) TR(p, "u", new Vector2(0.5f, 1), new Vector2(0, -718), new Vector2(1200, 36), "New weapons may be unlocked in the Ranked Market.", 22, Dim);
            Btn(p, "Queue Again", new Vector2(0.5f, 0), new Vector2(-320, 70), new Vector2(280, 80), () => m.QueueAgain(), 28);
            Btn(p, "Arena Lobby", new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(280, 80), () => m.ShowLobby(), 28);
            Btn(p, "Main Menu", new Vector2(0.5f, 0), new Vector2(320, 70), new Vector2(280, 80), () => GameManager.I.ShowTitle(), 28);
        }
    }

    /// <summary>
    /// WoW "Karakter" penceresi (lobide C ya da düğme): ortada döndürülebilir 3D model, iki yanda ekipman yuvaları,
    /// altta silah yuvaları (kedi: ana el + yan el, Aldric: iki elli), sağda istatistik ve arena bilgileri.
    /// </summary>
    public class ArenaCharacterSheet : MonoBehaviour
    {
        ArenaModelPreview preview;
        RectTransform modelArea;
        public static ArenaCharacterSheet Open;

        public static void Toggle(Transform parent, Champion c)
        {
            if (Open != null) { Open.Close(); return; }
            var dim = UISkin.Stretch("KarakterPenceresi", parent);
            UISkin.Img(dim, UISkin.Square, new Color(0, 0, 0, 0.6f)).raycastTarget = true;
            var sheet = dim.gameObject.AddComponent<ArenaCharacterSheet>();
            Open = sheet;
            sheet.Build(dim, c);
            AudioFX.Play("equip", 0.5f, 0);
        }

        public void Close() { WowTooltip.Hide(); Open = null; Destroy(gameObject); }

        void OnDestroy()
        {
            if (Open == this) Open = null;
            if (preview != null) Destroy(preview.gameObject);
        }

        static RectTransform R(Transform p, string n, Vector2 a, Vector2 pos, Vector2 size) => UISkin.Rect(n, p, a, new Vector2(0.5f, 0.5f), pos, size);
        static Text T(Transform p, string n, Vector2 a, Vector2 pos, Vector2 size, string s, int fs, Color c, TextAnchor al = TextAnchor.MiddleCenter, bool title = false)
        { var t = UISkin.Label(R(p, n, a, pos, size), s, fs, c, al, title); t.resizeTextForBestFit = true; return t; }

        void Build(RectTransform dim, Champion c)
        {
            var d = ArenaSave.Data;
            bool rogue = c == Champion.Rogue;
            var w = ArenaShop.Equipped(ChampInfo.Key(c));
            var Mid = new Vector2(0.5f, 0.5f);
            string nm = ChampInfo.Name(c);
            var p = WowKit.Window(dim, "pencere", Mid, new Vector2(0, -10), new Vector2(1560, 900), nm, Close);
            var rk = ArenaRanks.Of(d.rating);
            WowKit.Label(p, "alt", new Vector2(0.5f, 1), new Vector2(0, -78), new Vector2(900, 32),
                ("<color=#" + ChampInfo.ClassHex(c) + ">" + ChampInfo.Class(c) + "</color>") + "   ·   <color=#" + ColorUtility.ToHtmlStringRGB(rk.color) + ">" + rk.name + "</color>   ·   Rating " + d.rating,
                22, UISkin.Parchment, TextAnchor.MiddleCenter);

            // --- Sol: döndürülebilir model, altında silah yuvaları (kullanıcı 4.12: şimdilik yalnız silah yuvası)
            float mx = -330f, sz = 96f;
            modelArea = R(p, "model", Mid, new Vector2(mx, 20), new Vector2(560, 640));
            UISkin.Img(modelArea, UISkin.Square, new Color(0.03f, 0.03f, 0.05f, 0.85f)).raycastTarget = true;
            // Arena163 (ChatGPT): ay ışıklı taş niş arka planı (Arena/CharSheetBG, 896x1024 = alanın 560x640 oranı); karakter zemindeki runik halkada durur
            var csBg = Resources.Load<Texture2D>("Arena/CharSheetBG");
            if (csBg != null)
            {
                var bgRaw = UISkin.Stretch("arkaPlan", modelArea).gameObject.AddComponent<RawImage>();
                bgRaw.texture = csBg; bgRaw.raycastTarget = false;
            }
            UISkin.Img(UISkin.Stretch("isik", modelArea, 10), UISkin.Soft, new Color(ChampInfo.ClassColor(c).r, ChampInfo.ClassColor(c).g, ChampInfo.ClassColor(c).b, csBg != null ? 0.08f : 0.18f)).raycastTarget = false;
            UISkin.Img(UISkin.Stretch("kenar", modelArea, -3), UISkin.GoldSlot, new Color(0.7f, 0.7f, 0.75f, 0.6f)).type = Image.Type.Sliced;
            preview = ArenaModelPreview.Create(c, w);
            var raw = UISkin.Stretch("rt", modelArea).gameObject.AddComponent<RawImage>();
            raw.texture = preview.rt; raw.raycastTarget = false;
            WowKit.Label(modelArea, "ipucu", new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(380, 26), "Drag to rotate", 16, new Color(1, 1, 1, 0.45f), TextAnchor.MiddleCenter);
            var icon = ArenaUI.WeaponIcon(ChampInfo.Key(c), w);
            Color rc = w != null ? WowKit.Legendary : WowKit.Epic;
            string wName = w != null ? w.name : ChampInfo.DefaultWeapon(c);
            float wy = -375;
            if (rogue)
            {
                WowKit.ItemSlot(p, "MainHand", Mid, new Vector2(mx - 170, wy), sz, icon, rc, ArenaGear.Weapon(c, w, false));
                WowKit.ItemSlot(p, "OffHand", Mid, new Vector2(mx - 60, wy), sz, icon, rc, ArenaGear.Weapon(c, w, true));
            }
            else WowKit.ItemSlot(p, "TwoHand", Mid, new Vector2(mx - 115, wy), sz, icon, rc, ArenaGear.Weapon(c, w));
            // Arena158: ad simgelerin sağında boşlukla başlar (yan el yuvasının üstüne biniyordu)
            WowKit.Label(p, "wn", Mid, new Vector2(mx + 190, wy + 18), new Vector2(360, 36), wName, 25, rc, TextAnchor.MiddleLeft, true);
            WowKit.Label(p, "wt", Mid, new Vector2(mx + 190, wy - 18), new Vector2(360, 26), rogue ? "Main Hand + Off Hand Daggers" : ChampInfo.WeaponType(c), 18, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft);

            // --- Sağ: istatistik bölümleri (WoW karakter penceresi)
            float cx = 400f, colW = 600f;
            WowKit.Section(p, Mid, new Vector2(cx, 330), colW, "Base Stats");
            string[] st = { "Health", ChampInfo.MaxHp(c).ToString("N0"), ChampInfo.Resource(c), "100", "Armor", c == Champion.Rogue || c == Champion.Warrior ? "8" : c == Champion.Hunter ? "6" : "4",
                "Movement Speed", c == Champion.Rogue ? "5.2 m/s" : c == Champion.Warrior ? "4.8 m/s" : c == Champion.Hunter ? "5.0 m/s" : "4.9 m/s" };
            Rows(p, st, cx, 290, colW);
            bool ranged = ChampInfo.Ranged(c);
            WowKit.Section(p, Mid, new Vector2(cx, 130), colW, ranged ? "Ranged" : "Melee");
            float baseD = c == Champion.Rogue ? ArenaFighter.RogueBaseDamage : c == Champion.Warrior ? ArenaFighter.WarriorBaseDamage : c == Champion.Hunter ? ArenaFighter.HunterBaseDamage : ArenaFighter.WarlockBaseDamage * 0.8f;
            float dmg = baseD * (1f + (w != null ? w.dmgPct : 0f));
            float spd = c == Champion.Rogue ? 0.70f : c == Champion.Warrior ? 1.90f : c == Champion.Hunter ? 2.10f : 1.70f;
            string[] me = { "Damage", Mathf.RoundToInt(dmg * 0.85f) + " - " + Mathf.RoundToInt(dmg * 1.15f), "Speed", spd.ToString("0.00"),
                "Damage per second", (dmg / spd).ToString("0.0"), ranged ? "Range" : "Critical Strike", ranged ? (c == Champion.Hunter ? "28 m" : "26 m") : (c == Champion.Rogue ? "15%" : "12%"),
                c == Champion.Rogue ? "Dodge" : c == Champion.Warrior ? "Parry" : "Critical Strike", c == Champion.Rogue ? "10%" : c == Champion.Warrior ? "4%" : c == Champion.Hunter ? "16%" : "10%" };
            Rows(p, me, cx, 90, colW);
            WowKit.Section(p, Mid, new Vector2(cx, -110), colW, "Arena");
            string[] ar = { "Rank", rk.name, "Personal Rating", d.rating + "  (best " + d.bestRating + ")", "Wins / Losses", d.wins + " / " + d.losses, "Moon Coins", d.moonCoins.ToString("N0") };
            Rows(p, ar, cx, -150, colW, 1, rk.color);
            // Arena174: alt çerçevenin altında kalıyordu → sağ alt boşluğa, çerçevenin içine
            WowKit.Label(p, "kisayol", new Vector2(1, 0), new Vector2(-300, 70), new Vector2(460, 26), "Hover your weapon for details   ·   C close   ·   B bags", 17, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleRight);
        }

        static void Rows(Transform p, string[] kv, float cx, float y0, float w, int colorIdx = -1, Color? special = null)
        {
            for (int i = 0; i < kv.Length / 2; i++)
            {
                float y = y0 - i * 34;
                WowKit.Label(p, "k" + y0 + "_" + i, new Vector2(0.5f, 0.5f), new Vector2(cx - w * 0.2f, y), new Vector2(w * 0.6f, 30), kv[i * 2], 21, KS.Hex("ffd100"), TextAnchor.MiddleLeft);
                WowKit.Label(p, "v" + y0 + "_" + i, new Vector2(0.5f, 0.5f), new Vector2(cx + w * 0.25f, y), new Vector2(w * 0.5f, 30), kv[i * 2 + 1], 21, i == colorIdx - 1 && special.HasValue ? special.Value : Color.white, TextAnchor.MiddleRight);
            }
        }

        void Update()
        {
            // Model alanında sürükleyerek döndür
            if (preview != null && modelArea != null && Input.GetMouseButton(0) &&
                RectTransformUtility.RectangleContainsScreenPoint(modelArea, Input.mousePosition, null))
                preview.Rotate(-Input.GetAxis("Mouse X") * 9f);
        }
    }

    /// <summary>Tıklama ancak fare sürüklenmediyse sayılır (model döndürme alanı).</summary>
    public class ClickNoDrag : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerClickHandler
    {
        public System.Action onClick; Vector2 down;
        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { down = e.position; }
        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e) { if ((e.position - down).magnitude < 8f) onClick?.Invoke(); }
    }

    /// <summary>Lobi kartı silinince 3D önizlemesini de siler.</summary>
    public class PreviewOwner : MonoBehaviour
    {
        public ArenaModelPreview preview;
        public RectTransform area;
        bool dragging;
        void Update()
        {
            // Kartın model alanında fareyle sürükle: karakter kendi etrafında döner (WoW karakter seçimi gibi)
            if (preview == null || area == null) return;
            if (Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint(area, Input.mousePosition, null)) dragging = true;
            if (!Input.GetMouseButton(0)) dragging = false;
            if (dragging) preview.Rotate(-Input.GetAxis("Mouse X") * 9f);
            // Arena178: incelenebilir önizlemede tekerlek silaha yaklaşır/uzaklaşır, çift tık aç/kapa
            if (preview.inspectable && RectTransformUtility.RectangleContainsScreenPoint(area, Input.mousePosition, null))
            {
                float w = Input.mouseScrollDelta.y;
                if (Mathf.Abs(w) > 0.01f) preview.Zoom(w * 0.25f);
                if (Input.GetMouseButtonDown(0)) { if (Time.unscaledTime - lastClick < 0.3f) preview.ToggleInspect(); lastClick = Time.unscaledTime; }
            }
        }
        float lastClick = -1f;
        void OnDestroy() { if (preview != null) Destroy(preview.gameObject); }
    }

    /// <summary>Başlık yazılarında WoW altın geçişi: üst kenar açık, alt kenar koyu (rengin çarpanı; renkli etiketler de korunur).</summary>
    public class UIGoldGradient : BaseMeshEffect
    {
        public float top = 1.18f, bottom = 0.72f;
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            var v = new UIVertex(); float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < vh.currentVertCount; i++) { vh.PopulateUIVertex(ref v, i); minY = Mathf.Min(minY, v.position.y); maxY = Mathf.Max(maxY, v.position.y); }
            float h = Mathf.Max(0.001f, maxY - minY);
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                float k = Mathf.Lerp(bottom, top, (v.position.y - minY) / h);
                var c = (Color)v.color; c.r = Mathf.Clamp01(c.r * k); c.g = Mathf.Clamp01(c.g * k); c.b = Mathf.Clamp01(c.b * k);
                v.color = c; vh.SetUIVertex(v, i);
            }
        }
    }

    /// <summary>Rank amblemi: yavaşça nefes alan parlaklık.</summary>
    public class SlowSpinRing : MonoBehaviour
    {
        void Update() { float k = 1f + 0.025f * Mathf.Sin(Time.unscaledTime * 1.6f); transform.localScale = new Vector3(k, k, 1f); }
    }
    /// <summary>Ana düğme (Join Battle): hafif nabız (WoW'daki parlayan düğme gibi).</summary>
    /// <summary>Arena176: görüntünün saydamlığı nabız gibi iner çıkar (Legendary düğmesinin turuncu ışığı).</summary>
    /// <summary>WoW UIErrorsFrame: en fazla 3 satır kırmızı yazı, aynı mesaj tekrarlanınca yenilenir, 2.5 sn sonra söner.</summary>
    public class ArenaErrorFrame : MonoBehaviour
    {
        readonly System.Collections.Generic.List<(Text t, float until)> lines = new System.Collections.Generic.List<(Text, float)>();
        public void Add(string msg)
        {
            for (int i = 0; i < lines.Count; i++)
                if (lines[i].t != null && lines[i].t.text == msg) { lines[i] = (lines[i].t, Time.unscaledTime + 2.5f); Layout(); return; }
            if (lines.Count >= 3) { if (lines[0].t != null) Destroy(lines[0].t.gameObject); lines.RemoveAt(0); }
            var go = new GameObject("hata", typeof(RectTransform));
            var r = (RectTransform)go.transform; r.SetParent(transform, false);
            r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1); r.sizeDelta = new Vector2(0, 46);
            var t = go.AddComponent<Text>();
            t.font = UISkin.BodyOverride ?? UISkin.Body ?? UISkin.Title; t.fontSize = 34; t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.raycastTarget = false;
            t.color = new Color(1f, 0.12f, 0.1f); t.text = msg;
            var o = go.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.9f); o.effectDistance = new Vector2(2f, -2f);
            lines.Add((t, Time.unscaledTime + 2.5f));
            Layout();
        }
        void Layout() { for (int i = 0; i < lines.Count; i++) if (lines[i].t != null) lines[i].t.rectTransform.anchoredPosition = new Vector2(0, -i * 46f); }
        void Update()
        {
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                var (t, until) = lines[i];
                if (t == null) { lines.RemoveAt(i); continue; }
                float left = until - Time.unscaledTime;
                if (left <= 0f) { Destroy(t.gameObject); lines.RemoveAt(i); Layout(); continue; }
                var c = t.color; c.a = Mathf.Clamp01(left / 0.6f); t.color = c;
            }
        }
    }

    public class PulseAlpha : MonoBehaviour
    {
        Image img; float a0, a1, speed;
        public void Set(Image i, float min, float max, float spd) { img = i; a0 = min; a1 = max; speed = spd; }
        void Update() { if (img == null) return; var c = img.color; c.a = Mathf.Lerp(a0, a1, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed)); img.color = c; }
    }

    public class GlowPulse : MonoBehaviour
    {
        void Update() { float k = 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 3f); transform.localScale = new Vector3(k, k, 1f); }
    }

    /// <summary>Sıra beklerken dönen halka.</summary>
    public class SpinFast : MonoBehaviour { void Update() => transform.Rotate(0, 0, -220f * Time.unscaledDeltaTime); }
}
