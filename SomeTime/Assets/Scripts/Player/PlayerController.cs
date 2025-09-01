using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    [Header("References")]
    [SerializeField, ReadOnly]
    private Rigidbody2D rb;

    [SerializeField, ReadOnly]
    private Collider2D col;

    [SerializeField, ReadOnly]
    private Animator animator;

    [Header("Movement Settings")]
    [SerializeField]
    private float groundedMoveSpeed = 5f;

    [SerializeField]
    private float airMoveSpeed = 0.02f;

    [SerializeField]
    private float airMoveSpeedCap = 3f;

    [SerializeField]
    private float jumpHeight = 2f;

    [SerializeField]
    private float jumpDempening = 0.1f;

    [SerializeField]
    private float jumpSpeed = 1f;

    [SerializeField]
    private float jumpBuffer = 0.2f;

    [SerializeField]
    private float wallBounceForce = 3f;

    [SerializeField]
    private float wallSlideDelay = 0.5f;

    [SerializeField]
    private float wallSlideSpeed = 1f;

    [Header("Push Settings")]
    [SerializeField] private LayerMask pushLayer;

    [Header("Ground Check Settings")]
    [SerializeField]
    private LayerMask groundLayer;

    [SerializeField]
    private float groundCheckDistance = 0.02f;

    [SerializeField]
    private float groundCheckOffset = 0.05f;

    [SerializeField, Range(1, 10)]
    private int groundCheckZones = 3;

    [SerializeField] private float maxFloatTime = 5f;

    [Header("Wall Check Settings")]
    [SerializeField]
    private LayerMask wallLayer;

    [SerializeField]
    private float wallCheckDistance = 0.02f;

    [SerializeField]
    private float wallCheckOffset = 0.05f;

    [SerializeField, Range(1, 10)]
    private int wallCheckZones = 3;

    [Header("Inputs")]
    [SerializeField]
    private InputActionProperty jumpAction;

    [SerializeField]
    private InputActionProperty moveAction;

    [SerializeField]
    private bool autoAssign = true;

    [Header("Sounds")]
    [SerializeField]
    private AudioClip[] jumpSound;

    [SerializeField, Range(0f, 5f)] private float jumpSoundVolume = 1f;

    [SerializeField]
    private AudioClip[] stepSound;

    [SerializeField]
    private float stepInterval = 0.5f;

    [SerializeField, Range(0f, 5f)]
    private float stepSoundVolume = 1f;

    [SerializeField]
    private AudioClip[] landSound;

    [SerializeField, Range(0f, 5f)]
    private float landSoundVolume = 1f;

    [SerializeField]
    private AudioClip[] wallSlideSound;

    [SerializeField, Range(0f, 5f)]
    private float wallSlideSoundVolume = 1f;

    // state

    private int _isGrounded;
    private int _isWalled;
    private float _wallSlideTimer;
    private float _jumpBufferTimer;
    private bool _isPushing;
    private bool _isMoving;

    private Coroutine _stepSoundCoroutine = null;

    private Coroutine _jumpCoroutine = null;
    private Coroutine _wallJumpCoroutine = null;

    private float _lastGroundedTime;
    private Vector2? _lastGroundedLocation;

    private float _stepTimer = 0f;

    // -- Public Properties -- //
    public bool Pushing => _isPushing;

    public bool Moving => _isMoving;
    public bool Grounded => _isGrounded != 0;
    public bool Walled => _isWalled != 0;
    public int WallDirection => _isWalled;

    // -- Component Setup -- //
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

    private void Start()
    {
        _jumpBufferTimer = float.MinValue;
    }

    private void SetUp()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        _lastGroundedLocation = null;
        _lastGroundedTime = Time.time;
        if (autoAssign)
        {
            AssignInputs();
        }
    }

    // -- Input Managing -- //
    // --------------------
    private void OnEnable()
    {
        jumpAction.action.Enable();
        moveAction.action.Enable();
        jumpAction.action.performed += OnJumpPerformed;
        jumpAction.action.canceled += OnJumpCanceled;
    }

    private void OnDisable()
    {
        jumpAction.action.performed -= OnJumpPerformed;
        jumpAction.action.canceled -= OnJumpCanceled;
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
        if (property == null) property = new InputActionProperty(defaultAction);
    }

    // -- Gizmos & Debug -- //
    // --------------------
    private void OnDrawGizmos()
    {
        if (col != null)
        {
            float amountPerZone = (col.bounds.size.x - 2 * groundCheckOffset) / (groundCheckZones);
            for (int i = 0; i < groundCheckZones; ++i)
            {
                Gizmos.color = Physics2D.Linecast(new Vector2(col.bounds.min.x + groundCheckOffset + i * amountPerZone, col.bounds.min.y - groundCheckDistance), new Vector2(col.bounds.min.x + groundCheckOffset + (i + 1) * amountPerZone, col.bounds.min.y - groundCheckDistance), groundLayer) ? Color.green : Color.red;
                Gizmos.DrawLine(new Vector2(col.bounds.min.x + groundCheckOffset + i * amountPerZone, col.bounds.min.y - groundCheckDistance), new Vector2(col.bounds.min.x + groundCheckOffset + (i + 1) * amountPerZone, col.bounds.min.y - groundCheckDistance));
            }

            amountPerZone = (col.bounds.size.y - 2 * wallCheckOffset) / (wallCheckZones);
            for (int i = 0; i < wallCheckZones; ++i)
            {
                Gizmos.color = Physics2D.Linecast(new Vector2(col.bounds.min.x - wallCheckDistance, col.bounds.min.y + wallCheckOffset + i * amountPerZone), new Vector2(col.bounds.min.x - wallCheckDistance, col.bounds.min.y + (i + 1) * amountPerZone), wallLayer) ? Color.green : Color.red;
                Gizmos.DrawLine(new Vector2(col.bounds.min.x - wallCheckDistance, col.bounds.min.y + wallCheckOffset + i * amountPerZone), new Vector2(col.bounds.min.x - wallCheckDistance, col.bounds.min.y + (i + 1) * amountPerZone));
                Gizmos.color = Physics2D.Linecast(new Vector2(col.bounds.max.x + wallCheckDistance, col.bounds.min.y + wallCheckOffset + i * amountPerZone), new Vector2(col.bounds.max.x + wallCheckDistance, col.bounds.min.y + (i + 1) * amountPerZone), wallLayer) ? Color.green : Color.red;
                Gizmos.DrawLine(new Vector2(col.bounds.max.x + wallCheckDistance, col.bounds.min.y + wallCheckOffset + i * amountPerZone), new Vector2(col.bounds.max.x + wallCheckDistance, col.bounds.min.y + (i + 1) * amountPerZone));
            }
        }
    }

    // -- Physics & Movement -- //
    // ------------------------
    // -- Update Methods -- //
    private void Update()
    {
        bool originalGrounded = animator.GetBool("isGrounded");
        bool originalOnWall = animator.GetBool("onWall");

        float moveInput = moveAction.action.ReadValue<float>();
        animator.SetBool("onWall", WallCheck() && _isWalled == moveInput);
        animator.SetBool("isGrounded", GroundedCheck());
        _isMoving = rb.linearVelocity.sqrMagnitude != 0 || moveInput != 0f;
        animator.SetBool("isMoving", _isGrounded != 0 && moveInput != 0f);
        animator.Update(0f);

        if (!originalGrounded && !originalOnWall && (animator.GetBool("isGrounded") || animator.GetBool("onWall")))
        {
            if (landSound.Length > 0)
                SoundManager.Instance.PlaySFXClip(landSound[Random.Range(0, landSound.Length)], landSoundVolume);
        }

        if (animator.GetBool("onWall") && _isGrounded == 0)
        {
            if (wallSlideSound.Length > 0)
                SoundManager.Instance.ContinueSFXClip(wallSlideSound[Random.Range(0, wallSlideSound.Length)], wallSlideSoundVolume);
        }

        if (animator.GetBool("isMoving") && animator.GetBool("isGrounded") && !animator.GetBool("isPushing"))
        {
            if (_stepSoundCoroutine == null)
            {
                _stepSoundCoroutine = StartCoroutine(StepSoundCoroutine(stepInterval));
            }
        }
        else
        {
            if (_stepSoundCoroutine != null)
            {
                StopCoroutine(_stepSoundCoroutine);
                _stepSoundCoroutine = null;
            }
        }

        HandleRotation(moveInput);
    }

    private IEnumerator StepSoundCoroutine(float stepTiming)
    {
        while (true)
        {
            if (Time.time - _stepTimer < stepTiming)
            {
                yield return new WaitForFixedUpdate();
            }
            else
            {
                _stepTimer = Time.time;
                if (stepSound.Length > 0)
                    SoundManager.Instance.PlaySFXClip(stepSound[Random.Range(0, stepSound.Length)], stepSoundVolume);
            }
        }
    }

    private void FixedUpdate()
    {
        if (Time.time - _jumpBufferTimer < jumpBuffer)
        {
            Jump();
        }
        GroundedCheck();
        if (_isGrounded != 0)
        {
            _lastGroundedTime = Time.time;

            if (_isGrounded == groundCheckZones)
                _lastGroundedLocation = rb.position;
        }
        else if (Time.time - _lastGroundedTime >= maxFloatTime && _lastGroundedLocation != null)
        {
            rb.position = _lastGroundedLocation.Value;
        }

        float moveInput = moveAction.action.ReadValue<float>();
        HandlePushing(moveInput);
        HandleWall(moveInput);
        HandleHorizontalMovement(moveInput);
    }

    // -- Update Helpers --
    private void HandleRotation(float moveInput)
    {
        if (moveInput != 0f)
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Sign(moveInput) * Mathf.Abs(scale.x);
            transform.localScale = scale;
        }
    }

    private void HandlePushing(float moveInput)
    {
        Vector2 boundsUp;
        Vector2 boundsDown;
        if (moveInput > 0)
        {
            boundsUp = new Vector2(col.bounds.max.x + 0.1f, col.bounds.max.y);
            boundsDown = new Vector2(col.bounds.max.x + 0.1f, col.bounds.min.y + 0.5f);
        }
        else
        {
            boundsUp = new Vector2(col.bounds.min.x - 0.1f, col.bounds.max.y);
            boundsDown = new Vector2(col.bounds.min.x - 0.1f, col.bounds.min.y + 0.5f);
        }
        var hit = Physics2D.LinecastAll(boundsUp, boundsDown, pushLayer);

        if (_isGrounded != 0 && hit.Length > 0 && Mathf.Abs(moveInput) > 0f)
        {
            for (int i = 0; i < hit.Length; i++)
                hit[i].transform.GetComponent<PushableBlock2D>().Push(moveInput);
            animator.SetBool("isPushing", true);
        }
        else
        {
            animator.SetBool("isPushing", false);
        }
    }

    private void HandleWall(float moveInput)
    {
        if (!(_isGrounded != 0) && _isWalled != 0 && (moveInput < 0 && _isWalled < 0) || (moveInput > 0 && _isWalled > 0) && rb.linearVelocity.y <= 0f)
        {
            if (_wallSlideTimer > wallSlideDelay)
            {
                _wallSlideTimer = wallSlideDelay;
            }
            else if (_wallSlideTimer <= 0f)
            {
                if (rb.linearVelocity.y < 0f)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, -wallSlideSpeed);
                }
            }
            else
            {
                _wallSlideTimer -= Time.fixedDeltaTime;
                if (rb.linearVelocity.y < 0f)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
                }
            }
        }
        else
        {
            _wallSlideTimer = 2f * wallSlideDelay;
        }
    }

    private void HandleHorizontalMovement(float moveInput)
    {
        float currentMoveSpeed = _isGrounded != 0 ? groundedMoveSpeed : airMoveSpeed;
        if (_isGrounded != 0)
        {
            rb.linearVelocity = new Vector2(moveInput * currentMoveSpeed, rb.linearVelocity.y);
        }
        else
        {
            if (Mathf.Abs(rb.linearVelocity.x) < airMoveSpeedCap || Mathf.Abs(rb.linearVelocity.x) > Mathf.Abs(rb.linearVelocity.x + moveInput * currentMoveSpeed))
            {
                rb.AddForce(new Vector2(moveInput * currentMoveSpeed, 0f), ForceMode2D.Impulse);
            }
        }
    }

    // -- Action Methods --
    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        _jumpBufferTimer = Time.time;
        Jump();
    }

    private void Jump()
    {
        if (GroundedCheck())
        {
            _jumpBufferTimer = 0f;
            if (jumpSound.Length > 0)
                SoundManager.Instance.PlaySFXClip(jumpSound[Random.Range(0, jumpSound.Length)], jumpSoundVolume);

            _jumpCoroutine = StartCoroutine(JumpCoroutine(jumpHeight, jumpSpeed));
        }
        else if (WallCheck())
        {
            _jumpBufferTimer = 0f;
            if (jumpSound.Length > 0)
                SoundManager.Instance.PlaySFXClip(jumpSound[Random.Range(0, jumpSound.Length)], jumpSoundVolume);

            _wallJumpCoroutine = StartCoroutine(WallJumpCoroutine(jumpHeight, -_isWalled * wallBounceForce, jumpSpeed));
        }
    }

    private IEnumerator JumpCoroutine(float jumpAmount, float jumpSpeed)
    {
        float initialY = rb.position.y;
        float targetY = initialY + jumpAmount;

        while (rb.position.y < targetY && !Physics2D.Raycast(new Vector2(col.bounds.center.x, col.bounds.max.y), Vector2.up, 0.01f, groundLayer))
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpSpeed);
            yield return new WaitForFixedUpdate();
        }
        StartCoroutine(CancelCoroutine());
    }

    private IEnumerator WallJumpCoroutine(float jumpAmountY, float jumpSpeedX, float jumpSpeedY)
    {
        float initialY = rb.position.y;

        float targetY = initialY + jumpAmountY;

        while (rb.position.y < targetY && !Physics2D.Raycast(new Vector2(col.bounds.center.x, col.bounds.max.y), Vector2.up, 0.01f, groundLayer))
        {
            rb.linearVelocity = new Vector2(jumpSpeedX, jumpSpeedY);
            yield return new WaitForFixedUpdate();
        }
        StartCoroutine(CancelCoroutine());
    }

    private void OnJumpCanceled(InputAction.CallbackContext context)
    {
        if (_jumpCoroutine != null)
            StopCoroutine(_jumpCoroutine);
        if (_wallJumpCoroutine != null)
            StopCoroutine(_wallJumpCoroutine);

        StartCoroutine(CancelCoroutine());
    }

    private IEnumerator CancelCoroutine()
    {
        while (rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpDempening);
            yield return new WaitForFixedUpdate();
        }
    }

    // -- Check Methods --
    private bool GroundedCheck()
    {
        float amountPerZone = (col.bounds.size.x - 2 * groundCheckOffset) / (groundCheckZones);
        _isGrounded = 0;
        for (int i = 0; i < groundCheckZones; i++)
        {
            if (Physics2D.Linecast(new Vector2(col.bounds.min.x + groundCheckOffset + i * amountPerZone, col.bounds.min.y - groundCheckDistance), new Vector2(col.bounds.min.x + groundCheckOffset + (i + 1) * amountPerZone, col.bounds.min.y - groundCheckDistance), groundLayer))
            {
                _isGrounded++;
            }
        }

        return _isGrounded > 0;
    }

    public RaycastHit2D[] GroundedCheckLayer()
    {
        RaycastHit2D[] hits = new RaycastHit2D[groundCheckZones];
        float amountPerZone = (col.bounds.size.x - 2 * groundCheckOffset) / (groundCheckZones);
        for (int i = 0; i < groundCheckZones; i++)
        {
            hits[i] = Physics2D.Linecast(new Vector2(col.bounds.min.x + groundCheckOffset + i * amountPerZone, col.bounds.min.y - groundCheckDistance), new Vector2(col.bounds.min.x + groundCheckOffset + (i + 1) * amountPerZone, col.bounds.min.y - groundCheckDistance), groundLayer);
        }

        return hits;
    }

    private bool WallCheck()
    {
        float amountPerZone = (col.bounds.size.y - 2 * wallCheckOffset) / (wallCheckZones);

        int count = 0;
        for (int i = 0; i < wallCheckZones; i++)
        {
            if (Physics2D.Linecast(new Vector2(col.bounds.min.x - wallCheckDistance, col.bounds.min.y + wallCheckOffset + i * amountPerZone), new Vector2(col.bounds.min.x - wallCheckDistance, col.bounds.min.y + (i + 1) * amountPerZone), wallLayer))
            {
                count -= 1;
            }
            if (Physics2D.Linecast(new Vector2(col.bounds.max.x + wallCheckDistance, col.bounds.min.y + wallCheckOffset + i * amountPerZone), new Vector2(col.bounds.max.x + wallCheckDistance, col.bounds.min.y + (i + 1) * amountPerZone), wallLayer))
            {
                count += 1;
            }
        }

        if (count == -wallCheckZones)
        {
            _isWalled = -1;
            return true;
        }
        else if (count == wallCheckZones)
        {
            _isWalled = 1;
            return true;
        }
        else
        {
            _isWalled = 0;
            return false;
        }
    }
}