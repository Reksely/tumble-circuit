"""Original Circuit Couriers toy assets. Blender 4.5+, no third-party asset input.
Run: Blender --background --python ArtSource/create_assets.py
Blender forward is -Y; exported FBX uses Unity's +Z forward, +Y up.
"""
import bpy, math, os, json
from mathutils import Vector
ROOT='/Volumes/HermesData/Unity/Projects/stumble_game'
OUT=ROOT+'/Assets/Game/Art/Models'
SRC=ROOT+'/ArtSource'
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
for dat in list(bpy.data.materials): bpy.data.materials.remove(dat)

def mat(name, col, metallic=0, rough=.38, emission=0):
    m=bpy.data.materials.new(name); m.diffuse_color=(*col,1); m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF'); p.inputs['Base Color'].default_value=(*col,1)
    p.inputs['Metallic'].default_value=metallic; p.inputs['Roughness'].default_value=rough
    if emission: p.inputs['Emission Color'].default_value=(*col,1); p.inputs['Emission Strength'].default_value=emission
    return m
orange=mat('Courier_Orange',(1,.255,.055)); teal=mat('Courier_Teal',(.025,.68,.66)); dark=mat('Visor_Ink',(.022,.05,.10),.28,.22)
cream=mat('Shell_Cream',(.93,.91,.77)); glow=mat('Signal_Mint',(.24,1,.78),.1,.22,.45); rubber=mat('Sole_Slate',(.07,.12,.17))
pink=mat('Inflatable_Coral',(1,.21,.38)); purple=mat('Inflatable_Indigo',(.27,.17,.62)); gold=mat('Trophy_Gold',(1,.64,.065),.65,.23)
white=mat('Arrow_White',(.96,.985,1)); materials=[orange,teal,dark,cream,glow,rubber,pink,purple,gold,white]

def empty(name,loc=(0,0,0),parent=None):
    ob=bpy.data.objects.new(name,None); bpy.context.collection.objects.link(ob); ob.location=loc; ob.parent=parent; return ob

def finish(ob,name,loc,material,parent,scale=None,bevel=0):
    ob.name=name; ob.location=loc
    if scale: ob.scale=scale; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    ob.data.materials.append(material)
    if bevel:
        mod=ob.modifiers.new('Soft toy edges','BEVEL'); mod.width=bevel; mod.segments=3
        bpy.context.view_layer.objects.active=ob; bpy.ops.object.modifier_apply(modifier=mod.name)
        mod=ob.modifiers.new('Weighted corners','WEIGHTED_NORMAL'); bpy.ops.object.modifier_apply(modifier=mod.name)
    for f in ob.data.polygons: f.use_smooth=True
    if parent: ob.parent=parent
    return ob

def box(name,loc,size,material,parent,bevel=.08):
    bpy.ops.mesh.primitive_cube_add(); return finish(bpy.context.object,name,loc,material,parent,[v/2 for v in size],bevel)
def ball(name,loc,size,material,parent,segments=20,rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments,ring_count=rings); return finish(bpy.context.object,name,loc,material,parent,size)
def cyl(name,loc,radius,depth,material,parent,vertices=32,rot=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=radius,depth=depth)
    ob=finish(bpy.context.object,name,loc,material,parent,bevel=min(.06,depth/5))
    if rot: ob.rotation_euler=rot
    return ob

def mesh(name,verts,faces,material,parent):
    me=bpy.data.meshes.new(name); me.from_pydata(verts,[],faces); me.update()
    ob=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(ob); ob.data.materials.append(material); ob.parent=parent
    return ob

