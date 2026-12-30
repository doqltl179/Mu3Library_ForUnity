# Unity, VRChat Settings, And Upload

VRChat changes its versions and limits. Before relying on a number here, read it in the [creator documentation](https://creators.vrchat.com/avatars/).

## Project
- Use the [Unity version that VRChat names](https://creators.vrchat.com/sdk/upgrade/current-unity-version); another one makes content that does not load. Take Unity from Unity and the SDK from VRChat, and ask the user before each download, with source and size.
- Make a project of its own for the avatar. Do not add it to one that the user already has.
- Build with editor scripts: import, materials, avatar, controllers. Run them with `-batchmode -executeMethod`; only the upload needs the window.
- Import: humanoid rig in the T-pose, normals from the file, shape keys without normals of their own, streaming mipmaps on. Masks are not sRGB.
- Before making a texture smaller, fill the area outside the UV islands with the color at their borders. Otherwise seams such as the wrist show as lines.
- Compare the material with the approved pictures in white, dim, colored, and back light. Rebuild painted steps of light with the masks of a toon shader, not with a plain unlit material.

## Limits
[Performance ranks on PC](https://creators.vrchat.com/avatars/avatar-performance-ranking-system), read on 2026-12-27. For Good: 70,000 triangles, 75 MB texture memory, 2 skinned meshes, 8 material slots, 150 bones, 8 PhysBones, 64 transforms moved by them, 8 colliders, 128 collision checks.

## Avatar
- Loose parts: the root of a [PhysBone](https://creators.vrchat.com/common-components/physbones) is the extra joint under the human bone, never the human bone itself, and never a bone that a constraint turns. Otherwise the component pulls the bone back to its place: the body trembles, and in a crouch it stays up. Set «Multi-Child Type» to Ignore for a root with several chains. When only one chain hangs on the extra joint, take the first bone of the chain as the root: the extra joint would swing too, and a collider in the head then pushes the whole tail over the shoulder. A chain of a single bone moves only with an «Endpoint Position».
- Walking: with «Immobile Type» [All Motion](https://creators.vrchat.com/common-components/physbones), the walk through the world drags loose parts backwards, and they stay there stiffly until the avatar stops. «World» takes out only the way through the world and leaves the movement of the body, so they swing with the steps; VRChat marks it as experimental. Start with an Immobile of 0.8 for a strap that hangs free, 0.9 for hems, 0.97 for hair, so that a run still blows it back a little, and 1 for the chest and for a strap that lies on it. Compare with `Walk`.
- Hems and straps: colliders on thighs, belly, and hips keep them out of the body, and a strap from the shoulder also needs them on the chest: put one at every height that it passes. After a change to «World», run `Walk` again. The drag had held the strap in another place, so a missing collider shows only now, although the angles are right. A collider in the right place helps more than a tighter limit on the angle. Make the radius of a chain follow the cloth, and test with a kick and on a chair. A collider that is too large pushes a strap into the cloth on its other side.
- View position: at the height of the middle of the pupils. The game turns the camera around the head bone and cuts away what is nearer than about 5 cm, so at the depth of the eyes a deep nod shows the inside of the clothes. Then move the position back towards the head bone, and leave its height alone. Compare candidates with `View`.
- Head Chop is seen only by the wearer, and hiding the neck with it leaves a hole there. Do not use it in place of a better view position.
- Eyes: bones for looking around, shape keys for blinking and for the lids.
- Gestures: `GestureLeft` and `GestureRight` are 0 neutral, 1 fist, 2 open hand, 3 pointing, 4 victory, 5 rock, 6 gun, 7 thumbs up. While an expression closes the eyes, switch the eyelids from tracking to animation, or a blink closes them twice.
- Add a menu to choose an expression, and a switch that turns off expressions by gesture.

## Checks
- Run [AvatarProbe.cs](AvatarProbe.cs) in a copy, so that it is never part of the uploaded project.
- Test loose parts on an avatar that really moves forward, as `Walk` does. In place, everything seems to swing. The walking clips of the SDK hold a single frame, so they do not show it either.
- `Walk` takes one avatar, so compare a few settings with one prefab and one run each. To compare many side by side with a script of your own, make each copy from the prefab before play mode starts, or put its bones back into the pose of the prefab first. A copy of an avatar that already moves takes its swung bones as the rest pose, and the same settings then give other results. Afterwards measure the built avatar with the same script, and go on only when its numbers match the chosen copy.
- `Walk` does not sway, bend, or crouch, and it does not see a strap or hair that sinks into an arm or into another loose part. Look at these yourself.
- In play mode, test each state of the controllers. Without a window, set the Animator to always animate, or it stands still. If the hips have the same height in every pose, something holds them; do not take that for a stable result.
- Several pictures in one frame all show the first pose of a skinned mesh. Bake the mesh for each picture. A baked mesh keeps the bounds of the original, so call `RecalculateBounds()`, or a whole garment is missing from some directions.

## Upload
1. The user signs in to the SDK themselves. Never type or ask for a password or code, and never open the files in which the tools keep the sign-in.
2. Ask for approval with the avatar's name, who will see it, and whether it is new or replaces one. Each upload needs an approval of its own, per «Confirm Before Irreversible Or Outward Actions» in [integrity.md](../../wiki/principles/integrity.md); trying the same upload again after it stopped is covered, a changed avatar is not.
3. When the checks ran in a copy, make a backup of the project, bring the changed files over, and compare the project with the copy: the triangles, and the prefab, controllers, menus, and materials as text, with GUIDs and file IDs replaced by the names of what they point to. Go on when only names that mean nothing differ. For an update, the ID of the avatar and its picture have to be the ones in the backup.
4. The SDK can open a window in which the user certifies that they hold the rights to the content. It is their statement: show them its wording, and press OK only when they answered that it is true. Otherwise leave the window to them. It comes back with the first upload after each start of the editor. While it is open, the log stands still at the start of the upload.
5. For an update, read name and visibility from the server first, and stop when they differ from the brief.
6. Upload from a menu item that calls the builder API of the SDK, with the SDK's window open, and log its progress. A new avatar is private unless the brief says otherwise.
7. The SDK makes the avatar's record and ID before it builds. Save the ID as soon as it exists, in the project and in a second place. Without it, the next upload makes a second avatar. When a first upload fails before or during the build, or the rights window is cancelled, the SDK deletes the record again: drop that ID. Keep it when only the sending failed. Keep the ID out of anything public, since it leads to the user's account.
8. Afterwards read the values from the server again: name, visibility, platform, and version. The version number does not count your uploads, so do not announce one; the time of the last change shows that the upload arrived. When the log stops after a successful build and shows no progress of the upload, read them before anything else, then reload the scripts and start again.
9. An update keeps the old thumbnail. Send a new picture only when it changed, and compare the one on the server afterwards. When only the picture changes, the SDK can replace it without a new build; it still needs the approval of step 2. The picture itself comes from the skill `character-thumbnail-make` if the catalog lists it.
10. Changing the visibility, renaming, or deleting an avatar are separate actions that need their own approval.
