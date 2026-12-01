# Karanlık ambient döngü (kale): alçak drone + minör pad + uzak çan + gece rüzgârı, basit yankı. Saf Python, mono 22050 Hz.
import math, random, wave, struct, sys
SR = 22050; DUR = 64.0; N = int(SR * DUR)
random.seed(7)
out = [0.0] * N
TAU = 2 * math.pi
def note(m): return 440.0 * 2 ** ((m - 69) / 12)
# 1) Drone: D1+D2+A2, yavaş nefes alan genlik
for i in range(N):
    t = i / SR
    br = 0.75 + 0.25 * math.sin(TAU * t / 16.0)
    s = 0.45 * math.sin(TAU * note(38) * t) + 0.25 * math.sin(TAU * note(26) * t + 0.3) + 0.18 * math.sin(TAU * note(45) * t * 1.0015)
    s += 0.06 * math.sin(TAU * note(50) * t * 0.998)
    out[i] += s * br * 0.32
# 2) Minör pad akorları (Dm - Bb - Gm - A), her biri 16 sn, yumuşak giriş/çıkış, hafif detune
chords = [[50, 53, 57, 62], [46, 50, 53, 58], [43, 50, 55, 58], [45, 49, 52, 57]]
seg = N // 4
for ci, ch in enumerate(chords):
    for k in range(int(seg * 1.25)):
        i = ci * seg + k
        idx = i % N
        t = i / SR
        env = math.sin(math.pi * k / (seg * 1.25)) ** 2
        s = 0
        for m in ch:
            f = note(m)
            s += math.sin(TAU * f * t) + 0.35 * math.sin(TAU * f * 2.003 * t) + 0.5 * math.sin(TAU * f * 0.997 * t + 1.1)
        out[idx] += s * env * 0.028
# 3) Uzak çanlar: seyrek, inharmonik kısmi sesler, uzun sönüm
bells = [(3.0, 74), (13.5, 69), (22.0, 72), (35.0, 74), (44.5, 65), (53.0, 69), (60.0, 62)]
for (st, m) in bells:
    f = note(m)
    parts = [(1.0, 1.0), (2.76, 0.45), (5.4, 0.25), (0.5, 0.35)]
    for k in range(int(SR * 7)):
        i = (int(st * SR) + k) % N
        t = k / SR
        env = math.exp(-t * 0.9)
        s = sum(a * math.sin(TAU * f * r * t) for r, a in parts)
        out[i] += s * env * 0.05
# 4) Rüzgâr: süzgeçlenmiş gürültü, yavaş dalgalanan
lp = 0.0; lp2 = 0.0
for i in range(N):
    t = i / SR
    a = 0.02 + 0.015 * math.sin(TAU * t / 11.0) ** 2
    lp += (random.uniform(-1, 1) - lp) * a
    lp2 += (lp - lp2) * 0.05
    out[i] += lp2 * (0.9 + 0.6 * math.sin(TAU * t / 9.0)) * 0.9
# 5) Yankı (dairesel: döngü dikişsiz)
for d, g in ((int(SR * 0.37), 0.32), (int(SR * 0.61), 0.25), (int(SR * 1.13), 0.18)):
    src = out[:]
    for _ in range(2):
        for i in range(N):
            out[i] += src[(i - d) % N] * g
        src = [x * g for x in src]
# Normalize + yumuşak sınırlayıcı
pk = max(abs(x) for x in out)
out = [math.tanh(1.3 * x / pk) * 0.8 for x in out]
with wave.open(sys.argv[1], 'wb') as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes(b''.join(struct.pack('<h', int(x * 32767)) for x in out))
print("ok", N)
