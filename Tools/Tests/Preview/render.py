# Podgląd lokacji bez Unity – odwzorowanie WorldView: kafle, przejścia podłoża, ściany dopasowane do sąsiadów,
# cechy terenu i obiekty sortowane po y, istoty z cieniem oraz mgła/światło policzone przez Preview (C#).
# Użycie:  dotnet run -c Release -- przylesie 720 level.json   (720 = minuta doby; 1350 = noc)
#          python render.py level.json obraz.png [środek_x środek_y kolumny wiersze]
import json, os, sys
import blend
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'artgen'))
from PIL import Image
SPR = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'Assets', 'Resources', 'Arthalion', 'Sprites')
cache = {}
LIGHT = [True]
ROOFS = [True]
def load(cat, name):
    k = cat + '/' + name
    if k in cache: return cache[k]
    p = os.path.join(SPR, cat, name + '.png')
    im = Image.open(p).convert('RGBA') if os.path.exists(p) else None
    cache[k] = im
    return im
def sprite_for(cat, name, var):
    if var > 0 and load(cat, f'{name}_{var}') is not None: return load(cat, f'{name}_{var}')
    return load(cat, name)
def blit_pivot(canvas, im, x, y, ox, oy, scale=1.0, flip=False):
    if im is None: return
    if flip: im = im.transpose(Image.FLIP_LEFT_RIGHT)
    if scale != 1.0: im = im.resize((max(1,int(im.width*scale)), max(1,int(im.height*scale))), Image.NEAREST)
    # pivot: środek dolnego kafla (dla wysokich) lub środek
    px = x*32 + 16 - ox; py = y*32 + 16 - oy
    if im.height <= 32*scale: top = py - im.height//2
    else: top = py + int(16*scale) - im.height
    left = px - im.width//2
    canvas.alpha_composite(im, (left, top)) if left>=0 and top>=0 else canvas.paste(im, (left, top), im)
WALLS = ['wall_wood','wall_stone','wall_sandstone','wall_ice','crypt_wall','ruin_wall','ruin_wall_sand']
def group(fid):
    if fid is None: return None
    if fid.endswith('_window'): fid = fid[:-7]
    if fid in WALLS: return 'wall'
    if fid in ('rock_wall','mountain_wall','basalt_wall'): return 'rock'
    if fid in ('palisade','fence'): return fid
    return None
def auto_sprite(L, x, y, f, var, doors):
    w, h = L['w'], L['h']
    g = group(f)
    if g is None: return sprite_for('tiles', f, var)
    def con(dx, dy):
        nx, ny = x+dx, y+dy
        if nx < 0 or ny < 0 or nx >= w or ny >= h: return True
        if group(L['feature'][ny*w+nx]) == g: return True
        if g in ('wall', 'rock') and dy == 0 and (nx, ny) in doors: return True
        return False
    m = (1 if con(0,-1) else 0) | (2 if con(1,0) else 0) | (4 if con(0,1) else 0) | (8 if con(-1,0) else 0)
    if g in ('wall', 'rock'):
        cands = ([f'{f}_{var}_a{m}'] if var > 0 else []) + [f'{f}_a{m}']
        if f.endswith('_window'): cands.append(f'{f[:-7]}_a{m}')
        for cnd in cands:
            im = load('tiles', cnd)
            if im is not None: return im
        return sprite_for('tiles', f, var)
    vert = (m & 5) and not (m & 10)
    if g == 'palisade' and vert: return load('tiles', 'palisade_v' if m & 4 else 'palisade_vb') or sprite_for('tiles', f, var)
    if g == 'fence' and vert: return load('tiles', 'fence_v') or sprite_for('tiles', f, var)
    return sprite_for('tiles', f, var)
