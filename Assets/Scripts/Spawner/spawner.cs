using System.Collections.Generic;
using UnityEngine;

public class spawner : MonoBehaviour
{
    // Added: lets GameSession read the wave number for the game over screen.
    public static int CurrentWave { get; private set; }

    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float timeBetweenSpawns = 2f;
    [SerializeField, Min(1)] private int enemiesInFirstWave = 5;
    [SerializeField, Min(0)] private int enemiesAddedPerWave = 1;
    [SerializeField, Min(0f)] private float spawnIntervalReductionPerWave = 0.1f;
    [SerializeField, Min(0.1f)] private float minimumSpawnInterval = 0.5f;
    [SerializeField, Range(0f, 1f)] private float movementSpeedIncreasePerWave = 0.1f;
    [SerializeField, Min(1f)] private float maximumMovementSpeedMultiplier = 2f;
    [SerializeField, Min(0f)] private float bossSpacing = 3.5f; // Added: gap between bosses in the same wave
    [SerializeField] private enemy[] enemyPrefabs;

    private readonly List<enemy> regularEnemyPrefabs = new List<enemy>();
    private enemy bossPrefab;
    private float timeSinceLastSpawn;
    private int currentWave;
    private int regularEnemiesToSpawn;
    private int activeRegularEnemies;
    private int activeBosses;
    private bool waveDisplaySynced;

    private void Awake()
    {
        // Added: HP, score, combo and fury live in GameSession. Adding it here means no scene setup is needed.
        if (GetComponent<GameSession>() == null)
        {
            gameObject.AddComponent<GameSession>();
        }
    }

    private void OnEnable()
    {
        enemy.OnDefeated += HandleEnemyDefeated;
    }

    private void OnDisable()
    {
        enemy.OnDefeated -= HandleEnemyDefeated;
    }

    private void Start()
    {
        if (spawnPoint == null)
        {
            Debug.LogError("Spawner requires a spawn point.", this);
            enabled = false;
            return;
        }

        if (enemyPrefabs != null)
        {
            foreach (enemy prefab in enemyPrefabs)
            {
                if (prefab == null)
                {
                    continue;
                }

                if (prefab.IsBoss)
                {
                    bossPrefab = prefab;
                }
                else
                {
                    regularEnemyPrefabs.Add(prefab);
                }
            }
        }

        if (regularEnemyPrefabs.Count == 0)
        {
            Debug.LogError("Spawner requires at least one regular enemy prefab.", this);
            enabled = false;
            return;
        }

        if (bossPrefab == null)
        {
            Debug.LogError("Spawner requires a Yaksha boss prefab.", this);
            enabled = false;
            return;
        }

        StartWave(1);
    }

    private void Update()
    {
        if (!StartMenu.GameStarted || GameUI.IsPaused || GameUI.IsGameOver)
        {
            return;
        }

        if (!waveDisplaySynced)
        {
            UpdateWaveDisplay();
            waveDisplaySynced = true;
        }

        if (regularEnemiesToSpawn > 0)
        {
            timeSinceLastSpawn += Time.deltaTime;
            if (timeSinceLastSpawn >= GetSpawnInterval())
            {
                SpawnRegularEnemy();
                regularEnemiesToSpawn--;
                timeSinceLastSpawn = 0f;
                UpdateWaveDisplay();
            }
            return;
        }

        if (activeRegularEnemies > 0)
        {
            return;
        }

        if (activeBosses == 0)
        {
            StartWave(currentWave + 1);
        }
    }

    private void StartWave(int wave)
    {
        currentWave = wave;
        CurrentWave = wave; // Added
        regularEnemiesToSpawn = Mathf.Max(1,
            Mathf.Max(1, enemiesInFirstWave) + (currentWave - 1) * Mathf.Max(0, enemiesAddedPerWave));
        activeRegularEnemies = 0;
        activeBosses = 0;
        timeSinceLastSpawn = 0f;
        if (IsBossWave())
        {
            int bossesThisWave = currentWave / 3;
            for (int i = 0; i < bossesThisWave; i++)
            {
                SpawnBoss(i * bossSpacing); // Changed: each boss starts further back, so they don't overlap
            }
        }
        UpdateWaveDisplay();
    }

    private bool IsBossWave()
    {
        return currentWave % 3 == 0;
    }

    private float GetSpawnInterval()
    {
        float minimum = Mathf.Max(0.1f, minimumSpawnInterval);
        float initial = Mathf.Max(minimum, timeBetweenSpawns);
        float reduction = Mathf.Max(0f, spawnIntervalReductionPerWave);
        // Changed: multiplied by the difficulty setting.
        return Mathf.Max(minimum, initial - (currentWave - 1) * reduction) * DifficultySpawnGap();
    }

    private float GetSpeedMultiplier()
    {
        float maximum = Mathf.Max(1f, maximumMovementSpeedMultiplier);
        float increase = Mathf.Max(0f, movementSpeedIncreasePerWave);
        // Changed: multiplied by the difficulty setting.
        return Mathf.Min(maximum, 1f + (currentWave - 1) * increase) * DifficultySpeed();
    }

    // Added: difficulty picked on the start menu.
    // Apprentice = slower enemies, more time between spawns. Grandmaster = faster enemies, less time between spawns.
    private static float DifficultySpeed()
    {
        switch (StartMenu.SelectedDifficulty)
        {
            case Difficulty.Apprentice: return 0.75f;
            case Difficulty.Grandmaster: return 1.35f;
            default: return 1f;
        }
    }

    private static float DifficultySpawnGap()
    {
        switch (StartMenu.SelectedDifficulty)
        {
            case Difficulty.Apprentice: return 1.3f;
            case Difficulty.Grandmaster: return 0.75f;
            default: return 1f;
        }
    }

    private void SpawnRegularEnemy()
    {
        enemy prefab = regularEnemyPrefabs[Random.Range(0, regularEnemyPrefabs.Count)];
        enemy spawnedEnemy = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);
        spawnedEnemy.SetWaveSpeedMultiplier(GetSpeedMultiplier());
        activeRegularEnemies++;
    }

    private void SpawnBoss(float distanceBehind)
    {
        Vector3 position = spawnPoint.position + new Vector3(distanceBehind, 0f, 0f);
        enemy spawnedBoss = Instantiate(bossPrefab, position, spawnPoint.rotation);
        spawnedBoss.SetWaveSpeedMultiplier(GetSpeedMultiplier());
        activeBosses++;
    }

    private void HandleEnemyDefeated(enemy defeatedEnemy)
    {
        if (defeatedEnemy.IsBoss)
        {
            activeBosses = Mathf.Max(0, activeBosses - 1);
        }
        else
        {
            activeRegularEnemies = Mathf.Max(0, activeRegularEnemies - 1);
        }

        UpdateWaveDisplay();
    }

    private void UpdateWaveDisplay()
    {
        if (GameUI.Instance == null)
        {
            return;
        }

        int enemiesLeft = regularEnemiesToSpawn + activeRegularEnemies + activeBosses;
        GameUI.Instance.SetWave(currentWave, enemiesLeft);
    }
}
