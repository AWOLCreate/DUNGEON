# The whole of him at the size and weight he has in the game: the body's own cage, eyes, every made part, the hair; each point tied to its bones.
from scene import *
from rig import *
import armour, fins


class Bishop:
    def __init__(s, cache='/tmp/skin.pkl', trident=True):
        s.M, s.X, s.J, s.F, s.T_ = pickle.load(open(cache, 'rb')); s.G = groom.Groom(s.X, s.J); groom.beard(s.G); groom.mane(s.G); s.hair = s.G.mesh(); s.parts = regalia.mitre() + regalia.chain(s.G) + regalia.stole(s.G) + regalia.cord(s.G) + armour.plates(s.M, s.X, s.J, s.G) + fins.all_(s.M, s.X, s.J, s.G); s.B = skeleton(s.M, s.G); s.T = Tie(s.B)
        if trident:
            # He is bound holding it: stood along the bone, prongs to the front and back.
            a = s.B['Trident'][0]; t = regalia.trident()
            for p in t: p.m = kit.Mesh(p.m.v + (a[0], a[1], a[2] - .72), p.m.f, p.m.t, p.m.ft); p.bone = 'Trident'
            s.parts += t
        s.Wb = body_weights(s.M, s.T); s.Wp = part_weights(s.parts, s.M, s.T, s.Wb); s.Wh = hair_weights(s.hair, s.G, s.T); s.eyes = globes(s.M.human)
    def count(s): return dict(body=len(s.M.f) * 2, parts=sum(len(p.m.f) for p in s.parts) * 2, hair=len(s.hair.f) * 2, eyes=sum(len(e.f) for e in s.eyes) * 2, bones=len(s.B))
    def sheets(s, size=2048):
        kit.pack(s.parts, (size, size)); s.R = kit.paint(s.parts, (size, size)); s.R['ts'] = flatten(s.parts, s.R, (size, size)); s.S = strands.sheet(); return s
    def look(s, pose=None, res=1024):
        # What the studio is given: in a pose, or as bound.
        T = s.T; nm = T.names; M = s.M; pose = pose or Pose(s.B); n0 = M.n; f = M.isle != 7; x = M.v[M.f].mean(1)[:, 0]; t = M.t.astype(np.float32); t2 = t - np.array((2, 0), np.float32); out = []
        if not hasattr(s, 'ts'):
            # The flesh's relief laid along the cage's own texture directions, as the game will wear it.
            s.ts = []
            for (sheet, k, tt) in ((s.F, f, t), (s.T_, (~f) & (x > 0), t2)):
                h, w = sheet['hit'].shape; m = kit.Mesh(M.v, M.f[k], M.t, M.ft[k]); tn = tangents(m, tt); o, _, i = raster(np.stack([tt[:, 0] * w, (1 - tt[:, 1]) * h], 1), None, tris(M.ft[k]), np.concatenate([n0, tn], 1), w, h, depth=False, atri=tris(M.f[k])); hit = i >= 0; out_ = np.zeros((h, w, 3), np.float32); out_[..., 2] = 1; idx = np.flatnonzero(hit.ravel())
                for a in np.array_split(idx, max(1, len(idx) // 2000000)):
                    q = o.reshape(-1, 6)[a]; g = q[:, :3] / np.maximum(np.linalg.norm(q[:, :3], axis=1, keepdims=True), 1e-9); u = q[:, 3:] - g * (q[:, 3:] * g).sum(1, keepdims=True); u /= np.maximum(np.linalg.norm(u, axis=1, keepdims=True), 1e-9); b = np.cross(g, u); N = sheet['normal'].reshape(-1, 3)[a]; out_.reshape(-1, 3)[a] = np.stack([(N * u).sum(1), (N * b).sum(1), (N * g).sum(1)], 1)
                bleed(hit, out_); s.ts.append(out_)
            s.tan = [tangents(kit.Mesh(M.v, M.f[f], M.t, M.ft[f]), t), tangents(kit.Mesh(M.v, M.f[(~f) & (x > 0)], M.t, M.ft[(~f) & (x > 0)]), t2), tangents(kit.Mesh(M.v, M.f[(~f) & (x <= 0)], M.t, M.ft[(~f) & (x <= 0)]), t2)]
        v, n = pose.skin(M.v, s.Wb, nm, n0); c = lambda a: np.asarray(a, np.float32)
        for k, tt, sheet, ts, tn, soft in ((f, t, s.F, s.ts[0], s.tan[0], .5), ((~f) & (x > 0), t2, s.T_, s.ts[1], s.tan[1], .3), ((~f) & (x <= 0), t2, s.T_, s.ts[1] * np.array((1, -1, 1), np.float32), s.tan[2], .3)):
            _, tn2 = pose.skin(M.v, s.Wb, nm, tn); out.append((c(v), M.f[k], c(n), tt, M.ft[k], Skin(sheet['col'], sheet['rough'], None, ts, soft=soft, tan=c(tn2))))
        I = s.__dict__.setdefault('iris', iris())
        for e, side in zip(s.eyes, 'LR'): v, n = pose.skin(e.v, T.all_to(len(e.v), 'Eye' + side), nm, e.n); out.append((c(v), e.f, c(n), c(e.t), e.ft, Skin(I['col'], I['rough'], None, None, I['glow'] * .8)))
        if not hasattr(s, 'all'):
            a = dict(v=[], n=[], t=[], f=[], ft=[], tn=[], w=[]); o = ot = 0
            for p, w in zip(s.parts, s.Wp): m = p.m; a['v'].append(m.v); a['n'].append(m.n); a['t'].append(p.uv); a['f'].append(m.f + o); a['ft'].append(m.ft + ot); a['tn'].append(tangents(m, p.uv)); a['w'].append(w); o += len(m.v); ot += len(m.t)
            s.all = {k: np.concatenate(q) for k, q in a.items()}
        a = s.all; v, n = pose.skin(a['v'], a['w'], nm, a['n']); _, tn = pose.skin(a['v'], a['w'], nm, a['tn']); out.append((c(v), a['f'], c(n), c(a['t']), a['ft'], Skin(s.R['col'], s.R['rough'], s.R['metal'], s.R['ts'], s.R['glow'], tan=c(tn))))
        H = s.hair; v, n = pose.skin(H.v, s.Wh, nm, H.nn); _, tn = pose.skin(H.v, s.Wh, nm, H.tan)
        if getattr(s, 'hres', 0) != res: s.hs = {k: cv2.resize(q, (res, res), interpolation=cv2.INTER_AREA) for k, q in s.S.items()} if res != strands.SIZE else s.S; s.hres = res
        S = s.hs; out.append((c(v), H.f, c(n), c(H.t), H.ft, Skin(S['col'] * (.35 + .65 * S['ao'][..., None]), S['rough'], None, S['normal'], alpha=np.clip(S['alpha'] * (strands.SIZE / res) ** .6, 0, 1), tan=c(tn)))); return out
