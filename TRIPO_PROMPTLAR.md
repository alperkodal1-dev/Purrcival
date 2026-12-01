# Tripo prompt listesi: köy, tapınak ve kale objeleri

Amaç, koddan üretilen (prosedürel) harita objelerini Tripo modelleriyle değiştirmek.
Her model `Assets/KediSovalye/Resources/Props/{Dosya}.glb` olarak kaydedilir.

## Ortak ayarlar (her prompta eklenir)
> **Stil eki:** `stylized hand-painted fantasy game asset, Warcraft 3 style, chunky proportions, warm colors, clean silhouette, single object centered, no ground plane, no background, game-ready`

- Tripo'da **Texture: On**, **PBR: Off** (el boyaması görünüm için), **Quad/low poly**. Hedef üçgen sayısı: küçük objeler en fazla 3k, binalar en fazla 10k (mobil).
- Model Y ekseninde dik, tabanı 0 seviyesinde ve ön yüzü +Z yönünde olmalı. Gerekirse `Tools/gltf` ile küçültülür.
- Kurallar: demo/topluluk modeli kullanılmaz, sadece kendi ürettiğimiz modeller.

## Durum: kod hazır, dosyayı koyman yeterli
- Bu listedeki **her dosya adı koda bağlı**. GLB'yi `Resources/Props/` klasörüne doğru adla koyduğun an oyun onu kullanır, yoksa eski görünüm kalır.
- Boyut önemli değil: oyun her modeli kendi hedef yüksekliğine ölçekler ve tabanını zemine oturtur.
- `FenceSegment` ve `WallSegment` çit/duvar hattı boyunca uç uca dizilir; tek parça üretmen yeterli.
- Dekorlar (`Bush`, `Stump`, `Haystack`, `Cart`, `Lantern`, `MarketStall`, `RuinedWall`, `TempleArch`, `Bones`, `Chains`, `CheeseCrates`, `RatBanner`, `LavaRock`, `GrassClump`) bölgesine göre boş alanlara kendiliğinden serpiştirilir; yollara ve başlangıç noktasına girmez. `PathEdgeStones` yol kenarlarına dizilir.
- Henüz otomatik yerleşmeyenler: `Brazier`, `CageTrap`, `Throne` (bulmaca/arena mantığına bağlı; geldiklerinde elle yerleştirilecek).
- **Zemin dokuları** da bağlı: `Resources/Ground/` klasörüne konunca zemin Unity Terrain ile tekrar eden dokulara geçer.

## Köy (Bölüm I, Pawhaven)
| Dosya | Prompt (stil eki + ...) | Not |
|---|---|---|
| `House` | `medieval fantasy village cottage for cat folk, half-timbered white plaster walls, dark wooden beams, steep red clay tile roof, stone foundation, small round chimney, warm glowing windows, cute cat-ear shaped roof ornaments` | ~4×3 m taban, kod hazır |
| `Tree` | `stylized round oak tree, thick twisted brown trunk, big puffy clustered green leaf canopy` | kod hazır |
| `Pine` | `stylized pine tree, layered cone shaped dark green foliage, short brown trunk` | kod hazır |
| `Rock` | `stylized grey boulder cluster, two smooth rounded stones, a little moss on top` | kod hazır |
| `Barrel` | `wooden barrel with iron bands, slightly bulging, a fish symbol painted on the side` | |
| `Crate` | `wooden supply crate with reinforced corners and rope handles` | |
| `Well` | `village stone well with round stone rim, small wooden shingle roof, rope and bucket` | |
| `Torch` | `standing medieval torch post, wooden pole, iron bowl brazier on top, no fire` | Ateşi kod efekt olarak ekler |
| `Banner` | `tall wooden banner pole with blue cloth banner, golden crescent moon and cat paw emblem` | |
| `CatStatue` | `noble stone statue of a knight cat holding a sword pointing down, on a square stone pedestal, weathered grey stone` | Köy meydanı ve tapınak |
| `FenceSegment` | `short wooden picket fence segment, 2 meters long, rustic` | Çit kodu tekrarlayarak dizer |

