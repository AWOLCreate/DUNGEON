f='pieces.py'; s=open(f).read()
def R(a,b):
    global s
    assert s.count(a)>=1, a[:90]
    s=s.replace(a,b)
R("[-22, -23.5, -27, knots[0] * .95, knots[0]]","[-24, -25.5, -28, knots[0] * .95, knots[0]]"); R("[22, 24, 27.5, knots[-1] * .95, knots[-1]]","[24, 26, 28.5, knots[-1] * .95, knots[-1]]")
R("y = yb(x, z, lift); P = np.stack([x, y * np.where(dome","y = yb(x, z, lift + 1.1 * (1 - ease(z / 24))); P = np.stack([x, y * np.where(dome")
R("y = mix(rb, yj + h, ease((s - .30) / .70)); q = np.clip(90","y = mix(rb, yj + h, ease((s - .30) / .70)); y = np.maximum(y, mix(yb(x, z, 2.9), -99, ease((s - .86) / .14) ** 4)); q = np.clip(90")
R("H[0] * .68, H[0],","H[0] * .80, H[0],"); R("H[3], H[3] * .66]","H[3], H[3] * .78]")
R("at_back(np.array(x * 1.), np.array(12.), 2.6)","at_back(np.array(x * 1.), np.array(12.), 3.0)")
open(f,'w').write(s)
