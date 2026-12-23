# How each creature's blows grow out of one another. A line: the blow it grows out of, what became of that blow, what follows, the seconds
# from the hand-over to the next blow landing (two of them: a quick one, and one held back to be guarded too early), and how likely it is.
#   any: whatever happened   miss: it touched nobody   hit: it hurt   block: a raised guard took it   parry: it was turned aside
# What sweeps a flank follows only when they have gone round it; the rest only when they are still before it and in its reach.
# most: blows in one string. restraint: the weight of leaving it there. breath: seconds more it rests for each blow of a string beyond the first.
# The heaviest blows end a string when they miss: that is the opening.
def _(most, restraint, breath, text):
    out = []
    for l in text.strip().splitlines():
        a, rest = l.split(':'); on = 'any'
        for w in rest.split(','):
            q = w.split()
            if q[0] in ('any', 'miss', 'hit', 'block', 'parry'): on = q.pop(0)
            for i, t in enumerate(q[1].split('/')): out.append(dict(after=a.strip(), on=on, next=q[0], beat=float(t), weight=(float(q[2]) if len(q) > 2 else 1.) * (.5 if i else 1)))
    return dict(most=most, restraint=restraint, breath=breath, links=out)
STRINGS = dict(
# Quick, spiteful, never where it was: slash and slash back, dirt in the eyes and then the big one, ducks under a parry.
Scavenger=_(3, 0.65, 0.75, '''
    Swing: any Reverse .34/.62 1.4, Whirl .38, miss Ankles .52, hit Jab .40, block Kick .32 1.5
    Reverse: any Swing .44, Whirl .34, miss Leap .60, hit Overhead .74 .8, block Kick .32 1.5
    Jab: any Swing .42 1.2, Kick .32 .6, miss Leap .58, block Ankles .52
    Ankles: any Reverse .38, Whirl .38, hit Overhead .70
    Kick: any Jab .32, hit Overhead .66 1.3, Swing .44
    Whirl: any Jab .38, miss Leap .56
    Overhead: block Kick .44
    Parried: parry Ankles .62 0.23'''),
# It remembers the forms and has forgotten the pauses: a drill with the count gone wrong.
Skeleton=_(3, 0.7, 0.7, '''
    Swing: any Reverse .42/.78 1.4, Whirl .42, miss Reap .62, block Thrust .54
    Reverse: any Swing .52, Whirl .38, miss Lurch .70, hit Thrust .50, block Reap .60
    Reap: any Reverse .46/.80, hit Overhead .84
    Thrust: miss Reverse .52, Whirl .44, hit Reap .62
    Whirl: any Thrust .54, miss Lurch .68
    Parried: parry Swing .66 0.16, Overhead .95 0.098'''),
# A swordsman still. The blade never stops: slash into slash into the thrust; the boot to a shield; the long wait above the head.
Knight=_(4, 0.4, 0.75, '''
    Swing: any Reverse .42/.80 1.5, Whirl .44, miss Thrust .60, hit Reap .62, block Boot .38 1.6
    Reverse: any Swing .54, Whirl .42, miss Judgement .82, hit Overhead .90, Thrust .56, block Boot .38 1.6
    Reap: any Reverse .48, Whirl .46, hit Overhead .86, block Thrust .60
    Thrust: miss Reverse .54, Whirl .46, hit Swing .62, block Boot .42 1.4
    Boot: any Swing .50, hit Overhead .82/1.10, Thrust .56
    Whirl: any Thrust .60, miss Judgement .80
    Overhead: block Boot .50
    Parried: parry Swing .70 0.2, Overhead 1.0 0.13'''),
# Weight that has started to move and cannot be told to stop: one shoulder through, then the other.
Brute=_(3, 0.6, 1.2, '''
    Crush: any Hook .52 1.3, Sweep .56, miss Gore .78, hit Stomp .66, block Hook .46
    Backhand: any Hook .46/.84 1.3, Sweep .52, miss Gore .78, hit Smash 1.15 .7
    Hook: any Backhand .52 1.3, Sweep .50, hit Drive .66, Crush .70, block Drive .62 1.4
    Drive: any Sweep .56, miss Hook .56, block Hook .54
    Gore: any Sweep .54, miss Stomp .60, hit Crush .74
    Stomp: any Sweep .54, Gore .74, hit Crush .72
    Sweep: any Stomp .60 .7, Gore .72, hit Crush .74
    Parried: parry Hook .72 0.2, Smash 1.25 0.098'''),
# It does not decide, it worries: bite, shake, paw, and round again on whoever steps off the line.
Hound=_(3, 0.6, 0.75, '''
    Bite: any Snap .34, Swipe .38/.64, Harry .36, HarryR .36, miss Lunge .46, hit Rake .56, block Swipe .36
    Snap: any Swipe .38, Harry .36, HarryR .36, miss Lunge .46, hit Rake .56
    Swipe: any Bite .32 1.2, Harry .38, HarryR .36, miss Lunge .46, block Snap .34
    Rake: any Harry .38, HarryR .38, hit Snap .34, Bite .32
    Lunge: any Harry .36, HarryR .36, miss Swipe .42, hit Snap .32 1.6
    Harry: any Swipe .44, hit Rake .60
    HarryR: any Swipe .44, hit Rake .60
    Parried: parry Rake .64 0.2'''),
# Feet first, then the mouth: a leg to pin, a leg to find, and the fangs while you look at the legs.
Spider=_(3, 0.6, 0.7, '''
    Stab: any Bite .36/.62 1.2, Whirl .34, miss Lash .48, hit Flurry .44, block Slam .70
    Bite: any Stab .40, Whirl .34, miss Lash .48, hit Flurry .44
    Lash: any Whirl .34, miss Stab .42, hit Bite .36 1.5
    Flurry: any Bite .36, Whirl .36, hit Slam .70
    Slam: any Whirl .38, hit Bite .42
    Venom: any Lash .48, Stab .42, Whirl .36
    Whirl: any Bite .46, miss Lash .52
    Parried: parry Slam .78 0.2'''),
Broodmother=_(4, 0.5, 1, '''
    Stab: any Bite .46/.80 1.2, Whirl .44, miss Lash .60, hit Flurry .54, block Slam .90
    Bite: any Stab .50, Whirl .44, miss Lash .60, hit Flurry .54, block Brood .95 .7
    Lash: any Whirl .44, miss Stab .52, hit Bite .46 1.5
    Flurry: any Bite .46, Whirl .46, hit Slam .90
    Slam: any Whirl .48, hit Bite .52, block Brood .95
    Venom: any Lash .60, Stab .52, Whirl .46
    Whirl: any Bite .58, miss Lash .64
    Brood: any Lash .62, Bite .52
    Parried: parry Slam .98 0.26'''),
# Never still in the air: strikes, is thrown off by its own strike, and comes back on the turn.
Bat=_(2, 0.6, 0.5, '''
    Bite: any Rake .42, Wheel .32, hit Buffet .44, block Buffet .40
    Rake: any Bite .34/.60, Wheel .32, hit Buffet .42, block Buffet .40
    Lunge: any Wheel .34, miss Shriek .60, hit Rake .42 1.4
    Buffet: any Bite .38, miss Shriek .60, hit Lunge .50 1.3
    Shriek: hit Lunge .50, Bite .40
    Wheel: any Rake .42, hit Bite .40
    Parried: parry Buffet .52 0.2'''),
# All appetite: what the tongue brings in the lid shuts on.
Mimic=_(3, 0.6, 0.7, '''
    Chomp: any Rake .46, Buck .46, miss Lash .64, hit Gnash .46 1.3, block Slam .78
    Gnash: any Rake .46, Buck .46, miss Lash .64, hit Gulp .90
    Rake: any Gnash .46, Buck .46, miss Crash .78, hit Chomp .56/.86, block Thrash .60
    Lash: any Gnash .46, Buck .46, hit Chomp .50 2, Gulp .86, block Rake .48
    Thrash: any Gnash .46, Buck .46, miss Crash .78, hit Chomp .56
    Slam: any Buck .46, miss Lash .64, hit Chomp .58
    Buck: any Rake .50, miss Crash .78
    Crash: any Buck .46, hit Gnash .48
    Parried: parry Thrash .66 0.16, Gulp 1.0 0.098'''),
# A hill that leans: what the head has begun the forefeet finish, and the club answers whoever walks round.
Crystalback=_(3, 0.6, 0.85, '''
    Headbutt: any Gore .64/.98, Tailsweep .58, hit Stomp .58, block Trample .54 1.3
    Gore: any Stomp .58, Tailsweep .58, miss Headbutt .58, hit Trample .54, block Headbutt .56
    Charge: any Tailsweep .58, miss Headbutt .60, hit Trample .54
    Tailsweep: any Headbutt .56, miss Trample .56, hit Stomp .58
    Stomp: any Headbutt .56, Tailsweep .58, hit Quake 1.0 .7, block Bristle .58
    Trample: any Gore .62, Tailsweep .58, block Bristle .58
    Bristle: any Headbutt .54, Tailsweep .58, hit Trample .54
    Parried: parry Gore .76 0.16, Bristle .64 0.13'''),
# Digging, and you are what it digs: hand over hand, low, then through.
Burrower=_(4, 0.6, 0.65, '''
    Rake: any Creep .40 1.3, Tailwhip .44, miss Spring .66, hit Maul .76, block Bite .42
    Creep: any Bite .42/.70, Tailwhip .44, miss Spring .66, hit Scythe .66
    Bite: any Creep .40, Tailwhip .44, miss Spring .66, hit Rake .42, block Scythe .66
    Scythe: any Bite .44, Tailwhip .44, hit Rake .44
    Spring: any Tailwhip .44, miss Rake .46, hit Creep .42 1.4
    Maul: any Tailwhip .46, hit Bite .46
    Tailwhip: any Creep .42, Bite .44, miss Spring .66
    Erupt: hit Rake .46
    Parried: parry Scythe .70 0.23'''),
# Not anger: a machine with its weight already on the other foot. Each stroke winds the next.
Sentinel=_(3, 0.7, 0.9, '''
    Piston: any ArmSweep .74, Turnabout .58, miss Advance .66, hit Hammerfall 1.0, block Bulwark .46 1.4
    Hammerfall: any Turnabout .58, block Piston .54
    ArmSweep: any Piston .54/.90, Turnabout .58, miss Advance .66, hit Vent .74, block Bulwark .46 1.4
    Bulwark: any ArmSweep .70, Turnabout .58, hit Piston .50 1.4
    Slam: any Turnabout .60
    Vent: any ArmSweep .72, Turnabout .58, hit Piston .52
    Advance: any Turnabout .58, miss Piston .56, hit ArmSweep .74
    Turnabout: any Piston .60, hit ArmSweep .76
    Parried: parry Hammerfall 1.15 0.16, Bulwark .62 0.16'''),
# Ten legs and one appetite: the front end has not finished when the back end begins.
Deepcrawler=_(4, 0.55, 0.7, '''
    Snip: any Flurry .44, BodySweep .54, miss Lash .50, hit Scythe .58, block Impale .78
    Flurry: any Snip .38, BodySweep .54, miss Scuttle .58, hit Impale .78
    Lash: any BodySweep .54, miss Snip .40, hit Flurry .46 1.3
    Scythe: any Snip .42/.72, BodySweep .54, miss Lash .52, hit Flurry .48
    Scuttle: any BodySweep .54, miss Snip .42, hit Flurry .46
    BodySweep: any Snip .44, Flurry .48, miss Scuttle .60
    Impale: any BodySweep .56, hit Snip .46
    Descend: hit Flurry .50
    Parried: parry Scythe .70 0.13, Curl .46 0.098'''))
