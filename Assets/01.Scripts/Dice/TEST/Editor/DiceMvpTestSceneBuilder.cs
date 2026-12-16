#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Assets/01.Scripts/Dice/TEST 폴더에 단독 테스트용 프리팹과 씬을 자동 생성하는 에디터 도구
public static class DiceMvpTestSceneBuilder
{
    private const string ParentFolderPath = "Assets/01.Scripts/Dice";
    private const string TestFolderPath = "Assets/01.Scripts/Dice/TEST";
    private const string DicePrefabPath = "Assets/01.Scripts/Dice/TEST/DiceView_Test.prefab";
    private const string TestScenePath = "Assets/01.Scripts/Dice/TEST/DiceMvpTest.unity";
    private const string KoreanFontPath = "Assets/03.Data/Fonts/Pretendard/Pretendard-Regular SDF.asset";

    private static TMP_FontAsset _koreanFont;

    [MenuItem("Tools/PSH/Create Dice MVP Test Scene")]
    public static void CreateTestScene()
    {
        EnsureFolderExists();
        _koreanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontPath);
        if (_koreanFont == null)
        {
            Debug.LogWarning("[DiceMvpTestSceneBuilder] 한글 폰트를 찾지 못했습니다: " + KoreanFontPath);
        }

        // 1. 새 빈 씬 생성
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // 2. DiceView 테스트 프리팹 생성 후 에셋에서 로드
        CreateDiceViewPrefab();
        AssetDatabase.SaveAssets();
        DiceView dicePrefab = AssetDatabase.LoadAssetAtPath<DiceView>(DicePrefabPath);

        // 3. EventSystem 생성 (Unity Input System 모듈 사용)
        GameObject eventSystemObj = new GameObject("EventSystem");
        eventSystemObj.AddComponent<EventSystem>();
        eventSystemObj.AddComponent<InputSystemUIInputModule>();

