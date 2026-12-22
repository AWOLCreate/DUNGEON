# His skin, texel by texel: colour (no light painted in), roughness, and a height in metres for scales, pores and wrinkles.
from flesh import *
from bake import *
COUNT = 34      # scales round his waist; the count holds all the way down the tail, so rows never break


def lattice(s, a, row, wide):
    # Overlapping scales. s: rows down (whole numbers are rows), a: columns round. Free edges lie toward +s. Returns height 0..1, edge line 0..1, a number for each scale, place across it, place along it.
    n = len(s); h = np.zeros(n, np.float32); line = np.zeros(n, np.float32); idn = np.zeros(n, np.float32); px = np.zeros(n, np.float32); py = np.zeros(n, np.float32); done = np.zeros(n, bool)
    for j in (0, 1):      # the row above lies over the one below
        r = np.floor(s) + j - 1; off = .5 * np.mod(r, 2); c = np.floor(a - off) + .5 + off; u, b = s - r, a - c; d = np.sqrt((u * .5) ** 2 + (b * 1.62) ** 2); hit = (~done) & (u >= 0) & (d < .985); q = d[hit] / .985
        h[hit] = .25 * u[hit] / 2 + .75 * (u[hit] / 2) ** 2.2 * (1 - .35 * (2 * b[hit]) ** 2); line[hit] = smooth(q, .90, .985); idn[hit] = rnd(r[hit], np.mod(c[hit], wide) if wide else c[hit]); px[hit] = b[hit]; py[hit] = u[hit]; done |= hit
    return h, line, idn, px, py


def rows(M):
    # Rows of scales counted down from the cut: closer together where he is thinner.
    s = np.linspace(-.5, M.L, 900); g = np.where(s < 0, .152, .5 * (np.interp(np.maximum(s, 0) / M.L, GIRTH[0], GIRTH[1]) + np.interp(np.maximum(s, 0) / M.L, GIRTH[0], GIRTH[2]))); d = 2 * pi * g / COUNT * .56; c = np.concatenate([[0], np.cumsum(np.diff(s) / ((d[1:] + d[:-1]) / 2))]); c -= np.interp(0, s, c); return lambda x: np.interp(x, s, c), lambda x: np.interp(x, s, 2 * pi * g / COUNT)


def scaly(s_rows, a_cols, wide, size, keep, wob):
    # One coat of scales with its relief and colour hints. size: how wide a scale is, metres. keep: 0..1 where they grow.
    h, ln, idn, px, py = lattice(s_rows, a_cols, 0, wide); ring = .5 + .5 * np.sin(np.sqrt((py * .5) ** 2 + (px * 1.3) ** 2) * 44); ray = np.maximum(0, np.cos(np.arctan2(px, py * .55 + .10) * 13)) ** 3 * smooth(py, .6, 1.7)
    return (h * .150 - ln * .050 + ring * .005 - ray * .010 + (idn - .5) * .035) * size * keep, ln * keep, idn, ring * keep


def paint_common(P, warm, dark, q, seed=0):
    # q: extra noise places (mirrored where he must match across the middle). warm 0 cream .. 1 orange; dark: the bars.
    b1, b2, b3 = fbm(q, 3.1, 5, .55), fbm(q + 7.3, 11., 5, .55), fbm(q + 3.1, 46., 4, .55); patch = smooth(warm + .34 * b1 + .16 * b2 + .06 * b3, .32, .68)
    cream = ramp(.5 + .60 * b2 + .22 * b3 + .25 * b1, (.0, '93705a'), (.35, 'ad8c74'), (.7, 'c2a78e'), (1., 'cfb9a1')); fire = ramp(.24 + .30 * np.clip(warm, 0, 1) + .40 * b1 + .30 * b2 + .16 * b3, (.05, 'd08a4a'), (.35, 'c56a26'), (.62, 'a84d17'), (.95, '70300f')); c = mix(cream, mix(fire, ramp(.5 + .5 * b2, (0., 'c98a55'), (1., 'd9a878')), (1 - smooth(patch, .3, 1.)) * .8), patch); f1, _ = cells(q, 95., 1.); size = rnd(np.floor(q[:, 0] * 95), np.floor(q[:, 2] * 95)); fleck = smooth(f1, .30, .16) * smooth(abs(warm + .3 * b1 - .46), .26, .05) * smooth(b2, -.12, .10); c = mix(c, srgb('5a2310')[None], fleck * .62)
    d = np.clip(dark * (1 + .9 * b1 + .7 * b2) + .25 * b3 * dark, 0, 1); d = smooth(d, .22, .80); c = mix(c, ramp(.5 + .8 * b2 + .3 * b3, (.1, '21110d'), (.9, '4a2112')), d * (.82 + .2 * b2)); return c, patch, d, (b1, b2, b3)


