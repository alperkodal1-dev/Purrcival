using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KediSovalye.PvP
{
    /// <summary>
    /// Arena arayüzünün ortak WoW parçaları (kullanıcı 4.12: "çanta, inspect, C için bile UI tasarla, her şey WoW tarzı").
    /// Görseller: GUI Fantasy Kit (taş pencere, sarmaşıklı çerçeve, isim plakası, yuvalar) ve RPG inventory icons
    /// (eşya ikonları) — ikisi de ücretsiz paket; kopyaları Resources/Arena/UI ve Resources/Arena/Gear altında.
    /// - Window: taş zemin + sarmaşıklı çerçeve + üstte isim plakası + kapatma düğmesi
    /// - ItemSlot: taş yuva + ikon + nadirlik renginde kenar; üstüne gelince WoW eşya ipucu (WowTooltip)
    /// - WoW renkleri: Poor/Common/Uncommon/Rare/Epic/Legendary
    /// </summary>
    public static class WowKit
    {
        public static readonly Color Poor = KS.Hex("9d9d9d"), Common = Color.white, Uncommon = KS.Hex("1eff00"),
            Rare = KS.Hex("0070dd"), Epic = KS.Hex("a335ee"), Legendary = KS.Hex("ff8000"), Yellow = KS.Hex("ffd100"), Title = KS.Hex("ffd100");

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Sprite Load(string path, Vector4 border)
        {
            if (cache.TryGetValue(path, out var s)) return s;
            var t = Resources.Load<Texture2D>(path);
            if (t == null) return cache[path] = null;
            t.wrapMode = TextureWrapMode.Clamp;
            return cache[path] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
        public static Sprite UI(string n, Vector4 border = default) => Load("Arena/UI/" + n, border);
        public static Sprite Gear(string n) => Load("Arena/Gear/" + n, Vector4.zero);

        static RectTransform R(Transform p, string n, Vector2 a, Vector2 pos, Vector2 size) => UISkin.Rect(n, p, a, new Vector2(0.5f, 0.5f), pos, size);

        public static Text Label(Transform p, string n, Vector2 a, Vector2 pos, Vector2 size, string s, int fs, Color c, TextAnchor al = TextAnchor.MiddleLeft, bool title = false)
        {
            var t = UISkin.Label(R(p, n, a, pos, size), s, fs, c, al, title);
            t.resizeTextForBestFit = true; t.resizeTextMaxSize = fs; t.resizeTextMinSize = Mathf.Max(10, fs / 2);
            t.raycastTarget = false;
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.85f); sh.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        /// <summary>WoW penceresi: taş zemin, sarmaşıklı taş çerçeve, üstte isim plakası, sağ üstte X.</summary>
        public static RectTransform Window(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, string title, System.Action onClose)
        {
            var w = R(parent, name, anchor, pos, size);
            // Arena174 (kullanıcı: "gri kalanlar"): gri taş pencere yerine lobideki PvP paneliyle aynı lacivert-altın kit,
            // başlık kırmızı kurdele (Settings / Ranked League ile aynı), kapat düğmesi kırmızı yuvarlak. Kit yoksa eski taş.
            var kit = UISkin.WowPart("kit_panel", new Vector4(72, 72, 72, 72));
            if (kit != null)
            {
                var kp = UISkin.Img(UISkin.Stretch("tas", w, -10), kit, Color.white); kp.type = Image.Type.Sliced; kp.pixelsPerUnitMultiplier = 1.3f; kp.raycastTarget = true;
                UISkin.Img(UISkin.Stretch("icGolge", w, 30), UISkin.Soft, new Color(0, 0, 0.02f, 0.22f)).raycastTarget = false;
            }
            else
            {
                var bgS = UI("window_bg", new Vector4(80, 80, 80, 80));
                var bg = UISkin.Img(w, bgS != null ? bgS : UISkin.Square, bgS != null ? new Color(0.62f, 0.62f, 0.7f, 0.98f) : new Color(0.06f, 0.06f, 0.08f, 0.96f), "tas");
                bg.raycastTarget = true;
                if (bgS != null) { bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 1.4f; }
                UISkin.Img(UISkin.Stretch("icGolge", w, 18), UISkin.Soft, new Color(0, 0, 0, 0.35f)).raycastTarget = false;
                var frS = UI("window_frame", new Vector4(125, 125, 125, 125));
                if (frS != null) { var fr = UISkin.Img(UISkin.Stretch("cerceve", w, -30), frS, Color.white); fr.type = Image.Type.Sliced; fr.pixelsPerUnitMultiplier = 1.55f; fr.raycastTarget = false; }
                else UISkin.Img(UISkin.Stretch("cerceve", w, -3), UISkin.GoldSlot, Color.white).type = Image.Type.Sliced;
            }
            if (!string.IsNullOrEmpty(title))
            {
                float tw = Mathf.Min(size.x * 0.62f, 640f);
                var banner = UISkin.WowBanner;
                var plate = R(w, "baslik", new Vector2(0.5f, 1), new Vector2(0, banner != null ? 10 : 4), new Vector2(tw, banner != null ? 92 : 78));
                if (banner != null) { var bi = UISkin.Img(plate, banner, Color.white); bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = 1.5f; bi.raycastTarget = false; }
                else
                {
                    var ps = UI("title", new Vector4(70, 40, 70, 40));
                    var pi = UISkin.Img(plate, ps != null ? ps : UISkin.Square, ps != null ? Color.white : new Color(0.1f, 0.1f, 0.12f, 1f));
                    if (ps != null) { pi.type = Image.Type.Sliced; pi.pixelsPerUnitMultiplier = 1.3f; }
                }
                var tt = Label(plate, "t", new Vector2(0.5f, 0.5f), new Vector2(0, banner != null ? 6 : 2), new Vector2(tw - (banner != null ? 170 : 90), 54), title, 34, banner != null ? new Color(1f, 0.9f, 0.6f) : Title, TextAnchor.MiddleCenter, true);
                tt.resizeTextForBestFit = true; tt.resizeTextMinSize = 16; tt.resizeTextMaxSize = 34;
                UISkin.AutoArt(tt, title, 54f, 40f);   // Arena176: Game Menu / Backpack başlığı altın yazı görseli
            }
            if (onClose != null)
            {
                var cb = R(w, "kapat", new Vector2(1, 1), new Vector2(-14, -14), new Vector2(62, 62));
                var cs = UISkin.WowClose ?? UI("close");
                var ci = UISkin.Img(cb, cs != null ? cs : UISkin.Square, cs != null ? Color.white : new Color(0.5f, 0.1f, 0.1f));
                ci.raycastTarget = true; ci.preserveAspect = true;
                var b = cb.gameObject.AddComponent<Button>(); b.targetGraphic = ci;
                var cols = b.colors; cols.highlightedColor = new Color(1f, 0.85f, 0.7f); cols.pressedColor = new Color(0.7f, 0.6f, 0.5f); b.colors = cols;
                b.onClick.AddListener(() => { AudioFX.Play("click", 0.5f, 0); onClose(); });
                if (cs == UISkin.WowClose && cs != null)   // kırmızı yuvarlağın üstüne X
                    Label(cb, "x", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40), "X", 28, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleCenter, true).raycastTarget = false;
            }
            return w;
        }

        /// <summary>Altın sarmaşık ayraç.</summary>
        public static void Divider(Transform p, Vector2 anchor, Vector2 pos, float width)
        {
            var s = UI("divider");
            var r = R(p, "ayrac", anchor, pos, new Vector2(width, width * 0.12f));
            if (s != null) { var i = UISkin.Img(r, s, Color.white); i.preserveAspect = true; i.raycastTarget = false; }
            else UISkin.Img(r, UISkin.Square, new Color(UISkin.Gold.r, UISkin.Gold.g, UISkin.Gold.b, 0.6f));
        }

        /// <summary>Bölüm başlığı (WoW karakter penceresindeki "Melee", "Defense" gibi): altın yazı + ince çizgi.</summary>
        public static void Section(Transform p, Vector2 anchor, Vector2 pos, float width, string text)
        {
            Label(p, "bolum_" + text, anchor, pos, new Vector2(width, 34), text, 24, Title, TextAnchor.MiddleLeft, true);
            var line = R(p, "cizgi_" + text, anchor, pos + new Vector2(0, -20), new Vector2(width, 2));
            UISkin.Img(line, UISkin.Square, new Color(1f, 0.82f, 0.3f, 0.35f)).raycastTarget = false;
        }

        /// <summary>
        /// Eşya yuvası. icon null ise boş yuva: eşyanın soluk silueti (emptyIcon) + küçük ad. rarity: kenar rengi.
        /// tip: üstüne gelince gösterilecek WoW ipucu. onUse: tıklayınca (sağ ya da sol).
        /// </summary>
        public static RectTransform ItemSlot(Transform p, string name, Vector2 anchor, Vector2 pos, float size, Sprite icon, Color rarity,
            WowItem tip = null, Sprite emptyIcon = null, string emptyLabel = null, System.Action onUse = null)
        {
            var s = R(p, "yuva_" + name, anchor, pos, new Vector2(size, size));
            // Arena174: gri taş yuva yerine ChatGPT lacivert-altın yuva (Resources/UI/Wow/kit_slot_navy)
            var navy = UISkin.WowPart("kit_slot_navy", Vector4.zero);
            var bgS = navy ?? UI("slot");
            var bg = UISkin.Img(s, bgS != null ? bgS : UISkin.Square, navy != null ? Color.white : bgS != null ? new Color(0.75f, 0.75f, 0.8f) : new Color(0.1f, 0.09f, 0.12f, 0.95f));
            bg.raycastTarget = true;
            if (icon != null)
            {
                if (rarity == Epic || rarity == Legendary)   // nadir eşyaya hafif iç parıltı
                    UISkin.Img(UISkin.Stretch("parilti", s, 4), UISkin.Soft, new Color(rarity.r, rarity.g, rarity.b, 0.35f)).raycastTarget = false;
                var ic = UISkin.Img(UISkin.Stretch("ikon", s, size * 0.1f), icon, Color.white); ic.preserveAspect = true; ic.raycastTarget = false;
            }
            else if (emptyIcon != null)
            {
                var ic = UISkin.Img(UISkin.Stretch("siluet", s, size * 0.16f), emptyIcon, new Color(0.55f, 0.55f, 0.6f, 0.22f)); ic.preserveAspect = true; ic.raycastTarget = false;
            }
            var frS = UI("slot_frame", new Vector4(30, 30, 30, 30));
            Color edge = icon != null ? rarity : new Color(0.55f, 0.55f, 0.6f, 0.9f);
            if (navy != null)
            {   // lacivert yuvanın kendi altın kenarı var; doluysa nadirlik rengi ince bir halka olarak
                if (icon != null) { var f = UISkin.Img(UISkin.Stretch("kenar", s, -2), UISkin.GoldSlot, new Color(edge.r, edge.g, edge.b, 0.9f)); f.type = Image.Type.Sliced; f.raycastTarget = false; }
            }
            else if (frS != null)
            {
                var f = UISkin.Img(UISkin.Stretch("kenar", s, -size * 0.06f), frS, icon != null ? Color.Lerp(Color.white, edge, 0.75f) : edge);
                f.type = Image.Type.Sliced; f.pixelsPerUnitMultiplier = 2.2f * 84f / Mathf.Max(40f, size); f.raycastTarget = false;
            }
            else UISkin.Img(UISkin.Stretch("kenar", s, -2), UISkin.GoldSlot, edge).type = Image.Type.Sliced;
            if (icon == null && !string.IsNullOrEmpty(emptyLabel) && emptyIcon == null)
                Label(s, "ad", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size - 8, size - 8), emptyLabel, 14, new Color(1, 1, 1, 0.35f), TextAnchor.MiddleCenter);
            if (tip != null || onUse != null)
            {
                var trg = s.gameObject.AddComponent<WowTipTrigger>();
                trg.item = tip; trg.onUse = onUse;
            }
            return s;
        }

        /// <summary>WoW para satırı: sağa yaslı sayı + sikke ikonu.</summary>
        public static void Money(Transform p, Vector2 anchor, Vector2 pos, int amount, string unit = "Moon Coins")
        {
            var r = R(p, "para", anchor, pos, new Vector2(420, 50));
            var cs = UISkin.MoonCoin ?? UI("coins");
            var ic = R(r, "ikon", new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(44, 46));
            if (cs != null) { var i = UISkin.Img(ic, cs, Color.white); i.preserveAspect = true; i.raycastTarget = false; }
            Label(r, "n", new Vector2(1, 0.5f), new Vector2(-200, 0), new Vector2(300, 44), amount.ToString("N0") + "  <size=20><color=#c8b88a>" + unit + "</color></size>", 30, Color.white, TextAnchor.MiddleRight, true);
        }
    }

    /// <summary>WoW eşya ipucunun içeriği: ad (nadirlik rengi) + satırlar (sol/sağ) + yeşil "Equip:" + sarı tırnaklı hikâye.</summary>
    public class WowItem
    {
        public string name; public Color quality = Color.white;
        public readonly List<(string left, string right, Color color)> lines = new List<(string, string, Color)>();
        public string flavor, footer;
        public WowItem(string name, Color q) { this.name = name; quality = q; }
        public WowItem L(string left, string right = null, Color? c = null) { lines.Add((left, right, c ?? Color.white)); return this; }
        public WowItem G(string text) { lines.Add((text, null, WowKit.Uncommon)); return this; }
    }

    /// <summary>Yuvaya bağlanan ipucu tetikleyicisi (fare üstüne gelince göster, tıklayınca onUse).</summary>
    public class WowTipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public WowItem item; public System.Action onUse;
        public void OnPointerEnter(PointerEventData e) { if (item != null) WowTooltip.Show(item, transform as RectTransform); transform.localScale = Vector3.one * 1.05f; }
        public void OnPointerExit(PointerEventData e) { WowTooltip.Hide(); transform.localScale = Vector3.one; }
        public void OnPointerClick(PointerEventData e) { if (onUse != null) { WowTooltip.Hide(); onUse(); } }
        void OnDisable() { WowTooltip.HideFor(transform as RectTransform); }
        void OnDestroy() { WowTooltip.HideFor(transform as RectTransform); }
    }

    /// <summary>
    /// WoW eşya ipucu: koyu lacivert zemin, gümüş ince kenar, içerik kadar uzayan dikey düzen. Yuvanın sağına (sığmazsa soluna)
    /// yerleşir, ekrandan taşmaz. Tek örnek; kök tuvalin en üstünde.
    /// </summary>
    public class WowTooltip : MonoBehaviour
    {
        static WowTooltip I;
        RectTransform rt, content, owner;

        public static void Show(WowItem item, RectTransform near)
        {
            if (near == null) return;
            var canvas = near.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            canvas = canvas.rootCanvas;
            Hide();
            var go = new GameObject("WowIpucu", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            I = go.AddComponent<WowTooltip>();
            I.owner = near;
            I.Build(item, canvas, near);
        }

        public static void Hide() { if (I != null) { Destroy(I.gameObject); I = null; } }
        public static void HideFor(RectTransform r) { if (I != null && I.owner == r) Hide(); }

        void Build(WowItem item, Canvas canvas, RectTransform near)
        {
            rt = (RectTransform)transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 1f);
            const float W = 440f;
            // 3.12: ChatGPT kit ipucu çerçevesi (koyu lacivert zemin, ince altın kenar, köşe süsleri); yoksa eski düz kutu
            var tipS = UISkin.WowPart("kit_tooltip", new Vector4(72, 72, 72, 72));
            var bg = UISkin.Img(rt, tipS != null ? tipS : UISkin.Square, tipS != null ? new Color(1f, 1f, 1f, 0.97f) : new Color(0.015f, 0.02f, 0.08f, 0.95f), "zemin"); bg.raycastTarget = false;
            if (tipS != null) { bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 2.4f; }
            var edge = UISkin.Img(UISkin.Stretch("kenar", rt, -2), UISkin.GoldSlot, new Color(0.78f, 0.8f, 0.88f, 0.95f)); edge.type = Image.Type.Sliced; edge.raycastTarget = false;
            if (tipS != null) edge.enabled = false;
            var v = gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(18, 18, 14, 16); v.spacing = 2; v.childControlHeight = true; v.childControlWidth = true; v.childForceExpandHeight = false;
            var fit = gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            rt.sizeDelta = new Vector2(W, 100);
            // layout'a katılmasın: zemin ve kenar
            bg.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            edge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            Line(item.name, null, item.quality, 26, true);
            foreach (var (l, r, c) in item.lines) Line(l, r, c, 19, false);
            if (!string.IsNullOrEmpty(item.flavor)) Line("\"" + item.flavor + "\"", null, WowKit.Yellow, 18, false, true);
            if (!string.IsNullOrEmpty(item.footer)) Line(item.footer, null, KS.Hex("9fd6ff"), 18, false);

            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            // Konum: yuvanın sağ üstü; sığmazsa sol
            var canvasRt = (RectTransform)canvas.transform;
            var corners = new Vector3[4]; near.GetWorldCorners(corners);
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 sTopRight = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            Vector2 sTopLeft = RectTransformUtility.WorldToScreenPoint(cam, corners[1]);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sTopRight, cam, out var lp);
            float h = rt.rect.height;
            var half = canvasRt.rect.size * 0.5f;
            var p = lp + new Vector2(12, 0);
            if (p.x + W > half.x - 10)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sTopLeft, cam, out var lp2);
                p = lp2 + new Vector2(-12 - W, 0);
            }
            p.y = Mathf.Clamp(p.y, -half.y + h + 10, half.y - 10);
            rt.anchoredPosition = p;
        }

        void Line(string left, string right, Color c, int fs, bool title, bool italic = false)
        {
            var row = new GameObject("satir", typeof(RectTransform));
            row.transform.SetParent(transform, false);
            var le = row.AddComponent<LayoutElement>();
            var t = UISkin.Label(row.transform, italic ? "<i>" + left + "</i>" : left, fs, c, TextAnchor.UpperLeft, title);
            t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            var trt = t.rectTransform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
            if (right != null)
            {
                var r = UISkin.Label(row.transform, right, fs, c, TextAnchor.UpperRight, false, "sag");
                r.raycastTarget = false;
                var rrt = r.rectTransform; rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one; rrt.offsetMin = rrt.offsetMax = Vector2.zero;
            }
            // Yükseklik: metnin tercih edilen yüksekliği (sarılan satırlar dahil)
            var gen = t.cachedTextGeneratorForLayout;
            var set = t.GetGenerationSettings(new Vector2(440f - 36f, 0));
            float ph = gen.GetPreferredHeight(t.text, set) / t.pixelsPerUnit;
            le.preferredHeight = Mathf.Max(fs + 6, ph + 2);
        }
    }

    /// <summary>
    /// Şampiyonların arena ekipmanı (WotLK "Gladiator" setleri gibi). Görsel/hikâye: karakter penceresi, inceleme ve
    /// ipuçlarında gösterilir. Set bonusları oyundaki gerçek kuralları anlatır (yanıltıcı istatistik eklemez).
    /// </summary>
    public static class ArenaGear
    {
        public static readonly string[] LeftSlots = { "Head", "Neck", "Shoulder", "Back", "Chest", "Wrist" };
        public static readonly string[] RightSlots = { "Hands", "Waist", "Legs", "Feet", "Finger", "Trinket" };
        static readonly Dictionary<string, string> SlotIcon = new Dictionary<string, string>
        {
            ["Head"] = "helmets", ["Neck"] = "necklace", ["Shoulder"] = "shoulders", ["Back"] = "cloaks", ["Chest"] = "armor", ["Wrist"] = "bracers",
            ["Hands"] = "gloves", ["Waist"] = "belts", ["Legs"] = "pants", ["Feet"] = "boots", ["Finger"] = "rings", ["Trinket"] = "gem",
        };
        public static Sprite SlotSprite(string slot) => WowKit.Gear(SlotIcon[slot]);

        static readonly Dictionary<string, string> RogueNames = new Dictionary<string, string>
        {
            ["Head"] = "Moonshadow Gladiator's Hood", ["Neck"] = "Pendant of the Silent Paw", ["Shoulder"] = "Moonshadow Gladiator's Mantle",
            ["Back"] = "Cloak of the Waning Moon", ["Chest"] = "Moonshadow Gladiator's Tunic", ["Wrist"] = "Gladiator's Wristwraps",
            ["Hands"] = "Moonshadow Gladiator's Gloves", ["Waist"] = "Belt of Hidden Daggers", ["Legs"] = "Moonshadow Gladiator's Leggings",
            ["Feet"] = "Boots of the Quiet Step", ["Finger"] = "Band of the Night Prowler", ["Trinket"] = "Medallion of the Moon Arena",
        };
        static readonly Dictionary<string, string> WarriorNames = new Dictionary<string, string>
        {
            ["Head"] = "Lionheart Gladiator's Helm", ["Neck"] = "Choker of the Undying Oath", ["Shoulder"] = "Lionheart Gladiator's Pauldrons",
            ["Back"] = "Crimson Cape of Pawhaven", ["Chest"] = "Lionheart Gladiator's Breastplate", ["Wrist"] = "Gladiator's Bracers of Valor",
            ["Hands"] = "Lionheart Gladiator's Gauntlets", ["Waist"] = "Girdle of the Lion Knight", ["Legs"] = "Lionheart Gladiator's Legplates",
            ["Feet"] = "Sabatons of the Charge", ["Finger"] = "Signet of the Sworn Blade", ["Trinket"] = "Medallion of the Moon Arena",
        };
        static readonly HashSet<string> SetSlots = new HashSet<string> { "Head", "Shoulder", "Chest", "Hands", "Legs" };

        public static WowItem Item(Champion c, string slot)
        {
            bool rogue = c == Champion.Rogue;
            var it = new WowItem((rogue ? RogueNames : WarriorNames)[slot], WowKit.Epic);
            it.L("Item Level 232", null, WowKit.Yellow);
            it.L("Binds when picked up");
            string kind = slot == "Neck" || slot == "Finger" || slot == "Trinket" || slot == "Back" ? "" : rogue ? "Leather" : "Plate";
            it.L(slot, kind);
            int ilvl = slot.GetHashCode() & 7;
            if (kind != "") it.L((rogue ? 380 : 1650) + ilvl * 37 + " Armor");
            if (slot == "Trinket")
            {
                it.G("Use: Removes all movement impairing effects and all effects which cause loss of control of your character.");
                it.L("(Arena only — this medallion is ceremonial in Purrcival.)", null, KS.Hex("808080"));
            }
            else
            {
                it.L("+" + (40 + ilvl * 6) + (rogue ? " Agility" : " Strength"));
                it.L("+" + (55 + ilvl * 8) + " Stamina");
                it.G("Equip: Increases your resilience rating by " + (32 + ilvl * 3) + ".");
            }
            if (SetSlots.Contains(slot))
            {
                it.L(" ");
                it.L(rogue ? "Moonshadow Battlegear (5/5)" : "Lionheart Battlegear (5/5)", null, WowKit.Yellow);
                if (rogue)
                {
                    it.G("(2) Set: Moon Execution deals 30% more damage when used from stealth and behind the target.");
                    it.G("(4) Set: Moon Dust disorients your opponent for 3 sec. Any damage breaks the effect.");
                }
                else
                {
                    it.G("(2) Set: Lion's Charge stuns the target for 1 sec.");
                    it.G("(4) Set: Battle Shout reveals stealthed enemies within 10 yards.");
                }
            }
            return it;
        }

        /// <summary>Silah ipucu (efsanevi ya da standart arena silahı).</summary>
        public static WowItem Weapon(Champion c, ArenaWeapon w, bool offHand = false, string footer = null)
        {
            bool rogue = c == Champion.Rogue;
            string nm = w != null ? w.name : ChampInfo.DefaultWeapon(c);
            var it = new WowItem(nm, w == null ? WowKit.Epic : w.Legendary ? WowKit.Legendary : WowKit.Epic);
            it.L("Item Level " + (w != null ? 245 + w.rankIndex * 6 : 232), null, WowKit.Yellow);
            it.L("Binds when picked up");
            if (rogue) it.L(offHand ? "Off Hand" : "Main Hand", "Dagger");
            else if (c == Champion.Warrior) it.L("Two-Hand", "Sword");
            else if (c == Champion.Hunter) it.L("Ranged", "Gun");
            else it.L("Main Hand", "Scepter");
            float dmg = (rogue ? ArenaFighter.RogueBaseDamage : c == Champion.Warrior ? ArenaFighter.WarriorBaseDamage : c == Champion.Hunter ? ArenaFighter.HunterBaseDamage : ArenaFighter.WarlockBaseDamage * 0.8f) * (1f + (w != null ? w.dmgPct : 0f));
            float spd = rogue ? 0.70f : c == Champion.Warrior ? 1.90f : c == Champion.Hunter ? 2.10f : 1.70f;
            it.L(Mathf.RoundToInt(dmg * 0.85f) + " - " + Mathf.RoundToInt(dmg * 1.15f) + " Damage", "Speed " + spd.ToString("0.00"));
            it.L("(" + (dmg / spd).ToString("0.0") + " damage per second)");
            it.L("+" + (rogue ? 62 : 88) + (c == Champion.Warrior ? " Strength" : c == Champion.Warlock ? " Intellect" : " Agility"));
            if (w != null) it.G("Equip: Increases all damage you deal by " + Mathf.RoundToInt(w.dmgPct * 100) + "%.");
            it.G("Equip: " + ArenaFighter.ClassBuffDesc(c));
            if (w != null && ArenaShop.RankGated(w)) it.L("Requires " + ArenaRanks.All[w.rankIndex].name, null, ArenaShop.RankOk(w) ? Color.white : KS.Hex("ff2020"));
            if (w != null && w.minRating > 0) it.L("Requires " + w.minRating.ToString("N0") + " personal rating", null, ArenaShop.RatingOk(w) ? Color.white : KS.Hex("ff2020"));
            if (w != null) it.L("Price: " + w.price + " Moon Coins", null, KS.Hex("c8b88a"));
            it.flavor = w != null ? w.lore : c switch
            {
                Champion.Rogue => "Forged in Pawhaven for its knights' quick hands.",
                Champion.Warrior => "The burning blade of the undying knight.",
                Champion.Hunter => "It has sunk more ships than storms ever did.",
                _ => "The crown's jewel still remembers every rat that bowed to it.",
            };
            it.footer = footer;
            return it;
        }
    }

    /// <summary>
    /// WoW "Backpack": 4x4 taş yuva, altta Ay Sikkesi. İçinde sahip olunan ama kuşanılmamış silahlar (iki şampiyon için),
    /// Arena Pass. Silaha tıklamak onu kuşanır (WoW sağ tık). B (lobide) ya da HUD'daki çanta düğmesi açar.
    /// </summary>
    public class ArenaBag : MonoBehaviour
    {
        public static ArenaBag Open;
        System.Action onChange;

        public static void Toggle(Transform parent, System.Action onChange = null)
        {
            if (Open != null) { Open.Close(); return; }
            var go = new GameObject("Canta", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            Open = go.AddComponent<ArenaBag>();
            Open.onChange = onChange;
            Open.Build();
            AudioFX.Play("equip", 0.45f, 0);
        }

        public void Close() { WowTooltip.Hide(); if (Open == this) Open = null; Destroy(gameObject); }
        void OnDestroy() { if (Open == this) Open = null; }

        void Build()
        {
            const int Cols = 4, Rows = 4; const float Sz = 96f, Gap = 108f;
            var w = WowKit.Window(transform, "pencere", new Vector2(1, 0), new Vector2(-330, 420), new Vector2(560, 700), "Backpack", Close);
            // çanta ikonu (WoW çanta penceresinin sol üstündeki portre)
            var sack = ArenaBuffRow.Art("ui_bag") ?? WowKit.UI("sack");   // 3.12: ChatGPT ile çizilen sırt çantası
            if (sack != null) { var si = UISkin.Img(UISkin.Rect("cantaIkon", w, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(64, -64), new Vector2(84, 96)), sack, Color.white); si.preserveAspect = true; si.raycastTarget = false; }

            var items = new List<(Sprite icon, Color q, WowItem tip, System.Action use)>();
            var d = ArenaSave.Data;
            foreach (var champ in new[] { Champion.Rogue, Champion.Warrior })
            {
                string cid = champ == Champion.Rogue ? "rogue" : "warrior";
                var eq = ArenaShop.Equipped(cid);
                if (eq != null)   // standart silah çantada
                {
                    var cc = champ;
                    items.Add((ArenaUI.WeaponIcon(cid, null), WowKit.Epic, ArenaGear.Weapon(champ, null, false, (champ == Champion.Rogue ? "Purrcival" : "Aldric") + " · Click to equip"),
                        () => { ArenaShop.EquipDefault(cid); Refresh(); }));
                }
                foreach (var wpn in ArenaShop.Weapons)
                {
                    if (wpn.champion != cid || !ArenaShop.Owns(wpn.id) || (eq != null && eq.id == wpn.id)) continue;
                    var ww = wpn;
                    items.Add((ArenaUI.WeaponIcon(cid, wpn), WowKit.Legendary, ArenaGear.Weapon(champ, wpn, false, (champ == Champion.Rogue ? "Purrcival" : "Aldric") + " · Click to equip"),
                        () => { ArenaShop.Equip(ww); Refresh(); }));
                }
            }
            for (int i = 0; i < Cols * Rows; i++)
            {
                int cx = i % Cols, cy = i / Cols;
                var pos = new Vector2((cx - (Cols - 1) * 0.5f) * Gap, 175 - cy * Gap);
                if (i < items.Count)
                {
                    var it = items[i];
                    WowKit.ItemSlot(w, "e" + i, new Vector2(0.5f, 0.5f), pos, Sz, it.icon, it.q, it.tip, null, null, it.use);
                }
                else WowKit.ItemSlot(w, "e" + i, new Vector2(0.5f, 0.5f), pos, Sz, null, Color.white);
            }
            WowKit.Divider(w, new Vector2(0.5f, 0), new Vector2(0, 118), 460);
            WowKit.Money(w, new Vector2(1, 0), new Vector2(-250, 72), d.moonCoins);
            WowKit.Label(w, "ipucu", new Vector2(0, 0), new Vector2(150, 72), new Vector2(240, 30), "16 slots", 18, new Color(1, 1, 1, 0.5f));
        }

        void Refresh()
        {
            AudioFX.Play("equip", 0.6f, 0);
            onChange?.Invoke();
            var parent = transform.parent; var cb = onChange;
            Close();
            Toggle(parent, cb);
        }

        // Arena158: Esc artık ArenaUI.OnEscape'te (pencere → oyun menüsü sırası)
    }

    /// <summary>
    /// Arena158 (kullanıcı: "ESC menüsü yok"): WoW "Game Menu" — Esc ya da sağ alttaki dişli. Devam, Ayarlar (ses/müzik/grafik),
    /// Karakter, Arenadan Ayrıl (maç yenilgi sayılır, onaylı) ve Ana Menü. Maçta açılınca oyun durur (bot hariç).
    /// </summary>
    public class ArenaGameMenu : MonoBehaviour
    {
        public static ArenaGameMenu Open;
        /// <summary>Menü oyunu durdurduysa yetenek/hareket girdisi alınmaz.</summary>
        public static bool Paused => Open != null && Open.paused;
        ArenaMatch m; RectTransform dim, win; bool paused; float prevScale = 1f;
        enum Page { Main, Settings, Confirm } Page page;

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);
        static RectTransform R(Transform p, string n, Vector2 a, Vector2 pos, Vector2 size) => UISkin.Rect(n, p, a, Mid, pos, size);

        public static void Toggle(Transform parent, ArenaMatch match)
        {
            if (Open != null) { Open.Close(); return; }
            ArenaCharacterSheet.Open?.Close();
            ArenaBag.Open?.Close();
            var d = UISkin.Stretch("OyunMenusu", parent);
            UISkin.Img(d, UISkin.Square, new Color(0, 0, 0, 0.55f)).raycastTarget = true;
            // Arena161: duyuru/uçan yazı katmanının da üstünde (bot karesinde "Moonshade Venom" menünün üstüne biniyordu)
            var cv = d.gameObject.AddComponent<Canvas>(); cv.overrideSorting = true; cv.sortingOrder = 900;
            d.gameObject.AddComponent<GraphicRaycaster>();
            var gm = d.gameObject.AddComponent<ArenaGameMenu>();
            Open = gm; gm.m = match; gm.dim = d;
            bool inMatch = match != null && (match.phase == ArenaMatch.Phase.Prep || match.phase == ArenaMatch.Phase.Fight || match.phase == ArenaMatch.Phase.RoundOver);
            if (inMatch && !ArenaBot.Enabled) { gm.paused = true; gm.prevScale = Time.timeScale; Time.timeScale = 0f; }
            gm.ShowMain();
            AudioFX.Play("click", 0.6f, 0);
        }

        bool InMatch => m != null && (m.phase == ArenaMatch.Phase.Prep || m.phase == ArenaMatch.Phase.Fight || m.phase == ArenaMatch.Phase.RoundOver);

        void Resume() { if (paused) { Time.timeScale = prevScale; paused = false; } }
        public void Close() { WowTooltip.Hide(); Resume(); if (Open == this) Open = null; Destroy(gameObject); }
        void OnDestroy() { Resume(); if (Open == this) Open = null; }
        /// <summary>Esc: alt sayfadan ana sayfaya, ana sayfadan oyuna.</summary>
        public void Back() { if (page == Page.Main) Close(); else ShowMain(); }

        RectTransform NewWindow(string title, float h)
        {
            if (win != null) Destroy(win.gameObject);
            win = WowKit.Window(dim, "pencere", Mid, Vector2.zero, new Vector2(620, h), title, Close);
            return win;
        }

        void Btn(Transform p, float y, string label, System.Action a, string icon = null, int fs = 30)
        {
            var b = UISkin.WowButton(p, label, new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(440, 80), () => { AudioFX.Play("click", 0.5f, 0); a(); }, fs);
            var sp = icon != null ? ArenaBuffRow.Art(icon) : null;
            if (sp != null)
            {
                var ir = R(b.transform, "simge", new Vector2(0, 0.5f), new Vector2(46, 0), new Vector2(50, 50));
                var ii = UISkin.Img(ir, sp, Color.white); ii.raycastTarget = false; ii.preserveAspect = true;
                // Arena176: altın yazı görseli simgenin altında kalıyordu ("XIT TO MAIN MENU") → yazı simgenin sağından başlar
                var tx = b.GetComponentInChildren<Text>(true);
                var g = tx != null ? tx.transform.Find("yaziGorsel") as RectTransform : null;
                if (g != null) { g.offsetMin += new Vector2(40, 0); g.offsetMax += new Vector2(6, 0); }
                else if (tx != null) { var tr = tx.rectTransform; tr.offsetMin += new Vector2(40, 0); }
            }
        }

        void ShowMain()
        {
            page = Page.Main;
            bool im = InMatch;
            var w = NewWindow("Game Menu", im ? 700 : 440);   // Arena174: alttaki boşluk kısaltıldı
            float y = -118;
            if (im && m.map != null)
            {
                WowKit.Label(w, "durum", new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(520, 30),
                    m.map.name + "   ·   Round " + m.Round + "   ·   <color=#8fe07a>" + m.PlayerWins + "</color> : <color=#ff8a7a>" + m.EnemyWins + "</color>", 21, UISkin.Parchment, TextAnchor.MiddleCenter);
                WowKit.Divider(w, new Vector2(0.5f, 1), new Vector2(0, -122), 380);
                y = -178;
            }
            Btn(w, y, "Resume", Close); y -= 96;
            Btn(w, y, "Settings", ShowSettings, "ui_settings"); y -= 96;
            if (im)
            {
                Btn(w, y, "Character Info", () => { var c = m.player != null ? m.player.champ : Champion.Rogue; var par = transform.parent; Close(); ArenaCharacterSheet.Toggle(par, c); }, "ui_character"); y -= 96;
                Btn(w, y, "Leave Arena", () => Confirm(false), "ui_exit"); y -= 96;
            }
            Btn(w, y, "Exit to Main Menu", () => { if (InMatch) Confirm(true); else { Close(); GameManager.I?.ShowTitle(); } }, im ? null : "ui_exit", 28);
            if (im) WowKit.Label(w, "not", new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(520, 26), paused ? "The match is paused while this menu is open" : "", 17, new Color(1, 1, 1, 0.5f), TextAnchor.MiddleCenter);
        }

        void Confirm(bool toTitle)
        {
            page = Page.Confirm;
            var w = NewWindow(toTitle ? "Exit to Main Menu?" : "Leave Arena?", 470);
            WowKit.Label(w, "soru", new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(520, 80),
                "You will forfeit this match.\nIt counts as a loss" + (ArenaMatch.Skirmish ? "." : " and lowers your rating."), 25, UISkin.Parchment, TextAnchor.MiddleCenter);
            var b1 = UISkin.WowButton(w, "Leave", new Vector2(0.5f, 0), new Vector2(-120, 80), new Vector2(210, 76), () =>
            {
                var mm = m; Close();
                if (mm != null) mm.Forfeit();
                if (toTitle) GameManager.I?.ShowTitle();
            }, 28);
            UISkin.WowButton(w, "Cancel", new Vector2(0.5f, 0), new Vector2(120, 80), new Vector2(210, 76), ShowMain, 28);
        }

        public void ShowSettings()
        {
            page = Page.Settings;
            var w = NewWindow("Settings", 760);
            var d = SaveSystem.Data;
            string OnOff(bool b) => b ? "On" : "Off";
            float NextVol(float v) => v <= 0.01f ? 1f : Mathf.Round((v - 0.25f) * 4f) / 4f;
            string[] q = { "Low", "Medium", "High" };
            Text Row(float y, System.Func<string> label, System.Action change)
            {
                Text t = null;
                var b = UISkin.WowButton(w, "", new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(460, 76), () => { change(); SaveSystem.Save(); t.text = label(); AudioFX.Play("click", 0.5f, 0); }, 26);
                t = b.GetComponentInChildren<Text>(); t.text = label();
                return t;
            }
            Row(-120, () => "Sound: " + OnOff(d.sound), () => { d.sound = !d.sound; AudioFX.RefreshMute(); });
            Row(-210, () => "Music: " + OnOff(d.music), () => { d.music = !d.music; AudioFX.RefreshMute(); });
            Row(-300, () => "Music Volume: " + Mathf.RoundToInt(d.musicVol * 100) + "%", () => { d.musicVol = NextVol(d.musicVol); AudioFX.RefreshMute(); });
            Row(-390, () => "Effects Volume: " + Mathf.RoundToInt(d.sfxVol * 100) + "%", () => { d.sfxVol = NextVol(d.sfxVol); AudioFX.RefreshMute(); });
            Row(-480, () => "Combat Music: " + OnOff(d.combatMusic), () => { d.combatMusic = !d.combatMusic; });
            Row(-570, () => "Graphics: " + q[Mathf.Clamp(d.quality, 0, 2)], () => { d.quality = (d.quality + 1) % 3; PostFX.I?.ApplyQuality(); });
            UISkin.WowButton(w, "Back", new Vector2(0.5f, 0), new Vector2(0, 62), new Vector2(240, 72), ShowMain, 26);
        }
    }
}

