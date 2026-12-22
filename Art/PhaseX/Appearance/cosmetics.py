"""Phase X milestone 23, redone for the Halfway body: the player's appearance pieces, modelled on the DUNGEON body itself.

Run:  blender -b -P Art/PhaseX/Appearance/cosmetics.py          (or python with the bpy module)
Reads  Assets/CharacterValidation/DungeonMotion.fbx (the body, its bones and weights) and Face_Drawn.fbx beside this file.
Writes Assets/Models/Appearance/
  Appearance.fbx         the pieces that ride one bone (most hair, beards, hats, faces), as plain meshes in the body's model space
  AppearanceSoft.fbx     the pieces that bend with the body (hoods, long hair, cloaks, clothes, straps), skinned to its own bones and
                         in its mesh's own space, exactly as Art/PhaseXII/starter_armour.py writes the armour
  Appearance.bones.txt   every piece and the bone it rides, or * for one that bends
and Appearance.json beside this file (triangles and materials of each piece). AppearanceBuild.Build makes the game's prefab of them.

The shapes are in wear_*.py: hair, beards, heads (hoods, helmets, hats), cloaks, extras (accessories and things on the face), outfits,
faces. wear_under.py cuts hair to suit a hat and a beard to suit a hood. The tools they share are in tailor.py. All of it is measured
from the body, so a change to the body is taken up by running this again.

Names. A piece's id is the game's (Appearance.Pieces). Extra cuts of the same piece carry an ending; LookLayers.cs shows the one that
suits what else is worn (hair: Appearance.HairFor):
  Hair_*_Brim, _Kettle, _Band   the style under a brimmed hat, the kettle helm, the bandana
  Beard_*_Hood                  the beard inside a hood
  Hood_*_In                     a hood that goes down into a collar instead of lying over the shoulders
  Cloak_*_Hood, _Plate          a cloak that hangs from under a hood's drape; one that hangs between the shoulders of armour
  Acc_Scarf_Plate               the scarf over a breastplate's collar
  Acc_Pouch_Hung, Acc_Satchel_Hung   the bags on a belt that is worn already
  Acc_Pauldron_Cloak, _Mantle, _Robe the shoulder guard over a cloak or a full sleeve, over a mantle, on a robe (without its strap)
  Wear_Kerchief_Hood, _Helm     the kerchief inside a hood, under a helmet
  Outfit_*_Top, _Arms, _Legs, _Feet
  Outfit_*_Slim, _Short         breeches without sash or puffs, for under a chest piece; a tunic without its long skirt, for over thick leg armour
Materials Hair, Cloth, Trim and Wear are coloured by the player (hair colour, cloth dye, trim, outfit dye); the others keep their own.
Hair is always a piece's last material: the brows are drawn in it, and LookLayers hides them under a helmet by leaving it off.
"""
import os,sys,math,json
here=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,here)
from wear_outfits import *
from wear_faces import FACES
from wear_body import MESH,RIG,FACE
import numpy as np,bpy
from mathutils import Vector as V
OUT=os.path.abspath(os.path.join(here,'../../../Assets/Models/Appearance'))
COLOURS=dict(Cloth='5d6f8a',Wear='7a5a46',Linen='cfc4a8',Wool='5b5446',Fur='8a7560',Leather='6b4630',LeatherDark='3b281b',Metal='9aa3ad',Trim='c9a45a',Ink='262230',EyeWhite='f4f4ef',Hair='5a3b28')
def everything():
    """Every piece the model holds: {name: parts}."""
    out={}
    for k,f in HAIRS.items():
        p=f();out[k]=p
        for kind in ('Brim','Kettle','Band'):out[k+'_'+kind]=under(p,kind)
    for k,f in BEARDS.items():p=f();out[k]=p;out[k+'_Hood']=under(p,'Hood')
    for k,f in FACES.items():out[k]=f()
    out['Face_Beard_Hood']=under(out['Face_Beard'],'Hood')
    for d in (FACEWEAR,HATS,CUTS_IN,CLOAKS,TUCKED,PLATED,EXTRAS,CUTS):
        for k,f in d.items():out[k]=f()
    for k,f in OUTFITS.items():
        for part_,p in f().items():out[k+'_'+part_]=p
    return out
def rides(parts):
    """The one bone all of a piece rides, or None if it bends."""
    b={p['w'] if isinstance(p['w'],str) else '' for p in parts};return b.pop() if len(b)==1 and '' not in b else None
mats={}
def mat(k):
    if k not in mats:h=COLOURS[k];m=bpy.data.materials.new(k);m.diffuse_color=tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,);m.metallic=.6 if k in ('Metal','Trim') else 0;m.roughness=.5 if k in ('Metal','Trim') else .8;mats[k]=m
    return mats[k]
