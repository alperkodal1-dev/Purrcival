# Dikişsiz, el boyaması tarzında zemin dokuları üretir (Resources/Ground).
# Her şey periyodik (sarmalanan) gürültü ve Voronoi ile hesaplanır, bu yüzden dokular kusursuz tekrar eder.
#
# Kullanım:
#   blender -b --python ground_textures.py -- <çıktı klasörü> [bölge ...]
#   bölgeler: Village (varsayılan), Forest, Castle, Mountain, Volcano, Grass (Terrain çim yaprakları)
import bpy, sys, os
import numpy as np

args = sys.argv[sys.argv.index('--') + 1:]
OUT = args[0]
REGIONS = args[1:] or ["Village"]
N = 1024
os.makedirs(OUT, exist_ok=True)


# ------------------------------------------------------------------ periyodik gürültü
def value_noise(grid, seed):
    """grid x grid rastgele değer, kenarları sarmalanarak N x N'e yumuşak (smoothstep) büyütülür."""
    rng = np.random.default_rng(seed)
    g = rng.random((grid, grid)).astype(np.float32)
    c = np.arange(N, dtype=np.float32) * grid / N
    i0 = np.floor(c).astype(int); f = c - i0
    i1 = (i0 + 1) % grid; i0 = i0 % grid
    f = f * f * (3 - 2 * f)
    a = g[i0][:, i0]; b = g[i0][:, i1]; cc = g[i1][:, i0]; d = g[i1][:, i1]
    fy = f[:, None]; fx = f[None, :]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (cc * (1 - fx) + d * fx) * fy


def fbm(base, octaves, seed, gain=0.5):
    out = np.zeros((N, N), np.float32); amp = 1.0; tot = 0.0; grid = base
    for o in range(octaves):
        if grid > N: break
        out += value_noise(grid, seed + o * 31) * amp
        tot += amp; amp *= gain; grid *= 2
    return out / tot


def warp(img, dx, dy):
    """Alan bükme (domain warp): img'yi dx,dy piksel kaydırarak örnekler (sarmalı)."""
    yy, xx = np.mgrid[0:N, 0:N]
    sx = (xx + dx).astype(int) % N; sy = (yy + dy).astype(int) % N
    return img[sy, sx]


def voronoi(cells, seed, jitter=0.8):
    """Sarmalı Voronoi: F1, F2 mesafeleri (piksel) ve en yakın hücre kimliği."""
    rng = np.random.default_rng(seed)
    pts = (rng.random((cells, cells, 2)) - 0.5) * jitter + 0.5   # hücre içi konum 0..1
    size = N / cells
    yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
    cx = np.floor(xx / size).astype(int); cy = np.floor(yy / size).astype(int)
    f1 = np.full((N, N), 1e9, np.float32); f2 = np.full((N, N), 1e9, np.float32)
    ids = np.zeros((N, N), int)
    for oy in (-1, 0, 1):
        for ox in (-1, 0, 1):
            nx = cx + ox; ny = cy + oy
            wx = nx % cells; wy = ny % cells
            px = (nx + pts[wy, wx, 0]) * size; py = (ny + pts[wy, wx, 1]) * size
            d = np.sqrt((xx - px) ** 2 + (yy - py) ** 2)
            closer = d < f1
            f2 = np.where(closer, f1, np.minimum(f2, d))
            ids = np.where(closer, wy * cells + wx, ids)
            f1 = np.where(closer, d, f1)
    return f1, f2, ids


def hexc(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)


def lerp(a, b, t):
    t = np.clip(t, 0, 1)[..., None]
    return a * (1 - t) + b * t


def posterize(img, steps=14):
    """Hafif ton basamakları: boyanmış, fırça darbeli görünüm."""
    return np.round(img * steps) / steps * 0.35 + img * 0.65


def save(img, name):
    img = np.clip(img, 0, 1)
    rgba = np.ones((N, N, 4), np.float32); rgba[..., :3] = img
    im = bpy.data.images.new(name, N, N, alpha=False)
    im.pixels = rgba[::-1].ravel()          # Blender görselleri alttan üste
    im.filepath_raw = os.path.join(OUT, name + ".png"); im.file_format = 'PNG'
    im.save()
    print("KAYDET", name)


