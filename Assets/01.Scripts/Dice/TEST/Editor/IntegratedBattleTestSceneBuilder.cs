#if UNITY_EDITOR
using System.Collections.Generic;
using OZGL.Progression;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 5개 파트(전투·캐릭터/스킬·주사위·몬스터·진행)를 모두 연결한 통합 테스트 씬 생성기
public static class IntegratedBattleTestSceneBuilder
{
    private const string TestFolderPath = "Assets/01.Scripts/Dice/TEST";
    private const string TestDataFolderPath = "Assets/01.Scripts/Dice/TEST/Data";
    private const string OfficialDicePrefabPath = "Assets/02.Prefabs/Dice/DiceView.prefab";
    private const string DicePrefabPath = "Assets/01.Scripts/Dice/TEST/DiceView_Test.prefab";
    private const string ItemSlotPrefabPath = "Assets/02.Prefabs/Item/ItemSlotUI.prefab";
    private const string ItemBarPrefabPath = "Assets/02.Prefabs/Item/ItemBarUI.prefab";
    private const string ItemDatabasePath = "Assets/03.Data/Item/ItemDatabase.asset";
    private const string IntegratedScenePath = "Assets/01.Scripts/Dice/TEST/DiceIntegratedBattleTest.unity";

    private const string KoreanFontPath = "Assets/03.Data/Fonts/Pretendard/Pretendard-Regular SDF.asset";
    private const string EnemyDataPath = "Assets/03.Data/Enemy/Test_Enemy_Data.asset";
    private const string EnemyPatternPath = "Assets/03.Data/Enemy/Pattern/Test_Enemy_Pattern.asset";

    private static TMP_FontAsset _koreanFont;

    [MenuItem("Tools/PSH/Create Integrated Battle Test Scene")]
    public static void CreateIntegratedScene()
    {
        EnsureFolders();

        // 1. 새 씬을 가장 먼저 생성 (NewScene 이후에 에셋을 로드해야 참조가 끊기지 않음)
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        _koreanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontPath);

        // 2. 테스트용 스킬 3종, 캐릭터, BattleSetup 에셋 준비 (팀 공용 데이터 미수정)
        SkillData attackSkill = CreateOrLoadSkill("TestSkill_Attack", "기본 공격", 0, SkillEffectType.Attack, 6);
        SkillData defenseSkill = CreateOrLoadSkill("TestSkill_Defense", "기본 방어", 0, SkillEffectType.Defense, 5);
        SkillData heavySkill = CreateOrLoadSkill("TestSkill_Heavy", "강타", 4, SkillEffectType.Attack, 12);

        List<SkillData> skillList = new List<SkillData>();
        skillList.Add(attackSkill);
        skillList.Add(defenseSkill);
        skillList.Add(heavySkill);

        CharacterData testCharacter = CreateOrLoadCharacter("TestCharacter_Integrated", "테스트 모험가", 40, skillList);

        EnemyBaseData enemyData = AssetDatabase.LoadAssetAtPath<EnemyBaseData>(EnemyDataPath);
        if (enemyData == null)
        {
            enemyData = FindFirstAsset<EnemyBaseData>();
        }

        EnemyPatternData enemyPattern = AssetDatabase.LoadAssetAtPath<EnemyPatternData>(EnemyPatternPath);
        if (enemyPattern == null)
        {
            enemyPattern = FindFirstAsset<EnemyPatternData>();
        }

        if (enemyData == null || enemyPattern == null)
        {
            Debug.LogError("[IntegratedBattleTestSceneBuilder] 몬스터 데이터 또는 패턴 에셋을 찾지 못했습니다.");
            return;
        }

        BattleSetup testSetup = CreateOrLoadBattleSetup("TestBattleSetup_Integrated", testCharacter, enemyData, enemyPattern);
        AssetDatabase.SaveAssets();

        // 3. DiceView 프리팹 로드 (없으면 새로 생성)
        DiceView dicePrefab = EnsureDiceViewPrefab();

        // 4. EventSystem 생성 (Unity Input System)
        GameObject eventSystemObj = new GameObject("EventSystem");
        eventSystemObj.AddComponent<EventSystem>();
        eventSystemObj.AddComponent<InputSystemUIInputModule>();

