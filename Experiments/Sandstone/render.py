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
    noise.inputs['Scale'].default_value=8
    noise.inputs['Detail'].default_value=8
    noise.inputs['Roughness'].default_value=.68
    link(coord.outputs['Object'],noise.inputs[0])
    ramp=node('ValToRGB')
    for el,pos,c in zip(ramp.color_ramp.elements,[.24,.76],[(.135,.042,.016,1),(.346,.139,.058,1)]):
        el.position=pos
        el.color=c
    link(noise.outputs[0],ramp.inputs[0])
    link(ramp.outputs[0],shader.inputs['Base Color'])
    bump=node('Bump')
    bump.inputs['Strength'].default_value=.32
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
b.ops.wm.save_as_mainfile(filepath=os.path.abspath('Sandstone.blend'))
cam.data.ortho_scale=1.18
s.render.resolution_x=s.render.resolution_y=640
for o in tiles:
    for other in tiles:
        other.hide_render=other!=o
    cam.location=o.location+Vector((0,-3,5.955))
    render(o.name)
