"""Original petal-eared cloud courier. Soft storybook platformer art, no third-party meshes."""
from pathlib import Path
prefix=Path(__file__).with_name('create_assets.py').read_text().split("robot=empty('CourierRobot')")[0]
exec(compile(prefix,'asset_helpers','exec'))
fur=mat('Buddy_Fur',(1,.58,.33),0,.6)
vanilla=mat('Buddy_Vanilla',(1,.92,.77),0,.6)
berry=mat('Buddy_Berry',(.035,.025,.065),0,.5)
blush=mat('Buddy_Blush',(1,.43,.55),0,.65)
leaf=mat('Buddy_Leaf',(.22,.66,.46),0,.6)
robot=empty('CourierBuddy')
body=empty('Body',(0,0,.75),robot)
ball('Pear_Body',(0,0,0),(.40,.32,.53),fur,body,24,16)
ball('Cream_Belly',(0,-.282,-.025),(.25,.065,.30),vanilla,body,24,16)
# A tiny sewn-on flower, part of the character's original courier identity.
for i in range(5):
    a=i*math.tau/5;ball('Belly_Petal',(.055*math.sin(a),-.351,.03+.055*math.cos(a)),(.037,.012,.037),leaf,body,12,8)
ball('Belly_Flower_Center',(0,-.365,.03),(.025,.009,.025),vanilla,body,12,8)
ball('Courier_Backpack',(0,.28,.03),(.25,.16,.30),leaf,body,20,12)
box('Backpack_Seal',(0,.443,.03),(.07,.025,.22),vanilla,body,.012)
head=empty('Head',(0,0,1.30),robot)
ball('Cloud_Head',(0,0,0),(.51,.365,.41),fur,head,28,18)
ball('Cream_Face',(0,-.318,-.015),(.385,.08,.285),vanilla,head,28,18)
for side in [-1,1]:
    ear=ball('EarPetal_Left' if side<0 else 'EarPetal_Right',(side*.30,.02,.35),(.135,.115,.25),leaf,head,20,12);ear.rotation_euler[1]=side*.30
    ball('Eye_Left' if side<0 else 'Eye_Right',(side*.15,-.397,.04),(.045,.022,.074),berry,head,20,12)
    ball('Eye_Glint',(side*.15-.011,-.419,.071),(.014,.008,.020),white,head,12,8)
    ball('Rosy_Cheek',(side*.265,-.383,-.073),(.075,.018,.040),blush,head,20,12)
ball('Button_Nose',(0,-.421,-.015),(.039,.026,.028),fur,head,16,10)
# Small curved smile built as a smooth tube beneath the nose.
curve=bpy.data.curves.new('Smile','CURVE');curve.dimensions='3D';curve.bevel_depth=.009;curve.bevel_resolution=2
spline=curve.splines.new('POLY');spline.points.add(12)
for i,p in enumerate(spline.points):
    t=i/12; p.co=((t-.5)*.13,-.400,-.11-.024*math.sin(t*math.pi),1)
smile=bpy.data.objects.new('Smile',curve);bpy.context.collection.objects.link(smile);smile.parent=head;curve.materials.append(berry)
bpy.context.view_layer.objects.active=smile;smile.select_set(True);bpy.ops.object.convert(target='MESH');smile.select_set(False)
for sign,side in [(-1,'Left'),(1,'Right')]:
    arm=empty(side+'Arm',(sign*.39,0,.95),robot)
    mitten=ball(side+'_Mitten',(sign*.055,-.015,-.12),(.16,.15,.24),fur,arm,20,12);mitten.rotation_euler[1]=-sign*.25
    leg=empty(side+'Leg',(sign*.205,0,.27),robot)
    ball(side+'_Foot',(0,-.085,-.12),(.215,.29,.15),leaf,leg,24,14)
    ball(side+'_Toe_Patch',(0,-.268,-.097),(.13,.075,.08),vanilla,leg,20,12)
objects=[robot]+list(robot.children_recursive)
bpy.ops.object.select_all(action='DESELECT')
for o in objects:o.select_set(True)
bpy.context.view_layer.objects.active=robot
bpy.ops.export_scene.fbx(filepath=OUT+'/CourierBuddy.fbx',use_selection=True,object_types={'MESH','EMPTY'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_space_transform=False,add_leaf_bones=False,mesh_smooth_type='FACE',use_mesh_modifiers=True,bake_anim=False)
# Presentation scene remains editable and is excluded from the FBX.
studio=mat('Buddy_Studio',(.22,.34,.40));box('Floor',(0,0,-.1),(200,200,.18),studio,None,0)
world=bpy.context.scene.world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.5,.65,.8,1);world.node_tree.nodes['Background'].inputs[1].default_value=.35
for name,loc,power,size in [('Key',(-3,-5,7),1200,6),('Fill',(4,-2,4),900,5),('Rim',(0,4,5),1500,4)]:
    bpy.ops.object.light_add(type='AREA',location=loc);ob=bpy.context.object;ob.name=name;ob.data.energy=power;ob.data.shape='DISK';ob.data.size=size;ob.rotation_euler=(Vector((0,0,1))-ob.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(3,-8,3));cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,.95))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=2.8
s=bpy.context.scene;s.camera=cam;s.render.engine='CYCLES';s.cycles.samples=24;s.cycles.use_denoising=True;s.render.resolution_x=1000;s.render.resolution_y=1000;s.render.resolution_percentage=100;s.view_settings.view_transform='AgX';s.render.filepath=SRC+'/buddy_preview.png'
bpy.ops.wm.save_as_mainfile(filepath=SRC+'/courier_buddy.blend');bpy.ops.render.render(write_still=True)
print('BUDDY_COMPLETE')
