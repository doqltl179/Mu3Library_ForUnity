# Expressions

## List
Agree on the list with the user. A set that covers speech, eye contact, and gestures:

| Group | Shape keys |
|---|---|
| Visemes, all 15, named `vrc.v_<name>` | sil, pp, ff, th, dd, kk, ch, ss, nn, rr, aa, e, ih, oh, ou |
| Eyelids | blink for both eyes and for each, lids for looking up and down |
| Eyes | smile, soft or half closed, wide; each for both eyes and for each |
| Brows | up for both and for each, down, angry, sad |
| Mouth | smile, frown, open round, pout, grin, smirk per side, and the styles the user likes, such as a cat mouth or a triangle |

- Make eyes, brows, and mouth separate keys, so that a gesture can combine them. The face at rest is the approved one; do not put an expression into it.
- `check_rig.py` asks for the visemes by name. Name the others with `--key`.

## Eyelids
- A blink brings the edge of the upper lid down onto the curve of the lower one. Draw that line first and move the surface to it.
- Tie each upper lash to one place on the edge of the lid and let it turn with the edge. Averaging the nearest points crushes the lashes.
- Lower lashes hug the edge of the lower lid. Tie each point to the triangle of skin nearest to it, so that it moves with the skin also halfway. Lashes with a movement of their own sink into the cheek while the eyes close.
- Closed lashes keep their length and thickness and fan downwards. The crease above the eye comes down only a little.
- Shadow painted around the open eye must not remain as a dark ring around the closed one.
- Neither iris, highlight, nor eye white may come through a closed or half-closed lid.

## Mouth
- An open mouth needs an inner mouth, teeth, and a tongue of its own, and an inside that is darker towards the back.
- At 45 degrees and from the side, the teeth must end inside the cheek and not be cut off by it. `ch`, `ss`, and `e` show this first.
- Lips keep their thickness and the line at the corners. A mouth drawn as a line keeps the same line width when it opens.

## Brows
- Angry, sad, and raised must be told apart at the size that a face has two meters away. Weak keys look like the face at rest.
- Move the brow along the skull, not straight up, and keep it visible through or above the bangs as it is at rest.

## Checks
- Make the table twice: close up without hair, to see the shape, and as in the game with hair. For a key of one side, look from that side.
- What is right at 0 and 100 % can go under the skin in between, where a lash slides over a lid that moves at another speed. `check_rig.py` counts the points that show at both ends but not on the way. It looks only at small parts that are not connected with the skin; look at lashes that were extruded from the lid yourself. Look at the keys that it names at 25, 50, and 75 %, close up, from the front, above, below, and the side.
- The count also takes in points that are hidden rightly for a moment, such as teeth behind a lip, so it hardly reaches zero. Compare it with the version before, and let the picture decide. It misses strands that clump together or come apart; only the picture shows those.
- Look at the combinations that the controller will play: a smile while talking, a blink on top of closed or smiling eyes, and brows with each eye key.