## Tapınak (Bölüm II, Fısıldayan Orman Tapınağı)
| Dosya | Prompt (stil eki + ...) | Not |
|---|---|---|
| `Pillar` | `ancient moon temple column, pale blue-grey stone, carved crescent moon motifs, ivy vines wrapping around` | Sağlam sütun |
| `PillarBroken` | `broken ancient temple column, snapped in half, rubble pieces at the base, pale stone, ivy and moss` | |
| `Altar` | `ancient moon altar, stone slab table, carved runes, glowing pale blue crescent gem embedded on top` | |
| `Tablet` | `upright ancient stone tablet with glowing blue rune carvings, cracked edges, moss` | Rün bulmacası |
| `Brazier` | `ancient stone fire bowl on three carved legs, temple style, no fire` | Meşale bulmacası (yeni) |
| `TempleArch` | `ruined stone temple archway, moon emblem on keystone, vines hanging` | Yeni dekor |

## Kale (Bölüm III, Gnawrath'ın Kalesi)
| Dosya | Prompt (stil eki + ...) | Not |
|---|---|---|
| `Tower` | `dark rat king castle tower, rough dark stone, crooked wooden roof with torn red banners, rat skull emblem` | |
| `WallSegment` | `castle wall segment 4 meters long, dark rough stone, crenellations on top, rat claw marks` | Duvar kodu tekrarlayarak dizer |
| `RatBanner` | `tattered dark red banner on spiked iron pole, crude yellow rat skull emblem` | |
| `CageTrap` | `rusty iron spike floor trap, rat-made, crude` | Gnawrath tuzakları |
| `Throne` | `crude oversized throne made of stolen gold, junk, cheese wheels and bones, rat king throne, red cushion` | Taht salonu süsü |
| `CheeseCrates` | `pile of stolen cheese wheels and sacks, wooden crates, rat loot` | Kale dekoru |

## Zemin dokuları (en büyük görsel kazanç)
Şu an yürünen zemin, bütün haritaya gerilmiş tek bir prosedürel doku; yakından bulanık ve amatör görünüyor.
Çözüm: her bölge için **dikişsiz (tileable) dokular**. Bunlar Tripo'dan değil, görsel üreten bir yapay zekâdan gelir
(Midjourney, Leonardo, ChatGPT görsel, Krea...). Oyun bunları haritada tekrar ettirip patikaları maskeyle harmanlayacak (kodu Claude yazar).

> **Durum:** 11 zemin dokusu `Tools/blender/ground_textures.py` ile prosedürel olarak üretildi ve projede (kusursuz dikişsiz). Aşağıdaki promptlarla daha iyi bir görsel üretirsen aynı adla üzerine yazman yeterli.

- Kaydetme yeri: `Assets/KediSovalye/Resources/Ground/{Dosya}.png`
- Boyut: **1024×1024**, kare, **dikişsiz** (kenarlar birbirine uymalı; üreticide "tile/seamless" seçeneği varsa aç).
- Kontrol: görseli 2×2 yan yana koyunca çizgi görünmemeli.

> **Doku eki (her prompta ekle):** `seamless tileable texture, top-down orthographic view, flat even lighting, no shadows, no perspective, hand-painted stylized game texture, Warcraft 3 style, soft painterly detail, 1024x1024`

