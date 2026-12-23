# python3 portraits.py out_folder [who ...]     one photograph of each creature from three quarters in front, whole, in its own colours.
import sys, os, pickle
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [os.path.join(HERE, '..', 'beasts'), HERE]
import numpy as np, cv2, worn, dress, whole, sway
from forge import studio, STUDIO
NAMES = dict(hound='Hollow Hound', alpha='Alpha Hound', shadow='Shadow Hound', scavenger='Dungeon Scavenger', armored='Armored Scavenger', trickster='Trickster Scavenger', skeleton='Crypt Skeleton', knight='Grave Knight', brute='Grave Brute', ancient='Ancient Brute', cursed='Cursed Brute', spider='Grave Spider', broodmother='Broodmother', bat='Gloom Bat', mimic='Mimic', crystalback='Crystalback', burrower='Burrower', sentinel='Foundry Sentinel', deepcrawler='Deepcrawler')
RES = (1600, 1600)
STAND = dict(knight=('Walk', 0))  # else Idle
def photo(k, out, turn=-40, rise=13, lens=85):
    own = k in worn.ALL and not os.path.exists(os.path.join(HERE, '..', 'beasts', k + '.py')); base = worn.ALL[k][0] if own else k
    if own: b, m = dress.load(k); R, m = whole.body(base, m); bs = [b.base, b.own]
    else: R, m = whole.body(k); b = pickle.load(open(f'/tmp/{k}.pkl', 'rb')); bs = [b]
    # It stands at ease, and what hangs on it has come to rest.
    air = sway.Swing(*bs); st = getattr(m, 'STAND', STAND.get(k, ('Idle', 0))); W = R.world(*st)
    if air.C:
        for _ in range(45): W = air.step(R.world(*st), 1 / 30)
    parts = b.look(W); v = np.concatenate([p[0] for p in parts]).astype(float); a, u = np.radians(turn), np.radians(rise)
    way = np.array([np.sin(a) * np.cos(u), -np.cos(a) * np.cos(u), np.sin(u)]); right = np.cross(-way, [0, 0, 1.]); right /= np.linalg.norm(right); up = np.cross(right, -way)
    x, y, z = v @ right, v @ up, v @ way; at = right * (x.min() + x.max()) / 2 + up * (y.min() + y.max()) / 2 + way * (z.min() + z.max()) / 2; wide = max(np.ptp(x), np.ptp(y))
    # Far enough back that all of it stands inside the frame, with a margin; twice over, since what is nearer looks bigger.
    far = wide * 3.2
    for _ in range(3):
        e = at + way * far; q = v - e; d = -q @ way; r, s = q @ right / d, q @ up / d; at = at + right * (r.min() + r.max()) / 2 * far + up * (s.min() + s.max()) / 2 * far; half = max(np.ptp(r), np.ptp(s)) / 2; far *= half / HALF[lens]
    im = studio(parts, at + way * far, at, lens=lens, res=RES, ss=2, light=STUDIO, back=(.05, .055, .06), shadows=3072); cv2.imwrite(f'{out}/{NAMES[k]}.jpg', im, [1, 95]); g = np.abs(im.astype(int) - im[2, 2]).max(2) > 12; ys, xs = np.where(g); print(k, xs.min(), xs.max(), ys.min(), ys.max(), flush=True)
HALF = {85: .19}  # half of what an 85 mm lens takes in at one metre, less a margin
if __name__ == '__main__':
    os.makedirs(sys.argv[1], exist_ok=True)
    for k in sys.argv[2:] or NAMES: photo(k, sys.argv[1])
