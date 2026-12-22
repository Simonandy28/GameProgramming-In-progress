using UnityEngine;

public class EnemyGoldReward : MonoBehaviour
{
    [SerializeField] private GoldSystem goldSystem;
    [SerializeField] private int goldReward = 5;

    private Health health;
    private WaveGoldBonus wave;
    private CoinPickup coinPrefab;
    private bool rewardGiven;

    public void Setup(
        GoldSystem gold,
        WaveGoldBonus currentWave,
        int reward)
    {
        // Connect this enemy to the gold and wave systems.
        goldSystem = gold;
        wave = currentWave;
        goldReward = reward;
    }

    public void SetCoinPrefab(CoinPickup coin)
    {
        // The spawner supplies the reusable coin prefab.
        coinPrefab = coin;
    }

    private void Start()
    {
        // Listen for this enemy's death.
        health = GetComponent<Health>();
        health.OnDeath += DropCoin;
    }

    private void DropCoin()
    {
        // Only create one reward for this enemy.
        if (rewardGiven)
        {
            return;
        }

        rewardGiven = true;

        // A death still counts toward wave completion.
        if (wave != null)
        {
            wave.EnemyDied();
        }

        // Create the coin slightly above the enemy's feet.
        Vector3 position = transform.position;
        position.y += 0.6f;

        CoinPickup coin = Instantiate(
            coinPrefab,
            position,
            coinPrefab.transform.rotation);

        // Gold is awarded later when the player collects it.
        coin.Setup(goldSystem, goldReward);
    }

    private void OnDestroy()
    {
        // Remove the death connection.
        if (health != null)
        {
            health.OnDeath -= DropCoin;
        }
    }
}