using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 옵션 패널을 관리하는 클래스입니다.
/// </summary>
public sealed class CommonOptionsPanel : MonoBehaviour
{
    [SerializeField] private Slider _musicSlider;
    [SerializeField] private Slider _uiSlider;
    [SerializeField] private Slider _sfxSlider;
    [SerializeField] private Slider _speedSlider;
    [SerializeField] private TextMeshProUGUI _musicValue;
    [SerializeField] private TextMeshProUGUI _uiValue;
    [SerializeField] private TextMeshProUGUI _sfxValue;
    [SerializeField] private TextMeshProUGUI _speedValue;
    [SerializeField] private Button _btnBack;

    private const float CONST_MAX_SPEED = 4f;

    private System.Action _backAction;
    private bool _isBound;

    private void Awake()
    {
        Bind();
    }

    private void OnDestroy()
    {
        Unbind();
    }

    public void Initialize(System.Action backAction)
    {
        _backAction = backAction;
        Bind();
        Refresh();
    }

    public void Show()
    {
        Bind();
        Refresh();
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void Bind()
    {
        if (_isBound)
        {
            return;
        }

        if (_musicSlider == null) _musicSlider = transform.Find("pnlContent/rowMusic/sldValue")?.GetComponent<Slider>();
        if (_uiSlider == null) _uiSlider = transform.Find("pnlContent/rowUI/sldValue")?.GetComponent<Slider>();
        if (_sfxSlider == null) _sfxSlider = transform.Find("pnlContent/rowSFX/sldValue")?.GetComponent<Slider>();
        if (_speedSlider == null) _speedSlider = transform.Find("pnlContent/rowSpeed/sldValue")?.GetComponent<Slider>();
        if (_musicValue == null) _musicValue = transform.Find("pnlContent/rowMusic/txtValue")?.GetComponent<TextMeshProUGUI>();
        if (_uiValue == null) _uiValue = transform.Find("pnlContent/rowUI/txtValue")?.GetComponent<TextMeshProUGUI>();
        if (_sfxValue == null) _sfxValue = transform.Find("pnlContent/rowSFX/txtValue")?.GetComponent<TextMeshProUGUI>();
        if (_speedValue == null) _speedValue = transform.Find("pnlContent/rowSpeed/txtValue")?.GetComponent<TextMeshProUGUI>();
        if (_btnBack == null) _btnBack = transform.Find("pnlContent/btnBack")?.GetComponent<Button>();

        if (_musicSlider != null) _musicSlider.onValueChanged.AddListener(OnMusicChanged);
        if (_uiSlider != null) _uiSlider.onValueChanged.AddListener(OnUIChanged);
        if (_sfxSlider != null) _sfxSlider.onValueChanged.AddListener(OnSFXChanged);
        if (_speedSlider != null)
        {
            _speedSlider.minValue = 1f;
            _speedSlider.maxValue = CONST_MAX_SPEED;
            _speedSlider.wholeNumbers = true;
            _speedSlider.onValueChanged.AddListener(OnSpeedChanged);
        }
        if (_btnBack != null) _btnBack.onClick.AddListener(OnBack);

        _isBound = true;
    }

    private void Unbind()
    {
        if (!_isBound)
        {
            return;
        }

        if (_musicSlider != null) _musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
        if (_uiSlider != null) _uiSlider.onValueChanged.RemoveListener(OnUIChanged);
        if (_sfxSlider != null) _sfxSlider.onValueChanged.RemoveListener(OnSFXChanged);
        if (_speedSlider != null) _speedSlider.onValueChanged.RemoveListener(OnSpeedChanged);
        if (_btnBack != null) _btnBack.onClick.RemoveListener(OnBack);

        _isBound = false;
    }

    private void Refresh()
    {
        if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(AudioManager.MusicVolumePercent * 100f);
        if (_uiSlider != null) _uiSlider.SetValueWithoutNotify(AudioManager.UIVolumePercent * 100f);
        if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(AudioManager.SFXVolumePercent * 100f);
        if (_speedSlider != null)
        {
            float speed =
                MGameManager.Instance != null
                    ? MGameManager.Instance.GameSpeed
                    : MGameManager.SavedGameSpeed;

            _speedSlider.SetValueWithoutNotify(
                speed);
        }
        UpdateValueText();
    }

    private void OnMusicChanged(float value)
    {
        AudioManager.SetMusicVolumePercent(value / 100f);
        UpdateValueText();
    }

    private void OnUIChanged(float value)
    {
        AudioManager.SetUIVolumePercent(value / 100f);
        UpdateValueText();
    }

    private void OnSFXChanged(float value)
    {
        AudioManager.SetSFXVolumePercent(value / 100f);
        UpdateValueText();
    }

    private void OnSpeedChanged(float value)
    {
        float speed =
            Mathf.Clamp(
                Mathf.Round(value),
                1f,
                4f);

        if (MGameManager.Instance != null)
        {
            MGameManager.Instance.SetGameSpeed(
                speed);
        }
        else
        {
            MGameManager.SaveGameSpeed(
                speed);
        }

        if (_speedValue != null)
        {
            _speedValue.text =
                speed.ToString("0") + "x";
        }
    }

    private void OnBack()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMenuSelection();
        }

        Hide();
        _backAction?.Invoke();
    }

    private void UpdateValueText()
    {
        if (_musicValue != null) _musicValue.text = Mathf.RoundToInt(AudioManager.MusicVolumePercent * 100f) + "%";
        if (_uiValue != null) _uiValue.text = Mathf.RoundToInt(AudioManager.UIVolumePercent * 100f) + "%";
        if (_sfxValue != null) _sfxValue.text = Mathf.RoundToInt(AudioManager.SFXVolumePercent * 100f) + "%";
        if (_speedValue != null)
        {
            float speed =
                MGameManager.Instance != null
                    ? MGameManager.Instance.GameSpeed
                    : MGameManager.SavedGameSpeed;

            _speedValue.text =
                speed.ToString("0") + "x";
        }
    }
}
