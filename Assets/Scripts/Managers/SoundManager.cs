using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    [Header("--- Audio Sources ---")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("--- Weapon Sound Clips ---")]
    [Tooltip("Finger UP hone par knife shoot ka sound clip")]
    [SerializeField] private AudioClip knifeShootSound;

    [Tooltip("Knife spawn hote waqt ka halka swoosh/click sound (Optional)")]
    [SerializeField] private AudioClip knifeSpawnSound;

    [Tooltip("Knife dushman/obstacle se takrane ka Hit sound")]
    [SerializeField] private AudioClip knifeHitSound;
    [Tooltip("Zombie marne par bhaari 'thud' (hit ke upar layer - kill ka wazan)")]
    [SerializeField] private AudioClip[] killImpactSounds;

    [Header("--- UI & Game Sound Clips ---")]
    [SerializeField] private AudioClip buttonClickSound;
    [SerializeField] private AudioClip levelWinSound;
    [SerializeField] private AudioClip levelFailSound;
    [SerializeField] private AudioClip coinSound;
    [SerializeField] private AudioClip panelOpenSound;
    [SerializeField] private AudioClip waveStartSound;
    [SerializeField] private AudioClip finalWaveSound;
    [Tooltip("Wave khatam: inaam wali chime")]
    [SerializeField] private AudioClip waveClearedSound;
    [Tooltip("Jeet par doosri tah (coins ginti wali jingle)")]
    [SerializeField] private AudioClip levelWinLayer;
    [SerializeField] private AudioClip unlockSound;

    [Header("--- Music & Ambience ---")]
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip gameplayMusic;
    [SerializeField] private AudioClip bossMusic;
    [SerializeField] private float musicFadeTime = 0.8f;
    [Tooltip("Hamesha chalne wala mahaul (baarish) - music ke neeche")]
    [SerializeField] private AudioSource ambienceSource;
    [SerializeField] private AudioClip ambienceClip;
    [Range(0f, 1f)][SerializeField] private float ambienceVolume = 0.22f;
    private float rainLevel = 1f;   // level ki baarish (0 = sookha level, awaaz band)
    private Tween ambienceFade;

    /// <summary>
    /// Baarish ki awaaz level ki baarish ke hisaab se. Pehle har level mein poori chalti thi - phone ke
    /// speaker par "aag ki chatakh" jaisi lagti thi aur kabhi band nahi hoti thi.
    /// </summary>
    public void SetRainAmbience(float amount)
    {
        rainLevel = Mathf.Clamp01(amount * 0.8f);
        if (ambienceSource == null || ambienceClip == null) return;
        float target = ambienceVolume * musicVolume * rainLevel;
        ambienceFade?.Kill();
        if (target > 0.001f && !ambienceSource.isPlaying) { ambienceSource.volume = 0f; ambienceSource.Play(); }
        ambienceFade = DOTween.To(() => ambienceSource.volume, v => ambienceSource.volume = v, target, 1.2f).SetUpdate(true)
            .OnComplete(() => { if (target <= 0.001f && ambienceSource != null) ambienceSource.Stop(); });
    }

    [Header("--- Audio Settings ---")]
    [Range(0f, 1f)] public float sfxVolume = 1f;
    [Range(0f, 1f)] public float musicVolume = 0.6f;
    public bool isSfxMuted = false;
    public bool isMusicMuted = false;

    [Tooltip("Ek hi sound group ko is se jaldi dobara na bajaye (spam control)")]
    [SerializeField] private float sameSoundMinGap = 0.045f;

    private readonly Dictionary<int, float> lastPlayTime = new Dictionary<int, float>();
    private Tween musicFade;

    private void Awake()
    {
        // 1. DontDestroyOnLoad Singleton Pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeAudioSources();
            LoadAudioSettings();
            StartAmbience();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializeAudioSources()
    {
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
        }
    }

    #region Specific Game Audio Triggers

    /// <summary>
    /// Finger UP hone par call hoga: Knife Shoot Sound
    /// </summary>
    public void PlayShootSound()
    {
        PlaySFX(knifeShootSound, 0.95f, 1.05f); // Pitch variation for game feel
    }

    /// <summary>
    /// Knife create hote waqt ka sound
    /// </summary>
    public void PlaySpawnSound()
    {
        PlaySFX(knifeSpawnSound, 0.9f, 1.15f, 0.5f);
    }

    private AudioSource spawnSource;
    private float nextSpawnSoundTime;

    /// <summary>
    /// Weapon draw hote hi uski apni awaaz. index = formation mein kaunsa weapon (pitch thoda thoda upar - build-up feel).
    /// Alag AudioSource taake hit/throw sounds ka pitch na badle.
    /// </summary>
    public void PlayWeaponSpawn(AudioClip[] clips, int index, float basePitch, float volume, AudioClip[] firstClips = null)
    {
        if (isSfxMuted) return;
        // Pehla weapon: talwar nikalne jaisa 'shing' (poora), baaki: chhoti metallic clicks jo pitch mein charhti hain
        bool first = index == 0 && firstClips != null && firstClips.Length > 0;
        AudioClip[] pool = first ? firstClips : clips;
        AudioClip clip = pool != null && pool.Length > 0 ? pool[Random.Range(0, pool.Length)] : knifeSpawnSound;
        if (clip == null) return;
        if (Time.unscaledTime < nextSpawnSoundTime) return; // tez swipe mein ek frame ke 10 weapons = 1 awaaz
        nextSpawnSoundTime = Time.unscaledTime + 0.035f;

        if (spawnSource == null)
        {
            spawnSource = gameObject.AddComponent<AudioSource>();
            spawnSource.playOnAwake = false;
            spawnSource.spatialBlend = 0f;
        }
        if (first)
        {
            spawnSource.pitch = basePitch * Random.Range(0.97f, 1.03f);
            spawnSource.PlayOneShot(clip, sfxVolume * Mathf.Min(1f, volume * 1.3f));
            return;
        }
        spawnSource.pitch = basePitch * (1f + Mathf.Min(index, 12) * 0.045f) * Random.Range(0.98f, 1.02f);
        spawnSource.PlayOneShot(clip, sfxVolume * volume);
    }

    /// <summary>
    /// Knife impact / hit sound
    /// </summary>
    public void PlayHitSound()
    {
        PlaySFX(knifeHitSound, 0.9f, 1.1f);
    }

    /// <summary> Kill par bhaari thud (bohat saare ek saath maren to bhi ek) </summary>
    public void PlayKillImpact()
    {
        PlayRandomSFX(killImpactSounds, 0.85f, 1.05f, 0.75f);
        PlayLayer(killCrunchSounds, 0.9f, 1.05f, 0.7f);
    }

    [Header("--- ASMR Impact Layers ---")]
    [Tooltip("Har zombie hit par maans ki geeli thump (weapon ki apni awaaz ke neeche)")]
    [SerializeField] private AudioClip[] fleshHitSounds;
    [Tooltip("Blade (knife/axe/kunai) jism mein ghuse: 'thunk'")]
    [SerializeField] private AudioClip[] bladeStabSounds;
    [Tooltip("Maut par haddi tootne jaisi bhaari crunch")]
    [SerializeField] private AudioClip[] killCrunchSounds;
    [Tooltip("Sar par laga (HEADSHOT)")]
    [SerializeField] private AudioClip[] headshotSounds;
    [Tooltip("Ungli uthate hi weapons ki hawa cheerti whoosh")]
    [SerializeField] private AudioClip[] throwWhooshSounds;
    [Tooltip("Bara combo par announcer")]
    [SerializeField] private AudioClip comboCallout;

    private AudioSource layerSource;
    private float nextFlesh, nextStab, nextCallout;

    /// <summary> Doosra source: ek saath kai tah (layers) - ek doosre ka pitch nahi badalte </summary>
    private void PlayLayer(AudioClip[] clips, float minPitch, float maxPitch, float vol)
    {
        if (clips == null || clips.Length == 0 || isSfxMuted) return;
        var clip = clips[Random.Range(0, clips.Length)];
        if (clip == null) return;
        if (layerSource == null)
        {
            layerSource = gameObject.AddComponent<AudioSource>();
            layerSource.playOnAwake = false;
            layerSource.spatialBlend = 0f;
        }
        layerSource.pitch = Random.Range(minPitch, maxPitch);
        layerSource.PlayOneShot(clip, sfxVolume * vol);
    }

    /// <summary> Zombie par laga: maans ki thump (+ blade ho to 'thunk') </summary>
    public void PlayFleshHit(bool blade)
    {
        float now = Time.unscaledTime;
        if (now >= nextFlesh) { nextFlesh = now + 0.05f; PlayLayer(fleshHitSounds, 0.85f, 1.1f, 0.75f); }
        if (blade && now >= nextStab) { nextStab = now + 0.06f; PlayLayer(bladeStabSounds, 0.92f, 1.1f, 0.85f); }
    }

    public void PlayHeadshot() => PlayLayer(headshotSounds, 0.95f, 1.05f, 1f);

    /// <summary> Throw: zyada weapons = gehri, bhaari whoosh </summary>
    public void PlayThrowWhoosh(int count)
    {
        float t = Mathf.Clamp01(count / 12f);
        PlayLayer(throwWhooshSounds, Mathf.Lerp(1.15f, 0.85f, t), Mathf.Lerp(1.25f, 0.95f, t), Mathf.Lerp(0.5f, 0.9f, t));
    }

    public void PlayComboCallout()
    {
        if (comboCallout == null || Time.unscaledTime < nextCallout) return;
        nextCallout = Time.unscaledTime + 6f;
        PlayLayer(new[] { comboCallout }, 1f, 1f, 0.9f);
    }

    public void PlayButtonClick()
    {
        PlaySFX(buttonClickSound);
    }

    public void PlayPanelOpen()
    {
        PlaySFX(panelOpenSound);
    }

    public void PlayCoin()
    {
        PlaySFX(coinSound, 0.95f, 1.15f, 0.6f);
    }

    public void PlayUnlock()
    {
        PlaySFX(unlockSound);
    }

    public void PlayWaveStart(bool isFinalWave)
    {
        PlaySFX(isFinalWave && finalWaveSound != null ? finalWaveSound : waveStartSound);
    }

    public void PlayWaveCleared() => PlaySFX(waveClearedSound, 1f, 1.05f, 0.9f);

    public void PlayLevelWin()
    {
        FadeMusicTo(0.25f);
        PlaySFX(levelWinSound);
        if (levelWinLayer != null) PlayLayer(new[] { levelWinLayer }, 1f, 1f, 0.7f); // jeet + inaam ki jingle
    }

    public void PlayLevelFail()
    {
        FadeMusicTo(0.25f);
        PlaySFX(levelFailSound);
    }

    public void PlayMenuMusic() => SwitchMusic(menuMusic);
    public void PlayGameplayMusic() => SwitchMusic(gameplayMusic);
    public void PlayBossMusic() => SwitchMusic(bossMusic != null ? bossMusic : gameplayMusic);

    #endregion

    #region Core Audio Methods (SFX & Music)

    /// <summary>
    /// Kisi bhi generic sound ko play karne ke liye (with pitch randomization)
    /// </summary>
    public void PlaySFX(AudioClip clip, float minPitch = 1f, float maxPitch = 1f, float volumeScale = 1f)
    {
        if (clip == null || isSfxMuted || sfxSource == null) return;
        if (IsThrottled(clip.GetHashCode())) return;

        sfxSource.pitch = Random.Range(minPitch, maxPitch);
        sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    /// <summary>
    /// Clips mein se random ek bajaye (multiple hits ek frame mein hon to sirf ek baje)
    /// </summary>
    public void PlayRandomSFX(AudioClip[] clips, float minPitch = 1f, float maxPitch = 1f, float volumeScale = 1f)
    {
        if (clips == null || clips.Length == 0 || isSfxMuted || sfxSource == null) return;
        if (IsThrottled(clips.GetHashCode())) return;

        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip == null) return;

        sfxSource.pitch = Random.Range(minPitch, maxPitch);
        sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    private bool IsThrottled(int key)
    {
        float now = Time.unscaledTime;
        if (lastPlayTime.TryGetValue(key, out float last) && now - last < sameSoundMinGap) return true;
        lastPlayTime[key] = now;
        return false;
    }

    /// <summary>
    /// Background music chalane ke liye
    /// </summary>
    public void PlayMusic(AudioClip musicClip)
    {
        if (musicClip == null || musicSource == null) return;

        musicFade?.Kill();
        musicSource.clip = musicClip;
        musicSource.volume = musicVolume;
        musicSource.mute = isMusicMuted;
        musicSource.Play();
    }

    /// <summary>
    /// Smooth crossfade (same clip ho to sirf volume wapis laaye)
    /// </summary>
    private void SwitchMusic(AudioClip clip)
    {
        if (clip == null || musicSource == null) return;

        if (musicSource.clip == clip && musicSource.isPlaying)
        {
            FadeMusicTo(1f);
            return;
        }

        musicFade?.Kill();
        musicFade = musicSource.DOFade(0f, musicFadeTime * 0.5f).SetUpdate(true).OnComplete(() =>
        {
            musicSource.clip = clip;
            musicSource.mute = isMusicMuted;
            musicSource.Play();
            musicFade = musicSource.DOFade(musicVolume, musicFadeTime).SetUpdate(true);
        });
    }

    private void FadeMusicTo(float volumeFactor)
    {
        if (musicSource == null) return;
        musicFade?.Kill();
        musicFade = musicSource.DOFade(musicVolume * volumeFactor, musicFadeTime).SetUpdate(true);
    }

    public void StopMusic()
    {
        if (musicSource != null) musicSource.Stop();
    }

    private void StartAmbience()
    {
        if (ambienceSource == null || ambienceClip == null) return;
        ambienceSource.clip = ambienceClip;
        ambienceSource.loop = true;
        ambienceSource.volume = ambienceVolume * musicVolume * rainLevel;
        ambienceSource.mute = isMusicMuted;
        ambienceSource.Play();
    }

    #endregion

    #region Settings & Volume Control (UI Ready)

    public void ToggleSFX(bool state)
    {
        isSfxMuted = !state;
        PlayerPrefs.SetInt("SFX_Muted", isSfxMuted ? 1 : 0);
    }

    public void ToggleMusic(bool state)
    {
        isMusicMuted = !state;
        if (musicSource != null) musicSource.mute = isMusicMuted;
        if (ambienceSource != null) ambienceSource.mute = isMusicMuted;
        PlayerPrefs.SetInt("Music_Muted", isMusicMuted ? 1 : 0);
    }

    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat("SFX_Volume", sfxVolume);
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        if (musicSource != null) musicSource.volume = musicVolume;
        PlayerPrefs.SetFloat("Music_Volume", musicVolume);
    }

    private void LoadAudioSettings()
    {
        isSfxMuted = PlayerPrefs.GetInt("SFX_Muted", 0) == 1;
        isMusicMuted = PlayerPrefs.GetInt("Music_Muted", 0) == 1;
        sfxVolume = PlayerPrefs.GetFloat("SFX_Volume", 1f);
        musicVolume = PlayerPrefs.GetFloat("Music_Volume", 0.6f);

        if (musicSource != null)
        {
            musicSource.volume = musicVolume;
            musicSource.mute = isMusicMuted;
        }
    }

    #endregion
}
