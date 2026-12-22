# Build queue item 7: generate, fit and stage a list of weapons (reference image -> Pixal3D -> Blender fit -> Assets/WeaponArt).
#   .\Art\Weapons\batch.ps1 -Names IronDagger,IronMace [-Steps ref,mesh,fit,stage] [-Seed 7]
# The table below holds each weapon's prompt, its old model (sheet and object) and its own Pixal3D node settings.
# Preset hq is the person's High Quality workflow (their first choice); fast is Fast Generation (retries).
param([string[]]$Names,[string[]]$Steps=@('ref','mesh','fit','stage'),[int]$Seed=7,[string]$Preset='')
$ErrorActionPreference='Continue'   # native tools write warnings to stderr
$tree=Split-Path (Split-Path $PSScriptRoot)
$gen='C:\Users\Titan\Documents\Dungeon-weapons-gen'
$py='C:\Users\Titan\AppData\Local\Comfy-Desktop\ComfyUI-Installs\ComfyUI\ComfyUI\.venv\Scripts\python.exe'
# fit overrides found by review: a named turn of the head, and how to press a puffed or doubled shell flat
$Force=@{IronGlaive='a2n0,shaft,flat';StormSpear='a2n2,shaft,flat';TowerShield='longz,keepbend,thinboard';Orb='headup';Claws='islandfirst';Relic='headup';HeavyCrossbow='boxfit';Greatshield='boxfit,backgrip';WoodenShield='rimcrop,turnface,quarter,shifty=0.037';Ward='rimcrop,turnface,backgrip';MirroredBuckler='rimcrop,shifty=0.011';OakheartStaff='headup,shaft,trimpole';IronScimitar='swapbend';IronSabre='keepbend,onebow'}
$blender='C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe'
$S="$tree\Assets\Resources\Starter\StarterArms.fbx";$A="$tree\Assets\Resources\Loadout\Armory.fbx";$G="$tree\Assets\Resources\Loadout\StartGear.fbx"
# Long hafts get a finer remesh grid so the head keeps its detail; small pieces keep the template grid.
$pole=@('241.resolution=1024');$none=@()
$Table=@{
 IronSword       =@($S,'IronSword','plain iron arming sword with a straight double-edged fullered blade, simple straight iron crossguard, leather-wrapped one-hand grip and a round iron wheel pommel',5000,$none)
 IronBroadsword  =@($S,'IronBroadsword','iron broadsword with a broad straight double-edged blade with a wide fuller and a rounded point, straight crossguard, leather-wrapped one-hand grip and a pear-shaped iron pommel',5000,$none)
 IronLongsword   =@($S,'IronLongsword','iron longsword with a long slender straight double-edged blade, long straight crossguard, long hand-and-a-half leather-wrapped grip and a pear-shaped iron pommel',5000,$none)
 IronShortsword  =@($S,'IronShortsword','short stiff iron sword with a short straight blade tapering to a sharp stabbing point, short crossguard, leather grip and a flat iron cap pommel',4000,$none)
 IronGreatsword  =@($S,'IronGreatsword','two-handed iron greatsword with a very long wide fullered blade, an unsharpened ricasso above a broad straight crossguard with short langets, a very long leather two-hand grip and a heavy iron pommel',6000,$none)
 IronKatana      =@($S,'IronKatana','iron katana with a clearly curved single-edged blade that bends backward in a smooth arc along its whole length like a crescent, a small round iron disc guard, a long black cord-wrapped two-hand grip and a plain iron end cap',5000,$none)
 IronScimitar    =@($S,'IronScimitar','!a scimitar sword: a single-edged blade with a moderate even curve, a shallow arc whose tip sits about a hand width off the line of the grip, slightly wider near the point, short straight crossguard, dark leather grip, small pommel',5000,$none)
 IronSabre       =@($S,'IronSabre','!a cavalry sabre: a long gently curved single-edged blade, a brass stirrup hilt with a D-shaped knuckle bow running from the crossguard down to the pommel around the hand, dark leather grip',5000,$none)
 IronRapier      =@($S,'IronRapier','!a rapier: a very long thin straight double-edged blade, a swept hilt of curving iron bars and rings wrapped around the hand, long straight quillons, wire-wrapped grip, round pommel',5000,$none)
 IronDagger      =@($S,'IronDagger','plain iron dagger with a short double-edged blade with a raised midrib, a small iron crossguard, a dark wooden grip and an iron cap pommel',3000,$none)
 IronBattleaxe   =@($S,'IronBattleaxe','iron battleaxe with one curved bearded iron axe blade on one side of a long straight dark ash wooden haft, a leather grip wrap near the bottom, an iron butt cap',5000,$pole)
 IronGreataxe    =@($S,'IronGreataxe','two-handed iron greataxe with one huge crescent iron axe blade on one side at the top of a very long straight dark ash wooden haft, two leather grip wraps, an iron butt cap',6000,$pole)
 IronWarhammer   =@($S,'IronWarhammer','medieval war hammer standing upright seen from the side: a long perfectly straight wooden haft, at the top a small compact iron head with a short square hammer face on one side and a slightly curved pointed beak on the other side, iron langets down the haft, leather grip wrap',5000,$pole)
 IronMace        =@($S,'IronMace','flanged iron mace standing upright seen from the side: a short straight wooden handle, on top a compact iron head made of thick vertical flanges set evenly around a central core, three flanges visible from the side, leather grip, small iron knob at the bottom',4000,$none)
 IronSpear       =@($S,'IronSpear','iron spear with a leaf-shaped iron spearhead on a long socket at the top of a very long straight dark ash wooden shaft, leather grip wrap, an iron butt spike',5000,$pole)
 IronHalberd     =@($S,'IronHalberd','iron halberd with an axe blade on one side, a hook spike on the other side and a long spear point on top, mounted on a very long straight dark wooden pole with iron langets',6000,$pole)
 IronGlaive      =@($S,'IronGlaive','!a glaive polearm standing upright: a long straight wooden pole, and fixed on its top end a big single-edged steel blade shaped like a long machete blade, as long as a forearm, its edge curving gently, iron socket where blade meets pole, iron butt cap at the bottom',5000,$pole)
 ApprenticeStaff =@($S,'ApprenticeStaff','!a plain wooden walking staff: one straight slender oak pole, at the top a gnarled wooden knob holding a round grey stone, a short leather grip wrap, iron foot cap, no crossbars',5000,$pole)
 PilgrimsScepter =@($S,'PilgrimsScepter','short pilgrim scepter, a one-handed dark wooden rod with a small cast bronze head shaped like a simple sun disc, leather grip and an iron end cap',4000,$none)
 Battleaxe       =@($A,'Battleaxe','steel battleaxe with one large curved bearded blade and a small back spur on a long straight dark wooden haft, iron langets, leather grip wrap',5000,$pole)
 Dagger          =@($A,'Dagger','steel dagger with a short leaf-shaped double-edged blade, a small crossguard and a leather-wrapped grip with a round pommel',3000,$none)
 Greatsword      =@($A,'Greatsword','two-handed steel greatsword with a very long broad fullered blade, a wide straight crossguard, a long leather hand-and-a-half grip and a heavy round pommel',6000,$none)
 Spear           =@($A,'Spear','steel spear: a very long straight ash shaft with a symmetrical leaf-shaped spearhead at the top, both edges of the head identical, no hooks, no side blades, leather grip, iron butt spike',5000,$pole)
 Warhammer       =@($A,'Warhammer','!a long two-handed war hammer: a perfectly straight long wooden haft, at its top a small square steel hammer head with a flat striking face on one side and a long tapering spike on the opposite side, iron langets, leather grip near the bottom',5000,$pole)
 Mace            =@($G,'Mace','flanged steel mace standing upright seen from the side: a straight wooden handle, on top a compact steel head made of thick vertical flanges set evenly around a central core, three flanges visible from the side, leather grip and a round pommel',4000,$none)
 Symbol          =@($G,'Symbol','small brass holy symbol, a flat cast brass sunburst disc with straight rays on a short dark wooden handle, worn and dull',3000,$none)
 WoodenBow       =@($S,'WoodenBow','!a simple unstrung wooden bow, no bowstring at all, one smooth dark wooden stave shaped like a shallow C, a leather-wrapped grip in the middle, small notched tips',4000,$pole)
 Longbow         =@($A,'Longbow','!a tall unstrung english longbow, no bowstring at all, one long slender yew stave that is almost straight with a very gentle even curve, horn nocks at both tips, a leather-wrapped grip in the middle',4000,$pole)
 WoodenShield    =@($S,'WoodenShield','round wooden shield seen from the front, planks of dark oak bound with an iron rim and a domed iron boss in the centre, worn and scratched',4000,$none)
 Ward            =@("$gen\old\Ward.obj",'Ward','!a perfectly circular round oak shield seen straight from the front, a flat disc of oak planks with an iron rim around the circle and a round iron boss in the middle',4000,$none)
 TowerShield     =@("$gen\old\TowerShield.obj",'TowerShield','tall rectangular iron-faced tower shield seen from the front, riveted iron plates over oak, slightly curved, reaching from knee to chin',5000,$none)
 Greatshield     =@("$gen\old\Greatshield.obj",'Greatshield','!a large flat rectangular wooden pavise shield seen straight from the front, one flat solid board of oak planks with iron bands across it and an iron rim, perfectly flat, no gaps',5000,$none)
 MirroredBuckler =@("$gen\old\MirroredBuckler.obj",'MirroredBuckler','small round iron buckler seen from the front, its face covered with a polished silvery mirror-like crystal plate inside an iron rim',3000,$none)
 BastardSword    =@("$gen\old\BastardSword.obj",'BastardSword','steel bastard sword with a long straight double-edged blade, a straight crossguard, a hand-and-a-half leather grip and a pear-shaped pommel',5000,$none)
 Zweihander      =@("$gen\old\Zweihander.obj",'Zweihander','two-handed zweihander sword with a very long straight blade, a leather-covered ricasso with two small parrying hooks below a wide straight crossguard, a very long grip and a heavy pommel',6000,$none)
 ColossalBlade   =@("$gen\old\ColossalBlade.obj",'ColossalBlade','colossal crude iron greatsword, a huge thick slab-like blade nearly as tall as a man, a heavy plain crossguard and a long leather two-hand grip',6000,$none)
 Emberbrand      =@("$gen\old\Emberbrand.obj",'Emberbrand','enchanted steel sword with a straight blade carrying a thin glowing orange ember vein down its centre, a dark iron crossguard and leather grip',5000,$none)
 StormSpear      =@("$gen\old\StormSpear.obj",'StormSpear','!an enchanted spear standing upright: one perfectly straight very long dark wooden shaft, a symmetrical long steel leaf-shaped spearhead on top, two thin pale blue crystal rings tight around the shaft just below the head with nothing sticking out sideways, an iron butt spike',5000,$pole)
 BoneScythe      =@("$gen\old\BoneScythe.obj",'BoneScythe','!a farm scythe standing upright: a long straight black wooden snath, at its top end one long curved pale bone blade sticking out to one side at a right angle like a hook, a short side handle partway down the snath, nothing else',5000,$pole)
 ArchmageStaff   =@("$gen\old\ArchmageStaff.obj",'ArchmageStaff','!a tall mage staff standing upright: one perfectly straight dark wooden pole of even thickness, brass rings along it, its top end split into three short curved wooden prongs holding a clear crystal, a leather grip',5000,$pole)
 Greatstaff      =@("$gen\old\Greatstaff.obj",'Greatstaff','!a very tall greatstaff standing upright: one perfectly straight thick wooden pole of even thickness with heavy iron bands along it, crowned at the top by a compact cluster of pale crystals in an iron cup',5000,$pole)
 OakheartStaff   =@("$gen\old\OakheartStaff.obj",'OakheartStaff','!a seasoned oak staff standing upright: one perfectly straight solid oak pole in one piece, bound with a few brass bands, a rounded brass cap on the top end, a leather grip',4000,$pole)
 Wand            =@("$gen\old\Wand.obj",'Wand','short pale ashwood wand tipped with a small blue glass bead, a carved grip',2500,$none)
 Orb             =@("$gen\old\Orb.obj",'Orb','!a clear glass orb sitting in a small brass cup on top of a short straight dark wooden handle, the handle pointing straight down, one solid piece',3000,$none)
 Chime           =@("$gen\old\Chime.obj",'Chime','!a small solid brass hand bell with a short turned wooden handle on top, the bell mouth facing down, one solid piece',3000,$none)
 Relic           =@("$gen\old\Relic.obj",'Relic','small brass reliquary box with a little crystal window and a short handle, worn gilt-free brass',3000,$none)
 Talisman        =@("$gen\old\Talisman.obj",'Talisman','carved round stone disc talisman with a small glowing ember bead set in it, hanging on a short leather cord',3000,$none)
 Grimoire        =@("$gen\old\Grimoire.obj",'Grimoire','closed thick leather-bound book of spells with iron corner guards and a strap clasp',3000,$none)
 Gauntlet        =@("$gen\old\Gauntlet.obj",'Gauntlet','!a single medieval plate gauntlet for one hand seen from the back of the hand, the fingers curled into a fist, thick solid overlapping iron plates over the fingers and the back of the hand, a flared cuff, faint carved runes, one solid piece',3000,$none)
 Cestus          =@("$gen\old\Cestus.obj",'Cestus','!a single ancient boxing cestus for one hand seen from the back of the hand: thick leather straps wound around the hand and wrist with a band of iron studs across the knuckles, compact, one solid piece',3000,$none)
 Claws           =@("$gen\old\Claws.obj",'Claws','iron claw weapon, three long curved iron blades fixed to a band strapped over the knuckles',3000,$none)
 HeavyCrossbow   =@("$gen\old\HeavyCrossbow.obj",'HeavyCrossbow','!a heavy medieval crossbow seen from the side: a thick straight wooden stock, a short thick steel bow across the front end, a trigger under the stock, an iron winding crank at the back, one solid piece',5000,$none)
 Staff           =@($G,'Staff','!a plain quarterstaff: one perfectly straight long round wooden pole of even thickness, iron caps on both ends, two thin iron bands and a leather grip wrap in the middle, nothing else',4000,$pole)
}
# Not long and thin: the reference picture is not held to the single-long-subject check.
# Round and compact things take the plain picture set-up: the long style's 'tip at the top' grows a spike on them
$round=@('WoodenShield','Ward','TowerShield','Greatshield','MirroredBuckler','Orb','Chime','Relic','Talisman','Grimoire','Gauntlet','Cestus','Claws','HeavyCrossbow','Symbol')
$bladed=@('IronSword','IronBroadsword','IronLongsword','IronShortsword','IronGreatsword','IronKatana','IronScimitar','IronSabre','IronRapier','IronDagger','IronBattleaxe','IronGreataxe','IronSpear','IronHalberd','IronGlaive','Battleaxe','Dagger','Greatsword','Spear','BastardSword','Zweihander','ColossalBlade','Emberbrand','StormSpear','BoneScythe','Claws')
$edge1=@('IronKatana','IronScimitar','IronSabre','IronGlaive')   # the axes came out double-bitted: both edges sharpen
New-Item -ItemType Directory -Force "$gen\logs" | Out-Null
foreach($n in $Names)
{
    $w=$Table[$n];if(!$w){"BATCH $n unknown";continue}
    $log="$gen\logs\$n.log"
    try
    {
        if($Steps -contains 'ref'){$long=if($round -contains $n){0}else{1.8};& $py -I "$PSScriptRoot\comfy_run.py" ref $n $(if($round -contains $n -and -not $w[2].StartsWith('!')){'!'+$w[2]}else{$w[2]}) $Seed $long *>> $log;if($LASTEXITCODE){throw 'ref failed'}}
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
            $fo=if($Force[$n]){$Force[$n]}elseif($w[4].Count){'headup,shaft'}elseif($n -match 'Scimitar|Sabre|Katana'){'keepbend'}else{''}
            # Blender touch-up for edged weapons only: flat cheeks, blades tapered to a crisp edge (textures untouched)
            if($bladed -contains $n){$fo=(@($fo,'touch')+$(if($edge1 -contains $n){'edge1'}else{@()}) | Where-Object {$_}) -join ','}
            & $blender -b --factory-startup -P "$PSScriptRoot\fit.py" -- "$gen\glb\$n.glb" $w[0] $w[1] $out $n $w[3] ([int]($w[3]/4)) $fo *>> $log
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

