# Paint

## One Style
- Decide once how light works and use it for every object: either painted light with materials that ignore lamps, or lit materials for all. A toon face over realistic cloth is the most common reason why good parts look wrong together. `check_model.py` names the materials when the model mixes painted light, toon steps, and materials lit by the scene.
- The style also decides how much is drawn. A stylized face with a realistically shaded nose, brow, and eye area looks half finished: keep the middle of the face nearly empty.
- Compare brightness over the whole body: dark clothes must be dark. When black looks milky, look for what is added on top (gloss, rim light, a threshold for the lit side) before darkening the color.

## Partial Shading
- Never leave a surface in one flat color, and never cover it with noise either. Paint wide, soft areas of a second color where the form turns or folds.
- Shift the hue in shadow instead of adding gray or black. Paint through a color ramp, so that one table changes the whole skin.

| Surface | Where the second color goes |
|---|---|
| Face | Cheeks, ears, the edge under the jaw. The front stays bright down to the chin |
| Nose | By the direction of its faces: one side a little darker, a soft tone below the tip. A drawn line alone works from the front and fails from every other side |
| Neck and jaw | Shadow only on the neck. Take its border from the same line that shapes the jaw; a border from normals climbs the cheek |
| Body | Collarbone, armpit, inner elbow, inner thigh, back of the knee, finger joints. The bare body alone must look finished |
| Hair | One main color; roots, gaps, and ends in other hues. Visible strands only above each split and a few per fold |
| Clothes | Below folds, along seams, inside openings; the weave stays fainter than the shading |

- Change skin colors for face, ears, body, and the seam between them together, and measure the difference at the seam (at most 4 of 255).
- Do not paint a cast shadow of the bangs as bars on the forehead.

## Eyes
Build the iris from large shapes: a dark upper part, light coming back from below, a thin rim, one or two highlights. Fine rays make it look like an animal's eye. Glitter and many highlights do not replace this.

## Gloss On Hair
A band that follows the head, soft on its upper side and broken into points on its lower side. Place it low, about 15 degrees above the middle of the head; at 45 degrees it disappears behind the top from the front.

## Making The Textures
- Unwrap before painting. When stains or steps appear, count overlapping UVs first ([check_model.py](check_model.py)), then look at the paint. Fingers, the area behind the ears, and strand ends overlap most often.
- Bake on the CPU, and hide the body below clothes for it, or its shadow ends up on the cloth.
- A mask by position needs a limit for the back too, or blush also lands behind the head. Render the bald, bare body to find such spots.
- Painting the hair makes shape faults visible that gray did not show. Move those edges a few millimeters at most.