namespace KediSovalye.PvP
{
    /// <summary>
    /// WoW mini haritası (kullanıcı 4.12): yuvarlak, kuzey yukarıda; sur halkası, siperler, bariyer, oyuncu oku, rakip
    /// (gizliyken görünmez), minyonlar ve Moon Sight küreleri. Taş çerçeve, sağ üstte.
    /// </summary>
    public class ArenaMiniMap : MonoBehaviour
    {
        ArenaMatch m; RectTransform area; float size;
        readonly List<RectTransform> pool = new List<RectTransform>();
        RectTransform playerArrow;

        public static ArenaMiniMap Create(Transform parent, ArenaMatch match, Vector2 anchor, Vector2 pos, float size)
        {
            var root = UISkin.Rect("MiniHarita", parent, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size + 26, size + 26));
            var mm = root.gameObject.AddComponent<ArenaMiniMap>();
            mm.m = match; mm.size = size;
            // Çerçeve: taş halka + altın kenar
            UISkin.Img(root, UISkin.Round, new Color(0.08f, 0.07f, 0.09f, 0.95f)).raycastTarget = false;
            var mask = UISkin.Rect("maske", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            var mi = UISkin.Img(mask, UISkin.Round, Color.white); mi.raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            mi.color = new Color(0.16f, 0.15f, 0.13f, 1f);
            // 3.12 (kullanıcı: "mini haritayı tasarlamadın"): taş-parşömen zemin + pusula oyması (kit_minimap_floor)
            var floorSp = UISkin.WowPart("kit_minimap_floor", Vector4.zero);
            if (floorSp != null) { mi.sprite = floorSp; mi.color = Color.white; }
            mm.area = UISkin.Rect("alan", mask, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            // 3.12 (kullanıcı: "map dahil"): ChatGPT altın halka (kit_minimap_ring 650x612, iç delik ~380x360, merkez 327,306)
            var ringSp = UISkin.WowPart("kit_minimap_ring", Vector4.zero);
            float titleY = 10f;
            if (ringSp != null)
            {
                float k = size / 362f;
                var rr = UISkin.Rect("altinHalka", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-2f * k, 0f), new Vector2(650f * k, 612f * k));
                UISkin.Img(rr, ringSp, Color.white).raycastTarget = false;
                titleY = (612f * k - (size + 26f)) * 0.5f + 6f;
            }
            else UISkin.Img(UISkin.Stretch("halka", root, 2), UISkin.Ring, new Color(0.88f, 0.74f, 0.42f, 1f)).raycastTarget = false;
            WowKit.Label(root, "baslik", new Vector2(0.5f, 1), new Vector2(0, titleY), new Vector2(size, 26), match.map != null ? match.map.name : "Arena", 18, WowKit.Title, TextAnchor.MiddleCenter, true);
            return mm;
        }

