"""The Last Sovereign of Kista. A dead king four metres tall in full plate, with a sword nobody else could lift; at half his life the stone in his
breast bursts and the blue fire of the dead comes out of him. The moments named here (`at`) are the ones SovereignSound.cs times the fight to."""
from deep import *
W = 'The Last Sovereign'
def on(name, what, **k): return cue(name, W, what, **{'wet': .2, 'room': 2.2, **k})
grunt = lambda d, f, top=1.6, jaw=.5: u(king(d, L(d, (0, f), (d * .25, f * 1.25), (d, f * .7)), L(d, (0, 0), (d * .14, top), (d * .45, top * .7), (d, 0)), L(d, (0, .1), (d * .25, jaw), (d, .1))))

# ==== The sword
@on('KingSwing', 'A one-handed cut. The greatsword goes across in front of him, fastest a third of a second in; his plates shift behind it.')
def _(d): return mix(d, (sweepblade(d, .30, 1., R(.9, 1.1)), 0, 1), (plates(.6, 2, .02, .12, 240, 520), 0, .22), (u(steel(.6, 3)) * hump(.6, .05, .2, .22, .6), .1, .07))
@on('KingCleave', 'Both hands, from over his head. A slow heavy lift, then the whole weight of the blade comes down.')
def _(d): return mix(d, (leather(.4, hump(.4, 0, .1, .3, .4)), 0, .35), (plates(.7, 4, 0, .3), 0, .4), (sweepblade(d, .42, 1.5, 1.05), 0, 1.15), (cloak(.6, 2, 1.2), .34, .25))
@on('KingThrust', 'The point goes straight in: hardly any wake, a hiss of edge, and his front foot stamping behind it.')
def _(d): return mix(d, (sweepblade(d, .20, .7, 1.25), 0, 1), (u(blade(.45, .2, 500, 1700, .15, 700)), 0, .3), (u(thud(.3, 74, .06)), .19, .5), (clack(300), .2, .28))
@on('KingStone', 'The blade misses you and stops dead in the marble floor: stone cracks, the steel clangs and shudders, chips scatter.', loud=-13.5)
def _(d): return mix(d, (boom(46, 1., .15), 0, 1.), (rend(.6, 1.), 0, 1.), (u(steel(2.3, 1.2, 1900)), .003, .75), (rubble(2.2, 16, .06, .35), .04, .3))
@on('KingTouch', 'The point of the sword comes to rest on the flagstones: a small, heavy tick and a short scrape.')
def _(d): return mix(d, (u(piece(1.6)), 0, .8), (u(steel(.7, 4, 2000, 2)), .001, .55), (u(thud(.2, 95, .025)), 0, .5), (scrapestone(.25, hump(.25, 0, .03, .08, .25), 1.6), .03, .22))
@on('KingPlant', 'He drives the sword point-first into the floor to a hand\'s depth and leaves it there, shuddering.', loud=-14)
def _(d): q = T(2.5); return mix(d, (boom(40, 1.4, .22), 0, 1.2), (rend(.7, 1.4), 0, 1.), (u(steel(2.5, 1., 1500)) * (1 + .7 * np.sin(2 * np.pi * (27 * q - 1.7 * q * q)) * np.exp(-q * 1.6)), .006, .8), (rubble(2.4, 22, .08, .4, (.7, 2.2)), 0, .32))
@on('KingDraw', 'He tears it out again: it grinds in the stone, comes free, and the long blade sings in the air.')
def _(d): g = L(.5, (0, .2), (.3, .6), (.41, 1), (.45, .1), (.5, 0)); return mix(d, (scrapestone(.5, g, 1.3), 0, .8), (u(drag(.5, 88, [(620, 5, 1), (1240, 6, .7), (2100, 7, .35)], g, .4, 200, 3400)), 0, .5), (u(steel(2.1, .55, 1700, 2)) * np.minimum(1, T(2.1) / .05), .42, .6), (rubble(1.6, 9, .3), 0, .22), (leather(.4, hump(.4, 0, .2, .35, .4)), 0, .25))
@on('KingGuard', 'He turns the flat of the blade to you and sets his other gauntlet behind it. Steel slaps into steel and holds.')
def _(d): return mix(d, (plates(.5, 3, 0, .12, 230, 520), 0, .5), (clack(210), .15, .9), (u(steel(1.0, 2.2, 1700, 2)), .16, .5), (leather(.4, hump(.4, 0, .05, .2, .4)), .16, .3))
@on('KingAnswer', 'Your weapon hits the flat of his: a great dark clang, then the two blades grinding while he holds you there.')
def _(d): return mix(d, (u(steel(2.1, .8, 2100, 4, .0004)), 0, 1.), (clack(175), .002, .7), (u(thud(.5, 72, .07)), 0, .6), (u(drag(.55, L(.55, (0, 120), (.55, 60)), [(520, 7, 1), (1130, 8, .8), (1900, 9, .4)], hump(.55, 0, .08, .25, .55), .5, 200, 3300)), .07, .4), (grunt(.5, 58), .06, .35))
@on('KingCatch', 'The blue fire takes hold of the blade at the end of a cut: air is drawn in, then it lights with a soft clap.')
def _(d): return mix(d, (u(azure(.35, L(.35, (0, 0), (.22, .5), (.35, 0)), 0)), 0, .3), (u(thud(.3, 64, .06, .008, .4, 500)), .21, .6), (u(azure(.95, dies(.95, .22, .02, .03), .5)), .2, 1.), (u(steel(.8, 2, 1200, 1)) * hump(.8, 0, .15, .2, .8), .22, .16))

