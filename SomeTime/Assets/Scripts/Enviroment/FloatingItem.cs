using UnityEngine;

public class FloatingItem : MonoBehaviour
{
    [SerializeField] private float floatAmplitude = 0.5f; // Height of the floating effect
    [SerializeField] private float floatFrequency = 1f;   // Speed of the floating effect

    private bool _isActive = true;

    private Vector3 startPosition;

    private void Start()
    {
        startPosition = transform.position;
    }

    public void StartFloating()
    {
        _isActive = true;
        transform.position = startPosition;
    }

    public void StopFloating()
    {
        _isActive = false;
        transform.position = startPosition; // Reset to original position when stopping
    }

    private void Update()
    {
        if (_isActive)
            Float();
    }

    private void Float()
    {
        Vector3 tempPosition = startPosition;
        tempPosition.y += Mathf.Sin(Time.time * floatFrequency) * floatAmplitude;
        transform.position = tempPosition;
    }
}