def mesh_of(name,parts,to=None):
    """One mesh of a piece's parts: a material to each face, and hard edges only where a part asks for them (its smooth angle)."""
    parts=[T.whole(p) for p in parts];v,F,m,w=T.weld(parts,B);limit=np.concatenate([np.full(len(p['f']),float(p.get('smooth',45))) for p in parts]);assert len(limit)==len(F),name
    ok=[len(set(q))==len(q) for q in F];F=[q for q,k in zip(F,ok) if k];m=[q for q,k in zip(m,ok) if k];limit=limit[np.array(ok)]
    order=[k for k in COLOURS if k in m];i=np.argsort([order.index(k) for k in m],kind='stable');F=[F[j] for j in i];m=[m[j] for j in i];limit=limit[i]      # faces in the order of their materials, so that every importer keeps that order
    me=bpy.data.meshes.new(name);me.from_pydata([tuple(p if to is None else to@V(p)) for p in v],[],F)
    for k in order:me.materials.append(mat(k))
    at={k:i for i,k in enumerate(order)};me.polygons.foreach_set('material_index',np.array([at[k] for k in m],np.int32));me.polygons.foreach_set('use_smooth',np.ones(len(F),bool));me.update()
    N=np.empty(len(F)*3);me.polygons.foreach_get('normal',N);N=N.reshape(-1,3);tot=np.empty(len(F),np.int32);me.polygons.foreach_get('loop_total',tot);e=np.empty(len(me.loops),np.int32);me.loops.foreach_get('edge_index',e);face=np.repeat(np.arange(len(F)),tot)
    o=np.argsort(e,kind='stable');e,face=e[o],face[o];two=np.flatnonzero(e[1:]==e[:-1]);a,b=face[two],face[two+1];hard=(N[a]*N[b]).sum(1)<np.cos(np.radians(np.minimum(limit[a],limit[b])));s=np.zeros(len(me.edges),bool);s[e[two[hard]]]=True
    me.attributes.new('sharp_edge','BOOLEAN','EDGE').data.foreach_set('value',s);return me,w,order,sum(len(q)-2 for q in F)
def build():
    os.makedirs(OUT,exist_ok=True);sc=bpy.context.scene;rigid,soft,bones,about=[],[],{},{};MW=MESH.matrix_world.copy();MWI=MW.inverted();names=B.names
    for name,parts in everything().items():
        if not parts:print('WARDROBE empty',name);continue
        bone=rides(parts)
        if bone:bone=B.bone(bone);me,w,order,n=mesh_of(name,parts);o=bpy.data.objects.new(name,me);sc.collection.objects.link(o);rigid.append(o)
        else:
            me,w,order,n=mesh_of(name,parts,MWI);w=T.few(w);o=bpy.data.objects.new(name,me);sc.collection.objects.link(o)
            for g in names:o.vertex_groups.new(name=g)
            for i,j in zip(*np.nonzero(w)):o.vertex_groups[names[j]].add([int(i)],float(w[i,j]),'REPLACE')
            o.parent=RIG;o.matrix_parent_inverse=RIG.matrix_world.inverted();o.matrix_world=MW;o.modifiers.new('Armature','ARMATURE').object=RIG;soft.append(o)
        bones[name]=bone or '*';about[name]=dict(tris=n,materials=order,bone=bone or '*');print('WARDROBE',name,json.dumps(about[name]),flush=True)
    # the drawn face keeps its own mesh: EyeRig finds the eyes and brows in it by their materials
    f=FACE;f.data.transform(f.matrix_world);f.matrix_world.identity()
    for s in f.material_slots:s.material=mat(s.material.name.split('.')[0])
    f.name=f.data.name='Face_Drawn';rigid.append(f);bones['Face_Drawn']='Head'
    def write(objects,path,**k):
        bpy.ops.object.select_all(action='DESELECT')
        for o in objects:o.select_set(True)
        bpy.context.view_layer.objects.active=objects[0];bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,path),use_selection=True,add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',**k)
    write(rigid,'Appearance.fbx',object_types={'MESH'});write([RIG]+soft,'AppearanceSoft.fbx',object_types={'MESH','ARMATURE'},use_armature_deform_only=True)
    with open(os.path.join(OUT,'Appearance.bones.txt'),'w') as t:
        for n in sorted(bones):t.write(n+' '+bones[n]+'\n')
    json.dump(about,open(os.path.join(here,'Appearance.json'),'w'),indent=1);print('WARDROBE done:',len(rigid),'on one bone,',len(soft),'that bend,',sum(a['tris'] for a in about.values()),'triangles')
if __name__=='__main__':build()
