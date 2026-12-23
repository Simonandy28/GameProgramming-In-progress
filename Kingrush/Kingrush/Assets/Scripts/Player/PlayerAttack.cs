using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [Header("Attack Area")]
    public GameObject attackArea;

    [Header("Block Settings")]
    [Range(0f, 1f)]
    [Tooltip("Fraction of incoming damage reduced while blocking (e.g. 0.7 = 70% damage blocked).")]
    public float blockDamageReduction = 0.7f;

    [Header("Animation")]
    public Animator animator;

    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int IsBlockingHash = Animator.StringToHash("IsBlocking");

    private bool isAttacking = false;
    private bool isBlocking = false;
    private Health health;

    private InputSystem_Actions inputSystem;

    public bool IsAttacking => isAttacking;
    public bool IsBlocking => isBlocking;

    void Awake()
    {
        inputSystem = new InputSystem_Actions();
        health = GetComponent<Health>();
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    void Start()
    {
        attackArea.SetActive(isAttacking);
    }

    void Update()
    {
        bool wantsBlock = inputSystem.Player.Block.IsPressed() && !isAttacking;
        SetBlocking(wantsBlock);

        if (inputSystem.Player.Attack.WasPressedThisFrame() && !isAttacking && !isBlocking)
        {
            isAttacking = true;
            if (animator != null)
            {
                animator.SetTrigger(AttackHash);
            }
        }
    }

    private void SetBlocking(bool blocking)
    {
        if (isBlocking == blocking)
        {
            if (isBlocking && health != null)
            {
                health.DamageReduction = blockDamageReduction;
            }
            return;
        }

        isBlocking = blocking;

        if (health != null)
        {
            health.DamageReduction = isBlocking ? blockDamageReduction : 0f;
        }

        if (animator != null && animator.isActiveAndEnabled)
        {
            animator.SetBool(IsBlockingHash, isBlocking);
        }
    }

    /**
        * Enables the attack hitbox for the player.
        * Needs to be an Event in the Attack animation to be called at the right time.
    */
    public void EnableHitBox()
    {
        attackArea.SetActive(true);
    }

    /**
        * Disables the attack hitbox for the player.
        * Needs to be an Event in the Attack animation to be called at the right time.
    */
    public void DisableHitBox()
    {
        attackArea.SetActive(false);
    }

    /**
        * Ends the attack state for the player.
        * Needs to be an Event in the Attack animation to be called at the right time.
    */
    public void EndAttack()
    {
        isAttacking = false;
        attackArea.SetActive(false);
    }

    void OnEnable()
    {
        inputSystem.Enable();
    }

    void OnDisable()
    {
        SetBlocking(false);
        inputSystem.Disable();
    }
}