robot=empty('CourierRobot')
body=empty('Body',(0,0,.83),robot)
box('Orange_Torso',(0,0,0),(.63,.4,.60),orange,body,.14)
box('Chest_Panel',(0,-.219,.04),(.35,.05,.28),cream,body,.05)
box('Chest_Signal',(0,-.25,.085),(.20,.025,.055),teal,body,.015)
ball('Status_Light',(.09,-.254,-.04),(.032,.016,.032),glow,body)
box('Courier_Backpack',(0,.27,.02),(.40,.25,.42),teal,body,.07)
box('Backpack_Seal',(0,.405,.02),(.07,.028,.29),cream,body,.01)
head=empty('Head',(0,0,1.35),robot)
box('Head_Shell',(0,0,0),(.74,.49,.49),teal,head,.18)
box('Glass_Visor',(0,-.237,.00),(.58,.105,.30),dark,head,.11)
for x in [-.13,.13]: box('Eye_Left' if x<0 else 'Eye_Right',(x,-.297,.025),(.065,.018,.11),glow,head,.022)
box('Visor_Highlight',(-.16,-.297,.09),(.16,.012,.022),cream,head,.006)
for x in [-.394,.394]: cyl('Ear_Module',(x,0,0),.10,.08,orange,head,24,(0,math.pi/2,0))
cyl('Antenna_Stem',(.19,.07,.32),.024,.19,rubber,head,12)
ball('Antenna_Lamp',(.19,.07,.425),(.065,.065,.065),orange,head,16,8)
for sign,side in [(-1,'Left'),(1,'Right')]:
    arm=empty(side+'Arm',(sign*.40,0,1.03),robot)
    ball(side+'_Shoulder',(0,0,0),(.12,.12,.12),cream,arm)
    box(side+'_Sleeve',(sign*.025,0,-.13),(.19,.22,.30),orange,arm,.08)
    ball(side+'_Glove',(sign*.04,-.025,-.30),(.14,.135,.16),teal,arm)
    leg=empty(side+'Leg',(sign*.18,0,.53),robot)
    box(side+'_Shin',(0,0,-.20),(.23,.25,.35),rubber,leg,.065)
    box(side+'_Boot',(0,-.07,-.39),(.29,.41,.23),cream,leg,.075)
    box(side+'_Sole',(0,-.065,-.495),(.30,.42,.07),teal,leg,.02)

bumper=empty('InflatableBumper')
cyl('Bumper_Base',(0,0,.09),.78,.18,purple,bumper)
cyl('Bumper_Cushion',(0,0,.62),.66,1.00,pink,bumper)
cyl('Bumper_Top',(0,0,1.10),.67,.15,cream,bumper)
cyl('Bumper_Signal',(0,0,1.20),.35,.11,teal,bumper)
for i in range(8):
    angle=i*math.tau/8
    ob=box('Reflective_Stripe_%02d'%i,(math.sin(angle)*.665,math.cos(angle)*.665,.66),(.10,.035,.40),white,bumper,.01)
    ob.rotation_euler[2]=-angle

arch=empty('CheckpointArch')
for sign in [-1,1]:
    box('Foot_Left' if sign<0 else 'Foot_Right',(sign*2.5,0,.13),(1.0,1.1,.26),purple,arch,.09)
    box('Inflatable_Upright_Left' if sign<0 else 'Inflatable_Upright_Right',(sign*2.5,0,1.8),(.48,.65,3.35),teal,arch,.20)
    for z in [.75,1.35,1.95,2.55]: box('Post_Accent',(sign*2.5,-.335,z),(.33,.04,.16),cream,arch,.03)
box('Inflatable_Crossbar',(0,0,3.50),(5.40,.7,.55),orange,arch,.23)
box('Checkpoint_Sign',(0,-.37,3.48),(2.30,.09,.65),purple,arch,.14)
# Three upward chevrons, geometric and language neutral.
for x in [-.70,0,.70]:
    verts=[(x-.23,-.429,3.38),(x-.23,-.429,3.53),(x,-.429,3.69),(x+.23,-.429,3.53),(x+.23,-.429,3.38),(x,-.429,3.54)]
    mesh('Checkpoint_Chevron',verts,[(0,1,2,3,4,5)],white,arch)

