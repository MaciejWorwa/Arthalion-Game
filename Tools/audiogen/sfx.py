# Arthalion – efekty dźwiękowe i tła otoczenia (synteza).
import numpy as np
from synth import *

R = np.random.default_rng(2024)


def noise(d):
    return R.standard_normal(int(d * SR))


def env_exp(n, k):
    return np.exp(-np.arange(n) / SR * k)


def fade(x, a=0.003, r=0.03):
    n = len(x); t = np.arange(n) / SR
    return x * np.minimum(1, t / max(a, 1e-4)) * np.clip((n / SR - t) / r, 0, 1)


def sweep(f0, f1, d, shape=1.0):
    t = t_axis(d); k = (t / d) ** shape
    f = f0 + (f1 - f0) * k
    return np.sin(2 * np.pi * np.cumsum(f) / SR)


def mono_rev(x, wet=0.2, sec=0.8, damp=5):
    st = np.stack([x, x], axis=1)
    out = reverb(st, wet, sec, damp)
    return out.mean(axis=1)


def S(name, x, wet=0.12, sec=0.7):
    x = mono_rev(x, wet, sec) if wet > 0 else x
    x = normalize(x, 0.9)
    save(x, 'sfx', name, quality=4)


def build_sfx():
    # walka
    x = lowpass(noise(0.18), 900) * env_exp(int(0.18 * SR), 28) + 0.6 * sweep(160, 60, 0.18, 0.5) * env_exp(int(0.18 * SR), 22)
    S('hit', fade(x))
    x = lowpass(noise(0.3), 700) * env_exp(int(0.3 * SR), 16) + 0.9 * sweep(120, 45, 0.3, 0.4) * env_exp(int(0.3 * SR), 12)
    S('hit_heavy', fade(x))
    t = t_axis(0.35)
    x = sum(a * np.sin(2 * np.pi * f * t) * np.exp(-t * d) for f, a, d in [(1250, 0.6, 14), (2310, 0.4, 18), (3740, 0.3, 24), (5200, 0.2, 30)]) + bandpass(noise(0.35), 2000, 8000) * np.exp(-t * 60) * 0.5
    S('hit_armor', fade(x))
    x = bandpass(noise(0.28), 500, 3500) * np.sin(np.pi * np.linspace(0, 1, int(0.28 * SR))) ** 2
    S('miss', fade(x * 0.7), wet=0.05)
    t = t_axis(0.3)
    x = sum(a * np.sin(2 * np.pi * f * t) * np.exp(-t * d) for f, a, d in [(620, 0.6, 18), (1480, 0.4, 22), (2650, 0.25, 30)]) + lowpass(noise(0.3), 1500) * np.exp(-t * 40) * 0.6
    S('block', fade(x))
    # łuk: brzęk cięciwy + świst
    t = t_axis(0.45)
    tw = np.sin(2 * np.pi * 180 * t) * np.exp(-t * 18) * 0.6 + np.sin(2 * np.pi * 360 * t) * np.exp(-t * 25) * 0.3
    wh = bandpass(noise(0.45), 1200, 5000) * np.exp(-((t - 0.18) / 0.08) ** 2) * 0.5
    S('arrow', fade(tw + wh))
    x = lowpass(noise(0.12), 2000) * env_exp(int(0.12 * SR), 40) + 0.5 * sweep(300, 120, 0.12) * env_exp(int(0.12 * SR), 30)
    S('arrow_hit', fade(x))
    # zaklęcia
    d = 0.9; t = t_axis(d)
    x = lowpass(noise(d), 2500) * np.sin(np.pi * t / d) ** 0.6 * (0.6 + 0.4 * np.sin(2 * np.pi * 13 * t))
    x += (R.random(len(t)) < 0.004) * R.standard_normal(len(t)) * 3 * np.exp(-t * 2)
    S('spell_fire', fade(x), wet=0.2)
    d = 1.0; t = t_axis(d)
    x = sum(np.sin(2 * np.pi * f * t) * np.exp(-t * (3 + i)) * (0.5 / (i + 1)) for i, f in enumerate([1800, 2400, 3150, 4200, 5100]))
    x += highpass(noise(d), 4000) * np.exp(-t * 8) * 0.3
    S('spell_ice', fade(x), wet=0.3, sec=1.2)
    d = 0.6; t = t_axis(d)
    x = np.sign(np.sin(2 * np.pi * (90 + 400 * R.random(len(t))) * t)) * (R.random(len(t)) < 0.35) * np.exp(-t * 6)
    x = bandpass(x, 400, 7000) + 0.3 * sweep(2200, 300, d) * np.exp(-t * 5)
    S('spell_air', fade(x), wet=0.2)
    d = 0.9; t = t_axis(d)
    x = lowpass(noise(d), 1200) * np.exp(-t * 4) * 0.8
    for k in range(12):
        at = R.uniform(0.05, 0.6); f = R.uniform(600, 1600)
        i = int(at * SR); n = int(0.05 * SR)
        x[i:i + n] += np.sin(2 * np.pi * np.linspace(f, f * 1.6, n) * np.arange(n) / SR) * np.exp(-np.arange(n) / SR * 60) * 0.5
    S('spell_water', fade(x), wet=0.25)
    d = 1.2; t = t_axis(d)
    x = lowpass(noise(d), 250) * np.exp(-t * 2.5) * 2 + sweep(70, 35, d) * np.exp(-t * 2) * 0.8
    S('spell_earth', fade(x), wet=0.2)
    d = 1.2; t = t_axis(d)
    x = sweep(400, 90, d, 0.6) * np.exp(-t * 2) * 0.6 + lowpass(noise(d), 600) * np.exp(-t * 2.5) * 0.5
    x *= 1 + 0.5 * np.sin(2 * np.pi * 7 * t)
    S('spell_death', fade(x), wet=0.35, sec=1.5)
    d = 1.4; t = t_axis(d)
    x = np.zeros_like(t)
    for i, n in enumerate([72, 76, 79, 84]):
        i0 = int(i * 0.09 * SR)
        y = bell(midi(n), d - i * 0.09)
        x[i0:i0 + len(y)] += y
    S('heal', fade(x), wet=0.35, sec=1.5)
    # świat
    d = 0.7; t = t_axis(d)
    f = 280 + 120 * np.sin(2 * np.pi * 2.3 * t) + 60 * R.standard_normal(len(t)).cumsum() / SR * 30
    x = np.sin(2 * np.pi * np.cumsum(np.clip(f, 120, 600)) / SR) * (0.4 + 0.6 * (R.random(len(t)) < 0.6)) * np.sin(np.pi * t / d) * 0.5
    x = bandpass(x, 200, 3000) + lowpass(noise(d), 400) * np.exp(-((t - 0.62) / 0.03) ** 2) * 0.6
    S('door_open', fade(x), wet=0.15)
    d = 0.35; t = t_axis(d)
    x = lowpass(noise(d), 500) * np.exp(-t * 20) + sweep(110, 60, d) * np.exp(-t * 18) * 0.8
    S('door_close', fade(x), wet=0.15)
    d = 0.6; t = t_axis(d)
    x = bandpass(noise(d), 300, 2500) * (0.3 + 0.7 * np.abs(np.sin(2 * np.pi * 9 * t))) * np.exp(-t * 4) * 0.5
    x += lowpass(noise(d), 600) * np.exp(-((t - 0.5) / 0.02) ** 2) * 0.8
    S('chest', fade(x), wet=0.12)
    d = 0.7; t = t_axis(d); x = np.zeros_like(t)
    for k in range(6):
        i = int(R.uniform(0, 0.4) * SR); n = int(0.25 * SR)
        f = R.uniform(3000, 5200)
        x[i:i + n] += sum(np.sin(2 * np.pi * f * r * np.arange(n) / SR) * a for r, a in [(1, 0.6), (1.48, 0.3), (2.3, 0.15)]) * np.exp(-np.arange(n) / SR * 18)
    S('coins', fade(x), wet=0.1)
    d = 0.18; t = t_axis(d)
    x = bandpass(noise(d), 800, 4000) * np.exp(-t * 25) * 0.6 + np.sin(2 * np.pi * 900 * t) * np.exp(-t * 30) * 0.3
    S('pickup', fade(x), wet=0.05)
    d = 2.0; t = t_axis(d); x = np.zeros_like(t)
    for i, n in enumerate([60, 64, 67, 72, 76, 79, 84]):
        i0 = int(i * 0.1 * SR)
        y = pluck(midi(n), d - i * 0.1, bright=1.0, decay=0.8)
        x[i0:i0 + len(y)] += y
    x += pad([midi(60), midi(64), midi(67)], d, bright=0.4, att=0.3, rel=0.8)
    S('levelup', fade(x), wet=0.3, sec=1.6)
    d = 1.6; t = t_axis(d); x = np.zeros_like(t)
    for i, n in enumerate([67, 72, 76]):
        i0 = int(i * 0.14 * SR); y = bell(midi(n), d - i * 0.14); x[i0:i0 + len(y)] += y
    S('quest', fade(x), wet=0.3, sec=1.4)
    d = 0.6; t = t_axis(d)
    x = sweep(220, 80, d, 0.5) * np.exp(-t * 5) * 0.6 + lowpass(noise(d), 900) * np.exp(-t * 7) * 0.5
    S('death', fade(x), wet=0.2)
    d = 0.3; t = t_axis(d)
    x = sweep(180, 90, d) * np.exp(-t * 12) + lowpass(noise(d), 1200) * np.exp(-t * 25) * 0.6
    S('hurt', fade(x), wet=0.08)
    d = 0.45; t = t_axis(d); x = np.zeros_like(t)
    for k in range(3):
        i = int((0.04 + k * 0.13) * SR); n = int(0.08 * SR)
        x[i:i + n] += bandpass(R.standard_normal(n), 300, 1800) * np.exp(-np.arange(n) / SR * 40)
    S('eat', fade(x), wet=0.05)
    d = 0.5; t = t_axis(d); x = np.zeros_like(t)
    for k in range(3):
        i = int((0.02 + k * 0.14) * SR); n = int(0.1 * SR)
        f = 300 + k * 40
        x[i:i + n] += np.sin(2 * np.pi * np.linspace(f, f * 2.2, n) * np.arange(n) / SR) * np.exp(-np.arange(n) / SR * 30)
    S('drink', fade(x), wet=0.08)
    d = 0.8; t = t_axis(d)
    x = sum(a * np.sin(2 * np.pi * f * t) * np.exp(-t * dd) for f, a, dd in [(880, 0.6, 5), (1630, 0.4, 7), (2410, 0.3, 9), (3720, 0.2, 12)]) + lowpass(noise(d), 3000) * np.exp(-t * 80) * 0.7
    S('craft', fade(x), wet=0.2)
    d = 1.0; t = t_axis(d); x = np.zeros_like(t)
    for k in range(10):
        i = int(R.uniform(0, 0.8) * SR); n = int(0.06 * SR); f = R.uniform(300, 700)
        x[i:i + n] += np.sin(2 * np.pi * np.linspace(f, f * 1.8, n) * np.arange(n) / SR) * np.exp(-np.arange(n) / SR * 50) * 0.5
    x += lowpass(noise(d), 500) * 0.2 * np.sin(np.pi * t / d)
    S('brew', fade(x), wet=0.15)
    d = 2.2
    x = pad([midi(57), midi(64), midi(69), midi(73)], d, bright=0.25, att=0.6, rel=1.0) * 3 + bell(midi(81), d) * 0.4
    S('pray', fade(x), wet=0.4, sec=2.0)
    d = 0.3; t = t_axis(d)
    x = highpass(noise(d), 2000) * np.exp(-t * 30) * 0.5 + sweep(900, 300, d) * np.exp(-t * 20) * 0.5
    S('trap', fade(x), wet=0.1)
    d = 0.06; t = t_axis(d)
    x = np.sin(2 * np.pi * 1300 * t) * np.exp(-t * 90) * 0.6 + bandpass(noise(d), 2000, 6000) * np.exp(-t * 150) * 0.3
    S('ui_click', fade(x, r=0.01), wet=0)
    d = 0.25; t = t_axis(d)
    x = bandpass(noise(d), 600, 4000) * np.sin(np.pi * t / d) ** 2 * 0.5
    S('ui_open', fade(x), wet=0.05)
    d = 0.4; t = t_axis(d)
    x = bandpass(noise(d), 1500, 7000) * (0.4 + 0.6 * np.abs(np.sin(2 * np.pi * 14 * t))) * np.sin(np.pi * t / d) * 0.5
    S('page', fade(x), wet=0.05)
    d = 0.12; t = t_axis(d)
    x = np.sin(2 * np.pi * 2400 * t) * np.exp(-t * 60) * 0.5 + bandpass(noise(d), 3000, 9000) * np.exp(-t * 120) * 0.4
    S('unlock', fade(x), wet=0.05)
    print('sfx gotowe')


