using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KediSovalye
{
    /// <summary>URP görüntü sonrası efektleri: parlama (bloom), ACES ton eşleme, renk ayarı, vinyet. Geçmiş (sepya) ve tutulma modları.</summary>
    public class PostFX : MonoBehaviour
    {
        public static PostFX I;
        Volume volume;
        Bloom bloom;
        ColorAdjustments color;
        Vignette vignette;
        SplitToning split;
        float baseSat = 12f, baseContrast = 14f, baseExposure = 0.25f;
        Color baseFilter = Color.white;

        public static void Create(Camera cam)
        {
            if (I != null) return;
            var go = new GameObject("PostFX");
            DontDestroyOnLoad(go);
            I = go.AddComponent<PostFX>();
            I.Build(cam);
        }

        void Build(Camera cam)
        {
            if (!Mat.IsURP) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = true;
            }
            cameraData = data;
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.profile = profile;
            bloom = profile.Add<Bloom>(true);
            if (bloom != null) { bloom.intensity.Override(1.1f); bloom.threshold.Override(0.9f); bloom.scatter.Override(0.72f); }
            dof = profile.Add<DepthOfField>(true);
            if (dof != null) { dof.mode.Override(DepthOfFieldMode.Gaussian); dof.gaussianStart.Override(14f); dof.gaussianEnd.Override(40f); dof.gaussianMaxRadius.Override(1.2f); dof.active = false; }
            var tone = profile.Add<Tonemapping>(true);
            if (tone != null) tone.mode.Override(TonemappingMode.ACES);
            color = profile.Add<ColorAdjustments>(true);
            if (color != null) { color.saturation.Override(baseSat); color.contrast.Override(baseContrast); color.postExposure.Override(0.25f); }
            split = profile.Add<SplitToning>(true);
            vignette = profile.Add<Vignette>(true);
            if (vignette != null) { vignette.intensity.Override(0.28f); vignette.smoothness.Override(0.45f); }
            ApplyQuality();
        }

        UniversalAdditionalCameraData cameraData;
        DepthOfField dof;

        /// <summary>Ara sahnelerde arka plan hafif bulanıklaşır (sinematik alan derinliği).</summary>
        public void SetCinematic(bool on)
        {
            if (dof == null) return;
            dof.active = on && SaveSystem.Data.quality > 0;
            if (vignette != null) vignette.intensity.Override(on ? 0.38f : 0.28f);
        }

        /// <summary>
        /// Görüntü kalitesi. Yüksek: tam çözünürlük, 4x MSAA + SMAA (keskin kenarlar), 4 kademeli gölge, keskin dokular.
        /// Orta: tam çözünürlük, 2x MSAA + SMAA. Düşük (eski telefonlar): %80 çözünürlük, FXAA.
        /// Bilgisayarda/editörde her zaman Yüksek.
        /// </summary>
        public void ApplyQuality()
        {
            if (bloom == null) return;
            int q = Application.isMobilePlatform ? SaveSystem.Data.quality : 2;
            bloom.active = q > 0;
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                // Arena90 bot (GTX 1050 Ti, 1600x900): 21-30 FPS. Yüksek ayar 4x MSAA + SMAA + 4 kademe/90 m gölge idi; SMAA zaten
                // kenarları yumuşatıyor → 2x MSAA, 2 kademe/60 m gölge (arena yarıçapı ~34 m, kamera ~15 m: görünür fark yok)
                urp.shadowDistance = q == 0 ? 30f : q == 1 ? 50f : 60f;
                urp.renderScale = q == 0 ? 0.8f : 1f;                       // Bulanıklığın asıl sebebi 0.9 idi
                urp.msaaSampleCount = q == 0 ? 1 : 2;
                urp.shadowCascadeCount = q == 0 ? 1 : 2;
            }
            if (cameraData != null)
            {
                cameraData.antialiasing = q == 0 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                cameraData.antialiasingQuality = AntialiasingQuality.High;
            }
            QualitySettings.anisotropicFiltering = q == 0 ? AnisotropicFiltering.Enable : AnisotropicFiltering.ForceEnable;   // Eğik bakılan zemin dokuları keskin
            QualitySettings.lodBias = q == 0 ? 0.8f : 2f;
        }

        /// <summary>Bölgenin sinematik renk ayarı: genel ton, doygunluk, kontrast, pozlama, gölgelerde soğuk/ışıkta sıcak ayrım.</summary>
        public void SetTheme(LevelBuilder.Theme th)
        {
            if (color == null || th == null) return;
            baseSat = th.saturation; baseContrast = th.contrast; baseExposure = th.exposure; baseFilter = th.grade;
            color.saturation.Override(baseSat);
            color.contrast.Override(baseContrast);
            color.postExposure.Override(baseExposure);
            color.colorFilter.Override(baseFilter);
            if (split != null) { split.shadows.Override(th.splitShadows); split.highlights.Override(th.splitHighlights); split.balance.Override(-10f); }
        }

        /// <summary>Geçmiş sahneleri (Aldric bölümü): soluk, sıcak sepya ton.</summary>
        public void SetFlashback(bool on)
        {
            if (color == null) return;
            // Anı tonu: hafif solgun, sıcak altın; görüntü aydınlık kalır (eskisi her şeyi kahverengi-kara pusa boğuyordu)
            color.saturation.Override(on ? baseSat - 22f : baseSat);
            color.colorFilter.Override(on ? new Color(1f, 0.95f, 0.84f) : baseFilter);
            color.contrast.Override(on ? baseContrast + 6f : baseContrast);
            color.postExposure.Override(on ? baseExposure + 0.25f : baseExposure);
            if (vignette != null) vignette.intensity.Override(on ? 0.34f : 0.28f);
        }

        /// <summary>Tutulma evresi: mor, karanlık, daha güçlü parlama.</summary>
        public void SetEclipse(bool on)
        {
            if (color == null) return;
            color.colorFilter.Override(on ? new Color(0.88f, 0.8f, 1f) : baseFilter);
            color.postExposure.Override(on ? baseExposure - 0.15f : baseExposure);
            if (bloom != null) bloom.intensity.Override(on ? 1.5f : 0.9f);
            if (vignette != null) vignette.intensity.Override(on ? 0.45f : 0.28f);
        }

        /// <summary>Anlık ekran parlaması (kritik vuruş, boss ölümü).</summary>
        public void Flash(float amount = 1f)
        {
            if (bloom == null) return;
            StopAllCoroutines();
            StartCoroutine(FlashCo(amount));
        }

        System.Collections.IEnumerator FlashCo(float amount)
        {
            float t = 0;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                bloom.intensity.Override(0.9f + amount * 3f * (1 - t / 0.25f));
                yield return null;
            }
            bloom.intensity.Override(0.9f);
        }
    }
}
