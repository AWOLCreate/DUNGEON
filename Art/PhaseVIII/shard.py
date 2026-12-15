# Phase VIII+ item 117: the Skill Shard pickup. Run:
#   blender -b --factory-startup -P shard.py -- <output folder>
# Writes Shard.fbx (one mesh, "Shard") and Shard.blend beside it, with a review render.
# A cluster of five hexagonal crystals on a chip of dark matrix, 0.36 m tall, origin at the middle so it
# sits in the pickup's existing collider. Unity gives it the glowing shard material.
import os,sys,math
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../PhaseIII/forge.py')).read(),'forge','exec'))
out=os.path.abspath(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else os.path.join(here,'Shard')
os.makedirs(out,exist_ok=True)
glass=mat('ShardGlass','c79eff')
def crystal(foot,lean,turn,length,radius):
    # A six-sided prism that swells slightly, then comes to an off-centre point.
    q=Q((0,0,1),turn)@Q((0,1,0),lean)
    up=q@V((0,0,1));side=q@V((1,0,0))
    f=V(foot)
    path=[(f,radius*.72),(f+up*length*.12,radius),(f+up*length*.7,radius*.92),(f+up*length*.86+side*radius*.18,radius*.5),(f+up*length+side*radius*.3,0.0005)]
    tube([(p.x,p.y,p.z,r) for p,r in path],glass,'',6)
base=-.18
crystal((0,0,base),.06,.3,.36,.042)
crystal((.03,.012,base),.42,.2,.25,.03)
crystal((-.026,.018,base),.5,2.5,.21,.026)
crystal((-.008,-.03,base),.46,4.4,.17,.023)
crystal((.02,-.02,base),.62,5.4,.12,.018)
# The chip of rock it grew from.
tube([(0,0,base-.001,.05),(0,0,base+.018,.066),(0,0,base+.034,.05)],glass,'',7)
o=join();parts.clear();o.name='Shard';o.data.name='Shard'
b.ops.object.mode_set(mode='EDIT');b.ops.mesh.select_all(action='SELECT')
b.ops.mesh.normals_make_consistent(inside=False)
b.ops.uv.cube_project(cube_size=.4)
b.ops.object.mode_set(mode='OBJECT')
# Flat facets: a crystal must not be smooth shaded.
for p in o.data.polygons:p.use_smooth=False
lo=min(v.co.z for v in o.data.vertices);hi=max(v.co.z for v in o.data.vertices)
wide=max(max(abs(v.co.x),abs(v.co.y)) for v in o.data.vertices)
print('SHARD verts=%d faces=%d z=%.3f..%.3f half-width=%.3f'%(len(o.data.vertices),len(o.data.polygons),lo,hi,wide))
b.ops.object.select_all(action='SELECT')
b.ops.wm.save_as_mainfile(filepath=out+'/Shard.blend')
b.ops.export_scene.fbx(filepath=out+'/Shard.fbx',object_types={'MESH'},bake_space_transform=True,add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL',mesh_smooth_type='FACE')
cam=b.data.cameras.new('Review');cam.type='ORTHO';cam.ortho_scale=.6
obj=b.data.objects.new('Review',cam);sc.collection.objects.link(obj);sc.camera=obj
obj.location=(.5,-1,.35);obj.rotation_euler=(V((0,0,0))-obj.location).to_track_quat('-Z','Y').to_euler()
sc.render.resolution_x=sc.render.resolution_y=640;sc.render.filepath=out+'/Shard.png'
b.ops.render.render(write_still=True)
