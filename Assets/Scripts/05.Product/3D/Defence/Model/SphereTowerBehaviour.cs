using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 타워 뷰와 SphereTower 모델을 연결 및 무기 생성/관리
/// </summary>
public sealed class SphereTowerBehaviour : MonoBehaviour
{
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
    [SerializeField, Min(0f)] private float _attackRange = 5f;
    [SerializeField, Min(0)] private int _sellPrice = 50;
    [SerializeField, Range(0, ATowerBase.MaxLevel)] private int _level;
    [SerializeField, HideInInspector] private Material[] _levelMaterials;

    [Header("Progression")]
    [SerializeField, Min(0f)] private float _baseDamageMin = 8f;
    [SerializeField, Min(0f)] private float _baseDamageMax = 14f;
    [SerializeField, Min(0f)] private float _damageGrowthMin = 2f;
    [SerializeField, Min(0f)] private float _damageGrowthMax = 5f;
    [SerializeField, Min(0f)] private float _sellInvestmentRate = 0.65f;
    [SerializeField, Min(0f)] private float _combatValueRate = 0.25f;
    [Tooltip("하급부터 최상급 순서의 공격 간격 배율입니다. 값이 작을수록 공격 속도가 빠릅니다.")]
    [SerializeField] private float[] _tierAttackIntervalMultipliers = { 1.15f, 1f, 0.85f, 0.7f };
    [SerializeField] private StructLevelUpgrade[] _upgradeLevels;

    [Header("Orbit")]
    [SerializeField, Min(0f)] private float _orbitRadius = 1.5f;
    [SerializeField, Min(0f)] private float _orbitClearance = 0.5f;
    [SerializeField] private bool _fitOrbitToTowerBase = true;
    [SerializeField] private float _rotationSpeed = 60f;

    [Header("Weapons (1 - 10)")]
    [SerializeField] private GameObject[] _weaponPrefabs;
    [SerializeField, Min(0f)] private float _damage = 10f;
    [SerializeField, Min(0.01f)] private float _attackInterval = 1f;
    [SerializeField, Min(0.01f)] private float _projectileSpeed = 10f;
    [SerializeField, Min(1f)] private float _arcHeight = 1f;
    [SerializeField, Min(0f)] private float _boostTime = 0.1f;
    [SerializeField, Min(0f)] private float _boostVerticalSpeed = 150f;
    [SerializeField] private Color _HitEffectBaseColor = new Color32(165, 76, 32, 255);
    [SerializeField] private Color _ProjectileEffectBaseColor = new Color32(255, 124, 61, 255);
    [Tooltip("하급부터 최상급 순서의 이펙트 밝기 배율입니다. 레벨 27에서 가장 강하게 적용됩니다.")]
    [SerializeField] private float[] _tierEffectBrightnessMultipliers = { 0.75f, 1f, 1.3f, 1.65f };
    [SerializeField] private ProjectileBehaviour _projectilePrefab; 
    #endregion

    public SphereTower Model { get; private set; }
    public int CurrentLevel { get { return Model != null ? Model.Level : _level; } }
    public int CurrentWeaponCount { get { return _weaponBindings.Count; } }
    public int MaximumWeaponCount { get { return GetLevelData(CurrentLevel).WeaponCount; } }
    public bool CanAddWeapon { get { return CurrentWeaponCount < MaximumWeaponCount && CurrentWeaponCount < MaxWeaponCount; } }
    public float DamagePerWeapon { get { return _rolledBaseDamage + _rolledDamageGrowth * GetBalanceLevel(CurrentLevel); } }
    public float AttackInterval { get { return GetLevelData(CurrentLevel).AttackIntervalMultiplier * _attackInterval * TierAttackIntervalMultiplier; } }
    public float CurrentAttackRange { get { return _attackRange + GetLevelData(CurrentLevel).AttackRangeBonus; } }
    public int NextUpgradeCost { get { return CurrentLevel >= MaximumLevel ? 0 : Mathf.RoundToInt(GetLevelData(CurrentLevel + 1).UpgradeCost * TierCostMultiplier); } }
    public int AddWeaponCost { get { return !CanAddWeapon ? 0 : Mathf.RoundToInt((20 + CurrentLevel * 12) * TierCostMultiplier); } }
    public int NextWeaponCount { get { return CurrentLevel >= MaximumLevel ? CurrentWeaponCount : GetLevelData(CurrentLevel + 1).WeaponCount; } }
    public float NextAttackRange { get { return CurrentLevel >= MaximumLevel ? CurrentAttackRange : _attackRange + GetLevelData(CurrentLevel + 1).AttackRangeBonus; } }
    public float NextAttackInterval { get { return CurrentLevel >= MaximumLevel ? AttackInterval : _attackInterval * GetLevelData(CurrentLevel + 1).AttackIntervalMultiplier * TierAttackIntervalMultiplier; } }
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
    private float _rolledTierAttackIntervalMultiplier;
    private int _totalInvestment;
    private bool _premiumConstruction;
    private int _constructionCost; 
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

