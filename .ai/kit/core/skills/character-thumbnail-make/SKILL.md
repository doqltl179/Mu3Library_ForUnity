---
name: character-thumbnail-make
description: "Make a thumbnail or profile picture of a rigged 3D character: scenes in which gesture, hands, gaze, expression, and camera belong to one moment, numbered proposals shown at the size at which the picture will appear, and the chosen one finished with its background and text. Use when the user wants a thumbnail, profile picture, cover, or poses for one, of a 3D character or avatar, or says that such a picture looks plain, stiff, or alike, or that the hands look small in it."
category: art
scope: opt-in
volatility: evolving
reviewed: 2026-12-29
---

# Make A Character Thumbnail

## Use When
- The user wants a thumbnail, profile picture, or cover picture of a 3D character that has a rig, or poses for one.
- The user judges such a picture or its pose: then start at step 7.

## Do Not Use When
- The character has no rig or no expressions yet, or the pictures are for checking them → `vrchat-avatar-build`.
- The character itself shall take the pose in a game or an animation, not in a picture → «No Owner Fits» in [routing.md](../../wiki/operating-model/routing.md).
- The picture shows no 3D character, such as an icon or a drawn illustration → «No Owner Fits» in [routing.md](../../wiki/operating-model/routing.md).

## Inputs
- The rigged character with its expressions, opened in the program that shows it the way its viewers will see it: for a game avatar, a copy of the engine project, not Blender.
- The place where the picture appears: its size in pixels, the part of the picture that is visible there, and what is laid over it. Measure these on a screenshot of the user. An avatar card in VRChat, measured on 2026-12-29: a picture of 1200 by 900, of which rows 10 % to 88 % are visible, with icons over the right 31 % between rows 10 % and 32 %.
- What the picture should say about the character, the background and text, and earlier verdicts of the user.
- Python with Pillow for [contact_sheet.py](contact_sheet.py).

## Working Rules
- Pose, hands, gaze, expression, and camera are one set, made for one moment. Why: poses with one expression for all were rejected as all the same, and an expression added afterwards does not fit the gesture.
- Judge at the size at which the picture appears, not only large. A gesture that is good in the large picture can be cut off or unreadable on the card, so a good pose and a good thumbnail are two judgments.
- Run one render at a time, at about 800 by 600 while posing, and in full size only for the proposals.
- Take the pictures in a copy of the project. The camera, the poses, and props do not become part of the avatar. Tell the user which things in a picture the avatar does not have.

## Steps
1. Agree with the user on the inputs above, and measure the place on their screenshot. Done when the visible part and what covers it are known as shares of the picture.
2. Write about nine scenes, one line each: what the character says or thinks at this moment, then body, both hands, gaze, expression, and camera, per «Scene» and «Camera» in [posing.md](posing.md). Done when no two scenes share both the camera and the expression.
3. Pose each scene per posing.md, from a script that holds all of them, and look at small pictures. Done when no picture shows a fault from «Faults» there.
4. Take the pictures with a transparent background. When the program cannot, take each twice, on black and on white, and compute the transparency from the difference.
5. Put the same background and text behind every proposal, so that the user judges only the scene.
6. Run `contact_sheet.py` over the finished pictures. It makes two numbered sheets, one large with the borders of the visible part drawn in, and one as the pictures appear in their place. Look at both yourself. Done when the head, the hands, and the text lie inside the visible part of each picture and nothing is laid over the face.
7. Show both sheets and wait. Record the verdict in the user's own words. When none is chosen, do not adjust the old ones:
   - Ask of each comment whether it is about the pose, the framing, or the expression. «Best pose» and «best thumbnail» can be two different pictures; combine what is good in each.
   - When the user finds all of them a little off without a reason, look for what they have in common, such as the same distance, eye height, and upright body, and change that.
   - Go back to step 2 for a new batch and go on with the numbers (`--first`), so that a number means one picture.
8. Finish the chosen one at full size, and look at it once more at the size of its place. Done when the user has the picture, and the scene, the pose, and the settings are stored for the next time, for example after a change of clothes.
9. When the picture belongs to an avatar in VRChat, send it with «Upload» of the skill `vrchat-avatar-build` if the catalog lists it. Publishing it anywhere needs the user's approval, per «Confirm Before Irreversible Or Outward Actions» in [integrity.md](../../wiki/principles/integrity.md).

## Output
- The finished picture, the sheets, and the scripts with the order to run them in.
- The verdict on each batch, and which things in the picture the avatar does not have.
- Faults of the model that the poses brought to light. Repair them in the model, not in the picture: with «Repair» of `character-model-build` when they also show at rest, of `vrchat-avatar-build` when they show only in a pose, each if the catalog lists it.
