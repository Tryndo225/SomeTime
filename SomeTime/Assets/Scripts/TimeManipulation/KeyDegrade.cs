using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(FloatingItem))]
public class KeyDegrade : MonoBehaviour, ITimeAffectable
{
    [Header("Degrade Settings")]
    [SerializeField] private float goneTime;

    [SerializeField] private Vector3 defaultPosition;

    [Header("Sprites")]
    [SerializeField] private Sprite[] sprites;

    [Header("Animation")]
    [SerializeField] private float animationSpeed = 5f;

    [SerializeField] private Sprite[] animationSprites;

    [Header("Player Reference")]
    [SerializeField, ReadOnly] private Transform playerTranform;

    private Inventory _playerInventory;
    private SpriteRenderer _spriteRenderer;
    private int _lastIndex; // To track the last sprite index used
    private bool _state = true; // true = whole, false = gone
    private Collider2D _collider2D;
    private FloatingItem _floatingItem;

    private bool _pickedUp = false;

    public bool PickedUp => _pickedUp;

    private void OnAwake()
    {
        defaultPosition = gameObject.transform.position;
        playerTranform = GameObject.FindWithTag("Player").transform;
        if (playerTranform != null)
        {
            _playerInventory = playerTranform.GetComponent<Inventory>();
        }
        _collider2D = gameObject.GetComponent<Collider2D>();
    }

    private void OnValidate()
    {
        defaultPosition = gameObject.transform.position;
        if (playerTranform != null)
        {
            _playerInventory = playerTranform.GetComponent<Inventory>();
        }

        _collider2D = gameObject.GetComponent<Collider2D>();
    }

    private void Start()
    {
        defaultPosition = gameObject.transform.position;
        playerTranform = GameObject.FindWithTag("Player").transform;
        if (playerTranform != null)
        {
            _playerInventory = playerTranform.GetComponent<Inventory>();
        }
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _collider2D = GetComponent<Collider2D>();
        _lastIndex = animationSprites.Length - 1;
        _floatingItem = GetComponent<FloatingItem>();
    }

    public float GetMaxTime() => goneTime;

    public IEnumerator AnimationCoroutine(bool foreward)
    {
        var startIndex = _lastIndex;
        _state = foreward;
        for (int i = startIndex; foreward ? i < animationSprites.Length : i >= 0; i += foreward ? 1 : -1)
        {
            _spriteRenderer.sprite = animationSprites[i];
            _lastIndex = i;
            yield return new WaitForSeconds(1f / animationSpeed);
        }

        if (!foreward)
        {
            gameObject.transform.position = defaultPosition;
            _floatingItem.StartFloating();
        }
    }

    public void UpdateObject(float currentTime, bool m)
    {
        if (!gameObject.activeSelf) { return; }

        if (currentTime > goneTime)
        {
            if (_state)
            {
                StopAllCoroutines();
                StartCoroutine(AnimationCoroutine(false));
            }

            _collider2D.enabled = false;

            if (!_pickedUp) return;

            _pickedUp = false;
            _playerInventory.ItemDrop(gameObject);
        }
        else
        {
            if (!_state)
            {
                StopAllCoroutines();
                StartCoroutine(AnimationCoroutine(true));
            }
            else if (_lastIndex == animationSprites.Length - 1)
            {
                var normalizedTime = Mathf.InverseLerp(0f, goneTime, currentTime);
                int spriteIndex = Mathf.RoundToInt(Mathf.Lerp(0f, sprites.Length - 1, normalizedTime));
                _spriteRenderer.sprite = sprites[spriteIndex];
            }
            _collider2D.enabled = true;
        }
        return;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.tag != "Player") { return; }
        _collider2D.enabled = false;
        _pickedUp = true;
        _floatingItem.StopFloating();
        _playerInventory.ItemPickup(gameObject);
    }
}