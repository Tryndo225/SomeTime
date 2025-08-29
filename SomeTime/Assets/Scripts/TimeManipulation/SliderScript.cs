using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class SliderScript : MonoBehaviour
{
    [Range(0f, 1f)]
    [SerializeField] private float startTime;
    [SerializeField] private float changeSpeed;

    [SerializeField] private GameObject player;
    [SerializeField] private GameObject interactPrompt;

    private float currentValue;

    private bool interactible = false;
    private bool interacting = false;

    [SerializeField] private List<TimePosition> affectedObjects;

    void Start()
    {
        foreach (var affect in affectedObjects)
        {
            affect.UpdatePosition(startTime);
        }

        currentValue = startTime;

        interactPrompt.SetActive(false);
    }
    void Update()
    {
        if (interactible && !interacting)
        {
            interactPrompt.SetActive(true);
        }
        else
        {
            interactPrompt.SetActive(false);
        }

        if (interacting)
        {
            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                interacting = false;
            }

            if (Keyboard.current.rightArrowKey.isPressed)
            {
                currentValue += Time.deltaTime * changeSpeed;
            }
            else if (Keyboard.current.leftArrowKey.isPressed)
            {
                currentValue -= Time.deltaTime * changeSpeed;
            }
            else
            {
                return;
            }

            if (currentValue < 0) currentValue = 0;
            else if (currentValue > 1) currentValue = 1;

            foreach (var affect in affectedObjects)
            {
                affect.UpdatePosition(currentValue);
            }
        }

        if (interactible && Keyboard.current.eKey.wasPressedThisFrame)
        {
            interacting = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other != player.GetComponent<CapsuleCollider2D>()) { return; }
        interactible = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other != player.GetComponent<CapsuleCollider2D>()) { return; }
        interactible = false;
        interacting = false;
    }
}
