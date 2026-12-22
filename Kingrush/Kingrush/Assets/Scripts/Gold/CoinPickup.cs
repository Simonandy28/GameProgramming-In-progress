using UnityEngine;

public class CoinPickup : MonoBehaviour
{
    [SerializeField] private float floatHeight = 0.15f;
    [SerializeField] private float floatSpeed = 2f;
    [SerializeField] private float rotationSpeed = 90f;

    private GoldSystem goldSystem;
    private int goldAmount;
    private Vector3 startPosition;
    private float timer;
    private bool collected;

    public void Setup(GoldSystem gold, int amount)
    {
        // The enemy gives the coin its value and gold connection.
        goldSystem = gold;
        goldAmount = amount;
    }

    private void Start()
    {
        // Remember the position where this coin appeared.
        startPosition = transform.position;
    }

    private void Update()
    {
        timer += Time.deltaTime;

        // Move smoothly above and below the starting height.
        Vector3 position = startPosition;
        position.y += Mathf.Sin(timer * floatSpeed) * floatHeight;
        transform.position = position;

        // Spin around the vertical world axis.
        transform.Rotate(
            Vector3.up,
            rotationSpeed * Time.deltaTime,
            Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        // Only the player can collect a configured coin.
        if (!other.CompareTag("Player"))
        {
            return;
        }

        if (collected || goldSystem == null)
        {
            return;
        }

        // Give gold once, then remove the coin.
        collected = true;
        goldSystem.AddGold(goldAmount);
        Destroy(gameObject);
    }
}