using UnityEngine;

// Controls hand placement while operating Warheart.
// Attach this script to the player's Animator object.
public class WarheartHands : MonoBehaviour
{
    private Animator animator;
    private Transform grip, button, support;

    private int layer;
    private float leverBlend;
    private float startTime;
    private bool operating;

    // Prepare the hand positions when interaction begins.
    public void Begin(Animator actor, Transform leverGrip,
        Transform buttonTop, Transform consoleEdge, int animationLayer)
    {
        animator = actor;
        grip = leverGrip;
        button = buttonTop;
        support = consoleEdge;

        layer = animationLayer;
        leverBlend = 0f;
        startTime = Time.time;
        operating = true;
    }

    // Move the left hand towards the lever and back.
    public void LeverProgress(float progress)
    {
        leverBlend = Mathf.Clamp01(
            Mathf.Min(progress, 1f - progress) / 0.2f);
    }

    // Stop controlling the player's hands.
    public void End()
    {
        operating = false;
        leverBlend = 0f;
    }

    // Position both hands using inverse kinematics.
    void OnAnimatorIK(int animationLayer)
    {
        if (!operating || animationLayer != layer)
            return;

        // Gradually attach the hands over 0.15 seconds.
        float weight = Mathf.Clamp01(
            (Time.time - startTime) / 0.15f);

        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
        animator.SetIKPosition(AvatarIKGoal.RightHand, button.position);

        Vector3 leftHandPosition = Vector3.Lerp(
            support.position, grip.position, leverBlend);

        animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, weight);
        animator.SetIKPosition(AvatarIKGoal.LeftHand, leftHandPosition);
    }
}