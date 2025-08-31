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

    [Header("Clock Hands")]
    [SerializeField] private Image hourHand;

    [SerializeField] private Image minuteHand;
    [SerializeField] private int hourHandMaxRotations = 100;

    [Header("Overflow Effects")]
    [SerializeField] private Light2D overflowLight;

    [SerializeField] private ParticleSystem overflowParticles;
    [SerializeField] private float overflowThreshold = 0.9f;
    [SerializeField] private float overflowLightMaxIntensity = 0.5f;
    [SerializeField] private float overflowParticleMaxEmission = 20f;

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

        if (overflowParticles != null)
        {
            var mainModule = overflowParticles.main;
            mainModule.startColor = outlineColor;
        }
    }

    private void Start()
    {
        var slider = FindAnyObjectByType<SliderScript>();
        if (slider != null)
        {
            var sliderScript = slider.GetComponent<SliderScript>().currentValue;
            sliderScript.currentValue
        }
    }

    public void UpdateObject(float time)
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

        fillOutline.fillAmount = clampedTime;

        hourHand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -clampedTime * 360f * hourHandMaxRotations);
        minuteHand.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -clampedTime * 360f * hourHandMaxRotations * 60);

        if (time > overflowThreshold)
        {
            float overflowAmount = time - overflowThreshold;
            overflowAmount = Mathf.Clamp(overflowAmount, 0f, 2f) / 2f;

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
    }
}