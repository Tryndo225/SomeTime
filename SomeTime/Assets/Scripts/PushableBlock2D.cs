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

    private Rigidbody2D rb;
    private ContactFilter2D filter;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[6];

    private float pushIntent;
    private float currentVx;

    public float CurrentVx => currentVx;

    public void Push(float dir)
    {
        pushIntent = Mathf.Clamp(dir, -1f, 1f);
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.useFullKinematicContacts = true;
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        filter = new ContactFilter2D { useLayerMask = true, layerMask = obstacleLayers, useTriggers = false };
    }

    private void FixedUpdate()
    {
        float targetVx = pushIntent * moveSpeed;
        currentVx = Mathf.MoveTowards(currentVx, targetVx, accel * Time.fixedDeltaTime);

        // propose a move and clamp with a cast so we never enter obstacles
        Vector2 delta = new Vector2(currentVx * Time.fixedDeltaTime, 0f);

        if (delta.sqrMagnitude > 0f)
        {
            int count = rb.Cast(delta.normalized, filter, hits, delta.magnitude + skin);
            float allowed = delta.magnitude;

            for (int i = 0; i < count; i++)
            {
                // opposing normals only (a wall in front of us)
                if (Vector2.Dot(delta.normalized, hits[i].normal) < -0.0001f)
                    allowed = Mathf.Min(allowed, Mathf.Max(0f, hits[i].distance - skin));
            }

            if (allowed < delta.magnitude)
            {
                // blocked ? stop horizontal velocity
                currentVx = 0f;
                delta = delta.normalized * allowed;
            }

            rb.MovePosition(rb.position + delta);
        }

        // must be set again next step by the player; otherwise we stop
        pushIntent = 0f;
    }
}