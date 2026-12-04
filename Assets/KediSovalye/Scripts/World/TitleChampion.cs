using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using KediSovalye.PvP;

namespace KediSovalye
{
    /// <summary>
    /// Giriş ekranı vitrini (kullanıcı 3.12): oyuncu bir şampiyon seçince sahnede yalnız o kalır ve kendine özel bir
    /// gösteriş klibi oynar (Mixamo "Title*" klibi varsa o, yoksa karakterin en karakteristik klibi), sonra bekleme duruşuna döner.
    /// Silahı kuşanılı arena silahıdır (efsanevi ise parıltısıyla).
    /// </summary>
    public class TitleChampion : MonoBehaviour
    {
        public Champion champ;
        public bool done;
        public float height;
        Rig rig;
        PlayableGraph graph;

        /// <summary>Gösteriş klibi: önce özel (Mixamo'dan "TitleShow"), yoksa yedek. Anahtarlar klip adında aranır.</summary>
        static (string fbx, string[] keys) Signature(Champion c) => c switch
        {
            Champion.Rogue => ("CatRogue", new[] { "titleshow", "victory", "spin" }),
            Champion.Warrior => ("Aldric", new[] { "titleshow", "titleraise", "fidgetpose" }),
            // Kullanıcı (Arena176): "farenin giriş animasyonunda silahını tutamıyor" — TitleShow (kükreme) kolları açıyor, arbalet kalçada kalıyordu
            // → arbaleti iki elle tutan nişan alıp ateş etme klibi
            Champion.Hunter => ("Hunter_Gnasher", new[] { "attack2", "attack", "titleshow" }),
            _ => ("Warlock_RatKing", new[] { "titleshow", "area", "channel" }),
        };
        /// <summary>Aldric (kullanıcı 3.12: "kahkaha atıyor, değiştir, kılıcını sırtından çeksin"): Mixamo "Draw A Great Sword 1"
        /// yalnız 0,5 sn — ağır, görkemli dursun diye yavaş oynar, sonunda kılıç önde tutulu kalır.</summary>
        static float Speed(Champion c, string key) => c == Champion.Warrior && key == "titleshow" ? 0.45f : 1f;

        public static TitleChampion Spawn(Transform parent, Vector3 pos, float yaw, Champion c)
        {
            var go = new GameObject("TitleChampion_" + c);
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var t = go.AddComponent<TitleChampion>();
            t.champ = c;
            t.height = ArenaModelPreview.Height(c);
            t.rig = ArenaModelPreview.BuildChampion(go.transform, c, ArenaShop.Equipped(ChampInfo.Key(c)));
            // Gece sahnesinde şampiyon karanlıkta kalıyordu (Arena58): önden sıcak ana ışık, arkadan sınıf renginde kenar ışığı
            float h = t.height;
            void L(Vector3 local, Color col, float inten, float range)
            {
                var l = new GameObject("vitrinIsik").AddComponent<Light>();
                l.transform.SetParent(go.transform, false); l.transform.localPosition = local;
                l.type = LightType.Point; l.color = col; l.intensity = inten; l.range = range; l.shadows = LightShadows.None;
            }
            L(new Vector3(-h * 0.5f, h * 0.9f, h * 0.9f), new Color(1f, 0.9f, 0.78f), 2.6f, h * 3.2f);       // ön-yan (kameraya dönük taraf: yerel +z)
            var cc = ChampInfo.ClassColor(c);
            L(new Vector3(h * 0.6f, h * 1.1f, -h * 0.8f), Color.Lerp(cc, Color.white, 0.35f), 3.2f, h * 3f);   // arka kenar
            L(new Vector3(0f, h * 0.15f, h * 0.7f), new Color(0.7f, 0.75f, 1f), 0.9f, h * 2f);                 // alttan dolgu
            return t;
        }

        IEnumerator Start()
        {
            yield return null; yield return null;   // bekleme duruşu otursun
            var anim = rig != null ? rig.animator : GetComponentInChildren<Animator>();
            var (fbx, keys) = Signature(champ);
            // Kullanıcı (Arena176): "Aldric'in kafası içeri gömülüyor" — kılıç çekme klibinde çene göğüs zırhına giriyordu:
            // bekleme duruşundaki boyun/baş dönüşü saklanır, klip boyunca baş büyük ölçüde dik tutulur
            if (champ == Champion.Warrior && rig != null)
            {
                neck = Models.FindDeep(rig.transform, "mixamorig:Neck"); head = Models.FindDeep(rig.transform, "mixamorig:Head");
                if (neck != null) neckIdle = neck.localRotation;
                if (head != null) headIdle = head.localRotation;
            }
            // Kullanıcı (Arena178): "kılıcıyla diz çökmüş vaziyette, görüntü bozukluğu olmadan; sonra ayağa kalkıp öylece stand olarak dursun"
            // (Great Sword Admiring Idle'da sol el yüze geliyordu, beğenilmedi): diz çökmüş yemin duruşu (kılıç önünde saplı, eller topuzda)
            // → kısa bekleme → ayağa kalkar, kılıç saplı kalır, öylece durur.
            // 4.12 gece (kullanıcı: "diz çökme tam oturmadı, ciddi duruşlu bir şey bul"): Mixamo Standing Idle'da dik durur,
            // sonra kılıcını sırtından çeker ve Great Sword Idle'da önünde tutar (diz çökme/kalkış IK'sı kaldırıldı)
            if (champ == Champion.Warrior && rig != null && TitleClip.Find(anim, "titleidle", "Assets/KediSovalye/Resources/Models/Aldric.fbx") != null)
            {
                // Kullanıcının seçtiği klip (Great Sword Look Around Idle): kılıç elde, döngüde
                var k = gameObject.AddComponent<TitleKnight>(); k.swordIdle = true; k.eyes = false; k.height = height;
                while (!k.ready) yield return null;
                yield return new WaitForSeconds(0.6f);
                done = true;
                yield break;
            }
            float len = 0f;
            foreach (var k in keys)
                if (TitleClip.Play(this, anim, k, "Assets/KediSovalye/Resources/Models/" + fbx + ".fbx", out graph, loop: false, speed: Speed(champ, k))) { len = TitleClip.LastLength; break; }
            AudioFX.Play(champ == Champion.Warlock ? "magic" : champ == Champion.Hunter ? "gate" : "swing", 0.55f, 0);
            if (len > 0f) yield return new WaitForSeconds(Mathf.Min(len, 4.5f) + (champ == Champion.Warrior ? 1.2f : 0f));   // Aldric çektiği kılıçla bir an durur
            else yield return new WaitForSeconds(1.2f);
            if (graph.IsValid()) graph.Destroy();   // animatör bekleme klibine döner (nefes)
            done = true;
        }

        float headFix = 1f;
        Transform neck, head; Quaternion neckIdle, headIdle;
        void LateUpdate()
        {
            if (!graph.IsValid() || headFix <= 0.001f) return;
            if (neck != null) neck.localRotation = Quaternion.Slerp(neck.localRotation, neckIdle, 0.8f * headFix);
            if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, headIdle, 0.8f * headFix);
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
    }
}
