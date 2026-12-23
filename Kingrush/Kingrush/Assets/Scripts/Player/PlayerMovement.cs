using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public class PlayerMovement : MonoBehaviour
{
    [Header("Player Settings")]
    public float moveSpeed = 10f;
    public float sprintSpeed = 16f;
    public bool sprintForwardOnly = true;
    [Range(0.1f, 1f)]
    public float blockSpeedMultiplier = 0.6f;
    public float gravity = -9.81f;
    private float JumpHeight = 2.4f;

    [Header("Ground Settings")]
    public Transform ground;
    public LayerMask groundMask;
    public float distanceToGround = 0.4f;

    [Header("Animation")]
    public Animator animator;
    public float animationDampTime = 0.1f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int MoveXHash = Animator.StringToHash("MoveX");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");

    private InputSystem_Actions inputSystem;
    private Vector3 velocity;
    private Vector2 move;
    private CharacterController controller;
    private PlayerAttack playerAttack;
    private bool isGrounded;

    public bool IsSprinting { get; private set; }

    private void Awake()
    {
        inputSystem = new InputSystem_Actions();
        controller = GetComponent<CharacterController>();
        playerAttack = GetComponent<PlayerAttack>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    // Update is called once per frame
    void Update()
    {
        isGrounded = Physics.CheckSphere(ground.position, distanceToGround, groundMask);

        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        move = Vector2.ClampMagnitude(inputSystem.Player.Move.ReadValue<Vector2>(), 1f);
        bool isBlocking = playerAttack != null && playerAttack.IsBlocking;
        bool sprintHeld = inputSystem.Player.Sprint.IsPressed();
        bool hasMovement = move.sqrMagnitude > 0.01f;
        bool canSprintInDirection = !sprintForwardOnly || move.y > 0.1f;
        IsSprinting = !isBlocking && sprintHeld && hasMovement && canSprintInDirection;

        float currentSpeed = IsSprinting
            ? sprintSpeed
            : (isBlocking ? moveSpeed * blockSpeedMultiplier : moveSpeed);
        Vector3 moveDirection = (transform.right * move.x + transform.forward * move.y) * currentSpeed;

        if (inputSystem.Player.Jump.triggered && isGrounded)
        {
            velocity.y = Mathf.Sqrt(JumpHeight * -2f * gravity);
        }

        velocity.y += gravity * Time.deltaTime;
        moveDirection.y = velocity.y;

        controller.Move(moveDirection * Time.deltaTime);

        if (animator == null) return;

        float animScale = IsSprinting ? 2f : 1f;
        animator.SetFloat(MoveXHash, move.x * animScale, animationDampTime, Time.deltaTime);
        animator.SetFloat(SpeedHash, move.y * animScale, animationDampTime, Time.deltaTime);
        animator.SetBool(IsGroundedHash, isGrounded);
    }

    private void OnEnable()
    {
        inputSystem.Enable();
    }

    private void OnDisable()
    {
        IsSprinting = false;
        inputSystem.Disable();

        if (animator != null && animator.isActiveAndEnabled)
        {
            animator.SetFloat(MoveXHash, 0f);
        }
    }
}