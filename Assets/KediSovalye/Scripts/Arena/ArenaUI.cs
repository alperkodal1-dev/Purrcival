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
            s.referenceResolution = new Vector2(1920, 1080);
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
        static string ChampName(Champion c) => c == Champion.Rogue ? "Purrcival · Rogue" : "Aldric · Warrior";
        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

        void Clear()
        {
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
            TR(s, "sec", Mid, new Vector2(30, 330), new Vector2(900, 50), "Choose your champion", 34, UISkin.Parchment, TextAnchor.MiddleCenter, true);
            ChampionCard(s, Champion.Rogue, new Vector2(-210, 20));
            ChampionCard(s, Champion.Warrior, new Vector2(270, 20));

            // Sağ: düğmeler
            UISkin.WowButton(s, "Join Queue", new Vector2(1, 0.5f), new Vector2(-300, 120), new Vector2(460, 120), () => m.JoinQueue(), 44);
            Btn(s, "Legendary Armory", new Vector2(1, 0.5f), new Vector2(-300, -20), new Vector2(460, 90), ShowShop, 32);
            Btn(s, "Main Menu", new Vector2(1, 0.5f), new Vector2(-300, -130), new Vector2(460, 80), () => GameManager.I.ShowTitle(), 28);

            TR(s, "tuslar", new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1700, 44),
                "WASD move  ·  Space jump  ·  click to target / move  ·  1-6 abilities  ·  B class buff  ·  Tab target enemy", 24, Dim);
        }

        void ChampionCard(Transform s, Champion c, Vector2 pos)
        {
            var d = ArenaSave.Data;
            bool sel = (d.champion == "warrior") == (c == Champion.Warrior);
            var card = R(s, "kart" + c, Mid, pos, new Vector2(440, 560));
            var img = Panel(card, sel);
            var b = card.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(() => { d.champion = c == Champion.Rogue ? "rogue" : "warrior"; ArenaSave.Save(); AudioFX.Play("click", 0.5f, 0); ShowLobby(); });
            if (sel)
            {
                var ol = UISkin.Img(R(card, "secili", Mid, Vector2.zero, new Vector2(470, 590)), UISkin.Soft, new Color(1f, 0.85f, 0.4f, 0.35f));
                ol.transform.SetAsFirstSibling();
            }
            bool rogue = c == Champion.Rogue;
            var ic = R(card, "ikon", new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(130, 130));
            UISkin.Img(ic, UISkin.AbilityIcon(rogue ? "shadow" : "lion_cleave", rogue ? KS.Hex("6fb0ff") : KS.Hex("ffcf6b")), Color.white);
            TR(card, "ad", new Vector2(0.5f, 1), new Vector2(0, -195), new Vector2(400, 50), rogue ? "Sir Purrcival" : "Aldric", 40, sel ? UISkin.Gold : UISkin.Parchment, TextAnchor.MiddleCenter, true);
            TR(card, "rol", new Vector2(0.5f, 1), new Vector2(0, -240), new Vector2(400, 36), rogue ? "Rogue · Energy · 2200 HP" : "Warrior · Rage · 2800 HP", 24, Dim);
            TR(card, "buff", new Vector2(0.5f, 1), new Vector2(0, -290), new Vector2(400, 36), ArenaFighter.ClassBuffName(c), 28, rogue ? new Color(0.5f, 1f, 0.4f) : new Color(1f, 0.6f, 0.3f), TextAnchor.MiddleCenter, true);
            TR(card, "bd", new Vector2(0.5f, 1), new Vector2(0, -350), new Vector2(390, 80), ArenaFighter.ClassBuffDesc(c), 21, UISkin.Parchment);
            string keys = rogue
                ? "1 Sinister Strike · 2 Fan of Knives\n3 Moon Step · 4 Stealth · 5 Moon Execution"
                : "1 Lion Strike · 2 Onslaught · 3 Charge\n4 Battle Shout · 5 Lion's Flame · 6 Tempest";
            TR(card, "keys", new Vector2(0.5f, 1), new Vector2(0, -440), new Vector2(400, 70), keys, 20, Dim);
            var w = ArenaShop.Equipped(rogue ? "rogue" : "warrior");
            TR(card, "silah", new Vector2(0.5f, 1), new Vector2(0, -515), new Vector2(400, 34), w != null ? "Weapon: " + w.name : "Weapon: standard", 22, w != null ? w.color : Dim);
        }

        // ================================================================== Efsanevi Cephanelik
        void ShowShop()
        {
            var d = ArenaSave.Data;
            var dim = UISkin.Stretch("Dukkan", screen);
            UISkin.Img(dim, UISkin.Square, new Color(0, 0, 0, 0.7f)).raycastTarget = true;
            var p = R(dim, "p", Mid, Vector2.zero, new Vector2(1500, 900));
            Panel(p);
            TR(p, "b", new Vector2(0.5f, 1), new Vector2(0, -55), new Vector2(1200, 70), "Legendary Armory", 54, UISkin.Gold, TextAnchor.MiddleCenter, true);
            TR(p, "s", new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(1300, 40),
                "Rank: " + ArenaRanks.All[ArenaRanks.BestIndex].name + "   ·   " + d.moonCoins + " Moon Coins   ·   weapons unlock by highest rank reached", 26, MoonCoin);
            int col = 0;
            foreach (var champ in new[] { "rogue", "warrior" })
            {
                float x = col == 0 ? -370 : 370;
                TR(p, "h" + champ, new Vector2(0.5f, 1), new Vector2(x, -175), new Vector2(680, 46), champ == "rogue" ? "Purrcival's daggers" : "Aldric's great swords", 32, UISkin.Parchment, TextAnchor.MiddleCenter, true);
                int row = 0;
                foreach (var w in ArenaShop.Weapons)
                {
                    if (w.champion != champ) continue;
                    var it = R(p, "w" + w.id, new Vector2(0.5f, 1), new Vector2(x, -300 - row * 185), new Vector2(690, 170));
                    Panel(it, true);
                    TR(it, "n", new Vector2(0, 1), new Vector2(20, -30), new Vector2(440, 44), w.name, 30, KS.Hex("ff9a3c"), TextAnchor.MiddleLeft, true);
                    TR(it, "st", new Vector2(0, 1), new Vector2(20, -68), new Vector2(440, 32), "+" + Mathf.RoundToInt(w.dmgPct * 100) + "% damage  ·  requires " + ArenaRanks.All[w.rankIndex].name, 22, ArenaRanks.All[w.rankIndex].color, TextAnchor.MiddleLeft);
                    TR(it, "l", new Vector2(0, 1), new Vector2(20, -118), new Vector2(460, 64), w.lore, 18, Dim, TextAnchor.UpperLeft);
                    var sw = R(it, "renk", new Vector2(0, 1), new Vector2(-14, -85), new Vector2(10, 150), new Vector2(0, 0.5f));
                    UISkin.Img(sw, UISkin.Square, w.color);
                    bool owned = ArenaShop.Owns(w.id);
                    bool eq = (champ == "rogue" ? d.rogueWeapon : d.warriorWeapon) == w.id;
                    string label = eq ? "Equipped" : owned ? "Equip" : !ArenaShop.Unlocked(w) ? "Locked" : w.price + " coins";
                    var bw = w;
                    var b = Btn(it, label, new Vector2(1, 0.5f), new Vector2(-110, 0), new Vector2(190, 76), () =>
                    {
                        if (ArenaShop.Buy(bw, out var why)) { AudioFX.Play("coin", 0.8f, 0); Destroy(dim.gameObject); ShowLobby(); ShowShop(); }
                        else { AudioFX.Play("wrong", 0.4f); Toast(why, new Color(1f, 0.55f, 0.45f)); }
                    }, 24);
                    if (!owned && !ArenaShop.Unlocked(w)) b.GetComponent<Image>().color = new Color(0.6f, 0.6f, 0.6f);
                    row++;
                }
                col++;
            }
            Btn(p, "Close", new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(300, 76), () => Destroy(dim.gameObject), 28);
        }

        // ================================================================== Sıra / eşleşme
        Text queueTime;
        public void ShowQueue()
        {
            Clear();
            var s = UISkin.Stretch("Sira", screen);
            Backdrop(s, null, 0.6f);
            var p = R(s, "p", Mid, Vector2.zero, new Vector2(820, 420));
            Panel(p);
            TR(p, "b", new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(760, 60), "Searching for an opponent…", 40, UISkin.Gold, TextAnchor.MiddleCenter, true);
            var spin = R(p, "spin", Mid, new Vector2(0, 20), new Vector2(110, 110));
            UISkin.Img(spin, UISkin.Ring, MoonCoin);
            UISkin.Img(R(spin, "nokta", new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(22, 22)), UISkin.Round, Color.white);
            spin.gameObject.AddComponent<SpinFast>();
            var d = ArenaSave.Data;
            queueTime = TR(p, "t", Mid, new Vector2(0, -70), new Vector2(600, 44), "0:00", 34, UISkin.Parchment);
            TR(p, "c", Mid, new Vector2(0, -115), new Vector2(760, 36), ChampName(d.champion == "warrior" ? Champion.Warrior : Champion.Rogue) + "  ·  " + ArenaRanks.Of(d.rating).name + " " + d.rating, 24, Dim);
            Btn(p, "Leave Queue", new Vector2(0.5f, 0), new Vector2(0, 55), new Vector2(300, 70), () => m.LeaveQueue(), 26);
        }

        public void SetQueueTime(float t)
        {
            if (queueTime) queueTime.text = Mathf.FloorToInt(t / 60f) + ":" + Mathf.FloorToInt(t % 60f).ToString("00");
        }

        public void ShowFound()
        {
            Clear();
            var s = UISkin.Stretch("Bulundu", screen);
            Backdrop(s, null, 0.6f);
            TR(s, "b", Mid, new Vector2(0, 300), new Vector2(1400, 90), "Opponent found!", 70, UISkin.Gold, TextAnchor.MiddleCenter, true);
            Versus(s, new Vector2(0, 20), 1f);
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
                UISkin.Img(ic, UISkin.AbilityIcon(c == Champion.Rogue ? "shadow" : "lion_cleave", c == Champion.Rogue ? KS.Hex("6fb0ff") : KS.Hex("ffcf6b")), Color.white);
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
        public void ShowLoading(ArenaMapDef map)
        {
            Clear();
            var s = UISkin.Stretch("Yukleme", screen);
            Backdrop(s, map, 0.15f);
            Versus(s, new Vector2(0, 330), 0.62f);
            var band = R(s, "serit", new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(4000, 300));
            UISkin.Img(band, UISkin.Square, new Color(0, 0, 0, 0.62f));
            TR(s, "ad", new Vector2(0.5f, 0), new Vector2(0, 245), new Vector2(1600, 90), map.name, 76, UISkin.Gold, TextAnchor.MiddleCenter, true);
            TR(s, "alt", new Vector2(0.5f, 0), new Vector2(0, 182), new Vector2(1600, 44), map.subtitle, 30, UISkin.Parchment);
            TR(s, "ipucu", new Vector2(0.5f, 0), new Vector2(0, 128), new Vector2(1600, 40), "Tip: " + map.tip, 26, new Color(map.accent.r, map.accent.g, map.accent.b, 0.95f));
            var pb = R(s, "bar", new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1100, 26));
            loadFill = Fill(pb, map.accent);
            loadFill.fillAmount = 0f;
            loadPct = TR(s, "yuzde", new Vector2(0.5f, 0), new Vector2(640, 60), new Vector2(140, 40), "0%", 26, UISkin.Parchment);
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
            countdown = TR(hud, "geri", Mid, new Vector2(0, 250), new Vector2(900, 200), "", 150, UISkin.Gold, TextAnchor.MiddleCenter, true);

            // Birim çerçeveleri
            Frame(new Vector2(0, 1), new Vector2(300, -90), p, KS.Hex("ffcf6b"), out pName, out pHpF, out pHp, out pResF, out pRes, out pBuffs);
            Frame(new Vector2(1, 1), new Vector2(-300, -90), e, KS.Hex("c99bff"), out eName, out eHpF, out eHp, out eResF, out eRes, out eBuffs);
            half = TR(hud, "yari", new Vector2(0, 1), new Vector2(300, -245), new Vector2(520, 32), "", 22, UISkin.Parchment);

            // Yetenek çubuğu
            int n = p.abilities.Length;
            var bar = R(hud, "cubuk", new Vector2(0.5f, 0), new Vector2(0, 95), new Vector2(n * 128 + 40, 150));
            Panel(bar);
            for (int i = 0; i < n; i++)
            {
                var a = p.abilities[i]; int idx = i;
                var slot = R(bar, "y" + i, new Vector2(0, 0.5f), new Vector2(84 + i * 128, 6), new Vector2(112, 112));
                var frame = UISkin.Img(slot, UISkin.AbilityIcon(a.icon, a.color), Color.white);
                frame.raycastTarget = true;
                var b = slot.gameObject.AddComponent<Button>(); b.targetGraphic = frame;
                b.onClick.AddListener(() => m.player?.Cast(idx));
                var cd = UISkin.Img(slot, UISkin.Round, new Color(0, 0, 0, 0.68f), "cd");
                cd.type = Image.Type.Filled; cd.fillMethod = Image.FillMethod.Radial360; cd.fillOrigin = (int)Image.Origin360.Top; cd.fillClockwise = false; cd.fillAmount = 0;
                var cdt = TR(slot, "cdt", Mid, Vector2.zero, new Vector2(100, 60), "", 36, Color.white, TextAnchor.MiddleCenter, true);
                TR(slot, "k", new Vector2(0, 1), new Vector2(16, -14), new Vector2(40, 30), a.key, 22, UISkin.Parchment, TextAnchor.MiddleLeft, true);
                var cost = TR(slot, "m", new Vector2(1, 0), new Vector2(-22, 14), new Vector2(60, 26), a.cost > 0 ? a.cost.ToString("0") : "", 18, p.IsRogue ? KS.Hex("ffe36b") : KS.Hex("ff6b5a"), TextAnchor.MiddleRight);
                TR(slot, "ad", new Vector2(0.5f, 1), new Vector2(0, 16), new Vector2(150, 26), a.name, 16, Dim);
                slots.Add((cd, cdt, frame, cost));
            }
            // Bekleme odasında sınıf buff'ı düğmesi
            buffBtn = (RectTransform)UISkin.WowButton(hud, "Apply " + ArenaFighter.ClassBuffName(p.champ) + "  (B)", new Vector2(0.5f, 0), new Vector2(0, 215), new Vector2(620, 80), () => { m.player?.ApplyClassBuff(); }, 28).transform;
        }

        void Frame(Vector2 anchor, Vector2 pos, ArenaFighter f, Color nameCol, out Text name, out Image hpF, out Text hp, out Image resF, out Text res, out Text buffs)
        {
            var fr = R(hud, "cerceve", anchor, pos, new Vector2(540, 150));
            Panel(fr);
            var ic = R(fr, "i", new Vector2(0, 0.5f), new Vector2(70, 8), new Vector2(100, 100));
            UISkin.Img(ic, UISkin.AbilityIcon(f.IsRogue ? "shadow" : "lion_cleave", f.IsRogue ? KS.Hex("6fb0ff") : KS.Hex("ffcf6b")), Color.white);
            name = TR(fr, "n", new Vector2(0, 1), new Vector2(330, -28), new Vector2(380, 36), f.displayName, 26, nameCol, TextAnchor.MiddleLeft, true);
            var hb = R(fr, "hp", new Vector2(0, 1), new Vector2(330, -66), new Vector2(380, 30));
            hpF = Fill(hb, KS.Hex("3fbf4a"));
            hp = T(hb, "", 20, Color.white);
            var rb = R(fr, "res", new Vector2(0, 1), new Vector2(330, -96), new Vector2(380, 18));
            resF = Fill(rb, f.IsRogue ? KS.Hex("e8c83a") : KS.Hex("c8352a"));
            res = T(rb, "", 14, Color.white);
            buffs = TR(fr, "b", new Vector2(0, 1), new Vector2(330, -128), new Vector2(380, 28), "", 17, UISkin.Parchment, TextAnchor.MiddleLeft);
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
            if (f.classBuff) l.Add(f.IsRogue ? "<color=#7dff6a>Venom</color>" : "<color=#ff9a4a>Fury x" + f.furyStacks + "</color>");
            if (f.bruteMight) l.Add(f.BruteActive ? "<color=#ffd36b>Brute's Might +20%</color>" : "<color=#9a8a70>Brute's Might (inactive)</color>");
            if (f.shoutT > 0) l.Add("<color=#ff6a4a>Shout +10%</color>");
            if (f.unit.stealthed && viewerIsOwner) l.Add("<color=#8fb8ff>Stealth</color>");
            if (f.slowT > 0 && !f.SlowImmune) l.Add("<color=#9ad0ff>Slowed</color>");
            if (f.revealedT > 0) l.Add("<color=#ff6a4a>Revealed</color>");
            if (f.unit.stunTime > 0) l.Add("<color=#fff07a>Stunned</color>");
            if (f.weapon != null) l.Add("<color=#ff9a3c>" + f.weapon.name + "</color>");
            return string.Join("  ", l);
        }

        void Update()
        {
            if (hud.gameObject.activeSelf && m.player != null && m.enemy != null) UpdateHUD();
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
            pBuffs.text = Buffs(p, true);
            bool hidden = e.unit.stealthed;
            eHpF.fillAmount = e.unit.hp / e.unit.maxHp; eHp.text = hidden ? "Hidden" : Mathf.CeilToInt(e.unit.hp) + " / " + e.unit.maxHp.ToString("0");
            eHpF.color = hidden ? new Color(0.3f, 0.35f, 0.5f) : KS.Hex("bf3f3f");
            eResF.fillAmount = e.resource / e.maxResource; eRes.text = e.ResourceName;
            eBuffs.text = Buffs(e, false);
            half.text = p.bruteMight ? (p.BruteActive ? "In your half: Brute's Might active" : "") : "";

            for (int i = 0; i < slots.Count && i < p.abilities.Length; i++)
            {
                var a = p.abilities[i]; var s = slots[i];
                s.cd.fillAmount = a.cd > 0 ? a.cd / a.cooldown : 0f;
                s.cdText.text = a.cd > 0.05f ? (a.cd >= 1f ? Mathf.CeilToInt(a.cd).ToString() : a.cd.ToString("0.0")) : "";
                bool usable = (m.FightOn || a.prepOk) && p.resource >= a.cost;
                s.frame.color = usable ? Color.white : new Color(0.45f, 0.45f, 0.5f);
                if (a.id == "stealth" && p.unit.stealthed) s.frame.color = new Color(0.6f, 0.8f, 1f);
            }
            if (buffBtn) buffBtn.gameObject.SetActive(m.phase == ArenaMatch.Phase.Prep && !p.classBuff);
            if (m.phase != ArenaMatch.Phase.Prep && countdown.text != "" && m.phase != ArenaMatch.Phase.Loading) countdown.text = "";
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
                    if (u.stealthed && u.team != Team.Player) continue;   // gizli rakip görünmez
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
            if (toast) Destroy(toast.transform.parent.gameObject);
            var rt = R(overlay, "toast", new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(1300, 60));
            UISkin.Img(rt, UISkin.Soft, new Color(0, 0, 0, 0.55f));
            toast = T(rt, msg, 30, c, TextAnchor.MiddleCenter, true);
            toastT = 3.8f;
        }

        public void Banner(string text, float hold) => StartCoroutine(BannerCo(text, hold));
        IEnumerator BannerCo(string text, float hold)
        {
            var rt = R(overlay, "pankart", Mid, new Vector2(0, 120), new Vector2(1600, 160));
            var band = UISkin.Img(rt, UISkin.Soft, new Color(0, 0, 0, 0));
            var t = T(rt, text, 96, UISkin.Gold, TextAnchor.MiddleCenter, true);
            float time = 0, total = hold + 0.8f;
            while (time < total)
            {
                time += Time.unscaledDeltaTime;
                float a = time < 0.3f ? time / 0.3f : time > total - 0.5f ? (total - time) / 0.5f : 1f;
                t.color = new Color(t.color.r, t.color.g, t.color.b, a);
                band.color = new Color(0, 0, 0, 0.45f * a);
                rt.localScale = Vector3.one * (1f + 0.25f * Mathf.Clamp01(1f - time / 0.3f));
                yield return null;
            }
            Destroy(rt.gameObject);
        }

        // ================================================================== Sonuç
        public void ShowResults(bool won, int oldRating, int delta, int coins, bool rankUp)
        {
            Clear();
            var d = ArenaSave.Data;
            var s = UISkin.Stretch("Sonuc", screen);
            UISkin.Img(s, UISkin.Square, new Color(0, 0, 0, 0.55f)).raycastTarget = true;
            var p = R(s, "p", Mid, Vector2.zero, new Vector2(980, 720));
            Panel(p);
            TR(p, "b", new Vector2(0.5f, 1), new Vector2(0, -80), new Vector2(900, 110), won ? "VICTORY" : "DEFEAT", 100, won ? UISkin.Gold : KS.Hex("d86060"), TextAnchor.MiddleCenter, true);
            TR(p, "r", new Vector2(0.5f, 1), new Vector2(0, -165), new Vector2(900, 50), "Rounds  " + m.PlayerWins + " : " + m.EnemyWins + "   vs " + m.enemyName, 32, UISkin.Parchment);
            var rk = ArenaRanks.Of(d.rating);
            TR(p, "rt", new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(900, 60), "Rating " + oldRating + "  →  " + d.rating + "   (" + (delta >= 0 ? "+" : "") + delta + ")", 40, delta >= 0 ? KS.Hex("8fe08a") : KS.Hex("ff8a7a"), TextAnchor.MiddleCenter, true);
            TR(p, "rk", new Vector2(0.5f, 1), new Vector2(0, -320), new Vector2(900, 56), rankUp ? "NEW RANK: " + ArenaRanks.Of(d.bestRating).name + "!" : rk.name, rankUp ? 46 : 36, rk.color, TextAnchor.MiddleCenter, true);
            var coin = R(p, "sikke", new Vector2(0.5f, 1), new Vector2(-150, -410), new Vector2(64, 64));
            UISkin.Img(coin, UISkin.Coin, MoonCoin);
            TR(p, "c", new Vector2(0.5f, 1), new Vector2(50, -410), new Vector2(380, 60), "+" + coins + " Moon Coins", 38, MoonCoin, TextAnchor.MiddleLeft, true);
            if (rankUp) TR(p, "u", new Vector2(0.5f, 1), new Vector2(0, -475), new Vector2(900, 40), "New legendary weapons may be unlocked in the Armory.", 24, Dim);
            Btn(p, "Queue Again", new Vector2(0.5f, 0), new Vector2(-300, 80), new Vector2(270, 84), () => m.QueueAgain(), 28);
            Btn(p, "Arena Lobby", new Vector2(0.5f, 0), new Vector2(0, 80), new Vector2(270, 84), () => m.ShowLobby(), 28);
            Btn(p, "Main Menu", new Vector2(0.5f, 0), new Vector2(300, 80), new Vector2(270, 84), () => GameManager.I.ShowTitle(), 28);
        }
    }

    /// <summary>Sıra beklerken dönen halka.</summary>
    public class SpinFast : MonoBehaviour { void Update() => transform.Rotate(0, 0, -220f * Time.unscaledDeltaTime); }
}
