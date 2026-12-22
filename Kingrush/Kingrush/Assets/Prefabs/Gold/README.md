# Gold demo setup

Drag GoldDemoSetup.prefab into a scene with the team player, camera and a collidable Ground floor. Use one setup instance per scene.

The prefab includes GoldSystem, the demo Canvas and texts, DemoWave with its spawner and bonus, EnemySpawnPoint, and the demo EventSystem. All required internal references are saved. GoldCoin remains a separate referenced prefab.

The six-enemy wave starts automatically on Play. Adjust EnemySpawnPoint for your terrain and change the count on DemoWave. The Player collider must use the Player tag to collect coins. The prefab does not include or change the player, camera, floor, shared enemy assets or shared animation controllers.

If the scene already contains an EventSystem, disable this prefab's EventSystem child to avoid duplicates. If integrating into the existing HUD, move the text instances under the team's Canvas and retain their assigned references; disable the unused demo Canvas after moving them.

For the main game, replace DemoWaveSpawner with the team's wave spawner. Call StartWave once before spawning, RegisterEnemy for each participating enemy, FinishSpawning after the last spawn, and EnemyDied once for each death. Configure each EnemyGoldReward through Setup and SetCoinPrefab. The demo spawner shows these connections. The prefab does not automatically attach itself to an unrelated existing wave system.

Default rewards: passive income 1/second; knight coin 5; skeleton coin 20; quick-wave bonus 50 for completion within 30 seconds. Enemy gold is paid only on pickup. The wave bonus is paid on wave completion, even if coins remain uncollected.

Dependencies: existing team Health/player/enemy scripts, TextMeshPro/uGUI, and Unity glTFast for the coin GLB. Include the coin import files and Packages/manifest.json plus Packages/packages-lock.json when sharing the feature through Git.

Standalone GoldSystem, GoldText and WaveTimeText prefabs are optional building blocks. Their external scene references must be assigned manually; GoldDemoSetup is the complete connected demo.

Verified: saved references; fresh prefab instantiation in a separate preview scene; no missing scripts; coin trigger/kinematic body; unchanged gameplay script hashes; player and floor excluded. Runtime rewards and pickups were tested in GoldDemo before packaging.
