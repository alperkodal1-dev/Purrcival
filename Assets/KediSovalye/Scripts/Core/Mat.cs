using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KediSovalye
{
    /// <summary>Materyal fabrikası. URP aktifse URP/Lit, değilse Standard kullanır.</summary>
    public static class Mat
    {
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static Material litBase, addBase, alphaBase;

        public static bool IsURP => GraphicsSettings.currentRenderPipeline != null;

        static Material LoadBase(string res, params string[] shaders)
        {
            var m = Resources.Load<Material>(res);
            if (m != null) return m;
            foreach (var s in shaders)
            {
                var sh = Shader.Find(s);
                if (sh != null) return new Material(sh);
            }
            return new Material(Shader.Find("Sprites/Default"));
        }

        static Material LitBase()
        {
            if (litBase == null)
                litBase = IsURP
                    ? LoadBase("Materials/KS_Lit", "Universal Render Pipeline/Lit", "Standard")
                    : LoadBase("Materials/KS_Standard", "Standard");
            return litBase;
        }

        public static Material Lit(Color c, float metallic = 0f, float smoothness = 0.35f, Color emission = default,
            Texture tex = null, Vector2? tiling = null)
        {
            string k = $"L{c}{metallic}{smoothness}{emission}{(tex != null ? tex.GetInstanceID() : 0)}{tiling}";
            if (cache.TryGetValue(k, out var m) && m != null) return m;
            m = MakeLit(c, metallic, smoothness, emission, tex, tiling);
            cache[k] = m;
            return m;
        }

        /// <summary>Önbelleğe alınmayan, nesneye özel materyal (renk/ışıma değiştirilecekse).</summary>
        public static Material LitUnique(Color c, float metallic = 0f, float smoothness = 0.35f, Color emission = default, Texture tex = null)
            => MakeLit(c, metallic, smoothness, emission, tex, null);

        static Material MakeLit(Color c, float metallic, float smoothness, Color emission, Texture tex, Vector2? tiling)
        {
            var m = new Material(LitBase());
            m.color = c;
            m.SetColor("_BaseColor", c);
            m.SetColor("_Color", c);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Glossiness", smoothness);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                m.SetTexture("_MainTex", tex);
                if (tiling.HasValue)
                {
                    m.SetTextureScale("_BaseMap", tiling.Value);
                    m.SetTextureScale("_MainTex", tiling.Value);
                }
            }
            SetEmission(m, emission);
            return m;
        }

        public static void SetEmission(Material m, Color e)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", e);
        }

        /// <summary>Toplamalı (ışık saçan) efekt materyali. Vertex rengini kullanır.</summary>
        public static Material FxAdd(Color c, Texture tex = null)
        {
            if (addBase == null) addBase = LoadBase("Materials/KS_FxAdd", "Legacy Shaders/Particles/Additive", "Particles/Standard Unlit", "Sprites/Default");
            var m = new Material(addBase);
            m.SetColor("_TintColor", c * 0.5f);
            m.SetColor("_Color", c);
            m.SetColor("_BaseColor", c);
            m.mainTexture = tex != null ? tex : Texture2D.whiteTexture;
            return m;
        }

        /// <summary>Alfa karışımlı efekt materyali (uyarı daireleri, gölge lekeleri).</summary>
        public static Material FxAlpha(Color c, Texture tex = null)
        {
            if (alphaBase == null) alphaBase = LoadBase("Materials/KS_FxAlpha", "Sprites/Default", "Legacy Shaders/Particles/Alpha Blended");
            var m = new Material(alphaBase);
            m.SetColor("_Color", c);
            m.SetColor("_TintColor", c * 0.5f);
            m.mainTexture = tex != null ? tex : Texture2D.whiteTexture;
            return m;
        }

        static Material unlitBase;
        /// <summary>Işıktan etkilenmeyen dokulu materyal (arka plan perdeleri).</summary>
        public static Material Unlit(Texture tex)
        {
            if (unlitBase == null) unlitBase = LoadBase("Materials/KS_Unlit", "Universal Render Pipeline/Unlit", "Unlit/Texture");
            var m = new Material(unlitBase);
            m.SetTexture("_BaseMap", tex); m.SetTexture("_MainTex", tex);
            m.SetColor("_BaseColor", Color.white); m.color = Color.white;
            return m;
        }

        public static void SetFxColor(Material m, Color c)
        {
            if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", c * 0.5f);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }
    }

    /// <summary>Oyun paleti (referans figürden alınan renkler).</summary>
    public static class Pal
    {
        public static readonly Color Cream = KS.Hex("f1d3b3");
        public static readonly Color CreamLight = KS.Hex("f8e4cc");
        public static readonly Color Armor = KS.Hex("9da3aa");
        public static readonly Color ArmorDark = KS.Hex("6e747c");
        public static readonly Color Cape = KS.Hex("f2f1ec");
        public static readonly Color GuardBrown = KS.Hex("a4561f");
        public static readonly Color Leather = KS.Hex("5b3a26");
        public static readonly Color Pink = KS.Hex("f19aac");
        public static readonly Color EyeBlack = KS.Hex("111114");
        public static readonly Color Gold = KS.Hex("d9a640");
        public static readonly Color UIGold = KS.Hex("e2bd6a");
    }
}
