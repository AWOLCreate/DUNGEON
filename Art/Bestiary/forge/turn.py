# One small machine and several people at it: heavy work waits its turn. Four places; a sheet of 4096 takes two of them.
#   with turn.take(2): ...
import os, fcntl, time, contextlib
PLACES = 4
@contextlib.contextmanager
def take(n=1, say=True):
    fs = [open(f'/tmp/turn_{i}.lock', 'w') for i in range(PLACES)]; gate = open('/tmp/turn_gate.lock', 'w'); t = time.time(); fcntl.flock(gate, fcntl.LOCK_EX); got = []
    try:
        while len(got) < n:
            for f in fs:
                if f in got or len(got) == n: continue
                try: fcntl.flock(f, fcntl.LOCK_EX | fcntl.LOCK_NB); got.append(f)
                except BlockingIOError: pass
            if len(got) < n: time.sleep(.5)
        fcntl.flock(gate, fcntl.LOCK_UN)
        if say and time.time() - t > 2: print(f'  waited {time.time() - t:.0f} s for a place', flush=True)
        yield
    finally: [f.close() for f in fs]; gate.close()
