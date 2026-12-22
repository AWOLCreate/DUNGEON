# A real fire for the braziers: gas burning over a bed of coals, simulated (Mantaflow), looked at from two sides, folded into
# a loop and laid out as a flipbook. The game colours it; the picture only says how thick the flame is and how hot.
#   blender -b --factory-startup --python flame.py -- <cache folder> <Hall_Flame.png> [res=128 frames=64]
# 8 x 8 frames, 24 a second. Red: flame from the front, green: its hot heart; blue and alpha: the same from the side.
import bpy,sys,os,math,time
import numpy as np
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)));sys.dont_write_bytecode=True;a=sys.argv[sys.argv.index('--')+1:];cache,out=a[0],a[1];opt=dict(x.split('=') for x in a[2:]);RES=int(opt.get('res',128));N=int(opt.get('frames',64));FOLD=16;WARM=70
W,D,H=1.5,1.5,2.5                                   # the box of air, metres; the coals lie in the middle of its floor
for o in list(bpy.data.objects):bpy.data.objects.remove(o)
s=bpy.context.scene;s.render.fps=24;s.frame_start=1;s.frame_end=WARM+N+FOLD;s.gravity=(0,0,-9.81)
bpy.ops.mesh.primitive_cube_add(size=1,location=(0,0,H/2));d=bpy.context.object;d.scale=(W,D,H);bpy.ops.object.transform_apply(scale=True)
m=d.modifiers.new('f','FLUID');m.fluid_type='DOMAIN';q=m.domain_settings;q.domain_type='GAS';q.resolution_max=RES;q.cache_directory=cache;q.cache_type='ALL';q.cache_frame_start=1;q.cache_frame_end=s.frame_end
q.use_adaptive_domain=False;q.use_noise=False;q.vorticity=.34;q.alpha=.0;q.beta=2.0;q.burning_rate=.74;q.flame_smoke=0;q.flame_vorticity=.85;q.flame_ignition=1.4;q.flame_max_temp=2.6;q.use_dissolve_smoke=True;q.dissolve_speed=8;q.time_scale=1.;q.cfl_condition=3
for k in('front','back','left','right','top','bottom'):setattr(q,'use_collision_border_'+k,k=='bottom')
# The coals: a rough disc whose gas comes up here and there, never evenly.
bpy.ops.mesh.primitive_circle_add(vertices=40,radius=.37,fill_type='NGON',location=(0,0,.10));f=bpy.context.object;bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.extrude_region_move(TRANSFORM_OT_translate={'value':(0,0,.05)});bpy.ops.object.mode_set(mode='OBJECT')
g=f.modifiers.new('f','FLUID');g.fluid_type='FLOW';w=g.flow_settings;w.flow_type='FIRE';w.flow_behavior='INFLOW';w.fuel_amount=1.15;w.temperature=1.6;w.surface_distance=.6;w.use_initial_velocity=True;w.velocity_coord=(0,0,.30);w.subframes=2
t=bpy.data.textures.new('gas','CLOUDS');t.noise_scale=.22;t.noise_depth=3;t.intensity=.95;t.contrast=2.4;w.use_texture=True;w.noise_texture=t;w.texture_map_type='AUTO';w.texture_size=1.2
w.texture_offset=0;w.keyframe_insert('texture_offset',frame=1);w.texture_offset=5.5;w.keyframe_insert('texture_offset',frame=s.frame_end)
for x in(g,):
    ac=f.animation_data.action
    try:
        for c in ac.layers[0].strips[0].channelbags[0].fcurves:
            for k in c.keyframe_points:k.interpolation='LINEAR'
    except Exception:pass
t0=time.time();bpy.context.view_layer.objects.active=d;d.select_set(True);bpy.ops.fluid.bake_all();print('BURNT %.0f s'%(time.time()-t0),flush=True)
A,B=[],[]
for i in range(N+FOLD):
    s.frame_set(WARM+i+1);e=d.evaluated_get(bpy.context.evaluated_depsgraph_get()).modifiers['f'].domain_settings;r=tuple(e.domain_resolution);k=np.array(e.flame_grid,np.float32)
    if k.size==0:print('no flame at',i);k=np.zeros(r[0]*r[1]*r[2],np.float32)
    k=k.reshape(r[2],r[1],r[0]);A.append(np.stack([k.sum(1),(np.clip(k-.35,0,None)**2).sum(1)*2],-1));B.append(np.stack([k.sum(2),(np.clip(k-.35,0,None)**2).sum(2)*2],-1))
A=np.array(A);B=np.array(B);print('SHAPE',A.shape,'max',A.max((0,1,2)),B.max((0,1,2)),'height of the flame',[round(float(np.nonzero(x[...,0].max(1)>.6)[0].max()/x.shape[0]*H),2) for x in A[::8]],flush=True)
np.savez_compressed(out+'.npz',A=A,B=B)
from flip import flip;flip(out+'.npz',out)
