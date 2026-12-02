import bpy, math, sys
from pathlib import Path
repo=Path(sys.argv[sys.argv.index('--')+1]); out=repo/'Assets/_Project/Art/Environment/Mission04_BridgeOperation'; assert out.is_dir()
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
verts=[]; faces=[]; bands=[]
# Continuous cross section: grass, steep exposed earth, submerged bed, opposite bank.
for r in range(401):
    z=-2000+r*10
    center=95*math.sin(z*.0017)+38*math.sin(z*.0041)
    w=115+22*math.sin(z*.0023+1)
    l=center-w+8*math.sin(z*.041)+4*math.sin(z*.113)
    h=center+w+10*math.sin(z*.031+2)+5*math.sin(z*.087)
    a=4+3*math.sin(z*.027); b=5+3*math.sin(z*.019+1)
    row=[(-2000,0), (l-180,2), (l-60,1), (l-12,0), (l,0), (l+a,-9), (l+a+3,-22), (l+25,-35), ((l+h)/2,-38), (h-25,-35), (h-b-3,-22), (h-b,-9), (h,0), (h+12,0), (h+60,1), (h+180,2), (2000,0)]
    for x,y in row: verts.append((x,-z,y))
    if r:
        for c in range(16):
            i=(r-1)*17+c; j=i+17
            faces.extend([(i,j,i+1),(i+1,j,j+1)])
            bands.extend([1 if 4<=c<=11 else 0]*2)
mesh=bpy.data.meshes.new('Continuous riverbed'); mesh.from_pydata(verts,[],faces); mesh.update()
obj=bpy.data.objects.new('M04 Riverbed',mesh); bpy.context.collection.objects.link(obj)
for name,col in [('Grass',(.18,.24,.10)),('Earth',(.16,.105,.065))]:
    m=bpy.data.materials.new(name); m.diffuse_color=(*col,1); mesh.materials.append(m)
for p,i in zip(mesh.polygons,bands): p.material_index=i; p.use_smooth=False
bpy.context.view_layer.objects.active=obj; obj.select_set(True)
bpy.ops.wm.save_as_mainfile(filepath=str(repo/'Tools/Blender/M04_Riverbed.blend'))
bpy.ops.export_scene.fbx(filepath=str(out/'M04_Riverbed.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,add_leaf_bones=False)
