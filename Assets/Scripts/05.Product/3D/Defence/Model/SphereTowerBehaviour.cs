using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 타워 뷰와 SphereTower 모델을 연결 및 무기 생성/관리
/// </summary>
public sealed class SphereTowerBehaviour : MonoBehaviour
{
    public static int DebugForcedTier = -1;
    public static int DebugWeaponUpgradeResult = -1;

    private const int MaxWeaponCount = 10;
    private const string MaterialFolder = "Assets/Resource/Tower/Materials";

    [Serializable]
    private struct StructLevelUpgrade
    {
        [Min(0)] public int UpgradeCost;
        [Range(0, MaxWeaponCount)] public int WeaponCount;
        [Min(0f)] public float AttackRangeBonus;
        [Range(0.1f, 3f)] public float AttackIntervalMultiplier;
    }

    #region 인스펙터
    [Header("Tower")]
    [SerializeField, Min(0f)] private float _attackRange = 40f;
    [SerializeField, Min(0)] private int _sellPrice = 50;
    [SerializeField, Range(0, ATowerBase.MaxLevel)] private int _level;
    [SerializeField, HideInInspector] private Material[] _levelMaterials;

    [Header("Progression")]
    [SerializeField, Min(0f)] private float _baseDamageMin = 45f;
    [SerializeField, Min(0f)] private float _baseDamageMax = 80f;
    [SerializeField, Min(0f)] private float _damageGrowthMin = 7f;
    [SerializeField, Min(0f)] private float _damageGrowthMax = 15f;
    [SerializeField, Min(0f)] private float _sellInvestmentRate = 0.65f;
    [SerializeField, Min(0f)] private float _combatValueRate = 0.25f;
    [SerializeField, Min(0.01f)] private float _attackSpeedDamageReferenceInterval = 2.25f;
    [SerializeField] private float[] _tierDamageMultipliers = { 1f, 1.12f, 1.25f, 1.45f };
    [SerializeField] private float[] _tierAttackRangeBonus = { 0f, 5f, 10f, 15f };
    [SerializeField] private StructLevelUpgrade[] _upgradeLevels;

    [Header("Orbit")]
    [SerializeField, Min(0f)] private float _orbitRadius = 1.5f;
    [SerializeField, Min(0f)] private float _orbitClearance = 0.5f;
    [SerializeField] private bool _fitOrbitToTowerBase = true;
    [SerializeField] private float _rotationSpeed = 60f;

    [Header("Weapons (1 - 10)")]
    [SerializeField] private GameObject[] _weaponPrefabs;
    [SerializeField, Min(0f)] private float _damage = 1f;
    [SerializeField, Min(0.01f)] private float _attackInterval = 0.5f;
    [SerializeField, Min(0.01f)] private float _projectileSpeed = 80f;
    [SerializeField, Min(0.01f)] private float _projectileSpeedMin = 23f;
    [SerializeField, Min(0.01f)] private float _projectileSpeedReferenceInterval = 2.5f;
    [SerializeField, Min(1f)] private float _arcHeight = 1f;
    [SerializeField, Min(0f)] private float _boostTime = 0.5f;
    [SerializeField, Min(0f)] private float _boostVerticalSpeed = 20f;
    [SerializeField] private Color _HitEffectBaseColor = new Color32(165, 76, 32, 255);
    [SerializeField] private Color _ProjectileEffectBaseColor = new Color32(255, 124, 61, 255);
    [Tooltip("하급부터 최상급 순서의 이펙트 밝기 배율입니다. 레벨 27에서 가장 강하게 적용됩니다.")]
    [SerializeField] private float[] _tierEffectBrightnessMultipliers = { 0.75f, 1f, 1.3f, 1.65f };
    [SerializeField] private ProjectileBehaviour _projectilePrefab;

    #endregion    

    public SphereTower Model { get; private set; }
    public int CurrentLevel
    {
        get
        {
            return Model != null ? Model.Level : _level;
        }
    }

    public int CurrentWeaponCount
    {
        get
        {
            return _weaponBindings.Count;
        }
    }

    public int MaximumWeaponCount
    {
        get
        {
            return GetLevelData(CurrentLevel).WeaponCount;
        }
    }

    public bool CanAddWeapon
    {
        get
        {
            return CurrentWeaponCount < MaximumWeaponCount && CurrentWeaponCount < MaxWeaponCount;
        }
    }

