using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 타워 상세 UI를 갱신/제어
/// </summary>
public sealed class TowerControlPanel : MonoBehaviour
{
    private static class Costs
    {
        public const int NormalConstruction = 30;
        public const int PremiumConstruction = 60;
    }

    private static class UiColors
    {
        public static readonly Color ActiveFocus = new Color(0.72f, 1f, 0.78f, 1f);
        public static readonly Color ActiveSpread = new Color(0.72f, 0.86f, 1f, 1f);
        public static readonly Color Normal = Color.white;
        public static readonly Color Disabled = new Color(0.55f, 0.55f, 0.55f, 0.82f);
        public static readonly Color PreviewBackground = new Color(0.015f, 0.035f, 0.055f, 0f);
    }

    private const int PreviewLayer = 30;

    #region 인스펙터

    [Header("게임 오브젝트 루트")]
    [SerializeField] private GameObject _root;
    [SerializeField] private Canvas _canvas;
    [Tooltip("하단 골드/스테이지/킬/라이프 상태 영역. 이 영역 위까지만 상세창을 배치")]
    [SerializeField] private RectTransform _bottomStatusArea;

    [Header("Texts")]
    [SerializeField] private TextMeshProUGUI _towerTitle;
    [SerializeField] private TextMeshProUGUI _identityStats01;
    [SerializeField] private TextMeshProUGUI _identityStats02;
    [SerializeField] private TextMeshProUGUI _identityStats03;
    [SerializeField] private TextMeshProUGUI _details;
    [SerializeField] private TextMeshProUGUI _upgradePreview;

    [Header("Preview")]
    [SerializeField] private RawImage _towerPreview;

    [Header("Buttons")]
    [SerializeField] private Button _focusButton;
    [SerializeField] private Button _spreadButton;
    [SerializeField] private Button _upgradeButton;
    [SerializeField] private Button _weaponButton;
    [SerializeField] private Button _sellButton;
    [SerializeField] private Button _closeButton;

    [Header("Button Labels")]
    [SerializeField] private TextMeshProUGUI _focusLabel;
    [SerializeField] private TextMeshProUGUI _spreadLabel;
    [SerializeField] private TextMeshProUGUI _upgradeLabel;
    [SerializeField] private TextMeshProUGUI _weaponLabel;
    [SerializeField] private TextMeshProUGUI _sellLabel;
    [SerializeField] private TextMeshProUGUI _closeLabel;

    [Header("Button Sprites")]
    [Tooltip("일반/고급 건설에 공통으로 사용하는 버튼 이미지")]
    [SerializeField] private Sprite _buildButtonSprite;
    [SerializeField] private Sprite _upgradeButtonSprite;
    [Tooltip("무기 추가 전용 이미지가 준비되기 전까지 임시 Sprite를 지정")]
    [SerializeField] private Sprite _weaponButtonSprite;

    #endregion

    private TowerSelectionManager _selection;
    private WeaponAddAttemptPanel _weaponAddAttemptPanel;

    #region 내부 변수

    private RenderTexture _previewTexture;
    private GameObject _previewTower;
    private Camera _previewCamera;
    private SphereTowerBehaviour _previewSource;
    private int _previewLevel = -1;
    private int _previewWeaponCount = -1;

    #endregion

    public void Init(TowerSelectionManager selection)
    {
        _selection = selection;

        if (!ValidateReferences())
        {
            CPrint.Error(
                "TowerControlPanel UI 참조가 없습니다 " +
                this);
            enabled = false;
            return;
        }

        WireButtons();
        ResolveWeaponAddAttemptPanel();
        FitPanelToCanvas();
        Hide();
    }

    private void Update()
    {
        if (IsVisible)
        {
            Refresh();
        }
    }

    private void OnDestroy()
    {
        UnwireButtons();
        DestroyPreviewResources();
    }

    public void Show(SphereTowerBehaviour tower)
    {
        Show(tower, Input.mousePosition);
    }