        // 5. Canvas 생성
        GameObject canvasObj = new GameObject("Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasObj.AddComponent<GraphicRaycaster>();

        // 6. 상단 HUD & 중앙 승패 결과 텍스트
        TMP_Text hudText = CreateUIText(
            "HudText",
            canvasObj.transform,
            "통합 전투 테스트 초기화 중...",
            32,
            new Vector2(0f, 420f),
            new Vector2(1700f, 120f)
        );

        TMP_Text resultText = CreateUIText(
            "ResultText",
            canvasObj.transform,
            "",
            64,
            new Vector2(0f, 140f),
            new Vector2(1000f, 120f)
        );

        // 7. 적 오브젝트 + 실제 EnemyController + 월드 공간 EnemyIntentView
        GameObject enemyObj = new GameObject("Enemy_Integrated");
        enemyObj.transform.position = new Vector3(4.5f, 1.0f, 0f);

        GameObject intentObj = new GameObject("EnemyIntentView");
        intentObj.transform.SetParent(enemyObj.transform, false);
        intentObj.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        TextMeshPro worldIntentText = intentObj.AddComponent<TextMeshPro>();
        if (_koreanFont != null)
        {
            worldIntentText.font = _koreanFont;
        }
        worldIntentText.fontSize = 5f;
        worldIntentText.alignment = TextAlignmentOptions.Center;
        worldIntentText.color = new Color(1f, 0.85f, 0.35f, 1f);
        worldIntentText.text = "적 행동 예고";

        EnemyIntentView intentView = intentObj.AddComponent<EnemyIntentView>();
        SerializedObject intentSO = new SerializedObject(intentView);
        intentSO.FindProperty("label").objectReferenceValue = worldIntentText;
        intentSO.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(intentView);

        EnemyController enemyController = enemyObj.AddComponent<EnemyController>();
        SerializedObject enemySO = new SerializedObject(enemyController);
        enemySO.FindProperty("data").objectReferenceValue = enemyData;
        enemySO.FindProperty("patternData").objectReferenceValue = enemyPattern;
        enemySO.FindProperty("intentView").objectReferenceValue = intentView;
        enemySO.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(enemyController);

        // 8. DiceManager 생성
        GameObject diceManagerObj = new GameObject("DiceManager");
        DiceManager diceManager = diceManagerObj.AddComponent<DiceManager>();

        // 8-2. ItemManager 생성 및 정식 ItemDatabase 연결
        ItemDatabase itemDatabase = AssetDatabase.LoadAssetAtPath<ItemDatabase>(ItemDatabasePath);
        if (itemDatabase == null)
        {
            itemDatabase = FindFirstAsset<ItemDatabase>();
        }

        GameObject itemManagerObj = new GameObject("ItemManager");
        ItemManager itemManager = itemManagerObj.AddComponent<ItemManager>();
        SerializedObject itemManagerSO = new SerializedObject(itemManager);
        itemManagerSO.FindProperty("_itemDatabase").objectReferenceValue = itemDatabase;
        itemManagerSO.FindProperty("_diceManager").objectReferenceValue = diceManager;
        itemManagerSO.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(itemManager);

        // 9. BattleController 생성
        GameObject battleControllerObj = new GameObject("BattleController");
        BattleController battleController = battleControllerObj.AddComponent<BattleController>();

        // 10. 하단 왼쪽: 주사위 트레이 (DiceTrayUI)
        GameObject trayPanel = CreatePanel(
            "DiceTrayPanel",
            canvasObj.transform,
            new Vector2(-560f, -260f),
            new Vector2(540f, 260f),
            new Color(0.18f, 0.14f, 0.11f, 0.95f)
        );

        HorizontalLayoutGroup layoutGroup = trayPanel.AddComponent<HorizontalLayoutGroup>();
        layoutGroup.childAlignment = TextAnchor.MiddleCenter;
        layoutGroup.spacing = 14f;
        layoutGroup.childControlWidth = false;
        layoutGroup.childControlHeight = false;
        layoutGroup.childForceExpandWidth = false;
        layoutGroup.childForceExpandHeight = false;

        DiceTrayUI diceTrayUI = trayPanel.AddComponent<DiceTrayUI>();
        SerializedObject traySO = new SerializedObject(diceTrayUI);
        traySO.FindProperty("_diceManager").objectReferenceValue = diceManager;
        traySO.FindProperty("_diceViewPrefab").objectReferenceValue = dicePrefab;
        traySO.FindProperty("_diceContainer").objectReferenceValue = trayPanel.transform;
        traySO.FindProperty("_rootCanvas").objectReferenceValue = canvas;
        traySO.FindProperty("_battleController").objectReferenceValue = battleController;
        traySO.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(diceTrayUI);

        // BattleController에 EnemyController, DiceManager, DiceTrayUI 연결
        SerializedObject battleSO = new SerializedObject(battleController);
        battleSO.FindProperty("enemyController").objectReferenceValue = enemyController;
        battleSO.FindProperty("diceManager").objectReferenceValue = diceManager;
        battleSO.FindProperty("diceTrayUI").objectReferenceValue = diceTrayUI;
        battleSO.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(battleController);

        // 11. 하단 중앙: 김후목 님의 실제 SkillSlotView 3개 생성 (IDiceDropTarget 없이 DiceView가 직접 인식)
        List<SkillSlotView> skillSlotViews = new List<SkillSlotView>();
        skillSlotViews.Add(CreateRealSkillSlotView(canvasObj.transform, 0, new Vector2(-120f, -260f)));
        skillSlotViews.Add(CreateRealSkillSlotView(canvasObj.transform, 1, new Vector2(120f, -260f)));
        skillSlotViews.Add(CreateRealSkillSlotView(canvasObj.transform, 2, new Vector2(360f, -260f)));

        // 11-2. 특수 주사위 테스트용 DiceData SO 3종 준비 (기본·홀수·짝수)
        DiceData normalDice = CreateOrLoadDiceData(
            "TestDice_Normal",
            "기본 주사위",
            "1~6 눈금이 나오는 기본 주사위",
            new int[] { 1, 2, 3, 4, 5, 6 },
            new Color(0.95f, 0.92f, 0.84f, 1f)
        );
        DiceData oddDice = CreateOrLoadDiceData(
            "TestDice_Odd",
            "홀수 주사위",
            "홀수(1, 3, 5) 눈금만 나오는 특수 주사위",
            new int[] { 1, 3, 5 },
            new Color(0.68f, 0.86f, 1.0f, 1f)
        );
        DiceData evenDice = CreateOrLoadDiceData(
            "TestDice_Even",
            "짝수 주사위",
            "짝수(2, 4, 6) 눈금만 나오는 특수 주사위",
            new int[] { 2, 4, 6 },
            new Color(0.72f, 0.95f, 0.78f, 1f)
        );

        List<DiceData> specialDicePool = new List<DiceData>();
        specialDicePool.Add(normalDice);
        specialDicePool.Add(oddDice);
        specialDicePool.Add(evenDice);

        // 12. 통합 테스트 러너 생성 및 연결
        GameObject runnerObj = new GameObject("IntegratedBattleTestRunner");
        IntegratedBattleTestRunner runner = runnerObj.AddComponent<IntegratedBattleTestRunner>();
        runner.Setup(battleController, diceManager, itemManager, enemyController, testSetup, skillSlotViews, specialDicePool, hudText, resultText);
        EditorUtility.SetDirty(runner);

        // 12-2. 중앙 중단: 아이템 바 (ItemBarUI — 가로 ScrollRect 적용) 및 테스트 아이템 보충 버튼
        CreateUIText(
            "ItemBarTitleText",
            canvasObj.transform,
            "아이템 바 (클릭하여 사용 · 좌우 스크롤)",
            24,
            new Vector2(200f, 34f),
            new Vector2(540f, 36f)
        );

        GameObject itemBarPrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ItemBarPrefabPath);
        if (itemBarPrefabAsset != null)
        {
            GameObject itemBarInstance = (GameObject)PrefabUtility.InstantiatePrefab(itemBarPrefabAsset, canvasObj.transform);
            itemBarInstance.name = "ItemBarPanel";

            RectTransform itemBarRect = itemBarInstance.GetComponent<RectTransform>();
            if (itemBarRect != null)
            {
                itemBarRect.anchoredPosition = new Vector2(200f, -40f);
            }

            ItemBarUI itemBarUI = itemBarInstance.GetComponent<ItemBarUI>();
            if (itemBarUI != null)
            {
                SerializedObject itemBarSO = new SerializedObject(itemBarUI);
                itemBarSO.FindProperty("_itemManager").objectReferenceValue = itemManager;
                itemBarSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(itemBarUI);
            }
        }
        else
        {
            GameObject itemBarPanel = CreatePanel(
                "ItemBarPanel",
                canvasObj.transform,
                new Vector2(200f, -40f),
                new Vector2(760f, 104f),
                new Color(0.14f, 0.14f, 0.20f, 0.92f)
            );

            GameObject viewportObj = new GameObject("Viewport");
            viewportObj.transform.SetParent(itemBarPanel.transform, false);
            RectTransform viewportRect = viewportObj.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;
            viewportRect.pivot = new Vector2(0f, 1f);
            viewportObj.AddComponent<RectMask2D>();

            GameObject contentObj = new GameObject("Content");
            contentObj.transform.SetParent(viewportObj.transform, false);
            RectTransform contentRect = contentObj.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 0f);
            contentRect.anchorMax = new Vector2(0f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;
            contentRect.pivot = new Vector2(0f, 0.5f);

            HorizontalLayoutGroup itemLayoutGroup = contentObj.AddComponent<HorizontalLayoutGroup>();
            itemLayoutGroup.padding = new RectOffset(12, 12, 0, 0);
            itemLayoutGroup.childAlignment = TextAnchor.MiddleLeft;
            itemLayoutGroup.spacing = 12f;
            itemLayoutGroup.childControlWidth = false;
            itemLayoutGroup.childControlHeight = false;
            itemLayoutGroup.childForceExpandWidth = false;
            itemLayoutGroup.childForceExpandHeight = false;

            ContentSizeFitter contentFitter = contentObj.AddComponent<ContentSizeFitter>();
            contentFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            contentFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            ScrollRect scrollRect = itemBarPanel.AddComponent<ScrollRect>();
            scrollRect.content = contentRect;
            scrollRect.viewport = viewportRect;
            scrollRect.horizontal = true;
            scrollRect.vertical = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 28f;

            ItemSlotUI itemSlotPrefab = AssetDatabase.LoadAssetAtPath<ItemSlotUI>(ItemSlotPrefabPath);
            ItemBarUI itemBarUI = itemBarPanel.AddComponent<ItemBarUI>();
            SerializedObject itemBarSO = new SerializedObject(itemBarUI);
            itemBarSO.FindProperty("_itemManager").objectReferenceValue = itemManager;
            itemBarSO.FindProperty("_slotPrefab").objectReferenceValue = itemSlotPrefab;
            itemBarSO.FindProperty("_slotContainer").objectReferenceValue = contentRect;
            itemBarSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(itemBarUI);
        }

