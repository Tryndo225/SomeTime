using UnityEngine;

public class CursorTracker : MonoBehaviour
{
    private void Update()
    {
        Vector3 mousePos = Input.mousePosition;
        mousePos.z = 0f; // distance from the camera
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(mousePos);
        transform.position = worldPos;
    }
}