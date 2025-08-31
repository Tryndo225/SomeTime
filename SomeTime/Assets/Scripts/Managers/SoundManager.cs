using Generic;
using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;
using UnityEditor.ShaderGraph.Internal;
using UnityEngine.Rendering;

public class SoundManager : Singleton<SoundManager>
{
    [Header("Audio Settings")]
    [Tooltip("Volume for background music (0.0 to 1.0)")]
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;

    [Tooltip("Volume for sound effects (0.0 to 1.0)")]
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.5f;

    [Tooltip("Audio Mixer Group for background music")]
    [SerializeField] private AudioMixerGroup musicMixerGroup;

    [Tooltip("Audio Mixer Group for sound effects")]
    [SerializeField] private AudioMixerGroup sfxMixerGroup;

    [SerializeField] private float continueThreshold = 0.1f;

    private AudioSource _musicSource;
    private AudioLowPassFilter _musicLowPass;

    private Dictionary<AudioClip, float> _toBeContinued = new Dictionary<AudioClip, float>();

    private List<AudioClip> _toBeRemoved = new List<AudioClip>();

    private List<AudioClip> _keys;

    private List<SoundManagerHelper> _sfxSources = new List<SoundManagerHelper>();
    private Dictionary<AudioClip, SoundManagerHelper> _sfxMapping = new Dictionary<AudioClip, SoundManagerHelper>();

    private Camera _camera;

    public AudioLowPassFilter MusicLowPass => _musicLowPass;

    // Singleton pattern to ensure only one instance of SoundManager exists
    protected override void Awake()
    {
        base.Awake();

        _musicSource = gameObject.AddComponent<AudioSource>();
        _musicSource.loop = true;
        _musicSource.volume = musicVolume;
        _musicSource.outputAudioMixerGroup = musicMixerGroup;

        _musicLowPass = gameObject.AddComponent<AudioLowPassFilter>();
        _musicLowPass.cutoffFrequency = 22000f;
        _musicLowPass.lowpassResonanceQ = 1f;
    }

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null) return;
        if (_musicSource.clip != clip)
        {
            _musicSource.clip = clip;
            _musicSource.Play();
        }
        else if (!_musicSource.isPlaying)
        {
            _musicSource.Play();
        }
    }

    public void StopMusic()
    {
        if (_musicSource.isPlaying)
        {
            _musicSource.Stop();
        }
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = volume;
        _musicSource.volume = musicVolume;
    }

    private void SetUpHelper(SoundManagerHelper helper, AudioClip clip, Transform transform, float volume, float pitch, bool loop, float specialBlend)
    {
        helper.IsUsed = true;
        helper.Target = transform;
        helper.Clip = clip;
        helper.Volume = volume;
        helper.Pitch = pitch;
        helper.SpatialBlend = specialBlend;
        helper.Loop = loop;
    }

    public void PlaySFXClip(AudioClip clip, Transform transform, float volume = 1f, float pitch = 1f, bool loop = false, float specialBlend = 0.0f, bool reset = true)
    {
        if (clip == null) return;

        if (!_sfxMapping.ContainsKey(clip))
        {
            for (int i = 0; i < _sfxSources.Count; ++i)
            {
                if (!_sfxSources[i].IsUsed)
                {
                    _sfxMapping.Remove(_sfxSources[i].Clip);
                    SetUpHelper(_sfxSources[i], clip, transform, volume * sfxVolume, pitch, loop, specialBlend);
                    _sfxMapping[clip] = _sfxSources[i];
                    _sfxSources[i].PlaySound();
                    return;
                }
            }

            SoundManagerHelper helper = new GameObject("SFXHelper").AddComponent<SoundManagerHelper>();
            SetUpHelper(helper, clip, transform, volume * sfxVolume, pitch, loop, specialBlend);
            _sfxSources.Add(helper);
            _sfxMapping[clip] = helper;
        }
        else
        {
            if (_sfxMapping[clip].IsPlaying)
            {
                if (reset)
                {
                    _sfxMapping[clip].ResetSound();
                    _sfxMapping[clip].PlaySound();
                }
            }
            else
            {
                _sfxMapping[clip].PlaySound();
            }
        }
    }

    public void ContinueSFXClip(AudioClip clip)
    {
        PlaySFXClip(clip, transform, 1f, 1f, true, 0.0f, false);

        _toBeContinued[clip] = continueThreshold;
    }

    public void ContinueSFXClip(AudioClip clip, float volume)
    {
        PlaySFXClip(clip, transform, volume, 1f, true, 0.0f, false);

        _toBeContinued[clip] = continueThreshold;
    }

    public void PlaySFXClip(AudioClip clip, float volume)
    {
        PlaySFXClip(clip, transform, volume);
    }

    public void PlaySFXClip(AudioClip clip, Transform transform)
    {
        PlaySFXClip(clip, transform);
    }

    public void PlaySFXClip(AudioClip clip)
    {
        PlaySFXClip(clip, transform);
    }

    public void PauseSFXClip(AudioClip clip)
    {
        if (clip == null) return;

        if (_sfxMapping.ContainsKey(clip) && _sfxMapping[clip] != null)
        {
            _sfxMapping[clip].PauseSound();
        }
    }

    public void ResetSFXClip(AudioClip clip)
    {
        if (clip == null) return;

        if (_sfxMapping.ContainsKey(clip) && _sfxMapping[clip] != null)
        {
            _sfxMapping[clip].ResetSound();
        }
    }

    public void StopSFXClip(AudioClip clip)
    {
        if (clip == null) return;
        if (_sfxMapping.ContainsKey(clip) && _sfxMapping[clip] != null)
        {
            _sfxMapping[clip].StopSound();
            _sfxMapping.Remove(clip);
        }
    }

    public void SetSFXVolume(float volume)
    {
        sfxVolume = volume;
    }

    public void Update()
    {
        if (_camera == null)
        {
            _camera = Camera.main;
        }
        if (_camera != null)
        {
            transform.position = _camera.transform.position;
        }

        foreach (var helper in _sfxSources)
        {
            helper.transform.position = transform.position;
        }

        _toBeRemoved.Clear();

        _keys = new List<AudioClip>(_toBeContinued.Keys);

        foreach (var clip in _keys)
        {
            if (_toBeContinued[clip] - Time.deltaTime > 0)
            {
                _toBeContinued[clip] -= Time.deltaTime;
            }
            else
            {
                _sfxMapping[clip].StopSound();
                _toBeRemoved.Add(clip);
            }
        }

        foreach (var clip in _toBeRemoved)
        {
            _toBeContinued.Remove(clip);
        }
    }
}