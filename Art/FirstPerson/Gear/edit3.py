f='gearlib.py'; s=open(f).read()
def R(a,b):
    global s
    assert a in s, a[:80]
    s=s.replace(a,b)
R("(4.5 if t > -20 else 9.)","(4.5 if t > -40 else 14.)"); R("if end is not None and t > end - 6: gap = 2.4","if end is not None and t > end - 9: gap = 1.6")
R("for j in T.joints[1:3])\n","for j in T.joints[1:3]); kn[i] = max(kn[i], .9 * float(smoothstep(T.joints[3] - 8, T.joints[3] - 2, float(t[2]))))\n")
R("if t[0] in ('palm', 'arm') and abs(V[i, 2]) < 25: kn[i] = math.exp(-(V[i, 2] / 14.) ** 2)","if t[0] in ('palm', 'arm') and abs(V[i, 2] + 8) < 40: kn[i] = 2.2 * math.exp(-((V[i, 2] + 8) / 16.) ** 2)")
R("    lf = lf + .45 * kn * (1 - pal)","    lf = np.where(V[:, 2] < -30, np.minimum(lf, 1.25), lf) + .45 * kn * (1 - pal)     # close to the arm where a cuff goes over it")
R("    pal = smoothstep(.15, -.45, N[:, 1]);","    pal = smoothstep(.15, -.45, N[:, 1]) * smoothstep(-25, 5, V[:, 2]);")
R("        if len(lp) != 52 or not hemmed: continue","        if len(lp) < 8 or (len(lp) == 52 and not hemmed): continue")
s+='''
def round_patch(base, zc, hz, ac, ha, lift, k=.62, smooth=(1, 3)):
    """A patch with round corners on the limb: about z = zc, half length hz, about the angle ac, half width ha degrees."""
    def S(T, B):
        u, v = B * 2 - 1, T * 2 - 1; x = u * np.sqrt(1 - k * v * v / 2); y = v * np.sqrt(1 - k * u * u / 2); A = ac + x * ha; Z = zc + y * hz; r = base.r(Z, A, smooth) + lift; C = np.stack([Z * 0, Z * 0, Z], -1); return C + np.stack([np.sin(A * D2R), np.cos(A * D2R), Z * 0], -1) * r[..., None], C
    return S
def spiral(base, z0, z1, wide, turns, lift, mat, th=1.2, step=1.3, per=20, a0=40., wob=.8, seed=0, paint=None, bone=None, smooth=(4, 5), name='wrap'):
    """One long strip wound round the limb from z0 (wrist) to z1, each turn lapping over the one before."""
    n = int(per * turns); rg = np.random.RandomState(seed); w0, w1, w2 = rg.rand(3) * 6
    def S(T, B):
        A = B * 360 * turns; zc = z0 + (z1 - z0) * B + wob * (np.sin(A * D2R * 1.3 + w0) + .6 * np.sin(A * D2R * .47 + w1)); Z = zc + (T - .5) * (wide + .8 * np.sin(A * D2R * .8 + w2)) * (-1 if z1 < z0 else 1); r = base.r(Z, A + a0, smooth) + lift + step * (1 - T) + .25 * np.sin(A * D2R * 2.3 + w1); C = np.stack([Z * 0, Z * 0, Z], -1)
        return C + np.stack([np.sin((A + a0) * D2R), np.cos((A + a0) * D2R), Z * 0], -1) * r[..., None], C
    return plate(S, np.linspace(0, 1, 4), np.linspace(0, 1, n + 1), mat, th, rim=LIP(th), inner=(0, 0), base=base, bone=bone, h=lambda D, T, b: -.5 * smoothstep(1.5, 0, D), paint=paint, name=name)
'''
open(f,'w').write(s)
f='paint.py'; s=open(f).read()
R("cr = smoothstep(.93, 1.0, cr)","cr = smoothstep(.975, 1.0, cr) * smoothstep(.50, .68, fbm(P, 15, 2, seed + 14))"); R("(1 - .22 * cr * crease)","(1 - .05 * cr * crease)"); R("- .07 * cr * crease","- .025 * cr * crease")
s+='''
def quilt(c, base, seed=1, pitch=20., along='z', z0=0., deep=.9):
    cloth(c, base, seed, 1.25, .10, 1.); q = (c.P[:, 2] - z0) / pitch if along == 'z' else c.st[:, 0] / pitch; d = np.abs((q + .5) % 1 - .5) * pitch; g = gauss(d, 1.6)
    c.col *= (1 - .30 * g)[:, None]; c.h += deep * (1 - np.exp(-d / 2.6)); o = c.st[:, 0] if along == 'z' else c.st[:, 1]; stitch(c, d, o, np.asarray(base) * 1.25, 3.6, .55, .4, .22, .1); pk = fbm(np.stack([o / 5, d / 14, np.floor(q + .5) * 3], 1), 1., 2, seed + 4); c.h += .5 * (pk - .5) * gauss(d, 5.)
def hide(c, base, seed=1, light=None):
    leather(c, base, seed, .5, light, .6, .18); f = fbm(np.stack([c.st[:, 0] / .8, c.st[:, 1] / 7, c.st[:, 0] * 0], 1), 1., 3, seed + 6); m = smoothstep(.35, .75, fbm(c.P, 20, 3, seed + 8)); c.col *= (1 + (f - .5) * .5 * (.4 + .6 * m))[:, None]; c.h += .12 * (f - .5)
def crystal(c, base, seed=1):
    v = fbm(c.P, 5, 3, seed); c.col = np.asarray(base)[None] * (.62 + .75 * v)[:, None] + .16 * smoothstep(.62, .75, v)[:, None]; c.smo = np.full(len(v), .9); c.met = np.full(len(v), .1); c.h = c.h * 0
'''
open(f,'w').write(s)
f='pieces.py'; s=open(f).read()
R("p.add(glove(B, 'glove', -45,","p.add(glove(B, 'glove', HEM,"); R("# ------------------------------------------------------------------ shared: how a glove","HEM = -91         # gloves run this far up the forearm under whatever goes over them\n# ------------------------------------------------------------------ shared: how a glove")
a=s.index("def leather_arms():"); b=s.index("    # the bracer: a stiff sheet")
s=s[:a]+'''def leather_arms(name='LeatherArms', glove_='49301e', lea=None, strap_=None, iron='8a8c90', worn='a57c50', thread='96805a', pad=True):
    p = Piece(name, B, RES); g = p.grounds; lea = LEA if lea is None else lea; strap_ = DARK * .92 if strap_ is None else strap_; gl = rgb(glove_)
    g['glove'] = lambda c, q: PT.leather(c, gl, 3, .6, gl * 1.5 + .05, 1.0, .30); g['lea'] = lambda c, q: PT.leather(c, lea, 11, .85, rgb(worn), 1.2, .34); g['strap'] = lambda c, q: PT.leather(c, strap_, 21, .8, strap_ * 1.6 + .06, .8, .38); g['iron'] = lambda c, q: PT.iron(c, rgb(iron), 5, .55, .85, .5, .3, .6); g['cord'] = lambda c, q: PT.leather(c, rgb('2f2118'), 25, .4, None, .6, .3)
    p.add(glove(B, 'glove', HEM, lift=lambda V, N, pal, own: (1.7 - .35 * own) * (1 - pal) + 1.05 * pal, relax=16, paint=sewn(thread), hemmed=False))
    # a stitched pad over the back of the hand
    if pad: p.add(plate(round_patch(B, 50, 31, 2, 56, 1.0), lines(8, 60, (1.8,)), lines(12, 70, (1.8,)), 'lea', 1.6, base=B, h=lambda D, T, b: -.5 + 1.3 * smoothstep(0, 4.5, D), paint=pad_marks, name='pad', inner=(0, 0)))
'''+s[b:]
R("c.h += .12 * ins; c.col *= (1 - .10 * ins)[:, None]","c.h += .12 * ins; c.col *= (1 - .20 * ins)[:, None]")
R("def hand_plates(mat, HO, th=1.1","COV = (6, 9)\ndef hand_plates(mat, HO, th=1.1"); a=s.index("COV = (6, 9)"); b=s.index("def plate_marks"); s=s[:a]+s[a:b].replace("(3, 4)","COV")+s[b:]
a=s.index("def iron_plate_arms():"); s=s[:a]+s[a:].replace("on(8., a, 2.8, (3, 4))","on(8., a, 2.8, COV)")
R("def iron_plate_arms():\n    p = Piece('IronPlateArms', B, RES); g = p.grounds; ms = PLATE * 1.04","def iron_plate_arms(name='IronPlateArms', ms=PLATE * 1.04, ed=EDGE * 1.15, gl=DARK * 1.05, st=LEA * .8, ch=CHAIN * 1.15, brass=False):\n    p = Piece(name, B, RES); g = p.grounds")
R("PT.iron(c, EDGE * 1.15, 9","PT.iron(c, ed, 9"); R("PT.leather(c, DARK * 1.05, 3, .4, rgb('6a4f38')","PT.leather(c, gl, 3, .4, gl * 1.6 + .05"); R("PT.leather(c, LEA * .8, 21, .8, rgb('8d6c48')","PT.leather(c, st, 21, .8, st * 1.5 + .06"); R("PT.mail(c, CHAIN * 1.15, 7)","PT.mail(c, ch, 7)")
R("g['plate'] = lambda c, q: PT.iron(c, ms, 5, .60, .85, .55, .8, .5)","g['plate'] = (lambda c, q: PT.iron(c, ms, 5, .60, .85, .55, .8, .5)) if not brass else (lambda c, q: trimmed(c, ms, ed))")
a=s.index("def count(p):"); s=s[:a]+open('more.txt').read()+s[a:]
R("ALL = dict(LeatherArms=leather_arms, IronPlateArms=iron_plate_arms)\nTINT = {}","")
R("if __name__ == '__main__':","ALL = dict(TravelerArms=traveler, LeatherArms=leather_arms, ChainmailArms=chainmail, IronPlateArms=iron_plate_arms, PaddedArms=padded, ApprenticeArms=apprentice, HollowHunterHands=hunter, HollowdeepHands=hollowdeep, SovereignHands=sovereign,\n           Outfit_Tunic=tunic, Outfit_Shirt=shirt, Outfit_Doublet=doublet, Outfit_Wraps=wraps)\nDYE = dict(Wear='5d6f8a', Trim='c9a45a', Cloth='8a4b2e')\nTINT = {k: DYE for k in ALL if k.startswith('Outfit')}\nif __name__ == '__main__':")
open(f,'w').write(s)