        Button grantItemsButton = CreateButton(
            "GrantTestItemsButton",
            canvasObj.transform,
            "아이템 보충 (+1)",
            new Vector2(720f, -40f),
            new Vector2(220f, 68f),
            new Color(0.24f, 0.52f, 0.56f, 1f)
        );
        UnityEventTools.AddPersistentListener(grantItemsButton.onClick, runner.OnClickGrantTestItems);

        // 13. 하단 오른쪽: 턴 종료 / 다시 시작 버튼
        Button endTurnButton = CreateButton(
            "EndTurnButton",
            canvasObj.transform,
            "턴 종료",
            new Vector2(680f, -210f),
            new Vector2(240f, 80f),
            new Color(0.65f, 0.25f, 0.25f, 1f)
        );
        UnityEventTools.AddPersistentListener(endTurnButton.onClick, runner.OnClickEndTurn);

        Button restartButton = CreateButton(
            "RestartButton",
            canvasObj.transform,
            "다시 시작",
            new Vector2(680f, -310f),
            new Vector2(240f, 80f),
            new Color(0.2f, 0.55f, 0.3f, 1f)
        );
        UnityEventTools.AddPersistentListener(restartButton.onClick, runner.OnClickRestart);

        // 14. 트레이 위쪽: 눈금 +1 / -1 / 리롤 테스트 버튼
        Button plusButton = CreateButton(
            "ModifyPlusButton",
            canvasObj.transform,
            "눈금 +1",
            new Vector2(-720f, -70f),
            new Vector2(150f, 68f),
            new Color(0.25f, 0.48f, 0.72f, 1f)
        );
        UnityEventTools.AddPersistentListener(plusButton.onClick, runner.OnClickModifyPlusOne);

