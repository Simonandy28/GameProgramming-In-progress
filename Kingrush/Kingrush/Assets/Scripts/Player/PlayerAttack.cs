using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [Header("Attack Area")]
    public GameObject attackArea;

    [Header("Animation")]
    public Animator animator;

    private bool isAttacking = false;

    private InputSystem_Actions inputSystem;

    void Awake()
    {
        inputSystem = new InputSystem_Actions();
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
        if (inputSystem.Player.Attack.WasPressedThisFrame() && !isAttacking)
        { 
            isAttacking = true;
            if (animator != null)
            {
                animator.SetTrigger("Attack");
            }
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
        inputSystem.Disable();
    }
}