    public void Show(SphereTowerBehaviour tower, Vector2 screenPosition)
    {
        if (_root == null)
        {
            return;
        }

        _root.SetActive(tower != null);

        if (tower != null)
        {
            FitPanelToCanvas();
            CenterPanel();
            _root.transform.SetAsLastSibling();
        }

        Refresh();
    }

    public void Hide()
    {
        if (_root != null)
        {
            _root.SetActive(false);
        }

        ResolveWeaponAddAttemptPanel();

        if (_weaponAddAttemptPanel != null)
        {
            _weaponAddAttemptPanel.Hide();
        }
    }

    private bool ValidateReferences()
    {
        return _root != null &&
               _canvas != null &&
               _towerPreview != null &&
               _towerTitle != null &&
               _identityStats01 != null &&
               _identityStats02 != null &&
               _identityStats03 != null &&
               _details != null &&
               _upgradePreview != null &&
               _focusButton != null &&
               _spreadButton != null &&
               _upgradeButton != null &&
               _weaponButton != null &&
               _sellButton != null &&
               _closeButton != null &&
               _focusLabel != null &&
               _spreadLabel != null &&
               _upgradeLabel != null &&
               _weaponLabel != null &&
               _sellLabel != null &&
               _closeLabel != null;
    }

    private void WireButtons()
    {
        UnwireButtons();
        _focusButton.onClick.AddListener(SetFocusMode);
        _spreadButton.onClick.AddListener(SetSpreadMode);
        _upgradeButton.onClick.AddListener(Upgrade);
        _weaponButton.onClick.AddListener(AddWeapon);
        _sellButton.onClick.AddListener(Sell);
        _closeButton.onClick.AddListener(Close);
    }

    private void UnwireButtons()
    {
        if (_focusButton != null) _focusButton.onClick.RemoveListener(SetFocusMode);
        if (_spreadButton != null) _spreadButton.onClick.RemoveListener(SetSpreadMode);
        if (_upgradeButton != null) _upgradeButton.onClick.RemoveListener(Upgrade);
        if (_weaponButton != null) _weaponButton.onClick.RemoveListener(AddWeapon);
        if (_sellButton != null) _sellButton.onClick.RemoveListener(Sell);
        if (_closeButton != null) _closeButton.onClick.RemoveListener(Close);
    }

    #region Refresh

    private void Refresh()
    {
        SphereTowerBehaviour tower = CurrentTower;

        if (tower == null || tower.Model == null)
        {
            Hide();
            return;
        }

        bool isEmptyTower = tower.CurrentLevel == 0;

        RefreshIdentity(tower, isEmptyTower);
        RefreshStats(tower, isEmptyTower);
        RefreshActionButtons(tower, isEmptyTower);
        RefreshTargetModeButtons(tower, isEmptyTower);
        RefreshUpgradePreview(tower, isEmptyTower);
        RefreshVisualPreview(tower);
    }

    private void RefreshIdentity(SphereTowerBehaviour tower, bool isEmptyTower)
    {
        if (isEmptyTower)
        {
            _towerTitle.text = "미완성           타워";
            _identityStats01.text = "등급 미결정";
            _identityStats02.text = "무기 미장착";
            _identityStats03.text = "전투력 미결정";
            return;
        }

        _towerTitle.text = $"{tower.TierName}           타워";
        _identityStats01.text = $"레벨  {tower.CurrentLevel} / {tower.MaximumLevel}";
        _identityStats02.text = $"무기  {tower.CurrentWeaponCount} / {tower.MaximumWeaponCount}";
        _identityStats03.text = $"전투력  {tower.CombatPower:0.0}";
    }

