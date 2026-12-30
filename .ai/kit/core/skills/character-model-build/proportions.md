# The Same Character In Other Proportions

For a smaller version of a finished character, such as a chibi of two heads or a figure of four. The numbers come from one character, approved at 6.7 heads and then, after many rejected versions, at 4.2 and 2.2. One head is the height from below the chin to the top of the hair, as [compare_proportions.py](compare_proportions.py) counts it.

## Age Before Proportion
- Decide with the user how old the figure shall look, and change everything that carries age. A small body under an adult face reads as an adult with bad proportions.

  | Heads | Shall read as | Face |
  |---|---|---|
  | 5.5 to 7 | Adult | Clear jaw line, narrow eyes, dense lashes |
  | About 4 | Older child | Round cheeks and jaw, lines thinner and paler, a little blush |
  | About 2 | Small child | The same, features fainter still, eyes taller, a hint of a smile |

- A figure that looks like a child is never made or shown bare, per «Working Rules» in [SKILL.md](SKILL.md). Give its body plain, natural curves and exaggerate none. Decline a sexualized version of it.

## Order
1. Copy the finished character; the original stays as it is. Agree on heads, height, and what must stay recognizable, such as the hair and the cut of the clothes.
2. Build the base: face, hair, and the body in its plain clothes, without the outfit. Show it painted and once with its edges drawn, from the front, 45 degrees, the side, and the back, beside the version before it. Go on when the user approves it. Why: nearly all rejections were about the base, and an outfit hides them until late.
3. Move what is finished (face, hands, clothes, and also bones and expressions when the character has them) with one smooth function that looks only at the place of a point. Layers keep their order, and UVs and weights stay valid. Compute each shape key again as the difference between two moved shapes.
4. Make new what does not survive being pressed small: ornaments, fewer and larger; hair, from wide surfaces that run from the parting to the tip per [hair.md](hair.md); shade, baked on the new shape; blush and painted shadow, at the place of the new features.
5. Put the outfit on, per «Outfit» below.
6. After each change, run `compare_proportions.py` with the original first, with `--undressed` until the outfit is on. It does not judge the age, the cheeks, the profile, or the seat, so look at those. Done when it gives no WARNING that you cannot explain and the user approves.
7. Go on with steps 9 and 10 of [SKILL.md](SKILL.md); each version has the vertex limit for itself. When the character has bones, check them and the expressions as steps 2 and 3 of the skill `vrchat-avatar-build` say, if the catalog lists it.

## Head
- Skull: at least 0.83 as wide as high below five heads; 0.77 was right for the adult. Round it per «Faults To Look For» in [head-and-face.md](head-and-face.md), and round the top of the hair with it. Compare it bald and gray with the version before.
- The lowest point of the round face is the chin, at the front. When it lies under the middle of the head, the cheek is cut off at 45 degrees and the chin is flat from the front.
- Cheeks are widest just below the eyes and run round to the chin. Straight or hollow ones look like a skull.
- Enlarge the eyes upwards, not sideways. From the outer corner to the edge of the face, 0.15 to 0.17 of half the face width was accepted and 0.20 was too much; the adult had 0.07.
- Close a wide space beside the eyes with the outline of the face, not by wrapping the eyes around it: an iris turned 12 to 17 degrees outwards was accepted, 34 looked like bulging eyes. The larger the eye, the rounder the face around it; lids and cheek lie on one round surface.
- Keep the ears close to the share of the head that they have on the adult: 0.95 of it at four heads and 0.8 at two were accepted, 0.5 looked wrong.
- Open the mouth in every shape key: in a short jaw, teeth and tongue come through the chin. Move the inside of the mouth back in that shape key.

## Neck And Shoulders
- The neck follows the body, not the head. From the chin to the shoulder joints it takes the same share of the whole height as on the original: 5.6% there, 5.4 to 5.8% accepted, 4.4% and less looked like raised shoulders, 6.6% and more like a long neck. Its width stays about the same share of the shoulders.
- After "too long" or "too short", go to a value between the two versions, not past it. Then look at the underside of the chin, the ears, the shoulders, and the collar again: they all move with the neck.
- When the head juts forward like a turtle's at 45 degrees, move the head back above the neck and the axis of the neck forward.
- For raised shoulders, see also «Body» in [body-and-clothes.md](body-and-clothes.md).

## Body
- Reduce widths together with the height. Shoulders kept at 97% on a body of 62% of the height looked pressed flat; 64% was accepted there.
- A small body turns into a row of tubes first. Give it the sections of «Body» in body-and-clothes.md. At four heads the legs must come together: ankle joints at 0.7 to 0.8 of the distance of the hip joints were accepted, 1.07 was not. At two heads, parallel legs were accepted.

## Outfit
- The outline of the clothes makes the character recognizable. Compare sleeves, waist, hem, and thighs as shares of the shoulders: sleeves 20% wider with a hem 16% narrower looked like another character, a waist 13% narrower looked pinched. For more shape, widen the cut at the pelvis and leave the waist.
- Measure how far each garment stands off the body on the original, and lay it over the new body with the same share.
- From the side, let the line from the back of the waist to the seat of the trousers run gently out and in again; a straight one looks flat, a sharp one like a step.
- Choose the points of a sleeve by how much they follow the bones of the arm, not by their place: on a short body, sleeve and coat lie side by side. A waistband under a jacket takes the weights of the jacket.
- Look at the figure with its arms down: a wide hem swallows the hands.

## Tell The User
- A large head sets limits that no shape removes: a deep nod drives the chin into the chest, and raised hands disappear behind the head. Say so, with the angle at which it starts.
