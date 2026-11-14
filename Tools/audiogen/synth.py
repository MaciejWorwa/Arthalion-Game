# Arthalion – proceduralna synteza dźwięku (numpy): instrumenty, perkusja, pogłos, zapis do OGG (ffmpeg) albo WAV.
import os, subprocess, wave
import numpy as np
from scipy.signal import fftconvolve, butter, sosfilt

SR = 32000
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Arthalion', 'Audio')


def midi(n):
    return 440.0 * 2 ** ((n - 69) / 12.0)


def t_axis(dur):
    return np.arange(int(dur * SR)) / SR


def env_adsr(n, a=0.01, d=0.1, s=0.7, r=0.2, total=None):
    total = total if total is not None else n / SR
    t = np.arange(n) / SR
    e = np.ones(n) * s
    if a > 0:
        m = t < a
        e[m] = t[m] / a
    m = (t >= a) & (t < a + d)
    e[m] = 1 - (1 - s) * (t[m] - a) / max(1e-6, d)
    rel = total - r
    m = t >= rel
    e[m] *= np.clip(1 - (t[m] - rel) / max(1e-6, r), 0, 1)
    return e


def lowpass(x, fc, order=2):
    sos = butter(order, min(0.99, fc / (SR / 2)), btype='low', output='sos')
    return sosfilt(sos, x, axis=0)


def highpass(x, fc, order=2):
    sos = butter(order, min(0.99, fc / (SR / 2)), btype='high', output='sos')
    return sosfilt(sos, x, axis=0)


def bandpass(x, lo, hi, order=2):
    sos = butter(order, [lo / (SR / 2), min(0.99, hi / (SR / 2))], btype='band', output='sos')
    return sosfilt(sos, x, axis=0)


# ---------------------------------------------------------------- instrumenty (zwracają mono)
def pluck(f, dur, bright=1.0, decay=1.0, rng=None, nh=14):
    """Szarpana struna (harfa/lutnia): harmoniczne gasnące tym szybciej, im wyższe; lekka nieharmoniczność."""
    t = t_axis(dur)
    x = np.zeros_like(t)
    rng = rng or np.random.default_rng(int(f * 100))
    for k in range(1, nh + 1):
        fk = f * k * (1 + 0.0004 * k * k)
        if fk > SR / 2.2:
            break
        a = (1.0 / k ** (1.25 - 0.35 * bright)) * (0.8 + 0.4 * rng.random())
        d = (1.2 + 0.9 * k ** 1.3) / decay
        x += a * np.sin(2 * np.pi * fk * t + rng.random() * 6.28) * np.exp(-d * t)
    att = np.exp(-t * 400) * rng.standard_normal(len(t)) * 0.07 * bright
    x += highpass(att, 1500)
    x *= np.minimum(1, t / 0.002)
    tail = np.clip((dur - t) / 0.05, 0, 1)
    return x * tail * 0.5


def flute(f, dur, vib=5.2, breath=0.12, rng=None):
    t = t_axis(dur)
    rng = rng or np.random.default_rng(int(f))
    vibr = 1 + 0.004 * np.sin(2 * np.pi * vib * t + rng.random() * 6) * np.minimum(1, t / 0.4)
    ph = 2 * np.pi * np.cumsum(f * vibr) / SR
    x = np.sin(ph) + 0.25 * np.sin(2 * ph) + 0.08 * np.sin(3 * ph) + 0.03 * np.sin(4 * ph)
    n = rng.standard_normal(len(t))
    x += breath * bandpass(n, f * 0.8, min(SR / 2.3, f * 4))
    e = env_adsr(len(t), a=0.06, d=0.15, s=0.8, r=min(0.25, dur * 0.4))
    return x * e * 0.32


