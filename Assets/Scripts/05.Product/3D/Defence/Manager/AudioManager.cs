using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// 게임 효과음을 중앙에서 재생
/// Inspector의 클립 목록만 교체하면 사운드를 변경
/// </summary>
public sealed class AudioManager : MonoBehaviour
{
    private struct TowerAttackSoundRequest
    {
        public int Level;
        public int SoundIndex;
    }

    public static AudioManager Instance { get; private set; }

    [SerializeField, Min(1)] private int _maxTowerConcurrentSound = 3;
    [SerializeField, Min(1)] private int _maxTowerHitConcurrentSound = 2;

    private readonly List<TowerAttackSoundRequest> _towerAttackRequestList =
        new List<TowerAttackSoundRequest>();

    [Header("Output")]
    [SerializeField] private AudioMixerGroup _uiMixerGroup;
    [SerializeField] private AudioMixerGroup _sfxMixerGroup;
    [SerializeField, Range(0f, 1f)] private float _uiVolume = 0.6f;
    [SerializeField, Range(0f, 1f)] private float _sfxVolume = 0.4f;
    [SerializeField, Range(0f, 1f)] private float _musicVolume = 1f;

    [Header("Background Music")]
    [Tooltip("기본 파일: Music/Menu Music.mp3")]
    [SerializeField] private AudioClip _menuMusicClip;
    [Tooltip("기본 파일: Music/Game Music.mp3")]
    [SerializeField] private AudioClip _gameMusicClip;

    [Header("Menu Selection")]
    [Tooltip("기본 후보: UI/ui_sound_forward.mp3, UI/ui_sound_back.mp3")]
    [SerializeField] private AudioClip[] _menuSelectionClips;

    [Header("Tower Attack")]
    [Tooltip("기본 후보: SFX/Towers/Attack/LV 1 ~ 27 ~ wav")]
    [SerializeField] private AudioClip[] _towerAttackClips;

    [Header("Tower Hit")]
    [Tooltip("기본 후보: SFX/Towers/Hit/Tower_Hit_Random_01 ~ 05 wav")]
    [SerializeField] private AudioClip[] _towerHitClips;

    [Header("Tower Upgrade")]
    [Tooltip("기본 후보: UI/TD Tower Upgrade.wav")]
    [SerializeField] private AudioClip _towerUpgradeClip;

    [Header("Tower Construction and Sale")]
    [Tooltip("기본 파일: SFX/Building.wav")]
    [SerializeField] private AudioClip _towerConstructionClip;
    [Tooltip("기본 파일: UI/TD Tower Sell.wav")]
    [SerializeField] private AudioClip _towerSellClip;

    [Header("Monster Death")]
    [Tooltip("기본 후보: SFX/Enemies Exploding/death01")]
    [SerializeField] private AudioClip[] _monsterDeathClips;

    [Header("Boss Monster Death")]
    [Tooltip("기본 후보: SFX/Enemies Exploding/deathBoss")]
    [SerializeField] private AudioClip[] _bossMonsterDeathClips;

    [Header("Game Result and Escape")]
    [Tooltip("기본 파일: SFX/Base Attack/zone_enter.wav")]
    [SerializeField] private AudioClip _monsterReachedGoalClip;
    [Tooltip("기본 파일: UI/TD Defeat .wav")]
    [SerializeField] private AudioClip _defeatClip;
    [Tooltip("기본 파일: UI/TD Victory.wav")]
    [SerializeField] private AudioClip _victoryClip;

    [Tooltip("기본 파일: UI/Enchant/TryEnchant.wav")]
    [SerializeField] private AudioClip _enchantTryClip;

    [Tooltip("기본 파일: UI/Enchant/success.wav")]
    [SerializeField] private AudioClip _enchantSuccessClip;

    [Tooltip("기본 파일: UI/Enchant/fail 01 ~ 02.wav")]
    [SerializeField] private AudioClip[] _enchantFailClips;

    private AudioSource _uiSource;
    private AudioSource _sfxSource;
    private AudioSource _musicSource;

    private int _towerAttackConcurrentSoundCount;
    private int _towerHitConcurrentSoundCount;

    private const string MusicVolumeKey = "Audio.MusicVolumePercent";
    private const string UIVolumeKey = "Audio.UIVolumePercent";
    private const string SFXVolumeKey = "Audio.SFXVolumePercent";

