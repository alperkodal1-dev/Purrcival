using System.Collections;
using UnityEngine;

namespace KediSovalye
{
    /// <summary>Parçacık patlamaları, kılıç izleri, şok dalgaları, ışık sütunları.</summary>
    public static class Fx
    {
        static Material dotAdd, sparkAdd;

        static Material DotMat => dotAdd != null ? dotAdd : (dotAdd = Mat.FxAdd(Color.white, Tex.SoftDot()));
        static Material SparkMat => sparkAdd != null ? sparkAdd : (sparkAdd = Mat.FxAdd(Color.white, Tex.Spark()));

        public static ParticleSystem Burst(Vector3 pos, Color color, int count = 20, float speed = 3f, float size = 0.25f,
            float life = 0.6f, float gravity = 0f, bool spark = false, float spread = 0.2f, Transform follow = null)
        {
            var go = new GameObject("fx");
            go.transform.position = pos;
            if (follow) go.transform.SetParent(follow, true);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(count, 10);
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = spread;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1, 1, 0.2f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = spark ? SparkMat : DotMat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Emit(count);
            Object.Destroy(go, life + 0.3f);
            return ps;
        }

        /// <summary>Sürekli yayılan parçacık (meşale, büyü aurası, ateş böcekleri).</summary>
        public static ParticleSystem Loop(Transform parent, Vector3 localPos, Color color, float rate = 20, float speed = 0.6f,
            float size = 0.2f, float life = 1f, float gravity = -0.2f, float radius = 0.1f, bool spark = false, bool local = false)
        {
            var go = new GameObject("fxLoop");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.layer = parent.gameObject.layer;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = color;
            main.gravityModifier = gravity;
            main.simulationSpace = local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = radius;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.3f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = spark ? SparkMat : DotMat;
            ps.Play();
            return ps;
        }

        public static void Slash(Vector3 pos, float yaw, Color color, float radius = 2.2f, float arc = 140f, float dur = 0.22f)
        {
            var go = new GameObject("slash");
            go.transform.position = pos + Vector3.up * 0.75f;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Arc(radius * 0.45f, radius, -arc / 2, arc / 2);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat.FxAdd(color);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var f = go.AddComponent<FxFade>();
            f.Init(mr.sharedMaterial, color, dur, 0.85f, 1.12f, 25f);
        }

        public static void Shockwave(Vector3 pos, Color color, float radius, float dur = 0.45f)
        {
            var go = new GameObject("shock");
            go.transform.position = pos + Vector3.up * 0.08f;
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Ring(0.82f, 1f);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat.FxAdd(color);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var f = go.AddComponent<FxFade>();
            f.Init(mr.sharedMaterial, color, dur, radius * 0.2f, radius, 0f);
        }

        public static void Pillar(Vector3 pos, Color color, float height = 12f, float dur = 1.2f, float width = 1.4f)
        {
            var go = new GameObject("pillar");
            go.transform.position = pos + Vector3.up * height * 0.5f;
            go.AddComponent<MeshFilter>().sharedMesh = KS.Cylinder;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat.FxAdd(color, Tex.SoftDot());
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.localScale = new Vector3(width, height * 0.5f, width);
            var f = go.AddComponent<FxFade>();
            f.Init(mr.sharedMaterial, color, dur, 1f, 0.15f, 0f, true);
            FlashLight(pos + Vector3.up * 2f, color, 6f, 10f, dur);
        }

        public static void FlashLight(Vector3 pos, Color c, float intensity, float range, float dur)
        {
            var go = new GameObject("flash");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            go.AddComponent<FxLightFade>().Init(l, intensity, dur);
        }

