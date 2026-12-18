using UnityEngine;

public class WarheartBottle : MonoBehaviour
{
    // Green liquid inside the bottle.
    [SerializeField] private Transform liquid;

    // Total collection time required to fill the bottle.
    private const float capacity = 5f;

    private float storedSeconds;
    private Vector3 fullSize;
    private Vector3 fullPosition;
    private float bottom;

    // Current bottle progress.
    public float StoredSeconds => storedSeconds;
    public float Fill => storedSeconds / capacity;
    public bool Full => storedSeconds >= capacity;

    // Save the dimensions and position of the full liquid.
    void Awake()
    {
        fullSize = liquid.localScale;
        fullPosition = liquid.localPosition;

        // Calculate the bottom of the liquid cylinder.
        bottom = fullPosition.y - fullSize.y;

        ShowLiquid();
    }

    // Collect energy without exceeding the bottle capacity.
    public void AddEnergy(float seconds)
    {
        if (seconds <= 0f)
            return;

        storedSeconds = Mathf.Min(storedSeconds + seconds, capacity);

        ShowLiquid();
    }

    // Update the liquid level based on stored energy.
    void ShowLiquid()
    {
        float fill = Fill;

        liquid.gameObject.SetActive(fill > 0f);

        // Increase the height of the liquid.
        liquid.localScale = new Vector3(
            fullSize.x, fullSize.y * fill, fullSize.z);

        // Keep the bottom fixed while the liquid rises.
        liquid.localPosition = new Vector3(
            fullPosition.x, bottom + fullSize.y * fill, fullPosition.z);
    }
}