# What the blows that travel (lively.py) add to it: a charge that arrives keeps going, and whoever steps back out of a blow is come after.
def also(name, text): STRINGS[name]['links'] += _(0, 0, 0, text)['links']
also('Scavenger', """
    Swing: miss Rush .62 .8
    Reverse: miss Tumble .74 .9
    Rush: any Reverse .36 1.3, Whirl .38, miss Ankles .54, hit Kick .36, block Tumble .74
    Tumble: any Swing .42 1.2, Kick .36, hit Overhead .72, block Jab .38
    HitAndRun: miss Rush .64, block Leap .60""")
also('Skeleton', """
    Swing: miss Reel .80 .8
    Whirl: miss Dervish .66 .7
    Reel: any Reverse .44 1.4, miss Reap .62, hit Thrust .52, block Whirl .44
    Dervish: any Thrust .56, Swing .54, miss Reel .80""")
also('Knight', """
    Swing: miss CrossL .58 .9
    Reverse: miss CrossR .58 .9
    Whirl: miss Tempest .74 .7
    Boot: hit Onslaught .84 .6
    Onslaught: any Reverse .56, Whirl .48, hit Overhead .88, block Boot .44 1.4
    CrossL: any Reverse .44/.80 1.4, miss Thrust .60, block Boot .40
    CrossR: any Swing .54 1.3, miss Reap .64, block Boot .40
    Tempest: any Thrust .62, miss Judgement .84, hit Swing .56""")
