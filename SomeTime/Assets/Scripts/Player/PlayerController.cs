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

    private void Update()
    {
        GroundedCheck();
        animator.SetBool("isGrounded", _isGrounded);

        if (Mathf.Abs(rb.linearVelocity.x) > 0)
        {
            animator.SetBool("isMoving", true);
        }
        else
        {
            animator.SetBool("isMoving", false);
        }
    }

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

    private void FixedUpdate()
    {
        GroundedCheck();

        float moveInput = moveAction.action.ReadValue<float>();
        if (moveInput != 0f)
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Sign(moveInput) * Mathf.Abs(scale.x);
            transform.localScale = scale;
        }

        if (!_isGrounded && WallCheck() && Mathf.Sign(moveInput) == Mathf.Sign(_isWalled))
        {
            if (_wallSlideTimer > wallSlideDelay)
            {
                _wallSlideTimer = wallSlideDelay;
            }
            else if (_wallSlideTimer <= 0f)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, -wallSlideSpeed);
            }
            else
            {
                _wallSlideTimer -= Time.fixedDeltaTime;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
            }
        }
        else
        {
            _wallSlideTimer = 2f * wallSlideDelay;
        }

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
}