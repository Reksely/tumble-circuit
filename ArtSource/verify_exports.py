import bpy,json
from mathutils import Vector
P='/Volumes/HermesData/Unity/Projects/stumble_game'
results={}
for name in ['CourierRobot','InflatableBumper','CheckpointArch','HexTrophy']:
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
    bpy.ops.import_scene.fbx(filepath=P+'/Assets/Game/Art/Models/'+name+'.fbx')
    bpy.context.view_layer.update()
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    pts=[o.matrix_world@Vector(c) for o in meshes for c in o.bound_box]
    bounds={axis:[round(min(p[i] for p in pts),6),round(max(p[i] for p in pts),6)] for i,axis in enumerate('xyz')}
    assert len(meshes)>0
    assert abs(bounds['z'][0])<0.001,(name,bounds)
    if name=='CourierRobot':
        for part in ['Body','Head','LeftArm','RightArm','LeftLeg','RightLeg']: assert bpy.data.objects.get(part),part
        eyes=[o for o in meshes if o.name.startswith('Eye_')]
        assert all(o.matrix_world.translation.y<0 for o in eyes),'Forward orientation incorrect'
        assert 1.8<bounds['z'][1]<1.9
    results[name]={'reimported_meshes':len(meshes),'blender_bounds_meters':bounds,'materials':sorted({m.name for o in meshes for m in o.data.materials if m})}
with open(P+'/ArtSource/export_verification.json','w') as f: json.dump(results,f,indent=2)
print('EXPORT_VERIFICATION_PASSED',json.dumps(results))