| Dosya | Prompt (doku eki + ...) | Nerede |
|---|---|---|
| `Village_Grass` | `lush meadow grass with small clover patches and tiny yellow flowers, warm green tones` | Köy (Bölüm I) |
| `Village_Path` | `worn cobblestone village path, rounded grey-beige stones with dirt and grass in the gaps` | Köy yolları |
| `Village_Dirt` | `packed brown dirt ground with small pebbles and footprints, warm earthy` | Köy meydanı |
| `Forest_Grass` | `dark mossy forest floor, moss, fallen leaves, small ferns, blue-green tones` | Tapınak ormanı (Bölüm II) |
| `Forest_Path` | `ancient temple flagstone path, pale blue-grey square stones, cracked, moss in the gaps, faint carved runes` | Tapınak yolları |
| `Castle_Floor` | `dark castle stone floor tiles, purple-grey, cracked, scattered straw and dirt` | Kale (Bölüm III) |
| `Castle_Path` | `rough dark cobblestone, wet, purple tint, rat claw scratches` | Kale yolları |
| `Mountain_Rock` | `rocky mountain ground, grey-brown stone, light snow dust in the cracks` | Dağ (Ara Bölüm) |
| `Mountain_Path` | `mountain trail, crushed gravel and flat stones, warm grey` | Dağ yolu |
| `Volcano_Ground` | `volcanic ground, black basalt rock with glowing orange lava cracks, ash` | Tutulma (Bölüm IV) |
| `Volcano_Path` | `cooled black lava rock path, cracked plates, faint ember glow` | Yanardağ yolu |

## Diğer amatör duran yerler (Tripo)
| Dosya | Prompt (stil eki + ...) | Neyi değiştirir |
|---|---|---|
| `PathEdgeStones` | `small cluster of flat path border stones with grass tufts, low` | Patika kenarlarına dizilir, yol/çim geçişini gizler |
| `GrassClump` | `clump of tall stylized grass blades with two tiny flowers` | Düz çimi kırar, köy ve orman |
| `Bush` | `round stylized bush with dense leaves, a few berries` | Ağaç aralarındaki boşluklar |
| `Stump` | `cut tree stump with axe, wood chips around` | Köy kenarı detay |
| `Haystack` | `round haystack bale with a pitchfork leaning on it` | Köy |
| `MarketStall` | `small medieval market stall with striped awning, fish and cheese on the counter, cat village` | Köy meydanı |
| `Cart` | `wooden hand cart with sacks and a lantern` | Köy yolları |
| `Lantern` | `iron street lantern on a wooden post, warm glow glass` | Köy gece ışığı |
| `RuinedWall` | `ruined mossy temple wall fragment, pale stone, vines` | Tapınak çevresi |
| `Bones` | `pile of old bones and a broken helmet, rat castle` | Kale köşeleri |
| `Chains` | `hanging rusty chains with a meat hook from a wooden beam` | Kale |
| `LavaRock` | `jagged black volcanic rock with glowing orange cracks` | Bölüm IV |

## Öncelik sırası
0. **Zemin dokuları** (`Village_Grass`, `Village_Path` ile başla): tüm sahnenin görünümünü en çok bu değiştirir.
1. `House`, `Tree`, `Pine`, `Rock`: kod hazır, hemen etki eder.
2. `Barrel`, `Crate`, `Well`, `Torch`, `CatStatue`: köyü en çok değiştiren objeler.
3. Tapınak seti, ardından kale seti.

## Boss karakteri: Corrupted Guardian (Bölüm II)
Şu an yedek olarak taşa çevrilmiş Purrcival modeli kullanılıyor. Model gelince kod hazır: `Resources/Models/Guardian.fbx` (boy 5.2 m, `Models.Guardian`).

**Prompt (Text to 3D, karakter):**
`Corrupted temple guardian boss: a colossal ancient stone cat knight statue awakened by dark magic. Hulking heavy body of weathered blue-grey temple stone, deep cracks glowing violet, jagged purple crystal clusters bursting from both shoulders and the back, glowing violet eyes, a crescent moon emblem on the chest plate chipped and corrupted, moss and hanging vines on the arms, oversized stone fists, a cracked stone greatsword strapped on the back. Stylized hand-painted fantasy game style, Warcraft-like proportions, standing in T-pose, arms straight out, full body, clean silhouette, single character, no base, no background.`

Ayarlar: Quad/Low-poly (hedef ~20–30k üçgen), doku 2K, **T-pose** şart (otomatik iskelet için). Negatif: `no pedestal, no ground, no floating parts, no extra characters`.

