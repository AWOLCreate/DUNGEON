# How the overhaul is worked

Read `../OVERHAUL.md` first (art direction, budgets, what may not change). Then the person's two briefs, with the tool
`mcp__hearthbot__read_messages_by_id` (load it with ToolSearch), `full_bodies: true`, one id at a time:
`cmsg_01KtzSWM9V2Y12prShR9oiHHSkrH8Z3seRjFkXRz5wCRrS` and `cmsg_01KtzSWM9V2Y12prShR9oiHHDc7CHaqHDUzsWLX6q9XPBy`.
Section 4 lists the faults and the required improvements of every creature. Each of them is a line in your `overhaul/<kind>.md`.

## Rules
- Only this folder's own geometry code (Python, numpy, C). Never Blender, bpy or a downloaded model. Never the person's computer or browser.
- Use none of the `mcp__hearthbot__` tools but the reading one. You talk to the lead only, by your last message. No git commands that change anything; the lead commits.
- Do not start agents of your own.
- Edit only your own files: your creatures' `beasts/<kind>.py`, helper files that you add (name them after your family: `beasts/canine.py`, `beasts/rocks.py` ...) and `overhaul/<kind>.md`. Shared files (`forge/*`, `beasts/lively.py`, `biped.py`, `walker.py`, `strings.py`, `worn.py`) belong to the lead: if one has a fault or lacks something, work round it in your own file and say so in your report. The exception is a file only your creatures use.
- The machine is small (4 cores, 15 GB) and shared by several of you. `run.py` and `review.py` queue by themselves. For anything heavy of your own: `with turn.take(1):` (forge/turn.py). Set `OMP_NUM_THREADS=2`. Run one heavy command at a time. Commands over two minutes: give Bash a timeout up to 600000. Never kill what you did not start.

## Tools
- `python3 forge/run.py <kind> clay` shapes only, about a minute, picture in `/tmp/<kind>.jpg`. Work here until the masses are right. `paint half`, then `paint`: laid out, painted, kept in `/tmp/<kind>.pkl`. `check`: reach, timing, floor. `move Walk,Run,Bite 8`: film strips of the motions.
- `python3 forge/review.py <kind> only turn,clay` (and `close,shape,first,before`): the standard sheets, in `renders/<kind>/review_*.jpg`. Look at them with Read, at full size, one at a time, as a stranger would. They need a painted creature.
- `forge/forge.py`: `Sculpt` (limb, muscle, ball, box, ring, line, ops cut and join), `plate`, `Piece`, `Piece.of`, `swept`, `lathe`, `sheet`. `forge/parts.py`: hands, feet, straps, buckles, rags, scales. `forge/mats.py`: makers of surfaces; several are too even and noisy, so write better ones in your own file.
- `forge/pelt.py`: hair, silk, threads, frayed hems as cards with strands. Your module says `def pelt(): return groups, sheet`. A first try on the hound is in `/tmp/w/tp.py` (picture `/tmp/w/tp.jpg`). `scatter` finds places on a sculpt, `grow` lays cards along a direction, `strand_cell(..., back=.6)` puts a dark mat behind the strands so that few cards cover, `web` makes sheets of silk. What swings: `SOFT` in your module, written as in `forge/sway.py` (names of groups or pieces; H hair, C cloth, K chain, S smoke, R stiff).
- `SHOTS` in a module are six cameras in this order: three quarters, side, front, head, rear three quarters, material close-up. Set the head and material ones well; the reviewer looks there.

## A variant with a body of its own
`beasts/alpha.py` etc. are full creatures: `NAME = 'Alpha'`, `BASE = 'hound'` (whose blows, links and habits it has), its own `B`, sculpt, pieces, paint, `pelt`, `rig()`, `SHOTS`, `STAGE`. The bones have the same names as the base's. The blows (`STRIKES`) keep the base's ids and times. In the game the variant is scaled on top (Alpha 1.32, Trickster 0.92, the others 1), so make it at the base's scale. Posture is in the resting pose of the rig and in the joints. Easiest is to make the family's building functions take the joints and proportions as arguments, in a family file; `beasts/spider.py` with `make()` and `broodmother.py` show one way. The old extras in `worn.py` are what you replace; take ideas, not meshes.

## What passes
Convincing in plain clay. Recognisable by its outline. No part without a root, seat, strap or socket. Joints that bend without collapsing (look at Walk, Run, two blows and Death). The person's list of faults answered one by one with something visible. A stranger will judge the pictures with the 100 points of section 13; below 90 comes back to you. Do not write marks for your own work; write what is still weak.

Expect to go round clay, look, correct at least four or five times for each creature before you paint, and two or three after. Look for what is wrong, not for what is done.
