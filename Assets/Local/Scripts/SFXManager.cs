using System;
using System.Collections.Generic;
using UnityEngine;

public class SFXManager : MonoBehaviour
{
    private const string SfxMutedPrefKey = "YetiClimb_SfxMuted";

    public static event Action<bool> OnSfxMuteChanged;

    private static bool? cachedSfxMuted;
    public static bool IsSfxMuted
    {
        get
        {
            if (!cachedSfxMuted.HasValue)
                cachedSfxMuted = PlayerPrefs.GetInt(SfxMutedPrefKey, 0) == 1;
            return cachedSfxMuted.Value;
        }
    }

    private const int PoolSize = 16;
    private const float SilenceThreshold = 0.015f;

    private static SFXManager instance;
    private static bool isQuitting;

    private readonly List<AudioSource> pool = new List<AudioSource>(PoolSize);
    private readonly Dictionary<AudioClip, AudioClip> trimmedCache = new Dictionary<AudioClip, AudioClip>();
    private readonly List<AudioClip> runtimeCreatedClips = new List<AudioClip>();
    private int nextPoolIndex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        isQuitting = false;
        OnSfxMuteChanged = null;
        cachedSfxMuted = null;
    }

    private static SFXManager EnsureInstance()
    {
        if (isQuitting) return null;
        if (instance != null) return instance;

        GameObject go = new GameObject("SFXManager");
        instance = go.AddComponent<SFXManager>();
        DontDestroyOnLoad(go);
        return instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        for (int i = 0; i < PoolSize; i++)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f; // Bắt buộc 2D để không bao giờ bị nhỏ tiếng theo trục Z
            src.priority = 100;
            pool.Add(src);
        }
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    private void OnDestroy()
    {
        foreach (AudioClip clip in runtimeCreatedClips)
        {
            if (clip != null)
                Destroy(clip);
        }
        runtimeCreatedClips.Clear();
        trimmedCache.Clear();

        if (instance == this)
            instance = null;
    }

    /// <summary>
    /// Nạp trước và tự cắt khoảng lặng đầu file ngay lúc khởi tạo Scene (tránh trễ ở lần phát đầu tiên).
    /// </summary>
    public static void Prewarm(AudioClip clip)
    {
        if (clip == null) return;
        SFXManager mgr = EnsureInstance();
        if (mgr != null)
            mgr.GetOrCreateTrimmedClip(clip);
    }

    /// <summary>
    /// Phát SFX 2D tức thì, không phụ thuộc AudioSource trên object gọi và không bị cắt khi object bị Destroy.
    /// </summary>
    public static void Play2D(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || IsSfxMuted) return;
        SFXManager mgr = EnsureInstance();
        if (mgr != null)
            mgr.PlayInternal(clip, volume, pitch);
    }

    private void PlayInternal(AudioClip clip, float volume, float pitch)
    {
        AudioClip playable = GetOrCreateTrimmedClip(clip);
        if (playable == null || pool.Count == 0) return;

        AudioSource src = GetAvailableSource();
        src.Stop();
        src.clip = playable;
        src.volume = Mathf.Clamp01(volume);
        src.pitch = pitch;
        src.timeSamples = 0;
        src.Play();
    }

    private AudioSource GetAvailableSource()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            int idx = (nextPoolIndex + i) % pool.Count;
            if (!pool[idx].isPlaying)
            {
                nextPoolIndex = (idx + 1) % pool.Count;
                return pool[idx];
            }
        }

        AudioSource fallback = pool[nextPoolIndex];
        nextPoolIndex = (nextPoolIndex + 1) % pool.Count;
        return fallback;
    }

    private AudioClip GetOrCreateTrimmedClip(AudioClip original)
    {
        if (original == null) return null;
        if (trimmedCache.TryGetValue(original, out AudioClip cached))
            return cached;

        // Chỉ xử lý cắt khoảng lặng cho SFX ngắn (< 5 giây)
        if (original.length > 5f)
        {
            trimmedCache[original] = original;
            return original;
        }

        if (original.loadType != AudioClipLoadType.DecompressOnLoad)
        {
            Debug.LogWarning(
                $"[SFXManager] File '{original.name}' đang để Load Type = {original.loadType}. " +
                "Hãy chọn file này trong Project -> Inspector -> đổi Load Type thành 'Decompress On Load' để hết trễ và tự cắt khoảng lặng đầu."
            );
            trimmedCache[original] = original;
            return original;
        }

        if (original.loadState != AudioDataLoadState.Loaded)
            original.LoadAudioData();

        if (original.loadState != AudioDataLoadState.Loaded || original.samples <= 0)
        {
            trimmedCache[original] = original;
            return original;
        }

        int totalFrames = original.samples;
        int channels = original.channels;
        float[] data = new float[totalFrames * channels];

        if (!original.GetData(data, 0))
        {
            trimmedCache[original] = original;
            return original;
        }

        int firstAudibleFrame = -1;
        for (int i = 0; i < data.Length; i++)
        {
            if (Mathf.Abs(data[i]) >= SilenceThreshold)
            {
                firstAudibleFrame = i / channels;
                break;
            }
        }

        // Chừa lại 2ms đệm trước sóng âm để tránh tiếng lách tách
        int leadMarginFrames = Mathf.Max(0, original.frequency / 500);
        int trimFrames = firstAudibleFrame > 0 ? Mathf.Max(0, firstAudibleFrame - leadMarginFrames) : 0;

        // Chỉ tạo clip cắt mới nếu phần im lặng ở đầu > 8ms
        if (trimFrames > original.frequency / 125 && trimFrames < totalFrames)
        {
            int newFrameCount = totalFrames - trimFrames;
            float[] trimmedData = new float[newFrameCount * channels];
            Array.Copy(data, trimFrames * channels, trimmedData, 0, trimmedData.Length);

            AudioClip trimmed = AudioClip.Create(
                original.name + "_Trimmed",
                newFrameCount,
                channels,
                original.frequency,
                false
            );
            trimmed.SetData(trimmedData, 0);

            float trimmedMs = (trimFrames / (float)original.frequency) * 1000f;
            Debug.Log($"[SFXManager] Đã cắt {trimmedMs:F0}ms khoảng lặng ở đầu '{original.name}'.");

            runtimeCreatedClips.Add(trimmed);
            trimmedCache[original] = trimmed;
            return trimmed;
        }

        trimmedCache[original] = original;
        return original;
    }

    public static void ToggleSfx()
    {
        SetSfxMuted(!IsSfxMuted);
    }

    public static void SetSfxMuted(bool muted)
    {
        if (IsSfxMuted == muted) return;

        cachedSfxMuted = muted;
        PlayerPrefs.SetInt(SfxMutedPrefKey, muted ? 1 : 0);
        PlayerPrefs.Save();

        if (instance != null)
        {
            foreach (AudioSource src in instance.pool)
            {
                if (src == null) continue;
                src.mute = muted;
                if (muted && src.isPlaying)
                    src.Stop();
            }
        }

        OnSfxMuteChanged?.Invoke(muted);
    }
}



[System.Serializable]
public struct SoundClip
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume;
}