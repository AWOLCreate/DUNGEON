# What each creature costs, written into ../OVERHAUL.md:  python3 forge/ledger.py
# Triangles and bones from moves.json, sheets from the files themselves, weighed as BestiaryImport packs them (BC7 and BC5 a byte to a point,
# light half of that, a third more for the smaller pictures).
import os, json, glob, struct, cv2
H = os.path.dirname(os.path.abspath(__file__)); GAME = os.path.join(H, '..', '..', '..', 'Assets', 'Resources', 'World', 'Bestiary'); DOC = os.path.join(H, '..', 'OVERHAUL.md'); A, Z = '<!-- figures -->', '<!-- end of figures -->'
SMALL, MIDDLE, LARGE = (40, 60), (50, 70), (60, 90)
OF = dict(Hound=SMALL, Alpha=SMALL, Shadow=SMALL, Scavenger=SMALL, Armored=SMALL, Trickster=SMALL, Skeleton=SMALL, Bat=SMALL, Spider=SMALL, Knight=MIDDLE, Burrower=MIDDLE, Mimic=MIDDLE, Deepcrawler=MIDDLE, Brute=LARGE, Ancient=LARGE, Cursed=LARGE, Crystalback=LARGE, Sentinel=LARGE, Broodmother=LARGE)
MOST = dict(Color=4096, Normal=4096, Mask=2048, Glow=2048)
def sheets(name, glow):
    skin = hair = far = 0; side = 0
    for f in glob.glob(f'{GAME}/{name}_*.*'):
        if f.endswith('.meta') or f.endswith('.mat') or not glow and f.endswith('_Glow.jpg'): continue          # sheets of the old bodies lie there still
        _, part, kind = os.path.basename(f)[:-4].split('_'); h, w = cv2.imread(f, cv2.IMREAD_UNCHANGED).shape[:2]; k = min(1, (1024 if part == 'Hair' else MOST[kind]) / max(w, h)); m = w * h * k * k * 4 / 3 * (.5 if kind == 'Glow' else 1) / 2 ** 20
        if part == 'Skin': skin += m; side = max(side, w)
        elif part == 'Hair': hair += m
        else: far += m
    return side, skin + hair + far
def main():
    J = json.load(open(f'{H}/../moves.json')); S = json.load(open(f'{H}/../sway.json')); F = {b['name']: b for b in json.load(open(f'{GAME}/Fires.json'))['beasts']}; rows = []; total = [0, 0]
    for k, (lo, hi) in OF.items():
        m = J[k]; t = m['triangles']; side, mem = sheets(k, m.get('glow', 0) > 0); hair = os.path.exists(f'{GAME}/{k}_Hair_Color.png'); fire = k.lower() in F and len(F[k.lower()]['ribbons']) + len(F[k.lower()]['sparks']) > 0; loose = sum(len(c['bones']) for c in S.get(k, {}).get('chains', [])); size = os.path.getsize(f'{GAME}/{k}.fbx') / 1e6; flow = f'{GAME}/Flow/{k}_Flow.fbx'; flow = os.path.getsize(flow) / 1e6 if os.path.exists(flow) else 0; disk = sum(os.path.getsize(f) for f in glob.glob(f'{GAME}/{k}_*') if f[-4:] in ('.jpg', '.png')) / 1e6; total[0] += mem; total[1] += size + flow + disk
        n = t[0] / 1000; rows.append(f"| {k} | {n:.1f} / {t[1] / 1000:.1f} / {t[2] / 1000:.1f} | {lo} to {hi}{', **over**' if n > hi else ', under' if n < lo else ''} | {t[1] / t[0]:.0%} / {t[2] / t[0]:.0%} | {m['bones'] - loose} + {loose} | {2 + hair} | {1 + hair}{' + fire' if fire else ''} | {side} | {mem:.0f} | {size:.1f} + {flow:.1f} | {disk:.1f} |")
    o = f"""{A}
## What each one costs

Written by `forge/ledger.py`. Bones: those the clips move, and those that only swing. Materials: near hide, far hide, hair. Draws: what one creature takes in the main picture at any one distance; each shadow-casting light and the depth pass take the hide and the hair again. Memory: all its sheets on the graphics card, reckoned from their size and packing, not measured.

| Creature | Thousand triangles, near / middle / far | Budget | Middle and far against near | Bones | Materials | Draws | Hide sheet | Sheets, MB of video memory | Model + joining clips, MB | Sheets on disk, MB |
|---|---|---|---|---|---|---|---|---|---|---|
""" + '\n'.join(rows) + f"\n\nAll nineteen loaded at once: {total[0]:.0f} MB of video memory for sheets; {total[1]:.0f} MB on disk.\n{Z}\n"
    s = open(DOC).read(); s = s[:s.index(A)] + o + s[s.index(Z) + len(Z):].lstrip('\n') if A in s else s.rstrip('\n') + '\n\n' + o; open(DOC, 'w').write(s); print(o)
if __name__ == '__main__': main()