cup=empty('HexTrophy')
cyl('Hex_Base',(0,0,.09),.37,.18,purple,cup,6)
cyl('Hex_Gold_Foot',(0,0,.21),.25,.10,gold,cup,6)
cyl('Trophy_Stem',(0,0,.45),.10,.42,gold,cup,12)
cyl('Hex_Medal',(0,0,.89),.37,.15,gold,cup,6,(math.pi/2,0,0))
cyl('Medal_Inset',(0,-.087,.89),.275,.024,orange,cup,6,(math.pi/2,0,0))
# Original lightning/courier flash emblem.
mesh('Courier_Flash',[(-.025,-.106,1.09),(.11,-.106,1.09),(.03,-.106,.93),(.12,-.106,.93),(-.11,-.106,.69),(-.035,-.106,.87),(-.13,-.106,.87)],[(0,1,2,3,4,5,6)],cream,cup)

roots=[robot,bumper,arch,cup]
def descendants(root):
    out=[root]
    for child in root.children: out+=descendants(child)
    return out
stats={}
for root in roots:
    bpy.ops.object.select_all(action='DESELECT')
    objects=descendants(root)
    for ob in objects: ob.select_set(True)
    bpy.context.view_layer.objects.active=root
    bpy.ops.export_scene.fbx(filepath=OUT+'/'+root.name+'.fbx',use_selection=True,object_types={'MESH','EMPTY'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_space_transform=False,add_leaf_bones=False,mesh_smooth_type='FACE',use_mesh_modifiers=True,path_mode='AUTO',bake_anim=False)
    stats[root.name]={'meshes':sum(o.type=='MESH' for o in objects),'triangles':sum(len(p.vertices)-2 for o in objects if o.type=='MESH' for p in o.data.polygons),'fbx':root.name+'.fbx'}
# Art presentation layout only. FBXs above exported at origin.
robot.location=(-1.05,-1.55,0); bumper.location=(1.15,-.8,0); arch.location=(0,2,0); cup.location=(2.8,-.4,0)
# Keep backdrop/cameras separate from runtime assets.
studio=empty('PreviewStudio')
floor=mat('Studio_Backdrop',(.055,.085,.15),0,.80)
box('Stage',(0,0,-.15),(200,200,.2),floor,studio,0)
world=bpy.context.scene.world; world.use_nodes=True; world.node_tree.nodes['Background'].inputs[0].default_value=(.18,.22,.32,1); world.node_tree.nodes['Background'].inputs[1].default_value=.45
for name,loc,power,size in [('Key',(-3,-5,9),1800,7),('Fill',(5,-2,6),1300,6),('Rim',(0,5,7),2200,5)]:
    bpy.ops.object.light_add(type='AREA',location=loc); ob=bpy.context.object; ob.name=name; ob.data.energy=power; ob.data.shape='DISK'; ob.data.size=size; ob.rotation_euler=(Vector((0,0,1))-ob.location).to_track_quat('-Z','Y').to_euler(); ob.parent=studio
bpy.ops.object.camera_add(location=(7,-12,7)); camera=bpy.context.object; camera.name='AssetOverview'; camera.rotation_euler=(Vector((.2,.3,1.6))-camera.location).to_track_quat('-Z','Y').to_euler(); camera.data.type='ORTHO'; camera.data.ortho_scale=9.2; camera.parent=studio
scene=bpy.context.scene; scene.camera=camera; scene.render.engine='CYCLES'; scene.cycles.samples=40; scene.cycles.use_denoising=True; scene.render.resolution_x=1600; scene.render.resolution_y=1200; scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'; scene.render.image_settings.file_format='PNG'; scene.render.filepath=SRC+'/courier_assets_preview.png'
scene.unit_settings.system='METRIC'; scene.unit_settings.scale_length=1
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == 'VIEW_3D':
            area.spaces.active.shading.color_type = 'MATERIAL'
            area.spaces.active.region_3d.view_perspective = 'CAMERA'
bpy.ops.wm.save_as_mainfile(filepath=SRC+'/courier_assets.blend')
with open(SRC+'/asset_manifest.json','w') as f: json.dump({'original':True,'source':'Procedural original meshes, no third-party model inputs','unity_forward':'+Z','unity_up':'+Y','assets':stats},f,indent=2)
bpy.ops.render.render(write_still=True)
print('ASSET_GENERATION_COMPLETE',json.dumps(stats))
