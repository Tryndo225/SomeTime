using UnityEngine;

public class TimeBlocker : MonoBehaviour
{
    public enum BlockerType { FORWARD, STILL, BACKWARD }

    [SerializeField] private SliderScript parent;
    [SerializeField] private BlockerType type;
    private void OnTriggerEnter2D(Collider2D other)
    {
        parent.TriggerTimeBlocker(type, other, 1);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        parent.TriggerTimeBlocker(type, other, -1);
    }
}
