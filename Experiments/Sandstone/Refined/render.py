import bpy as b, os, math
from mathutils import Vector
os.chdir(os.path.dirname(os.path.abspath(__file__)))
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
s.render.engine='CYCLES'
s.cycles.samples=12
s.cycles.use_denoising=True
s.render.resolution_percentage=100
s.render.resolution_x=s.render.resolution_y=1200
s.world=b.data.worlds.new('Dusk')
s.world.color=(.009,.005,.004)
s.view_settings.view_transform='AgX'
tiles=[]
for i,name in enumerate(['Intact','Worn','Fissure','Split']):
    b.ops.import_scene.gltf(filepath=os.path.abspath(name+'.glb'))
    o=b.context.object
    assert all(abs(a-c)<.0001 for a,c in zip(o.dimensions,(1,1,.12)))
    o.location=(i%2-.5,.5-i//2,0)
    tiles.append(o)
    m=o.active_material
    t=m.node_tree
    def node(k): return t.nodes.new('ShaderNode'+k)
    def link(a,c): t.links.new(a,c)
    shader=next(x for x in t.nodes if x.type=='BSDF_PRINCIPLED')
    coord=node('TexCoord')
    noise=node('TexNoise')
    noise.inputs['Scale'].default_value=5
    noise.inputs['Detail'].default_value=5
    noise.inputs['Roughness'].default_value=.56
    link(coord.outputs['Object'],noise.inputs[0])
    ramp=node('ValToRGB')
    for el,pos,c in zip(ramp.color_ramp.elements,[.24,.76],[(.145,.044,.017,1),(.31,.122,.046,1)]):
        el.position=pos
        el.color=c
    link(noise.outputs[0],ramp.inputs[0])
    link(ramp.outputs[0],shader.inputs['Base Color'])
    bump=node('Bump')
    bump.inputs['Strength'].default_value=.2
    bump.inputs['Distance'].default_value=.017
    link(noise.outputs[0],bump.inputs['Height'])
    link(bump.outputs[0],shader.inputs['Normal'])
    b.context.view_layer.objects.active=o
    b.ops.object.mode_set(mode="EDIT")
    b.ops.mesh.select_all(action="SELECT")
    b.ops.mesh.remove_doubles(threshold=.000001)
    b.ops.object.mode_set(mode="OBJECT")
def aim(o,target=(0,0,0)):
    o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
for xyz,power,col in [((-2,2,2.4),225,(1,.72,.44)),((2,-2,3),85,(.85,.86,1))]:
    b.ops.object.light_add(type='AREA',location=xyz)
    l=b.context.object
    aim(l)
    l.data.energy=power
    l.data.color=col
    l.data.size=1.6
b.ops.object.camera_add(location=(0,-3,6))
cam=s.camera=b.context.object
aim(cam,(0,0,-.045))
cam.data.type='ORTHO'
cam.data.ortho_scale=2.24
def render(n):
    s.render.filepath=os.path.abspath(n+'.png')
    b.ops.render.render(write_still=True)
render('Grid')
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=os.path.abspath('Refined.blend'))
cam.data.ortho_scale=1.18
s.render.resolution_x=s.render.resolution_y=640
for o in tiles:
    for other in tiles:
        other.hide_render=other!=o
    cam.location=o.location+Vector((0,-3,5.955))
    render(o.name)
for o in tiles:
    o.hide_render=True
def corridor(models,prefix):
    import random
    rng=random.Random(44)
    for y in range(-5,6):
        for x in range(-2,3):
            stage={(-1,-1):3,(-1,0):2,(1,3):2}.get((x,y),int(rng.random()<.33))
            obj=models[stage].copy()
            s.collection.objects.link(obj)
            obj.hide_render=False
            obj.location=(x,y,0)
            obj.rotation_euler.z=rng.randrange(4)*math.pi/2
    cam.location=(0,-3,6)
    aim(cam)
    cam.data.ortho_scale=10.4
    s.render.resolution_x,s.render.resolution_y=720,1280
    render(prefix+'Corridor')
corridor(tiles,'')
# Render the archived models again under the same material for the A/B plate.
for o in list(s.objects):
    if o.type=='MESH':
        o.hide_render=True
cam.data.ortho_scale=1.18
s.render.resolution_x=s.render.resolution_y=640
aim(cam)
cam.location=(0,-3,6)
aim(cam,(0,0,-.045))
cam.location.z=5.955
archive=[]
for tile in tiles:
    b.ops.import_scene.gltf(filepath=os.path.abspath('../'+tile.name+'.glb'))
    old=b.context.object
    old.active_material=tile.active_material
    archive.append(old)
    render('A_'+tile.name)
    old.hide_render=True
corridor(archive,'A_')
