# 적만 바꿔서 단일 전투 테스트

대상 씬: `Assets/00.Scenes/Enemy Test Scene/EnemyTestScene.unity`

## 사용법

1. 플레이를 중지한다.
2. Hierarchy에서 공통 `Battle` 오브젝트를 선택한다.
3. Inspector의 `Enemy Controller`에 `Enemies - Activate One` 안의 원하는 적을 지정한다. 비활성 적도 지정할 수 있다.
4. Play를 누른다.

선택한 적은 자동으로 활성화되고 같은 선택 그룹의 다른 적은 비활성화된다. 적의 기본 데이터와 기본 패턴을 읽어 `BattleSetup_AutoEnemy.asset`에 반영하고, 공통 BattleEntryPoint에도 자동 연결한다. 기존의 적별 BattleSetup을 직접 바꾸거나 적 오브젝트를 따로 켜고 끌 필요가 없다.

씬에 배치한 적을 지정해야 한다. 프로젝트 창의 프리팹 에셋을 직접 지정하는 방식이나 플레이 도중 교체는 지원하지 않는다. 기존 플레이어 데이터는 유지한다. 적의 HP 조건 변형은 해당 적 컨트롤러에 연결된 기존 페이즈 데이터를 사용한다.

## 구현 범위

- `Editor/EnemyTestBattleControllerEditor.cs`: 이 테스트 씬의 BattleController Inspector에서만 동기화한다. 다른 씬과 프리팹 에셋에는 동기화하지 않는다. 에디터 전용이므로 런타임 전투·주사위·몬스터 코드나 플레이어 빌드에는 추가 동작을 넣지 않는다.
- `Data/SingleEnemyTesting/BattleSetups/BattleSetup_AutoEnemy.asset`: 선택한 적 정보만 갱신하는 전용 설정이다. 원본 설정 에셋은 수정하지 않는다.
- UI, 플레이어, 카메라, EventSystem, BattleController, 주사위는 공통 한 세트다.
- Stage_01 및 다른 씬, 다른 담당 스크립트, 기존 적별 설정과 원본 프리팹은 수정하지 않는다.

## 확인한 내용

8종을 각각 선택하며 적 활성 상태와 설정의 HP·패턴 참조가 일치하는지 확인했다. 다른 범위의 BattleController 프리팹에는 동기화가 거부되는 것도 확인했다. 후열 추적자와 광란 사냥개를 바꿔 실제 전투 초기화·DiceView 드래그/레이캐스트·공격/방어·턴 종료·주사위 재생성을 확인했고, 사냥개의 HP 조건 무기절 전환도 확인했다. 게임 화면 확인은 했고 소리는 확인하지 않았다.
