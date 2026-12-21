# Build queue item 7: generate, fit and stage a list of weapons (reference image -> Pixal3D -> Blender fit -> Assets/WeaponArt).
#   .\Art\Weapons\batch.ps1 -Names IronDagger,IronMace [-Steps ref,mesh,fit,stage] [-Seed 7]
# The table below holds each weapon's prompt, its old model (sheet and object) and its own Pixal3D node settings.
# Preset hq is the person's High Quality workflow (their first choice); fast is Fast Generation (retries).
param([string[]]$Names,[string[]]$Steps=@('ref','mesh','fit','stage'),[int]$Seed=7,[string]$Preset='')
$ErrorActionPreference='Stop'
$tree=Split-Path (Split-Path $PSScriptRoot)
$gen='C:\Users\Titan\Documents\Dungeon-weapons-gen'
$py='C:\Users\Titan\AppData\Local\Comfy-Desktop\ComfyUI-Installs\ComfyUI\ComfyUI\.venv\Scripts\python.exe'
$blender='C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe'
$S="$tree\Assets\Resources\Starter\StarterArms.fbx";$A="$tree\Assets\Resources\Loadout\Armory.fbx";$G="$tree\Assets\Resources\Loadout\StartGear.fbx"
# Long hafts get a finer remesh grid so the head keeps its detail; small pieces keep the template grid.
$pole=@('241.resolution=1024');$none=@()
$W=@{
 IronSword       =@($S,'IronSword','plain iron arming sword with a straight double-edged fullered blade, simple straight iron crossguard, leather-wrapped one-hand grip and a round iron wheel pommel',5000,$none)
 IronBroadsword  =@($S,'IronBroadsword','iron broadsword with a broad straight double-edged blade with a wide fuller and a rounded point, straight crossguard, leather-wrapped one-hand grip and a pear-shaped iron pommel',5000,$none)
 IronLongsword   =@($S,'IronLongsword','iron longsword with a long slender straight double-edged blade, long straight crossguard, long hand-and-a-half leather-wrapped grip and a pear-shaped iron pommel',5000,$none)
 IronShortsword  =@($S,'IronShortsword','short stiff iron sword with a short straight blade tapering to a sharp stabbing point, short crossguard, leather grip and a flat iron cap pommel',4000,$none)
 IronGreatsword  =@($S,'IronGreatsword','two-handed iron greatsword with a very long wide fullered blade, an unsharpened ricasso above a broad straight crossguard with short langets, a very long leather two-hand grip and a heavy iron pommel',6000,$none)
 IronKatana      =@($S,'IronKatana','iron katana-like curved single-edged sword with a gentle curve toward the cutting edge, a small round iron guard, a long cord-wrapped two-hand grip and a plain iron end cap',5000,$none)
 IronScimitar    =@($S,'IronScimitar','iron scimitar with a strongly curved single-edged blade widening toward a clipped point, a short crossguard, a leather grip and a down-turned iron pommel',5000,$none)
 IronSabre       =@($S,'IronSabre','iron sabre with a slightly curved single-edged blade, a curved iron knuckle-bow hand guard joining the pommel, a leather one-hand grip',5000,$none)
 IronRapier      =@($S,'IronRapier','iron rapier with a long thin stiff thrusting blade, a cup hilt of two iron rings, a curved knuckle bow, long straight quillons, wire-wrapped grip and a round pommel',5000,$none)
 IronDagger      =@($S,'IronDagger','plain iron dagger with a short double-edged blade with a raised midrib, a small iron crossguard, a dark wooden grip and an iron cap pommel',3000,$none)
 IronBattleaxe   =@($S,'IronBattleaxe','iron battleaxe with one curved bearded iron axe blade on one side of a long straight dark ash wooden haft, a leather grip wrap near the bottom, an iron butt cap',5000,$pole)
 IronGreataxe    =@($S,'IronGreataxe','two-handed iron greataxe with one huge crescent iron axe blade on one side at the top of a very long straight dark ash wooden haft, two leather grip wraps, an iron butt cap',6000,$pole)
 IronWarhammer   =@($S,'IronWarhammer','two-handed iron war hammer with a square flat striking face on one side and a short curved beak spike on the other side of the head, iron langets down a long straight dark wooden haft, leather grip wrap',5000,$pole)
 IronMace        =@($S,'IronMace','one-handed iron flanged mace with a head of seven upright iron flanges on a short iron-bound wooden shaft, leather grip and an iron knob at the end',4000,$none)
 IronSpear       =@($S,'IronSpear','iron spear with a leaf-shaped iron spearhead on a long socket at the top of a very long straight dark ash wooden shaft, leather grip wrap, an iron butt spike',5000,$pole)
 IronHalberd     =@($S,'IronHalberd','iron halberd with an axe blade on one side, a hook spike on the other side and a long spear point on top, mounted on a very long straight dark wooden pole with iron langets',6000,$pole)
 IronGlaive      =@($S,'IronGlaive','iron glaive with a long single-edged curved knife-like blade mounted on top of a very long straight dark wooden pole, a small back spike, iron collar and butt cap',5000,$pole)
 ApprenticeStaff =@($S,'ApprenticeStaff','plain wooden mage staff, a long straight dark oak staff with a gnarled top holding a dull cloudy grey stone, iron bands and a leather grip wrap',5000,$pole)
 PilgrimsScepter =@($S,'PilgrimsScepter','short pilgrim scepter, a one-handed dark wooden rod with a small cast bronze head shaped like a simple sun disc, leather grip and an iron end cap',4000,$none)
 Battleaxe       =@($A,'Battleaxe','steel battleaxe with one large curved bearded blade and a small back spur on a long straight dark wooden haft, iron langets, leather grip wrap',5000,$pole)
 Dagger          =@($A,'Dagger','steel dagger with a short leaf-shaped double-edged blade, a small crossguard and a leather-wrapped grip with a round pommel',3000,$none)
 Greatsword      =@($A,'Greatsword','two-handed steel greatsword with a very long broad fullered blade, a wide straight crossguard, a long leather hand-and-a-half grip and a heavy round pommel',6000,$none)
 Spear           =@($A,'Spear','steel spear with a long leaf-shaped spearhead on a long socket atop a very long straight ash shaft, leather grip, iron butt spike',5000,$pole)
 Warhammer       =@($A,'Warhammer','steel war hammer with a square striking face on one side, a long tapering beak spike on the other side and a top spike, iron langets down a long straight wooden haft, leather grip',5000,$pole)
 Mace            =@($G,'Mace','steel flanged mace with a head of sharp upright flanges on an iron-bound wooden shaft, leather grip and a round pommel',4000,$none)
 Staff           =@($G,'Staff','tall straight wooden quarterstaff with iron end caps, iron bands and a leather grip wrap in the middle',4000,$pole)
}
New-Item -ItemType Directory -Force "$gen\logs" | Out-Null
foreach($n in $Names)
{
    $w=$W[$n];if(!$w){"BATCH $n unknown";continue}
    $log="$gen\logs\$n.log"
    try
    {
        if($Steps -contains 'ref'){& $py -I "$PSScriptRoot\comfy_run.py" ref $n $w[2] $Seed *>> $log;if($LASTEXITCODE){throw 'ref failed'}}
        if($Steps -contains 'mesh')
        {
            $p=if($Preset){$Preset}else{'hq'}
            $args2=@('mesh',$n,'56',"preset=$p")+$w[4]
            & $py -I "$PSScriptRoot\comfy_run.py" @args2 *>> $log
            if($LASTEXITCODE){"BATCH $n hq failed, retrying with fast" | Tee-Object -Append $log; & $py -I "$PSScriptRoot\comfy_run.py" mesh $n 56 preset=fast *>> $log; if($LASTEXITCODE){throw 'mesh failed'}}
        }
        if($Steps -contains 'fit')
        {
            $out="$gen\fit\$n"
            & $blender -b --factory-startup -P "$PSScriptRoot\fit.py" -- "$gen\glb\$n.glb" $w[0] $w[1] $out $n $w[3] ([int]($w[3]/4)) *>> $log
            if(!(Test-Path "$out\$n.fbx")){throw 'fit failed'}
        }
        if($Steps -contains 'stage')
        {
            $dst="$tree\Assets\WeaponArt\$n";New-Item -ItemType Directory -Force $dst|Out-Null
            Copy-Item "$gen\fit\$n\$n.fbx","$gen\fit\$n\${n}_Base.png","$gen\fit\$n\${n}_Mask.png" $dst
            if(Test-Path "$gen\fit\$n\${n}_Normal.png"){Copy-Item "$gen\fit\$n\${n}_Normal.png" $dst}
        }
        "BATCH $n ok " + ((Select-String -Path $log -Pattern 'FIT (orientation|new length|straightened|tris)' | Select-Object -Last 4 | ForEach-Object {$_.Line}) -join ' | ')
    }
    catch{"BATCH $n FAILED: $_ (log $log)"}
}