def splats(img, count, radius, colors, seed, mask=None, elong=1.0):
    """Küçük boya lekeleri (çiçek, çakıl, yaprak): sarmalı yerleştirilir."""
    rng = np.random.default_rng(seed)
    r = int(radius * 2) + 2
    oy, ox = np.mgrid[-r:r + 1, -r:r + 1].astype(np.float32)
    for _ in range(count):
        x, y = rng.integers(0, N, 2)
        if mask is not None and mask[y, x] < rng.random(): continue
        rad = radius * rng.uniform(0.6, 1.3)
        ang = rng.uniform(0, np.pi)
        ca, sa = np.cos(ang), np.sin(ang)
        u = (ox * ca + oy * sa) / (rad * elong); v = (-ox * sa + oy * ca) / rad
        a = np.clip(1.2 - (u * u + v * v), 0, 1)[..., None]
        col = colors[rng.integers(0, len(colors))] * rng.uniform(0.9, 1.1)
        ys = (np.arange(y - r, y + r + 1)) % N; xs = (np.arange(x - r, x + r + 1)) % N
        patch = img[np.ix_(ys, xs)]
        img[np.ix_(ys, xs)] = patch * (1 - a) + col * a


def blades(img, count, length, colors, seed, mask=None):
    """Kısa, ince fırça darbeleri: çim yaprakları (çoğu yukarı doğru, hafif açılı)."""
    rng = np.random.default_rng(seed)
    for _ in range(count):
        x, y = rng.integers(0, N, 2)
        if mask is not None and mask[y, x] < rng.random(): continue
        L = length * rng.uniform(0.6, 1.4)
        ang = rng.normal(-np.pi / 2, 0.45)
        col = colors[rng.integers(0, len(colors))] * rng.uniform(0.92, 1.08)
        steps = int(L)
        for s in range(steps):
            t = s / max(1, steps - 1)
            px = int(x + np.cos(ang) * s) % N; py = int(y + np.sin(ang) * s) % N
            w = 1 if t > 0.6 else 2
            a = 0.85 * (1 - t * 0.5)
            img[py:py + w, px:px + w] = img[py:py + w, px:px + w] * (1 - a) + col * a


# ------------------------------------------------------------------ dokular
def grass(name, dark, mid, light, seed, flowers=True, moss=False):
    n = fbm(4, 6, seed)
    n2 = fbm(16, 4, seed + 9)
    t = n * 0.75 + n2 * 0.45 - 0.1
    img = lerp(lerp(dark, mid, t * 1.6), light, (t - 0.55) * 2.2)
    img = posterize(img)
    # Yonca/koyu yama: büyük ölçekli gürültüyle
    patch = np.clip((fbm(8, 4, seed + 3) - 0.55) * 4, 0, 1)
    img = lerp(img, dark * 0.85, patch * 0.45)
    density = np.clip(0.55 + (n - 0.5), 0.2, 1)
    blades(img, 42000, 10, [dark * 0.9, mid, light, light * 1.08, mid * 0.85], seed + 1, density)
    if moss:
        splats(img, 900, 6, [light * 0.95, mid * 1.1], seed + 4, None, 1.0)
    if flowers:
        fl = np.clip((fbm(8, 3, seed + 7) - 0.5) * 3, 0, 1)
        splats(img, 1300, 2.8, [hexc("ffe066"), hexc("fff4c2"), hexc("ffd23a")], seed + 5, fl)
        splats(img, 600, 3.8, [mid * 0.8, dark * 1.1], seed + 6, fl, 1.6)   # yonca yaprakları
    save(img, name)


