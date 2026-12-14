import bpy, mathutils
from collections import Counter
rig=bpy.data.objects['DUNGEON_Humanoid']
mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
indices=set(v.index for v in mesh.data.vertices if abs(v.co.x)>.57 and .99<v.co.z<1.51)
faces=[list(p.vertices) for p in mesh.data.polygons if all(i in indices for i in p.vertices)]
def name(i):
    v=mesh.data.vertices[i]
    return mesh.vertex_groups[max(v.groups,key=lambda g:g.weight).group].name[4:]
for kind in ['Bind','Open','Rest','Boxing','Grip','Parry','Carry','Support','Loose','Defend','Pickup','Interact']:
    rig.animation_data.action=bpy.data.actions.get('AN_Hand_'+kind)
    if kind=='Bind':
        for b in rig.pose.bones:b.matrix_basis.identity()
    bpy.context.scene.frame_set(1)
    data=mesh.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    tree=mathutils.bvhtree.BVHTree.FromPolygons([v.co[:] for v in data.vertices],faces)
    hits=[(a,b) for a,b in tree.overlap(tree) if a<b and set(faces[a]).isdisjoint(faces[b])]
    left=sum(mesh.data.vertices[faces[a][0]].co.x>0 for a,b in hits)
    print(kind,"L",left,"R",len(hits)-left,Counter(tuple(sorted([name(faces[a][0]),name(faces[b][0])])) for a,b in hits if mesh.data.vertices[faces[a][0]].co.x>0).most_common(3))
