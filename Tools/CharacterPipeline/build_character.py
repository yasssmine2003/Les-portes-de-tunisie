"""
Construit un personnage réaliste avec MPFB2 (MakeHuman, CC0) à partir d'une fiche JSON, puis l'exporte pour Unity.

Usage : blender -b -P build_character.py -- <fiche.json> <dossier_sortie> [--render]

La fiche décrit : phénotype (sexe, âge, musculature, corpulence, taille, origines), retouches du visage (cibles
MakeHuman : nez, menton, asymétries…), peau, yeux, sourcils, cils, dents, cheveux, et les vêtements construits par
garments.py. Le squelette est « mixamo_unity » (noms d'os Mixamo) : les animations Mixamo s'y appliquent directement
et Unity le reconnaît comme Humanoid.

Sorties : <nom>.fbx (maillages + squelette, sans animation), <nom>_textures/ (toutes les images utilisées),
<nom>_materials.json (pour chaque matériau : textures et réglages, lu par l'importeur Unity), rendus de contrôle.
"""
import bpy, sys, os, json, shutil, math, importlib
import numpy as np

ARGS = sys.argv[sys.argv.index("--") + 1:]
SHEET, OUT = ARGS[0], ARGS[1]
RENDER = "--render" in ARGS
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.exportservice import ExportService
from bl_ext.user_default.mpfb.services.objectservice import ObjectService

sheet = json.load(open(SHEET, encoding="utf-8"))
NAME = sheet["name"]
os.makedirs(OUT, exist_ok=True)

# ------------------------------------------------------------------ scène vide
for o in list(bpy.data.objects):
    bpy.data.objects.remove(o, do_unlink=True)
for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.images, bpy.data.armatures):
    for d in list(coll):
        if d.users == 0:
            coll.remove(d)

# ------------------------------------------------------------------ le corps
info = HumanService._create_default_human_info_dict()
info["name"] = NAME
info["phenotype"] = sheet["phenotype"]
info["targets"] = [{"target": k, "value": v} for k, v in sheet.get("targets", {}).items()]
for part in ("eyes", "eyebrows", "eyelashes", "teeth", "tongue", "hair"):
    info[part] = sheet.get(part, "")
info["skin_mhmat"] = sheet["skin"]
info["skin_material_type"] = "MAKESKIN"     # images simples : transposables telles quelles dans Unity
info["eyes_material_type"] = "MAKESKIN"
info["rig"] = "mixamo_unity"
info["alternative_materials"] = {}

settings = HumanService.get_default_deserialization_settings()
settings["subdiv_levels"] = 0                # maillage de jeu (≈ 13 k quads), pas de subdivision
settings["load_clothes"] = False
HumanService.deserialize_from_dict(info, settings)

basemesh = next(o for o in bpy.data.objects if o.type == "MESH" and ObjectService.object_is_basemesh(o))
rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
print("BASEMESH", basemesh.name, "RIG", rig.name, "bones", len(rig.data.bones))

# ------------------------------------------------------------------ teint de la peau (texture du corps teintée)
import numpy as np
def _body_images(ob):
    for slot in ob.material_slots:
        if slot.material and slot.material.use_nodes:
            for n in slot.material.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image is not None:
                    yield n
tint = sheet.get("skin_tint")
if tint:
    for n in _body_images(basemesh):
        if "diffuse" not in (n.label or n.name).lower():
            continue
        img = n.image
        w, h = img.size
        px = np.empty(w * h * 4, dtype=np.float32); img.pixels.foreach_get(px)
        px = px.reshape(h, w, 4)
        # teinte appliquée en luminance conservée en partie : la peau garde ses détails (pores, veines, rougeurs)
        lum = px[..., :3].mean(axis=2, keepdims=True)
        tinted = px[..., :3] * np.array(tint[:3])[None, None] * (1 - tint[3]) + lum * np.array(tint[:3])[None, None] * tint[3] * 1.15
        px[..., :3] = np.clip(tinted, 0, 1)
        new = bpy.data.images.new(NAME + "_skin_diffuse", w, h, alpha=True)
        new.pixels.foreach_set(px.ravel())
        os.makedirs(os.path.join(OUT, NAME + "_textures"), exist_ok=True)
        new.filepath_raw = os.path.join(OUT, NAME + "_textures", NAME + "_skin_diffuse.png"); new.file_format = "PNG"; new.save()
        n.image = new
        print("skin tinted", w, h)
        if sheet.get("beard"):
            import skin; importlib.reload(skin)
            skin.beard(basemesh, rig, new, **sheet["beard"])
        if sheet.get("scalp"):
            import skin; importlib.reload(skin)
            skin.scalp(basemesh, rig, new, **sheet["scalp"])
            new.save()
    import skin; importlib.reload(skin)
    skin.pores(os.path.join(OUT, NAME + "_textures", NAME + "_skin_detail_normal.png"))

