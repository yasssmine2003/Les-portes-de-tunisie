"""
Installe l'extension MPFB2 et les packs de ressources CC0 de MakeHuman dans le Blender portable.
Usage : blender -b --factory-startup -P mpfb_setup.py -- <mpfb.zip> <pack1.zip> [<pack2.zip> ...]
Les packs (peaux, sourcils, cils, cheveux, ressources système) sont décompressés dans le dossier de données
utilisateur de MPFB, là où son opérateur « Load pack » les mettrait.
"""
import bpy, sys, os, zipfile

args = sys.argv[sys.argv.index("--") + 1:]
mpfb_zip, packs = args[0], args[1:]

# 1) l'extension (dépôt local « user_default »)
bpy.ops.extensions.package_install_files(filepath=mpfb_zip, repo="user_default", enable_on_install=True)
bpy.ops.wm.save_userpref()
mod = "bl_ext.user_default.mpfb"
print("MPFB enabled:", mod in bpy.context.preferences.addons)

# 2) les packs, dans <données utilisateur de l'extension>/data
user_home = bpy.utils.extension_path_user(mod, create=True)
data = os.path.join(user_home, "data")
os.makedirs(data, exist_ok=True)
for p in packs:
    with zipfile.ZipFile(p) as z:
        for m in z.infolist():
            # sécurité : pas de chemin absolu ni de remontée
            if m.filename.startswith(("/", "\\")) or ".." in m.filename.replace("\\", "/").split("/"):
                continue
            z.extract(m, data)
    print("pack", os.path.basename(p), "->", data)
print("USER_DATA", data)
