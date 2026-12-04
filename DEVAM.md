# Yeni oturumda devam notları

Oyunun tamamı bu repodadır (Unity 6000.0.32f1, URP). Hikaye: `HIKAYE.md`, Unity kurulumu: `README.md`.

## Araçlar (`Tools/`)
- `compile-check/` — Unity açmadan derleme kontrolü: `cd Tools/compile-check && dotnet build` (0 Error beklenir).
- `blender/` — Tripo GLB → otomatik rig (Mixamo kemik adları) + UAL animasyon aktarımı → FBX (`auto_rig.py`, `retarget_char.py`; ejderhalar `nyx_rig.py`, `wyvern_rig.py`). Blender + numpy gerekir.
- `gltf/` — gltf-transform ile model küçültme / doku çıkarma. Tripo prop: `node Tools/gltf/prop.mjs <indirilen.glb> <Ad> <hedefÜçgen> [dokuBoyu]`.
- `compile-check` artık sadece manifest'te açık Unity modüllerini görür (`modules.py`); Unity'de derlenmeyecek kod burada da hata verir.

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

## 30.11.2026 ikinci oturum
- **Animasyonlar onarıldı:** UAL (T-poz) → karakter aktarımındaki rest-poz farkı yürüyüşü kambur/çarpık yapıyordu. `Tools/blender/fix_rest_mismatch.py` 8 karakteri düzeltti (Aldric `tam=1` ile gövde/boyun/omuz dahil; diğerleri sadece uzuvlar, anatomik farklar korunur). UAL kaynağı: OpenGameArt `universal_animation_librarystandard.zip` (CC0) → `Godot/AnimationLibrary_Godot_Standard.glb`. Tüm karakterler artık Generic import.
- **Oyun İngilizce:** tüm oyun içi metinler çevrildi (editör menüleri Türkçe). Çoklu dil sonraki iş: İngilizce metinler anahtar olarak kullanılıp tablo ile çevrilebilir.
- **Ana menü:** sadece Story Mode (kaldığı yerden devam, `SaveSystem.HasProgress`) + Settings (ana menüden açılınca "Restart Story"). Bölüm seçimi sadece geliştirici için (sürüm yazısına 5 dokunuş, editör/Development Build).
- **Ana menü sahnesi (giriş sinematiği kaldırıldı):** oyun doğrudan menüyle açılır. Tripo `TitleDiorama` (ay tapınağı, `GameManager.FitDiorama` ışınla ay taşını kameranın karşısına döndürür, meydanı zemine oturtur). Yakın çekim: Purrcival ayakta, pelerini Unity Cloth ile rüzgârda (`TitleCape`); Aldric **ayakta** (`StoicPose`), kızıl gözlü (`TitleKnight`; `kneel=true` ile diz çökmüş `Kneel` klibi de var, `Tools/blender/pose_kneel.py`). Ay ışığı teması `LevelBuilder.TitleNight`. Menü solda tek sütun, `UI.TitleAnim`. Cloth + Terrain modülleri manifest'te.
- **Prompt listesi:** `TRIPO_PROMPTLAR.md` (Tripo objeleri + zemin dokuları). Zemin dokuları gelince `LevelBuilder.Ground` tileable doku + patika maskesi ile yeniden yazılacak.
- **Dokulu zemin:** `LevelBuilder.TiledGround`: `Resources/Ground/{Bölge}_Grass|_Floor|_Rock|_Ground`, `_Path`, `_Dirt` varsa Unity Terrain (URP Terrain/Lit, `KS_TerrainLit` materyali) ile tekrar eden dokular + gürültülü yol maskesi; yoksa eski prosedürel doku. Terrain modülü `Packages/manifest.json`'a eklendi.
- **Zemin dokuları üretildi:** `Tools/blender/ground_textures.py` (Blender + numpy; periyodik gürültü + Voronoi) 11 dikişsiz doku → `Resources/Ground`. Canva görsel kredisi bitmişti. Yeniden üretmek: `blender -b --python Tools/blender/ground_textures.py -- <klasör> Village Forest Castle Mountain Volcano`.
- **Tripo prop işleme:** `node Tools/gltf/prop.mjs <indirilen.glb> <Ad> <hedefÜçgen> [dokuBoyu]` → sadeleştirir (meshoptimizer), metal/pürüzlülük dokusunu atar, dokuları 1024'e indirir; `Resources/Props/{Ad}.glb` + `Models/Tex/{Ad}_Base|_Normal`. İşlenenler: Barrel, House, Crate, Rock, Pine, Tree, TitleDiorama.
- **Tripo kancaları:** `Props.Fit` (hedef boya ölçekler, zemine oturtur), `Segmented` (çit/duvar), `Scatter`/`PathEdges` (bölge dekoru, `LevelBuilder.DecorateLast` ile bölüm kurulduktan sonra). Liste: `TRIPO_PROMPTLAR.md`.

- **Sallanan çim:** `LevelBuilder.AddGrass` (Terrain detayı, `Ground/GrassBlades|GrassFlowers.png`), yollara/engellere girmez; tema `grassDensity`. Dokulu zeminde eski koddan çim külahı/çiçek çizilmez.
- **Renk ayarı:** her temada `grade/saturation/contrast/exposure/splitShadows/splitHighlights` → `PostFX.SetTheme`. Karanlık bölgelerde `heroLight` (kahramanı takip eden ışık).
- **Bölüm 4 baştan kuruldu:** VolcanoArena modeli kullanılmıyor (zemini karanlık/görünmez bırakıyordu). Dokulu Terrain (açık tonlu `Volcano_Ground/_Path`), Tripo kaya halkası (güneyde giriş), parlayan lav çatlakları + közler, 6 lav ışığı, ortada mor mühür. Unity'de doğrulanmadı.
- **Geliştirici bölüm seçimi** (sürüm yazısına 5 dokunuş) artık kaydı değiştirmez (`GameManager.devRun`).
- Kahraman çerçevesi (HUD) %70 (`UI.HeroFrameScale`).
- **Aldric kılıcı:** iki elle tutuş (`TwoHandedGrip`, sol kol iki kemikli IK `IK.TwoBone`, `SwordGrip.cs`); dövüş dışında sırtta (oynanabilir Aldric `backCarry`, müttefik `ArslanAI.UpdateSheath`). Giriş ekranında ayakta, kılıç önünde ucu yere saplı, iki eli kabzada (`TitleKnight.PlantSword`). Unity'de doğrulanmadı.
- **Unity 6000.6 uyarısı:** proje bir kez 6000.6 ile açılmış, manifest'i bozmuştu (düzeltildi). `Assets/UniversalRenderPipelineGlobalSettings.asset` ve `Assets/DefaultVolumeProfile.asset` hâlâ 6000.6'dan (repoda değil, "Missing types" uyarısı) → silinip Unity'nin yeniden oluşturması gerekebilir. Projeyi hep **6000.0.32f1** ile aç.
- Editör kaydı test sırasında Bölüm IV'te kalmıştı: Settings → Restart Story.

## Sıradaki işler (sırayla)
0. **Kullanıcı testi:** (Bölüm 4 artık güzel, kullanıcı onayladı.) Bölüm 4 aydınlık mı, karakter görünüyor mu? Giriş ekranında Aldric ayakta mı, kırmızılık sadece gözlerde mi? Karakter barı boyutu uygun mu? (Kullanıcıya göre Bölüm 1-3 ve ara bölüm düzgün, Bölüm 2 referans.)
   - Bölüm 4 hâlâ karanlıksa: F12 ile ekran görüntüsü + ışık/PostFX raporu kaydeden teşhis aracı ekle.
