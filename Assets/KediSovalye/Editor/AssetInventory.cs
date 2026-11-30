using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace KediSovalye.EditorTools
{
    /// <summary>
    /// Asset Store paketlerinin dosya listesini (sadece adlar, içerik değil) Tools/AssetStoreListe.txt'ye yazar.
    /// Böylece bulut oturumu hangi efekt/müzik/model olduğunu görüp koda bağlayabilir.
    /// </summary>
    [InitializeOnLoad]
    public static class AssetInventory
    {
        static AssetInventory() { EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) Write(false); }; }

        [MenuItem("Kedi Şövalye/Paket Listesini Çıkar")]
        public static void Dump() => Write(true);

        static void Write(bool reveal)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Asset Store paket listesi");
            var exts = new[] { ".prefab", ".wav", ".mp3", ".ogg", ".fbx", ".mat", ".png", ".tga", ".psd", ".jpg" };
            foreach (var dir in Directory.GetDirectories("Assets"))
            {
                var name = Path.GetFileName(dir);
                if (name == "KediSovalye") continue;
                sb.AppendLine("\n## " + name);
                var files = Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories)
                    .Where(f => exts.Contains(Path.GetExtension(f).ToLowerInvariant()))
                    .Select(f => f.Replace('\\', '/')).OrderBy(f => f).ToList();
                bool IsImg(string f) { var e = Path.GetExtension(f).ToLowerInvariant(); return e == ".png" || e == ".tga" || e == ".psd" || e == ".jpg"; }
                // Doku ve materyaller çok olabilir: sadece sayısını yaz
                int tex = files.Count(f => IsImg(f) || f.EndsWith(".mat"));
                if (tex > 0) sb.AppendLine($"(doku/materyal: {tex})");
                // Simge paketlerinde PNG adları önemli: yolunda "icon" ya da "Jewelry" geçenleri listele
                foreach (var f in files.Where(f => IsImg(f) && (f.ToLowerInvariant().Contains("icon") || f.Contains("Jewelry") || f.Contains("GUI") || f.ToLowerInvariant().Contains("ui kit"))))
                    sb.AppendLine(f);
                foreach (var f in files.Where(f => !(IsImg(f) || f.EndsWith(".mat"))))
                {
                    string extra = "";
                    if (f.EndsWith(".wav") || f.EndsWith(".mp3") || f.EndsWith(".ogg"))
                    {
                        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(f);
                        if (clip != null) extra = $"  [{clip.length:0.0} sn]";
                    }
                    sb.AppendLine(f + extra);
                }
            }
            // Packages altına kurulan Asset Store paketleri (com.unity.* hariç): sadece skybox/prefab adları
            foreach (var guid in AssetDatabase.FindAssets("t:Material"))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (!p.StartsWith("Packages/") || p.StartsWith("Packages/com.unity.")) continue;
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m != null && m.shader != null && m.shader.name.ToLowerInvariant().Contains("skybox")) sb.AppendLine("[skybox] " + p);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (p.StartsWith("Assets/KediSovalye")) continue;
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m != null && m.shader != null && m.shader.name.ToLowerInvariant().Contains("skybox")) sb.AppendLine("[skybox] " + p);
            }
            Directory.CreateDirectory("Tools");
            File.WriteAllText("Tools/AssetStoreListe.txt", sb.ToString());
            Debug.Log("[Kedi Şövalye] Paket listesi yazıldı: Tools/AssetStoreListe.txt → GitHub Desktop'ta sadece bu dosyayı commit + push et.");
            if (reveal) EditorUtility.RevealInFinder("Tools/AssetStoreListe.txt");
        }
    }
}
