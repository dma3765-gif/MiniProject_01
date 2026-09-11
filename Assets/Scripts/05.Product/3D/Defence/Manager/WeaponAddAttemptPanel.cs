using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class WeaponAddAttemptPanel : MonoBehaviour
{
    [SerializeField] private GameObject _root;
    [SerializeField] private TextMeshProUGUI _title;
    [SerializeField] private TextMeshProUGUI _currentWeapon;
    [SerializeField] private TextMeshProUGUI _successRate;
    [SerializeField] private TextMeshProUGUI _rateDetail;
    [SerializeField] private TextMeshProUGUI _cost;
    [SerializeField] private TextMeshProUGUI _result;
    [SerializeField] private Slider _progress;
    [SerializeField] private TextMeshProUGUI _progressText;
    [SerializeField] private Button _attemptButton;
    [SerializeField] private TextMeshProUGUI _attemptLabel;
    [SerializeField] private Button _closeButton;
    [SerializeField] private float _attemptDuration = 2f;

    private SphereTowerBehaviour _tower;
    private Coroutine _attemptRoutine;
    private bool _isAttempting;

    private void Awake()
    {
        ResolveReferences();
        WireButtons();
    }

    private void OnDestroy()
    {
        UnwireButtons();
    }

    public void Show(SphereTowerBehaviour tower)
    {
        if (tower == null || tower.Model == null || tower.CurrentLevel <= 0)
        {
            return;
        }

        ResolveReferences();
        _tower = tower;
        _root.SetActive(true);
        _root.transform.SetAsLastSibling();
        ResetAttemptView();
        Refresh();
    }

    public void Hide()
    {
        if (_attemptRoutine != null)
        {
            StopCoroutine(_attemptRoutine);
            _attemptRoutine = null;
        }

        _isAttempting = false;
        _tower = null;

        if (_root != null)
        {
            _root.SetActive(false);
        }
    }

    private void ResolveReferences()
    {
        if (_root == null)
        {
            _root = gameObject;
        }

        if (_title == null) _title = FindChild("txtTitle")?.GetComponent<TextMeshProUGUI>();
        if (_currentWeapon == null) _currentWeapon = FindChild("txtCurrentWeapon")?.GetComponent<TextMeshProUGUI>();
        if (_successRate == null) _successRate = FindChild("txtSuccessRate")?.GetComponent<TextMeshProUGUI>();
        if (_rateDetail == null) _rateDetail = FindChild("txtRateDetail")?.GetComponent<TextMeshProUGUI>();
        if (_cost == null) _cost = FindChild("txtCost")?.GetComponent<TextMeshProUGUI>();
        if (_result == null) _result = FindChild("txtResult")?.GetComponent<TextMeshProUGUI>();
        if (_progress == null) _progress = FindChild("sldProgress")?.GetComponent<Slider>();
        if (_progressText == null) _progressText = FindChild("txtProgress")?.GetComponent<TextMeshProUGUI>();
        if (_attemptButton == null) _attemptButton = FindChild("btnAttempt")?.GetComponent<Button>();
        if (_attemptLabel == null) _attemptLabel = FindChild("btnAttempt")?.GetComponentInChildren<TextMeshProUGUI>(true);
        if (_closeButton == null) _closeButton = FindChild("btnClose")?.GetComponent<Button>();
    }

    private void WireButtons()
    {
        UnwireButtons();
        if (_attemptButton != null) _attemptButton.onClick.AddListener(BeginAttempt);
        if (_closeButton != null) _closeButton.onClick.AddListener(Close);
    }

    private void UnwireButtons()
    {
        if (_attemptButton != null) _attemptButton.onClick.RemoveListener(BeginAttempt);
        if (_closeButton != null) _closeButton.onClick.RemoveListener(Close);
    }

    private void Refresh()
    {
        if (_tower == null || _tower.Model == null)
        {
            Hide();
            return;
        }

        int weaponCount = _tower.CurrentWeaponCount;
        float baseRate = Mathf.Clamp(100f - weaponCount * 10f, 0f, 100f);
        float levelPenalty = _tower.CurrentLevel * 0.2f;
        float successRate = _tower.AddWeaponSuccessRate;

        if (_title != null) _title.text = "무기 추가";
        if (_currentWeapon != null) _currentWeapon.text = $"현재 무기  {weaponCount} / {_tower.MaximumWeaponCount}";
        if (_successRate != null) _successRate.text = $"추가 성공 확률  {successRate:0.0}%";
        if (_rateDetail != null) _rateDetail.text = $"기본 확률 {baseRate:0.0}%  -  타워 레벨 보정 {levelPenalty:0.0}%";
        if (_cost != null) _cost.text = _tower.CanAddWeapon ? $"시도 비용  {_tower.AddWeaponCost}G" : "현재 레벨 최대 장착";

        bool hasGold = MGameManager.Instance != null &&
                       MGameManager.Instance.DefenceManager != null &&
                       MGameManager.Instance.DefenceManager.Gold >= _tower.AddWeaponCost;

        if (_attemptButton != null) _attemptButton.interactable = !_isAttempting && _tower.CanAddWeapon && hasGold;
        if (_attemptLabel != null) _attemptLabel.text = _isAttempting ? "추가 진행 중" : "무기 추가";
        if (_closeButton != null) _closeButton.interactable = !_isAttempting;
    }

    private void BeginAttempt()
    {
        if (_isAttempting || _tower == null || !_tower.CanAddWeapon)
        {
            return;
        }

        if (MGameManager.Instance == null ||
            MGameManager.Instance.DefenceManager == null ||
            MGameManager.Instance.DefenceManager.Gold < _tower.AddWeaponCost)
        {
            if (_result != null)
            {
                _result.text = "골드가 부족합니다";
                _result.color = new Color(1f, 0.45f, 0.35f, 1f);
            }
            Refresh();
            return;
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayEnchantTry();
        }

        _attemptRoutine = StartCoroutine(AttemptRoutine());
    }

    private IEnumerator AttemptRoutine()
    {
        _isAttempting = true;
        if (_result != null) _result.text = string.Empty;
        if (_progress != null) _progress.value = 0f;
        if (_progressText != null) _progressText.text = "0%";
        Refresh();

        float elapsed = 0f;
        float duration = Mathf.Max(0.1f, _attemptDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float normalized = Mathf.Clamp01(elapsed / duration);
            if (_progress != null) _progress.value = normalized;
            if (_progressText != null) _progressText.text = $"{Mathf.RoundToInt(normalized * 100f)}%";
            yield return null;
        }

        bool success = false;
        bool attempted = _tower != null && _tower.TryAddWeapon(out success);

        if (_progress != null) _progress.value = 1f;
        if (_progressText != null) _progressText.text = "100%";

        if (_result != null)
        {
            if (!attempted)
            {
                _result.text = "무기 추가를 시도할 수 없습니다";
                _result.color = new Color(1f, 0.55f, 0.35f, 1f);
            }
            else if (success)
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayEnchantSuccess();
                }
                _result.text = "S U C C E S S";
                _result.color = new Color(0.4f, 1f, 0.65f, 1f);
            }
            else
            {
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayEnchantFail();
                }
                _result.text = "F A I L";
                _result.color = new Color(1f, 0.35f, 0.35f, 1f);
            }
        }

        _isAttempting = false;
        _attemptRoutine = null;
        Refresh();
    }

    private void ResetAttemptView()
    {
        if (_result != null) _result.text = string.Empty;
        if (_progress != null) _progress.value = 0f;
        if (_progressText != null) _progressText.text = "0%";
    }

    private void Close()
    {
        if (_isAttempting)
        {
            return;
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMenuSelection();
        }

        Hide();
    }

    private Transform FindChild(string name)
    {
        return FindChildRecursive(_root != null ? _root.transform : transform, name);
    }

    private Transform FindChildRecursive(Transform parent, string name)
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
