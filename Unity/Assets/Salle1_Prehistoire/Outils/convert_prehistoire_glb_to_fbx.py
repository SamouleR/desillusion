import bpy
import os
import sys

PROJECT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
SRC = os.path.join(PROJECT, "Assets", "Salle1_Prehistoire", "Modeles", "GLB_Source")
OUT = os.path.join(PROJECT, "Assets", "Salle1_Prehistoire", "Modeles", "FBX_Export")
TEX = os.path.join(PROJECT, "Assets", "Salle1_Prehistoire", "Textures")
os.makedirs(OUT, exist_ok=True)
os.makedirs(TEX, exist_ok=True)

files = [f for f in os.listdir(SRC) if f.lower().endswith(('.glb', '.gltf'))]
files.sort()

def safe_name(value):
    return ''.join(ch if ch.isalnum() or ch in '._-' else '_' for ch in value)

for filename in files:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    source = os.path.join(SRC, filename)
    base = safe_name(os.path.splitext(filename)[0])
    print('[Desillusion] Import GLB:', filename)
    bpy.ops.import_scene.gltf(filepath=source)

    # Save embedded GLB images as ordinary files so Unity receives a visible texture folder.
    for image in list(bpy.data.images):
        if image.name in {'Render Result', 'Viewer Node'}:
            continue
        try:
            if image.packed_file or not image.filepath:
                image.filepath_raw = os.path.join(TEX, safe_name(base + '_' + image.name) + '.png')
                image.file_format = 'PNG'
                image.save()
            elif os.path.exists(bpy.path.abspath(image.filepath)):
                target = os.path.join(TEX, safe_name(base + '_' + os.path.basename(image.filepath)))
                if os.path.abspath(image.filepath) != os.path.abspath(target):
                    import shutil
                    shutil.copy2(bpy.path.abspath(image.filepath), target)
        except Exception as exc:
            print('[Desillusion] Texture export warning:', image.name, exc)

    for obj in bpy.context.scene.objects:
        obj.select_set(obj.type in {'MESH', 'ARMATURE', 'EMPTY'})
    bpy.context.view_layer.objects.active = next((o for o in bpy.context.selected_objects if o.type == 'MESH'), None)
    target = os.path.join(OUT, base + '.fbx')
    bpy.ops.export_scene.fbx(
        filepath=target,
        use_selection=True,
        object_types={'MESH', 'ARMATURE', 'EMPTY'},
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        path_mode='COPY',
        embed_textures=True,
        bake_space_transform=False,
        add_leaf_bones=False,
        use_mesh_modifiers=True,
        use_custom_props=False,
    )
    print('[Desillusion] Export FBX:', target)

print('[Desillusion] Conversion terminée:', len(files), 'modèles')
