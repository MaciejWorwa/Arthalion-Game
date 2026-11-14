# Arthalion – muzyka generowana proceduralnie: motywy, akordy, arpeggia, perkusja; pętle bez przeskoku.
import numpy as np
from synth import *

MODES = {
    'ionian': [0, 2, 4, 5, 7, 9, 11], 'dorian': [0, 2, 3, 5, 7, 9, 10], 'phrygian': [0, 1, 3, 5, 7, 8, 10],
    'lydian': [0, 2, 4, 6, 7, 9, 11], 'mixolydian': [0, 2, 4, 5, 7, 9, 10], 'aeolian': [0, 2, 3, 5, 7, 8, 10],
    'harmonic': [0, 2, 3, 5, 7, 8, 11],
}


def deg_to_midi(root, mode, deg, octave=0):
    sc = MODES[mode]
    o, d = divmod(deg, 7)
    return root + 12 * (o + octave) + sc[d]


def chord(root, mode, deg, octave=0):
    return [deg_to_midi(root, mode, deg + k, octave) for k in (0, 2, 4)]


RHYTHMS = [
    [1, 1, 1, 1], [1.5, 0.5, 1, 1], [2, 1, 1], [1, 0.5, 0.5, 2], [0.5, 0.5, 1, 2], [3, 1], [1, 1, 2], [2, 2], [1.5, 0.5, 2], [0.5, 0.5, 0.5, 0.5, 2],
]


def make_motif(rng, bars, bpb, chord_degs, lo, hi, start_deg, density):
    """Motyw melodii: rytm z puli, wysokości – krok po skali, mocne miary na składnikach akordu."""
    notes = []   # (beat_offset, dur_beats, scale_degree) ; degree None = pauza
    cur = start_deg
    for b in range(bars):
        rh = list(RHYTHMS[rng.integers(len(RHYTHMS))])
        if density < 0.5 and rng.random() < 0.5: rh = [2, 2] if bpb == 4 else [bpb]
        tot = sum(rh)
        rh = [x * bpb / tot for x in rh]
        pos = 0.0
        cd = chord_degs[b % len(chord_degs)]
        tones = [cd, cd + 2, cd + 4, cd + 7, cd - 3]
        for i, d in enumerate(rh):
            strong = pos == 0 or (bpb == 4 and abs(pos - 2) < 1e-6)
            if strong:
                cand = [t for t in tones if lo <= t <= hi]
                cur = min(cand, key=lambda t: abs(t - cur) + rng.random() * 1.5) if cand else cur
            else:
                step = int(rng.choice([-2, -1, -1, 1, 1, 2, 0]))
                cur = int(np.clip(cur + step, lo, hi))
            rest = (not strong) and rng.random() < 0.12 * (1.2 - density)
            notes.append((b * bpb + pos, d, None if rest else cur))
            pos += d
    return notes


def vary(rng, motif, shift=0, end_deg=None):
    out = []
    for i, (p, d, g) in enumerate(motif):
        g2 = None if g is None else g + shift
        if g2 is not None and rng.random() < 0.15: g2 += rng.choice([-1, 1])
        out.append((p, d, g2))
    if end_deg is not None:
        p, d, g = out[-1]
        out[-1] = (p, d, end_deg)
    return out


