import bpy, math, os, random
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Salle1_Prehistoire', 'Modeles', 'FBX_Export')
os.makedirs(OUT, exist_ok=True)
random.seed(17)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)

def mat(name, color, rough=.9):
    m=bpy.data.materials.new(name); m.diffuse_color=(*color,1); m.use_nodes=True
    nodes=m.node_tree.nodes; nodes.clear(); out=nodes.new('ShaderNodeOutputMaterial'); bs=nodes.new('ShaderNodeBsdfPrincipled'); m.node_tree.links.new(bs.outputs['BSDF'],out.inputs['Surface'])
    bs.inputs['Base Color'].default_value=(*color,1); bs.inputs['Roughness'].default_value=rough
    noise=nodes.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value=13; noise.inputs['Detail'].default_value=5
    bump=nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value=.45; bump.inputs['Distance'].default_value=.075
    m.node_tree.links.new(noise.outputs['Fac'],bump.inputs['Height']); m.node_tree.links.new(bump.outputs['Normal'],bs.inputs['Normal'])
    ramp=nodes.new('ShaderNodeValToRGB'); ramp.color_ramp.elements[0].position=.2; ramp.color_ramp.elements[0].color=(*[v*.45 for v in color],1)
    ramp.color_ramp.elements[1].position=.8; ramp.color_ramp.elements[1].color=(*[min(1,v*1.8) for v in color],1)
    m.node_tree.links.new(noise.outputs['Fac'],ramp.inputs['Fac']); m.node_tree.links.new(ramp.outputs['Color'],bs.inputs['Base Color'])
    # Image texture survives FBX export and Unity import (the procedural nodes do not).
    size=256; img=bpy.data.images.new(name.replace(' ','_')+'_albedo',width=size,height=size)
    pixels=[]
    for py in range(size):
        for px in range(size):
            n=.5+.24*math.sin(px*.13+math.sin(py*.052)*3)*math.cos(py*.16)+.12*math.sin(px*.53+py*.37)
            n=max(.18,min(1.0,n)); pixels.extend((color[0]*n*2,color[1]*n*2,color[2]*n*2,1))
    img.pixels[:]=pixels; img.filepath_raw=os.path.join(ROOT,'Assets','Salle1_Prehistoire','Textures',name.replace(' ','_')+'_albedo.png'); img.file_format='PNG'; img.save(); img.pack()
    tex=nodes.new('ShaderNodeTexImage'); tex.image=img; m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    return m
rock=mat('Cave rock textured', (0.075,0.055,0.045)); dark=mat('Wet dark rock',(0.025,0.022,0.02)); sand=mat('Packed cave soil',(0.18,0.12,0.075)); ochre=mat('Mineral ochre',(0.32,0.12,0.035))

def mesh_obj(name, verts, faces, material):
    me=bpy.data.meshes.new(name+'Mesh'); me.from_pydata(verts,[],faces); me.update(); ob=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(ob); ob.data.materials.append(material); return ob

# Open-bottom arch shell, with both walls meeting the floor. The playable space is inside.
verts=[]; faces=[]; rings=36; sides=25
for i in range(rings):
    z=-5.4+i*(10.8/(rings-1)); wob=1+random.uniform(-.045,.045)
    for j in range(sides):
        a=math.pi*j/(sides-1); rx=3.5*wob
        x=rx*math.cos(a)+random.uniform(-.05,.05); y=.04+3.45*math.sin(a)+random.uniform(-.055,.055)
        if j==0 or j==sides-1: y=.04
        verts.append((x,y,z))
for i in range(rings-1):
    for j in range(sides):
        if j==sides-1: continue
        a=i*sides+j; b=i*sides+j+1; c=(i+1)*sides+j+1; d=(i+1)*sides+j; faces.append((d,c,b,a))
cave=mesh_obj('Caverne préhistorique - voûte et parois',verts,faces,rock)
bev=cave.modifiers.new('Bords naturels','BEVEL'); bev.width=.08; bev.segments=2

# Seal the back of the chamber; the previous open end exposed the grey world sky.
back=[(0,1.35,5.43)] + [(3.5*math.cos(math.pi*j/(sides-1)),.04+3.45*math.sin(math.pi*j/(sides-1)),5.43) for j in range(sides)]
back_faces=[(0,j+2,j+1) for j in range(sides-1)]
mesh_obj('Paroi du fond derrière le rituel',back,back_faces,dark)
bpy.ops.mesh.primitive_cube_add(size=1,location=(0,1.8,5.55))
rear=bpy.context.object; rear.name='Fond fermé de la grotte'; rear.scale=(7.1,3.8,.45); rear.data.materials.append(dark)

# Uneven floor with a shallow central path.
verts=[]; faces=[]; nx=17; nz=29
for ix in range(nx):
    x=-3.3+ix*6.6/(nx-1)
    for iz in range(nz):
        z=-5.5+iz*11/(nz-1); y=.04+random.uniform(-.09,.09)+.06*math.sin(z*1.7+x)
        verts.append((x,y,z))
for ix in range(nx-1):
    for iz in range(nz-1):
        a=ix*nz+iz; faces.append((a+1,a+nz+1,a+nz,a))
mesh_obj('Sol rocheux irrégulier',verts,faces,sand)

def cone(name, loc, r, depth, material):
    bpy.ops.mesh.primitive_cone_add(vertices=7, radius1=r, radius2=r*.12, depth=depth, location=loc)
    o=bpy.context.object; o.name=name; o.data.materials.append(material); o.rotation_euler=(random.uniform(-.18,.18),random.uniform(-.18,.18),random.uniform(-.25,.25)); return o
