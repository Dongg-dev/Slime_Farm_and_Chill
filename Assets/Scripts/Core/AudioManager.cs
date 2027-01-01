using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum SoundId
{
    None,
    UIClick,
    UIHover,
    UIOpen,
    UIClose,
    SaveSuccess,
    ErrorWarning,
    HoeTill,
    WaterSplash,
    PlantSeed,
    HarvestPop,
    MutationSparkle,
    ChopWood,
    CoinGain,
    CoinSpend,
    ItemPickup,
    SwordSwing,
    HitImpact,
    PlayerHurt,
    AnvilClang,
    AnvilFrenzy,
    SleepChime,
    MorningChime,
    FaintThud
}

public enum BGMTrack
{
    None,
    SpringDay,
    SummerDay,
    AutumnDay,
    WinterDay,
    Night,
    Cave
}

public enum AmbientTrack
{
    None,
    DayBreeze,
    NightCrickets,
    Rain,
    Storm,
    CaveDrip
}

[Serializable]
public struct NamedSoundClip
{
    public SoundId id;
    public AudioClip clip;
    [Range(0f, 1.5f)]
    public float volumeScale;
}

/// <summary>
/// Quản lý toàn bộ âm thanh: BGM crossfade theo mùa/đêm/hang, Ambient theo thời tiết, và SFX pool.
/// Có sẵn bộ tổng hợp âm thanh thủ tục (Procedural Fallback) khi chưa kéo file .wav/.ogg vào Inspector.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private const string PrefMaster = "SlimeGame_Audio_Master";
    private const string PrefBgm = "SlimeGame_Audio_BGM";
    private const string PrefSfx = "SlimeGame_Audio_SFX";
    private const string PrefAmbient = "SlimeGame_Audio_Ambient";

    [Header("Âm lượng (0 - 1)")]
    [Range(0f, 1f)] public float masterVolume = 0.85f;
    [Range(0f, 1f)] public float bgmVolume = 0.55f;
    [Range(0f, 1f)] public float sfxVolume = 0.85f;
    [Range(0f, 1f)] public float ambientVolume = 0.50f;

    [Header("Nhạc nền (Kéo file .ogg/.mp3/.wav vào để thay thế)")]
    public AudioClip springDayBgm;
    public AudioClip summerDayBgm;
    public AudioClip autumnDayBgm;
    public AudioClip winterDayBgm;
    public AudioClip nightBgm;
    public AudioClip caveBgm;
    [Min(0.1f)] public float bgmCrossfadeDuration = 1.6f;

    [Header("Âm thanh môi trường (Loop)")]
    public AudioClip dayBreezeAmbient;
    public AudioClip nightCricketsAmbient;
    public AudioClip rainAmbient;
    public AudioClip stormAmbient;
    public AudioClip caveDripAmbient;

    [Header("Hiệu ứng âm thanh (SFX) tùy chỉnh")]
    public List<NamedSoundClip> customSfxClips = new List<NamedSoundClip>();
    [Min(4)] public int sfxPoolSize = 10;
    public bool enableProceduralFallback = true;

    public BGMTrack CurrentBgmTrack { get; private set; } = BGMTrack.None;
    public AmbientTrack CurrentAmbientTrack { get; private set; } = AmbientTrack.None;

    private AudioSource bgmSourceA;
    private AudioSource bgmSourceB;
    private bool usingBgmA = true;
    private Coroutine bgmFadeCoroutine;

    private AudioSource ambientSource;
    private readonly List<AudioSource> sfxPool = new List<AudioSource>();
    private int sfxPoolCursor = 0;

    private readonly Dictionary<SoundId, AudioClip> customClipMap = new Dictionary<SoundId, AudioClip>();
    private readonly Dictionary<SoundId, float> customVolumeMap = new Dictionary<SoundId, float>();
    private readonly Dictionary<SoundId, AudioClip> proceduralSfxCache = new Dictionary<SoundId, AudioClip>();
    private readonly Dictionary<AmbientTrack, AudioClip> proceduralAmbientCache = new Dictionary<AmbientTrack, AudioClip>();

    private SeasonWeatherManager boundWeather;
    private EconomyManager boundEconomy;
    private PlayerStats boundStats;
    private HotbarManager boundHotbar;
    private int lastKnownGold = -1;
    private float environmentSyncTimer = 0f;
    private float lastPickupSfxTime = -10f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        LoadVolumePrefs();
        BuildCustomClipMaps();
        EnsureAudioSources();
        ApplyVolumesImmediate();
    }

    void OnEnable()
    {
        BindGameEvents();
    }

    void Start()
    {
        BindGameEvents();
        SyncEnvironmentAudio(immediate: true);
    }

    void OnDisable()
    {
        UnbindGameEvents();
    }

    void OnDestroy()
    {
        UnbindGameEvents();
        foreach (var kv in proceduralSfxCache)
        {
            if (kv.Value != null) Destroy(kv.Value);
        }
        proceduralSfxCache.Clear();

        foreach (var kv in proceduralAmbientCache)
        {
            if (kv.Value != null) Destroy(kv.Value);
        }
        proceduralAmbientCache.Clear();

        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        environmentSyncTimer -= Time.unscaledDeltaTime;
        if (environmentSyncTimer <= 0f)
        {
            environmentSyncTimer = 1.0f;
            if (boundWeather == null || boundEconomy == null || boundStats == null || boundHotbar == null)
                BindGameEvents();
            SyncEnvironmentAudio(immediate: false);
        }
    }

    public static void Play(SoundId id, float volumeMultiplier = 1f, float pitchJitter = 0.05f)
    {
        if (Instance != null)
            Instance.PlaySfx(id, volumeMultiplier, pitchJitter);
    }

    public void PlaySfx(SoundId id, float volumeMultiplier = 1f, float pitchJitter = 0.05f)
    {
        if (id == SoundId.None) return;

        AudioClip clip = ResolveSfxClip(id, out float clipScale);
        if (clip == null) return;

        float vol = Mathf.Clamp01(masterVolume * sfxVolume * clipScale * volumeMultiplier);
        if (vol <= 0.001f) return;

        AudioSource src = GetNextSfxSource();
        src.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
        src.volume = vol;
        src.PlayOneShot(clip, 1f);
    }

    public void PlayClipAtPoint(AudioClip clip, Vector3 position, float volumeMultiplier = 1f)
    {
        if (clip == null) return;
        float vol = Mathf.Clamp01(masterVolume * sfxVolume * volumeMultiplier);
        if (vol <= 0.001f) return;
        AudioSource.PlayClipAtPoint(clip, position, vol);
    }

    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(PrefMaster, masterVolume);
        ApplyVolumesImmediate();
    }

    public void SetBgmVolume(float value)
    {
        bgmVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(PrefBgm, bgmVolume);
        ApplyVolumesImmediate();
    }

    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(PrefSfx, sfxVolume);
    }

    public void SetAmbientVolume(float value)
    {
        ambientVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(PrefAmbient, ambientVolume);
        ApplyVolumesImmediate();
    }

    public void SaveVolumePrefs()
    {
        PlayerPrefs.SetFloat(PrefMaster, masterVolume);
        PlayerPrefs.SetFloat(PrefBgm, bgmVolume);
        PlayerPrefs.SetFloat(PrefSfx, sfxVolume);
        PlayerPrefs.SetFloat(PrefAmbient, ambientVolume);
        PlayerPrefs.Save();
    }

    public void PlayBgm(BGMTrack track, bool immediate = false)
    {
        if (track == CurrentBgmTrack && !immediate) return;
        CurrentBgmTrack = track;

        AudioClip targetClip = ResolveBgmClip(track);
        if (targetClip == null)
        {
            if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
            if (bgmSourceA != null) bgmSourceA.Stop();
            if (bgmSourceB != null) bgmSourceB.Stop();
            return;
        }

        if (immediate || bgmCrossfadeDuration <= 0.05f)
        {
            if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
            AudioSource active = usingBgmA ? bgmSourceA : bgmSourceB;
            AudioSource idle = usingBgmA ? bgmSourceB : bgmSourceA;
            idle.Stop();
            active.clip = targetClip;
            active.volume = masterVolume * bgmVolume;
            if (!active.isPlaying) active.Play();
            return;
        }

        if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
        bgmFadeCoroutine = StartCoroutine(CrossfadeBgmRoutine(targetClip));
    }

    public void PlayAmbient(AmbientTrack track)
    {
        if (track == CurrentAmbientTrack && ambientSource != null && ambientSource.isPlaying)
            return;

        CurrentAmbientTrack = track;
        AudioClip clip = ResolveAmbientClip(track);

        if (ambientSource == null) return;
        if (clip == null)
        {
            ambientSource.Stop();
            return;
        }

        float targetVol = masterVolume * ambientVolume * GetAmbientTrackWeight(track);
        if (ambientSource.clip != clip)
            ambientSource.clip = clip;
        ambientSource.volume = targetVol;
        if (!ambientSource.isPlaying)
            ambientSource.Play();
    }

    public void SyncEnvironmentAudio(bool immediate)
    {
        bool insideCave = CaveAtmosphereManager.Instance != null && CaveAtmosphereManager.Instance.IsInsideCave;
        SeasonWeatherManager swm = SeasonWeatherManager.Instance;

        if (insideCave)
        {
            PlayBgm(BGMTrack.Cave, immediate);
            PlayAmbient(AmbientTrack.CaveDrip);
            return;
        }

        if (swm != null)
        {
            bool isNight = swm.currentHour >= 20f || swm.currentHour < 5.5f;
            if (isNight && nightBgm != null)
            {
                PlayBgm(BGMTrack.Night, immediate);
            }
            else
            {
                BGMTrack seasonTrack = swm.currentSeason switch
                {
                    Season.Summer => BGMTrack.SummerDay,
                    Season.Autumn => BGMTrack.AutumnDay,
                    Season.Winter => BGMTrack.WinterDay,
                    _ => BGMTrack.SpringDay
                };
                PlayBgm(seasonTrack, immediate);
            }

            if (swm.currentWeather == WeatherType.Storm)
                PlayAmbient(AmbientTrack.Storm);
            else if (swm.currentWeather == WeatherType.Rain)
                PlayAmbient(AmbientTrack.Rain);
            else if (isNight)
                PlayAmbient(AmbientTrack.NightCrickets);
            else
                PlayAmbient(AmbientTrack.DayBreeze);
        }
        else
        {
            PlayBgm(BGMTrack.SpringDay, immediate);
            PlayAmbient(AmbientTrack.DayBreeze);
        }
    }

    private void LoadVolumePrefs()
    {
        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMaster, masterVolume));
        bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgm, bgmVolume));
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfx, sfxVolume));
        ambientVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefAmbient, ambientVolume));
    }

    private void BuildCustomClipMaps()
    {
        customClipMap.Clear();
        customVolumeMap.Clear();
        if (customSfxClips == null) return;

        for (int i = 0; i < customSfxClips.Count; i++)
        {
            NamedSoundClip entry = customSfxClips[i];
            if (entry.id == SoundId.None || entry.clip == null) continue;
            customClipMap[entry.id] = entry.clip;
            customVolumeMap[entry.id] = entry.volumeScale > 0f ? entry.volumeScale : 1f;
        }
    }

    private void EnsureAudioSources()
    {
        bgmSourceA = CreateChildAudioSource("BGM_A", loop: true);
        bgmSourceB = CreateChildAudioSource("BGM_B", loop: true);
        ambientSource = CreateChildAudioSource("Ambient_Loop", loop: true);

        sfxPool.Clear();
        int count = Mathf.Max(4, sfxPoolSize);
        for (int i = 0; i < count; i++)
            sfxPool.Add(CreateChildAudioSource($"SFX_{i}", loop: false));
    }

    private AudioSource CreateChildAudioSource(string childName, bool loop)
    {
        Transform existing = transform.Find(childName);
        GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
        go.transform.SetParent(transform, false);
        AudioSource src = go.GetComponent<AudioSource>();
        if (src == null) src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        return src;
    }

    private AudioSource GetNextSfxSource()
    {
        if (sfxPool.Count == 0) EnsureAudioSources();
        AudioSource src = sfxPool[sfxPoolCursor % sfxPool.Count];
        sfxPoolCursor = (sfxPoolCursor + 1) % sfxPool.Count;
        return src;
    }

    private void ApplyVolumesImmediate()
    {
        AudioSource activeBgm = usingBgmA ? bgmSourceA : bgmSourceB;
        if (activeBgm != null && activeBgm.isPlaying)
            activeBgm.volume = masterVolume * bgmVolume;

        if (ambientSource != null && ambientSource.isPlaying)
            ambientSource.volume = masterVolume * ambientVolume * GetAmbientTrackWeight(CurrentAmbientTrack);
    }

    private float GetAmbientTrackWeight(AmbientTrack track)
    {
        bool sheltered = SeasonWeatherManager.Instance != null && SeasonWeatherManager.Instance.IsSheltered;
        float shelterFactor = sheltered ? 0.42f : 1f;
        return track switch
        {
            AmbientTrack.Storm => 0.48f * shelterFactor,
            AmbientTrack.Rain => 0.34f * shelterFactor,
            AmbientTrack.DayBreeze => 0.12f * shelterFactor,
            AmbientTrack.NightCrickets => 0.16f * shelterFactor,
            AmbientTrack.CaveDrip => 0.22f,
            _ => 0f
        };
    }

    private IEnumerator CrossfadeBgmRoutine(AudioClip nextClip)
    {
        AudioSource fadeOut = usingBgmA ? bgmSourceA : bgmSourceB;
        AudioSource fadeIn = usingBgmA ? bgmSourceB : bgmSourceA;
        usingBgmA = !usingBgmA;

        fadeIn.clip = nextClip;
        fadeIn.volume = 0f;
        fadeIn.Play();

        float startOutVol = fadeOut.isPlaying ? fadeOut.volume : 0f;
        float elapsed = 0f;
        float dur = Mathf.Max(0.1f, bgmCrossfadeDuration);

        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float targetVol = masterVolume * bgmVolume;
            fadeIn.volume = Mathf.Lerp(0f, targetVol, t);
            if (fadeOut.isPlaying)
                fadeOut.volume = Mathf.Lerp(startOutVol, 0f, t);
            yield return null;
        }

        fadeIn.volume = masterVolume * bgmVolume;
        fadeOut.Stop();
        fadeOut.volume = 0f;
        bgmFadeCoroutine = null;
    }

    private AudioClip ResolveBgmClip(BGMTrack track)
    {
        return track switch
        {
            BGMTrack.SpringDay => springDayBgm,
            BGMTrack.SummerDay => summerDayBgm != null ? summerDayBgm : springDayBgm,
            BGMTrack.AutumnDay => autumnDayBgm != null ? autumnDayBgm : springDayBgm,
            BGMTrack.WinterDay => winterDayBgm != null ? winterDayBgm : springDayBgm,
            BGMTrack.Night => nightBgm != null ? nightBgm : springDayBgm,
            BGMTrack.Cave => caveBgm,
            _ => null
        };
    }

    private AudioClip ResolveAmbientClip(AmbientTrack track)
    {
        AudioClip custom = track switch
        {
            AmbientTrack.DayBreeze => dayBreezeAmbient,
            AmbientTrack.NightCrickets => nightCricketsAmbient,
            AmbientTrack.Rain => rainAmbient,
            AmbientTrack.Storm => stormAmbient != null ? stormAmbient : rainAmbient,
            AmbientTrack.CaveDrip => caveDripAmbient,
            _ => null
        };

        if (custom != null) return custom;
        if (!enableProceduralFallback) return null;

        if (track == AmbientTrack.Rain || track == AmbientTrack.Storm)
        {
            if (!proceduralAmbientCache.TryGetValue(track, out AudioClip proc) || proc == null)
            {
                proc = GenerateRainLoopClip(track == AmbientTrack.Storm ? 0.28f : 0.16f);
                proceduralAmbientCache[track] = proc;
            }
            return proc;
        }

        return null;
    }

    private AudioClip ResolveSfxClip(SoundId id, out float volumeScale)
    {
        volumeScale = 1f;
        if (customClipMap.TryGetValue(id, out AudioClip custom) && custom != null)
        {
            volumeScale = customVolumeMap.TryGetValue(id, out float sc) ? sc : 1f;
            return custom;
        }

        if (!enableProceduralFallback) return null;

        if (!proceduralSfxCache.TryGetValue(id, out AudioClip cached) || cached == null)
        {
            cached = GenerateProceduralSfx(id);
            proceduralSfxCache[id] = cached;
        }
        return cached;
    }

    private void BindGameEvents()
    {
        if (boundWeather == null)
        {
            boundWeather = SeasonWeatherManager.Instance != null
                ? SeasonWeatherManager.Instance
                : FindAnyObjectByType<SeasonWeatherManager>();
            if (boundWeather != null)
            {
                boundWeather.OnWeatherChanged += HandleWeatherChanged;
                boundWeather.OnSeasonChanged += HandleSeasonChanged;
                boundWeather.OnNewDay += HandleNewDay;
            }
        }

        if (boundEconomy == null)
        {
            boundEconomy = EconomyManager.Instance != null
                ? EconomyManager.Instance
                : FindAnyObjectByType<EconomyManager>();
            if (boundEconomy != null)
            {
                lastKnownGold = boundEconomy.currentGold;
                boundEconomy.OnGoldChanged += HandleGoldChanged;
            }
        }

        if (boundStats == null)
        {
            boundStats = PlayerStats.Instance != null
                ? PlayerStats.Instance
                : FindAnyObjectByType<PlayerStats>();
            if (boundStats != null)
            {
                boundStats.OnDamageTaken += HandlePlayerDamage;
                boundStats.OnWarningTriggered += HandlePlayerWarning;
            }
        }

        if (boundHotbar == null)
        {
            boundHotbar = FindAnyObjectByType<HotbarManager>();
            if (boundHotbar != null)
                boundHotbar.OnItemAdded += HandleItemAdded;
        }
    }

    private void UnbindGameEvents()
    {
        if (boundWeather != null)
        {
            boundWeather.OnWeatherChanged -= HandleWeatherChanged;
            boundWeather.OnSeasonChanged -= HandleSeasonChanged;
            boundWeather.OnNewDay -= HandleNewDay;
            boundWeather = null;
        }

        if (boundEconomy != null)
        {
            boundEconomy.OnGoldChanged -= HandleGoldChanged;
            boundEconomy = null;
        }

        if (boundStats != null)
        {
            boundStats.OnDamageTaken -= HandlePlayerDamage;
            boundStats.OnWarningTriggered -= HandlePlayerWarning;
            boundStats = null;
        }

        if (boundHotbar != null)
        {
            boundHotbar.OnItemAdded -= HandleItemAdded;
            boundHotbar = null;
        }
    }

    private void HandleWeatherChanged(WeatherType _) => SyncEnvironmentAudio(false);
    private void HandleSeasonChanged(Season _) => SyncEnvironmentAudio(false);
    private void HandleNewDay(int _) => PlaySfx(SoundId.MorningChime, 0.7f, 0.02f);

    private void HandleGoldChanged(int newGold)
    {
        if (lastKnownGold >= 0 && newGold != lastKnownGold)
        {
            if (newGold > lastKnownGold)
                PlaySfx(SoundId.CoinGain, 0.75f, 0.04f);
            else
                PlaySfx(SoundId.CoinSpend, 0.65f, 0.03f);
        }
        lastKnownGold = newGold;
    }

    private void HandlePlayerDamage(float _) => PlaySfx(SoundId.PlayerHurt, 0.9f, 0.06f);
    private void HandlePlayerWarning(string _) => PlaySfx(SoundId.ErrorWarning, 0.6f, 0.02f);

    private void HandleItemAdded(ItemData item, int amount, MutationInstance mut)
    {
        if (Time.unscaledTime - lastPickupSfxTime < 0.08f) return;
        lastPickupSfxTime = Time.unscaledTime;

        if (mut != null && mut.IsValid && (int)mut.GetEffectiveRarity() >= (int)MutationRarity.Rare)
            PlaySfx(SoundId.MutationSparkle, 0.85f, 0.03f);
        else
            PlaySfx(SoundId.ItemPickup, 0.65f, 0.07f);
    }

    #region Procedural Audio Fallbacks (tạo SFX mềm mại ngay cả khi chưa có file Audio)
    private static AudioClip GenerateProceduralSfx(SoundId id)
    {
        const int sr = 22050;
        switch (id)
        {
            case SoundId.UIClick:
                return SynthTone("Proc_UIClick", sr, 0.06f, 660f, 920f, 0.25f, noiseMix: 0.05f);
            case SoundId.UIHover:
                return SynthTone("Proc_UIHover", sr, 0.04f, 520f, 600f, 0.12f, noiseMix: 0f);
            case SoundId.UIOpen:
                return SynthArpeggio("Proc_UIOpen", sr, new[] { 440f, 554.37f, 659.25f }, 0.045f, 0.20f);
            case SoundId.UIClose:
                return SynthArpeggio("Proc_UIClose", sr, new[] { 587.33f, 440f }, 0.045f, 0.18f);
            case SoundId.SaveSuccess:
                return SynthArpeggio("Proc_Save", sr, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.07f, 0.24f);
            case SoundId.ErrorWarning:
                return SynthArpeggio("Proc_Warn", sr, new[] { 240f, 195f }, 0.09f, 0.24f);
            case SoundId.HoeTill:
                return SynthTone("Proc_Hoe", sr, 0.12f, 160f, 70f, 0.35f, noiseMix: 0.55f);
            case SoundId.WaterSplash:
                return SynthTone("Proc_Water", sr, 0.22f, 420f, 780f, 0.25f, noiseMix: 0.70f);
            case SoundId.PlantSeed:
                return SynthTone("Proc_Plant", sr, 0.10f, 340f, 520f, 0.24f, noiseMix: 0.20f);
            case SoundId.HarvestPop:
                return SynthTone("Proc_Harvest", sr, 0.12f, 420f, 940f, 0.28f, noiseMix: 0.04f);
            case SoundId.MutationSparkle:
                return SynthArpeggio("Proc_Mutation", sr, new[] { 659.25f, 880f, 1174.66f, 1567.98f }, 0.065f, 0.24f);
            case SoundId.ChopWood:
                return SynthTone("Proc_Chop", sr, 0.11f, 210f, 85f, 0.38f, noiseMix: 0.45f);
            case SoundId.CoinGain:
                return SynthArpeggio("Proc_CoinGain", sr, new[] { 987.77f, 1318.51f }, 0.065f, 0.22f);
            case SoundId.CoinSpend:
                return SynthArpeggio("Proc_CoinSpend", sr, new[] { 783.99f, 587.33f }, 0.06f, 0.20f);
            case SoundId.ItemPickup:
                return SynthTone("Proc_Pickup", sr, 0.09f, 520f, 860f, 0.22f, noiseMix: 0f);
            case SoundId.SwordSwing:
                return SynthTone("Proc_Swing", sr, 0.14f, 420f, 150f, 0.25f, noiseMix: 0.65f);
            case SoundId.HitImpact:
                return SynthTone("Proc_Hit", sr, 0.13f, 180f, 65f, 0.40f, noiseMix: 0.50f);
            case SoundId.PlayerHurt:
                return SynthTone("Proc_Hurt", sr, 0.20f, 220f, 110f, 0.38f, noiseMix: 0.30f);
            case SoundId.AnvilClang:
                return SynthTone("Proc_Anvil", sr, 0.28f, 1180f, 1140f, 0.30f, noiseMix: 0.12f);
            case SoundId.AnvilFrenzy:
                return SynthArpeggio("Proc_Frenzy", sr, new[] { 587.33f, 880f, 1174.66f }, 0.06f, 0.28f);
            case SoundId.SleepChime:
                return SynthArpeggio("Proc_Sleep", sr, new[] { 523.25f, 493.88f, 392f, 329.63f }, 0.14f, 0.20f);
            case SoundId.MorningChime:
                return SynthArpeggio("Proc_Morning", sr, new[] { 523.25f, 659.25f, 783.99f }, 0.10f, 0.22f);
            case SoundId.FaintThud:
                return SynthTone("Proc_Faint", sr, 0.45f, 150f, 48f, 0.42f, noiseMix: 0.35f);
            default:
                return null;
        }
    }

    private static AudioClip SynthTone(string name, int sr, float duration, float startFreq, float endFreq, float amp, float noiseMix)
    {
        int samples = Mathf.Max(64, Mathf.RoundToInt(sr * duration));
        float[] data = new float[samples];
        float phase = 0f;
        System.Random rng = new System.Random(name.GetHashCode());

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = Mathf.Sin(Mathf.Min(1f, t * 12f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.8f);
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += 2f * Mathf.PI * freq / sr;
            float sine = Mathf.Sin(phase);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            data[i] = Mathf.Lerp(sine, noise, noiseMix) * env * amp;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip SynthArpeggio(string name, int sr, float[] freqs, float noteDuration, float amp)
    {
        int noteSamples = Mathf.Max(64, Mathf.RoundToInt(sr * noteDuration));
        int totalSamples = noteSamples * freqs.Length;
        float[] data = new float[totalSamples];

        for (int n = 0; n < freqs.Length; n++)
        {
            float freq = freqs[n];
            float phase = 0f;
            int offset = n * noteSamples;
            for (int i = 0; i < noteSamples; i++)
            {
                float t = (float)i / noteSamples;
                float env = Mathf.Sin(Mathf.Min(1f, t * 14f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.4f);
                phase += 2f * Mathf.PI * freq / sr;
                float wave = Mathf.Sin(phase) * 0.8f + Mathf.Sin(phase * 2f) * 0.2f;
                data[offset + i] = wave * env * amp;
            }
        }

        AudioClip clip = AudioClip.Create(name, totalSamples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static AudioClip GenerateRainLoopClip(float amp)
    {
        const int sr = 16000;
        const int seconds = 3;
        int samples = sr * seconds;
        float[] data = new float[samples];
        System.Random rng = new System.Random(1337);
        float lp = 0f;

        for (int i = 0; i < samples; i++)
        {
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp = lp * 0.78f + white * 0.22f;
            data[i] = lp * amp;
        }

        // Crossfade 0.1s edges for clickless loop
        int fade = sr / 10;
        for (int i = 0; i < fade; i++)
        {
            float t = (float)i / fade;
            data[i] = Mathf.Lerp(data[samples - fade + i], data[i], t);
        }

        AudioClip clip = AudioClip.Create("Proc_RainLoop", samples, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }
    #endregion
}
