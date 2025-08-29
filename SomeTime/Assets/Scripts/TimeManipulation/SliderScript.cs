using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class SliderScript : MonoBehaviour
{
    [SerializeField] private Vector3 startPosition;
    [SerializeField] private Vector3 endPosition;
    private float range;

    [SerializeField] private List<TimePosition> affectedObjects;

    private bool dragging = false;
    private float startMousePosition;
    private float startDragPosition;

    void Start()
    {
        gameObject.transform.position = startPosition;
        range = endPosition.x - startPosition.x;

        foreach (var affect in affectedObjects)
        {
            affect.UpdatePosition((gameObject.transform.position.x - startPosition.x) / range);
        }
    }
    void Update()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Collider2D raycastHit = Physics2D.OverlapPoint(Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()));

            if (raycastHit is null || raycastHit != gameObject.GetComponent<CircleCollider2D>()) return;
            
            dragging = true;
            startMousePosition = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()).x;
            startDragPosition = gameObject.transform.position.x;
        }
        else if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            dragging = false;
        }

        if (dragging)
        {
            float newPosition = startDragPosition + Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()).x - startMousePosition;

            if (newPosition < startPosition.x)
            {
                gameObject.transform.position = startPosition;
            }
            else if (newPosition > endPosition.x)
            {
                gameObject.transform.position = endPosition;
            }
            else
            {
                gameObject.transform.position = new Vector3(
                    startDragPosition + Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()).x - startMousePosition,
                    gameObject.transform.position.y,
                    gameObject.transform.position.z);
            }

            foreach (var affect in affectedObjects)
            {
                affect.UpdatePosition((gameObject.transform.position.x - startPosition.x) / range);
            }
        }

    }
}
