namespace WarheartKingdomDemo
{
using UnityEngine;

// This must be on the Animator object for Unity to call OnAnimatorIK.
public class WarheartHands : MonoBehaviour
{
    private Animator animator;
    private Transform grip, button, support;
    private int layer;
    private float leverBlend, weight, startTime;
    private bool operating;
    public void Begin(Animator actor, Transform leverGrip, Transform buttonTop, Transform consoleEdge, int animationLayer)
    {
        animator = actor; grip = leverGrip; button = buttonTop; support = consoleEdge;
        layer = animationLayer; leverBlend = weight = 0; startTime = Time.time; operating = true;
    }
    public void LeverProgress(float progress)
    {
        leverBlend = Mathf.Clamp01(Mathf.Min(progress / .2f, (1 - progress) / .2f));
    }
    public void End() { operating = false; leverBlend = 0; }
    void OnAnimatorIK(int animationLayer)
    {
        if (!operating || !animator || animationLayer != layer || !grip || !button || !support) return;
        weight = Mathf.Clamp01((Time.time - startTime) / .15f);
        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
        animator.SetIKPosition(AvatarIKGoal.RightHand, button.position);
        animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, weight);
        animator.SetIKPosition(AvatarIKGoal.LeftHand, Vector3.Lerp(support.position, grip.position, leverBlend));
    }
}

}
