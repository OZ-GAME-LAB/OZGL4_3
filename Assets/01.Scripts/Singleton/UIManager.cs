using System;
using System.Collections.Generic;
using UnityEngine;

public class UIManager : Singleton<UIManager>
{
    [SerializeField] private EnemyIntentPanel enemyPanelPrefab;
    [SerializeField, Min(1)] private int initialPanelCount = 5;

    private readonly List<EnemyIntentPanel> enemyPanels = new(5);

    public Canvas CurrentCanvas { get; private set; }
    public bool IsReady => CurrentCanvas != null;
    public int EnemyPanelCount => enemyPanels.Count;

    public event Action CanvasRegistered;

    public override bool DDOL => true;

    public bool RegisterCanvas(Canvas canvas)
    {
        if (canvas == null || enemyPanelPrefab == null)
        {
            Debug.LogError("Canvas와 예고 패널 프리팹을 확인하세요.", this);

            return false;
        }

        if (canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            Debug.LogError("공용 Canvas는 Screen Space - Overlay를 사용하세요.", canvas);

            return false;
        }

        if (initialPanelCount < 1)
            return false;

        if (CurrentCanvas == canvas)
            return true;

        ClearPanels();

        CurrentCanvas = canvas;

        if (enemyPanels.Capacity < initialPanelCount)
            enemyPanels.Capacity = initialPanelCount;

        for (int i = 0; i < initialPanelCount; i++)
        {
            EnemyIntentPanel panel = Instantiate(enemyPanelPrefab, canvas.transform);

            panel.Initialize();
            enemyPanels.Add(panel);
        }

        CanvasRegistered?.Invoke();
        return true;
    }

    public void UnregisterCanvas(Canvas canvas)
    {
        // 이전 씬이 새 씬의 등록까지 지우지 않도록 확인한다.
        if (CurrentCanvas != canvas)
            return;

        ClearPanels();
        CurrentCanvas = null;
    }

    public EnemyIntentPanel RentEnemyPanel(Transform target)
    {
        if (!IsReady || target == null)
            return null;

        // 같은 적이 이미 대여했다면 기존 패널을 반환한다.
        for (int i = 0; i < enemyPanels.Count; i++)
        {
            EnemyIntentPanel panel = enemyPanels[i];

            if (panel != null &&
                panel.IsInUse &&
                panel.Target == target)
            {
                return panel;
            }
        }

        for (int i = 0; i < enemyPanels.Count; i++)
        {
            EnemyIntentPanel panel = enemyPanels[i];

            if (panel == null)
                continue;

            if (panel.IsInUse && panel.Target == null)
                panel.Release();

            if (panel.IsInUse)
                continue;

            panel.Bind(target);
            return panel;
        }

        return null;
    }

    public void ReturnEnemyPanel(
        EnemyIntentPanel panel,
        Transform target)
    {
        if (panel == null || panel.Target != target)
            return;

        if (!enemyPanels.Contains(panel))
            return;

        panel.Release();
    }

    public EnemyIntentPanel GetEnemyPanel(int index)
    {
        if (index < 0 || index >= enemyPanels.Count)
            return null;

        return enemyPanels[index];
    }

    private void ClearPanels()
    {
        for (int i = 0; i < enemyPanels.Count; i++)
        {
            EnemyIntentPanel panel = enemyPanels[i];

            if (panel == null)
                continue;

            panel.Release();
            Destroy(panel.gameObject);
        }

        enemyPanels.Clear();
    }

    protected override void OnDestroy()
    {
        ClearPanels();
        CurrentCanvas = null;

        base.OnDestroy();
    }
}