    private void RefreshStats(SphereTowerBehaviour tower, bool isEmptyTower)
    {
        if (isEmptyTower)
        {
            _details.text =
                "건설 전에는 공격할 수 없습니다.\n\n" +
                "일반 건설: 저비용 · 상급 확률 낮음\n" +
                "고급 건설: 고비용 · 상급 확률 높음";
            return;
        }

        float totalDamage = tower.DamagePerWeapon * tower.CurrentWeaponCount;

        _details.text =
            "전투 능력치\n" +
            $"무기당 공격력: \t{tower.DamagePerWeapon:0.0}\t\t" +
            $"총 공격력: \t{totalDamage:0.0}\n" +
            $"공격 간격: \t\t{tower.AttackInterval:0.00}초\t" +
            $"공격 범위: \t{tower.CurrentAttackRange:0.0}\n" +
            $"판매가: \t\t\t{tower.CalculatedSellPrice}G";
    }

    private void RefreshActionButtons(SphereTowerBehaviour tower, bool isEmptyTower)
    {
        bool canUpgrade = tower.CurrentLevel < tower.MaximumLevel;

        if (isEmptyTower)
        {
            SetButtonSprite(_upgradeButton, _buildButtonSprite);
            SetButtonSprite(_weaponButton, _buildButtonSprite);

            _focusLabel.text = string.Empty;
            _spreadLabel.text = string.Empty;

            _sellButton.interactable = false;
            _sellLabel.text = "판매 불가";

            _upgradeButton.interactable = HasGold(Costs.NormalConstruction);
            _upgradeLabel.text = $"일반 건설 {Costs.NormalConstruction}G";

            _weaponButton.interactable = HasGold(Costs.PremiumConstruction);
            _weaponLabel.text = $"고급 건설 {Costs.PremiumConstruction}G";
            return;
        }
        else
        {
            switch (tower.TierName)
            {
                case "하급":
                    _towerTitle.faceColor = Color.gray;
                    _details.color = Color.gray;
                    break;
                case "중급":
                    _towerTitle.faceColor = Color.white;
                    _details.color = Color.white;
                    break;
                case "상급":
                    _towerTitle.faceColor = Color.yellow;
                    _details.color = Color.yellow;
                    break;
                case "최상급":
                    _towerTitle.faceColor = Color.cyan;
                    _details.color = Color.cyan;
                    break;
            }

            _focusLabel.text = "집중 공격";
            _spreadLabel.text = "분산 공격";

            TextMeshProUGUI tmpText = _upgradeButton.GetComponentInChildren<TextMeshProUGUI>();
            if (tmpText != null)
            {
                tmpText.fontSize = 16f;
            }

            TextMeshProUGUI tmpText2 = _weaponButton.GetComponentInChildren<TextMeshProUGUI>();
            if (tmpText2 != null)
            {
                tmpText2.fontSize = 16f;
            }
        }
        SetButtonSprite(_upgradeButton, _upgradeButtonSprite);
        SetButtonSprite(_weaponButton, _weaponButtonSprite != null ? _weaponButtonSprite : _upgradeButtonSprite);

        _sellButton.interactable = true;
        _sellLabel.text = $"판매";

        _upgradeButton.interactable = canUpgrade && HasGold(tower.NextUpgradeCost);
        _upgradeLabel.text = canUpgrade
            ? $"타워 강화 {tower.NextUpgradeCost}G"
            : "최대 레벨";

        _weaponButton.interactable = tower.CanAddWeapon && HasGold(tower.AddWeaponCost);
        _weaponLabel.text = tower.CanAddWeapon
            ? $"무기 추가 {tower.AddWeaponCost}G"
            : "최대 장착";
    }

    private void RefreshTargetModeButtons(SphereTowerBehaviour tower, bool isEmptyTower)
    {
        bool isFocusMode = tower.TargetingMode == ATowerBase.EnumTargetingMode.Focus;

        SetButtonTint(_focusButton, isEmptyTower ? UiColors.Disabled : isFocusMode ? UiColors.ActiveFocus : UiColors.Normal);
        SetButtonTint(_spreadButton, isEmptyTower ? UiColors.Disabled : !isFocusMode ? UiColors.ActiveSpread : UiColors.Normal);

        _focusButton.interactable = !isEmptyTower;
        _spreadButton.interactable = !isEmptyTower;
    }

