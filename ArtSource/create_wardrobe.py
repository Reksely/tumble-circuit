"""Original modular courier wearables. Blender 4.5; local axes match Head/Body pivots."""
from pathlib import Path
prefix=Path(__file__).with_name('create_assets.py').read_text().split("robot=empty('CourierRobot')")[0]
exec(compile(prefix,str(Path(__file__).with_name('create_assets.py')),'exec'))
# Headwear uses the robot Head pivot, torso items its Body pivot. Blender Z is up.
roots=[]
cap=empty('CaptainCap');roots.append(cap)
cyl('Cap_Band',(0,0,.265),.38,.11,dark,cap)
ball('Cap_Crown',(0,.015,.34),(.40,.29,.18),cream,cap)
box('Cap_Brim',(0,-.28,.27),(.68,.34,.065),teal,cap,.03)
box('Cap_Badge',(0,-.265,.36),(.13,.028,.12),gold,cap,.03)
cyl('Cap_Button',(0,.01,.49),.045,.025,gold,cap,16)

crown=empty('SignalCrown');roots.append(crown)
cyl('Crown_Ring',(0,0,.29),.36,.12,gold,crown,24)
for i in range(5):
    a=i*math.tau/5; x,y=math.sin(a)*.32,math.cos(a)*.25
    ob=box('Crown_Point',(x,y,.42),(.105,.105,.28),gold,crown,.025)
    ball('Crown_Signal',(x,y,.58),(.055,.055,.055),glow,crown,12,8)

phones=empty('OrbitHeadphones');roots.append(phones)
# Arc avoids the face and wraps the top of the head.
for i in range(13):
    a=i*math.pi/12; x=math.cos(a)*.43;z=math.sin(a)*.43+.01
    ob=box('Headband_%02d'%i,(x,.035,z),(.13,.13,.14),purple,phones,.025);ob.rotation_euler[1]=-a
for s in [-1,1]:
    cyl('Ear_Cushion',(s*.42,.015,0),.15,.105,dark,phones,24,(0,math.pi/2,0))
    cyl('Ear_Shell',(s*.485,.015,0),.13,.055,pink,phones,24,(0,math.pi/2,0))
    cyl('Ear_Light',(s*.522,.015,0),.07,.02,glow,phones,20,(0,math.pi/2,0))

parcel=empty('ParcelPack');roots.append(parcel)
box('Parcel_Shell',(0,.34,.015),(.53,.34,.57),cream,parcel,.06)
box('Parcel_Vertical_Seal',(0,.521,.015),(.09,.025,.56),orange,parcel,.01)
box('Parcel_Horizontal_Seal',(0,.521,.02),(.52,.027,.075),orange,parcel,.01)
box('Parcel_Label',(-.14,.538,.14),(.13,.018,.10),teal,parcel,.012)
for s in [-1,1]:box('Parcel_Buckle',(s*.24,.30,-.15),(.07,.12,.12),dark,parcel,.02)

jets=empty('TwinJetPack');roots.append(jets)
box('Jet_Backplate',(0,.28,.04),(.36,.17,.48),dark,jets,.07)
for s in [-1,1]:
    cyl('Jet_Canister',(s*.20,.36,.03),.15,.55,orange,jets,24)
    cyl('Jet_Cap',(s*.20,.36,.32),.155,.09,cream,jets,24)
    cyl('Jet_Nozzle',(s*.20,.36,-.285),.105,.10,dark,jets,24)
    cyl('Jet_Core',(s*.20,.36,-.345),.077,.028,glow,jets,20)
box('Jet_Status',(0,.48,.14),(.10,.03,.16),glow,jets,.025)

def descendants(root):
    return [root]+[o for child in root.children for o in descendants(child)]
stats={}
for root in roots:
    bpy.ops.object.select_all(action='DESELECT')
    for ob in descendants(root):ob.select_set(True)
    bpy.context.view_layer.objects.active=root
    bpy.ops.export_scene.fbx(filepath=OUT+'/'+root.name+'.fbx',use_selection=True,object_types={'MESH','EMPTY'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_space_transform=False,add_leaf_bones=False,mesh_smooth_type='FACE',use_mesh_modifiers=True,bake_anim=False)
    stats[root.name]={'triangles':sum(len(p.vertices)-2 for o in descendants(root) if o.type=='MESH' for p in o.data.polygons)}
# Source-file overview; transforms below do not affect the FBX exports.
for i,root in enumerate(roots):root.location=((i%3-1)*1.5,(i//3)*1.4,0)
bpy.ops.wm.save_as_mainfile(filepath=SRC+'/courier_wardrobe.blend')
Path(SRC+'/wardrobe_manifest.json').write_text(json.dumps(stats,indent=2))
print('WARDROBE_COMPLETE',json.dumps(stats))
