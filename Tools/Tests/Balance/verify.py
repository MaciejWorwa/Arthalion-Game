"""Audit raw trial integrity, replay samples, data coverage and paired contrasts. Python 3.10+."""
import csv
import gzip
import hashlib
import json
import math
import re
from collections import Counter, defaultdict
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
DATA = ROOT / 'Assets/Resources/Arthalion/Data'
CORE = ROOT / 'Assets/Arthalion/Scripts/Core'
OUT = HERE / 'results'


def read(name, folder=OUT):
    with (folder / (name + '.csv')).open(encoding='utf-8-sig', newline='') as f:
        return list(csv.DictReader(f))


def write(name, columns, rows):
    with (OUT / (name + '.csv')).open('w', encoding='utf-8', newline='') as f:
        w = csv.writer(f)
        w.writerow(columns.split())
        w.writerows(rows)


def data(name):
    return json.loads((DATA / (name + '.json')).read_text(encoding='utf-8-sig'))


def group(seq, key):
    groups = defaultdict(list)
    for row in seq:
        groups[row[key]].append(row)
    return groups


def trials(folder):
    with gzip.open(folder / 'trials.csv.gz', 'rt', encoding='utf-8-sig', newline='') as f:
        yield from csv.DictReader(f)


def select(rows, **filters):
    return [r for r in rows if all(r[k] in str(v).split() for k, v in filters.items())]


def total(rows, key):
    return sum(int(r[key]) for r in rows)


def combined():
    builds = read('builds')
    return [{**builds[int(r['build'])], **r} for r in read('cells')]


def check(rows):
    for line in (OUT / 'inputs.sha256').read_text().splitlines():
        digest, rel = line.split('  ')
        assert hashlib.sha256((HERE / rel).read_bytes()).hexdigest().upper() == digest, rel
    smoke = HERE / 'obj/test'
    assert read('builds', smoke) == read('builds')
    sample = iter(trials(smoke))
    raw = iter(trials(OUT))
    outcomes, summary = {}, []
    for i, cell in enumerate(rows):
        assert int(cell['cell']) == i
        n = int(cell['n'])
        results, sums = [], Counter()
        for j in range(n):
            t = next(raw)
            assert int(t['cell']) == i and int(t['rep']) == j
            if j < 2:
                assert next(sample) == t, (i, j, 'mismatch with test')
            results.append(t['result'])
            sums.update({k: float(t[k]) for k in t if k not in ('cell', 'rep', 'result')})
        for key in sums:
            assert math.isclose(sums[key], float(cell[key]), rel_tol=1e-6, abs_tol=.0001), (i, key)
        for tag, name in zip('WLT', ['wins', 'losses', 'timeouts']):
            assert results.count(tag) == int(cell[name])
        assert all(v in 'WLT' for v in results)
        outcomes[i] = bytes(v == 'W' for v in results)
    assert next(raw, None) is None and next(sample, None) is None
    for study, subset in group(rows, 'study').items():
        summary.append([study, len(subset)] + [total(subset, x) for x in 'n wins losses timeouts actions'.split()])
    write('summary', 'study cells n wins losses timeouts actions', summary)
    print('Verified', len(rows), 'cells,', total(rows, 'n'), 'trials,', total(rows, 'actions'), 'decisions')
    return outcomes