also('Brute', """
    Crush: miss Haymaker .84 .8
    Hook: miss Haymaker .84 .8
    Stampede: any Sweep .58, hit Stomp .68, block Hook .56 1.3
    Haymaker: any Backhand .56 1.3, Sweep .56, miss Gore .80, hit Drive .68
    Quake: any Sweep .60, hit Stomp .70""")
also('Hound', """
    Bite: miss Pounce .60 .9
    Swipe: miss SpringL .48 .8, SpringR .48 .8
    Snap: miss SpringL .48 .8, SpringR .48 .8
    Zigzag: any Snap .34 1.3, Harry .38, HarryR .38, miss Lunge .48, hit Rake .56, block SpringL .48, SpringR .48
    SpringL: any Swipe .38, Harry .38, miss Pounce .60, hit Snap .34, block SpringR .48
    SpringR: any Swipe .38, HarryR .38, miss Pounce .60, hit Snap .34, block SpringL .48
    Pounce: any Bite .34 1.2, Harry .38, HarryR .38, hit Snap .34, miss Zigzag .62""")
SPIN = """
    Stab: miss SpringL {b} .8, SpringR {b} .8
    Bite: miss Skitter {c} .8
    Skitter: any Stab {a} 1.2, Whirl {a}, miss Lash {b}, hit Flurry {b}, block SpringL {b}, SpringR {b}
    SpringL: any Bite {a} 1.3, Whirl {a}, miss Lash {b}, hit Flurry {b}
    SpringR: any Bite {a} 1.3, Whirl {a}, miss Lash {b}, hit Flurry {b}
    Drop: any Bite {a}, Whirl {a}, miss Skitter {c}"""