        Button minusButton = CreateButton(
            "ModifyMinusButton",
            canvasObj.transform,
            "눈금 -1",
            new Vector2(-560f, -70f),
            new Vector2(150f, 68f),
            new Color(0.62f, 0.42f, 0.2f, 1f)
        );
        UnityEventTools.AddPersistentListener(minusButton.onClick, runner.OnClickModifyMinusOne);

        Button rerollButton = CreateButton(
            "RerollButton",
            canvasObj.transform,
            "리롤",
            new Vector2(-400f, -70f),
            new Vector2(150f, 68f),
            new Color(0.48f, 0.32f, 0.65f, 1f)
        );
        UnityEventTools.AddPersistentListener(rerollButton.onClick, runner.OnClickReroll);

        Button specialRollButton = CreateButton(
            "RollSpecialDiceButton",
            canvasObj.transform,
            "특수 주사위 굴리기 (기본·홀·짝)",
            new Vector2(-560f, 10f),
            new Vector2(470f, 68f),
            new Color(0.78f, 0.56f, 0.16f, 1f)
        );
        UnityEventTools.AddPersistentListener(specialRollButton.onClick, runner.OnClickRollSpecialDice);

        // 15. 씬 저장
        EditorSceneManager.SaveScene(scene, IntegratedScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[IntegratedBattleTestSceneBuilder] 통합 전투 테스트 씬 생성 완료: " + IntegratedScenePath);
    }

