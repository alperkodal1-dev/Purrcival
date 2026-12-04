using System.Collections;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Giriş ekranını canlandıran katman: kahramanların arkasında havada dönen Ay Taşı, Aldric'in ruh parıltısı,
    /// yerde sürünen sis, ateş böcekleri ve uzakta ara sıra ayın önünden süzülen kara Nyxmaw silueti (kanat çırpar).
    /// </summary>
    public class TitleLive : MonoBehaviour
    {
        Transform crystal; Vector3 crystalBase;
        Transform dragon;
        float nextFly = 4f;

        public static void Build(Transform stage, Transform aldric, bool crystalStone = true)
        {
            var c = stage.position;
            var live = stage.gameObject.AddComponent<TitleLive>();
            var moon = KS.Hex("8fd0ff");
            if (crystalStone)
            {
            // Ay Taşı: iki koni (elmas), içten parlayan mavi, yavaşça döner ve süzülür
            live.crystal = KS.Node("AyTasiGiris", stage, new Vector3(0.75f, 3.0f, 1.6f));   // yerel konum: iki kahramanın arasında, başlarının üstünde (eskiden "c +" ile x≈4000e düşüyordu, hiç görünmüyordu)
            live.crystalBase = live.crystal.position;
            var cm = Mat.Lit(moon, 0.3f, 0.95f, moon * 2.8f);
            if (!Props.Moonstone(live.crystal, 1.5f))   // Meshy hilal Ay Taşı; yoksa eski elmas
            {
                KS.Part(live.crystal, MeshGen.Cone(6, 0.38f, 0.75f), cm, Vector3.zero, Vector3.one, shadows: false);
                KS.Part(live.crystal, MeshGen.Cone(6, 0.38f, 0.55f), cm, Vector3.zero, Vector3.one, new Vector3(180, 0, 0), shadows: false);
            }
            KS.Part(live.crystal, KS.Sphere, Mat.FxAdd(new Color(moon.r, moon.g, moon.b, 0.35f), Tex.SoftDot()), Vector3.zero, Vector3.one * 2.4f, shadows: false);
            Fx.Loop(live.crystal, Vector3.zero, moon, 14, 0.3f, 0.06f, 2.2f, -0.25f, 0.6f, true);
            var l = new GameObject("tasIsigi").AddComponent<Light>();
            l.transform.SetParent(live.crystal, false);
            l.type = LightType.Point; l.color = moon; l.range = 8f; l.intensity = 2.2f; l.shadows = LightShadows.None;
            }
            // Aldric'in ruh parıltısı (yükselen altın zerreler)
            if (aldric != null) Fx.Loop(aldric, new Vector3(0, 1.2f, 0), new Color(1f, 0.85f, 0.45f, 0.8f), 12, 0.35f, 0.07f, 1.8f, -0.4f, 0.6f, true);
            // Yerde sürünen sis + fazladan ateş böceği
            Fx.Loop(stage, new Vector3(0, 0.25f, 1.5f), new Color(0.75f, 0.82f, 1f, 0.22f), 6, 0.15f, 2.5f, 7f, 0f, 5f, false);
            Fx.Loop(stage, new Vector3(-1.5f, 1.8f, 2f), new Color(0.75f, 1f, 0.55f, 0.8f), 8, 0.2f, 0.06f, 5f, -0.02f, 5f, true);
            // Nyxmaw silueti: gerçek model, tamamen kara (ay ışığında gölge gibi)
            var holder = new GameObject("NyxmawSiluet").transform;
            holder.SetParent(stage, false);
            var rig = Models.Wyrm(holder);
            if (rig != null)
            {
                var black = Mat.Lit(new Color(0.02f, 0.015f, 0.03f), 0, 0.1f);
                foreach (var r in holder.GetComponentsInChildren<Renderer>()) { r.sharedMaterials = new Material[r.sharedMaterials.Length].Populate(black); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                holder.gameObject.AddComponent<WingSpread>();
                holder.localScale = Vector3.one * 1.6f;
                holder.gameObject.SetActive(false);
                live.dragon = holder;
            }
        }

        void Update()
        {
            if (crystal != null)
            {
                crystal.Rotate(0, 40f * Time.deltaTime, 0, Space.World);
                crystal.position = crystalBase + Vector3.up * Mathf.Sin(Time.time * 1.1f) * 0.15f;
            }
            if (dragon != null && !dragon.gameObject.activeSelf)
            {
                nextFly -= Time.deltaTime;
                if (nextFly <= 0) { nextFly = Random.Range(22f, 32f); StartCoroutine(Fly()); }
            }
        }

        IEnumerator Fly()
        {
            // Uzakta, kameranın karşısında soldan sağa yay çizerek süzülür
            var c = transform.position;
            var a = c + new Vector3(-90f, 26f, 95f); var b = c + new Vector3(90f, 34f, 85f);
            dragon.gameObject.SetActive(true);
            dragon.rotation = Quaternion.LookRotation(b - a);
            for (float t = 0; t < 1f; t += Time.deltaTime / 14f)
            {
                dragon.position = Vector3.Lerp(a, b, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 8f;
                yield return null;
            }
            dragon.gameObject.SetActive(false);
        }
    }

    static class ArrayExt
    {
        public static T[] Populate<T>(this T[] arr, T v) { for (int i = 0; i < arr.Length; i++) arr[i] = v; return arr; }
    }
}
