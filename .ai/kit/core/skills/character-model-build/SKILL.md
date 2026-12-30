---
name: character-model-build
description: "Build a stylized 3D character in Blender, from a design to a painted model split into parts: gray head and body first, then hair, clothes, parts, paint, and checks from all sides, with the user's verdict after each stage. Also adds a garment or hairstyle before it is rigged, repairs one part, or makes the same character in other proportions, such as a chibi. Rigging, expressions, export, and code that draws or loads a model are not included. Use when the user asks for a 3D character, avatar, or virtual streamer model, or says that the face, hair, body, clothes, or texture of one looks off."
category: art
scope: opt-in
volatility: evolving
reviewed: 2026-12-30
---

# Build A Character Model

## Use When
- The user asks for a new 3D character model in Blender.
- The user judges a part or the whole of such a model: then start at «Repair».
- A finished model gets another garment or hairstyle: then start at step 6, or at step 5 for hair, and go on with steps 8 to 10 for the new part only. For a model that is already rigged for VRChat, `vrchat-avatar-build` leads this work, if the catalog lists it, and calls these steps.
- A finished character, rigged or not, shall also exist with other proportions, such as a chibi of two heads: then follow [proportions.md](proportions.md), which says where these steps apply.

## Do Not Use When
- The work is code that draws or loads a model, such as a shader or an importer → the owner that «Selection Procedure» in [routing.md](../../wiki/operating-model/routing.md) finds.
- The model is finished and the user wants it rigged, given expressions, or put into VRChat, with VRChat or no target named; a model that is already rigged for VRChat shall get another outfit or hairstyle; or the fault shows only when the rigged model moves or only in VRChat → `vrchat-avatar-build`.
- The user wants a thumbnail, a profile picture, or poses for one, from a rigged character → `character-thumbnail-make`.
- The user wants a rig, expressions, an export, or a repair of these that no skill in `.ai/generated/catalog.md` covers → «No Owner Fits» in [routing.md](../../wiki/operating-model/routing.md).

## Inputs
- Blender (the scripts here were run with 5.3), without a window: `blender -b --factory-startup -P <script> -- <arguments>`. Building, baking, [check_model.py](check_model.py), and [compare_proportions.py](compare_proportions.py) use the CPU; [render_views.py](render_views.py) uses the GPU unless given `--cpu`.
- The brief: who the character is, the style, two or three models or pictures the user likes, the vertex limit (70,000 for the whole character with modifiers applied, unless the user names one), and the folder for the files.
- A reference the user bought or found is for measuring only: proportions, outlines, how the surface flows, how light and dark are placed. Copy no mesh, texture, weight, or UV map from it, let no build script open it, and keep its renders out of what you deliver. When its license says more, the license decides.

## Working Rules
- Every stage is a script that reads the last approved file and writes a new one into a folder of its own (`stages/07_hair/`). Never overwrite an approved file. Delete the output before a build, so that a crash cannot leave an old file that looks like the new one.
- The numbers in the supporting pages are starting values. The user's references and verdicts replace them.
- Judge shape in gray (`--clay`), without paint: color hides a wrong shape, and gray hides a wrong color. Light it from the front, from behind (`--light 150:30`), and from below, and look once with `--stripes`: a surface can be uneven in one light and look smooth in another.
- Run one render at a time, small (about 400 pixels a view, 8 samples), and only when a picture answers a question. Measure with the CPU instead where a number answers it. Why: the user is working on the same computer.
- Look at every change from all default views of render_views.py: 0, 35, 65, 90, and 180 degrees, the other side, above, and below. First the part close up, then the whole body, each with the same `--frame` as before the change. Why: a part that is right alone can still not fit the rest, and a front view hides most faults.
- Show the user the whole face and the whole figure; enlarged parts are for your own check. Beauty comes from how the parts go together: when a part is fine alone but stands apart from the rest, change the part, or propose the change when the part is already approved.
- Model the body under the clothes like a mannequin, without sexual detail. A figure that looks like a child is never bare: from step 4 on, its body mesh is a plain sleeveless top and shorts, with no skin under them, and that is what «bare» and «without clothes» mean for it in every step.

## Steps
After steps 2 to 9, show the user the views of the stage and what changed, and wait. Write their verdict into `verdicts.md` in their own words. Go on when they approve; an approved shape changes later only when they ask for it.

1. Write the brief down with the user. When they also want a rig, expressions, or an export, say that this skill ends at the unrigged model. The skill `vrchat-avatar-build` continues from there for VRChat on PC when the catalog lists it; agree on what to do about the rest. Done when each input above has an answer.
2. Design: take one theme from which every detail follows, with one accent color, and show it as one rough 3D figure with clothes and hair. When the user brings a finished design, build the rough figure from it and change nothing on your own. Do not line up generated pictures to choose from. Why: they repeat familiar combinations, and the user cannot judge the model from them.
3. Head in gray, bald, with plain eyes, per [head-and-face.md](head-and-face.md). Done when the outlines at 0, 25, 35, 45, 55, 65, and 90 degrees have been compared with the references.
4. Body in gray, without clothes or hair, as one mesh with the head, per «Body» in [body-and-clothes.md](body-and-clothes.md). Done when each joint has been bent and looked at, and the user has approved the bare figure as a whole, face included. Put nothing on it before that. Why: when the base changes later, hair, clothes, and expressions have to be made again.
5. Hair in gray, large shape only, from a photo or style the user picked, per [hair.md](hair.md). Refine it only after the large shape is approved.
6. Clothes and accessories on the body, per «Clothes» in body-and-clothes.md.
7. Split the body into parts, only now that everything worn is finished, per «Parts» in body-and-clothes.md. Done when the split model looks the same as before.
8. Paint skin, eyes, hair, and clothes in one style, per [paint.md](paint.md).
9. Final check: the views of «Working Rules» for the dressed model and for the bare body, in a neutral pose, bent, walking, sitting, and with raised arms. For the poses, take a copy of the file, give the body a throwaway armature, copy its weights to the clothes, and tie the hair to the head; the copy is not delivered. Fix only faults, not the design. Done when no pose shows skin through the clothes or a torn seam between parts that the armature itself did not cause.
10. Deliver: pack the images or keep them beside the file with relative paths, and run `check_model.py` with one `--apart` for each pair that must not touch, such as eyelashes and hair. Done when it reports no ERROR and each WARNING is fixed or explained. Open the delivered file once more and render it.

## Repair
1. Render the part and the whole from the angles where the user sees the fault, and repeat their words as one checkable statement ("the jaw line breaks behind the ear at 90 degrees").
2. Find the cause before changing anything: measure, or hide objects one by one (`--hide`). For a dark or odd spot, cast a ray from that pixel and read which face, UV position, and color it hits.
3. When the user cannot say what is wrong, or the same part was rejected twice, stop adjusting. Put the model next to a reference in the same gray, frame, and light, name the differences by size, and switch each one on alone in a copy. Show that test picture and let the user choose.
4. Fix it in a new stage. Prefer moving points over new faces, so that UVs and paint stay valid. Check that the objects you did not mean to change are identical.
5. When the user also rejects the version made after step 3, rebuild the part with another method instead of adjusting it again.

## Output
- The model file with its textures, a picture of it from all sides, and the vertex count against the limit.
- Beside the model, and kept with it: the build scripts with the order to run them in, the approved files in `stages/`, `verdicts.md`, and the result of `check_model.py`.
- What was not checked, such as how it moves with a real rig.
