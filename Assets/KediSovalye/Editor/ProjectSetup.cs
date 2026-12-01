using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KediSovalye.EditorTools
{
    /// <summary>
    /// Projeyi ilk açışta her şeyi otomatik kurar:
    /// URP grafik ayarı, oyunun kullandığı materyaller, ana sahne, build listesi, Android/iOS oyuncu ayarları.
    /// Menüden tekrar çalıştırmak için: Kedi Şövalye → Kurulumu Yap
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string Root = "Assets/KediSovalye";
        const string ScenePath = Root + "/Scenes/Main.unity";
        const string DoneKey = "KediSovalye.SetupDone.v1";

        static ProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode && GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset u0) { Tune(u0); ConfigurePlayer(); }
                // Gökyüzü materyali her açılışta denetlenir (sonradan eklendi)
                if (!EditorApplication.isPlayingOrWillChangePlaymode && AssetDatabase.IsValidFolder(Root + "/Resources/Materials"))
                    Make("KS_Sky", "Skybox/Procedural", m => { m.SetFloat("_SunDisk", 2); });
                // Materyaller her açılışta denetlenir (eksik olan eklenir, var olana dokunulmaz)
                try { EnsureFolders(); EnsureMaterials(); ApplyIcon(); } catch (System.Exception e) { Debug.LogWarning("[Kedi Şövalye] Materyal denetimi: " + e.Message); }
                if (EditorPrefs.GetBool(DoneKey + Application.dataPath, false)) return;
                Run();
                EditorPrefs.SetBool(DoneKey + Application.dataPath, true);
            };
        }

        [MenuItem("Kedi Şövalye/Kurulumu Yap")]
        public static void Run()
        {
            try
            {
                EnsureFolders();
                EnsureURP();
                EnsureMaterials();
                EnsureScene();
                ConfigurePlayer();
                AssetDatabase.SaveAssets();
                Debug.Log("[Kedi Şövalye] Kurulum tamam! Main sahnesini açıp ▶ Play'e bas.");
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Kedi Şövalye] Kurulum hatası: " + e);
            }
        }

        static void EnsureFolders()
        {
            foreach (var f in new[] { Root + "/Settings", Root + "/Scenes", Root + "/Resources/Materials" })
                if (!AssetDatabase.IsValidFolder(f))
                {
                    var parent = Path.GetDirectoryName(f).Replace('\\', '/');
                    AssetDatabase.CreateFolder(parent, Path.GetFileName(f));
                }
        }

        static void EnsureURP()
        {
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset existing)
            {
                Tune(existing);
                return;
            }
            var rd = ScriptableObject.CreateInstance<UniversalRendererData>();
            var ppd = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            if (ppd != null) rd.postProcessData = ppd;
            AssetDatabase.CreateAsset(rd, Root + "/Settings/KS_Renderer.asset");
            var urp = UniversalRenderPipelineAsset.Create(rd);
            Tune(urp);
            AssetDatabase.CreateAsset(urp, Root + "/Settings/KS_URP.asset");
            GraphicsSettings.defaultRenderPipeline = urp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        static void Tune(UniversalRenderPipelineAsset urp)
        {
            urp.shadowDistance = 45f;
            urp.supportsHDR = true;
            urp.msaaSampleCount = 2;
            urp.renderScale = 1f;
            urp.supportsCameraDepthTexture = true;    // Cartoon FX efektleri için
            urp.supportsCameraOpaqueTexture = true;
            // Yumuşak ve keskin gölgeler (bu ayarların kod erişimi kapalı: serileştirilmiş alanlar)
            var so = new SerializedObject(urp);
            void SetB(string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; }
            void SetI(string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; }
            SetB("m_SoftShadowsSupported", true);
            SetI("m_MainLightShadowmapResolution", 4096);
            SetB("m_AdditionalLightShadowsSupported", true);
            SetI("m_AdditionalLightsShadowmapResolution", 2048);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
            AddSSAO(urp);
            AddHeroXRay(urp);
        }

        /// <summary>
        /// Kahraman siluet (X-ışını): kahraman ve dostları (katman KS.LayerHeroXRay) bir duvarın/kulenin arkasında kalınca
        /// görünmeyen kısımları altın renkli düz siluet olarak çizilir. Objeler gizlenmez (kullanıcı kararı), kahraman kaybolmaz.
        /// </summary>
        public static void AddHeroXRay(UniversalRenderPipelineAsset urp)
        {
            var so = new SerializedObject(urp);
            var list = so.FindProperty("m_RendererDataList");
            if (list == null || list.arraySize == 0) return;
            var data = list.GetArrayElementAtIndex(0).objectReferenceValue as ScriptableRendererData;
            if (data == null) return;
            // Materyal: kendi shader'ımız (kameraya 0.6 m kaydırma → zemin/çimen siluet çıkarmaz); yoksa düz URP Unlit
            string mpath = Root + "/Settings/KS_HeroXRay.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(mpath);
            var sh = Shader.Find("KediSovalye/HeroXRay") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) return;
            if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, mpath); }
            if (mat.shader != sh)
            {
                mat.shader = sh;
                mat.SetColor("_BaseColor", new Color(1f, 0.78f, 0.32f, 0.8f));
                EditorUtility.SetDirty(mat); AssetDatabase.SaveAssets();
                Debug.Log("[Kedi Şövalye] Siluet materyali: " + sh.name);
            }
            // İki geçiş: önce HeroMask (görünen pikselleri şablona işaretle, shader geçişi 0), sonra HeroXRay (geçiş 1, işaretsiz yerde siluet)
            RenderObjects mask = null, xray = null;
            foreach (var f in data.rendererFeatures) { if (f is RenderObjects ro) { if (f.name == "HeroMask") mask = ro; if (f.name == "HeroXRay") xray = ro; } }
            bool changed = false;
            if (xray != null && xray.settings.overrideMaterialPassIndex != 1) { xray.settings.overrideMaterialPassIndex = 1; EditorUtility.SetDirty(xray); changed = true; }
            if (mask == null)
            {
                mask = MakeRO("HeroMask", mat, 0, false);
                AddFeature(data, mask, 0);   // listenin başına: XRay'den önce çalışsın
                changed = true;
            }
            if (xray == null) { xray = MakeRO("HeroXRay", mat, 1, true); AddFeature(data, xray, -1); changed = true; }
            if (!changed) return;
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log("[Kedi Şövalye] Kahraman siluet (HeroMask + HeroXRay) kuruldu.");
        }

        static RenderObjects MakeRO(string name, Material mat, int pass, bool greater)
        {
            var feat = ScriptableObject.CreateInstance<RenderObjects>();
            feat.name = name;
            feat.settings.passTag = name;
            feat.settings.Event = RenderPassEvent.AfterRenderingOpaques;
            feat.settings.filterSettings.RenderQueueType = RenderQueueType.Opaque;
            feat.settings.filterSettings.LayerMask = 1 << KS.LayerHeroXRay;
            feat.settings.overrideMaterial = mat;
            feat.settings.overrideMaterialPassIndex = pass;
            feat.settings.overrideDepthState = greater;
            feat.settings.depthCompareFunction = greater ? CompareFunction.Greater : CompareFunction.LessEqual;
            feat.settings.enableWrite = false;
            return feat;
        }

        static void AddFeature(ScriptableRendererData data, ScriptableRendererFeature feat, int index)
        {
            AssetDatabase.AddObjectToAsset(feat, data);
            var dso = new SerializedObject(data);
            var feats = dso.FindProperty("m_RendererFeatures");
            var maps = dso.FindProperty("m_RendererFeatureMap");
            feats.arraySize++;
            feats.GetArrayElementAtIndex(feats.arraySize - 1).objectReferenceValue = feat;
            if (maps != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out _, out long id)) { maps.arraySize++; maps.GetArrayElementAtIndex(maps.arraySize - 1).longValue = id; }
            if (index >= 0 && index < feats.arraySize - 1)
            {
                feats.MoveArrayElement(feats.arraySize - 1, index);
                if (maps != null && maps.arraySize == feats.arraySize) maps.MoveArrayElement(maps.arraySize - 1, index);
            }
            dso.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Ekran-uzayı ortam kapatması (SSAO): köşelerde, temas noktalarında yumuşak gölge — sahneye derinlik verir.</summary>
        static void AddSSAO(UniversalRenderPipelineAsset urp)
        {
            var so = new SerializedObject(urp);
            var list = so.FindProperty("m_RendererDataList");
            if (list == null || list.arraySize == 0) return;
            var data = list.GetArrayElementAtIndex(0).objectReferenceValue as ScriptableRendererData;
            if (data == null) return;
            foreach (var f in data.rendererFeatures) if (f != null && f.GetType().Name == "ScreenSpaceAmbientOcclusion") return;
            var type = typeof(ScriptableRendererFeature).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
            if (type == null) return;
            var feat = ScriptableObject.CreateInstance(type) as ScriptableRendererFeature;
            if (feat == null) return;
            feat.name = "SSAO";
            AssetDatabase.AddObjectToAsset(feat, data);
            var dso = new SerializedObject(data);
            var feats = dso.FindProperty("m_RendererFeatures");
            var maps = dso.FindProperty("m_RendererFeatureMap");
            feats.arraySize++;
            feats.GetArrayElementAtIndex(feats.arraySize - 1).objectReferenceValue = feat;
            if (maps != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out _, out long id)) { maps.arraySize++; maps.GetArrayElementAtIndex(maps.arraySize - 1).longValue = id; }
            dso.ApplyModifiedPropertiesWithoutUndo();
            // SSAO ayarları: orta yoğunluk, yumuşak
            var fso = new SerializedObject(feat);
            var st = fso.FindProperty("m_Settings");
            if (st != null)
            {
                var it = st.FindPropertyRelative("Intensity"); if (it != null) it.floatValue = 1.2f;
                var rad = st.FindPropertyRelative("Radius"); if (rad != null) rad.floatValue = 0.35f;
                var dc = st.FindPropertyRelative("DirectLightingStrength"); if (dc != null) dc.floatValue = 0.3f;
                fso.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log("[Kedi Şövalye] SSAO (ortam kapatması) eklendi.");
        }

        static void EnsureMaterials()
        {
            Make("KS_Lit", "Universal Render Pipeline/Lit", m => { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); });
            Make("KS_Standard", "Standard", m => m.EnableKeyword("_EMISSION"));
            Make("KS_FxAdd", "Legacy Shaders/Particles/Additive", null);
            Make("KS_FxAlpha", "Sprites/Default", null);
            Make("KS_Unlit", "Universal Render Pipeline/Unlit", null);
            Make("KS_Sky", "Skybox/Procedural", m => { m.SetFloat("_SunDisk", 2); });
            // Dokulu zemin (LevelBuilder.TiledGround). Resources'ta durduğu için shader mağaza derlemesine de girer.
            Make("KS_TerrainLit", "Universal Render Pipeline/Terrain/Lit", null);
        }

        static void Make(string name, string shader, System.Action<Material> setup)
        {
            string path = Root + "/Resources/Materials/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var sh = Shader.Find(shader);
            if (sh == null) { Debug.LogWarning("[Kedi Şövalye] Shader bulunamadı: " + shader); return; }
            var m = new Material(sh);
            setup?.Invoke(m);
            AssetDatabase.CreateAsset(m, path);
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            if (EditorSceneManager.GetActiveScene().path != ScenePath && !EditorApplication.isPlaying)
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Purrcival Games";
            PlayerSettings.productName = "Purrcival";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.purrcival.moonstoneoath");
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.purrcival.moonstoneoath");
            // Sadece yatay ekran
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            // Android: Google Play 64-bit şartı
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            // Google Play gereksinimleri ve mağaza sürümü
            PlayerSettings.Android.bundleVersionCode = Mathf.Max(1, PlayerSettings.Android.bundleVersionCode);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;          // Android 7.0+
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;     // Kurulu en yeni API (Play: güncel hedef şart)
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = "13.0";
            PlayerSettings.statusBarHidden = true;
            ApplyIcon();
        }

        /// <summary>Uygulama simgesi: Resources/UI/AppIcon.png varsa tüm platformlara (her açılışta denetlenir, sonradan eklense de atanır).</summary>
        static void ApplyIcon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/UI/AppIcon.png");
            if (icon == null) return;
            var cur = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            if (cur != null && cur.Length > 0 && cur[0] == icon) return;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            Debug.Log("[Kedi Şövalye] Uygulama simgesi atandı.");
        }
    }
}
