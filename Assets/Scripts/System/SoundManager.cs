using UnityEngine;
using UnityEngine.Serialization;

public class SoundManager : MonoBehaviour
{
    private static SoundManager _currentInstance;
    private const string SoundManagerObjectName = "SoundManager";
    private const string BgmResourcePath = "Audio/Bgm";
    private const string TitleBgmResourcePath = "Audio/TitleBgm";
    private const string StageSelectBgmResourcePath = "Audio/StageSelectBgm";
    private const string CorrectResourcePath = "Audio/Correct";
    private const string MissResourcePath = "Audio/Miss";
    private const string ClearResourcePath = "Audio/Clear";
    private const string GameOverResourcePath = "Audio/GameOver";
    private const float SemitonesPerOctave = 12f;
    private const float SemitonesPerCorrectPitchStep = 0.5f;
    private const int MaxCorrectPitchSteps = (int)(SemitonesPerOctave / SemitonesPerCorrectPitchStep);

    [SerializeField, FormerlySerializedAs("bgmSource")]
    private AudioSource _bgmSource;

    [SerializeField, FormerlySerializedAs("seSource")]
    private AudioSource _seSource;

    [SerializeField, FormerlySerializedAs("bgmClip")]
    private AudioClip _bgmClip;

    [SerializeField]
    private AudioClip _titleBgmClip;

    [SerializeField]
    private AudioClip _stageSelectBgmClip;

    [SerializeField, FormerlySerializedAs("correctClip")]
    private AudioClip _correctClip;

    [SerializeField, FormerlySerializedAs("missClip")]
    private AudioClip _missClip;

    [SerializeField, FormerlySerializedAs("clearClip")]
    private AudioClip _clearClip;

    [SerializeField, FormerlySerializedAs("gameOverClip")]
    private AudioClip _gameOverClip;

    private readonly AudioSource[] _pitchedCorrectSources = new AudioSource[MaxCorrectPitchSteps];
    private bool _isBgmOn = true;
    private bool _isSeOn = true;
    private float _bgmVolume = 1f;
    private float _seVolume = 1f;

