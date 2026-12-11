import bpy
import os

PROJECT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
SRC = os.path.join(PROJECT, "Assets", "Salle1_Prehistoire", "Modeles", "GLB_Source")
OUT = os.path.join(PROJECT, "Assets", "Salle1_Prehistoire", "Modeles", "Prehistoire_Assets_Import.blend")

bpy.ops.wm.read_factory_settings(use_empty=True)
placements = {
    "fireplace.glb": (0.0, 0.0, 0.0),
    "logs.glb": (-2.2, -0.7, 0.15),
    "large_petrified_wood_tree_trunk.glb": (2.6, 1.8, 0.3),
    "tied_bundle_of_dry_firewood_twigs__kindling.glb": (-2.2, 1.7, 0.35),
    "pyrite.glb": (-0.8, 2.3, 0.35),
    "flint_arrowhead.glb": (0.8, 2.3, 0.3),
    "torch_stick.glb": (-1.6, 0.5, 1.15),
}

for filename, position in placements.items():
    path = os.path.join(SRC, filename)
    if not os.path.exists(path):
        continue
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    imported = [o for o in bpy.context.scene.objects if o not in before]
    root = bpy.data.objects.new(os.path.splitext(filename)[0] + "_Sketchfab", None)
    bpy.context.collection.objects.link(root)
    for obj in imported:
        obj.parent = root
    root.location = position

bpy.ops.wm.save_as_mainfile(filepath=OUT)
print('[Desillusion] Blend sauvegardé:', OUT)
