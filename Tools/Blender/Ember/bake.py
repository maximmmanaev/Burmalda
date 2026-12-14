"""Blender 5, Z up. Bake flat facets into one indexed Unity mesh per module."""
import bpy as b
from pathlib import Path
from math import pi, sin, cos
from mathutils import Vector
import struct
base = Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
out = open(base.parents[2] / 'Assets/Resources/Ember/Kit.bytes', 'wb')
parts = []
def add(obj, tag, loc, turn=0):
    obj.location = loc
    obj.rotation_euler.z = turn
    parts.append((obj,tag))
    return obj

def source(name, tag=0, loc=(0,0,0)):
    b.ops.import_scene.gltf(filepath=str(base/'Source'/(name+'.glb')))
    return add(b.context.object,tag,loc)

def block(loc, size, tag=1, bevel=.018, turn=0):
    b.ops.mesh.primitive_cube_add(size=1)
    obj=b.context.object
    obj.dimensions=size
    b.ops.object.transform_apply(location=False,rotation=False,scale=True)
    if bevel:
        mod=obj.modifiers.new('Edges','BEVEL')
        mod.width=bevel
        b.ops.object.modifier_apply(modifier=mod.name)
    return add(obj,tag,loc,turn)

def lathe(loc,profile,tag,sides=8):
    verts=[]
    faces=[]
    for j,(z,r,dx) in enumerate(profile):
        for k in range(sides):
            a=2*pi*(k+.5)/sides
            verts.append((dx+r*cos(a),r*sin(a),z))
            n=j*sides+k
            m=j*sides+(k+1)%sides
            if j: faces.append((n-sides,m-sides,m,n))
    faces.extend([tuple(reversed(range(sides))),tuple(range(len(verts)-sides,len(verts)))])
    mesh=b.data.meshes.new('Gem')
    mesh.from_pydata(verts,[],faces)
    obj=b.data.objects.new('Cut',mesh)
    b.context.collection.objects.link(obj)
    return add(obj,tag,loc)

def save(name):
    b.context.view_layer.update()
    vertices={}
    indices=[]
    for obj,tag in parts:
        mesh=obj.data
        mesh.calc_loop_triangles()
        for t in mesh.loop_triangles:
            normal=(obj.matrix_world.to_3x3().inverted().transposed()@t.normal).normalized()
            for idx in reversed(t.vertices):
                x,y,z=obj.matrix_world@mesh.vertices[idx].co
                key=struct.pack('<7f',x,z,y,normal.x,normal.z,normal.y,tag)
                indices.append(vertices.setdefault(key,len(vertices)))
    out.write(bytes([len(name)])+name.encode()+struct.pack('<ii',len(vertices),len(indices)))
    out.writelines(vertices)
    out.write(struct.pack('<%dH'%len(indices),*indices))
    print(name,len(indices)//3)
    for obj,_ in parts:
        b.data.objects.remove(obj,do_unlink=True)
    parts.clear()

for tile in ['Intact','Worn','Fissure','Split']:
    source(tile)
    save(tile)
# Recessed masonry and raised buttresses. Local front is -Y.
for pillar in [False,True]:
    block((0,-.335,.02),(1,.75,.19),1,.024)
    block((0,-.58,.124),(1,.144,.046),2,.008)
    block((0,-.31,.184),(1,.37,.31),1,.03)
    for j in range(5):
        widths=[1] if j%2==0 else [.38,.62]
        x=-.5
        for w in widths:
            block((x+w/2,.22,.21+j*.43),(w,.68+.035*sin(13*j),.43),1,.028)
            x+=w
    block((0,.24,.28),(1,.89,.56),1,.04)
    block((0,.24,.58),(1,.98,.11),2)
    block((0,.19,1.97),(1,.8,.14),2)
    block((0,.21,2.14),(1,.93,.22),1,.034)
    if pillar:
        source('EmberPillar',1,(0,-.17,.54))
        for z,w,h,tag in [(.21,.86,.46,1),(.48,.79,.12,2),(.58,.68,.11,1),
                          (1.72,.65,.082,2),(1.85,.72,.16,1),(2.02,.84,.18,1),
                          (2.14,.86,.07,2),(2.29,.94,.24,1)]:
            block((0,-.15,z),(w,w,h),tag,min(h*.22,.035))
        for x in [-.226,.226]:
            block((x,-.477,1.15),(.021,.03,1.03),2,.005)
        block((0,-.57,.745),(.26,.39,.2),2,.028)
        source('EmberBowl',2,(0,-.72,.81))
        lathe((0,-.72,1),[(0,.08,0),(.09,.124,0),(.21,.065,.028),(.39,.004,-.046)],3)
        lathe((.069,-.75,1),[(0,.06,0),(.08,.069,0),(.24,.002,.07)],3,5)
    save('Sconce' if pillar else 'Wall')
# Sealed stone obstruction, with nested lozenges and a gilded crown.
source('EmberSeal',1,(0,0,.1))
for z,w,h,tag in [(.08,.84,.16,1),(.18,.77,.046,2),(.665,.76,.063,2),(.74,.82,.1,1),(.82,.655,.075,1)]:
    block((0,0,z),(w,w,h),tag,.019)
for z,w,tag in [(.856,.395,2),(.873,.33,1),(.886,.175,2),(.901,.112,1)]:
    block((0,0,z),(w,w,.036),tag,.008,pi/4)
for w,tag,y in [(.215,2,-.28),(.154,1,-.303),(.072,2,-.325)]:
    block((0,y,.404),(w,.045,w),tag,.008).rotation_euler.y=pi/4
save('Seal')
# Broken fluted column and loose masonry share the same bronze threshold.
source('EmberDrum',1,(0,0,.115))
for z,r,h,tag in [(.0,.436,.105,1),(.1,.405,.045,2),(.14,.369,.073,1),(.275,.35,.042,2)]:
    lathe((0,0,z),[(0,r*.91,0),(.012,r,0),(h-.012,r,0),(h,r*.91,0)],tag,12)
save('Drum')
block((0,0,.061),(.82,.81,.122),1,.033)
block((0,0,.131),(.78,.765,.029),2,.008)
for x,y,z,k,a in [(-.12,.08,.134,1.08,-.28),(.227,.13,.141,.71,1.46),
                  (-.22,-.22,.138,.64,.31),(.143,-.205,.127,.91,-.21),
                  (-.031,.04,.371,.76,-.81)]:
    fragment=source('EmberShard',1,(x,y,z))
    fragment.scale=(k,k,k)
    fragment.rotation_euler.z=a
save('Rubble')
block((0,0,-.099),(1,1,.05),0,.005)
save('Pool')
for h,r,tag in [(.065,.293,1),(.122,.255,2),(.16,.211,1),(.19,.168,4)]:
    lathe((0,0,h),[(-.052,r*.93,0),(0,r,0),(.022,r*.83,0)],tag)
lathe((0,0,.23),[(0,.037,0),(.16,.151,0),(.222,.15,0),(.372,.053,0),(.4,.014,0)],4,6)
save('Mana')
for j in range(9):
    for x in [-2,-1,0,1,2]:
        block((x,-.25-.5*j,-.17-j*.108),(.995,.5,.21),1,.018)
for y in [-.09,-.145,-.482]:
    block((0,y,-.055),(4.97,.022,.035),2,.004)
for x in [-2.32,2.32]:
    for j in range(5):
        block((x,-.5-j,-.15-.216*j),(.34,1,.28),1,.023)
save('Stairs')
out.close()
