"""Generate alternate masters in staging only. Preserve existing filenames and Unity GUIDs."""
from pathlib import Path
source=Path(__file__).resolve().parents[1]/'PhaseIV'/'foley.py'
code=source.read_text().replace("parents[2]/'Assets","parents[2]/'.MotionTest/Assets")
code=code.replace("sr=24000","sr=48000").replace(',1270)',',2540)').replace('j*2050','j*4100')
code=code.replace("y=fn(t)", """y=fn(t)
        # Mild presence shelf and transient layer before peak and RMS limits.
        hz=np.fft.rfftfreq(len(t),1/sr)
        y=np.fft.irfft(np.fft.rfft(y)*(1+.7*hz**2/(hz**2+1650**2))*(.62+.38*hz**2/(hz**2+100**2)),len(t))
        if folder in ('Surfaces','Contact','Foley'):
            y+=.55*y.std()*band(t,3550,2360)*env(t,.001,.032,.0005)""")
exec(compile(code,str(source),'exec'))
emit('Kista','Fracture',.89,lambda t:thud(t,96)+chime(t,523,.24)+.62*band(t,4200,1700)*env(t,.018,.075))
emit('Kista','Portcullis',2,lambda t:band(t,460,315)*env(t,.01,1,.14)+sum(np.roll(thud(t,80),int(sr*i)) for i in (0,.21,.43,.71,1.21,1.44)))
emit('Kista','Arise',2.35,lambda t:voice(t,54,'Alert')+.82*chime(t,146,.64)+.28*band(t,1820,862)*env(t,.65,.27))
emit('Kista','Funeral',2.6,lambda t:voice(t,47,'Death')+np.roll(chime(t,132,.83),sr//2))
emit('Kista','Decree',1.16,lambda t:voice(t,72,'Alert')+.58*wind(t,3550))
emit('Kista','Dust',1.5,lambda t:sum(np.roll(foley(t,'Gravel'),int(rand(0,sr))) for i in range(5)))
emit('Kista','Draft',3.2,lambda t:wind(t,315)+.17*wind(t,1340))
emit('Kista','Toll',2.6,lambda t:chime(t,182,.93)+.2*chime(t,545,.58))
print(len(list(root.rglob('*.wav'))),'staged')
