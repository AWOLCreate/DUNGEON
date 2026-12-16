"""Audio pass 2: regenerate only the creature calls that were re-voiced, leaving every other cue untouched.

    python -I Art/Sound/voices.py
BruteAlert, BruteIdle (creatures.py) and CrystalbackAlert, CrystalbackIdle (hollowdeep.py).
"""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from dsp import seed
import creatures
import hollowdeep

if __name__ == '__main__':
    seed(61)
    creatures.cue('BruteAlert', creatures.br_alert)
    creatures.cue('BruteIdle', creatures.br_idle)
    hollowdeep.cue('CrystalbackAlert', hollowdeep.crystalback('Alert'))
    hollowdeep.cue('CrystalbackIdle', hollowdeep.crystalback('Idle'))
    print('VOICES written: BruteAlert, BruteIdle, CrystalbackAlert, CrystalbackIdle')
