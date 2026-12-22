# Puts him together for a look: the fine skin, eyes, hair, and every made part, each with its own sheet.
import pickle, sys, time
from skin import *
from eyes import globes, iris
import groom, strands, regalia, kit


def tangents(m, uv):
    f, ft = tris(m.f), tris(m.ft); p, q = m.v[f], uv[ft]; e1, e2, d1, d2 = p[:, 1] - p[:, 0], p[:, 2] - p[:, 0], q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]; r = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]; r = np.where(abs(r) < 1e-14, 1e-14, r); t = (e1 * d2[:, 1:] - e2 * d1[:, 1:]) / r[:, None]; o = np.zeros_like(m.v); [np.add.at(o, f[:, i], t) for i in range(3)]; return (o / np.maximum(np.linalg.norm(o, axis=1, keepdims=True), 1e-12)).astype(np.float32)


def flatten(parts, R, size):
    # The sheet's relief is in the space of each part's first copy: turn it to lie along the texture, so every copy wears it rightly.
    out = np.zeros_like(R['normal']); out[..., 2] = 1
    for p in parts:
        if p.same: continue
        m_ = p.more['cloth'] if p.more.get('frame') else p.m      # a sheet with two sides on one cloth is painted, and read, from its outside
        xy = np.stack([p.uv[:, 0] * size[0], (1 - p.uv[:, 1]) * size[1]], 1); o, _, i = raster(xy, None, tris(m_.ft), np.concatenate([m_.n, tangents(m_, p.uv)], 1), size[0], size[1], depth=False, atri=tris(m_.f)); m = i >= 0; g = o[m][:, :3]; g /= np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9); t = o[m][:, 3:]; t -= g * (t * g).sum(1, keepdims=True); t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-9); b = np.cross(g, t); N = R['normal'][m]; out[m] = np.stack([(N * t).sum(1), (N * b).sum(1), (N * g).sum(1)], 1)
    bleed(R['hit'], out); return out


def worn(parts, size=(2048, 2048)):
    # All made parts as one body for the studio.
    kit.pack(parts, size); R = kit.paint(parts, size); N = flatten(parts, R, size); v, n, t, f, ft, tn, o, ot = [], [], [], [], [], [], 0, 0
    for p in parts: m = p.m; v.append(m.v); n.append(m.n); t.append(p.uv); f.append(m.f + o); ft.append(m.ft + ot); tn.append(tangents(m, p.uv)); o += len(m.v); ot += len(m.t)
    c = lambda a: np.concatenate(a).astype(np.float32); return [(c(v), np.concatenate(f), c(n), c(t), np.concatenate(ft), Skin(R['col'], R['rough'], R['metal'], N, R['glow'], tan=c(tn)))], R, N


def bare(M, X, F, G, eye=.8):
    n = X.n.astype(np.float32); f = X.isle != 7; x = X.v[X.f].mean(1)[:, 0]; t = X.t.astype(np.float32); t2 = t - np.array((2, 0), np.float32); out = [(X.v, X.f[f], n, t, X.ft[f], Skin(F['col'], F['rough'], None, F['normal'], soft=.5))]
    for sg in (1, -1): k = (~f) & (x * sg > 0); N = G['normal'] if sg > 0 else G['normal'] * np.array((-1, 1, 1), np.float32); out.append((X.v, X.f[k], n, t2, X.ft[k], Skin(G['col'], G['rough'], None, N, soft=.3)))
    I = iris(); return out + [(g.v.astype(np.float32), g.f, g.n.astype(np.float32), g.t.astype(np.float32), g.ft, Skin(I['col'], I['rough'], None, None, I['glow'] * eye)) for g in globes(M.human)]


def haired(G, S=None, res=1024):
    S = S or strands.sheet(); S = {k: cv2.resize(v, (res, res), interpolation=cv2.INTER_AREA) for k, v in S.items()} if res != strands.SIZE else S; a = np.clip(S['alpha'] * (strands.SIZE / res) ** .6, 0, 1); H = G.mesh(); return (H.v.astype(np.float32), H.f, H.nn, H.t.astype(np.float32), H.ft, Skin(S['col'] * (.35 + .65 * S['ao'][..., None]), S['rough'], None, S['normal'], alpha=a, tan=H.tan)), H


VIEWS = dict(face=((-1.2, -2.4, 1.25), (0, -.08, 1.06), (800, 900), .36), front=((0, -3, 1.12), (0, -.08, 1.10), (800, 900), .56), crown=((-1.4, -2.4, 1.45), (0, -.03, 1.36), (800, 900), .44), torso=((-1.6, -2.4, .95), (0, 0, .86), (800, 900), .92), bust=((-1.3, -2.6, 1.25), (0, 0, 1.05), (900, 1100), 1.05), side=((-3, -.3, 1.0), (-.05, 0, 1.1), (800, 900), .70), back=((1.2, 2.6, 1.15), (0, 0, 1.0), (800, 900), .90), cross=((-.5, -2, .8), (0, -.18, .66), (700, 700), .22), whole=((-2.4, -4.6, 1.5), (0, .30, .62), (1000, 1200), 2.3), stole=((-.6, -3, .6), (0, -.1, .40), (800, 1000), .80), shoulder=((-2.4, -2.2, 1.35), (-.27, 0, .86), (800, 800), .46), fore=((-2.2, -2.4, .9), (-.56, -.14, .56), (800, 800), .40), ear=((-1.2, -2.4, 1.25), (-.16, .0, 1.14), (900, 700), .20), brow=((-.6, -2.6, 1.2), (-.01, -.1, 1.125), (900, 600), .15), chest=((-.9, -2.6, 1.0), (0, -.1, .74), (900, 900), .42), beard=((-.5, -3, 1.0), (0, -.1, .92), (800, 900), .36))
def shots(parts, names, out, ss=2, **k): cv2.imwrite(out, row([studio(parts, e, a, res=r, ortho=o, ss=ss, **k) for e, a, r, o in (VIEWS[n] for n in names.split(';'))]))
