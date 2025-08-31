using Generic;
using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;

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

    private AudioSource _musicSource;
    public AudioLowPassFilter _musicLowPass;
    private List<SoundManagerHelper> _sfxSources = new List<SoundManagerHelper>();
    private List<SoundManagerHelper> _toBeContinued = new List<SoundManagerHelper>();
    private List<SoundManagerHelper> _onContinue = new List<SoundManagerHelper>();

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

    public void PlaySFXClip(AudioClip clip, Transform transform, float volume, float pitch, bool loop = false, float specialBlend = 0.0f, bool reset = true)
    {
        if (clip == null) return;

        if (!_sfxMapping.ContainsKey(clip))
        {
            for (int i = 0; i < _sfxSources.Count; ++i)
            {
                if (!_sfxSources[i].IsUsed)
                {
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

        if (!_toBeContinued.Contains(_sfxMapping[clip]))
            _toBeContinued.Add(_sfxMapping[clip]);

        if (!_onContinue.Contains(_sfxMapping[clip]))
            _onContinue.Add(_sfxMapping[clip]);
    }

    public void PlaySFXClip(AudioClip clip, Transform transform)
    {
        PlaySFXClip(clip, transform, 1f, 1f);
    }

    public void PlaySFXClip(AudioClip clip)
    {
        PlaySFXClip(clip, transform, 1f, 1f);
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
        for (int i = 0; i < _onContinue.Count; ++i)
        {
            if (_toBeContinued.Contains(_onContinue[i]))
            {
                _onContinue[i].IsUsed = true;
                _toBeContinued.Remove(_onContinue[i]);
            }
            else
            {
                _onContinue[i].StopSound();
                _sfxMapping.Remove(_onContinue[i].Clip);
                _onContinue.RemoveAt(i);
                --i;
            }
        }
    }
}