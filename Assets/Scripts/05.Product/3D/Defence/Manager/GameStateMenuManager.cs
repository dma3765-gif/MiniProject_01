using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GameStateMenuManager : MonoBehaviour
{
    [SerializeField] private string _titleSceneName = "Menu";

    private GameObject _menuRoot;
    private TextMeshProUGUI _txtResult;
    private Button _btnContinue;
    private Button _btnRestart;
    private Button _btnTitle;
    private Button _btnOption;
    private CommonOptionsPanel _audioOptionsPanel;
    private DefenceManager _defenceManager;
    private MonsterWaveManager _waveManager;
    private bool _isResult;

    private void Start()
    {
        BindUI();

        if (MGameManager.Instance == null)
        {
            return;
        }

        _defenceManager = MGameManager.Instance.DefenceManager;
        _waveManager = MGameManager.Instance.WaveManager;

        _defenceManager.GameLost += OnGameLost;
        _waveManager.GameCleared += OnGameCleared;

        HideMenu();
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
        {
            return;
        }

        if (_audioOptionsPanel != null &&
            _audioOptionsPanel.gameObject.activeSelf)
        {
            CloseOptions();
            return;
        }

        if (_isResult)
        {
            ShowResultMenu();
            return;
        }

        if (_menuRoot != null &&
            _menuRoot.activeSelf)
        {
            ContinueGame();
        }
        else
        {
            ShowPauseMenu();
        }
    }

    private void OnDestroy()
    {
        if (_btnContinue != null)
        {
            _btnContinue.onClick.RemoveListener(
                ContinueGame);
        }

        if (_btnRestart != null)
        {
            _btnRestart.onClick.RemoveListener(
                RestartGame);
        }

        if (_btnTitle != null)
        {
            _btnTitle.onClick.RemoveListener(
                GoTitle);
        }

        if (_btnOption != null)
        {
            _btnOption.onClick.RemoveListener(
                ShowOptions);
        }

        if (_defenceManager != null)
        {
            _defenceManager.GameLost -= OnGameLost;
        }

        if (_waveManager != null)
        {
            _waveManager.GameCleared -= OnGameCleared;
        }
    }

    public void ContinueGame()
    {
        if (_isResult)
        {
            return;
        }

        if (MGameManager.Instance != null)
        {
            MGameManager.Instance.AudioManager.PlayMenuSelection();
            MGameManager.Instance.ResumeGame();
        }

        HideMenu();
    }

    public void RestartGame()
    {
        if (MGameManager.Instance != null)
        {
            MGameManager.Instance.AudioManager.PlayMenuSelection();
            MGameManager.Instance.ResumeGame();
        }

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name);
    }

    public void ShowOptions()
    {
        if (_audioOptionsPanel == null)
        {
            return;
        }

        if (MGameManager.Instance != null)
        {
            MGameManager.Instance.AudioManager.PlayMenuSelection();
        }

        _audioOptionsPanel.Show();
    }

    public void CloseOptions()
    {
        if (_audioOptionsPanel != null)
        {
            _audioOptionsPanel.Hide();
        }
    }

    public void GoTitle()
    {
        if (MGameManager.Instance != null)
        {
            MGameManager.Instance.AudioManager.PlayMenuSelection();
            MGameManager.Instance.ResumeGame();
        }

        SceneManager.LoadScene(
            _titleSceneName);
    }

    private void BindUI()
    {
        GameObject canvas =
            GameObject.Find("UI/Canvas");

        if (canvas == null)
        {
            return;
        }

        Transform menuRoot =
            canvas.transform.Find(
                "pnlGameStateMenu");

        if (menuRoot == null)
        {
            return;
        }

        _menuRoot = menuRoot.gameObject;

        _txtResult =
            FindChild("txtResult")
                ?.GetComponent<TextMeshProUGUI>();

        _btnContinue =
            FindChild("btnContinue")
                ?.GetComponent<Button>();

        _btnRestart =
            FindChild("btnRestart")
                ?.GetComponent<Button>();

        _btnTitle =
            FindChild("btnTitle")
                ?.GetComponent<Button>();

        _btnOption =
            FindChild("btnOption")
                ?.GetComponent<Button>();

        if (_btnContinue != null)
        {
            _btnContinue.onClick.AddListener(
                ContinueGame);
        }

        if (_btnRestart != null)
        {
            _btnRestart.onClick.AddListener(
                RestartGame);
        }

        if (_btnTitle != null)
        {
            _btnTitle.onClick.AddListener(
                GoTitle);
        }

        if (_btnOption != null)
        {
            _btnOption.onClick.AddListener(
                ShowOptions);
        }

        Transform panelTransform =
            FindChildRecursive(
                canvas.transform,
                "pnlAudioOptions");

        if (panelTransform != null)
        {
            _audioOptionsPanel =
                panelTransform
                    .GetComponent<CommonOptionsPanel>();

            if (_audioOptionsPanel != null)
            {
                _audioOptionsPanel.Initialize(
                    CloseOptions);

                _audioOptionsPanel.Hide();
            }
        }
    }

    private void OnGameCleared()
    {
        _isResult = true;

        if (_txtResult != null)
        {
            _txtResult.text =
                "V I C T O R Y";

            _txtResult.gameObject.SetActive(
                true);
        }

        ShowResultMenu();
    }

    private void OnGameLost()
    {
        _isResult = true;

        if (_txtResult != null)
        {
            _txtResult.text =
                "G A M E   O V E R";

            _txtResult.gameObject.SetActive(
                true);
        }

        ShowResultMenu();
    }

    private void ShowPauseMenu()
    {
        if (_menuRoot == null)
        {
            return;
        }

        _isResult = false;

        _menuRoot.SetActive(true);

        if (_txtResult != null)
        {
            _txtResult.gameObject.SetActive(
                false);
        }

        if (_btnContinue != null)
        {
            _btnContinue.gameObject.SetActive(
                true);
        }

        if (_btnRestart != null)
        {
            _btnRestart.gameObject.SetActive(
                false);
        }

        if (_btnTitle != null)
        {
            _btnTitle.gameObject.SetActive(
                true);
        }

        if (_btnOption != null)
        {
            _btnOption.gameObject.SetActive(
                true);
        }

        if (MGameManager.Instance != null)
        {
            MGameManager.Instance.PauseGame();
        }
    }

    private void ShowResultMenu()
    {
        if (_menuRoot == null)
        {
            return;
        }

        _menuRoot.SetActive(true);

        if (_btnContinue != null)
        {
            _btnContinue.gameObject.SetActive(
                false);
        }

        if (_btnRestart != null)
        {
            _btnRestart.gameObject.SetActive(
                true);
        }

        if (_btnTitle != null)
        {
            _btnTitle.gameObject.SetActive(
                true);
        }

        if (_btnOption != null)
        {
            _btnOption.gameObject.SetActive(
                true);
        }

        if (MGameManager.Instance != null)
        {
            MGameManager.Instance.PauseGame();
        }
    }

    private void HideMenu()
    {
        if (_menuRoot != null)
        {
            _menuRoot.SetActive(false);
        }
    }

    private Transform FindChild(
        string name)
    {
        if (_menuRoot == null)
        {
            return null;
        }

        return FindChildRecursive(
            _menuRoot.transform,
            name);
    }

    private static Transform FindChildRecursive(
        Transform parent,
        string name)
    {
        if (parent.name == name)
        {
            return parent;
        }

        for (int i = 0;
             i < parent.childCount;
             i++)
        {
            Transform found =
                FindChildRecursive(
                    parent.GetChild(i),
                    name);

            if (found != null)
            {
                return found;
            }
        }

        return null;
    }
}