İşleme: indirilen GLB → `blender -b --python Tools/blender/auto_rig.py -- <glb> <Guardian.fbx>` → `retarget_char.py` (UAL animasyonları: idle, walk, attack, slam, cast, die) → `Assets/KediSovalye/Resources/Models/Guardian.fbx`.

## Boss arenası: Gnasher'ın Zehir Meydanı (Bölüm I)
Şu an koddan köy meydanı (`LevelBuilder.VillageSquareArena`). Model gelince `Resources/Props/GnasherArena.glb` (`prop.mjs ... GnasherArena 40000 2048`) olarak bağlanacak.

**Prompt (Text to 3D, sahne):**
`Circular boss arena diorama: a ruined cat village square taken over by rat raiders, round cobblestone plaza about 30 meters wide with a flat open center for fighting. Around the edge: bubbling iron cauldrons of glowing toxic green poison, wooden alchemy tables with colorful potion bottles, tipped-over barrels leaking green sludge into small puddles, broken wooden fences, torn purple rat banners on poles, half-burned cottages with thatched roofs in the background ring, crates and sacks, a stone well covered in green slime. Toxic green glow, eerie but readable. Stylized hand-painted fantasy game style, Warcraft-like, top-down friendly, single connected piece, flat empty center, no characters.`

Ayarlar: Low-poly (~40k üçgen), doku 2K. Negatif: `no characters, no creatures, no floating parts, no dome, no roof over the plaza`.

## Bölüm I: Zehirli dere ve köprüler
Dere koddan çiziliyor (akan parlak yeşil su, çamurlu kıyı, sis, kabarcık: `World/PoisonCreek.cs`). Aşağıdaki modeller gelince kendiliğinden kullanılır (`node Tools/gltf/prop.mjs <glb> <Ad> <üçgen> 1024`):

| Dosya | Prompt (stil eki: `stylized hand-painted fantasy game asset, Warcraft-like, single object, no base, no background`) | Nerede |
|---|---|---|
| `WoodBridge` | `sturdy arched wooden plank bridge over a small creek, about 6 meters long and 3 meters wide, thick oak planks, rope-wrapped wooden railings, iron nails, mossy stone footings at both ends, cat village style` | Ana yoldaki köprü (Kral yıkar). Hedef ~8k üçgen |
| `BrokenBridge` | `the same arched wooden plank bridge destroyed in the middle: two broken halves hanging from mossy stone footings at both ends, snapped splintered planks, torn rope railings dangling, the center collapsed down, cat village style` | Kral yıktıktan sonra kalan kalıntı. ~8k üçgen |
| `CreekSegment` | `straight section of a narrow poisoned creek, about 8 meters long and 3.5 meters wide channel, glowing toxic green water flowing between muddy low banks, wet slimy stones and green moss along the edges, a few cattail reeds, both ends cut straight so pieces can be tiled end to end, flat top-down friendly` | Dere boyunca uç uca dizilir (dere tamamen Tripo görünür). ~10k üçgen, doku 2K |
| `FootBridge` | `narrow old wooden footbridge, single row of weathered planks with one rope handrail, small and rickety, mossy` | Batıdaki kuyu yanı geçiş. ~4k üçgen |
| `CreekRock` | `cluster of smooth wet riverbank stones with green slime and moss, low and flat` | Kıyı süsü. ~2k üçgen |
| `SwampReeds` | `clump of tall swamp reeds and cattails with a few sickly yellow-green leaves` | Kıyı süsü. ~2k üçgen |
| `DeadTree` | `small twisted dead tree with bare black branches, poisoned bark with green glowing cracks` | Kıyıda seyrek. ~4k üçgen |

**Az krediyle (öncelik):** 1) `WoodBridge` 2) `CreekSegment` — bu ikisi yeter (yaya köprüsü = WoodBridge dar ölçek, köprü çökünce model eğilip zehre gömülür, kıyı süsleri CreekSegment'in içinde). 3) İsteğe bağlı `BrokenBridge` (çöküşten sonra kalan kırık uçlar).
