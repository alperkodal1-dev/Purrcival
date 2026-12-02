using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace KediSovalye
{
    /// <summary>
    /// Boss ölünce cesedinin yerinde beliren hazine sandığı: altın süslü, nadirlik renginde ışık sütunu.
    /// Açılınca kapak kalkar, eşyanın simgesi sandıktan yükselir ve ganimet penceresi açılır (simge + özellikler, Kuşan / Al).
    /// </summary>
    public class BossChest : MonoBehaviour
    {
        public static BossChest Last;
        public string itemId;
        public bool opened, taken;
        Transform lid;
        ParticleSystem glint;

        public static BossChest Spawn(Vector3 pos, Vector3 faceTo, string itemId)
        {
            var go = new GameObject("BossSandigi");
            // Bölüme bağlı: sahne kökünde kalınca bölüm bitince silinmiyordu; arenalar hep aynı noktada kurulduğu için
            // Gnasher'ın açılmış sandığı Bölüm II'de Muhafız arenasının ortasında duruyordu
            var ch = GameManager.I != null ? GameManager.I.current : null;
            if (ch != null) go.transform.SetParent(ch.transform, false);
            if (World.ArenaCenter.HasValue) { pos = World.ClampArena(pos, 2.5f); pos.y = World.ArenaCenter.Value.y; }   // sandık hep erişilebilir yerde
            go.transform.position = World.Resolve(pos, 2f);   // engelden uzak: araba/sütun yanına sıkışıp açılamıyordu
            go.transform.rotation = Quaternion.LookRotation((faceTo - go.transform.position).Flat().normalized + Vector3.forward * 0.0001f);
            var c = go.AddComponent<BossChest>(); c.itemId = itemId; Last = c;
            var rc = Loot.ColorOf(itemId);
            var wood = Mat.Lit(Color.white, 0f, 0.3f, default, Tex.Wood(), new Vector2(1, 1));
            var dark = Mat.Lit(KS.Hex("3a2412"), 0f, 0.25f);
            var gold = Mat.Lit(Pal.Gold, 0.95f, 0.75f, KS.Hex("3a2400"));
            var t = go.transform;
            float s = 1.45f;
            KS.Part(t, KS.Cube, dark, new Vector3(0, 0.06f, 0) * s, new Vector3(1.25f, 0.12f, 0.85f) * s);
            KS.Part(t, KS.Cube, wood, new Vector3(0, 0.38f, 0) * s, new Vector3(1.1f, 0.6f, 0.7f) * s);
            KS.Part(t, KS.Cube, gold, new Vector3(0, 0.38f, 0) * s, new Vector3(1.14f, 0.09f, 0.74f) * s);
            foreach (var sx in new[] { -0.5f, 0f, 0.5f })
                KS.Part(t, KS.Cube, gold, new Vector3(sx, 0.38f, 0) * s, new Vector3(0.07f, 0.64f, 0.74f) * s);
            c.lid = KS.Node("kapak", t, new Vector3(0, 0.68f, -0.35f) * s);
            KS.Part(c.lid, KS.Cylinder, wood, new Vector3(0, 0, 0.35f) * s, new Vector3(0.7f, 0.55f, 0.7f) * s, new Vector3(0, 0, 90));
            foreach (var sx in new[] { -0.5f, 0f, 0.5f })
                KS.Part(c.lid, KS.Cylinder, gold, new Vector3(sx, 0, 0.35f) * s, new Vector3(0.74f, 0.04f, 0.74f) * s, new Vector3(0, 0, 90));
            KS.Part(t, KS.Cube, gold, new Vector3(0, 0.62f, 0.37f) * s, new Vector3(0.18f, 0.22f, 0.05f) * s);   // kilit
            // Nadirlik ışıltısı: ışık sütunu, nabız atan ışık, yükselen kıvılcımlar
            Fx.Pillar(go.transform.position, rc, 10f, 1.2f, 2f);
            Fx.Shockwave(go.transform.position, rc, 5f, 0.6f);
            AudioFX.Play("chest", 0.8f, 0);
            c.glint = Fx.Loop(t, new Vector3(0, 1.1f, 0), rc, 10, 0.6f, 0.2f, 1.4f, -0.4f, 0.7f, true);
            var l = new GameObject("isik").AddComponent<Light>(); l.transform.SetParent(t, false); l.transform.localPosition = Vector3.up * 1.6f;
            l.type = LightType.Point; l.color = rc; l.range = 6f; l.intensity = 2.2f; l.shadows = LightShadows.None;
            go.AddComponent<AuraPulse>().Init(l, 2.2f);
            World.Add(go.transform.position, 0.9f, go);
            Interactable.Add(go, "Open Chest", 3.2f, c.Open);   // büyük sandık: yanında engel varsa 2.6 m menzile girilemiyordu
            UI.I?.Toast(Loc.T("A treasure chest appeared! Open it."));
            return c;
        }

        public void ForceOpen() => Open();

        void Open()
        {
            if (opened) return;
            opened = true;
            GetComponent<Interactable>().available = false;
            if (glint) glint.Stop();
            StartCoroutine(OpenAnim());
        }

        IEnumerator OpenAnim()
        {
            AudioFX.Play("chest", 1f, 0);
            for (float t = 0; t < 0.55f; t += Time.deltaTime)
            {
                lid.localRotation = Quaternion.Euler(-110 * KS.EaseOutBack(Mathf.Clamp01(t / 0.55f)), 0, 0);
                yield return null;
            }
            var rc = Loot.ColorOf(itemId);
            Fx.Burst(transform.position + Vector3.up * 1f, rc, 60, 4.5f, 0.3f, 1.3f, 0.6f, true, 0.4f);
            Fx.Pillar(transform.position, rc, 7f, 1.1f, 1.2f);
            AudioFX.Play("levelup", 0.8f, 0);
            // Eşyanın simgesi sandıktan yükselip havada döner
            var icon = KS.Node("simge", transform, transform.position + Vector3.up * 1f);
            KS.Part(icon, KS.Quad, Mat.FxAdd(new Color(rc.r, rc.g, rc.b, 0.6f), Tex.SoftDot()), new Vector3(0, 0, 0.02f), Vector3.one * 1.9f, shadows: false);
            KS.Part(icon, KS.Quad, Mat.FxAlpha(Color.white, ItemIcons.Get(itemId)), Vector3.zero, Vector3.one * 1.0f, shadows: false);
            for (float t = 0; t < 0.9f; t += Time.deltaTime)
            {
                icon.position = transform.position + Vector3.up * Mathf.Lerp(1f, 2.4f, KS.EaseOutBack(t / 0.9f));
                if (CameraRig.I) icon.rotation = CameraRig.I.transform.rotation;
                yield return null;
            }
            Loot.Give(itemId);
            // Efsanevi kılıç (Gnasher → Emberheart): kedi hançer kullanır, kılıç doğrudan Aldric'in olur
            var sw = Gear.Get(itemId) == null ? Items.Get(itemId) : null;
            bool forAldric = sw != null && sw.rarity == Rarity.Efsanevi;
            if (forAldric)
            {
                SaveSystem.Data.aldricSword = itemId; SaveSystem.Save();
                foreach (var a in FindObjectsByType<ArslanAI>(FindObjectsSortMode.None))
                    if (a.unit != null && a.unit.rig != null && a.unit.rig.weapon != null) Models.BuildSword(a.unit.rig.weapon, Models.AldricWeapon, Models.AldricSwordScale);
            }
            // WoW: pencere yok; efsanevi eşya üstte simge olarak parlar ve Çanta'ya uçar
            UI.I.ItemToast(itemId);
            yield return new WaitForSeconds(0.4f);
            if (icon) Destroy(icon.gameObject);
            var gearA = Gear.Get(itemId);
            if (gearA != null && Gear.OnlyAldricWearsGear) { Gear.EquipAldric(itemId); UI.I?.Toast(string.Format(Loc.T("Aldric now wears {0}."), Loc.T(gearA.name))); }
            else if (forAldric) UI.I?.Toast(string.Format(Loc.T("Aldric now wields {0}."), Loc.T(sw.name)));   // çantaya değil Aldric'e gider: "Çanta'yı aç" ipucu yok
            else if (!SaveSystem.Data.lootTutorialDone && !Gear.OnlyAldricWearsGear) UI.I.LootTutorialHint();
            taken = true;
            while (!taken) { if (icon && CameraRig.I) icon.rotation = CameraRig.I.transform.rotation; yield return null; }
        }
    }
}
