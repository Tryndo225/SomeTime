using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class SliderScript : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float startTime;

    [SerializeField] private float changeSpeedPlayer;
    [SerializeField] private float changeSpeedAuto;

    [SerializeField, ReadOnly] private GameObject player;

    [SerializeField] public TMP_Text branchDetection;

    public float currentValue { get; private set; }
    public bool zeroWarning = false;
    private bool fixedRan = false;

    private int hitForwardTimeBlockers = 0;
    private int hitBackwardTimeBlockers = 0;
    private int hitStillTimeBlockers = 0;

    [SerializeField] private List<MonoBehaviour> affectedObjects;

    [SerializeField] private float lowPassLimit;
    [SerializeField] private float baseLowPass;

    private bool manipulating = false;

    private void OnValidate()
    {
        player = GameObject.FindGameObjectWithTag("Player");
    }

    private void Awake()
    {
        player = GameObject.FindGameObjectWithTag("Player");
    }

    private void Start()
    {
        foreach (var affect in affectedObjects)
        {
            ((ITimeAffectable)affect).UpdateObject(startTime, false);
        }
        player = GameObject.FindGameObjectWithTag("Player");
        currentValue = startTime;
    }

    private void Update()
    {
        bool branching = false;

        foreach (var mb in affectedObjects)
        {
            if (!mb) continue;
            var affect = mb as ITimeAffectable;
            if (affect == null) continue;
            branching |= affect.IsBranching();
        }

        if (branching)
        {
            branchDetection.text = "Branch Detected";
            branchDetection.color = Color.red;
        }
        else
        {
            branchDetection.text = "Timeline Stable";
            branchDetection.color = Color.lightBlue;
        }

        if (hitForwardTimeBlockers > 0)
        {
            InteractAuto(1);
        }
        else if (hitBackwardTimeBlockers > 0)
        {
            InteractAuto(-2);
        }
        else if (player.GetComponent<PlayerController>().Grounded && hitStillTimeBlockers == 0 && !player.GetComponent<PlayerController>().Moving)
        {
            RaycastHit2D[] temp = player.GetComponent<PlayerController>().GroundedCheckLayer();

            foreach (var affect in affectedObjects)
            {
                if (System.Array.IndexOf(temp, affect) > -1) return;
            }

            InteractPlayer();
        }
    }

    private void FixedUpdate()
    {
        fixedRan = true;
    }

    private void LateUpdate()
    {
        if (!fixedRan) return;

        GameObject.Find("zeroWarning").GetComponent<TMP_Text>().alpha = zeroWarning ? 1 : 0;

        zeroWarning = false;
        fixedRan = false;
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

            case TimeBlocker.BlockerType.BACKWARD:
                hitBackwardTimeBlockers += increment;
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
        if ((Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.leftArrowKey.wasPressedThisFrame) && SoundManager.Instance.MusicLowPass.cutoffFrequency == baseLowPass)
        {
            StartCoroutine(SoundCoroutine(0.2f, false));
            manipulating = true;
        }

        if (Keyboard.current.rightArrowKey.isPressed)
        {
            currentValue += Time.unscaledDeltaTime * changeSpeedPlayer;
            manipulating = true;
        }
        else if (Keyboard.current.leftArrowKey.isPressed)
        {
            currentValue -= Time.unscaledDeltaTime * changeSpeedPlayer;
            manipulating = true;
        }
        else
        {
            if (SoundManager.Instance.MusicLowPass.cutoffFrequency == lowPassLimit)
            {
                StartCoroutine(SoundCoroutine(0.2f, true));
                manipulating = false;
            }
        }

        if (currentValue < 0) currentValue = 0;

        foreach (var affect in affectedObjects)
        {
            ((ITimeAffectable)affect).UpdateObject(currentValue, manipulating);
        }

        if (currentValue > GetMaxTime()) currentValue = GetMaxTime();
    }

    private void InteractAuto(int direction)
    {
        currentValue += Time.deltaTime * changeSpeedAuto * direction;

        if (currentValue < 0) currentValue = 0;

        foreach (var affect in affectedObjects)
        {
            ((ITimeAffectable)affect).UpdateObject(currentValue, true);
        }

        if (currentValue > GetMaxTime()) currentValue = GetMaxTime();
    }

    private IEnumerator SoundCoroutine(float duration, bool up)
    {
        float time = 0;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            SoundManager.Instance.MusicLowPass.cutoffFrequency = up ? Mathf.Lerp(lowPassLimit, baseLowPass, time / duration) : Mathf.Lerp(baseLowPass, lowPassLimit, time / duration);
            yield return null;
        }
    }

    public float GetMaxTime()
    {
        float max = 0;
        foreach (var affect in affectedObjects)
        {
            float possibleMax = ((ITimeAffectable)affect).GetMaxTime();

            if (max < possibleMax) max = possibleMax;
        }

        return max;
    }
}