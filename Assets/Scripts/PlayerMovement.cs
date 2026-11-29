using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Скорость передвижения")]
    [SerializeField] private float moveSpeed = 4f;

    [Header("Ссылки")]
    [SerializeField] private Animator animator;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private Vector2 lastMoveDirection = Vector2.down;
    private bool canMove = true;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (animator == null)
            animator = GetComponent<Animator>();
    }

    private void Update()
    {
        ReadInput();
        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = canMove
            ? moveInput * moveSpeed
            : Vector2.zero;
    }

    private void ReadInput()
    {
        if (!canMove)
        {
            moveInput = Vector2.zero;
            return;
        }

        Vector2 rawInput = Vector2.zero;
        Keyboard kb = Keyboard.current;

        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) rawInput.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) rawInput.x += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) rawInput.y -= 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) rawInput.y += 1f;
        }

        moveInput = rawInput.normalized;

        if (moveInput.sqrMagnitude > 0.01f)
        {
            lastMoveDirection = moveInput;
        }
    }

    private void UpdateAnimator()
    {
        if (animator == null || animator.runtimeAnimatorController == null)
            return;

        animator.SetFloat("MoveX", lastMoveDirection.x);
        animator.SetFloat("MoveY", lastMoveDirection.y);
        animator.SetFloat("Speed", moveInput.sqrMagnitude);
    }

    public void SetMovementEnabled(bool enabled)
    {
        canMove = enabled;

        if (!canMove)
        {
            moveInput = Vector2.zero;
            rb.linearVelocity = Vector2.zero;
            UpdateAnimator();
        }
    }
}