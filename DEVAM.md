# Yeni oturumda devam notları

Oyunun tamamı bu repodadır (Unity 6000.0.32f1, URP). Hikaye: `HIKAYE.md`, Unity kurulumu: `README.md`.

## Araçlar (`Tools/`)
- `compile-check/` — Unity açmadan derleme kontrolü: `cd Tools/compile-check && dotnet build` (0 Error beklenir).
- `blender/` — Tripo GLB → otomatik rig (Mixamo kemik adları) + UAL animasyon aktarımı → FBX (`auto_rig.py`, `retarget_char.py`; ejderhalar `nyx_rig.py`, `wyvern_rig.py`). Blender + numpy gerekir.
- `gltf/` — gltf-transform ile model küçültme / doku çıkarma.

## Kurallar
- Tripo demo/topluluk modelleri kullanılmaz. Anahtar/şifre repoya girmez.
- Karakter FBX → `Assets/KediSovalye/Resources/Models/`, dokular `Models/Tex/` (çalışma anında uygulanır).
- Arka planlar `Resources/Backdrops/`, arena GLB'leri `Resources/Props/` (örnek: Chapter4 VolcanoArena).

## Sıradaki işler
- Tripo arenaları: dağ zirvesi, ay tapınağı avlusu, köy kuzey kapısı, Gnawrath taht salonu → ilgili boss bölümlerine yerleştir.
- Test için tüm bölümleri açan hile; tapınak/kale prop'ları; ses-müzik; Android testi; mağaza yayını.

## Boss arenaları (eklendi)
`ChapterBase.EnterArena(prop, backdrop, ışık)` arenayı (600,0,0)'da kurar, zemini ışınla ölçer, kahramanı kararmayla taşır; `AP()` arena içi konum, `LeaveArena()` geri döndürür.
- Bölüm 1 Gnasher → `VillageGate`, Bölüm 2 Muhafız → `TempleArena`, Aldric/Nyxmaw → `MountainArena`, Bölüm 3 Gnawrath → `ThroneArena`, Bölüm 4 → `VolcanoArena` (eski yöntem).