    public float DamagePerWeapon
    {
        get
        {
            return _rolledBaseDamage + _rolledDamageGrowth * GetBalanceLevel(CurrentLevel);
        }
    }

    public float AttackInterval
    {
        get
        {
            float baseInterval =
                _rolledBaseAttackInterval > 0f
                    ? _rolledBaseAttackInterval
                    : _attackInterval;

            return baseInterval *
                GetLevelData(CurrentLevel).AttackIntervalMultiplier;
        }
    }

    public float CurrentAttackRange
    {
        get
        {
            float baseRange =
                _attackRange +
                GetLevelData(CurrentLevel).AttackRangeBonus;

            return baseRange +
                GetTierAttackRangeBonus();
        }
    }

    public int NextUpgradeCost
    {
        get
        {
            return CurrentLevel >= MaximumLevel ? 0 : Mathf.RoundToInt(GetLevelData(CurrentLevel + 1).UpgradeCost * TierCostMultiplier);
        }
    }

    public int AddWeaponCost
    {
        get
        {
            if (!CanAddWeapon)
            {
                return 0;
            }

            int normalCost =
                Mathf.RoundToInt(
                    (20 + CurrentLevel * 12) *
                    TierCostMultiplier);

            float costRate =
                Mathf.Max(
                    0.1f,
                    1f - (_weaponAddFailureCount * 0.1f));

            return Mathf.Max(
                1,
                Mathf.RoundToInt(
                    normalCost *
                    costRate));
        }
    }
    public float AddWeaponSuccessRate { get { return Mathf.Clamp(100f - CurrentWeaponCount * 10f - CurrentLevel * 0.2f, 0f, 100f); } }
    public int NextWeaponCount { get { return CurrentLevel >= MaximumLevel ? CurrentWeaponCount : GetLevelData(CurrentLevel + 1).WeaponCount; } }
    public float NextAttackRange
    {
        get
        {
            if (CurrentLevel >= MaximumLevel)
            {
                return CurrentAttackRange;
            }

            float baseRange =
                _attackRange +
                GetLevelData(CurrentLevel + 1).AttackRangeBonus;

            return baseRange +
                GetTierAttackRangeBonus();
        }
    }
    public float NextAttackInterval
    {
        get
        {
            if (CurrentLevel >= MaximumLevel)
            {
                return AttackInterval;
            }

            float baseInterval =
                _rolledBaseAttackInterval > 0f
                    ? _rolledBaseAttackInterval
                    : _attackInterval;

            return baseInterval *
                GetLevelData(CurrentLevel + 1).AttackIntervalMultiplier;
        }
    }

    public float DamageGrowth { get { return _rolledDamageGrowth; } }
    public int MaximumLevel { get { return ATowerBase.MaxLevel; } }
    public string TierName { get { return GetTierName(); } }
    public ATowerBase.EnumTargetingMode TargetingMode { get { return Model != null ? Model.CurrentTargetingMode : ATowerBase.EnumTargetingMode.Focus; } }
    public float CombatPower { get { return CurrentWeaponCount == 0 ? 0f : DamagePerWeapon * CurrentWeaponCount * (1f / AttackInterval) * Mathf.Max(1f, CurrentAttackRange / 5f); } }
    public int CalculatedSellPrice { get { return Mathf.Max(0, Mathf.FloorToInt(_totalInvestment * 0.5f)); } }

    #region 내부 변수
    private readonly List<WeaponBinding> _weaponBindings = new List<WeaponBinding>();
    private Transform _middlePivot;
    private Transform _towerBase;
    private Transform _towerBottom;
    private Transform _weaponsRoot;
    private Material _levelMaterial;
    private float _rolledBaseDamage;
    private float _rolledDamageGrowth;
    private float _rolledBaseAttackInterval;
    private int _rolledTierIndex = -1;
    private int _totalInvestment;
    private bool _premiumConstruction;
    private int _constructionCost;
    private float _weaponFirePhaseOffset;
    private int _weaponAddFailureCount;

    private GameObject _attackRangeObject;
    private MeshRenderer _attackRangeRenderer;
    private Material _attackRangeMaterial;
    private Light _tierLight;
    #endregion

    private float TierCostMultiplier
    {
        get
        {
            switch (GetTierIndex())
            {
                case 1: return 1.3f;
                case 2: return 1.7f;
                case 3: return 2.2f;
                default: return 1f;
            }
        }
    }