    public static float MusicVolumePercent { get; private set; } = 1f;
    public static float UIVolumePercent { get; private set; } = 1f;
    public static float SFXVolumePercent { get; private set; } = 1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        LoadVolumeSettings();
        _uiSource = CreateSource("UI Audio", _uiMixerGroup, _uiVolume * UIVolumePercent);
        _sfxSource = CreateSource("SFX Audio", _sfxMixerGroup, _sfxVolume * SFXVolumePercent);
        _musicSource = CreateSource("Background Music", _sfxMixerGroup, _musicVolume * MusicVolumePercent);
        _musicSource.loop = true;
    }

    private void LateUpdate()
    {
        FlushTowerAttackSounds();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void PlayMenuSelection() { PlayRandom(_uiSource, _menuSelectionClips); }
    public void PlayTowerAttack(int level, int soundIndex)
    {
        _towerAttackRequestList.Add(new TowerAttackSoundRequest
        {
            Level = level,
            SoundIndex = soundIndex
        });
    }
    public void PlayTowerHit()
    {
        if (_towerHitClips == null || _towerHitClips.Length == 0)
        {
            return;
        }

        AudioClip clip = _towerHitClips[Random.Range(0, _towerHitClips.Length)];
        PlayTowerHitLimited(clip);
    }
    public void PlayTowerUpgrade() { Play(_uiSource, _towerUpgradeClip); }
    public void PlayTowerConstruction() { Play(_sfxSource, _towerConstructionClip); }
    public void PlayTowerSell() { Play(_uiSource, _towerSellClip); }
    public void PlayMonsterDeath() { PlayRandom(_sfxSource, _monsterDeathClips); }
    public void PlayBossMonsterDeath() { PlayRandom(_sfxSource, _bossMonsterDeathClips); }
    public void PlayMonsterReachedGoal() { Play(_sfxSource, _monsterReachedGoalClip); }
    public void PlayDefeat() { Play(_uiSource, _defeatClip); }
    public void PlayVictory() { Play(_uiSource, _victoryClip); }
    public void PlayMenuMusic() { PlayMusic(_menuMusicClip); }
    public void PlayGameMusic() { PlayMusic(_gameMusicClip); }

    public void PlayEnchantTry() { Play(_sfxSource, _enchantTryClip); }
    public void PlayEnchantSuccess() { Play(_sfxSource, _enchantSuccessClip); }
    public void PlayEnchantFail() { PlayRandom(_sfxSource, _enchantFailClips); }


    private void FlushTowerAttackSounds()
    {
        if (_towerAttackRequestList.Count == 0)
        {
            return;
        }

        _towerAttackRequestList.Sort((a, b) =>
        {
            int levelCompare = b.Level.CompareTo(a.Level);

            if (levelCompare != 0)
            {
                return levelCompare;
            }

            return a.SoundIndex.CompareTo(b.SoundIndex);
        });

        int availableCount = Mathf.Max(0, _maxTowerConcurrentSound - _towerAttackConcurrentSoundCount);
        if (availableCount <= 0)
        {
            _towerAttackRequestList.Clear();
            return;
        }

        List<TowerAttackSoundRequest> selectedList = new List<TowerAttackSoundRequest>();

        HashSet<long> selectedTypeSet = new HashSet<long>();

        for (int i = 0; i < _towerAttackRequestList.Count; i++)
        {
            TowerAttackSoundRequest request = _towerAttackRequestList[i];

            long key =
                ((long)request.Level << 32) |
                (uint)request.SoundIndex;

            if (selectedTypeSet.Contains(key))
            {
                continue;
            }

            selectedList.Add(request);
            selectedTypeSet.Add(key);

            if (selectedList.Count >= availableCount)
            {
                break;
            }
        }

        if (selectedList.Count < availableCount)
        {
            for (int i = 0; i < _towerAttackRequestList.Count; i++)
            {
                TowerAttackSoundRequest request = _towerAttackRequestList[i];

                if (selectedList.Count >= availableCount)
                {
                    break;
                }

                selectedList.Add(request);
            }
        }

        for (int i = 0; i < selectedList.Count; i++)
        {
            PlayTowerAttackSound(selectedList[i]);
        }

        _towerAttackRequestList.Clear();
    }

    private void PlayTowerAttackSound(
    TowerAttackSoundRequest request)
    {
        if (_towerAttackClips == null || _towerAttackClips.Length == 0)
        {
            return;
        }

        int index = Mathf.Clamp(request.SoundIndex, 0, _towerAttackClips.Length - 1);

        AudioClip clip = _towerAttackClips[index];

        if (clip == null)
        {
            return;
        }

        _towerAttackConcurrentSoundCount++;
        _sfxSource.PlayOneShot(clip, 0.5f);
        StartCoroutine(ReleaseTowerAttackSoundAfter(clip.length));
    }

    public void SetGameMusicClip(AudioClip clip)
    {
        if (clip != null)
        {
            _gameMusicClip = clip;
        }
    }

    private void PlayMusic(AudioClip clip)
    {
        if (_musicSource == null || clip == null || _musicSource.clip == clip && _musicSource.isPlaying)
        {
            return;
        }

        _musicSource.Stop();
        _musicSource.clip = clip;
        _musicSource.Play();
    }

    private void PlayTowerHitLimited(AudioClip clip)
    {
        if (clip == null || _towerHitConcurrentSoundCount >= _maxTowerHitConcurrentSound)
        {
            return;
        }

        _towerHitConcurrentSoundCount++;
        _sfxSource.PlayOneShot(clip);
        StartCoroutine(ReleaseTowerHitSoundAfter(clip.length));
    }

    private System.Collections.IEnumerator ReleaseTowerAttackSoundAfter(float duration)
    {
        yield return new WaitForSecondsRealtime(duration);
        _towerAttackConcurrentSoundCount = Mathf.Max(0, _towerAttackConcurrentSoundCount - 1);
    }

    private System.Collections.IEnumerator ReleaseTowerHitSoundAfter(float duration)
    {
        yield return new WaitForSecondsRealtime(duration);
        _towerHitConcurrentSoundCount = Mathf.Max(0, _towerHitConcurrentSoundCount - 1);
    }

    public static void SetMusicVolumePercent(float value)
    {
        MusicVolumePercent = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolumePercent);
        PlayerPrefs.Save();
        if (Instance != null) Instance.ApplyVolumeSettings();
    }

    public static void SetUIVolumePercent(float value)
    {
        UIVolumePercent = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(UIVolumeKey, UIVolumePercent);
        PlayerPrefs.Save();
        if (Instance != null) Instance.ApplyVolumeSettings();
    }

    public static void SetSFXVolumePercent(float value)
    {
        SFXVolumePercent = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SFXVolumeKey, SFXVolumePercent);
        PlayerPrefs.Save();
        if (Instance != null) Instance.ApplyVolumeSettings();
    }

    private static void LoadVolumeSettings()
    {
        MusicVolumePercent = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));
        UIVolumePercent = Mathf.Clamp01(PlayerPrefs.GetFloat(UIVolumeKey, 1f));
        SFXVolumePercent = Mathf.Clamp01(PlayerPrefs.GetFloat(SFXVolumeKey, 1f));
    }

    private void ApplyVolumeSettings()
    {
        if (_musicSource != null) _musicSource.volume = _musicVolume * MusicVolumePercent;
        if (_uiSource != null) _uiSource.volume = _uiVolume * UIVolumePercent;
        if (_sfxSource != null) _sfxSource.volume = _sfxVolume * SFXVolumePercent;
    }

    private AudioSource CreateSource(string sourceName, AudioMixerGroup group, float volume)
    {
        GameObject sourceObject = new GameObject(sourceName);
        sourceObject.transform.SetParent(transform, false);
        AudioSource source = sourceObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = volume;
        source.outputAudioMixerGroup = group;
        return source;
    }

    private static void Play(AudioSource source, AudioClip clip)
    {
        if (source != null && clip != null) source.PlayOneShot(clip);
    }

    private static void PlayRandom(AudioSource source, AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return;
        AudioClip clip = clips[Random.Range(0, clips.Length)];
        Play(source, clip);
    }

    private static void PlayIndex(AudioSource source, AudioClip[] clips, int index)
    {
        if (clips == null || clips.Length == 0) return;
        AudioClip clip = clips[index % clips.Length];
        Play(source, clip);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        ApplyDefaultClipsInEditor();
    }

    public void ApplyDefaultClipsInEditor()
    {
        _menuMusicClip = LoadClip("Assets/Resource/Audio/Music/Menu Music.mp3");
        _gameMusicClip = LoadClip("Assets/Resource/Audio/Music/Game Music.mp3");
        _towerUpgradeClip = LoadClip("Assets/Resource/Audio/UI/TD Tower Upgrade.wav");
        _towerConstructionClip = LoadClip("Assets/Resource/Audio/SFX/Building.wav");
        _towerSellClip = LoadClip("Assets/Resource/Audio/UI/TD Tower Sell.wav");
        _monsterReachedGoalClip = LoadClip("Assets/Resource/Audio/SFX/Base Attack/zone_enter.wav");
        _defeatClip = LoadClip("Assets/Resource/Audio/UI/TD Defeat .wav");
        _victoryClip = LoadClip("Assets/Resource/Audio/UI/TD Victory.wav");
        _enchantFailClips = new[]
        {
            LoadClip("Assets/Resource/Audio/UI/Enchant/Fail_01.wav"),
            LoadClip("Assets/Resource/Audio/UI/Enchant/Fail_02.wav")
        };
        _enchantSuccessClip = LoadClip("Assets/Resource/Audio/UI/Enchant/Success.wav");
        _enchantTryClip = LoadClip("Assets/Resource/Audio/UI/Enchant/TryEnchant.wav");
        _menuSelectionClips = new[]
        {
            LoadClip("Assets/Resource/Audio/UI/ui_sound_forward.mp3"),
            LoadClip("Assets/Resource/Audio/UI/ui_sound_back.mp3")
        };
        _towerAttackClips = new[]
        {
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L01_Piston_Igniter_V1.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L02_Piston_Igniter_V2.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L03_Piston_Igniter_V3.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L04_Twin_Gear_Launch_V1.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L05_Twin_Gear_Launch_V2.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L06_Twin_Gear_Launch_V3.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L07_Pressure_Cannon_V1.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L08_Pressure_Cannon_V2.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L09_Pressure_Cannon_V3.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L10_Chain_Chamber_V1.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L11_Chain_Chamber_V2.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L12_Chain_Chamber_V3.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L13_Rotary_Furnace_V1.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L14_Rotary_Furnace_V2.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L15_Rotary_Furnace_V3.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L16_Servo_Catapult_V1.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L17_Servo_Catapult_V2.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L18_Servo_Catapult_V3.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L19_Mag-Lock_Ember_V1.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L20_Mag-Lock_Ember_V2.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L21_Mag-Lock_Ember_V3.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L22_Hydraulic_Ram_V1.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L23_Hydraulic_Ram_V2.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L24_Hydraulic_Ram_V3.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L25_Reactor_Pulse_V1.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L26_Reactor_Pulse_V2.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Attack/Tower_Fire_L27_Reactor_Pulse_V3.wav"),
        };
        _towerHitClips = new[]
        {
            LoadClip("Assets/Resource/Audio/SFX/Towers/Hit/Tower_Hit_Random_01_Deep_Core_Burst.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Hit/Tower_Hit_Random_02_Iron_Shock.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Hit/Tower_Hit_Random_03_Ground_Rumble.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Hit/Tower_Hit_Random_04_Furnace_Pop.wav"),
            LoadClip("Assets/Resource/Audio/SFX/Towers/Hit/Tower_Hit_Random_05_Compressed_Detonation.wav")
        };
        _monsterDeathClips = new[]
        {
            LoadClip("Assets/Resource/Audio/SFX/Enemies Exploding/death01.wav"),
            //LoadClip("Assets/Resource/Audio/SFX/Enemies Exploding/Enemies Exploding 1.wav"),
            //LoadClip("Assets/Resource/Audio/SFX/Enemies Exploding/Enemies Exploding 2.wav"),
            //LoadClip("Assets/Resource/Audio/SFX/Enemies Exploding/Enemies Exploding 3.wav"),
            //LoadClip("Assets/Resource/Audio/SFX/Enemies Exploding/Enemies Exploding 4.wav"),
            //LoadClip("Assets/Resource/Audio/SFX/Enemies Exploding/Enemies Exploding 5.wav")
        };
        _bossMonsterDeathClips = new[]
        {
            LoadClip("Assets/Resource/Audio/SFX/Enemies Exploding/deathBoss.wav")
        };
        UnityEditor.EditorUtility.SetDirty(this);
    }

    private static AudioClip LoadClip(string path)
    {
        return UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }
#endif
}
