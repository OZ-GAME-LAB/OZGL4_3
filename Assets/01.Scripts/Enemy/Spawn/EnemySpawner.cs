using UnityEngine;
using System.Collections.Generic;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private List<Transform> spawnPoints = new();

    private readonly List<EnemyController> spawnedEnemies = new();

    private readonly HashSet<int> usedPos = new();

    public bool TrySpawn(EnemyEncounterData encounter, List<EnemyController> result)
    {
        if (result == null)
            return false;

        if (spawnedEnemies.Count > 0)
        {
            Utils.LogWarning<EnemySpawner>("이미 생성된 적이 있음");
            return false;
        }

        result.Clear();

        if (!ValidateEncounter(encounter))
            return false;

        foreach (EnemySpawnData entry in encounter.enemySpawnDatas)
        {
            Transform point = spawnPoints[entry.posIndex];

            EnemyController enemy = CreateEnemy(entry.prefab, point);

            if (enemy == null)
            {
                ClearEnemies(spawnedEnemies);
                return false;
            }

            spawnedEnemies.Add(enemy);
            enemy.OnDeathCompleted -= HandleDeathEnemy;
            enemy.OnDeathCompleted += HandleDeathEnemy;

            EnemyUnitState state = enemy.GetUnitData();

            if (state.maxHp <= 0 || state.nowHp <= 0 || state.nowHp > state.maxHp || state.block < 0)
            {
                Utils.LogWarning<EnemySpawner>($"{enemy.name}의 초기 상태 잘못 됨");

                ClearEnemies(spawnedEnemies);
                return false;
            }
        }

        foreach (EnemyController enemy in spawnedEnemies)
            enemy.InitializeAllies(spawnedEnemies);

        result.AddRange(spawnedEnemies);
        return true;
    }

    private bool ValidateEncounter(EnemyEncounterData encounter)
    {
        if (encounter == null || encounter.enemySpawnDatas == null || encounter.enemySpawnDatas.Count == 0)
        {
            Utils.LogWarning<EnemySpawner>("적 엔카운터 확인 필요");
            return false;
        }

        usedPos.Clear();

        foreach (EnemySpawnData entry in encounter.enemySpawnDatas)
        {
            if (entry.prefab == null || !entry.prefab.gameObject.activeSelf)
            {
                Utils.LogWarning<EnemySpawner>("활성 상태의 프리팹 연결 필요");
                return false;
            }

            if (entry.posIndex < 0 || entry.posIndex >= spawnPoints.Count || spawnPoints[entry.posIndex] == null)
            {
                Utils.LogWarning<EnemySpawner>("적 생성 위치 확인 필요");
                return false;
            }

            if (!usedPos.Add(entry.posIndex))
            {
                Utils.LogWarning<EnemySpawner>("적 생성 위치 중복");
                return false;
            }
        }

        return true;
    }

    private EnemyController CreateEnemy(EnemyController prefab, Transform spawnPoint)
    {
        EnemyController enemy = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation, transform);

        return enemy;
    }

    public void DespawnAll()
    {
        ClearEnemies(spawnedEnemies);
    }

    private void ClearEnemies(List<EnemyController> enemies)
    {
        foreach (EnemyController enemy in enemies)
        {
            if (enemy == null)
                continue;

            enemy.OnDeathCompleted -= HandleDeathEnemy;

            enemy.gameObject.SetActive(false);
            Destroy(enemy.gameObject);
        }

        enemies.Clear();
    }

    private void HandleDeathEnemy(EnemyController enemy)
    {
        enemy.OnDeathCompleted -= HandleDeathEnemy;
        spawnedEnemies.Remove(enemy);
    }
}
