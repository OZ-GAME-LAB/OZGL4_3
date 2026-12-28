# EnemyTestScene에서 일반 적 한 종씩 테스트

씬: `Assets/00.Scenes/Enemy Test Scene/EnemyTestScene.unity`

## 선택 방법

1. 플레이를 중지한다.
2. Hierarchy에서 현재 활성화된 `Test_01`~`Test_08` 루트를 비활성화한다.
3. 테스트할 루트 하나만 활성화한다.
4. Play를 누른다.

| 루트 | 테스트할 적 | HP | 페이즈 |
|---|---|---:|---|
| Test_01_RustSwordsman | 녹슨 검병 | 26 | 고정 패턴 |
| Test_02_ShellGuard | 껍질 수호자 | 34 | 고정 패턴 |
| Test_03_RearStalker | 후열 추적자 | 22 | 고정 패턴 |
| Test_04_HexAcolyte | 쇠약술사 | 24 | 고정 패턴 |
| Test_05_FrenzyHound | 광란 사냥개 | 28 | HP 14 이하, 기절 없이 전환 |
| Test_06_MoltingBeetle | 탈피 딱정벌레 | 32 | HP 16 이하, 기절 없이 전환 |
| Test_07_EmberImp | 잿불 임프 | 20 | HP 8 이하, 기절 없이 전환 |
| Test_08_ChainJailer | 사슬 간수 | 30 | 고정 패턴 |

기본 선택은 Test_01_RustSwordsman이다. 여러 루트를 동시에 활성화하거나 플레이 중에 선택을 바꾸지 않는다. 각 루트는 전투 진입점, 주사위, 입력 시스템, UI와 적 참조를 독립적으로 가지고 있다. 플레이 중 전환 시에는 이미 초기화된 전투 상태와 주사위 연출을 재사용하게 되므로 지원하지 않는다.

## 사용법

- 생성된 주사위를 기존 공격/방어 슬롯에 드래그한다.
- 플레이어 턴 종료 버튼으로 적 행동을 실행한다.
- 적 머리 위 예고와 하단 HP·방어도를 확인한다.
- 변형 적은 공격으로 HP 조건을 만족시키면 기존 RefreshPhase와 예고 갱신 경로로 새 패턴을 사용한다.
- 플레이어는 1명이므로 적의 전방·후방 공격 모두 같은 플레이어를 대상으로 한다. 두 플레이어 사이의 대상 구분은 노드 전투 같은 다중 파티 환경에서 별도로 확인해야 한다.
- 전투 종료 후에는 기존 BattleEntryPoint의 결과 처리에 따라 Main으로 돌아간다. 돌아간 씬은 저장하지 않아도 되며, 다음 테스트는 EnemyTestScene을 열고 선택한 뒤 실행한다.

## 변경 범위

- 기존 파일 변경: EnemyTestScene과 IgnoreAsset/AGENTS.md의 검증 주의사항만.
- 새 설정: `TestFolder/Data/SingleEnemyTesting/BattleSetups`에 적별 BattleSetup 8개.
- 새 폰트: `TestFolder/Data/SingleEnemyTesting/Fonts/SingleEnemyTestingFont.asset`. 한글 안내를 위한 전용 복사본이다.
- 새 문서: 이 파일.
- 다른 씬, Stage_01, 정식 전투 스크립트, 기존 몬스터 프리팹·스탯·패턴은 수정하지 않았다.
- 범위 밖 저장 발견: 폰트 복사 작업 시각에 기존 `Pretendard-Regular SDF.asset`, `Encounter_Pool_Test.asset`, `Encounter_Pool_Elite_Test.asset`도 함께 저장되어 작업 전 파일 해시와 달라졌다. 풀 내용을 바꾸는 코드는 실행하지 않았다. 기존 편집을 임의로 덮어쓰지 않도록 이 세 파일은 자동 복원하지 않았다.
- 새 런타임 테스트 스크립트는 없다. BattleEntryPoint, BattleController, NormalEnemyController, DiceView, SkillSlotView 등 기존 기능으로 실행한다.

## 검증

- 8개 구성의 적 데이터, BattleSetup, 주사위 매니저, 트레이, 턴 종료 버튼이 각 구성 내부의 올바른 참조를 사용하는지 확인.
- Play Mode에서 8종 모두 정식 진입점을 통해 단일 전투 초기화 확인.
- 실제 DiceView 드래그 이벤트와 UI 레이캐스트로 공격·방어, 주사위 소모 확인.
- 총 48회 적 턴에서 다음 플레이어 턴 복귀, 주사위 재생성, HP 표시 확인.
- 변형 3종은 기존 전투 피격 처리로 HP 조건을 만족시켜 무기절 전환 확인.
- 게임 화면에서 한글 안내·체력·행동 예고를 확인. 소리는 검증하지 않았다.
