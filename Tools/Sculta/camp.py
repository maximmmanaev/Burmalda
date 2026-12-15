"""python3 camp.py > camp.sculta, export the whole Sculta scene as camp.glb,
then python3 camp.py camp.glb > Assets/Resources/Ember/CampKit.bytes.
Coordinates in metres, Z up. Object names encode batch and shader surface.
"""
import json
import struct
import sys
from math import cos, sin, pi


def pack(file):
    file.seek(12)
    length, _ = struct.unpack('<II', file.read(8))
    doc = json.loads(file.read(length))
    file.read(8)
    data = file.read()

    def values(index, fmt):
        accessor = doc['accessors'][index]
        view = doc['bufferViews'][accessor['bufferView']]
        off = view.get('byteOffset', 0) + accessor.get('byteOffset', 0)
        return struct.iter_unpack(fmt, data[off:off + accessor['count'] * struct.calcsize(fmt)])

    batches = {}
    for node in doc['nodes']:
        mesh = doc['meshes'][node['mesh']]
        name, tag, _ = node['name'].split('_')
        tx, ty, tz = node.get('translation', (0,0,0))
        i,j,k,w = node.get('rotation', (0,0,0,1))
        assert 'matrix' not in node and 'scale' not in node

        def rotate(x,y,z):
            a,b,c = 2*(j*z-k*y), 2*(k*x-i*z), 2*(i*y-j*x)
            return x+w*a+j*c-k*b, y+w*b+k*a-i*c, z+w*c+i*b-j*a

        vertices, triangles = batches.setdefault(name, ([], []))
        for prim in mesh['primitives']:
            base = len(vertices)
            attr = prim['attributes']
            for (x,y,z), (a,b,c) in zip(values(attr['POSITION'], '<fff'), values(attr['NORMAL'], '<fff')):
                x,y,z = rotate(x,y,z)
                a,b,c = rotate(a,b,c)
                vertices.append(struct.pack('<7f', x+tx,y+ty,-z-tz,a,b,-c,float(tag)))
            idx = prim['indices']
            fmt = {5123:'<H',5125:'<I'}[doc['accessors'][idx]['componentType']]
            indices = [base+i for i, in values(idx, fmt)]
            triangles.extend(reversed(indices))
    for name, (vs, ts) in batches.items():
        out = sys.stdout.buffer
        out.write(bytes([len(name)]) + name.encode() + struct.pack('<ii', len(vs), len(ts)))
        out.write(b''.join(vs))
        out.write(struct.pack(f'<{len(ts)}H', *ts))


if len(sys.argv) > 1:
    with open(sys.argv[1], 'rb') as f:
        pack(f)
    sys.exit()

# Surface IDs: sandstone, basalt, gold, turquoise, fire, core, ivory, ink.
serial = 0


def part(tag, shape, x=0, y=0, z=0, rotation=(0,0,0)):
    global serial
    serial += 1
    angles = ','.join(f'{v:.4f}' for v in rotation)
    print(f'{batch}_{tag}_{serial} = {shape} | rot({angles}) | move({x:.5f},{y:.5f},{z:.5f})')


def stone(tag, pos, size, angle=0, bevel=.05):
    w,d,h = size
    part(tag, f'box({w},{d},{h}) | bevel(all,{bevel})', *pos, (0,angle,0))


batch = 'Die'
part(6, 'box(1,1,1) | bevel(all,.12,4)')
for n in range(1,7):
    points = [(0,0)] if n % 2 else []
    if n >= 2:
        points += [(-1,-1),(1,1)]
    if n >= 4:
        points += [(1,-1),(-1,1)]
    if n == 6:
        points += [(1,0),(-1,0)]
    for i,j in points:
        u,v,w = .249*i, .249*j, .502
        pos = [(u,-w,v),(u,v,w),(w,u,v),(-w,u,v),(u,v,-w),(u,w,v)][n-1]
        rotation = [(90,0,0),(0,0,0),(0,90,0),(0,-90,0),(180,0,0),(-90,0,0)][n-1]
        part(7, 'cyl(.088,.012,segs=16)', *pos, rotation)