also('Spider', SPIN.format(a='.42', b='.50', c='.62')); also('Broodmother', SPIN.format(a='.52', b='.62', c='.80'))
also('Bat', """
    Bite: miss Swoop .66 .9
    Swoop: any Bite .40 1.3, Wheel .36, hit Buffet .46
    Flyby: any Wheel .40, miss Swoop .70, hit Rake .46""")
also('Mimic', """
    Chomp: miss SpringL .54 .7, SpringR .54 .7
    Gnash: miss Bounding .80 .8
    Bounding: any Gnash .48 1.3, Buck .48, hit Gulp .90, block Thrash .62
    SpringL: any Chomp .58, Buck .48, hit Gnash .48, block SpringR .54
    SpringR: any Chomp .58, Buck .48, hit Gnash .48, block SpringL .54""")
also('Crystalback', """
    Headbutt: miss Pounce .74 .8
    Gore: miss Swerve .84 .7
    Swerve: any Stomp .60, Tailsweep .60, hit Trample .56, block Headbutt .58
    Pounce: any Headbutt .58, Tailsweep .60""")
also('Burrower', """
    Rake: miss SpringL .50 .8, SpringR .50 .8
    Creep: miss Weave .64 .8
    Weave: any Creep .42 1.3, Tailwhip .46, miss Spring .68, hit Maul .78, block Bite .44
    SpringL: any Rake .44, Tailwhip .46, hit Creep .42, block SpringR .50
    SpringR: any Rake .44, Tailwhip .46, hit Creep .42, block SpringL .50""")
also('Sentinel', """
    Piston: miss Haul .84 .8
    ArmSweep: miss Vault .84 .6
    Haul: any Piston .58, Turnabout .60, hit Hammerfall 1.0, block Bulwark .50
    Vault: any Turnabout .62, hit Piston .60""")
also('Deepcrawler', """
    Snip: miss Coil .72 .8
    Flurry: miss Sidewind .66 .8
    Sidewind: any Flurry .46 1.3, BodySweep .56, miss Lash .52, hit Scythe .60
    Coil: any Snip .42, BodySweep .56, miss Scuttle .60, hit Flurry .48""")
# The Drowned Cathedral's own creatures (Art/Cathedral/Creatures) keep the clips they have: no joining clip is made for them, the game leads one
# blow over into the other as it runs. (Vigil Saint and Votive have a single blow each, and nothing to join it to.)
CATHEDRAL = dict(
Relicback=_(3, 0.6, 0.7, '''
    RelicPinch: miss RelicRush .56, hit RelicRush .62 .4
    RelicRush: any RelicPinch .42 1.5'''),
Penitent=_(2, 0.7, 1, '''
    PenitentClutch: any PenitentStaff .90, hit PenitentStaff .80 .6
    PenitentStaff: any PenitentClutch .66, block PenitentClutch .60 1.5'''),
SluiceEel=_(3, 0.6, 0.8, '''
    EelBite: any EelLash .56 1.2, block EelLash .50
    EelLash: any EelBite .46, hit EelBite .42 1.4'''),
Immured=_(4, 0.45, 0.95, '''
    ImmuredRake: any ImmuredRend .62 1.4, miss ImmuredPounce .62
    ImmuredRend: any ImmuredRake .40 1.4, miss ImmuredPounce .64
    ImmuredPounce: any ImmuredRake .40 1.6, hit ImmuredRend .60
    ImmuredHalo: any ImmuredPounce .70'''))