        bool built;
        void BuildStatic()
        {
            if (m.layout == null) return;
            built = true;
            float R = m.layout.ringR;
            // Arena zemini (açık disk) + sur çizgisi
            var floor = UISkin.Rect("zemin", area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * Scale(R) * 2f);
            bool art = Mark("player") != null;
            UISkin.Img(floor, UISkin.Round, art ? new Color(0.85f, 0.7f, 0.45f, 0.16f) : new Color(0.42f, 0.38f, 0.32f, 1f)).raycastTarget = false;
            UISkin.Img(UISkin.Stretch("sur", floor, -3), UISkin.Ring, art ? new Color(0.95f, 0.75f, 0.4f, 0.75f) : new Color(0.15f, 0.13f, 0.11f, 1f)).raycastTarget = false;
            // Bariyer (orta çizgi)
            var bar = UISkin.Rect("bariyer", area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Scale(R) * 2f, 3f));
            UISkin.Img(bar, UISkin.Square, new Color(0.75f, 0.6f, 1f, 0.8f)).raycastTarget = false;
            // Siperler
            for (int i = 0; i < m.layout.pillars.Count; i++)
            {
                float r = i < m.layout.pillarRadii.Count ? m.layout.pillarRadii[i] : m.layout.pillarR;
                var d = UISkin.Rect("siper", area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Map(m.layout.pillars[i]), Vector2.one * Mathf.Max(6f, Scale(r) * 2f));
                UISkin.Img(d, UISkin.Round, art ? new Color(0.08f, 0.06f, 0.05f, 0.9f) : new Color(0.12f, 0.11f, 0.12f, 1f)).raycastTarget = false;
                if (art) UISkin.Img(UISkin.Stretch("kenar", d, -1), UISkin.Ring, new Color(0.9f, 0.7f, 0.38f, 0.55f)).raycastTarget = false;
            }
        }

