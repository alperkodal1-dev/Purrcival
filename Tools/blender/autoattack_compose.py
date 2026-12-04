# Auto Attack ikonunun arka planı (4.12): diğer el boyaması ikonlarla aynı dil — koyu kor zemin, ortada sıcak parıltı,
# fırça dokusu, kıvılcımlar, iki kılıç arkasında çapraz savuruş izi, kenarda koyu vinyet. 256x256 PNG.
# python autoattack_compose.py <kılıçlar.png> <çıktı.png>
import sys, math, random
import numpy as np
from PIL import Image, ImageFilter, ImageDraw
src, out = sys.argv[1], sys.argv[2]
N = 512
random.seed(7); rng = np.random.default_rng(7)
y, x = np.mgrid[0:N, 0:N] / N
r = np.sqrt((x - 0.5) ** 2 + (y - 0.48) ** 2)
# Zemin: koyu kahve-kızıl → ortada turuncu kor
base = np.stack([0.10 + 0.0 * r, 0.035 + 0.0 * r, 0.02 + 0.0 * r], -1)
glow = np.clip(1.0 - r / 0.55, 0, 1) ** 1.8
base += glow[..., None] * np.array([0.95, 0.42, 0.10])
# Fırça dokusu: büyük ölçekli bulanık gürültü
noise = Image.fromarray((rng.random((N // 8, N // 8)) * 255).astype(np.uint8)).resize((N, N), Image.BICUBIC).filter(ImageFilter.GaussianBlur(6))
nz = np.asarray(noise) / 255.0
base *= (0.75 + 0.5 * nz)[..., None]
img = Image.fromarray((np.clip(base, 0, 1) * 255).astype(np.uint8)).convert("RGBA")
# Savuruş izleri (iki kavisli parlak yay, kılıçların arkasında)
arc = Image.new("RGBA", (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(arc)
for (bb, a0, a1) in [((40, 60, 470, 490), 200, 300), ((42, 30, 472, 460), 240, 340)]:
    for w, al in [(26, 40), (14, 90), (6, 200)]:
        d.arc(bb, a0, a1, fill=(255, 200, 120, al), width=w)
arc = arc.filter(ImageFilter.GaussianBlur(3))
img.alpha_composite(arc)
# Kıvılcımlar
sp = Image.new("RGBA", (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(sp)
for i in range(140):
    px, py = random.gauss(0.5, 0.22) * N, random.gauss(0.5, 0.22) * N
    s = random.choice([1, 1, 2, 2, 3, 4]); al = random.randint(120, 255)
    d.ellipse((px - s, py - s, px + s, py + s), fill=(255, random.randint(150, 220), 80, al))
img.alpha_composite(sp.filter(ImageFilter.GaussianBlur(0.8)))
img.alpha_composite(sp.filter(ImageFilter.GaussianBlur(4)))
# Kılıçlar: arkalarına turuncu hale, üstte kendileri
sw = Image.open(src).convert("RGBA").resize((N, N), Image.LANCZOS)
sw = sw.resize((int(N * 1.05), int(N * 1.05)), Image.LANCZOS); off = (N - sw.width) // 2
halo = Image.new("RGBA", (N, N), (0, 0, 0, 0))
a = sw.split()[3].filter(ImageFilter.GaussianBlur(14))
halo_c = Image.new("RGBA", sw.size, (255, 150, 50, 0)); halo_c.putalpha(a.point(lambda v: min(255, int(v * 1.3))))
halo.alpha_composite(halo_c, (off, off))
img.alpha_composite(halo)
shadow = Image.new("RGBA", sw.size, (0, 0, 0, 0)); shadow.putalpha(sw.split()[3].filter(ImageFilter.GaussianBlur(5)).point(lambda v: int(v * 0.7)))
img.alpha_composite(shadow, (off + 6, off + 8))
img.alpha_composite(sw, (off, off))
# Vinyet + ince koyu kenar
v = np.clip((r - 0.36) / 0.38, 0, 1) ** 1.5
arr = np.asarray(img).astype(np.float32)
arr[..., :3] *= (1 - 0.82 * v)[..., None]
img = Image.fromarray(arr.clip(0, 255).astype(np.uint8))
d = ImageDraw.Draw(img); d.rectangle((0, 0, N - 1, N - 1), outline=(20, 8, 4, 255), width=6)
img.resize((256, 256), Image.LANCZOS).save(out)
print("ok", out)
