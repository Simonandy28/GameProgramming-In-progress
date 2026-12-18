# Warheart for Kingrush

This version uses Kingrush's existing player, `InteractionController`, `IInteractable`, health and general interaction prompt. It does not replace your shared player, camera, UI prefabs, scripts or main scenes.

Based on the Kingrush branch at commit `19b46ce5178fe55b4e5a8c10ff597b121554609a`.

## Import and play

From GitHub: pull the `Kingrush` branch, open the Unity project at `Kingrush/Kingrush`, then open `Assets/Scenes/Warheart/WarheartDemo.unity` and press Play. The required Warheart assets and scripts are already included; there is no separate package to import.

For the separately exported Unity package instead:

1. Open your Kingrush Unity project. This package targets Unity 6000.6.11f1 and the packages already used by Kingrush.
2. Import `Warheart_Kingrush.unitypackage` using Assets > Import Package > Custom Package.
3. Open `Assets/Scenes/Warheart/WarheartDemo.unity`, or Tools > Warheart > Open Kingrush demo, and press Play.

The demo uses instances of your existing `PlayerCharacter`, `CameraHolder`, `UI/Canvas` and `UI/InteractionPrompt` prefabs. Their prefab assets are not edited or included as replacements in the package.

## Add it to your level

Drag `Assets/Prefabs/Warheart/Warheart.prefab` into the level. Use the player that already has your shared `InteractionController` and its assigned Interaction UI on the general Canvas. Face the console and press E. Do not add a second player or a second interaction controller.

The console's `WarheartInteraction` implements your global `IInteractable`. Your controller finds it with the existing raycast, displays its message in the shared prompt, and calls `Interact` when E is pressed. Warheart's own energy panel stays separate.

The console has a separate interaction Animator assigned. It is borrowed only while operating Warheart, and the exact previous Animator is restored on E exit, death, completion or removal. This also works when Storm Engine has installed its own controller. The previous capsule radius is restored as well; temporary clearance lets the stock player reach the unchanged console.

If your player uses a different Animator Controller, select the player and run Tools > Warheart > Prepare selected player's Animator. This creates a separate copy with the Warheart animation layer and assigns it to the console. It does not edit the original Animator asset. Use a humanoid player with the existing Kingrush movement and attack components.

## Controls and mechanics are unchanged

- E enters, walks to the existing standing marker and pulls the lever once. E also leaves.
- Each fresh J press adds eight energy and plays the original button press. Holding J gives one charge.
- A/D turn the covering arc.
- An uncovered gap leaks energy at 12 units per second.
- The green zone moves every three seconds.
- Keeping energy inside the green zone while sealing the gap fills the bottle. Five accumulated seconds fills it and completes Warheart.
- Overcharge still bursts, damages nearby real Kingrush Health components and resets the attempt.

The models' sizes, positions and rotations match the original Kingdom demo. No rail resizing or alignment repair is applied.

## Files

- `Assets/Scripts/Interactions/Warheart`: six gameplay scripts and Editor setup/verification tools.
- `Assets/Prefabs/Warheart`: complete reusable mechanism and this guide.
- `Assets/Animators/Warheart`: separate compatible Animator and the two supplied animation clips.
- `Assets/ImportedAssets/Warheart`: models, materials, textures, sounds and effects.
- `Assets/Scenes/Warheart`: isolated shared-player demo.

`WarheartController`, `WarheartControls`, `WarheartCore`, `WarheartHands` and `WarheartBottle` are unchanged from the working Kingdom version. Only the interaction integration is adapted. No copied Kingdom player/input/interface scripts are shipped. Existing Kingrush font assets and normal packages are reused.

This is the Kingrush integration package; keep the original isolated Kingdom demo in its own project. Nothing is committed or pushed automatically.