        float Scale(float meters) => meters * (size * 0.5f - 6f) / (m.layout.ringR + 3f);
        Vector2 Map(Vector3 w) { var c = m.layout.center; return new Vector2(Scale(w.x - c.x), Scale(w.z - c.z)); }

        static Sprite Mark(string n) => UISkin.WowPart("kit_mm_" + n, Vector4.zero);
        RectTransform Dot(int i, Color c, float s, string mark = null)
        {
            while (pool.Count <= i)
            {
                var r = UISkin.Rect("nokta", area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 8f);
                UISkin.Img(r, UISkin.Round, Color.white).raycastTarget = false;
                pool.Add(r);
            }
            var d = pool[i]; d.gameObject.SetActive(true);
            var im = d.GetComponentInChildren<Image>();
            var sp = mark != null ? Mark(mark) : null;
            // 3.12: parlak simge işaretçiler (simgenin parıltı payı için 2,3 kat büyük çizilir)
            if (sp != null) { im.sprite = sp; im.color = Color.white; d.sizeDelta = Vector2.one * s * 2.3f; }
            else { im.sprite = UISkin.Round; im.color = c; d.sizeDelta = Vector2.one * s; }
            return d;
        }

        void LateUpdate()
        {
            if (m == null || m.layout == null) return;
            if (!built) BuildStatic();
            int n = 0;
            foreach (var mi in m.Minions)
            {
                if (mi == null || mi.unit.Dead) continue;
                Dot(n++, mi.side < 0 ? new Color(1f, 0.82f, 0.4f) : new Color(0.75f, 0.5f, 1f), mi.brute ? 9f : 6f, mi.brute ? "guardian" : null).anchoredPosition = Map(mi.unit.Pos);
            }
            foreach (var orb in ArenaMoonSight.All)
                if (orb != null) Dot(n++, new Color(0.6f, 0.8f, 1f), 9f, "orb").anchoredPosition = Map(orb.transform.position);
            var e = m.enemy; var p = m.player;
            if (e != null && !e.unit.Dead && (p == null || p.CanSee(e.unit)))
                Dot(n++, new Color(1f, 0.25f, 0.2f), 12f, "enemy").anchoredPosition = Map(e.unit.Pos);
            for (int i = n; i < pool.Count; i++) pool[i].gameObject.SetActive(false);
            if (p != null)
            {
                if (playerArrow == null)
                {
                    var pa = Mark("player");
                    if (pa != null)
                    {
                        playerArrow = UISkin.Rect("ok", area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
                        UISkin.Img(playerArrow, pa, Color.white).raycastTarget = false;
                    }
                    else {
                    playerArrow = UISkin.Rect("ok", area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 20));
                    var core = UISkin.Rect("cekirdek", playerArrow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11, 11));
                    UISkin.Img(core, UISkin.Round, KS.Hex("ffd36b")).raycastTarget = false;
                    var tip = UISkin.Rect("uc", playerArrow, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0, -1), new Vector2(5, 9));
                    UISkin.Img(tip, UISkin.Square, Color.white).raycastTarget = false;
                    }
                }
                playerArrow.SetAsLastSibling();
                playerArrow.anchoredPosition = Map(p.unit.Pos);
                playerArrow.localRotation = Quaternion.Euler(0, 0, -p.transform.eulerAngles.y);
            }
        }
    }
}

