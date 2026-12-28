using OZGL.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EnemyTesting.EditorTools
{
    [CustomEditor(typeof(BattleController))]
    public class EnemyTestBattleControllerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var controller = (BattleController)target;

            if (!EnemyTestSetupSync.IsTestScene(controller) || Application.isPlaying)
            {
                DrawDefaultInspector();
                return;
            }

            serializedObject.Update();
            var previousEnemy = serializedObject.FindProperty("enemyController")
                .objectReferenceValue as EnemyController;

            DrawDefaultInspector();

            serializedObject.Update();
            var selectedEnemy = serializedObject.FindProperty("enemyController")
                .objectReferenceValue as EnemyController;

            if (previousEnemy != selectedEnemy &&
                !EnemyTestSetupSync.TrySynchronize(controller, previousEnemy))
            {
                serializedObject.FindProperty("enemyController").objectReferenceValue = previousEnemy;
                serializedObject.ApplyModifiedProperties();
            }

            EditorGUILayout.HelpBox(
                "플레이 중지 상태에서 Enemy Controller에 씬의 적을 지정하세요. " +
                "활성 적과 테스트 BattleSetup을 자동으로 맞춥니다.",
                MessageType.Info);
        }
    }

    public static class EnemyTestSetupSync
    {
        public const string TestScenePath =
            "Assets/00.Scenes/Enemy Test Scene/EnemyTestScene.unity";

        public const string AutoSetupPath =
            "Assets/01.Scripts/Enemy/Test/TestFolder/Data/SingleEnemyTesting/" +
            "BattleSetups/BattleSetup_AutoEnemy.asset";

        public static bool IsTestScene(BattleController controller)
        {
            return controller != null && controller.gameObject.scene.path == TestScenePath;
        }

        public static bool TrySynchronize(
            BattleController controller,
            EnemyController previousEnemy = null)
        {
            if (!IsTestScene(controller) || Application.isPlaying)
                return false;

            var battleFields = new SerializedObject(controller);
            var enemy = battleFields.FindProperty("enemyController")
                .objectReferenceValue as EnemyController;
            var entryPoint = battleFields.FindProperty("battleEntryPoint")
                .objectReferenceValue as BattleEntryPoint;

            if (enemy == null || entryPoint == null ||
                enemy.gameObject.scene != controller.gameObject.scene ||
                entryPoint.gameObject.scene != controller.gameObject.scene)
            {
                Debug.LogWarning("같은 테스트 씬에 있는 적과 BattleEntryPoint를 연결해주세요.", controller);
                return false;
            }

            var enemyFields = new SerializedObject(enemy);
            var data = enemyFields.FindProperty("data").objectReferenceValue as EnemyBaseData;
            var pattern = enemyFields.FindProperty("patternData")
                .objectReferenceValue as EnemyPatternData;

            if (data == null || data.maxHp < 1 || pattern == null ||
                pattern.actions == null || pattern.actions.Count == 0)
            {
                Debug.LogWarning("적의 기본 데이터와 행동 패턴을 확인해주세요.", enemy);
                return false;
            }

            var entryFields = new SerializedObject(entryPoint);
            var template = entryFields.FindProperty("editorTestSetup")
                .objectReferenceValue as BattleSetup;

            if (template == null || template.Player == null)
            {
                Debug.LogWarning("기존 테스트 BattleSetup의 플레이어 데이터를 연결해주세요.", entryPoint);
                return false;
            }

            var setup = AssetDatabase.LoadAssetAtPath<BattleSetup>(AutoSetupPath);
            bool createAsset = setup == null;

            if (createAsset)
            {
                if (!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(AutoSetupPath)))
                {
                    Debug.LogWarning("자동 설정 경로에 다른 에셋이 있습니다.", controller);
                    return false;
                }

                setup = Object.Instantiate(template);
                setup.name = "BattleSetup_AutoEnemy";
            }
            else
            {
                Undo.RecordObject(setup, "Match enemy test setup");
            }

            var setupFields = new SerializedObject(setup);
            setupFields.FindProperty("player").objectReferenceValue = template.Player;
            setupFields.FindProperty("enemy").objectReferenceValue = data;
            setupFields.FindProperty("enemyPattern").objectReferenceValue = pattern;
            setupFields.ApplyModifiedProperties();

            // Create/save only the dedicated test asset. Never copy or save source assets.
            if (createAsset)
                AssetDatabase.CreateAsset(setup, AutoSetupPath);
            else
                AssetDatabase.SaveAssetIfDirty(setup);

            entryFields.FindProperty("editorTestSetup").objectReferenceValue = setup;
            entryFields.ApplyModifiedProperties();

            if (PrefabUtility.IsPartOfPrefabInstance(entryPoint))
                PrefabUtility.RecordPrefabInstancePropertyModifications(entryPoint);

            if (previousEnemy != null && previousEnemy != enemy &&
                previousEnemy.gameObject.scene == controller.gameObject.scene)
            {
                SetActive(previousEnemy.gameObject, false);
            }

            Transform parent = enemy.transform.parent;

            if (parent != null && parent.name == "Enemies - Activate One")
            {
                foreach (Transform sibling in parent)
                {
                    if (sibling.GetComponent<EnemyController>() != null)
                        SetActive(sibling.gameObject, sibling == enemy.transform);
                }
            }

            SetActive(enemy.gameObject, true);
            EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
            return true;
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target.activeSelf == active)
                return;

            Undo.RecordObject(target, "Select test enemy");
            target.SetActive(active);

            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }
    }
}
