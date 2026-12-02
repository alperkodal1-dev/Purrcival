using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Fare ordusu kampı (WC3 creep kampı gibi): ortada kamp ateşi, iki yanda yamuk çadırlar, arkada fare sancağı ve ganimet sandıkları.
    /// Meshy/Tripo modelleri (RatTent, RatBanner, CheeseCrates) varsa onlar kullanılır, yoksa koddan çizilir.
    /// </summary>
    public static class RatCamp
    {
        public static void Build(Transform parent, Vector3 fire, float yaw)
        {
            var root = KS.Node("FareKampi", parent, fire);
            var rot = Quaternion.Euler(0, yaw, 0);
            Vector3 fwd = rot * Vector3.forward, right = rot * Vector3.right;

            // Kamp ateşi: taş halka + kütükler + alev + titrek ışık
            World.Add(fire, 0.7f);
            var stone = Mat.Lit(KS.Hex("6e6a66"), 0, 0.2f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * Mathf.PI * 2f / 9f;
                KS.Part(root, KS.Sphere, stone, new Vector3(Mathf.Cos(a) * 0.55f, 0.08f, Mathf.Sin(a) * 0.55f), new Vector3(0.26f, 0.18f, 0.22f), new Vector3(0, i * 40, 0));
            }
            var log = Mat.Lit(KS.Hex("3b2717"), 0, 0.2f);
            for (int i = 0; i < 3; i++)
                KS.Part(root, KS.Cylinder, log, new Vector3(0, 0.12f, 0), new Vector3(0.09f, 0.4f, 0.09f), new Vector3(70, i * 60, 0));
            if (PackFx.Ambient("campfire", root, new Vector3(0, 0.12f, 0), 0.45f) == null)
            {
                KS.Part(root, KS.Sphere, Mat.Lit(KS.Hex("ffb347"), 0, 0.5f, KS.Hex("ff7a1a") * 3f), new Vector3(0, 0.25f, 0), Vector3.one * 0.3f, shadows: false);
                Fx.Loop(root, new Vector3(0, 0.3f, 0), new Color(1f, 0.55f, 0.15f), 26, 1.1f, 0.38f, 0.7f, -0.5f, 0.18f);
            }
            var l = new GameObject("KampIsik").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.localPosition = new Vector3(0, 1.2f, 0);
            l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.28f); l.range = 8f; l.intensity = 2f; l.shadows = LightShadows.None;
            l.gameObject.AddComponent<Flicker>();

            // Çadırlar ateşe dönük
            foreach (var sx in new[] { -1f, 1f })
            {
                var tp = fire + right * (2.6f * sx) - fwd * 1.2f;
                float tyaw = Quaternion.LookRotation((fire - tp).Flat()).eulerAngles.y;
                Tent(parent, tp, tyaw);
            }

            // Arkada kazık çit (yarım halka): kamp korunaklı görünsün
            for (int i = -1; i <= 1; i++)
            {
                var pp = fire - fwd * 4.2f + right * (i * 3.6f) + fwd * (i == 0 ? 0f : 0.9f);
                float pyaw = yaw + i * 28f;
                if (Props.Fit("RatPalisade", parent, pp, pyaw, 2.2f) != null) World.AddLine(pp - (Quaternion.Euler(0, pyaw, 0) * Vector3.right) * 1.8f, pp + (Quaternion.Euler(0, pyaw, 0) * Vector3.right) * 1.8f, 0.4f);
            }
            // Sancak ve ganimet
            Props.Banner(parent, fire - fwd * 2.8f, yaw, KS.Hex("5a1414"), "RatBanner");
            World.Add(fire - fwd * 2.8f, 0.25f);
            var cp = fire - fwd * 2.4f + right * 1.3f;
            if (Props.Fit("CheeseCrates", parent, cp, yaw + 30, 1.3f) == null)
            {
                var r = new KS.Rng((int)(fire.x * 31 + fire.z * 17));
                Props.Crate(parent, cp, r, 0.8f);
            }
            else World.Add(cp, 0.7f);

            // Kullanıcının gönderdiği Meshy modelleri (2.12 gece: "kullanmamışsın"): fare totemi ateşin yanında, gözcü kulesi çitin dışında
            var tp2 = fire - fwd * 2.2f - right * 1.6f;
            if (Props.Fit("RatTotem", parent, tp2, yaw + 180f, 2.4f) != null) World.Add(tp2, 0.45f);
            var wp = fire - fwd * 5.6f + right * 4.6f;
            if (Props.Fit("RatWatchtower", parent, wp, yaw + 200f, 5.5f) != null) World.Add(wp, 1.4f);
        }

        static void Tent(Transform parent, Vector3 pos, float yaw)
        {
            World.Add(pos, 1.1f);
            if (Props.Fit("RatTent", parent, pos, yaw, 2.4f) != null) return;
            var t = KS.Node("FareCadiri", parent, pos);
            t.rotation = Quaternion.Euler(0, yaw, 0);
            var hide = Mat.Lit(KS.Hex("6b5440"), 0, 0.15f);
            var patch = Mat.Lit(KS.Hex("4a2f22"), 0, 0.15f);
            KS.Part(t, MeshGen.Cone(7, 1.2f, 2.1f), hide, new Vector3(0, 0, 0), new Vector3(1, 1, 0.9f), new Vector3(0, 0, 4));
            KS.Part(t, KS.Cube, patch, new Vector3(0.3f, 0.7f, 0.75f), new Vector3(0.45f, 0.4f, 0.04f), new Vector3(-28, 0, 6));
            // Kapı aralığı (koyu) + çıkıntılı sırıklar
            KS.Part(t, KS.Cube, Mat.Lit(KS.Hex("1a120c"), 0, 0.1f), new Vector3(0, 0.45f, 0.78f), new Vector3(0.5f, 0.85f, 0.04f), new Vector3(-30, 0, 0));
            var wood = Mat.Lit(KS.Hex("3a2a1a"), 0, 0.2f);
            for (int i = 0; i < 3; i++)
                KS.Part(t, KS.Cylinder, wood, new Vector3(0, 2.15f, 0), new Vector3(0.04f, 0.3f, 0.04f), new Vector3(15, i * 120, 0));
        }
    }
}