    private sealed class WeaponBinding
    {
        public TowerWeapon Model;
        public Transform View;
        public Action<Projectile> ProjectileHandler;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        CacheLevelMaterialsInEditor();
        if (CacheHierarchy())
        {
            ApplyLevelMaterial();
        }
    }
#endif

    private void Awake()
    {
        CacheHierarchy();
        ApplyLevelMaterial();
        EnsureSelectionCollider();
    }

    private void Start()
    {
        if (MGameManager.Instance == null)
        {
            CPrint.Error("MGameManager 인스턴스 확인", this);
            enabled = false;
            return;
        }

        if (!CacheHierarchy())
        {
            enabled = false;
            return;
        }

        _level = 0;
        Vector3 position = transform.position;
        Model = new SphereTower(
            new WorldPosition(position.x, position.y, position.z),
            _level,
            _attackRange,
            _sellPrice);

        _totalInvestment = 0;
        _rolledBaseDamage = 0f;
        _rolledDamageGrowth = 0f;
        _rolledBaseAttackInterval = 0f;
        _rolledTierIndex = -1;
        ApplyCurrentLevel();
        MGameManager.Instance.DefenceManager.AddTower(Model);
    }

    private void Update()
    {
        if (_middlePivot != null)
        {
            _middlePivot.Rotate(0f, _rotationSpeed * Time.deltaTime, 0f, Space.Self);
        }
    }

    private float GetProjectileSpeed()
    {
        float attackInterval = Mathf.Max(0.01f, AttackInterval);

        float speedRate =
            1f -
            Mathf.Clamp01(
                attackInterval /
                _projectileSpeedReferenceInterval
            );

        speedRate =
            Mathf.SmoothStep(
                0f,
                1f,
                speedRate
            );

        return Mathf.Lerp(
            _projectileSpeedMin,
            _projectileSpeed,
            speedRate
        );
    }

    public void SetAttackRangeVisible(bool visible)
    {
        if (CurrentLevel <= 0)
        {
            visible = false;
        }

        EnsureAttackRangeVisual();

        if (_attackRangeObject != null)
        {
            _attackRangeObject.SetActive(visible);
        }
    }

    private void EnsureAttackRangeVisual()
    {
        if (_attackRangeObject != null)
        {
            UpdateAttackRangeVisual();
            return;
        }

        _attackRangeObject = new GameObject("AttackRangeVisual");
        _attackRangeObject.layer = LayerMask.NameToLayer("Ignore Raycast");
        _attackRangeObject.transform.SetParent(transform, false);

        MeshFilter meshFilter = _attackRangeObject.AddComponent<MeshFilter>();
        _attackRangeRenderer = _attackRangeObject.AddComponent<MeshRenderer>();

        meshFilter.sharedMesh = CreateRangeMesh(64);

        Shader shader = Shader.Find("Sprites/Default");

        _attackRangeMaterial = new Material(shader);
        _attackRangeMaterial.color = new Color(
            0.55f,
            0.55f,
            0.55f,
            0.20f
        );

        _attackRangeRenderer.material = _attackRangeMaterial;

        UpdateAttackRangeVisual();

        _attackRangeObject.SetActive(false);
    }

