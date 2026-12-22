using UnityEngine;

public class DemoWaveSpawner : MonoBehaviour
{
    [SerializeField] private GoldSystem goldSystem;
    [SerializeField] private WaveGoldBonus wave;

    [SerializeField] private GameObject knightPrefab;
    [SerializeField] private GameObject skeletonPrefab;
    [SerializeField] private CoinPickup coinPrefab;
    [SerializeField] private Transform spawnPoint;

    [SerializeField] private int enemyCount = 6;
    [SerializeField] private int knightGold = 5;
    [SerializeField] private int skeletonGold = 20;

    private void Start()
    {
        // Start the wave timer.
        wave.StartWave();

        for (int i = 0; i < enemyCount; i++)
        {
            GameObject prefab = knightPrefab;
            int reward = knightGold;

            // Every third enemy is a bonus skeleton.
            if ((i + 1) % 3 == 0)
            {
                prefab = skeletonPrefab;
                reward = skeletonGold;
            }

            // Arrange enemies in rows.
            Vector3 position = spawnPoint.position;
            position.x += (i % 4) * 3f;
            position.z += (i / 4) * 3f;

            GameObject enemy = Instantiate(
                prefab, position, Quaternion.identity);

            // Reuse or add the reward component.
            EnemyGoldReward goldReward =
                enemy.GetComponent<EnemyGoldReward>();

            if (goldReward == null)
            {
                goldReward = enemy.AddComponent<EnemyGoldReward>();
            }

            // Supply the gold, wave and coin connections.
            goldReward.Setup(goldSystem, wave, reward);
            goldReward.SetCoinPrefab(coinPrefab);

            wave.RegisterEnemy();
        }

        // No more enemies will spawn in this wave.
        wave.FinishSpawning();
    }
}