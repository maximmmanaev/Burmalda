"""Generate independent Sculta lofts, in metres, Z up."""
import random
from pathlib import Path

def ring(points):
    return '['+','.join(f'({x/1000:.5f},{y/1000:.5f})' for x,y in points)+']'

def loft(*layers):
    return 'loft(['+','.join(f'({z/1000:.5f},{ring(p)})' for z,p in layers)+'])'

def rotate(x,y,k):
    for _ in range(k):
        x,y=-y,x
    return x,y

def slab(i):
    rng=random.Random(82+i)
    foot,shoulder,crown=[],[],[]
    for k in range(4):
        for x in [-478,-277,18,262,478]:
            x+=rng.randint(-10,10)
            foot.append(rotate(x,-500,k))
            shoulder.append(rotate(x,-500+rng.randrange(5),k))
            crown.append(rotate(x*.965,-500+rng.randint(12,28),k))
    return loft((-120,foot),(-22,shoulder),(0,crown))

def spall(x,k,w,d):
    # Oblique break rising out of a side, with an asymmetric outline.
    def outline(s):
        return [rotate(x+w*a*s,-500+d*b*s,k) for a,b in
                [(-1,-1),(1,-1),(.89,.22),(.36,.58),(.04,.96),(-.59,.78),(-.78,.32)]]
    return loft((-min(90,d*.92),outline(.13)),(9,outline(1.13)))

def fault(points,vertical):
    def outline(s):
        return [(x+vertical*w*s*k,y+(1-vertical)*w*s*k)
                for k in (1,-1) for x,y,w in points[::k]]
    return loft((-84,outline(.37)),(4,outline(1.1)))

trunk=[(-530,203,10),(-418,175,15),(-347,109,9),(-278,124,13),(-233,96,23),
       (-168,91,16),(-98,14,12),(-61,9,13),(7,-71,26),(94,-64,15),
       (148,-107,10),(215,-102,11),(251,-154,22),(366,-207,10),(421,-194,12),(524,-244,8)]
branch=[(-168,77,13),(-143,154,10),(-151,202,7),(-65,278,15),(-31,289,10),
        (16,414,6),(112,540,3)]
lower=[(8,-55,19),(5,-146,15),(-58,-184,21),(-81,-273,14),(-167,-317,12),
       (-152,-379,9),(-220,-540,17)]
upper=[(210,-119,14),(215,-40,15),(282,44,23),(254,128,12),(311,157,14),
       (322,238,17),(405,305,11),(420,388,9),(532,409,15)]
chips=[[(215,1,55,33),(-370,0,36,23),(-31,2,68,17)],
       [(443,0,183,148),(-450,3,128,139),(-388,2,102,81),(-41,1,82,52),(312,3,72,48),(117,0,42,38)],
       [(451,2,89,85),(-300,0,58,43),(176,3,66,41)],
       [(-441,0,132,90),(455,1,158,99),(311,0,98,63),(-199,3,73,71)]]
lines=[]
for i,name in enumerate(['Intact','Worn','Fissure','Split']):
    cuts=[spall(*args) for args in chips[i]]
    if i>=2:
        for j,path in enumerate([trunk,branch] if i==2 else [trunk,branch,lower,upper]):
            cuts.append(fault([(x,y,w*(1 if i==2 else 1.53)) for x,y,w in path],int(j>0)))
    lines.append(name+' = '+slab(i)+''.join(' | cut('+c+')' for c in cuts)+
                 ' | flat() | mat("Ochre",color=(.24,.088,.034),roughness=.86)')
Path(__file__).with_name('tiles.pipe').write_text('\n'.join(lines)+'\n')
