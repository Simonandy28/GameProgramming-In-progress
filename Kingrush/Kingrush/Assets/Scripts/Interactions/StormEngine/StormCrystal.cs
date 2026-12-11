using UnityEngine;

[DefaultExecutionOrder(-200)]
public class StormCrystal : MonoBehaviour
{
    public Transform target;
    public Transform pushPosition;
    public Transform releasePosition;
    public Transform leftHand;
    public Transform rightHand;
    [Min(0.1f)] public float slideTime = 0.85f;

    public int CompletedStages { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsComplete => CompletedStages == 3;
    public Vector3 StartPosition { get; private set; }

    private Vector3 slideStart;
    private Vector3 slideEnd;
    private float elapsed;

    void Awake()
    {
        StartPosition = transform.position;
    }

    public void Advance()
    {
        if (IsMoving || IsComplete) return;
        slideStart = transform.position;
        // Always measure from the original position, so all three steps are equal.
        float nextStage = (CompletedStages + 1) / 3f;
        slideEnd = Vector3.Lerp(StartPosition, target.position, nextStage);
        CompletedStages++; // Credit the successful press; the core still waits for the slide to finish.
        elapsed = 0f;
        IsMoving = true;
    }

    void Update()
    {
        if (!IsMoving) return;
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / slideTime);
        transform.position = Vector3.Lerp(slideStart, slideEnd, Mathf.SmoothStep(0f, 1f, progress));
        if (progress < 1f) return;
        IsMoving = false;
    }
}



