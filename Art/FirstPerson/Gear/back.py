import bpy, numpy as np
for f in (r'..\..\..\Assets\Resources\FirstPerson\Arms.fbx',r'..\..\..\Assets\Resources\FirstPerson\Gear\IronPlateArms.fbx',r'..\..\..\Assets\Resources\FirstPerson\Gear\LeatherArms.fbx'):
    import os; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.abspath(f))
    o=[x for x in bpy.data.objects if x.type=='MESH'][0]; me=o.data; me.calc_loop_triangles(); V=np.array([v.co for v in me.vertices]); T=np.array([t.vertices[:] for t in me.loop_triangles]); N=np.array([np.array(t.split_normals).mean(0) for t in me.loop_triangles])
    g=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]); print('BACK',os.path.basename(f),'mats',[m.name for m in me.materials],'agree %.3f'%np.mean((g*N).sum(1)>0))
    for s in (1,-1):
        k=(V[T].mean(1)[:,0]*s>0); c=V[T[k]].reshape(-1,3).mean(0); A=V[T[k]]-c; print('  BACK side',s,'vol %.4g'%(np.einsum('ij,ij->i',A[:,0],np.cross(A[:,1],A[:,2])).sum()/6))
    # outer faces of plates: does a ray from far outside hit front or back first?
    print('  BACK box',V.min(0),V.max(0),'scale',o.matrix_world.to_scale())
