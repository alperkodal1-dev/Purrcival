# Yeni oturumda devam notları

Oyunun tamamı bu repodadır (Unity 6000.0.32f1, URP). Hikaye: `HIKAYE.md`, Unity kurulumu: `README.md`.

## Araçlar (`Tools/`)
- `compile-check/` — Unity açmadan derleme kontrolü: `cd Tools/compile-check && dotnet build` (0 Error beklenir).
- `blender/` — Tripo GLB → otomatik rig (Mixamo kemik adları) + UAL animasyon aktarımı → FBX (`auto_rig.py`, `retarget_char.py`; ejderhalar `nyx_rig.py`, `wyvern_rig.py`). Blender + numpy gerekir.
- `gltf/` — gltf-transform ile model küçültme / doku çıkarma.

## Bilgisayar kurulumu (30.11.2026'da tamamlandı)
- Repo: `C:\Users\halp2\Documents\GitHub\Purrcival` (GitHub: `alperkodal1-dev/Purrcival`, dal `main`).
- Kurulu: Unity 6000.0.32f1 (+ 6000.6.11f1), Unity Hub 4 (MSIX, Başlat menüsünden), Visual Studio 2026 (Unity iş yükü), .NET SDK 11, Node 26 (`Tools/gltf` paketleri kurulu), Python 3.12, Blender 5.3 (`C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`, numpy dahil), Git LFS, GitHub Desktop.
- GitHub CLI: `C:\Program Files\GitHub CLI\gh.exe` (PATH'te olmayabilir), `alperkodal1-dev` olarak girişli; `git push` komut satırından çalışıyor.
- **Eksik:** Unity Android modülü. Hub → Installs → 6000.0.32f1 → Add modules → Android Build Support + OpenJDK + Android SDK & NDK Tools. (Hub 4'te headless kurulum yok; Unity CLI kurulumu izin sisteminde engellendi.)

## Kurallar
- Tripo demo/topluluk modelleri kullanılmaz. Anahtar/şifre repoya girmez.
- Karakter FBX → `Assets/KediSovalye/Resources/Models/`, dokular `Models/Tex/` (çalışma anında uygulanır).
- Arka planlar `Resources/Backdrops/`, arena GLB'leri `Resources/Props/` (örnek: Chapter4 VolcanoArena).

## Son durum (oturum sonu)
- Aldric FBX Generic rig'e geçirildi (Humanoid bacakları bozuyordu). Kullanıcı Unity'de Aldric.fbx → Reimport + "Karakter Animasyonlarını Yenile" yapıp test edecek; düzelmediyse Blender'da yeniden retarget (`Tools/blender/retarget_char.py`).
- Portre kadrajı model boyuna göre otomatik; oyun kamerası yaklaştırıldı (pitch 48, mesafe 11.5).
- Bölüm Seç: editörde hepsi açık; cihazda sürüm yazısına 5 dokunuş. Hile `#if UNITY_EDITOR || DEVELOPMENT_BUILD` içinde, mağaza (release) derlemesine kendiliğinden girmez.
- Derleme kontrolü: `Tools/compile-check/CompileCheck.csproj` artık repoda; Library'deki gerçek URP/UI DLL'lerini kullanır (proje Unity'de bir kez açılmış olmalı).
- ElevenLabs kredisi bitti (6 kredi) → ses/müzik bekliyor (`Resources/Audio/{id}.mp3`, `music_{tema}` otomatik kullanılır).
- Görsel kalite: harita objeleri hâlâ prosedürel; köy için Tripo prompt listesi verilip objeler değiştirilecek.

## Sıradaki işler (sırayla)
1. **Aldric testi** (kullanıcı, Unity'de): Aldric.fbx → Reimport + "Karakter Animasyonlarını Yenile". Bacaklar bozuksa Blender'da `retarget_char.py` ile yeniden aktar.
2. **Android modülü** (kullanıcı, Hub'dan) → ardından Android testi.
3. **Köy + tapınak/kale objeleri:** Claude Tripo prompt listesi hazırlar → kullanıcı Tripo'da üretir → GLB'ler `Resources/Props/`'a, prosedürel objelerle değiştirilir.
4. Ses-müzik (ElevenLabs kredisi gelince).
5. Mağaza yayını.
- Tamamlananlar: boss arenaları (VillageGate/Temple/Mountain/Throne/Volcano), tüm bölümleri açan test hilesi.

## Boss arenaları (eklendi)
`ChapterBase.EnterArena(prop, backdrop, ışık)` arenayı (600,0,0)'da kurar, zemini ışınla ölçer, kahramanı kararmayla taşır; `AP()` arena içi konum, `LeaveArena()` geri döndürür.
- Bölüm 1 Gnasher → `VillageGate`, Bölüm 2 Muhafız → `TempleArena`, Aldric/Nyxmaw → `MountainArena`, Bölüm 3 Gnawrath → `ThroneArena`, Bölüm 4 → `VolcanoArena` (eski yöntem).
