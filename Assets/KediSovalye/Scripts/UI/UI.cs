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
    public class UI : MonoBehaviour
    {
        public static UI I;
        Canvas canvas;
        RectTransform root, hud, menuLayer, overlayLayer;
        Hero hero;

        // HUD parçaları
        Image hpFill, mpFill, xpFill, bossFill;
        Text hpText, mpText, levelText, nameText, objectiveText, goldText, potionText, bossName, toastText, interactText;
        RectTransform bossBar, interactBtn, toastBox;
        RawImage portrait, minimap;
        readonly List<AbilityButton> abilityButtons = new List<AbilityButton>();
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
            else
            {
                var hint = UISkin.Rect("klavye", hud, new Vector2(0, 0), new Vector2(0, 0), new Vector2(30, 24), new Vector2(560, 60));
                UISkin.Label(hint, "WASD: yürü · Fare: tıkla-yürü/saldır · Q E C Shift R T: yetenekler · F: etkileşim · H: iksir", 20, new Color(1, 1, 1, 0.55f), TextAnchor.LowerLeft);
            }
            BuildToast();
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

        void BuildHeroFrame()
        {
            var art = Resources.Load<Texture2D>("UI/HeroFrame");
            if (art != null)
            {
                var fr = UISkin.Rect("KahramanCercevesi", hud, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-230, 10), new Vector2(780, 390));
                var apr = Norm("portre", fr, 110, 195, 590, 675);
                apr.gameObject.AddComponent<Image>().sprite = UISkin.Round;
                apr.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                portrait = UISkin.Stretch("rt", apr).gameObject.AddComponent<RawImage>();
                portrait.texture = PortraitStudio.I != null ? PortraitStudio.I.heroRT : null;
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
            var frame = UISkin.Rect("KahramanCercevesi", hud, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-260, 18), new Vector2(660, 190));
            UISkin.Img(frame, UISkin.Panel, Color.white);
            var pr = UISkin.Rect("portre", frame, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(162, 162));
            UISkin.Img(pr, UISkin.Round, UISkin.GoldDark);
            var prIn = UISkin.Stretch("p", pr, 6);
            prIn.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            prIn.gameObject.AddComponent<Image>().sprite = UISkin.Round;
            portrait = UISkin.Stretch("rt", prIn).gameObject.AddComponent<RawImage>();
            portrait.texture = PortraitStudio.I != null ? PortraitStudio.I.heroRT : null;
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
            var box = UISkin.Rect("Hedef", hud, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(620, 120));
            UISkin.Img(box, UISkin.Panel, new Color(1, 1, 1, 0.92f));
            objectiveText = UISkin.Label(UISkin.Stretch("t", box, 22), "", 26, UISkin.Parchment, TextAnchor.MiddleLeft);
            // Çanta (envanter) ve duraklatma
            var bag = UISkin.Button(hud, "Çanta", new Vector2(0, 1), new Vector2(110, -200), new Vector2(170, 70), ShowInventory, 26);
            var pause = UISkin.Button(hud, "II", new Vector2(0, 1), new Vector2(240, -200), new Vector2(70, 70), () => GameManager.I.Pause(true), 28);
        }

        void BuildMinimap()
        {
            var mm = UISkin.Rect("Minimap", hud, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(280, 280));
            UISkin.Img(mm, UISkin.Round, UISkin.Gold);
            var inner = UISkin.Stretch("ic", mm, 8);
            inner.gameObject.AddComponent<Image>().sprite = UISkin.Round;
            inner.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            minimap = UISkin.Stretch("rt", inner).gameObject.AddComponent<RawImage>();
            minimap.texture = CameraRig.I.minimapRT;
            minimap.raycastTarget = false;
            UISkin.Img(UISkin.Stretch("halka", mm, 2), UISkin.Ring, UISkin.GoldDark);
            var res = UISkin.Rect("Kaynaklar", hud, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -316), new Vector2(280, 56));
            UISkin.Img(res, UISkin.Panel, Color.white);
            goldText = UISkin.Label(UISkin.Rect("altin", res, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(140, 50)), "", 26, UISkin.Gold, TextAnchor.MiddleLeft, true);
            potionText = UISkin.Label(UISkin.Rect("iksir", res, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(120, 50)), "", 26, KS.Hex("ff7a8a"), TextAnchor.MiddleRight, true);
        }

        void BuildAbilities()
        {
            var area = UISkin.Rect("Yetenekler", hud, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 24), new Vector2(560, 470));
            // Büyük saldırı düğmesi
            var atk = new AbilityButton(area, -1, "attack", KS.Hex("e2bd6a"), new Vector2(-130, 130), 220, "Saldır", hero);
            abilityButtons.Add(atk);
            Vector2[] slots = { new Vector2(-330, 90), new Vector2(-310, 250), new Vector2(-190, 360), new Vector2(-40, 390), new Vector2(-420, 230), new Vector2(-460, 380) };
            for (int i = 0; i < hero.abilities.Length && i < slots.Length; i++)
            {
                var a = hero.abilities[i];
                abilityButtons.Add(new AbilityButton(area, i, a.id, a.color, slots[i], i == 4 || a.id == "combo" ? 150 : 130, a.key, hero));
            }
            // İksir
            var pot = UISkin.Rect("iksirBtn", area, new Vector2(1, 0), new Vector2(0.5f, 0.5f), new Vector2(-470, 70), new Vector2(100, 100));
            var pi = pot.gameObject.AddComponent<Image>(); pi.sprite = UISkin.AbilityIcon("potion", KS.Hex("e2405a"));
            var ring = Resources.Load<Texture2D>("UI/SlotRing");
            if (ring != null)
            {
                var rr = UISkin.Stretch("halka", pot, -14).gameObject.AddComponent<Image>();
                rr.sprite = Sprite.Create(ring, new Rect(0, 0, ring.width, ring.height), new Vector2(0.5f, 0.5f)); rr.raycastTarget = false;
            }
            pot.gameObject.AddComponent<Button>().onClick.AddListener(() => hero.DrinkPotion());
            pot.gameObject.AddComponent<ButtonPop>();
            // Etkileşim düğmesi (yakında bir şey varsa görünür)
            interactBtn = UISkin.Rect("etkilesim", hud, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-300, 520), new Vector2(300, 84));
            UISkin.Img(interactBtn, UISkin.PanelLight, Color.white).raycastTarget = true;
            interactBtn.gameObject.AddComponent<Button>().onClick.AddListener(() => hero.Interact());
            interactBtn.gameObject.AddComponent<ButtonPop>();
            interactText = UISkin.Label(interactBtn, "", 28, UISkin.Gold, TextAnchor.MiddleCenter, true);
            interactBtn.gameObject.SetActive(false);
        }

        void BuildBossBar()
        {
            bossBar = UISkin.Rect("BossBar", hud, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(860, 92));
            UISkin.Img(bossBar, UISkin.Panel, Color.white);
            bossName = UISkin.Label(UISkin.Rect("ad", bossBar, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(820, 40)), "", 28, KS.Hex("ff8a7a"), TextAnchor.MiddleCenter, true);
            var bg = UISkin.Rect("bar", bossBar, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(800, 28));
            UISkin.Img(bg, UISkin.Bar, new Color(0, 0, 0, 0.8f));
            bossFill = UISkin.Stretch("d", bg, 3).gameObject.AddComponent<Image>();
            bossFill.sprite = UISkin.Bar; bossFill.type = Image.Type.Filled; bossFill.fillMethod = Image.FillMethod.Horizontal; bossFill.color = KS.Hex("c0263a");
            bossBar.gameObject.SetActive(boss != null);
        }

        void BuildToast()
        {
            if (toastBox != null) Destroy(toastBox.gameObject);
            toastBox = UISkin.Rect("Toast", overlayLayer, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(1100, 70));
            UISkin.Img(toastBox, UISkin.Panel, Color.white);
            toastText = UISkin.Label(toastBox, "", 28, UISkin.Parchment);
            toastBox.gameObject.SetActive(false);
        }

        public void SetObjective(string text) { if (objectiveText) objectiveText.text = "<color=#e2bd6a>Görev:</color> " + text; }

        public void Toast(string text)
        {
            if (toastBox == null) return;
            toastText.text = text;
            toastBox.gameObject.SetActive(true);
            toastT = 3.5f;
        }

        public void SetBoss(Unit b)
        {
            boss = b;
            if (bossBar) bossBar.gameObject.SetActive(b != null);
            if (b != null && bossName) bossName.text = b.displayName;
        }

        void Update()
        {
            if (toastT > 0) { toastT -= Time.unscaledDeltaTime; if (toastT <= 0 && toastBox) toastBox.gameObject.SetActive(false); }
            if (hero == null || !hud.gameObject.activeSelf) return;
            var u = hero.unit;
            var d = SaveSystem.Data;
            hpFill.fillAmount = Mathf.Lerp(hpFill.fillAmount, u.hp / u.maxHp, Time.unscaledDeltaTime * 10f);
            mpFill.fillAmount = hero.mana / hero.maxMana;
            xpFill.fillAmount = (float)d.xp / hero.XpNext;
            hpText.text = $"{Mathf.CeilToInt(u.hp)} / {Mathf.CeilToInt(u.maxHp)}";
            mpText.text = $"{Mathf.FloorToInt(hero.mana)} / {Mathf.FloorToInt(hero.maxMana)}";
            levelText.text = d.level.ToString();
            nameText.text = u.displayName;
            goldText.text = d.gold + " altın";
            potionText.text = d.potions + " iksir";
            foreach (var b in abilityButtons) b.Refresh();
            bool near = hero.nearInteract != null && GameManager.CanControl;
            interactBtn.gameObject.SetActive(near);
            if (near) interactText.text = hero.nearInteract.label + "  (F)";
            if (boss != null)
            {
                bossFill.fillAmount = Mathf.Lerp(bossFill.fillAmount, boss.hp / boss.maxHp, Time.unscaledDeltaTime * 6f);
                if (boss.Dead) SetBoss(null);
            }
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
                if (e.Dead || !e.showHpBar || e.team != Team.Enemy || (e.hp >= e.maxHp && !e.isElite)) continue;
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
            }
            for (int i = n; i < enemyBars.Count; i++) enemyBars[i].transform.parent.gameObject.SetActive(false);
        }

        /// <summary>Dünyaya dokunma/tıklama: düşmana dokun → saldır, yere dokun → yürü (WC3 tarzı).</summary>
        void HandleWorldTap()
        {
            if (!GameManager.CanControl || Joystick.Active) return;
            Vector2 pos; bool tap = false; int id = -1;
            if (Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Began) { pos = Input.GetTouch(0).position; tap = true; id = Input.GetTouch(0).fingerId; }
            else if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) { pos = Input.mousePosition; tap = true; }
            else return;
            if (!tap) return;
            if (EventSystem.current != null && (id >= 0 ? EventSystem.current.IsPointerOverGameObject(id) : EventSystem.current.IsPointerOverGameObject())) return;
            var cam = CameraRig.I.cam;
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

        IEnumerator DialogueCo(Line[] lines, Action onDone)
        {
            var gm = GameManager.I;
            var prev = gm.state;
            gm.SetState(GameManager.State.Dialogue);
            var panel = UISkin.Rect("Diyalog", overlayLayer, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1500, 300));
            UISkin.Img(panel, UISkin.Panel, Color.white).raycastTarget = true;
            var prt = UISkin.Rect("portre", panel, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(250, 250));
            UISkin.Img(prt, UISkin.Round, UISkin.GoldDark);
            var pin = UISkin.Stretch("p", prt, 7);
            pin.gameObject.AddComponent<Image>().sprite = UISkin.Round;
            pin.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var raw = UISkin.Stretch("rt", pin).gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            var nameT = UISkin.Label(UISkin.Rect("ad", panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(300, -20), new Vector2(1100, 54)), "", 36, UISkin.Gold, TextAnchor.MiddleLeft, true);
            var body = UISkin.Label(UISkin.Rect("metin", panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(300, -80), new Vector2(1160, 190)), "", 32, UISkin.Parchment, TextAnchor.UpperLeft);
            var hint = UISkin.Label(UISkin.Rect("ipucu", panel, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-28, 14), new Vector2(400, 40)), "Devam ▸", 24, new Color(1, 1, 1, 0.5f), TextAnchor.LowerRight);
            bool skipAll = false;
            UISkin.Button(panel, "Atla", new Vector2(1, 1), new Vector2(-90, -40), new Vector2(140, 56), () => skipAll = true, 24);
            foreach (var line in lines)
            {
                if (skipAll) break;
                bool narrator = string.IsNullOrEmpty(line.who);
                prt.gameObject.SetActive(!narrator);
                if (!narrator && PortraitStudio.I != null) raw.texture = PortraitStudio.I.Speaker(line.who);
                nameT.text = narrator ? "" : Speakers.Name(line.who);
                nameT.color = Speakers.Color(line.who);
                body.fontStyle = narrator ? FontStyle.Italic : FontStyle.Normal;
                var bodyRt = (RectTransform)body.transform.parent;
                bodyRt.anchoredPosition = narrator ? new Vector2(60, -70) : new Vector2(300, -80);
                // Daktilo efekti
                string full = line.text;
                float t = 0; int shown = 0;
                yield return null;
                while (shown < full.Length)
                {
                    t += Time.unscaledDeltaTime * 55f;
                    shown = Mathf.Min(full.Length, (int)t);
                    body.text = full.Substring(0, shown);
                    if (Advance() || skipAll) { shown = full.Length; body.text = full; }
                    yield return null;
                }
                yield return null;
                while (!Advance() && !skipAll) yield return null;
                AudioFX.Play("click", 0.3f, 0);
            }
            Destroy(panel.gameObject);
            if (gm.state == GameManager.State.Dialogue) gm.SetState(prev == GameManager.State.Dialogue ? GameManager.State.Playing : prev);
            onDone?.Invoke();
        }

        static bool Advance() =>
            Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ||
            (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);

        // ================================================================== Ödül pencereleri
        public void ShowLoot(string swordId, int gold, int potions, bool newSword)
        {
            var panel = Modal("Hazine!", 820, 460);
            string body = "";
            if (swordId != null)
            {
                var s = Items.Get(swordId);
                body += $"<size=40><color=#{ColorUtility.ToHtmlStringRGB(s.RarityColor)}>{s.name}</color></size>\n<color=#{ColorUtility.ToHtmlStringRGB(s.RarityColor)}>{s.RarityName}</color>  ·  +{s.bonusDamage} hasar  ·  +%{Mathf.RoundToInt(s.bonusCrit * 100)} kritik\n<i>{s.lore}</i>\n";
            }
            if (gold > 0) body += $"\n+{gold} altın";
            if (potions > 0) body += $"   +{potions} iksir";
            UISkin.Label(UISkin.Rect("m", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(740, 280)), body, 28, UISkin.Parchment);
            if (swordId != null && newSword)
                UISkin.Button(panel, "Kuşan", new Vector2(0.5f, 0), new Vector2(-170, 70), new Vector2(300, 80), () => { hero?.Equip(swordId); CloseModal(panel); });
            UISkin.Button(panel, "Tamam", new Vector2(0.5f, 0), new Vector2(swordId != null && newSword ? 170 : 0, 70), new Vector2(300, 80), () => CloseModal(panel));
        }

        public void ShowRelic(RelicDef r)
        {
            var panel = Modal("Yeni Güç!", 900, 480);
            UISkin.Label(UISkin.Rect("m", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(820, 300)),
                $"<size=44><color=#{ColorUtility.ToHtmlStringRGB(r.color)}>{r.name}</color></size>\n\n{r.power}\n\n<i>{r.lore}</i>", 28, UISkin.Parchment);
            UISkin.Button(panel, "Harika!", new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(320, 80), () => { CloseModal(panel); ShowHUD(hero); });
        }

        RectTransform Modal(string title, float w, float h)
        {
            GameManager.Paused = true; Time.timeScale = 0f;
            var dim = UISkin.Stretch("modalKarartma", menuLayer);
            UISkin.Img(dim, UISkin.Square, new Color(0, 0, 0, 0.55f)).raycastTarget = true;
            var panel = UISkin.Rect("modal", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            UISkin.Img(panel, UISkin.Panel, Color.white);
            UISkin.Label(UISkin.Rect("baslik", panel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(w - 40, 70)), title, 46, UISkin.Gold, TextAnchor.MiddleCenter, true);
            panel.gameObject.AddComponent<PopIn>();
            return panel;
        }

        void CloseModal(RectTransform panel)
        {
            Destroy(panel.parent.gameObject);
            GameManager.Paused = false; Time.timeScale = 1f;
        }

        // ================================================================== Envanter
        void ShowInventory()
        {
            if (!GameManager.CanControl) return;
            var art = Resources.Load<Texture2D>("UI/InventoryPanel");
            if (art != null) { ShowInventoryArt(art); return; }
            var panel = Modal("Çanta", 1200, 760);
            var d = SaveSystem.Data;
            float y = -110;
            foreach (var id in d.swords)
            {
                var s = Items.Get(id);
                var row = UISkin.Rect("k_" + id, panel, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(1100, 86));
                UISkin.Img(row, UISkin.PanelLight, id == d.equipped ? new Color(1.1f, 1.05f, 0.8f) : Color.white);
                UISkin.Label(UISkin.Rect("ad", row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(760, 80)),
                    $"<color=#{ColorUtility.ToHtmlStringRGB(s.RarityColor)}>{s.name}</color>  <size=22>({s.RarityName}) +{s.bonusDamage} hasar, +%{Mathf.RoundToInt(s.bonusCrit * 100)} kritik{(s.burnDps > 0 ? ", yakar" : "")}{(s.flame.a > 0 ? ", mavi alev" : "")}</size>", 28, UISkin.Parchment, TextAnchor.MiddleLeft, true);
                if (id == d.equipped) UISkin.Label(UISkin.Rect("k", row, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-30, 0), new Vector2(220, 70)), "Kuşanıldı", 26, UISkin.Gold, TextAnchor.MiddleRight, true);
                else
                {
                    string cap = id;
                    UISkin.Button(row, "Kuşan", new Vector2(1, 0.5f), new Vector2(-130, 0), new Vector2(200, 64), () => { hero.Equip(cap); CloseModal(panel); ShowInventory(); }, 26);
                }
                y -= 96;
            }
            string relics = "";
            foreach (var r in Relics.All) if (Relics.Has(r.id)) relics += $"<color=#{ColorUtility.ToHtmlStringRGB(r.color)}>{r.name}</color>: {r.power}\n";
            if (relics != "")
                UISkin.Label(UISkin.Rect("esyalar", panel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(1100, 170)), relics, 22, UISkin.Parchment, TextAnchor.UpperLeft);
            UISkin.Button(panel, "Kapat", new Vector2(0.5f, 0), new Vector2(0, 54), new Vector2(280, 74), () => CloseModal(panel));
        }

        /// <summary>El çizimi çanta ekranı: solda 3D kahraman, ortada ekipman yuvaları (kılıç, pelerin, mühür), sağda 4x3 eşya ızgarası.</summary>
        void ShowInventoryArt(Texture2D art)
        {
            const float W = 1536, H = 1024;
            GameManager.Paused = true; Time.timeScale = 0f;
            var dim = UISkin.Stretch("modalKarartma", menuLayer);
            UISkin.Img(dim, UISkin.Square, new Color(0, 0, 0, 0.6f)).raycastTarget = true;
            var panel = UISkin.Rect("canta", dim, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1380, 920));
            panel.gameObject.AddComponent<PopIn>();
            var bg = UISkin.Stretch("arka", panel).gameObject.AddComponent<Image>();
            bg.sprite = Sprite.Create(art, new Rect(0, 0, art.width, art.height), new Vector2(0.5f, 0.5f)); bg.raycastTarget = true;
            var d = SaveSystem.Data;
            UISkin.Label(Norm("baslik", panel, 735, 85, 1245, 175, W, H), "Çanta", 40, UISkin.Gold, TextAnchor.MiddleCenter, true);
            // Kahraman önizlemesi (canlı 3D)
            var prev = Norm("onizleme", panel, 115, 160, 505, 830, W, H);
            var raw = prev.gameObject.AddComponent<RawImage>(); raw.texture = PortraitStudio.I != null ? PortraitStudio.I.heroRT : null; raw.uvRect = new Rect(0.15f, 0, 0.7f, 1f);
            var sw = Items.Get(d.equipped);
            UISkin.Label(Norm("istat", panel, 120, 700, 500, 830, W, H),
                $"<color=#{ColorUtility.ToHtmlStringRGB(sw.RarityColor)}>{sw.name}</color>\nSeviye {d.level} · Hasar {Mathf.RoundToInt(hero.unit.damage)} · Can {Mathf.RoundToInt(hero.unit.maxHp)}", 22, UISkin.Parchment);
            // Ekipman yuvaları: kuşanılan kılıç / pelerin / mühür
            void Glow(float cy, bool on, Color c) { if (on) { var g = UISkin.Img(Norm("parilti", panel, 550, cy - 85, 710, cy + 85, W, H), UISkin.Ring, c); } }
            Glow(330, true, sw.RarityColor);
            Glow(515, Relics.Has(Relics.MoonCloak), KS.Hex("3d6bff"));
            Glow(700, Relics.Has(Relics.OathSigil), KS.Hex("ffcf6b"));
            // Eşya ızgarası: sahip olunan kılıçlar
            float[] xs = { 742, 925, 1108, 1290 }; float[] ys = { 252, 435, 618 };
            Text info = UISkin.Label(Norm("bilgi", panel, 560, 850, 1480, 960, W, H), "Bir kılıca dokun: kuşan", 22, UISkin.Parchment);
            for (int i = 0; i < d.swords.Count && i < 12; i++)
            {
                var s2 = Items.Get(d.swords[i]); string id = s2.id;
                float x = xs[i % 4], y = ys[i / 4];
                var cell = Norm("yuva_" + id, panel, x + 10, y + 10, x + 150, y + 150, W, H);
                var im = cell.gameObject.AddComponent<Image>(); im.sprite = UISkin.Panel; im.type = Image.Type.Sliced;
                im.color = id == d.equipped ? new Color(1.2f, 1.1f, 0.7f) : new Color(1, 1, 1, 0.9f);
                UISkin.Img(UISkin.Stretch("kenar", cell, 2), UISkin.Ring, new Color(s2.RarityColor.r, s2.RarityColor.g, s2.RarityColor.b, 0.6f));
                UISkin.Label(cell, s2.name, 18, s2.RarityColor, TextAnchor.MiddleCenter, true);
                var b = cell.gameObject.AddComponent<Button>();
                b.onClick.AddListener(() => { hero.Equip(id); Destroy(dim.gameObject); GameManager.Paused = false; Time.timeScale = 1f; ShowInventory(); });
                cell.gameObject.AddComponent<ButtonPop>();
            }
            UISkin.Button(dim, "Kapat", new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(260, 70), () => { Destroy(dim.gameObject); GameManager.Paused = false; Time.timeScale = 1f; }, 26);
        }

        // ================================================================== Menüler
        void ClearMenus()
        {
            foreach (Transform c in menuLayer) Destroy(c.gameObject);
            pausePanel = null;
        }

        public void ShowTitle()
        {
            hud.gameObject.SetActive(false);
            hero = null;
            ClearMenus();
            var t = UISkin.Stretch("Baslik", menuLayer);
            var logo = UISkin.Rect("logo", t, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(1600, 200));
            var lt = UISkin.Label(logo, "PURRCIVAL", 150, UISkin.Gold, TextAnchor.MiddleCenter, true);
            var o = lt.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0.2f, 0.1f, 0, 0.9f); o.effectDistance = new Vector2(4, -4);
            UISkin.Label(UISkin.Rect("alt", t, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -260), new Vector2(1400, 70)), "The Moonstone Oath", 54, UISkin.Parchment, TextAnchor.MiddleCenter, true);
            var d = SaveSystem.Data;
            float y = 330;
            if (d.hasSave)
            {
                UISkin.Button(t, "Devam Et", new Vector2(0.15f, 0), new Vector2(0, y), new Vector2(440, 96), () => GameManager.I.Continue(), 38); y -= 112;
            }
            UISkin.Button(t, "Yeni Oyun", new Vector2(0.15f, 0), new Vector2(0, y), new Vector2(440, 96), () => GameManager.I.NewGame(), 38); y -= 112;
            UISkin.Button(t, "Bölüm Seç", new Vector2(0.15f, 0), new Vector2(0, y), new Vector2(440, 96), ShowChapterSelect, 38); y -= 112;
            UISkin.Button(t, "Ayarlar", new Vector2(0.15f, 0), new Vector2(0, y), new Vector2(440, 96), ShowSettings, 38);
            var ver = UISkin.Label(UISkin.Rect("surum", t, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-20, 10), new Vector2(600, 40)), "Geliştirme sürümü 0.1", 20, new Color(1, 1, 1, 0.4f), TextAnchor.LowerRight);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Test hilesi: sürüm yazısına 5 kez dokun → tüm bölümler açılır.
            // Sadece editörde ve "Development Build" işaretli derlemelerde var; mağaza sürümüne girmez.
            int taps = 0;
            ver.raycastTarget = true;
            var vb = ver.gameObject.AddComponent<Button>();
            vb.onClick.AddListener(() =>
            {
                if (++taps < 5) return;
                taps = 0;
                d.unlockedChapter = GameManager.ChapterNames.Length - 1;
                SaveSystem.Save();
                ver.text = "Tüm bölümler açıldı (test)";
            });
