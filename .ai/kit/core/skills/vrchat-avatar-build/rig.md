# Skeleton, Weights, And Light Version

## Skeleton
- One armature with the bones that Unity's humanoid rig asks for: hips, spine, chest, neck, head, and per side shoulder, arm, leg, toes, eye, and three bones per finger. Keep the pose in which the model was built; Unity stores the T-pose in its avatar definition.
- Give each loose thing (hair, coat hem, strap) chains of its own. Under the human bone that carries it, put one extra joint first, for example `HairRoot` under `Head`, and hang the chains on that. Why: a PhysBone must not start at a human bone, and Unity needs the joint in the file.
- Plan the chains against the limits under «Limits» in [unity.md](unity.md): group strands instead of giving each one a chain.
- For a flat, drawn eye, put the pivot of the eye bone about 20 cm behind the face and turn it by one or two degrees. Why: around a pivot inside the eye, the iris sinks into the white.

## Weights
- Compute weights with the skeleton as it was when it was fitted to the model. When joints move later, carry the weights over; do not compute them again.
- Weight the unsplit body and let both sides of a cut have the same weights. `check_rig.py` lists open borders that would come apart.
- Clothes take their weights from the body below. A stitch, button, or crease takes them from the triangle of cloth right below it, not from the nearest vertex.
- At most four bones per vertex, adding up to 1. When there are more, hand the smallest share to a bone that moves alike; dropping it pulls neighboring points apart.
- Keep the share of the thigh to the region around the hip joint. Automatic or widely smoothed weights let it pull on the pelvis up to 10 cm above the joint: standing looks right, and on a chair the front folds in like a wedge. At human size, let the share run out about 8 cm above the joint in front, where the cloth folds, and spread it more widely behind, where it stretches.
- Give the middle of that region to a helper bone per side: at the place of the thigh bone, a child of the hips, turned by half of what the thigh turns (Copy Rotation in Blender, a `VRCRotationConstraint` with weight 0.5 in Unity). Between two bones alone, the fold loses volume.
- Change trousers and coat by the same rule, the coat a little wider. As long as both fold in together, the coat hides the fault; repaired trousers come through a coat that was left as it was.
- Let a coat front follow the thigh only in part. With full weight it is dragged between the legs.
- Do not paint the shadow of a part that moves onto the cloth below it. It stays behind as a dark mark.
- A band around the wrist takes the same weights as the skin right below it, at every point. Otherwise it lifts off, or the arm comes through, when the hand turns.
- The back of a collar or lapel shows when the arms go up. Give it the weights of its front side, and keep it about 1 mm behind the front. Where a thin piece such as a pocket flap lies on cloth that folds inwards, its back comes through its front: remove the back, which no one sees.

## Hands
- Set the bend of a fist by computing where the fingers touch the palm, not by eye.
- At rest, turn the thumb by about 40 degrees around its own length. While its nail faces the same way as the back of the hand, no bend looks right.
- In a fist, lay the thumb across the side of the bent index finger; do not only curl it forward. Solve it for each gesture that closes the hand.
- When the shape of a hand changes later, such as a narrower palm or webs that move towards the wrist, the moved points keep their old weights. Look at every gesture again.
- Look from the palm, the back at 45 degrees, the thumb's side, and the little finger's side. The palm alone hides the gap at the root of the thumb.

## Test Poses
- Arms up, forward, and crossed; crouch, chair, kneel, lie, walk, run, kick; head turned and bent all the way down; every gesture.
- Count points of an inner layer that lie outside the outer one, compared with the rest pose, before looking at pictures. Then look at each pose from the front, both 45-degree sides, and both sides. The count does not see cloth and skin that cave in together; on a chair, look at the hips from the front and slightly above, with and without the coat.

## Light Version
- The limit counts triangles, not vertices. Keep the full file, and make the light one from it with the same UVs, bones, and shape keys.
- Merge to at most two skinned meshes and eight materials: the face with its shape keys, and everything else. Shape keys on a small mesh cost less. An avatar whose clothes come off is divided as [wardrobe.md](wardrobe.md) says instead.
- Reduce flat areas first. Leave the face, the hands, the bends of joints, seams between parts, and the open borders of layered cloth. Why: when the border of shell and lining is reduced, shreds of lining show outside.
- Never use an automatic reduction on hands: it leaves long, crossing triangles that show in every gesture. Take out whole rings between the joints by hand, and look at a picture with the edges drawn in.
- On striped or pleated cloth, remove only the rings that run across the stripes.
- When the cloth moves by reduction, move the creases, stitches, and buttons on it by the same amount.
- Remove faces that no one can see: cast rays from many directions in all test poses. Never put the outermost layer among the candidates, and look into sleeves, collar, and hem afterwards.
- Where shell and lining lie close together, move only the lining inwards, by 1 to 2 mm.

## Export
- Export the armature and the meshes with bones in the rest pose, scale applied, no leaf bones, and no animation. On a mesh with shape keys, the FBX export keeps either the keys or the effect of its modifiers, so apply the modifiers of every mesh before making the keys, and export with «Apply Modifiers» off.
- Read the FBX back into an empty Blender file and compare vertices, triangles, bones with their positions, materials, and how far each shape key moves. Done when nothing differs.
