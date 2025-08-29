using UnityEngine;

public class TimeBlocker : MonoBehaviour
{
    [SerializeField] private SliderScript parent;
    private void OnTriggerEnter2D(Collider2D other)
    {
        parent.EnteredTimeBlocker(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        parent.ExitedTimeBlocker(other);
    }
}
