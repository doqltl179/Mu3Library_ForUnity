---
name: vrchat-avatar-build
description: "Turn a finished 3D character model into a VRChat avatar for PC: skeleton and weights, expressions, a lighter version, the Unity project, checks in first person and in motion, and the upload, with the user's approval for each upload. Also adds outfits and hairstyles to change in the menu, and repairs such an avatar. Use when the user wants a character model rigged, given expressions, or put into VRChat, wants more clothes, another hairstyle, or a smaller download for an avatar, or reports a fault that shows when a rigged character moves, makes a face or gesture, or is in VRChat."
category: art
scope: opt-in
volatility: evolving
reviewed: 2026-12-30
---

# Build A VRChat Avatar

## Use When
- The user wants a finished character model in VRChat, or a part of that: the rig, the expressions, the lighter version, the Unity project, or the upload.
- The user wants another outfit or hairstyle for such an avatar, a part of the clothes that comes off, or a smaller download: then start with [wardrobe.md](wardrobe.md).
- The user reports a fault that shows when a rigged character moves, makes a face or gesture, or is in VRChat: then start at «Repair».

## Do Not Use When
- There is no finished model yet, the fault also shows in the unrigged model at rest, or the same character, rigged or not, shall also exist with other proportions, such as a chibi → `character-model-build`. Another outfit or hairstyle for an avatar that is already rigged stays here.
- The user wants a thumbnail or profile picture, or poses for one, and the character already has its rig and expressions → `character-thumbnail-make`.
- The target is another format or platform, such as VRM, a game, or VRChat on a phone → «No Owner Fits» in [routing.md](../../wiki/operating-model/routing.md).
- The user wants code for a Unity game or tool, not an avatar → the owner that «Selection Procedure» in [routing.md](../../wiki/operating-model/routing.md) finds.

## Inputs
- The approved model file, which stays as it is, and its build scripts when they exist.
- The target. When the user did not name one, ask whether the rig is for VRChat on PC.
- The limit: performance rank Good on PC, at most 70,000 triangles, unless the user names another.
- What should move by itself (hair, hems, straps), which expressions the user wants, and who may see the avatar: private unless they say otherwise.
- Blender, run without a window as `blender -b --factory-startup -P <script> -- <arguments>`, and from step 5 on Unity with the VRChat SDK. The scripts here were run with Blender 5.3, Unity 2022.3.22f1, and SDK 3.10.
- A VRChat account that may upload. The user signs in; see «Upload» in [unity.md](unity.md).

## Working Rules
- Every stage is a script that reads the last approved file and writes a new one into a folder of its own. Add the Unity settings with editor scripts too, so that a repair is one change and one new build.
- Run one render or one Unity at a time, and prefer a number from the CPU to a picture. Why: the user is working on the same computer.
- Show each pose, gesture, and expression in a table of pictures: one row each, from the front, 45 degrees, and the side, each picture at least 300 pixels and close enough to fill it. Why: small overviews hid gaps in a fist, cut-off teeth, and lashes that came loose, and the user found them.
- A performance rank, the SDK's checks, and pictures of still poses do not show how the avatar behaves in the game. Run every method of the probe in step 6 before each upload, also after a small change.

## Steps
After steps 2 to 6, show the user the result and what changed, and wait. Write their verdict into `verdicts.md` in their own words, and go on when they approve.