    private void RefreshUpgradePreview(SphereTowerBehaviour tower, bool isEmptyTower)
    {
        if (isEmptyTower)
        {
            _upgradePreview.text =
                "일반: 저비용 / 상급 확률 낮음\n" +
                "고급: 고비용 / 상급 확률 높음";
            return;
        }

        bool canUpgrade = tower.CurrentLevel < tower.MaximumLevel;
        if (!canUpgrade)
        {
            _upgradePreview.text = "현재 타워는 최대 레벨입니다.";
            return;
        }

        _upgradePreview.text =
            $"공격력 +{tower.DamageGrowth:0.0}  ·  " +
            $"무기 {tower.CurrentWeaponCount} → {tower.NextWeaponCount}\n" +
            $"범위 {tower.CurrentAttackRange:0.0} → {tower.NextAttackRange:0.0}  ·  " +
            $"간격 {tower.AttackInterval:0.00}초 → {tower.NextAttackInterval:0.00}초";
    }

    #endregion

    #region 타워 액션

    private void Upgrade()
    {
        PlayMenuSelection();
        SphereTowerBehaviour tower = CurrentTower;

        if (tower != null)
        {
            if (tower.CurrentLevel == 0) tower.TryConstruct(Costs.NormalConstruction, false);
            else tower.TryUpgrade();
        }

        InvalidateVisualPreview();
        Refresh();
    }

    private void AddWeapon()
    {
        PlayMenuSelection();
        SphereTowerBehaviour tower = CurrentTower;

        if (tower != null)
        {
            if (tower.CurrentLevel == 0)
            {
                tower.TryConstruct(Costs.PremiumConstruction, true);
                InvalidateVisualPreview();
                Refresh();
                return;
            }

            ResolveWeaponAddAttemptPanel();
            if (_weaponAddAttemptPanel != null)
            {
                _weaponAddAttemptPanel.Show(tower);
            }
        }
    }

    private void Sell()
    {
        PlayMenuSelection();
        SphereTowerBehaviour tower = CurrentTower;
        _selection?.ClearSelection();
        if (tower != null) tower.Sell();
    }

    private void SetFocusMode() => SetTargetingMode(ATowerBase.EnumTargetingMode.Focus);
    private void SetSpreadMode() => SetTargetingMode(ATowerBase.EnumTargetingMode.Spread);

    private void SetTargetingMode(ATowerBase.EnumTargetingMode mode)
    {
        SphereTowerBehaviour tower = CurrentTower;
        if (tower == null) return;

        tower.SetTargetingMode(mode);
        PlayMenuSelection();
        Refresh();
    }

    private void Close()
    {
        PlayMenuSelection();
        _selection?.ClearSelection();
    }

    #endregion

    #region 미리보기

    private void RefreshVisualPreview(SphereTowerBehaviour source)
    {
        if (_towerPreview == null || source == null || !NeedsPreviewRefresh(source)) return;

        CachePreviewState(source);
        RecreatePreviewTower(source);
        EnsurePreviewTexture();
        EnsurePreviewCamera();
        RenderPreview();
    }

    private bool NeedsPreviewRefresh(SphereTowerBehaviour source)
    {
        return _previewSource != source ||
               _previewLevel != source.CurrentLevel ||
               _previewWeaponCount != source.CurrentWeaponCount;
    }

    private void CachePreviewState(SphereTowerBehaviour source)
    {
        _previewSource = source;
        _previewLevel = source.CurrentLevel;
        _previewWeaponCount = source.CurrentWeaponCount;
    }

    private void RecreatePreviewTower(SphereTowerBehaviour source)
    {
        if (_previewTower != null) Destroy(_previewTower);

        _previewTower = Instantiate(
    source.gameObject,
    new Vector3(0f, -1000f, 0f),
    Quaternion.Euler(0f, 155f, 0f));

        _previewTower.name = "TowerVisualPreview";

        Transform attackRangeVisual =
            _previewTower.transform.Find("AttackRangeVisual");

        if (attackRangeVisual != null)
        {
            DestroyImmediate(attackRangeVisual.gameObject);
        }

        SetLayerRecursively(_previewTower, PreviewLayer);
        DisablePreviewBehaviours(_previewTower);
        DisablePreviewColliders(_previewTower);
    }

