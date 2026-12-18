# Storm Engine - direct setup

Open `Assets/Scenes/StormEngine/StormEngineDemo.unity` or **Tools > Storm Engine > Open Kingrush demo**.
Face a crystal and press **E**. Use **Space** in the cyan zone to push. **Escape** releases.
Three pushes complete each crystal; all three crystals activate the central beam, floating pieces and pulse.

## Direct scene references (no runtime installer)

`StormEngine` is a component on the scene player's **Animator GameObject**, so its hand IK callback runs there.
Assign its player movement, combat, Health, mouse-look, capsule and shared InteractionController fields in the Inspector.
Assign the mechanism's core and the clock's timing panel, pointer, target-zone Image, progress text and feedback text.
The supplied demo already has these assignments. The shared player prefab and teammates' scripts are unchanged.

For a different scene, select its player outside Play and use **Tools > Storm Engine > Set up selected scene player**.
This is an optional Editor shortcut that saves these direct references and prepares a copy of that player's own Animator.
It does not install or create scripts during gameplay. With several mechanisms, assign the intended core/UI explicitly in the Inspector.
The existing push layer must contain Connect, Hold and Push with IK Pass enabled. Normal player animations remain in the other layers.

The crystal collider keeps only `StormCrystalInteraction` and its crystal reference.
The shared controller detects the collider, shows the general prompt and passes E to this bridge.
The bridge calls the StormEngine already on that player's Animator. There is no global player search or automatic controller replacement.
The small core reference on each crystal shooter identifies which mechanism it belongs to; its source field identifies the firing assembly to ignore.

`StormEngineInstaller` and `StormEngineTarget` have been removed from current code and demo assets.
Old PDFs and OriginalSource text are historical snapshots and still describe earlier versions.

## Enemy tags: follow the team's system

The current team uses physics colliders, **Enemy / Ally** tags and the existing **IDamageable** interface.
Storm Engine now uses that same foundation. No marker script is needed on enemies.

- Use the exact tag **Enemy** on the object's damage component owner or hierarchy root.
- Keep the team's Health or another existing IDamageable implementation on that enemy hierarchy.
- Nearby colliders are found with Physics.OverlapSphere; the nearest valid living enemy is selected.
- Ally, Player and untagged objects are not targets. Enemy towers use TowerBehavior's active collider, like the team's unit targeting.
- The ball aims at the target collider centre. Without a target it keeps flying straight; it can acquire a target later.
- Collision looks up IDamageable on parents, so the root tag/health works with child body colliders.
- A central pulse damages each enemy once, even when it has several colliders.
- Health uses whole-number damage. A small shared remainder calculation preserves 1.5 damage: two hits total 3, without an extra enemy component.

## Runtime scripts

- **StormCrystalInteraction**: short bridge from the team's shared E interaction to the assigned player mechanism.
- **StormEngine**: your simplified connect, timing, pushing, release and hand alignment. Direct references are saved in the scene.
- **StormCrystal**: three equal straight steps from original position to target.
- **StormCrystalShooter**: lights a complete crystal, selects tagged enemies and spawns balls.
- **StormElectricBall**: straight travel or guided direction, swept collision and damage.
- **StormEngineCore**: complete-crystal check, central visuals, circular pulse and shared tag/damage checks.
- **CrystalFluxFloatingBlock**: gentle sine-wave levitation of individual fragments.
- **StormEngineDemoEnemy**: optional simple demo AI; real enemies keep the team's existing AI.

Short comments explain the important parts. Conditions and actions are separated onto readable lines.
The existing team's interface and health are reused; no new interaction framework is added.

## UI, ground and controls

The shared **Press E** prompt is a scene object under the health/general Canvas, assigned to the existing InteractionController.
StormEngineHUD contains only the separate timing clock. No duplicate prompt or replacement Canvas is required.
Use **Ground** on floor/platform/ramp colliders and include it in the scene player's Ground Mask.
Normal movement, combat, shared E and mouse-look pause only while operating; enemies and game time continue.
The player's controller, existing camera and health scripts are not rewritten.

## Settings retained

Pointer 140 degrees/s; target zone 40 degrees; target changes every 1.5 seconds.
Three pushes; each slide 0.85 seconds; connect 0.83 seconds; release 1.33 seconds.
Each crystal fires every 1 second, searches 8 units, and launches at 12 units/s with 16 units of travel.
Damage remains 1.5. Core pulse repeats every 3 seconds with 8-unit radius and 0.8-second visual wave.
The user's model placement, size and simplified pushing flow are preserved.

## Verification

`StormEngineTransferSmokeTest.Run` is an explicit Editor automation test, not a normal gameplay menu.
It checks actual shared E, misses, cancellation, all nine pushes, restored controls and central activation.
It also checks Enemy/Ally/Player/untagged selection, fractional damage, child colliders, pulse deduplication, guided hits and straight untargeted travel.
The Tools open command only opens the saved demo. The old destructive rebuild shortcut is removed.

Latest changes are local until explicitly committed/pushed. The older PDFs are not regenerated automatically.
