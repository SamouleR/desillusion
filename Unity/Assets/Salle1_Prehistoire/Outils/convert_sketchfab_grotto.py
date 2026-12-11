import bpy, os
root=os.path.abspath(os.path.join(os.path.dirname(__file__),'..','..','..'))
base=os.path.join(root,'Assets','Salle1_Prehistoire','Modeles','Sketchfab_Grotto')
obj=os.path.join(base,'source','unpacked','GRUTA_BASE.OBJ')
tex=os.path.join(base,'textures')
out=os.path.join(base,'Grotto_Cavern_Cave.fbx')
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
bpy.ops.wm.obj_import(filepath=obj)
mesh=bpy.context.selected_objects[0]; mesh.name='Sketchfab Grotto - pixol3d'
material=bpy.data.materials.new('Grotto Cave PBR'); material.use_nodes=True
nodes=material.node_tree.nodes; nodes.clear(); bs=nodes.new('ShaderNodeBsdfPrincipled'); output=nodes.new('ShaderNodeOutputMaterial'); material.node_tree.links.new(bs.outputs['BSDF'],output.inputs['Surface'])
def image_node(filename,color_space='sRGB'):
    n=nodes.new('ShaderNodeTexImage'); n.image=bpy.data.images.load(os.path.join(tex,filename)); n.image.colorspace_settings.name=color_space; n.image.pack(); return n
base_color=image_node('GRUTA_BASE_defaultMat_BaseColor.png')
normal=image_node('GRUTA_BASE_defaultMat_Normal.png','Non-Color')
rough=image_node('GRUTA_BASE_defaultMat_Roughness.png','Non-Color')
nm=nodes.new('ShaderNodeNormalMap')
material.node_tree.links.new(base_color.outputs['Color'],bs.inputs['Base Color'])
material.node_tree.links.new(normal.outputs['Color'],nm.inputs['Color']); material.node_tree.links.new(nm.outputs['Normal'],bs.inputs['Normal'])
material.node_tree.links.new(rough.outputs['Color'],bs.inputs['Roughness'])
mesh.data.materials.clear(); mesh.data.materials.append(material)
# The scan is 8.17 m long and 2.41 m high in Blender Z-up coordinates.
# FBX converts Blender Z-up to Unity Y-up while preserving the original metres.
bpy.ops.export_scene.fbx(filepath=out,use_selection=True,object_types={'MESH'},path_mode='COPY',embed_textures=True,apply_scale_options='FBX_SCALE_ALL')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(base,'Grotto_Cavern_Cave.blend'))
print('GROTTO_EXPORT',out,tuple(round(x,2) for x in mesh.dimensions))
