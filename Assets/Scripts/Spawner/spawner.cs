using UnityEngine;
using UnityEngine.Pool;

public class spawner : MonoBehaviour
{
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float timeBetweenSpawns = 2f;
    private float timeSinceLastSpawn;
    [SerializeField] private enemy[] enemyPrefabs;
    private IObjectPool<enemy> enemyPool;

    public void setPool(IObjectPool<enemy> pool)
    {
        enemyPool = pool;
    }

    private void Awake()
    {
        enemyPool = new ObjectPool<enemy>(CreateEnemy, OnGet, OnRelease);
    }

    private void OnGet(enemy enemy)
    {
        Vector3 position = enemy.transform.position;
        position.x = spawnPoint.position.x;
        position.z = spawnPoint.position.z;
        enemy.transform.position = position;
        enemy.gameObject.SetActive(true);
    }

    private void OnRelease(enemy enemy)
    {
    }

    void Start()
    {
        timeSinceLastSpawn = 0f;

        if (spawnPoint == null)
        {
            Debug.LogError("Spawner requires a spawn point.", this);
            enabled = false;
            return;
        }

        if (enemyPrefabs == null || enemyPrefabs.Length == 0)
        {
            Debug.LogError("Spawner requires at least one enemy prefab.", this);
            enabled = false;
        }
    }

    void Update()
    {
        timeSinceLastSpawn += Time.deltaTime;

        if (timeSinceLastSpawn < timeBetweenSpawns)
        {
            return;
        }

        timeSinceLastSpawn = 0f;
        enemyPool.Get();
    }

    private enemy CreateEnemy()
    {
        enemy prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
        enemy spawnedEnemy = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);
        spawnedEnemy.gameObject.SetActive(false);
        return spawnedEnemy;
    }
}