    public static SoundManager Instance => _currentInstance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _currentInstance = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        EnsureInstance();
    }

    public static SoundManager EnsureInstance()
    {
        if (_currentInstance != null)
        {
            return _currentInstance;
        }

        GameObject soundManagerObject = new GameObject(SoundManagerObjectName);
        return soundManagerObject.AddComponent<SoundManager>();
    }

    private void Awake()
    {
        if (_currentInstance != null && _currentInstance != this)
        {
            Destroy(gameObject);
            return;
        }

        _currentInstance = this;
        DontDestroyOnLoad(gameObject);
        EnsureAudioSources();
        LoadResourceFallbackClips();
        _isBgmOn = SaveService.GetBgmOn();
        _isSeOn = SaveService.GetSeOn();
        _bgmVolume = SaveService.GetBgmVolume();
        _seVolume = SaveService.GetSeVolume();
        ApplyBgmSettings();
        ApplySeSettings();
    }

    private void EnsureAudioSources()
    {
        if (_bgmSource == null)
        {
            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
        }

        _bgmSource.spatialBlend = 0f;

        if (_seSource == null)
        {
            _seSource = gameObject.AddComponent<AudioSource>();
            _seSource.playOnAwake = false;
        }

        _seSource.spatialBlend = 0f;
    }

    private void LoadResourceFallbackClips()
    {
        _bgmClip ??= Resources.Load<AudioClip>(BgmResourcePath);
        _titleBgmClip ??= Resources.Load<AudioClip>(TitleBgmResourcePath);
        _stageSelectBgmClip ??= Resources.Load<AudioClip>(StageSelectBgmResourcePath);
        _correctClip ??= Resources.Load<AudioClip>(CorrectResourcePath);
        _missClip ??= Resources.Load<AudioClip>(MissResourcePath);
        _clearClip ??= Resources.Load<AudioClip>(ClearResourcePath);
        _gameOverClip ??= Resources.Load<AudioClip>(GameOverResourcePath);

        LoadSeAudioData();
    }

    private void LoadSeAudioData()
    {
        LoadAudioDataIfNeeded(_correctClip);
        LoadAudioDataIfNeeded(_missClip);
        LoadAudioDataIfNeeded(_clearClip);
        LoadAudioDataIfNeeded(_gameOverClip);
    }

    private static void LoadAudioDataIfNeeded(AudioClip clip)
    {
        if (clip != null && clip.loadState == AudioDataLoadState.Unloaded)
        {
            clip.LoadAudioData();
        }
    }

    private void OnDestroy()
    {
        if (_currentInstance == this)
        {
            _currentInstance = null;
        }
    }

    public void SetBgmEnabled(bool isOn)
    {
        _isBgmOn = isOn;
        ApplyBgmSettings();
    }

    public void SetBgmVolume(float volume)
    {
        _bgmVolume = Mathf.Clamp01(volume);
        ApplyBgmSettings();
    }

    private void ApplyBgmSettings()
    {
        if (_bgmSource != null)
        {
            _bgmSource.mute = !_isBgmOn;
            _bgmSource.volume = _bgmVolume;
        }
    }

    public void SetSeEnabled(bool isOn)
    {
        _isSeOn = isOn;
        ApplySeSettings();
    }

    public void SetSeVolume(float volume)
    {
        _seVolume = Mathf.Clamp01(volume);
        ApplySeSettings();
    }

    private void ApplySeSettings()
    {
        ApplySeSettings(_seSource);
        foreach (AudioSource source in _pitchedCorrectSources)
        {
            ApplySeSettings(source);
        }
    }

    private void ApplySeSettings(AudioSource source)
    {
        if (source != null)
        {
            source.mute = !_isSeOn;
            source.volume = _seVolume;
        }
    }

    public void PlayBgm()
    {
        PlayBgmClip(_bgmClip);
    }

    public void PlayTitleBgm()
    {
        PlayBgmClip(_titleBgmClip);
    }

    public void PlayStageSelectBgm()
    {
        PlayBgmClip(_stageSelectBgmClip);
    }

    private void PlayBgmClip(AudioClip clip)
    {
        if (_bgmSource == null || clip == null)
        {
            return;
        }

        if (_bgmSource.clip == clip && _bgmSource.isPlaying)
        {
            return;
        }

        _bgmSource.clip = clip;
        _bgmSource.loop = true;
        ApplyBgmSettings();
        _bgmSource.Play();
    }

    public void StopBgm()
    {
        if (_bgmSource != null)
        {
            _bgmSource.Stop();
        }
    }

    public void PlayCorrect(int comboCount = 0)
    {
        int pitchSteps = Mathf.Clamp(comboCount / ScoreState.ComboBonusInterval, 0, MaxCorrectPitchSteps);
        PlaySe(_correctClip, pitchSteps);
    }

    public void PlayMiss()
    {
        PlaySe(_missClip);
    }

    public void PlayClear()
    {
        PlaySe(_clearClip);
    }

    public void PlayGameOver()
    {
        StopBgm();
        PlaySe(_gameOverClip);
    }

    private void PlaySe(AudioClip clip, int pitchSteps = 0)
    {
        if (!_isSeOn || _seSource == null || clip == null)
        {
            return;
        }

        LoadAudioDataIfNeeded(clip);
        AudioSource source = pitchSteps == 0 ? _seSource : GetPitchedCorrectSource(pitchSteps);
        source.PlayOneShot(clip);
    }

    private AudioSource GetPitchedCorrectSource(int pitchSteps)
    {
        // A fixed source per pitch keeps an earlier bell's tail from changing pitch mid-playback.
        AudioSource source = _pitchedCorrectSources[pitchSteps - 1];
        if (source == null)
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = _seSource.outputAudioMixerGroup;
            source.ignoreListenerPause = _seSource.ignoreListenerPause;
            float semitones = pitchSteps * SemitonesPerCorrectPitchStep;
            source.pitch = _seSource.pitch * Mathf.Pow(2f, semitones / SemitonesPerOctave);
            ApplySeSettings(source);
            _pitchedCorrectSources[pitchSteps - 1] = source;
        }

        return source;
    }
}