#endif
        }

        void ShowChapterSelect()
        {
            var panel = Modal("Bölüm Seç", 1000, 760);
            GameManager.Paused = false; Time.timeScale = 1f;
            var d = SaveSystem.Data;
            for (int i = 0; i < GameManager.ChapterNames.Length; i++)
            {
                int idx = i;
                var b = UISkin.Button(panel, GameManager.ChapterNames[i], new Vector2(0.5f, 1), new Vector2(0, -140 - i * 104), new Vector2(860, 88), () => { CloseModal(panel); GameManager.I.StartChapter(idx); }, 30);
                b.interactable = i <= d.unlockedChapter || Application.isEditor;   // editörde test için hepsi açık
            }
            UISkin.Button(panel, "Geri", new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(260, 74), () => CloseModal(panel));
        }

        void ShowSettings()
        {
            var panel = Modal("Ayarlar", 820, 620);
            var d = SaveSystem.Data;
            Text sTxt = null, mTxt = null, qTxt = null;
            string[] q = { "Düşük", "Orta", "Yüksek" };
            sTxt = UISkin.Button(panel, "", new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(620, 88), () => { d.sound = !d.sound; SaveSystem.Save(); sTxt.text = "Ses: " + (d.sound ? "Açık" : "Kapalı"); }).GetComponentInChildren<Text>();
            mTxt = UISkin.Button(panel, "", new Vector2(0.5f, 1), new Vector2(0, -260), new Vector2(620, 88), () => { d.music = !d.music; SaveSystem.Save(); AudioFX.RefreshMute(); mTxt.text = "Müzik: " + (d.music ? "Açık" : "Kapalı"); }).GetComponentInChildren<Text>();
            qTxt = UISkin.Button(panel, "", new Vector2(0.5f, 1), new Vector2(0, -370), new Vector2(620, 88), () => { d.quality = (d.quality + 1) % 3; SaveSystem.Save(); PostFX.I?.ApplyQuality(); qTxt.text = "Grafik: " + q[d.quality]; }).GetComponentInChildren<Text>();
            sTxt.text = "Ses: " + (d.sound ? "Açık" : "Kapalı");
            mTxt.text = "Müzik: " + (d.music ? "Açık" : "Kapalı");
            qTxt.text = "Grafik: " + q[d.quality];
            UISkin.Button(panel, "Kapat", new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(260, 74), () => CloseModal(panel));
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
            UISkin.Label(UISkin.Rect("b", p, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(560, 80)), "Duraklatıldı", 48, UISkin.Gold, TextAnchor.MiddleCenter, true);
            UISkin.Button(p, "Devam", new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(460, 88), () => GameManager.I.Pause(false));
            UISkin.Button(p, "Bölümü Yeniden Başlat", new Vector2(0.5f, 1), new Vector2(0, -280), new Vector2(460, 88), () => { GameManager.I.Pause(false); GameManager.I.RetryChapter(); }, 28);
            UISkin.Button(p, "Ayarlar", new Vector2(0.5f, 1), new Vector2(0, -390), new Vector2(460, 88), ShowSettings);
            UISkin.Button(p, "Ana Menü", new Vector2(0.5f, 1), new Vector2(0, -500), new Vector2(460, 88), () => { GameManager.I.Pause(false); GameManager.I.ShowTitle(); });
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
            float a0 = fade.color.a, t = 0;
            fade.raycastTarget = alpha > 0.5f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                fade.color = new Color(c.r, c.g, c.b, Mathf.Lerp(a0, alpha, t / dur));
                yield return null;
            }
            fade.color = new Color(c.r, c.g, c.b, alpha);
        }

        /// <summary>Ortada büyük, yavaşça beliren yazı (ör. "300 yıl önce...").</summary>
        public IEnumerator BigText(string text, float hold = 2f)
        {
            var rt = UISkin.Rect("buyukYazi", overlayLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1700, 200));
            var t = UISkin.Label(rt, text, 72, UISkin.Parchment, TextAnchor.MiddleCenter, true);
            float time = 0, total = hold + 1.6f;
            while (time < total)
            {
                time += Time.unscaledDeltaTime;
                float a = time < 0.8f ? time / 0.8f : time > total - 0.8f ? (total - time) / 0.8f : 1;
                t.color = new Color(t.color.r, t.color.g, t.color.b, a);
                yield return null;
            }
            Destroy(rt.gameObject);
        }

        public void ShowResults(string title, float seconds, int chests, bool last, Action onContinue)
        {
            var panel = Modal(last ? "Zafer!" : "Bölüm Tamamlandı", 900, 520);
            GameManager.Paused = false; Time.timeScale = 1f;
            var d = SaveSystem.Data;
            UISkin.Label(UISkin.Rect("m", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(820, 260)),
                $"{title}\n\nSüre: {Mathf.FloorToInt(seconds / 60)} dk {Mathf.FloorToInt(seconds % 60)} sn\nAçılan sandık: {chests}\nSeviye: {d.level}   ·   Altın: {d.gold}", 30, UISkin.Parchment);
            UISkin.Button(panel, last ? "Son" : "Devam", new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(320, 84), () => { CloseModal(panel); onContinue?.Invoke(); });
        }

        public void ShowGameOver()
        {
            var panel = Modal("Yenildin...", 820, 440);
            UISkin.Label(UISkin.Rect("m", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(740, 160)),
                "Bir şövalye düşebilir, ama yemini düşmez.\nTekrar dene!", 30, UISkin.Parchment);
            UISkin.Button(panel, "Tekrar Dene", new Vector2(0.5f, 0), new Vector2(-170, 70), new Vector2(300, 84), () => { CloseModal(panel); GameManager.I.RetryChapter(); });
            UISkin.Button(panel, "Ana Menü", new Vector2(0.5f, 0), new Vector2(170, 70), new Vector2(300, 84), () => { CloseModal(panel); GameManager.I.ShowTitle(); });
        }

        public IEnumerator Credits()
        {
            yield return FadeTo(1f, 1.2f);
            hud.gameObject.SetActive(false);
            yield return BigText("Purrcival: The Moonstone Oath", 2.5f);
            yield return BigText("Ay Taşı yeniden parlıyor.\nPawhaven güvende... şimdilik.", 3f);
            yield return BigText("Animasyonlar: Universal Animation Library — Quaternius (CC0)", 2f);
            yield return BigText("Devam edecek...", 2f);
            yield return FadeTo(0f, 1f);
        }
    }

    /// <summary>Yetenek düğmesi: ikon, bekleme süresi (dairesel), kilit, tuş harfi.</summary>
    public class AbilityButton
    {
        readonly int index;
        readonly Hero hero;
        readonly Image cdFill, lockImg, icon;
        readonly Text cdText;
        readonly GameObject go;

        public AbilityButton(RectTransform parent, int index, string id, Color c, Vector2 pos, float size, string key, Hero hero)
        {
            this.index = index; this.hero = hero;
            var rt = UISkin.Rect("yetenek_" + id, parent, new Vector2(1, 0), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            go = rt.gameObject;
            icon = rt.gameObject.AddComponent<Image>();
            icon.sprite = UISkin.AbilityIcon(id, c);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { if (index < 0) hero.AttackNearest(); else hero.Cast(index); });
            rt.gameObject.AddComponent<ButtonPop>();
            cdFill = UISkin.Img(rt, UISkin.Round, new Color(0, 0, 0, 0.65f), "cd");
            cdFill.type = Image.Type.Filled; cdFill.fillMethod = Image.FillMethod.Radial360; cdFill.fillOrigin = 2; cdFill.fillClockwise = false;
            cdText = UISkin.Label(rt, "", (int)(size * 0.3f), Color.white, TextAnchor.MiddleCenter, true);
            lockImg = UISkin.Img(rt, UISkin.Round, new Color(0.05f, 0.05f, 0.08f, 0.82f), "kilit");
            UISkin.Label(lockImg.transform, "Kilitli", (int)(size * 0.16f), new Color(1, 1, 1, 0.7f), TextAnchor.MiddleCenter, true);
            var keyBadge = UISkin.Rect("tus", rt, new Vector2(1, 0), new Vector2(1, 0), new Vector2(6, -6), new Vector2(index < 0 ? 0 : 54, 40));
            if (index >= 0)
            {
                UISkin.Img(keyBadge, UISkin.Panel, Color.white);
                UISkin.Label(keyBadge, key, 20, UISkin.Gold, TextAnchor.MiddleCenter, true);
            }
        }

        public void Refresh()
        {
            if (index < 0) { cdFill.fillAmount = 0; cdText.text = ""; lockImg.gameObject.SetActive(false); return; }
            var a = hero.abilities[index];
            bool unlocked = a.Unlocked;
            if (a.id == "combo") go.SetActive(unlocked);
            lockImg.gameObject.SetActive(!unlocked);
            cdFill.fillAmount = a.cd > 0 ? a.cd / a.cooldown : 0;
            cdText.text = a.cd > 0 ? Mathf.CeilToInt(a.cd).ToString() : "";
            icon.color = unlocked && hero.mana < a.manaCost ? new Color(0.45f, 0.55f, 1f) : Color.white;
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
