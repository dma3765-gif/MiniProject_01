using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UITitleMenuManager : MonoBehaviour
{
    private AudioManager _audioManager;
    private Button _btnOption;
    private CommonOptionsPanel _audioOptionsPanel;

#if UNITY_EDITOR
    private void OnValidate()
    {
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
        _audioManager = GetComponent<AudioManager>();
        if (_audioManager == null)
        {
            _audioManager = gameObject.AddComponent<AudioManager>();
        }
    }

    private void Start()
    {
        _audioManager.PlayMenuMusic();
        BindOptionUI();
    }

    private void OnDestroy()
    {
        if (_btnOption != null)
        {
            _btnOption.onClick.RemoveListener(ClickOption);
        }
    }

    public void ClickStart()
    {
        _audioManager.PlayMenuSelection();
        SceneManager.LoadScene("Game");
    }

    public void ClickOption()
    {
        _audioManager.PlayMenuSelection();
        if (_audioOptionsPanel != null)
        {
            _audioOptionsPanel.Show();
        }
    }

    public void ClickExit()
    {
        _audioManager.PlayMenuSelection();
        Application.Quit();
    }

    private void BindOptionUI()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            return;
        }

        Transform optionTransform = FindChildRecursive(canvas.transform, "btnOption");
        if (optionTransform != null)
        {
            _btnOption = optionTransform.GetComponent<Button>();
            if (_btnOption != null)
            {
                _btnOption.onClick.RemoveListener(ClickOption);
                _btnOption.onClick.AddListener(ClickOption);
            }
        }

        Transform panelTransform = FindChildRecursive(canvas.transform, "pnlAudioOptions");
        if (panelTransform != null)
        {
            _audioOptionsPanel = panelTransform.GetComponent<CommonOptionsPanel>();
            if (_audioOptionsPanel != null)
            {
                _audioOptionsPanel.Initialize(null);
                _audioOptionsPanel.Hide();
            }
        }
    }

    private static Transform FindChildRecursive(Transform parent, string name)
    {
        if (parent.name == name)
        {
            return parent;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindChildRecursive(parent.GetChild(i), name);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }
}
