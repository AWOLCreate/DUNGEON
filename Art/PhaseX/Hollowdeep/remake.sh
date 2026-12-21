#!/bin/sh
# Build queue item 5: remake the Hollowdeep hard-surface props with Pixal3D, one after another.
#   sh Art/PhaseX/Hollowdeep/remake.sh [Name ...]        (no names: the whole list)
# For each: a Z-Image reference on the Hollowdeep style sheet (comfy_run.py ref), Pixal3D with the person's High Quality
# workflow, texture 2048 and a 200k-face working mesh (comfy_run.py mesh), then propfit.py fits it to the hand-built
# piece's slot and budget. Needs the headless ComfyUI on 127.0.0.1:8198. Reruns skip any step whose output exists
# (delete <gen>/ref/<Name>.png or <gen>/glb/<Name>.glb to redo it).
# Name | blend | tris | lod tris | seed | what it is (the reference prompt)
LIST='Cart|HollowProps|5000|1200|56|mine cart: an open rectangular wooden ore tub banded with iron straps, riding on four small flanged iron wheels
FireCup|Hollowdeep|2500|600|56|miner'"'"'s lantern on a short iron stand: a hexagonal black iron lantern with glass panes and a small roof, on a plain iron post with a wide octagonal foot
Bars|Hollowdeep|3000|800|56|wall rack of long iron drill steels: about ten tall thin iron rods standing side by side in a flat timber frame with three cross rails, wide and tall and very thin
Seal|Hollowdeep|4000|1000|56|wide heavy mine gate, almost square, as wide as it is tall: a flat wall of vertical rough timber planks bound with four long horizontal black iron straps across its whole width and studded with rivets, seen straight from the front
Pier|Hollowdeep|2500|600|56|mine pit prop: a single tall square timber post bound with two iron bands, standing on a square stone pad, with a wide timber cap block and two short angled braces at the top
Strut|HollowProps|3000|700|56|mine tunnel timber set: two upright square timber posts and a heavy cap beam across their tops forming a wide doorway frame, joined with iron brackets and wedges
Scaffold|HollowProps|4000|1000|56|square timber scaffold: a plank deck platform on four tall timber posts with diagonal cross braces between them, mining work platform
LiftCage|HollowProps|4000|1000|56|mine lift cage standing on the ground: a square timber deck platform with four short iron corner posts joined by iron side rails at waist height on two sides, open front and back, no chains, no ropes, nothing above it
Headframe|HollowProps|5000|1200|56|mine headframe: a tall timber tower of four sloping legs with cross braces, carrying a large iron sheave wheel at the top
Gear|HollowProps|3500|900|56|large iron cog wheel standing upright: a heavy cast iron gear with many square teeth, six spokes and a hub, seen face on
LeverBase|HollowProps|1500|400|56|iron lever post: a short iron box housing on a square iron foot plate with a pivot slot at the top, mining machinery control
LeverArm|HollowProps|1200|300|56|iron machine lever: a single long straight wrought iron lever bar with a round knob grip at the top and a pivot hole at the bottom, standing upright
Ladder|HollowProps|1500|400|56|wooden mine ladder: two straight timber rails with evenly spaced round wooden rungs, iron nails, standing upright, flat ladder seen face on
Pick|HollowProps|1200|300|71|mining pick: a perfectly straight vertical wooden shaft with a narrow curved iron pick head on top, both ends of the head thin sharp spikes curving down, not an axe, side view
Furnace|HollowProps|5000|1200|56|stone smelting furnace: a squat square hearth of dark fitted stone blocks with an arched glowing mouth at the front and a tall square stone chimney rising from its back
Anvil|HollowProps|2000|500|56|blacksmith anvil on a wooden block: a heavy black iron anvil with a horn, sitting on a short squared timber stump bound with an iron band
Barrel|HollowProps|2000|500|56|wooden barrel: an upright oak barrel of curved staves bound with three iron hoops
Crate|HollowProps|1500|400|56|wooden crate: a square box of rough planks with corner battens and iron corner brackets
Seat|Hollowdeep|5000|1200|56|mine winding engine: a tall iron frame of two upright iron posts on a stone base, with a big horizontal iron drum wound with rope between them and a copper governor on top
Saint|Hollowdeep|4000|1000|56|ore stamp mill: a tall timber frame on a stone bed with a heavy iron stamp rod and its iron stamp head hanging in the middle, a copper plate on the frame
Bunks|Hollowdeep|2500|600|56|miners'"'"' bunk bed: a two level timber bunk with plank frames and rough straw mattresses and corner posts
MapTable|Hollowdeep|3000|800|56|assay table: a rough timber work table with a balance scale, a small lantern and a few ore samples on top'
GEN=/c/Users/Titan/Documents/Dungeon-hollowdeep-gen
PY="/c/Users/Titan/AppData/Local/Comfy-Desktop/ComfyUI-Installs/ComfyUI/ComfyUI/.venv/Scripts/python.exe"
BL="/c/Program Files (x86)/Steam/steamapps/common/Blender/blender.exe"
HERE=$(cd "$(dirname "$0")" && pwd)
echo "$LIST" | while IFS='|' read -r name blend tris lod seed desc; do
  if [ $# -gt 0 ]; then case " $* " in *" $name "*) ;; *) continue;; esac; fi
  [ -f "$GEN/ref/$name.png" ] || "$PY" -I "$HERE/comfy_run.py" ref "$name" "$desc" 7 2>&1 | tail -1
  [ -n "$REFONLY" ] && continue
  [ -f "$GEN/glb/$name.glb" ] || "$PY" -I "$HERE/comfy_run.py" mesh "$name" "$seed" preset=hq 288.value=2048 186.target_face_count=200000 2>&1 | tail -1
  [ -f "$GEN/glb/$name.glb" ] && "$BL" -b --factory-startup -P "$HERE/propfit.py" -- "$(cygpath -w "$GEN/glb/$name.glb")" "$(cygpath -w "$HERE/$blend.blend")" "$name" "$tris" "$lod" 2>&1 | grep -E "^FIT (tris|straighten|turn)|Error"
  echo "REMAKE $name $(date -u +%H:%M)"
done
