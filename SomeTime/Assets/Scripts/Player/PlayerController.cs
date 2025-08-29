using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField, ReadOnly] private Rigidbody2D rb;

    [SerializeField, ReadOnly] private Collider2D col;
    [SerializeField, ReadOnly] private Animator animator;

    [Header("Movement")]
    [SerializeField] private float maxGroundSpeed = 6f;

    [SerializeField] private float maxAirSpeed = 6f;
    [SerializeField] private float groundAccel = 60f;
    [SerializeField] private float groundDecel = 70f;
    [SerializeField] private float airAccel = 30f;
    [SerializeField] private float airDecel = 10f;
    [SerializeField] private float groundFriction = 10f; // extra stop help when grounded and no input
    [SerializeField] private float airNoInputDecel = 0f;// decel when NO input in air (0 = keep momentum)

    [Header("Jump")]
    [SerializeField] private float jumpForce = 12f;

    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;
    [SerializeField] private float fallGravityMul = 1.6f;   // extra gravity when falling
    [SerializeField] private float jumpCutMul = 2.0f;       // extra gravity when jump released early
    [SerializeField] private float maxFallSpeed = 20f;

    [Header("Walls")]
    [SerializeField] private float wallSlideSpeed = 2.5f;

    [SerializeField] private float wallStickTime = 0.2f;
    [SerializeField] private Vector2 wallJumpForce = new Vector2(10f, 12f);
    [SerializeField] private float wallJumpControlLock = 0.15f; // short delay before regaining horizontal control

    [Header("Ground Check")]
    [SerializeField] private LayerMask groundLayer;

    [SerializeField] private float groundCheckDistance = 0.02f;
    [SerializeField] private float groundCheckOffset = 0.05f;

    [Header("Wall Check")]
    [SerializeField] private LayerMask wallLayer;

    [SerializeField] private float wallCheckDistance = 0.02f;
    [SerializeField] private float wallCheckOffset = 0.05f;
    [SerializeField] private float wallRegrabCooldown = 0.30f; // time you cannot re-stick after walljump
    [SerializeField] private float minWallJumpAwaySpeedX = 9f; // guaranteed horizontal speed away from wall

    [Header("Inputs")]
    [SerializeField] private InputActionProperty jumpAction;

    [SerializeField] private InputActionProperty moveAction;
    [SerializeField] private bool autoAssign = true;

    // state
    public bool _isGrounded { get; private set; }

    private int _isWalled; // -1 left, 1 right, 0 none
    private float _timeSinceGrounded;
    private float _timeSinceJumpPressed;
    private bool _jumpHeld;
    private float _wallStickCounter;
    private float _wallControlLockTimer;

    private float _moveInput; // raw input
    private float _targetSpeed; // desiredspeed
    private float _wallRegrabTimer;
    private int _lastWallSide;

    // Setup
    // -----
    private void Awake()
    {
        SetUp();
    }

    private void OnValidate()
    {
        SetUp();
    }

    private void Reset()
    {
        SetUp();
    }

    private void SetUp()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();

        if (autoAssign)
            AssignInputs();
    }

    private void OnEnable()
    {
        if (jumpAction.action != null)
        {
            jumpAction.action.Enable();
            jumpAction.action.performed += OnJumpPerformed;
            jumpAction.action.canceled += OnJumpCanceled;
        }
        if (moveAction.action != null)
        {
            moveAction.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (jumpAction.action != null)
        {
            jumpAction.action.performed -= OnJumpPerformed;
            jumpAction.action.canceled -= OnJumpCanceled;
            jumpAction.action.Disable();
        }
        if (moveAction.action != null)
        {
            moveAction.action.Disable();
        }
    }

    private void AssignInputs()
    {
        EnsureBound(ref jumpAction, JumpDefaultAction());
        EnsureBound(ref moveAction, MoveDefaultAction());
    }

    private InputAction JumpDefaultAction()
    {
        var action = new InputAction(type: InputActionType.Button);
        action.AddBinding("<Keyboard>/space");
        action.AddBinding("<Keyboard>/w");
        action.AddBinding("<Gamepad>/buttonSouth");
        return action;
    }

    private InputAction MoveDefaultAction()
    {
        var action = new InputAction(type: InputActionType.Value, expectedControlType: "Axis");
        action.AddCompositeBinding("1DAxis")
            .With("negative", "<Keyboard>/a")
            .With("positive", "<Keyboard>/d");
        action.AddCompositeBinding("1DAxis")
            .With("negative", "<Gamepad>/leftStick/left")
            .With("positive", "<Gamepad>/leftStick/right");
        return action;
    }

    private void EnsureBound(ref InputActionProperty property, InputAction defaultAction)
    {
        if (property.action == null)
            property = new InputActionProperty(defaultAction);
    }

    // Update (inputs/anim)
    // --------------------
    private void Update()
    {
        // read input
        _moveInput = moveAction.action.ReadValue<float>();

        // animator flags (use velocity for snappier feel)
        var v = rb.linearVelocity;
        animator.SetBool("isMoving", Mathf.Abs(v.x) > 0.1f);
        animator.SetBool("isGrounded", _isGrounded);

        // wall anims (only true if pressing into wall)
        bool wallLeft = IsWallLeft() && _moveInput < 0f;
        bool wallRight = IsWallRight() && _moveInput > 0f;
        animator.SetBool("WallLeft", wallLeft);
        animator.SetBool("WallRight", wallRight);

        // face direction (don't flip during forced wall cling)
        if (_moveInput != 0f && _wallControlLockTimer <= 0f)
        {
            var s = transform.localScale;
            s.x = Mathf.Sign(_moveInput) * Mathf.Abs(s.x);
            transform.localScale = s;
        }

        if (_wallRegrabTimer > 0f) _wallRegrabTimer -= Time.deltaTime;

        // jump buffer timer
        _timeSinceJumpPressed += Time.unscaledDeltaTime;
        // coyote timer
        if (_isGrounded) _timeSinceGrounded = 0f;
        else _timeSinceGrounded += Time.unscaledDeltaTime;

        if (_wallStickCounter > 0f) _wallStickCounter -= Time.deltaTime;
        if (_wallControlLockTimer > 0f) _wallControlLockTimer -= Time.deltaTime;
    }

    // FixedUpdate (physics)
    // ---------------------
    private void FixedUpdate()
    {
        // ground and wall checks first
        GroundedCheck();
        WallCheck();

        HandleHorizontal();
        HandleVerticalGravity(); // variable jump, fall multipliers, wall slide clamp
    }

    // Input callbacks
    // ---------------
    private void OnJumpPerformed(InputAction.CallbackContext ctx)
    {
        _jumpHeld = true;
        _timeSinceJumpPressed = 0f;

        TryJump(); // immediate try for buffer-less feel
    }

    private void OnJumpCanceled(InputAction.CallbackContext ctx)
    {
        _jumpHeld = false;
        // Jump cut handled in gravity step
    }

    // Movement helpers
    // ----------------

    private void HandleHorizontal()
    {
        bool controlLocked = _wallControlLockTimer > 0f;

        float current = rb.linearVelocity.x;
        float maxSpeed = _isGrounded ? maxGroundSpeed : maxAirSpeed;

        // Base desired speed from input (unless control-locked)
        float desired = controlLocked
            ? Mathf.Sign(current) * Mathf.Min(Mathf.Abs(current), maxSpeed)
            : _moveInput * maxSpeed;

        // During regrab cooldown, ignore input that pushes back toward the wall we jumped from
        if (_wallRegrabTimer > 0f && _lastWallSide != 0)
        {
            // If input is toward the last wall, suppress it
            if (Mathf.Abs(_moveInput) > 0.01f && Mathf.Sign(_moveInput) == _lastWallSide)
                desired = current;

            // Also, don’t allow velocity to turn back toward that wall
            if (Mathf.Abs(current) > 0.01f && Mathf.Sign(current) == _lastWallSide)
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }

        // Choose accel/decel behavior
        float accel, decel;
        if (_isGrounded)
        {
            accel = groundAccel;
            decel = groundDecel;
        }
        else
        {
            // In the air:
            // - if no input: use very small/no decel (keep momentum)
            // - if accelerating in same direction: use airAccel
            // - if braking (changing direction): use airDecel
            bool noInput = Mathf.Abs(desired) < 0.01f;
            bool sameDir = Mathf.Sign(desired) == Mathf.Sign(current);

            if (noInput) { accel = 0f; decel = airNoInputDecel; }
            else if (sameDir) { accel = airAccel; decel = airAccel; }
            else { accel = airDecel; decel = airDecel; }
        }

        float speedDiff = desired - current;
        float rate = (Mathf.Abs(desired) > 0.01f) ? accel : decel;

        rb.AddForce(new Vector2(speedDiff * rate, 0f), ForceMode2D.Force);

        // Ground-only extra friction when stopping (keep it off in air)
        if (_isGrounded && Mathf.Abs(_moveInput) < 0.01f && Mathf.Abs(rb.linearVelocity.x) < 2f)
        {
            float fric = Mathf.Min(Mathf.Abs(rb.linearVelocity.x), groundFriction);
            rb.AddForce(new Vector2(-Mathf.Sign(rb.linearVelocity.x) * fric, 0f), ForceMode2D.Impulse);
        }
    }

    private void HandleVerticalGravity()
    {
        var v = rb.linearVelocity;

        // Wall slide handling
        bool sliding = !_isGrounded && _isWalled != 0 && ((_isWalled < 0 && _moveInput < 0) || (_isWalled > 0 && _moveInput > 0));
        if (sliding)
        {
            _wallStickCounter = Mathf.Max(_wallStickCounter, wallStickTime);
            if (v.y < -wallSlideSpeed)
                v.y = -wallSlideSpeed;
            rb.linearVelocity = v;
        }

        // Variable gravity (better jump feel)
        float extraGrav = 0f;

        if (v.y < 0f)
        {
            // falling
            extraGrav = Physics2D.gravity.y * (fallGravityMul - 1f);
        }
        else if (v.y > 0f && !_jumpHeld)
        {
            // jump cut (released early)
            extraGrav = Physics2D.gravity.y * (jumpCutMul - 1f);
        }

        if (sliding)
        {
            // while sliding, rely on slide clamp; no extra gravity
            extraGrav = 0f;
        }

        if (extraGrav != 0f)
            rb.AddForce(new Vector2(0f, extraGrav * rb.gravityScale), ForceMode2D.Force);

        // Cap maximum fall speed
        if (rb.linearVelocity.y < -maxFallSpeed)
        {
            var c = rb.linearVelocity;
            c.y = -maxFallSpeed;
            rb.linearVelocity = c;
        }

        // If jump was buffered and we just became grounded or stuck to wall, try again
        if (_timeSinceJumpPressed <= jumpBufferTime)
            TryJump();
    }

    private void TryJump()
    {
        // 1) Grounded or within coyote
        if (_timeSinceGrounded <= coyoteTime)
        {
            var v = rb.linearVelocity;
            v.y = 0f; // consistent jump height
            rb.linearVelocity = v;
            rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);

            _timeSinceJumpPressed = jumpBufferTime + 1f; // consume buffer
            _timeSinceGrounded = coyoteTime + 1f;
            return;
        }

        if (_isWalled != 0 && ((_isWalled < 0 && _moveInput < 0f) || (_isWalled > 0 && _moveInput > 0f)))
        {
            int side = _isWalled;       // wall we’re on: -1 = left, 1 = right
            int away = -side;           // direction away from wall

            _lastWallSide = side;
            _wallRegrabTimer = wallRegrabCooldown;
            _wallControlLockTimer = Mathf.Max(_wallControlLockTimer, wallJumpControlLock);

            // Guarantee a strong push *away* horizontally, and reset vertical before applying jump
            Vector2 v = rb.linearVelocity;
            v.x = away * Mathf.Max(minWallJumpAwaySpeedX, Mathf.Abs(v.x));
            v.y = 0f;
            rb.linearVelocity = v;

            // Vertical kick
            rb.AddForce(new Vector2(0f, wallJumpForce.y), ForceMode2D.Impulse);

            // Face away immediately
            var s = transform.localScale;
            s.x = away * Mathf.Abs(s.x);
            transform.localScale = s;

            // consume buffer
            _timeSinceJumpPressed = jumpBufferTime + 1f;
            return;
        }
    }

    // Checks
    // ------

    private bool GroundedCheck()
    {
        // Line from inner-left to inner-right at a small distance below feet
        Vector2 a = new Vector2(col.bounds.min.x + groundCheckOffset, col.bounds.min.y - groundCheckDistance);
        Vector2 b = new Vector2(col.bounds.max.x - groundCheckOffset, col.bounds.min.y - groundCheckDistance);
        _isGrounded = Physics2D.Linecast(a, b, groundLayer);
        return _isGrounded;
    }

    private bool WallCheck()
    {
        // During regrab cooldown, pretend there are no walls
        if (_wallRegrabTimer > 0f)
        {
            _isWalled = 0;
            return false;
        }

        bool left = IsWallLeft();
        bool right = IsWallRight();

        if (left) _isWalled = -1;
        else if (right) _isWalled = 1;
        else _isWalled = 0;

        return _isWalled != 0;
    }

    private bool IsWallLeft()
    {
        Vector2 a = new Vector2(col.bounds.min.x - wallCheckDistance, col.bounds.min.y + wallCheckOffset);
        Vector2 b = new Vector2(col.bounds.min.x - wallCheckDistance, col.bounds.max.y - wallCheckOffset);
        return Physics2D.Linecast(a, b, wallLayer);
    }

    private bool IsWallRight()
    {
        Vector2 a = new Vector2(col.bounds.max.x + wallCheckDistance, col.bounds.min.y + wallCheckOffset);
        Vector2 b = new Vector2(col.bounds.max.x + wallCheckDistance, col.bounds.max.y - wallCheckOffset);
        return Physics2D.Linecast(a, b, wallLayer);
    }

    // Gizmos
    // ------
    private void OnDrawGizmos()
    {
        if (col == null) return;

        // Ground line
        Gizmos.color = _isGrounded ? Color.green : Color.red;
        Gizmos.DrawLine(
            new Vector2(col.bounds.min.x + groundCheckOffset, col.bounds.min.y - groundCheckDistance),
            new Vector2(col.bounds.max.x - groundCheckOffset, col.bounds.min.y - groundCheckDistance)
        );

        // Left wall line
        Gizmos.color = _isWalled < 0 ? Color.cyan : new Color(1f, 0.5f, 0f); // orange
        Gizmos.DrawLine(
            new Vector2(col.bounds.min.x - wallCheckDistance, col.bounds.min.y + wallCheckOffset),
            new Vector2(col.bounds.min.x - wallCheckDistance, col.bounds.max.y - wallCheckOffset)
        );

        // Right wall line
        Gizmos.color = _isWalled > 0 ? Color.cyan : new Color(1f, 0.5f, 0f);
        Gizmos.DrawLine(
            new Vector2(col.bounds.max.x + wallCheckDistance, col.bounds.min.y + wallCheckOffset),
            new Vector2(col.bounds.max.x + wallCheckDistance, col.bounds.max.y - wallCheckOffset)
        );
    }
}