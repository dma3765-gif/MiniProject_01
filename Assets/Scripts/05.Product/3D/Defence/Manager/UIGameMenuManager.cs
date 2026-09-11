using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class UIGameMenuManager : MonoBehaviour
{
    #region 인스펙터
    [Header("UI Control")]
    [SerializeField] private GameObject uiCanvas;
    #endregion

    #region 내부변수
    private GameObject _pnlLeft;
    private GameObject _pnlBottom;
    private GameObject _pnlDebugWave;
    private Button _btnBuildTower;
    private Button _btnStartWave;
    private TextMeshProUGUI _lblGold;
    private TextMeshProUGUI _lblStage;
    private TextMeshProUGUI _lblKill;
    private TextMeshProUGUI _lblLife;
    private TMP_InputField _txtDebugWaveIndex;
    private TMP_InputField _txtAddGold;
    private Button _btnDebugWave;
    private Button _btnAddGold;
    private TMP_InputField _txtGameSpeed;
    #endregion

    private void Awake()
    {
        if (uiCanvas == null)
        {
            uiCanvas = GameObject.Find("UI/Canvas");
        }

        if (uiCanvas == null)
        {
            CPrint.Error("UI Canvas 를 찾을 수 없습니다 => 인스펙터 확인", this);
            return;
        }

        _pnlLeft = uiCanvas.transform.Find("pnlLeft")?.gameObject;
        _pnlBottom = uiCanvas.transform.Find("pnlBottom")?.gameObject;
        _pnlDebugWave = uiCanvas.transform.Find("pnlLeft/pnlDebugWave")?.gameObject;

        _btnBuildTower = uiCanvas.transform.Find("pnlLeft/btnBuildTower")?.GetComponent<Button>();
        _btnStartWave = uiCanvas.transform.Find("pnlLeft/btnStartWave")?.GetComponent<Button>();

        _lblGold = uiCanvas.transform.Find("pnlBottom/lblGold")?.GetComponent<TextMeshProUGUI>();
        _lblStage = uiCanvas.transform.Find("pnlBottom/lblStage")?.GetComponent<TextMeshProUGUI>();
        _lblKill = uiCanvas.transform.Find("pnlBottom/lblKill")?.GetComponent<TextMeshProUGUI>();
        _lblLife = uiCanvas.transform.Find("pnlBottom/lblLife")?.GetComponent<TextMeshProUGUI>();
        
        _txtDebugWaveIndex = uiCanvas.transform.Find("pnlLeft/pnlDebugWave/txtWaveIndex")?.GetComponent<TMP_InputField>();
        _txtAddGold = uiCanvas.transform.Find("pnlLeft/pnlDebugWave/txtAddGold")?.GetComponent<TMP_InputField>();
        _btnDebugWave = uiCanvas.transform.Find("pnlLeft/pnlDebugWave/btnMoveWave")?.GetComponent<Button>();
        _btnAddGold = uiCanvas.transform.Find("pnlLeft/pnlDebugWave/btnAddGold")?.GetComponent<Button>();
        _txtGameSpeed = uiCanvas.transform.Find("pnlLeft/pnlDebugWave/txtGameSpeed")?.GetComponent<TMP_InputField>();

        if (_btnBuildTower != null) _btnBuildTower.onClick.AddListener(ClickBuild);
        if (_btnStartWave != null) _btnStartWave.onClick.AddListener(ClickStartWave);
        if (_btnDebugWave != null) _btnDebugWave.onClick.AddListener(ClickDebugWave);

        if (_btnAddGold != null) _btnAddGold.onClick.AddListener(() =>
        {
            if (MGameManager.Instance == null || _txtAddGold == null)
            {
                return;
            }
            if (!int.TryParse(_txtAddGold.text, out int goldToAdd))
            {
                return;
            }
            MGameManager.Instance.DefenceManager.AddGold(goldToAdd);
        });

        if (_txtGameSpeed != null)
        {
            _txtGameSpeed.onEndEdit.AddListener(ChangeGameSpeed);
        }
    }

    private void Start()
    {
        if (MGameManager.Instance == null)
        {
            return;
        }

        DefenceManager defence = MGameManager.Instance.DefenceManager;
        defence.GoldChanged += SetGold;
        defence.LivesChanged += SetLife;

        MGameManager.Instance.WaveManager.WaveStarted += OnWaveStarted;
        MGameManager.Instance.WaveManager.WaveCleared += OnWaveCleared;
        MGameManager.Instance.WaveManager.GameCleared += OnGameCleared;
        MGameManager.Instance.WaveManager.MonsterProgressChanged += OnMonsterProgressChanged;

        SetGold(defence.Gold);
        SetLife(defence.Lives);
        if (_lblStage != null) _lblStage.text = "1-1";
        if (_lblKill != null) _lblKill.text = "0";
    }

    private void Update()
    {
        bool isCtrl =
            Input.GetKey(KeyCode.LeftControl) ||
            Input.GetKey(KeyCode.RightControl);

        if (isCtrl && Input.GetKeyDown(KeyCode.C))
        {
            ToggleDebugPanel();
        }

        UpdateTowerDebugCheat();
    }

    private void UpdateTowerDebugCheat()
    {
        bool isCtrl =
            Input.GetKey(KeyCode.LeftControl) ||
            Input.GetKey(KeyCode.RightControl);

        if (isCtrl && Input.GetKeyDown(KeyCode.BackQuote))
        {
            SphereTowerBehaviour.DebugForcedTier = -1;
            SphereTowerBehaviour.DebugWeaponUpgradeResult = -1;
            MGameManager.Instance?.ResetDebugGameSpeed();

            Debug.Log("Tower Debug Cheat Reset");
            return;
        }

        if (isCtrl && Input.GetKeyDown(KeyCode.Alpha1))
        {
            SphereTowerBehaviour.DebugForcedTier = 0;
            Debug.Log("Tower Tier Cheat: 하급");
        }
        else if (isCtrl && Input.GetKeyDown(KeyCode.Alpha2))
        {
            SphereTowerBehaviour.DebugForcedTier = 1;
            Debug.Log("Tower Tier Cheat: 중급");
        }
        else if (isCtrl && Input.GetKeyDown(KeyCode.Alpha3))
        {
            SphereTowerBehaviour.DebugForcedTier = 2;
            Debug.Log("Tower Tier Cheat: 상급");
        }
        else if (isCtrl && Input.GetKeyDown(KeyCode.Alpha4))
        {
            SphereTowerBehaviour.DebugForcedTier = 3;
            Debug.Log("Tower Tier Cheat: 최상급");
        }
        else if (isCtrl && Input.GetKeyDown(KeyCode.Alpha5))
        {
            SphereTowerBehaviour.DebugWeaponUpgradeResult = 1;
            Debug.Log("Weapon Upgrade Cheat: 무조건 성공");
        }
        else if (isCtrl && Input.GetKeyDown(KeyCode.Alpha6))
        {
            SphereTowerBehaviour.DebugWeaponUpgradeResult = 0;
            Debug.Log("Weapon Upgrade Cheat: 무조건 실패");
        }
    }

    private void ToggleDebugPanel()
    {
        if (_pnlDebugWave == null)
        {
            return;
        }

        _pnlDebugWave.SetActive(
            !_pnlDebugWave.activeSelf);
    }

    private void OnDestroy()
    {
        if (MGameManager.Instance == null)
        {
            return;
        }

        MGameManager.Instance.DefenceManager.GoldChanged -= SetGold;
        MGameManager.Instance.DefenceManager.LivesChanged -= SetLife;
        MGameManager.Instance.WaveManager.WaveStarted -= OnWaveStarted;
        MGameManager.Instance.WaveManager.WaveCleared -= OnWaveCleared;
        MGameManager.Instance.WaveManager.GameCleared -= OnGameCleared;
        MGameManager.Instance.WaveManager.MonsterProgressChanged -= OnMonsterProgressChanged;
    }

    public void ClickBuild()
    {
        if (MGameManager.Instance == null || MGameManager.Instance.PlacementManager == null)
        {
            return;
        }

        MGameManager.Instance.AudioManager.PlayMenuSelection();
        MGameManager.Instance.PlacementManager.BeginPlacement();
        MGameManager.Instance.SelectionManager.ClearSelection();
    }

    public void ClickStartWave()
    {
        if (MGameManager.Instance == null)
        {
            return;
        }

        MGameManager.Instance.AudioManager.PlayMenuSelection();
        MGameManager.Instance.WaveManager.StartGame();
    }

    public void ClickDebugWave()
    {
        if (MGameManager.Instance == null || _txtDebugWaveIndex == null)
        {
            return;
        }

        if (!int.TryParse(_txtDebugWaveIndex.text, out int waveIndex))
        {
            return;
        }

        if (MGameManager.Instance.WaveManager.JumpToWaveIndex(waveIndex))
        {
            MGameManager.Instance.AudioManager.PlayMenuSelection();
        }
    }

    private void OnWaveStarted(MonsterWaveData data)
    {
        if (_btnStartWave != null) _btnStartWave.interactable = false;
        if (_lblStage != null)
        {
            if (data.IsBoss)
            {
                _lblStage.text = $"BOSS {data.Level}";
            }
            else
            {
                _lblStage.text = $"{data.Level}-{data.WaveInLevel.ToString()}";
            }
        }
        SetUI_RunMode();
    }

    private void OnWaveCleared(MonsterWaveData data)
    {
        if (!MGameManager.Instance.WaveManager.IsRunning && _btnStartWave != null)
        {
            _btnStartWave.interactable = true;
        }
    }

    private void OnMonsterProgressChanged(int total, int killed, int escaped)
    {
        if (_lblKill == null)
        {
            return;
        }

        _lblKill.text = $"{killed} / {total} ({escaped})";
    }

    private void OnGameCleared()
    {
        if (_lblStage != null) _lblStage.text = "CLEAR";
        if (_btnStartWave != null) _btnStartWave.interactable = false;
        SetUI_ReadyMode();
    }

    private void SetGold(int gold)
    {
        if (_lblGold != null) _lblGold.text = $"{gold}";
    }

    private void SetLife(int life)
    {
        if (_lblLife != null) _lblLife.text = $"{life}";
    }

    private void SetUI_EditMode()
    {
        if (_pnlBottom != null) _pnlBottom.SetActive(true);
        if (_pnlLeft != null) _pnlLeft.SetActive(false);
    }

    private void SetUI_ReadyMode()
    {
        if (_pnlBottom != null) _pnlBottom.SetActive(true);
        if (_pnlLeft != null) _pnlLeft.SetActive(true);
    }

    private void SetUI_RunMode()
    {
        if (_pnlBottom != null) _pnlBottom.SetActive(true);
        if (_pnlLeft != null) _pnlLeft.SetActive(true);
    }

    private void ChangeGameSpeed(string value)
    {
        if (MGameManager.Instance == null)
        {
            return;
        }

        if (!float.TryParse(value, out float speed))
        {
            return;
        }

        MGameManager.Instance.SetDebugGameSpeed(speed);
    }
}
