using UnityEngine;
using UnityEngine.UI;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Ranked Market (kullanıcı 3.12: "mağaza UI'ı basit olmasın, WoW tarzı item satın alma olsun"). WoW tüccar penceresi:
    /// solda sınıf sekmeleri, ortada o sınıfın silahları (en üstte efsanevi, turuncu çerçeve, şartlar kırmızı/beyaz satırlar,
    /// puan ilerleme çubuğu), sağda "Dressing Room" (seçili silah karakterin elinde, sürükleyince döner), altta para.
    /// Satın alma WoW'daki gibi onay penceresi ister. Efsanevi silahlar: Wrathful Gladiator unvanı + 2800 puan.
    /// </summary>
    public static class ArenaMarket
    {
        static Champion tab;
        static string selected;       // Dressing Room'daki silah (null = standart silah)
        static RectTransform root;
        static Transform screenRef;
        static ArenaUI owner;

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f), TopLeft = new Vector2(0, 1), TopRight = new Vector2(1, 1);
        static RectTransform R(Transform p, string n, Vector2 a, Vector2 pos, Vector2 size) => UISkin.Rect(n, p, a, Mid, pos, size);
        static Text L(Transform p, string n, Vector2 a, Vector2 pos, Vector2 size, string s, int fs, Color c, TextAnchor al = TextAnchor.MiddleLeft, bool title = false)
            => WowKit.Label(p, n, a, pos, size, s, fs, c, al, title);

        /// <summary>Arena176: altın harf setinde harf aralığını açar (pazar yazıları "sıkışmış" görünüyordu).</summary>
        static Text Air(Text t, float track = 0.06f)
        {
            if (t == null) return t;
            var g = t.GetComponentInChildren<GoldText>(true);
            if (g != null) { g.track = track; g.SetVerticesDirty(); }
            return t;
        }

        public static void Open(Transform screen, ArenaUI ui)
        {
            owner = ui; screenRef = screen;
            // Her açılışta lobide seçili şampiyonun sekmesi (bot 67: Hunter/Warlock seçiliyken market hep Warrior sekmesinde açılıyordu)
            tab = ChampInfo.FromKey(ArenaSave.Data.champion);
            var eq = ArenaShop.Equipped(ChampInfo.Key(tab));
            if (selected == null || ArenaShop.Get(selected) == null || ArenaShop.Get(selected).champion != ChampInfo.Key(tab) || !ArenaShop.Get(selected).Legendary)
                selected = Legendary(tab)?.id ?? eq?.id;
            Build(screen);
        }

        static void Close()
        {
            WowTooltip.Hide();
            if (root != null) Object.Destroy(root.gameObject);
            root = null;
        }

        /// <summary>Arena174: Esc önce açık Legendary penceresini kapatsın (üstüne oyun menüsü açılıyordu).</summary>
        public static bool TryClose() { if (root == null) return false; Close(); return true; }

        static void Rebuild() { Close(); if (screenRef != null) Build(screenRef); }
        /// <summary>Kuşanma/satın alma sonrası: lobi (kartlardaki silah) yenilenir, pazar yeniden açılır.</summary>
        static void Refresh() { Close(); owner?.ShowLobby(); if (screenRef != null) Build(screenRef); }

        public static ArenaWeapon Legendary(Champion c)
        {
            foreach (var w in ArenaShop.Weapons) if (w.champion == ChampInfo.Key(c) && w.Legendary) return w;
            return null;
        }

        public static Sprite Icon(Champion c, ArenaWeapon w)
        {
            var s = ArenaUI.WeaponIcon(ChampInfo.Key(c), w);
            return s != null ? s : UISkin.AbilityIcon(ChampInfo.IconId(c), w != null ? w.color : ChampInfo.IconColor(c));
        }

        static string Kind(Champion c) => c switch { Champion.Rogue => "Daggers (pair)", Champion.Warrior => "Two-Hand Sword", Champion.Hunter => "Gun", _ => "Staff" };

        static void Build(Transform screen)
        {
            var d = ArenaSave.Data;
            root = UISkin.Stretch("RankedMarket", screen);
            UISkin.Img(root, UISkin.Square, new Color(0, 0, 0, 0.66f)).raycastTarget = true;
            // Kullanıcı (Arena170): "Ranked Market sekmesi çok mantıksız, legendary için güzel bir şey tasarla" → pazar yalnız efsanevi
            // silah satıyor; pencere doğrudan "Legendary" vitrini (Weapons/Legendary sekmeleri kalktı).
            var p = WowKit.Window(root, "p", Mid, new Vector2(30, -10), new Vector2(1600, 980), "Legendary Weapons", Close);

            // Üst satır: unvan, puan, seri (WoW PvP penceresi başlığı gibi)
            var rank = ArenaRanks.Of(d.rating);
            string hex = ColorUtility.ToHtmlStringRGB(rank.color);
            L(p, "unvan", TopLeft, new Vector2(400, -92), new Vector2(700, 40),
                "<color=#" + hex + ">" + rank.name + "</color>   <color=#c8b88a>·</color>   Rating <b>" + d.rating.ToString("N0") + "</b>" +
                (d.winStreak >= 2 ? "   <color=#c8b88a>·</color>   <color=#ffb347>Win streak ×" + d.winStreak + "</color>" : ""), 26, UISkin.Parchment, TextAnchor.MiddleLeft, true);
            WowKit.Money(p, TopRight, new Vector2(-250, -92), d.moonCoins);

            // Sınıf sekmeleri (pencerenin solunda, WoW büyü kitabı sekmeleri gibi)
            for (int i = 0; i < ChampInfo.All.Length; i++)
            {
                var c = ChampInfo.All[i];
                bool on = c == tab;
                var t = R(p, "sekme" + c, TopLeft, new Vector2(on ? -46 : -40, -190 - i * 116), new Vector2(on ? 100 : 88, on ? 100 : 88));
                var bg = UISkin.Img(t, UISkin.WowPart("kit_slot_navy", Vector4.zero) ?? WowKit.UI("slot") ?? UISkin.Square, on ? Color.white : new Color(0.6f, 0.6f, 0.65f));   // Arena174: lacivert-altın yuva
                bg.raycastTarget = true;
                // Arena176 (kullanıcı: "legendary simgelerini koy, parlak dursunlar"): sekmede sınıfın efsanevi silah simgesi
                var lgw = Legendary(c);
                if (on) { var tg = UISkin.Img(UISkin.Stretch("efsIsik", t, -26), UISkin.Soft, new Color(1f, 0.5f, 0.08f, 0.7f)); tg.raycastTarget = false; tg.gameObject.AddComponent<PulseAlpha>().Set(tg, 0.4f, 0.95f, 2.6f); tg.transform.SetAsFirstSibling(); }
                var ic = UISkin.Img(UISkin.Stretch("ikon", t, 10), lgw != null ? Icon(c, lgw) : UISkin.AbilityIcon(ChampInfo.IconId(c), ChampInfo.IconColor(c)), on ? Color.white : new Color(0.72f, 0.72f, 0.72f));
                ic.raycastTarget = false;
                UISkin.Img(UISkin.Stretch("kenar", t, -4), UISkin.Ring, on ? ChampInfo.ClassColor(c) : new Color(0.45f, 0.4f, 0.3f)).raycastTarget = false;
                var cc = c;
                var tip = new WowItem(ChampInfo.Name(c), ChampInfo.ClassColor(c)).L(ChampInfo.Class(c), null, WowKit.Yellow);
                var trg = t.gameObject.AddComponent<WowTipTrigger>(); trg.item = tip;
                trg.onUse = () => { AudioFX.Play("click", 0.5f, 0); tab = cc; selected = Legendary(cc)?.id; Rebuild(); };
            }

            // Kullanıcı (4.12): "her karakterin legendary sekmesi ayrı olsun" — pencerenin üstünde Weapons / Legendary sekmeleri
            if (legendView) { LegendaryView(p, d); return; }

            // ---- Orta: silahlar
            string champ = ChampInfo.Key(tab);
            WowKit.Section(p, TopLeft, new Vector2(520, -150), 900, ChampInfo.Name(tab) + " — " + ChampInfo.Class(tab) + " weapons");
            var leg = Legendary(tab);
            if (leg != null) LegendaryRow(p, leg, d);
            // Kullanıcı (4.12): "her classın satılacak 1 efsanevi silahı olsun şimdilik" → pazarda yalnız efsanevi satılır.
            // Eski arena silahları (ArenaShop.Weapons'ta duruyor) satıştan kalktı; daha önce alınanlar çantadan kuşanılmaya devam eder.

            DressingRoom(p, d);
            L(p, "not", new Vector2(0.5f, 0), new Vector2(-290, 46), new Vector2(980, 30),
                "Win rated matches: 13–19 rating each, more for every win in a row (40 from the 5th straight win).", 18, new Color(0.8f, 0.75f, 0.6f, 0.85f), TextAnchor.MiddleCenter);
        }

        static bool legendView = true;

        /// <summary>Pencere üstü görünüm sekmesi (WoW pencere sekmesi gibi): seçili olan parlak altın, diğeri soluk.</summary>
        static void ViewTab(Transform p, string label, Vector2 pos, bool on, System.Action pick)
        {
            var t = R(p, "gorunum" + label, TopLeft, pos, new Vector2(200, 44));
            var bg = UISkin.Img(t, UISkin.Square, on ? new Color(0.22f, 0.12f, 0.02f, 0.92f) : new Color(0.05f, 0.05f, 0.07f, 0.8f));
            bg.raycastTarget = true;
            Color c = label == "Legendary" ? WowKit.Legendary : WowKit.Title;
            UISkin.Img(UISkin.Stretch("kenar", t, -2), UISkin.GoldSlot, on ? c : new Color(0.5f, 0.45f, 0.35f, 0.8f)).type = Image.Type.Sliced;
            L(t, "t", Mid, Vector2.zero, new Vector2(190, 42), label, 22, on ? c : new Color(0.75f, 0.7f, 0.6f), TextAnchor.MiddleCenter, true);
            var b = t.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { if (on) return; AudioFX.Play("click", 0.5f, 0); pick(); Rebuild(); });
        }

        /// <summary>Efsanevi sekme: pencerenin tamamında sınıfın efsanevi savaş sahnesi (ChatGPT, Resources/Arena/Legendary/Legendary_{sınıf}),
        /// solda altta efsanevi satırı (şartlar, puan, fiyat), sağda silahın 3D modeli kendi etrafında döner + satın al / kuşan.</summary>
        static void LegendaryView(Transform p, ArenaData d)
        {
            var leg = Legendary(tab);
            selected = leg?.id;
            var art = Resources.Load<Texture2D>("Arena/Legendary/Legendary_" + ChampInfo.Key(tab));
            if (art != null)
            {
                var bgr = UISkin.Stretch("efsaneviSahne", p, 26);
                bgr.SetSiblingIndex(2);   // pencere taşının ve iç gölgenin üstünde, çerçeve/başlık/sekmelerin altında
                var raw = bgr.gameObject.AddComponent<RawImage>(); raw.texture = art; raw.raycastTarget = false;
                // Kırpıp doldur (pencere içi ≈ 1.67; görsel 1672x941 ≈ 1.78)
                float A = (1600f - 52f) / (980f - 52f), I = art.width / (float)art.height;
                raw.uvRect = I > A ? new Rect((1f - A / I) * 0.5f, 0, A / I, 1) : new Rect(0, (1f - I / A) * 0.5f, 1, I / A);
                // Yazıların okunması için altta koyulaşma
                var dim = R(bgr, "altGolge", new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(1700, 520));
                UISkin.Img(dim, UISkin.Soft, new Color(0, 0, 0, 0.75f)).raycastTarget = false;
            }
            if (leg == null) return;
            LegendaryRow(p, leg, d, new Vector2(520, -736));
            DressingRoom(p, d, true);
            // Kullanıcı (Arena176): "boşluk kısmında 3D karakterin elinde göster silahı" — sahnenin önünde şampiyon efsanevi silahıyla
            {
                var ca = R(p, "kahraman", TopLeft, new Vector2(560, -352), new Vector2(560, 560));
                var cg = UISkin.Img(UISkin.Rect("zeminIsik", ca, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(520, 150)), UISkin.Soft, new Color(1f, 0.55f, 0.15f, 0.55f));
                cg.raycastTarget = false;
                var cp = ArenaModelPreview.Create(tab, leg, 62f, 560, 560);
                var craw = UISkin.Stretch("rt", ca).gameObject.AddComponent<RawImage>(); craw.texture = cp.rt; craw.raycastTarget = true;
                var cpo = ca.gameObject.AddComponent<PreviewOwner>(); cpo.preview = cp; cpo.area = ca;
                // Kullanıcı (Arena178): "legendary kısmında karakterin elinde inceleyebilsin oyuncu silahı 3D görünümle" —
                // büyüteç düğmesi / tekerlek / çift tık: kamera eldeki silaha yaklaşır; sürükleyince karakter (ve silah) döner
                cp.inspectable = true;
                var ib = R(ca, "incele", new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(250, 48));
                UISkin.Img(ib, UISkin.Square, new Color(0.08f, 0.04f, 0.01f, 0.85f)).raycastTarget = true;
                UISkin.Img(UISkin.Stretch("kenar", ib, -2), UISkin.GoldSlot, WowKit.Legendary).type = Image.Type.Sliced;
                var it = L(ib, "t", Mid, Vector2.zero, new Vector2(240, 44), "Inspect Weapon", 21, WowKit.Legendary, TextAnchor.MiddleCenter, true);
                var ibtn = ib.gameObject.AddComponent<Button>(); ibtn.transition = Selectable.Transition.None;
                ibtn.onClick.AddListener(() => { AudioFX.Play("click", 0.5f, 0); cp.ToggleInspect(); it.text = cp.Inspecting ? "Show Champion" : "Inspect Weapon"; });
                L(ca, "ipucu", new Vector2(0.5f, 1), new Vector2(0, -64), new Vector2(520, 22), "Drag to rotate  ·  Scroll to zoom on the weapon", 15, new Color(1, 1, 1, 0.55f), TextAnchor.MiddleCenter);
            }
        }

        /// <summary>Efsanevi satır: geniş, turuncu parıltılı çerçeve, şartlar (unvan + puan) ve puan ilerleme çubuğu.</summary>
        static void LegendaryRow(Transform p, ArenaWeapon w, ArenaData d, Vector2? at = null)
        {
            var cell = R(p, "efsanevi", TopLeft, at ?? new Vector2(520, -300), new Vector2(900, 270));   // Arena176: "sıkışmış" → daha yüksek, ferah satır
            var glow = UISkin.Img(UISkin.Stretch("parilti", cell, -10), UISkin.Soft, new Color(1f, 0.5f, 0f, 0.28f)); glow.raycastTarget = false;
            var bg = UISkin.Img(cell, UISkin.Square, new Color(0.08f, 0.04f, 0.01f, 0.72f)); bg.raycastTarget = true;
            UISkin.Img(UISkin.Stretch("kenar", cell, -2), UISkin.GoldSlot, WowKit.Legendary).type = Image.Type.Sliced;
            Select(cell, w);
            bool owned = ArenaShop.Owns(w.id), eq = ArenaShop.Equipped(w.champion)?.id == w.id;
            // Parlak, dikkat çekici: simgenin arkasında nabız gibi atan turuncu ışık
            var sg = UISkin.Img(R(cell, "simgeIsik", new Vector2(0, 0.5f), new Vector2(100, 14), new Vector2(270, 270)), UISkin.Soft, new Color(1f, 0.5f, 0.05f, 0.8f));
            sg.raycastTarget = false; sg.gameObject.AddComponent<PulseAlpha>().Set(sg, 0.45f, 1f, 2.4f);
            var slotRt = WowKit.ItemSlot(cell, "ikon", new Vector2(0, 0.5f), new Vector2(100, 14), 150, Icon(tab, w), WowKit.Legendary,
                ArenaGear.Weapon(tab, w, false, Footer(w, owned, eq)), null, null, () => { selected = w.id; Rebuild(); });
            slotRt.gameObject.AddComponent<GlowPulse>();
            Air(L(cell, "etiket", TopLeft, new Vector2(530, -32), new Vector2(660, 26), "LEGENDARY", 18, WowKit.Legendary, TextAnchor.MiddleLeft, true), 0.14f);
            Air(L(cell, "ad", TopLeft, new Vector2(530, -72), new Vector2(660, 46), w.name, 33, WowKit.Legendary, TextAnchor.MiddleLeft, true));
            L(cell, "tur", TopLeft, new Vector2(530, -114), new Vector2(660, 28), Kind(tab) + "   ·   Item Level " + (245 + w.rankIndex * 6) + "   ·   +" + Mathf.RoundToInt(w.dmgPct * 100) + "% damage", 20, WowKit.Uncommon);
            // Şartlar (WoW: karşılanmayan şart kırmızı)
            bool rankOk = ArenaShop.RankOk(w), ratingOk = ArenaShop.RatingOk(w);
            var rk = ArenaRanks.All[w.rankIndex];
            L(cell, "sart1", TopLeft, new Vector2(530, -150), new Vector2(660, 28), (rankOk ? "✔ " : "✖ ") + "Requires " + rk.name, 20, rankOk ? Color.white : KS.Hex("ff3a2a"));
            L(cell, "sart2", TopLeft, new Vector2(530, -182), new Vector2(660, 28), (ratingOk ? "✔ " : "✖ ") + "Requires " + w.minRating.ToString("N0") + " personal rating", 20, ratingOk ? Color.white : KS.Hex("ff3a2a"));
            // Puan çubuğu: mevcut puan / 2800
            var bar = R(cell, "cubuk", TopLeft, new Vector2(450, -226), new Vector2(500, 22));
            UISkin.Img(bar, UISkin.Square, new Color(0, 0, 0, 0.7f)).raycastTarget = false;
            float f = Mathf.Clamp01(d.rating / (float)w.minRating);
            var fill = UISkin.Rect("dolgu", bar, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(2, 0), new Vector2((500 - 4) * f, 16));
            UISkin.Img(fill, UISkin.Square, ratingOk ? WowKit.Legendary : Color.Lerp(KS.Hex("8a3a12"), WowKit.Legendary, f)).raycastTarget = false;
            L(bar, "t", Mid, Vector2.zero, new Vector2(500, 22), d.rating.ToString("N0") + " / " + w.minRating.ToString("N0"), 15, Color.white, TextAnchor.MiddleCenter, true);
            Price(cell, new Vector2(1, 0), new Vector2(-96, 44), w, owned, eq, d, 170);
        }

        static void ItemRow(Transform p, ArenaWeapon w, ArenaData d, Vector2 pos)
        {
            var cell = R(p, "w" + w.id, TopLeft, pos, new Vector2(440, 118));
            var bg = UISkin.Img(cell, UISkin.Square, new Color(0, 0, 0, selected == w.id ? 0.55f : 0.32f)); bg.raycastTarget = true;
            if (selected == w.id) UISkin.Img(UISkin.Stretch("secili", cell, -2), UISkin.GoldSlot, new Color(1f, 0.85f, 0.4f, 0.9f)).type = Image.Type.Sliced;
            Select(cell, w);
            bool owned = ArenaShop.Owns(w.id), eq = ArenaShop.Equipped(w.champion)?.id == w.id;
            WowKit.ItemSlot(cell, "ikon", new Vector2(0, 0.5f), new Vector2(56, 0), 88, Icon(tab, w), WowKit.Epic,
                ArenaGear.Weapon(tab, w, false, Footer(w, owned, eq)), null, null, () => { selected = w.id; Rebuild(); });
            L(cell, "ad", TopLeft, new Vector2(270, -26), new Vector2(320, 30), w.name, 22, WowKit.Epic, TextAnchor.MiddleLeft, true);
            L(cell, "tur", TopLeft, new Vector2(270, -54), new Vector2(320, 24), "+" + Mathf.RoundToInt(w.dmgPct * 100) + "% damage", 17, WowKit.Uncommon);
            Price(cell, TopLeft, new Vector2(270, -86), w, owned, eq, d, 320);
        }

        static string Footer(ArenaWeapon w, bool owned, bool eq) => owned ? (eq ? "Equipped" : "Owned · click to preview") : "Click to preview in the Dressing Room";

        /// <summary>Fiyat satırı: sikke ikonu + sayı (yetmiyorsa kırmızı) ya da "Owned/Equipped".</summary>
        static void Price(Transform cell, Vector2 a, Vector2 pos, ArenaWeapon w, bool owned, bool eq, ArenaData d, float width = 220)
        {
            var pr = R(cell, "fiyat", a, pos, new Vector2(width, 30));
            if (owned) { L(pr, "t", Mid, Vector2.zero, new Vector2(width, 30), eq ? "Equipped" : "In your bags", 20, KS.Hex("9fd6ff"), TextAnchor.MiddleLeft, true); return; }
            var coin = UISkin.MoonCoin ?? WowKit.UI("coins");
            if (coin != null) { var ci = UISkin.Img(R(pr, "c", new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(26, 27)), coin, Color.white); ci.preserveAspect = true; ci.raycastTarget = false; }
            L(pr, "t", new Vector2(0, 0.5f), new Vector2(36 + (width - 40) * 0.5f, 0), new Vector2(width - 40, 30), w.price.ToString("N0"), 22, d.moonCoins >= w.price ? Color.white : KS.Hex("ff4a3a"), TextAnchor.MiddleLeft, true);
        }

        static void Select(RectTransform cell, ArenaWeapon w)
        {
            var b = cell.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { if (selected == w.id) return; AudioFX.Play("click", 0.45f, 0); selected = w.id; Rebuild(); });
        }

        /// <summary>Sağ panel: seçili silah karakterin elinde (3D, sürükleyince döner) + eylem düğmesi.</summary>
        static void DressingRoom(Transform p, ArenaData d, bool weaponOnly = false)
        {
            var w = ArenaShop.Get(selected);
            var box = R(p, "kabin", TopRight, new Vector2(-300, -502), new Vector2(500, 724));   // Arena174: üstteki Moon Coins satırını örtüyordu
            // Efsanevi sekmede kutu yarı saydam: arkadaki savaş sahnesi görünsün
            UISkin.Img(box, UISkin.Square, new Color(0.02f, 0.02f, 0.04f, weaponOnly ? 0.35f : 0.82f)).raycastTarget = true;
            UISkin.Img(UISkin.Stretch("kenar", box, -3), UISkin.GoldSlot, weaponOnly ? new Color(1f, 0.6f, 0.2f, 0.85f) : new Color(1, 1, 1, 0.7f)).type = Image.Type.Sliced;
            Air(L(box, "b", new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(460, 40), weaponOnly ? "Legendary Weapon" : "Dressing Room", 26, weaponOnly ? WowKit.Legendary : WowKit.Title, TextAnchor.MiddleCenter, true), 0.1f);
            var area = R(box, "model", new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(470, 480));
            var col = w != null ? w.color : ChampInfo.ClassColor(tab);
            UISkin.Img(UISkin.Stretch("isik", area, 30), UISkin.Soft, new Color(col.r, col.g, col.b, weaponOnly ? 0.5f : 0.35f)).raycastTarget = false;
            var prev = weaponOnly ? ArenaModelPreview.CreateWeapon(tab, w, 61f, 470, 480) : ArenaModelPreview.Create(tab, w, 60f, 470, 480);
            var raw = UISkin.Stretch("rt", area).gameObject.AddComponent<RawImage>(); raw.texture = prev.rt; raw.raycastTarget = true;
            var po = area.gameObject.AddComponent<PreviewOwner>(); po.preview = prev; po.area = area;
            if (!weaponOnly) L(area, "dondur", new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(300, 22), "Drag to rotate", 15, new Color(1, 1, 1, 0.4f), TextAnchor.MiddleCenter);
            string nm = w != null ? w.name : ChampInfo.DefaultWeapon(tab);
            Air(L(box, "ad", new Vector2(0.5f, 0), new Vector2(0, 196), new Vector2(470, 40), nm, 24, w == null ? WowKit.Epic : w.Legendary ? WowKit.Legendary : WowKit.Epic, TextAnchor.MiddleCenter, true));
            if (w == null) return;
            bool owned = ArenaShop.Owns(w.id), eq = ArenaShop.Equipped(w.champion)?.id == w.id;
            bool locked = !owned && !ArenaShop.Unlocked(w), poor = !owned && d.moonCoins < w.price;
            string status = owned ? (eq ? "Equipped" : "In your bags") : locked ? (!ArenaShop.RankOk(w) ? "Requires " + ArenaRanks.All[w.rankIndex].name : "Requires " + w.minRating.ToString("N0") + " rating")
                : poor ? "Not enough Moon Coins" : w.price.ToString("N0") + " Moon Coins";
            L(box, "durum", new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(470, 28), status, 19, owned ? KS.Hex("9fd6ff") : locked || poor ? KS.Hex("ff4a3a") : Color.white, TextAnchor.MiddleCenter);
            string label = eq ? "Unequip" : owned ? "Equip" : "Purchase";
            var btn = UISkin.WowButton(box, label, new Vector2(0.5f, 0), new Vector2(0, 76), new Vector2(320, 78), () =>
            {
                if (owned) { ArenaShop.Equip(w); AudioFX.Play("equip", 0.6f, 0); Refresh(); return; }
                if (locked || poor) { AudioFX.Play("wrong", 0.4f); owner?.RaidWarning(status, KS.Hex("ff3a2a")); return; }
                Confirm(w);
            }, 30);
            // Alınamıyor: buton soluk (SpriteSwap Image rengini ezdiğinden renk değil grup saydamlığı; tıklayınca sebep yine yazılır)
            if (!owned && (locked || poor)) { var cg = btn.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.45f; }
        }

        /// <summary>WoW satın alma onayı: "Are you sure you want to buy … for …?" Evet/Hayır.</summary>
        static void Confirm(ArenaWeapon w)
        {
            var dim = UISkin.Stretch("onay", root);
            UISkin.Img(dim, UISkin.Square, new Color(0, 0, 0, 0.55f)).raycastTarget = true;
            var box = WowKit.Window(dim, "k", Mid, Vector2.zero, new Vector2(760, 330), null, null);
            WowKit.ItemSlot(box, "ikon", new Vector2(0, 0.5f), new Vector2(100, 40), 104, Icon(tab, w), w.Legendary ? WowKit.Legendary : WowKit.Epic);
            L(box, "s", new Vector2(0.5f, 1), new Vector2(70, -86), new Vector2(520, 90),
                "Are you sure you want to purchase\n<color=#" + ColorUtility.ToHtmlStringRGB(w.Legendary ? WowKit.Legendary : WowKit.Epic) + ">[" + w.name + "]</color>?", 24, Color.white, TextAnchor.MiddleCenter, true);
            var pr = R(box, "fiyat", new Vector2(0.5f, 1), new Vector2(70, -158), new Vector2(260, 34));
            var coin = UISkin.MoonCoin ?? WowKit.UI("coins");
            if (coin != null) { var ci = UISkin.Img(R(pr, "c", new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(30, 31)), coin, Color.white); ci.preserveAspect = true; }
            L(pr, "t", new Vector2(0, 0.5f), new Vector2(150, 0), new Vector2(220, 34), w.price.ToString("N0") + " Moon Coins", 24, WowKit.Yellow, TextAnchor.MiddleLeft, true);
            UISkin.WowButton(box, "Purchase", new Vector2(0.5f, 0), new Vector2(-150, 64), new Vector2(250, 70), () =>
            {
                Object.Destroy(dim.gameObject);
                if (ArenaShop.Buy(w, out var why))
                {
                    AudioFX.Play("coin", 0.9f, 0); AudioFX.Play("levelup", 0.6f, 0);
                    owner?.RaidWarning((w.Legendary ? "Legendary acquired: " : "Acquired: ") + w.name, w.Legendary ? WowKit.Legendary : WowKit.Epic);
                    Refresh();
                }
                else { AudioFX.Play("wrong", 0.4f); owner?.RaidWarning(why, KS.Hex("ff3a2a")); }
            }, 28);
            UISkin.WowButton(box, "Cancel", new Vector2(0.5f, 0), new Vector2(150, 64), new Vector2(250, 70), () => { AudioFX.Play("click", 0.4f, 0); Object.Destroy(dim.gameObject); }, 28);
        }
    }
}
