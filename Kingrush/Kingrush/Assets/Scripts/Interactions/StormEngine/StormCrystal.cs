using UnityEngine;

[DefaultExecutionOrder(-200)]
public class StormCrystal : MonoBehaviour
{
    // Crystal destination and player positioning markers.
    public Transform target;
    public Transform pushPosition;
    public Transform releasePosition;
    public Transform leftHand;
    public Transform rightHand;

    // Time required for one crystal movement.
    [Min(0.1f)] public float slideTime = 0.85f;

    // Crystal progress.
    public int CompletedStages { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsComplete => CompletedStages == 3;

    // Original crystal position.
    public Vector3 StartPosition { get; private set; }

    private Vector3 slideStart;
    private Vector3 slideEnd;
    private float elapsedTime;

    // Save the original position when the game starts.
    void Awake()
    {
        StartPosition = transform.position;
    }

    // Move the crystal to its next stage.
    public void Advance()
    {
        if (IsMoving || IsComplete)
            return;

        CompletedStages++;

        slideStart = transform.position;

        // Divide the total movement into three equal stages.
        slideEnd = Vector3.Lerp(
            StartPosition, target.position, CompletedStages / 3f);

        elapsedTime = 0f;
        IsMoving = true;
    }

    // Move the crystal smoothly towards the next position.
    void Update()
    {
        if (!IsMoving)
            return;

        elapsedTime += Time.deltaTime;

        float progress = Mathf.Clamp01(elapsedTime / slideTime);
        float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

        transform.position = Vector3.Lerp(
            slideStart, slideEnd, smoothProgress);

        // Stop moving when the stage is finished.
        if (progress >= 1f)
            IsMoving = false;
    }
}