2. **Android modülü** (kullanıcı, Hub'dan) → ardından Android testi.
3. **Tripo:** kullanıcı kredi az olduğu için sadece gerekli modeller (`TRIPO_PROMPTLAR.md`). İndirilen GLB'ler `prop.mjs` ile işlenir. Kalanlar: `Brazier`, `CageTrap`, `Throne` elle yerleştirilecek.
4. ~~Çoklu dil~~ YAPILDI: `Core/Loc.cs` + `Resources/Lang/tr.txt` (İngilizce<TAB>Türkçe). Settings → Language düğmesi; ilk açılışta sistem dili Türkçe ise Türkçe. Metinler `UISkin.Label`, `.text =` atamaları, diyalog, görev, toast ve yüzen yazılarda çevrilir. Yeni metin eklenince tr.txt'ye satır ekle; yeni dil için `{kod}.txt` + `Loc.Languages`. Unity'de doğrulanmadı.
5. Ses-müzik: CC0 paketlerden eklendi (`Resources/Audio`, kaynaklar `LICENSE_AUDIO.txt`): swing, spin, magic, summon, click, coin, gate, roar, equip + müzik title/village/temple/boss. Kalan prosedürel: hit, slam, levelup, heal, chest, wrong, correct, die, crit. Asset Store paketleri (RPG Essentials SFX, 25 Fantasy RPG Tracks) kullanıcı import ederse onlarla değiştirilebilir.
6. Mağaza yayını.
- Tamamlananlar: boss arenaları (VillageGate/Temple/Mountain/Throne/Volcano), tüm bölümleri açan test hilesi.

## Asset Store paketleri (kullanıcının PC'sinde, repoda değil)
- `.gitignore`: Assets altında sadece KediSovalye repoya girer. Paket listesi: `Tools/AssetStoreListe.txt` (Unity: Kedi Şövalye → Paket Listesini Çıkar).
- Kurulu: Free Music 01 (33 döngü), Leohpaz RPG_Essentials_Free (48 SFX), Hovl Studio Magic effects pack (79 prefab).
- `Editor/PackLinker.cs` seçim tabloları → `Resources/PackLinks.asset` (yerel, gitignore). Editör açılınca kendiliğinden; menü: Kedi Şövalye → Paketleri Bağla. Öncelik: paket > Resources/Audio (CC0) > prosedürel.
- Müzik temaları: title, village, temple, puzzle, mountain (Aldric), castle (B3), eclipse (B4), boss, final (B4 boss), ending, farewell, gameover.
- Efektler `PackFx.Spawn(key,...)`: heal_aura/heal_circle, levelup, summon(+circle), crit_hit, fire_nova, spin, dash, boss_enter, loot. Hovl URP'de pembe çıkarsa materyal shader'ı URP/Particles'a çevrilmeli.

## Kullanıcı kararları (30.11 akşam)
- Paket ses efektleri, eklenen CC0 SFX, ayak sesleri, paket büyü efektleri ve paket gökyüzü KAPALI (`PackLinks.UseSounds/UseEffects/UseSkies = false`): "saçma/kötü/pembe". Oyunun kendi ses/efektleri + kendi gökyüzü (`KS_Sky`, Skybox/Procedural) kullanılır.
- Müzik: `AudioFX` sakin ↔ savaş geçişi. Bölüm teması `calm_{tema}` (huzurlu), yakında saldırıya geçmiş düşman varsa `fight`; boss/final/title sabit. Parçalar Free Music 01 (PackLinker tablosu), yoksa Resources/Audio CC0.
- Açık kalan paketler: müzik, eşya simgeleri, Trees Package Lite (materyaller URP'ye otomatik çevrilir).

## 30.11 gece eklenenler (Unity'de doğrulanmadı)
- Savaş müziği bölüme özel `fight_{tema}` (Underground / Intro Ominous / Castle Dungeon), giriş `title` = Intro Adventurous.
- Seçili gerçek sesler açık (`PackLinks.AllowedSounds`): swing, hit(saplama), crit, die, claw/bite (düşman), menü vb.
- Düşman saldırı/ölüm efektleri, saplama kıvılcımı (Fx.Burst).
- Bölüm 1: Gnawrath zehir şişesi → `World/PoisonField.cs` ana yolu keser; bölüm sonlarında `ChapterBase.BossTeaser` (Muhafız, Shadewing, Gnawrath, Nyxmaw).
- Görünür ekipman `Characters/GearVisuals.cs`: h_horned→Gear_Helm (Head), a_oath→Gear_Armor (Spine2), b_moonstride→Gear_BootL/R (ayaklar). Boy/ofset/yön tabloda; kullanıcı fotoğrafına göre ayarlanacak. Test: geliştirici bölüm seçiminde "Test: Legendary Gear".
- Arayüz: GUI Fantasy Kit (pop-up-window-01, button-1, inventory-slot-medium) `UISkin` Panel/PanelLight/Slot.

## 30.11 son eklenenler
- Çanta Warcraft tarzı (`UI.ShowInventoryArt`): sol Miğfer/Kolye/Zırh, sağ Yüzük/Çizme/Kalıntı, silah ortada altta; tam boy 3D önizleme (`PortraitStudio.heroFullRT`) ekipmanla; tek dokunuş bilgi kartı + Kuşan/Çıkar, ✓ kuşanılı, ▲/▼ karşılaştırma (`Gear.Compare/DiffLine`), sürükle-bırak (`UI/ItemDrag.cs`).
- Görünür ekipman boyutları büyütüldü (`GearVisuals` tablosu); kullanıcı fotoğrafına göre ince ayar bekliyor.
- Fare kahkahaları + replikler (`Gameplay/Barks.cs`, `Resources/Audio/rat_laugh1-5`); şövalye yetenek replikleri yazı (seslendirme `Resources/Audio/vo_{yetenek}.ogg` eklenince çalar).
- Bölüm 3 aydınlatıldı; görüntü kalitesi (`PostFX.ApplyQuality`): masaüstünde %100 çözünürlük, 4x MSAA + SMAA, 4 gölge kademesi, anizotropik.
- Sıradaki: kullanıcı testi (çanta/ekipman fotoğrafı), Android, seslendirme, mağaza.

## Bilgisayardaki oturuma devir (30.11 gece)
- Bulut oturumu son olarak giriş ekranı gökyüzünü ekledi: `Resources/Backdrops/TitleSky.jpg` (kullanıcının verdiği çizim, üst %47), `TitleScenery.Build` bunu kameranın arkasına dev pano olarak koyar (Sprites/Default, sis etkilemez); yoksa eski prosedürel gökyüzü. Unity'de doğrulanmadı: pano boyu/yüksekliği (hgt=150, alt kenar y=-14, z=150) ekrana göre ayarlanmalı.
- Bilgisayardaki oturumun yapacağı: giriş ekranını kontrol et (gökyüzü panosu), sonra bölümleri sırayla oynayıp hataları düzelt (B1 zehir + batı geçidi, bölüm sonu çıkışları, boss teaser'ları, Nyxmaw Cehennem Girdabı, final sinematiği, çanta, ekipman görünümü).

## Gece çalışması (1.12)
- Mağaza: `MAGAZA.md` (TR/EN açıklamalar, kategori, görsel listesi), `docs/privacy.html` (gizlilik politikası; GitHub Pages ile yayınlanabilir).
- Player ayarları 1.0.0, Android 7.0+ (API 24), hedef API otomatik, iOS IL2CPP; `Resources/UI/AppIcon.png` konursa simge otomatik.
- Görsel: SSAO (editörde otomatik eklenir), 4096 yumuşak gölge, ara sahnede DOF, bölge atmosfer parçacıkları.
- Nyxmaw Cehennem Girdabı; boss ganimeti yana fırlar; final Warcraft tarzı sinematik; bölüm sonu çıkışları (Doors/Portal/Crumble/Bridge); B1 zehir tam engel + batı geçidi.
- Portre: kafa kemiğine hizalı; giriş ekranı ayak hizalama (`GameManager.SnapFeetLater`).
- Müzik: epik orkestral paket (Free Epic Fantasy Music Pack, kullanıcının hesabında, henüz import edilmedi) `PackLinker.LinkEpicMusic` ile giriş/boss/final'e otomatik bağlanır; yoksa giriş = Resources/Audio/music_title (orkestral).
- **Uygulama simgesi yapıldı:** `Tools/blender/app_icon.py` (Purrcival modelinden Eevee yakın plan + hilal + gece göğü) → `Resources/UI/AppIcon.png` (1024, her editör açılışında atanır `ProjectSetup.ApplyIcon`), Play Store kopyası `docs/store/icon_512.png`.
- **Giriş ekranı yeniden tasarlandı:** iki karakter de Blender'da hazırlanan `TitleStand` klibini oynar (`Tools/blender/title_stand.py aldric|cat`; kalça sabit → ayaklar kaymaz, sadece gövde nefes alır). Aldric: iki eli önünde kabzada, kılıç iki elin ortasına konup ucu yere değecek şekilde ölçeklenir (IK yok). Purrcival: kılıç sırtta, sağlam duruş, pelerin Cloth. Story Mode → `TitleKnight/TitleCape.Action`: poz biter, kılıçlar ele, saldırı savuruşu + parıltı + sert rüzgâr, kamera yaklaşır, kararır, bölüm başlar (`GameManager.StoryIntroCo`). İlerleme varsa menüde **New Game** (onaylı, Bölüm I). Bölüm başında kamera mesafesi sıfırlanır (`CameraRig.DefaultDistance`).
- Çanta: HUD'daki Bag düğmesine tekrar basınca kapanır (`UI.BagToggle`).
- **Görev yönlendirici** (`ChapterBase.LateUpdate`): kahramanın etrafında hedefe dönen altın ok; hedef `WaitReach` noktası, alınacak eşya (artık ışık sütunu da var) ya da `Fight` sırasında en yakın kalan düşman (12 m'den uzaksa). Bölüm 1 fare temizleme artık `Fight` kullanır.
- Eksik: tanıtım görseli + ekran görüntüleri, Android testi, seslendirme, Google Play hesabı.

## Ganimet ve ekipman (eklendi)
- `Gameplay/Loot.cs`: 20 ekipman (`Gear`: Miğfer/Zırh/Kolye/Yüzük, nadirlik + `tier` = en erken bölüm), 5 ganimet kılıcı (`SwordDef.droppable/dropTier`: Gnawbone Cleaver, Captain's Cutlass, Thornwood Saber, Shadowfang, Emberheart).
- Düşme: boss %100 (+ikinci eşya şansı; bölüm 2+ destansı ve üstü), elit %40, sıradan %4; sahip olunmayanlardan seçilir. `LootDrop`: nadirlik renginde ışık sütunu, yaklaşınca toplanır.
- Statlar `Hero.RecalcStats` (can, zırh, hasar%, kritik, hız%, mana, can çalma). Kayıt: `gear`, `equippedGear`.
- Çanta: önizleme altında 4 ekipman yuvası (dokun = çıkar), ızgara 12'lik sayfalar, ilk dokunuş bilgi / ikinci kuşan. Unity'de doğrulanmadı.

## Boss arenaları (eklendi)
`ChapterBase.EnterArena(prop, backdrop, ışık)` arenayı (600,0,0)'da kurar, zemini ışınla ölçer, kahramanı kararmayla taşır; `AP()` arena içi konum, `LeaveArena()` geri döndürür.
- Bölüm 1 Gnasher → `VillageGate`, Bölüm 2 Muhafız → `TempleArena`, Aldric/Nyxmaw → `MountainArena`, Bölüm 3 Gnawrath → `ThroneArena`, Bölüm 4 → `VolcanoArena` kullanılmıyor (Bölüm 4 kendi sahnesinde).

## Gece QA (1.12, bilgisayardaki oturum)
- **Otomatik test:** `Editor/AutoBuild.cs` (menü Kedi Şövalye → Test Build (Windows) ya da `Unity.exe -batchmode -quit -projectPath . -executeMethod KediSovalye.EditorTools.AutoBuild.Windows -logFile Builds/build.log`) → `Builds/Auto/Purrcival.exe`. `Purrcival.exe -autoplay -autoplayOut <klasör> [-autoplayFrom N] [-autoplayChapterTime S]`: `Core/AutoPlay.cs` botu bütün bölümleri oynar, ekran görüntüsü (kendi PNG yazıcısı; ScreenCapture/ImageConversion modülleri kapalı — imageconversion açılınca glTFast derlenmiyor) ve hata kaydı (`log.txt`) bırakır.
- **Geliştirici kısayolları** (editör/dev build): F2 ana menüde bölüm seçimi, F9 30 m içindeki düşmanları öldürür, Esc diyaloğu atlar. Unity tercihi: Asset Pipeline → Auto Refresh = Enabled Outside Playmode (oyun sırasında kod derlenip oyunu bozmasın).
- **Skip** artık peş peşe gelen konuşma bloklarını da atlar (6 sn pencere). Boş görev kutusu gizli.
- **Kamera:** kahramanı kapatan ağaç/çatı/kaya gizlenir, gölgesi kalır (`CameraRig.UpdateOccluders`, döndürülmüş yerel kutu testi).
- **Harita kenarı:** Terrain oynanış alanından 26 m taşar (`LevelBuilder.GroundMargin`, çim de); `TreeBorder` dışına iki sıra orman. Düz sarı boşluk görünmez.
- **Arena hatası düzeltildi:** arenaya girince `World.Bounds` köy haritasında kalıyordu → kahraman yürüyünce köye geri ışınlanıyor, boss görünmüyordu. Artık sınır arenaya taşınır, `LeaveArena` geri alır. Tabanı olmayan arena (VillageGate sadece çit halkası) için dokulu zemin + çim (`LevelBuilder.ArenaGround`) ve ufka uzanan düz zemin.
- B1 batı yolu `WaitReachPath` (ileri noktaya kestirme yapılırsa öncekiler sayılır). Zehir birikintileri daha parlak. Bölüm sonu kaideye varınca eşya kendiliğinden yerleşir. Boss bitince bölüm müziğine dönülür.
- **Bot sonuçları (1.12 sabah):** bütün oyun (I → II → Ara Bölüm → III → IV → final) botla baştan sona hatasız tamamlandı (`Builds/run6`, ~11 dk). Bot bulmacaları çözemez; takılınca `ChapterBase.DevSkipPuzzle` çağırır (B2 tablet/rün/meşale).
- Bulunup düzeltilenler: çim dokuları build'de okunamıyordu (Read/Write), arena modellerinin dokuları hiç çıkarılmamıştı (`Models/Tex/*Arena_Base|_Normal`, `VillageGate_*`), tapınak/taht arenası 45–46 ölçek + halka 16 (60'ta zemin kabartmaları devleşiyordu), arenaların altına dokulu zemin (boşluklardan düz renk görünmesin), ara bölüm sonunda ölü genç Aldric ile "Yemin Közü" adımı kaldırıldı, portre değişiminde eski model kadrajlanıyordu (Aldric'te pelerin, Purrcival'da siyah portre), giriş ekranı çizim gökyüzü (skybox sonrası çizim, harabeler kırpıldı), sonuç ekranı + "LEVEL n!" / "+n gold" / "Immune!" çevirileri, B2 sunak kılıcı ve B3 kral kovalamacasına yön oku.
- 6000.6'dan kalan `Assets/UniversalRenderPipelineGlobalSettings.asset` + `DefaultVolumeProfile.asset` build'i durduruyordu; silindi (Unity yeniden üretir). Yedek: yoktu repoda.
- Kale (B3) sakin müziği artık sentezlenmiş karanlık ambient (`Tools/audio/dark_ambient.py`), eski orkestral parça `AudioArchive/`.
- Kalan: Android testi, ses/müzik ince ayarı, mağaza görselleri; B2 tablet tekrar okunabiliyor (bilerek).

## 1.12 sabah (son oturum sonu)
- **Gnasher arenası** artık koddan köy meydanı (`LevelBuilder.VillageSquareArena`, `EnterArena("VillageSquare", ..., 60, 15)`): taş döşeli yuvarlak meydan (`ArenaGround(plazaR)`), evler, kuzey kapı kuleleri, meşaleler, mor fare sancakları, fıçı/sandık, kuyu, kedi heykeli, arkada orman. VillageGate kullanılmıyor.
- **Gnasher yetenekleri sabit sıra:** evre 1 Hücum→Yer Sarsma→Hücum→Üçlü Darbe, evre 2 (asker çağırınca) Hücum→Üçlü→Sarsma.
- **Boss zorluk basamağı** (`BossAI.Tier`): Gnasher 0, Muhafız 1, Shadewing 2, Gnawrath 3, Nyxmaw 4 → can +%12, hasar +%10 / basamak, yetenek aralığı −%7, öfke eşiği +%3. Ara bölüm Nyxmaw'ı `skipTier`.
- **Boss diyalogları** (`BossAI.PhaseLines/EnrageLines/DefeatLines`, `PhaseTalk`); yeni konuşmacılar `gnasher`, `guardian`, `shadewing` (portreli).
- **Fare Kral** yarı canda `PoisonFlee`: zehir şişesi (yeşil uyarı) → sersemletme 2.2 sn + zehir 4 sn, duman bombasıyla kaçış + 2 muhafız. Kahraman artık `stunTime`'a uyuyor.
- **Bölüm sonu ara sahnesi** (`ChapterBase.Outro`, `OutroLines`): B1, B2, Ara Bölüm, B3. Kamera kahraman etrafında döner, anlatım, sonra sonuç paneli.
- **Ganimet:** yerde sadece eşya simgesi (PackLinks ikonu, yoksa küçük model); simgeye dokununca alınır + kuşanılır, üstünden yürününce çantaya girer (`LootDrop.Pick(equip)`).
- **Kamera gizleme** sadece ağaçlar (`Props.Foliage`); evler artık kaybolmaz.
- **Corrupted Guardian:** Tripo promptu `TRIPO_PROMPTLAR.md` sonunda; `Resources/Models/Guardian.fbx` gelince `Models.Guardian` otomatik kullanır.
- **Doğrulanmadı:** bu son grup Unity/bot ile test edilmedi (Unity açıktı). Yeni oturumda: Unity kapalıyken `AutoBuild` + `Purrcival.exe -autoplay` ile tüm oyunu koştur, ekran görüntülerine bak (B1 meydan, boss diyalogları, Fare Kral zehri, ara sahneler, ganimet simgeleri).
- **Muhafız arenası** artık koddan Ay Tapınağı avlusu (`LevelBuilder.MoonTempleArena`, `EnterArena("MoonTemple", ..., 60, 15)`): yosunlu taş meydan, parlayan hilal mühür + mor bozulma çatlakları, kırık sütun halkası, yıkık duvarlar, mavi alevli mangallar, mor kristaller, sunak + iki kedi heykeli. TempleArena kullanılmıyor.
- **Muhafız Yer Sarsıntısı:** 7.5 m alan, 5 sn geri sayım, sonunda alanda kalan ölür (Ay Adımı ile kurtulunur); her 4. yetenek, 2. evrede her 3.
- Bu iki madde de oyunda denenmedi.

## 1.12 sabah — son eklenenler (hiçbiri oyunda denenmedi)
- **Corrupted Guardian modeli** (kullanıcının Tripo GLB'si) → `Resources/Models/Guardian.fbx` + `Models/Tex/Guardian_Base|_Normal.jpg`. İskelet: `Tools/blender/auto_rig.py` artık animasyon kaynağı olarak Mixamo adlı FBX de alır (Aldric.fbx klipleri: Idle, Run, Attack, Cast, Hit, Death). Komut: `blender -b --python Tools/blender/auto_rig.py -- <glb> Assets/KediSovalye/Resources/Models/Aldric.fbx <Guardian.fbx> <önizleme> "Idle=Armature|Armature|Idle:0.8,Run=...:0.8,Attack=...:0.85,Cast=...,Hit=...,Death=..."`. Unity'de: import sonrası `Kedi Şövalye → Karakter Animasyonlarını Yenile` gerekebilir; boy 5.2 m (`Models.Guardian`).
- **B1 boss girişi:** meydanda Kral bekler, konuşur, zehir şişesiyle kahramanı sersemletir, Gnasher'ı çağırıp duman bombasıyla kaçar; Gnasher konuşur, dövüş kahraman 1.5 sn sersemken başlar.
- **Gnasher'a özel yetenek:** Zehir Şişesi Yağmuru (3 şişe, evre 2'de 5), düştüğü yerde 6 sn zehir gölcüğü (`PoisonPuddle`). Sabit sıra: evre 1 Hücum→Sarsma→Zehir→Hücum→Üçlü, evre 2 Hücum→Zehir→Üçlü→Sarsma→Zehir.
- **Gnasher arenası zehir temalı:** kaynayan yeşil kazanlar, iksir tezgâhları (renkli şişeler), devrilmiş zehir fıçıları + birikintiler, yeşil sis.

## SIRADAKİ (kullanıcı istedi, başlanmadı)
- **Ganimet ve çanta (WoW tarzı):** yere düşen eşya RPG eşya simgesi olarak görünsün; çantada her eşyanın yerleşeceği yuva belli olsun; ilk ganimette oyuncuya yerleştirmeyi gösteren rehber (ok + vurgu); çanta arayüzü daha sade, daha küçük simgeler, World of Warcraft tarzı karakter/ekipman sayfası (solda/sağda yuvalar, ortada karakter, altta çanta ızgarası). İlgili kod: `UI.ShowInventoryArt`, `LootDrop`, `Gear`, `PackLinks.Icon`.
- Unity kapalıyken botla tüm oyunu doğrula (`AutoBuild` + `Purrcival.exe -autoplay`).

## 1.12 — WoW tarzı çanta/ganimet (yapıldı, oyunda denenmedi)
- `UI/CharacterSheet.cs` (`UI` artık partial): solda karakter sayfası (Miğfer/Kolye/Zırh sol, Yüzük/Çizme/Kalıntı sağ, Silah altta, ortada 3D kahraman, statlar), sağda 5x4 küçük simgeli çanta ızgarası + bilgi kartı. Kuşanılan eşya çantada durmaz. Eşya seçilince/sürüklenince gideceği yuva yeşil parlar (`SlotGlow`). Eski `ShowInventoryArt` kodu duruyor ama kullanılmıyor.
- `UI/ItemIcons.cs`: paket simgesi yoksa koddan WoW tarzı simge (nadirlik çerçevesi + yuva silueti); boş yuvalarda soluk siluet. Yerdeki ganimet de artık hep bu simge.
- İlk ganimet rehberi (`SaveData.lootTutorialDone`): HUD Bag düğmesi nabız atar, çantada yeni eşyanın üstünde zıplayan ok + hedef yuva parlar; kuşanınca biter.

## 1.12 öğle — kullanıcı testine verildi (hiçbiri oyunda denenmedi)
- Ara sahneler: `GameManager.Cutscene` artık sinema bantlarını da açar; `ChapterBase.CinematicSay(focus, dist, lines)`. Muhafız avlunun kuzey kapısında belirir → sinematik diyalog.
- Sakin müzikler CC0 akustik/ambient (Meadow Thoughts, Forest Ambience, Rising Moon, Dark Shrine Loop, Lament for a Warrior's Soul); eskiler `AudioArchive/`. Gnasher boss müziği aynı.
- Ganimet azaltıldı: Bölüm I en fazla 2 silah, bölüm başı sınır 3/4; efsanevi sadece bosstan, en fazla 2. Destansı/efsanevi ekipman takıldığı kemikte parlar (`GearVisuals.Aura`).
- WoW tarzı HUD: sol üst birim çerçevesi + Çanta/menü, sağda mini harita + altın/iksir + görev takipçisi, altta ortada eylem çubuğu, sağ altta saldırı, etkileşim şeridi çubuğun üstünde.
- Gnasher arenası: kullanıcının Tripo GLB'si `Resources/Props/GnasherArena.glb` (ölçek 48, halka 15 — tahmini, ekranda kontrol edilmeli).
- "Free Epic Fantasy Music Pack" aslında Free Music 01 ile aynı içerik çıktı.

## 1.12 öğleden sonra (kullanıcı işteyken, bot doğrulamalı)
- Son tam bot koşusu (`Builds/run14`): I → II → Ara → III → IV + final kutlaması hatasız bitti (~13 dk).
- Eklenenler: Nyxmaw ölüm sinematiği + Pawhaven kutlaması (`Chapter4.Celebration`), Muhafız omuz üstü çekim (`CameraRig.Shot`), Aldric kutsal büyüyle barikatı açar ve köprüde nöbet tutar, zehirli dere + Tripo köprüleri (`World/PoisonCreek.cs`), sersemleme → bayılma → meydanda uyanma.
- Arayüz: WoW boss çerçevesi, bildirim şeridi, görev takipçisi, mini harita çerçevesi, altın/iksir simgeleri, çanta WoW ipucu, efsanevi kalıntı penceresi, diyalog (Alegreya yazı tipi).
- Oynanış: ganimet sadece bosstan, bölüm başına 1 efsanevi (boss sandığı `Gameplay/BossChest.cs`); yetenekler seviyeyle (E3, C5, R9, T13), bölüm başı en düşük seviye, XP x1.6; Aldric ağır şövalye (`HeavyKnight`).
- Objeler kaybolmaz (kamera gizleme kapalı); `World/Solidify.cs` katı objelere otomatik engel, kamera içine girmez.
- Bilinen: bot B1 başında çitler yüzünden 25 sn takılıyor (oyuncu için sorun değil), B2 bulmacaları botla atlanıyor. Kutlamadaki köylüler şövalye modeli (ayrı köylü modeli yok). Ay Taşı kristali basit.
- Build notu: yeni .cs dosyası eklenince batchmode build ilk seferde yeni dosyayı görmeyebilir → ikinci kez build.

## 1.12 akşam — SON DURUM (yeni oturum buradan devam etsin)
**Warcraft 3 mekanikleri (yeni, botla tam doğrulanmadı):**
- Yetenek puanı: her seviye 1 puan (`Hero.SkillPoints`), yetenekler 3 derece (Sv 1/3/5), ulti tek derece Sv 6 (`Ability.ult`). Kayıt `SaveData.skillRanks` ("id:derece"). Derece: hasar/iyileştirme +%35 (`Hero.PowerWindow`), bekleme −%10. Yetenek düğmesinde altın "+" (öğren) ve derece noktaları; `L` tuşu / bot `AutoLearn`. Eski kayıtta ilk açılışta Q (cleave:1) verilir.
- Saldırmadan önce hedefe döner (35°). Kampına dönen düşman hızla iyileşir (WC3 creep). Mana iksiri (`SaveData.manaPotions`, `J`, sandıklardan %60).
- Kalan WC3 maddeleri: sabit WC3 kamera açısı (şimdilik pitch 48), 6 yuvalı tam eşya çubuğu (şimdilik can + mana iksiri), saldırı geri savuruşu iptali.

**Bugün eklenenler (özet):**
- Arenalar: Gnasher → `GnasherArena` (30), Muhafız → `TempleArena` (30, ring 10; kapıdan avluya yürür), Aldric/Nyxmaw → `MountainArena` (30, 180° döndürülmüş; mühür ortadaki Ay Taşı'na), Kral → `ThroneArena` (30). `VolcanoArena` KULLANILMIYOR (krater, zemin/kamera bozuk). Final ve kutlama Bölüm IV sahnesinde; kutlama `EnterArena(..., at: (-600,0,0))`.
- Boss: büyü çubuğu + evre etiketi (`BossAI.Announce`, `SkillName`), Ara Bölüm Nyxmaw %50 uçuş + 14 yumurta + 100 yavru (`AldricChapter.FlightPhase`), Nyxmaw Kanat Fırtınası, final ölüm sinematiği + Pawhaven kutlaması, mühürleme sinematiği (ışık zincirleri).
- B1: zehirli dere + Tripo köprüler, Kral köprüyü yıkar, Aldric diz çökmüş + kutsal ışıkla belirir, barikatı kutsal büyüyle açar ve köprüde nöbet tutar (`GroundSnap`, `HolyAura`), sersemleme → bayılma → meydanda uyanma.
- Oynanış: ganimet sadece bosstan, bölüm başı 1 efsanevi, boss sandığı (`BossChest`); seviye yavaş (XP 150 + 110/seviye), bölüm başı en düşük seviye (1/5/5/9/13); oturaklı hareket (ivme, dönüş yavaşlama), Aldric ağır şövalye (`HeavyKnight`), iki elle tutuş IK kapalı; gerçek kaçınma (%6+), gereksiz yüzen yazılar kaldırıldı.
- Arayüz: WoW HUD, çanta + ipucu, boss çerçevesi, bildirim, görev takipçisi, mini harita, diyalog (Alegreya), efsanevi kalıntı penceresi.
- Kamera: objeler gizlenmez (`Solidify` katı obje engeli + kamera öne alma), sinematik `CameraRig.Shot`.

**Bilinen / sırada:**
- Bot B1 başında çitlerde ~25 sn takılıyor (oyuncu için sorun değil); B2 bulmacaları bot atlıyor.
- Tripo bekleyen modeller: `CatStatue`, `Pillar`, `PillarBroken`, `Tablet`, `Altar` (promptlar `TRIPO_PROMPTLAR.md` ve sohbette).
- Para kazanma planı konuşuldu, ertelendi (Bölüm I ücretsiz + Tam Oyun önerisi).
- Build: yeni .cs eklenince batchmode build ikinci kez gerekebilir; Unity editörü açıkken batchmode build alınamaz.
- Test: `Builds/Auto/Purrcival.exe -autoplay -autoplayOut Builds/runN [-autoplayFrom N]`.

## 1.12 öğleden sonra — Claude bilgisayarda tek başına (kullanıcı işte)
- **Bot donması çözüldü:** `runInBackground: 0` olduğu için pencere odağını kaybedince oyun duruyordu (run21/run23 "donma"). `AutoPlay.Boot` artık `Application.runInBackground = true`.
- **Bot kendi kaydını kullanır:** `SaveSystem.BotRun` → anahtar `kedi_sovalye_save_bot`, her koşuda silinir (eskiden oyuncu kaydını kullanıyordu: seviye 36, 7000+ altın → WC3 testi anlamsızdı).
- **WC3 düzeltmeleri:** derece penceresi (`PowerWindow`) seviye atlama/kuşanma sırasında hasarı kalıcı düşürüyordu (artık `RecalcStats` `powerMul`'u korur); Kutsal Işık iyileştirmesi derece ile artar; Kombo (T) `free` — Bond ile bedava açılır, puan istemez (eski kayıtta harcanan puan iade); saldırı iptali (`Hero.CancelSwing`: vuruş noktasından önce hareket = iptal); kampına dönen düşman (`EnemyAI.returning`, ≤8 sn) dönerken kimseyi hedef almaz (eskiden sınırda titriyordu); mana iksiri eylem çubuğunda ayrı yuva (H yanında J).
- **Yerde yanan alevler:** `GroundFire` (Bosses.cs): Cartoon FX `CFXR Fire` boss rengine boyanır (`PackFx.SpawnTinted`, paket ışığı kapatılır, alan kendi ışığını koyar). `CircleStrike(..., burn)`: Shadewing ateş yağmuru (turuncu 3 sn), Nyxmaw meteor (mor 4 sn), Fare Kral ay yağmuru (mor 2.5 sn); büyü küreleri çarptığı yerde 2 sn küçük alev. Zehir gölcüğü: yeşil alev + `CFXR2 Poison Cloud`. `PackLinks.AllowedEffects` (genel efektler kapalıyken bile bu ikisi açık). **Hata:** zehir gölcüğü görseli `KS.Part` yerel konum yerine dünya konumu alıyordu (2p'de çiziliyordu, arenada görünmüyordu) → düzeltildi.
- **Sinematik kamera:** `CameraRig.FrameSubjects` — ara sahnede kahraman/Aldric/boss/NPC'ler güvenli alana (bantlar + diyalog kutusu hariç) sığana dek kamera geri çekilir; `KeepLineOfSight` — araya katı obje girerse kamera yükselir, yetmezse engelin önüne gelir. Bilerek yakın çekimler `Shot(..., closeUp: true)`.
- Bot ara sahnede 2.5 sn'de bir `_cine` kare alır (kadraj denetimi).
- `AutoBuild` build öncesi `PackLinker.BuildMenu()` çağırır (yeni efekt anahtarları build'e girsin).
- **Kahraman siluet (X-ışını):** `Shaders/HeroXRay.shader` + URP Render Objects özelliği "HeroXRay" (`ProjectSetup.AddHeroXRay`, AutoBuild da çağırır; materyal `Settings/KS_HeroXRay.mat`). Kahraman/Aldric `XRayLayer` bileşeniyle katman 29'da (`KS.LayerHeroXRay`); duvar/ağaç/ejder arkasında altın siluet. Shader köşeleri kameraya 0.6 m kaydırır → zemin/çimen/yatarken toprak siluet çıkarmaz. Objeler yine gizlenmez.
- **Arena sınırı:** `EnterArena` Tripo arenalarında duvarı 24 ışınla ölçer (sadece dik yüzeyler; ölçüm halkanın yarısından küçükse yok sayılır), halka duvardan genişse içeri çeker. Oyuncu tarafı `World.ArenaCenter/ArenaRadius` dairesinde kalır (`Unit.LateUpdate` → `World.ClampArena`); eskiden Gnasher hücumu kahramanı çitin dışına atıyordu (bot 4+ dk takılıyordu). Ölçümler: Gnasher duvar 9.5, Temple 8.3 (halka 10 → 7.3), Throne 12.1, Mountain güvenilmez (halka 11 kalır).
- **Sinematik kamera (son hali):** `FrameSubjects` (12 m'ye kadar geri, yakın çekimde sadece kahraman / 4 m), `KeepLineOfSight` (bakış noktası + 12 m içindeki kahraman/Aldric/boss/NPC; saniyede 5 kez ±25/50/75° dönüş + 0–6 m yükseklik arar, bulamazsa çekim olduğu gibi). Yakınlaştırma yedeği kaldırıldı (zemine yapışık karelere yol açıyordu).
- **Ara Bölüm sonu:** "Günümüz..." beyaz parlamadan sonra siyaha geçer; `UI.FadeTo` renk de yumuşak geçer. `BigText` arkasında koyu şerit (açık zeminde okunaklı).
- **Çeviri:** kalıntı güç metinleri, FURY!/MOON & OATH!, final yazısı, B2 bilmece şiiri, rün adları `tr.txt`'ye eklendi; koddaki Türkçe "Mana yetersiz"/"Aldric yanında olmalı!" İngilizce anahtara çevrildi. Kontrol betiği gibi tarama: oyuncuya görünen `Line/Toast/desc/power/lore/Label/Button` metinleri tablo ile karşılaştırılabilir.
- **Bot:** `-fxtest` (Bölüm IV'te yanma alanları + zehir gölcüğü, iki kare, çıkış); dövüşte yerinde durmak artık "STUCK" sayılmaz.
- Son tam koşu run26: sıfır kayıtla I → II → Ara → III → IV + final hatasız (~15 dk; B1 174 sn, B2 190, Ara 252, B3 136, B4 147).
- Düşmanlar da arenaya bir kez girdikten sonra dairede kalır (`Unit.arenaInside`): run29'da Kral duman kaçışıyla taht platformuna (dairenin dışı) ışınlanıp B3 finalini kilitliyordu. Kapıda doğan Muhafız önce içeri yürüyebilir.
- Siluet ara sahnelerde (`CameraRig.InOrbit`) ve ölü birimde kapalı (ölü Aldric'in bedeni parlıyordu).
- Kadraj korumasında diyalog portre alanları (sol/sağ alt köşeler, %43 yüksekliğe kadar) da dolu sayılır.
- Yerde yanan alevler (son hali): yumuşak is lekesi + renkli kor (opak siyah daire kaldırıldı), 3-6 iri alev + yükselen kıvılcım; alev rengi %20 koyu (parlamayla beyaza kaçmasın). Nyxmaw moru (0.42, 0.12, 1).
- **Arena dışı zemin:** `LevelBuilder.ArenaOuter` Tripo arenalarının çevresini arenanın malzemesiyle döşer (Temple → `Tex.Marble` mermer döşeme, Throne → Castle_Floor, Mountain → Mountain_Rock, Volcano → lav közü, Gnasher → köy çimi + içte Terrain). Eski düz koyu "ArenaDisZemin" sadece koddan meydanlarda.
- **WoW tarzı simge bildirimleri:** `UI.IconToast/ItemToast` — üstte dönen ışınlar + hale + çerçeveli simge, küçük "YENİ YETENEK/YENİ EŞYA" başlığı, sonra eylem çubuğu yuvasına / Çanta'ya uçar (kuyruklu). Sandık ve boss sandığı pencereleri kaldırıldı (hikâye kılıçları ve kalıntılar pencereli kalır). Kaldırılan yazılar: yetenek öğrenme/kullanma adları ve replikleri (seslendirme varsa çalar), MOON & OATH!, FURY!, eşya adı uçan yazıları, boş "Kilitli:". Yetenek puanı ipucu sadece ilk seferde.
- Bot: arenaya girişte uzak kameralı kuzey/güney kareleri (`AutoPlay.ArenaTour`), `-fxtest` bildirim kareleri. Son tam koşu run32 hatasız.
- **Tripo/Meshy bekleyen:** CatStatue, Pillar, PillarBroken, VillageWall (yeni; gelince köy/tapınak duvarları `Props.Wall` → VillageWall'a bağlanacak). Meshy de olur: GLB, stylized/hand-painted, lisans (ücretsiz plan CC BY olabilir) kontrol.

## 1.12 akşam — SON DURUM (yeni oturum buradan devam etsin)
**Bu oturumda eklenenler (commit'lendi):**
- **İksir simgeleri:** `Assets/RPG_inventory_icons/hp.png` (kırmızı can) ve `mp.png` (mavi mana) → `PackLinks.iconHpPotion/iconMpPotion`, `UISkin.AbilityIcon("potion"/"mana_potion")`. Eylem çubuğunda `UI.PotionSlot` (koyu yuva + hale + altın halka).
- **Diyalog:** GUI Fantasy Kit `slot-long.png` taş isim plakası (9 dilim) + `devider.png` sarmaşıklı taş ayraç (`PackLinks.uiNamePlate/uiDivider`). İsim/metin biraz aşağı alındı (plaka -86, metin -128).
- **"+" (yetenek öğren) dokunmatik:** yeteneğin ÜSTÜNDE, büyük görünmez dokunma alanı (%85 düğme) + parlayan "+"; öğrenilebilir kilitli yeteneğe dokunmak da öğretir. fxtest'te gerçek EventSystem ışın testiyle doğrulandı (`LEARN TEST ... rank 1 -> 2`).
- **Dokunmatik boyutlar:** Çanta 160x72, duraklat 72x72, diyalog "Geç" 220x70.
- **Dokunarak etkileşim:** `UI.HandleWorldTap` etkileşimli objeleri ekran mesafesiyle seçer (dik tabletin yüzüne dokunmak da sayılır); `Hero.CommandInteract` → menzilde değilse yürür, varınca kullanır.
- **Tablet** (B2) kameraya dönük (yaw 180), etkileşim noktası önünde (z -22.2).
- **Siluet sarı leke düzeltmesi:** shader iki geçiş: `HeroMask` (görünen pikselleri stencil 64 ile işaretler) + `HeroXRay` (işaretsiz yerde siluet). `ProjectSetup.AddHeroXRay` iki Render Objects özelliği kurar (Mask önce). Kahraman artık kendi kolunun/kılıcının arkasında sarı leke çıkarmıyor (run33 Muhafız dövüşünde doğrulandı).
- **Ejder kanatları:** `WingSpread` yeniden yazıldı: kemikler `WingLeft1/2`, `WingRight1/2` (eski kod "WingLeft" arıyordu, Kanat Fırtınası hiç çalışmıyordu). Dönüş dünya uzayında (ejderin ön/yukarı ekseni), yön kemiğin gerçek tarafından. Yerden 1 m yüksekte otomatik uçuş: 4 çırpış + 1 süzülme, uç kemiği geriden gelir, gövde çırpışla iner-kalkar. Shadewing ve Nyxmaw doğuşta bileşeni alır. **Oyunda henüz görülmedi** (fxtest Shadewing'i ekrana getiremedi) → yeni oturumda kontrol: B4 Shadewing gökyüzü ateşi, Ara Bölüm Nyxmaw uçuş evresi; kanatlar ters/yanlış eksende çırpıyorsa `WingSpread.Rot` işaretini/eksenini değiştir.
- **AutoBuild `-buildPath klasör`:** oyun açıkken exe kilitli olur; test build'i `Builds/Test`'e alınabilir.

**Sıradaki işler:**
1. Ejder kanat çırpışını oyunda doğrula (yukarıdaki not).
2. Arena turu kareleri ara sahne kamerasında alınıyor (InOrbit iken bekle) — `AutoPlay.ArenaTour`'u `!CameraRig.I.InOrbit` olunca çalıştır.
3. Tripo/Meshy modelleri gelince: CatStatue, Pillar, PillarBroken, VillageWall (`Props.Wall` köy/tapınak için VillageWall'a bağlanacak).
4. Telefon: Android modülü (Hub) → cihazda dokunmatik test.

## 1.12 gece — fare ordusu, ganimet sadeleşti, ejder mağarası
- **Meshy:** API anahtarı kullanıcıda (repoya YAZILMAZ; sohbette verildi, bir sonraki oturumda yeniden istenmeli ya da `MESHY_API_KEY` ortam değişkeni). Hesap 1100 kredi/ay, model ~30 kredi. Meshy MCP bu oturumda bağlı değildi. **Kural: her üretimden önce kullanıcıya prompt sorulur.**
- **Üretim planı (onay bekliyor, hiçbiri üretilmedi):** pilot CatStatue → kedi köyü (VillageWall, Well, Torch, Banner, FenceSegment, Lantern, MarketStall, Haystack, Cart) → fare ordusu/köyü (Catapult, RatTent, RatPalisade, RatWatchtower, RatHut, RatTotem, RatBanner, CheeseCrates, Bones) → tapınak (Pillar, PillarBroken, Altar, Tablet, Brazier, RuinedWall) → kale (Tower, WallSegment, Throne, Chains, CageTrap) → Porsuk Klanı yapıları → küçük dekor. Ek: son boss için **dev mağara girişi** modeli (Nyxmaw'ın ini).
- **Yeni ırk kararı: Porsuk Klanı** (dağda madenci/demirci, cüce karşılığı, müttefik; Aldric'in kılıcını dövmüşler). Henüz kod yok.
- **Fare ordusu (WC3 kampları):** `ChapterBase.Camp(merkez, bakışYönü, props, türler...)` yakın dövüşçüler önde (iri ortada), sapancı/büyücü arkada, hepsi aynı yöne; `World/RatCamp.cs` kamp ateşi + 2 çadır + sancak + sandık (`RatTent`, `RatBanner`, `CheeseCrates` modelleri gelince otomatik). B1 üç kamp, B3 kral saklanma noktaları. Mancınık henüz yok (model + kod bekliyor).
- **Fare Büyücüsü** (`RatKind.Buyucu`, "Gnawling Shaman"): yeşil büyü mermisi, 9 m'de %70 altı arkadaşına %30 can basar (7 sn). Model: Rat_Sapanci + kemik asa (`RatWeapon`). run34'te B1'de doğrulandı.
- **Ganimet (kullanıcı kararı):** oyunda sadece 4 eşya. Kralların efsanevisi: King Gnawrath → `h_horned` (miğfer), Nyxmaw (final) → `a_oath` "Eclipse Wyrmplate" (otomatik kuşanılır). Nadir yüzükler: Gnasher → `r_swift`, Muhafız → `r_moon`. Diğer bosslar/düşmanlar eşya düşürmez. Efsanevi kuşanınca altın ışık sütunu + şok dalgası (`Gear.Equip`); miğfer/zırh `GearVisuals` ile kahramanda görünür.
- **Ara Bölüm arenası artık ejder mağarası** (`World/CaveArena.cs`, `EnterArena("DragonCave")`): içe eğik kaya duvarlar, sarkıtlar, mor kristaller, tavan yarığından ay ışığı, kenarda 7 yuvada çatlamamış yumurtalar (`EggPulse`), ortada Ay Taşı kaidesi. Uçuş evresi: kanat çırparak 3.2 sn yükselir, yuvadaki yumurtalar sallanıp çatlar (`CrackEgg`), yukarıdan ateş topu veya **Alev Nefesi** (`SkyBreath`: 7 noktalık hat, sırayla yanar).
- **Hasar alanları belirgin** (`Fx.Telegraph`): soluk dolgu + kalın parlak kenar + vuruşa kadar dolan iç disk. Tüm oyunu etkiler.
- Bot notu: exe'yi Bash'ten doğrudan başlatınca ~1.5 dk sonra kesiliyor → `Start-Process -Wait` (PowerShell) ile başlat.

## 1.12 akşam (Meshy + kullanıcı modelleri, büyük entegrasyon)
- **Meshy araçları:** `Tools/meshy/gen.py <Ad...>` (metin→3D önizleme+doku+prop.mjs; promptlar dosyada), `Tools/meshy/rig.py <Ad...>` (Meshy otomatik iskelet, 5 kredi). Anahtar ortamdan (`MESHY_API_KEY`), repoya yazılmaz. Aylık 1100 kredi bu ay bitti (~5 kaldı).
- **Karakter hattı (çalışan):** Meshy T-poz GLB → `rig.py` → `Tools/blender/retarget_meshy.py` (kemikleri mixamorig: yapar, CatKnight.fbx ya da Aldric.fbx kliplerini dünya-uzayı farkıyla aktarır) → `Resources/Models/{Ad}.fbx`. Toplu: `sh Tools/blender/retarget_all.sh Ad...`. Eski `auto_rig.py` Meshy modellerinde bozuk sonuç veriyor (kullanma). Önizleme: `Tools/blender/preview_anim.py`.
- **Yeni karakterler:** Villager_Baker/Fisher/Smith/Kid (`Folk.SpawnVillager`, B1 yaşlının yanında, final kutlamasında), CatGuard (B1'de 2 müttefik, `AllyAI`), Rat_Archer (`RatKind.Okcu`, menzilli ok), Rat_Shield (`RatKind.Kalkan`, `Unit.frontBlock` önden %70), Badger_Warrior/Badger_King (B3 başı porsuk kampı: Bromgar konuşur, 2 savaşçı katılır; konuşmacı `bromgar`).
- **Objeler:** CatStatue, VillageWall (B1 duvarları), Well, Torch, Banner, MarketStall, Cart, PawhavenGate (yeni kuzey kapısı: `World/PawhavenGate.cs` kule+kanat+parmaklık+duvar, barikat açılışta savrulur), Catapult (`World/RatCatapult.cs`, mürettebatlı), RatTent/RatPalisade (kamplar), RatWatchtower/RatTotem (henüz yerleştirilmedi), TempleArch (B2 kapıları), TempleWall (B2 duvarları), Pillar/PillarBroken, Bush/FlowerPatch/GrassClump (yol kenarı yeşilliği `Props.PathEdges`), BadgerForge + koddan maden ağzı (B3), RatCastle (B3 arka plan), CaveEntrance (B4).
- **Kullanıcının verdiği modeller (Tripo topluluk klonu; kullanıcı lisans için "sorun olmaz" dedi, mağaza öncesi tekrar bakılmalı):** lav kılıcı → `Sword_volkan` Emberheart (Gnasher'ın ilk ganimeti), büyü kitabı → `MagicBook` (B2 bilmece: kaya üstünde açılan kitap, `World/MagicBook.cs`), berserker miğfer → `Gear_Helm` (h_horned "Berserker Wolfhelm", portrede de), iblis kılıcı → `Sword_aldric` (kaide `strip_base.py` ile kesildi), süslü pelerin → `Gear_Cape` (`Characters/OrnateCape.cs`, eski kemikli pelerin gizlenir), ejder → yeni `Nyxmaw.fbx` (`nyx_rig2.py`, dört ayaklı pozlar), ejder zırhlı figür → `Watcher` (B4 Nyxmaw ölümünü kayadan izler, devam ipucu), kapüşonlu heykel → `HoodedStatue` (B4 mağara girişi iki yanı).
- **B4 akışı:** kraterde Shadewing (kuzeyde CaveEntrance + heykeller + kemik yığınları) → `Collapse()` zemin yarılır → `EnterArena("DragonCave", r=17)` dev mağarada Nyxmaw → izleyici sahnesi → kutlama (köylüler + muhafızlar + porsuklar).
- **Diğer:** kılıç savaş dışında omuzdan sırta yayla takılır (`Rig.SetSheathed` animasyonlu, tüm kılıçlar), hareket: animasyon hızı gerçek hıza bağlı + virajda eğilme (`Rig`), bildirimler küçültüldü, Çanta sağ altta, portre uzaklaştırıldı, giriş ekranı canlı katman (`World/TitleLive.cs`: dönen Ay Taşı, sis, gökte Nyxmaw silueti).
- **Başarısız Meshy:** MineEntrance, TitleDiorama2 (silindi). Ganimet: Gnasher→Emberheart, Muhafız→r_moon, Shadewing→r_swift, Gnawrath→miğfer, Nyxmaw→zırh.

## 1.12 gece — son durum (yeni oturum buradan devam etsin)
- **Kedi silahı: iki elde hançer.** Görünüm her zaman `Models/Sword_dagger` (kullanıcının yeşil kavisli bıçağı, `upright_blade.py` ile dikleştirildi), yeşil ışık + savuruş izi (`SwingTrail`). Hasar/özellik kuşanılan kılıçtan gelir. Savaş dışında iki kalçada (`Models.CatDaggers`, `Rig.SetOffhand`). Aldric'in kılıcı omuzdan sırta yayla takılır.
- **Efsanevi kılıçları Aldric'e verme:** çantada efsanevi kılıca dokununca "Give to Aldric" (`SaveData.aldricSword`, `Models.AldricWeapon`).
- **Süslü pelerin kaldırıldı** (oturmadı); kedide eski pelerini var.
- **Kamera seçeneği:** Ayarlar → "Camera: Classic/Behind" (`CameraRig.Chase`, PlayerPrefs `cam_chase`). Arkadan: sağ tık sürükle / ekranın sağ yarısında parmak kaydır; ileri yürürken arkaya geçer. Bot: `-chase`.
- **Ara sahneler:** `ChapterBase.ShotTwo(a,b)` iki karakteri yandan sığdırır; yakın çekimlerde de engel kontrolü açık. B1 Aldric barikatı: diz çökmüş yakın çekim → geniş açı → ayağa kalkış (`Rig.poseDrop`) → ikili çekim. Kral sersemletmesi ve Gnasher uyandırması ikili çekim.
- **B2 bilmece:** kitap yerine `World/RiddleAltar.cs` (ay sunağı; simgeler sırayla yükselir).
- **Sandıklar** boss ölene dek gizli (`Chest.RevealAll`), içinden kılıç çıkmaz (altın+iksir).
- **Ara Bölüm yeniden:** anı filtresi aydınlatıldı (`PostFX.SetFlashback`), dağ geçidi süslendi (sütun, sancak, meşale, kar, kalıntı, çam), ejder ini (`CaveArena`): dokulu zemin, kaya model duvarlar, parlak yumurtalar, hazine yığını, güçlü ışık; ad "Nyxmaw, the Young Wyrm".
- **Zırh devleşme hatası düzeltildi** (`GearVisuals`: boy sadece SkinnedMesh'ten, kemik ölçeği dengelenir). Doğrulanmadı.
- **Bot:** `Unit.BotDamageMul = 8` (bot hızlı öldürür; tüm oyun ~9 dk, run42 hatasız bitti). Bot penceresi kapatılırsa koşu yarıda kalır.
- **Sıradaki:** run43 (Ara Bölüm→final) karelerini incele; kalan ara sahne kadrajları (B2 Muhafız sütunu), RatWatchtower/RatTotem yerleştir, Meshy kredisi yenilenince son boss ini için ejder iskeleti/hazine/kristal sütun, zırh eldiveni yok (kedi hançer kullanıyor). Lisans: kullanıcının Tripo klon modelleri mağaza öncesi tekrar kontrol.

## 1.12 akşam — tam QA turu + WoW Classic hareketi (bu oturum, botla doğrulandı)
- **Bot:** `-shotEvery S` (sık kare), `LOW FPS` kaydı; `-fxgallery` (bağlı her paket efekti tek tek, iki kare); `-dragontest` (Shadewing kalkış/iniş yandan kamera, Nyxmaw nefes + Cehennem Girdabı); `-classic` (bot varsayılanı artık arkadan kamera). `CameraRig.ForceClassic` test için. Temas sayfası betiği yok, kareler elle incelendi.
- Son tam koşu **run47**: I→II→Ara→III→IV+final hatasız, takılma yok (~9.7 dk).
- **Kamera:** varsayılan arkadan (WoW, `cam_chase` varsayılanı 1). Arkada engel: önce 0–32° yükselir (`ChaseLift`), yetmezse engelin önüne yaklaşır (`ChaseClip`, en az mesafenin %45'i); mesafe/yükseklik kahraman boyuna göre (Aldric 1.6x). Klasik kamerada engel varsa dikleşir (`PitchLift`). Objeler gizlenmez.
- **WoW Classic kontrolleri (arkadan kamera, klavye):** A/D döndürür (190°/sn, kamera arkaya sıkı bağlı `Hero.KeyboardDriving`), W ileri, S geri geri (0.55 hız, koşu klibi tersine: animatör `Dir` parametresi), sağ tık + A/D yana kayma. Hareket otomatik saldırıyı kesmez (`SwingWhileMoving`: hedef menzilde ve ±60° öndeyse yürürken vurur); elle uzaklaşınca hedefe kendiliğinden koşmaz (`autoChase`). Dokunmatik joystick aynı kurallarla.
- **Katmanlı animasyon:** `CharacterImport.BuildUpperLayer` — "UpperBody" katmanı (AvatarMask: Spine ve altı), `AttackU/CastU/InteractU` tetikleyicileri; `Rig.Play` hareket ederken (speed01>0.3) bunları kullanır → bacaklar koşar, üst gövde vurur. Dururken tam gövde. Üst katman durumları writeDefaults kapalı. Base katmanda Attack/Cast→Run geçişi (koşmaya başlayınca bacak kilitlenmez). AutoBuild kontrolcüleri her build'de yeniden kurar.
- **Kas katmanı (`Rig.ApplyMuscles`, animatörün üstüne):** göğüs/boyun/kafa saldırılan hedefe döner (±55°, `rig.lookTarget`), dönüşte omuz gecikmesi (yaylı), kafa viraj eğiminin yarısını dengeler.
- **Ejderler:** `WingSpread.Fly` kanat çırpışına bağlı kalkış/iniş (yükseklik sadece aşağı vuruşta artar, çömelme, her vuruşta toz halkası). **Kritik hata:** Rig model konumunu her kare yazdığı için Shadewing hiç havalanmıyordu → `Rig.airY/airBob`. Nyxmaw uçuş evresi ve mühre sıçrama aynı sistemde. `Skills.FlameBreath` yeniden: ayaklar sabit, gövde dönmez, `HeadAim` ile kafa/boyun sağa-sola süpürür (normal ±42°, Girdap ±80°), uyarı yayı süpürmenin tamamı. Ejder dönüşü keskin (`turnMul` 1.6–1.8).
- **Efektler:** Hovl materyalleri URP'ye çevrilirken opak kalmıştı (Src=1/Dst=0, ZWrite) → `PackLinker.FixHovlBlend` (menü: Hovl Efektlerini Onar; parlamalar additive, duman alpha). Galeride seçilen 23 efekt `PackLinks.AllowedEffects` ile açık (iyileşme, seviye, büyü çemberi, kalkan, kutsal vuruş, ateş izi, ölüm girdabı...). Kapalı: dash/death/slam (ekranı kaplayan dev duman). Zehir bulutu ve yer alevi dumanı açıldı/küçüldü (`SpawnTinted` smokeDark/smokeAlpha). Hançer ışığı zayıflatıldı (kediyi yeşile boyuyordu).
- **Düzeltilen hatalar:** B3 Ay Taşı kılıcı kral arena dışında ölünce alınamıyordu (bölüm kilitleniyordu) → kılıç/boss sandığı arena içine sabitlenir; boss sandığı ve yer ganimeti bölüme bağlı (Gnasher sandığı B2 arenasında kalıyordu); boss sandığı menzili 3.2; diyalogda alt HUD gizlenir (metin eylem çubuğuna, "Geç" Çanta'ya biniyordu), "Geç" altın çizginin üstünde; HUD yeniden kurulunca ilk karede "her şey kilitli" görünmüyor; "Sv 1" yazısı seviye yetiyorsa çıkmaz; B2 sunağında yatay siyah halka → taş lento + kullanıcının büyü kitabı (`Props/MagicBook.glb`, masada rün halkasının ortasında); Muhafız arena dışı zemini koyu taş; kutlamada Ay Taşı kristal (hap gibiydi).
- **Asset Store:** "Particle Pack" (Unity, ücretsiz) hesaba eklendi, import EDİLMEDİ (Unity masaüstü erişimi reddedildi; kullanıcı Package Manager → My Assets'ten import etmeli). "Magic Effects FREE" = projedeki Hovl paketi. Öneri: Cartoon FX Remaster (ücretli, ~30$) dövüş efektleri için; gerçekçi Particle Pack sadece meşale/mangal/lav gibi ortam alevlerinde.
- **Sıradaki:** Particle Pack importu → meşale/mangal/lav alevleri; WoW kontrollerini elle (klavyeyle) dene — bot klavye sürmüyor; kutlama/izleyici gibi ara sahnelerde arkadan kamera kadrajı; Shadewing iniş karesi (test 7.7 sn'de bitiyor, iniş sonrası çekilmedi).

## 1.12 gece — ejder uçuşu, iki hançer, rogue, boss boyutları, Particle Pack (bu oturumun sonu)
- **Particle Pack (Unity, ücretsiz) import edildi** (`Assets/UnityTechnologies/ParticlePack`, repoda değil — gitignore; başka bilgisayarda Package Manager → My Assets → Particle Pack → Import, TextMesh Pro'yu işaretsiz bırak). Bağlananlar (`PackLinker` + `PackLinks.AllowedEffects`, `PackFx.Ambient` kalıcı efekt): meşale `torch_flame`=TinyFlames, kamp ateşi `campfire`=MediumFlames, `big_fire`, orman `fireflies`, kale/dağ `dust_motes`, volkan `steam`, `ground_fog`. Paket yoksa eski prosedürel görünüm.
- **Ejder uçuşu:** `Rig.airY/airBob/airPitch` (Rig model konumunu her kare yazdığı için Shadewing HİÇ havalanmıyordu). Uçarken kanatlar açık taban poz + geniş çırpış (`WingSpread`), gövde kalkışta 14°, süzülürken 30° öne yatar, ejder dolgu ışığı (`ejderDolgu`). Shadewing 8.5 m'ye 5 çırpışla çıkar.
- **Boss boyutları (2.12 küçültüldü, kullanıcı "abartma" dedi):** Nyxmaw final ~10.9 m (size 1.45), Ara Bölüm 7.5 m (1.0), Muhafız 5.4, Shadewing 4.8, Gnasher 3.2, Kral 3.0 m; yarıçap/menzil/hpBarHeight birlikte.
- **Ara sahne kamerası WC3 tarzı geniş çekim (2.12):** `CameraRig.Shot` her çekimi en az 13 m uzağa ve 38° yukarı iter (`Widen`, `CineMinDist/CineMinPitch`; closeUp=true olanlar 9 m), `Orbit` en az 13 m. Kullanıcı: "çok yakın çekim, bir şey anlaşılmıyor".
- (eski) **Boss boyutları (WoW):** Nyxmaw final 15 m (`SpawnWyrm` size=2), Ara Bölüm genç Nyxmaw 9.75 m (1.3), Muhafız 7.6, Shadewing 6.2, Gnasher 4.3, Fare Kral 3.9 m; yarıçap/menzil/hpBarHeight birlikte. Nefes/girdap/kuyruk alanları `size` ile.
- **İki hançer:** `Rig.dualWield` — "attack2" sırasında üst gövde pozu canlı aynalanır (sol/sağ kemik çiftleri, `ApplyMirror`) → vuruşlar sırayla sağ/sol hançer; `SwingTrail.left` izi sadece kendi vuruşunda. Doğrulanmadı (videoda bakılmalı): aynalama yanlış eksende olursa `Rig.Mirror` işaretleri.
- **Rogue duruşu:** kedi koşarken gövde ~18° öne eğik, kollar hançerleri geride, kafa ileri (`ApplyMuscles`, `roguePose`).
- **Kamera:** Solidify katı objelere kamera çarpışma yüzeyi ekler (`kameraYuzey`, katman 2 "Ignore Raycast"; okunabilir mesh → MeshCollider, değilse kutu). Arkadan kamera omuzdan SphereCast ile ilk yüzeyin önünde durur; kahraman büyük objenin kutusundaysa (evin dibi) kamera 42° yükselir (`hugging`).
- **B1 kilitlenme düzeltildi:** mancınık kampın kazık çitinin arkasındaydı (mürettebata ulaşılamıyor, "fareleri temizle 10/14" takılıyordu) → (-8,0,22).
- **Bot:** `-showreel` (kayda kilitli zaman `Time.captureFramerate`, 3 sahne: B1 dövüş, Shadewing yandan kalkış, Nyxmaw nefes) → `ffmpeg -framerate 20 -i Builds/reel/rec_%05d.png ... Builds/Purrcival_showreelN.mp4` (ffmpeg WinGet ile kurulu). `-dragontest`, `-fxgallery` duruyor.
- **SIRADAKİ (yeni oturum):** son videoyu (`Builds/Purrcival_showreel*.mp4`) izle: iki hançer aynalı vuruşu doğru mu, uçuş kanat yönü doğru mu (ters çırparsa `WingSpread` lift işareti), rogue eğimi abartılı mı; dev bosslarla arena/kamera kadrajı (özellikle B4 mağara r=17'de 15 m Nyxmaw ve ara sahne `FrameSubjects`); WoW klavye kontrollerini elle dene; Android modülü kurulunca telefonda performans.
- **Oyunun son sahnesi (yeni):** `Chapter4.WatcherFinale` — kutlamadan sonra, gece Nyxmaw'ın boş ini; tavan yarığının kenarında ejder zırhlı izleyici (`Props/Watcher`, iskeletsiz prop) aşağı bakar, kamera tabandan yukarı yaklaşır; anlatım → kamera ona döner (yakın çekim) → "???": "Pathetic." (tr: "Zavallı.") → 2.4 sn'de yavaşça arkasını döner → ağır, sabit adımlarla (prosedürel iniş-çıkış + omuz salınımı) uzaklaşır, yarık kenarı bacaklarını örter → kararır, oyun biter. Eski `WatcherTease` (krater kayası + uçarak kaybolma) artık çağrılmıyor. Konuşmacı `watcher` (`Speakers`). Showreel'in 4. sahnesi bu final.
- **Oturum sonu durumu:** Bu son değişiklikler (büyük boss boyutları, "Pathetic" diyaloğu) derleme kontrolünden geçti ama son build/bot koşusu bitmeden commit'lendi. Yeni oturumda önce: `AutoBuild` + `Purrcival.exe -autoplay -autoplayOut Builds/runN -shotEvery 4` (tam koşu, B1 mancınık düzeltmesi + dev bosslar) ve `-showreel` (video) çalıştır, kareleri incele.

## 2.12 gece — QA turu (botla doğrulandı: run58 tam koşu, run60 B4)
**Kullanıcının dikkat ettikleri (her koşuda karelere bunlarla bak):** ara sahnede yakın çekim yok; kahramanı hiçbir şey gizlemesin; boss normalden iri ama abartısız; her boss → sandıktan TEK efsanevi (adı+simgesi görünür), başka düşme yok; Aldric yamuk durmasın; havada asılı karakter yok; efektler WC3 Reforged ölçüsü; bölüm geçişlerinde hikâye kopukluğu yok; dövüşler WoW raid/dungeon, NPC'ler hafif PvP; ileride multiplayer (mantık görselden ayrı).
- **Ara sahne kamerası:** `CameraRig.Shot` her çekimi ≥13 m, ≥38° (`Widen`, alttan çekimde sadece mesafe), `FreeSpot` duvar içine düşerse bakış etrafında boş açı arar; `Orbit` ≥13 m; yakın çekim istisnası yok.
- **Oynanış kamerası:** kahramanı gizleyen yüzey varsa önce yükselir (en çok 12 m), yetmezse ≥3.5 m'ye yaklaşır; `ChaseClip` en az mesafenin %55'i; `Solidify.Inside` önce yukarı iter (eskiden kahramanın kafasına yapışıyordu). Ağaç taçları da kamera yüzeyi.
- **Boss boyutları:** Kral 3.0, Gnasher 3.2, Shadewing 4.4, Muhafız 4.6, Ara Bölüm Nyxmaw ~6, final ~9 m (`SpawnWyrm size=1.2`).
- **WoW evreleri:** `Gameplay/BossIntermission.cs` (`PhaseBanner`, `Intermission`: ortaya çekil, kalkan, yardımcılar ölene dek/25 sn dokunulmaz, kalkan kırılınca 3 sn sersem), `UI/RaidWarning.cs` (üst ortada büyük uyarı). Gnasher %50, Muhafız %55, Kral %70, Nyxmaw %70 ara evre; öfke = kırmızı raid uyarısı.
- **Ganimet:** her boss tek efsanevi (Gnasher r_swift "Venomfang Signet", Muhafız am_moon, Shadewing b_moonstride, Kral h_horned, Nyxmaw a_oath). Aldric oynanırken (Ara Bölüm) ganimet yok. Sandık 4.5 m'de ya da 30 sn sonra kendiliğinden açılır (hikâye kilitlenmesin). İkonlu bildirim: "EFSANEVİ / ad", 104 px.
- **Gölge Adımı İnfazı (V/7):** kaybol → hedefin arkasında belir (0.4 sn bekle) → infaz; boss'a işlemez; Sv 7, 18 sn, 35 mana. Simge kullanıcının ChatGPT görseli (`UI/Icons/shadow.png`). Eylem çubuğu 7 yuva.
- **PvP düşmanlar:** Kalkanlı fare Kalkan Darbesi (0.7 sn uyarı, 0.9 sn sersem + itme), İri fare Ezici Darbe (1 sn uyarı çemberi). Sıradan büyücü küresi yerde alev bırakmaz.
- **PC:** Tab hedef döngüsü, B/I çanta, iki fare tuşu ileri.
- **Diğer:** B3 harita 86 (kamp kenar ormanındaydı → siyah başlangıç), B3 kılıç arena ortasında sandıktan ≥4 m, çıkış eşyası sandıktan uzak, Ara Bölüm iniş sonrası `rig.airY=0`, durum yazıları 1.5 sn içinde tekrar etmez, gövde eğilmesi ≤5° ve ara sahnede 0, seviye efekti küçük, çim/gölge mesafesi arttı, son sahne gökyüzü mavi, B2/B3/B4 geçiş anlatımları.
- **Sıradaki:** run61 tam koşu karelerini incele; NPC dövüşleri için daha fazla PvP (sersemletme kırma, kaçış), diğer yetenek simgeleri için ChatGPT istemleri (kullanıcı isterse), Android testi.

## 2.12 sabaha karşı — devam (run65/66/67 tam koşu hatasız, run68 B3–B4)
- **Ara Bölüm uçuş evresi:** yumurta bitince sayaç duruyordu (sonsuz döngü) → yumurtasız da arena içinde yavru doğar; 75 sn üst süre (`AldricChapter.FlightPhase`).
- **Boss sandığı kilidi:** `BossChest.ForceOpen`, `Story.BossFight` sandığı 4.5 m'de ya da 30 sn'de açar; `Loot`: Aldric oynanırken ganimet yok; sandık `World.Resolve(pos, 2f)`.
- **Fight görevi kilidi:** `ChapterBase.Fight` 20 sn boyunca 15 m'den uzak kalan düşmanı kahramanın 6 m yakınına (duman efektiyle) getirir.
- **Kamera:** ara sahnede kamera NPC izliyorsa (`cineFollow`, hedef kahraman değilse) klasik ≥14 m / ≥45°; kahraman görünürlük kontrolü artık Solidify kutularını da tarar (`SolidBetween`); ChaseClip en az mesafenin %55'i; `Solidify.Inside` önce yukarı iter.
- **B3 maden kemeri** Tripo `Rock` modelleri (küreler yerine).
- **Bilinen (sadece bot):** B1 ~30. sn'de bot "batı sokağı" yolunda bir çamın içine takılıyor (~25 sn), kahraman çam gövde engelinin içinde kaldığı için kamera kontrolü onu kapsamıyor; oyuncu etkilenmez görünüyor. B2 bulmacalarını bot çözemiyor (DevSkipPuzzle). Gölge Adımı ve PvP düşman yetenekleri (Kalkan Darbesi, Ezici Darbe) karelerde henüz görülmedi → elle dene (V tuşu).
- **Aldric köprü sahnesi (B1):** `GroundSnap` düzeltmesi her kare birikiyordu (Rig model yüksekliğini her kare yeniden yazıyor) → ayağa kalkınca Aldric yerin altına batıyor, sadece saplı kılıcı görünüyordu. Artık o anki yüksekliğe göre tek seferlik, ±1 m sınırlı. Botla doğrulandı (al1: diz çökme → arındırma → kalkış → konuşma, Aldric hep görünür).
- **Aldric'i Çağır (R):** efekt küçüldü (eskiden ~3 sn dev ışık sütunu Aldric'i gizliyordu); Aldric ~1 sn'de görünür. **Gölge Adımı:** çalışıyor (kaybol → mavi işaret → arkada belir → İNFAZ), dev hasar sayısı yok. **PvP:** Kalkan Darbesi/Ezici Darbe uyarı çemberleri görünüyor.
- **Bot `-skilltest`:** Bölüm III'te R, V ve PvP düşman yeteneklerini sık karelerle çeker (`Builds/skN`). Normal koşuda bot sadece ilk 3 yeteneği kullanır.
- **Görünür ekipman düzeltildi:** parçalar takılıyordu ama chibi kedinin iri kafa/gövdesinin içinde kalıyordu (sadece boynuz uçları görünüyordu). `GearVisuals` boyları: miğfer 0.62 (up 0.19), zırh 0.56, çizme 0.23. Bot `-skilltest` sonunda 5 efsanevi parçayı giydirip yerde ayrı model + çanta önizlemesi karesi çeker.
- **Ganimet tablosu:** Gnasher → Emberheart/Kor Yürek (kullanıcının lav kılıcı; sandıktan çıkınca doğrudan Aldric'in kılıcı olur, "Aldric artık … kullanıyor"), Muhafız → Ay Tapınağının Kalbi (kolye, modelsiz), Shadewing (B4 başı) → Shadewing Pençe Çizmeleri (görünür), Kral Gnawrath → Berserker Wolfhelm (kullanıcının miğfer modeli, görünür), final Nyxmaw → Eclipse Wyrmplate (zırh, otomatik kuşanılır, görünür). Ara Bölüm bossları düşürmez. Venomfang Signet yüzüğü artık düşmüyor.
- **Miğfer uyumu (açık konu):** Berserker kurt miğferi insan kafasına göre; chibi kedide kulaklar ve alın bandı içinden taşıyor, önden sadece boynuzlar görünüyor. Zırh yarı yarıya oturuyor, çizmeler kabul edilebilir. Kalıcı çözüm: kulak delikli, yüzü açık, kedi kafasına uygun miğfer modeli (kullanıcı karar verecek).
- **Çanta:** silah kısmı iki hançer yuvası (Sağ El / Sol El), `ItemIcons.Dagger`.
- **Aldric ekipmanı (yeni):** `SaveData.aldricGear`; `Gear.EquipAldric/UnequipAldric/AldricIn/AldricEquipped/RefreshAldrics` (bir eşya ya kedide ya Aldric'te). `GearVisuals.Refresh(go, aldric)` insan ölçüleri (`AldricPieces`: miğfer 0.205, zırh 0.30, çizme 0.13) — miğfer Aldric'e kediden çok daha iyi oturuyor. `ArslanAI.ApplyGearStats` (can bonusu x2, zırh, hasar %). Ara Bölüm'deki genç Aldric'te bugünkü ekipman görünmez. **Arayüz:** çanta ekranında Purrcival | Aldric sekmeleri (`UI.SheetAldric`), Aldric sekmesinde önizleme Aldric, tek kılıç yuvası, kalıntı yok, çantadan "Aldric'e Kuşan". Not: sekme açıkken HUD portresi de Aldric olur, kapatınca döner.
- **Kullanıcı kararı (2.12): şimdilik ekipmanı sadece Aldric giyer.** `Gear.OnlyAldricWearsGear = true`: kedinin çanta sayfasında sadece Pelerin (kendi ay mavisi pelerini, bilgi kartı) + iki hançer yuvası; `Gear.Equip` Aldric'e yönlenir; eski kayıtta kedideki eşyalar `MigrateToAldric` ile Aldric'e geçer. Boss sandığındaki ekipman doğrudan Aldric'e takılır ("Aldric artık X giyiyor"); final zırhı da Aldric'e. Her boss Aldric için bir şey bırakır: Gnasher → Kor Yürek kılıcı (ilk boss, göz alıcı), Muhafız → kolye, Shadewing → çizme, Kral → kurt miğferi, Nyxmaw → ejder zırhı.
- **Süslü pelerin modeli (`Gear_Cape`) projede yok** (eskiden kaldırılmış, repoya girmemiş). Kullanıcı tekrar gönderirse Aldric'e takılacak.

## 2.12 sabah — SON DURUM (yeni oturum buradan devam etsin)
**Yapılan ve kareyle görülen:**
- Kedide pelerin yok: `CapeStrip` (CapeWind.cs) çalışma anında arka yarıdaki doygun mavi üçgenleri siler (2843; mesh yukarı ekseni otomatik). `CatKnight.fbx` ve `CatKnight_Base.jpg` metada okunabilir (`isReadable: 1`).
- Hançer ucu ileri (önizlemede görüldü). Aldric ekipman sekmesi; Kor Yürek Aldric'in elinde; köprü sahnesinde Aldric görünür.

**Kodlandı, derlendi, oyunda/karede DOĞRULANMADI:**
- Hançerler: biri sırtta çapraz (`Hip(1f)`), öbürü sağ belde (`SagBel`); `DaggerScale` 0.62; kınında alev/ışık kapalı (`Rig.SheathLook`). `Builds/Test3` + `dg2` testi bunun için başlatıldı, sonucuna bakılmadı.
- Aldric: kılıç ölçeği 1.15 (`AldricSwordScale`), `TwoHandedGrip` açık + ucu ileri (0.05, 0.22, 0.97). Önceki karede sol el kabzada DEĞİLDİ; göğüs kontrolü kaldırıldıktan sonraki hali incelenmedi. `GroundSnap` her Aldric'te; yakın dövüşte `engaged` gecikme payı + `Unit.StopNow`.
- İç içe girme: `Unit.Separate` (bütün birimler, kare başına en çok 0.12 m), yakın dövüş durma mesafesi yarıçap toplamı + 0.1.
- Seviye temposu: XP 260+190/sv, dereceler Sv 1/4/7, ulti 8, Gölge Adımı 10, bölüm başı en düşük 1/4/4/7/10. Boss dengesi bu eğriyle denenmedi.
- Bu değişikliklerle tam bot koşusu bitmedi: run69 yarıda durduruldu, run70 sürüyordu. Son hatasız tam koşular run65-67 (bu değişikliklerden ÖNCE).

**Bilinen eksikler:** bot botHasar x8 olduğu için tempo/denge ölçmez; B1 ~30. sn bot çama takılır ve kahraman o karede görünmez (oyuncuda denenmedi); B2 bulmacaları hiç oynanmadı; süslü pelerin modeli repoda bulunamadı (kullanıcıdan istenecek); `Gear.OnlyAldricWearsGear` açık; `CapeHide` sınıfı kullanılmıyor (silinebilir).
**Sıradaki:** `dg2` sırt kareleri → run70 sonucu → Aldric iki el/duruş kareleri → elle oynama.

## 2.12 öğle — çarpışma, menzil, Aldric iki el, rogue yürüyüşü, boss kamerası
- **Birim çarpışması:** `Unit.BlockByUnits` — hareket başka birimin içine giremez, kenarından kayar (iç içeyse yaklaşamaz, uzaklaşabilir). `Separate` tam ayrıştırır (kare başına ≤0.35 m), `Update`'teki eski yumuşak itme kaldırıldı. Ara sahnede kapalı.
- **Menzilden vuruş:** `Unit.MeleeStop(self, target)` = max(%90 (menzil + hedef yarıçapı), yarıçaplar + 0.25). Kahraman, Aldric, düşman, müttefik hepsi bunu kullanır.
- **Aldric iki elli savuruş:** `TwoHandedGrip.SwingPose` — elde tek elli klip olduğu için kollar IK ile koddan sürülür: çapraz kesik (attack), yatay biçme (attack2), tepeden darbe (slam). Anahtar kareler göğüs merkezine göre kol boyu biriminde; vuruş anı `ImpactAt` (0.5). `ArslanAI.Strike` sırayla çapraz → yatay → (bazen) tepeden; hasar/ses kılıç inerken, toparlanana dek yürümez. Oynanan Aldric (Ara Bölüm) 0.8 sn savuruş.
- **Kedi rogue yürüyüşü** (`Rig.RogueGait`, Vulpera rogue havası): dizler bükük + kalça alçak (yürürken 22°, savaşta dururken 14°, kınında dururken 0), gövde öne eğik, kafa ileri + kolaçan, hançerler aşağıda/yana açık, adım klibi %18 hızlı (`RogueStride`). Ara sahnede dik.
- **Sırttaki silahlar:** Aldric sırt soketi pelerinin 0.24 m dışında (`AldricCapeGap`), kedinin sırt hançeri 0.12 m boşluklu (`CatBackGap`). Karede henüz doğrulanmadı.
- **Boss arena kamerası:** `CameraRig.BossFocus` (`Story.BossFight` atar/temizler) → `BossCamActive`: kahraman–boss arası (kahramana yakın, arena içinde), 20–26 m, 52°; sağ tık/iki parmak döndür-eğ (25–80°), tekerlek/sıkıştır 12–38 m; otomatik arkaya geçmez. Bu sırada `Chase` false → WASD ekrana göre. Ara sahnede normal; boss ölünce arkadan kameraya döner.
- Bot `-skilltest`: kedi yürüyüşü yandan/önden (`sk_walk_*`), Aldric savuruşu (`sk_swing*`), 6 fareli kalabalık (`sk_crowd_*`).
- Not: daha önce kedinin arkasında görülen beyaz üçgen = yerdeki görev yön oku (pelerin kalıntısı değil).

## 2.12 öğleden önce — WoW düşmanları, heroic boss mekanikleri, kale, simgeler (kullanıcı işte)
- **Kullanıcı kuralları:** "oyunda hiçbir şey acele olmasın, sindire sindire oynansın"; boss yetenekleri heroic raid gibi, amatör olmasın; bot da normal oyuncu gibi yavaş oynasın, her kareye bakılsın.
- **Yetenek temposu:** bölüm seviye tavanı (`Hero.ChapterMaxLevel` 3/6/6/9/13, tavanda XP birikmez); bölüm başında kayıt bölüme göre kırpılır (fazla seviye, sonraki bölümlerin kalıntıları, uymayan dereceler → puan iadesi). Yetenek açılma seviyeleri: Q1, E2, C3, Ay Adımı 4, ulti 8, Gölge Adımı 10. (Kullanıcının kaydı Bölüm I'de Sv 13'tü → hepsi açılıyordu.)
- **Heroic mekanikler** (`Gameplay/RaidMechanics.cs`, BossAI partial): `SafeZones` (arena patlaması, ışık halkasında dur), `FrontalCone` (önden yelpaze), `MarkTarget` (kahramanı izleyen daire, patlar + yerde alan → kenara taşı), `InterruptibleCast` (mor çubuk; kesilmezse etkisi olur). `TelegraphMul` 1.25 (uyarılar uzun), `PaceMul` 1.3 (yetenek arası).
  - Gnasher: Yaran Savuruş (koni). Muhafız: Ay Tutulması (güvenli halkalar). Shadewing: Alev Nefesi (koni) + Kavurucu Damga (işaret, ateş). Kral: Karanlık Onarım (kesilebilir iyileşme) + Veba İşareti (zehir). Nyxmaw: Gölge Çöküşü (güvenli halkalar, evre 2+).
- **DBM zamanlayıcı** (`UI/BossTimers.cs`): boss çerçevesinin altında "Sıradaki: X 6.2"; sıradaki yetenek önceden seçilir (`RollNext/TakeNext`). Boss büyü çubuğu gerçek süreyle dolar, kesilebilirse mor.
- **WoW çöp düşmanlar:** isim çubuğunda büyü çubuğu (`Unit.BeginCast/Casting/Interrupt`; kesilebilir mor). Kahramanın yeteneği (kullanımdan sonraki 1.1 sn, dönüşte 1.8) kesilebilir büyüyü keser (`Hero.AbilityHitUntil`); sersemletme her büyüyü bozar. Büyücü: Şifa Dalgası 2.2 sn + Zehir Oku 1.4 sn (kesilebilir). Okçu: Ok Yağmuru (alan). Sapancı: Nişanlı Atış (kesilebilir). Asker: Yarık (kanama). İri: %30'da Çılgınlık. Kalkan Darbesi/Ezici Darbe uyarıları uzadı.
- **Kale (B3):** `World/CastleKit.cs` koddan sur (kaide, ölçekli taş doku, payandalar, iki yüzde mazgal, ok mazgalı, yosun, mor sancak, duvar meşaleleri) ve kule (mazgallı taç, sivri çatı, pencereler, sancak). `Props.Wall` WallSegment modeli yoksa bunu kullanır. 3 mancınık sur içinde.
- **Mancınık yıkılabilir:** `RatCatapult` artık kendi `Unit`'i olan (320 can × bölüm, `immovable`) düşman; yıkılınca XP/altın, mürettebat ölünce de yıkılır.
- **Simgeler:** My Assets paketlerinden elle eşleştirme (`PackLinker.IconPicks`); efsaneviler için kullanıcının ChatGPT görselleri `Resources/UI/Icons/item_{id}.png` (öncelikli).
- **Kedi sırt hançeri:** kabza sağ omzun üstünde, bıçak sırttan boşluklu çapraz (sırt yuvası bel hizasındaydı, bacaklarda kayboluyordu).
- **Bot:** varsayılan normal hız (hasar x1, mana gerçek, hep ölümsüz); eski hızlı mod `-fast`. Raid davranışı: güvenli halkaya koşar, işareti kenara taşır, kesilebilir büyüyü keser.

## 2.12 öğle — QA turları run72-74 (normal hızda bot, kareler incelendi)
- **Bot:** varsayılan normal oyuncu (hasar x1, gerçek mana, ölümsüz); `-fast` eski hızlı mod. Ulaşılamayan düşmanı 8 sn sonra 30 sn yok sayar (boss hariç). Son tam koşu run74: 19.5 dk, 0 hata (B1 204 sn, B2 210, Ara 337, B3 186, B4 218).
- **Düzeltilenler:** boss ölünce yardımcılar dağılır (`Story.DispelAdds`; B3'te kafes arkasına sıkışan fare 12 dk kilitliyordu); tüm boss dövüşlerinde arena kamerası `UI.SetBoss` üzerinden (Nyxmaw dahil), mesafe 15-21 m; is rengi duman (`PackFx.SpawnTinted`); altın çift yön oku; Ara Bölüm yumuşak kar yamaları; taht salonu ışığı 0.85; çıkış yarığı + ay aynası + rünlü kaide yeniden; **Bölüm III ilk 10 sn siyah** → `CameraRig.SnapTo` çekim modunu kapatmıyordu (kamera Ara Bölüm mağarasında kalıyordu).
- **Stealth (V, eski Gölge Adımı İnfazı):** hedef seçili olmalı; 1. basış 10 sn gizlilik (`Unit.stealthed`, düşmanlar hedef alamaz, %55 hız, şeffaf titreşen gölge, `Rig.sneak` çok alçak sinsi yürüyüş, otomatik saldırı yok, başka yetenek bozar); gizliyken 2. basış: arkada belirip ağır çekim infaz. Bekleme gizlilik bitince başlar.
- **Oyun hızı:** `GameManager.Speed` = 0.85 (tüm `Time.timeScale = 1` yerine).
- **Bilinen/sırada:** Gnasher/Muhafız yeni mekanikleri bot hızlı öldürdüğü için her koşuda görünmeyebilir; çok sayıda üst üste hasar sayısı (dönüş vuruşu) sadeleştirilebilir; kale duvarları koddan, Tripo/Meshy surları gelirse daha iyi olur.

## 2.12 öğleden sonra — SON DURUM (yeni oturum buradan devam etsin)
**Yapılanlar (hepsi commit'li):**
- Kedi yetenekleri sade: Q Kılıç Savuruşu, E Fırtına Dönüşü, Shift Ay Adımı (Sv 3), V Stealth (Sv 10), R ulti (Aldric'in Çağrısı, Sv 8). Kutsal Işık (can basma) ve Kombo (T) kaldırıldı; eski kayıtta "light:" puanları iade. Tuşlar kimlikle (`Hero.CastId`), Aldric (Ara Bölüm) eski düzende.
- Stealth: hedef şart; 1. basış 10 sn gizlilik (%55 hız, şeffaf titreşen gölge, `Rig.sneak` alçak sinsi yürüyüş, düşmanlar hedef alamaz, otomatik saldırı yok); gizliyken 2. basış arkadan ağır çekim infaz.
- Oyun hızı `GameManager.Speed = 0.85`.
- **Zorluk ayarı (ölümlü bot mort1 sonucu: B1 kamplarında 4 ölüm, Muhafız/Nyxmaw/Kral ~30 sn'de öldürüyordu):** kedi canı 300 + 55/sv (eski 220 + 48); WoW tarzı can yenilenmesi (5 sn hasarsız %5/sn, dövüşte %0.6/sn); `EnemyAI.TrashDamageScale = 0.65`; `BossAI.BossDamageScale = 0.75` (Unit.TakeDamage'de boss kaynaklı hasar); güvenli bölge cezası %45/%50; her bölüm başında en az 3 can iksiri (`EnsureChapterLevel`).

**Bot test modları (`Core/AutoPlay.cs`):**
- Normal: `Builds/Test6/Purrcival.exe -autoplay -autoplayOut Builds/runN -shotEvery 3 -autoplayChapterTime 1500` (ölümsüz, normal hız; son: run74 19.5 dk 0 hata).
- **Ölümlü (zorluk ölçümü):** `-mortal` ekle → ölümsüzlük yok, can %40 altında iksir, uyarı daireleri/konilerden kaçar (`TelegraphFx.Active`, `ConeFx.Active`), boss'ta ulti; ölünce bölümü yeniden başlatır (bölüm başına 4 ölümde vazgeçer). Logda: `BOSS START/END ... minHp`, `HERO DIED ...`, `CHAPTER n COMPLETE ... deaths= minHp= potionsUsed=`.
- `-skilltest` (yetenek/sırt/yürüyüş kareleri), `-fast` (eski hızlı mod).
- Build: Unity kapalıyken `Unity.exe -batchmode -quit -projectPath . -executeMethod KediSovalye.EditorTools.AutoBuild.Windows -buildPath Builds/Test6 -logFile Builds/b.log` (yeni .cs eklenince iki kez). Exe açıkken aynı klasöre build alınamaz.

**SIRADAKİ:**
1. `mort2` (yeni dengeyle ölümlü koşu) sonucuna bak: `Builds/mort2/log.txt` içinde `HERO DIED|BOSS END|COMPLETE`. Hedef: sıradan dövüşte ölüm yok, boss'ta minHp %15-40 (zor ama kazanılabilir), bölüm başına 0-1 ölüm. Gerekirse `TrashDamageScale`, `BossDamageScale`, kedi canı, iksir ayarla ve tekrar koş.
2. Gnasher Yaran Savuruş / Shadewing damgası karede görülmedi (yavaş boss testi).
3. Dönüş vuruşunda üst üste çok hasar sayısı (sadeleştir), kale surları için gerçek model (Meshy kredisi).

- **mort2 sonucu (yeni denge, 0 ölüm):** en düşük can Gnasher %37, Muhafız %36, Kral %54; Ara Bölüm %81-98, B4 %85-89 (çok kolay). Sonra: Ara Bölüm ve B4'te boss hasarı x1.1 (`BossAI.DamageScaleNow`) — **ölümlü botla henüz denenmedi**, yeni oturumda `-mortal` ile doğrula (hedef minHp %15-40).

## 2.12 öğleden sonra–akşam — SON DURUM (yeni oturum buradan devam etsin)
**Önemli kurulum notu:** Proje bir ara Unity 6000.6 ile açılmış, `Packages/manifest.json` + `packages-lock.json` 6000.6 paketlerine yükselmişti (build açılmıyordu) → git restore ile geri alındı. Projeyi HEP **6000.0.32f1** ile aç. Library 6000.6'dan dönüştürüldüğü için ilk build uzun sürdü, artık normal.

**Yeni Purrcival (Meshy, kullanıcı sitede rig'ledi):** `Models/CatRogue.fbx` (+ `Tex/CatRogue_Base|_Normal`, 11 klip CatKnight'tan `retarget_meshy.py` ile; betik artık GLB girdi + `noembed` argümanı alır). `Models.HeroModel = "CatRogue"`, `HeroHeight 1.8`; yoksa eski CatKnight. Yeni kedide `CapeStrip` yok, `gaitScale 0.35` (rogue çömelmesi/eğilmesi/kolaçan kısıldı), `strideMul 1.0`. Hançerler iki kalça kınında (`CatDaggers(..., hipSheaths)` → SagKin/SolKin). WoW çekme/takma: kollar kalçaya iner (`Rig.drawT`, `SlideTo` gecikmeli). **Dev hançer hatası** (kınındaki hançer 100x, giriş/ara sahnede ekranı kaplıyordu): `Rig.KeepWorldScale` — Meshy/Mixamo kemikleri 0.01 ölçekli.
**Meshy modelleri (kullanıcı sitede üretti, `node Tools/gltf/prop.mjs` ile işlendi):** WallSegment + Tower (B3 kale, kod zaten arıyordu), Moonstone (`Props.Moonstone`: giriş ekranı, Ara Bölüm kaidesi, final; parlama `Props.Glow`), MoonPedestal (mağara + kutlama), DragonEgg (ejder ini yuvaları, mor parlama), TreasureHoard (Nyxmaw ini). Giriş ekranı Ay Taşı hiç görünmüyordu (`KS.Node` yerel konuma `c` eklenmişti, x≈4000) → düzeltildi, artık iki kahramanın arasında. API anahtarında kredi yok (5); kullanıcının 300 kredisi sitede.
**Oynanış/boss:**
- Birleşen WoW hasar yazısı (`FloatingText.Damage`: hedef başına 0.35 sn birleşir, kritik iri/sarsıntılı, "CRIT" yok, en çok 16 yazı).
- Gnasher %50: kalkan yerine `PlatformBarrage` — komuta platformuna sıçrar (dokunulmaz), 2 mancınık kahramanın altına uyarılı gülle, askerler gelir, her atışta kol kaldırıp bağırır ("ATEŞ!" satırları `FireOrders`, Mixamo `Interact`=Yelling Out), sonra yanına sert iniş + 3 sn sersem.
- Muhafız: yürümez, `Characters/GuardianPose.cs` (animatör kapalı, koddan poz): iki elle tepeden ezme (attack/Earthquake), tek ayakla yere vurma (slam, hasar anında iner), dönüş 45°/sn; ölünce Mixamo Death. %55 ara evre: kalkan + saniyede bir tüm arenaya artan hasar (`pulseDamage 6 + 1.6/sn`).
- Evre geçişleri dövüşü durdurmaz: `PhaseTalk` → `Yell` (toast "Ad: söz"), ara evresi yoksa 3 sn kalkan. Öfke konuşması da Yell.
- Ejderler WoW boyu: Shadewing 9 m (r 2.8), Nyxmaw final size 2.2 (~16.5 m), Ara Bölüm 1.8; boss kamerası `BossBaseDist` 30'a kadar. Kullanıcı şimdiki (altın zırhlı) Nyxmaw'ı seçti.
- Konuşmalar WC3 tarzı: konuşan sahnedeyse başının üstünde takip eden balon (`UI.DialogueCo` KonusmaBalonu), kamera her satırda konuşana yüksek/uzak (50°, 15 m), önceki konuşan 14 m içindeyse ikisi birden; anlatıcı/sahnede olmayan → alt şerit. Bulucu `Speakers.Find/Register` (elder kayıtlı).
**Mixamo (kullanıcının Adobe hesabı, Claude in Chrome ile yapılıyor):** Eski `auto_rig.py` iskeletleri "fotoğraf gibi" hareket ediyordu. Akış: `blender -b --python Tools/blender/export_for_rig.py -- <Models/Ad.fbx> <Tex/Ad_Base.jpg> Builds/rerig/Ad.fbx` → mixamo.com Upload → işaretler (çene, bilek, dirsek, diz, kasık; simetri açık) → animasyonlar (ilki **With Skin**, diğerleri Without Skin, koşu "In Place") → `sh Tools/mixamo/grab.sh <Ad> <Klip> "<indirilen.fbx>"` → `blender -b --python Tools/blender/mixamo_combine.py -- Builds/mixamo/<Ad> Builds/mixamo/<Ad>_out.fbx` → `Resources/Models/<Ad>.fbx`'e kopyala. Klip adları: Idle, Run, Attack, Cast, Hit, Death, Victory, Interact.
- **Bitti:** Rat_Kaptan/Gnasher (Mutant Idle/Run/Swiping/Roaring/Dying/Flexing, Hit Reaction, Yelling Out), Rat_Kral (Orc Idle, Fast Run, Standing Melee Attack Horizontal, Standing 2H Magic Area Attack 01, Throw=Interact, Hit Reaction, Dying, Taunt=Victory), Guardian (Mutant Breathing Idle + Mutant Dying; hareketler GuardianPose), Rat_Asker (Orc Idle, Fast Run, Melee Horizontal, 2H Magic, Throw, Hit, Dying).
- **Kalan (aynı akış, `Builds/rerig/` hazır):** Rat_Sapanci (Büyücü de bu modeli kullanır; Throw=Interact, 2H Magic=Cast), Rat_Iri (Mutant seti), Elder.
- **Aldric de Mixamo'ya alınacak (kullanıcı istedi, başlanmadı):** önce `export_for_rig.py` ile `Builds/rerig/Aldric.fbx` (Tex/Aldric_Base). Şimdiki Aldric.fbx'te 10 klip var, hepsi korunmalı: Idle, Run, Attack, Cast, Hit, Death, Victory, **Kneel** (B1 köprü sahnesi + giriş `TitleKnight kneel`), **TitleStand**, **TitleRaise** (giriş ekranı, `TitlePoses.cs` klibi kontrolcüden adıyla bulur). Önerilen Mixamo "Great Sword" serisi: Idle+TitleStand=Great Sword Idle, Run=Great Sword Run (In Place), Attack+TitleRaise=Great Sword Slash, Cast=Great Sword Casting, Hit=Great Sword Impact, Death=Great Sword Death, Victory=Great Sword Victory (yoksa Victory), Kneel=Kneeling. Aynı Mixamo dosyası iki klibe gerekiyorsa `Builds/mixamo/Aldric/` içinde kopyala. Dikkat: `TwoHandedGrip.SwingPose` (ArslanAI vuruşları) kolları koddan sürüyor; Great Sword klipleri gelince iki elle tutuş/savuruş kodu klip ile çakışabilir → karelerde kontrol et, gerekirse SwingPose'u kapat. Rat_Archer/Rat_Shield/köylüler/CatGuard/porsuklar Meshy iskeletli, sorun yok.
- **Ejderler (Mixamo insansı değil):** Shadewing/Nyxmaw/Whelp için Blender'da kanat/boyun/kuyruk zinciriyle uçuş (kalkış, çırpma, süzülme, iniş) ve ateş üfleme klipleri yapılacak (kullanıcı istedi).
**Doğrulanmadı (son build Test8 = build_t8_5: balon/kamera/ejder boyu dahil; Mixamo modelleri, Fire satırları, Guardian ölüm DAHİL DEĞİL):** yeni build + `-autoplay -mortal` koşusu, karelere bak: Gnasher platformu, Muhafız pozu, balonlar, yeni kedinin kını/yürüyüşü, B3 surları.
**Sıradaki (kullanıcının sırası):** 1) Mixamo kalanları + ejder uçuş/üfleme. 2) Boss dövüşleri düzenli. 3) Arena geçişleri: ekran birden kararıp arenaya ışınlanmasın — önce arenaya yürüyerek giriş, hikâye bağlayıcı kısa sahne. 4) Denge: mort3 Gnasher %77, Muhafız %38, Ara Bölüm Shadewing %97 (çok kolay; mekanik gerekiyor, çarpan yetmiyor).
- Giriş ekranı platformu için kullanıcının konsept görseli (yıkık ay tapınağı: sütunlar, kemer, parlayan hilal zemin) henüz Meshy'de üretilmedi (Image to 3D önerildi). İndirilenler'deki `ancient moon shrine diorama.glb` = mevcut TitleDiorama'nın kaynağı.

## 2.12 akşam — Mixamo turu 2 (Aldric, Sapancı, İri, Elder, Shadewing, Whelp)
**Hepsi Mixamo'da riglendi, klipler indirildi, `mixamo_combine.py` ile birleşti, `Resources/Models/`'a kondu (build Test9/Test10 başarılı).**
- **Aldric** (10 klip): Idle=Great Sword Idle (With Skin), Run=Great Sword Run (In Place), Attack=Great Sword Power Slash, Cast=Great Sword Casting, Hit=Great Sword Unblocked Impact, Death=Sword And Shield Falling Back Death, TitleStand=Great Sword Strike A Pose Idle, TitleRaise=Great Sword Powering Up, Victory=TitleRaise kopyası, Kneel=Kneeling On One Knee Idle. `TwoHandedGrip.CodeSwings=false`: klipler zaten iki elli, kollar koddan sürülmüyor (sol el IK kabzada kalıyor).
- **Rat_Sapanci** (Büyücü de): Orc Idle, Running Fast (In Place), Attack=Interact="Throwing An Object From A Standard Pose", Cast=Standing 2H Magic Area Attack 01, Hit Reaction, Dying. Not: ilk iki rig denemesi işaret ekranına geri döndü; çene ağız altına, kasık yukarı alınınca oldu.
- **Rat_Iri**: Mutant Breathing Idle, Mutant Running (In Place), Mutant Swiping, Cast=Mutant Roaring, Hit Reaction, Mutant Dying.
- **Elder**: Old Man Standing Idle, Run=Slow Old Man Shuffle Walk (In Place), Attack=Standing 1H Magic Attack 01, Cast=Standing 2H Magic Attack 01, Hit Reaction, Falling Back Death.
- **Shadewing** (iki ayaklı ejder, gerçek kollar işaretlendi; kanatlar omuzla gider): Mutant seti + **Fly=Flying Idle** (yatay süzülme pozu). Kod: `CharacterImport` "Fly" klibi varsa `Fly` bool + döngü durumu; `Rig.SetFlying`; `WingSpread` havadayken `SetFlying(true)`, klip varsa gövde eğimi 0 (klip zaten yatay). Kanat kemiği yok → koddan kanat çırpma devre dışı.
- **Whelp** (kanatlar kol olarak işaretlendi → kol hareketi = kanat): Mutant seti (Idle, Run, Swiping, Hit, Dying). Saldırıda kanat biraz şişiyor.
- **Nyxmaw yapılmadı:** dört ayaklı, Mixamo insansı rigleyici uygun değil (mevcut elle rig duruyor).
**İndirme akışı değişti:** Chrome mixamo.com'da "çoklu otomatik indirme"yi engelledi (JS ile tıklama denemesi yüzünden). Yükleme Chrome eklentisiyle (`file_upload`), indirme **uygulama içi tarayıcıdan** (aynı Adobe oturumu; karakter değişince sayfayı yenile). İndirilen dosya İndirilenler'e `<uuid>.tmp` adıyla düşer → `sh Tools/mixamo/grab_latest.sh <Ad> <Klip>`. Kullanıcı Chrome'da mixamo.com için çoklu indirmeye izin verirse eski `grab.sh` akışı da çalışır.
**Doğrulanmadı:** Shadewing/Whelp oyunda (Test10'a Whelp dahil değil → yeniden build), Aldric Ara Bölüm savuruşları, Elder/Sapancı karelerde.
- **Kullanıcı istekleri (2.12 akşam, ikinci tur):** ejderler büyüsün → `Models.DragonGrow = 1.25` (Shadewing/Nyxmaw model boyu + Unit radius/attackRange/hpBar); boss arenaları genişlesin → `ChapterBase.ArenaGrow = 1.3` (`EnterArena` içinde Tripo arena ölçeği + halka yarıçapı + ışık konumları birlikte; duvar ölçümü hâlâ halkayı duvara göre kırpıyor). Rat_Asker Mixamo sürümü zaten oyunda (14:24, 7 klip).
- **"Eski ejderler":** İndirilenler'deki `dragon 3d model_Clone1.glb` = şimdiki Nyxmaw'ın kaynağı (aynı 10295 vertex), dört ayaklı → Mixamo'da riglenemez, eski elle rig kalıyor. `dragon armor 3d model_Clone1.glb` (mavi, insansı iblis-ejder) Mixamo'da 3 kez (Standard ve No Fingers LOD, farklı işaretler) riglenemedi (kollar kanat/gövdeye değiyor olabilir) → Shadewing şimdiki mor Mixamo'lu model. Mixamo için GLB→FBX: `Tools/blender/glb_for_rig.py` (Base dokuyu jpg olarak da çıkarır, Builds/rerig/new/).
- run75 (Test9, büyütmelerden önce): 5 bölüm hatasız, ölüm yok. Ara Bölüm ejder mağarası çok karanlık (kullanıcı karanlık sahneleri fark eder) → ışık artırılmalı.

## 2.12 gece — Nyxmaw ilk sürüme döndü + Mixamo + taht sahnesi (kullanıcı istedi)
- **Nyxmaw = kullanıcının Tripo'da ürettiği İLK ejder** (commit 9c13641, "massive_quadruped_dragon", mor; Tex/Nyxmaw_Base.jpg zaten onun). Altın zırhlı (Tripo topluluk klonu, telif riski) bırakıldı. Bağ pozu dik → **Mixamo'da riglendi**: Idle=Mutant Breathing Idle, Run=Mutant Running, Walk=Mutant Brutal Walk (In Place), Attack=Mutant Swiping, Cast=Mutant Roaring, Spin=Mutant Jump Attack, Hit, Death=Mutant Dying, **Sit=Sitting With Breathing Idle, StandUp=Standing Up From Seated Position, Fly=Flying Idle**. Kaynak: `Builds/rerig/Nyxmaw_orig.fbx` (export_for_rig ile 9c13641 FBX'inden).
- Mixamo kanat zarını el/parmak kemiklerine bağladı. Eski elle rigin kanat kemiklerini ağırlıklarla eklemek denendi; zar yırtıldı (eski rig zarın yalnız bir kısmını kanada bağlamıştı), vazgeçildi. **`WingSpread` kanat kemiği yoksa `mixamorig:LeftArm/ForeArm` (sağ da) çırpar** → Nyxmaw ve Shadewing'de kol+kanat çırpışı.
- `CharacterImport`: eşlenmemiş her klip kendi adıyla durum (Sit/StandUp/Walk); "sit" döngü. `Rig.PlayState(ad)` ara sahnede oynatır.
- **Final (Chapter4):** salona düşünce Nyxmaw kuzeydeki tahtında oturuyor (`BuildThrone`: kaide, oturak boyun %24'ü, kolçak, yüksek sivri arkalık, ay kristali + mor tutulma halkası, iki sütun, güçlü mor nokta ışığı + tepeden ay huzmesi). Diyalog (Nyxmaw balonu başında: `Speakers.Register(id, t, height)`) → StandUp → Entrance → `NyxWalk` ile yavaş yürüyüş + diyalog → savaş. **WyrmAI.AirGale "Göksel Kanat Fırtınası"**: savaşın ilk yeteneği (sonra faz 1+ ara sıra): kanat çırparak havalanır, hedefe 3-4 uyarılı kanat darbesi (hasar + geri savurma), sert iniş. Ara Bölüm genç Nyxmaw da aynı modeli/yeteneği kullanır.
- run78 (Test12): final hatasız 211 sn; taht karelerinde ejder ve taht görünür. Ara Bölüm ejder mağarası hâlâ karanlık.

## 2.12 gece (2) — sırttan kanat rigi, iri bosslar, her boss'a özel giriş sahnesi
- **Kanatlar sırttan:** Mixamo sırttan yüklemede (180° çevrilmiş, kanatlar kol olarak işaretli) 3 kez başarısız (ön kollar çakışıyor). Bunun yerine `Tools/blender/wing_rig.py`: Mixamo (önden) rigli ejdere `WingLeft1/2`, `WingRight1/2` zinciri (Spine2 altında, kök→kanat eklemi→uç) eklenir; zar köşeleri (kol/el/parmak kemiğine bağlı ya da yana açılmış, ince kol + öndeki pençe hariç, bacak/gövde hariç) kanat zinciri + en yakın omur (Hips..Spine2) arasında uzaklık^-4 ile ağırlıklanır. Önizleme oyundaki gibi ön eksen etrafında kaldırma/indirme. Nyxmaw ve Shadewing'e uygulandı (`Builds/mixamo/*_wings.fbx` → Resources). Nyxmaw'da ön pençe çevresinde birkaç küçük gerilme kalabilir.
- `WingSpread.Bone` artık `mixamorig:` önekli adları da bulur (eski elle rigde de önek vardı, kanatlar hiç çırpılmıyordu!). Kanat kemiği yoksa kollara düşer.
- **Bosslar iri:** `Models.BossGrow = 1.3` (Gnasher 3.2→4.16, Kral 3.0→3.9, Muhafız 4.6→6.0 m; radius/hpBar/attackRange de).
- **Boss girişleri (hepsi farklı):** Gnasher sersem kedinin tepesinde tayfasına bağırır (Interact), tayfa tezahürat, kas gösterisi (Victory), kükreyip yere vurur. Muhafız kapıda mor çatlaklar arasından yerin altından yükselir (`rig.airY` -boy→0) sonra yürür. Kral sırtı dönük çalıntı Ay Taşı parçasına bakar, konuşurken döner (`TurnUnit`), alay (Victory), asasını vurup mor sütun. Ara Bölüm Shadewing gökten kanat çırparak dikine iner (`SkyLanding`). Genç Nyxmaw kaidenin başında Ay Taşı'na pençe atarken bulunur, Aldric'in sesine döner, kükrer. Final Shadewing kraterin üstünde daire çizip dalışla konar. Final Nyxmaw tahtta (önceki bölüm).

## 3.12 — ARENA (PvP) modu, dal `arena-pvp` (hikâyeye ara verildi; oyunda denenmedi)
**Ayrı tutuldu:** kod `Scripts/Arena/` (namespace `KediSovalye.PvP`), kayıt ayrı (`PlayerPrefs "purrcival_arena_v1"`: puan, en iyi puan, G/M, Ay Sikkesi, silahlar), kendi tuvali (`ArenaUI`). Hikâyeye dokunan tek yerler: ana menüde **Arena** düğmesi (`UI.ShowTitle`), `GameManager.StartArena()`, `UI.HideForMode()`, duraklatmada "Restart Chapter" arenada gizli.
- **Akış (`ArenaMatch`):** Lobi (unvan/puan/sikke, şampiyon seçimi Purrcival-Rogue / Aldric-Warrior, Efsanevi Cephanelik) → Join Queue (3.5–8 sn arama, "Opponent found" VS ekranı) → yükleme ekranı (`Resources/Arena/Loading_{id}.jpg` varsa o, yoksa harita renginde ışıma; ad, alt başlık, ipucu, yüzde) → bekleme odası, kapıda geri sayım (1. tur 35 sn, sonrakiler 20 sn; 1'e gelince parmaklık yere iner) → dövüş → 3 tur (2 alan kazanır, tur 3 dk; süre dolarsa can yüzdesi fazla olan).
- **Rakip:** şimdilik yapay zekâ (`ArenaBrain`, puana göre zorluk); aynı yetenek/kuralları kullanır. Çok oyunculu gelince yerine ağdaki oyuncu.
- **4 arena (`ArenaMaps`, koddan, hikâye arenalarının büyütülmüşü):** Moonfall Sanctum (ay tapınağı, gece), Pawhaven Square (köy, akşam), Frostpeak Summit (dağ), Throne of Gnawrath (kale). Ortak: 24 m yarıçap, köşelerde 4 kalın sütun (görüş kesme), kuzey/güney kapılı bekleme odaları, ortada yarı alan çizgisi (güney altın = oyuncu, kuzey mor = rakip).
- **Sınıf buff'ı (odada B ya da düğme; unutulursa kapı açılınca kendiliğinden):** Rogue *Moonshade Venom* (her vuruş 9/sn x4 sn zehir + %30 yavaşlatma). Warrior *Lionheart Fury* (her isabet +%5 hasar, 5 yığın; 5'te yavaşlatılamaz).
- **Rogue (Enerji):** 1/Q Sinister Strike, 2/E Fan of Knives, 3/Shift Moon Step (yuvarlanma, yavaşlatmayı siler), 4/V Stealth (kalıcı; sadece hasar verince/alınca bozulur; sinsice %60 hız; savaşta ya da rakip 14 m içinde görürken kullanılamaz — sütun arkasında görüş kesilirse olur), 5/R Moon Execution (3x; gizlilikten + arkadan +%30).
- **Warrior (Öfke):** 1/Q Lion Strike, 2/E Lionheart Onslaught, 3/C Charge (6–25 m görünür hedefe, sütun arkasına da; 1.2 sn sersem), 4/F Battle Shout (hedefsiz, 10 m; gizli rogue açığa çıkar ve 4 sn gizlenemez, +%10 hasar), 5/R Lion's Flame.
- **Minyonlar:** dövüşün 10. sn'sinde ortada Moon-Mad Brute (1500 can, yer sarsıntısı) + doğu/batıda 2 fare; her 45 sn yeni fare dalgası. Brute'u son vuran kendi yarısındaysa *Brute's Might* (+%20 hasar, kendi yarısında); karşı yarıya geçince kalıcı kaybolur. Fare öldürmek %6 can + 15 kaynak.
- **Rank/ödül:** Elo (K=32), unvanlar Novice/Combatant 1200/Challenger 1400/Rival 1600/Duelist 1800/Gladiator 2100. Ay Sikkesi: galibiyet 40+10/tur, mağlubiyet 12+6/tur. Efsanevi silahlar (`ArenaShop`): her şampiyona 3 (Challenger 350, Rival 700, Gladiator 1500 sikke; +%4/7/10 hasar, silah rengi parlama). İlerde mağaza/ücretli.
- **Yapılacak:** oyunda dene (henüz denenmedi), denge (tur 1–2 dk hedefi), 4 yükleme görseli (ChatGPT), mobil kontroller (joystick) arenada yok, 2v2.
- **3.12 akşam güncellemesi (Arena2 build'i, kullanıcı denemesine verildi):** Haritalar artık hikâyenin 3D boss arenaları (DragonSanctum 54, GnasherArena 56, MountainArena 56/180°, ThroneArena 56; halka duvardan ölçülür, `[PvP]` log satırı). WoW düzeni: başlangıç odaları arenanın içinde iki uçta (duvar modeli `Props.Segmented`, artık public), 4 eşit sütun (R×0.52 köşegen), ortada `ArenaBarrier` (gömülü taş + altın kakma + nabız atan ay rünleri, kapalıyken ışık perdesi). Kapılar açılınca iki yarıya toplu minyon grubu (Brute + 3 fare, yan kapılardan); ikisi temizlenince bariyer düşer (bir yarı bitince en geç 30 sn, toplam en geç 90 sn). İlk Brute'u kesen Brute's Might alır. Tur sınırı 4 dk.
- Zıplama (Space): Mixamo "Jumping While Running" (kedi), "Great Sword Running Jump" (Aldric) + kodla ek yükseklik (`rig.airY`). Aldric **Lion's Tempest** (6/T, Bladestorm benzeri): Mixamo "Great Sword High Spin Attack" döngüde, 4 sn, yürüyebilir, sersemletme/yavaşlatma yok. Klipler `Builds/mixamo/Aldric2/{Jump,Tempest}.fbx`, `Builds/mixamo/CatRogue/Jump.fbx`; `mixamo_combine.py` Jump/Tempest'te yatay kalça hareketini sabitler. Mixamo'da şu an yüklü karakter: CatRogue.
- Yükleme görselleri `Resources/Arena/Loading_{moonfall,pawhaven,frostpeak,gnawrath}.jpg` (kullanıcının ChatGPT görselleri). Test başlatma: `Purrcival.exe -arena` (menüye uğramadan sıraya girer).

## 4.12 — Arena WoW/WotLK cilası (dal `arena-pvp`, commit edilmedi)
- **Kale-arenalar (`ArenaMaps.Fortress`):** Tripo boss kabukları kaldırıldı. Düz döşeme (R=30) + sur halkası (R+2.6, 16 kiriş, haritanın duvar modeli: TempleWall/VillageWall/WallSegment) + 8 kule (Moonfall: ay taşlı sütun, Gnawrath: RatWatchtower, diğerleri Tower) + sur içi meşale/sancak + sur dışı temaya göre manzara (evler/çamlar/fare çadırları/tapınak kemerleri) + ortada küçük LoS parçası (MoonPedestal / Well / DragonEgg / TreasureHoard; `pillars` listesine eklenir).
- **WotLK hissi:** raid-warning duyuruları (`ArenaUI.RaidWarning`: "Thirty/Fifteen seconds until the Arena battle begins!", "The Arena battle has begun!"), hazırlıkta "Arena Preparation" buff'ı, maç sonu WoW skor tablosu (Killing Blows, Damage Done/Taken, Dodges, Rating ±; `ArenaMatch.Match*` alanları tur tur toplanır).
- Düzeltmeler: karakter penceresi modeli kameraya bakıyor (yaw −20), cephanelik satırlarında ikon/yazı çakışması, rogue AI gizlenip sonsuza dek saklanmıyor (5–9 sn sonra açılışla döner), Aldric hücumda yuvarlanmıyor, saldırı klipleri kırpıldı (doğal hız).
- Bot: `Builds/Arena9/Purrcival.exe -arenabot -arenaMatches 4 -arenaOut <dir> -arenaSpeed 1.6` (sonuç ekranı da `m{n}_sonuc` olarak çekilir).
- **4.12 gece (devam):**
  - **Aldric animasyonları baştan (Mixamo Great Sword seti, `Builds/mixamo/Aldric3`):** eski koşu klibi aslında yuvarlanma içeriyordu (kalça 165° devriliyordu → "Aldric hep yuvarlanıyor"); bekleme/saldırı klipleri tek elliydi (eller 0.34–0.7 ayrık, dev kılıç havada). Yeni: Idle, Run, Backward Run, Power Slash (Attack, kılıç 0.72 sn'de iner), Downward Slash (Attack2, 0.57 sn), Combo Slash, Unblocked Impact, Jump (kalçayı kendisi kaldırır, kod ek yükseklik vermez), Spell Casting, Draw/Sheathe geçişleri, Strafe Left/Right Run, 90° Turn L/R. Hepsinde eller kabzada (0.11–0.19). `ArslanAI.SwingDur/SwingImpact/Swing2Dur/Swing2Impact`.
  - Kılıç ekseni çalışma anında: `TwoHandedGrip.Start` bekleme pozunda sol elden sağ ele yönü ölçer, kabzayı iki elin ortasına oturtur (`Rig.SetWeaponHomeLocal`).
  - **Strafe + yerinde dönüş (iki karakter):** `CharacterImport` StrafeL/R (Side parametresi) ve TurnL/R (Turn) durumları; `Rig` hareket yönünü karakterin baktığı yöne göre kendisi ölçer (oyuncu da yapay zekâ da). Kedi: Mixamo Running Strafe L/R + Standing Turn Sans Rotation. `mixamo_combine.py`: TurnL/R kalça yaw'ı sabitlenir, saldırı klipleri de yerinde.
  - Stride: Aldric run 6.27 / back 4.33 / strafe 4.4; kedi strafe 3.6. Aldric hızı 4.8 m/sn.
  - **Mixamo'daki karakter şu an Aldric (Skin.fbx)**; kedi klibi lazımsa önce `Builds/mixamo/CatRogue` derisi yüklenmeli.
  - Silahlar: yalnız Ay Sikkesiyle (`ArenaShop.RankLocks=false`), 2 yeni efsanevi hançer (Venomstrike yeşil 500, Emberclaw turuncu 1000); efsanevi hançerler gri doku + silah rengi (`Resources/Arena/dagger_gray.jpg`). WoW tüccar penceresi, karakter (C)/inceleme yalnız silah yuvası, çanta (B / Shift+B).
  - UI: `ArenaWowUI.cs` (WowKit pencere/yuva/ipucu, GUI Fantasy Kit + RPG icons kopyaları `Resources/Arena/UI|Gear`), arena tamamen İngilizce (`Loc.EnglishOnly`) ve gövde fontu Alegreya (`UISkin.BodyOverride`), WoW tarzı ekran mesajı, maç öncesi "Arena Rules" (yükleme + oda), Brute'u kim kesti tek duyuru + altın aura.
  - Arena: R=34, anıt kanat siperleri + yan siperler, zemin madalyonu/lekeler, sur dibi moloz/mangal, Moonfall/Gnawrath taş avlu; kamera: ters ışın + sur sınırı + küçük süsler çarpışmasız; oda 10.5 m, doğuş kapıya yakın; yapay zekâ engel çevresinden dolaşır (`ArenaFighter.Steer`).
  - Lobi: şampiyon kartlarında canlı 3D model (sürükleyerek döner), sınıf rengi/rozeti.
  - Yapay zekâ "profesyonel": rogue rakibin etrafında döner (yüz rakipte, arkaya geçer), Ay Tozu → arkaya geç → infaz kombosu; warrior Charge'ı yalnız rakip uzaklaşınca, sersemlemiş rakibe Lion Strike → Onslaught, can düşükken Tempest, kovalarken zıplar.
  - Bot ayrı kayıt (`purrcival_arena_bot`); oyuncunun arena kaydına önceki bot koşuları işlenmişti (sıfırlanması kullanıcıya soruldu).
- **4.12 gece (3) — 4 sınıf, ranklar, mini harita:**
  - Ranklar (WoW sezonları): Novice 0, Combatant 1200, Gladiator 1450, Merciless 1700, Vengeful 1950, Relentless 2200, Wrathful 2450. Wrathful silahları (efsanevi) unvan ister, diğerleri yalnız sikke (`ArenaShop.RankGated`).
  - Rogue ikinci hançer: Crippling Poison (%30 yavaşlatma 6 sn), ana el Moonshade Venom (zehir hasarı).
  - **Yeni sınıflar** (`ArenaClasses.cs`, `ArenaFighter` partial): Hunter = Captain Gnasher (`Resources/Models/Hunter_Gnasher.fbx`, Mixamo Rifle seti, koddan blunderbuss, Focus): Aimed Shot (1.4 sn), Powder Shot, Concussive (%50 yavaş), Frost Net (3 sn dondurma), Rat Leap (geri sıçrama), Flare (gizliliği açar). Warlock = King Gnawrath (`Warlock_RatKing.fbx`, Mixamo büyü klipleri, Mana): Shadow Bolt (1.7 sn), Plague Rot (DoT), Dread Squeak (korku, doğrudan hasar bozar), Siphon Life (kanal, can çalar, yavaşlatır), Bone Ward (480 kalkan, `Unit.absorb`), Rat Burrow (geri ışınlanma). Büyüler hareket/sersemletme/korku ile kesilir, görüş kesilirse boşa gider. Hunter 4.5 m altında tüfekle ateş edemez (dipçik).
  - Karşı hamleler: Rogue Ay Tozu büyüyü keser, Ay Adımı kökü kırar; Warrior Charge büyüyü keser, Tempest kök/korkuya bağışık; herkes büyüye karşı siper arkasına geçer (`ArenaBrain.CounterCast`).
  - `ChampInfo` (tek tablo: ad, sınıf rengi, kaynak, can, ikon, tuşlar, sınıf gücü). Sınıf gücü dengelemesi: `-arenaTune` ile bot bütün eşleşmeleri oynar, kazanma oranına göre `Power` ayarlar (PlayerPrefs `arena_balance_v2`), sonuç koda yazılır.
  - UI: 4 şampiyon kartı (canlı model), mini harita (`ArenaMiniMap`), büyü çubukları, Brute's Might 45 sn geri sayım, incelemede düz duruş.
  - CharacterImport: "Armature|X" klip adları sade durum adı oluyor (eskiden Attack2/Combo/Jump hiç oynamıyordu).
  - Mixamo'da şu an seçili karakter: Rat King (Warlock).
- **4.12 → 5.12 sabaha karşı — denge ve son test:**
  - 5 dengeleme koşusu (`-arenaTune`, her biri 12 maç): son değerler `ChampInfo.Power` Rogue 1.02, Warrior 0.85, Hunter 1.06, Warlock 0.96. Son koşu kazanma oranları Rogue %47, Warrior %62, Hunter %38, Warlock %53 (12-16 tur, gürültü ±12).
  - Mekanik ayarlar: Warrior Charge 18 sn / 20 m; Hunter ölü bölge 3.5 m, Rat Leap 12 sn, Frost Net 18 sn, can 2550. Minyonlar menzilli sınıflara %45, yakın dövüşçülere %75 hasar.
  - Yapay zekâ: büyü/nişan sürerken kıpırdamaz; Hunter yalnız CC sonrası kite eder; odadan kapıdan çıkar (`ArenaLayout.Waypoint`), oda duvarları görüşü keser; takılma algılayıcı (`ArenaFighter.Unstick`); anıt-kanat arası yarık kapatıldı; Moon Sight küreleri R×0.45.
  - Oyuncu: yetenekler seçili hedefe (gizlilik hariç), seçili hedefin altında kırmızı halka.
  - Son build: `Builds/Arena28`. Normal hız + beceri 0.95 test: turlar çoğunlukla %4-50 canla bitiyor; 1 tur süre doldu (rogue saklanıp can topladı).
  - Açık işler: Hunter/Warlock için mağaza silahları yok; botun yakın çekim kamerası bazen engel arkasında; Frostpeak kanat kayaları iri.

## 5.12 — ARENA SON DURUM (yeni oturum buradan devam etsin)
- Dal `arena-pvp`, bu noktada commit edildi. Hikâye `main`'de, arena koduna dokunmuyor.
- Derle: `"/c/Program Files/Unity/Hub/Editor/6000.0.32f1/Editor/Unity.exe" -batchmode -quit -projectPath . -executeMethod KediSovalye.EditorTools.AutoBuild.Windows -buildPath Builds/ArenaN -logFile Builds/b_N.log` (yeni .cs eklenince iki kez). Hızlı kontrol: `Tools/compile-check` + `dotnet build --no-incremental`.
- Dene: `Builds/Arena28/Purrcival.exe -arena`. Bot: `-arenabot -arenaMatches 4 -arenaOut <dir> -arenaSpeed 1.0 -arenaSkill 0.95 -screen-width 1600 -screen-height 900 -screen-fullscreen 0` (dengeleme için `-arenaTune`). Bot ayrı kayıt kullanır.
- Sıradaki işler: (1) rogue saklanıp can toplayınca tur süre doluyor — gizlilikte can yenilenmesini sınırla ya da AI'ın saklanma süresini kısalt; (2) Hunter/Warlock mağaza silahları; (3) Frostpeak kanat kayalarını küçült; (4) Warrior biraz güçlü (%62) / Hunter zayıf (%38), daha uzun dengeleme koşusu; (5) kullanıcının arena kaydı (`purrcival_arena_v1`) eski bot koşularıyla kirli — sıfırlama kullanıcıya soruldu.

## 5.12 gün içi — ARENA, commit EDİLMEDİ (yeni oturum buradan devam etsin)
Dal `arena-pvp`, son commit `56b66f1` (push'lu); bu bölümdeki her şey çalışma klasöründe, commit bekliyor (kullanıcı commit'i yeni oturumda isteyecek).
- **Disk:** C doldu; eski build'ler ve bot çıktıları `D:\PurrcivalBuilds`'e taşındı (kullanıcı izniyle). Yeni build'ler yine `Builds/ArenaN` (son: Arena36; bu notlardan sonraki değişiklikler henüz derlenmedi → Arena37 alınmalı).
- **Aldric:** koşu adım ölçüsü düzeltildi (runRef 8.0 / back 4.8 / strafe 4.3, Blender ölçümü); Rig artık gerçek yer değiştirmeyi de ölçüyor (`measuredSpeed`: Charge/sıçrama/itilmede kayma yok, animasyon hızı ≤3.2x). Bekleme odası "flex" (victory) kaldırıldı, sırttaki kılıç +0.35 m yukarı. Arenada dönüş hızı `HeavyKnight.turnMul = 0.85`, yakın dövüşte ±80° vuruş açısı + vuruşta hedefe dönme (eskiden etrafında dönüp hiç sallamıyordu).
- **Lion's Tempest:** Tempest klibinin 35. karesinde sabit poz + `ArenaSpin` 1000°/sn, kılıç yere paralel (`flatBlade`). Oyunda henüz görülmedi — kontrol et.
- **Kedi:** `Rig.NarrowLegs` (legNarrow 0.6): Mixamo kliplerinde bacak açıklığı azaltılır (hikâyede de geçerli).
- **Hedefleme:** gövdeye tıklama (ışın-gövde mesafesi), sol tık seçer / sağ tık saldırır; WoW seçim dairesi (`UpdateSelectionRing`, tıklayınca parlar).
- **Yeni yetenekler:** Rogue Kick (7/G), Vanish (8/X, savaşta gizlenme), gizlilik çubuğu (gizliyken 1 Shadow Pounce 4 sn sersem, 2 Moonfang Ambush 4.2x) — `ArenaAbility.stealthOnly`, UI yuvaları yer değiştirir. Warrior Pummel (7/G). Kick/Pummel 4 sn büyü kilidi (`silenceT`). Hunter Freezing Trap (7/G, `ArenaTrap.cs`).
- **Yapay zekâ:** takılma algılayıcı hız şartı kaldırıldı; devriye 3 sn yaklaşamazsa sonraki sütun; gizli rakip araması son görülen yerden sütun arkaları (`Patrol`); rogue gizlilikte minyonlarla uğraşmaz, bariyer düşene kadar bekler; stun-lock döngüsü (Pounce → vur → Vanish/Dust+saklan → tekrar); Hunter tuzak+Rat Leap, melee dibinden kaçar; herkes Moon Sight küresini alır.
- **Kurallar:** Moon Sight küresi biri 45 sn kesintisiz gizli kalınca çıkar. Brute yerine her yarıda tek **Guardian** (hikâye modeli, 560 can, kapı önünde, hareketsiz; kılıç 1.33 sn / sarsıntı 1.7 sn / uzak hedefe büyü 1.6 sn — Blender'da ölçülen vuruş kareleri). İlk kesen Brute's Might (+%15, 30 sn, her yerde); sonra 3-2-1 sayılır, bariyer düşer. Fareler kaldırıldı. Savaş dışı can yenilenmesi %0.8/sn.
- **Denge:** `ChampInfo.Power` Rogue 0.99, Warrior 0.76, Hunter 1.01, Warlock 1.25 (TuneKey v5). Hunter melee dibinde +%30 hasar yer; Warrior 5 m içinde farelere (Hunter/Warlock) +%35 vurur. Bot ile doğrulanmadı — sıradaki iş.
- **Warlock:** kullanıcının Mixamo indirmeleri (`Casting Spell`, `Magic Spell Pack`): Cast (toplama) + Throw (fırlatma), Area (korku), yeni Attack/Attack2/Interact; eskiler `Builds/mixamo/Warlock_old`. Bone Ward kalkan küresi. Plague Rot el savrulunca çıkar.
- **Hunter tüfeği:** `RifleGrip` her kare iki el arasında; ateşte namlu alevi + duman + geri tepme (`MuzzleFlash`).
- **UI:** lobi yeniden (solda canlı portreli sınıf listesi, ortada büyük döndürülebilir model, sağda WoW PvP penceresi), maç hazır penceresi ve yükleme VS kartlarında canlı portreler, HUD çerçevelerinde canlı 3D portre (`ArenaModelPreview.CreatePortrait`). Arenada X-ray silueti kapalı.
- **Objeler:** `ArenaMaps.AddPropObstacles` (yere basan her süs engel), kamera 1.2 m üstü her katı objeye çarpar.
- **Sıradaki:** Arena37 derle → `-arenabot -arenaMatches 4 -arenaSpeed 1.0 -arenaSkill 0.95` ile izle; Tempest pozunu, Guardian'ı, Aldric kaymasını, kedi bacaklarını görüntüden kontrol et; dengeyi kazanma oranlarına göre ayarla; sonra commit (kullanıcı isteyince).

## 5.12 öğleden sonra — ARENA + HİKÂYE (main'e birleştirildi; yeni oturum buradan devam etsin)
- **Dallar:** `arena-pvp` → `main` birleştirildi (fast-forward), ikisi de push'lu. Artık `main`'de çalışılabilir (hikâye + arena aynı dalda). Eski build/bot çıktıları `D:\PurrcivalBuilds`'te (C doluydu).
- **Aldric saldırıları (asıl hata):** eski "Great Sword Power Slash" klibi dönerek vuruyordu (Blender render: 15. karede arkası dönük) → "kılıcı sallamıyor, kendi etrafında dönüyor". Yeni: Attack = Great Sword Downward Slash, Attack2 = kullanıcının "Two Hand Sword Combo" kesiti (18-44), Lionheart Onslaught = Two Hand Sword Combo'nun tamamı (vuruş kareleri 20/40/51/70). `ArslanAI.SwingDur 1.27 / SwingImpact 0.57 / Swing2Dur 0.9 / Swing2Impact 0.73`. Eski klipler `Builds/mixamo/Aldric3_old`.
- **Kedi animasyonları:** Mixamo'da kedi yeniden yüklendi (birincil karakter). Attack = "Stabbing" (ön el) aynalı, Attack2 = Stabbing (kesit 12-36, saplama 0.27 sn), Run = "Running", Sneak = "Ninja Sneak Walk". runRef 5.39 / sneakRef 2.82 (hikâyede de, Models.CatKnight). Eskiler `Builds/mixamo/CatRogue_src/old_5_12`.
- **Silah kavrama:** `Characters/WeaponFingerGrip.cs` (yeni): animasyondan sonra silah tutan elin parmakları avuca kıvrılır (kedi iki el, Aldric/Hunter iki elli, Warlock sağ el). Botla görsel olarak DOĞRULANMADI — ters bükülme varsa `CurlHand` avuç yönü işaretine bak.
- **Rogue:** Moon Dust (Blind) 8 sn, hasar bozar; AI körleyip kaçar, savaştan çıkıp yeniden gizlenir, Pounce ile açar. Sersemletmeler 4 sn (Charge, Onslaught son vuruş, Pounce, Freezing Trap). Warrior Battle Shout pasifi: 10 m içinde 3 sn %50 yavaşlatma.
- **UI:** WoW tarzı süslü birim çerçeveleri (hikâyenin `UI/HeroFrame` görseli, rakipte aynalı, canlı portre), gri kutusuz "ROUND" başlığı, yazılarda kontur+gölge+altın geçiş (`ArenaUI.Fancy`, `UIGoldGradient`), büyü çubuğu yetenek çubuğunun üstünde. Yükleme ekranı: kurallar tek tek belirir (`RevealRules`, ekran `LoadingMinTime` kadar kalır), canlı portreli VS kartları.
- **Arena görüntü:** zemin katmanları ayrıldı, ortadaki yıldız çizgileri mat altın + sabit ışık (yanıp sönmez), kamera near 0.25 / far 300 (z-fighting), objeler çift yüzlü (`ArenaMaps.DoubleSided`), Guardian kapı ile bariyer arasında + işaret dairesi, kapı eşiğinde kalma düzeltildi.
- **Teşhis:** bot DIAG satırında `anim=` `as=` `mv=` `slide=` `idleMove=` (Rig.slideSec/idleMoveSec). Arena39'da Warrior idleMove ~3.9 sn (yürürken Idle klibi) — incelenmeli.
- **Sıradaki:** yeni build (Arena41) → bot ile parmak kavrama, Aldric yeni saldırıları, kedinin saplamaları, yükleme ekranı kurallarını görüntüden kontrol; Warrior idleMove sebebi; hikâyede kedi koşusu/saldırısı kontrolü.

### 5.12 — Arena40 bot koşusu bulguları + yapılacaklar (yeni oturum)
- **Sonuçlar (kısmi):** Rogue–Warrior 2:0 (Rogue %6 / %22 canla), Warrior–Hunter 1. tur Warrior %18 canla.
- **Hareket teşhisi:** Warrior idleMove 2.3 sn (yürürken Idle klibi — önceki 3.9), slide 1.3 sn; Hunter/Rogue ≤1.2. Aldric'te kodla taşınan anlarda (Onslaught adımları, Charge sonu?) Idle'da kalıyor — `Rig` Idle→Run geçişi Speed parametresine bakıyor, kodla taşımada `speed01` düşük kalıyor olabilir.
- **Görüntü:** Aldric Attack2 (kombo kesiti) kılıcı omuz üstüne kaldırıyor (iyi). Attack (Downward Slash) bir karede kılıç gövde önünde yatay — savuruşu kare kare kontrol et. **Aldric HUD portresi** yüz yerine kask tepesini gösteriyor → `ArenaModelPreview.FrameHead` (Aldric için kafa kemiği/kamera yüksekliği). Parmak kavrama bu açıdan görünmüyor: botun `CloseUp`'ına ellere yakın bir kare ekle.
- **Bot kamerası** bekleme odasında hâlâ bazen parmaklık arkasında (yalnız bot görüntüsü).
- **YAPILACAK — Buff/debuff simgeleri:** Bufflar şu an yazı. WoW gibi simge satırı yap (çerçevenin altında küçük kareler + kalan süre + fareyle açıklama), simgeler `Resources/Arena/Icons/{ab_*,buff_*,debuff_*}.png`'den yüklensin, yoksa eski simge. Kullanıcı simgeleri ChatGPT'de yapacak; liste (şablon: "World of Warcraft style square ability icon, 512x512, hand-painted fantasy art, dramatic rim lighting, dark vignette at the edges, no text, no border, no frame, centered subject: ..."):
  - Rogue: ab_sinister, ab_fan, ab_moonstep, ab_stealth, ab_ambush, ab_dust, ab_kick, ab_vanish, ab_pounce, ab_garrote
  - Warrior: ab_shout, ab_tempest, ab_pummel (lionstrike/onslaught/charge mevcut)
  - Hunter: ab_aimed, ab_powder, ab_concussive, ab_net, ab_disengage, ab_flare, ab_trap
  - Warlock: ab_bolt, ab_rot, ab_fear, ab_siphon, ab_ward, ab_burrow
  - Buff/debuff: buff_venom, buff_lionheart, buff_keeneye, buff_pact, buff_might, buff_moonsight, buff_prep, debuff_frozen, debuff_locked, debuff_fear, debuff_slow, debuff_stun, debuff_revealed
  - Gelen görselleri 256x256'ya kırp, `ArenaAbility.icon` ve buff satırına bağla.
- **Arena40 son sonuç (2 maç oynandı):** Warrior–Hunter 1:2 (Hunter %30 ve %67 canla) → Hunter, Warrior'a karşı hâlâ güçlü; Warrior gücünü/yakın hasar bonusunu ya da Hunter kaçışlarını (Rat Leap 12 sn, Frost Net, Trap 4 sn) yeniden dengele.

## 3.12 sabah — Arena41/42 (kullanıcı işte; main'de, commit EDİLMEDİ)
- **Arena41 bot (4 maç, hız 1.0, beceri 0.95):** Rogue–Warrior 2:1 (Rogue), Warrior–Hunter 2:0 (Warrior %69/%19). Arena40 ile toplam Warrior–Hunter 3:2 → denge sayılarına dokunulmadı; Rogue Warrior'a karşı 4:1 önde, sıradaki dengeleme ona bakmalı.
- **Aldric kayması:** `Rig.animSpeed01` = max(speed01, ölçülen gerçek hız / runRef); kodla taşınan anlarda (Charge, Onslaught, itilme) Idle yerine koşu klibi.
- **Portre kadrajı:** `ArenaModelPreview` kafayı her kare (animasyondan sonra) izler, Head–HeadTop_End arası yüz ortası.
- **Parmak kavrama:** `WeaponFingerGrip` avuç yönü artık silahın uzun ekseni üzerindeki en yakın noktadan (sap); ters bükülme riski azaldı.
- **Buff/debuff simge satırı:** `ArenaBuffRow` (ArenaWowUI.cs): çerçeve altında kare simgeler, kalan süre, yığın, fareyle WoW ipucu, debufflar kırmızı kenar. Simge: `Resources/Arena/Icons/{buff_*,debuff_*,ab_*}.png`, yoksa eski üretilen simge.
- **Ayak simgesi:** Frost Net'in parlak buz diski kaldırıldı (kullanıcı: "karakterin ortasındaki halka"); sersem/korku/donma/kör/yavaşlama ayakta kameraya dönük küçük debuff simgesi (`UpdateFeetIcon`).
- **Gnawrath:** mor ana ışık bütün zemini boyuyordu → sıcak meşale ışığı; zemin ve orta madalyon koyu sıcak taş (mor yalnız vurgu).
- **Sakin mod oyalanması:** Aldric (Mixamo'ya Aldric yüklendi → "Great Sword Admiring Idle" = FidgetAdmire, "Great Sword Strike A Pose Idle" = FidgetPose, `Builds/mixamo/Aldric3`), kılıcı çeker, klibi oynar, takar. Kedi: Mixamo'da çevirme klibi yok → hançerler kodla kabza etrafında 2 takla (`ArenaFighter.Twirl`). Savaş dışı, kınında, 9-15 sn durunca. **Mixamo'da şu an yüklü karakter: Aldric** (kedi için yeniden yüklemek gerek).
- **Bot silah incelemesi:** `-weaponProbe` → her maçın ilk turunda: bekleme odasında oyalanma yakın çekimi (`_sakin_`), kapı açılınca Guardian gizlenir, tur saati durur (`ArenaMatch.HoldClock`), oyuncu her yeteneği + 2 saldırı + koşu/geri/yana/zıplama/sersem oynar, 2 açıdan HUD'suz kare (`_silah_`). Ellere yakın çekim (`_el_sag/_el_sol`).
- **Silah incelemesi sonuçları (Arena42→48, `-weaponProbe`):**
  - Aldric'in kılıcı her eylemde yana bakıyordu: `TwoHandedGrip` kabza yönünü doğuştan 2 kare sonra ölçüyordu; arenada kılıç sırtta (eller kabzada değil) → rastgele yön. Artık kılıç sırttayken/eylemde ölçülmez, Models'in Blender ölçümlü ekseni kalır. Arena48'de kılıç iki elde dik, savuruşlar doğru. (Aldric'in eldiveninde yalnız işaret parmağı kemiği var: `WeaponFingerGrip.AlignRod` ona uygulanmıyor.)
  - Warlock asası ters (küre yerde): `WeaponFingerGrip.alignRod` asayı yumruk çizgisine (serçe→işaret) hizalar. Kedinin hançerleri de (EnableAlign). Tempest yatay kılıcında ve hançer taklasında hizalama durur (`suspendAlign`).
  - Hunter tüfeği ateşte yana bakıyordu: `RifleGrip` namluyu ateş/nişanda hedefe, beklemede öne-aşağı çevirir.
  - Bone Ward iç içe iki küre gibiydi (paket "shield" + 3 halka) → tek küre.
  - Bot: inceleme kamerası yakın, kök tuval gizli; rakip ve oyuncu gizliliği kırılır.
- **Gnawrath:** mor, hikâyedeki Castle temasından (mor ortam/sis/gölge) geliyordu → `ArenaMaps.GnawrathTheme` (sıcak meşale). Dikkat: static alan sırası yüzünden ilk sürüm null'dı (Arena46/47 harita kurulurken çöktü) → tembel özellik.
- **Büyü efektleri (kullanıcı: WC3/WoW kalitesi, sade):** `ArenaFighter.Vfx` + `PackFx.SpawnRot`; arena anahtarları `a_*` (PackLinks.asset'e eklenen Hovl: Freeze circle, Snow hit, Electro hit, Smoke vortex, Green hit, Snow slash, Portal green, Lightning aura, Electro slash) ve `g_*` her zaman açık. PackLinks.asset git'te yok (ignore) — yalnız ana klasörde.
- **Asset Store (kullanıcı onayıyla hesaba eklendi, projeye İNDİRİLMEDİ):** Free Game VFX Collection (URP, Eric VFX: ateş topu, portal, kesik, isabetler), Free Slash VFX (MaykerStudio), Lightning Bolt Effect (Digital Ruby), Free Poison Orb VFX. İndirmek için Unity Editor → Package Manager → My Assets (ekran kontrol izni masaüstünde onaylanmalı). Gelince: ateş topu → Powder/Lion's Flame, portal → Moon Step/Rat Burrow, yıldırım → Shadow Bolt, zehir → Plague Rot.
- **Açık:** Aldric idleMove ölçümü inceleme koşusunda anlamsız (ışınlama); normal bot koşusuyla tekrar ölç. Rogue gizlenip tur süresini dolduruyor (Arena41/45 Rogue–Warlock 240 sn).
- **Arena49 → 50 grafik turu (kullanıcı: "arenanın ortasında görüntü bozukluğu, her yeri incele"):**
  - **Asıl hata:** `MeshGen.Ring` zaten yatay (XZ) üretiliyor; 18 çağrı ayrıca `Vector3(90,0,0)` döndürüp halkayı DİKİNE kaldırıyordu → yarısı zeminde, "yarım kubbe"/dev yay: Guardian işareti, seçim halkası (kırmızı yaylar), Brute's Might altın yayları, arena kenar halkası (haritanın üstünde dev kemer), bekleme odası doğuş halkası, buz kökü diski, Moon Sight, tuzak; hikâyede LevelBuilder ay çemberleri ve Bölüm 1 aurası. Hepsi `Vector3.zero`.
  - Orta: 8 altın ışın şeridi kaldırıldı (5.12'de kullanıcı "sürekli parlasın" demişti — beğenmezse sade geri konur), madalyon soluk taş, bariyerin orta mühür halkaları kaldırıldı, kaide çemberi yumuşak, bariyer ışıması 0.08.
  - Guardian işaret halkası kaldırıldı. Kafa portresinde parçacıklar kapalı (oyuncu Rogue portresi simsiyahtı).
  - Warlock asası: eksen/baş tespiti yalnız MeshRenderer (silah izi TrailRenderer "en uzun parça" seçiliyordu).
  - Rogue: tur 110 sn'yi geçince saklanma döngüsü biter (`ArenaBrain.LateFight`); gizliyken ve 150 sn'den sonra can yenilenmesi yok (`RegenCutoff`). Arena49: Rogue–Warlock turları 196–240 sn.

## 3-4.12.2026 gece: Arena102-109 (TBC dengesi, mobil, Skirmish)
- **Skirmish**: lobi sekmesi çalışır (`ArenaMatch.Skirmish`): puan/seri/galibiyet değişmez, sikke yarım, sonuç tablosunda puan "—". 2v2 hâlâ "yakında".
- **Mobil kontroller** (`Scripts/Arena/ArenaMobile.cs`): telefonda (ya da PC'de `-mobileUI`) sol alt yüzen joystick (kameraya göre), sağda JUMP/TARGET;
  telefonda tek parmak sürükleme kamera, iki parmak zoom, kısa dokunma = hedef seç + auto attack / yere yürü (`ArenaCamera.ReadTouch`).
  Telefon ayarı: SSAO kapalı, 2 ek ışık, gölge 40 m/1 kademe, 60 FPS. Gerçek telefonda HENÜZ denenmedi (Android modülü eksik).
- **Auto Attack simgesi**: `Icons/ab_autoattack.png` (PIL ile çizilmiş çapraz kılıç, geçici — ChatGPT hakkı açılınca boyalı sürümle değiştir).
  Savaşta açıkken yanıp söner + her vuruşta parlar; savaş dışında sabit (`ArenaFighter.lastSwingT`).
- **Denge (TBC)**: `ArenaFighter.Tempo = 1.15` (tüm hasar), Warrior AI Onslaught/Shout kullanıyor, Hunter yavaşlamış rakibe Aimed atar,
  Warlock yalnız 6.5 m içinde kaçar, AI rakip dibindeyken odadan çıkmaya çalışmaz. **Sersemletme DR** (`Unit.Stun`): arenada %100→%50→%25→bağışık, 15 sn.
  Güç: Rogue 0.99, Warrior 0.75, Hunter 1.04, Warlock 1.30. bot108 (Arena108): raundlar 22-78 sn, 0 STALL, ort. 58 FPS.
- **Performans**: PortraitStudio/ArenaModelPreview kameraları yalnız görünürken çizer (`RtVisibility`) → 45 → 58-60 FPS, tris 5M → 2.8M.
- **Gnawrath kürsü**: taht kenara alındı + `World.SolidPush` (yerdeki birim dolu kürsünün içine giremez; bot107'de Warrior içine gömülüp takıldı).
- **Bekleyen**: Ossuary yükleme görseli + boyalı auto attack simgesi (ChatGPT ücretsiz görsel hakkı 4.12 19:29'da açılır).
  Asset Store ücretsiz efekt paketleri (Magic VFX Ice, Stylized Slash VFX, Hit Impact Effects FREE, Status Effects FREE, Simple Stylized Slash Pack 2,
  Free Stylized Smoke Effects Pack, Cool Visual Effects Part 1 URP): "Add to My Assets" sonrası şartları kabul (Accept) kullanıcı tıklamalı;
  sonra Unity Package Manager → My Assets → Download/Import.
- bot107'de oyun sıfır CPU ile dondu (log 23:29'da durdu, sebep bulunamadı; tekrarlamadı). İzleyici artık log 2 dk durursa "STALE" yazar.

## 4.12.2026: Arena110-113 (Warrior 0 hasar hatası, yol bulma)
- **Warrior bütün turu 0 hasarla bitiriyordu (bot109/110, Hunter'a karşı, Hunter %100 canla kazanıyordu):** Aldric'in kılıcı sallamadan
  0.72 sn sonra iniyor; Arena109'daki `FreeAway` Hunter'ı serbest kaçırınca iniş anında menzil dışına çıkıyordu (d=4.4 > 3.8 → her vuruş boşa).
  Düzeltme (`ArenaFighter.ResolveAuto`): WoW "melee leeway" — vuruş başlarken menzildeyse inişte +2 m pay. bot112'de tur 2'yi Warrior %35 canla aldı.
- **Menzilli atış ve büyüler kaçınılamaz** (WoW): `Unit.NoDodge` (Strike çağrısında, menzilli sınıf ve "melee" dışı etiket). Kaçınma yalnız yakın dövüşte.
- **Bot günlüğü:** `NOHIT` satırı (vuruş işlemedi: hasar, dokunulmazlık, kalkan, kaçınma, seviye farkı), DIAG'a `udmg/inv/y`.
  `-arenaPair warrior:hunter` hedefli deneme (1. maçta oyuncu sınıfı kayıttan gelir, 2. maçtan itibaren zorlanır).
  NOREACH artık bariyer kapalıyken ve 6 sn'de 7 m+ koşmuşsa (kaçan rakip) yazılmaz.
- **Yol bulma:** Gnawrath rampasının yan duvarından geçen yer yolu da engelli (`Platform.CrossesRampSides`); Frostpeak buz kemerinin rampasındaki
  birim yandaki hedefe tepeye çıkmadan bulunduğu yerden yana atlar (kemerin korkuluğu yok).
- **Arena114/115:** Frostpeak tünelindeki birim önce tünel ekseninden karşı ağza çıkar (çapraz yürüyüp duvara sürtünüyordu);
  yakın dövüşçü (Rogue/Warrior) 14 m içindeyse ve canı %35 üstündeyse büyüye karşı sütun arkasına saklanmaz, üstüne koşar (bot110 Ruins NOREACH);
  kamera duvara sıkışıp 2.2 m'den yakına gelince oyuncu modeli gizlenir, gölgesi kalır (`ArenaCamera.FadeClose`; bot113'te Aldric'in sırtı ekranı kaplıyordu);
  okunamayan yuvarlak modellere kutu yerine kapsül kamera çarpıştırıcısı; aynı noktadaki durum yazıları üst üste binmez, satır satır yığılır (`FloatingText.stack`);
  Bone Ward kalkanı: düz mor küre yerine kameraya dönük, kenarı parlak, cam parıltılı baloncuk (`ArenaFighter.BubbleTex`).
- **bot113 (Arena113) dengesi:** Rogue–Warrior 2:1 (55-71 sn), Warrior–Hunter 0:2 (Hunter %51 ve %1 canla; Warrior artık 1100-2300 hasar veriyor),
  Hunter–Warlock 1:2 (Warlock %3 ve %19), Warlock–Rogue 1:1 (118 sn ve 61 sn). Raundların çoğu son vuruşa kadar çekişmeli.
- **Arena116/117:** Warlock zehirle yavaşlamışken Rogue'dan kaçmak yerine %65 yerinde Bolt/Siphon (bot115'te 748 hasarla kaybediyordu; her seferinde
  durunca bot116'da 4:1 Warlock oldu → %65). Kemer "gövdeden geçer" kontrolü gerçek gövde genişliği (aynı taraftaki rakibe giden yol artık açık);
  hedef rampanın yürüme yolundaysa (Frostpeak kapı önü = rampa ayağı) dolanma yok (Rogue kapı ağzında köşe↔çıkış arasında gidip geliyordu);
  Rogue rakibin etrafında dönerken yön duvarla kapalıysa öbür yöne döner; NOREACH korku/sersem/kök/kilit/büyü sırasında sayılmaz.
- **Açık:** Gnawrath kuzeyinde (-5.8, 17.5) Hunter LOS saklanmasında 1-2 sn takılıyor (iki büyük engel + arkasında küçük engel cebi).
  Ruins'te Rogue "counter" durumunda rakibi 6 sn+ bekliyor (NOREACH, wd=0) — kasıtlı bekleme mi, kontrol et.
- **Arena118-121:** Rogue/Warrior canı %35 üstündeyken "counter" ile LOS arkasına saklanmaz (Warlock'a karşı tüm raundu saklanarak geçiriyordu, 576 hasar);
  raid uyarısı ekranda yukarı alındı (-320) ve Guardian uyarısı kısaltıldı; Bone Ward baloncuğu görünmüyordu: neden `Mathf.SmoothStep` (GLSL smoothstep değil)
  kenar alfasını ~0.03 yapıyordu → elle smoothstep. Bot için `ArenaBot.RequestShot(tag)` (raunt başına bir `gorsel_<tag>` çekimi) ve `WardDiag` kalkan tanı satırı.
- **bot119/120 Warlock–Rogue:** Warlock 2:0 (%61 ve %11 canla; Rogue 1052 ve 2128 hasar). Bone Ward 480 → 440 (Arena121).
- **bot121 (Arena121, tam tur):** Warlock–Rogue 2:1 ve 1:2 (Ward 440 ile dengeli), Warrior–Hunter 2:0, Hunter–Warlock 0:2; kalkan baloncuğu görünüyor (oyuncu+rakip).
- **Arena122:** iç içe iki engelde (Pawhaven kuyu+araba) dolanma yanı öbür engelin içindeyse öbür yandan dolanır; `FreeAway` ara noktaları da yoklar,
  hiç yol yoksa kaçmaz (Ossuary kuzey duvarı + direk sırası, Hunter 3 sn sıkıştı); Hunter büyücüye karşı da ölü bölgeden (<5 m) geri adım atar;
  durum yazıları ekran kenarına kıstırılır.
- **bot122 Hunter–Warlock:** Pawhaven 0:2 (Warlock %39/%46, Hunter Aimed rauntta 1 kez), Ossuary 1:2 (Warlock %8 ve %2). Arena123: `CAST`/`CASTFAIL` bot kaydı (Aimed neden kesiliyor).
- **Arena124:** Aimed Shot 2.4x → 2.55x; AI her düşünmede `wantDir` sıfırlar (önceki adımın yönü aynı karede başlatılan Aimed'ı bozuyordu).
  bot124 tam tur: Hunter–Rogue 2:0, Hunter–Warrior 2:0 (Frostpeak), Hunter–Warlock 2:0 (Ossuary), Warlock–Rogue 2:1; 0 takılma, 0 hata, ort. 58 FPS.
- **bot124b (tam turda olmayan eşleşmeler):** Warrior–Warlock 4:0 (Pummel her Fear/Bolt'u kesip 4 sn kilitliyor), Rogue–Warrior 0:4
  (Warrior AI gizli Rogue'un gerçek mesafesini bilip 9 m'de %72 Nara ile açığa çıkarıyordu; Rogue hiç açılış yapamadı).
- **Arena125:** Warlock, Warrior'ın Pummel'ı hazır ve menzildeyken Fear/Bolt başlatmaz (önce Burrow/kaçış); Warrior'ın gizli Rogue sezgisi
  6.5 m ve düşünme başına %4-11 Nara, %8 Tempest.
- **Arena126:** Warrior taban hasar 98→92; korkudaki rakibe Warlock önce Rot + mesafe, Bolt korku bitmeye yakın (Bolt korkuyu bozuyordu);
  Dread Squeak 1.2→1.0 sn; AI kesmesi (Kick/Pummel) büyü 0.3-0.6 sn ilerlemeden gelmez (insan tepkisi). bot126: Warrior–Warlock 2:0 (%7/%50) ve 1:2 (%16 W, %35, %2) → 4:1,
  Rogue–Warrior 1:4 (%5, R%38, %27, %13, %22).
- **Arena127:** Lion Strike bekleme 4.5→5 sn, Rogue taban hasar 46→48; bot kaydına `CC <yetenek> -> <hedef>` satırı.
- **bot127 (Arena127):** tam tur Rogue–Warrior 2:1 (R), Warrior–Hunter 2:1 (W, %8), Hunter–Warlock 2:1 (H; %17, berabere %0, %5), Warlock–Rogue 0:2 (R %7/%54);
  ek: Warrior–Warlock Pawhaven 2:0 (W %61/%46, korku tutuyor ama Warlock hasarı düşük), Rogue–Warrior 1:2 (%18, R%20, %10). Gnawrath'ta Warlock iki engel arasında STALL.
- **Arena128:** Plague Rot 2.4x→2.9x (8 sn; korkuyu bozmaz — WoW warlock gücü DoT); yönlendirme yandaki/arkadaki engeli (along<0.25) yok sayar.
- **bot128 (Arena128):** Rogue–Warrior 2:0 (R), Warrior–Hunter 0:2 (Moonfall R2: Hunter 4-6 m'de Net/Concussive/Trap ile kite, Warrior 80 hasar),
  Hunter–Warlock 2:1, Warlock–Rogue 1:2; ek: Warrior–Warlock 2:1 ve 1:2 (3:3 dengeli), Rogue–Warrior 2:1 ve 2:0 (Rogue 6:1 → fazla).
- **Arena129:** Rogue taban 48→47; Warrior, Hunter 3.8-9 m'de kite ederken Battle Shout (%50 yavaşlatma) ile yakalar (WoW Piercing Howl).
  Açık: Gnawrath/Pawhaven kenarında (R>33) engel kümesi + duvar arasında Warrior NOREACH (dolanma tarafı duvar).
- **bot129 (Arena129):** Rogue–Warrior 0:2 (W %26/%33), Warrior–Hunter 0:2 (H %61/%16; Warrior Charge'ı Brute'a harcayıp PvP'de hazır değildi, yaklaşırken %20 can),
  Hunter–Warlock 2:1 (%1, W%21, %15), Warlock–Rogue 2:1 (Gnawrath). NOREACH: Gnawrath kürsüsünde rampadaki (y 1.1) hedef "aynı kat" sayılıyordu.
- **Arena130:** Warrior, Hunter'a karşı Charge'ı Brute'a harcamaz; LevelWaypoint "üst kat" eşiği 1.2→0.5 m (rampadaki hedefe rampa ayağından);
  engelden dolanırken yan kapalıysa kümenin ucuna kadar 0.9 m adımlarla dışarı kayar (yan yana dizili direkler).
- **bot130 (Arena130):** Warlock–Rogue 2:1 ve 2:0, Warrior–Hunter 0:2 + ek 0:4 (Ruins R1 Warrior 225 hasar: Onslaught/Tempest 3.8 m'den başlıyor,
  kılıç inene kadar Hunter uzaklaşıyordu), Hunter–Warlock 0:2 (Moonfall). Gnawrath kuzey cebinde (-7, 32) Hunter kaçış yönü dibindeki Warrior'a gidiyordu.
- **Arena131:** Warrior yetenekleri hareketli rakibe 3.1 m, sersem/köklü rakibe 3.8 m'den; Lion Strike'a WoW Hamstring (3 sn %35 yavaşlatma);
  `FreeAway` rakibe 70°'den yakın yönü seçmez; NOREACH "counter"/"los" (bilerek saklanma) durumunu saymaz.
- **bot131 (Arena131):** Warrior–Hunter 1:2 (Ruins) + 0:2 (Gnawrath; Hunter %63/%71). Warrior 10 kez Net, 4 kez Trap yedi; kovalarken etkin hız 4.8 (Hunter 5.0).
- **Arena132:** Frost Net kök 3→2.5 sn, bekleme 18→22 sn; Aimed Shot 2.55→2.45x.
- **bot132 (Arena132):** Warrior–Hunter 0:2 (Ruins, H %11/%1) + 1:2 (Gnawrath); tam tur Rogue–Warrior 2:1 (W), Warrior–Hunter 0:2 (Pawhaven),
  Hunter–Warlock 2:0 (Ossuary, pvp 21-25 sn), Warlock–Rogue 2:0 (Moonfall, uzun rauntlar). Hunter her eşleşmede ~2400 hasar, Powder ~800/raunt.
  Hata: Warrior, Hunter'ın Aimed Shot'ını kesmek için Charge basınca hedefi hâlâ Brute'tu → Charge Brute'a gidiyordu (18 sn boşa).
  HITCH 0.5-1 sn yalnız bot ekran görüntüsü anında (oyuncuda yok).
- **Arena133:** CounterCast Charge hedefi rakip (görünürse).
- **Arena134:** Powder Shot 1.4x/4 sn → 1.3x/5 sn.
- **bot134 (Arena134):** Warrior–Hunter Ruins 0:2 (H %30/%31), Gnawrath R1 Warrior %42. Warrior Charge'ı Hunter 5-7 m'de kite ederken 20 sn kullanmadı (AI eşiği 8 m).
  Brute's Might her raunt Hunter'a (menzilden Brute yarışını hep kazanıyor); bot132'de Brute'u alan taraf rauntların çoğunu kazandı.
  Gnawrath (-4, 13.8): iki büyük engel + küçük direk cebinde Hunter "los" durumunda kısa STALL (Unstick kurtarıyor; açık, küçük).
- **Arena135:** Brute's Might +%15/30 sn → +%10/20 sn (yazılar güncellendi); Warrior AI Hunter'a Charge'ı 6.2 m'den kullanır.
- **bot135 (Arena135):** Warrior–Hunter Ruins 1:2 (W %10; H %65/%28). Warrior bazı rauntlarda hiç Charge kullanmamış görünüyordu.
- **Arena136:** bot kaydına `CHARGE` (hedef, mesafe) ve `DENY <şampiyon> <neden>` satırları.
- **bot136 (Arena136):** asıl neden: Hunter Brute'unu kesince bariyer ~3 sn'de iniyor, Warrior'ın Brute'u anında kayboluyor → TryBrute false →
  Warrior kapalı bariyerin ardındaki Hunter'a 18.5 m'den Charge basıyordu (CC yok, 18 sn bekleme). Gnawrath R1 W %11, R2 H %52.
- **Arena137:** Charge, bariyer kapalıyken dövüşçüye basılamaz ("The barrier is up"); Warrior AI bariyer açılmadan Charge denemez.
- **bot137 (Arena137):** Warrior–Hunter 4:1 (Ruins 2:0 W %66/%19; Gnawrath 2:1) — Charge düzeltmesi tuttu (kapı açılınca 18 m Charge 4 sn sersem).
  Tam tur: Rogue–Warrior 0:2, Warrior–Hunter 1:2, Hunter–Warlock 2:1, Warlock–Rogue 0:2 (W). Ek: Warrior–Warlock 4:0 (Lion Strike 700-1200/raunt).
  Brute yarışını kazanan rauntların ~%80'ini alıyor; Rogue yarışı hiç kazanamadı. Gnawrath kapısında ekran dışındaki Hunter'ın "Keen Eye" yazısı üst kenara kenetlenip hedef yazısına biniyordu.
- **Arena138/139:** Rogue Guardian'a (Brute) 1.4x hasar; ekran dışı kaynaklı durum yazısı gizlenir; Lion Strike 1.6x→1.45x.
- **bot139 (Arena139):** tam tur Rogue–Warrior 2:0 (R), Warrior–Hunter 2:1 (W; %9/H%16/%18 — dengeli), Hunter–Warlock 2:0 (H %21/%12),
  Warlock–Rogue 2:1 (Wl). Ek: Warrior–Warlock 4:1 (W), Rogue–Warrior Moonfall 2:1 + 1:0 (R). Hunter ve Warrior Brute yarışını Warlock'a karşı hep kazanıyor.
  Moonfall'da kameranın yanındaki heykel ekranın üçte birini kapatıyordu (bakış çizgisinde olmadığı için çarpışma tutmuyor).
- **Arena140:** Warlock Guardian'a 1.3x hasar.
- **Arena141:** kameraya 3 m'den yakın, ekrandaki sütun/heykel/kule gizlenir (gölgesi kalır; 9 m'den geniş sur kirişleri hariç).
- **bot141 (Arena141):** tam tur Rogue–Warrior 2:0 (R; Warrior Charge'ı gizli rogue'a hiç basamadı), Warrior–Hunter 2:1 (W), Hunter–Warlock 0:2 (Wl, Brute'u ilk kez Warlock aldı),
  Warlock–Rogue 2:0 (Wl). Ek: Warrior–Warlock 4:0 (W %76/%62 — Warlock Charge hazırken Bolt başlatıyor, Charge+Pummel her büyüyü kesiyor), Hunter–Warlock 1:4 (Wl).
  Kamera: Moonfall heykeli artık ekranı kapatmıyor.
- **Arena142:** Warlock, Warrior'ın Charge'ı hazırken (5.5-21 m) Shadow Bolt başlatmaz: Rot + Charge menzilinin dışına çekilir.
  Guardian hasarı Rogue 1.5x / Warlock 1.2x; Lion Strike 1.55x.
- **bot142 (Arena142):** Warrior–Warlock 4:1 ama yakın (W %27/%40, Moonfall W %6, Wl %9, W %41); Warlock hasarı 533-872 → 1433-1717.
  Kalan açık: korku/kök bitmeden tamamlanamayan Bolt → Warrior korkudan çıkınca Charge ile kesiyordu.
- **Arena143:** Warrior Charge hazırken Warlock Bolt'u yalnız korku/sersem/kök ≥1.75 sn kalmışsa başlatır.
- **bot143 (Arena143):** tam tur Rogue–Warrior 2:0 (R; son 10 rauntta 9:1, Rogue bir rauntta 7 kaçınma), Warrior–Hunter 2:1 (W), Hunter–Warlock 2:1 (H),
  Warlock–Rogue R1 Wl %64 (Rogue 100 sn'de 1760 hasar), R2 R %39.
- **Disk (4.12):** kullanıcı "yer kaplayan işe yaramayan arenaları sil, hikâye/arena kaldığı yerden devam etsin" dedi → D:\PurrcivalBuilds 52→15 GB
  (Arena10-120 ve eski bot/run/title/tour/grip klasörleri silindi; MeshyCC0 kaynak modelleri duruyor). Kayıtlar kayıt defterinde
  (HKCU\Software\Purrcival Games\Purrcival), yedek: D:\PurrcivalSaveYedek_2026-12-04.reg.
- **Arena144/145:** Rogue kaçınma %13→%10 (menzilli vuruş kaçınılmaz → yalnız Warrior'ı etkiliyordu; arayüz değeri de); Moonshade Venom üzerindeki
  rakibin büyü süresi %25 uzar (WoW Mind-numbing Poison).

## Arena146 (4.12 sabah) — Ossuary güzelleştirme
- Bot görüntüleri: Ossuary siperleri soluk nane yeşili TempleWall/PillarBroken (varsayılan), orta LoS nesnesi Gnawrath fare totemi, dış avlu düz taş.
- Kod (ArenaMaps.cs): Ossuary'ye özel siper/dekor, model yoksa eski modele düşer:
  CoverBig = OssuaryCryptWall / OssuarySkullWall (yedek TempleWall), CoverSmall = OssuaryTombstone (yedek BoneCairn),
  LoS = OssuaryMausoleum (yedek HoodedStatue), sur dibi = OssuarySarcophagus, dış = DeadTree + OssuaryMausoleumOuter, sur dışı mezarlık (34 taş).
  Eski bej modeller Ossuary'de MaterialPropertyBlock ile koyulaştırılır (OssuaryDarken). Sis 30–88.
- Meshy CC0 adaylar (indirilecek, Chrome eklentisi bağlı değildi; uygulama tarayıcısında Meshy oturumu yok):
  OssuaryCryptWall  /tr/posts/0194de69-e1f0-76f3-9a31-eff0238d8d3b (yıkık taş duvar)
  OssuarySkullWall  /tr/posts/01a2324e-d548-7249-9ff0-5f2067c0e7e2 (kafatası duvarı)
  OssuaryTombstone  /tr/posts/019c5cde-fdb5-73bc-a2b8-de9bca8879a7 (yosunlu gotik mezar taşı)
  OssuaryMausoleum  /tr/posts/skull-arch-mausoleum-01a23512-43ca-703d-bf1a-baaa7d86137c
  OssuaryMausoleumOuter /tr/posts/gate-house-01a0e899-b647-719b-88bf-395daae95f68 (yosunlu türbe)
  OssuarySarcophagus /tr/posts/01a1efd2-ccd3-713e-ba86-8b5595162db0 (yosunlu lahit)
  DeadTree          /tr/posts/01982e9d-87e0-756b-84e3-b1f767a79428 (burgulu ölü ağaç)
  İşleme: node Tools/gltf/prop.mjs <glb> <Ad> <üçgen> 1024 (ana depoda node_modules var; çıktı ana depoya yazar → W'ye kopyala)
- Eksik (araştırma): CC azalan etki (DR) yok, PvP trinket (CC kırma) yok; Loading_ossuary.jpg ve Backdrops/Arena_ossuary.jpg yok (ChatGPT 19:29 sonrası).

## Arena147–150 (4.12) — Stealth, Auto Attack simgesi
- **Stealth gölgesi:** yeni shader Resources/Shaders/KS_Stealth.shader (dokuyu korur; koyulaştırma + kenar ışığı + yukarı akan dalga, iki geçiş:
  önce derinlik, sonra alfa). ArenaFighter.StealthFor her malzemeye kopya yapar, renk UpdateStealthLook'ta (_BaseColor), gölge kapalı.
  Yalnız MeshRenderer/SkinnedMeshRenderer'a uygulanır; silah parıltısı parçacıkları ve izler stealth'te kapatılır
  (bot148'deki beyaz karelerin sebebi buydu, smoke_bomb değil). Giriş: Hovl g_Smokepuff (mor), Vanish: g_Smokevortex + puff (PackLinker'a eklendi).
- **bot150 (Arena150, Rogue–Warlock, Ossuary):** stealth yarı saydam, beyaz kare yok; R1 Rogue %56.
- **Auto Attack simgesi:** ab_autoattack.png = Blender'da çapraz Sword_oathblade + közlü arka plan
  (Tools/blender/autoattack_icon.py + autoattack_compose.py; bilinen hata: model argümanı yok sayılıyor, hep oathblade).
- **Asset Store:** "Invisible VFX - URP" (Vefects, ücretsiz, id 397454) bulundu; Add to My Assets için Unity girişi + Accept kullanıcıda.
- **Meshy girişi:** Google (fetropex: çok fazla deneme/CAPTCHA; alperkodal1: yalnız şifre/passkey/SMS, sonra "Oturumunuz açılamadı").
  Girişi kullanıcı PC başında yapmalı; sonra yukarıdaki 7 model indirilip işlenecek.
- **Arena151 (4.12 sabah):** Chrome eklentisiyle (Meshy oturumu açık) 7 Ossuary CC0 modeli indirildi → MeshyCC0/Ossuary, işlenip Props/Tex'e eklendi
  (DeadTree adı hikâyedeki PoisonCreek'i değiştirmesin diye OssuaryDeadTree). bot151 Rogue–Warrior Ossuary 1:2 (W), hata yok.
  Asset Store: Invisible VFX "Add to My Assets" → Hizmet Şartları penceresi açık, Accept kullanıcıda.
- **Arena152:** ChatGPT (alperkodal2, Google ile giriş) → Resources/Arena/Loading_ossuary.jpg (1672×941) ve Backdrops/Arena_ossuary.jpg
  (2172×543; 16:9 görselden dikişsiz kenar + 4:1 bant, yarım kalan ay bulutla kapatıldı). bot152 Hunter–Warlock Ossuary 1:2 (Wl), hata yok.
- **Arena153–155 (4.12) — her arenaya özel kapı:** ArenaMaps.ThemedGatehouse: iki yan ayak (FitBox, PawhavenGate kulelerinin yerinde → engel/4.2 m
  aralık aynı) + kiriş + süs. Ossuary: OssuaryCryptWall ayak, kemik dişli kara kiriş, ejder kafatası, yeşil kafatası mangalları, kemik parmaklık.
  Gnawrath: RatPalisade ayak, kütük kirişler, kızıl sancak, totem + meşale, sivri kazık parmaklık. Moonfall: HeraldicPillar (açık ton), ay taşları,
  hilal hâlesi, gümüş-altın parmaklık. Ruins: TempleWall ayak, sivri kemer + közlü gül pencere, kaideli mangal, pas parmaklık.
  Frostpeak: IceArch + buz fenerleri + buz parmaklık. Pawhaven: köy kapısı + meşale. Ossuary odası artık kendi: lahit, yeşil mangallar, mezar taşı.
  bot153 6 arena turu hatasız (kolaj: D:\PurrcivalBuilds\kapilar_arena154.jpg). Arena157: Ossuary ayakları içeriden simsiyahtı (tek yüzlü
  model, arka yüz ışık almıyor) → Flank(twoFaced) sırt sırta iki kopya + oda tarafı yeşil-beyaz dolgu ışığı; düzeldi.

## Arena158 — eksik/bozuk UI düzeltmeleri (4.12)
- Esc oyun menüsü (ArenaGameMenu, ArenaWowUI.cs): Devam / Ayarlar (ses, müzik, ses seviyeleri, savaş müziği, grafik) / Karakter / Arenadan Ayrıl (onaylı, yenilgi sayılır → ArenaMatch.Forfeit) / Ana Menü. Maçta açılınca oyun durur (bot hariç), girdiler ControlEnabled ile kesilir.
- Esc tek yerde: ArenaUI.OnEscape (karakter/çanta/inceleme penceresi önce kapanır, sonra menü). Sağ altta 3. mikro düğme: dişli (ui_settings).
- Kalıcı skor + süre şeridi (canliSkor): büyük ROUND levhası sönünce üstte küçük levha "1 : 0 · 3:41" (bekleme odasında "Gates N").
- Rakip büyü çubuğu x -380 → -545 (mini harita başlığına biniyordu).
- Sonuç ekranı sikke simgesi yazıdan ayrıldı; yükleme VS kartları 0.62 → 0.85, yazılar plakanın koyu şeridine taşındı.
- Karakter penceresi silah adı yan el yuvasının sağına alındı. Zırh yuvası bilinçli olarak yok (arena ekipmanı yalnız silah).
- Bot: m{N}r1_menu ve m{N}r1_ayarlar ekran görüntüleri.

## Arena161 — lige özel portre çerçeveleri (4.12)
- Kullanıcı: "karakterin altında rank yazıyla değil, her lige özel çerçeve". ChatGPT (alperkodal2) iki 2x2 sayfa, şeffaf PNG → `Resources/Arena/RankFrames/rank_frame_{novice,combatant,gladiator,merciless,vengeful,relentless,wrathful}.png` (512², iç boşluk/yarıçap = 0.5276, hepsi aynı ölçek). Kaynak sayfalar `D:/PurrcivalBuilds/ChatGPT/lig_cerceve_{1,2}.png`.
- `UI/HeroFrame3.png` = HeroFrame2'nin sabit altın portre halkası silinmiş hâli. ArenaUI.Frame: lig halkası portreye oturur (rakipte aynalı), fareyle lig adı + puan ipucu; portre altındaki rütbe yazısı kaldırıldı (halka yoksa eski yazı).
- Arena162: oyun menüsü kendi tuvalinde (sortingOrder 900), duyuru yazıları menünün üstüne binmez. Son build: D:/PurrcivalBuilds/Arena162.

## Arena163 — PvP madalyonu, azalan CC etkisi, Vefects gizlilik pelerini (4.12)
- Kullanıcı: "eksikleri ChatGPT ile oluştur" + "Evet, ekle" (trinket + DR). ChatGPT: `Icons/ab_autoattack.png` (boyalı otomatik saldırı),
  `Resources/Arena/CharSheetBG.jpg` (karakter penceresi model alanı zemini), `Icons/trinket_medallion.png` (Medallion of the Moon Gladiator).
  Kaynaklar `D:/PurrcivalBuilds/ChatGPT/`.
- **PvP madalyonu** (`Arena/ArenaTrinket.cs`, ArenaFighter partial): 9 tuşu / çubuktaki yuva; sersem, korku, kök, körlüğü kaldırır
  (Kick kilidi ve yavaşlatma kalmaz), 90 sn, her tur sıfır (dövüşçüler yeniden doğuyor). Yapay zekâ: ≥1.4 sn sert CC + (can <%60 ya da
  rakip yakın & can <%80, ya da öldürme fırsatı) → 0.25–0.6 sn tepkiyle; kök için yalnız yakın dövüşçü, rakip >7 m. Bot log: `TRINKET`.
  HUD: yuva otomatik saldırının solunda (sağda mikro menü olduğu için), kontrol kaybında hazırsa parlar; rakibin madalyonu çerçevesinin solunda.
- **DR:** korku ve kök kategorileri ArenaFighter.Diminish (1 → ½ → ¼ → IMMUNE, 15 sn sıfırlama). Sersemletme DR'ı Unit.Stun'da kaldı,
  eşik 0.3 → 0.7 sn (Guardian'ın 0.6 sn mini sersemletmesi DR saymıyor). Tuzak: sersem DR'ından sonra kalan süre kadar görsel kök (DR'sız).
- **Invisible VFX - URP** (Vefects, Asset Store, kullanıcı Accept etti): yalnız VFX klasörü `Assets/Vefects/Invisible VFX URP/VFX` (git dışı,
  /Assets/* yok sayılıyor) + `Resources/Arena/Stealth/StealthCloak_{Self,Foe}.mat` + `Resources/Audio/stealth_{on,off}.wav`.
  Oyuncu gizliyken dokulu yarı saydam görünüşün üstüne pelerin katmanı; rakip rogue yakındayken yalnız hava kırılması (önceden soluk mavi).
  Paket yoksa (temiz klon) eski KS_Stealth görünüşüne düşer. Demo sahnesi/ekstralar (30+ MB) alınmadı.
- **Pazar (4.12, kullanıcı: "her classın satılacak 1 efsanevi silahı olsun şimdilik"):** ArenaMarket yalnız efsanevi satırı gösteriyor
  (Rogue: Moonfangs çift hançer seti, Warrior: Dawnbound, Hunter: Aethercoil, Warlock: Stormspear). Eski arena silahları ArenaShop.Weapons'ta
  duruyor (kayıtlarda sahip olunanlar çantadan kuşanılabilir), yalnız satıştan kalktı. Yeni Meshy/Tripo silah üretimi şimdilik yok.
- Arena163 botunda görülen: madalyon bekleme yazısı "2M" → Arena164'te 100 sn altı saniye; rakip madalyonu yalnız duyuru, oyuncununki yalnız "Broke free!".

## Arena164 — anlık/süreli büyü ayrımı, Shadow Flurry, Shadowfury, sınıf tetikleyicileri (4.12)
- **Anlık vs süreli büyü** (kullanıcı: "instant attıklarında spell cast kullan, cast ederken farklı; hareket halindeyken sadece instant;
  sıçrarken de spell cast"): `ArenaFighter.IsCastTime` = bolt, fear, siphon, aimed. Bunlar yürürken/zıplarken başlamaz (oyuncuya
  "Can't do that while moving/jumping", yapay zekâ durup okur); tetikleyiciyle anlık olanlar (ProcReady) hariç. Anlık büyüler
  `rig.Play("instant")`: Mixamo **Spell Cast** klibi (Instant durumu; koşarken/havadayken InstantU üst gövde katmanı), klip yoksa Cast.
  Stealth, Vanish, Moon Dust, Keen Eye, Pact, Net, Flare, Rot, Ward, Shadowfury bu yolla. CharacterImport: castClip artık önce tam "Cast".
- **Shadow Flurry** (Rogue, 0 / T, 35 enerji, 20 sn): 15 m içindeki görünür rakibin sırtına gölge adımı (BlinkBehind; sırt kapalıysa yan),
  Mixamo Dual Weapon Combo'nun tamamı (`CatRogue/Combo.fbx` = Sinister kaynağı kırpılmadan) 1.75x hızla; 4x0.45x + 0.8x, hedef 3 m'den
  uzaklaşırsa yeniden adım; sersem/korku/ölüm keser. Klip yoksa attack/attack2 sırayla. Yapay zekâ: 4.5–15 m'de kaçana ya da sersem/düşük canlıya.
  Çubuk sırası Kick (7) → Vanish (8) → Flurry (0). Çubuk döngüsü artık tüm yetenekleri dolaşıyor (Vanish/Kick görünmüyordu).
- **Shadowfury** (Warlock, 7 / G, 25 mana, 30 sn; kullanıcı: "kaçmasına yardımcı stun, WoW Shadowfury gibi"): anlık, koşarken atılır,
  20 m içindeki rakibin altında 0.25 sn sonra patlar: 3.5 m içindekilere 0.8x hasar + 4 sn sersem (DR'lı), Tempest bağışık.
  Yapay zekâ: melee 5.5 m içindeyken (Pummel tehdidinde de) atar, sonra mesafe açar.
- **Sınıf tetikleyicileri** (`Arena/ArenaProcs.cs`; kullanıcı: "her karakterin favori hasar skili; warrior kritikte enrage, bladestorm çok vursun,
  charge sersemletsin; karakterler eşit, oyuncu becerisiyle öne çıksın"):
  Warrior Enrage (kritik → 6 sn +%15), Lion's Tempest tik 0.3 → 0.45x (imza); Rogue Seal Fate (kritik → +10 enerji, 0.4 sn'de bir),
  Moon Execution canı %35 altındakine +%25 (imza); Hunter Lock and Load (Net/Trap yakalarsa sıradaki Aimed Shot anlık, imza);
  Warlock Nightfall (Rot tiki %15 → sıradaki Shadow Bolt anlık, imza). Çubukta tetiklenen yetenek altın parlar, buff simgesi
  (buff_enrage / buff_lockload / buff_nightfall — simge dosyası yoksa ortak simge). Bot log: `PROC`.
  **Denge doğrulanmadı** — bot koşusu kullanıcı onayıyla.
- Mixamo (Arena165): CatRogue Run = "Run With Sword" (In Place), CatRogue/Hunter/Warlock Instant = "Spell Cast" (Instant + InstantU
  üst gövde durumu denetleyicilerde). Mixamo girişi kullanıcının gerçek Chrome'unda (hesap "Fet"); uygulama içi tarayıcı oturumsuz —
  indirme Chrome'dan da İndirilenler'e düşüyor, grab_latest.sh aynı. Chrome yüklemesi yalnız çalışma klasöründen: `upload_tmp/`.
  Eski Run/Cast yedeği `Builds/mixamo/CatRogue_src/old_4_12/`. Kedinin runRef'i (5.75) yeni koşu için ölçülmedi — ayak kayarsa LocoProbe.
  Son build: D:/PurrcivalBuilds/Arena165.

## Arena176 (4.12.2026) — WoW arayüz yazıları, kamera, Legendary
- Gri pencereler → lacivert-altın panel (UI/Wow/panel, kit_panel). Tüm menü/lobi yazıları ChatGPT altın yazı görselleri (Resources/UI/Lobby/txt_*; UISkin.ArtText/ArtAuto/AutoArt/ArtLine/ArtNumber).
- Altın harf seti: UI/Font/gold_atlas (+txt) → GoldText (kısa İngilizce etiketler otomatik). Moon Coin simgesi (UI/Wow/moon_coin, patisiz).
- Rank paneli sadeleşti: lig amblemi altında rütbe + puan görsel rakamlarla.
- Legendary düğmesi lobide modelin altında (Moonshade Venom rozeti yerine), turuncu yazı + nabız gibi turuncu ışık (PulseAlpha).
- Kamera (ArenaCamera): sürüklerken imleç gizlenir/kilitlenir, bırakınca yerine döner (Win32 GetCursorPos/SetCursorPos); eğim -35..80.
- Yetenek tıklaması aslında çalışıyordu (tanı log'uyla doğrulandı); ret mesajları artık WoW gibi üst ortada kırmızı (ArenaUI.Error / ArenaErrorFrame).
- Açık: bekleme odasında ışık çok parlak; beyaz/soluk rogue modeli.

## Arena177 (4.12 akşam)
- **Aldric ana ekran duruşu (Arena178'de değişti, aşağıya bak):** Great Sword Idle'da sol el kabzadan ayrı, göbek önünde boştu (Mixamo'daki bütün büyük kılıç bekleme kliplerinde eller ayrık). `TitleChampion.WarriorStance`: kılıç çekme (TitleShow, 0.45x) → 0.35 sn duraklama → 0.7 sn karışımla Mixamo "Great Sword Admiring Idle" (FidgetAdmire, iki el kabzada, kılıcı önünde kaldırıp süzer) döngüsü. `TitleClip.Find` eklendi.
- **Kritik vuruşa ayrı hareket (4 karakter):** kritik zarı salınım/atış başında atılır (`ArenaFighter.critRoll`, Strike bunu kullanır). Klipler (`Crit` durumu, `Rig.Play("crit")`): Aldric = Great Sword Jump Attack (kesit 14-56, darbe 0.65 sn), kedi = Thrust Slash (8-40, darbe 0.48), Hunter = Firing Rifle (ayakta, 1-30), Warlock = Standing 2H Magic Attack 01 (22-58).
- **Hunter yetenekleri:** Aimed Shot nişanı = Rifle Aiming Idle (`Aimed`), Powder Shot = Fire Rifle While Crouched (`Powder`).
- **Instant kuralı korunur (kullanıcı):** anlık büyüler (Rot, Bone Ward, Shadowfury, Net, Flare, Vanish, Blind) yine Spell Cast. İndirilen Rot/Ward/Shadowfury klipleri kullanılmıyor: `Builds/mixamo/Warlock_unused`.
- Mixamo'da şu an yüklü karakter: Aldric.

## Arena178 (4.12 gece)
- **Aldric yemin duruşu (kullanıcı: FidgetAdmire beğenilmedi, sol el yüze geliyordu):** "kılıcıyla diz çökmüş, görüntü bozukluğu olmadan; tıklayınca ayağa kalkıp öylece dursun".
  `TitleKnight.oath`: Mixamo "Praying" (`TitlePray`, iki diz yerde, eller yüz önünde birleşik) + kuşanılı silahın kopyası ağzı aşağı yere saplı, topuzu avuçların arasında (`PlantOath`, boy renderer sınırlarından; ucu toprağa hafif gömülü).
  `Rise(speed)`: Mixamo "Kneeling In Prayer To Standing Up" (`TitleRise`, kesit 60-207); kılıç saplı kalır, klipte kalça öne yürüdüğü kadar (×1.45) geri tutulur (gövde kılıcın içine girmesin); son karede durur + göğüs nefesi.
  Giriş ekranı Aldric'i (`GameManager`, oath=true) diz çökmüş durur; Story Mode'da 1.7x kalkar. Şampiyon kartına tıklayınca vitrindeki Aldric (`TitleChampion`) diz çökmüş başlar, 0.55 sn sonra 1.35x kalkar. Hikâye (Chapter1, eski `kneel`/`StandUp`) değişmedi.
  `WarriorStance`/FidgetAdmire kodu silindi (klip FBX'te duruyor). Kalmadı ama denenmedi: "kılıcı sırtından alıp ekrana uzatsın" seçeneği.
- **Legendary'de silahı incele:** sahnedeki şampiyon önizlemesi `ArenaModelPreview.inspectable` — "Inspect Weapon" düğmesi / tekerlek / çift tık ile kamera eldeki silaha yaklaşır (`AimInspect`), sürükleyince döner.

## Arena179 (4.12 gece, kullanıcı telefonda — "denemeyi bana açma, kare kare sen incele")
- **Aldric giriş ekranı = kullanıcının seçtiği Mixamo "Great Sword Look Around Idle"** (`TitleIdle`, kılıç sağ elde, `TitleKnight.swordIdle`; `WeaponFingerGrip.EnableAlign`). Story Mode'a basınca `TitleRaise` (1.2x) + göz/ışık efektleri. Vitrin (`TitleChampion`, Warrior) de aynı klip.
  Diz çökme (TitlePray/TitleRise/PickUp/PlantOath) giriş ekranında artık kullanılmıyor (kod duruyor, `oath`).
- **Karakter seçme / lobi / mağaza önizlemesi:** Mixamo "Standing Idle" (`PlainIdle`, `TitleKnight.plainStand`): düz, kollar yanda, kılıç sırtta. Klip bulunamazsa eski TitleRise son karesi + kol IK'sı.
- **Kılıç izi:** `SwingTrail.AddBladeTrail` — Aldric'in kılıç ucunda, uç gövdeye göre hızlı savrulunca çizen ışık izi (her vuruş, yetenek klibi, Bladestorm). `ArenaFighter.ApplyWeaponLook` içinde (efsanevide silah rengi).
- **Bladestorm (Lion's Tempest):** dönüş 1000 → 720°/sn (karede 33° atlayınca dönüş seçilmiyordu); her tikte JMO "Sword Trail PLAIN (360 Spiral)" (`g_SwordTrailPLAIN360`, altına boyalı).
- **Skill hızı (WoW seri):** `HeavyKnight` — LionStrike/Pummel/Shout/Instant (ve U sürümleri) artık saldırıyla aynı hızda (klip 1.35x); eskiden 0.85x oynuyor, hasar kılıç inmeden geliyordu. Onslaught `ArenaFighter.OnslaughtSpeed` 1.25 (3.9 → 2.6 sn; `LionheartOnslaught(u, team, speed)`, hikâye 0.85 kalır).
- **Arena bekleme (hazırlık) süresi geçici 5 sn** (`ArenaMatch.PrepFirst/PrepNext`, kullanıcı: "şimdilik, deneme yapıyoruz"; asıl 35/20). Bot kendi değerini (30/5) koyar.
- **Bot film modu:** `-weaponProbe` artık otomatik saldırıyı (gerçek `SwingIfInReach` yolu, `ProbeSwing`) 4.5 sn ve her yeteneği sabit yan kameradan ~12-20 kare/sn çeker: `*_film_<Sınıf>_<eylem>_NN.png`.
- Önceki (Arena178 sonrası): sağ tık/yakın yetenek otomatik saldırıyı başlatır; rogue gizlilikteyken oyuncu saldırısını başlattıysa vurur (ilk vuruşta gizlilik bozulur); gizlenme dumanı küçüldü; Aldric vuruşları 1.35x.
- Mixamo klasörü: `Builds/mixamo/Aldric3` (34 klip; PlainIdle = Standing Idle, TitleIdle = Great Sword Look Around Idle).
