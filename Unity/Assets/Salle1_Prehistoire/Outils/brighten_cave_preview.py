import bpy, os
root=os.path.abspath(os.path.join(os.path.dirname(__file__),'..','..','..'))
path=os.path.join(root,'Assets','Salle1_Prehistoire','Modeles','prehistoric_cave_environment.blend')
bpy.ops.wm.open_mainfile(filepath=path)
for i in range(4):
    obj=bpy.data.objects.get('Indice gravé '+str(i+1))
    if obj: obj.location.z=5.25
light=bpy.data.lights.new('Lecture de la chambre du rituel','POINT')
light.energy=1200; light.color=(1,.67,.45); light.shadow_soft_size=1.6
obj=bpy.data.objects.new(light.name,light); bpy.context.collection.objects.link(obj); obj.location=(0,2.4,3.3)
bpy.context.scene.world.color=(.13,.09,.07)
bpy.ops.wm.save_as_mainfile(filepath=path)
