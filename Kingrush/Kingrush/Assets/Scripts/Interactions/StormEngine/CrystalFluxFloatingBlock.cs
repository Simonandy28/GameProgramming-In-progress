using UnityEngine;

public class CrystalFluxFloatingBlock : MonoBehaviour
{
    // Maximum floating distance above or below the original position.
    public float amplitude = 0.045f;

    // Number of floating cycles per second.
    public float frequency = 0.25f;

    // Allows each block to float at a different phase.
    public float phaseDegrees;

    private Vector3 restPosition;
    private float startTime;

    // Save the original position when floating begins.
    void OnEnable()
    {
        restPosition = transform.localPosition;
        startTime = Time.time;
    }

    // Move the block smoothly up and down.
    void LateUpdate()
    {
        float elapsedTime = Time.time - startTime;

        float angle = elapsedTime * frequency * 2f * Mathf.PI;
        angle += phaseDegrees * Mathf.Deg2Rad;

        float height = Mathf.Sin(angle) * amplitude;

        transform.localPosition = restPosition + Vector3.up * height;
    }

    // Return the block to its original position when disabled.
    void OnDisable()
    {
        transform.localPosition = restPosition;
    }
}