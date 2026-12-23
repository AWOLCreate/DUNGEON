"""Stuffs several weapons share: the guild armoury's plain iron and leather, and finer things."""
from smith import *
import stuff as st
from noise import *
from arms.iron_sword import guild


def stamp(x, y, size=.0055, face=1): return cut(Mark(guild, (x, y), size, face))
def blade_steel(art=None, tone=.92, **k): return st.steel(**{**dict(art=art, tone=tone, rough=.33, scale=.62, rust=.10, pits=.35), **k})
IRON = st.steel(tone=.44, hue='b8b2aa', dark='1e1c1b', rough=.46, scale=.80, hammer=6e-5, grind=(500, 90, 500), rust=.22, pits=.5, edge=0)
BLACK = st.steel(tone=.24, hue='b4b0ac', dark='151414', rough=.50, scale=.9, hammer=9e-5, grind=(400, 120, 400), rust=.16, pits=.5, edge=0)
BRIGHT = st.steel(tone=.72, rough=.30, scale=.55, grind=(700, 160, 700), rust=.06, pits=.2, edge=0)
BRASS, BRONZE = st.gilt('brass'), st.gilt('bronze', tarnish=.7)
BROWN, DARKL, OXBLOOD = st.leather('3f2a1c', '160d08', '7a5738'), st.leather('231b17', '0b0807', '54463a'), st.leather('3a1611', '140605', '74402f')
BLUE, TAN, GREEN = st.leather('1f3040', '0a1016', '54687a'), st.leather('6a4a2c', '24160c', 'a07c54'), st.leather('2f3824', '0f130b', '66704e')
ASH, OAK, WALNUT, EBONY, BOG = (st.wood(k) for k in ('ash', 'oak', 'walnut', 'ebony', 'bog'))
WIRE = st.gilt('brass', tarnish=.6)

def low(part, d): return place(part, None, (0, -d, 0))      # the same part, d further down the handle
def lift(w, first, d, k=1., y=0.):
    """Every part from number `first` on, d further up; k times as large about height y."""
    w.parts[first:] = [place(p, None, (0, y * (1 - k) + d, 0), k) for p in w.parts[first:]]
def heel(w, d, a=.012, b=-.070):
    """The foot of every handle part eased d toward +z, where the little finger closes: these are held with the haft leaning out of the fist."""
    w.parts = [p.moved(lambda q: q + np.c_[0 * q[:, 1], 0 * q[:, 1], d * ease(q[:, 1], a, b)]) if p.P[..., 1].min() < a else p for p in w.parts]
