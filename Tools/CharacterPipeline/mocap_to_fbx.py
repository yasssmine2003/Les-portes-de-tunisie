"""
Convertit des captures de mouvement CMU (BVH, conversion cgspeed 2010, pose de référence en T) en clips FBX pour Unity
(importés en Humanoid et reciblés sur nos personnages).

Usage : blender -b --factory-startup -P mocap_to_fbx.py -- <dossier_bvh> <dossier_sortie> <clips.json>

clips.json : [{"name": "Marche", "file": "16_15.bvh", "mode": "cycle", "foot": "LeftFoot", "cycles": 1},
              {"name": "Attente", "file": "111_28.bvh", "mode": "range", "start": 2.0, "end": 6.0}, ...]
  - cycle : un cycle de pas complet, d'un appui du pied au suivant, pris au milieu de la prise (là où l'allure est stable)
  - range : un intervalle en secondes

Sortie : un FBX par clip (squelette + animation à 30 i/s, mètres) et mocap_clips.json avec, pour chaque clip, la durée
et la vitesse naturelle rapportée à la hauteur des hanches (le jeu la multiplie par la hauteur des hanches du personnage :
c'est ce qui permet d'accorder la cadence des pas à la vitesse réelle, sans que les pieds glissent).
"""
import bpy, sys, os, json, math
from mathutils import Vector

ARGS = sys.argv[sys.argv.index("--") + 1:]
SRC, OUT, SPEC = ARGS[0], ARGS[1], ARGS[2]
os.makedirs(OUT, exist_ok=True)
FPS = 30
TARGET_HIPS = 0.95   # hauteur des hanches visée (m) pour un squelette à l'échelle humaine


def clear():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for a in list(bpy.data.actions):
        bpy.data.actions.remove(a)
    for a in list(bpy.data.armatures):
        bpy.data.armatures.remove(a)


def world(arm, bone):
    pb = arm.pose.bones[bone]
    return arm.matrix_world @ pb.head


results = {}
for clip in json.load(open(SPEC, encoding="utf-8")):
    clear()
    scene = bpy.context.scene
    scene.render.fps = FPS
    path = os.path.join(SRC, clip["file"])
    try:
        bpy.ops.import_anim.bvh(filepath=path, global_scale=1.0, frame_start=1, use_fps_scale=True, update_scene_fps=False,
                                update_scene_duration=True, rotate_mode="NATIVE", axis_forward="-Z", axis_up="Y")
    except Exception as e:
        print("BVH ILLISIBLE", clip["file"], str(e).splitlines()[-1]); continue
    arm = bpy.context.active_object
    act = arm.animation_data.action
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])

    # échelle : hanches à hauteur humaine (la prise CMU est en unités arbitraires)
    scene.frame_set(f0)
    feet_z = min(world(arm, "LeftFoot").z, world(arm, "RightFoot").z)
    hips_h = world(arm, "Hips").z - feet_z + 0.08 * (world(arm, "Hips").z - feet_z) * 0  # cheville → hanche
    s = TARGET_HIPS / max(hips_h, 1e-6)
    arm.scale = (s, s, s)
    bpy.context.view_layer.update()

    def sample(bone, f):
        scene.frame_set(f)
        return world(arm, bone)

    if clip["mode"] == "cycle":
        foot = clip.get("foot", "LeftFoot")
        zs = [(f, sample(foot, f).z) for f in range(f0, f1 + 1)]
        zmin = min(z for _, z in zs); zmax = max(z for _, z in zs)
        thr = zmin + 0.25 * (zmax - zmin)
        # appuis = minima locaux sous le seuil
        strikes = [zs[i][0] for i in range(2, len(zs) - 2)
                   if zs[i][1] < thr and zs[i][1] <= min(zs[i - 2][1], zs[i - 1][1], zs[i + 1][1], zs[i + 2][1])]
        # fusion des minima voisins (même appui)
        merged = []
        for f in strikes:
            if not merged or f - merged[-1] > FPS * clip.get("min_gap", 0.35):
                merged.append(f)
        n = clip.get("cycles", 1)
        if len(merged) < n + 1:
            print("CYCLE introuvable", clip["name"], merged); continue
        mid = (len(merged) - n) // 2
        a, b = merged[mid], merged[mid + n]
    else:
        a = f0 + int(round(clip["start"] * FPS)); b = min(f1, f0 + int(round(clip["end"] * FPS)))

    p0, p1 = sample("Hips", a), sample("Hips", b)
    dur = (b - a) / FPS
    dist = Vector((p1.x - p0.x, p1.y - p0.y)).length
    speed = dist / dur if dur > 0 else 0.0
    results[clip["name"]] = {"file": clip["name"] + ".fbx", "frames": [a - f0, b - f0], "duration": round(dur, 4),
                             "speed": round(speed, 4), "speed_per_hip_height": round(speed / TARGET_HIPS, 4),
                             "loop": clip["mode"] == "cycle" or clip.get("loop", False), "source": clip["file"]}
    print("CLIP", clip["name"], "frames", a, b, "durée", round(dur, 3), "s, vitesse", round(speed, 3), "m/s")

    # Pose de référence = le T de cgspeed (1re image du BVH). Unity construit l'avatar Humanoid sur la PREMIÈRE image
    # exportée et la prend pour un T : sans cette image, l'avatar d'un clip de marche était bâti sur une pose de marche
    # (bras pendants, jambes écartées, coudes pliés) et tout le reciblage en était faussé. On place donc le T juste
    # avant l'intervalle utile ; Unity saute cette image dans le clip (« tpose_frame » dans mocap_clips.json).
    scene.frame_set(f0)
    rest = {}
    for pb in arm.pose.bones:
        rest[pb.name] = (pb.location.copy(), pb.rotation_mode, pb.rotation_euler.copy(), pb.rotation_quaternion.copy())
    t_frame = a - 1
    for pb in arm.pose.bones:
        loc, mode, eul, quat = rest[pb.name]
        pb.location = loc
        pb.keyframe_insert("location", frame=t_frame)
        if mode == "QUATERNION":
            pb.rotation_quaternion = quat; pb.keyframe_insert("rotation_quaternion", frame=t_frame)
        else:
            pb.rotation_euler = eul; pb.keyframe_insert("rotation_euler", frame=t_frame)
    # interpolation constante sur la clé du T : l'image a-1 vaut le T, l'image a la capture, rien entre les deux
    for fc in act.fcurves:
        for kp in fc.keyframe_points:
            if abs(kp.co.x - t_frame) < 1e-3:
                kp.interpolation = "CONSTANT"
    results[clip["name"]]["tpose_frame"] = True

    # on ne garde que l'intervalle utile (précédé du T), ramené au début
    scene.frame_start, scene.frame_end = t_frame, b
    scene.frame_set(t_frame)
    bpy.ops.object.select_all(action="DESELECT"); arm.select_set(True); bpy.context.view_layer.objects.active = arm
    act.name = clip["name"]
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, clip["name"] + ".fbx"), use_selection=True, object_types={"ARMATURE"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                             add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
                             bake_anim_step=1.0, bake_anim_simplify_factor=0.0, bake_anim_force_startend_keying=True)

json.dump(results, open(os.path.join(OUT, "mocap_clips.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
print("DONE", len(results))
