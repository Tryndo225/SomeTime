using UnityEngine;
using static UnityEditor.PlayerSettings;
using UnityEngine.InputSystem;

public class CursorTracker : MonoBehaviour
{
    private void Update()
    {
        Vector3 mousePos = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

        mousePos.z = 0f; // distance from the camera
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(mousePos);
        transform.position = worldPos;
    }
}