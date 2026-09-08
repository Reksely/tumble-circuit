"""Blender-authored garden scene sets, exported as material-batched static meshes.
Coordinates are authored against the existing course collision layouts in metres.
"""
from pathlib import Path
prefix=Path(__file__).with_name('create_assets.py').read_text().split("robot=empty('CourierRobot')")[0]
exec(compile(prefix,'asset_helpers','exec'))
import random
pink=mat('Garden_Rose',(1,.43,.61),0,.65)
grass=mat('Garden_Mint',(.28,.73,.47),0,.7)
lime=mat('Garden_Lime',(.61,.82,.25),0,.7)
soil=mat('Garden_Biscuit',(.69,.41,.23),0,.8)
icing=mat('Garden_Vanilla',(1,.88,.67),0,.65)
lilac=mat('Garden_Lilac',(.59,.39,.85),0,.65)
sky=mat('Garden_Sky',(.35,.67,.94),0,.55)
peach=mat('Garden_Peach',(1,.57,.28),0,.65)
cloud=mat('Garden_Cloud',(.9,.96,1),0,.8)
wood=mat('Garden_Wood',(.43,.24,.17),0,.75)

def point(x,y,z):return (x,-z,y)
def block(name,pos,size,material,parent,bevel=.12):return box(name,point(*pos),(size[0],size[2],size[1]),material,parent,bevel)
def puff(name,pos,size,material,parent):return ball(name,point(*pos),(size[0]/2,size[2]/2,size[1]/2),material,parent,20,12)
def tube(name,points,radius,material,parent):
    curve=bpy.data.curves.new(name,'CURVE');curve.dimensions='3D';curve.bevel_depth=radius;curve.bevel_resolution=3;curve.resolution_u=16
    spline=curve.splines.new('BEZIER');spline.bezier_points.add(len(points)-1)
    for p,pos in zip(spline.bezier_points,points):p.co=point(*pos);p.handle_left_type='AUTO';p.handle_right_type='AUTO'
    ob=bpy.data.objects.new(name,curve);bpy.context.collection.objects.link(ob);ob.parent=parent;curve.materials.append(material)
    bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob;bpy.ops.object.convert(target='MESH');return ob

def flower(parent,x,y,z,size,material):
    tube('Curved flower stem',[(x,y,z),(x+.1*size,y+.5*size,z),(x,y+size,z)],.045*size,grass,parent)
    for j in range(5):
        a=j*math.tau/5;puff('Sculpted petal',(x+math.sin(a)*.25*size,y+size+math.cos(a)*.25*size,z),(.39*size,.39*size,.20*size),material,parent)
    puff('Flower button',(x,y+size,z-.09*size),(.24*size,.24*size,.14*size),icing,parent)
    leaf=puff('Stem leaf',(x+.17*size,y+.40*size,z),(.38*size,.13*size,.22*size),grass,parent);leaf.rotation_euler[1]=-.4

def tree(parent,x,y,z,size,material):
    tube('Soft branching trunk',[(x,y,z),(x-.1*size,y+.6*size,z),(x+.12*size,y+1.15*size,z)],.13*size,wood,parent)
    for j in range(3):puff('Rounded tree crown',(x+(j-1)*size*.35,y+size*(1.2+(j%2)*.3),z),(.95*size,1.15*size,.9*size),material,parent)
    for j in [-1,1]:puff('Candy fruit',(x+j*.40*size,y+size*1.12,z-.36*size),(.2*size,.24*size,.2*size),peach,parent)

def island(parent,x,y,z,radius,material):
    puff('Sculpted floating earth',(x,y-.72,z),(radius*2,1.8,radius*1.65),soil,parent)
    puff('Meadow cap',(x,y-.02,z),(radius*2.05,.50,radius*1.7),material,parent)
    for j in range(6):
        a=j*math.tau/6;puff('Cloud foundation',(x+math.sin(a)*radius*.64,y-1.4,z+math.cos(a)*radius*.45),(radius*.8,1.2,radius*.65),cloud,parent)

def deck(parent,x,z,width,length,material):
    block('Sculpted course foundation',(x,-.62,z),(width+.35,1.0,length+.35),soil,parent,.25)
    block('Icing edge',(x,-.32,z),(width+.23,.20,length+.23),icing,parent,.09)
    block('Walkable meadow',(x,-.12,z),(width,.30,length),material,parent,.055)
    # Small scallops are below the collision surface and soften the slab silhouette.
    for side in [-1,1]:
        for j in range(max(2,int(length/4))):
            zz=z-length/2+2+j*4
            puff('Edge scallop',(x+side*(width/2-.1),-.55,zz),(.8,.65,2.4),icing,parent)

