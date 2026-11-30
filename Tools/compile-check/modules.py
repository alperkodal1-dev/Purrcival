# Derleme kontrolü için: projede KAPALI olan Unity modüllerinin DLL yollarını yazar (CompileCheck.csproj bunları çıkarır).
# Böylece Unity'de olmayan bir modül tipi (ör. TerrainCollider → terrainphysics) kullanılırsa kontrol de hata verir.
# Açık modüller = Packages/manifest.json'daki com.unity.modules.* + onların bağımlılıkları (BuiltInPackages/*/package.json).
import json, os, sys

root, managed, out = sys.argv[1], sys.argv[2], sys.argv[3]
builtin = os.path.normpath(os.path.join(managed, "..", "Resources", "PackageManager", "BuiltInPackages"))
manifest = json.load(open(os.path.join(root, "Packages", "manifest.json"), encoding="utf-8"))["dependencies"]

def deps(pkg):
    p = os.path.join(builtin, pkg, "package.json")
    if not os.path.exists(p): return {}
    return json.load(open(p, encoding="utf-8")).get("dependencies", {})

enabled, stack = set(), [k for k in manifest if k.startswith("com.unity.modules.")]
# Paketlerin (URP, uGUI...) modül bağımlılıkları da açılır
for k in manifest:
    if not k.startswith("com.unity.modules."):
        stack += [d for d in deps(k) if d.startswith("com.unity.modules.")]
while stack:
    m = stack.pop()
    if m in enabled: continue
    enabled.add(m)
    stack += [d for d in deps(m) if d.startswith("com.unity.modules.")]

all_mods = [d for d in os.listdir(builtin) if d.startswith("com.unity.modules.")]
dlls = {f.lower(): f for f in os.listdir(os.path.join(managed, "UnityEngine"))}
disabled = []
for m in all_mods:
    if m in enabled: continue
    name = "unityengine." + m[len("com.unity.modules."):] + "module.dll"
    if name in dlls: disabled.append(os.path.join(managed, "UnityEngine", dlls[name]))
with open(out, "w", encoding="utf-8") as f:
    f.write("\n".join(disabled))
print(f"[compile-check] kapalı modül: {len(disabled)}")
