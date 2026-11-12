# Tablica szerokości znaków Arial (Liberation Sans – metrycznie zgodna) dla IMGUI: rozmiary 8–44, zwykła i pogrubiona.
import os
from PIL import ImageFont
here=os.path.dirname(os.path.abspath(__file__))
chars=''.join(chr(c) for c in range(32,127))+'ąćęłńóśźżĄĆĘŁŃÓŚŹŻ–—…•·×→←↑↓★☆●○✔✖✗▾▸▶◀«»„”“’‘°±²³½¼¾€§¶©®™⏎♦♥♠♣▲▼■□◆◇✦✧⚔⛨⚠ÄÖÜäöüßéèêáàâíìîúùûçñ'
out=[]
for b,fn in ((0,'/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf'),(1,'/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf')):
    for sz in range(8,45):
        f=ImageFont.truetype(fn,sz)
        ws=[]
        for ch in chars:
            try: w=f.getlength(ch)
            except Exception: w=sz*0.6
            if w==0 and ch!=' ': w=sz*0.6
            ws.append(str(round(w)))
        out.append('%d %d %s'%(b,sz,','.join(ws)))
open(os.path.join(here,'metrics.txt'),'w',encoding='utf-8').write(chars+'\n'+'\n'.join(out)+'\n')
print(len(chars))