1. Write the brief down with the user. Done when each input has an answer.
2. Skeleton, weights, and hands per [rig.md](rig.md). Done when no test pose shows skin or an inner layer through the clothes, and each gesture has been looked at from the thumb's side and from the back of the hand.
3. Expressions per [expressions.md](expressions.md). Done when the table of all shape keys has no fault at 45 degrees and from the side, and the keys that move the lids or the mouth have none on the way there either.
4. Lighter version per «Light Version» in rig.md. Done when [check_rig.py](check_rig.py) reports no ERROR and each WARNING is fixed or explained, the full and the light version look the same side by side, at rest and bent, and the exported file has passed «Export» in rig.md.
5. Unity project per «Project» and «Avatar» in [unity.md](unity.md). Done when the scripts build the avatar from the exported file without a manual step.
6. Copy the project, put [AvatarProbe.cs](AvatarProbe.cs) into the copy, and run `Check`, `View`, `Crouch`, `Sit`, and `Walk` as its header says. Then go through «Checks» in unity.md. Done when none of the five reports an ERROR, no WARNING is left unexplained, the red line in `eyes.png` crosses the middle of the pupils, and every state of the controllers has been played, for each outfit with and without its coat, and with each hairstyle.
7. Ask for approval of the upload, then follow «Upload» in unity.md. Done when the values on the server match the brief.
8. Ask the user to try the avatar in the game: stand still, look down, crouch, sit, lie down, walk, run, talk, make each gesture, and change each outfit and hairstyle. Record the verdict; a fault goes to «Repair».

## Repair
1. Repeat the user's words as one checkable statement, with the pose and the view in which the fault shows. Look for one cause behind several faults that appeared together.
2. Find the likely cause here, and measure before changing anything:

   | The user sees | Likely cause | Check |
   |---|---|---|
   | The body trembles while standing still | A PhysBone whose root is a human bone | `Check` |
   | On crouching the camera drops, but the body stays up | The same, or a constraint that holds the hips | `Crouch` |
   | Clothes are see-through when looking down | The view position is too far forward, so the camera enters the clothes | `View` with several candidates |
   | The camera is higher or lower than the eyes | The view position was raised or lowered to avoid the row above | `eyes.png` of `View` |
   | A hem, strap, or hair stays pushed back while walking | A PhysBone that takes the walk through the world as movement | `Walk`, the angles |
   | A strap or hair vanishes into the chest or the clothes while walking or running | The row above, or no collider at a height that it passes | `Walk`, the percent buried |
   | On a chair the hips cave in at the front, or the trousers fold like a wedge | Weights of the thigh that reach far above the hip joint | `Sit`; then «Weights» in rig.md |
   | A ponytail bends over the shoulder, or a short lock does not move at all | A PhysBone on the wrong joint, or one without an endpoint | «Avatar» in unity.md |
   | Dark patches flicker in the hair while running or turning | An inner layer of hair swings through the outer one | «Another Hairstyle» in wardrobe.md |
   | Trousers come through the coat, or an inner layer through the outer one | The layers do not follow the same bone, or a collider is missing | `Walk` with `-out` |
   | Lashes break up or vanish while the eyes close | Points that go under the skin on the way | `check_rig.py`, then «Checks» in expressions.md |
   | A dark patch, a scrap, or a hole when the coat is off | Baked or reduced for the state with the coat | «Divide By What Is Visible Together» in wardrobe.md |
   | The hands look small or the fingers short | At rest too: the palm is too wide in the mesh. Only in a picture: the camera | Step 3 below for the mesh; for a picture the skill `character-thumbnail-make`, if the catalog lists it |
   | The avatar loads slowly | Texture formats that the bundle cannot compress | «Download Size» in wardrobe.md |
   | A gap in the fist, or the thumb looks wrong | Bends set by eye, or a thumb that was not turned at rest | «Hands» in rig.md |
   | A dark or odd patch that appears only in some poses | An inner layer that shows through, or a shadow painted for a part that moved | Hide layers one by one |
   | Stripes or folds became wavy | The reduction removed edges along them | «Light Version» in rig.md |
3. When the cause is in the mesh or the paint of the unrigged model, repair that part with «Repair» of the skill `character-model-build` if the catalog lists it; otherwise follow «No Owner Fits» in [routing.md](../../wiki/operating-model/routing.md) for this part. Then run the stages here again from the first one that the change touches.
4. Reproduce the fault in the probe or in a picture, fix it, and show the same measurement before and after.
5. Run step 6 again and ask for approval of the new upload.

## Output
- The rigged file, the light file, the exported FBX, the Unity project, and the scripts with the order to run them in.
- `verdicts.md`, the results of `check_rig.py` and of the probe, and the performance rank.
- The avatar's name, who can see it, and what was not checked, such as full-body tracking.
