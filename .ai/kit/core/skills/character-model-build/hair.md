# Hair

Hair is judged by its large shape first. Strands, color, and gloss on a rejected shape are lost work.

## Order
1. Ask for a photo or a named style. Do not carry over the last style without asking.
2. Large shape in gray: the outline from all sides, the parting, the bangs, where the ends fall. Show it.
3. Middle shapes: broad folds inside each layer. Then a few loose strands. Show it.
4. Paint, per [paint.md](paint.md).

## How To Build It
- Build broad sheets, each a few guide curves joined into one surface that runs from the parting to the ends, with shallow folds across it. Split a sheet into strands only near its ends, and let the strands share their points above the split.
- Do not build it from closed, swollen locks, from one shell with grooves, or from hundreds of thin strands. These read as clumps, a helmet, and wire.
- Cut the ends like scissors do: blunt or slightly slanted, at uneven widths and depths. Ends that all run to a point look like spikes, and even ones like a saw. Long loose strands and a tied tail do taper, each by its own amount and split at its own height, with long, fine painted hairs at the end.
- Use separate layers: outer hair, neck, upper layer to ear height, side hair, bangs, and three to six loose strands. Keep about 0.4 cm between layers at human size; closer layers cut through each other and the edge between them becomes ragged. Put more points at a lifted edge.
- Keep the roots close to the skull and give volume from the cheeks to the ends. Hair pressed on everywhere becomes a bell, and hair lifted at the roots floats.
- Side hair covers the edge of the cheeks. A face that is open to both sides looks wide.
- Where two sheets meet, give the points along the edge the same places, or lift one clearly above the other. A slight overlap cuts through itself in a wavy line.
- Hair that is combed back and tied shows the whole hairline. Lift the edge of the sheet 1 to 5 mm off the skin, let its last 2 mm run into the color of the skin, and add short hairs only; long ones look like a tear. Give the combed folds uneven widths and heights, or the head looks like a pumpkin.
- Keep the crown as broad and flat as the skull below it, and the combed sheet lower than the roots of the bangs, or a peak stands out from the front. Use more rows where a tail or the back of the head bends sharply.
- Spend about a sixth of the vertex limit on hair.

## Faults To Look For
- The silhouette from 0, 45, 90, 135, and 180 degrees and from above: no corner, dent, or bump, with accessories hidden. Look at the crown from close above too: gloss of even length and height looks like a string of beads only from there.
- Skin or scalp showing between layers when seen from above and behind.
- Hair that cuts through lashes, eyebrows, or collar: count it with `--apart` of [check_model.py](check_model.py). The ears belong to the head, which a scalp cap touches on purpose: name only the loose layers for that pair (`--apart "Head:Hair_Bangs"`), not `Hair_*`.
- A saw or a wave along an edge: find out first whether the mesh or the painted picture makes it.
- After the skull, ears, or face width changed: move only the hair that touches, and compare the silhouette with the approved one.
