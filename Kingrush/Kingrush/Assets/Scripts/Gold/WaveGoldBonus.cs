using UnityEngine;
using TMPro;

public class WaveGoldBonus : MonoBehaviour
{
    [SerializeField] private GoldSystem goldSystem;
    [SerializeField] private TMP_Text timerText;

    [SerializeField] private float timeLimit = 30f;
    [SerializeField] private int bonusGold = 50;

    private float timer;
    private int totalEnemies;
    private int enemiesAlive;

    private bool waveRunning;
    private bool spawningFinished;

    public void StartWave()
    {
        // Reset everything for a new wave.
        timer = 0f;
        totalEnemies = 0;
        enemiesAlive = 0;

        spawningFinished = false;
        waveRunning = true;
    }

    public void RegisterEnemy()
    {
        // Count each enemy created by the spawner.
        totalEnemies++;
        enemiesAlive++;
    }

    public void EnemyDied()
    {
        // Reduce the number of living enemies.
        if (enemiesAlive > 0)
        {
            enemiesAlive--;
        }
    }

    public void FinishSpawning()
    {
        // The spawner has finished creating enemies.
        spawningFinished = true;
    }

    private void Update()
    {
        // Only count time while a wave is running.
        if (!waveRunning)
        {
            return;
        }

        timer += Time.deltaTime;

        // Display elapsed seconds and the bonus time limit.
        timerText.text = "Time: " + Mathf.FloorToInt(timer)
            + " / " + timeLimit + "s";

        // Wait until spawning finishes.
        if (!spawningFinished)
        {
            return;
        }

        // Wait until all enemies have died.
        if (enemiesAlive > 0)
        {
            return;
        }

        // Finish the wave once.
        waveRunning = false;

        // Do not reward an empty wave.
        if (totalEnemies == 0)
        {
            timerText.text = "No enemies in this wave.";
            return;
        }

        // Give bonus gold only for a quick completion.
        if (timer <= timeLimit)
        {
            goldSystem.AddGold(bonusGold);
            timerText.text = "Wave cleared! Bonus: " + bonusGold;
        }
        else
        {
            timerText.text = "Wave cleared. No time bonus.";
        }
    }
}