def cobble(name, stoneA, stoneB, gap, gapGrass, seed, cells=11, square=False, moss=0.25):
    f1, f2, ids = voronoi(cells, seed, 0.35 if square else 0.85)
    edge = f2 - f1                              # taş kenarına uzaklık
    size = N / cells
    rng = np.random.default_rng(seed + 1)
    tint = rng.random(cells * cells).astype(np.float32)[ids]
    shade = rng.uniform(0.85, 1.1, cells * cells).astype(np.float32)[ids]
    noise = fbm(32, 4, seed + 2)
    stone = lerp(stoneA, stoneB, tint * 0.8 + noise * 0.4) * shade[..., None]
    # Yuvarlak taş: kenara yaklaştıkça koyulaşır, üst-solda ışık
    bevel = np.clip(edge / (size * 0.22), 0, 1)
    gx = np.roll(edge, -2, 1) - np.roll(edge, 2, 1); gy = np.roll(edge, -2, 0) - np.roll(edge, 2, 0)
    light = np.clip((-gx - gy) * 0.08, -0.25, 0.25) * (1 - bevel)
    stone = stone * (0.72 + 0.28 * bevel)[..., None] + light[..., None]
    # Çatlaklar
    crack = np.clip(1 - np.abs(fbm(24, 3, seed + 8) - 0.5) * 40, 0, 1) * (fbm(6, 2, seed + 9) > 0.6)
    stone = stone * (1 - crack[..., None] * 0.35)
    # Aralık: toprak + biraz çim
    gapmix = fbm(16, 3, seed + 4)
    gapcol = lerp(gap, gapGrass, (gapmix - 0.45) * 3)
    w = size * 0.055
    gapmask = np.clip((w - edge) / (w * 0.6) + 0.5, 0, 1)
    img = lerp(stone, gapcol, gapmask)
    if moss > 0:
        mm = np.clip((fbm(8, 4, seed + 11) - (1 - moss)) * 5, 0, 1) * np.clip(1 - edge / (size * 0.3), 0, 1)
        img = lerp(img, gapGrass * 1.05, mm * 0.6)
    img = posterize(img, 18)
    save(img, name)


def dirt(name, a, b, pebble, seed, wet=False):
    n = fbm(8, 6, seed)
    img = lerp(a, b, n * 1.2 - 0.1)
    streak = fbm(64, 3, seed + 2)
    img = img * (0.9 + streak[..., None] * 0.2)
    img = posterize(img)
    splats(img, 1600, 3.2, [pebble, pebble * 1.15, pebble * 0.8, a * 0.75], seed + 3, None, 1.3)
    splats(img, 260, 6, [a * 0.8, b * 1.1], seed + 4, None, 1.8)
    if wet:
        img = lerp(img, img * 0.7, np.clip((fbm(6, 3, seed + 7) - 0.6) * 4, 0, 1))
    save(img, name)


def lava(name, seed):
    f1, f2, ids = voronoi(9, seed, 0.9)
    edge = f2 - f1
    n = fbm(16, 5, seed + 1)
    rock = lerp(hexc("4a3d36"), hexc("7d6a5c"), n * 1.3 - 0.2)
    glow = np.clip(1 - edge / 7.0, 0, 1) ** 1.5
    hot = lerp(hexc("c2410c"), hexc("ffb347"), glow)
    img = lerp(rock, hot, glow * 0.95)
    img = posterize(img, 16)
    save(img, name)



