#!/bin/sh
# bake, then put the mesh that belongs to the bake in place with it
cd "$(dirname "$0")"; sh b.sh texture.py 2048 && cp Arms_next.fbx ../../Assets/Resources/FirstPerson/Arms.fbx && rm Arms_next.fbx; echo BAKED; sh b.sh lit.py rest close; sh b.sh lit.py arm grip; echo DONE