namespace KediSovalye.PvP
{
    /// <summary>Tek buff/debuff: simge dosyası (Resources/Arena/Icons/{file}.png), yoksa koddan üretilen simge (fallback).</summary>
    public struct ArenaBuff
    {
        public string file, fallback, name, desc;
        public Color color;
        public float time;      // kalan süre (sn); < 0 → süresiz
        public int stacks;      // > 1 ise köşede yığın sayısı
        public bool debuff;
        public ArenaBuff(string file, string fallback, Color color, string name, string desc, float time = -1f, int stacks = 0, bool debuff = false)
        { this.file = file; this.fallback = fallback; this.color = color; this.name = name; this.desc = desc; this.time = time; this.stacks = stacks; this.debuff = debuff; }
    }

    /// <summary>
    /// WoW birim çerçevesi altındaki buff/debuff satırı (kullanıcı 5.12: "bufflar yazı, WoW gibi simge olsun"):
    /// küçük kare simgeler, altında kalan süre, köşede yığın, fareyle açıklama. Bufflar önce, debufflar kırmızı kenarla sonra.
    /// Rakip çerçevesinde sağdan sola dizilir. Simgeler her kare listeye göre yeniden kullanılır (havuz).
    /// </summary>
    public class ArenaBuffRow : MonoBehaviour
    {
        public float size = 40f, gap = 5f;
        public bool rightToLeft;
        class Slot { public RectTransform rt; public Image icon, border; public Text time, stacks; public WowTipTrigger tip; public string key; }
        readonly List<Slot> slots = new List<Slot>();
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        /// <summary>Yalnız el çizimi simge (Resources/Arena/Icons/{file}.png); yoksa null.</summary>
        public static Sprite Art(string file)
        {
            if (string.IsNullOrEmpty(file)) return null;
            if (cache.TryGetValue(file, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Arena/Icons/" + file);
            return cache[file] = tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f)) : null;
        }

