using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class StormEngine : MonoBehaviour
{
    // Player components.
    public PlayerMovement movement;
    public PlayerAttack combat;
    public Health health;
    public MouseMovement look;
    public Animator animator;
    public CharacterController capsule;
    public InteractionController interactor;

    // Associated Storm Engine mechanism.
    public StormEngineCore core;

    // Timing puzzle UI.
    public GameObject timingPanel;
    public RectTransform pointer;
    public Image targetZone;
    public TMP_Text progressText;
    public TMP_Text feedback;

    // Puzzle and animation settings.
    public float pointerSpeed = 140f;
    public float targetZoneSize = 40f;
    public float targetChangeInterval = 1.5f;
    public float connectTime = 0.83f;
    public float releaseTime = 1.33f;
    public float crouchAmount = 0.08f;

    // Timing puzzle values.
    public float pointerAngle;
    public float targetAngle;

    private float targetTimer;
    private float animationWeight;

    // Current interaction.
    private StormCrystal currentCrystal;
    private Vector3 playerOffset;
    private int pushLayer;
    private bool isTiming;
    private bool isReleasing;

    // Original player settings.
    private bool combatWasEnabled;
    private bool lookWasEnabled;
    private bool rootMotionWasEnabled;
    private bool interactionWasEnabled;

    public StormCrystal CurrentCrystal => currentCrystal;
    public bool IsTiming => isTiming;

    // Hide the puzzle UI initially.
    void Start()
    {
        timingPanel.SetActive(false);
    }

    // Handle player input and the timing puzzle.
    void Update()
    {
        if (currentCrystal == null || Time.timeScale == 0f)
            return;

        if (health != null && !health.IsAlive)
        {
            EndInteraction();
            return;
        }

        Keyboard keyboard = Keyboard.current;

        // Allow the player to leave the puzzle.
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            CancelInteraction();

        // Move the player together with the crystal.
        if (!isReleasing)
        {
            movement.transform.position =
                currentCrystal.transform.position + playerOffset;
        }

        if (!isTiming)
            return;

        // Change the target zone periodically.
        targetTimer += Time.deltaTime;

        if (targetTimer >= targetChangeInterval)
            NewTarget();

        // Rotate the timing pointer.
        pointerAngle = Mathf.Repeat(
            pointerAngle + pointerSpeed * Time.deltaTime, 360f);

        pointer.localRotation =
            Quaternion.Euler(0, 0, -pointerAngle);

        if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            TryTimingInput();
    }

    // Check whether the player can start pushing.
    public bool CanBeginInteraction(StormCrystal crystal)
    {
        if (!isActiveAndEnabled || Time.timeScale == 0f)
            return false;

        if (currentCrystal != null || crystal == null)
            return false;

        if (crystal.IsComplete || crystal.IsMoving)
            return false;

        if (movement == null || animator == null || capsule == null)
            return false;

        if (!movement.enabled || !capsule.enabled)
            return false;

        if (health != null && !health.IsAlive)
            return false;

        if (combat != null && combat.attackArea != null &&
            combat.attackArea.activeSelf)
            return false;

        pushLayer = animator.GetLayerIndex("Storm Engine Push");

        return pushLayer >= 0;
    }

    // Position the player and start the puzzle.
    public bool BeginInteraction(StormCrystal crystal)
    {
        if (!CanBeginInteraction(crystal))
            return false;

        Vector3 direction =
            crystal.target.position - crystal.StartPosition;

        direction.y = 0f;

        if (direction.sqrMagnitude == 0f)
            return false;

        currentCrystal = crystal;

        // Calculate the player's position relative to the crystal.
        playerOffset =
            crystal.pushPosition.position - crystal.StartPosition;

        playerOffset.y =
            movement.transform.position.y - crystal.transform.position.y;

        ControlPlayer(false);

        movement.transform.rotation =
            Quaternion.LookRotation(direction);

        targetZone.fillAmount = targetZoneSize / 360f;
        progressText.text = crystal.CompletedStages + "/3";

        StartCoroutine(PushCrystal());

        return true;
    }

    // Manage the connecting and pushing animations.
    IEnumerator PushCrystal()
    {
        // Give the shared interaction prompt time to disappear.
        yield return null;

        if (interactor != null)
            interactor.enabled = false;

        animator.SetLayerWeight(pushLayer, 1f);
        animator.Play("Storm Engine Push.Connect", pushLayer, 0f);

        // Gradually connect the player's hands to the crystal.
        for (float time = 0; time < connectTime; time += Time.deltaTime)
        {
            animationWeight = time / connectTime;
            yield return null;
        }

        animationWeight = 1f;
        timingPanel.SetActive(true);

        // Repeat the timing puzzle until all three stages are complete.
        while (!currentCrystal.IsComplete)
        {
            animator.CrossFadeInFixedTime(
                "Storm Engine Push.Hold", 0.12f, pushLayer, 0.34f);

            NewTarget();
            isTiming = true;

            // Wait for a successful input and completed movement.
            while (isTiming || currentCrystal.IsMoving)
                yield return null;
        }

        yield return Release();
    }

    // Generate a new position for the cyan target zone.
    void NewTarget()
    {
        targetTimer = 0f;

        targetAngle = Mathf.Repeat(
            targetAngle + Random.Range(100f, 260f), 360f);

        targetZone.rectTransform.localRotation = Quaternion.Euler(
            0, 0, -(targetAngle - targetZoneSize / 2f));

        feedback.text = "SPACE in the cyan zone | ESC to leave";
    }

    // Check whether the player pressed Space at the correct time.
    public bool TryTimingInput()
    {
        if (!isTiming)
            return false;

        float difference = Mathf.Abs(
            Mathf.DeltaAngle(pointerAngle, targetAngle));

        if (difference > targetZoneSize / 2f)
        {
            feedback.text = "Miss - try again";
            return false;
        }

        // Advance the crystal by one stage.
        currentCrystal.Advance();
        isTiming = false;

        progressText.text = currentCrystal.CompletedStages + "/3";
        feedback.text = "Good! Pushing...";

        animator.CrossFadeInFixedTime(
            "Storm Engine Push.Push", 0.12f, pushLayer, 0f);

        return true;
    }

    // Smoothly release the crystal and return to normal animation.
    IEnumerator Release()
    {
        isTiming = false;
        timingPanel.SetActive(false);

        // Finish any movement before releasing the crystal.
        while (currentCrystal.IsMoving)
            yield return null;

        isReleasing = true;

        float handWeight = animationWeight;
        float layerWeight = animator.GetLayerWeight(pushLayer);

        animator.CrossFadeInFixedTime(
            "Storm Engine Push.Hold", 0.12f, pushLayer, 0.34f);

        for (float time = 0; time < releaseTime; time += Time.deltaTime)
        {
            float progress = time / releaseTime;

            animationWeight = Mathf.Lerp(handWeight, 0f, progress);

            animator.SetLayerWeight(
                pushLayer, Mathf.Lerp(layerWeight, 0f, progress));

            yield return null;
        }

        EndInteraction();
    }

    // Cancel the puzzle without resetting completed stages.
    public void CancelInteraction()
    {
        if (currentCrystal == null || isReleasing)
            return;

        StopAllCoroutines();
        StartCoroutine(Release());
    }

    // Clear the interaction and restore normal controls.
    void EndInteraction()
    {
        StopAllCoroutines();

        currentCrystal = null;
        isTiming = false;
        isReleasing = false;
        animationWeight = 0f;

        timingPanel.SetActive(false);

        ControlPlayer(true);
    }

    // Disable or restore the player's normal controls.
    void ControlPlayer(bool allowControls)
    {
        if (!allowControls)
        {
            combatWasEnabled = combat != null && combat.enabled;
            lookWasEnabled = look != null && look.enabled;
            rootMotionWasEnabled = animator.applyRootMotion;
            interactionWasEnabled = interactor != null && interactor.enabled;
        }

        bool alive = health == null || health.IsAlive;

        movement.enabled = allowControls && alive;
        capsule.enabled = allowControls;

        if (combat != null)
        {
            combat.EndAttack();
            combat.enabled = allowControls && combatWasEnabled && alive;
        }

        if (look != null)
            look.enabled = allowControls && lookWasEnabled;

        if (allowControls && interactor != null)
            interactor.enabled = interactionWasEnabled;

        animator.applyRootMotion =
            allowControls && rootMotionWasEnabled;

        animator.SetFloat("Speed", 0f);
        animator.SetLayerWeight(pushLayer, 0f);
    }

    // Use inverse kinematics to attach both hands to the crystal.
    void OnAnimatorIK(int layer)
    {
        if (currentCrystal == null || layer != pushLayer)
            return;

        // Lean towards the crystal.
        animator.bodyPosition +=
            (movement.transform.forward * 0.25f -
            Vector3.up * crouchAmount) * animationWeight;

        animator.SetIKPositionWeight(
            AvatarIKGoal.LeftHand, animationWeight);

        animator.SetIKPositionWeight(
            AvatarIKGoal.RightHand, animationWeight);

        animator.SetIKPosition(
            AvatarIKGoal.LeftHand, currentCrystal.leftHand.position);

        animator.SetIKPosition(
            AvatarIKGoal.RightHand, currentCrystal.rightHand.position);
    }

    // Restore controls if the component is disabled unexpectedly.
    void OnDisable()
    {
        if (currentCrystal != null)
            EndInteraction();
    }
}