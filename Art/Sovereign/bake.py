# What the light cannot reach, painted onto the points of the harness: the 'Wear' colours end up as
#   red   where an edge is rubbed bare (forge.py)          green  open to the light within a forearm's length
#   blue  dust and mud, from the ground up                 alpha  open to the light within a finger's length: grooves, joins
import bpy
import numpy as np
def points(o,distance,samples):
    """How open each point of o is, to everything that is not hidden from render."""
    s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=samples;s.cycles.use_denoising=False;s.render.bake.margin=0
    w=s.world or bpy.data.worlds.new('w');s.world=w;w.light_settings.distance=distance
    me=o.data;a=me.color_attributes.get('Open') or me.color_attributes.new('Open','FLOAT_COLOR','POINT');me.color_attributes.active_color=a
    for x in bpy.context.selected_objects:x.select_set(False)
    o.select_set(True);bpy.context.view_layer.objects.active=o;bpy.ops.object.bake(type='AO',target='VERTEX_COLORS')
    v=np.empty(len(me.vertices)*4,np.float32);me.color_attributes['Open'].data.foreach_get('color',v);me.color_attributes.remove(me.color_attributes['Open']);return v.reshape(-1,4)[:,0]
def dust(o,P,name):
    """Mud on the soles, a trace of it up the greaves; dust in the hem that drags."""
    z=P[:,2]
    # Mud on the soles only, and a trace on the steel that shows in its joints: half-dusty steel turns to clouds.
    if name=='Harness':k=np.clip((z-.030)/.022,0,1);return .95*(1-k*k*(3-2*k))+.24*np.clip(1-(z-.10)/.9,0,1)**2
    if name=='Cape':return .95*np.clip(1-(z-.40)/.55,0,1)**1.2+.35*np.clip(1-(z-.4)/1.7,0,1)**2
    if name=='Cloth':return .8*np.clip(1-(z-1.30)/.40,0,1)**1.4
    return np.zeros(len(z))
def run(objs,samples=48,later=('Socket','Ember','Edge')):
    mats={m for o in objs for m in o.data.materials}
    for m in mats:m.use_nodes=True
    for o in objs:
        for m in o.modifiers:m.show_viewport=m.show_render=False
    for o in objs:
        hid=[x for x in objs if x is not o and (x.name in later or o.name in later and x.name in('Sapphire',) or x.name=='Cape' and o.name!='Cape' or o.name=='Cape' and x.name!='Cape')]
        for x in hid:x.hide_render=True
        wide,near=points(o,.26,samples),points(o,.050,samples)
        for x in hid:x.hide_render=False
        me=o.data;n=len(me.vertices);P=np.empty(n*3,np.float32);me.vertices.foreach_get('co',P);P=P.reshape(-1,3);a=me.color_attributes['Wear'];C=np.empty(n*4,np.float32);a.data.foreach_get('color',C);C=C.reshape(-1,4)
        C[:,1]=wide;C[:,3]=near;C[:,2]=np.maximum(C[:,2],dust(o,P,o.name));a.data.foreach_set('color',C.ravel());me.color_attributes.active_color=a
        print('BAKE %-12s %7d points, open %.2f / %.2f, worn %.2f'%(o.name,n,wide.mean(),near.mean(),C[:,0].mean()),flush=True)
    for o in objs:
        for m in o.modifiers:m.show_viewport=m.show_render=True
