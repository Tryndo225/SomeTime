using UnityEngine;

public class FloatingItem : MonoBehaviour
{
    [SerializeField] private float floatAmplitude = 0.5f; // Height of the floating effect
    [SerializeField] private float floatFrequency = 1f;   // Speed of the floating effect

    private Vector3 startPosition;

    private void Start()
    {
        startPosition = transform.position;
    }

    private void Update()
    {
        Float();
    }

    private void Float()
    {
        Vector3 tempPosition = startPosition;
        tempPosition.y += Mathf.Sin(Time.time * floatFrequency) * floatAmplitude;
        transform.position = tempPosition;
    }
}