        /// <summary>Rank amblemi (3.12, ChatGPT ile çizildi): Arena/Icons/rank_{0..6}; yoksa null.</summary>
        public static Sprite RankEmblem(int i) => Art("rank_" + Mathf.Clamp(i, 0, ArenaRanks.All.Length - 1));
        public static Sprite RankRing => Art("rank_ring");
        public static Sprite RankCard => Art("rank_card");

        /// <summary>Amblem + altın halka; amblem yoksa false (çağıran eski çizimi kullanır).</summary>
        public static bool PlaceEmblem(RectTransform parent, int rankIndex, bool ring = true)
        {
            var e = RankEmblem(rankIndex); if (e == null) return false;
            if (ring && RankRing != null) { var ri = UISkin.Img(UISkin.Stretch("rutbeHalka", parent, -6), RankRing, Color.white); ri.raycastTarget = false; ri.preserveAspect = true; }
            var ei = UISkin.Img(UISkin.Stretch("rutbeAmblem", parent, ring ? 10 : 0), e, Color.white); ei.raycastTarget = false; ei.preserveAspect = true;
            return true;
        }

        /// <summary>Simge: önce Resources/Arena/Icons/{file}.png (kullanıcının çizimleri), yoksa eski yetenek simgesi.</summary>
        public static Sprite Icon(string file, string fallback, Color c)
        {
            if (!string.IsNullOrEmpty(file))
            {
                if (cache.TryGetValue(file, out var s)) { if (s != null) return s; }
                else
                {
                    var tex = Resources.Load<Texture2D>("Arena/Icons/" + file);
                    s = tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f)) : null;
                    cache[file] = s;
                    if (s != null) return s;
                }
            }
            return UISkin.AbilityIcon(fallback, c);
        }

        Slot Make(int i)
        {
            var s = new Slot();
            s.rt = UISkin.Rect("buff" + i, transform, new Vector2(rightToLeft ? 1 : 0, 1), new Vector2(rightToLeft ? 1 : 0, 1), Vector2.zero, new Vector2(size, size));
            s.border = UISkin.Img(s.rt, UISkin.Square, Color.black, "kenar");
            s.icon = UISkin.Img(UISkin.Stretch("ikon", s.rt, 2), UISkin.Square, Color.white, "img");
            s.icon.raycastTarget = true;
            s.tip = s.icon.gameObject.AddComponent<WowTipTrigger>();
            var tr = UISkin.Rect("sure", s.rt, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -1), new Vector2(size + 16, 20));
            s.time = UISkin.Label(tr, "", 16, new Color(1f, 0.9f, 0.45f), TextAnchor.UpperCenter);
            s.time.raycastTarget = false;
            s.time.gameObject.AddComponent<Outline>().effectColor = Color.black;
            var sr = UISkin.Rect("yigin", s.rt, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-2, 1), new Vector2(size, 20));
            s.stacks = UISkin.Label(sr, "", 17, Color.white, TextAnchor.LowerRight);
            s.stacks.raycastTarget = false;
            s.stacks.gameObject.AddComponent<Outline>().effectColor = Color.black;
            return s;
        }

        public void Set(List<ArenaBuff> list)
        {
            while (slots.Count < list.Count) slots.Add(Make(slots.Count));
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                bool on = i < list.Count;
                if (s.rt.gameObject.activeSelf != on) s.rt.gameObject.SetActive(on);
                if (!on) continue;
                var b = list[i];
                s.rt.anchoredPosition = new Vector2((rightToLeft ? -1 : 1) * i * (size + gap), 0);
                string key = b.file + "|" + b.fallback;
                if (s.key != key) { s.icon.sprite = Icon(b.file, b.fallback, b.color); s.key = key; }
                s.border.color = b.debuff ? new Color(0.8f, 0.05f, 0.05f) : new Color(0.02f, 0.02f, 0.02f, 0.95f);
                // Son 5 sn: WoW gibi yanıp söner
                float a = b.time >= 0f && b.time < 5f ? 0.55f + 0.45f * Mathf.Abs(Mathf.Cos(Time.unscaledTime * 3.5f)) : 1f;
                s.icon.color = new Color(1f, 1f, 1f, a);
                s.time.text = b.time < 0f ? "" : b.time >= 60f ? Mathf.CeilToInt(b.time / 60f) + "m" : b.time >= 10f ? Mathf.CeilToInt(b.time) + "s" : b.time.ToString("0.0");
                s.time.color = b.time >= 0f && b.time < 3f ? new Color(1f, 0.35f, 0.25f) : new Color(1f, 0.9f, 0.45f);
                s.stacks.text = b.stacks > 1 ? b.stacks.ToString() : "";
                if (s.tip.item == null || s.tip.item.name != b.name)
                    s.tip.item = new WowItem(b.name, b.debuff ? new Color(1f, 0.3f, 0.25f) : WowKit.Uncommon).L(b.desc, null, WowKit.Yellow);
            }
        }
    }
}
