using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class SoundManagerHelper : MonoBehaviour
{
    public bool IsUsed = false;
    public Transform Target;
    public AudioClip Clip;
    public float Volume = 1.0f;
    public float Pitch = 1.0f;
    public bool PlayOnStart = false;
    public bool Loop = false;
    public float SpatialBlend = 0.0f;

    public bool IsPlaying
    {
        get
        {
            if (audioSource)
            {
                return audioSource.isPlaying;
            }
            return false;
        }
    }

    private AudioSource audioSource;

    private void Start()
    {
        audioSource = transform.AddComponent<AudioSource>();
        audioSource.clip = Clip;
        audioSource.volume = Volume;
        audioSource.pitch = Pitch;
        audioSource.loop = Loop;
        audioSource.spatialBlend = SpatialBlend;
        audioSource.playOnAwake = PlayOnStart;
        DontDestroyOnLoad(gameObject);
    }

    public void PlaySound()
    {
        if (audioSource != null && Clip != null)
        {
            StopAllCoroutines();
            IsUsed = true;
            audioSource.Play();
            if (!Loop)
                StartCoroutine(SetUnused(audioSource.clip.length));
        }
    }

    private IEnumerator SetUnused(float time)
    {
        yield return new WaitForSeconds(time);
        IsUsed = false;
    }

    public void PauseSound()
    {
        if (audioSource != null && audioSource.isPlaying)
        {
            StopAllCoroutines();
            audioSource.Pause();
        }
    }

    public void StopSound()
    {
        if (audioSource != null && audioSource.isPlaying)
        {
            StopAllCoroutines();
            audioSource.Stop();
            IsUsed = false;
        }
    }

    public void ResetSound()
    {
        if (audioSource != null)
        {
            StopAllCoroutines();
            audioSource.Stop();
            audioSource.time = 0f;
        }
    }

    public void Destroy()
    {
        Destroy(gameObject);
    }

    private void Update()
    {
        if (Target != null)
        {
            transform.position = Target.position;
        }

        if (audioSource != null)
        {
            audioSource.clip = Clip;
            audioSource.volume = Volume;
            audioSource.pitch = Pitch;
            audioSource.loop = Loop;
            audioSource.spatialBlend = SpatialBlend;
            audioSource.playOnAwake = PlayOnStart;
        }
    }
}