    private float TierAttackIntervalMultiplier
    {
        get
        {
            if (_rolledTierAttackIntervalMultiplier > 0f)
            {
                return _rolledTierAttackIntervalMultiplier;
            }

            int tierIndex = GetTierIndex();
            if (_tierAttackIntervalMultipliers != null && tierIndex >= 0 && tierIndex < _tierAttackIntervalMultipliers.Length)
            {
                return Mathf.Max(0.05f, _tierAttackIntervalMultipliers[tierIndex]);
            }

            switch (tierIndex)
            {
                case 1: return 1f;
                case 2: return 0.85f;
                case 3: return 0.7f;
                default: return 1.15f;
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
        _rolledTierAttackIntervalMultiplier = 0f;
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

    public void Sell()
    {
        if (Model == null)
        {
            return;
        }

        Model.ApplyUpgrade(CurrentLevel, CurrentAttackRange, CalculatedSellPrice);
        Model.Sell();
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
        if (Model == null || !CanAddWeapon || MGameManager.Instance == null)
        {
            return false;
        }

        int cost = AddWeaponCost;
        if (!MGameManager.Instance.DefenceManager.TrySpendGold(cost))
        {
            return false;
        }

        _totalInvestment += cost;
        CreateWeapons(CurrentWeaponCount + 1);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayTowerUpgrade();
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
        Model.ApplyUpgrade(_level, _attackRange + data.AttackRangeBonus, CalculatedSellPrice);
        ApplyLevelMaterial();

        CreateWeapons(_level > 0 && _weaponBindings.Count == 0 ? Mathf.Min(1, data.WeaponCount) : _weaponBindings.Count);
        for (int i = 0; i < _weaponBindings.Count; i++)
        {
            _weaponBindings[i].Model.SetDamage(DamagePerWeapon);
            _weaponBindings[i].Model.SetAttackInterval(AttackInterval);
            ApplyMaterial(_weaponBindings[i].View, _levelMaterial);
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

            TowerWeapon weaponModel = new TowerWeapon(DamagePerWeapon, AttackInterval, _projectileSpeed, 360, _arcHeight, _boostTime, _boostVerticalSpeed);

            weaponModel.SetInitialFireDelay(weaponIndex == 0 ? 0f : UnityEngine.Random.Range(0.5f, 2f));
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
        float baseRate = Mathf.InverseLerp(Mathf.Min(_baseDamageMin, _baseDamageMax), Mathf.Max(_baseDamageMin, _baseDamageMax), _rolledBaseDamage);
        float growthRate = Mathf.InverseLerp(Mathf.Min(_damageGrowthMin, _damageGrowthMax), Mathf.Max(_damageGrowthMin, _damageGrowthMax), _rolledDamageGrowth);
        float quality = (baseRate + growthRate) * 0.5f;
        return quality < 0.25f ? 0 : quality < 0.55f ? 1 : quality < 0.8f ? 2 : 3;
    }

    private void RollPermanentStats()
    {
        int tier = RollTier();
        float lower = tier * 0.25f;
        float upper = tier == 3 ? 1f : lower + 0.25f;
        float baseRate = UnityEngine.Random.Range(lower, upper);
        float growthRate = UnityEngine.Random.Range(lower, upper);
        _rolledBaseDamage = Mathf.Lerp(Mathf.Min(_baseDamageMin, _baseDamageMax), Mathf.Max(_baseDamageMin, _baseDamageMax), baseRate);
        _rolledDamageGrowth = Mathf.Lerp(Mathf.Min(_damageGrowthMin, _damageGrowthMax), Mathf.Max(_damageGrowthMin, _damageGrowthMax), growthRate);
        _rolledTierAttackIntervalMultiplier = Mathf.Max(0.05f, GetTierAttackIntervalBaseline(tier) + UnityEngine.Random.Range(-0.13f, 0.13f));
    }

    private float GetTierAttackIntervalBaseline(int tierIndex)
    {
        if (_tierAttackIntervalMultipliers != null && tierIndex >= 0 && tierIndex < _tierAttackIntervalMultipliers.Length)
        {
            return Mathf.Max(0.05f, _tierAttackIntervalMultipliers[tierIndex]);
        }

        switch (tierIndex)
        {
            case 1: return 1f;
            case 2: return 0.85f;
            case 3: return 0.7f;
            default: return 1.15f;
        }
    }

    private int RollTier()
    {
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
            AudioManager.Instance.PlayTowerAttack(_level);
            AudioManager.Instance.PlayTowerHit();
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