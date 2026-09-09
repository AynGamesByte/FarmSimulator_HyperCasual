"""Render a disposable workbench preview, never save into the character file."""
import bpy
from mathutils import Vector
from pathlib import Path

OUT = Path(r"C:\Users\user\FarmSimulator_HyperCasual\BlenderSource\Previews\ROBLOX_CHAR_RUN")
OUT.mkdir(parents=True, exist_ok=True)
s = bpy.context.scene
s.render.engine = "BLENDER_WORKBENCH"
s.render.resolution_x = 520
s.render.resolution_y = 580
s.render.resolution_percentage = 100
s.render.image_settings.file_format = "PNG"
s.render.film_transparent = False
s.display.shading.light = "STUDIO"
s.display.shading.studiolight_rotate_z = .3
s.display.shading.color_type = "SINGLE"
s.display.shading.single_color = (.55, .60, .67)
s.display.shading.show_shadows = True
s.display.shading.show_cavity = True
s.display.shading.cavity_type = "WORLD"
s.display.shading.curvature_ridge_factor = 1
s.display.shading.curvature_valley_factor = 1
s.display.shading.show_object_outline = False
s.display.shading.background_type = "WORLD"
s.world.color = (.065, .075, .095)
s.view_settings.view_transform = "Standard"
for o in s.objects:
    if o.type == "MESH":
        o.hide_render = o.hide_get()
bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, -.012))
floor = bpy.context.object
floor.name = "QA_Floor"
camera_data = bpy.data.cameras.new("QA_Camera")
camera_data.type = "ORTHO"
camera_data.ortho_scale = 7.3
camera = bpy.data.objects.new("QA_Camera", camera_data)
s.collection.objects.link(camera)
s.camera = camera
target = Vector((0, -.2, 2.85))
for view, offset in (("threequarter", Vector((10, -17, 7))), ("side", Vector((20, 0, 1)))):
    camera.location = target + offset
    camera.rotation_euler = (target-camera.location).to_track_quat("-Z", "Y").to_euler()
    for frame in range(1, 21):
        s.frame_set(frame)
        s.render.filepath = str(OUT/f"{view}_{frame:02d}.png")
        bpy.ops.render.render(write_still=True)
print("PREVIEWS_COMPLETE", str(OUT))
