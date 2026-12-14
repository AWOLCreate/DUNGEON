"""Measure every baked frame, not just the poster poses."""
import bpy as b, os, json, numpy as np
folder=os.path.dirname(b.data.filepath)
rig=b.data.objects['Rig']
skin=next(o for o in b.data.objects if o.type=='MESH')
data=skin.data
report={'vertices':len(data.vertices),'triangles':sum(len(p.vertices)-2 for p in data.polygons),
        'bones':len(rig.data.bones),'uv':len(data.uv_layers),'unused':sum(not v.groups for v in data.vertices),
        'weightError':max(abs(sum(g.weight for g in v.groups)-1) for v in data.vertices),
        'maxWeights':max(len(v.groups) for v in data.vertices),'actions':{}}
edges=np.empty(len(data.edges)*2,dtype=np.int32)
data.edges.foreach_get('vertices',edges)
def sample(d):
    xyz=np.empty(len(d.vertices)*3,dtype=np.float32)
    d.vertices.foreach_get('co',xyz)
    xyz=xyz.reshape((-1,3))
    length=np.linalg.norm(xyz[edges[0::2]]-xyz[edges[1::2]],axis=1)
    return float(xyz[:,2].min()),length
_,rest=sample(data)
for act in b.data.actions:
    rig.animation_data.action=act
    first,last=map(round,act.frame_range)
    stats=[]
    for f in range(first,last+1):
        b.context.scene.frame_set(f)
        z,edge=sample(skin.evaluated_get(b.context.evaluated_depsgraph_get()).data)
        stretch=edge/np.maximum(.00001,rest)
        stats.append((z,np.quantile(stretch,.99),stretch.max()))
    low,q,m=zip(*stats)
    report['actions'][act.name]={'frames':len(stats),'lowest':round(min(low),4),'highestFloor':round(max(low),4),'stretch99':round(float(max(q)),3),'peak':round(float(max(m)),3)}
print('Review',skin.name,report['weightError'],report['actions']['Dead'],max(report['actions'].items(),key=lambda x:x[1]['peak']))
with open(os.path.join(folder,'Checks.json'),'w') as out:json.dump(report,out,indent=2)