    private float GetTierAttackRangeBonus()
    {
        int tierIndex = GetTierIndex();

        if (_tierAttackRangeBonus == null ||
            tierIndex < 0 ||
            tierIndex >= _tierAttackRangeBonus.Length)
        {
            return 0f;
        }

        return _tierAttackRangeBonus[tierIndex];
    }
    private Mesh CreateRangeMesh(int segmentCount)
    {
        Mesh mesh = new Mesh();

        Vector3[] vertices = new Vector3[segmentCount + 1];
        int[] triangles = new int[segmentCount * 3];

        vertices[0] = Vector3.zero;

        for (int i = 0; i < segmentCount; i++)
        {
            float angle =
                Mathf.PI * 2f *
                i /
                segmentCount;

            vertices[i + 1] = new Vector3(
                Mathf.Cos(angle),
                0f,
                Mathf.Sin(angle)
            );
        }

        for (int i = 0; i < segmentCount; i++)
        {
            int next = (i + 1) % segmentCount;

            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = next + 1;
            triangles[i * 3 + 2] = i + 1;
        }

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    private void UpdateAttackRangeVisual()
    {
        if (_attackRangeObject == null)
        {
            return;
        }

        float range = CurrentAttackRange;

        _attackRangeObject.transform.localPosition =
            new Vector3(0f, 0.08f, 0f);

        Vector3 parentScale = transform.lossyScale;

        float scaleX =
            Mathf.Abs(parentScale.x) > 0.0001f
                ? range / Mathf.Abs(parentScale.x)
                : range;

        float scaleZ =
            Mathf.Abs(parentScale.z) > 0.0001f
                ? range / Mathf.Abs(parentScale.z)
                : range;

        _attackRangeObject.transform.localScale =
            new Vector3(
                scaleX,
                1f,
                scaleZ
            );
    }

    public void Sell()
    {
        if (Model == null)
        {
            return;
        }

        Model.ApplyUpgrade(CurrentLevel, CurrentAttackRange, CalculatedSellPrice);

        Model.Sell();

        Collider[] colliderArray = GetComponentsInChildren<Collider>(true);

        for (int i = 0; i < colliderArray.Length; i++)
        {
            colliderArray[i].enabled = false;
        }

        Destroy(gameObject);
    }

    public bool TryUpgrade()
    {
        if (Model == null || CurrentLevel >= MaximumLevel || MGameManager.Instance == null)
        {
            return false;
        }

        int cost = NextUpgradeCost;
        if (!MGameManager.Instance.DefenceManager.TrySpendGold(cost))
        {
            return false;
        }

        _totalInvestment += cost;
        _level = CurrentLevel + 1;
        ApplyCurrentLevel();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayTowerUpgrade();
        return true;
    }

    public bool TryAddWeapon()
    {
        bool success;
        return TryAddWeapon(out success) && success;
    }

    public bool TryAddWeapon(out bool success)
    {
        success = false;

        if (Model == null || !CanAddWeapon || MGameManager.Instance == null)
        {
            return false;
        }

        int cost = AddWeaponCost;
        if (!MGameManager.Instance.DefenceManager.TrySpendGold(cost))
        {
            return false;
        }

        if (DebugWeaponUpgradeResult == 1)
        {
            success = true;
        }
        else if (DebugWeaponUpgradeResult == 0)
        {
            success = false;
        }
        else
        {
            success = UnityEngine.Random.value * 100f < AddWeaponSuccessRate;
        }

        if (!success)
        {
            _weaponAddFailureCount++;
            return true;
        }

        _weaponAddFailureCount = 0;
        _totalInvestment += cost;
        CreateWeapons(CurrentWeaponCount + 1);
        return true;
    }

    public void SetTargetingMode(ATowerBase.EnumTargetingMode targetingMode)
    {
        if (Model != null)
        {
            Model.SetTargetingMode(targetingMode);
        }
    }

    public bool TryConstruct(int constructionCost, bool premiumConstruction)
    {
        if (Model == null || CurrentLevel != 0 || MGameManager.Instance == null)
        {
            return false;
        }

        constructionCost = Mathf.Max(0, constructionCost);
        if (!MGameManager.Instance.DefenceManager.TrySpendGold(constructionCost))
        {
            return false;
        }

        _constructionCost = constructionCost;
        _premiumConstruction = premiumConstruction;
        _totalInvestment = constructionCost;
        RollPermanentStats();
        _level = 1;
        ApplyCurrentLevel();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayTowerConstruction();
        return true;
    }

    public void ConfigureConstruction(int constructionCost, bool premiumConstruction)
    {
        _constructionCost = Mathf.Max(0, constructionCost);
        _premiumConstruction = premiumConstruction;
    }

    private void OnDestroy()
    {
        for (int i = 0; i < _weaponBindings.Count; i++)
        {
            WeaponBinding binding = _weaponBindings[i];
            binding.Model.ProjectileCreated -= binding.ProjectileHandler;
        }

        _weaponBindings.Clear();
    }

    private bool CacheHierarchy()
    {
        _middlePivot = transform.Find("MiddlePivot");
        _towerBottom = transform.Find("TowerBottom");
        _towerBase = _middlePivot != null ? _middlePivot.Find("TowerBase") : null;
        _weaponsRoot = _middlePivot != null ? _middlePivot.Find("Weapons") : null;

        if (_middlePivot == null || _towerBottom == null || _towerBase == null || _weaponsRoot == null)
        {
            CPrint.Error("TowerBottom, MiddlePivot/TowerBase, MiddlePivot/Weapons 확인", this);
            return false;
        }

        return true;
    }

    private void ApplyCurrentLevel()
    {
        StructLevelUpgrade data = GetLevelData(_level);
        Model.ApplyUpgrade(_level, CurrentAttackRange, CalculatedSellPrice);
        ApplyLevelMaterial();

        CreateWeapons(_level > 0 && _weaponBindings.Count == 0 ? Mathf.Min(1, data.WeaponCount) : _weaponBindings.Count);
        for (int i = 0; i < _weaponBindings.Count; i++)
        {
            _weaponBindings[i].Model.SetDamage(DamagePerWeapon);

            _weaponBindings[i].Model.SetAttackInterval(AttackInterval);

            _weaponBindings[i].Model.SetProjectileSpeed(GetProjectileSpeed());

            ApplyMaterial(_weaponBindings[i].View, _levelMaterial);
        }

        UpdateAttackRangeVisual();
        UpdateTierLight();
    }

    private void EnsureTierLight()
    {
        if (_tierLight != null)
        {
            return;
        }

        GameObject lightObject =
            new GameObject("TierLight");

        lightObject.transform.SetParent(transform, false);
        lightObject.transform.localPosition =
            new Vector3(0f, 1.2f, 0f);

        _tierLight =
            lightObject.AddComponent<Light>();

        _tierLight.type = LightType.Point;
        _tierLight.shadows = LightShadows.None;
        _tierLight.renderMode = LightRenderMode.ForcePixel;
    }

    private void UpdateTierLight()
    {
        EnsureTierLight();

        if (_tierLight == null)
        {
            return;
        }

        if (CurrentLevel <= 0)
        {
            _tierLight.enabled = false;
            return;
        }

        _tierLight.enabled = true;

        switch (GetTierIndex())
        {
            case 1:
                _tierLight.color =
                    new Color(1f, 1f, 1f);

                _tierLight.intensity = 8f;
                _tierLight.range = 4.5f;
                break;

            case 2:
                _tierLight.color =
                    new Color(0.2f, 1f, 0.25f);

                _tierLight.intensity = 14f;
                _tierLight.range = 5f;
                break;

            case 3:
                _tierLight.color =
                    new Color(1f, 0.72f, 0.15f);

                _tierLight.intensity = 24f;
                _tierLight.range = 6f;
                break;

            default:
                _tierLight.color =
                    new Color(0.45f, 0.45f, 0.45f);

                _tierLight.intensity = 4f;
                _tierLight.range = 4f;
                break;
        }
    }

    private void CreateWeapons(int desiredCount)
    {
        if (_weaponPrefabs == null || _weaponPrefabs.Length == 0)
        {
            CPrint.Error("Weapon Prefabs 확인", this);
            return;
        }

        desiredCount = Mathf.Clamp(desiredCount, 0, MaxWeaponCount);
        GameObject firstPrefab = FindWeaponPrefab(0);
        if (firstPrefab == null)
        {
            CPrint.Error("Weapon Prefabs에 유효한 프리팹이 없습니다", this);
            return;
        }
        if (_weaponBindings.Count >= desiredCount)
        {
            return;
        }

        int weaponIndex = _weaponBindings.Count;
        while (weaponIndex < desiredCount)
        {
            GameObject prefab = FindWeaponPrefab(weaponIndex);

            GameObject weaponObject = Instantiate(prefab, _weaponsRoot);
            weaponObject.name = prefab.name + "_" + (weaponIndex + 1).ToString("00");
            ApplyMaterial(weaponObject.transform, _levelMaterial);

            TowerWeapon weaponModel = new TowerWeapon(
                DamagePerWeapon,
                AttackInterval,
                GetProjectileSpeed(),
                360,
                _arcHeight,
                _boostTime,
                _boostVerticalSpeed);

            float fireSpread = Mathf.Max(0.15f, Mathf.Min(AttackInterval, 2f));
            float normalizedIndex = desiredCount <= 1 ? 0f : weaponIndex / (float)desiredCount;
            float initialDelay = _weaponFirePhaseOffset + normalizedIndex * fireSpread;
            initialDelay += UnityEngine.Random.Range(0f, 0.08f);
            weaponModel.SetInitialFireDelay(initialDelay);
            Transform weaponTransform = weaponObject.transform;
            Action<Projectile> handler = projectile => OnProjectileCreated(projectile, weaponTransform);
            weaponModel.ProjectileCreated += handler;

            _weaponBindings.Add(new WeaponBinding
            {
                Model = weaponModel,
                View = weaponTransform,
                ProjectileHandler = handler
            });

            Model.AddWeapon(weaponModel, () => ToWorldPosition(weaponTransform.position));
            weaponIndex++;
        }

        LayoutWeaponsInCircle();
    }

    private void LayoutWeaponsInCircle()
    {
        if (_weaponBindings.Count == 0 || _middlePivot == null || _weaponsRoot == null)
        {
            return;
        }

        float orbitDistance = GetOrbitDistance();
        for (int i = 0; i < _weaponBindings.Count; i++)
        {
            float angle = 360f * i / _weaponBindings.Count;
            float radians = angle * Mathf.Deg2Rad;
            Vector3 pivotLocalPosition = new Vector3(Mathf.Cos(radians) * orbitDistance, 0f, Mathf.Sin(radians) * orbitDistance);
            Vector3 worldPosition = _middlePivot.TransformPoint(pivotLocalPosition);
            WeaponBinding binding = _weaponBindings[i];
            binding.View.localPosition = _weaponsRoot.InverseTransformPoint(worldPosition);
            binding.View.localRotation = Quaternion.Euler(0f, -angle, 0f);
        }
    }

    private GameObject FindWeaponPrefab(int weaponIndex)
    {
        if (_weaponPrefabs == null || _weaponPrefabs.Length == 0)
        {
            return null;
        }

        for (int offset = 0; offset < _weaponPrefabs.Length; offset++)
        {
            GameObject prefab = _weaponPrefabs[(weaponIndex + offset) % _weaponPrefabs.Length];
            if (prefab != null)
            {
                return prefab;
            }
        }
        return null;
    }

    private void EnsureSelectionCollider()
    {
        if (GetComponentInChildren<Collider>() != null)
        {
            return;
        }

        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        BoxCollider selectionCollider = gameObject.AddComponent<BoxCollider>();
        selectionCollider.center = transform.InverseTransformPoint(bounds.center);
        selectionCollider.size = transform.InverseTransformVector(bounds.size);
    }

    private StructLevelUpgrade GetLevelData(int level)
    {
        if (_upgradeLevels != null && _upgradeLevels.Length >= ATowerBase.MaxLevel + 1 && level >= 0 && level < _upgradeLevels.Length)
        {
            return _upgradeLevels[level];
        }

        level = Mathf.Clamp(level, 0, ATowerBase.MaxLevel);
        float balanceLevel = GetBalanceLevel(level);
        return new StructLevelUpgrade
        {
            UpgradeCost = level == 0 ? 0 : Mathf.RoundToInt(10f + level * 0.7f),
            WeaponCount = level == 0 ? 0 : 2 + Mathf.FloorToInt((level - 1) * 8f / (ATowerBase.MaxLevel - 1)),
            AttackRangeBonus = 0.35f * balanceLevel,
            AttackIntervalMultiplier = Mathf.Max(0.55f, 1f - 0.07f * balanceLevel)
        };
    }

    private static float GetBalanceLevel(int level)
    {
        return Mathf.Clamp(level, 0, ATowerBase.MaxLevel) * 6f / ATowerBase.MaxLevel;
    }

    private int GetTierIndex()
    {
        if (_rolledTierIndex >= 0)
        {
            return Mathf.Clamp(_rolledTierIndex, 0, 3);
        }

        float baseRate = Mathf.InverseLerp(Mathf.Min(_baseDamageMin, _baseDamageMax), Mathf.Max(_baseDamageMin, _baseDamageMax), _rolledBaseDamage);
        float growthRate = Mathf.InverseLerp(Mathf.Min(_damageGrowthMin, _damageGrowthMax), Mathf.Max(_damageGrowthMin, _damageGrowthMax), _rolledDamageGrowth);
        float quality = (baseRate + growthRate) * 0.5f;
        return quality < 0.25f ? 0 : quality < 0.55f ? 1 : quality < 0.8f ? 2 : 3;
    }

    private void RollPermanentStats()
    {
        int tier = RollTier();
        _rolledTierIndex = tier;

        float lower = tier * 0.25f;
        float upper = tier == 3 ? 1f : lower + 0.25f;

        float baseRate = UnityEngine.Random.Range(lower, upper);
        float growthRate = UnityEngine.Random.Range(lower, upper);

        _rolledBaseDamage = Mathf.Lerp(
            Mathf.Min(_baseDamageMin, _baseDamageMax),
            Mathf.Max(_baseDamageMin, _baseDamageMax),
            baseRate
        );

        _rolledDamageGrowth = Mathf.Lerp(
            Mathf.Min(_damageGrowthMin, _damageGrowthMax),
            Mathf.Max(_damageGrowthMin, _damageGrowthMax),
            growthRate
        );

        _rolledBaseAttackInterval = RollAttackIntervalByTier(tier);
        _weaponFirePhaseOffset = UnityEngine.Random.Range(0f, Mathf.Min(0.5f, _rolledBaseAttackInterval));

        float referenceInterval = Mathf.Max(0.01f, _attackSpeedDamageReferenceInterval);
        float speedCompensation = _rolledBaseAttackInterval / referenceInterval;
        float tierDamageMultiplier = GetTierDamageMultiplier(tier);
        float finalDamageMultiplier = speedCompensation * tierDamageMultiplier;

        _rolledBaseDamage *= finalDamageMultiplier;
        _rolledDamageGrowth *= finalDamageMultiplier;
    }

    private float GetTierDamageMultiplier(int tierIndex)
    {
        if (_tierDamageMultipliers != null && tierIndex >= 0 && tierIndex < _tierDamageMultipliers.Length)
        {
            return Mathf.Max(0f, _tierDamageMultipliers[tierIndex]);
        }

        switch (tierIndex)
        {
            case 1: return 1.15f;
            case 2: return 1.35f;
            case 3: return 1.65f;
            default: return 1f;
        }
    }

    private float RollAttackIntervalByTier(int tierIndex)
    {
        switch (tierIndex)
        {
            case 1:
                return UnityEngine.Random.Range(1f, 2f);

            case 2:
                return UnityEngine.Random.Range(0.5f, 1f);

            case 3:
                return UnityEngine.Random.Range(0.2f, 0.5f);

            default:
                return UnityEngine.Random.Range(2f, 2.5f);
        }
    }

    private int RollTier()
    {
        if (DebugForcedTier >= 0 && DebugForcedTier <= 3)
        {
            return DebugForcedTier;
        }

        int roll = UnityEngine.Random.Range(0, 100);

        if (_premiumConstruction)
        {
            return roll < 35 ? 0 : roll < 70 ? 1 : roll < 92 ? 2 : 3;
        }

        return roll < 60 ? 0 : roll < 85 ? 1 : roll < 97 ? 2 : 3;
    }

    private string GetTierName()
    {
        switch (GetTierIndex())
        {
            case 1: return "중급";
            case 2: return "상급";
            case 3: return "최상급";
            default: return "하급";
        }
    }

    private float GetOrbitDistance()
    {
        if (!_fitOrbitToTowerBase)
        {
            return _orbitRadius + _orbitClearance;
        }

        float towerBaseRadius = 0f;
        Renderer[] renderers = _towerBase.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Bounds bounds = renderers[i].bounds;
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;

            for (int x = 0; x < 2; x++)
            {
                for (int y = 0; y < 2; y++)
                {
                    for (int z = 0; z < 2; z++)
                    {
                        Vector3 corner = new Vector3(
                            x == 0 ? min.x : max.x,
                            y == 0 ? min.y : max.y,
                            z == 0 ? min.z : max.z);
                        Vector3 pivotLocalCorner = _middlePivot.InverseTransformPoint(corner);
                        float radius = new Vector2(pivotLocalCorner.x, pivotLocalCorner.z).magnitude;
                        towerBaseRadius = Mathf.Max(towerBaseRadius, radius);
                    }
                }
            }
        }

        return Mathf.Max(_orbitRadius, towerBaseRadius) + _orbitClearance;
    }