def flesh_sheet(M, X, J, size=2048):
    # Sheet 0: head, trunk and arms, hands, mouth.
    k = X.isle != 7; S = Sheet(size, dict(P=3, N=3, part=8)); n = X.n.astype(np.float32)
    for i in (1, 3, 5, 2, 4, 6, 0): S.add(X.t, X.ft[X.isle == i], X.f[X.isle == i], i, P=X.v, N=n, part=X.on['part'])
    return _finish(S, lambda k: _flesh(M, J, S.maps['P'][S.hit][k], S.maps['N'][S.hit][k], S.maps['part'][S.hit][k], S.part[S.hit][k]))


def _finish(S, paint, step=2500000):
    # Paint a handful of texels at a time, then bend the normals by the relief of the whole sheet.
    P, N = S.maps['P'], S.maps['N']; N /= np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-6); n = int(S.hit.sum()); o = dict(col=np.zeros(S.hit.shape + (3,), np.float32), rough=np.zeros(S.hit.shape, np.float32), H=np.zeros(S.hit.shape, np.float32)); c, r, h = np.empty((n, 3), np.float32), np.empty(n, np.float32), np.empty(n, np.float32)
    for a in range(0, n, step): k = slice(a, min(n, a + step)); c[k], r[k], h[k] = paint(k)
    o['col'][S.hit] = np.clip(c, .002, .95); o['rough'][S.hit] = r; o['H'][S.hit] = h; del c, r, h; o['normal'] = np.concatenate([relief(P[a:b], N[a:b], o['H'][a:b], S.hit[a:b])[lo:hi] for a, b, lo, hi in _bands(S.hit.shape[0])]); bleed(S.hit, o['col'], o['rough'], o['normal'], N); o['hit'] = S.hit; return o
def _bands(h, k=6): e = np.linspace(0, h, k + 1).astype(int); return [(max(0, a - 1), min(h, b + 1), 0 if a == 0 else 1, (b - max(0, a - 1))) for a, b in zip(e, e[1:])]


