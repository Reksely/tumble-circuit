import bpy,math
from pathlib import Path
from mathutils import Vector
root=Path('/Volumes/HermesData/Unity/Projects/stumble_game')
source=(root/'ArtSource/create_assets.py').read_text()
exec(compile(source.split("robot=empty('CourierRobot')")[0],'helpers','exec'))
robot_code="robot=empty('CourierRobot')"+source.split("robot=empty('CourierRobot')")[1].split("bumper=empty")[0]
wardrobe=(root/'ArtSource/create_wardrobe.py').read_text().split('roots=[]')[1].split('def descendants')[0]
for variant_index,item in enumerate(['CaptainCap','SignalCrown','OrbitHeadphones','ParcelPack','TwinJetPack']):
    exec(robot_code);roots=[];exec(wardrobe)
    chosen=next(r for r in roots if r.name.split('.')[0]==item)
    for r in roots:
        if r==chosen:continue
        for child in list(r.children_recursive):bpy.data.objects.remove(child,do_unlink=True)
        bpy.data.objects.remove(r,do_unlink=True)
    chosen.parent=head if variant_index<3 else body;chosen.location=(0,0,0)
    for child in list(robot.children_recursive):
        if (variant_index<3 and child.name.startswith('Antenna_')) or (variant_index>=3 and (child.name.startswith('Courier_Backpack') or child.name.startswith('Backpack_Seal'))):child.hide_render=True
    robot.location=((variant_index-2)*1.4,0,0)
    if variant_index>=3:robot.rotation_euler[2]=math.pi
floor=mat('Wardrobe_Studio',(.08,.15,.22));box('Studio',(0,0,-.18),(200,200,.3),floor,None,0)
world=bpy.context.scene.world;world.use_nodes=True;world.node_tree.nodes['Background'].inputs[0].default_value=(.3,.4,.55,1);world.node_tree.nodes['Background'].inputs[1].default_value=.35
for name,loc,power,size in [('Key',(-3,-5,8),1700,7),('Fill',(5,-1,5),1200,6),('Rim',(0,4,6),2000,5)]:
    bpy.ops.object.light_add(type='AREA',location=loc);ob=bpy.context.object;ob.name=name;ob.data.energy=power;ob.data.shape='DISK';ob.data.size=size;ob.rotation_euler=(Vector((0,0,1))-ob.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(3,-14,6));cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,.9))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=8.7
s=bpy.context.scene;s.camera=cam;s.render.engine='CYCLES';s.cycles.samples=24;s.cycles.use_denoising=True;s.render.resolution_x=1600;s.render.resolution_y=800;s.render.resolution_percentage=100;s.view_settings.view_transform='AgX';s.render.filepath=str(root/'ArtSource/wardrobe_preview.png');bpy.ops.render.render(write_still=True)
