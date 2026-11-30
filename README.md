# Purrcival: The Moonstone Oath

Warcraft 3 tarzı, hikâyeli 3D mobil aksiyon-macera oyunu (Unity 6, URP). Android ve iOS hedefleniyor.

> **Durum: geliştirme aşamasında.** Kodun bir kısmı henüz yazılmadı (arayüz, kamera, oyun yöneticisi, kurulum scripti).
> Bu eksikler tamamlanmadan proje Unity'de hatasız açılmaz.

## Karakterler
- **Sir Purrcival**: sevimli, zırhlı, uzun kılıçlı kedi şövalye (ana karakter)
- **Aldric the Undying**: ulti ile çağrılan kadim şövalye
- **Elder Moonwhisker**: köyün bilge yaşlısı
- **King Gnawrath**: fare ordusunun kralı (boss)
- **Gnawling Soldier / Slinger, Brute Rat**: düşmanlar

## Bölümler
1. **Pawhaven Kuşatması**: savaş ve eğitim, 2 gizli sandık
2. **Fısıldayan Orman Tapınağı**: rün sırası ve meşale bulmacaları
3. **Gnawrath'ın Kalesi**: boss savaşı

## Klasörler
- `Assets/KediSovalye/Scripts`: oyun kodu
- `Assets/KediSovalye/Resources/Models`: Tripo/Mixamo karakter modelleri buraya (ör. `CatKnight`, `Aldric`, `Rat_Kral`)
- `Assets/KediSovalye/Resources/Props`: KayKit/Quaternius mekân modelleri buraya
- `Assets/KediSovalye/Resources/Audio`: özel ses ve müzik dosyaları buraya
- `Art/`: referans görseller

Bir klasörde model yoksa oyun, koddan üretilen geçici 3D modeli kullanır.

## Lisanslar (üçüncü taraf)
- **Animasyonlar:** Universal Animation Library, Quaternius (quaternius.com), CC0 1.0. Kedinin iskeletine Blender ile aktarıldı.
- **Fontlar:** Cinzel ve Nunito, SIL Open Font License (Google Fonts).

## Unity'de açma
1. **GitHub Desktop** → File → Clone repository → `purrcival` → Clone.
2. **Unity Hub** → Add → Add project from disk → klonlanan `purrcival` klasörü. Unity **6 (6000.0.x)** ile aç.
3. İlk açılışta paketler iner (URP, glTFast) ve **otomatik kurulum** çalışır: URP, materyaller, `Assets/KediSovalye/Scenes/Main.unity` sahnesi, telefon ayarları.
   Çalışmazsa menüden: **Kedi Şövalye → Kurulumu Yap**.
4. Karakter animasyonları için menüden bir kez: **Kedi Şövalye → Karakter Animasyonlarını Yenile**.
5. `Main` sahnesini aç → **▶ Play**.

### Kontroller
- **Bilgisayar:** WASD/ok tuşları yürü · sol/sağ tık: yere yürü, düşmana saldır · Q Kılıç Savurma · E Fırtına Dönüşü · C Kutsal Işık · Shift Ay Adımı · R Ulti · T Kombo · Space saldır · F etkileşim · H iksir · Esc duraklat
- **Telefon:** sol altta joystick, sağ altta yetenek düğmeleri, ekrana dokun → yürü/saldır
