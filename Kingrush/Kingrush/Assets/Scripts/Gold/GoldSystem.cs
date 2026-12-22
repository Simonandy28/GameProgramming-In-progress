using UnityEngine;

public class GoldSystem : MonoBehaviour
{
    [SerializeField] private int startingGold = 0;
    [SerializeField] private int goldPerSecond = 1;

    private int currentGold;
    private float timer;

    public int GetGold()
    {

    return currentGold;

    }

    public void AddGold(int amount)
    {

    currentGold += amount;

    }

    private void Start()
    {
        currentGold = startingGold;
        Debug.Log("Gold: " + currentGold);
    }

    private void Update()
    {
        timer += Time.deltaTime;

        while (timer >= 1f)
        {
            timer -= 1f;
            currentGold += goldPerSecond;

            Debug.Log("Gold: " + currentGold);
        }
    }
}