# ==== His body
@on('KingStep', 'One step. Four hundredweight of plate on marble: the heel, the sole just after it, and the leg settling into its armour.')
def _(d): s = R(.06, .09); return mix(d, (boom(R(50, 58), .5, .08), 0, 1.), (u(piece(2.)), 0, .5), (clack(R(190, 250)), .004, .55), (u(thud(.3, 82, .04)), s, .5), (clack(R(300, 380)), s, .3), (u(lame(.2, 3, 480)), s + .06, .16))
@on('KingPlates', 'He shifts inside his armour: plates knock and slide home one after another, leather creaks.')
def _(d): return plates(d, int(kit.rng.integers(3, 6)), 0, R(.25, .42), 180, 520)
@on('KingCape', 'The heavy velvet cape is thrown open behind him: dull claps of cloth and a rush of air.')
def _(d): return cloak(d, int(kit.rng.integers(3, 6)), R(.9, 1.2))
@on('KingLeap', 'He crouches and leaps: knees and plates, the floor kicked away under him, the cape cracking open as he goes up.', loud=-16)
def _(d): return mix(d, (plates(.4, 3, 0, .14, 170, 380), 0, .5), (boom(50, .7, .11), .16, 1.), (rend(.35, 1.3), .16, .35), (grunt(.45, 62), .1, .5), (u(rush(1.2, .3, 60, 330)), .06, .5), (cloak(1.1, 5, 1.1), .22, .5))
@on('KingLand', 'He comes down out of the air, sword first and then all of him. The floor breaks under it.', loud=-13, room=2.8)
def _(d): return mix(d, (boom(35, 1.9, .3), 0, 1.5), (rend(.8, 1.7), 0, 1.), (u(steel(2.3, 1.4, 1400)), .004, .5), (plates(1.1, 7, .03, .5, 150, 420), 0, .8), (rubble(2.8, 34, .08, .5, (.7, 2.6)), 0, .5), (cloak(.8, 3, 1.3), .1, .25))
@on('KingWave', 'The shock of a landing rolls away through the floor in a ring: stone slabs rock in their beds, dust and grit run after it.', loud=-16)
def _(d): e = dies(d, .5, 0, .06); return mix(d, (u(band(white(N(d)), 32, 240) * e * (1 + wander(N(d), 12, .4))), 0, 1.), (scrapestone(d, e, .7), 0, .5), (rubble(d, 16, .05, .45), 0, .35))
@on('KingHurt', 'A good blow lands on him. The breastplate booms, and something is let out of the helm.', loud=-14.5)
def _(d): return mix(d, (clack(R(120, 150), .5, .1), 0, 1.), (u(thud(.4, 78, .06)), 0, .7), (plates(.5, 3, .03, .22, 260, 560), 0, .4), (grunt(.7, R(66, 78), 1.8, .7), .04, .75))
@on('KingArmor', 'A blow glances off him: hard plate, no body behind it.')
def _(d): return mix(d, (clack(R(300, 390), .4, .06), 0, 1.), (u(iron(.5, R(620, 760), .05, .0004, 4600)), .001, .4), (u(lame(.2, 2, 700)), .03, .2))
@on('KingBreak', 'His footing goes. A groan, a knee on the floor, the sword\'s point after it, and the whole suit falling in on itself.', loud=-14)
def _(d): return mix(d, (clack(120, .6, .12), 0, 1.), (grunt(1.5, 64, 1.8, .8), .06, .8), (plates(1.5, 10, .05, .95, 150, 520, .92), 0, .85), (boom(46, .9, .14), .34, 1.), (rend(.35, 1.2), .34, .35), (u(steel(1.6, 2, 1600)), .52, .4), (rubble(1.8, 8, .4), 0, .2))
@on('KingBreath', 'In, a stillness, and out again, through an empty helm. He has not needed to for four hundred years.', room=1.4)
def _(d): return mix(d, (u(helm(gasp(1.5, hump(1.5, .05, .9, 1.1, 1.45), 26, .35))), 0, .55), (u(helm(gasp(2.2, hump(2.2, 0, .25, .6, 2.1), 28, L(2.2, (0, .5), (2.2, .1))))), 1.75, .8), (u(king(1.7, L(1.7, (0, 48), (1.7, 34)), hump(1.7, .05, .35, .6, 1.6) * .8)), 1.85, .55), (u(lame(.4, 3, 430)), 1.7, .06))
@on('KingEffort', 'The weight of a great blow let out through his teeth: one short, hollow roar inside the helm.', room=1.6)
def _(d): return grunt(d, R(68, 84), 2., .75)
@on('KingRise', 'He wakes on the throne. Two lights open in the visor, breath comes, a gauntlet closes, a foot is drawn in; then he stands up out of four centuries of rust and dust.')
def _(d):
    e = lambda n: hump(n, 0, n * .3, n * .6, n)
    return mix(d, (u(azure(1.6, hump(1.6, .05, .4, .6, 1.6) * .6, .8)), 0, .3), (u(helm(gasp(1.5, e(1.5), 28, .3))), .2, .45), (u(king(1.4, L(1.4, (0, 34), (.7, 52), (1.4, 40)), e(1.4) * 1.2, .4)), .5, .6), (u(lame(.35, 6, 470)), .74, .3), (clack(240), .80, .4), (scrapestone(.3, e(.3)), 1.12, .2), (clack(210), 1.40, .4), (u(thud(.5, 58, .08)), 1.40, .6),
               (u(groan(1.0, 46, e(1.0))), 1.28, .55), (plates(1.3, 7, 0, .95, 150, 480, 1.), 1.45, .7), (u(groan(.7, 38, e(.7))), 2.02, .35), (boom(46, .8, .13), 2.44, .8), (clack(170), 2.44, .5), (cloak(1.1, 4, 1.3), 1.65, .3), (rubble(2.2, 20, .1, .6, (.3, .9)), 1.4, .25), (u(king(1.4, L(1.4, (0, 50), (.4, 62), (1.4, 38)), e(1.4) * 1.5, .6)), 2.7, .55))
