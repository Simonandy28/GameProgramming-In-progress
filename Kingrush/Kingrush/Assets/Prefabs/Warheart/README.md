# Warheart - direct, beginner-readable setup

Open **Assets/Scenes/Warheart/WarheartDemo.unity**, or **Tools > Warheart > Open Kingrush demo**.
The reviewed demo uses the team's existing player and shared E input.

## What is direct now?

WarheartInteraction is the console's operating component itself. It implements the existing IInteractable contract.
The shared InteractionController raycasts the console, displays its prompt and calls this component directly.
There is no additional adapter, installer or runtime player search.
The console has saved Inspector references to the intended player's movement, combat, Health, camera look, capsule, Animator, sword and WarheartHands.
WarheartHands is already on the player's Animator object in the scene; it is not added during gameplay.
The WarheartController has its console interaction reference assigned directly too.

The existing shared E controller is retained so towers and other team interactions continue using the same input system.
Removing that controller from the game would break the team's common interaction contract; it is not an unnecessary Warheart mediator.

## Add to another scene

1. Place Warheart.prefab and use the team's existing scene player.
2. Select that scene player outside Play. Use **Tools > Warheart > Set up selected scene player**, then save.
3. This optional Editor shortcut assigns the console's player references, creates a scene WarheartHands component if missing and prepares a copy of the player's own Animator only if it lacks the Warheart layer.
4. The original controller asset and shared player prefab stay unchanged. No controller swapping takes place during Play.
5. Keep one shared InteractionController. Interaction UI must point to the visible prompt under the general/health Canvas, not a prefab asset. Setup reuses that prompt and can repair an invalid prefab-asset reference.
6. Put the actual floor collider on **Ground** and include Ground in PlayerMovement's **Ground Mask**.

You can assign the same fields manually in the Inspector instead of using the Editor shortcut.
For several consoles/players, assign each console's intended player explicitly rather than using the single-console shortcut.
The Animator needs the Warheart Ready/Pull/Button states, IK Pass, and WarheartActionSpeed parameter before Play.
Custom Animator Override Controllers should be prepared deliberately by the team; setup does not discard those overrides.

## UI separation

The general **Press E** message shares the player's health Canvas and is driven by the shared controller.
Warheart's energy/green-zone/bottle panel remains separate and only appears while operating.
There is one general prompt and one shared E controller in the demo.

## Controls and preserved mechanics

- **E** enters and approaches the original standing marker, then pulls the left lever once. **E** also leaves.
- Each new **J** press immediately adds eight energy and plays the right-button press; holding J adds one charge.
- **A/D** rotate the outer shutter around the existing rail centre.
- The inner ring moves with varying speed/direction. An uncovered charged gap leaks energy.
- The green zone moves every three seconds. Sealed, in-zone energy fills the bottle over five accumulated seconds.
- Overcharge damages tagged Enemy/Ally/Player targets through the team's IDamageable interface once per target, then resets the attempt.
- Completion, E exit, death and component disable restore controls and original capsule clearance.

Normal movement, attack and mouse-look are temporarily paused while operating; enemies and game time continue.
The saved 0.3 capsule clearance is temporary so the existing player can reach the unchanged console; the original radius is restored.
Normal grounding comes from the existing movement script/Ground Mask; the approach uses actual capsule contact instead of forcing IsGrounded true.
Root motion is disabled only during operation and its original setting is restored afterwards.
The prepared Animator stays assigned throughout entry/operation/exit.

## What was corrected

- Removed stale `using WarheartKingdomDemo` imports after the user's scripts became global classes; those imports caused a compile error.
- Removed runtime Animator replacement and restoration, runtime camera/player searches and dynamic hand-component creation.
- Kept saved player references and hand alignment directly connected in the scene.
- Updated the old tests, which expected a Storm installer and runtime Animator replacement.
- Added tagged collider bodies to test targets, matching the user's physics-based overcharge detection.
- Retained the user's simplified lever/button/ring/energy/core/bottle code and original model layout.

## Files and checks

Six runtime scripts remain: WarheartInteraction, WarheartController, WarheartControls, WarheartHands, WarheartCore and WarheartBottle.
WarheartInteraction directly operates the player; WarheartHands must be on the Animator for Unity's IK callback.
Editor tools prepare/save assignments and run checks; they do not install components during normal gameplay.

The recorded checklist and gameplay results are in VALIDATION.txt.
This guide describes the reviewed direct-reference version for Kingrush. Older exported Unity packages are not regenerated automatically.
