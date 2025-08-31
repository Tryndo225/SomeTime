using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public class TimeVisualizer : MonoBehaviour, ITimeAffectable
{
    [Header("Outline and Fill")]
    [SerializeField] private Image outline;

    [SerializeField] private Color outlineColor;
    [SerializeField] private Image fillOutline;
    [SerializeField] private Color fillOutlineColor;
    [SerializeField] private Image fillOutlineOutline;

    [Header("Clock Hands")]
    [SerializeField] private Color outlineHandsColor;

    [SerializeField] private Image dot;

    [SerializeField] private Image dotOutline;
    [SerializeField] private Image hourHand;

    [SerializeField] private Image hourHandOutline;

    [SerializeField] private Image minuteHand;
    [SerializeField] private Image minuteHandOutline;
    [SerializeField] private int hourHandMaxRotations = 100;

    [Header("Overflow Effects")]
    [SerializeField] private Light2D overflowLight;

    [SerializeField] private ParticleSystem overflowParticles;
    [SerializeField] private float overflowThreshold = 0.9f;
    [SerializeField] private float maxOverflow = 5f;
    [SerializeField] private float overflowLightMaxIntensity = 0.5f;
    [SerializeField] private float overflowParticleMaxEmission = 20f;

    [Header("Debug")]
    [SerializeField] private bool updateInEditor = false;

    [SerializeField] private float debugTime = 0.5f;

    public float GetMaxTime() => 1f;

    private void OnValidate()
    {
        if (outline != null)
            outline.color = outlineColor;
        if (fillOutline != null)
            fillOutline.color = fillOutlineColor;
        if (overflowLight != null)
            overflowLight.color = fillOutlineColor;
        if (minuteHand != null)
            minuteHand.color = fillOutlineColor;
        if (hourHand != null)
            hourHand.color = fillOutlineColor;
        if (dot != null)
            dot.color = fillOutlineColor;
        if (dotOutline != null)
            dotOutline.color = outlineHandsColor;
        if (minuteHandOutline != null)
            minuteHandOutline.color = outlineHandsColor;
        if (hourHandOutline != null)
            hourHandOutline.color = outlineHandsColor;
        if (fillOutlineOutline != null)
            fillOutlineOutline.color = outlineHandsColor;

        if (overflowParticles != null)
        {
            var mainModule = overflowParticles.main;
            mainModule.startColor = outlineColor;
        }

        if (updateInEditor)
            UpdateObject(debugTime);
    }

    private void Start()
    {
        var slider = FindAnyObjectByType<SliderScript>();
        if (slider != null)
        {
            var currentTime = slider.GetComponent<SliderScript>().currentValue;
            UpdateObject(currentTime);
        }
    }

    public void UpdateObject(float time, bool changedTimeBool = false)
    {
        outline.color = outlineColor;
        fillOutline.color = fillOutlineColor;
        float clampedTime = Mathf.Clamp01(time);

        float R = Mathf.Lerp(outlineColor.r, fillOutlineColor.r, clampedTime);
        float G = Mathf.Lerp(outlineColor.g, fillOutlineColor.g, clampedTime);
        float B = Mathf.Lerp(outlineColor.b, fillOutlineColor.b, clampedTime);

        Color lerpedColor = new Color(R, G, B);

        overflowLight.color = lerpedColor;
        var mainModule = overflowParticles.main;
        mainModule.startColor = lerpedColor;

        hourHand.color = lerpedColor;
        minuteHand.color = lerpedColor;
        dot.color = lerpedColor;

        fillOutline.fillAmount = clampedTime;

        hourHand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -clampedTime * 360f * hourHandMaxRotations);
        hourHandOutline.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -clampedTime * 360f * hourHandMaxRotations);
        minuteHand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -clampedTime * 360f * hourHandMaxRotations * 2);
        minuteHandOutline.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -clampedTime * 360f * hourHandMaxRotations * 2);

        if (time > overflowThreshold)
        {
            float overflowAmount = time - overflowThreshold;
            overflowAmount = Mathf.Clamp(overflowAmount, 0f, maxOverflow) / maxOverflow;

            overflowLight.intensity = overflowAmount * overflowLightMaxIntensity;

            var emissionModule = overflowParticles.emission;
            emissionModule.rateOverTime = overflowAmount * overflowParticleMaxEmission;

            if (!overflowParticles.isPlaying)
                overflowParticles.Play();
        }
        else
        {
            overflowLight.intensity = 0f;

            var emissionModule = overflowParticles.emission;
            emissionModule.rateOverTime = 0f;

            if (overflowParticles.isPlaying)
                overflowParticles.Stop();
        }

        return;
    }
}