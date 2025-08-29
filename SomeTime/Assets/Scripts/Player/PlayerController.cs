using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField, ReadOnly] private Rigidbody2D rb;

    [SerializeField, ReadOnly] private Collider2D col;
    [SerializeField, ReadOnly] private Animator animator;

    [Header("Movement Settings")]
    [SerializeField] private float groundedMoveSpeed = 5f;

    [SerializeField] private float airMoveSpeed = 0.02f;

    [SerializeField] private float jumpForce = 5f;

    [SerializeField] private float wallBounceForce = 3f;
    [SerializeField] private float wallSlideDelay = 0.5f;
    [SerializeField] private float wallSlideSpeed = 1f;

    [Header("Ground Check Settings")]
    [SerializeField] private LayerMask groundLayer;

    [SerializeField] private float groundCheckDistance = 0.02f;
    [SerializeField] private float groundCheckOffset = 0.05f;

    [Header("Wall Check Settings")]
    [SerializeField] private LayerMask wallLayer;

    [SerializeField] private float wallCheckDistance = 0.02f;
    [SerializeField] private float wallCheckOffset = 0.05f;

    [Header("Inputs")]
    [SerializeField] private InputActionProperty jumpAction;

    [SerializeField] private InputActionProperty moveAction;
    [SerializeField] private bool autoAssign = true;

    private bool _isGrounded;
    private int _isWalled;
    private float _wallSlideTimer;

    // -- Component Setup --
    // ---------------------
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
        {
            AssignInputs();
        }
    }

    // -- Input Managing --
    // --------------------

    private void OnEnable()
    {
        jumpAction.action.Enable();
        moveAction.action.Enable();
        jumpAction.action.performed += OnJumpPerformed;
    }

    private void OnDisable()
    {
        jumpAction.action.performed -= OnJumpPerformed;
        jumpAction.action.Disable();
        moveAction.action.Disable();
    }

    private void AssignInputs()
    {
        EnsureBound(ref jumpAction, JumpDefaultAction());
        EnsureBound(ref moveAction, MoveDefaultAction());
    }

    private InputAction JumpDefaultAction()
    {
        var action = new InputAction();
        action.AddBinding("<Keyboard>/w");
        action.AddBinding("<Gamepad>/buttonSouth");
        return action;
    }

    private InputAction MoveDefaultAction()
    {
        var action = new InputAction();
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
        if (property == null)
            property = new InputActionProperty(defaultAction);
    }

    // -- Gizmos & Debug --
    // --------------------
    private void OnDrawGizmos()
    {
        if (col != null)
        {
            Gizmos.color = _isGrounded ? Color.green : Color.red;
            Gizmos.DrawLine(new Vector2(col.bounds.min.x + wallCheckOffset, col.bounds.min.y - groundCheckDistance), new Vector2(col.bounds.max.x - wallCheckOffset, col.bounds.min.y - groundCheckDistance));

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(new Vector2(col.bounds.min.x - wallCheckDistance, col.bounds.min.y + wallCheckOffset), new Vector2(col.bounds.min.x - wallCheckDistance, col.bounds.max.y - wallCheckOffset));
            Gizmos.DrawLine(new Vector2(col.bounds.max.x + wallCheckDistance, col.bounds.min.y + wallCheckOffset), new Vector2(col.bounds.max.x + wallCheckDistance, col.bounds.max.y - wallCheckOffset));
        }
    }

    // -- Physics & Movement --
    // ------------------------

    // -- Update Methods --
    private void Update()
    {
        float moveInput = moveAction.action.ReadValue<float>();
        animator.SetBool("isMoving", Mathf.Abs(rb.linearVelocity.x) > 0.1f);
        animator.SetBool("isGrounded", Physics2D.Linecast(new Vector2(col.bounds.min.x + wallCheckOffset, col.bounds.min.y - 0.02f), new Vector2(col.bounds.max.x - wallCheckOffset, col.bounds.min.y - 0.02f), groundLayer));
        var WLeft = Physics2D.Linecast(new Vector2(col.bounds.min.x - 0.01f, col.bounds.min.y + wallCheckOffset), new Vector2(col.bounds.min.x - 0.01f, col.bounds.max.y - wallCheckOffset), wallLayer) && moveInput < 0;
        var WRight = Physics2D.Linecast(new Vector2(col.bounds.max.x + 0.01f, col.bounds.min.y + wallCheckOffset), new Vector2(col.bounds.max.x + 0.01f, col.bounds.max.y - wallCheckOffset), wallLayer) && moveInput > 0;
        animator.SetBool("WallLeft", WLeft);
        animator.SetBool("WallRight", WRight);
        HandleRotation(moveInput, WLeft);
    }

    private void FixedUpdate()
    {
        GroundedCheck();
        float moveInput = moveAction.action.ReadValue<float>();
        HandleWall(moveInput);
        HandleXMovement(moveInput);
    }

    // -- Update Helpers --
    private void HandleRotation(float moveInput, bool ovrd)
    {
        if (ovrd)
        {
            transform.localScale = new Vector2(Mathf.Abs(transform.localScale.x), Mathf.Abs(transform.localScale.y));
            return;
        }

        if (moveInput != 0f)
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Sign(moveInput) * Mathf.Abs(scale.x);
            transform.localScale = scale;
        }
    }

    private void HandleWall(float moveInput)
    {
        if (!_isGrounded && WallCheck() && (moveInput < 0 && _isWalled < 0) || (moveInput > 0 && _isWalled > 0))
        {
            if (_wallSlideTimer > wallSlideDelay)
            {
                _wallSlideTimer = wallSlideDelay;
            }
            else if (_wallSlideTimer <= 0f)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -wallSlideSpeed));
            }
            else
            {
                _wallSlideTimer -= Time.fixedDeltaTime;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, 0f));
            }
        }
        else
        {
            _wallSlideTimer = 2f * wallSlideDelay;
        }
    }

    private void HandleXMovement(float moveInput)
    {
        float currentMoveSpeed = _isGrounded ? groundedMoveSpeed : airMoveSpeed;
        if (_isGrounded)
        {
            rb.linearVelocity = new Vector2(moveInput * currentMoveSpeed, rb.linearVelocity.y);
        }
        else
        {
            rb.AddForce(new Vector2(moveInput * currentMoveSpeed, 0f), ForceMode2D.Impulse);
        }
    }

    // -- Action Methods --
    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        if (GroundedCheck())
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode2D.Impulse);
        }
        else if (WallCheck())
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode2D.Impulse);
            rb.AddForce(Vector3.right * wallBounceForce * -_isWalled, ForceMode2D.Impulse);
        }
    }

    // -- Check Methods --
    private bool GroundedCheck()
    {
        _isGrounded = Physics2D.Linecast(new Vector2(col.bounds.min.x + wallCheckOffset, col.bounds.min.y - groundCheckDistance), new Vector2(col.bounds.max.x - wallCheckOffset, col.bounds.min.y - groundCheckDistance), groundLayer);
        return _isGrounded;
    }

    private bool WallCheck()
    {
        if (Physics2D.Linecast(new Vector2(col.bounds.min.x - wallCheckDistance, col.bounds.min.y + wallCheckOffset), new Vector2(col.bounds.min.x - wallCheckDistance, col.bounds.max.y - wallCheckOffset), wallLayer))
        {
            _isWalled = -1;
            return true;
        }
        if (Physics2D.Linecast(new Vector2(col.bounds.max.x + wallCheckDistance, col.bounds.min.y + wallCheckOffset), new Vector2(col.bounds.max.x + wallCheckDistance, col.bounds.max.y - wallCheckOffset), wallLayer))
        {
            _isWalled = 1;
            return true;
        }
        _isWalled = 0;
        return false;
    }
}