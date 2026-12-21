using System;
using System.Collections.Generic;
using UnityEngine;

public class EnemyEncounterController : MonoBehaviour
{
    [SerializeField] private EnemySpawner spawner;

    private readonly List<EnemyController> spawnedEnemies = new(5);
    private readonly List<EnemyController> livingEnemies = new(5);

    private bool isStarted;
    private bool isCheckingPhases;

    public IReadOnlyList<EnemyController> Enemies => spawnedEnemies;

    public bool NeedsIntentRefresh {  get; private set; }

    public event Action OnIntentsRefreshRequested;
    public event Action<EnemyController> OnEnemyRemoved;

    public bool TryStartEncounter(EnemyEncounterData encounter)
    {
        if (isStarted || spawner == null)
            return false;

        if (!spawner.TrySpawn(encounter, spawnedEnemies))
            return false;

        livingEnemies.Clear();
        NeedsIntentRefresh = false;

        foreach (EnemyController enemy in spawnedEnemies)
        {
            if (enemy == null)
            {
                EndEncounter();
                return false;
            }

            livingEnemies.Add(enemy);

            enemy.OnIntentRefreshRequested -= HandleIntentRefresh;
            enemy.OnDeathCompleted -= HandleEnemyDeath;
            enemy.OnIntentRefreshRequested += HandleIntentRefresh;
            enemy.OnDeathCompleted += HandleEnemyDeath;
        }

        isStarted = true;
        return true;
    }

    public void RefreshPhases()
    {
        if (!isStarted || isCheckingPhases)
            return;

        isCheckingPhases = true;

        try
        {
            foreach (EnemyController enemy in livingEnemies)
            {
                if (enemy == null)
                    continue;

                enemy.RefreshPhase();
            }
        }
        finally
        {
            isCheckingPhases = false;
        }

        PublishIntentRefresh();
    }

    private void HandleIntentRefresh(EnemyController enemy)
    {
        if (!isStarted || !livingEnemies.Contains(enemy))
            return;

        NeedsIntentRefresh = true;

        if (!isCheckingPhases)
            PublishIntentRefresh();
    }

    private void PublishIntentRefresh()
    {
        if (!NeedsIntentRefresh)
            return;

        OnIntentsRefreshRequested?.Invoke();
    }

    /// <summary>
    /// 예고 준비 성공 시 호출
    /// </summary>
    public void ConfirmIntentRefresh()
    {
        NeedsIntentRefresh = false;
    }

    private void HandleEnemyDeath(EnemyController enemy)
    {
        if (!livingEnemies.Remove(enemy))
            return;

        Unsubscribe(enemy);
        OnEnemyRemoved?.Invoke(enemy);
    }

    private void Unsubscribe(EnemyController enemy)
    {
        if (enemy == null)
            return;

        enemy.OnIntentRefreshRequested -= HandleIntentRefresh;
        enemy.OnDeathCompleted -= HandleEnemyDeath;
    }

    public void EndEncounter()
    {
        foreach (EnemyController enemy in livingEnemies)
            Unsubscribe(enemy);

        isStarted = false;
        isCheckingPhases = false;
        NeedsIntentRefresh = false;

        livingEnemies.Clear();
        spawnedEnemies.Clear();

        if (spawner != null)
            spawner.DespawnAll();
    }

    private void OnDestroy()
    {
        EndEncounter();
    }
}
