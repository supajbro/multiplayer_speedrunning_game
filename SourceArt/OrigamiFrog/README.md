# Origami Frog

Open Gallery.html locally to browse the action render, four orthographic views, all 64 animation thumbnails and eight facial expressions. The four Sheet PNGs follow Clips.json in reading order. Launch.png uses the left hand for the pistol to match the supplied pose. The playable weapon actions use the character's right hand.

## Working in Blender

OrigamiFrog.blend was authored in Blender 5.3.1. Both 1024 × 1024 maps are packed. Select Armature and choose a named action in the Action Editor. Each starts on frame 1. The inclusive end frame is in Clips.json. Set the playback range to the selected action. Cycles include the returning pose. The rest height is 1.499 m and the origin sits on the floor between the feet.

The 53 exported bones include seven scarf segments, two lids, Pack, Balloon1 through Balloon3 and Weapon.L and Weapon.R. Twelve additional Blender controls stay out of the FBXs. Rotate the regular pose bones for FK. On Forearm or Shin, change the influence of “Switch FK to IK” from zero to one and move the same-side ArmIK or LegIK and its Pole. Match the target and pole to the current pose before switching mid-action. FootRoll adds local foot rotation. Grip adds local rotation to the digits. Each finger and tip can also be posed independently. Animate Spine, Chest, Neck, Head and the two Tail chains directly.

The Expression mesh carries the facial keys. The lid bones animate the idle blink so it survives mesh-free export. Use the expression keys individually. The hidden Dart and Balloon objects are separate references. The pistol origin is inside the grip. In Blender, align the pistol's world transform to the posed weapon bone. Its barrel points along local negative Y and Muzzle marks the cup opening. Cords appear in the launch render only.

## Export and validation

Assets/_Project/Models/Characters/OrigamiFrog contains the character, Animations, Props and Textures. Use the separate Leaf paper material for tinting. The dark inner folds share Trims and lining. UV islands deliberately reuse swatches in a grain atlas. The albedo uses sRGB and roughness uses linear data. A smoothness workflow needs inverted roughness.

The character has 12,222 body triangles and 1,136 expression triangles. Each vertex uses one or two bones. The FBXs use Y up and negative Z forward with unit scale conversion. Root remains fixed. Locomotion uses aligned contact phases. Weapon clips keep the legs in bind pose for upper-body masking.

The five review stages cover proportions, folded construction, material separation, extreme poses and the supplied launch pose. After inspection, the leg folds were rebuilt as continuous panels, the hand contact and balloon layout were adjusted, and the IK poles and scarf seams were corrected.

Verification.csv compares the saved source with 64 independent Blender FBX reimports across 1,650 sampled frames. The checks cover bind matrices, hierarchy, finite animation curves, frame ranges, loop endpoints and stationary root transforms. The largest absolute bone matrix element difference was below 0.000008. The mesh checks cover vertex weights, nonzero face areas, UV presence and duplicate face indices. The two props were reimported separately.

No Unity runtime or controller tests were performed. Sliding clearance was checked against 0.9 m in Blender for Slide_Loop and Slide_Downhill. Transitions can exceed that height. Gameplay speed, wall distance, clip blending, prop socket offsets after engine import and hand or scarf clearance during arbitrary blends still require in-engine review. The mesh uses overlapping folded parts at the joints. The validation does not certify collision-free motion.

