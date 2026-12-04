# Arena müziği (kullanıcı 3.12: "sakin bir davul müziği olsun sadece, WoW'daki gibi"): yalnız davul, ağır tempo, kesintisiz döngü.
# Büyük savaş davulu (taiko benzeri) + orta tom + yumuşak el davulu tıkırtısı + seyrek uzak gümbürtü; büyük salon yankısı.
# numpy, stereo 44.1 kHz. Kullanım: python arena_drums.py <çıktı.wav>
import sys, wave
import numpy as np

SR = 44100; BPM = 66; BEAT = 60.0 / BPM; BARS = 16
L = int(round(BARS * 4 * BEAT * SR))
rng = np.random.default_rng(11)
out = np.zeros((L + SR * 4, 2))

def add(sig, t, pan=0.0, gain=1.0):
    i = int(t * SR); n = len(sig)
    lg, rg = np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)
    out[i:i + n, 0] += sig * gain * lg * 1.414
    out[i:i + n, 1] += sig * gain * rg * 1.414

def lowpass(x, a):   # tek kutuplu alçak geçiren (a küçük = daha boğuk)
    y = np.empty_like(x); acc = 0.0
    for k in range(len(x)): acc += a * (x[k] - acc); y[k] = acc
    return y

def taiko(f0=52.0, dur=2.2, vel=1.0):
    n = int(dur * SR); t = np.arange(n) / SR
    f = f0 * (1 + 0.55 * np.exp(-t * 18))                 # vuruşta perde düşer
    ph = 2 * np.pi * np.cumsum(f) / SR
    body = np.sin(ph) * np.exp(-t * 2.1) + 0.35 * np.sin(ph * 1.52) * np.exp(-t * 4.5)
    skin = lowpass(rng.standard_normal(n) * np.exp(-t * 38), 0.08) * 1.6
    return (body + skin) * vel

def tom(f0=105.0, dur=1.0, vel=1.0):
    n = int(dur * SR); t = np.arange(n) / SR
    f = f0 * (1 + 0.3 * np.exp(-t * 25))
    ph = 2 * np.pi * np.cumsum(f) / SR
    body = np.sin(ph) * np.exp(-t * 5.5) + 0.25 * np.sin(ph * 1.6) * np.exp(-t * 9)
    skin = lowpass(rng.standard_normal(n) * np.exp(-t * 60), 0.15)
    return (body + skin) * vel

def hand(dur=0.25, vel=1.0):   # yumuşak çerçeve/el davulu
    n = int(dur * SR); t = np.arange(n) / SR
    s = lowpass(rng.standard_normal(n), 0.22) * np.exp(-t * 35) + 0.4 * np.sin(2 * np.pi * 210 * t) * np.exp(-t * 28)
    return s * vel

def rumble(dur=3.0, vel=1.0):  # uzak gök gürültüsü gibi davul yuvarlaması (crescendo)
    n = int(dur * SR); t = np.arange(n) / SR
    env = (t / dur) ** 2 * np.exp(-np.maximum(0, t - dur * 0.9) * 30)
    return lowpass(rng.standard_normal(n), 0.012) * env * 6 * vel

def h(x): return x + rng.normal(0, 0.008)   # insan eli: küçük zamanlama kayması

for bar in range(BARS):
    b0 = bar * 4 * BEAT
    phrase = bar % 4
    # 1. vuruş: büyük davul (her ölçü), 3. vuruşta daha hafif ikinci vuruş
    add(taiko(50 + rng.uniform(-1, 1), vel=1.0 if phrase == 0 else 0.82), h(b0), pan=-0.1)
    add(taiko(56, vel=0.55), h(b0 + 2.5 * BEAT), pan=0.15)
    if phrase in (1, 3): add(taiko(48, vel=0.6), h(b0 + 3.0 * BEAT), pan=-0.2)
    # Orta tomlar: 2 ve 4'te, cümle sonunda kısa geçiş
    add(tom(100, vel=0.45), h(b0 + 1 * BEAT), pan=0.35)
    add(tom(92, vel=0.4), h(b0 + 3 * BEAT), pan=-0.35)
    if phrase == 3:
        for k, (f, v) in enumerate([(120, 0.35), (110, 0.42), (98, 0.5), (88, 0.6)]):
            add(tom(f, vel=v), h(b0 + 3 * BEAT + k * BEAT / 4), pan=0.4 - k * 0.25)
    # Yumuşak el davulu: sekizlikler, çok sessiz, vurgulu/vurgusuz
    for e in range(8):
        if rng.random() < 0.8:
            add(hand(vel=(0.16 if e % 2 else 0.09) * rng.uniform(0.8, 1.15)), h(b0 + e * BEAT / 2 + BEAT / 4), pan=0.55 if e % 2 else -0.5)
    # Her 8 ölçünün sonunda uzaktan yükselen gümbürtü
    if bar % 8 == 7: add(rumble(4 * BEAT, vel=0.5), b0, pan=0.0)

# Döngü: taşan kuyruk başa eklenir (kesintisiz)
tail = out[L:].copy(); out = out[:L]; out[:len(tail)] += tail

# Büyük salon yankısı: üstel sönen gürültü dürtü yanıtı (FFT evrişimi), dairesel (döngüye uygun)
ir_n = int(2.6 * SR); t = np.arange(ir_n) / SR
ir = np.stack([lowpass(rng.standard_normal(ir_n), 0.25) * np.exp(-t * 2.4) for _ in range(2)], 1)
ir[:int(0.02 * SR)] = 0
wet = np.zeros_like(out)
for c in range(2):
    F = np.fft.rfft(out[:, c], n=L); G = np.fft.rfft(ir[:, c], n=L)
    wet[:, c] = np.fft.irfft(F * G, n=L)
wet *= 0.32 * np.abs(out).max() / max(1e-9, np.abs(wet).max())
mix = out + wet
# Yumuşak sıkıştırma + -4 dB tepe
mix = np.tanh(mix / np.abs(mix).max() * 1.4) / np.tanh(1.4) * 0.63

pcm = (mix * 32767).astype(np.int16)
with wave.open(sys.argv[1], 'wb') as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
print("ok", L / SR, "s")
