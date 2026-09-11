using System;
using System.Collections.Generic;

[Serializable]
public class MonsterWaveData
{
    public int TotalWave;
    public int Level;
    public int WaveInLevel;
    public EnumMonsterType MonsterType;
    public string PrefabName;
    public int SpawnCount;
    public float Hp;
    public float MoveSpeed;
    public int Reward;

    public bool IsBoss { get { return MonsterType == EnumMonsterType.Boss; } }
}

public static class MonsterDataStore
{
    public const int MaxLevel = 7;
    public const int NormalWaveCount = 4;
    public const int NormalMonsterCount = 20;

    private static readonly List<MonsterWaveData> _waveList = CreateWaveList();
    public static IReadOnlyList<MonsterWaveData> WaveList { get { return _waveList; } }
    private static List<MonsterWaveData> CreateWaveList()
    {
        List<MonsterWaveData> list = new List<MonsterWaveData>();
        int totalWave = 1;

        for (int level = 1; level <= MaxLevel; level++)
        {
            float hpLevelGap = 2.85f;

            switch (level)
            {
                case 2:
                    hpLevelGap = 2.75f;
                    break;
                case 3:
                    hpLevelGap = 2.5f;
                    break;
                case 4:
                    hpLevelGap = 2.3f;
                    break;
                case 5:
                    hpLevelGap = 2f;
                    break;
                case 6:
                    hpLevelGap = 1.95f;
                    break;
                case 7:
                    hpLevelGap = 1.9f;
                    break;
            }

            float levelHp = 100f * (float)Math.Pow(hpLevelGap + ((MaxLevel - level) * 0.1), level - 1);
            float levelSpeed = 5.8f * (1f + ((level - 1) * 0.035f));
            int levelReward = 5 + ((level - 1) * 2) + level;

            for (int wave = 1; wave <= NormalWaveCount; wave++)
            {
                list.Add(new MonsterWaveData
                {
                    TotalWave = totalWave++,
                    Level = level,
                    WaveInLevel = wave,
                    MonsterType = EnumMonsterType.Normal,
                    PrefabName = $"MOB_LV_{level:00}",
                    SpawnCount = NormalMonsterCount,
                    Hp = levelHp * (1f + ((wave - 1) * 0.33f)),
                    MoveSpeed = levelSpeed * (1f + ((wave - 1) * 0.02f)),
                    Reward = levelReward + level
                });
            }

            list.Add(new MonsterWaveData
            {
                TotalWave = totalWave++,
                Level = level,
                WaveInLevel = 5,
                MonsterType = EnumMonsterType.Boss,
                PrefabName = $"MOB_BOSS_LV_{level:00}",
                SpawnCount = 1,
                Hp = levelHp * 11.5f,
                MoveSpeed = levelSpeed * 0.82f,
                Reward = levelReward * (20 + level)
            });
        }

        return list;
    }
}
