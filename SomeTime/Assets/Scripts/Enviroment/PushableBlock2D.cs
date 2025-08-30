using Unity.VisualScripting;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PushableBlock2D : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3f;

    [SerializeField] private float accel = 50f;
    [SerializeField] private float skin = 0.01f;

    [Header("Collision Filters")]
    [Tooltip("Layers considered obstacles (walls/ground). DO NOT include the Player or this block's own layer.")]
    [SerializeField] private LayerMask obstacleLayers;

    [Header("Sound FX")]
    [SerializeField] private AudioClip pushSound;

    private Rigidbody2D _rb;
    private ContactFilter2D _filter;
    private readonly RaycastHit2D[] _hits = new RaycastHit2D[6];

    private float _pushIntent;
    private float _currentVx;

    public float CurrentVx => _currentVx;

    public void Push(float dir)
    {
        _pushIntent = Mathf.Clamp(dir, -1f, 1f);
    }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _rb.bodyType = RigidbodyType2D.Kinematic;
        _rb.useFullKinematicContacts = true;
        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;

        _filter = new ContactFilter2D { useLayerMask = true, layerMask = obstacleLayers, useTriggers = false };
    }

    private void FixedUpdate()
    {
        float targetVx = _pushIntent * moveSpeed;
        _currentVx = Mathf.MoveTowards(_currentVx, targetVx, accel * Time.fixedDeltaTime);

        Vector2 delta = new Vector2(_currentVx * Time.fixedDeltaTime, 0f);

        if (delta.sqrMagnitude > 0f)
        {
            int count = _rb.Cast(delta.normalized, _filter, _hits, delta.magnitude + skin);
            float allowed = delta.magnitude;

            for (int i = 0; i < count; i++)
            {
                if (Vector2.Dot(delta.normalized, _hits[i].normal) < -0.0001f)
                    allowed = Mathf.Min(allowed, Mathf.Max(0f, _hits[i].distance - skin));
            }

            if (allowed < delta.magnitude)
            {
                _currentVx = 0f;
                delta = delta.normalized * allowed;
            }

            _rb.MovePosition(_rb.position + delta);

            var timepos = GetComponent<TimePosition>();
            if (timepos != null)
                timepos.RecordPosition(_rb.position + delta, transform.localRotation);
        }

        if (pushSound != null && (targetVx == 0f || delta.sqrMagnitude < 0.01f))
        {
            SoundManager.Instance?.ResetSFXClip(pushSound);
        }
        else if (pushSound != null && delta.sqrMagnitude > 0.01f)
        {
            SoundManager.Instance?.ContinueSFXClip(pushSound);
        }

        _pushIntent = 0f;
    }
}