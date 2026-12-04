using UnityEngine;

namespace KediSovalye
{
    /// <summary>
    /// Silah ucundaki ışık izi. Hançer: yalnız saldırı eylemlerinde çizer. Büyük kılıç (bySpeed): uç, gövdeye göre hızlı
    /// savrulduğunda çizer — her vuruş, yetenek klibi (PlaySkill eylem adı koymaz) ve Bladestorm dönüşü kendiliğinden görünür.
    /// </summary>
    public class SwingTrail : MonoBehaviour
    {
        public Rig rig;
        public bool left;   // sol hançerin izi: sadece sol vuruşta (attack2) çizilir
        public bool bySpeed;
        public float minSpeed = 5.5f;
        TrailRenderer tr;
        Vector3 lastLocal; bool hasLast; float holdT;
        void Awake() { tr = GetComponent<TrailRenderer>(); }
        void LateUpdate()
        {
            if (tr == null || rig == null) return;
            bool on;
            if (bySpeed)
            {
                // Uç hızı karakterin kökü (rig.transform) uzayında: yürümek/koşmak izi açmaz, kol/gövde savuruşu ve dönüş açar
                var local = rig.transform.InverseTransformPoint(transform.position);
                float dt = Mathf.Max(Time.deltaTime, 1e-4f);
                float v = hasLast ? (local - lastLocal).magnitude * rig.transform.lossyScale.y / dt : 0f;
                lastLocal = local; hasLast = true;
                if (v > minSpeed) holdT = 0.06f; else holdT -= Time.deltaTime;
                on = !rig.sheathed && holdT > 0f;
            }
            else on = !rig.sheathed && (rig.action == (left ? "attack2" : "attack") || (!rig.dualWield && rig.action == "attack2") || rig.action == "spin" || rig.action == "slam");
            if (on != tr.emitting) tr.emitting = on;
        }

        /// <summary>
        /// Kullanıcı (4.12 gece): "silahını savurduğu görünmüyor, karakter tek parça hareket ediyor" — iki elli kılıcın ucuna
        /// hıza bağlı ışık izi. Uç, silah soketinin yerel uzayında en uzun eksenin uzak ucundan bulunur (her kılıç modeline uyar).
        /// </summary>
        public static void AddBladeTrail(Rig rig, Color c)
        {
            if (rig == null || rig.weapon == null) return;
            var w = rig.weapon;
            var old = w.Find("iz_kilic"); if (old != null) { old.SetParent(null); Object.Destroy(old.gameObject); }
            Vector3 mn = Vector3.one * 1e9f, mx = Vector3.one * -1e9f; bool any = false;
            foreach (var mf in w.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || mf.GetComponent<MeshRenderer>() == null || !mf.GetComponent<MeshRenderer>().enabled) continue;
                var b = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var lp = w.InverseTransformPoint(mf.transform.TransformPoint(p));
                    mn = Vector3.Min(mn, lp); mx = Vector3.Max(mx, lp); any = true;
                }
            }
            if (!any) return;
            var size = mx - mn;
            int ax = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            // Uzak uç: kabzadan (soket kökü) daha uzak olan uç; ucun biraz gerisi (kılıç sivri ucu ince)
            float far = Mathf.Abs(mx[ax]) >= Mathf.Abs(mn[ax]) ? mx[ax] : mn[ax];
            var tipLocal = (mn + mx) * 0.5f; tipLocal[ax] = far * 0.88f;
            var tip = new GameObject("iz_kilic").transform;
            tip.SetParent(w, false); tip.localPosition = tipLocal;
            float len = size[ax] * w.lossyScale.y;
            var t = tip.gameObject.AddComponent<TrailRenderer>();
            t.time = 0.2f; t.minVertexDistance = 0.03f;
            t.widthCurve = new AnimationCurve(new Keyframe(0, Mathf.Clamp(len * 0.22f, 0.12f, 0.45f)), new Keyframe(1, 0f));
            t.material = Mat.FxAdd(new Color(c.r, c.g, c.b, 0.55f));
            t.colorGradient = new Gradient { colorKeys = new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(c, 1) }, alphaKeys = new[] { new GradientAlphaKey(0.6f, 0), new GradientAlphaKey(0f, 1) } };
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.emitting = false;
            var st = tip.gameObject.AddComponent<SwingTrail>(); st.rig = rig; st.bySpeed = true; st.minSpeed = Mathf.Max(4.5f, len * 2.2f);
        }
    }
}
