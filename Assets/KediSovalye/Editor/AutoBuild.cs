using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace KediSovalye.EditorTools
{
    /// <summary>
    /// Otomatik test için Windows geliştirme build'i (komut satırı):
    /// Unity.exe -batchmode -quit -projectPath . -executeMethod KediSovalye.EditorTools.AutoBuild.Windows -logFile build.log
    /// Çıktı: Builds/Auto/Purrcival.exe  →  çalıştır: Purrcival.exe -autoplay -autoplayOut &lt;klasör&gt;
    /// </summary>
    public static class AutoBuild
    {
        /// <summary>Çıktı yolu: "-buildPath klasör" verilirse oraya (açık oyunun exe'si kilitliyken ayrı klasöre build), yoksa Builds/Auto.</summary>
        static string BuildPath()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-buildPath") return System.IO.Path.Combine(args[i + 1], "Purrcival.exe");
            return "Builds/Auto/Purrcival.exe";
        }

        [MenuItem("Kedi Şövalye/Test Build (Windows)")]
        public static void Windows()
        {
            if (UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urpA) ProjectSetup.AddHeroXRay(urpA);   // siluet özelliği
            PackLinker.BuildMenu();         // paket bağlantıları (yeni efekt anahtarları) build'e girsin
            CharacterImport.RebuildAll();   // animatör geçişleri (yumuşak/oturaklı) build'e güncel girsin
            AssetDatabase.SaveAssets();
            // İçe aktarma ayarı değişen dokular (ör. çim Read/Write) build'e yeni ayarla girsin
            foreach (var g in AssetDatabase.FindAssets("Grass t:Texture2D", new[] { "Assets/KediSovalye/Resources/Ground" }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(g), ImportAssetOptions.ForceUpdate);
            // Test için değişen ayarlar build sonrası geri alınır (projenin asıl ayarları değişmesin)
            var oldBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
            var oldMode = PlayerSettings.fullScreenMode; int oldW = PlayerSettings.defaultScreenWidth, oldH = PlayerSettings.defaultScreenHeight; bool oldRes = PlayerSettings.resizableWindow;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/KediSovalye/Scenes/Main.unity" },
                locationPathName = BuildPath(),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            };
            var rep = BuildPipeline.BuildPlayer(opts);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, oldBackend);
            PlayerSettings.fullScreenMode = oldMode; PlayerSettings.defaultScreenWidth = oldW; PlayerSettings.defaultScreenHeight = oldH; PlayerSettings.resizableWindow = oldRes;
            AssetDatabase.SaveAssets();
            Debug.Log("[AutoBuild] " + rep.summary.result + " errors=" + rep.summary.totalErrors);
            if (Application.isBatchMode) EditorApplication.Exit(rep.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
