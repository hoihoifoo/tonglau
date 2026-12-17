using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 音效總管。音檔由 tools/gen_audio.py 程式合成，放 Resources/audio/。
/// 兩個 AudioSource：一個播 SFX，一個循環背景音樂。
/// </summary>
public class AudioDirector : MonoBehaviour
{
    public static AudioDirector I { get; private set; }

    private AudioSource _sfx;
    private AudioSource _music;
    private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();

    public bool MusicOn { get; private set; } = true;
    public bool SfxOn { get; private set; } = true;
    public bool HapticsOn { get; private set; } = true;

    public static AudioDirector Ensure(GameObject host)
    {
        if (I != null) return I;

        var go = new GameObject("Audio");
        go.transform.SetParent(host.transform, false);
        var comp = go.AddComponent<AudioDirector>();
        if (I == null) I = comp;   // 保險：Awake 未跑（例如 Editor 非 play mode）都要有值
        return comp;
    }

    void Awake()
    {
        if (I != null && I != this)
        {
            Destroy(gameObject);
            return;
        }
        I = this;

        _sfx = gameObject.AddComponent<AudioSource>();
        _sfx.playOnAwake = false;
        _sfx.spatialBlend = 0f;

        _music = gameObject.AddComponent<AudioSource>();
        _music.playOnAwake = false;
        _music.loop = true;
        _music.volume = 0.28f;
        _music.spatialBlend = 0f;

        EnsureListener();

        Load("click", "audio/sfx_click");
        Load("pour", "audio/sfx_pour");
        Load("coin", "audio/sfx_coin");
        Load("win", "audio/sfx_win");
        Load("fail", "audio/sfx_fail");
        Load("cat", "audio/sfx_cat");   // 貓店長撲上貨架
        Load("shoo", "audio/sfx_shoo"); // 貓被趕走
        Load("music", "audio/mus_loop");

        Debug.Log("[AUDIO] 已載入 " + _clips.Count + " 個音檔");
    }

    private void Load(string key, string path)
    {
        var clip = Resources.Load<AudioClip>(path);
        if (clip == null)
        {
            Debug.LogWarning("[AUDIO] 搵唔到音檔: " + path);
            return;
        }
        _clips[key] = clip;
    }

    /// <summary>
    /// Unity 冇 AudioListener = 完全冇聲。劇本砌出嚟嘅場景唔會有（預設場景嘅相機會有）。
    /// 呢個係最容易漏、又最難察覺嘅 bug。
    /// </summary>
    private void EnsureListener()
    {
        if (UnityEngine.Object.FindFirstObjectByType<AudioListener>() != null) return;

        var cam = Camera.main;
        var host = cam != null ? cam.gameObject : gameObject;
        host.AddComponent<AudioListener>();
        Debug.Log("[AUDIO] 場景冇 AudioListener，已自動加落 " + host.name);
    }

    public void Play(string key, float volume = 1f)
    {
        if (!SfxOn) return;
        if (!_clips.TryGetValue(key, out AudioClip clip) || clip == null) return;
        _sfx.PlayOneShot(clip, Mathf.Clamp01(volume));
    }

    public void ApplySettings(bool music, bool sfx, bool haptics)
    {
        MusicOn = music;
        SfxOn = sfx;
        HapticsOn = haptics;

        if (MusicOn) StartMusic();
        else StopMusic();
    }

    public void SetMusic(bool on)
    {
        MusicOn = on;
        if (on) StartMusic();
        else StopMusic();
    }

    public void SetSfx(bool on)
    {
        SfxOn = on;
    }

    public void SetHaptics(bool on)
    {
        HapticsOn = on;
    }

    private void StartMusic()
    {
        if (!MusicOn || _music == null || _music.isPlaying) return;
        if (!_clips.TryGetValue("music", out AudioClip clip) || clip == null) return;
        _music.clip = clip;
        _music.Play();
    }

    /// <summary>
    /// 第一次用戶觸碰時強制重播背景音樂。
    ///
    /// WebGL／iOS 有 autoplay 限制：AudioContext 未經用戶手勢會處於 suspended，
    /// 開頭嗰次 Play() 會「成功」但冇聲，而且 isPlaying 會係 true，
    /// 所以之後再叫 StartMusic() 都會被擋。解法係解鎖後 Stop + Play 一次。
    /// </summary>
    public void Kick()
    {
        if (!MusicOn || _music == null) return;
        if (!_clips.TryGetValue("music", out AudioClip clip) || clip == null) return;

        _music.Stop();
        _music.clip = clip;
        _music.time = 0f;
        _music.volume = 0.28f;
        _music.Play();
        Debug.Log("[AUDIO] 背景音樂已啟動 len=" + clip.length);
    }

    /// <summary>音樂而家係唔係真係出緊聲（WebGL 開頭會係 false）。</summary>
    public bool MusicPlaying => _music != null && _music.isPlaying;

    private void StopMusic()
    {
        if (_music != null) _music.Stop();
    }

    /// <summary>輕微震動。Android 用 Handheld，其他平台唔做。</summary>
    public void Vibrate()
    {
        if (!HapticsOn) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }
}