batch = 'Gateway'
for i in range(17):
    a = pi*(i+.5)/17
    for radius, thickness, depth, tag in [(2.26,.52,.67,0),(1.93,.11,.73,2),(2.62,.16,.74,1)]:
        stone(tag, (radius*cos(a),0,3.15+radius*sin(a)),
              (thickness,depth,radius*.179), -a*180/pi, .023)
for side in [-1,1]:
    x = side*2.35
    for i in range(5):
        stone(0, (x,0,.33+i*.63), (.9,.8,.62))
    stone(2, (side*1.93,-.42,1.56), (.1,.14,3.12), bevel=.02)
    for z in [.07,3.1]:
        stone(1, (x,0,z), (1.14,1.1,.28))
        stone(2, (x,0,z+.15), (1.2,1.15,.09), bevel=.022)
    for z in [.8,1.55,2.3]:
        stone(2, (x,-.44,z), (.4,.13,.4), 45, .035)
        stone(1, (x,-.52,z), (.25,.1,.25), 45, .02)
for i in range(5):
    stone(0, (0,-.6-i*.5,-.05-.12*i), (4.8+.16*i,.59,.22))
    stone(2, (0,-.88-i*.5,-.04-.12*i), (3.4,.05,.045), bevel=.01)
for y,size,tag in [(-.42,1.15,1),(-.58,.95,2),(-.73,.69,1),(-.81,.49,3)]:
    stone(tag, (0,y,5.47), (size,.22,size), 45)

batch = 'Plinth'
for z,r,h,tag in [(.14,1.12,.28,1),(.32,1,.12,2),(.68,.86,.66,0),
                  (1.04,.94,.13,1),(1.15,1.07,.11,2),(1.28,1.14,.18,1)]:
    part(tag, f'cyl({r},{h},segs=8) | bevel(all,.03)', 0,0,z,(0,0,22.5))
stone(2, (0,-.81,.67), (.51,.12,.51),45,.028)
stone(1, (0,-.89,.67), (.31,.08,.31),45,.02)

for batch in ['Idol','Totem']:
    idol = batch == 'Idol'
    part(1, 'cone(.51,.32,.82,segs=8)',0,0,.41)
    part(2, 'cyl(.49,.12,segs=8)',0,0,.18)
    stone(2,(0,-.39,.53),(.33,.16,.33),45)
    stone(0,(0,0,1.14),(1.04,.76,.83),bevel=.13)
    stone(1,(0,-.37,1.15),(.96,.14,.34),bevel=.045)
    for side in [-1,1]:
        stone(3,(side*.235,-.45,1.14),(.24,.08,.115),-side*16,.02)
        stone(2,(side*.31,-.42,1.37),(.64,.18,.16),-side*15)
        if idol:
            part(2, 'cone(.18,.04,.69,segs=5)',side*.47,0,1.69,(0,side*22,0))
            stone(0,(side*.53,0,.55),(.29,.55,.64),side*13)
        else:
            for i in range(3):
                stone(2 if i==0 else 0,(side*(.8-i*.11),0,1.24-i*.26),
                      (.86-i*.1,.33,.2),-side*23)
    if idol:
        stone(2,(0,0,1.54),(1.15,.85,.18))
        stone(3,(0,-.39,1.66),(.35,.2,.35),45)
    else:
        part(2, 'cone(.21,.02,.45,segs=4)',0,-.51,1.02,(125,0,0))
        part(0, 'cone(.51,.05,.5,segs=6)',0,0,1.74)

batch = 'Brazier'
for z,r,s,h,tag in [(.12,.99,.86,.24,1),(.3,.72,.69,.19,2),(.56,.64,1.05,.42,1),
                    (.78,1.09,1.09,.11,2),(.85,.89,.82,.08,4)]:
    part(tag, f'cone({r},{s},{h},segs=12)',0,0,z)
for i in range(9):
    a = i*2*pi/9
    h = 1.09+.37*sin(5*a)
    part(4,'cone(.31,.006,'+str(h)+',segs=6)',.47*cos(a),.47*sin(a),.88+h/2,(9*cos(a),12*sin(a),0))
part(5,'cone(.53,.02,1.73,segs=7)',0,0,1.72,(8,-4,0))
