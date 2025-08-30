using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

public class SliderScript : MonoBehaviour
{
    [Range(0f, 1f)]
    [SerializeField] private float startTime;

    [SerializeField] private float changeSpeedPlayer;
    [SerializeField] private float changeSpeedAuto;

    [SerializeField] private GameObject player;

    private float currentValue;

    private int hitForwardTimeBlockers = 0;
    private int hitStillTimeBlockers = 0;

    [SerializeField] private List<MonoBehaviour> affectedObjects;
    [SerializeField] private AudioSource musicPlayer;

    [SerializeField] private float lowPassLimit;
    [SerializeField] private float baseLowPass;

    private bool manipulating = false;

    private void Start()
    {
        foreach (var affect in affectedObjects)
        {
            ((ITimeAffectable)affect).UpdateObject(startTime);
        }

        currentValue = startTime;
    }

    private void Update()
    {
        if (hitForwardTimeBlockers > 0)
        {
            InteractAuto();
        }
        else if (player.GetComponent<PlayerController>()._isGrounded && hitStillTimeBlockers == 0)
        {
            InteractPlayer();
        }
    }

    public void TriggerTimeBlocker(TimeBlocker.BlockerType type, Collider2D other, int increment)
    {
        if (other != player.GetComponent<CapsuleCollider2D>()) { return; }

        bool wasZero = hitForwardTimeBlockers + hitStillTimeBlockers == 0;

        switch (type)
        {
            case TimeBlocker.BlockerType.FORWARD:
                hitForwardTimeBlockers += increment;
                break;
            case TimeBlocker.BlockerType.STILL:
                hitStillTimeBlockers += increment;
                break;
        }

        if (hitForwardTimeBlockers + hitStillTimeBlockers == 1 && wasZero)
        {
            if (!manipulating) StartCoroutine(SoundCoroutine(0.2f, false));
        }
        else if (hitForwardTimeBlockers + hitStillTimeBlockers == 0 && !wasZero)
        {
            if (!manipulating) StartCoroutine(SoundCoroutine(0.2f, true));
        }
    }

    private void InteractPlayer()
    {
        if ((Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.leftArrowKey.wasPressedThisFrame) && musicPlayer.GetComponent<AudioLowPassFilter>().cutoffFrequency == baseLowPass)
        {
            StartCoroutine(SoundCoroutine(0.2f, false));
            manipulating = true;
        }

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
            if (musicPlayer.GetComponent<AudioLowPassFilter>().cutoffFrequency == lowPassLimit)
            {
                StartCoroutine(SoundCoroutine(0.2f, true));
                manipulating = false;
            }
            return;
        }

        if (currentValue < 0) currentValue = 0;
        else if (currentValue > 1) currentValue = 1;

        foreach (var affect in affectedObjects)
        {
            ((ITimeAffectable)affect).UpdateObject(currentValue);
        }
    }

    private void InteractAuto()
    {
        currentValue += Time.deltaTime * changeSpeedAuto;

        float maxValue = 1f;

        foreach (var affect in affectedObjects)
        {
            var localMax = ((ITimeAffectable)affect).GetMaxTime();
            if (maxValue < localMax)
                maxValue = localMax;
        }

        if (currentValue > maxValue) currentValue = maxValue;

        foreach (var affect in affectedObjects)
        {
            ((ITimeAffectable)affect).UpdateObject(currentValue);
        }
    }

    private IEnumerator SoundCoroutine(float duration, bool up)
    {
        float time = 0;
        while (time < duration)
        {
            time += Time.deltaTime;
            musicPlayer.GetComponent<AudioLowPassFilter>().cutoffFrequency = up ? Mathf.Lerp(lowPassLimit, baseLowPass, time / duration) : Mathf.Lerp(baseLowPass, lowPassLimit, time / duration);
            yield return null;
        }
    }
}