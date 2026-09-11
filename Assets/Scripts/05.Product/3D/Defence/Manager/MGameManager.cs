using UnityEngine;
using TMPro;

/// <summary>
/// 게임 매니저 클래스
/// </summary>
public class MGameManager : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float _gameSpeed = 1f;

    [SerializeField] private int _initialGold = 100;
    [SerializeField] private int _initialLives = 10;

    [Header("Tower Placement")]
    [SerializeField] private GameObject _towerPrefab;
    [SerializeField] private Camera _placementCamera;
    [SerializeField, Min(0f)] private float _towerSpacing = 2f;
    [SerializeField] private float _placementHeightOffset = 0f;
    [SerializeField, Min(1)] private int _placementSnapDivision = 4;

    [Header("UI")]
    [Tooltip("Assign Resource/Font/NotoSansKR-VariableFont_wght SDF.asset.")]
    [SerializeField] private TMP_FontAsset _uiFont;

    [Header("Audio")]
    [Tooltip("게임 씬용 배경음입니다. 빌드에 포함되도록 씬에서 직접 참조합니다.")]
    [SerializeField] private AudioClip _gameMusicClip;

    private bool _isPaused;
    private const string GameSpeedKey = "GameSpeed";

    public static MGameManager Instance { get; private set; }

    public static float SavedGameSpeed
    {
        get
        {
            return Mathf.Clamp(
                PlayerPrefs.GetFloat(
                    GameSpeedKey,
                    1f),
                1f,
                4f);
        }
    }

    public DefenceManager DefenceManager { get; private set; }
    public MonsterWaveManager WaveManager { get; private set; }
    public TowerPlacementManager PlacementManager { get; private set; }
    public TowerSelectionManager SelectionManager { get; private set; }
    public AudioManager AudioManager { get; private set; }
    public GameStateMenuManager StateMenuManager { get; private set; }
    public TMP_FontAsset UIFont { get { return _uiFont; } }
    public float GameSpeed
    {
        get { return _gameSpeed; }
    }
    public bool IsPaused
    {
        get { return _isPaused; }
    }


#if UNITY_EDITOR
    private void OnValidate()
    {
        if (_uiFont == null)
        {
            _uiFont = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resource/Font/NotoSansKR-VariableFont_wght SDF.asset");
        }

        if (_gameMusicClip == null)
        {
            _gameMusicClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resource/Audio/Music/Game Music.mp3");
        }

        AudioManager audioManager = GetComponent<AudioManager>();
        if (audioManager == null)
        {
            audioManager = gameObject.AddComponent<AudioManager>();
        }
        audioManager.ApplyDefaultClipsInEditor();
    }
#endif

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        _gameSpeed = Mathf.Clamp(PlayerPrefs.GetFloat(GameSpeedKey, _gameSpeed), 1f, 4f);

        AudioManager = GetComponent<AudioManager>();
        if (AudioManager == null)
        {
            AudioManager = gameObject.AddComponent<AudioManager>();
        }
        AudioManager.SetGameMusicClip(_gameMusicClip);
        DefenceManager = new DefenceManager(_initialGold, _initialLives);
        DefenceManager.Init();

        WaveManager = GetComponent<MonsterWaveManager>();
        if (WaveManager == null)
        {
            WaveManager = gameObject.AddComponent<MonsterWaveManager>();
        }
        WaveManager.Init();

        PlacementManager = GetComponent<TowerPlacementManager>();
        if (PlacementManager == null)
        {
            PlacementManager = gameObject.AddComponent<TowerPlacementManager>();
        }
        PlacementManager.Init(_towerPrefab, _placementCamera, _towerSpacing, _placementHeightOffset, _placementSnapDivision);

        SelectionManager = GetComponent<TowerSelectionManager>();
        if (SelectionManager == null)
        {
            SelectionManager = gameObject.AddComponent<TowerSelectionManager>();
        }
        SelectionManager.Init(_placementCamera);

        StateMenuManager = GetComponent<GameStateMenuManager>();
        if (StateMenuManager == null)
        {
            StateMenuManager = gameObject.AddComponent<GameStateMenuManager>();
        }

        SetGameSpeed(_gameSpeed);
    }

    private void Start()
    {
        AudioManager.PlayGameMusic();
        DefenceManager.Main();
        SetGameSpeed(_gameSpeed);
    }

    private void Update()
    {
        DefenceManager.Tick(Time.deltaTime);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public static void SaveGameSpeed(float speed)
    {
        float savedSpeed =
            Mathf.Clamp(
                Mathf.Round(speed),
                1f,
                4f);

        PlayerPrefs.SetFloat(
            GameSpeedKey,
            savedSpeed);

        PlayerPrefs.Save();
    }

    public void SetGameSpeed(float speed)
    {
        _gameSpeed =
            Mathf.Clamp(
                Mathf.Round(speed),
                1f,
                4f);

        SaveGameSpeed(_gameSpeed);

        if (!_isPaused)
        {
            Time.timeScale =
                _gameSpeed;
        }
    }

    public void SetDebugGameSpeed(float speed)
    {
        _gameSpeed =
            Mathf.Max(
                0.1f,
                speed);

        if (!_isPaused)
        {
            Time.timeScale = _gameSpeed;
        }
    }

    public void ResetDebugGameSpeed()
    {
        _gameSpeed = SavedGameSpeed;

        if (!_isPaused)
        {
            Time.timeScale = _gameSpeed;
        }
    }

    public void PauseGame()
    {
        _isPaused = true;
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        _isPaused = false;
        Time.timeScale = _gameSpeed;
    }
}