# ------------------------------------------------------------------ çim yaprakları (Terrain detay dokusu, saydam)
def blades_tex(name, seed, flowers=False):
    """Alttan yelpaze gibi açılan çim yaprakları; açık ve renksize yakın (Terrain renk tonuyla boyar). 512'de çizip 256'ya iner."""
    S = 512
    rng = np.random.default_rng(seed)
    rgb = np.zeros((S, S, 3), np.float32); a = np.zeros((S, S), np.float32)
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    tips = []
    for i in range(26):
        x0 = rng.uniform(S * 0.25, S * 0.75)
        L = rng.uniform(S * 0.45, S * 0.92)
        lean = rng.normal(0, 0.32) + (x0 - S / 2) / S * 0.9
        w0 = rng.uniform(9, 15)
        shade = rng.uniform(0.78, 1.0)
        steps = int(L)
        for s in range(0, steps, 2):
            t = s / L
            cx = x0 + np.sin(lean) * s + lean * 40 * t * t
            cy = S - 1 - np.cos(lean) * s
            w = w0 * (1 - t) ** 0.8 + 0.8
            y0i, y1i = int(cy - 3), int(cy + 3)
            x0i, x1i = int(cx - w - 1), int(cx + w + 1)
            if y1i < 0 or y0i >= S: continue
            ys = slice(max(0, y0i), min(S, y1i)); xs = slice(max(0, x0i), min(S, x1i))
            d = np.abs(xx[ys, xs] - cx) / w
            m = np.clip(1.4 - d, 0, 1)
            col = np.array([0.62, 0.78, 0.45]) * (0.75 + 0.25 * t) * shade + np.array([0.25, 0.2, 0.25]) * t * t
            sel = m > a[ys, xs] * 0.98
            for c in range(3):
                rgb[ys, xs, c] = np.where(sel, col[c] * (0.85 + 0.15 * (1 - d)), rgb[ys, xs, c])
            a[ys, xs] = np.maximum(a[ys, xs], m)
        tips.append((cx, cy))
    if flowers:
        cols = [np.array([1.0, 0.92, 0.35]), np.array([1, 1, 1]), np.array([1.0, 0.62, 0.78]), np.array([0.78, 0.66, 1.0])]
        for (cx, cy) in rng.permutation(np.array(tips))[:6]:
            col = cols[rng.integers(0, len(cols))]
            r = rng.uniform(15, 21)
            d = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2) / r
            m = np.clip(1.3 - d, 0, 1)
            centre = np.clip(1.0 - d * 2.4, 0, 1)[..., None]
            petal = col * (0.85 + 0.15 * (1 - d))[..., None]
            c2 = petal * (1 - centre) + np.array([1.0, 0.8, 0.2]) * centre
            sel = (m > 0.05)[..., None]
            rgb = np.where(sel, c2 * m[..., None] + rgb * (1 - m[..., None]), rgb)
            a = np.maximum(a, m)
    # 2x küçült (kenar yumuşatma)
    rgb = rgb.reshape(S // 2, 2, S // 2, 2, 3).mean(axis=(1, 3)); a = a.reshape(S // 2, 2, S // 2, 2).mean(axis=(1, 3))
    n = S // 2
    rgba = np.zeros((n, n, 4), np.float32); rgba[..., :3] = np.clip(rgb / np.maximum(a[..., None], 1e-3), 0, 1); rgba[..., 3] = np.clip(a * 1.15, 0, 1)
    im = bpy.data.images.new(name, n, n, alpha=True)
    im.pixels = rgba[::-1].ravel()
    im.filepath_raw = os.path.join(OUT, name + ".png"); im.file_format = 'PNG'; im.save()
    print("KAYDET", name)

for reg in REGIONS:
    if reg == "Grass":
        blades_tex("GrassBlades", 7); blades_tex("GrassFlowers", 8, flowers=True)
    if reg == "Village":
        grass("Village_Grass", hexc("355a26"), hexc("557f34"), hexc("8aab4c"), 11)
        cobble("Village_Path", hexc("8d8474"), hexc("c4b79c"), hexc("6e5538"), hexc("5f8f36"), 21)
        dirt("Village_Dirt", hexc("7a5a3a"), hexc("a88559"), hexc("9c958a"), 31)
    elif reg == "Forest":
        grass("Forest_Grass", hexc("1f3d2a"), hexc("2f5a3a"), hexc("5b8a4c"), 41, flowers=False, moss=True)
        cobble("Forest_Path", hexc("7d8790"), hexc("aab4ba"), hexc("3a3f36"), hexc("3f6b3a"), 51, cells=8, square=True, moss=0.45)
    elif reg == "Castle":
        cobble("Castle_Floor", hexc("3d3744"), hexc("5f5768"), hexc("231e28"), hexc("4a3d3a"), 61, cells=9, square=True, moss=0)
        cobble("Castle_Path", hexc("2f2a36"), hexc("4b4356"), hexc("1a1620"), hexc("3a2f40"), 71, cells=13, moss=0)
    elif reg == "Mountain":
        dirt("Mountain_Rock", hexc("5d5850"), hexc("8a857a"), hexc("d8dde2"), 81)
        dirt("Mountain_Path", hexc("7a7468"), hexc("a39d90"), hexc("6b655b"), 91)
    elif reg == "Volcano":
        lava("Volcano_Ground", 101)
        cobble("Volcano_Path", hexc("5a4c44"), hexc("8a786a"), hexc("6a2a10"), hexc("e0601a"), 111, cells=7, moss=0)
print("DONE")
