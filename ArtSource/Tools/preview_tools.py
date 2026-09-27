"""Render tool meshes in isolated background Blender; never touches the working scene."""
import bpy, json, math, sys
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
source = ROOT / (args[0] if args else 'tmp/tool-tiers-source.json')
output = ROOT / (args[1] if len(args)>1 else 'tmp/tools-base.png')
data = json.loads(source.read_text(encoding='utf-8-sig'))['meshes']
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
mat = bpy.data.materials.new('Palette preview')
mat.use_nodes = True
bsdf = next(n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
bsdf.inputs['Roughness'].default_value = .73
tex = mat.node_tree.nodes.new('ShaderNodeTexImage')
tex.image = bpy.data.images.load(str(ROOT/'Assets/FarmingIsland/Textures/Palette.png'))
tex.image.pack()
tex.interpolation = 'Closest'
mat.node_tree.links.new(tex.outputs['Color'],bsdf.inputs['Base Color'])
for index,m in enumerate(data):
    verts = [(v['z'], -v['x'], v['y']) for v in m['vertices']]
    tris = m['triangles']
    faces = [tuple(reversed(tris[i:i+3])) for i in range(0,len(tris),3)]
    mesh = bpy.data.meshes.new(m['name'])
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    uv = mesh.uv_layers.new(name='Palette')
    for loop in mesh.loops:
        a=m['uv'][loop.vertex_index]
        uv.data[loop.index].uv=(a['x'],a['y'])
    obj = bpy.data.objects.new(m['name'],mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    lo=Vector(tuple(min(v[a] for v in verts) for a in range(3)))
    hi=Vector(tuple(max(v[a] for v in verts) for a in range(3)))
    s=2.45/max(hi-lo)
    obj.scale=(s,s,s)
    obj.location=Vector(((index%6-2.5)*3.1,0,-(index//6)*3.6))-Vector(((lo.x+hi.x)/2,0,lo.z))*s
    font=bpy.data.curves.new('Label','FONT'); font.body=m['name']; font.align_x='CENTER'; font.size=.20
    label=bpy.data.objects.new('Label',font); bpy.context.collection.objects.link(label)
    label.location=((index%6-2.5)*3.1,-.45,-.45-(index//6)*3.6);label.rotation_euler=(math.pi/2,0,0)

scene=bpy.context.scene
try: scene.render.engine='CYCLES'
except TypeError: pass
scene.cycles.samples=32
scene.world.color=(.3,.3,.3)
for name,loc,energy,size in [('Key',(-4,-8,10),1800,8),('Fill',(6,-4,5),1000,7),('Rim',(0,5,8),1800,7)]:
    light=bpy.data.lights.new(name,'AREA');light.energy=energy;light.shape='DISK';light.size=size
    ob=bpy.data.objects.new(name,light);bpy.context.collection.objects.link(ob);ob.location=loc
    ob.rotation_euler=(Vector((0,0,0))-ob.location).to_track_quat('-Z','Y').to_euler()
camera=bpy.data.cameras.new('Camera');cam=bpy.data.objects.new('Camera',camera);bpy.context.collection.objects.link(cam)
target=Vector((0,0,1.05-(len(data)//6-1)*1.8));cam.location=target+Vector((1.5,-18,5))
cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();camera.type='ORTHO';camera.ortho_scale=19.7;scene.camera=cam
scene.render.resolution_x=2100;scene.render.resolution_y=550 if len(data)==6 else 1080;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG';scene.render.filepath=str(output)
scene.view_settings.view_transform='Standard'
scene.render.film_transparent=False
scene.world.use_nodes=True
next(n for n in scene.world.node_tree.nodes if n.type=='BACKGROUND').inputs[0].default_value=(.075,.095,.135,1)
next(n for n in scene.world.node_tree.nodes if n.type=='BACKGROUND').inputs[1].default_value=.5
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'ArtSource/Tools/ToolTiers.blend')) if len(data)>6 else None
bpy.ops.render.render(write_still=True)