# yeux : iris un peu assombri et désaturé (le « brown » de MakeHuman tire sur le rouge)
eye_tint = sheet.get("eye_tint")
if eye_tint:
    for ob in bpy.data.objects:
        eyes_stem = os.path.splitext(sheet.get("eyes", "x"))[0].lower()
        if ob.type == "MESH" and eyes_stem in ob.name.lower():
            for n in _body_images(ob):
                img = n.image; w, h = img.size
                px = np.empty(w * h * 4, dtype=np.float32); img.pixels.foreach_get(px); px = px.reshape(h, w, 4)
                lum = px[..., :3].mean(axis=2, keepdims=True)
                sat = lum + (px[..., :3] - lum) * eye_tint[3]
                px[..., :3] = np.clip(sat * np.array(eye_tint[:3])[None, None], 0, 1)
                new = bpy.data.images.new(NAME + "_eye", w, h, alpha=True); new.pixels.foreach_set(px.ravel())
                new.filepath_raw = os.path.join(OUT, NAME + "_textures", NAME + "_eye.png"); new.file_format = "PNG"; new.save()
                n.image = new

# ------------------------------------------------------------------ vêtements (module dédié)
if sheet.get("garments"):
    import garments
    importlib.reload(garments)
    garments.build(sheet["garments"], basemesh, rig, OUT, NAME)

# ------------------------------------------------------------------ copie d'export : modificateurs cuits, aides supprimées
bpy.ops.object.select_all(action="DESELECT")
export_root = ExportService.create_character_copy(rig, name_suffix="_x")
export_base = next(o for o in export_root.children if o.type == "MESH" and ObjectService.object_is_basemesh(o))
ExportService.bake_modifiers_remove_helpers(export_base, bake_masks=True, bake_subdiv=False, remove_helpers=True, also_proxy=True)
# les retouches de morphologie (cibles MakeHuman) sont figées dans le maillage : Unity n'importe pas de blendshapes
for o in [export_base] + [c for c in export_root.children_recursive if c.type == "MESH"]:
    if o.data.shape_keys:
        n_keys = len(o.data.shape_keys.key_blocks)
        with bpy.context.temp_override(object=o, active_object=o, selected_objects=[o], selected_editable_objects=[o]):
            bpy.ops.object.shape_key_remove(all=True, apply_mix=True)
        print("SHAPEKEYS applied", o.name, n_keys)
if sheet.get("garments"):
    import garments
    garment_copies = [o for o in export_root.children_recursive if o.type == "MESH" and any(o.name.startswith(g) for g in
                      ("Chemise", "Manche", "Sarouel", "Gilet", "Ceinture", "Balgha", "Jebba", "Gandoura"))]
    # tenues régionales : la peau du cou et de la tête n'est jamais retirée (le bord d'un col ou d'un chèche y ferait des trous)
    z_max = (rig.matrix_world @ rig.data.bones["mixamorig:Neck"].head_local).z if sheet["garments"].get("outfit") in ("medina", "sahara") else None
    print("CULL body vertices", garments.cull_body(export_base, garment_copies, z_max=z_max))
for o in export_root.children_recursive:
    if o.type == "MESH" and o is not export_base:
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers):
            if m.type != "ARMATURE":
                try:
                    bpy.ops.object.modifier_apply(modifier=m.name)
                except Exception as e:
                    print("modifier", o.name, m.name, e)