    private void OnProjectileCreated(Projectile projectile, Transform weaponTransform)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayTowerAttack(_level + 1, _level);
        }

        if (_projectilePrefab == null)
        {
            return;
        }

        ProjectileBehaviour projectileBehaviour = Instantiate(
            _projectilePrefab,
            weaponTransform.position,
            Quaternion.identity);

        SetProjectile_02_Color(projectileBehaviour.transform, GetProjectileEffectColor());

        projectileBehaviour.Bind(projectile, GetHitEffectColor());
    }

    private Color GetProjectileEffectColor()
    {
        return GetLevelAndTierEffectColor(_ProjectileEffectBaseColor);
    }

    private Color GetHitEffectColor()
    {
        return GetLevelAndTierEffectColor(_HitEffectBaseColor);
    }

    private Color GetLevelAndTierEffectColor(Color maximumLevelColor)
    {
        float levelRate = Mathf.Clamp01(CurrentLevel / (float)ATowerBase.MaxLevel);
        float intensity = Mathf.SmoothStep(0f, 1f, levelRate);
        Color mutedGray = new Color(0.16f, 0.17f, 0.18f, 1f);
        Color color = Color.Lerp(mutedGray, maximumLevelColor, intensity);
        float brightness = GetTierEffectBrightness();
        color.r *= brightness;
        color.g *= brightness;
        color.b *= brightness;
        color.a = 1f;
        return color;
    }

    private float GetTierEffectBrightness()
    {
        int tierIndex = GetTierIndex();
        if (_tierEffectBrightnessMultipliers != null && tierIndex >= 0 && tierIndex < _tierEffectBrightnessMultipliers.Length)
        {
            return Mathf.Max(0f, _tierEffectBrightnessMultipliers[tierIndex]);
        }

        switch (tierIndex)
        {
            case 1: return 1f;
            case 2: return 1.3f;
            case 3: return 1.65f;
            default: return 0.75f;
        }
    }

    private void SetProjectile_02_Color(Transform transform, Color baseColor)
    {
        ColorCore.SetParticleColor(transform, "vfx_Flamethrower_02/Flare", baseColor);
        ColorCore.SetParticleColor(transform, "vfx_Flamethrower_02/Flares", baseColor);

        Color flameColor1 = ColorCore.MakeColor(baseColor, 26.84f, 0.701f, 1f);
        Color flameColor2 = ColorCore.MakeColor(baseColor, 3.68f, 1.108f, 1f);
        Color flameColor3 = ColorCore.MakeColor(baseColor, -6.28f, 1.146f, 0.675f);

        ColorCore.SetParticleGradientType01(
            transform,
            "vfx_Flamethrower_02/Flames",
            flameColor1,
            flameColor2,
            flameColor3);
    }

    private void ApplyLevelMaterial()
    {
        _level = Mathf.Clamp(_level, 0, ATowerBase.MaxLevel);
        _levelMaterial = FindLevelMaterial(_level);
        if (_levelMaterial == null)
        {
            CPrint.Error("레벨 " + _level + "에 해당하는 타워 Material을 못찾음", this);
            return;
        }

        ApplyMaterial(_towerBottom, _levelMaterial);
        ApplyMaterial(_towerBase, _levelMaterial);
    }

    private static void ApplyMaterial(Transform root, Material material)
    {
        if (root == null || material == null)
        {
            return;
        }

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].sharedMaterial = material;
        }
    }

    private static WorldPosition ToWorldPosition(Vector3 position)
    {
        return new WorldPosition(position.x, position.y, position.z);
    }

    private Material FindLevelMaterial(int level)
    {
        if (_levelMaterials != null && level < _levelMaterials.Length && _levelMaterials[level] != null)
        {
            return _levelMaterials[level];
        }

        string prefix = "M_Lv" + level.ToString("00") + "_";

#if UNITY_EDITOR
        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:Material", new[] { MaterialFolder });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
            Material material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null && material.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return material;
            }
        }
#endif

        Material[] runtimeMaterials = Resources.LoadAll<Material>("Tower/Materials");
        for (int i = 0; i < runtimeMaterials.Length; i++)
        {
            if (runtimeMaterials[i].name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return runtimeMaterials[i];
            }
        }

        return null;
    }

#if UNITY_EDITOR
    private void CacheLevelMaterialsInEditor()
    {
        if (_levelMaterials == null || _levelMaterials.Length != ATowerBase.MaxLevel + 1)
        {
            _levelMaterials = new Material[ATowerBase.MaxLevel + 1];
        }

        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:Material", new[] { MaterialFolder });
        for (int i = 0; i < guids.Length; i++)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]);
            Material material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                continue;
            }

            for (int level = 0; level <= ATowerBase.MaxLevel; level++)
            {
                string prefix = "M_Lv" + level.ToString("00") + "_";
                if (material.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    _levelMaterials[level] = material;
                    break;
                }
            }
        }
    }
#endif
}