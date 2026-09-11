using System;

public abstract class ATowerWeaponBase : ITickable
{
    private static readonly Random _random = new Random();

    private Func<WorldPosition> _positionProvider;
    private Func<float> _rangeProvider;
    private Func<WorldPosition, float, AMonsterBase> _targetProvider;
    private float _initialFireDelay;
    private bool _hasStartedFiring;

    private const float InitialFireDelayMin = 0.5f;
    private const float InitialFireDelayMax = 2f;

    public float AttackInterval { get; private set; }
    public float CooldownRemaining { get; private set; }

    protected ATowerWeaponBase(float attackInterval)
    {
        AttackInterval = Math.Max(0.01f, attackInterval);

        _initialFireDelay = InitialFireDelayMin +
            (float)_random.NextDouble() * (InitialFireDelayMax - InitialFireDelayMin);
    }

    internal void Bind(Func<WorldPosition> positionProvider, Func<float> rangeProvider, Func<WorldPosition, float, AMonsterBase> targetProvider)
    {
        _positionProvider = positionProvider;
        _rangeProvider = rangeProvider;
        _targetProvider = targetProvider;
    }

    public void Tick(float deltaTime)
    {
        if (_targetProvider == null || deltaTime <= 0f)
        {
            return;
        }

        AMonsterBase target = _targetProvider(_positionProvider(), _rangeProvider());
        if (target == null)
        {
            return;
        }

        if (!_hasStartedFiring)
        {
            _hasStartedFiring = true;
            CooldownRemaining = _initialFireDelay;
            if (CooldownRemaining > 0f)
            {
                return;
            }
        }

        CooldownRemaining = Math.Max(0f, CooldownRemaining - deltaTime);
        if (CooldownRemaining > 0f)
        {
            return;
        }

        Fire(target, _positionProvider());

        float intervalVariation = 0.9f + (float)_random.NextDouble() * 0.2f;

        CooldownRemaining = AttackInterval * intervalVariation;
    }

    protected abstract void Fire(AMonsterBase target, WorldPosition origin);

    protected void SetAttackInterval(float attackInterval)
    {
        AttackInterval = Math.Max(0.01f, attackInterval);
    }

    public void SetInitialFireDelay(float delay)
    {
        _initialFireDelay = Math.Max(0f, delay);
    }
}