def chirp_bird(d, f0, f1):
    n = int(d * SR); t = np.arange(n) / SR
    f = f0 + (f1 - f0) * (t / d) + 300 * np.sin(2 * np.pi * 40 * t)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.pi * t / d) ** 2


def wind(d, lo=200, hi=900, depth=0.6, rate=0.08):
    t = t_axis(d)
    x = bandpass(noise(d), lo, hi)
    mod = 0.5 + depth * 0.5 * np.sin(2 * np.pi * rate * t) + 0.2 * np.sin(2 * np.pi * rate * 2.7 * t + 1)
    return x * np.clip(mod, 0.05, 1.5)


def amb_loop(x, name, wet=0.2):
    L = len(x)
    st = np.stack([x, np.roll(x, int(0.013 * SR))], axis=1)
    st = reverb(st, wet, 1.8, 3)
    st = loopify(st, L)
    st = normalize(st, 0.7)
    save(st, 'ambient', name, quality=2)


def build_amb():
    d = 24.0; n = int(d * SR)
    x = wind(d, 150, 700, 0.5, 0.05) * 0.25
    for k in range(38):
        at = R.uniform(0, d - 1.2)
        f0 = R.uniform(2500, 4500); cnt = R.integers(1, 5)
        for j in range(cnt):
            dd = R.uniform(0.05, 0.14)
            y = chirp_bird(dd, f0 * R.uniform(0.9, 1.1), f0 * R.uniform(0.8, 1.4)) * R.uniform(0.2, 0.5)
            i = int((at + j * R.uniform(0.08, 0.16)) * SR)
            x[i:i + len(y)] += y
    amb_loop(x, 'amb_day', 0.25)
    x = wind(d, 120, 500, 0.4, 0.04) * 0.2
    t = np.arange(n) / SR
    for c in range(3):
        f = R.uniform(4200, 5200); rate = R.uniform(2.5, 4.0); ph = R.random()
        gate = (np.sin(2 * np.pi * rate * t + ph * 6) > 0.3) * (np.sin(2 * np.pi * 45 * t) > 0)
        x += np.sin(2 * np.pi * f * t) * gate * 0.08 * (0.6 + 0.4 * np.sin(2 * np.pi * 0.07 * t + c))
    amb_loop(x, 'amb_night', 0.2)
    x = lowpass(noise(d), 120) * 0.35
    for k in range(26):
        at = R.uniform(0, d - 0.5); f = R.uniform(900, 2200); nn = int(0.12 * SR)
        y = np.sin(2 * np.pi * np.linspace(f, f * 1.5, nn) * np.arange(nn) / SR) * np.exp(-np.arange(nn) / SR * 35) * R.uniform(0.2, 0.5)
        i = int(at * SR); x[i:i + nn] += y
    amb_loop(x, 'amb_dungeon', 0.45)
    x = wind(d, 250, 1400, 0.9, 0.06) * 0.6 + wind(d, 600, 2400, 0.8, 0.11) * 0.3
    amb_loop(x, 'amb_wind', 0.2)
    x = np.zeros(n)
    for k in range(int(d / 3.2) + 1):
        at = k * 3.2 + R.uniform(-0.3, 0.3); nn = int(3.0 * SR); tt = np.arange(nn) / SR
        y = lowpass(R.standard_normal(nn), 900) * np.sin(np.pi * np.clip(tt / 3.0, 0, 1)) ** 1.5 * 0.6
        i = int(max(0, at) * SR); m = min(nn, n - i)
        if m > 0: x[i:i + m] += y[:m]
    x += wind(d, 150, 600, 0.3, 0.05) * 0.15
    amb_loop(x, 'amb_sea', 0.2)
    # osada: ptaki, daleki młot kowala, szum
    x = wind(d, 150, 600, 0.3, 0.05) * 0.18
    for k in range(18):
        at = R.uniform(0, d - 1); f0 = R.uniform(2800, 4200)
        y = chirp_bird(R.uniform(0.06, 0.12), f0, f0 * 1.2) * 0.25
        i = int(at * SR); x[i:i + len(y)] += y
    for k in range(int(d / 2.4)):
        at = 1.0 + k * 2.4
        if R.random() < 0.35: continue
        for j in range(3):
            nn = int(0.25 * SR); tt = np.arange(nn) / SR
            y = sum(a * np.sin(2 * np.pi * f * tt) * np.exp(-tt * dd) for f, a, dd in [(900, 0.5, 14), (1700, 0.3, 18), (2600, 0.2, 24)]) * 0.12
            i = int((at + j * 0.45) * SR)
            if i + nn < n: x[i:i + nn] += y
    amb_loop(x, 'amb_town', 0.3)
    print('tła gotowe')


if __name__ == '__main__':
    build_sfx(); build_amb()