# ------------------------------------------------------------------ textures et matériaux pour Unity
tex_dir = os.path.join(OUT, NAME + "_textures")
os.makedirs(tex_dir, exist_ok=True)
manifest = {}
for o in [export_root] + list(export_root.children_recursive):
    if o.type != "MESH":
        continue
    for slot in o.material_slots:
        mat = slot.material
        if mat is None or mat.name in manifest:
            continue
        entry = {"object": o.name, "textures": {}, "values": {}}
        if mat.use_nodes:
            for n in mat.node_tree.nodes:
                if n.type == "TEX_IMAGE" and n.image is not None:
                    src = bpy.path.abspath(n.image.filepath)
                    if not os.path.exists(src):
                        if n.image.packed_file is None:
                            continue
                        src = os.path.join(tex_dir, n.image.name + ".png")
                        n.image.filepath_raw = src
                        n.image.save()
                    dst = os.path.join(tex_dir, os.path.basename(src))
                    if os.path.abspath(src) != os.path.abspath(dst):
                        shutil.copyfile(src, dst)
                    # rôle déduit du nom du nœud MakeSkin (diffuseTexture, normalmapTexture, …) ou de l'image
                    role = (n.label or n.name or os.path.basename(src)).lower()
                    if "diffuse" in role: role = "albedo"
                    elif "normal" in role: role = "normal"
                    elif "spec" in role: role = "spec"
                    entry["textures"][role] = os.path.basename(dst)
                    if role == "spec":
                        # carte spéculaire MakeHuman → lissé (A) d'une carte metallic-smoothness Unity
                        im = bpy.data.images.load(dst); w, h = im.size
                        px = np.empty(w * h * 4, dtype=np.float32); im.pixels.foreach_get(px); px = px.reshape(h, w, 4)
                        g = px[..., :3].mean(axis=2)
                        out = np.zeros_like(px); out[..., 3] = np.clip(0.28 + 0.5 * g, 0, 1)
                        ms = bpy.data.images.new(mat.name + "_ms", w, h, alpha=True); ms.colorspace_settings.name = "Non-Color"
                        ms.pixels.foreach_set(out.ravel())
                        msp = os.path.join(tex_dir, mat.name.replace(".", "_") + "_ms.png"); ms.filepath_raw = msp; ms.file_format = "PNG"; ms.save()
                        entry["textures"]["ms"] = os.path.basename(msp)
                elif n.type == "BSDF_PRINCIPLED":
                    for k in ("Base Color", "Roughness", "Metallic", "Alpha"):
                        v = n.inputs[k].default_value
                        entry["values"][k] = list(v) if hasattr(v, "__len__") else float(v)
        for k in ("garment_color", "garment_roughness", "garment_kind"):
            if k in mat:
                entry["values"][k] = mat[k] if not hasattr(mat[k], "to_list") else mat[k].to_list()
        manifest[mat.name] = entry
for k, e in manifest.items():
    if k.endswith(".body"):
        e["textures"]["detail_normal"] = NAME + "_skin_detail_normal.png"; e["values"]["detail_tiling"] = 45
json.dump(manifest, open(os.path.join(OUT, NAME + "_materials.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)

# ------------------------------------------------------------------ export FBX (Unity : Y haut, -Z avant)
bpy.ops.object.select_all(action="DESELECT")
export_root.select_set(True)
for o in export_root.children_recursive:
    o.select_set(True)
bpy.context.view_layer.objects.active = export_root
bpy.ops.export_scene.fbx(
    filepath=os.path.join(OUT, NAME + ".fbx"), use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
    use_armature_deform_only=True, add_leaf_bones=False, bake_anim=False, mesh_smooth_type="FACE",
    use_tspace=True, path_mode="STRIP", embed_textures=False)

tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in export_root.children_recursive if o.type == "MESH")
print("EXPORT", NAME, "triangles", tris, "materials", len(manifest))

# ------------------------------------------------------------------ rendus de contrôle (Eevee)
if RENDER:
    import render_preview
    importlib.reload(render_preview)
    # on photographie ce qui part dans Unity : la copie d'export, pas les objets de travail
    for o in bpy.data.objects:
        if o.type in ("MESH", "ARMATURE"):
            o.hide_render = not (o is export_root or o in export_root.children_recursive)
    render_preview.render(export_root, OUT, NAME)
