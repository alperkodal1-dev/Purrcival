using System;
using Random = UnityEngine.Random;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>Yaklaşınca "Etkileşim" düğmesi çıkan nesneler (sandık, tablet, meşale, sunak...).</summary>
    public class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();
        public string label = "Interact";
        public float range = 2f;
        public bool available = true;
        public Action onUse;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Use()
        {
            if (!available) return;
            AudioFX.Play("click", 0.5f);
            onUse?.Invoke();
        }

        public static Interactable Add(GameObject go, string label, float range, Action onUse)
        {
            var it = go.AddComponent<Interactable>();
            it.label = label; it.range = range; it.onUse = onUse;
            return it;
        }
    }

    /// <summary>Hazine sandığı. Gizli sandıklar yolun dışında, hafifçe parıldar.</summary>
    public class Chest : MonoBehaviour
    {
        public string chestId;
        public string swordId;
        public int gold;
        public int potions;
        Transform lid;
        bool opened;
        ParticleSystem glint;

        public static Chest Spawn(Transform parent, string id, Vector3 pos, float yaw, string swordId, int gold, int potions, bool hidden)
        {
            var go = new GameObject("Sandik_" + id);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var c = go.AddComponent<Chest>();
            // Oyunda kral efsanevileri ve iki yüzük dışında eşya yok: sandıklardan sadece altın ve iksir çıkar
            c.chestId = id; c.swordId = null; c.gold = gold + (swordId != null ? 40 : 0); c.potions = Mathf.Max(potions, swordId != null ? 1 : 0);
            All.Add(c);

            var wood = Mat.Lit(Color.white, 0f, 0.3f, default, Tex.Wood(), new Vector2(1, 1));
            var gold1 = Mat.Lit(Pal.Gold, 0.95f, 0.7f, KS.Hex("2a1800"));
            var t = go.transform;
            KS.Part(t, KS.Cube, wood, new Vector3(0, 0.3f, 0), new Vector3(1.1f, 0.6f, 0.7f));
            KS.Part(t, KS.Cube, gold1, new Vector3(0, 0.3f, 0), new Vector3(1.14f, 0.08f, 0.74f));
            foreach (var sx in new[] { -0.42f, 0.42f })
                KS.Part(t, KS.Cube, gold1, new Vector3(sx, 0.3f, 0), new Vector3(0.08f, 0.64f, 0.74f));
            c.lid = KS.Node("kapak", t, new Vector3(0, 0.6f, -0.35f));
            KS.Part(c.lid, KS.Cylinder, wood, new Vector3(0, 0, 0.35f), new Vector3(0.7f, 0.55f, 0.7f), new Vector3(0, 0, 90));
            foreach (var sx in new[] { -0.42f, 0.42f })
                KS.Part(c.lid, KS.Cylinder, gold1, new Vector3(sx, 0, 0.35f), new Vector3(0.74f, 0.04f, 0.74f), new Vector3(0, 0, 90));
            KS.Part(t, KS.Cube, gold1, new Vector3(0, 0.55f, 0.37f), new Vector3(0.14f, 0.18f, 0.04f));
            World.Add(pos, 0.6f, go);

            bool already = SaveSystem.Data.openedChests.Contains(id);
            if (already)
            {
                c.opened = true;
                c.lid.localRotation = Quaternion.Euler(-105, 0, 0);
            }
            else
            {
                c.glint = Fx.Loop(t, new Vector3(0, 0.8f, 0), hidden ? new Color(1f, 0.85f, 0.4f, 0.6f) : Pal.UIGold, hidden ? 3 : 6, 0.4f, 0.22f, 1.2f, -0.2f, 0.5f, true);
                Interactable.Add(go, "Open Chest", 2.1f, c.Open);
            }
            // Boss ölene dek görünmez (savaş sırasında dikkat dağıtmasın); boss ölünce ışık sütunuyla belirir
            if (!already) { World.SetActive(go, false); go.SetActive(false); }
            return c;
        }

        public static readonly System.Collections.Generic.List<Chest> All = new System.Collections.Generic.List<Chest>();

        /// <summary>Bölüm bossu ölünce gizli sandıklar belirir.</summary>
        public static void RevealAll()
        {
            bool any = false;
            All.RemoveAll(x => x == null);
            foreach (var c in All)
            {
                if (c.gameObject.activeSelf) continue;
                c.gameObject.SetActive(true); World.SetActive(c.gameObject, true);
                Fx.Pillar(c.transform.position, Pal.UIGold, 10f, 0.7f, 2f);
                any = true;
            }
            if (any) UI.I?.Toast("Hidden treasures have appeared!");
        }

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
            AudioFX.Play("chest", 0.9f, 0);
            float t = 0;
            while (t < 0.5f)
            {
                t += Time.deltaTime;
                lid.localRotation = Quaternion.Euler(-105 * KS.EaseOutBack(Mathf.Clamp01(t / 0.5f)), 0, 0);
                yield return null;
            }
            var col = swordId != null ? Items.Get(swordId).RarityColor : Pal.UIGold;
            Fx.Burst(transform.position + Vector3.up * 0.8f, col, 45, 4f, 0.3f, 1.2f, 0.6f, true, 0.3f);
            Fx.Pillar(transform.position, col, 5f, 1f, 1f);
            var d = SaveSystem.Data;
            d.openedChests.Add(chestId);
            d.gold += gold;
            d.potions += potions;
            if (Random.value < 0.6f) d.manaPotions++;   // sandıklardan mana iksiri de çıkar
            bool newSword = swordId != null && !d.swords.Contains(swordId);
            if (newSword) d.swords.Add(swordId);
            SaveSystem.Save();
            GameManager.I.OnChestOpened(this);
            // WoW: pencere yok; yeni kılıç üstte simge olarak parlayıp Çanta'ya uçar, altın/iksir sandığın üstünde kısa yazı
            if (newSword) UI.I.ItemToast(swordId);
            if (gold > 0) FloatingText.Show(transform.position + Vector3.up * 2.2f, "+" + gold + " gold", Pal.UIGold, 1.1f);
            if (potions > 0) FloatingText.Show(transform.position + Vector3.up * 2.8f, "+" + potions, new Color(1f, 0.4f, 0.45f), 1f);
        }
    }

    /// <summary>Taş kapı: bulmaca çözülünce yere gömülür.</summary>
    public class Gate : MonoBehaviour
    {
        List<World.Obstacle> obs = new List<World.Obstacle>();
        Transform doors;
        public bool open;

        public static Gate Spawn(Transform parent, Vector3 pos, float width, Color runeColor)
        {
            var go = new GameObject("Kapi");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var g = go.AddComponent<Gate>();
            var stone = Mat.Lit(Color.white, 0, 0.2f, default, Tex.Stone(5, KS.Hex("6c6f73"), KS.Hex("9a9da1"), 6), new Vector2(1, 1));
            var t = go.transform;
            // Tapınak kemeri (Meshy: ay oymalı sütunlar + mavi taşlı kemer); yoksa koddan sütun + lento
            if (Props.Fit("TempleArch", t, pos, 0, 6.2f) == null)
            {
                foreach (var sx in new[] { -1f, 1f })
                {
                    KS.Part(t, KS.Cube, stone, new Vector3(sx * (width / 2 + 0.6f), 2f, 0), new Vector3(1.2f, 4f, 1.4f));
                    KS.Part(t, MeshGen.Cone(4, 0.9f, 0.8f), stone, new Vector3(sx * (width / 2 + 0.6f), 4f, 0), Vector3.one, new Vector3(0, 45, 0));
                }
                KS.Part(t, KS.Cube, stone, new Vector3(0, 4.1f, 0), new Vector3(width + 2.4f, 0.8f, 1.2f));
            }
            g.doors = KS.Node("kanatlar", t, Vector3.zero);
            KS.Part(g.doors, KS.Cube, Mat.Lit(Color.white, 0.2f, 0.3f, default, Tex.Wood()), new Vector3(0, 1.85f, 0), new Vector3(width, 3.7f, 0.4f));
            KS.Part(g.doors, KS.Cube, Mat.Lit(KS.Hex("3b3f45"), 0.85f, 0.5f), new Vector3(0, 1.2f, 0.22f), new Vector3(width, 0.15f, 0.05f));
            KS.Part(g.doors, KS.Cube, Mat.Lit(KS.Hex("3b3f45"), 0.85f, 0.5f), new Vector3(0, 2.6f, 0.22f), new Vector3(width, 0.15f, 0.05f));
            KS.Part(g.doors, KS.Sphere, Mat.Lit(runeColor, 0, 0.9f, runeColor * 2.5f), new Vector3(0, 1.9f, 0.24f), new Vector3(0.5f, 0.5f, 0.1f), shadows: false);
            g.obs.AddRange(World.AddLine(pos + Vector3.left * (width / 2 + 1.2f), pos + Vector3.right * (width / 2 + 1.2f), 0.6f, go));
            return g;
        }

        public void Open()
        {
            if (open) return;
            open = true;
            foreach (var o in obs) o.active = false;
            // Kenar sütunlar hâlâ engel olsun
            obs[0].active = true; obs[obs.Count - 1].active = true;
            StartCoroutine(Sink());
        }

        IEnumerator Sink()
        {
            AudioFX.Play("gate", 1f, 0);
            CameraRig.I.Shake(0.12f, 1.2f);
            float t = 0;
            while (t < 1.6f)
            {
                t += Time.deltaTime;
                doors.localPosition = new Vector3(Mathf.Sin(t * 60) * 0.02f, -4f * KS.EaseInOut(t / 1.6f), 0);
                if (Random.value < 0.3f) Fx.Burst(transform.position + Vector3.up * 0.2f + Vector3.right * Random.Range(-1.5f, 1.5f), new Color(0.6f, 0.55f, 0.5f, 0.6f), 3, 1f, 0.6f, 1f, -0.1f);
                yield return null;
            }
            doors.gameObject.SetActive(false);
        }
    }

    /// <summary>Basılınca yanan rün plakası (sıra bulmacası).</summary>
    public class RunePlate : MonoBehaviour
    {
        public int index;
        public string runeName;
        public Color color;
        public bool lit;
        Material glowMat;
        Light lightC;
        bool heroOn;
        public Action<RunePlate> onStep;

        public static RunePlate Spawn(Transform parent, Vector3 pos, int index, string name, Color c)
        {
            var go = new GameObject("Plaka_" + name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var p = go.AddComponent<RunePlate>();
            p.index = index; p.runeName = name; p.color = c;
            var stone = Mat.Lit(Color.white, 0, 0.2f, default, Tex.Stone(9, KS.Hex("5a5d61"), KS.Hex("85888c")));
            KS.Part(go.transform, KS.Cylinder, stone, new Vector3(0, 0.06f, 0), new Vector3(1.8f, 0.06f, 1.8f));
            p.glowMat = Mat.LitUnique(c * 0.4f, 0, 0.8f, c * 0.3f);
            KS.Part(go.transform, MeshGen.Torus(0.62f, 0.06f), p.glowMat, new Vector3(0, 0.13f, 0), Vector3.one, shadows: false);
            // Rün sembolü: şekil her rün için farklı
            switch (index)
            {
                case 0: // Ay - hilal
                    KS.Part(go.transform, MeshGen.Torus(0.3f, 0.06f, 16), p.glowMat, new Vector3(0, 0.14f, 0), new Vector3(1, 1, 1), shadows: false);
                    KS.Part(go.transform, KS.Cylinder, stone, new Vector3(0.12f, 0.13f, 0.05f), new Vector3(0.48f, 0.03f, 0.48f));
                    break;
                case 1: // Yıldız
                    for (int i = 0; i < 5; i++)
                        KS.Part(go.transform, MeshGen.Cone(3, 0.09f, 0.38f), p.glowMat, new Vector3(0, 0.15f, 0), Vector3.one, new Vector3(90, i * 72, 0), false);
                    break;
                case 2: // Rüzgâr - dalgalar
                    for (int i = 0; i < 3; i++)
                        KS.Part(go.transform, KS.Cube, p.glowMat, new Vector3(0, 0.15f, -0.2f + i * 0.2f), new Vector3(0.6f - i * 0.1f, 0.04f, 0.07f), new Vector3(0, i * 12 - 12, 0), false);
                    break;
                default: // Güneş
                    KS.Part(go.transform, KS.Cylinder, p.glowMat, new Vector3(0, 0.15f, 0), new Vector3(0.32f, 0.03f, 0.32f), shadows: false);
                    for (int i = 0; i < 8; i++)
                        KS.Part(go.transform, KS.Cube, p.glowMat, new Vector3(0, 0.15f, 0) + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * 0.33f, new Vector3(0.05f, 0.03f, 0.16f), new Vector3(0, i * 45, 0), false);
                    break;
            }
            var lgo = new GameObject("isik");
            lgo.transform.SetParent(go.transform, false);
            lgo.transform.localPosition = Vector3.up * 1f;
            p.lightC = lgo.AddComponent<Light>();
            p.lightC.type = LightType.Point; p.lightC.color = c; p.lightC.range = 4; p.lightC.intensity = 0; p.lightC.shadows = LightShadows.None;
            return p;
        }

        public void SetLit(bool on)
        {
            lit = on;
            Mat.SetEmission(glowMat, on ? color * 3f : color * 0.3f);
            lightC.intensity = on ? 2.5f : 0;
            if (on) Fx.Burst(transform.position + Vector3.up * 0.3f, color, 20, 2.5f, 0.25f, 0.8f, -0.5f, true, 0.5f);
        }

        void Update()
        {
            var h = Hero.I;
            if (h == null) return;
            bool on = KS.FlatDist(h.unit.Pos, transform.position) < 0.85f;
            if (on && !heroOn) onStep?.Invoke(this);
            heroOn = on;
        }
    }

    /// <summary>Kutsal meşale (ışık bulmacası).</summary>
    public class Brazier : MonoBehaviour
    {
        public bool lit;
        ParticleSystem fire;
        Light lightC;
        Material bowlGlow;

        public static Brazier Spawn(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Mesale");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var b = go.AddComponent<Brazier>();
            // Kullanıcının meşale modeli (Torch.glb, 2.12 gece); yoksa eski taş kaide + kâse
            float top = 1.5f;
            if (Props.Fit("Torch", go.transform, pos, 0, 2.1f) != null) top = 2.0f;
            else
            {
                var stone = Mat.Lit(Color.white, 0, 0.2f, default, Tex.Stone(3, KS.Hex("4f5256"), KS.Hex("7b7e82")));
                KS.Part(go.transform, KS.Cylinder, stone, new Vector3(0, 0.5f, 0), new Vector3(0.35f, 0.5f, 0.35f));
                KS.Part(go.transform, KS.Cylinder, stone, new Vector3(0, 0.05f, 0), new Vector3(0.7f, 0.05f, 0.7f));
                b.bowlGlow = Mat.LitUnique(KS.Hex("2a2a2a"), 0.8f, 0.5f);
                KS.Part(go.transform, MeshGen.Cone(10, 0.5f, 0.45f), b.bowlGlow, new Vector3(0, 1.45f, 0), Vector3.one, new Vector3(180, 0, 0));
            }
            b.fire = Fx.Loop(go.transform, new Vector3(0, top, 0), new Color(1f, 0.55f, 0.15f), 30, 1.2f, 0.45f, 0.7f, -0.5f, 0.2f);
            var em = b.fire.emission; em.enabled = false;
            var l = new GameObject("isik");
            l.transform.SetParent(go.transform, false);
            l.transform.localPosition = Vector3.up * 2.2f;
            b.lightC = l.AddComponent<Light>();
            b.lightC.type = LightType.Point; b.lightC.color = new Color(1f, 0.6f, 0.25f); b.lightC.range = 6; b.lightC.intensity = 0; b.lightC.shadows = LightShadows.None;
            World.Add(pos, 0.45f, go);
            return b;
        }

        public void SetLit(bool on, bool fx = true)
        {
            lit = on;
            var em = fire.emission; em.enabled = on;
            if (!on) fire.Clear();
            lightC.intensity = on ? 2.2f : 0;
            if (bowlGlow != null) Mat.SetEmission(bowlGlow, on ? new Color(1f, 0.4f, 0.1f) * 1.5f : Color.black);
            if (fx) Fx.Burst(transform.position + Vector3.up * 1.5f, on ? new Color(1f, 0.6f, 0.2f) : new Color(0.4f, 0.4f, 0.4f), 15, 2f, 0.3f, 0.6f, -0.4f);
        }

        void Update()
        {
            if (lit) lightC.intensity = 2.0f + Mathf.Sin(Time.time * 13f + transform.position.x) * 0.3f + Mathf.Sin(Time.time * 7.3f) * 0.2f;
        }
    }
}