def _flesh(M, J, P, N, part, isl):
    m = len(P); low = smooth(P[:, 2], .62, .50)[:, None]; q = P.copy(); mir = P.copy(); mir[:, 0] = abs(mir[:, 0]); head, neck, arm, fore, hand_, finger = (np.clip(part[:, i], 0, 1) for i in range(6)); H = np.zeros(m, np.float32)
    def two(fn): a, b = fn(q), fn(mir); return a * (1 - low[:, 0]) + b * low[:, 0]
    # How far round the trunk each place is (0 breast, 1 spine), and how far round an arm (0 the bend's side).
    ax = np.array([0, M.cut['at'][1]]); yc = np.interp(P[:, 2], [.42, .60, .80, .95], [M.cut['at'][1], .0, -.005, .01]); ang = np.arctan2(P[:, 0], -(P[:, 1] - yc)); rnd_ = abs(ang) / pi
    side = np.sign(part[:, 7] + 1e-9); A = np.zeros(m, np.float32); T = np.zeros(m, np.float32); R_ = np.full(m, .05, np.float32); on_arm = arm > .02
    for sg in (1, -1):
        fl = np.array((sg, 1, 1.)); a_, b_, c_ = J['S'] * fl, J['E'] * fl, J['W'] * fl
        for (p0, p1, fr, t0) in ((a_, b_, c_ - b_, 0.), (b_, c_ + (c_ - b_) * .4, -(b_ - a_), 1.)):
            d = p1 - p0; l = np.linalg.norm(d); d /= l; f = fr - d * (fr @ d); f /= np.linalg.norm(f); sd = np.cross(d, f) * sg * J['lat']; w = P - p0; t = (w @ d) / l; z = on_arm & (side == sg) & ((fore > .5) if t0 else (fore <= .5)); w = w - np.outer(w @ d, d); A[z] = np.arctan2(w[z] @ sd, w[z] @ f); T[z] = t0 + t[z]; R_[z] = np.linalg.norm(w[z], axis=1)
    out = np.cos(A - pi * .62)      # 1 on the outer back of the arm
    warm = smooth(rnd_, .30, .60); warm = np.maximum(warm, smooth(P[:, 2], .84, .93) * smooth(abs(P[:, 0]), .08, .20) * .8); warm = warm * (1 - arm) + arm * smooth(out, -.75, .15); warm = warm * (1 - .55 * hand_ * smooth(-out, .1, .8))
    # The face: cream before, fire creeping in from the temples, jaw and crown.
    ex, ez = J['eye'][0], J['eye'][2]; fx, fz = abs(P[:, 0]), P[:, 2] - ez; wild = fbm(q, 9., 5, .55); rim = smooth(fx + .026 * wild, .052, .088) + smooth(fz + .022 * wild, .058, .098) + smooth(P[:, 1] + .02 * wild, -.075, -.020); hw = np.clip(head + neck * .6, 0, 1); warm = warm * (1 - hw) + hw * np.clip(rim, 0, 1) * np.where(neck > .5, .75, 1)
    from groom import ROWS
    at = np.degrees(np.arctan2(P[:, 1] + .045, abs(P[:, 0]))); hairy = smooth(at + 260 * .06 * wild, -58, -40) * smooth(P[:, 2] + .02 * wild, 1.02, 1.06) * head; hairy = np.maximum(hairy, smooth(P[:, 2] + .012 * wild, 1.195, 1.215) * head); roots = np.concatenate([curve(r[0], 60) for r in ROWS]); near = np.full(m, 1., np.float32); k_ = np.flatnonzero((hw > .2) & (P[:, 2] < 1.13)); near[k_] = cKDTree(roots).query(np.stack([abs(P[k_, 0]), P[k_, 1], P[k_, 2]], 1))[0]; stubble = smooth(near + .010 * wild, .020, .004) * hw
    # Bars: over the back and flanks, round the arms, back from the temples.
    wv = .30 * fbm(mir, 7., 4) + .12 * fbm(mir, 19., 4); s_ = np.interp(abs(ang), M.cut['ang'][np.argsort(M.cut['ang'])], M.cut['z'][np.argsort(M.cut['ang'])]) - P[:, 2]; bar_t = .5 + .5 * np.cos((s_ + .035 * np.cos(ang)) * 2 * pi / .158 + .9 + 3.2 * wv); bars = smooth(bar_t, .52, .86) * smooth(rnd_, .42, .66) * (1 - arm) * (1 - hw); bars = np.maximum(bars, smooth(.5 + .5 * np.cos(T * 2 * pi * 2.6 + .8 + .4 * np.cos(A) + 3.6 * wv), .60, .88) * smooth(out, .10, .65) * arm * (1 - finger)); bars = np.maximum(bars, .55 * smooth(two(lambda p: fbm(p, 24., 4, .55)), .05, .35) * np.clip(rim - .5, 0, 1) * head)
    c, patch, dk, (b1, b2, b3) = paint_common(P, warm, bars, q); c2, p2, d2, _ = paint_common(P, warm, bars, mir); c = mix(c, c2, low[:, 0]); patch = patch * (1 - low[:, 0]) + p2 * low[:, 0]; dk = dk * (1 - low[:, 0]) + d2 * low[:, 0]
    # Scales: from the tail up the flanks and back, thinning out; on the arms' outsides; tiny ones where they give out.
    rw, wd = rows(M); grow = smooth(two(lambda p: fbm(p, 7., 5, .55)) * .34 + smooth(-s_, .46, .02) * .62 + smooth(rnd_, .16, .62) * .60 - .30, .18, .42) * (1 - arm) * (1 - hw); grow = np.maximum(grow, smooth(-s_ + .05 * two(lambda p: fbm(p, 9., 4)), .035, -.005) * (1 - arm)); h, ln, idn, rg = scaly(rw(s_), abs(ang) / (2 * pi) * COUNT, 0, wd(s_), grow, None); H += h; edge = ln; tone = (idn - .5) * grow; ring = rg
    ga = smooth(fbm(q, 9., 5, .55) * .40 + smooth(out, -.55, .45) * .75 + smooth(T, .25, 1.15) * .25 - .28, .22, .46) * smooth(arm, .5, .9) * (1 - finger) * (1 - smooth(hand_, .3, .9) * smooth(-out, -.2, .5)); la = .0205; h, ln, idn, rg = scaly(T * .33 / (la * .56), A / (2 * pi) * 15, 15, la, ga, None); H += h; edge = np.maximum(edge, ln); tone += (idn - .5) * ga; ring = np.maximum(ring, rg); grow = np.maximum(grow, ga)
    fine = np.clip(patch * (1 - grow) + .0, 0, 1) * (1 - finger); f1, f2 = cells(q, 118., .55); g1, g2 = cells(mir, 118., .55); f1, f2 = f1 * (1 - low[:, 0]) + g1 * low[:, 0], f2 * (1 - low[:, 0]) + g2 * low[:, 0]; seam = 1 - smooth(f2 - f1, .0, .16); H += fine * (smooth(f2 - f1, .0, .42) * .00085); edge = np.maximum(edge, seam * fine * .55)
    # Bare skin: pores, the cross-hatched creases of old hide, a few veins of warmth under it.
    bare = 1 - np.maximum(grow, fine * .8); p1, _ = cells(q, 520., 1.); r1, r2 = cells(q * np.array((1, 1, .6), np.float32), 210., .9); H += bare * (-.00013 * smooth(p1, .34, .10) - .00008 * (1 - smooth(r2 - r1, .0, .14)) + .00020 * fbm(q, 160., 4, .6)); H += (fbm(q, 36., 5, .55) * .00055) * (1 - grow * .7)
    # Wet: a few beads that stand on shoulder and breast, and everywhere the runs they leave.
    f1, _ = cells(q * np.array((1, 1, .8), np.float32), 150., 1.); f3, _ = cells(q * np.array((1, 1, .7), np.float32) + 5.1, 78., 1.); wetn = smooth(fbm(q + 31, 8., 4, .55), .05, .32) * bare * (1 - hw) * (P[:, 2] > .40); bead = np.maximum(np.sqrt(np.clip(1 - (f1 / .15) ** 2, 0, 1)) * (f1 < .15) * .6, np.sqrt(np.clip(1 - (f3 / .095) ** 2, 0, 1)) * (f3 < .095)) * (wetn > .5); H += bead * .0009
    c = c * (1 + (tone * .30)[:, None]) * (1 + (ring * .05 * (grow > .3))[:, None]); c = mix(c, c * np.array((.40, .30, .26), np.float32), edge * .55)
    blood = np.zeros(m, np.float32)
    for (x, y, z, r, w) in ((0, -.185, J['eye'][2] - .052, .020, .55), (ex, -.130, ez - .018, .020, .50), (.045, -.12, ez - .045, .030, .22), (0, -.14, ez - .092, .024, .55)): blood = np.maximum(blood, w * smooth(np.sqrt((fx - x) ** 2 + .5 * (P[:, 1] - y) ** 2 + (P[:, 2] - z) ** 2), r * 1.5, r * .3) * head)
    lip = smooth(np.sqrt((fx / .036) ** 2 + ((P[:, 2] - (ez - .0925 + .10 * -fx * .35)) / .0085) ** 2), 1.25, .75) * head * smooth(P[:, 1], -.125, -.14); blood = np.maximum(blood, finger * .35 * smooth(b2, -.2, .3)); c = mix(c, srgb('8c3a30')[None] * (1 + .4 * b2[:, None]), blood * bare); c = mix(c, srgb('7a3e3a')[None] * (1 + .3 * b2[:, None]), lip * .75); vein = smooth(abs(fbm(q + 11, 13., 3, .5)), .045, .0) * bare * (1 - head * .4); c = mix(c, c * np.array((.80, .90, .96), np.float32), vein * .45)
    # Under the hair: dark roots and combed skin, so nothing bright shows between the locks; short hairs where the beard begins.
    comb = fbm(P * np.array((150, 150, 14), np.float32), 1., 3, .6); c = mix(c, ramp(.45 + .7 * comb, (0., '1c0b07'), (1., '4a1e0f')), hairy * .94); d1, _ = cells(P * np.array((1, 1, .45), np.float32), 620., 1.); dots = smooth(d1, .42, .22) * smooth(stubble, .05, .6); c = mix(c, srgb('3a190e')[None], np.clip(stubble * .45 + dots * .6, 0, .9)); H = H * (1 - .8 * hairy) + hairy * comb * .0006
    socket = smooth(np.sqrt(((fx - ex) / .030) ** 2 + ((P[:, 2] - ez - .002) / .017) ** 2), 1.3, .55) * head * (P[:, 1] < -.09); c = mix(c, srgb('5a3330')[None], socket * .55)
    # Gills: raw inside.
    inside = np.zeros(m, np.float32); c[isl == 1] = srgb('6a1f22') * (1 + .5 * b2[isl == 1][:, None]); c[(isl == 3) | (isl == 5)] = srgb('4a1a18'); H[(isl == 1)] *= 1.5
    rough = .54 + .10 * b2 + .06 * b3 - .10 * grow - .07 * patch * fine + .10 * edge - .10 * lip - .06 * blood - .10 * socket; rough = np.clip(rough, .26, .85); film = smooth(fbm(q * np.array((1, 1, .30), np.float32) + 17, 24., 5, .55), .0, .26) * bare; rough = rough * (1 - .38 * film); rough = np.where(bead > .02, .08, rough); c = c * (1 - .10 * (bead > .02))[:, None]; rough[isl == 1] = .22
    return c, rough, H


