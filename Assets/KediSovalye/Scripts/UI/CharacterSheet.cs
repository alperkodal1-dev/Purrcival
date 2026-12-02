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

        /// <summary>Panel başlığının arkasında kırmızı WoW şeridi.</summary>
        static void Ribbon(RectTransform panel, float w)
        {
            var r = UISkin.Rect("serit", panel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(w * 0.62f, 62));
            var im = UISkin.Img(r, UISkin.WowRed, Color.white); im.type = Image.Type.Sliced; im.raycastTarget = false;
        }

        /// <summary>Panel köşelerinde küçük altın elmas süsler.</summary>
        static void Corners(RectTransform panel, float w, float h)
        {
            foreach (var c in new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) })
            {
                var d = UISkin.Rect("kose", panel, c, new Vector2(0.5f, 0.5f), new Vector2(c.x == 0 ? 22 : -22, c.y == 0 ? 22 : -22), new Vector2(20, 20));
                d.localRotation = Quaternion.Euler(0, 0, 45);
                UISkin.Img(d, UISkin.Square, UISkin.Gold).raycastTarget = false;
            }
        }

        /// <summary>Çanta ekranında Aldric sekmesi açık mı (eşyalar ona takılır, önizleme onu gösterir).</summary>
        public static bool SheetAldric;
        static bool AldricTabAvailable => Hero.I != null && !Hero.I.isAldric && GameManager.I != null && (GameManager.I.Chapter > 0 || Object.FindObjectsByType<ArslanAI>(FindObjectsSortMode.None).Length > 0 || SaveSystem.Data.currentChapter > 0);

        void ShowCharacterSheet()
        {
            Gear.MigrateToAldric();
            if (!AldricTabAvailable) SheetAldric = false;
            bool ald = SheetAldric;
            PortraitStudio.I?.SetHero(ald || (Hero.I != null && Hero.I.isAldric));
            if (!invReopen) AudioFX.Play("bag_open", 0.8f, 0.05f);
            invReopen = false;
            if (bagButton != null && bagButton.TryGetComponent<UIPulse>(out var hp)) { Destroy(hp); bagButton.localScale = Vector3.one; }
            GameManager.Paused = true; Time.timeScale = 0f;
            var d = SaveSystem.Data;

            var dim = UISkin.Stretch("modalKarartma", menuLayer);
            UISkin.Img(dim, UISkin.Square, new Color(0, 0, 0, 0.35f)).raycastTarget = true;
            const float PW = 1440, PH = 860;
            var panel = UISkin.Rect("karakterSayfasi", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(PW, PH));
            panel.gameObject.AddComponent<PopIn>();
            panel.localScale = Vector3.one * 0.78f;
            var keepScale = panel.gameObject.AddComponent<KeepScale>(); keepScale.scale = 0.78f;

            void Close() { AudioFX.Play("bag_close", 0.8f, 0.05f); Destroy(dim.gameObject); GameManager.Paused = false; Time.timeScale = GameManager.Speed; PortraitStudio.I?.SetHero(Hero.I != null && Hero.I.isAldric); }
            void Reopen() { invReopen = true; Destroy(dim.gameObject); GameManager.Paused = false; Time.timeScale = GameManager.Speed; ShowInventory(); }
            RectTransform At(Transform p, string n, float x, float y, float w, float h) =>   // sol üstten piksel konum
                UISkin.Rect(n, p, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));

            // ================= Sol: karakter sayfası
            var left = At(panel, "karakter", 0, 0, 640, PH);
            UISkin.Img(left, UISkin.Panel, Color.white);
            Ribbon(left, 640);
            // Sekmeler (WoW karakter penceresi gibi): Purrcival | Aldric
            if (AldricTabAvailable)
            {
                void Tab(string label, float x, bool on, bool toAldric)
                {
                    var b = UISkin.Button(panel, label, new Vector2(0, 1), new Vector2(x, 44), new Vector2(300, 66), () => { if (SheetAldric == toAldric) return; SheetAldric = toAldric; AudioFX.Play("click", 0.6f); Reopen(); }, 26);
                    var bi = b.GetComponent<Image>(); if (bi != null) bi.color = on ? Color.white : new Color(0.55f, 0.55f, 0.6f, 0.9f);
                    b.GetComponentInChildren<Text>().color = on ? UISkin.Gold : new Color(0.75f, 0.72f, 0.68f);
                }
                Tab("Sir Purrcival", 170, !ald, false);
                Tab("Aldric", 480, ald, true);
            }
            UISkin.Label(At(left, "ad", 0, 22, 640, 50), ald ? "Aldric the Undying" : "Sir Purrcival", 36, UISkin.Gold, TextAnchor.MiddleCenter, true).gameObject.AddComponent<Outline>().effectColor = new Color(0.15f, 0.02f, 0, 0.95f);
            Corners(left, 640, PH);
            UISkin.Label(At(left, "seviye", 0, 66, 640, 30), Loc.T("Level") + " " + d.level, 22, UISkin.Parchment);
            // Karakter arka planı (koyu) + canlı 3D önizleme
            var stage = At(left, "sahne", 140, 104, 360, 520);
            UISkin.Img(stage, UISkin.GoldSlot, Color.white).type = Image.Type.Sliced;
            UISkin.Img(UISkin.Stretch("isik", stage, 6), UISkin.Radial, new Color(0.35f, 0.45f, 0.9f, 0.55f)).raycastTarget = false;
            var feet = UISkin.Rect("ayakHale", stage, new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(300, 70));
            UISkin.Img(feet, UISkin.Radial, new Color(1f, 0.85f, 0.45f, 0.5f)).raycastTarget = false;
            var raw = UISkin.Stretch("onizleme", stage, 4).gameObject.AddComponent<RawImage>();
            raw.texture = PortraitStudio.I != null ? (PortraitStudio.I.heroFullRT ?? PortraitStudio.I.heroRT) : null;
            raw.raycastTarget = false;

            const float S = 96;
            var slotRects = new Dictionary<string, RectTransform>();
            Text info = null; Button equipBtn = null; RawImage cardIcon = null; RectTransform cardIconBox = null;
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

            RectTransform tip = null, tipAnchor = null;
            // WoW ipucu: tıklanan eşyanın hemen yanında açılır; simge ipucunun sol üst köşesine sabitli, sağında bilgiler
            void ShowTip(string text, string btn, bool active, System.Action act, string iconId)
            {
                if (tip != null) Destroy(tip.gameObject);
                if (tipAnchor == null) return;
                Vector3 wp = tipAnchor.TransformPoint(tipAnchor.rect.center);
                Vector2 lp = panel.InverseTransformPoint(wp);
                bool toLeft = lp.x > 150;   // sağ yarıdaysa ipucu sola açılır
                const float TW = 430;
                tip = UISkin.Rect("ipucu", panel, new Vector2(0.5f, 0.5f), new Vector2(toLeft ? 1 : 0, 1), Vector2.zero, new Vector2(TW, 200));
                float half = tipAnchor.rect.width / 2f + 10f;
                tip.anchoredPosition = lp + new Vector2(toLeft ? -half : half + 96, tipAnchor.rect.height / 2f);
                var bg = UISkin.Img(tip, UISkin.Square, new Color(0.03f, 0.03f, 0.06f, 0.96f)); bg.raycastTarget = true;
                UISkin.Img(UISkin.Stretch("cerceve", tip, -2), UISkin.GoldSlot, new Color(1, 1, 1, 0.9f)).type = Image.Type.Sliced;
                foreach (Transform c in tip) c.SetAsFirstSibling();
                var t = UISkin.Label(UISkin.Rect("yazi", tip, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -12), new Vector2(TW - 32, 10)), text, 19, UISkin.Parchment, TextAnchor.UpperLeft);
                t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
                float th = t.preferredHeight;
                ((RectTransform)t.transform.parent).sizeDelta = new Vector2(TW - 32, th);
                float h = th + 28 + (btn != null ? 70 : 0);
                tip.sizeDelta = new Vector2(TW, h);
                // Simge: ipucunun sol üstüne yapışık (WoW gibi)
                var ib = UISkin.Rect("simge", tip, new Vector2(toLeft ? 1 : 0, 1), new Vector2(toLeft ? 0 : 1, 1), new Vector2(toLeft ? 6 : -6, 0), new Vector2(84, 84));
                UISkin.Img(ib, UISkin.GoldSlot, Color.white).type = Image.Type.Sliced;
                var ri = UISkin.Stretch("i", ib, 5).gameObject.AddComponent<RawImage>(); ri.texture = ItemIcons.Get(iconId); ri.raycastTarget = false;
                if (btn != null)
                {
                    var b = UISkin.Button(tip, btn, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(200, 56), () => act?.Invoke(), 24);
                    b.interactable = active;
                }
                // Panel dışına taşmasın
                var pr = panel.rect; var tp = tip.anchoredPosition;
                tp.y = Mathf.Clamp(tp.y, pr.yMin + h, pr.yMax);
                tip.anchoredPosition = tp;
                tip.gameObject.AddComponent<PopIn>();
            }

            void ShowInfo(string text, string btn, bool active, System.Action act, string iconId = null)
            {
                if (iconId != null && tipAnchor != null)
                {
                    // Eşya: WoW ipucu, alt kart sadece ipucu yazısı
                    ShowTip(text, btn, active, act, iconId);
                    info.text = Loc.T("Drag the item onto your hero, or use the button in its tooltip.");
                    cardIconBox.gameObject.SetActive(false);
                    equipBtn.gameObject.SetActive(false);
                    return;
                }
                if (tip != null) Destroy(tip.gameObject);
                info.text = text;
                // Seçilen eşyanın simgesi bilgi kartında da görünür (kaybolmaz)
                cardIconBox.gameObject.SetActive(iconId != null);
                if (iconId != null) cardIcon.texture = ItemIcons.Get(iconId);
                var irt = (RectTransform)info.transform.parent;
                irt.anchoredPosition = new Vector2(iconId != null ? 140 : 22, 0);
                irt.sizeDelta = new Vector2(iconId != null ? 370 : 480, 196);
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
                if (ald)
                {
                    var swA = Gear.Get(id) == null ? Items.Get(id) : null;
                    if (Gear.Get(id) != null) Gear.EquipAldric(id);
                    else if (swA != null && swA.rarity == Rarity.Efsanevi) { GiveAldric(id); return; }
                    else { Toast(Loc.T("Aldric only wields legendary blades.")); return; }
                    Reopen(); return;
                }
                if (Gear.Get(id) != null) Gear.Equip(id); else hero.Equip(id);
                if (!d.lootTutorialDone) { d.lootTutorialDone = true; SaveSystem.Save(); }
                Reopen();
            }

            void Slot(string slotName, float x, float y, string itemId, bool isSword, Texture iconOverride = null)
            {
                var sc = At(left, "yuva_" + slotName, x, y, S, S);
                slotRects[slotName] = sc;
                bool has = itemId != null && (isSword ? Items.Get(itemId) != null : Gear.Get(itemId) != null);
                UISkin.Img(sc, UISkin.GoldSlot, Color.white).type = Image.Type.Sliced;
                if (has) { var rcol = Loot.ColorOf(itemId); UISkin.Img(UISkin.Stretch("hale", sc, -10), UISkin.Radial, new Color(rcol.r, rcol.g, rcol.b, 0.45f)).raycastTarget = false; }
                var img = UISkin.Stretch("simge", sc, 6).gameObject.AddComponent<RawImage>();
                img.raycastTarget = false;
                img.texture = iconOverride != null ? iconOverride : has ? ItemIcons.Get(itemId) : ItemIcons.EmptySlot(slotName);
                var bt = sc.gameObject.AddComponent<Button>();
                bt.transition = Selectable.Transition.None;
                bt.onClick.AddListener(() =>
                {
                    tipAnchor = sc;
                    AudioFX.Play("click", 0.5f);
                    Glow(null);
                    if (!has) { ShowInfo($"<size=24><b>{Loc.T(slotName)}</b></size>\n" + Loc.T("Empty. Items that fit here glow when you pick them in the bag."), null, false, null); return; }
                    if (isSword) ShowInfo(Detail(itemId), null, false, null, itemId);
                    else ShowInfo(Detail(itemId), "Unequip", true, () => { if (ald) Gear.UnequipAldric(itemId); else Gear.Unequip(itemId); Reopen(); }, itemId);
                });
                sc.gameObject.AddComponent<ButtonPop>();
            }
            string Eq(GearSlot sl) => ald ? Gear.AldricIn(sl)?.id : Gear.EquippedIn(sl)?.id;
            // WoW düzeni: sol sütun Miğfer/Kolye/Zırh/Kalıntı, sağ sütun Yüzük/Çizme, altta ortada silah
            if (ald || !Gear.OnlyAldricWearsGear)
            {
                Slot("Helm", 26, 110, Eq(GearSlot.Helm), false);
                Slot("Amulet", 26, 222, Eq(GearSlot.Amulet), false);
                Slot("Armor", 26, 334, Eq(GearSlot.Armor), false);
                Slot("Ring", 518, 110, Eq(GearSlot.Ring), false);
                Slot("Boots", 518, 222, Eq(GearSlot.Boots), false);
            }
            else
            {
                // Kedi: şimdilik sadece pelerin (kendi pelerini) + iki hançer
                var cs = At(left, "yuva_Cloak", 26, 110, S, S);
                UISkin.Img(cs, UISkin.GoldSlot, Color.white).type = Image.Type.Sliced;
                var ci2 = UISkin.Stretch("simge", cs, 6).gameObject.AddComponent<RawImage>(); ci2.raycastTarget = false;
                ci2.texture = ItemIcons.EmptySlot("Cloak");   // kedinin pelerini yok (ileride pelerin eşyası)
                var cbt = cs.gameObject.AddComponent<Button>(); cbt.transition = Selectable.Transition.None;
                cbt.onClick.AddListener(() => { tipAnchor = cs; Glow(null); ShowInfo($"<size=24><b>{Loc.T("Cloak")}</b></size>\n" + Loc.T("Empty. Cloaks will come later. Helms, armor and boots go to Aldric (Aldric tab)."), null, false, null); });
                cs.gameObject.AddComponent<ButtonPop>();
            }
            if (ald) Slot("Sword", 272, 640, string.IsNullOrEmpty(d.aldricSword) ? null : d.aldricSword, true);   // Aldric: iki elli büyük kılıç
            else
            {
                // İki elde hançer: sağ el + sol el (statlar kuşanılan silahtan; görünüm hep kedinin hançeri)
                Slot("Sword", 214, 640, d.equipped, true, ItemIcons.Dagger(d.equipped, false));
                Slot("OffHand", 330, 640, d.equipped, true, ItemIcons.Dagger(d.equipped, true));
            }
            // Kalıntılar (bölüm ödülleri): sağ sütunda, dokununca güçleri (kedinin)
            if (!ald && !Gear.OnlyAldricWearsGear)
            {
                var rs = At(left, "yuva_Relic", 518, 334, S, S);
                RelicDef last = null; string powers = "";
                foreach (var r in Relics.All) if (Relics.Has(r.id)) { last = r; powers += $"<color=#{ColorUtility.ToHtmlStringRGB(r.color)}>{Loc.T(r.name)}</color>: {Loc.T(r.power)}\n"; }
                var ri = rs.gameObject.AddComponent<RawImage>(); ri.texture = last != null ? ItemIcons.Relic(last) : ItemIcons.EmptySlot("Relic");
                if (last != null) { UISkin.Img(UISkin.Stretch("kenar", rs, -2), UISkin.Ring, last.color).raycastTarget = false; }
                rs.gameObject.AddComponent<Button>().onClick.AddListener(() =>
                {
                    Glow(null);
                    ShowInfo(powers != "" ? "<size=24><b>" + Loc.T("Relics") + "</b></size>\n<size=18>" + powers.TrimEnd('\n') + "</size>" : Loc.T("Relics are earned by defeating chapter bosses."), null, false, null);
                });
            }
            // Statlar
            if (ald)
            {
                float ghp = 0, gar = 0, gdp = 0; foreach (var g in Gear.AldricEquipped()) { ghp += g.hp; gar += g.armor; gdp += g.dmgPct; }
                UISkin.Label(At(left, "istat", 30, 748, 580, 96),
                    $"{Loc.T("Aldric's gear")}: <color=#ff6a6a>♥</color> +{Mathf.RoundToInt(ghp * 2f)}   <color=#9ecbff>⛨</color> +{Mathf.RoundToInt(gar)}   <color=#ffb35a>⚔</color> +{Mathf.RoundToInt(gdp * 100)}%\n" +
                    $"<size=18><color=#cfc6b4>{Loc.T("Pick an item in the bag to put it on Aldric.")}</color></size>", 22, UISkin.Parchment);
            }
            else
            UISkin.Label(At(left, "istat", 30, 748, 580, 96),
                $"<color=#ff6a6a>♥</color> {Loc.T("Health")} <color=#ffffff>{Mathf.RoundToInt(hero.unit.maxHp)}</color>      <color=#ffb35a>⚔</color> {Loc.T("Damage")} <color=#ffffff>{Mathf.RoundToInt(hero.unit.damage)}</color>\n" +
                $"<color=#ffd75a>●</color> {Loc.T("Gold")} <color=#ffd75a>{d.gold}</color>      <color=#ff8aa0>♦</color> {Loc.T("Potions")} <color=#ffffff>{d.potions}</color>", 22, UISkin.Parchment);

            // ================= Sağ: çanta
            var right = At(panel, "canta", 660, 0, 780, PH);
            UISkin.Img(right, UISkin.Panel, Color.white);
            Ribbon(right, 780);
            UISkin.Label(At(right, "baslik", 0, 22, 780, 50), "Bag", 36, UISkin.Gold, TextAnchor.MiddleCenter, true).gameObject.AddComponent<Outline>().effectColor = new Color(0.15f, 0.02f, 0, 0.95f);
            Corners(right, 780, PH);

            var items = new List<string>(d.swords); items.AddRange(d.gear);
            items.RemoveAll(id => id == d.equipped || Gear.IsEquipped(id) || Gear.IsOnAldric(id) || id == d.aldricSword);   // WoW gibi: kuşanılan eşya çantada durmaz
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
                var ci = UISkin.Img(cell, UISkin.GoldSlot, new Color(1, 1, 1, 0.75f)); ci.type = Image.Type.Sliced; ci.raycastTarget = false;
                int idx = invPage * BagPage + i;
                if (idx >= items.Count) continue;
                string id = items[idx];
                var gd = Gear.Get(id);
                string target = gd != null ? gd.SlotName : "Sword";
                var icon = ItemIcons.Get(id);
                var rc2 = Loot.ColorOf(id);
                UISkin.Img(UISkin.Stretch("hale", cell, -6), UISkin.Radial, new Color(rc2.r, rc2.g, rc2.b, 0.35f)).raycastTarget = false;
                var ic = UISkin.Stretch("simge", cell, 7).gameObject.AddComponent<RawImage>(); ic.texture = icon;
                int cmp = Gear.Compare(id);
                if (cmp != 0)
                {
                    var arrow = UISkin.Label(UISkin.Rect("ok", cell, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-4, -2), new Vector2(34, 34)),
                        cmp > 0 ? "▲" : "▼", cmp > 0 ? 26 : 18, cmp > 0 ? new Color(0.36f, 1f, 0.42f) : new Color(1f, 0.4f, 0.35f, 0.75f), TextAnchor.UpperRight, true);
                    arrow.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
                }
                var b = ic.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() =>
                {
                    AudioFX.Play("click", 0.5f);
                    invSelected = id;
                    tipAnchor = cell;
                    Glow(target);
                    // Efsanevi kılıç: Aldric'e verilebilir (kedi hançer kullanır; kılıcı kuşanmak hançerlere gücünü verir)
                    var sw = Gear.Get(id) == null ? Items.Get(id) : null;
                    if (sw != null && sw.rarity == Rarity.Efsanevi && SaveSystem.Data.aldricSword != id)
                        ShowInfo(Detail(id), "Give to Aldric", true, () => GiveAldric(id), id);
                    else ShowInfo(Detail(id), ald || (Gear.Get(id) != null && Gear.OnlyAldricWearsGear) ? "Equip on Aldric" : "Equip", true, () => Equip(id), id);
                });
                ic.gameObject.AddComponent<ButtonPop>();
                var drag = ic.gameObject.AddComponent<ItemDrag>();
                drag.dropZone = left; drag.icon = icon; drag.label = Loot.NameOf(id); drag.color = Loot.ColorOf(id);
                drag.onBegin = () => Glow(target);
                drag.onDrop = () => Equip(id);
                if (id == tutorialId)
                {
                    // Rehber: eşyanın üstünde zıplayan ok, hedef yuva parlıyor
                    var arrowTip = UISkin.Label(UISkin.Rect("rehberOk", cell, new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(80, 60)), "▼", 48, new Color(0.4f, 1f, 0.45f), TextAnchor.LowerCenter, true);
                    arrowTip.gameObject.AddComponent<Outline>().effectColor = Color.black;
                    arrowTip.gameObject.AddComponent<UIBob>();
                    arrowTip.raycastTarget = false;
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

            // Para (WoW çantası gibi ızgaranın altında sağda): altın simgesi + miktar, iksir sayısı
            {
                var money = At(right, "para", 530, 572, 220, 40);
                UISkin.Img(UISkin.Rect("altinSimge", money, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-4, 0), new Vector2(30, 30)), UISkin.Coin, Color.white).raycastTarget = false;
                var mt = UISkin.Label(UISkin.Rect("miktar", money, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(150, 40)), d.gold.ToString(), 24, UISkin.Gold, TextAnchor.MiddleRight, true);
                mt.gameObject.AddComponent<Outline>().effectColor = Color.black;
                UISkin.Img(UISkin.Rect("iksirSimge", money, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(30, 30)), UISkin.AbilityIcon("potion", KS.Hex("e2405a")), Color.white).raycastTarget = false;
                var pt = UISkin.Label(UISkin.Rect("iksir", money, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(60, 40)), "x" + d.potions, 22, KS.Hex("ff8a9a"), TextAnchor.MiddleLeft, true);
                pt.gameObject.AddComponent<Outline>().effectColor = Color.black;
            }
            // Bilgi kartı (sağ altta)
            var card = At(right, "bilgi", 30, 620, 720, 214);
            UISkin.Img(card, UISkin.PanelLight, new Color(1, 1, 1, 0.9f));
            info = UISkin.Label(UISkin.Rect("yazi", card, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(480, 196)),
                Loc.T("Tap an item to see it. The slot it fits will glow. Drag it onto your hero or press Equip."), 19, UISkin.Parchment, TextAnchor.MiddleLeft);
            info.horizontalOverflow = HorizontalWrapMode.Wrap; info.verticalOverflow = VerticalWrapMode.Overflow;
            cardIconBox = UISkin.Rect("kartSimge", card, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(104, 104));
            UISkin.Img(cardIconBox, UISkin.GoldSlot, Color.white).type = Image.Type.Sliced;
            cardIcon = UISkin.Stretch("simge", cardIconBox, 6).gameObject.AddComponent<RawImage>(); cardIcon.raycastTarget = false;
            cardIconBox.gameObject.SetActive(false);
            equipBtn = UISkin.Button(card, "Equip", new Vector2(1, 0.5f), new Vector2(-110, 0), new Vector2(190, 76), () => { }, 28);
            equipBtn.gameObject.SetActive(false);

            if (tutorialId != null)
            {
                var gd = Gear.Get(tutorialId);
                Glow(gd != null ? gd.SlotName : "Sword");
                var ti = items.IndexOf(tutorialId) % BagPage;
                tipAnchor = (RectTransform)right.Find("hucre" + ti);
                ShowInfo("<color=#66ff70><b>" + Loc.T("New loot!") + "</b></color> " + Loc.T("Drag it onto your hero, or press Equip. It goes into the glowing slot.") + "\n\n" + Detail(tutorialId),
                    "Equip", true, () => Equip(tutorialId), tutorialId);
            }

            UISkin.Button(dim, "Close", new Vector2(0.5f, 0), new Vector2(0, 46), new Vector2(260, 70), Close, 26);
            BagToggle(dim, Close);
        }
        /// <summary>Efsanevi kılıcı Aldric'e verir: yanındaki Aldric hemen bu kılıçla görünür.</summary>
        void GiveAldric(string id)
        {
            SaveSystem.Data.aldricSword = id; SaveSystem.Save();
            AudioFX.Play("equip", 0.7f);
            foreach (var a in FindObjectsByType<ArslanAI>(FindObjectsSortMode.None))
                if (a.unit != null && a.unit.rig != null && a.unit.rig.weapon != null) Models.BuildSword(a.unit.rig.weapon, Models.AldricWeapon, Models.AldricSwordScale);
            Toast(string.Format(Loc.T("Aldric now wields {0}."), Loc.T(Items.Get(id).name)));
            ShowInventory();
        }
    }

    public class KeepScale : MonoBehaviour
    {
        public float scale = 1f;
        void LateUpdate() { if (GetComponent<PopIn>() == null) { transform.localScale = Vector3.one * scale; Destroy(this); } else transform.localScale *= scale; }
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
