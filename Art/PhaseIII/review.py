import bpy as b, os, math
from mathutils import Vector as V,Quaternion as Q
s=b.context.scene
rig=b.data.objects['Rig']
name=os.path.basename(b.data.filepath).split('.')[0]
body=b.data.objects[name]
sets={'Scavenger':['Swing','Reverse','Overhead'],'Hound':['Bite','Lunge','Swipe'],'Brute':['Crush','Backhand','Smash','Drive']}
rows=['Idle']+sets[name]+['Run','Death']
size={'Scavenger':1.83,'Brute':3.94,'Hound':2.32}[name]
cam=b.data.cameras.new('Review')
c=b.data.objects.new('View',cam);s.collection.objects.link(c);s.camera=c
c.location=(0,-20,0);c.rotation_euler.x=math.pi/2
cam.type='ORTHO';cam.ortho_scale=size*len(rows)
for i,k in enumerate(rows):
    act=b.data.actions[k]
    rig.animation_data.action=act
    for j in range(6):
        frame=0 if not i else [0,.36,.49,.57,.7,1][j] if k!='Run' else j/6
        s.frame_set(round(1+frame*(act.frame_range.y-1)))
        mesh=b.data.meshes.new_from_object(body.evaluated_get(b.context.evaluated_depsgraph_get()))
        o=b.data.objects.new('review',mesh);s.collection.objects.link(o)
        ang=[0,90,180,-90,45,0][j] if not i else [23,42,65,84,-22,-135][j]
        q=Q((1,0,0),math.radians(-90 if i==0 and j==5 else -8))@Q((0,0,1),math.radians(ang))
        o.rotation_mode='QUATERNION';o.rotation_quaternion=q
        o.location=V(((j-2.5)*size,0,((len(rows)-1)*.5-i)*size))-q@V((0,0,size*(.23 if name=='Hound' else .37)))
body.hide_render=True
s.render.resolution_x=1296;s.render.resolution_y=len(rows)*216
s.render.filepath=os.path.join(os.path.dirname(b.data.filepath),'Review.png')
s.render.film_transparent=False
b.ops.render.render(write_still=True)
