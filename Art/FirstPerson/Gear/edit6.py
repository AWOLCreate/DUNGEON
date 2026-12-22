f='pieces.py'; s=open(f).read()
def R(a,b):
    global s
    assert a in s, a[:80]
    s=s.replace(a,b)
R("    def third(T, b):\n        x = np.interp(b * 8, np.arange(9), knots); n = 10; k = np.rint(T * n).astype(int); s = np.clip(k / 6, 0, 1);",
"""    # behind the knuckles this plate is as wide as the lame under it, so that the sides of all three run in one line
    eL, eR = [float(np.sin(q * D2R) * (B.r(np.array([56.]), np.array([q]), COV)[0] + lift + g)) for q in (a0 + 2., a1 - 1.)]; kl, kr = eL / knots[0], eR / knots[-1]
    def third(T, b):
        x = np.interp(b * 8, np.arange(9), knots); n = 10; k = np.rint(T * n).astype(int); s = np.clip(k / 6, 0, 1); far = np.where(x < 0, x / knots[0], x / knots[-1]); x = x * (1 + (np.where(x < 0, kl, kr) - 1) * np.clip(far, 0, 1) * (1 - ease(s)));""")
R("(np.linspace(0, 1, 11), np.linspace(0, 1, 25), mat, th, rim=LIP(1.7)" if False else "plate(third, np.linspace(0, 1, 11), np.linspace(0, 1, 25)","plate(third, np.linspace(0, 1, 11), np.linspace(0, 1, 25)")
R("a0 + 2, span - 3, COV), np.linspace(0, 1, 5), np.linspace(0, 1, 13)","a0 + 2, span - 3, COV), np.linspace(0, 1, 4), np.linspace(0, 1, 15)")
R("plate(first, np.linspace(0, 1, 10), np.linspace(0, 1, 13)","plate(first, np.linspace(0, 1, 10), np.linspace(0, 1, 15)")
open(f,'w').write(s)