def pad(freqs, dur, bright=0.5, detune=0.004, att=0.8, rel=1.0, rng=None):
    """Smyczki/plama: odstrojone piły (addytywnie), łagodny atak, filtr."""
    t = t_axis(dur)
    rng = rng or np.random.default_rng(int(sum(freqs)))
    x = np.zeros_like(t)
    nh = int(4 + bright * 10)
    for f in freqs:
        for dv in (-detune, 0, detune):
            ff = f * (1 + dv)
            ph = rng.random() * 6.28
            for k in range(1, nh + 1):
                if ff * k > SR / 2.5:
                    break
                x += (1.0 / k) * np.sin(2 * np.pi * ff * k * t + ph * k) / 3
    x *= 1 + 0.08 * np.sin(2 * np.pi * 0.3 * t)
    e = env_adsr(len(t), a=att, d=0.5, s=0.85, r=rel)
    return x * e * 0.12 / max(1, len(freqs) ** 0.5)


def bell(f, dur, rng=None):
    t = t_axis(dur)
    parts = [(1, 1, 1.0), (2.0, 0.5, 1.6), (2.76, 0.35, 2.2), (5.4, 0.2, 3.5), (8.93, 0.08, 5)]
    x = np.zeros_like(t)
    for r, a, d in parts:
        x += a * np.sin(2 * np.pi * f * r * t) * np.exp(-t * d * 1.2)
    return x * np.minimum(1, t / 0.003) * 0.25


def bass_pluck(f, dur):
    t = t_axis(dur)
    x = np.sin(2 * np.pi * f * t) + 0.35 * np.sin(4 * np.pi * f * t) + 0.12 * np.sin(6 * np.pi * f * t)
    return x * np.exp(-t * 2.5) * np.minimum(1, t / 0.005) * np.clip((dur - t) / 0.04, 0, 1) * 0.4


def staccato_str(f, dur):
    t = t_axis(dur)
    x = np.zeros_like(t)
    for k in range(1, 9):
        x += np.sin(2 * np.pi * f * k * t) / k
    e = env_adsr(len(t), a=0.01, d=0.08, s=0.5, r=0.06)
    return lowpass(x * e, 2200) * 0.22


def brass(f, dur):
    t = t_axis(dur)
    x = np.zeros_like(t)
    for k in range(1, 12):
        x += np.sin(2 * np.pi * f * k * t) / k ** 0.9
    e = env_adsr(len(t), a=0.05, d=0.2, s=0.75, r=0.2)
    x = lowpass(x * e, 900 + 1800 * 0.5)
    return x * 0.12


def viol(f, dur, rng=None):
    """Smyczek solo (skrzypce ludowe/fidel): piła z wibratem narastającym w trakcie dźwięku, ciepły filtr."""
    t = t_axis(dur)
    rng = rng or np.random.default_rng(int(f * 7))
    vibr = 1 + 0.006 * np.sin(2 * np.pi * 5.6 * t + rng.random() * 6) * np.minimum(1, t / 0.5)
    ph = 2 * np.pi * np.cumsum(f * vibr) / SR
    x = np.zeros_like(t)
    for k in range(1, 10):
        if f * k > SR / 2.5:
            break
        x += np.sin(k * ph) / k
    x += 0.03 * highpass(rng.standard_normal(len(t)), 2500)
    e = env_adsr(len(t), a=0.09, d=0.2, s=0.8, r=min(0.3, dur * 0.4))
    return lowpass(x * e, 2600) * 0.2


def drone(f, dur):
    t = t_axis(dur)
    x = np.sin(2 * np.pi * f * t) + 0.5 * np.sin(2 * np.pi * f * 1.5 * t) + 0.3 * np.sin(2 * np.pi * f * 2 * t)
    x *= 1 + 0.15 * np.sin(2 * np.pi * 0.11 * t)
    return x * env_adsr(len(t), a=2.0, d=0.5, s=0.9, r=2.0) * 0.09


# ---------------------------------------------------------------- perkusja
def tom(f0=110, dur=0.5, rng=None):
    t = t_axis(dur)
    f = f0 * (1 + 0.8 * np.exp(-t * 25))
    ph = 2 * np.pi * np.cumsum(f) / SR
    x = np.sin(ph) * np.exp(-t * 7)
    rng = rng or np.random.default_rng(int(f0))
    x += lowpass(rng.standard_normal(len(t)) * np.exp(-t * 60), 2500) * 0.3
    return x * 0.6


