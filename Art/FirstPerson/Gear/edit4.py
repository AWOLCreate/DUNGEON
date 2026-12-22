f='gearlib.py'; s=open(f).read()
a="    n = int(per * turns); rg"; assert a in s
s=s.replace(a,"    # the strip starts and ends as a point against a straight ring, so no loose corner stands off the arm\n    dz = -1 if z1 < z0 else 1; e0, e1 = z0 - dz * wide * .32, z1 + dz * wide * .32; z0, z1 = z0 - dz * wide * .75, z1 + dz * wide * .75; lo, hi = min(e0, e1), max(e0, e1)\n"+a)
a="* (wide + .8 * np.sin(A * D2R * .8 + w2)) * (-1 if z1 < z0 else 1);"; assert a in s
s=s.replace(a,a+" Z = np.where(np.abs(np.clip(Z, lo, hi) - Z) > 0, np.clip(Z, lo + (1 - T) * .6 * (dz > 0) + T * .6 * (dz < 0), hi - (1 - T) * .6 * (dz < 0) - T * .6 * (dz > 0)), Z);")
open(f,'w').write(s)