@on('KingKneel', 'One knee comes down on the marble and the suit comes down after it.', loud=-15)
def _(d): return mix(d, (grunt(1.2, 60, 1.4, .6), 0, .6), (plates(1.3, 7, .08, .8, 150, 460, .92), 0, .75), (boom(42, 1., .16), .30, 1.2), (rend(.4, 1.3), .30, .5), (clack(135, .6, .1), .305, .9), (cloak(.9, 3, 1.2), .2, .25))
@on('KingBell', 'The great bell of Kista, struck once, far up in the dark over the hall.', room=3.2, end=1.2)
def _(d): return mix(d, (toll(d, 146.8, .35, 1.2, 1500), 0, 1.), (boom(38, 1.4, .3), 0, .35))

# ==== The fire
@on('KingCrawl', 'A line of light creeps out of the stone along his ribs: fine cracks, closer and closer together, until it must burst.')
def _(d):
    p = [(u(piece(R(.35, .8))), 1.05 * (1 - (1 - (k + R(0, 1)) / 70) ** 1.9), (.1 + .8 * (k / 70) ** 1.6) * R(.4, 1)) for k in range(70)]; e = L(d, (0, 0), (1.0, 1), (1.06, .1), (d, 0))
    return mix(d, *p, (u(azure(d, e ** 2, .8)), 0, .8), (u(groan(d, 62, e)), 0, .35))