for i in range(24):
    z=random.uniform(-5.1,5.1); x=random.uniform(-3.15,3.15); h=random.uniform(.25,1.05)
    if random.random()<.54: cone('Stalactite naturelle',(x,3.6-h/2,z),random.uniform(.10,.28),h,dark)
    else: cone('Stalagmite naturelle',(x,.18+h/2,z),random.uniform(.12,.32),h,rock)

# Entrance arch and ritual platform as readable spatial landmarks.
bpy.ops.mesh.primitive_cylinder_add(vertices=14,radius=1.15,depth=.1,location=(0,.1,2.1)); dais=bpy.context.object; dais.name='Dais du cauchemar'; dais.data.materials.append(dark)

# Mineral veins as small emissive-ish ochre rocks.
for i in range(18):
    z=random.uniform(-4.5,4.5); side=random.choice([-1,1]); bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=random.uniform(.06,.16),location=(side*3.35,random.uniform(.5,2.8),z)); o=bpy.context.object; o.name='Veine minérale'; o.data.materials.append(ochre)

# Thick strata and boulders hide the simple tunnel silhouette and create alcoves.
for i in range(85):
    z=random.uniform(-5.3,5.3); side=random.choice((-1,1)); x=side*random.uniform(3.0,3.8)
    y=random.uniform(.1,3.5)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=(x,y,z))
    o=bpy.context.object; o.name='Strate rocheuse / alcôve'; o.scale=(random.uniform(.35,.9),random.uniform(.25,.8),random.uniform(.35,1.1)); o.rotation_euler=(random.random(),random.random(),random.random()); o.data.materials.append(dark if i%4==0 else rock)
for i in range(65):
    x=random.uniform(-3.1,3.1); z=random.uniform(-5.1,5.1)
    if abs(x)<1.1 and -3.8<z<3.6: continue
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=(x,.07,z))
    o=bpy.context.object; o.name='Éboulis au sol'; o.scale=(random.uniform(.08,.38),random.uniform(.04,.18),random.uniform(.1,.45)); o.data.materials.append(rock)

# Import the actual textured objects previously downloaded for this project.
source=os.path.join(ROOT,'Assets','Salle1_Prehistoire','Modeles','GLB_Source')
props=[('fireplace.glb',(0,.05,-.4),1.5,'Foyer central'),('logs.glb',(-2,.1,-1.3),.85,'Réserve de bois'),('large_petrified_wood_tree_trunk.glb',(2.55,.2,1.1),1.7,'Tronc pétrifié'),('tied_bundle_of_dry_firewood_twigs__kindling.glb',(-1.9,.15,1.6),.75,'Petit bois'),('pyrite.glb',(-1,.35,2.15),.3,'Pyrite'),('flint_arrowhead.glb',(1,.35,2.15),.3,'Silex'),('torch_stick.glb',(-2.6,1.2,-2.4),.9,'Torche')]
for filename,location,target,name in props:
    path=os.path.join(source,filename)
    if not os.path.exists(path): print('MISSING',path); continue
    before=set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    imported=[o for o in bpy.data.objects if o not in before]
    meshes=[o for o in imported if o.type=='MESH']
    if not meshes: continue
    bpy.context.view_layer.update()
    corners=[o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
    lo=Vector([min(v[k] for v in corners) for k in range(3)]); hi=Vector([max(v[k] for v in corners) for k in range(3)])
    centre=(lo+hi)*.5; factor=target/max((hi-lo)) if max((hi-lo))>0 else 1
    anchor=bpy.data.objects.new(name,None); bpy.context.collection.objects.link(anchor)
    for o in imported:
        if o.parent not in imported:
            world=o.matrix_world.copy(); o.parent=anchor; o.matrix_world=world
    anchor.matrix_world=__import__('mathutils').Matrix.Translation(Vector(location)) @ __import__('mathutils').Matrix.Scale(factor,4) @ __import__('mathutils').Matrix.Translation(-centre)
    print('IMPORTED',filename,len(meshes))

# No lettering in the world: repeated ochre marks supply the visual puzzle hint.
for i,x in enumerate((-.8,0,.8)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=.22,location=(x,.4,2.8)); o=bpy.context.object; o.name='Pierre du rituel '+str(i+1); o.data.materials.append(ochre)
for i,x in enumerate((-.35,-.12,.12,.35)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=.055,location=(x,1.35,5.25)); o=bpy.context.object; o.name='Indice gravé '+str(i+1); o.data.materials.append(ochre)

def point(name,location,color,power,radius):
    data=bpy.data.lights.new(name,'POINT'); data.energy=power; data.color=color; data.shadow_soft_size=radius
    obj=bpy.data.objects.new(name,data); bpy.context.collection.objects.link(obj); obj.location=location
point('Feu vacillant',(0,1.25,-.4),(1,.31,.08),450,.5)
point('Reflet minéral',(-2,1.8,2.6),(.6,.13,.06),85,1)
point('Lecture de la chambre du rituel',(0,2.7,3.25),(1,.58,.34),650,1.4)
point('Éveil rouge - désactivé au départ',(0,2.0,4.3),(.8,.015,.008),0,1)
world=bpy.context.scene.world; world.color=(.025,.018,.014)
bpy.ops.object.camera_add(location=(0,1.65,.9)); camera=bpy.context.object; camera.name='Vue joueur - chambre du rituel'; camera.rotation_euler=(Vector((0,1.55,4.7))-camera.location).to_track_quat('-Z','Y').to_euler(); bpy.context.scene.camera=camera
bpy.context.scene.render.engine='BLENDER_EEVEE'

for ob in bpy.context.scene.objects: ob.select_set(True)
bpy.context.view_layer.objects.active=cave
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT,'Assets','Salle1_Prehistoire','Modeles','prehistoric_cave_environment.blend'))
print('PREHISTORIC CAVE BLEND SAVED; export the environment shell separately')
