using UnityEngine;
using UnityEngine.InputSystem;

// Connects Warheart to the team's existing interaction system.
public class WarheartInteraction : MonoBehaviour, IInteractable
{
    // Mechanism references.
    [SerializeField] private WarheartController machine;
    [SerializeField] private WarheartControls controls;
    [SerializeField] private Transform standingPosition;
    [SerializeField] private GameObject puzzleUI;

    // Hand positioning markers.
    [SerializeField] private Transform leverGrip, buttonTop, consoleEdge;

    // Assigned directly in the scene Inspector; no runtime player search.
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private PlayerAttack attack;
    [SerializeField] private MouseMovement look;
    [SerializeField] private Health health;
    [SerializeField] private InteractionController interactor;
    [SerializeField] private CharacterController capsule;
    [SerializeField] private Animator animator;
    [SerializeField] private WarheartHands hands;
    [SerializeField] private GameObject sword;

    // Original player settings.
    private AnimatorCullingMode oldCulling;
    private float originalRadius;

    private bool swordWasOn;
    private bool attackWasOn;
    private bool lookWasOn;
    private bool interactorWasOn;
    private bool rootMotionWasOn;

    // Interaction state.
    private bool operating;
    private bool arriving;
    private float arrivalTime;
    private int layer;

    public bool Operating => operating && !arriving;

    public string InteractMessage => "Press E to pull the lever and start.";


    // Check whether the mechanism is available.
    public bool CanInteract()
    {
        return machine != null && !operating && !machine.Activated && Time.timeScale > 0f;
    }


    // Start interaction using the team's existing E system.
    public bool Interact(InteractionController player)
    {
        if (!CanInteract())
            return false;

        if (movement == null || animator == null || capsule == null || hands == null)
        {
            Debug.LogWarning("Assign the scene player references on WarheartInteraction, or use Tools > Warheart > Set up selected scene player.", this);
            return false;
        }
        if (player != interactor || !movement.enabled || !capsule.enabled)
            return false;
        if (health != null && !health.IsAlive)
            return false;

        layer = animator.GetLayerIndex("Warheart");
        if (!animator.isHuman || layer < 0)
        {
            Debug.LogWarning("Prepare the scene player's Warheart animation layer before Play.", this);
            return false;
        }
        interactorWasOn = interactor.enabled;
        oldCulling = animator.cullingMode;
        rootMotionWasOn = animator.applyRootMotion;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.applyRootMotion = false;

        HideSword();
        DisableControls();

        // Reduce the capsule radius for console clearance.
        originalRadius = capsule.radius;
        capsule.radius = Mathf.Min(originalRadius, 0.3f);

        operating = true;
        arriving = true;
        arrivalTime = 0f;

        animator.SetFloat("Speed", 1f);

        machine.BeginAttempt();

        return true;
    }


    // Handle arrival and interaction cancellation.
    void Update()
    {
        if (!operating || Time.timeScale == 0f)
            return;

        if (movement == null || (health != null && !health.IsAlive))
        {
            Exit();
            return;
        }

        arrivalTime += Time.deltaTime;

        // Allow the shared interaction prompt to disappear first.
        if (arrivalTime > 0.05f && interactor.enabled)
            interactor.enabled = false;

        Keyboard keys = Keyboard.current;

        if (keys != null && keys.eKey.wasPressedThisFrame &&
            arrivalTime > 0.15f)
        {
            Exit();
            return;
        }

        if (arriving)
            MoveToConsole();
    }


    // Walk directly towards the operating position.
    void MoveToConsole()
    {
        Vector3 direction =
            standingPosition.position - movement.transform.position;

        direction.y = 0f;

        if (direction.magnitude <= 0.08f)
        {
            StartOperating();
            return;
        }

        // Cancel if the player cannot reach the console.
        if (arrivalTime >= 4f)
        {
            Exit();
            return;
        }

        Vector3 step = Vector3.ClampMagnitude(
            direction, movement.moveSpeed * Time.deltaTime);

        capsule.Move(step + Vector3.down * 2f * Time.deltaTime);
        animator.SetBool("IsGrounded", capsule.isGrounded);

        movement.transform.rotation = Quaternion.LookRotation(direction);
    }


    // Start the puzzle after reaching the console.
    void StartOperating()
    {
        arriving = false;

        movement.transform.rotation = standingPosition.rotation;
        animator.SetFloat("Speed", 0f);

        hands.Begin(animator, leverGrip, buttonTop, consoleEdge, layer);

        animator.SetLayerWeight(layer, 1f);
        animator.CrossFadeInFixedTime("Warheart.Ready", 0.15f, layer);

        puzzleUI.SetActive(true);

        controls.BeginAction(false);
    }


    // Hide the player's sword during interaction.
    void HideSword()
    {
        if (sword != null)
        {
            swordWasOn = sword.activeSelf;
            sword.SetActive(false);
        }
    }


    // Temporarily disable normal player controls.
    void DisableControls()
    {
        movement.enabled = false;

        if (attack != null)
        {
            attackWasOn = attack.enabled;
            attack.EndAttack();
            attack.enabled = false;
        }

        if (look != null)
        {
            lookWasOn = look.enabled;
            look.enabled = false;
        }
    }


    // Update the player's left-hand position.
    public void LeverProgress(float progress)
    {
        if (hands != null)
            hands.LeverProgress(progress);
    }


    // Play a Warheart interaction animation.
    public void Play(string state, float speed = 1f)
    {
        animator.SetFloat("WarheartActionSpeed", speed);

        animator.CrossFadeInFixedTime(
            "Warheart." + state, 0.04f, layer, 0f);
    }


    // Finish the interaction and restore normal gameplay.
    public void Exit()
    {
        if (!operating)
            return;

        operating = false;
        arriving = false;

        controls.Cancel();
        puzzleUI.SetActive(false);

        if (hands != null)
            hands.End();

        if (sword != null)
            sword.SetActive(swordWasOn);

        bool alive = health == null || health.IsAlive;

        // Restore the original capsule clearance.
        if (capsule != null)
        {
            float clearance = originalRadius - capsule.radius;

            if (capsule.enabled && clearance > 0f &&
                movement != null && alive)
            {
                capsule.Move(-movement.transform.forward * clearance);
            }

            capsule.radius = originalRadius;
        }

        // Fade out this layer; keep the existing Animator Controller assigned.
        if (animator != null)
        {
            animator.SetLayerWeight(layer, 0f);
            animator.SetFloat("Speed", 0f);
            animator.cullingMode = oldCulling;
            animator.applyRootMotion = rootMotionWasOn;
        }

        // Restore player controls.
        if (movement != null)
            movement.enabled = alive;

        if (attack != null)
            attack.enabled = attackWasOn && alive;

        if (look != null)
            look.enabled = lookWasOn;

        if (interactor != null)
            interactor.enabled = interactorWasOn;
    }


    // Restore the player if the mechanism is disabled.
    void OnDisable()
    {
        Exit();
    }
}