@on('KingIgnite', 'The stone in his breast bursts and every fire in the hall leaps up. He roars.', loud=-12.5, room=3., end=.5)
def _(d): e = L(d, (0, 0), (.1, 1), (.8, .8), (2.2, .4), (d, 0)); return mix(d, (boom(32, 2.6, .5), .02, 1.6), (rend(.9, 1.5), .02, .9), (shards(2.2, 40, .2), .03, .3), (azure(d, e, .5), .03, 1.2), (u(king(3., L(3, (0, 60), (.5, 88), (1.8, 80), (3, 44)), L(3, (0, 0), (.25, 2), (1.8, 1.7), (3, 0)), L(3, (0, .2), (.5, .95), (3, .3)))), .35, 1.1), (rubble(3., 24, .2, .6), 0, .25))
@on('KingCrescent', 'A crescent of fire is thrown off the edge of the sword and goes away from him across the hall.')
def _(d): e = L(d, (0, 0), (.06, 1), (.3, .7), (d, 0)); return mix(d, (u(thud(.4, 58, .08, .006, .5, 700)), .05, .7), (azure(d, e ** 1.4, .4), 0, 1.), (u(sweep(white(N(d)), 260 + 900 * e ** 2, 1.1) * e), 0, .7))
@on('KingForm', 'A dead man\'s sword gathers out of nothing overhead: cold air closing in, glass being rubbed, whole after one second, and hanging.')
def _(d): e = L(d, (0, 0), (1., 1), (1.3, .6), (d, 0)); return mix(d, (azure(d, e, .9), 0, .8), (bowed(d, pick(293.7, 440., 349.), e, 26), 0, .35), *[(u(glass(.3, R(700, 1500))), 1. * (1 - R(0, .8) ** 2), R(.1, .3)) for _ in range(12)], (u(rush(1.1, .95, 120, 640)), 0, .4))
@on('KingFall', 'It drops through the air and stands in the floor: a short fall, a blow, splinters of something like glass.')
def _(d): return mix(d, (sweepblade(.3, .15, .8, 1.2), 0, .6), (boom(50, .9, .12), .16, 1.), (rend(.5, 1.), .16, .8), (shards(1.4, 24, .1, 800, 2300), .165, .4), (azure(1.1, dies(1.1, .25, 0, .02), .5), .15, .6), (rubble(1.6, 8, .2), 0, .22))
@on('KingMark', 'The floor takes light where something is about to happen: a low whoof of fire out of the joints of the stone.')
def _(d): return mix(d, (u(thud(.4, 52, .09, .01, .3, 400)), .06, .7), (azure(d, dies(d, .3, .03, .07), .6), 0, 1.))
@on('KingRing', 'A wall of fire leaves him and rolls out over the floor in every direction.', loud=-14.5)
def _(d): e = L(d, (0, 0), (.25, 1), (.8, .6), (d, 0)); return mix(d, (boom(38, 1.4, .24), .12, 1.), (azure(d, e, .5), 0, 1.1), (u(rush(1.6, .3, 60, 420)), 0, .6))
@on('KingCrown', 'The Final Coronation. He lifts the sword before his face, the fire climbs, and his dead guard begin to sing under it.', room=3.2, end=.6)
def _(d):
    e = L(d, (0, 0), (1.7, .85), (5.4, 1), (5.9, .2), (d, 0)); y = mix(d, (chant(d, (73.4, 110, 146.8), e, 2, (.1, .6, .3)), 0, 1.), (azure(d, e, .4), 0, .75), (toll(5.5, 146.8, .3, 1., 1300), .02, .35), (u(plates(.8, 4)), 0, .25)); return y