def compose(spec):
    """Utwór z warstw. arrange=[(takty, {'drums','melody',...} wyciszone), …] – sekcje ze zmienną obsadą
    (wstęp bez perkusji, środek bez melodii itd.), żeby dłuższy utwór się rozwijał, a nie stał w miejscu."""
    rng = np.random.default_rng(spec.get('seed', 1))
    bpm = spec['bpm']; bpb = spec.get('bpb', 4); bars = spec['bars']
    root = spec['root']; mode = spec['mode']
    beat = 60.0 / bpm
    total = bars * bpb * beat
    L = int(total * SR)
    buf = np.zeros((L + int(6 * SR), 2))
    prog = spec['prog']
    chords = [prog[b % len(prog)] for b in range(bars)]
    swing = spec.get('swing', 0.0)
    sections = []
    for nb, offs in spec.get('arrange', []):
        sections += [set(offs)] * nb

    def on(layer, bar):
        return not sections or not (layer in sections[min(bar, len(sections) - 1)])

    def T(beats):
        # rozkołysanie ósemek
        bfrac = beats % 1.0
        if swing and abs(bfrac - 0.5) < 1e-6: beats += swing * 0.5
        return int(beats * beat * SR)

    # ---- plama / smyczki
    if spec.get('pad'):
        for b, cd in enumerate(chords):
            if not on('pad', b): continue
            fr = [midi(n) for n in chord(root, mode, cd, spec.get('pad_oct', 0))]
            x = pad(fr, bpb * beat + 1.2, bright=spec.get('pad_bright', 0.4), att=spec.get('pad_att', 0.6), rel=1.0, rng=rng)
            place(buf, x, T(b * bpb), spec.get('pad_gain', 1.0), pan=0)
    # ---- burdon
    if spec.get('drone'):
        x = drone(midi(root - 24), total + 2)
        place(buf, x, 0, spec.get('drone_gain', 1.0), 0)
    # ---- bas
    if spec.get('bass'):
        for b, cd in enumerate(chords):
            if not on('bass', b): continue
            n = deg_to_midi(root, mode, cd, -2)
            pat = spec.get('bass_pat', [0])
            for p in pat:
                place(buf, bass_pluck(midi(n), beat * 1.6), T(b * bpb + p), spec.get('bass_gain', 0.8), -0.1)
    # ---- arpeggio / akompaniament
    arp = spec.get('arp')
    if arp:
        inst = spec.get('arp_inst', 'pluck')
        for b, cd in enumerate(chords):
            if not on('arp', b): continue
            ch = chord(root, mode, cd, spec.get('arp_oct', 0))
            seq = [ch[0], ch[1], ch[2], ch[0] + 12, ch[2], ch[1]] if bpb * 2 >= 6 else ch
            step = spec.get('arp_step', 0.5)
            k = 0
            p = 0.0
            while p < bpb - 1e-6:
                n = seq[k % len(seq)]
                if inst == 'pluck': x = pluck(midi(n), beat * 2.2, bright=spec.get('arp_bright', 0.7), decay=1.1, rng=rng)
                elif inst == 'bell': x = bell(midi(n), beat * 3)
                else: x = staccato_str(midi(n), beat * step * 0.9)
                g = spec.get('arp_gain', 0.6) * (1.0 if k % 4 == 0 else 0.75)
                place(buf, x, T(b * bpb + p), g, pan=0.25 * np.sin(k))
                k += 1; p += step
    # ---- melodia
    mel = spec.get('melody')
    if mel:
        lo, hi = spec.get('mel_range', (7, 16))
        dens = spec.get('mel_density', 0.7)
        phrase = spec.get('phrase', 2)
        a = make_motif(rng, phrase, bpb, chords[0:phrase], lo, hi, lo + 4, dens)
        bm = make_motif(rng, phrase, bpb, chords[phrase * 2:phrase * 3] or chords[0:phrase], lo, hi, lo + 6, dens)
        cm = make_motif(rng, phrase, bpb, chords[phrase * 4:phrase * 5] or chords[phrase:phrase * 2] or chords[0:phrase], lo, hi, lo + 2, dens)
        plan = spec.get('form', 'AABA')
        allnotes = []
        nphr = bars // phrase
        for i in range(nphr):
            letter = plan[i % len(plan)]
            base = a if letter == 'A' else cm if letter == 'C' else bm
            last = i == nphr - 1
            v = vary(rng, base, 0, (7 if last else None))
            if spec.get('mel_sparse_half') and i >= nphr // 2 and i % 2 == 1:
                v = [(p, d, g if rng.random() < 0.5 else None) for p, d, g in v]
            for p, d, g in v: allnotes.append((p + i * phrase * bpb, d, g))
        for p, d, g in allnotes:
            if g is None or not on('melody', int(p // bpb)): continue
            n = deg_to_midi(root, mode, g, spec.get('mel_oct', 0))
            dur = d * beat
            if mel == 'flute': x = flute(midi(n), dur * 1.05 + 0.15, rng=rng)
            elif mel == 'pluck': x = pluck(midi(n), dur + 1.0, bright=0.9, decay=1.2, rng=rng)
            elif mel == 'bell': x = bell(midi(n), dur + 2.0)
            elif mel == 'brass': x = brass(midi(n), dur * 0.95 + 0.1)
            elif mel == 'viol': x = viol(midi(n), dur * 1.02 + 0.12, rng=rng)
            else: x = flute(midi(n), dur + 0.1, rng=rng)
            place(buf, x, T(p), spec.get('mel_gain', 0.8), pan=0.1)
    # ---- perkusja
    dr = spec.get('drums')
    if dr:
        for b in range(bars):
            if not on('drums', b): continue
            if dr == 'frame':
                for p, g in [(0, 1.0), (1.5, 0.5), (2, 0.8), (3, 0.5), (3.5, 0.4)]:
                    if p < bpb: place(buf, frame_drum(rng=rng), T(b * bpb + p), spec.get('drum_gain', 0.6) * g, -0.15)
                for k in range(bpb * 2): place(buf, shaker(rng=rng), T(b * bpb + k * 0.5), 0.28 if k % 2 else 0.16, 0.3)
            elif dr == 'battle':
                for p, g, f in [(0, 1.0, 'big'), (0.75, 0.5, 't1'), (1, 0.7, 't2'), (1.5, 0.5, 't1'), (2, 0.9, 'big'), (2.5, 0.6, 't2'), (3, 0.8, 't1'), (3.5, 0.7, 't2'), (3.75, 0.5, 't2')]:
                    x = big_drum(rng=rng) if f == 'big' else tom(130 if f == 't1' else 95, rng=rng)
                    place(buf, x, T(b * bpb + p), spec.get('drum_gain', 0.7) * g, -0.2 if f == 't1' else 0.2)
            elif dr == 'pulse':
                place(buf, big_drum(1.4, rng=rng), T(b * bpb), spec.get('drum_gain', 0.5), 0)
                if b % 2 == 1: place(buf, tom(70, 0.8, rng=rng), T(b * bpb + 2.5), spec.get('drum_gain', 0.5) * 0.6, 0.2)
    # ---- dzwonki / akcenty
    if spec.get('bells'):
        for b in range(0, bars, spec.get('bells_every', 4)):
            if not on('bells', b): continue
            n = deg_to_midi(root, mode, chords[b] + rng.choice([7, 9, 11]), 1)
            place(buf, bell(midi(n), 4.0), T(b * bpb + rng.choice([0, 1, 2])), spec.get('bells_gain', 0.5), pan=rng.uniform(-0.6, 0.6))
    wet = spec.get('reverb', 0.3)
    out = reverb(buf, wet, spec.get('rev_len', 2.6), spec.get('rev_damp', 2.6))
    out = loopify(out, L)
    out = soft_clip(normalize(out, 0.9)) * 0.92
    return out


TRACKS = {
    'menu': dict(seed=11, bpm=70, bars=16, root=50, mode='dorian', prog=[0, 6, 3, 4, 0, 5, 3, 4], pad=True, pad_att=1.2, arp=True, arp_step=0.5, arp_gain=0.45, arp_oct=0,
                 melody='flute', mel_range=(7, 14), mel_density=0.5, phrase=2, form='AABA', bells=True, bells_every=4, reverb=0.42, rev_len=3.4, bass=True, bass_pat=[0], bass_gain=0.6),
    'village': dict(seed=23, bpm=100, bars=16, root=55, mode='mixolydian', prog=[0, 3, 6, 0, 0, 3, 4, 0], arp=True, arp_inst='pluck', arp_step=0.5, arp_gain=0.5, arp_bright=0.9,
                    melody='flute', mel_range=(7, 15), mel_density=0.85, phrase=2, form='AABA', drums='frame', drum_gain=0.45, bass=True, bass_pat=[0, 2], reverb=0.2, swing=0.12),
    'city': dict(seed=31, bpm=104, bars=16, root=48, mode='ionian', prog=[0, 4, 5, 3, 0, 3, 4, 0], arp=True, arp_step=0.5, arp_gain=0.5, pad=True, pad_gain=0.6, pad_bright=0.5,
                 melody='pluck', mel_range=(7, 16), mel_density=0.85, phrase=2, form='ABAB', drums='frame', drum_gain=0.4, bass=True, bass_pat=[0, 2], bells=True, bells_every=8, bells_gain=0.35, reverb=0.24),
    'wild': dict(seed=41, bpm=66, bars=16, root=57, mode='aeolian', prog=[0, 5, 2, 6, 0, 3, 5, 4], pad=True, pad_att=1.5, pad_gain=0.9, arp=True, arp_step=1.0, arp_gain=0.4,
                 melody='flute', mel_range=(7, 13), mel_density=0.35, mel_sparse_half=True, phrase=2, form='ABAC', reverb=0.4, rev_len=3.6),
    'travel': dict(seed=53, bpm=84, bars=16, root=53, mode='lydian', prog=[0, 1, 0, 4, 5, 1, 3, 4], pad=True, pad_gain=0.7, arp=True, arp_step=0.5, arp_gain=0.5,
                   melody='flute', mel_range=(7, 15), mel_density=0.7, phrase=2, form='AABA', bass=True, bass_pat=[0], drums='frame', drum_gain=0.25, reverb=0.3),
    'dungeon': dict(seed=67, bpm=58, bars=12, root=50, mode='phrygian', prog=[0, 1, 0, 6, 0, 1, 5, 4], drone=True, drone_gain=1.0, pad=True, pad_gain=0.55, pad_bright=0.2, pad_oct=-1, pad_att=2.0,
                    bells=True, bells_every=2, bells_gain=0.35, drums='pulse', drum_gain=0.4, melody='bell', mel_range=(7, 12), mel_density=0.2, mel_sparse_half=True, reverb=0.5, rev_len=4.0, rev_damp=1.8),
    'combat': dict(seed=79, bpm=132, bars=16, root=52, mode='harmonic', prog=[0, 0, 5, 4, 0, 0, 3, 4], arp=True, arp_inst='str', arp_step=0.25, arp_gain=0.55, arp_oct=-1,
                   drums='battle', drum_gain=0.75, melody='brass', mel_range=(7, 14), mel_density=0.75, phrase=2, form='AABA', bass=True, bass_pat=[0, 1.5, 2, 3], bass_gain=0.7, reverb=0.18),
    'death': dict(seed=89, bpm=48, bars=8, root=47, mode='phrygian', prog=[0, 1, 6, 0], pad=True, pad_att=2.5, pad_gain=1.0, pad_bright=0.3, drone=True, bells=True, bells_every=1, bells_gain=0.4,
                  melody='bell', mel_range=(7, 14), mel_density=0.25, reverb=0.6, rev_len=5.0, rev_damp=1.4),
}

# Kolejne utwory w każdej grupie (gra zmienia je przy zmianie miejsca i co kilka minut, z przerwami ciszy).
# Dłuższe (32 takty, frazy 4-taktowe, forma z trzema motywami) i z sekcjami o zmiennej obsadzie.
INTRO = [(4, {'drums', 'melody', 'bass'})]
TRACKS.update({
    # osady – ogólne i z charakterem królestwa
    'village_folk': dict(seed=101, bpm=112, bars=32, root=57, mode='dorian', prog=[0, 6, 3, 4, 0, 6, 4, 0], arp=True, arp_inst='pluck', arp_step=0.5, arp_gain=0.45, arp_bright=0.8,
                         melody='viol', mel_range=(7, 15), mel_density=0.85, phrase=4, form='AABACABA', drums='frame', drum_gain=0.5, bass=True, bass_pat=[0, 2], swing=0.15, reverb=0.2,
                         arrange=INTRO + [(12, set()), (4, {'melody'}), (12, set())]),
    'village_calm': dict(seed=113, bpm=76, bars=32, root=53, mode='ionian', prog=[0, 3, 4, 0, 5, 3, 1, 4], pad=True, pad_gain=0.6, pad_att=1.0, arp=True, arp_inst='pluck', arp_step=1.0, arp_gain=0.5,
                         melody='flute', mel_range=(7, 14), mel_density=0.55, phrase=4, form='ABAC', bass=True, bass_pat=[0], bass_gain=0.5, bells=True, bells_every=8, bells_gain=0.3, reverb=0.32,
                         arrange=[(4, {'melody'}), (24, set()), (4, {'bass'})]),
    'village_dwarf': dict(seed=127, bpm=92, bars=32, root=45, mode='dorian', prog=[0, 3, 0, 4, 0, 5, 3, 4], drone=True, drone_gain=0.7, arp=True, arp_inst='str', arp_step=0.5, arp_gain=0.4, arp_oct=0,
                          melody='brass', mel_range=(7, 13), mel_density=0.7, phrase=4, form='AABA', drums='pulse', drum_gain=0.55, bass=True, bass_pat=[0, 2], bass_gain=0.75, reverb=0.3, rev_len=3.2,
                          arrange=INTRO + [(14, set()), (2, {'melody', 'arp'}), (12, set())]),
    'village_desert': dict(seed=131, bpm=104, bars=32, root=50, mode='harmonic', prog=[0, 1, 0, 6, 0, 1, 5, 4], drone=True, drone_gain=0.6, arp=True, arp_inst='pluck', arp_step=0.5, arp_gain=0.5, arp_bright=0.5,
                           melody='pluck', mel_range=(7, 14), mel_density=0.8, phrase=4, form='AABACABA', drums='frame', drum_gain=0.55, reverb=0.25, swing=0.08,
                           arrange=INTRO + [(12, set()), (4, {'arp'}), (12, set())]),
    'village_elf': dict(seed=139, bpm=72, bars=32, root=52, mode='lydian', prog=[0, 1, 4, 0, 5, 1, 3, 4], pad=True, pad_gain=0.75, pad_att=1.4, pad_bright=0.55, arp=True, arp_inst='bell', arp_step=1.0, arp_gain=0.35,
                        melody='flute', mel_range=(8, 16), mel_density=0.5, phrase=4, form='ABAC', bells=True, bells_every=4, bells_gain=0.35, reverb=0.45, rev_len=3.8,
                        arrange=[(4, {'melody'}), (12, set()), (4, {'arp'}), (12, set())]),
    'city_court': dict(seed=149, bpm=88, bars=32, root=50, mode='ionian', prog=[0, 3, 4, 0, 5, 1, 4, 0], pad=True, pad_gain=0.6, arp=True, arp_inst='str', arp_step=0.5, arp_gain=0.35,
                       melody='brass', mel_range=(7, 14), mel_density=0.65, phrase=4, form='AABA', drums='pulse', drum_gain=0.35, bass=True, bass_pat=[0, 2], bells=True, bells_every=8, bells_gain=0.3, reverb=0.3,
                       arrange=INTRO + [(28, set())]),
    'city_market': dict(seed=157, bpm=118, bars=32, root=55, mode='mixolydian', prog=[0, 6, 0, 4, 0, 3, 6, 4], arp=True, arp_inst='pluck', arp_step=0.5, arp_gain=0.5, arp_bright=0.9,
                        melody='viol', mel_range=(7, 15), mel_density=0.9, phrase=4, form='ABACABAB', drums='frame', drum_gain=0.5, bass=True, bass_pat=[0, 1, 2, 3], bass_gain=0.6, swing=0.18, reverb=0.18,
                        arrange=[(2, {'melody'}), (14, set()), (4, {'melody', 'drums'}), (12, set())]),
    # dzicz według krainy
    'wild_meadow': dict(seed=163, bpm=80, bars=32, root=55, mode='mixolydian', prog=[0, 3, 0, 6, 0, 3, 4, 4], pad=True, pad_gain=0.6, pad_att=1.3, arp=True, arp_inst='pluck', arp_step=1.0, arp_gain=0.4,
                        melody='flute', mel_range=(7, 14), mel_density=0.45, mel_sparse_half=True, phrase=4, form='ABAC', reverb=0.38, rev_len=3.4,
                        arrange=[(6, {'melody'}), (20, set()), (6, {'arp'})]),
    'wild_cold': dict(seed=171, bpm=60, bars=24, root=50, mode='aeolian', prog=[0, 5, 6, 0, 3, 5, 4, 4], pad=True, pad_gain=0.9, pad_att=2.0, pad_bright=0.3, drone=True, drone_gain=0.5,
                      melody='bell', mel_range=(7, 13), mel_density=0.3, mel_sparse_half=True, phrase=4, form='ABAC', bells=True, bells_every=4, bells_gain=0.3, reverb=0.55, rev_len=4.5, rev_damp=1.8,
                      arrange=[(4, {'melody'}), (20, set())]),
    'wild_desert': dict(seed=179, bpm=70, bars=24, root=52, mode='phrygian', prog=[0, 1, 0, 6, 0, 1, 2, 1], drone=True, drone_gain=0.8, arp=True, arp_inst='pluck', arp_step=1.0, arp_gain=0.4, arp_bright=0.4,
                        melody='flute', mel_range=(7, 13), mel_density=0.4, mel_sparse_half=True, phrase=4, form='ABAC', drums='pulse', drum_gain=0.3, reverb=0.42, rev_len=4.0,
                        arrange=[(4, {'melody', 'drums'}), (16, set()), (4, {'drums'})]),
    'wild_dark': dict(seed=187, bpm=62, bars=24, root=48, mode='aeolian', prog=[0, 6, 5, 6, 0, 3, 1, 4], pad=True, pad_gain=0.8, pad_att=2.2, pad_bright=0.25, pad_oct=-1, drone=True, drone_gain=0.6,
                      melody='viol', mel_range=(7, 12), mel_density=0.3, mel_sparse_half=True, phrase=4, form='ABAC', bells=True, bells_every=6, bells_gain=0.25, reverb=0.5, rev_len=4.2, rev_damp=2.0,
                      arrange=[(6, {'melody'}), (18, set())]),
    # podróż
    'travel_road': dict(seed=193, bpm=96, bars=32, root=57, mode='dorian', prog=[0, 3, 6, 4, 0, 3, 4, 0], arp=True, arp_inst='pluck', arp_step=0.5, arp_gain=0.45, pad=True, pad_gain=0.5,
                        melody='viol', mel_range=(7, 15), mel_density=0.7, phrase=4, form='AABACABA', drums='frame', drum_gain=0.35, bass=True, bass_pat=[0, 2], reverb=0.28,
                        arrange=INTRO + [(28, set())]),
    'travel_far': dict(seed=199, bpm=74, bars=32, root=50, mode='lydian', prog=[0, 4, 1, 0, 5, 3, 1, 4], pad=True, pad_gain=0.8, pad_att=1.5, arp=True, arp_inst='bell', arp_step=1.0, arp_gain=0.3,
                       melody='flute', mel_range=(7, 15), mel_density=0.55, phrase=4, form='ABAC', bass=True, bass_pat=[0], bass_gain=0.5, reverb=0.42, rev_len=3.8,
                       arrange=[(4, {'melody', 'bass'}), (24, set()), (4, {'melody'})]),
    # podziemia
    'dungeon_deep': dict(seed=211, bpm=54, bars=16, root=45, mode='aeolian', prog=[0, 6, 0, 5, 0, 3, 1, 0], drone=True, drone_gain=1.0, pad=True, pad_gain=0.5, pad_bright=0.15, pad_oct=-1, pad_att=2.5,
                         drums='pulse', drum_gain=0.35, melody='viol', mel_range=(7, 11), mel_density=0.2, mel_sparse_half=True, phrase=4, form='ABAC', reverb=0.55, rev_len=4.5, rev_damp=1.6,
                         arrange=[(4, {'melody', 'drums'}), (12, set())]),
    'dungeon_crypt': dict(seed=223, bpm=50, bars=16, root=47, mode='harmonic', prog=[0, 1, 5, 4, 0, 1, 6, 4], drone=True, drone_gain=0.8, pad=True, pad_gain=0.55, pad_bright=0.2, pad_att=2.0,
                          bells=True, bells_every=2, bells_gain=0.4, melody='bell', mel_range=(7, 13), mel_density=0.25, mel_sparse_half=True, phrase=4, form='ABAC', reverb=0.6, rev_len=5.0, rev_damp=1.5,
                          arrange=[(4, {'melody'}), (12, set())]),
    # walka
    'combat_2': dict(seed=229, bpm=140, bars=16, root=50, mode='phrygian', prog=[0, 1, 0, 6, 0, 1, 5, 4], arp=True, arp_inst='str', arp_step=0.25, arp_gain=0.5, arp_oct=-1,
                     drums='battle', drum_gain=0.7, melody='viol', mel_range=(7, 14), mel_density=0.8, phrase=2, form='AABACABA', bass=True, bass_pat=[0, 0.5, 2, 2.5], bass_gain=0.7, reverb=0.16),
    'combat_3': dict(seed=233, bpm=126, bars=16, root=45, mode='aeolian', prog=[0, 5, 6, 4, 0, 5, 3, 4], arp=True, arp_inst='str', arp_step=0.5, arp_gain=0.5, pad=True, pad_gain=0.4, pad_bright=0.6,
                     drums='battle', drum_gain=0.65, melody='brass', mel_range=(7, 13), mel_density=0.7, phrase=2, form='ABAC', bass=True, bass_pat=[0, 1.5, 2, 3.5], bass_gain=0.7, reverb=0.2),
    'combat_boss': dict(seed=241, bpm=112, bars=16, root=43, mode='harmonic', prog=[0, 0, 1, 0, 5, 4, 1, 4], drone=True, drone_gain=0.8, pad=True, pad_gain=0.6, pad_oct=-1, arp=True, arp_inst='str', arp_step=0.25, arp_gain=0.5, arp_oct=-1,
                        drums='battle', drum_gain=0.8, melody='brass', mel_range=(7, 12), mel_density=0.6, phrase=4, form='AABA', bass=True, bass_pat=[0, 0.75, 2, 2.75], bass_gain=0.8, bells=True, bells_every=4, bells_gain=0.35, reverb=0.3),
})


def build(only=None):
    files = []
    for name, spec in TRACKS.items():
        if only and name not in only: continue
        out = compose(spec)
        files.append(save(out, 'music', name, quality=3))
        print('muzyka', name, '%.1f s' % (len(out) / SR))
    return files


if __name__ == '__main__':
    import sys
    build(sys.argv[1:] or None)   # python music.py village_elf combat_2 – tylko wybrane utwory
