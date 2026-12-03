using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Asset Store paketlerine (repo dışında) bağlantılar. Editörde PackLinker otomatik doldurur:
    /// Resources/PackLinks.asset. Paket yoksa liste boş kalır ve oyun kendi ses/efektleriyle çalışır.
    /// </summary>
    public class PackLinks : ScriptableObject
    {
        [System.Serializable] public class ClipLink { public string key; public AudioClip clip; }
        [System.Serializable] public class FxLink { public string key; public GameObject prefab; }
        [System.Serializable] public class IconLink { public string key; public Texture2D tex; }
        public List<IconLink> icons = new List<IconLink>();
        public List<FxLink> props = new List<FxLink>();
        public Texture2D uiPanel, uiButton, uiSlot;   // Arayüz paketi: pencere ve düğme görselleri (9 dilim)
        public Texture2D uiNamePlate, uiDivider;     // Diyalog: taş isim plakası, sarmaşıklı taş ayraç (GUI Fantasy Kit)
        public Texture2D uiBarFrame, uiBarFill, uiVineFrame;   // Arena: yükleme çubuğu çerçevesi/dolgusu, "maç hazır" penceresi çerçevesi (GUI Fantasy Kit)
        public Texture2D uiHpFill, uiEnergyFill, uiManaFill, uiBarFrame2, uiSlotFrame, uiSlotBg;   // Arena birim çerçeveleri ve yetenek yuvaları
        public Texture2D iconHpPotion, iconMpPotion; // Can / mana iksiri simgeleri (RPG inventory icons)
        [System.Serializable] public class SkyLink { public string key; public Material mat; }
        public List<SkyLink> skies = new List<SkyLink>();
        public static Material Sky(string key) { if (!UseSkies) return null; var p = I; if (p == null) return null; foreach (var l in p.skies) if (l.key == key && l.mat) return l.mat; return null; }   // Aynı anahtarla birden çok model (ağaç çeşitleri)

        /// <summary>Paket doğa modelleri: anahtar ör. "tree", "tree_snowy", "bush_fall".</summary>
        public static List<GameObject> Props(string key)
        {
            var res = new List<GameObject>(); var p = I; if (p == null || !UseProps) return res;
            foreach (var l in p.props) if (l.key == key && l.prefab) res.Add(l.prefab);
            return res;
        }
        public List<ClipLink> sounds = new List<ClipLink>();
        public List<ClipLink> music = new List<ClipLink>();
        public List<FxLink> effects = new List<FxLink>();

        static PackLinks inst;
        public static PackLinks I { get { if (inst == null) inst = Resources.Load<PackLinks>("PackLinks"); return inst; } }

        // Kullanıcı kararı: paket ses efektleri, büyü efektleri ve gökyüzü kapalı (oyunun kendi ses/efekt/gökyüzü kullanılır)
        public static bool UseSounds = true, UseEffects = false, UseSkies = false, UseProps = false;
        // Sadece gerçekçi savaş/arayüz sesleri pakettenden; diğerleri oyunun kendi sesleri
        static readonly HashSet<string> AllowedSounds = new HashSet<string> { "swing", "spin", "hit", "crit", "die", "slam", "heal", "coin", "click", "equip", "wrong", "correct", "dodge", "block", "claw", "bite", "enemy_swing", "levelup" };

        public static AudioClip Sound(string key) { if (!UseSounds || !AllowedSounds.Contains(key)) return null; var p = I; if (p == null) return null; foreach (var l in p.sounds) if (l.key == key && l.clip) return l.clip; return null; }
        public static AudioClip Music(string key) { var p = I; if (p == null) return null; foreach (var l in p.music) if (l.key == key && l.clip) return l.clip; return null; }
        /// <summary>Eşya simgesi (eşya kimliğiyle). Yoksa null.</summary>
        public static Texture2D Icon(string itemId) { var p = I; if (p == null) return null; foreach (var l in p.icons) if (l.key == itemId && l.tex) return l.tex; return null; }
        // Genel efektler kapalıyken bile kullanılan, renkleri oyunda boyanan seçili efektler (yerde yanan alev, zehir bulutu)
        static readonly HashSet<string> AllowedEffects = new HashSet<string> {
            "ground_fire", "poison_cloud",
            // Galeride (-fxgallery) tek tek denenip seçilenler (Hovl materyalleri onarıldıktan sonra): temiz, stile uygun
            "heal_aura", "heal_circle", "levelup", "levelup_stars", "summon", "summon_circle", "holy_hit", "holy_light",
            "crit_hit", "hit_small", "spin", "fire_trail", "spin_trail", "fire_nova", "loot", "loot_glow", "death_elite",
            "ground_hit", "poof", "smoke_bomb", "shield", "teleport", "boss_enter",
            // Unity Particle Pack (gerçekçi): sadece ortam — meşale/kamp ateşi/büyük alev, ateş böcekleri, toz, sis, buhar
            "torch_flame", "campfire", "big_fire", "fireflies", "dust_motes", "ground_fog", "steam" };   // dışarıda: dash/death/slam (ekranı kaplayan dev duman)
        // Arena büyüleri (kullanıcı 5.12: "WC3 tarzı buz/ateş/yıldırım/zehir/kılıç darbesi/ışınlanma"): Hovl + JMO paket
        // efektleri; "a_" (arena için eklenen Hovl), "g_" (galeride seçilen) anahtarları ve hücum kesiği her zaman açık
        static bool ArenaKey(string key) => key.StartsWith("a_") || key.StartsWith("g_") || key == "charge_slash";
        public static GameObject Effect(string key) { if (!UseEffects && !AllowedEffects.Contains(key) && !ArenaKey(key)) return null; var p = I; if (p == null) return null; foreach (var l in p.effects) if (l.key == key && l.prefab) return l.prefab; return null; }
    }

    /// <summary>Paket efekti oynat (yoksa false döner, çağıran kendi efektini kullanır).</summary>
    public static class PackFx
    {
        public static bool Spawn(string key, Vector3 pos, float scale = 1f, float life = 3f, Transform follow = null)
        {
            var pf = PackLinks.Effect(key);
            if (pf == null) return false;
            var go = Object.Instantiate(pf, pos, Quaternion.identity);
            go.transform.localScale *= scale;
            if (follow != null) go.transform.SetParent(follow, true);
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>()) { var m = ps.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy; }
            Object.Destroy(go, life);
            return true;
        }

        /// <summary>Yönlü paket efekti (kılıç kesiği vb. karakterin baktığı yöne). Yoksa null.</summary>
        public static GameObject SpawnRot(string key, Vector3 pos, Quaternion rot, float scale = 1f, float life = 2f)
        {
            var pf = PackLinks.Effect(key);
            if (pf == null) return null;
            var go = Object.Instantiate(pf, pos, rot * pf.transform.rotation);
            go.transform.localScale *= scale;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>()) { var m = ps.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy; }
            Object.Destroy(go, life);
            return go;
        }

        /// <summary>
        /// Kalıcı ortam efekti (meşale alevi, kamp ateşi, ateş böcekleri, sis): sönmez, ebeveyne bağlı, paketin kendi ışıkları kapalı
        /// (sahne kendi titrek ışığını koyar). Yoksa null → çağıran eski prosedürel efekti kullanır.
        /// </summary>
        public static GameObject Ambient(string key, Transform parent, Vector3 localPos, float scale = 1f)
        {
            var pf = PackLinks.Effect(key);
            if (pf == null || parent == null) return null;
            var go = Object.Instantiate(pf, parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = pf.transform.localScale * scale;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                var m = ps.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy; m.loop = true; m.playOnAwake = true;
                ps.Play();
            }
            foreach (var l in go.GetComponentsInChildren<Light>()) l.enabled = false;
            foreach (var a in go.GetComponentsInChildren<AudioSource>()) a.enabled = false;
            return go;
        }

        /// <summary>
        /// Paket efektini verilen renge boyayarak oynat (ör. turuncu alevi mor alev yap). Parçacıkların kendi renk geçişi
        /// beyaza çevrilir, saydamlık korunur; ışıklar da aynı renge boyanır. Süre bitmeden yumuşakça söner. Yoksa null.
        /// </summary>
        public static GameObject SpawnTinted(string key, Vector3 pos, float scale, float life, Color tint, Transform parent = null, float smokeDark = 0.7f, float smokeAlpha = 0.6f)
        {
            var pf = PackLinks.Effect(key);
            if (pf == null) return null;
            var go = Object.Instantiate(pf, pos, Quaternion.identity);
            if (parent != null) go.transform.SetParent(parent, true);
            go.transform.localScale *= scale;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                var m = ps.main; m.scalingMode = ParticleSystemScalingMode.Hierarchy;
                var sc = m.startColor; float a = sc.mode == ParticleSystemGradientMode.Color ? sc.color.a : 1f;
                bool smoke = ps.name.ToLowerInvariant().Contains("smoke");
                var c = smoke ? Color.Lerp(Color.Lerp(tint, new Color(0.3f, 0.28f, 0.27f), 0.85f), Color.black, smokeDark) : tint * 0.8f;   // duman: is rengi (alev rengine boyanınca kızıl "kan bulutu" gibi duruyordu)   // duman koyu; alev biraz koyu (üst üste binip parlamayla beyaza kaçmasın)
                c.a = smoke ? a * smokeAlpha : a;
                m.startColor = c;
                var col = ps.colorOverLifetime;
                if (col.enabled)
                {
                    var g = col.color.mode == ParticleSystemGradientMode.Gradient ? col.color.gradient : null;
                    var ng = new Gradient();
                    ng.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.Lerp(Color.white, tint, 0.4f), 1f) },
                        g != null ? g.alphaKeys : new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
                    col.color = ng;
                }
            }
            foreach (var l in go.GetComponentsInChildren<Light>()) { l.color = tint; l.shadows = LightShadows.None; l.enabled = false; }   // paket ışığı çok güçlü; alan kendi ışığını koyar
            go.AddComponent<FxFadeOut>().Init(life);
            return go;
        }
    }

    /// <summary>Paket efektini süre sonunda söndürür (yayımı durdurur, kalan parçacıklar bitince yok eder).</summary>
    public class FxFadeOut : MonoBehaviour
    {
        float life;
        public void Init(float l) { life = l; }
        void Update()
        {
            life -= Time.deltaTime;
            if (life > 0) return;
            foreach (var ps in GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(gameObject, 1.5f);
            enabled = false;
        }
    }
}
