"""Two original species built in Blender on the shared animation/wardrobe pivot contract."""
from pathlib import Path
source=Path(__file__).with_name('create_buddy.py').read_text().split('# Presentation scene remains')[0]
for species in ['CourierMallow','CourierSprout']:
    code=source.replace("empty('CourierBuddy')",f"empty('{species}')").replace("OUT+'/CourierBuddy.fbx'",f"OUT+'/{species}.fbx'")
    if species=='CourierMallow':
        code=code.replace("(.40,.32,.53)","(.46,.36,.50)").replace("(.51,.365,.41)","(.54,.40,.45)")
        code=code.replace("(.135,.115,.25)","(.18,.13,.14)").replace("side*.30,.02,.35","side*.38,.02,.32").replace(',leaf,head,20,12',',vanilla,head,20,12')
        code=code.replace("(sign*.205,0,.27)","(sign*.23,0,.27)")
    else:
        code=code.replace("(.40,.32,.53)","(.38,.31,.56)").replace("(.51,.365,.41)","(.47,.34,.43)")
        code=code.replace("(.135,.115,.25)","(.14,.09,.27)").replace("side*.30,.02,.35","side*.19,.02,.39").replace('side*.30\n','side*.55\n')
        code=code.replace('objects=[robot]',"ball('EarPetal_Center',(0,.09,.46),(.12,.10,.29),leaf,head,20,12)\nobjects=[robot]")
    exec(compile(code,str(Path(__file__)),'exec'))
    bpy.ops.wm.save_as_mainfile(filepath=SRC+'/'+species+'.blend')
    print('CREATURE_COMPLETE',species)
