using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float maxSpeed = 12f;
    [SerializeField] private float acceleration = 35f;
    [SerializeField] private float deceleration = 40f;
    [SerializeField] private float airAcceleration = 22f;

    [Header("Jump & Dash")]
    [SerializeField] private float jumpForce = 14f;
    [SerializeField] private float dashSpeed = 22f;
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private float dashCooldown = 1.2f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    private Rigidbody2D rb;
    private float moveInput;
    private int facingDirection = 1;
    private bool isGrounded;
    private bool isDashing;
    private bool canDash = true;
    private bool canControl = true;
    private float speedMultiplier = 1f;
    private float defaultGravityScale;
    private Coroutine dashCoroutine;
    private Coroutine boostCoroutine;

    public bool IsBoostActive => speedMultiplier > 1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        defaultGravityScale = rb.gravityScale;
    }

    private void Update()
    {
        if (!canControl)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        float horizontal = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
        {
            horizontal -= 1f;
        }

        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
        {
            horizontal += 1f;
        }

        moveInput = horizontal;

        if (moveInput != 0f)
        {
            facingDirection = moveInput > 0f ? 1 : -1;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * facingDirection;
            transform.localScale = scale;
        }

        bool jumpPressed = keyboard.spaceKey.wasPressedThisFrame ||
                           keyboard.wKey.wasPressedThisFrame ||
                           keyboard.upArrowKey.wasPressedThisFrame;

        if (jumpPressed && isGrounded && !isDashing)
        {
            Vector2 velocity = rb.linearVelocity;
            velocity.y = jumpForce;
            rb.linearVelocity = velocity;
        }

        bool jumpReleased = keyboard.spaceKey.wasReleasedThisFrame ||
                            keyboard.wKey.wasReleasedThisFrame ||
                            keyboard.upArrowKey.wasReleasedThisFrame;

        if (jumpReleased && rb.linearVelocity.y > 0f)
        {
            Vector2 velocity = rb.linearVelocity;
            velocity.y *= 0.5f;
            rb.linearVelocity = velocity;
        }

        if ((keyboard.leftShiftKey.wasPressedThisFrame || keyboard.kKey.wasPressedThisFrame) && canDash && !isDashing)
        {
            dashCoroutine = StartCoroutine(DashRoutine());
        }
    }

    private void FixedUpdate()
    {
        Vector2 checkPosition = groundCheck != null
            ? (Vector2)groundCheck.position
            : (Vector2)transform.position + Vector2.down * 0.5f;

        isGrounded = Physics2D.OverlapCircle(checkPosition, groundCheckRadius, groundLayer);

        if (isDashing)
        {
            return;
        }

        float targetSpeed = canControl ? moveInput * maxSpeed * speedMultiplier : 0f;
        float rate;

        if (!isGrounded)
        {
            rate = airAcceleration;
        }
        else if (Mathf.Abs(targetSpeed) > 0.01f)
        {
            rate = acceleration;
        }
        else
        {
            rate = deceleration;
        }

        Vector2 velocity = rb.linearVelocity;
        velocity.x = Mathf.MoveTowards(velocity.x, targetSpeed, rate * Time.fixedDeltaTime);
        rb.linearVelocity = velocity;
    }

    public void Launch(Vector2 force)
    {
        if (isDashing && dashCoroutine != null)
        {
            StopCoroutine(dashCoroutine);
            isDashing = false;
            rb.gravityScale = defaultGravityScale;
            canDash = true;
        }

        Vector2 velocity = rb.linearVelocity;
        float velocityX = force.x != 0f ? force.x : velocity.x;
        rb.linearVelocity = new Vector2(velocityX, force.y);
    }

    public void ApplySpeedBoost(float multiplier, float duration)
    {
        if (boostCoroutine != null)
        {
            StopCoroutine(boostCoroutine);
        }

        boostCoroutine = StartCoroutine(SpeedBoostRoutine(multiplier, duration));
    }

    public void SetControlEnabled(bool enabled)
    {
        canControl = enabled;

        if (!enabled)
        {
            moveInput = 0f;
            Vector2 velocity = rb.linearVelocity;
            velocity.x = 0f;
            rb.linearVelocity = velocity;
        }
    }

    private IEnumerator DashRoutine()
    {
        canDash = false;
        isDashing = true;
        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(facingDirection * dashSpeed, 0f);

        yield return new WaitForSeconds(dashDuration);

        rb.gravityScale = defaultGravityScale;
        isDashing = false;

        yield return new WaitForSeconds(dashCooldown);

        canDash = true;
    }

    private IEnumerator SpeedBoostRoutine(float multiplier, float duration)
    {
        speedMultiplier = multiplier;
        yield return new WaitForSeconds(duration);
        speedMultiplier = 1f;
        boostCoroutine = null;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 checkPosition = groundCheck != null
            ? groundCheck.position
            : transform.position + Vector3.down * 0.5f;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(checkPosition, groundCheckRadius);
    }
}
