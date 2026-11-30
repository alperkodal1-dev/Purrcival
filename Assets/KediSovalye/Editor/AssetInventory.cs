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
    public static class AssetInventory
    {
        [MenuItem("Kedi Şövalye/Paket Listesini Çıkar")]
        public static void Dump()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Asset Store paket listesi (" + System.DateTime.Now + ")");
            var exts = new[] { ".prefab", ".wav", ".mp3", ".ogg", ".fbx", ".mat", ".png", ".tga" };
            foreach (var dir in Directory.GetDirectories("Assets"))
            {
                var name = Path.GetFileName(dir);
                if (name == "KediSovalye") continue;
                sb.AppendLine("\n## " + name);
                var files = Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories)
                    .Where(f => exts.Contains(Path.GetExtension(f).ToLowerInvariant()))
                    .Select(f => f.Replace('\\', '/')).OrderBy(f => f).ToList();
                // Doku ve materyaller çok olabilir: sadece sayısını yaz
                int tex = files.Count(f => f.EndsWith(".png") || f.EndsWith(".tga") || f.EndsWith(".mat"));
                if (tex > 0) sb.AppendLine($"(doku/materyal: {tex})");
                // Simge paketlerinde PNG adları önemli: yolunda "icon" ya da "Jewelry" geçenleri listele
                foreach (var f in files.Where(f => f.EndsWith(".png") && (f.ToLowerInvariant().Contains("icon") || f.Contains("Jewelry"))))
                    sb.AppendLine(f);
                foreach (var f in files.Where(f => !(f.EndsWith(".png") || f.EndsWith(".tga") || f.EndsWith(".mat"))))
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
            Directory.CreateDirectory("Tools");
            File.WriteAllText("Tools/AssetStoreListe.txt", sb.ToString());
            Debug.Log("[Kedi Şövalye] Paket listesi yazıldı: Tools/AssetStoreListe.txt → GitHub Desktop'ta sadece bu dosyayı commit + push et.");
            EditorUtility.RevealInFinder("Tools/AssetStoreListe.txt");
        }
    }
}
