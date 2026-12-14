"""Temporary orthographic Blender Workbench plates of evaluated, skinned poses."""
import bpy,os,math,numpy as np
from mathutils import Vector,Euler
sc=bpy.context.scene
rig=bpy.data.objects['DUNGEON_Humanoid']
m=next(o for o in sc.objects if o.type=='MESH')
m.hide_render=True
out=os.path.dirname(os.path.abspath(__file__))
sc.render.engine='BLENDER_WORKBENCH'
sc.display.shading.light='STUDIO'
sc.display.shading.color_type='OBJECT'
sc.display.shading.show_cavity=True
sc.display.shading.cavity_type='WORLD'
sc.render.film_transparent=False
sc.world.color=(.09,.105,.13)
sc.render.resolution_percentage=100
cam=sc.camera
cam.data.type='ORTHO'
cam.rotation_euler=(math.pi/2,0,0)
def plate(name,rows,scale=245):
    obs=[]
    width=2.7*len(rows[0])
    height=3.68*len(rows)
    cam.location=(0,-14,0)
    cam.data.ortho_scale=max(width,height)
    sc.render.resolution_x=int(width*scale/3.68)
    sc.render.resolution_y=int(height*scale/3.68)
    for r,row in enumerate(rows):
        for c,(key,t,angle,show) in enumerate(row):
            act=bpy.data.actions['AN_'+key]
            rig.animation_data.action=act
            sc.frame_set(1+round(t*(act.frame_range[1]-1)))
            obj=bpy.data.objects.new(key,bpy.data.meshes.new_from_object(m.evaluated_get(bpy.context.evaluated_depsgraph_get())))
            sc.collection.objects.link(obj)
            obj.color=(.57,.696,.79,1)
            obs.append(obj)
            obj.rotation_euler.z=math.radians(angle)
            obj.location=((c+.5)*2.7-width/2,0,height/2-r*3.68-3.49)
            if show:
                for b in rig.pose.bones:
                    if not b.bone.use_deform:continue
                    p,q=[obj.rotation_euler.to_matrix()@v+obj.location for v in (b.head,b.tail)]
                    p.y=q.y=-2
                    data=bpy.data.curves.new('bone','CURVE')
                    data.dimensions='3D'
                    data.bevel_depth=.014 if b.length>.18 else .006
                    sp=data.splines.new('POLY')
                    sp.points.add(1)
                    sp.points[0].co=(*p,1)
                    sp.points[1].co=(*q,1)
                    bone=bpy.data.objects.new(b.name,data)
                    bone.color=(.92,.32,.04,1) if b.name.startswith('Left') else (.025,.12,.25,1)
                    sc.collection.objects.link(bone)
                    obs.append(bone)
    sc.render.filepath=out+'/'+name+'.png'
    bpy.ops.render.render(write_still=True)
    for o in obs:
        data=o.data
        bpy.data.objects.remove(o,do_unlink=True)
        if data.users==0:bpy.data.batch_remove([data])
plate('Joints',[[('Idle',0,a,h) for a in (0,90,180,-90,42)] for h in (False,True)],375)
plate('KneeProfile',[[(k,t,-90,h) for k,t in [('Walk',0),('Walk',.23),('Run',.11),('Run',.31)]] for h in [False,True]],346)
for n,keys in enumerate([['Walk','Jog','Run'],['Back','StrafeLeft','StrafeRight'],['Idle','Jump','Land']]):
    plate('Phases'+str(n),[[(k,t,a,False) for t,a in ((0,-90),(.1,-90),(.23,-90),(.36,-90),(.49,-90),(.13,0),(.28,180),(.5,90),(.05,38))] for k in keys])
