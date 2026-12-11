import bpy, os

root = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
blend = os.path.join(root, 'Assets', 'Salle1_Prehistoire', 'Modeles', 'prehistoric_cave_environment.blend')
out = os.path.join(root, 'Assets', 'Salle1_Prehistoire', 'Modeles', 'FBX_Export', 'prehistoric_cave_environment.fbx')
bpy.ops.wm.open_mainfile(filepath=blend)
props = {'Foyer central', 'Réserve de bois', 'Tronc pétrifié', 'Petit bois', 'Pyrite', 'Silex', 'Torche'}
bpy.ops.object.select_all(action='DESELECT')
count = 0
for obj in bpy.context.scene.objects:
    ancestor = obj
    while ancestor is not None and ancestor.name not in props:
        ancestor = ancestor.parent
    if obj.type == 'MESH' and ancestor is None:
        obj.select_set(True)
        count += 1
bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'MESH'}, path_mode='COPY', embed_textures=True, apply_scale_options='FBX_SCALE_ALL')
print('EXPORTED_ENVIRONMENT_OBJECTS', count)
