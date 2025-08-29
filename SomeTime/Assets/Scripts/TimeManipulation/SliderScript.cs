using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class SliderScript : MonoBehaviour
{
    [Range(0f, 1f)]
    [SerializeField] private float startTime;
    [SerializeField] private float changeSpeedPlayer;
    [SerializeField] private float changeSpeedAuto;

    [SerializeField] private GameObject player;

    private float currentValue;

    private int hitTimeBlockers = 0;

    [SerializeField] private List<TimePosition> affectedObjects;

    void Start()
    {
        foreach (var affect in affectedObjects)
        {
            affect.UpdateObject(startTime);
        }

        currentValue = startTime;
    }
    void Update()
    {
        if (hitTimeBlockers > 0) InteractAuto();
        else InteractPlayer();
    }

    public void EnteredTimeBlocker(Collider2D other)
    {
        if (other != player.GetComponent<CapsuleCollider2D>()) { return; }
        hitTimeBlockers++;
    }

    public void ExitedTimeBlocker(Collider2D other)
    {
        if (other != player.GetComponent<CapsuleCollider2D>()) { return; }
        hitTimeBlockers--;
    }

    private void InteractPlayer()
    {
        if (Keyboard.current.rightArrowKey.isPressed)
        {
            currentValue += Time.deltaTime * changeSpeedPlayer;
        }
        else if (Keyboard.current.leftArrowKey.isPressed)
        {
            currentValue -= Time.deltaTime * changeSpeedPlayer;
        }
        else
        {
            return;
        }

        if (currentValue < 0) currentValue = 0;
        else if (currentValue > 1) currentValue = 1;

        foreach (var affect in affectedObjects)
        {
            affect.UpdateObject(currentValue);
        }
    }

    private void InteractAuto()
    {
        currentValue += Time.deltaTime * changeSpeedAuto;

        if (currentValue > 1) currentValue = 1;

        foreach (var affect in affectedObjects)
        {
            affect.UpdateObject(currentValue);
        }
    }
}
