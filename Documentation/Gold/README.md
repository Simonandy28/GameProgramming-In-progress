# Gold system prototype

Open `Kingrush/Kingrush/Assets/Scenes/Gold/GoldDemo.unity` in the Kingrush Unity project (6000.6.11f1). Press Play to test six automatically spawned enemies, passive income, floating coin drops, collection, and the 30-second wave bonus.

For a new test scene, drag `Assets/Prefabs/Gold/GoldDemoSetup.prefab` into a scene with the team player, camera and collidable Ground floor. Use one setup instance. The player collider needs the Player tag. If there is already an EventSystem, disable the prefab's demo EventSystem. Internal setup references are saved; the team player and floor remain outside the setup.

See `Assets/Prefabs/Gold/README.md` for the direct calls to connect the team's existing wave spawner. The demo spawner is a testing example, not a replacement for the team's wave system. Standalone UI prefabs require their external references to be assigned.

Rewards: starting gold 100; passive 1/sec; knight coin 5; skeleton coin 20; clear a wave within 30 seconds for 50 bonus gold. Individual enemy gold is paid only when the player collects its coin. Missing the time limit does not remove coin rewards or passive income. Gold spending and persistence are not implemented in this prototype.

## Validation

Interactive demo testing covered normal/special rewards, actual trigger pickup, no immediate/double kill gold, successful and late-wave completion. The connected prefab was instantiated in a separate preview scene to verify references and missing scripts, followed by a Play smoke test confirming six spawns, live gold and timer. No shared Health, player, enemy or animation-controller assets are changed by this feature commit.

## Video

[Gold system feature walkthrough](Gold_System_Gameplay_Demo.mp4) (68.5 seconds, 1280x720). This is a scripted demonstration, including staged combat/test hits and camera closeups; it exercises the existing gold, Health death, coin and wave code. See VideoNotes.txt for details and coin credit.

Coin attribution: Stylized Pirate Coin by DaveNiam, Sketchfab, CC BY 4.0. Full attribution is included with the imported asset.
