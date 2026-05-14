using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [System.Serializable]
    public class GoblinDifficultyData
    {
        public GoblinClass goblinClass;

        [Range(1, 10)]
        public int difficulty = 1;

        public MonsterRank rank = MonsterRank.Normal;
    }

    [System.Serializable]
    public class LevelDifficultyData
    {
        public int level = 1;
        public int totalDifficulty = 3;
    }

    [Header("Spawn Points")]
    [SerializeField] private List<Transform> enemySpawnPoints = new();

    [Header("Difficulty")]
    [SerializeField] private List<GoblinDifficultyData> goblinDifficulties = new();
    [SerializeField] private List<LevelDifficultyData> levelDifficulties = new();

    [Header("Monster Level")]
    [SerializeField] private bool useCurrentLevelAsMonsterLevel = true;
    [SerializeField] private int fixedMonsterLevel = 1;

    [Header("Multi Spawn Offset")]
    [SerializeField] private float xOffset = 0.35f;
    [SerializeField] private float yOffset = 0.2f;

    private Dictionary<GoblinClass, GoblinDifficultyData> goblinDataMap = new();
    private Dictionary<int, int> levelDifficultyMap = new();

    private readonly List<MonsterBattleUnit> spawnedMonsters = new();

    private void Awake()
    {
        BuildDictionaries();
    }

    public IReadOnlyList<MonsterBattleUnit> SpawnEnemiesForLevel(int level)
    {
        spawnedMonsters.Clear();

        if (MonsterFactory.Instance == null)
            return spawnedMonsters;

        if (enemySpawnPoints == null || enemySpawnPoints.Count == 0)
            return spawnedMonsters;

        if (!TryGetLevelDifficulty(level, out int targetDifficulty))
            return spawnedMonsters;

        List<Transform> shuffledPoints = new List<Transform>(enemySpawnPoints);
        Shuffle(shuffledPoints);

        Dictionary<Transform, int> spawnCountByPoint = new();

        foreach (Transform point in shuffledPoints)
            spawnCountByPoint[point] = 0;

        int currentDifficulty = 0;
        int pointIndex = 0;
        int safeCounter = 0;

        while (currentDifficulty < targetDifficulty && safeCounter < 200)
        {
            safeCounter++;

            int remainingDifficulty = targetDifficulty - currentDifficulty;
            List<GoblinClass> possibleClasses = GetPossibleClasses(remainingDifficulty);

            if (possibleClasses.Count == 0)
                break;

            GoblinClass randomClass = possibleClasses[Random.Range(0, possibleClasses.Count)];
            GoblinDifficultyData goblinData = goblinDataMap[randomClass];

            Transform basePoint = shuffledPoints[pointIndex];
            int alreadySpawnedHere = spawnCountByPoint[basePoint];

            Vector3 spawnPosition = GetSpawnPosition(basePoint.position, alreadySpawnedHere);

            GameObject monsterObject = MonsterFactory.Instance.CreateGoblin(randomClass, spawnPosition);

            if (monsterObject != null)
            {
                GameMonster monsterData = CreateMonsterData(randomClass, level, goblinData.rank);

                MonsterBattleUnit battleUnit = monsterObject.GetComponent<MonsterBattleUnit>();

                if (battleUnit == null)
                    battleUnit = monsterObject.AddComponent<MonsterBattleUnit>();

                battleUnit.Setup(monsterData);
                spawnedMonsters.Add(battleUnit);
            }

            spawnCountByPoint[basePoint]++;
            currentDifficulty += goblinData.difficulty;

            pointIndex++;

            if (pointIndex >= shuffledPoints.Count)
            {
                pointIndex = 0;
                Shuffle(shuffledPoints);
            }
        }

        return spawnedMonsters;
    }

    public IReadOnlyList<MonsterBattleUnit> GetSpawnedMonsters()
    {
        return spawnedMonsters;
    }

    private void BuildDictionaries()
    {
        goblinDataMap.Clear();
        levelDifficultyMap.Clear();

        foreach (GoblinDifficultyData data in goblinDifficulties)
        {
            if (data == null)
                continue;

            data.difficulty = Mathf.Clamp(data.difficulty, 1, 10);

            if (!goblinDataMap.ContainsKey(data.goblinClass))
                goblinDataMap.Add(data.goblinClass, data);
        }

        foreach (LevelDifficultyData data in levelDifficulties)
        {
            if (data == null)
                continue;

            if (!levelDifficultyMap.ContainsKey(data.level))
                levelDifficultyMap.Add(data.level, Mathf.Max(1, data.totalDifficulty));
        }
    }

    private GameMonster CreateMonsterData(GoblinClass goblinClass, int fightLevel, MonsterRank rank)
    {
        MonsterClass monsterClass = ConvertGoblinClassToMonsterClass(goblinClass);
        int monsterLevel = GetMonsterLevel(fightLevel);

        return new GameMonster(
            MonsterRace.Goblin,
            monsterClass,
            monsterLevel,
            rank
        );
    }

    private MonsterClass ConvertGoblinClassToMonsterClass(GoblinClass goblinClass)
    {
        switch (goblinClass)
        {
            case GoblinClass.Warrior:
                return MonsterClass.Warrior;

            case GoblinClass.Lancer:
                return MonsterClass.Lancer;

            case GoblinClass.Shaman:
                return MonsterClass.Shaman;
        }

        return MonsterClass.Warrior;
    }

    private int GetMonsterLevel(int fightLevel)
    {
        if (useCurrentLevelAsMonsterLevel)
            return Mathf.Max(1, fightLevel);

        return Mathf.Max(1, fixedMonsterLevel);
    }

    private Vector3 GetSpawnPosition(Vector3 basePosition, int spawnIndexAtPoint)
    {
        if (spawnIndexAtPoint == 0)
            return basePosition;

        int side = spawnIndexAtPoint % 2 == 0 ? -1 : 1;
        int row = (spawnIndexAtPoint + 1) / 2;

        float offsetX = side * row * xOffset;
        float offsetY = row * yOffset;

        return basePosition + new Vector3(offsetX, offsetY, 0f);
    }

    private List<GoblinClass> GetPossibleClasses(int remainingDifficulty)
    {
        List<GoblinClass> result = new();

        foreach (var pair in goblinDataMap)
        {
            GoblinDifficultyData data = pair.Value;

            if (data.difficulty <= remainingDifficulty)
                result.Add(pair.Key);
        }

        return result;
    }

    private bool TryGetLevelDifficulty(int level, out int difficulty)
    {
        if (levelDifficultyMap.TryGetValue(level, out difficulty))
            return true;

        int bestLevel = -1;

        foreach (var pair in levelDifficultyMap)
        {
            if (pair.Key <= level && pair.Key > bestLevel)
                bestLevel = pair.Key;
        }

        if (bestLevel != -1)
        {
            difficulty = levelDifficultyMap[bestLevel];
            return true;
        }

        difficulty = 0;
        return false;
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            int j = Random.Range(i, list.Count);

            T temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }
}