        /// <summary>Yerde kırmızı uyarı dairesi (boss saldırıları için).</summary>
        public static GameObject Telegraph(Vector3 pos, float radius, float dur, Color c)
        {
            // Belirgin hasar alanı (WoW tarzı): soluk dolgu + kalın parlak kenar + kenara doğru büyüyen iç dolgu (dolunca vurur)
            var go = new GameObject("telegraph");
            go.transform.position = pos + Vector3.up * 0.06f;
            go.transform.localScale = Vector3.one * radius;
            go.AddComponent<MeshFilter>().sharedMesh = MeshGen.Ring(0.0f, 1f, 48, true);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mat.FxAlpha(c);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Material Child(string n, Mesh mesh, float y)
            {
                var ch = new GameObject(n);
                ch.transform.SetParent(go.transform, false);
                ch.transform.localPosition = new Vector3(0, y, 0);
                ch.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = ch.AddComponent<MeshRenderer>();
                r.sharedMaterial = Mat.FxAlpha(c);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return r.sharedMaterial;
            }
            var edge = Child("kenar", MeshGen.Ring(0.86f, 1f, 64, false), 0.004f);
            var fill = Child("dolgu", MeshGen.Ring(0.0f, 1f, 48, true), 0.002f);
            go.AddComponent<TelegraphFx>().Init(mr.sharedMaterial, c, dur, radius, edge, fill);
            TelegraphFx.Active.Add(go.GetComponent<TelegraphFx>());
            return go;
        }
    }

    public class FxFade : MonoBehaviour
    {
        Material m; Color c; float dur, t, s0, s1, spin; bool vertical; Vector3 baseScale;
        public void Init(Material mat, Color col, float d, float scale0, float scale1, float spinDeg, bool vert = false)
        {
            m = mat; c = col; dur = d; s0 = scale0; s1 = scale1; spin = spinDeg; vertical = vert; baseScale = transform.localScale;
            Apply(0);
        }
        void Update() { t += Time.deltaTime; Apply(t / dur); if (t >= dur) Destroy(gameObject); }
        void Apply(float k)
        {
            k = Mathf.Clamp01(k);
            float s = Mathf.Lerp(s0, s1, 1 - (1 - k) * (1 - k));
            if (vertical)
            {
                transform.localScale = new Vector3(baseScale.x * s, baseScale.y, baseScale.z * s);
            }
            else transform.localScale = Vector3.one * s;
            if (spin != 0) transform.Rotate(0, spin * Time.deltaTime * 10f, 0);
            float a = k < 0.15f ? k / 0.15f : 1 - (k - 0.15f) / 0.85f;
            Mat.SetFxColor(m, c * a);
        }
        void OnDestroy() { if (m) Destroy(m); }
    }

    public class FxLightFade : MonoBehaviour
    {
        Light l; float i0, dur, t;
        public void Init(Light light, float intensity, float d) { l = light; i0 = intensity; dur = d; }
        void Update() { t += Time.deltaTime; l.intensity = i0 * (1 - Mathf.Clamp01(t / dur)); if (t >= dur) Destroy(gameObject); }
    }

    public class TelegraphFx : MonoBehaviour
    {
        /// <summary>Etkin uyarı daireleri (bot kaçınması için).</summary>
        public static readonly System.Collections.Generic.List<TelegraphFx> Active = new System.Collections.Generic.List<TelegraphFx>();
        public float Radius => r;
        Material m, edge, fill; Color c; float dur, t, r; Transform fillT;
        public void Init(Material mat, Color col, float d, float radius, Material edgeMat = null, Material fillMat = null)
        {
            m = mat; c = col; dur = d; r = radius; edge = edgeMat; fill = fillMat;
            if (fill != null) { fillT = transform.Find("dolgu"); if (fillT) fillT.localScale = Vector3.zero; }
            Update();
        }
        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            float pulse = 0.55f + 0.45f * Mathf.Sin(t * (8f + k * 18f));
            if (edge == null) { Mat.SetFxColor(m, new Color(c.r, c.g, c.b, c.a * pulse * Mathf.Lerp(0.5f, 1f, k))); }
            else
            {
                Mat.SetFxColor(m, new Color(c.r, c.g, c.b, 0.22f));
                Mat.SetFxColor(edge, new Color(Mathf.Min(1, c.r * 1.3f), Mathf.Min(1, c.g * 1.3f), Mathf.Min(1, c.b * 1.3f), Mathf.Lerp(0.75f, 1f, pulse)));
                Mat.SetFxColor(fill, new Color(c.r, c.g, c.b, 0.42f));
                if (fillT) fillT.localScale = Vector3.one * k;
            }
            if (t >= dur) Destroy(gameObject);
        }
        void OnDestroy() { Active.Remove(this); if (m) Destroy(m); if (edge) Destroy(edge); if (fill) Destroy(fill); }
    }

    /// <summary>Kamera sarsıntısı vb. için küçük koroutin yardımcıları.</summary>
    public static class Co
    {
        public static IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }
    }
}
