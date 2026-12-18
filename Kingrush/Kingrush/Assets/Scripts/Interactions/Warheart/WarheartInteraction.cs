namespace WarheartKingdomDemo
{
using UnityEngine;
using UnityEngine.InputSystem;
using IInteractable = global::IInteractable;
using InteractionController = global::InteractionController;
using PlayerMovement = global::PlayerMovement;
using PlayerAttack = global::PlayerAttack;
using MouseMovement = global::MouseMovement;
using Health = global::Health;

// Reuses the team's existing interface; no new interaction system is introduced.
public class WarheartInteraction : MonoBehaviour, IInteractable
{
    [SerializeField] private WarheartController machine;
    [SerializeField] private WarheartControls controls;
    [SerializeField] private Transform standingPosition;
    [SerializeField] private GameObject puzzleUI;
    [SerializeField] private Transform leverGrip, buttonTop, consoleEdge;
    [SerializeField] private RuntimeAnimatorController interactionAnimator;
    private RuntimeAnimatorController originalAnimator;
    private float originalRadius;
    private WarheartHands hands;
    private GameObject sword;
    private bool swordWasOn;
    private PlayerMovement movement;
    private PlayerAttack attack;
    private MouseMovement look;
    private Health health;
    private InteractionController interactor;
    private CharacterController capsule;
    private Animator animator;
    private AnimatorCullingMode oldCulling;
    private bool operating, arriving, movementWasOn, attackWasOn, lookWasOn, capsuleWasOn;
    private float arrivalTime;
    private int layer;
    public bool Operating => operating && !arriving;
    public string InteractMessage => "Press E to pull the lever and start.";

    public bool CanInteract()
    {
        return !operating && !machine.Activated && Time.timeScale > 0;
    }
    public bool Interact(InteractionController player)
    {
        if (!CanInteract()) return false;
        movement = player.GetComponent<PlayerMovement>();
        health = player.GetComponent<Health>();
        if (!movement || !movement.enabled || (health && !health.IsAlive)) return false;
        animator = movement.animator;
        capsule = player.GetComponent<CharacterController>();
        if (!animator || !animator.isHuman || !capsule) return false;
        originalAnimator = animator.runtimeAnimatorController;
        // Only borrow the Warheart controller while this interaction owns the player.
        if (animator.GetLayerIndex("Warheart") < 0 && interactionAnimator)
            animator.runtimeAnimatorController = interactionAnimator;
        layer = animator.GetLayerIndex("Warheart");
        if (layer < 0) {
            animator.runtimeAnimatorController = originalAnimator;
            Debug.LogWarning("Assign the Warheart interaction Animator on the console.", this);
            return false;
        }
        oldCulling = animator.cullingMode;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        interactor = player;
        attack = player.GetComponent<PlayerAttack>();
        // The team's wider capsule needs the same operating clearance as the original demo.
        originalRadius = capsule.radius;
        capsule.radius = Mathf.Min(originalRadius, .3f);
        foreach (MouseMovement camera in FindObjectsByType<MouseMovement>(FindObjectsSortMode.None))
            if (camera.playerBody == player.transform) look = camera;
        foreach (Transform part in movement.GetComponentsInChildren<Transform>(true))
            if (part.name == "Sword") { sword = part.gameObject; swordWasOn = sword.activeSelf; sword.SetActive(false); break; }
        movementWasOn = movement.enabled;
        attackWasOn = attack && attack.enabled;
        lookWasOn = look && look.enabled;
        capsuleWasOn = capsule.enabled;
        movement.enabled = false;
        if (attack) { attack.EndAttack(); attack.enabled = false; }
        if (look) look.enabled = false;
        operating = arriving = true;
        arrivalTime = 0;
        animator.SetFloat("Speed", 1);
        animator.SetBool("IsGrounded", true);
        machine.BeginAttempt();
        return true;
    }
    void Update()
    {
        if (!operating || Time.timeScale == 0) return;
        if (!movement || (health && !health.IsAlive)) { Exit(); return; }
        // One update lets the shared controller hide its prompt before pausing it.
        if (arrivalTime > .05f) interactor.enabled = false;
        if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && arrivalTime > .15f) { Exit(); return; }
        arrivalTime += Time.deltaTime;
        if (!arriving) return;
        Vector3 destination = standingPosition.position;
        Vector3 step = destination - movement.transform.position;
        step.y = 0;
        capsule.Move(Vector3.ClampMagnitude(step, movement.moveSpeed * Time.deltaTime) + Vector3.down * 2 * Time.deltaTime);
        movement.transform.rotation = Quaternion.RotateTowards(movement.transform.rotation, standingPosition.rotation, 360 * Time.deltaTime);
        if (step.magnitude > .08f && arrivalTime < 4) return;
        if (step.magnitude > .08f) { Exit(); return; }
        arriving = false;
        animator.SetFloat("Speed", 0);
        hands = animator.GetComponent<WarheartHands>();
        if (!hands) hands = animator.gameObject.AddComponent<WarheartHands>();
        hands.Begin(animator, leverGrip, buttonTop, consoleEdge, layer);
        animator.SetLayerWeight(layer, 1);
        animator.CrossFadeInFixedTime("Warheart.Ready", .15f, layer);
        puzzleUI.SetActive(true);
        controls.BeginAction(false);
    }
    public void LeverProgress(float progress) { if (hands) hands.LeverProgress(progress); }
    public void Play(string state, float speed = 1) { animator.SetFloat("WarheartActionSpeed", speed); animator.CrossFadeInFixedTime("Warheart." + state, .04f, layer, 0); }
    public void Exit()
    {
        if (!operating) return;
        operating = arriving = false;
        controls.Cancel();
        if (sword) sword.SetActive(swordWasOn);
        if (hands) hands.End();
        puzzleUI.SetActive(false);
        if (movement) movement.enabled = movementWasOn && (!health || health.IsAlive);
        if (attack) attack.enabled = attackWasOn && (!health || health.IsAlive);
        if (look) look.enabled = lookWasOn;
        if (capsule) {
            float clearance = Mathf.Max(0, originalRadius - capsule.radius);
            if (capsule.enabled && clearance > 0 && movement && (!health || health.IsAlive))
                capsule.Move(-movement.transform.forward * clearance);
            capsule.radius = originalRadius;
            capsule.enabled = capsuleWasOn;
        }
        if (interactor) interactor.enabled = true;
        if (animator) {
            animator.cullingMode = oldCulling;
            animator.SetLayerWeight(layer, 0);
            animator.SetFloat("Speed", 0);
            if (animator.runtimeAnimatorController == interactionAnimator)
                animator.runtimeAnimatorController = originalAnimator;
        }
    }
    void OnDisable() { Exit(); }
}

}