def compare(rows, outcomes):
    # Same seeds within each stratum. Variance of the difference of two correlated Bernoulli means.
    contrasts = []

    def pair(name, axis, left, right, **subset):
        choices = group(select(rows, **subset), axis)
        a, b = [sorted(choices[k], key=lambda r: int(r['seed'])) for k in [left, right]]
        assert a and len(a) == len(b)
        variance = 0
        plus = minus = 0
        blocks = {}
        for x, y in zip(a, b):
            assert (x['seed'], x['n'], x['focus']) == (y['seed'], y['n'], y['focus'])
            diff = [j - i for i, j in zip(outcomes[int(x['cell'])], outcomes[int(y['cell'])])]
            plus += diff.count(1)
            minus += diff.count(-1)
            # Several attribute configurations can share the same random stream.
            acc = blocks.setdefault(x['seed'], [0]*len(diff))
            for j, v in enumerate(diff):
                acc[j] += v
        for diff in blocks.values():
            n = len(diff)
            variance += (n * sum(d*d for d in diff) - sum(diff)**2) / (n - 1)
        n = total(a, 'n')
        m = 100 * (plus - minus) / n
        half = 196 * math.sqrt(variance) / n
        contrasts.append([name, left, right, n, plus, minus, *[f'{x:.2f}' for x in
            [100*total(a, 'wins')/n, 100*total(b, 'wins')/n, m, m-half, m+half]]])

    for lv in [1, 3]:
        pair(f'patrol {lv}', 'policy', 'live', 'small', study='patrol', level=lv)
    for lv in [20, 30]:
        for tier in [2, 6, 7, 9, 10]:
            for kit in ['class', 'plus']:
                pair(f'arena {lv}/{tier} {kit}', 'policy', 'live', 'soft', study='tuning', level=lv, kit=kit, foe=tier)
            pair(f'arena {lv}/{tier} gear', 'kit', 'class', 'plus', study='tuning', level=lv, policy='live', foe=tier)
    pair('ranged overall', 'policy', 'live', 'lower', study='ranged')
    pair('ranged biala_pani', 'policy', 'live', 'lower', study='ranged', foe='biala_pani')
    pair('hunter 12', 'kit', 'steppe_bow', 'arquebus', study='weapon', focus='zrecznosc')
    for kit in ['quality', 'upgrade', 'worn', 'broken', 'rune', 'forged']:
        pair('forge 12', 'kit', 'plain', kit, study='forge')
    for job in group(rows, 'job'):
        pair(job, 'kit', 'start', 'class', study='field', level='5 10 15 20 30', job=job, kit='start class')
        pair(job, 'policy', 'active', 'supplies', study='opening', distance=7, job=job)
    write('contrasts', 'test from to pairs gained lost before after delta_pp low95 high95', contrasts)


def register():
    # Keep one searchable row per definition. Exclude long presentation text and color/appearance data.
    skip = set('name desc text wiki title icon sprite color scale skinColors hairColors eyeColors nodes stages resolution resolutionVariants mapPath'.split())
    catalog, mods = [], []
    for file in sorted(DATA.glob('*.json')):
        records = data(file.stem)
        if not isinstance(records, list) or file.stem in ('texts', 'books', 'tiles', 'dialogues'):
            continue
        for x in records:
            key = x.get('id', x.get('a', '') + '-' + x.get('b', ''))
            details = {k: v for k, v in x.items() if k not in skip and k != 'id' and v not in ([], {}, None, '')}
            catalog.append([file.stem, key, x.get('name', ''), x.get('kind', x.get('type', '')),
                            json.dumps(details, ensure_ascii=False, separators=(',', ':'))])
            for section in ['attrs', 'skills', 'mods', 'passive', 'resist', 'rune.mods', 'armor.resist', 'armor.vs']:
                values = x
                for part in section.split('.'):
                    values = values.get(part, {}) if isinstance(values, dict) else {}
                if not isinstance(values, dict):
                    continue
                for stat, change in values.items():
                    mods.append([stat, change, file.stem, key, section])
    write('catalog', 'source id name type definition', catalog)
    write('modifiers', 'key value source id field', sorted(mods, key=lambda x: x[0]))
    # Include UI gating and scripted sources as an index, not as evidence of runtime execution.
    sources = []
    for file in sorted(CORE.parent.rglob('*.cs')):
        for line_num, line in enumerate(file.read_text(encoding='utf-8-sig').splitlines(), 1):
            m = re.match(r'^ {8}(?:(?:public|static|internal|private|override|protected|virtual|sealed|async) )*[\w<>?,.]+ (\w+)\(', line)
            if m:
                sources.append([str(file.relative_to(CORE.parent)).replace('\\', '/'), line_num, m[1]])
    write('methods', 'file line method', sources)


if __name__ == '__main__':
    cells = combined()
    compare(cells, check(cells))
    register()
