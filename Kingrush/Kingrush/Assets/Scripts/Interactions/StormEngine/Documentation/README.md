# Storm Engine transfer from Kingdom

This contains the complete Storm Engine assets and gameplay code used in the Kingdom prototype, organized for Kingrush. Existing PlayerCharacter.prefab, PlayerAnimator.controller, player scripts, other prefabs, and existing scenes are not edited.

## Start here

Open `Assets/Scenes/StormEngine/StormEngineDemo.unity` and enter Play. The demonstration uses an instance of the existing Kingrush player, the transferred mechanism, three simple demonstration enemies, and its own freshly baked navigation.

For your own level, drag `Assets/Prefabs/StormEngine/StormEngine.prefab` into the scene. Use the existing `InteractionController` on the player and its prompt on the health Canvas (see the shared interaction section below). The installer finds the existing PlayerMovement and Animator at runtime, installs the interaction on the Animator object for humanoid IK, and temporarily uses the separately copied KingrushStormEngine controller. The shared player/controller assets are unchanged. Rebuild the level's collider NavMesh so the three ramps connect to the surrounding terrain. Do not copy the Kingdom terrain navigation bake into your level.

The demo uses the existing `CameraHolder.prefab`, wired to the player's CameraPosition. Mouse turns the view and soldier together; W/S move forward/backward, A/D move sideways, and Space jumps outside the puzzle. The camera follows during pushing while mouse turning is temporarily paused. Camera/player scripts and their shared prefab assets are unchanged.

Controls: face a nearby crystal and press E to approach it from behind; Space inside the cyan arc pushes one of three equal stages; Escape leaves. The blue region changes every 1.5 seconds and is 40 degrees wide. Each completed crystal fires once per second at 12 units/second; acquisition range is 8 units and travel budget is 16. All three complete the central light, beam, floating pieces and 3-second area pulse.

## Layout

- `Prefabs/StormEngine`: assembled mechanism, ElectricBall, individual model prefabs and puzzle-only timing HUD.
- `Prefabs/UI/InteractionPrompt.prefab`: reusable prompt appearance, independent of the Storm Engine; place it under the existing health Canvas.
- `ImportedAssets/StormEngine`: models, texture/materials, split fragments, ramp meshes, font/shader dependencies and demo navigation.
- `Animators/StormEngine`: original push FBXs and a separate controller copied from the Kingrush controller with an additional IK-enabled push layer.
- `Scripts/Interactions/StormEngine`: five mechanism scripts, floating block script, crystal interaction adapter, Kingrush installer/target bridge, simple demo enemy, and editor build/verification tools.
- `Scripts/Interactions/StormEngine/Documentation`: PDF explanations, original unmodified Kingdom runtime/setup source as `.cs.txt`, and an asset transfer map.

## Shared interaction (December 2026)

The crystals now implement the same interaction contract as tower placement:

`InteractionController` -> `IInteractable` -> `StormCrystalInteraction` -> `StormEngine.BeginInteraction`.

- The existing shared controller owns the forward raycast, E input and prompt text. Its code, the interface and the tower scripts are unchanged.
- Each crystal collider has a small `StormCrystalInteraction` adapter. It supplies the message and asks the existing puzzle to start. Completed, moving, busy, out-of-range and unavailable crystals cannot start an interaction.
- `StormEngine` no longer scans for nearby crystals, reads E or controls the general prompt. It still handles the rear walk, animations, Space timing and Escape/release. While the puzzle runs, it pauses the shared E controller after that controller hides its prompt; on leaving or completing, its previous enabled state is restored.
- The timing HUD contains only the puzzle controls. Its former general prompt is now the reusable `Assets/Prefabs/UI/InteractionPrompt.prefab` and has no Storm Engine references.
- The demo uses an instance of the existing player health Canvas, with the reusable prompt under it. Player health and the prompt therefore share one general Canvas; the timing clock stays on its own puzzle Canvas.

To connect an existing level: keep its `InteractionController` on the same object as `PlayerMovement`, and keep using its `_interactionUI` reference. That existing prompt already works for both towers and crystals. To adopt the extracted appearance, drag `InteractionPrompt.prefab` under the health Canvas, assign that object in the controller's Interaction UI field, then remove/disable the old prompt instance. No shared prefab asset or main scene is automatically edited. The supplied demo already has this wiring.

The demo also assigns the existing Ground layer to its floor/platform/ramps and sets that layer in the scene player instance's Ground Mask. The shared player prefab has an empty mask, which otherwise makes its Animator stay in the airborne state. For another level, assign its walkable layers in that level's player Ground Mask. The shared prefab and movement script remain untouched.

The original 2.7-unit crystal range, 1.5-second target movement, three pushes, path geometry and electrical behaviour are retained. Unlike the old nearest-object E scan, initiation now follows the shared controller's forward raycast: face the crystal to see its prompt.

## Kingrush integration

The playable scripts use existing PlayerMovement, PlayerAttack, MouseMovement and Health, rather than importing Kingdom's player and enemy classes. Normal input is temporarily disabled during the puzzle and restored afterwards; the original camera look component is paused while pushing. On removal, the installer restores the original controller. The Kingrush base controller's movement and attack layers are retained in the separate copy.

Add **StormEngineTarget** to each enemy you want crystals/core to attack and assign its existing Health (or keep it on the enemy hierarchy so the bridge finds Health on a parent). A child Collider provides the aim point. Objects without that marker are not targeted, which prevents attacking allied towers or the player. The existing Health API accepts integer damage: the bridge accumulates fractional damage, so two 1.5-damage hits remove 3 health without modifying Health.cs. The demo enemy is optional; use your existing enemy AI with the marker in the actual game.

The approach temporarily allows 0.75 units of stepping and restores the original step height. If the wider Kingrush navigation agent erases a small rear standing patch, a route ends farther behind and the solid player capsule checks the last segment. A blocked walk cancels safely; player radius and shared navigation settings are unchanged.

The original Kingdom source (including the old player/enemy integration and editor setup helpers) and PDFs are non-compiling reference snapshots. The original controller is also preserved as text; these files do not replace the shared player. Their line numbers/player class names refer to the original files in Documentation/OriginalSource, not necessarily the adapted playable files.

The feet use a planted pose while holding a crystal. During a successful push, that foot correction blends out so the original push clip can animate the legs; it blends back in when the crystal stops. Hand alignment and the crystal path are retained.

## Build and verification

Matching TextMeshPro essential resources are included under ImportedAssets/StormEngine/Dependencies so the HUD does not request an extra import. AI Navigation 2.0.12 is the only package added. No existing package was upgraded. Copied assets retain their Unity GUIDs/meta files.

`Tools > Storm Engine > Build and verify transferred assets` rebuilds the separately supplied controller, wires the mechanism installer and generates/rebakes **only the separate demonstration scene**. It does not replace the shared player prefab or main scenes. The smoke-test entry point is `StormEngineTransferSmokeTest.Run` for batch Editor validation; it tests third-person camera binding, mouse turning, all four camera-aligned WASD directions, normal idle/walk/jump/landing, the shared player binding, nine stages, misses, control restoration, activation, marked target acquisition, guided damage, fractional health conversion and actual foot movement relative to the player during every push. Close-up inspection frames are written outside Assets during the check.
