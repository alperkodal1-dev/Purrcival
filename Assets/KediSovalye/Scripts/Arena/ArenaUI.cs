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
            var root = UISkin.Stretch("SafeArea", go.transform);
            root.gameObject.AddComponent<SafeArea>();
            ui.bars = UISkin.Stretch("Barlar", root);
            ui.hud = UISkin.Stretch("HUD", root);
            ui.screen = UISkin.Stretch("Ekran", root);
            ui.overlay = UISkin.Stretch("Ust", root);
            ui.hud.gameObject.SetActive(false);
            return ui;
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
        static Image Fill(Transform p, Color c)
        {
            var bg = UISkin.Img(p, UISkin.Bar, new Color(0, 0, 0, 0.65f), "bg");
            var f = UISkin.Img(p, UISkin.Square, c, "fill");
            f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; f.fillAmount = 1f;
            ((RectTransform)f.transform).offsetMin = new Vector2(3, 3); ((RectTransform)f.transform).offsetMax = new Vector2(-3, -3);
            return f;
        }
        static Button Btn(Transform p, string label, Vector2 anchor, Vector2 pos, Vector2 size, System.Action a, int fs = 32) => UISkin.Button(p, label, anchor, pos, size, a, fs);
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

        RawImage Backdrop(Transform p, ArenaMapDef map, float darken)
        {
            var bg = UISkin.Img(p, UISkin.Square, KS.Hex("070912"), "zemin");
            bg.raycastTarget = true;
            var art = map != null ? ArenaMaps.LoadingArt(map) : null;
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

        // ================================================================== Lobi
        public void ShowLobby()
        {
            Clear();
            var d = ArenaSave.Data;
            var s = UISkin.Stretch("Lobi", screen);
            lobbyRoot = s;
            Backdrop(s, ArenaMaps.All[Mathf.Abs(d.lastMap) % ArenaMaps.All.Length], 0.55f);

            TR(s, "baslik", new Vector2(0.5f, 1), new Vector2(0, -95), new Vector2(1400, 120), "MOONFALL ARENA", 92, UISkin.Gold, TextAnchor.MiddleCenter, true);
            TR(s, "alt", new Vector2(0.5f, 1), new Vector2(0, -178), new Vector2(1400, 50), "Rated 1v1  ·  best of 3 rounds  ·  2v2 coming soon", 30, UISkin.Parchment);

            // Sol: unvan ve puan
            var rp = R(s, "unvan", new Vector2(0, 0.5f), new Vector2(330, 20), new Vector2(520, 560));
            Panel(rp);
            var rank = ArenaRanks.Of(d.rating);
            TR(rp, "r0", new Vector2(0.5f, 1), new Vector2(0, -55), new Vector2(460, 40), "Your rank", 26, Dim);
            TR(rp, "r1", new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(460, 70), rank.name, 58, rank.color, TextAnchor.MiddleCenter, true);
            TR(rp, "r2", new Vector2(0.5f, 1), new Vector2(0, -175), new Vector2(460, 44), "Rating " + d.rating + "   (best " + d.bestRating + ")", 30, UISkin.Parchment);
            TR(rp, "r3", new Vector2(0.5f, 1), new Vector2(0, -220), new Vector2(460, 40), "Wins " + d.wins + "   ·   Losses " + d.losses, 26, Dim);
            var next = ArenaRanks.Next(d.rating);
            var pb = R(rp, "ilerleme", new Vector2(0.5f, 1), new Vector2(0, -280), new Vector2(440, 26));
            var pf = Fill(pb, next != null ? next.color : rank.color);
            pf.fillAmount = next == null ? 1f : Mathf.InverseLerp(rank.min, next.min, d.rating);
            TR(rp, "r4", new Vector2(0.5f, 1), new Vector2(0, -320), new Vector2(460, 36), next != null ? "Next: " + next.name + " at " + next.min : "Highest rank reached!", 24, Dim);
            var coin = R(rp, "sikke", new Vector2(0.5f, 1), new Vector2(-150, -410), new Vector2(64, 64));
            UISkin.Img(coin, UISkin.Coin, MoonCoin);
            TR(rp, "r5", new Vector2(0.5f, 1), new Vector2(40, -410), new Vector2(330, 60), d.moonCoins + " Moon Coins", 36, MoonCoin, TextAnchor.MiddleLeft, true);
            TR(rp, "r6", new Vector2(0.5f, 1), new Vector2(0, -490), new Vector2(460, 70), "Win matches to earn Moon Coins. Reach a rank to unlock legendary weapons.", 22, Dim);

            // Orta: şampiyon seçimi
            TR(s, "sec", Mid, new Vector2(30, 395), new Vector2(900, 50), "Choose your champion", 34, UISkin.Parchment, TextAnchor.MiddleCenter, true);
            for (int ci = 0; ci < ChampInfo.All.Length; ci++) ChampionCard(s, ChampInfo.All[ci], new Vector2(-405 + ci * 272, 0));

            // Sağ: düğmeler
            joinBtn = (RectTransform)UISkin.WowButton(s, "Join Queue", new Vector2(1, 0.5f), new Vector2(-300, 120), new Vector2(460, 120), () => m.JoinQueue(), 44).transform;
            Btn(s, "Legendary Armory", new Vector2(1, 0.5f), new Vector2(-300, -20), new Vector2(460, 90), ShowShop, 32);
            Btn(s, "Character (C)", new Vector2(1, 0.5f), new Vector2(-415, -125), new Vector2(230, 80), () => ArenaCharacterSheet.Toggle(screen, ChampInfo.FromKey(d.champion)), 26);
            Btn(s, "Bags (B)", new Vector2(1, 0.5f), new Vector2(-185, -125), new Vector2(230, 80), ToggleBag, 26);
            Btn(s, "Main Menu", new Vector2(1, 0.5f), new Vector2(-300, -225), new Vector2(460, 80), () => GameManager.I.ShowTitle(), 28);

            TR(s, "tuslar", new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1700, 44),
                "WASD move  ·  Space jump  ·  click to target / move  ·  1-6 abilities  ·  B class buff  ·  Tab target  ·  C character  ·  Shift+B bags  ·  I inspect", 24, Dim);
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

            TR(card, "ad", new Vector2(0.5f, 1), new Vector2(0, -378), new Vector2(240, 40), ChampInfo.Name(c), 30, sel ? UISkin.Gold : UISkin.Parchment, TextAnchor.MiddleCenter, true);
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
        public void ShowShop()
        {
            var d = ArenaSave.Data;
            var dim = UISkin.Stretch("Dukkan", screen);
            UISkin.Img(dim, UISkin.Square, new Color(0, 0, 0, 0.6f)).raycastTarget = true;
            // WoW tüccar penceresi: iki sütun (Purrcival hançerleri / Aldric kılıçları), her satır: yuva + ad + fiyat + düğme
            var p = WowKit.Window(dim, "p", Mid, new Vector2(0, -10), new Vector2(1480, 960), "Legendary Armory", () => { WowTooltip.Hide(); Destroy(dim.gameObject); });
            WowKit.Label(p, "s", new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(1200, 30), "Weapons are bought with Moon Coins. Win arena matches to earn them.", 20, UISkin.Parchment, TextAnchor.MiddleCenter);
            int col = 0;
            foreach (var champ in new[] { "rogue", "warrior" })
            {
                float x = col == 0 ? -355 : 355;
                WowKit.Section(p, new Vector2(0.5f, 1), new Vector2(x, -130), 640, champ == "rogue" ? "Purrcival's Daggers" : "Aldric's Great Swords");
                int row = 0;
                foreach (var w in ArenaShop.Weapons)
                {
                    if (w.champion != champ) continue;
                    float y = -215 - row * 122;
                    var cell = R(p, "w" + w.id, new Vector2(0.5f, 1), new Vector2(x, y), new Vector2(650, 110));
                    UISkin.Img(cell, UISkin.Square, new Color(0, 0, 0, 0.32f)).raycastTarget = false;
                    bool owned = ArenaShop.Owns(w.id);
                    bool eq = (champ == "rogue" ? d.rogueWeapon : d.warriorWeapon) == w.id;
                    var c2 = champ == "rogue" ? Champion.Rogue : Champion.Warrior;
                    var bw = w;
                    System.Action act = () =>
                    {
                        if (ArenaShop.Buy(bw, out var why)) { AudioFX.Play("coin", 0.8f, 0); WowTooltip.Hide(); Destroy(dim.gameObject); ShowLobby(); ShowShop(); }
                        else { AudioFX.Play("wrong", 0.4f); RaidWarning(why, KS.Hex("ff3a2a")); }
                    };
                    WowKit.ItemSlot(cell, "ikon", new Vector2(0, 0.5f), new Vector2(60, 0), 92, WeaponIcon(champ, w), WowKit.Legendary, ArenaGear.Weapon(c2, w, false, owned ? (eq ? "Equipped" : "Owned · click to equip") : "Price: " + w.price + " Moon Coins"), null, null, act);
                    WowKit.Label(cell, "n", new Vector2(0, 1), new Vector2(300, -28), new Vector2(330, 34), w.name, 25, WowKit.Legendary, TextAnchor.MiddleLeft, true);
                    WowKit.Label(cell, "st", new Vector2(0, 1), new Vector2(300, -60), new Vector2(330, 26), "+" + Mathf.RoundToInt(w.dmgPct * 100) + "% damage  ·  " + (champ == "rogue" ? "Daggers" : "Two-Hand Sword"), 18, WowKit.Uncommon, TextAnchor.MiddleLeft);
                    // Fiyat satırı (WoW tüccarı: sikke ikonu + sayı)
                    var pr = R(cell, "fiyat", new Vector2(0, 1), new Vector2(300, -88), new Vector2(330, 26));
                    var coin = WowKit.UI("coins");
                    if (!owned && coin != null) { var ci = UISkin.Img(R(pr, "c", new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(24, 25)), coin, Color.white); ci.preserveAspect = true; }
                    bool afford = d.moonCoins >= w.price;
                    WowKit.Label(pr, "t", new Vector2(0, 0.5f), new Vector2(owned ? 160 : 186, 0), new Vector2(320, 26), owned ? (eq ? "Equipped" : "In your bags") : w.price.ToString("N0"), 19, owned ? KS.Hex("9fd6ff") : afford ? Color.white : KS.Hex("ff4a3a"), TextAnchor.MiddleLeft, true);
                    bool locked = !owned && !ArenaShop.Unlocked(w);
                    string label = eq ? "Unequip" : owned ? "Equip" : locked ? "Locked" : "Buy";
                    var b = Btn(cell, label, new Vector2(1, 0.5f), new Vector2(-80, 0), new Vector2(140, 64), act, 22);
                    if (!owned && (!afford || locked)) b.GetComponent<Image>().color = new Color(0.55f, 0.55f, 0.55f);
                    if (ArenaShop.RankGated(w) && !owned)   // en üst unvan silahı: WoW'daki gibi unvan şartı
                        WowKit.Label(cell, "unvan", new Vector2(1, 1), new Vector2(-175, -20), new Vector2(330, 24), "Requires " + ArenaRanks.All[w.rankIndex].name, 16, locked ? KS.Hex("ff4a3a") : ArenaRanks.All[w.rankIndex].color, TextAnchor.MiddleRight);
                    row++;
                }
                col++;
            }
            WowKit.Divider(p, new Vector2(0.5f, 0), new Vector2(0, 118), 900);
            WowKit.Money(p, new Vector2(1, 0), new Vector2(-260, 70), d.moonCoins);
        }

        // ================================================================== Sıra / eşleşme
        /// <summary>Silah ikonu (Resources/Arena/Icons, oyundaki modelden Blender'da render: Tools/blender/arena_icons.py).</summary>
        static readonly Dictionary<string, Sprite> weaponIcons = new Dictionary<string, Sprite>();
        public static Sprite WeaponIcon(string champion, ArenaWeapon w)
        {
            string id = w != null ? w.id : champion == "rogue" ? "rogue_default" : "warrior_default";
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
            var f = R(lobbyRoot, "kuyruk", new Vector2(0.5f, 1), new Vector2(0, -262), new Vector2(720, 128));
            queueFrame = f;
            WowFrame(f, false);
            // WoW kuyruk gözü: dönen ay halkası
            var spin = R(f, "goz", new Vector2(0, 0.5f), new Vector2(72, 0), new Vector2(84, 84));
            UISkin.Img(spin, UISkin.Ring, new Color(0.75f, 0.85f, 1f, 0.9f));
            UISkin.Img(R(spin, "nokta", new Vector2(0.5f, 1), new Vector2(0, -7), new Vector2(18, 18)), UISkin.Round, Color.white);
            spin.gameObject.AddComponent<SpinFast>();
            UISkin.Img(R(f, "ay", new Vector2(0, 0.5f), new Vector2(72, 0), new Vector2(40, 40)), UISkin.AbilityIcon("shadow", KS.Hex("6fb0ff")), Color.white);
            TR(f, "b", new Vector2(0, 1), new Vector2(355, -34), new Vector2(440, 40), "Rated Arena 1v1  ·  In Queue", 26, UISkin.Gold, TextAnchor.MiddleLeft, true);
            queueTime = TR(f, "t", new Vector2(0, 1), new Vector2(355, -72), new Vector2(440, 32), "Time in queue: 0:00", 21, UISkin.Parchment, TextAnchor.MiddleLeft);
            TR(f, "c", new Vector2(0, 1), new Vector2(355, -102), new Vector2(440, 28), ChampName(ChampInfo.FromKey(d.champion)) + "  ·  average wait 0:06", 17, Dim, TextAnchor.MiddleLeft);
            Btn(f, "Leave", new Vector2(1, 0.5f), new Vector2(-82, 0), new Vector2(130, 62), () => m.LeaveQueue(), 22);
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
            var dim = UISkin.Stretch("Hazir", lobbyRoot);
            UISkin.Img(dim, UISkin.Square, new Color(0, 0, 0, 0.45f)).raycastTarget = true;
            var p = R(dim, "pencere", Mid, new Vector2(0, 90), new Vector2(860, 560));
            foundPopup = p;
            WowFrame(p, true);
            TR(p, "b", new Vector2(0.5f, 1), new Vector2(0, -78), new Vector2(760, 64), "Your Arena Match Is Ready!", 44, UISkin.Gold, TextAnchor.MiddleCenter, true);
            DividerLine(p, new Vector2(0.5f, 1), new Vector2(0, -128), 520f);
            TR(p, "alt", new Vector2(0.5f, 1), new Vector2(0, -176), new Vector2(760, 34), "Rated Arena  ·  1v1  ·  Best of 3 rounds", 24, UISkin.Parchment);
            // Karşılaşma: iki taraf
            var d = ArenaSave.Data;
            void Side(float x, string name, Champion c, int rating, Color col)
            {
                var s = R(p, "taraf" + x, new Vector2(0.5f, 1), new Vector2(x, -282), new Vector2(330, 130));
                var ic = R(s, "i", new Vector2(0, 0.5f), new Vector2(54, 0), new Vector2(92, 92));
                UISkin.Img(ic, UISkin.AbilityIcon(ChampInfo.IconId(c), ChampInfo.IconColor(c)), Color.white);
                UISkin.Img(R(ic, "c", Mid, Vector2.zero, new Vector2(104, 104)), UISkin.Ring, col);
                TR(s, "n", new Vector2(0, 1), new Vector2(222, -32), new Vector2(220, 38), name, 28, col, TextAnchor.MiddleLeft, true);
                TR(s, "k", new Vector2(0, 1), new Vector2(222, -66), new Vector2(220, 28), ChampName(c), 17, UISkin.Parchment, TextAnchor.MiddleLeft);
                var rk = ArenaRanks.Of(rating);
                TR(s, "r", new Vector2(0, 1), new Vector2(222, -98), new Vector2(220, 28), rk.name + " " + rating, 20, rk.color, TextAnchor.MiddleLeft, true);
            }
            Side(-195, "You", m.playerChamp, d.rating, KS.Hex("ffcf6b"));
            Side(205, m.enemyName, m.enemyChamp, m.enemyRating, KS.Hex("c99bff"));
            TR(p, "vs", new Vector2(0.5f, 1), new Vector2(5, -282), new Vector2(90, 70), "VS", 44, UISkin.Gold, TextAnchor.MiddleCenter, true);
            // Süre çubuğu
            var tb = R(p, "sure", new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(620, 26));
            foundTimer = Fill(tb, KS.Hex("d8a63a"));
            foundTimer.sprite = GoldGradient;
            foundTimerText = T(tb, "", 17, Color.white);
            UISkin.WowButton(p, "Enter Arena", new Vector2(0.5f, 0), new Vector2(-145, 72), new Vector2(270, 82), () => enter?.Invoke(), 30);
            Btn(p, "Leave Queue", new Vector2(0.5f, 0), new Vector2(145, 72), new Vector2(230, 70), () => leave?.Invoke(), 22);
            AudioFX.Play("gate", 0.7f, 0);
            AudioFX.Play("levelup", 0.5f, 0);
            StartCoroutine(PopIn(p));
        }

        public void SetFoundTimer(float k, float secondsLeft)
        {
            if (foundTimer) foundTimer.fillAmount = Mathf.Clamp01(k);
            if (foundTimerText) foundTimerText.text = "Entering in " + Mathf.CeilToInt(secondsLeft);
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
                var p = R(v, "s" + x, Mid, new Vector2(x, 0), new Vector2(560, 240));
                Panel(p);
                var ic = R(p, "i", new Vector2(0, 0.5f), new Vector2(95, 0), new Vector2(130, 130));
                UISkin.Img(ic, UISkin.AbilityIcon(ChampInfo.IconId(c), ChampInfo.IconColor(c)), Color.white);
                TR(p, "n", new Vector2(0, 1), new Vector2(370, -60), new Vector2(360, 50), name, 38, col, TextAnchor.MiddleLeft, true);
                TR(p, "c", new Vector2(0, 1), new Vector2(370, -110), new Vector2(360, 36), ChampName(c), 24, UISkin.Parchment, TextAnchor.MiddleLeft);
                var rk = ArenaRanks.Of(rating);
                TR(p, "r", new Vector2(0, 1), new Vector2(370, -160), new Vector2(360, 36), rk.name + "  ·  " + rating, 26, rk.color, TextAnchor.MiddleLeft, true);
            }
            Side(-420, "You", m.playerChamp, d.rating, KS.Hex("ffcf6b"));
            Side(420, m.enemyName, m.enemyChamp, m.enemyRating, KS.Hex("c99bff"));
            TR(v, "vs", Mid, Vector2.zero, new Vector2(200, 120), "VS", 80, UISkin.Gold, TextAnchor.MiddleCenter, true);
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
            TR(s, "tur", new Vector2(0.5f, 1), new Vector2(0, -48), new Vector2(1400, 40), "Rated Arena  ·  1v1  ·  Best of 3", 26, new Color(1f, 0.92f, 0.75f, 0.9f), TextAnchor.MiddleCenter, true);
            // Arena adı + ayraç + alt başlık
            var title = TR(s, "ad", new Vector2(0.5f, 0), new Vector2(0, 345), new Vector2(1600, 100), map.name, 84, UISkin.Gold, TextAnchor.MiddleCenter, true);
            var ol = title.gameObject.AddComponent<Outline>(); ol.effectColor = new Color(0.15f, 0.08f, 0, 0.9f); ol.effectDistance = new Vector2(3, -3);
            DividerLine(s, new Vector2(0.5f, 0), new Vector2(0, 282), 560f);
            TR(s, "alt", new Vector2(0.5f, 0), new Vector2(0, 232), new Vector2(1600, 40), map.subtitle, 28, UISkin.Parchment);
            // Eşleşme satırı
            var d = ArenaSave.Data;
            string me = ChampInfo.Name(m.playerChamp) + " <color=#bfb49a>(" + ArenaRanks.Of(d.rating).name + " " + d.rating + ")</color>";
            string them = m.enemyName + " <color=#bfb49a>(" + ArenaRanks.Of(m.enemyRating).name + " " + m.enemyRating + ")</color>";
            TR(s, "vs", new Vector2(0.5f, 0), new Vector2(0, 186), new Vector2(1600, 36), "<color=#ffcf6b>" + me + "</color>     VS     <color=#c99bff>" + them + "</color>", 24, Color.white, TextAnchor.MiddleCenter, true);

            // Süslü yükleme çubuğu (paket çerçevesi varsa o, yoksa altın çerçeve)
            var pb = R(s, "bar", new Vector2(0.5f, 0), new Vector2(0, 112), new Vector2(1240, 64));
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
            // İpucu (en altta)
            TR(s, "ipucu", new Vector2(0.5f, 0), new Vector2(0, 46), new Vector2(1600, 34), "<color=#ffd36b>Tip:</color> " + map.tip, 24, new Color(0.92f, 0.9f, 0.85f), TextAnchor.MiddleCenter);
            // Arena kuralları (maç öncesi tek bilgilendirme; dövüşte bildirim yağmuru yok)
            var rules = R(s, "kurallar", new Vector2(1, 0.5f), new Vector2(-400, 170), new Vector2(680, 480));
            UISkin.Img(rules, UISkin.Square, new Color(0.01f, 0.015f, 0.05f, 0.78f)).raycastTarget = false;
            UISkin.Img(UISkin.Stretch("kenar", rules, -2), UISkin.GoldSlot, new Color(0.8f, 0.8f, 0.88f, 0.8f)).type = Image.Type.Sliced;
            WowKit.Label(rules, "b", new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(600, 40), "Arena Rules", 30, WowKit.Title, TextAnchor.MiddleCenter, true);
            WowKit.Divider(rules, new Vector2(0.5f, 1), new Vector2(0, -70), 420);
            RulesBlock(rules, new Vector2(0.5f, 1), new Vector2(0, -268), 610, 23, 94);
        }

        public void SetLoading(float k)
        {
            if (loadFill) loadFill.fillAmount = k;
            if (loadPct) loadPct.text = Mathf.RoundToInt(k * 100) + "%";
        }

        // ================================================================== HUD
        Text score, timer, countdown, pName, eName, pHp, eHp, pRes, eRes, pBuffs, eBuffs, half;
        Image pHpF, eHpF, pResF, eResF;
        RectTransform buffBtn;
        readonly List<(Image cd, Text cdText, Image frame, Text cost)> slots = new List<(Image, Text, Image, Text)>();

        public void ShowHUD()
        {
            Clear();
            foreach (Transform c in hud) Destroy(c.gameObject);
            slots.Clear();
            hud.gameObject.SetActive(true);
            var p = m.player; var e = m.enemy;

            // Üst orta: tur skoru + süre
            var top = R(hud, "skor", new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(460, 84));
            Panel(top);
            score = TR(top, "s", Mid, new Vector2(0, 14), new Vector2(440, 40), "", 30, UISkin.Gold, TextAnchor.MiddleCenter, true);
            timer = TR(top, "t", Mid, new Vector2(0, -20), new Vector2(440, 30), "", 22, UISkin.Parchment);
            countdown = TR(hud, "geri", Mid, new Vector2(0, 330), new Vector2(900, 180), "", 130, UISkin.Gold, TextAnchor.MiddleCenter, true);

            // Birim çerçeveleri
            Frame(new Vector2(0, 1), new Vector2(300, -90), p, KS.Hex("ffcf6b"), out pName, out pHpF, out pHp, out pResF, out pRes, out pBuffs);
            Frame(new Vector2(1, 1), new Vector2(-300, -90), e, KS.Hex("c99bff"), out eName, out eHpF, out eHp, out eResF, out eRes, out eBuffs);
            half = TR(hud, "yari", new Vector2(0, 1), new Vector2(300, -245), new Vector2(520, 32), "", 22, UISkin.Parchment);
            // WoW mini harita (sağ üst, rakip çerçevesinin altında)
            miniMap = ArenaMiniMap.Create(hud, m, new Vector2(1, 1), new Vector2(-150, -340), 230f);
            // Büyü çubukları (WoW cast bar): birim çerçevelerinin altında
            pCast = CastBar(new Vector2(0, 1), new Vector2(300, -205));
            eCast = CastBar(new Vector2(1, 1), new Vector2(-560, -205));

            // Yetenek çubuğu (WoW eylem çubuğu): taş zemin yuvaları, sarmaşık çerçeve, bekleme süresi saat gibi döner
            int n = p.abilities.Length;
            var bar = R(hud, "cubuk", new Vector2(0.5f, 0), new Vector2(0, 92), new Vector2(n * 126 + 50, 150));
            var plate = PackSprite(PackLinks.I != null ? PackLinks.I.uiBarFrame2 : null, new Vector4(60, 30, 60, 30));
            if (plate != null) { var pi = UISkin.Img(bar, plate, Color.white, "plaka"); pi.type = Image.Type.Sliced; pi.pixelsPerUnitMultiplier = 0.75f; }
            else Panel(bar);
            var slotBg = PackSprite(PackLinks.I != null ? PackLinks.I.uiSlotBg : null, Vector4.zero);
            var slotFr = PackSprite(PackLinks.I != null ? PackLinks.I.uiSlotFrame : null, Vector4.zero);
            for (int i = 0; i < n; i++)
            {
                var a = p.abilities[i]; int idx = i;
                var slot = R(bar, "y" + i, new Vector2(0, 0.5f), new Vector2(88 + i * 126, 4), new Vector2(112, 112));
                if (slotBg != null) UISkin.Img(slot, slotBg, Color.white, "zemin");
                var iconRt = UISkin.Stretch("ikon", slot, slotFr != null ? 13 : 4);
                var frame = UISkin.Img(iconRt, UISkin.AbilityIcon(a.icon, a.color), Color.white);
                frame.raycastTarget = true;
                var b = slot.gameObject.AddComponent<Button>(); b.targetGraphic = frame;
                b.onClick.AddListener(() => m.player?.Cast(idx));
                var cd = UISkin.Img(iconRt, UISkin.Round, new Color(0, 0, 0, 0.7f), "cd");
                cd.type = Image.Type.Filled; cd.fillMethod = Image.FillMethod.Radial360; cd.fillOrigin = (int)Image.Origin360.Top; cd.fillClockwise = false; cd.fillAmount = 0;
                if (slotFr != null) UISkin.Img(UISkin.Stretch("cerceve", slot, -8), slotFr, Color.white);
                else UISkin.Img(UISkin.Stretch("cerceve", slot, -3), UISkin.Ring, UISkin.Gold);
                var cdt = TR(slot, "cdt", Mid, Vector2.zero, new Vector2(100, 60), "", 38, Color.white, TextAnchor.MiddleCenter, true);
                var key = TR(slot, "k", new Vector2(0, 1), new Vector2(20, -16), new Vector2(40, 30), a.key, 22, UISkin.Parchment, TextAnchor.MiddleLeft, true);
                key.gameObject.AddComponent<Outline>().effectColor = Color.black;
                var cost = TR(slot, "m", new Vector2(1, 0), new Vector2(-24, 16), new Vector2(60, 26), a.cost > 0 ? a.cost.ToString("0") : "", 18, Color.Lerp(ChampInfo.ResourceColor(p.champ), Color.white, 0.35f), TextAnchor.MiddleRight, true);
                cost.gameObject.AddComponent<Outline>().effectColor = Color.black;
                TR(slot, "ad", new Vector2(0.5f, 1), new Vector2(0, 18), new Vector2(150, 26), a.name, 16, new Color(1f, 0.95f, 0.85f, 0.85f));
                // WoW yetenek ipucu
                var tipA = new WowItem(a.name, Color.white);
                tipA.L(a.cost > 0 ? a.cost.ToString("0") + " " + p.ResourceName : "No cost", a.cooldown > 0 ? (a.cooldown >= 60 ? (a.cooldown / 60f).ToString("0.#") + " min" : a.cooldown.ToString("0.#") + " sec") + " cooldown" : null);
                tipA.L(a.desc ?? "", null, WowKit.Yellow);
                tipA.footer = "Key: " + a.key + (a.k2 != KeyCode.None ? " / " + a.k2 : "") + (a.prepOk ? "   ·   usable in the waiting room" : "");
                slot.gameObject.AddComponent<WowTipTrigger>().item = tipA;
                slots.Add((cd, cdt, frame, cost));
            }
            // WoW mikro menü (sağ alt): karakter (C) ve çanta (Shift+B)
            MicroButton(new Vector2(-196, 70), ArenaGear.SlotSprite("Chest"), new WowItem("Character Info", Color.white).L("Shows your equipment and stats.", null, WowKit.Yellow).L("Key: C"),
                () => ArenaCharacterSheet.Toggle(screen, m.player != null ? m.player.champ : Champion.Rogue));
            MicroButton(new Vector2(-86, 70), WowKit.UI("sack"), new WowItem("Backpack", Color.white).L("16 slot bag", null, WowKit.Yellow).L("Key: Shift+B"), ToggleBag);
            // Bekleme odasında inceleme düğmesi (I)
            inspectBtn = (RectTransform)UISkin.WowButton(hud, "Inspect (I)", new Vector2(0.5f, 0), new Vector2(n * 64 + 150, 95), new Vector2(230, 84), () => ToggleInspect(m.player), 28).transform;
            // Bekleme odasında sınıf buff'ı düğmesi
            buffBtn =(RectTransform)UISkin.WowButton(hud, "Apply " + ArenaFighter.ClassBuffName(p.champ) + "  (B)", new Vector2(0.5f, 0), new Vector2(0, 215), new Vector2(620, 80), () => { m.player?.ApplyClassBuff(); }, 28).transform;
        }

        void MicroButton(Vector2 pos, Sprite icon, WowItem tip, System.Action click)
        {
            WowKit.ItemSlot(hud, "mikro" + pos.x, new Vector2(1, 0), pos, 96, icon, KS.Hex("c8b070"), tip, null, null, click);
        }

        ArenaMiniMap miniMap;
        (RectTransform root, Image fill, Text label) pCast, eCast;
        (RectTransform, Image, Text) CastBar(Vector2 anchor, Vector2 pos)
        {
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
            cb.fill.fillAmount = f.unit.CastPct;
            cb.fill.color = f.IsWarlock ? KS.Hex("b77bff") : KS.Hex("ffc13a");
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

        /// <summary>WoW birim çerçevesi: yuvarlak portre (altın halka, sınıf amblemi), taş isim plakası, can + kaynak çubukları, bufflar.</summary>
        void Frame(Vector2 anchor, Vector2 pos, ArenaFighter f, Color nameCol, out Text name, out Image hpF, out Text hp, out Image resF, out Text res, out Text buffs)
        {
            bool right = anchor.x > 0.5f;
            var fr = R(hud, "cerceve", anchor, pos, new Vector2(560, 170));
            // Hafif koyu hale (kutu değil): WoW çerçeveleri sahnenin üstünde yüzer
            UISkin.Img(R(fr, "hale", Mid, Vector2.zero, new Vector2(700, 280)), UISkin.Soft, new Color(0, 0, 0, 0.55f)).raycastTarget = false;
            float px = right ? 480 : 80, bx = right ? -60 : 60;
            // Portre
            var por = R(fr, "portre", new Vector2(0, 0.5f), new Vector2(px, 0), new Vector2(136, 136));
            var mask = UISkin.Img(por, UISkin.Round, Color.white, "maske"); mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            mask.color = new Color(0.08f, 0.07f, 0.1f);
            UISkin.Img(UISkin.Stretch("amblem", mask.transform, 6), UISkin.AbilityIcon(ChampInfo.IconId(f.champ), ChampInfo.IconColor(f.champ)), Color.white);
            UISkin.Img(UISkin.Stretch("halka", por, -6), UISkin.Ring, UISkin.Gold);
            UISkin.Img(UISkin.Stretch("halka2", por, -1), UISkin.Ring, new Color(0.25f, 0.17f, 0.05f, 0.9f));
            // Rütbe rozeti (portrenin altında)
            int rating = f.isPlayer ? ArenaSave.Data.rating : m.enemyRating;
            var rk = ArenaRanks.Of(rating);
            var badge = R(por, "rozet", new Vector2(0.5f, 0), new Vector2(0, -4), new Vector2(112, 30));
            UISkin.Img(badge, UISkin.Bar, new Color(0.05f, 0.04f, 0.06f, 0.95f));
            UISkin.Img(UISkin.Stretch("k", badge, -1), UISkin.GoldSlot, new Color(1, 1, 1, 0.9f)).type = Image.Type.Sliced;
            T(badge, rk.name, 16, rk.color, TextAnchor.MiddleCenter, true);
            // İsim plakası
            var np = R(fr, "plaka", new Vector2(0.5f, 1), new Vector2(bx, -30), new Vector2(390, 50));
            var plateSpr = PackSprite(PackLinks.I != null ? PackLinks.I.uiNamePlate : null, new Vector4(60, 30, 60, 30));
            if (plateSpr != null) { var pi = UISkin.Img(np, plateSpr, Color.white); pi.type = Image.Type.Sliced; pi.pixelsPerUnitMultiplier = 124f / 50f; }
            name = T(np, f.displayName, 26, nameCol, TextAnchor.MiddleCenter, true);
            name.gameObject.AddComponent<Outline>().effectColor = Color.black;
            // Can ve kaynak çubukları
            var pl = PackLinks.I;
            hpF = FramedBar(fr, "can", new Vector2(0.5f, 1), new Vector2(bx, -80), new Vector2(390, 46), pl != null ? pl.uiHpFill : null, Color.white, KS.Hex("3fbf4a"), out hp, 20);
            resF = FramedBar(fr, "kaynak", new Vector2(0.5f, 1), new Vector2(bx, -118), new Vector2(390, 32), pl != null ? pl.uiEnergyFill : null,
                f.IsRogue ? Color.white : f.IsWarrior ? new Color(1f, 0.38f, 0.32f) : f.IsHunter ? new Color(1f, 0.7f, 0.4f) : new Color(0.45f, 0.6f, 1f), ChampInfo.ResourceColor(f.champ), out res, 15);
            buffs = TR(fr, "b", new Vector2(0.5f, 1), new Vector2(bx, -152), new Vector2(390, 28), "", 17, UISkin.Parchment, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            buffs.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
        }

        public void SetCountdown(int n)
        {
            if (!countdown) return;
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

        static string Buffs(ArenaFighter f, bool viewerIsOwner)
        {
            var l = new List<string>();
            if (f.classBuff) l.Add(f.IsRogue ? "<color=#7dff6a>Venom</color>" : f.IsWarrior ? "<color=#ff9a4a>Fury x" + f.furyStacks + "</color>" : f.IsHunter ? "<color=#abd473>Keen Eye</color>" : "<color=#b8a6ff>Pact</color>");
            if (f.rootT > 0f) l.Add("<color=#8fe8ff>Frozen " + Mathf.CeilToInt(f.rootT) + "</color>");
            if (f.fearT > 0f) l.Add("<color=#d070ff>Feared " + Mathf.CeilToInt(f.fearT) + "</color>");
            if (f.unit.absorb > 0f) l.Add("<color=#e8e0ff>Bone Ward " + Mathf.CeilToInt(f.unit.absorb) + "</color>");
            if (f.bruteMight) l.Add(f.BruteActive ? "<color=#ffd36b>Brute's Might +20% " + Mathf.CeilToInt(f.mightT) + "s</color>" : "<color=#9a8a70>Brute's Might (inactive) " + Mathf.CeilToInt(f.mightT) + "s</color>");
            if (f.shoutT > 0) l.Add("<color=#ff6a4a>Shout +10%</color>");
            if (f.unit.stealthed && viewerIsOwner) l.Add("<color=#8fb8ff>Stealth</color>");
            if (f.slowT > 0 && !f.SlowImmune) l.Add("<color=#9ad0ff>Crippled -30%</color>");
            if (f.revealedT > 0) l.Add("<color=#ff6a4a>Revealed</color>");
            if (f.sightT > 0) l.Add("<color=#a6c0ff>Moon Sight " + Mathf.CeilToInt(f.sightT) + "</color>");
            if (f.dustT > 0) l.Add("<color=#cfe8ff>Disoriented</color>");
            if (f.unit.stunTime > 0) l.Add("<color=#fff07a>Stunned</color>");
            if (f.weapon != null) l.Add("<color=#ff9a3c>" + f.weapon.name + "</color>");
            return string.Join("  ", l);
        }

        public void ToggleBag() => ArenaBag.Toggle(screen, () => { if (m.phase == ArenaMatch.Phase.Lobby) ShowLobby(); });

        void Update()
        {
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
            score.text = "Round " + m.Round + "    " + m.PlayerWins + " : " + m.EnemyWins;
            if (m.phase == ArenaMatch.Phase.Prep) timer.text = "Gates open in " + Mathf.Max(1, Mathf.CeilToInt(m.PrepLength - m.PrepElapsed));
            else if (m.FightOn && !m.BarrierOpen) timer.text = "Clear your minions to lower the barrier";
            else { float left = Mathf.Max(0f, ArenaMatch.RoundLimit - m.FightTime); timer.text = Mathf.FloorToInt(left / 60f) + ":" + Mathf.FloorToInt(left % 60f).ToString("00"); }

            pHpF.fillAmount = p.unit.hp / p.unit.maxHp; pHp.text = Mathf.CeilToInt(p.unit.hp) + " / " + p.unit.maxHp.ToString("0");
            pResF.fillAmount = p.resource / p.maxResource; pRes.text = p.ResourceName + " " + Mathf.FloorToInt(p.resource);
            if (briefingBuff) briefingBuff.text = p.classBuff ? ArenaFighter.ClassBuffName(p.champ) + " is active." : "Apply " + ArenaFighter.ClassBuffName(p.champ) + " before the gates open (B).";
            if (briefingBuff) briefingBuff.color = p.classBuff ? WowKit.Uncommon : KS.Hex("ffb02e");
            string prep = m.phase == ArenaMatch.Phase.Prep ? "<color=#b9e4ff>Arena Preparation</color>  " : "";
            pBuffs.text = prep + Buffs(p, true);
            UpdateCast(pCast, p); UpdateCast(eCast, e);
            if (miniMap) miniMap.gameObject.SetActive(inspected == null);
            bool hidden = e.unit.stealthed;
            eHpF.fillAmount = e.unit.hp / e.unit.maxHp; eHp.text = hidden ? "Hidden" : Mathf.CeilToInt(e.unit.hp) + " / " + e.unit.maxHp.ToString("0");
            eHpF.color = hidden ? new Color(0.3f, 0.35f, 0.5f) : (eHpF.sprite != UISkin.Square ? Color.white : KS.Hex("3fbf4a"));
            eResF.fillAmount = e.resource / e.maxResource; eRes.text = e.ResourceName;
            eBuffs.text = prep + Buffs(e, false);
            half.text = p.bruteMight ? (p.BruteActive ? "Brute's Might: " + Mathf.CeilToInt(p.mightT) + " s left in your half" : "") : "";

            for (int i = 0; i < slots.Count && i < p.abilities.Length; i++)
            {
                var a = p.abilities[i]; var s = slots[i];
                s.cd.fillAmount = a.cd > 0 ? a.cd / a.cooldown : 0f;
                s.cdText.text = a.cd > 0.05f ? (a.cd >= 1f ? Mathf.CeilToInt(a.cd).ToString() : a.cd.ToString("0.0")) : "";
                bool usable = (m.FightOn || a.prepOk) && p.resource >= a.cost;
                s.frame.color = usable ? Color.white : new Color(0.45f, 0.45f, 0.5f);
                if (a.id == "stealth" && p.unit.stealthed) s.frame.color = new Color(0.6f, 0.8f, 1f);
            }
            if (buffBtn) buffBtn.gameObject.SetActive(m.phase == ArenaMatch.Phase.Prep && !p.classBuff && inspected == null);
            if (inspectBtn) inspectBtn.gameObject.SetActive(m.phase == ArenaMatch.Phase.Prep && inspected == null);
            if (m.phase != ArenaMatch.Phase.Prep && countdown.text != "" && m.phase != ArenaMatch.Phase.Loading) countdown.text = "";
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
        class OverBar { public RectTransform rt; public Image fill; public Text name; }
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
                        var ob = new OverBar { rt = rt, fill = Fill(rt, Color.white) };
                        ob.name = TR(rt, "ad", Mid, new Vector2(0, 22), new Vector2(260, 28), "", 18, Color.white, TextAnchor.MiddleCenter, true);
                        barPool.Add(ob);
                    }
                    var b = barPool[n++];
                    b.rt.gameObject.SetActive(true);
                    b.rt.position = sp;
                    var f = u.GetComponent<ArenaFighter>();
                    bool big = f != null || u.isElite;
                    b.rt.sizeDelta = new Vector2(big ? 150 : 90, big ? 16 : 11);
                    b.fill.fillAmount = u.hp / Mathf.Max(1f, u.maxHp);
                    b.fill.color = u.team == Team.Player ? KS.Hex("3fbf4a") : u.team == Team.Enemy ? KS.Hex("d84040") : KS.Hex("e8c040");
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
            var o = toast.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.95f); o.effectDistance = new Vector2(2, -2);
            toastT = 3.8f;
        }

        // ------------------------------------------------------------------ Arena kuralları (yalnız maç öncesi: yükleme + bekleme odası)
        public static readonly (string icon, Color col, string text)[] Rules =
        {
            ("gate", KS.Hex("ffd36b"), "Gates open when the countdown reaches 1. Each side's minion pack storms into its own half."),
            ("brute", KS.Hex("ff9a3c"), "Clear your minions to lower the barrier. The first Brute slain grants <color=#ffd36b>Brute's Might</color>: +20% damage for 45 s while its owner stays in their own half (golden ring)."),
            ("orb", KS.Hex("9fc2ff"), "45 seconds after the barrier falls, <color=#9fc2ff>Moon Sight</color> orbs appear on the flanks: they reveal stealth."),
            ("los", KS.Hex("c99bff"), "Break line of sight behind the monuments. Best of 3 rounds."),
        };

        /// <summary>Bekleme odası takipçisi için kısa sürüm (küçük alanda okunur).</summary>
        public static readonly string[] RulesShort =
        {
            "Gates open at 1: minions storm both halves.",
            "Kill your minions to drop the barrier. First Brute kill: <color=#ffd36b>Brute's Might</color> (+20% in own half, 45 s).",
            "<color=#9fc2ff>Moon Sight</color> orbs reveal stealth (45 s after the barrier).",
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
        public void ShowBriefing(bool on)
        {
            if (briefing) Destroy(briefing.gameObject);
            if (!on) return;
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
            var rt = R(overlay, "raidUyari", new Vector2(0.5f, 1), new Vector2(0, -530), new Vector2(1700, 64));
            warnings.Add(rt);
            var t = T(rt, text, 44, col, TextAnchor.MiddleCenter, true);
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.9f); o.effectDistance = new Vector2(2, -2);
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
            var t = T(rt, text, 96, UISkin.Gold, TextAnchor.MiddleCenter, true);
            float time = 0, total = hold + 0.8f;
            while (time < total)
            {
                time += Time.unscaledDeltaTime;
                float a = time < 0.3f ? time / 0.3f : time > total - 0.5f ? (total - time) / 0.5f : 1f;
                if (rt == null || t == null) yield break;   // sonuç ekranı pankartı erken silebilir
                t.color = new Color(t.color.r, t.color.g, t.color.b, a);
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
            Panel(p);
            TR(p, "b", new Vector2(0.5f, 1), new Vector2(0, -75), new Vector2(1200, 100), won ? "VICTORY" : "DEFEAT", 96, won ? UISkin.Gold : KS.Hex("d86060"), TextAnchor.MiddleCenter, true);
            TR(p, "r", new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1200, 44), m.map != null ? m.map.name + "   ·   Rounds " + m.PlayerWins + " : " + m.EnemyWins : "Rounds " + m.PlayerWins + " : " + m.EnemyWins, 30, UISkin.Parchment);

            // WoW arena skor tablosu: takım satırları (altın = biz, mor = rakip)
            var tb = R(p, "tablo", new Vector2(0.5f, 1), new Vector2(0, -330), new Vector2(1260, 260));
            UISkin.Img(tb, UISkin.Soft, new Color(0, 0, 0, 0.5f));
            string[] heads = { "Name", "Champion", "Killing Blows", "Damage Done", "Damage Taken", "Dodges", "Rating" };
            float[] xs = { -450, -215, -45, 125, 295, 440, 560 };
            for (int i = 0; i < heads.Length; i++)
                TR(tb, "h" + i, new Vector2(0.5f, 1), new Vector2(xs[i], -40), new Vector2(i == 0 ? 280 : 150, 52), heads[i], 20, UISkin.Gold, TextAnchor.MiddleCenter, true);
            int eDelta = -Mathf.RoundToInt(delta * 0.9f);
            void Row(int idx, Color tint, string name, string champ, int kb, float dealt, float taken, int dodges, string rating)
            {
                float y = -100 - idx * 80;
                var band = R(tb, "satir" + idx, new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(1230, 68));
                UISkin.Img(band, UISkin.Square, new Color(tint.r, tint.g, tint.b, 0.16f));
                string[] vals = { name, champ, kb.ToString(), Mathf.RoundToInt(dealt).ToString("N0"), Mathf.RoundToInt(taken).ToString("N0"), dodges.ToString(), rating };
                for (int i = 0; i < vals.Length; i++)
                    TR(tb, "v" + idx + "_" + i, new Vector2(0.5f, 1), new Vector2(xs[i], y), new Vector2(i == 0 ? 280 : 150, 40), vals[i], i == 0 ? 28 : 26,
                        i == 0 ? tint : i == 6 ? (vals[i].StartsWith("+") ? KS.Hex("8fe08a") : KS.Hex("ff8a7a")) : UISkin.Parchment, TextAnchor.MiddleCenter, i == 0);
            }
            string myName = ChampInfo.Name(m.playerChamp);
            Row(0, KS.Hex("ffcf6b"), myName, ChampInfo.Class(m.playerChamp), m.MatchKillsP, m.MatchDealtP, m.MatchTakenP, m.MatchDodgeP, (delta >= 0 ? "+" : "") + delta);
            Row(1, KS.Hex("b77bff"), m.enemyName, ChampInfo.Class(m.enemyChamp), m.MatchKillsE, m.MatchDealtE, m.MatchTakenE, m.MatchDodgeE, (eDelta >= 0 ? "+" : "") + eDelta);

            var rk = ArenaRanks.Of(d.rating);
            TR(p, "rt", new Vector2(0.5f, 1), new Vector2(0, -510), new Vector2(1200, 56), "Rating " + oldRating + "  →  " + d.rating + "   (" + (delta >= 0 ? "+" : "") + delta + ")", 38, delta >= 0 ? KS.Hex("8fe08a") : KS.Hex("ff8a7a"), TextAnchor.MiddleCenter, true);
            TR(p, "rk", new Vector2(0.5f, 1), new Vector2(0, -572), new Vector2(1200, 52), rankUp ? "NEW RANK: " + ArenaRanks.Of(d.bestRating).name + "!" : rk.name, rankUp ? 44 : 34, rk.color, TextAnchor.MiddleCenter, true);
            var coin = R(p, "sikke", new Vector2(0.5f, 1), new Vector2(-160, -645), new Vector2(60, 60));
            UISkin.Img(coin, UISkin.Coin, MoonCoin);
            TR(p, "c", new Vector2(0.5f, 1), new Vector2(40, -645), new Vector2(380, 56), "+" + coins + " Moon Coins", 36, MoonCoin, TextAnchor.MiddleLeft, true);
            if (rankUp) TR(p, "u", new Vector2(0.5f, 1), new Vector2(0, -705), new Vector2(1200, 36), "New legendary weapons may be unlocked in the Armory.", 22, Dim);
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
            UISkin.Img(UISkin.Stretch("isik", modelArea, 10), UISkin.Soft, new Color(ChampInfo.ClassColor(c).r, ChampInfo.ClassColor(c).g, ChampInfo.ClassColor(c).b, 0.4f)).raycastTarget = false;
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
            WowKit.Label(p, "wn", Mid, new Vector2(mx + 120, wy + 16), new Vector2(300, 34), wName, 25, rc, TextAnchor.MiddleLeft, true);
            WowKit.Label(p, "wt", Mid, new Vector2(mx + 120, wy - 18), new Vector2(300, 26), rogue ? "Main Hand + Off Hand Daggers" : ChampInfo.WeaponType(c), 18, new Color(1, 1, 1, 0.6f), TextAnchor.MiddleLeft);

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
                c == Champion.Rogue ? "Dodge" : c == Champion.Warrior ? "Parry" : "Critical Strike", c == Champion.Rogue ? "13%" : c == Champion.Warrior ? "4%" : c == Champion.Hunter ? "16%" : "10%" };
            Rows(p, me, cx, 90, colW);
            WowKit.Section(p, Mid, new Vector2(cx, -110), colW, "Arena");
            string[] ar = { "Rank", rk.name, "Personal Rating", d.rating + "  (best " + d.bestRating + ")", "Wins / Losses", d.wins + " / " + d.losses, "Moon Coins", d.moonCoins.ToString("N0") };
            Rows(p, ar, cx, -150, colW, 1, rk.color);
            WowKit.Label(p, "kisayol", new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(900, 26), "Hover your weapon for details   ·   C close   ·   B bags", 17, new Color(1, 1, 1, 0.45f), TextAnchor.MiddleCenter);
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
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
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
        }
        void OnDestroy() { if (preview != null) Destroy(preview.gameObject); }
    }

    /// <summary>Sıra beklerken dönen halka.</summary>
    public class SpinFast : MonoBehaviour { void Update() => transform.Rotate(0, 0, -220f * Time.unscaledDeltaTime); }
}
