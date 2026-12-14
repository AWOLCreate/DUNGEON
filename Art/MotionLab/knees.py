"""Measure actual evaluated joint positions, independently of the gait baker."""
import bpy,os,math
from mathutils import Vector
rig=bpy.data.objects['DUNGEON_Humanoid']
sc=bpy.context.scene
rows=['Blender evaluated pose, 4 samples per frame, 30 fps. Positive = knee in front of hip-to-ankle axis.']
for action in sorted((a for a in bpy.data.actions if a.name.startswith('AN_')),key=lambda a:a.name):
    rig.animation_data.action=action
    results=[[],[]]
    for j in range(round((action.frame_range[1]-1)*4)+1):
        sc.frame_set(1+j//4,subframe=(j%4)/4)
        for idx,s in enumerate(['Left','Right']):
            h,k,f=[rig.pose.bones[s+n].head.copy() for n in ('UpperLeg','LowerLeg','Foot')]
            thigh=k-h
            shin=f-k
            front=Vector((0,-1,0))
            axis=(f-h).normalized()
            distance=thigh.dot((front-axis*axis.dot(front)).normalized())*500
            angle=math.degrees(thigh.angle(shin))
            results[idx].append((distance,angle))
    for side,r in zip(('L','R'),results):
        d,angles=zip(*r)
        rows.append(f'{action.name} {side} samples {len(r)} min forward offset {min(d):.2f} mm, flexion {min(angles):.2f} to {max(angles):.2f} deg, inverted {sum(v<0 for v in d)}')
print(*rows,sep='\n')
open(os.path.join(os.path.dirname(__file__),'Knees.txt'),'w').write('\n'.join(rows))