@on('KingSalute', 'The hilt goes to his brow. Somewhere behind you a horn answers that nobody living blows.', room=3.)
def _(d): far = under(horn(2.2, L(2.2, (0, 104), (.2, 110), (1.5, 110), (2.2, 104)), hump(2.2, .1, 1.1, 1.5, 2.1) * 1.1)); return mix(d, (clack(230), 0, .6), (u(steel(1.4, 1.2, 1500, 1)), .01, .4), (u(far), .35, .9), (chant(2.3, (73.4, 110), hump(2.3, 0, .8, 1.4, 2.3), 1), .4, .3))
@on('KingRanks', 'A line of his dead knights passes at a run: many feet, rattling harness, cold fire streaming behind them.')
def _(d):
    e = L(d, (0, .05), (.75, 1), (1.05, .7), (d, 0)); f = [(mix(.2, (u(thud(.15, R(80, 110), .03)), 0, 1), (clack(R(260, 440)), 0, .5)), t + R(-.02, .02), R(.4, 1)) for t in np.arange(.05, 1.6, .075)]
    return mix(d, (mix(d, *f) * e, 0, .8), (azure(d, e, .7), 0, .7), (links(d, 60, e), 0, .3))
@on('KingShade', 'He is not where he was. What is left of him goes up like burning paper.')
def _(d): return mix(d, (u(rush(.6, .12, 120, 900)), 0, .8), (azure(d, dies(d, .2, .02, .04), .7), 0, 1.), (cloak(.5, 3), .02, .4))

# ==== The floor
@on('KingShatter', 'The Thronebreaker: the floor breaks along a line running away from him, flag after flag thrown up out of its bed.', loud=-13.5)
def _(d): return mix(d, (boom(38, 1.6, .28), 0, 1.2), *[q for k in range(8) for q in ((rend(.5, R(.9, 1.5)), .04 + .085 * k, R(.7, 1.05) * .94 ** k), (boom(R(48, 64), .5, .08), .04 + .085 * k, .55))], (rubble(d, 40, .2, .5, (.7, 2.6)), 0, .6), (azure(1.6, hump(1.6, .1, .4, .5, 1.6), .2), .1, .3))
@on('KingSlab', 'One flagstone is thrown up on its edge by a blow from below.')
def _(d): return mix(d, (scrapestone(.2, L(.2, (0, 0), (.1, 1), (.2, 0))), 0, .5), (rend(.5, R(1., 1.4)), .08, 1.1), (boom(R(46, 54), .9, .12), .09, 1.), (rubble(1.3, 14, .14, .28, (.7, 2.2)), 0, .45))
@on('KingSettle', 'And falls back into its bed: it grates, drops, and rocks once.', loud=-16)
def _(d): return mix(d, (scrapestone(.4, L(.4, (0, 0), (.3, 1), (.4, 0)), .8), 0, .5), (boom(48, .8, .1), .35, 1.), (rend(.35, 1.7), .35, .6), (u(thud(.4, 60, .06)), .49, .6), (rubble(1., 8, .1, .2, (.6, 1.6)), .36, .25))
def warn(name, sec):
    @on(name, f'The warning before a blow no shield will stop: a war horn, blown harder and harder for {sec} seconds, cut off the instant before it lands.', wet=.015, down=7)
    def _(d):
        e = L(d, (0, 0), (sec * .25, .55), (sec * .97, 1.5), (sec + .03, 0), (d, 0)); f = L(d, (0, 66), (sec * .2, 73.4), (sec * .7, 73.4), (sec, 80), (d, 80)); return mix(d, (horn(d, f, e), 0, 1.), (horn(d, f * 1.0595, e ** 2 * .9, 64), 0, .45), (u(steel(d, .8, 1500, 1))[::-1] * np.clip(e, 0, 1) ** 2, 0, .12))
