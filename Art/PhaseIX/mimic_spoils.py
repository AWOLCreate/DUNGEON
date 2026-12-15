# Phase IX M12: what is carved from a Mimic. Run:
#   blender -b --factory-startup -P Art/PhaseIX/mimic_spoils.py
# Writes Mimic/MimicSpoils.fbx and .blend. Each piece is small and centred.
import os,sys,math
here=os.path.dirname(os.path.abspath(__file__))
exec(compile(open(os.path.join(here,'../PhaseIII/forge.py')).read(),'forge','exec'))
out=os.path.join(here,'Mimic')
wood=mat('Bark','613c30');band=mat('Bronze','9a6a3a');gum=mat('MimicGum','7a1f2b');tongue=mat('MimicTongue','a0354a')
tooth=mat('MimicTooth','eadfc4');ember=mat('Ember','fff05a');ink=mat('Ink','251c2b')
made=[]
def box(x,y,z,w,d,h,m,tilt=0,rot=0,lean=0):
    q=Q((0,0,1),rot)@Q((0,1,0),tilt)@Q((1,0,0),lean)
    verts=[V((x,y,z))+q@V((a*w*.5,c*d*.5,e*h*.5)) for e in (-1,1) for a,c in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    return geo('Cut',verts,[(3,2,1,0),(4,5,6,7)]+[(i,(i+1)%4,4+(i+1)%4,i+4) for i in range(4)],m)
def spike(p,d,length,r,m,n=6):
    axis=V(d).normalized();x=axis.orthogonal().normalized();y=axis.cross(x)
    verts=[V(p)+x*r*cos(k*2*pi/n)+y*r*sin(k*2*pi/n) for k in range(n)]+[V(p)+axis*length]
    return geo('Spike',verts,[(k,(k+1)%n,n) for k in range(n)]+[list(reversed(range(n)))],m)
def done(label,bevel=.003):
    o=join();parts.clear();o.name=label;o.data.name=label
    if bevel:
        mod=o.modifiers.new('Hewn','BEVEL');mod.width=bevel;mod.segments=1;mod.use_clamp_overlap=False
    b.ops.object.mode_set(mode='EDIT');b.ops.mesh.select_all(action='SELECT')
    b.ops.mesh.normals_make_consistent(inside=False)
    b.ops.uv.cube_project(cube_size=2)
    b.ops.object.mode_set(mode='OBJECT')
    made.append(o)
# Three fangs still set in a strip of gum.
box(0,0,0,.2,.05,.03,gum)
for x,l in [(-.07,.11),(0,.14),(.07,.1)]:spike((x,0,.01),(x*.4,0,1),l,.026,tooth,6)
done('MimicFang',.002)
# The lure tongue, coiled, with its barbs.
turns=[(.09*cos(a),.09*sin(a),.012*a,.034-.0022*a,.024-.0015*a) for a in [i*.7 for i in range(13)]]
tube(turns,tongue,'',8)
end=turns[-1]
for s in (-1,1):spike(end[:3],(s*.6,.6,.5),.06,.012,tooth,5)
done('MimicTongue',0)
# A board of the shell: wood outside, living inside, a strip of the band still pinned to it.
box(0,0,0,.26,.18,.03,wood,.05);box(0,0,-.018,.24,.16,.012,gum,.05);box(.07,0,.004,.05,.19,.034,band,.05)
done('MimicBark',.003)
# The eye that looks out through the lock.
ball((0,0,0),(.055,.055,.05),ember,n=10);ball((0,-.04,0),(.022,.022,.03),ink,n=8);tube([(0,.045,0,.02,.02),(0,.1,-.01,.008,.008)],gum,'',6)
done('MimicEye',0)
b.ops.object.select_all(action='SELECT')
b.ops.wm.save_as_mainfile(filepath=out+'/MimicSpoils.blend')
b.ops.export_scene.fbx(filepath=out+'/MimicSpoils.fbx',object_types={'MESH'},bake_space_transform=True,add_leaf_bones=False,bake_anim=False,apply_scale_options='FBX_SCALE_ALL')
print('SPOILS',[o.name for o in made])