def tail_sheet(M, X, size=2048):
    # Sheet 1: his left half of the tail, worn by both sides.
    left = X.isle == 7; ctr = X.v[X.f].mean(1)[:, 0]; k = left & (ctr > 0); t = X.t - (2, 0); S = Sheet((size, size // 2), dict(P=3, N=3, on=2)); S.add(t, X.ft[k], X.f[k], 7, P=X.v, N=X.n.astype(np.float32), on=np.stack([X.on['part'][:, 6], X.on['around']], 1)); return _finish(S, lambda k: _tail(M, S.maps['P'][S.hit][k], S.maps['N'][S.hit][k], S.maps['on'][S.hit][k]))


def _tail(M, P, N, on):
    s_, a = on[:, 0], np.clip(on[:, 1], 0, pi); m = len(P); q = P.copy(); q[:, 0] = abs(q[:, 0]); rw, wd = rows(M); y = s_ / M.L; b0 = fbm(q, 9., 4)
    lim = .10 + .62 * smooth(y, .0, .11); belly = smooth(a + .06 * b0, lim + .09, lim - .09) * smooth(y, .0, .02) * smooth(y, .97, .90); on_ = smooth(y, .0, .085); warm = smooth(a / pi, .20, .40); warm = np.maximum(warm * on_ + (1 - on_) * smooth(a / pi, .30, .60), smooth(y, .88, .98))
    bar_t = .5 + .5 * np.cos((s_ + .035 * np.cos(a)) * 2 * pi / np.interp(y, [0, .3, .6, 1], [.158, .190, .165, .11]) + .9) if False else None; sb = np.linspace(-.1, M.L, 800); per = np.interp(sb / M.L, [0, .3, .6, 1], [.158, .200, .170, .115]); ph = np.concatenate([[0], np.cumsum(np.diff(sb) / per[1:])]); ph -= np.interp(0, sb, ph); bar_t = .5 + .5 * np.cos((np.interp(s_, sb, ph) + .035 * np.cos(a) / .158) * 2 * pi + .9 + 3.2 * (.30 * fbm(q, 7., 4) + .12 * fbm(q, 19., 4))); bars = smooth(bar_t, .52, .86) * (smooth(a / pi, .30, .58) * on_ + (1 - on_) * smooth(a / pi, .42, .66))
    bars = np.maximum(bars, smooth(y, .90, .99) * .9); c, patch, dk, (b1, b2, b3) = paint_common(P, warm, bars, q); grow = 1 - belly; h, ln, idn, rg = scaly(rw(s_), a / (2 * pi) * COUNT, 0, wd(s_), grow, None); H = h; tone = (idn - .5) * grow
    # Beneath: broad plates, each lapping the next, as on a snake that has to walk on them.
    r = rw(s_) / 1.6; f = r - np.floor(r); step = wd(s_) * 1.0; H = H + belly * (.10 * f ** 3 - .06 * smooth(f, .93, 1.)) * step; pl = smooth(f, .90, .99) * belly; idb = rnd(np.floor(r)); edge = np.maximum(ln, pl); latl = smooth(abs(a - pi * .56), .022, .0) * smooth(y, .02, .08) * grow; H -= latl * .0012; edge = np.maximum(edge, latl * .5); H += fbm(q, 60., 4, .55) * .00035 + fbm(q, 190., 3, .6) * .00014
    c = c * (1 + (tone * .32)[:, None]) * (1 + (rg * .05)[:, None]) * (1 + ((idb - .5) * .10 * belly)[:, None]); c = mix(c, c * np.array((.40, .30, .26), np.float32), edge * .58); rough = np.clip(.42 + .10 * b2 + .06 * b3 + .10 * edge + .10 * belly + (idn - .5) * .10 * grow, .24, .85)
    return c, rough, H
