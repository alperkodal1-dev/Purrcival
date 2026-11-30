using System.Collections.Generic;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Kuşanılan özel ekipmanı karakterin üstünde gösterir (Tripo modelleri, kemiklere takılı):
    /// Boynuzlu Savaş Miğferi → kafa, Yemin Bekçisi Zırhı → göğüs, Ayadım Çizmeleri → iki ayak.
    /// Efsanevi parçalar nadirlik renginde parlar. Diğer eşyalar sadece stat verir.
    /// Ayar: aşağıdaki tablodaki boy oranı (karakter boyuna göre), yükseklik ofseti ve dönüş.
    /// </summary>
    public class GearVisuals : MonoBehaviour
    {
        class Piece
        {
            public string item, model, bone; public float size, up, fwd, yaw; public bool glow;
        }

        // item: eşya kimliği, model: Resources/Props/{model}, size: karakter boyuna oranla parça boyu,
        // up/fwd: karakter boyuna oranla kemikten kaydırma, yaw: modelin yön düzeltmesi (derece)
        static readonly Piece[] Pieces =
        {
            new Piece { item = "h_horned",     model = "Gear_Helm",  bone = "Head",      size = 0.50f, up = 0.14f, fwd = 0.00f, yaw = 180f, glow = true },
            new Piece { item = "a_oath",       model = "Gear_Armor", bone = "Spine2",    size = 0.42f, up = -0.02f, fwd = 0.02f, yaw = 180f, glow = true },
            new Piece { item = "b_moonstride", model = "Gear_BootL", bone = "LeftFoot",  size = 0.16f, up = -0.03f, fwd = 0.02f, yaw = 180f, glow = true },
            new Piece { item = "b_moonstride", model = "Gear_BootR", bone = "RightFoot", size = 0.16f, up = -0.03f, fwd = 0.02f, yaw = 180f, glow = true },
        };

        readonly List<GameObject> spawned = new List<GameObject>();
        float charHeight;

        public static void Refresh(GameObject character)
        {
            if (character == null) return;
            var gv = character.GetComponent<GearVisuals>() ?? character.AddComponent<GearVisuals>();
            gv.Rebuild();
        }

        void Rebuild()
        {
            foreach (var g in spawned) if (g) Destroy(g);
            spawned.Clear();
            if (charHeight <= 0f)
            {
                var b = Props.BoundsOf(gameObject);
                charHeight = b.size.y > 0.1f ? b.size.y : 1.4f;
            }
            foreach (var p in Pieces)
            {
                if (!Gear.IsEquipped(p.item)) continue;
                var bone = Models.FindDeep(transform, "mixamorig:" + p.bone) ?? Models.FindDeep(transform, p.bone);
                if (bone == null) continue;
                var prefab = Resources.Load<GameObject>("Props/" + p.model);
                if (prefab == null) continue;
                var go = Instantiate(prefab);
                go.name = "Ekipman_" + p.model;
                Models.ApplyTextures(go, p.model);
                foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
                // Boyutlandır: en uzun kenar = karakter boyu × oran
                var bb = Props.BoundsOf(go);
                float longest = Mathf.Max(bb.size.x, Mathf.Max(bb.size.y, bb.size.z));
                if (longest > 0.0001f) go.transform.localScale *= charHeight * p.size / longest;
                // Kemiğe tak: karakterin yönüne bakacak şekilde, sonra kemikle birlikte hareket eder
                var holder = new GameObject("tutucu_" + p.model).transform;
                holder.SetParent(bone, false);
                holder.position = bone.position + transform.up * charHeight * p.up + transform.forward * charHeight * p.fwd;
                holder.rotation = transform.rotation * Quaternion.Euler(0, p.yaw, 0);
                go.transform.SetParent(holder, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                // Modeli tutucunun merkezine ortala
                bb = Props.BoundsOf(go);
                go.transform.position += holder.position - bb.center;
                if (p.glow) Glow(go, Items.RarityColor(Gear.Get(p.item).rarity));
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                spawned.Add(holder.gameObject);
            }
        }

        static void Glow(GameObject go, Color c)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                foreach (var m in r.materials)
                {
                    if (!m.HasProperty("_EmissionColor")) continue;
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", c * 0.35f);
                }
            // Hafif nabız gibi atan ışık
            var l = new GameObject("parilti").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.type = LightType.Point; l.color = c; l.range = 1.6f; l.intensity = 0.8f; l.shadows = LightShadows.None;
        }
    }
}