    private void EnsurePreviewTexture()
    {
        if (_previewTexture != null) return;

        _previewTexture = new RenderTexture(512, 384, 16, RenderTextureFormat.ARGB32);
        _previewTexture.Create();
        _towerPreview.texture = _previewTexture;
    }

    private void EnsurePreviewCamera()
    {
        if (_previewCamera != null) return;

        GameObject cameraObject = new GameObject("TowerPreviewCamera");
        cameraObject.hideFlags = HideFlags.HideAndDontSave;

        _previewCamera = cameraObject.AddComponent<Camera>();
        _previewCamera.clearFlags = CameraClearFlags.SolidColor;
        _previewCamera.backgroundColor = UiColors.PreviewBackground;
        _previewCamera.orthographic = true;
        _previewCamera.orthographicSize = 3.8f;
        _previewCamera.cullingMask = 1 << PreviewLayer;
        _previewCamera.targetTexture = _previewTexture;

        CreatePreviewLight(cameraObject.transform);
    }

    private void RenderPreview()
    {
        if (_previewTower == null || _previewCamera == null || _previewTexture == null) return;

        Bounds bounds = CalculateBounds(_previewTower);
        _previewCamera.transform.position = bounds.center + new Vector3(6f, 4f, -6f);
        _previewCamera.transform.LookAt(bounds.center);

        float verticalSize = bounds.extents.y * 1.45f;
        float aspectRatio = _previewTexture.width / (float)_previewTexture.height;
        float horizontalSize = Mathf.Max(bounds.extents.x, bounds.extents.z) / aspectRatio;
        _previewCamera.orthographicSize = Mathf.Max(2.2f, verticalSize, horizontalSize);
        _previewCamera.Render();
    }

    private static void CreatePreviewLight(Transform cameraTransform)
    {
        GameObject lightObject = new GameObject("TowerPreviewLight");
        lightObject.transform.SetParent(cameraTransform, false);
        lightObject.transform.localRotation = Quaternion.Euler(45f, -35f, 0f);

        Light previewLight = lightObject.AddComponent<Light>();
        previewLight.type = LightType.Directional;
        previewLight.intensity = 1.4f;
    }

    private static void DisablePreviewBehaviours(GameObject target)
    {
        MonoBehaviour[] behaviours = target.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (MonoBehaviour behaviour in behaviours) behaviour.enabled = false;
    }

    private static void DisablePreviewColliders(GameObject target)
    {
        Collider[] colliders = target.GetComponentsInChildren<Collider>(true);
        foreach (Collider collider in colliders) collider.enabled = false;
    }

    private void InvalidateVisualPreview()
    {
        _previewSource = null;
        _previewLevel = -1;
        _previewWeaponCount = -1;
    }

    private void DestroyPreviewResources()
    {
        if (_previewTower != null) Destroy(_previewTower);
        if (_previewCamera != null) Destroy(_previewCamera.gameObject);

        if (_previewTexture != null)
        {
            _previewTexture.Release();
            Destroy(_previewTexture);
        }
    }

    #endregion

    #region Layout / helpers

    private bool IsVisible => _root != null && _root.activeSelf;
    private SphereTowerBehaviour CurrentTower => _selection != null ? _selection.SelectedTower : null;

    private static bool HasGold(int amount)
    {
        return MGameManager.Instance != null &&
               MGameManager.Instance.DefenceManager != null &&
               MGameManager.Instance.DefenceManager.Gold >= amount;
    }

