"""Rendus de contrôle d'un personnage : face, profil, dos, trois-quarts et gros plan du visage (Eevee)."""
import bpy, os, math
from mathutils import Vector


def _look(cam, target):
    d = Vector(target) - cam.location
    cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()


def render(rig, out, name, size=(1080, 1350)):
    scene = bpy.context.scene
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.film_transparent = False
    scene.view_settings.view_transform = "AgX"
    world = scene.world or bpy.data.worlds.new("W")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.62, 0.66, 0.72, 1)
    bg.inputs[1].default_value = 0.35

    # éclairage trois points, soleil chaud de fin d'après-midi
    for n, loc, energy, col in (("Key", (2.2, -3.0, 3.2), 260, (1.0, 0.92, 0.82)),
                                ("Fill", (-3.0, -2.0, 1.8), 90, (0.8, 0.88, 1.0)),
                                ("Rim", (0.5, 3.0, 2.6), 200, (1.0, 0.95, 0.9))):
        L = bpy.data.lights.new(n, "AREA"); L.energy = energy; L.color = col; L.size = 2.5
        o = bpy.data.objects.new(n, L); o.location = loc; scene.collection.objects.link(o)
        _look(o, (0, 0, 1.1))
    floor = bpy.data.meshes.new("Floor"); floor.from_pydata([(-5, -5, 0), (5, -5, 0), (5, 5, 0), (-5, 5, 0)], [], [(0, 1, 2, 3)])
    fo = bpy.data.objects.new("Floor", floor); scene.collection.objects.link(fo)
    fm = bpy.data.materials.new("FloorMat"); fm.use_nodes = True
    fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.55, 0.5, 0.44, 1)
    floor.materials.append(fm)

    head = rig.matrix_world @ rig.pose.bones["mixamorig:Head"].head
    cam_data = bpy.data.cameras.new("Cam"); cam = bpy.data.objects.new("Cam", cam_data); scene.collection.objects.link(cam)
    scene.camera = cam
    shots = [("front", (0, -4.6, 1.0), (0, 0, 0.9), 50), ("side", (4.6, 0, 1.0), (0, 0, 0.9), 50),
             ("back", (0, 4.6, 1.0), (0, 0, 0.9), 50), ("threequarter", (2.9, -3.4, 1.3), (0, 0, 0.95), 50),
             ("face", (0.25, -0.75, head.z + 0.08), (0, 0, head.z + 0.06), 85),
             ("face_side", (0.7, -0.35, head.z + 0.06), (0, 0, head.z + 0.06), 85)]
    paths = []
    for tag, loc, tgt, lens in shots:
        cam.location = loc; cam_data.lens = lens; _look(cam, tgt)
        scene.render.filepath = os.path.join(out, f"{name}_{tag}.png")
        bpy.ops.render.render(write_still=True)
        paths.append(scene.render.filepath)
    print("RENDERS", paths)
