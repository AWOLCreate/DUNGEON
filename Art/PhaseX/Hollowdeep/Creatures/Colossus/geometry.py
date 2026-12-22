# What the fight needs to know about the clips, in game metres and seconds (right, up, forward from where he began).
#   python side of build.py: blender ... --python build.py -- geometry
import math
from mathutils import Matrix,Vector
def table(make,clips,K):
    rig=make.rig;book=make.book
    def at(name,b,f):
        ps=clips[name][0];g=make.ground(name,f) if name in book else Matrix()
        p=(g@rig.world(ps[f])[b].to_translation())*K;return Vector((-p.x,p.z,-p.y))
    show=lambda v:f'({v.x:.2f},{v.y:.2f},{v.z:.2f})'
    for name,bones,frames in(('ColossusHammer',['HammerTip'],[24,30,33,35,37,40]),('ColossusSweep',['HammerTip','HammerJet'],[21,28,33,38,43,48]),('ColossusRake',['ClawTip','Claw1C','HandL'],[12,18,20,24,28,31,36]),
        ('ColossusStompL',['FootL','HandL'],[0,15,24,26,30]),('ColossusStompR',['FootR'],[0,15,24,26,30]),('ColossusFaultline',['HammerTip'],[24,33,52]),('ColossusAdvance',['ForeL','ShoulderL','Head'],[30,39,45,50,55,61]),
        ('ColossusCharge',['HammerTip','ForeR','FootR','FootL','ClawTip'],[0,16,25,27,30,35,43,56]),('ColossusHook',['HammerTip','HammerJet'],[9,21,24,28,32,36,40,45,50]),('ColossusPiston',['HammerTip'],[24,30,33,35,36,39,60]),
        ('ColossusCrosscutStep',['HammerTip','HammerJet'],[15,21,25,30,34]),('ColossusCrosscut',['HammerTip','HammerJet'],[0,12,17,20,24,28,33]),('ColossusVault',['HammerTip','FootR','ClawTip'],[24,31,40,50,58,60,63,80]),
        ('ColossusBackdraft',['ClawTip','HammerJet','HandL'],[0,15,22,25,28,31,34]),('Stunned',['Core','Head','HandR'],[0]),('BreachIdle',['HammerTip','Core','FootL','FootR','ClawTip'],[0]),('Idle',['HammerTip','FootL','FootR','ClawTip','HandR','HandL','Core'],[0]),('Vent',['Core','HammerTip'],[30])):
        for b in bones:print('GE',name,b,' '.join(f'{f/30:.2f}{show(at(name,b,f))}' for f in frames if f<len(clips[name][0])))
    print('GE dots: strike axis against the velocity of the head')
    for name in('ColossusCharge','ColossusHook','ColossusPiston','ColossusCrosscutStep','ColossusCrosscut','ColossusVault','ColossusBackdraft','Breach'):
        row=[]
        n=len(clips[name][0])-1
        for f in range(n):
            t0,t1=at(name,'HammerTip',f),at(name,'HammerTip',f+1);j0,j1=at(name,'HammerJet',f),at(name,'HammerJet',f+1)
            v=(t1+j1-t0-j0)*.5*30;a=((t0-j0).normalized()+(t1-j1).normalized()).normalized()
            if v.length>4:row.append(f'{f}:{v.length:.0f}/{a.dot(v.normalized()):.2f}')
        print('GE',name,' '.join(row))
    for b in('Petal0','Petal3','GateL','GateR'):
        print('GE',b,[tuple(round(x,3) for x in clips[n][0][0][b][0]) for n in('Idle','BreachIdle')],[tuple(round(x,3) for x in clips['ColossusCharge'][0][20][b][0])])
