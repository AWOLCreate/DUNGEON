# A look at the measured light without the game: the hall in its grays under the braziers and the moon.
#   blender -b --factory-startup --python glance.py -- <folder with raw.npz> <out folder> <views> [fire=1 sky=1 beam=1 only=wide]
import bpy,sys,os,math
import numpy as np
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)));sys.dont_write_bytecode=True
from mathutils import Vector as V
import light,bench_views
from masonry import *
a=sys.argv[sys.argv.index('--')+1:];src,out,views=a[:3];opt=dict(x.split('=') for x in a[3:] if '=' in x);os.makedirs(out,exist_ok=True)
for o in list(bpy.data.objects):bpy.data.objects.remove(o)
made,big,at=light.gather();o,used,P,N=light.mesh(big);me=o.data;Z=np.load(src+'/raw.npz')
fire=float(opt.get('fire',1));sky=float(opt.get('sky',1));beam=float(opt.get('beam',1))
azure=A([.10,.42,1.])*.0 + A(eval(opt.get('azure','(.13,.42,1.)')));moon=A([.62,.76,1.])
m=np.zeros(len(P),int);F=np.concatenate(big.F);M=np.concatenate(big.M);m[F.ravel()]=np.repeat(M,3)
G=A([light.GRAY['Glass' if i>=100 else MATS[i] if i<len(MATS) else 'Stone'] for i in range(200)]);g=G[m]
K=light.scales(Z);E=(Z['fire']+Z['fired'])[:,None]*K['fire']*5*fire*azure+(Z['sky'][:,None]*K['sky']*sky+(Z['beam']+Z['beamed'])[:,None]*K['beam']*beam)*moon
C=E*g[:,None]
for i,w in enumerate(light.GLASS.values()):C[m==100+i]=moon*w*1.6*sky
if 'only' in opt:C=np.repeat(Z[opt['only']][:,None]*float(opt.get('gain',1)),3,1)
C=C*float(opt.get('exposure',1.6));C=C/(1+C*.45);C=np.clip(C,0,1)
c=np.ones((len(P),4),np.float32);c[:,:3]=C;ca=me.color_attributes.new('Look','FLOAT_COLOR','POINT');ca.data.foreach_set('color',c.ravel());me.color_attributes.active_color=ca;me.color_attributes.render_color_index=me.color_attributes.find('Look')
s=bpy.context.scene;s.render.engine='BLENDER_WORKBENCH';sh=s.display.shading;sh.light='FLAT';sh.color_type='VERTEX';sh.show_shadows=False;sh.show_cavity=False;s.display.render_aa='8';s.view_settings.view_transform='Standard'
bench_views.shoot(out,views,int(opt.get('w',1200)),int(opt.get('h',686)))
