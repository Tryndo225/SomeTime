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

    private int hitTimeBlockers = 0;

    [SerializeField] private List<TimePosition> affectedObjects;
    [SerializeField] private AudioSource musicPlayer;
    [SerializeField] private AudioClip timeSlow;
    [SerializeField] private AudioClip timeQuicken;

    [SerializeField] private float pitchLimit;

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
        if ((Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.leftArrowKey.wasPressedThisFrame) && musicPlayer.pitch == 1)
        {
            StartCoroutine(SoundCoroutine(0.5f, false));
            musicPlayer.PlayOneShot(timeSlow);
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
            if (musicPlayer.pitch == pitchLimit)
            {
                StartCoroutine(SoundCoroutine(0.5f, true));
                musicPlayer.PlayOneShot(timeQuicken);
            }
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

    private IEnumerator SoundCoroutine(float duration, bool up)
    {
        float time = 0;
        while (time < duration)
        {
            time += Time.deltaTime;
            musicPlayer.pitch = up ? Mathf.Lerp(pitchLimit, 1, time / duration) : Mathf.Lerp(1, pitchLimit, time / duration);
            yield return null;
        }
    }
}
