# Second round: rework from the first review

Everything is in `/home/user/dungeon/Art/Bestiary`, branch `claude/bestiary-models`. The reviewer's marks and faults are in `QA-1.md`; the target is 90 and no critical failure. Mean of the first round: 72.4.

## Read first
`HOWTO.md` (rules and tools), `../OVERHAUL.md` (art direction, budgets), the shared faults and your creatures' sections in `QA-1.md`, also its "Where the notes and the pictures disagree", then `overhaul/<kind>.md` of each of yours: how it was built and what is weak. Each fault names the picture where it was seen; the reviewer's own pictures are in `/tmp/qa/`. Look at them before you change anything.

## What everyone holds to
- Order: critical failures, then the largest points, then the general finish. The listed repairs alone only just reach 90.
- The head is the lightest, most readable part in torchlight. No creature shares the floor's brown.
- Every windup changes the outline seen from the front, sideways or upward. Blow ids, times, reach, damage and every other gameplay figure stay.
- Nothing floats, no strap or card ends in the air, no one pattern over everything.
- No git commands that change anything. No Blender. Only your own files. No agents of your own.
- Work can be cut off at any moment. After each creature write what is done and what is open into its `overhaul/<kind>.md`, before you begin the next.

## Who owns which shared file
| File or subject | Owner |
|---|---|
| `forge/pelt.py`, finer hair (done, its new calls are described at the top of the file) | hounds, Burrower, Bat |
| cloth weave, frayed hems, `forge/mats.py` | Scavengers, Skeleton, Knight |
| clear crystals | Brutes, Crystalback, Sentinel |
| `beasts/walker.py`, the posture break | Spiders, Deepcrawler, Mimic |

Use what others own, do not edit it. If you own it, do it first and keep old arguments working.

## Done means, for each creature
Painted at full size (`/tmp/<kind>.pkl` current); `check`, `forge/jumps.py` and `forge/lands.py` run; all six review sheets made again, each looked at as a stranger would, and corrected again; `overhaul/<kind>.md` answers every numbered fault. Exports and Unity code belong to the technical artist.

## Last message
Brief. For each creature: what was fixed, what is still weak, checks and their results, any blow whose motion changed so that a sound would notice. No marks of your own.
