# Outfits, Hairstyles, And Download Size

For a second outfit or hairstyle, a coat that comes off, or a file that has become too large. The sizes and counts were measured on one avatar with two outfits and two hairstyles.

## Agree First
- The style, with a picture or two that the user likes.
- What belongs to the coat. The user counts what hangs on it or is worn over it (a tape, a strap, a cushion on the sleeve) as part of the coat, so it goes when the coat goes.
- The performance rank. [Objects that are switched off count too](https://creators.vrchat.com/avatars/avatar-performance-ranking-system), so each outfit adds its full triangles, meshes, and materials. The division below needs four skinned meshes for one outfit with a coat that comes off, and Good allows two, so Good is lost with the first such coat, and as well with a second hairstyle. Say this with numbers, and let the user choose between the clothes and the rank. When their limit is in vertices or triangles, ask whether it counts everything in the file or what shows at once: the avatar measured here held 80,700 vertices, at most 50,200 of them at once. Give the triangles agreed on here to `check_rig.py` with `--max-triangles`.

## Divide By What Is Visible Together
- One mesh for the face, one for body and hair, and for each outfit one for the base and one for the coat. With a second hairstyle, each hairstyle becomes a mesh of its own. An object is then switched as a whole.
- An inner layer that two outfits share stays one mesh, with a material or a shape key for each outfit.
- Under a tight sleeve, make the arm thinner with a shape key that is on while the sleeve is worn, instead of cutting it away. A cut arm shows when the coat comes off.
- Taking the coat off shows what nobody has seen before. Look at the outfit without it from all sides, at rest and in the test poses: shadow of the coat baked into the shirt, cloth that was reduced because it was hidden, scraps, an open back of a collar. Bake it again without the coat.

## Order
- Model and paint the outfit on the approved, unrigged body with steps 6 and 8 to 10 of the skill `character-model-build` if the catalog lists it; otherwise follow «No Owner Fits» in [routing.md](../../wiki/operating-model/routing.md) for this part. Its verdicts of the user, first in gray and then painted, count here too.
- Then run steps 2 and 4 to 8 of [SKILL.md](SKILL.md) for the new parts, and for the old ones as far as they change.
- Test the coat of one outfit with the trousers of that outfit in walk, run, crouch, and on a chair. Trousers push through at the side and the hem of the coat first; move the part of them that the coat hides inwards.

## Another Hairstyle
- Shape and paint it with steps 5 and 8 to 10 of the skill `character-model-build` if the catalog lists it; otherwise follow «No Owner Fits» in [routing.md](../../wiki/operating-model/routing.md) for this part. The user picks the style first, and approves it before it gets bones. Then run steps 2 and 4 to 8 of [SKILL.md](SKILL.md) for it, as for an outfit.
- Show it next to the approved hairstyle from the same angles: front, 45 degrees, side, back, and above. A peak on the crown and coarse ends that seemed fine alone stood out at once.
- Give each hairstyle bones and PhysBones of its own, and first take the old hair out of the mesh of the body.
- Do not let layers that overlap swing apart. The shaded inside of one layer comes through the other as a dark patch while the avatar runs or turns. Tie them to the same bone where they overlap, and let only the free ends swing. `Walk` does not count one loose part inside another, so look at its pictures of the run close to the head.
- Limit the angle of a tail to about 35 degrees. At 50, it folded into the neck between a crouch and a chair.
- Side hair that clears one collar can sink into a higher one. Run `Walk` with each outfit, and give the side hair colliders at the collar that it touches.

## Menu
- Keep the outfits in one table in the build script: name, meshes, coat, PhysBones, icon. Hairstyles get a second table and an Int parameter of their own. Meshes, menu, parameters, and animations are built from these tables, so that the next outfit or hairstyle is one row. Let the checks read them too, so that they cover each combination.
- An Int parameter for the outfit and a Bool for the coat, [saved and synchronized](https://creators.vrchat.com/avatars/animator-parameters). An Int takes 8 of the 256 synchronized bits, a Bool 1. One page of a menu holds [8 controls](https://creators.vrchat.com/avatars/expression-menu-and-controls/).
- Animate every switched object in every state, also the ones that are off, so that no state keeps something from the one before.
- Switch the PhysBones of an outfit or hairstyle together with it, and set «Reset When Disabled». Otherwise a strap comes back where it hung when it was switched off.
- Test each change from each state to each other one, n × (n−1) of them: compare which objects and shape keys are on with the table. Do the same for each hairstyle with each outfit. Then run `Walk`, `Sit`, and `View` for each state with `-on` and `-off`. These switch objects by name, so put the PhysBones of an outfit or hairstyle on objects of their own, and name these too.

## Download Size
- [The limit on PC](https://creators.vrchat.com/avatars/avatar-size-limits) was 200 MB to download and 500 MB unpacked on 2026-12-29. Friends load the avatar long before that is a problem, so ask what is large first: list the size of every texture in the built bundle.
- Change the format before the resolution. The bundle is compressed again, and BC7 hardly shrinks in it: a texture of 2048 pixels took 2 to 3 MB as BC7 and 0.6 to 1.2 MB as DXT1. BC7 stays for smooth skin and eyes, where DXT1 shows blocks, and for anything with transparency, such as lace, which DXT1 loses. Opaque cloth takes DXT1. Leave normal maps in the format for normal maps.
- Then halve textures of parts that are small in the picture. Do not reduce masks for painted shadow much: their borders become steps.
- Compare the avatar before and after, close to the face and at two meters. One avatar went from 33.5 to 15.5 MB this way.