warn('KingWarnShort', .95); warn('KingWarnMid', 1.3); warn('KingWarnLong', 1.75)

@on('KingDeath', 'The fire goes out of him. He sways, the sword\'s point finds the floor, both knees go, the last flame leaves the helm; the suit has nothing left to stand on. Then his bell, once.', loud=-13.5, room=3., end=.8)
def _(d):
    e = lambda n: hump(n, 0, n * .3, n * .5, n)
    return mix(d, (u(king(2.4, L(2.4, (0, 78), (.4, 66), (2.4, 32)), L(2.4, (0, 0), (.12, 2), (1.1, 1.1), (2.4, 0)), L(2.4, (0, .9), (2.4, .1)))), .05, 1.), (azure(3., L(3, (0, 1), (1, .5), (2.2, .2), (3, 0)), .8), 0, .5), (plates(.8, 5, 0, .4, 150, 460), 0, .6), (u(steel(1., 2.4, 1500, 2)), 1.15, .3), (u(groan(.8, 48, e(.8))), 1.35, .4), (plates(.6, 4, 0, .4, 180, 480, 1.), 1.5, .4),
               (boom(35, 1.7, .28), 2.10, 1.5), (rend(.5, 1.5), 2.10, .6), (clack(115, .7, .12), 2.10, .9), (boom(46, .8, .13), 2.21, .8), (plates(2., 14, 0, 1.2, 130, 520, .92), 2.12, 1.), (u(steel(2.2, 1.3, 1500, 5)), 2.26, .5), (cloak(1.3, 3, 1.4), 2.1, .3), (azure(1.2, e(1.2), 1.), 2.2, .5), (u(helm(gasp(1.3, e(1.3), 28, .3))), 2.5, .45), (toll(4., 146.8, .3, 1.2, 1400), 3.35, .75), (rubble(3., 14, .1, .5), 2.1, .25))

# ==== The two that run without end (into Kista/Sovereign/Sound): their tail is folded over their head.
def ring(f, d, over=.8):
    x = np.asarray(f(d + over)); n, k = N(d), N(over); w = np.sin(np.linspace(0, np.pi / 2, k)); y = x[:n].copy(); y[:k] = y[:k] * w + x[n:n + k] * w[::-1]; return y
@on('KingFire', 'The blue fire along his blade, for as long as he is unbound. It gets louder as the blade moves faster.', wet=0, end=0)
def _(d): return ring(lambda z: azure(z, np.ones(N(z)), .3), d)
@on('KingDrag', 'The point of the sword dragging over the flagstones behind him as he walks.', wet=0, end=0)
def _(d): return ring(lambda z: u(scrapestone(z, np.clip(1 + wander(N(z), 5, .3), .2, 2), 1.4)) + .8 * u(drag(z, 105 * np.exp(wander(N(z), 3, .2)), [(440, 7, 1), (930, 8, .8), (1580, 9, .5), (2300, 9, .2)], np.clip(1 + wander(N(z), 6, .35), .1, 2), .5, 150, 3300)) + .35 * u(grains(z, 5, lambda: steel(.4, 4, 1700, 2))), d)
