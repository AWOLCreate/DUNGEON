# Shadow Hound

`beasts/shadow.py` (a creature of its own now), on `beasts/canine.py`. 46,878 triangles and 10,942 of hair and smoke, 57,820 together.

## What was wrong, and what was done

| The brief's fault | What is there now |
|---|---|
| Too like the Hollow Hound | Longer by a hand and lower; long neck and ears laid back; head and breast are a dog, everything behind the ribs is leaving. |
| Appendages like ribbons or feathers | The body itself is eaten away: a field of torn tongues along the grain of its muscles, with a thread of flesh holding along each bone. Out of those edges come wide cards of vapour that thin to threads and nothing. |
| Blue only a colour | Blue light is in three places: deep in the chest, faintly in the torn edges, in the eyes. The coat is black-grey. |
| Silhouette not supernatural | The outline is closed in front and open behind: a head, two forelegs, and then a plume. |
| Same facial and limb weaknesses | The family's new skull and limbs (see hound.md); narrower muzzle, elbows and hocks more bent. |

The rest of the list: head, neck, chest and forelegs are solid and are what blows are aimed at, and nothing covers the head, so its bites can be read; the smoke hangs on 29 chains and drags behind every movement; the rib cavity runs the length of the flank with two ribs broken and drifting pieces of light in it.

## Second round: the reviewer's faults (QA-1.md)

| Fault | Now |
|---|---|
| 1. Smoke of opaque crisp shreds, spikes from behind | Better, not cured. The wisps split into threads and specks sooner, curl upward and spread less to the sides. It is still cut-out material: up close its edges are crisp, and a few dark blades stand out sideways seen level from in front and behind. The rest needs the dithered fade in Unity. |
| 2. Bald mask, sticker on the muzzle, clean teeth | Short grey hair over the head, muzzle bone below a rim of hide, grey teeth, eyes seated in lids. The back of the skull and one ear dissolve. |
| 3. Abrupt change, ordinary hind legs | Thigh and flank are eaten through in torn tongues; below the knee bare bone runs down into smoke. |
| 4. Glow a flat lit card | Nested pieces of light at different depth behind the ribs. |
| 5. Low, Bite little announced | Head thrown up and aside before the blow; the outline changes by 49 % in Bite, 44 in Swipe, 53 in Lunge. It stands 0.72 m high (was 0.69). |
| 6. Dead with its snout at the ceiling | Neck and head lie along the floor, in Death and in Dead. |

Checks: `check` nothing under the floor; `jumps.py` 0 jumps, most in one frame 52 degrees (Death); `lands.py` every blow lands.

## Still weak

- The smoke is cut out, not truly see-through: the hair material has no soft transparency and no light of its own. Close to, its edges are crisp. A material in Unity with dithered fade and a little emission would do most for this creature.
- From behind, seen level, the hindquarters are hard to read as legs. That is the intention, but it is the least readable view.
- Rift covers 2.19 m of its 2.20.