def gate(parent,z,title,material):
    for side in [-1,1]:
        tube('Puffy gate post',[(side*6.7,0,z),(side*6.7,3,z),(side*6.5,5.4,z)],.26,material,parent)
        puff('Gate cloud foot',(side*6.7,.1,z),(.95,.45,.9),cloud,parent)
        flower(parent,side*6.7,4.4,z-.15,.85,pink if side<0 else peach)
    block('Soft gate header',(0,5.5,z),(13.8,1.1,.58),icing,parent,.23)
    # Text remains localized, dynamic Unity text over the cream front face.
    for side in [-1,1]:puff('Gate gumdrop',(side*5.9,5.5,z-.34),(.4,.4,.18),material,parent)

def scenery(parent,seed=3,length=150):
    rng=random.Random(seed)
    for j in range(12):
        side=-1 if j%2==0 else 1;x=side*(16+rng.random()*12);z=j*length/12
        y=-3+rng.random()*2;r=3+rng.random()*2
        island(parent,x,y,z,r,grass if j%3 else lilac);tree(parent,x,y+.15,z,1.6+rng.random(),pink if j%2 else grass)
        for f in [-1,1]:flower(parent,x+f*r*.6,y+.16,z-r*.35,.9+rng.random()*.3,peach if f<0 else lilac)
    for j in range(9):
        x=(-1 if j%2 else 1)*(32+j%3*4);z=j*length/9
        puff('Cloud sea',(x,-8,z),(12,3,9),cloud,parent)

race=empty('GardenRaceSet')
for z,w,l in [(15,14,50),(63,14,40),(117,14,62)]:deck(race,0,z,w,l,grass)
for j,z in enumerate([3,48,93,142]):gate(race,z,'',grass if j%2 else sky)
for z in range(12,138,12):
    for side in [-1,1]:flower(race,side*7.8,-.15,z,.70,peach if z%24 else pink)
scenery(race)

hop=empty('CloudHopSet')
deck(hop,0,3,14,26,sky)
for j in range(7):deck(hop,0,25+j*16,12-j%3,13,sky if j%2 else lilac)
deck(hop,0,139,14,16,sky)
for j,z in enumerate([3,52,100,142]):gate(hop,z,'',lilac)
scenery(hop,7)

lobby=empty('MeadowLobby')
island(lobby,2.3,-.25,0,4.8,grass)
for r,m in [(4.5,pink),(4.85,peach),(5.2,sky)]:
    tube('Pastel arch',[(2.3+math.cos(i*math.pi/16)*r,-.1+math.sin(i*math.pi/16)*r,4) for i in range(17)],.14,m,lobby)
for j in range(7):
    x=-13+j*5;z=14+j%3*5;y=-3+j%3
    island(lobby,x,y,z,3+j%2,lime if j%2 else lilac);tree(lobby,x,y+.15,z,1.8,pink if j%2 else grass)
for x,z,m in [(-.8,.4,pink),(5.1,.8,peach),(4.7,-1.6,lilac)]:flower(lobby,x,-.04,z,.8,m)

roots=[race,hop,lobby];stats={}
# Save the editable source before merging export copies; every petal and curve stays editable.
for r in roots:
    meshes=[o for o in r.children_recursive if o.type=='MESH']
    stats[r.name]={'source_meshes':len(meshes),'triangles':sum(len(p.vertices)-2 for o in meshes for p in o.data.polygons)}
    export=empty(r.name+'_Export');groups={}
    for o in meshes:
        copy=o.copy();copy.data=o.data.copy();bpy.context.collection.objects.link(copy);copy.parent=export;copy.matrix_world=o.matrix_world.copy()
        key=copy.data.materials[0].name;groups.setdefault(key,[]).append(copy)
    merged=[]
    for material,objects in groups.items():
        bpy.ops.object.select_all(action='DESELECT')
        for o in objects:o.select_set(True)
        bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join();objects[0].name=r.name+'_'+material;merged.append(objects[0])
    bpy.ops.object.select_all(action='DESELECT');export.select_set(True)
    for o in merged:o.select_set(True)
    bpy.context.view_layer.objects.active=export
    bpy.ops.export_scene.fbx(filepath=OUT+'/'+r.name+'.fbx',use_selection=True,object_types={'MESH','EMPTY'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_space_transform=False,add_leaf_bones=False,mesh_smooth_type='FACE',bake_anim=False)
    stats[r.name]['runtime_meshes']=len(merged)
    for o in merged:bpy.data.objects.remove(o,do_unlink=True)
    bpy.data.objects.remove(export,do_unlink=True)
# Source sets spaced for inspection; exports above retain their true gameplay origins.
hop.location.x=90;lobby.location.x=-80
Path(SRC+'/garden_sets_manifest.json').write_text(json.dumps(stats,indent=2))
bpy.ops.wm.save_as_mainfile(filepath=SRC+'/garden_sets.blend')
print('GARDEN_SETS_COMPLETE',json.dumps(stats))