def frame_drum(dur=0.35, rng=None):
    t = t_axis(dur)
    rng = rng or np.random.default_rng(7)
    x = np.sin(2 * np.pi * 150 * (1 + 0.4 * np.exp(-t * 30)) * t) * np.exp(-t * 14)
    x += bandpass(rng.standard_normal(len(t)), 300, 2500) * np.exp(-t * 30) * 0.5
    return x * 0.4


def shaker(dur=0.08, rng=None):
    t = t_axis(dur)
    rng = rng or np.random.default_rng(3)
    return highpass(rng.standard_normal(len(t)), 5000) * np.exp(-t * 60) * 0.12


def big_drum(dur=0.9, rng=None):
    t = t_axis(dur)
    f = 55 * (1 + 1.2 * np.exp(-t * 18))
    ph = 2 * np.pi * np.cumsum(f) / SR
    rng = rng or np.random.default_rng(11)
    x = np.sin(ph) * np.exp(-t * 4) + lowpass(rng.standard_normal(len(t)) * np.exp(-t * 40), 800) * 0.4
    return x * 0.8


# ---------------------------------------------------------------- miks
def place(buf, x, at, gain=1.0, pan=0.0):
    """Dodaje mono x do stereo bufora od próbki at z panoramą (−1 lewo … 1 prawo)."""
    i = int(at)
    if i >= len(buf):
        return
    n = min(len(x), len(buf) - i)
    l = np.sqrt(0.5 * (1 - pan)); r = np.sqrt(0.5 * (1 + pan))
    buf[i:i + n, 0] += x[:n] * gain * l
    buf[i:i + n, 1] += x[:n] * gain * r


def impulse(seconds=2.4, damp=3.0, seed=1):
    rng = np.random.default_rng(seed)
    n = int(seconds * SR)
    t = np.arange(n) / SR
    ir = np.zeros((n, 2))
    for c in range(2):
        noise = rng.standard_normal(n)
        noise = lowpass(noise, 6000) * np.exp(-t * damp)
        ir[:, c] = noise
    ir[:int(0.012 * SR)] *= np.linspace(0, 1, int(0.012 * SR))[:, None]
    return ir / np.sqrt((ir ** 2).sum(axis=0))


def reverb(buf, wet=0.25, seconds=2.4, damp=3.0):
    ir = impulse(seconds, damp)
    out = np.zeros((len(buf) + len(ir) - 1, 2))
    for c in range(2):
        out[:, c] = fftconvolve(buf[:, c], ir[:, c])
    out[:len(buf)] += 0
    res = out.copy()
    res[:len(buf)] = buf * (1 - wet) + out[:len(buf)] * wet
    res[len(buf):] = out[len(buf):] * wet
    return res


def loopify(buf, length):
    """Zawija ogon (pogłos, wybrzmienia) na początek – pętla gra bez przeskoku."""
    out = buf[:length].copy()
    tail = buf[length:]
    k = 0
    while len(tail) > 0:
        n = min(len(tail), length)
        out[:n] += tail[:n]
        tail = tail[n:]
        k += 1
    return out


def normalize(buf, peak=0.85):
    m = np.max(np.abs(buf)) + 1e-9
    return buf * (peak / m)


def soft_clip(buf):
    return np.tanh(buf * 1.1) / np.tanh(1.1)


def save(buf, cat, name, quality=4):
    os.makedirs(os.path.join(OUT, cat), exist_ok=True)
    if buf.ndim == 1:
        buf = buf[:, None]
    pcm = (np.clip(buf, -1, 1) * 32767).astype(np.int16)
    wav = os.path.join(OUT, cat, name + '.wav')
    with wave.open(wav, 'wb') as w:
        w.setnchannels(pcm.shape[1]); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(pcm.tobytes())
    ogg = os.path.join(OUT, cat, name + '.ogg')
    try:
        subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', wav, '-c:a', 'libvorbis', '-q:a', str(quality), ogg], check=True)
        os.remove(wav)
        return ogg
    except Exception:
        return wav     # bez ffmpeg zostaje WAV – Unity też go wczyta
