using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MusicManager : MonoBehaviour
{
    private const string MusicMutedPrefKey = "YetiClimb_MusicMuted";

    public static MusicManager Instance { get; private set; }
    public static event Action<bool> OnMusicMuteChanged;

    private static bool? cachedMuted;
    public static bool IsMusicMuted
    {
        get
        {
            if (!cachedMuted.HasValue)
                cachedMuted = PlayerPrefs.GetInt(MusicMutedPrefKey, 0) == 1;
            return cachedMuted.Value;
        }
    }

    [Header("Scene Build Indices")]
    public int mainMenuSceneIndex = 0;
    public int gameplaySceneIndex = 1;

    [Header("Music Clips")]
    public AudioClip mainMenuMusic;
    [Range(0f, 1f)] public float mainMenuVolume = 0.6f;

    public AudioClip gameplayMusic;
    [Range(0f, 1f)] public float gameplayVolume = 0.55f;

    [Header("Transition")]
    [Tooltip("Thời gian chuyển mượt (giây) giữa 2 bản nhạc.")]
    [Min(0f)] public float fadeDuration = 0.4f;
    [Tooltip("Tắt: bấm Restart nhạc Gameplay vẫn chạy liền mạch. Bật: phát lại nhạc từ đầu khi Restart.")]
    public bool restartTrackOnSceneReload = false;

    private AudioSource musicSource;
    private Coroutine fadeCoroutine;
    private float currentTargetVolume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        OnMusicMuteChanged = null;
        cachedMuted = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource = GetComponent<AudioSource>();
        if (musicSource == null)
            musicSource = gameObject.AddComponent<AudioSource>();

        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.priority = 200; // Nhường ưu tiên cho SFX
        musicSource.mute = IsMusicMuted;
    }

    private void OnEnable()
    {
        if (Instance == this)
            SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Start()
    {
        if (Instance == this)
            PlayMusicForScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnValidate()
    {
        if (musicSource == null || !Application.isPlaying) return;

        int activeIndex = SceneManager.GetActiveScene().buildIndex;
        if (activeIndex == mainMenuSceneIndex)
            currentTargetVolume = mainMenuVolume;
        else if (activeIndex == gameplaySceneIndex)
            currentTargetVolume = gameplayVolume;

        if (fadeCoroutine == null)
            musicSource.volume = currentTargetVolume;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayMusicForScene(scene.buildIndex);
    }

    public void PlayMusicForScene(int buildIndex)
    {
        AudioClip targetClip = null;
        float targetVolume = 0.5f;

        if (buildIndex == mainMenuSceneIndex)
        {
            targetClip = mainMenuMusic;
            targetVolume = mainMenuVolume;
        }
        else if (buildIndex == gameplaySceneIndex)
        {
            targetClip = gameplayMusic;
            targetVolume = gameplayVolume;
        }

        if (targetClip == null) return;

        // Tránh giật nhạc nếu đang phát đúng bài đó (ví dụ lúc Restart Gameplay)
        if (musicSource.clip == targetClip && musicSource.isPlaying && !restartTrackOnSceneReload)
        {
            currentTargetVolume = targetVolume;
            musicSource.volume = targetVolume;
            return;
        }

        SwitchTrack(targetClip, targetVolume);
    }

    private void SwitchTrack(AudioClip nextClip, float targetVolume)
    {
        currentTargetVolume = targetVolume;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        if (fadeDuration <= 0.01f || !musicSource.isPlaying)
        {
            musicSource.clip = nextClip;
            musicSource.volume = targetVolume;
            musicSource.time = 0f;
            musicSource.Play();
            return;
        }

        fadeCoroutine = StartCoroutine(FadeSwitchRoutine(nextClip, targetVolume));
    }

    private IEnumerator FadeSwitchRoutine(AudioClip nextClip, float targetVolume)
    {
        float halfFade = fadeDuration * 0.5f;
        float startVolume = musicSource.volume;

        for (float t = 0f; t < halfFade; t += Time.unscaledDeltaTime)
        {
            musicSource.volume = Mathf.Lerp(startVolume, 0f, t / halfFade);
            yield return null;
        }

        musicSource.volume = 0f;
        musicSource.clip = nextClip;
        musicSource.time = 0f;
        musicSource.Play();

        for (float t = 0f; t < halfFade; t += Time.unscaledDeltaTime)
        {
            musicSource.volume = Mathf.Lerp(0f, targetVolume, t / halfFade);
            yield return null;
        }

        musicSource.volume = targetVolume;
        fadeCoroutine = null;
    }

    public static void ToggleMusic()
    {
        SetMusicMuted(!IsMusicMuted);
    }

    public static void SetMusicMuted(bool muted)
    {
        if (IsMusicMuted == muted) return;

        cachedMuted = muted;
        PlayerPrefs.SetInt(MusicMutedPrefKey, muted ? 1 : 0);
        PlayerPrefs.Save();

        if (Instance != null && Instance.musicSource != null)
            Instance.musicSource.mute = muted;

        OnMusicMuteChanged?.Invoke(muted);
    }
}