        // 4. Canvas 생성
        GameObject canvasObj = new GameObject("Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasObj.AddComponent<GraphicRaycaster>();

        // 5. DiceManager 오브젝트 생성
        GameObject managerObj = new GameObject("DiceManager");
        DiceManager diceManager = managerObj.AddComponent<DiceManager>();

        // 6. 상단 상태 메시지 텍스트
        TMP_Text statusText = CreateText(
            "StatusText",
            canvasObj.transform,
            "주사위 테스트 준비 완료",
            36,
            new Vector2(0f, 380f),
            new Vector2(1400f, 100f)
        );

        // 7. 하단 왼쪽: 주사위 트레이 패널 (DiceTrayUI)
        GameObject trayPanel = CreatePanel(
            "DiceTrayPanel",
            canvasObj.transform,
            new Vector2(-560f, -260f),
            new Vector2(520f, 260f),
            new Color(0.18f, 0.14f, 0.11f, 0.95f)
        );

        HorizontalLayoutGroup layoutGroup = trayPanel.AddComponent<HorizontalLayoutGroup>();
        layoutGroup.childAlignment = TextAnchor.MiddleCenter;
        layoutGroup.spacing = 24f;
        layoutGroup.childControlWidth = false;
        layoutGroup.childControlHeight = false;
        layoutGroup.childForceExpandWidth = false;
        layoutGroup.childForceExpandHeight = false;

        DiceTrayUI diceTrayUI = trayPanel.AddComponent<DiceTrayUI>();
        AssignDiceTrayReferences(diceTrayUI, diceManager, dicePrefab, trayPanel.transform, canvas);

        // 8. 하단 중앙: 더미 스킬 슬롯 3개 (4 이상 / 홀수 / 짝수)
        List<DummySkillSlot> dummySlots = new List<DummySkillSlot>();
        dummySlots.Add(CreateDummySlot(canvasObj.transform, 0, DummySlotCondition.AtLeastFour, new Vector2(-120f, -260f)));
        dummySlots.Add(CreateDummySlot(canvasObj.transform, 1, DummySlotCondition.OddOnly, new Vector2(120f, -260f)));
        dummySlots.Add(CreateDummySlot(canvasObj.transform, 2, DummySlotCondition.EvenOnly, new Vector2(360f, -260f)));

        // 9. 테스트 컨트롤러 생성 및 참조 연결
        GameObject controllerObj = new GameObject("DiceMvpTestController");
        DiceMvpTestController controller = controllerObj.AddComponent<DiceMvpTestController>();
        controller.Setup(diceManager, diceTrayUI, dummySlots, statusText);
        EditorUtility.SetDirty(controller);

        // 10. 하단 오른쪽: 굴리기 / 턴 종료 버튼
        Button rollButton = CreateButton(
            "RollButton",
            canvasObj.transform,
            "새 턴 (굴리기)",
            new Vector2(680f, -210f),
            new Vector2(240f, 80f),
            new Color(0.2f, 0.55f, 0.3f, 1f)
        );
        UnityEventTools.AddPersistentListener(rollButton.onClick, controller.StartNewTurn);

        Button endTurnButton = CreateButton(
            "EndTurnButton",
            canvasObj.transform,
            "턴 종료 (정리)",
            new Vector2(680f, -310f),
            new Vector2(240f, 80f),
            new Color(0.65f, 0.25f, 0.25f, 1f)
        );
        UnityEventTools.AddPersistentListener(endTurnButton.onClick, controller.EndPlayerTurn);

        // 10-2. 주사위 트레이 위쪽: 눈금 +1 / -1 / 리롤 테스트 버튼
        Button plusButton = CreateButton(
            "ModifyPlusButton",
            canvasObj.transform,
            "눈금 +1",
            new Vector2(-720f, -70f),
            new Vector2(150f, 68f),
            new Color(0.25f, 0.48f, 0.72f, 1f)
        );
        UnityEventTools.AddPersistentListener(plusButton.onClick, controller.TestModifyFirstDicePlusOne);

        Button minusButton = CreateButton(
            "ModifyMinusButton",
            canvasObj.transform,
            "눈금 -1",
            new Vector2(-560f, -70f),
            new Vector2(150f, 68f),
            new Color(0.62f, 0.42f, 0.2f, 1f)
        );
        UnityEventTools.AddPersistentListener(minusButton.onClick, controller.TestModifyFirstDiceMinusOne);

        Button rerollButton = CreateButton(
            "RerollButton",
            canvasObj.transform,
            "리롤",
            new Vector2(-400f, -70f),
            new Vector2(150f, 68f),
            new Color(0.48f, 0.32f, 0.65f, 1f)
        );
        UnityEventTools.AddPersistentListener(rerollButton.onClick, controller.TestRerollFirstDice);

        // 11. 씬 저장
        EditorSceneManager.SaveScene(scene, TestScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[DiceMvpTestSceneBuilder] 테스트 씬 생성 완료: " + TestScenePath);
    }

    private static void EnsureFolderExists()
    {
        if (!AssetDatabase.IsValidFolder(TestFolderPath))
        {
            AssetDatabase.CreateFolder(ParentFolderPath, "TEST");
        }
    }

    private static DiceView CreateDiceViewPrefab()
    {
        GameObject root = new GameObject("DiceView_Test");
        RectTransform rect = root.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(120f, 120f);

        Image bg = root.AddComponent<Image>();
        bg.color = new Color(0.95f, 0.92f, 0.84f, 1f);

        root.AddComponent<CanvasGroup>();
        DiceView view = root.AddComponent<DiceView>();

        TMP_Text faceText = CreateText("FaceText", root.transform, "6", 56, Vector2.zero, new Vector2(120f, 120f));
        faceText.color = Color.black;

        SerializedObject so = new SerializedObject(view);
        so.FindProperty("_faceText").objectReferenceValue = faceText;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefabObj = PrefabUtility.SaveAsPrefabAsset(root, DicePrefabPath);
        Object.DestroyImmediate(root);

        return prefabObj.GetComponent<DiceView>();
    }

    private static void AssignDiceTrayReferences(
        DiceTrayUI trayUI,
        DiceManager manager,
        DiceView prefab,
        Transform container,
        Canvas canvas)
    {
        SerializedObject so = new SerializedObject(trayUI);
        so.FindProperty("_diceManager").objectReferenceValue = manager;
        so.FindProperty("_diceViewPrefab").objectReferenceValue = prefab;
        so.FindProperty("_diceContainer").objectReferenceValue = container;
        so.FindProperty("_rootCanvas").objectReferenceValue = canvas;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(trayUI);
    }

    private static DummySkillSlot CreateDummySlot(
        Transform parent,
        int slotId,
        DummySlotCondition condition,
        Vector2 position)
    {
        GameObject slotObj = CreatePanel(
            "DummySkillSlot_" + slotId,
            parent,
            position,
            new Vector2(200f, 220f),
            new Color(0.22f, 0.38f, 0.58f, 1f)
        );

        Image bg = slotObj.GetComponent<Image>();
        TMP_Text label = CreateText("Label", slotObj.transform, "", 28, Vector2.zero, new Vector2(180f, 200f));

        DummySkillSlot slot = slotObj.AddComponent<DummySkillSlot>();
        slot.Setup(slotId, condition, bg, label);
        EditorUtility.SetDirty(slot);
        return slot;
    }

    private static GameObject CreatePanel(
        string name,
        Transform parent,
        Vector2 position,
        Vector2 size,
        Color color)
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

    private static TMP_Text CreateText(
        string name,
        Transform parent,
        string content,
        float fontSize,
        Vector2 position,
        Vector2 size)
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

    private static Button CreateButton(
        string name,
        Transform parent,
        string label,
        Vector2 position,
        Vector2 size,
        Color color)
    {
        GameObject obj = CreatePanel(name, parent, position, size, color);
        Button button = obj.AddComponent<Button>();

        CreateText("Label", obj.transform, label, 28, Vector2.zero, size);
        return button;
    }
}
#endif