def render(L, cx, cy, cols, rows, out, scale=2):
    w, h = L['w'], L['h']
    x0 = max(0, min(w-cols, cx-cols//2)); y0 = max(0, min(h-rows, cy-rows//2))
    ox, oy = x0*32, y0*32
    can = Image.new('RGBA', (cols*32, rows*32), (8,8,12,255))
    draws = []  # (order, seq, fn)
    seq = 0
    doors = {(o['x'],o['y']) for o in L['objects'] if o['kind']=='door'}
    for y in range(max(0,y0-1), min(h, y0+rows+3)):
        for x in range(max(0,x0-1), min(w, x0+cols+1)):
            i = y*w+x
            g = sprite_for('tiles', L['ground'][i], L['variant'][i])
            if g is not None and y0<=y<y0+rows and x0<=x<x0+cols:
                can.alpha_composite(g, (x*32-ox, y*32-oy))
                for t, bits in blend.cell_overlays(L, x, y):
                    key = ('ov', t, bits, L['ground'][i] in blend.WATER)
                    ov = cache.get(key)
                    if ov is None:
                        ov = cache[key] = blend.overlay(load('tiles', t), bits, L['ground'][i] in blend.WATER, t in blend.WATER)
                    can.alpha_composite(ov, (x*32-ox, y*32-oy))
            f = L['feature'][i]
            if f:
                im = auto_sprite(L, x, y, f, L['variant'][i], doors); seq += 1
                draws.append((y*4+1, seq, (im, x, y, 1.0, False)))
    for o in L['objects']:
        spr = o['sprite']
        if o['kind'] in ('door','chest') and o['open']: spr += '_open'
        if o['kind'] in ('plant','mine') and o['used']: spr += '_used'
        if o['kind']=='door':
            wv = lambda xx,yy: 0<=xx<w and 0<=yy<h and group(L['feature'][yy*w+xx]) in ('wall', 'rock')
            if wv(o['x'],o['y']-1) and wv(o['x'],o['y']+1):
                spr = o['sprite'] + '_side' + ('_open' if o['open'] else '')
        im = load('objects', spr) or load('objects', o['sprite'])
        flat = o['kind'] in ('plant','trap','stairs_down','stairs_up','exit','portal')
        if o['kind']=='trap': continue
        on_tree = o['kind'] == 'plant' and (L['feature'][o['y']*w + o['x']] or '').startswith('tree_')
        seq += 1; draws.append((o['y']*4 + (2 if on_tree else 0 if flat else 1), seq, (im, o['x'], o['y'], 1.0, False)))
    # cień pod istotami (jak w WorldView: elipsa 24x8 na ziemi)
    from PIL import ImageDraw
    sh = Image.new('RGBA', (24, 8), (0,0,0,0)); dd = ImageDraw.Draw(sh)
    for yy in range(8):
        for xx in range(24):
            u = (xx+0.5)/12-1; v = (yy+0.5)/4-1; d = u*u+v*v
            if d <= 1: sh.putpixel((xx,yy), (0,0,0, 50 if d > 0.55 else 88))
    for a in L['actors']:
        sc = a.get('scale',1.0)
        if x0-1 <= a['x'] < x0+cols+1 and y0-1 <= a['y'] < y0+rows+1:
            s2 = sh.resize((int(24*sc), max(1,int(8*sc))), Image.NEAREST)
            cx = a['x']*32+16-ox+1; cy = a['y']*32+16-oy + int(0.44*32*max(1,sc))
            can.alpha_composite(s2, (cx - s2.width//2, cy - s2.height//2)) if cx - s2.width//2 >= 0 and cy - s2.height//2 >= 0 else None
        im = None
        if a.get('look'):
            # postacie składane z warstw (jak LookSprites w grze)
            import actors as _act
            arr = _act.compose_look(a['look'])
            im = Image.fromarray(arr, 'RGBA') if arr is not None else None
        im = im or load('actors', a['sprite']) or load('actors', 'pc_human_mercenary_m')
        seq += 1; draws.append((a['y']*4+2, seq, (im, a['x'], a['y'], a.get('scale',1.0), a['flip'])))
    # dachy (jak WorldView: lewy górny róg nad czapą górnej ściany, kolejność tuż nad dolną ścianą)
    import base64
    for r in (L.get('roofs') or []) if ROOFS[0] else []:
        if (r['x'] <= L['player'][0] < r['x'] + r['w'] and r['y'] <= L['player'][1] < r['y'] + r['h']): continue
        facade = load('objects', r['facade']) if r.get('facade') else None
        if facade is not None:
            im = facade
            lx = r['x'] * 32 + (r['w'] * 32 - im.width) // 2
            ty = (r['y'] + r['h']) * 32 - im.height
        else:
            im = Image.frombytes('RGBA', (r['pw'], r['ph']), base64.b64decode(r['px']))
            lx, ty = r['x'] * 32 - 4, r['y'] * 32 - 16
        seq += 1; draws.append(((r['y'] + r['h'] - 1)*4 + 3, seq, ('roof', im, lx - ox, ty - oy)))
    draws.sort(key=lambda d: (d[0], d[1]))
    for _, _, d in draws:
        if d[0] == 'roof':
            _, im, lx, ty = d
            can.alpha_composite(im, (lx, ty)) if lx >= 0 and ty >= 0 else can.paste(im, (lx, ty), im)
            continue
        im, x, y, sc, fl = d
        if x0-2 <= x < x0+cols+2 and y0-2 <= y < y0+rows+4: blit_pivot(can, im, x, y, ox, oy, sc, fl)
    if L.get('fog') and LIGHT[0]:
        import numpy as np
        F = np.array(L['fog'], dtype=np.float32).reshape(h, w, 4)
        fimg = Image.fromarray((F*255).clip(0,255).astype(np.uint8), 'RGBA')
        # 1 piksel = 1 pole, dwuliniowo (jak w Unity): środek piksela w środku pola
        big = fimg.resize((w*32, h*32), Image.BILINEAR)
        crop = big.crop((ox, oy, ox+cols*32, oy+rows*32))
        can = Image.alpha_composite(can, crop)
    can = can.resize((can.width*scale, can.height*scale), Image.NEAREST)
    can.convert('RGB').save(out)
if __name__ == '__main__':
    L = json.load(open(sys.argv[1]))
    cx, cy = (int(sys.argv[3]), int(sys.argv[4])) if len(sys.argv) > 4 else tuple(L['player'])
    cols, rows = (int(sys.argv[5]), int(sys.argv[6])) if len(sys.argv) > 6 else (30, 18)
    render(L, cx, cy, cols, rows, sys.argv[2], 1)
