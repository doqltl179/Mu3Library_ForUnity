# Head And Face

The numbers were measured on popular stylized avatars. The unit is the distance between the two pupils, so that heads of any size compare.

## Order
1. Draw lines first, in 3D: the profile from the forehead to the neck, the line where the front of the face turns to the side, the jaw line from the chin to behind the ear, and the outlines of eyes and mouth.
2. Lay faces through these lines, with closed rings around the eyes, the mouth, and the nose. Do not blend spheres or stack cross-sections: that leaves cheeks and jaw without a place where the surface turns.
3. Compare with a reference: same pupil distance, same height of the eyes, both bald and gray, outlines on top of each other. Align front and back by the forehead, not by the bangs.

## Proportions

| Measure | Start |
|---|---|
| Eyes to chin | 0.9 to 1.1 |
| Width of the iris | 0.28 to 0.39; near 0.5 the face looks childish |
| Width of an open eye | 0.5 to 0.6 |
| Mouth, from the eyes down to the chin | 60% of the way |
| Face width 0.8 below the eyes | 1.3 to 1.4 |

After any change to the size of the head, compare the whole body again («Body» in [body-and-clothes.md](body-and-clothes.md)).

## Faults To Look For

| Where | Check |
|---|---|
| 25 to 65 degrees, far side | The outline goes in at the eye, out at the cheek beside the mouth, and turns below it. This is the view that front and side views miss |
| 90 degrees | Below the lower lip the outline goes in before the chin; the tip of the nose stands clear of the forehead line; the chin does not stick out beyond the lips |
| 65, 90, and 120 degrees, hair hidden | The jaw line runs in one curve from the chin to behind the ear and on into the neck, without a hook or a second line |
| Front | The space between the outer corner of the eye and the edge of the face is narrow; the ears are visible and about as tall as eyebrow to the tip of the nose |
| Above and below | The skull is round without corners, the face is not a flat plate |
| Front, bald | The crown closes like half a ball, and the skull is widest at 0.45 to 0.6 of the way from the chin to its top. A crown that comes to a point with the widest place at the eyes looks like an egg; more width without the round crown looks like a box |
| 90 degrees, bald | A circle fits from the forehead over the crown to the back of the head within 3%. From there into the neck the outline is one line that you draw, not what the neck leaves over, or it breaks like a shelf |

## Uneven Surface
- Ripples appear where two local changes meet, such as the eye corner, the ear, and the jaw line, each moved on its own: beside the cheekbone, in front of the ear, and where the jaw runs into the neck. Paint hides them; look at 65, 90, and 120 degrees and from below, bald, with `--clay` in several lights and with `--stripes`.
- Remove only waves shorter than a chosen length (about 5 cm on the cheek and 3 cm at the jaw, at human size) and keep the large shape. Leave the rims of eyes, mouth, and ears out of the calculation, or their sharp turns spread into the skin. Averaging each point with its neighbors shrinks the face instead.
- Move points only along their normals, so that the paint does not slide, and compare the outlines before and after: a millimeter or two is enough.

## Eyes
- The upper lid is rather flat and covers the top of the iris, up to a third of it. An iris that is visible all around looks startled.
- Expression comes from the height and the lines of the lids, not from the width. For a sly or calm look, lower the middle of the upper lid and raise the outer part of the lower lid; the upper lid alone looks sleepy. Do not flatten the iris with it.
- The pupil is round or a little higher than wide, and close in color to the iris.
- The band of the upper lashes follows the eye and bends down at the outer corner. Vary its width, not its strength of color; leave the inner corner without a line.
- Lashes stand in clumps, long and short in turn, lie along the band, and lift only at the tip. Measure their length along the skin. Evenly spaced upright ones look like thorns.
- The inner side of the lash band reaches back far enough to hide the edge of the eye opening from the side.
- Keep eyebrows and lid crease close to the eye.

## Expression
Model a neutral face unless the user asks for another. Eyes, eyebrows, and mouth must say the same thing: sly eyes over a blank mouth look wrong without the viewer knowing why.