    private static void PlayMenuSelection()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuSelection();
    }

    private static void SetButtonSprite(Button button, Sprite sprite)
    {
        if (button == null || sprite == null) return;
        Image image = button.targetGraphic as Image;
        if (image != null) image.sprite = sprite;
    }

    private static void SetButtonTint(Button button, Color color)
    {
        if (button == null) return;
        Image image = button.targetGraphic as Image;
        if (image != null) image.color = color;
    }

    private void ResolveWeaponAddAttemptPanel()
    {
        if (_weaponAddAttemptPanel != null)
        {
            return;
        }

        GameObject canvasObject = GameObject.Find("UI/Canvas");
        Transform panelTransform = canvasObject != null ? canvasObject.transform.Find("pnlWeaponAddAttempt") : null;
        if (panelTransform != null)
        {
            _weaponAddAttemptPanel = panelTransform.GetComponent<WeaponAddAttemptPanel>();
        }
    }

    private void FitPanelToCanvas()
    {
        if (_canvas == null || _root == null) return;

        RectTransform canvasRect = _canvas.GetComponent<RectTransform>();
        RectTransform panelRect = _root.GetComponent<RectTransform>();
        if (canvasRect == null || panelRect == null) return;

        GetAvailableVerticalRange(canvasRect, out float availableBottom, out float availableTop);

        const float verticalPadding = 10f;
        const float horizontalFitRatio = 0.94f;

        float availableHeight = Mathf.Max(1f, availableTop - availableBottom - verticalPadding * 2f);
        float availableWidth = Mathf.Max(1f, canvasRect.rect.width * horizontalFitRatio);

        float scaleByHeight = availableHeight / Mathf.Max(1f, panelRect.rect.height);
        float scaleByWidth = availableWidth / Mathf.Max(1f, panelRect.rect.width);

        float scale = Mathf.Min(1f, scaleByHeight, scaleByWidth);
        panelRect.localScale = Vector3.one * scale;
    }

    private void CenterPanel()
    {
        if (_canvas == null || _root == null) return;

        RectTransform canvasRect = _canvas.GetComponent<RectTransform>();
        RectTransform panelRect = _root.GetComponent<RectTransform>();
        if (canvasRect == null || panelRect == null) return;

        GetAvailableVerticalRange(canvasRect, out float availableBottom, out float availableTop);

        float targetCenterY = (availableBottom + availableTop) * 0.5f;
        float canvasCenterY = canvasRect.rect.center.y;

        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = new Vector2(0f, targetCenterY - canvasCenterY + 50);
    }

    private void GetAvailableVerticalRange(RectTransform canvasRect, out float bottom, out float top)
    {
        bottom = canvasRect.rect.yMin;
        top = canvasRect.rect.yMax;

        RectTransform status = _bottomStatusArea;
        if (status == null && _canvas != null)
        {
            Transform found = _canvas.transform.Find("pnlBottom");
            status = found as RectTransform;
            if (status != null) _bottomStatusArea = status;
        }

        if (status != null && status.gameObject.activeInHierarchy)
        {
            Vector3[] worldCorners = new Vector3[4];
            status.GetWorldCorners(worldCorners);

            float statusTop = float.NegativeInfinity;
            for (int i = 0; i < worldCorners.Length; i++)
            {
                Vector3 local = canvasRect.InverseTransformPoint(worldCorners[i]);
                if (local.y > statusTop) statusTop = local.y;
            }

            if (!float.IsNegativeInfinity(statusTop))
                bottom = Mathf.Clamp(statusTop, canvasRect.rect.yMin, canvasRect.rect.yMax);
        }
        else
        {
            bottom = canvasRect.rect.yMin + canvasRect.rect.height * 0.16f;
        }
    }

    private static Bounds CalculateBounds(GameObject target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        Bounds bounds = new Bounds(target.transform.position, Vector3.one);
        if (renderers.Length == 0) return bounds;

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void SetLayerRecursively(GameObject target, int layer)
    {
        target.layer = layer;
        foreach (Transform child in target.transform) SetLayerRecursively(child.gameObject, layer);
    }

    #endregion
}