    private static T FindFirstAsset<T>() where T : Object
    {
        string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
        if (guids != null && guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }

        return null;
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(TestFolderPath))
        {
            AssetDatabase.CreateFolder("Assets/01.Scripts/Dice", "TEST");
        }

        if (!AssetDatabase.IsValidFolder(TestDataFolderPath))
        {
            AssetDatabase.CreateFolder(TestFolderPath, "Data");
        }
    }

    private static SkillData CreateOrLoadSkill(
        string assetName,
        string skillName,
        int requiredFace,
        SkillEffectType effectType,
        int value)
    {
        string path = TestDataFolderPath + "/" + assetName + ".asset";
        SkillData skill = AssetDatabase.LoadAssetAtPath<SkillData>(path);
        if (skill == null)
        {
            skill = ScriptableObject.CreateInstance<SkillData>();
            AssetDatabase.CreateAsset(skill, path);
        }

        skill.skillName = skillName;
        skill.requiredFace = requiredFace;
        skill.effect = new SkillEffect();
        skill.effect.type = effectType;
        skill.effect.value = value;
        EditorUtility.SetDirty(skill);
        return skill;
    }

    private static CharacterData CreateOrLoadCharacter(
        string assetName,
        string characterName,
        int maxHp,
        List<SkillData> startingSkills)
    {
        string path = TestDataFolderPath + "/" + assetName + ".asset";
        CharacterData data = AssetDatabase.LoadAssetAtPath<CharacterData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<CharacterData>();
            AssetDatabase.CreateAsset(data, path);
        }

        data.characterName = characterName;
        data.maxHp = maxHp;
        data.startingSkills = startingSkills;
        EditorUtility.SetDirty(data);
        return data;
    }

    private static BattleSetup CreateOrLoadBattleSetup(
        string assetName,
        CharacterData player,
        EnemyBaseData enemy,
        EnemyPatternData pattern)
    {
        string path = TestDataFolderPath + "/" + assetName + ".asset";
        BattleSetup setup = AssetDatabase.LoadAssetAtPath<BattleSetup>(path);
        if (setup == null)
        {
            setup = ScriptableObject.CreateInstance<BattleSetup>();
            AssetDatabase.CreateAsset(setup, path);
        }

        SerializedObject so = new SerializedObject(setup);
        so.FindProperty("player").objectReferenceValue = player;
        so.FindProperty("enemy").objectReferenceValue = enemy;
        so.FindProperty("enemyPattern").objectReferenceValue = pattern;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(setup);
        return setup;
    }

    private static DiceData CreateOrLoadDiceData(
        string assetName,
        string diceName,
        string description,
        int[] faces,
        Color diceColor)
    {
        string path = TestDataFolderPath + "/" + assetName + ".asset";
        DiceData data = AssetDatabase.LoadAssetAtPath<DiceData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<DiceData>();
            AssetDatabase.CreateAsset(data, path);
        }

        SerializedObject so = new SerializedObject(data);
        so.FindProperty("_diceName").stringValue = diceName;
        so.FindProperty("_description").stringValue = description;
        so.FindProperty("_diceColor").colorValue = diceColor;

        SerializedProperty facesProp = so.FindProperty("_faces");
        facesProp.arraySize = faces.Length;
        for (int i = 0; i < faces.Length; i++)
        {
            facesProp.GetArrayElementAtIndex(i).intValue = faces[i];
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(data);
        return data;
    }

    private static DiceView EnsureDiceViewPrefab()
    {
        DiceView official = AssetDatabase.LoadAssetAtPath<DiceView>(OfficialDicePrefabPath);
        if (official != null)
        {
            return official;
        }

        DiceView existing = AssetDatabase.LoadAssetAtPath<DiceView>(DicePrefabPath);
        if (existing != null)
        {
            return existing;
        }

        GameObject root = new GameObject("DiceView_Test");
        RectTransform rect = root.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(120f, 120f);

        Image bg = root.AddComponent<Image>();
        bg.color = new Color(0.95f, 0.92f, 0.84f, 1f);

        root.AddComponent<CanvasGroup>();
        DiceView view = root.AddComponent<DiceView>();

        TMP_Text faceText = CreateUIText("FaceText", root.transform, "6", 56, Vector2.zero, new Vector2(120f, 120f));
        faceText.color = Color.black;

        SerializedObject so = new SerializedObject(view);
        so.FindProperty("_faceText").objectReferenceValue = faceText;
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, DicePrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();

        return AssetDatabase.LoadAssetAtPath<DiceView>(DicePrefabPath);
    }

    // 김후목 님의 실제 SkillSlotView 컴포넌트로 스킬 슬롯 UI 생성
    private static SkillSlotView CreateRealSkillSlotView(Transform parent, int index, Vector2 position)
    {
        GameObject slotObj = CreatePanel(
            "SkillSlotView_" + index,
            parent,
            position,
            new Vector2(200f, 220f),
            new Color(0.22f, 0.38f, 0.58f, 1f)
        );

        TMP_Text nameText = CreateUIText("SkillNameText", slotObj.transform, "스킬", 30, new Vector2(0f, 40f), new Vector2(180f, 80f));
        TMP_Text condText = CreateUIText("ConditionText", slotObj.transform, "조건", 24, new Vector2(0f, -35f), new Vector2(180f, 70f));

        // 이번 턴 사용 완료 시 SkillSlotView.Bind가 자동으로 켜주는 오버레이
        GameObject usedMark = CreatePanel(
            "UsedMark",
            slotObj.transform,
            Vector2.zero,
            new Vector2(200f, 220f),
            new Color(0f, 0f, 0f, 0.65f)
        );
        CreateUIText("UsedLabel", usedMark.transform, "[사용 완료]", 28, Vector2.zero, new Vector2(180f, 80f));
        usedMark.SetActive(false);

        SkillSlotView slotView = slotObj.AddComponent<SkillSlotView>();
        SerializedObject so = new SerializedObject(slotView);
        so.FindProperty("skillNameText").objectReferenceValue = nameText;
        so.FindProperty("conditionText").objectReferenceValue = condText;
        so.FindProperty("usedMark").objectReferenceValue = usedMark;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(slotView);

        return slotView;
    }

    private static GameObject CreatePanel(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image img = obj.AddComponent<Image>();
        img.color = color;

        return obj;
    }

    private static TMP_Text CreateUIText(string name, Transform parent, string content, float fontSize, Vector2 position, Vector2 size)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        if (_koreanFont != null)
        {
            text.font = _koreanFont;
        }
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;

        return text;
    }

    private static Button CreateButton(string name, Transform parent, string label, Vector2 position, Vector2 size, Color color)
    {
        GameObject obj = CreatePanel(name, parent, position, size, color);
        Button button = obj.AddComponent<Button>();

        CreateUIText("Label", obj.transform, label, 28, Vector2.zero, size);
        return button;
    }
}
#endif
