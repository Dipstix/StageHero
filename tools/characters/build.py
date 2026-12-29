"""Makes a character, a picture of it, and the files that go into the mod.

blender --background --factory-startup --python tools/characters/build.py -- <character> <skeleton.json> <output folder> [--final]

<character>-set makes what the character brings on stage.
"""
import importlib
import math
import os
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import guitars  # noqa: E402
import sets  # noqa: E402
from kit import Skeleton  # noqa: E402


def light_the_stage(height):
    scene = bpy.context.scene
    world = bpy.data.worlds.new("night")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.03, 0.035, 0.05, 1)
    scene.world = world
    for at, power, size, color in (((-2.2, -2.6, 3.0), 170, 1.5, (1, 0.93, 0.85)), ((2.6, -1.6, 1.8), 70, 2.0, (0.55, 0.7, 1)), ((1.2, 2.4, 2.8), 260, 0.8, (1, 0.45, 0.2)), ((-1.8, 2.2, 2.4), 200, 0.8, (0.2, 0.55, 1))):
        lamp = bpy.data.objects.new("lamp", bpy.data.lights.new("lamp", "AREA"))
        lamp.data.energy, lamp.data.size, lamp.data.color = power, size, color
        lamp.location = at
        lamp.rotation_euler = (Vector((0, 0, height * 0.6)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
        scene.collection.objects.link(lamp)
    bpy.ops.mesh.primitive_plane_add(size=12)
    floor = bpy.data.materials.new("floor")
    floor.use_nodes = True
    floor.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.03, 0.03, 0.035, 1)
    floor.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.4
    bpy.context.object.data.materials.append(floor)


def picture(path, look_at, angle, distance, size=(620, 900), lift=0.1):
    scene = bpy.context.scene
    camera = bpy.data.objects.new("camera", bpy.data.cameras.new("camera"))
    camera.data.lens = 70
    at = look_at + Vector((math.sin(angle) * distance, -math.cos(angle) * distance, lift * distance))
    camera.location = at
    camera.rotation_euler = (look_at - at).to_track_quat("-Z", "Y").to_euler()
    scene.collection.objects.link(camera)
    scene.camera = camera
    scene.render.engine = "CYCLES"
    scene.cycles.samples, scene.cycles.use_denoising = 48, True
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.view_settings.view_transform = "AgX"
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


def use_the_graphics_card():
    settings = bpy.context.preferences.addons["cycles"].preferences
    for kind in ("OPTIX", "CUDA"):
        try:
            settings.compute_device_type = kind
            settings.get_devices()
            for device in settings.devices:
                device.use = device.type == kind
            bpy.context.scene.cycles.device = "GPU"
            return
        except TypeError:
            continue


def main():
    name, skeleton, out = sys.argv[sys.argv.index("--") + 1:][:3]
    os.makedirs(out, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.preferences.addon_enable(module="cycles")
    use_the_graphics_card()
    is_set = name.endswith("-set")
    if is_set:
        figure = sets.build(name[:-4], Skeleton(skeleton))
    else:
        figure = importlib.import_module(name).build(Skeleton(skeleton))
        figure.grow_head(*getattr(figure, "head_size", (1.0, 0.0)))
    triangles = sum(len(p.vertices) - 2 for part in figure.parts for p in part.data.polygons)
    print(f"RESULT {name}: {len(figure.parts)} parts, {triangles} triangles")
    top = max((part.matrix_world @ v.co).z for part in figure.parts for v in part.data.vertices)
    if "--final" in sys.argv:
        import export
        export.write(figure, out)
    if "--no-pictures" in sys.argv:
        return
    light_the_stage(top)
    if is_set:
        for label, angle in (("front", 0.0), ("side", 0.7)):
            picture(os.path.join(out, f"{name}-{label}.png"), Vector((0, 1.6, 1.2)), angle, 8.5, size=(1100, 800))
        return
    middle = Vector((0, 0, top * 0.5))
    for label, angle in (("front", 0.0), ("side", 0.9), ("back", 2.7)):
        picture(os.path.join(out, f"{name}-{label}.png"), middle, angle, top * 1.75 + 0.6, size=(860, 900))
    head = figure.bones["Head_M"]
    picture(os.path.join(out, f"{name}-head.png"), head, 0.35, 2.0, size=(860, 900), lift=0.05)
    picture(os.path.join(out, f"{name}-guitar.png"), guitars.SHOWN @ Vector((0.25, 0, 0)), 0.3, 2.7, size=(500, 900), lift=0.1)


main()
