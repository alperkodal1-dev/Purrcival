using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KediSovalye
{
    /// <summary>
    /// World of Warcraft tarzı karakter + çanta sayfası (tamamen koddan, çizim gerekmez):
    /// solda karakter sayfası (yuvalar iki yanda, ortada 3D kahraman, altta silah, altında statlar),
    /// sağda küçük simgeli çanta ızgarası ve seçilen eşyanın bilgi kartı.
    /// Bir eşya seçilince/sürüklenince gideceği yuva parlar. İlk ganimette rehber ok + vurgu gösterilir.
    /// </summary>
    public partial class UI
    {
        RectTransform bagButton;
        const int BagCols = 5, BagRows = 4, BagPage = BagCols * BagRows;

        /// <summary>İlk ganimet alındığında çağrılır: HUD'daki Bag düğmesi nabız gibi atar, ipucu çıkar.</summary>
        public void LootTutorialHint()
        {
            if (SaveSystem.Data.lootTutorialDone || bagButton == null) return;
            if (bagButton.GetComponent<UIPulse>() == null) bagButton.gameObject.AddComponent<UIPulse>();
            Toast(Loc.T("You found gear! Open the Bag to equip it."));
        }

        void ShowCharacterSheet()
        {
            if (!invReopen) AudioFX.Play("bag_open", 0.8f, 0.05f);
            invReopen = false;
            if (bagButton != null && bagButton.TryGetComponent<UIPulse>(out var hp)) { Destroy(hp); bagButton.localScale = Vector3.one; }
            GameManager.Paused = true; Time.timeScale = 0f;
            var d = SaveSystem.Data;

            var dim = UISkin.Stretch("modalKarartma", menuLayer);
            UISkin.Img(dim, UISkin.Square, new Color(0, 0, 0, 0.6f)).raycastTarget = true;
            const float PW = 1440, PH = 860;
            var panel = UISkin.Rect("karakterSayfasi", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(PW, PH));
            panel.gameObject.AddComponent<PopIn>();

            void Close() { AudioFX.Play("bag_close", 0.8f, 0.05f); Destroy(dim.gameObject); GameManager.Paused = false; Time.timeScale = 1f; }
            void Reopen() { invReopen = true; Destroy(dim.gameObject); GameManager.Paused = false; Time.timeScale = 1f; ShowInventory(); }
            RectTransform At(Transform p, string n, float x, float y, float w, float h) =>   // sol üstten piksel konum
                UISkin.Rect(n, p, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));

            // ================= Sol: karakter sayfası
            var left = At(panel, "karakter", 0, 0, 640, PH);
            UISkin.Img(left, UISkin.Panel, Color.white);
            UISkin.Label(At(left, "ad", 0, 22, 640, 50), "Sir Purrcival", 36, UISkin.Gold, TextAnchor.MiddleCenter, true);
            UISkin.Label(At(left, "seviye", 0, 66, 640, 30), Loc.T("Level") + " " + d.level, 22, UISkin.Parchment);
            // Karakter arka planı (koyu) + canlı 3D önizleme
            var stage = At(left, "sahne", 140, 104, 360, 520);
            UISkin.Img(stage, UISkin.Square, new Color(0.03f, 0.03f, 0.05f, 0.75f));
            var raw = UISkin.Stretch("onizleme", stage, 4).gameObject.AddComponent<RawImage>();
            raw.texture = PortraitStudio.I != null ? (PortraitStudio.I.heroFullRT ?? PortraitStudio.I.heroRT) : null;
            raw.raycastTarget = false;

            const float S = 96;
            var slotRects = new Dictionary<string, RectTransform>();
            Text info = null; Button equipBtn = null;
            RectTransform glowing = null;

            void Glow(string slotName)
            {
                if (glowing != null && glowing.TryGetComponent<SlotGlow>(out var old)) Destroy(old.ring.gameObject);
                if (glowing != null) Destroy(glowing.GetComponent<SlotGlow>());
                glowing = null;
                if (slotName == null || !slotRects.TryGetValue(slotName, out var r)) return;
                glowing = r;
                var g = r.gameObject.AddComponent<SlotGlow>();
                g.ring = UISkin.Img(UISkin.Stretch("parilti", r, -8), UISkin.Ring, new Color(0.4f, 1f, 0.45f));
                g.ring.raycastTarget = false;
            }

            void ShowInfo(string text, string btn, bool active, System.Action act)
            {
                info.text = text;
                equipBtn.gameObject.SetActive(btn != null);
                if (btn == null) return;
                equipBtn.interactable = active;
                equipBtn.GetComponentInChildren<Text>().text = Loc.T(btn);
                equipBtn.onClick.RemoveAllListeners();
                equipBtn.onClick.AddListener(() => act?.Invoke());
            }

            string Detail(string id)
            {
                var gd = Gear.Get(id); var sw = gd == null ? Items.Get(id) : null;
                Color rc = Loot.ColorOf(id);
                string rarity = gd != null ? Items.RarityName(gd.rarity) : sw.RarityName;
                string stats = gd != null ? gd.StatLine() : $"+{sw.bonusDamage} {Loc.T("damage")}, +{Mathf.RoundToInt(sw.bonusCrit * 100)}% {Loc.T("crit")}";
                string diff = Gear.DiffLine(id);
                string lore = Loc.T(gd != null ? gd.lore : sw.lore);
                return $"<size=26><color=#{ColorUtility.ToHtmlStringRGB(rc)}>{Loc.T(Loot.NameOf(id))}</color></size>\n" +
                       $"<size=17><color=#bbbbbb>{Loc.T(rarity)} · {Loc.T(gd != null ? gd.SlotName : "Sword")}</color></size>\n" +
                       $"{stats}" + (diff != "" ? "\n<size=18>" + diff + "</size>" : "") +
                       $"\n<size=16><i><color=#d8c890>\"{lore}\"</color></i></size>";
            }

            void Equip(string id)
            {
                if (Gear.Get(id) != null) Gear.Equip(id); else hero.Equip(id);
                if (!d.lootTutorialDone) { d.lootTutorialDone = true; SaveSystem.Save(); }
                Reopen();
            }

            void Slot(string slotName, float x, float y, string itemId, bool isSword)
            {
                var sc = At(left, "yuva_" + slotName, x, y, S, S);
                slotRects[slotName] = sc;
                bool has = itemId != null && (isSword ? Items.Get(itemId) != null : Gear.Get(itemId) != null);
                var img = sc.gameObject.AddComponent<RawImage>();
                img.texture = has ? ItemIcons.Get(itemId) : ItemIcons.EmptySlot(slotName);
                var bt = sc.gameObject.AddComponent<Button>();
                bt.onClick.AddListener(() =>
                {
                    AudioFX.Play("click", 0.5f);
                    Glow(null);
                    if (!has) { ShowInfo($"<size=24><b>{Loc.T(slotName)}</b></size>\n" + Loc.T("Empty. Items that fit here glow when you pick them in the bag."), null, false, null); return; }
                    if (isSword) ShowInfo(Detail(itemId), null, false, null);
                    else ShowInfo(Detail(itemId), "Unequip", true, () => { Gear.Unequip(itemId); Reopen(); });
                });
                sc.gameObject.AddComponent<ButtonPop>();
            }
            string Eq(GearSlot sl) => Gear.EquippedIn(sl)?.id;
            // WoW düzeni: sol sütun Miğfer/Kolye/Zırh/Kalıntı, sağ sütun Yüzük/Çizme, altta ortada silah
            Slot("Helm", 26, 110, Eq(GearSlot.Helm), false);
            Slot("Amulet", 26, 222, Eq(GearSlot.Amulet), false);
            Slot("Armor", 26, 334, Eq(GearSlot.Armor), false);
            Slot("Ring", 518, 110, Eq(GearSlot.Ring), false);
            Slot("Boots", 518, 222, Eq(GearSlot.Boots), false);
            Slot("Sword", 272, 640, d.equipped, true);
            // Kalıntılar (bölüm ödülleri): sağ sütunda, dokununca güçleri
            {
                var rs = At(left, "yuva_Relic", 518, 334, S, S);
                RelicDef last = null; string powers = "";
                foreach (var r in Relics.All) if (Relics.Has(r.id)) { last = r; powers += $"<color=#{ColorUtility.ToHtmlStringRGB(r.color)}>{Loc.T(r.name)}</color>: {Loc.T(r.power)}\n"; }
                var ri = rs.gameObject.AddComponent<RawImage>(); ri.texture = ItemIcons.EmptySlot("Relic");
                if (last != null) { ri.color = Color.Lerp(last.color, Color.white, 0.5f); UISkin.Img(UISkin.Stretch("kenar", rs, -2), UISkin.Ring, last.color).raycastTarget = false; }
                rs.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                {
                    Glow(null);
                    ShowInfo(powers != "" ? "<size=24><b>" + Loc.T("Relics") + "</b></size>\n<size=18>" + powers.TrimEnd('\n') + "</size>" : Loc.T("Relics are earned by defeating chapter bosses."), null, false, null);
                });
            }
            // Statlar
            UISkin.Label(At(left, "istat", 30, 748, 580, 96),
                $"{Loc.T("Health")} <color=#ffffff>{Mathf.RoundToInt(hero.unit.maxHp)}</color>    {Loc.T("Damage")} <color=#ffffff>{Mathf.RoundToInt(hero.unit.damage)}</color>\n" +
                $"{Loc.T("Gold")} <color=#ffd75a>{d.gold}</color>    {Loc.T("Potions")} <color=#ffffff>{d.potions}</color>", 22, UISkin.Parchment);

            // ================= Sağ: çanta
            var right = At(panel, "canta", 660, 0, 780, PH);
            UISkin.Img(right, UISkin.Panel, Color.white);
            UISkin.Label(At(right, "baslik", 0, 22, 780, 50), "Bag", 36, UISkin.Gold, TextAnchor.MiddleCenter, true);

            var items = new List<string>(d.swords); items.AddRange(d.gear);
            items.RemoveAll(id => id == d.equipped || Gear.IsEquipped(id));   // WoW gibi: kuşanılan eşya çantada durmaz
            int pages = Mathf.Max(1, (items.Count + BagPage - 1) / BagPage);
            invPage = Mathf.Clamp(invPage, 0, pages - 1);

            // Rehber: ilk kez ganimet varsa ilk yeni eşyayı göster
            string tutorialId = !d.lootTutorialDone && items.Count > 0 ? items[items.Count - 1] : null;
            if (tutorialId != null) invPage = items.IndexOf(tutorialId) / BagPage;

            const float C = 100, gap = 14;
            float gx = (780 - (BagCols * C + (BagCols - 1) * gap)) / 2f, gy = 90;
            for (int i = 0; i < BagPage; i++)
            {
                float x = gx + (i % BagCols) * (C + gap), y = gy + (i / BagCols) * (C + gap);
                var cell = At(right, "hucre" + i, x, y, C, C);
                UISkin.Img(cell, UISkin.Square, new Color(0.06f, 0.055f, 0.07f, 0.9f)).raycastTarget = false;
                int idx = invPage * BagPage + i;
                if (idx >= items.Count) continue;
                string id = items[idx];
                var gd = Gear.Get(id);
                string target = gd != null ? gd.SlotName : "Sword";
                var icon = ItemIcons.Get(id);
                var ic = UISkin.Stretch("simge", cell, 3).gameObject.AddComponent<RawImage>(); ic.texture = icon;
                int cmp = Gear.Compare(id);
                if (cmp != 0)
                {
                    var arrow = UISkin.Label(UISkin.Rect("ok", cell, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4, -2), new Vector2(34, 34)),
                        cmp > 0 ? "▲" : "▼", cmp > 0 ? 26 : 18, cmp > 0 ? new Color(0.36f, 1f, 0.42f) : new Color(1f, 0.4f, 0.35f, 0.75f), TextAnchor.UpperRight, true);
                    arrow.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
                }
                var b = ic.gameObject.AddComponent<Button>();
                b.onClick.AddListener(() =>
                {
                    AudioFX.Play("click", 0.5f);
                    invSelected = id;
                    Glow(target);
                    ShowInfo(Detail(id), "Equip", true, () => Equip(id));
                });
                ic.gameObject.AddComponent<ButtonPop>();
                var drag = ic.gameObject.AddComponent<ItemDrag>();
                drag.dropZone = left; drag.icon = icon; drag.label = Loot.NameOf(id); drag.color = Loot.ColorOf(id);
                drag.onBegin = () => Glow(target);
                drag.onDrop = () => Equip(id);
                if (id == tutorialId)
                {
                    // Rehber: eşyanın üstünde zıplayan ok, hedef yuva parlıyor
                    var tip = UISkin.Label(UISkin.Rect("rehberOk", cell, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(80, 60)), "▼", 48, new Color(0.4f, 1f, 0.45f), TextAnchor.LowerCenter, true);
                    tip.gameObject.AddComponent<Outline>().effectColor = Color.black;
                    tip.gameObject.AddComponent<UIBob>();
                    tip.raycastTarget = false;
                }
            }
            if (pages > 1)
            {
                float py = gy + BagRows * (C + gap) + 4;
                UISkin.Button(right, "◀", new Vector2(0, 1), new Vector2(300, -py - 26), new Vector2(70, 52), () => { invPage = (invPage + pages - 1) % pages; Reopen(); }, 26);
                UISkin.Label(At(right, "sayfa", 340, py, 100, 52), $"{invPage + 1}/{pages}", 22, UISkin.Parchment);
                UISkin.Button(right, "▶", new Vector2(0, 1), new Vector2(480, -py - 26), new Vector2(70, 52), () => { invPage = (invPage + 1) % pages; Reopen(); }, 26);
            }
            else if (items.Count == 0)
                UISkin.Label(At(right, "bos", 40, gy + 150, 700, 120), Loc.T("Your bag is empty. Defeat enemies to find gear."), 22, new Color(1, 1, 1, 0.55f));

            // Bilgi kartı (sağ altta)
            var card = At(right, "bilgi", 30, 620, 720, 214);
            UISkin.Img(card, UISkin.PanelLight, new Color(1, 1, 1, 0.9f));
            info = UISkin.Label(UISkin.Rect("yazi", card, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(480, 196)),
                Loc.T("Tap an item to see it. The slot it fits will glow. Drag it onto your hero or press Equip."), 19, UISkin.Parchment, TextAnchor.MiddleLeft);
            info.horizontalOverflow = HorizontalWrapMode.Wrap; info.verticalOverflow = VerticalWrapMode.Overflow;
            equipBtn = UISkin.Button(card, "Equip", new Vector2(1, 0.5f), new Vector2(-110, 0), new Vector2(190, 76), () => { }, 28);
            equipBtn.gameObject.SetActive(false);

            if (tutorialId != null)
            {
                var gd = Gear.Get(tutorialId);
                Glow(gd != null ? gd.SlotName : "Sword");
                ShowInfo("<color=#66ff70><b>" + Loc.T("New loot!") + "</b></color> " + Loc.T("Drag it onto your hero, or press Equip. It goes into the glowing slot.") + "\n\n" + Detail(tutorialId),
                    "Equip", true, () => Equip(tutorialId));
            }

            UISkin.Button(dim, "Close", new Vector2(0.5f, 0), new Vector2(0, 46), new Vector2(260, 70), Close, 26);
            BagToggle(dim, Close);
        }
    }

    /// <summary>Hedef yuvanın etrafında nabız gibi atan yeşil halka.</summary>
    public class SlotGlow : MonoBehaviour
    {
        public Image ring;
        float t;
        void Update()
        {
            t += Time.unscaledDeltaTime;
            if (!ring) return;
            float k = 0.5f + 0.5f * Mathf.Sin(t * 6f);
            ring.color = new Color(0.4f, 1f, 0.45f, 0.45f + 0.55f * k);
            ring.rectTransform.localScale = Vector3.one * (1f + 0.06f * k);
        }
    }

    /// <summary>Düğmeyi dikkat çekmek için nabız gibi büyütüp küçültür.</summary>
    public class UIPulse : MonoBehaviour
    {
        float t;
        void Update() { t += Time.unscaledDeltaTime; transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Abs(Mathf.Sin(t * 4f))); }
    }

    /// <summary>Rehber oku yukarı aşağı zıplar.</summary>
    public class UIBob : MonoBehaviour
    {
        float t; Vector2 home; bool init;
        void Update()
        {
            var rt = (RectTransform)transform;
            if (!init) { home = rt.anchoredPosition; init = true; }
            t += Time.unscaledDeltaTime;
            rt.anchoredPosition = home + new Vector2(0, Mathf.Abs(Mathf.Sin(t * 5f)) * 14f);
        }
    }
}
