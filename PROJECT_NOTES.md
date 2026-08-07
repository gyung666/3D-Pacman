# 3D Pac-Man (My_project) — 작업 기록

이 문서는 지금까지 Claude와 함께 진행한 작업 내역을 정리한 것입니다. 다른 세션/대화에서 이어서 작업할 때 이 문서를 먼저 공유해주세요.

## 게임 개요

1인칭/3인칭 전환 가능한 3D 팩맨 스타일 게임. 미로는 매 Play마다 절차적으로 랜덤 생성되며, 흰색 펠릿을 모두 먹으면 스테이지 클리어 → 더 크고 어려운 다음 스테이지로 진행.

## 아키텍처 핵심 개념

- **모든 것이 런타임에 절차적으로 생성됨.** `Assets/Scenes/SampleScene.unity`에는 `GameController`(LevelBuilder 부착) 오브젝트 하나만 있고, Play를 누르는 순간 `LevelBuilder.Awake()`가 미로/벽/천장/펠릿/플레이어/유령을 전부 코드로 생성합니다.
- **Play할 때마다 완전히 새로 랜덤 생성** — 미로 모양, 펠릿 배치, 플레이어·유령 시작 위치 전부. (초반엔 "고정된 편집 가능한 템플릿"으로 만들었다가, 사용자가 다시 랜덤화를 요청해서 되돌렸습니다.)
- 에디터에서 Play 없이 미리보기를 하고 싶으면 `GameController`의 `LevelBuilder` 컴포넌트 우클릭 → **"Generate Maze Now"** (ContextMenu). 단, Play를 누르면 그 내용은 무시되고 새로 랜덤 생성됩니다.
- **프리팹 3개**가 `Assets/Prefabs/`에 있고, 이걸 직접 열어서 크기/속도 등을 수정할 수 있습니다:
  - `Player.prefab` — CharacterController + FirstPersonController + Body(캡슐, 노란색)
  - `Ghost.prefab` — CapsuleCollider(트리거) + Ghost 스크립트
  - `CeilingGhost.prefab` — 천장을 기어다니는 유령
- 재질은 `Assets/Materials/`에 있음 (PlayerBody, GhostBase, CeilingGhostBase).

## 스크립트 목록 (`Assets/Scripts/`)

| 파일 | 역할 |
|---|---|
| `LevelBuilder.cs` | 미로 생성(재귀 백트래커 알고리즘), 벽/천장/바닥, 펠릿·유령 배치, 스테이지 진행 관리. 가장 핵심적인 파일. |
| `MazeGrid.cs` | 정적(static) 그리드 상태 저장소. 셀↔월드 좌표 변환, BFS 최단경로(`FindPath`), 거리맵(`BfsDistances`) 제공. Ghost AI가 여기 의존. |
| `GameManager.cs` | 싱글턴. 게임 상태(Playing/StageClear/Lost), 펠릿 카운트, 파워모드 타이머, 스테이지 번호, `PelletProgress`(0~1, 유령 광폭화에 사용), HUD(OnGUI: 우상단 남은 개수/스테이지, 중앙 승리/패배 메시지). |
| `FirstPersonController.cs` | 플레이어 이동, 마우스 시점, 걷기/달리기+스태미나, F키로 1인칭↔3인칭 전환, 3인칭 카메라 벽 충돌 회피(스무딩 포함). |
| `Ghost.cs` | 일반 유령 AI. 성격 4종(0=정면추격, 1=매복, 2=측면, 3=소심), BFS 경로로 이동, 같은 칸에 들어오면 플레이어 정확한 위치로 직진(벽 붙기 대응), 파워모드 중엔 도망 후 접촉 시 랜덤 위치로 텔레포트. |
| `CeilingGhost.cs` | 천장 순찰 유령. 플레이어와 같은 칸(수평 좌표 일치)이 되면 낙하 → 일반 Ghost로 전환. |
| `Pellet.cs` / `PowerPellet.cs` / `StaminaPellet.cs` | 흰색 점수 펠릿 / 노란 파워펠릿(유령 처치 가능) / 초록 스태미나 펠릿(스태미나 완충). |

## 지금까지 구현/수정한 기능 (시간순 요약)

1. 기본 3D 팩맨 게임 최초 구현 (1인칭, 미로, 펠릿, 파워모드, 유령 텔레포트)
2. 유령 항상 추격 + F키 1인칭/3인칭 전환
3. 미로를 재귀 백트래커 알고리즘으로 교체(좁은 통로+막힌 길), 천장 추가, 3인칭 카메라가 플레이어 등을 보도록 수정, 스테이지 진행 시스템, 유령 AI 지능화(BFS+성격), 걷기/달리기+스태미나
4. 씬을 Play 없이 에디터에서 보고 수정할 수 있게 프리팹화 + "Generate Maze Now" 기능 추가
5. 유령이 못 잡는 버그 다수 수정 (아래 "중요 버그" 참조), 천장 유령 낙하 조건을 수직 정렬로 변경, 크기 조정, 스태미나 아이템 추가, 안개로 시야 제한, 분위기(어둡게) 조정
6. 미로/펠릿 배치도 완전 랜덤화로 복귀, 유령이 바닥에 반쯤 묻히는 문제 수정, 아이템 개수 조정
7. 플레이어 축소, 펠릿 100개 제한 제거(다시 전체 배치)
8. 3인칭 줌 깜빡임 수정, 스태미나 락 시간 단축
9. HUD "남은 개수" 항상 0으로 표시되는 버그 수정(GameManager Awake 순서 문제), 3인칭+스프린트 카메라 스냅 완화, 유령 크기 축소 + 근접 추격에 관성 추가(막다른 길 탈출 가능하도록)

## ⚠️ 중요 버그와 교훈 (다시 실수하지 않기 위해)

1. **"유령이 흰 점수 아이템 경로로만 다닌다" 버그 — 진짜 원인은 3가지 복합**:
   - (a) 유령끼리 안 겹치게 만든 "양보" 로직이 너무 광범위해서 추격 중인 유령을 멈춰 세움 → **완전 제거함**.
   - (b) 유령 이동이 격자 셀 "중심"으로만 향해서, 플레이어가 벽 쪽으로 붙으면(중심에서 벗어나면) 마지막 거리를 못 좁힘 → **같은 셀에 들어오면 플레이어의 정확한 위치로 직진하도록 수정** (`Ghost.cs`의 `inPlayerCell` 로직).
   - (c) **가장 결정적**: 유령을 크게 키우면서 유령 위치(캡슐 중심)와 플레이어 위치(발) 사이 Y축 차이가 커져서, 포획 판정이 3D 거리를 쓰다 보니 수평으로 완전히 겹쳐도 거리가 catchRadius를 넘어버림 → **포획 판정을 수평(XZ) 거리로만 계산하도록 변경** (`HorizontalDistance` 헬퍼).
   - CeilingGhost도 같은 이유로 벽에 붙으면 못 잡는 문제가 있었음 → 정렬 판정을 "거리"가 아니라 "같은 셀인가"로 변경.

2. **직렬화 안 되는 필드 함정**: LevelBuilder/CeilingGhost의 private 필드(예: 예전 `groundGhostHeight`, `ceilingY`)에 값을 런타임에 한 번만 설정하면, Play를 멈췄다 다시 시작할 때 그 값이 초기화(0)되어 버그가 생김. `wallHeight`처럼 CeilingGhost가 필요한 값은 **public 필드로 만들어 직렬화**하거나, 아예 필요할 때마다 다시 계산하게 만들어야 함. (현재는 프리팹의 실제 Scale에서 유령 절반 높이를 자동 계산하는 방식(`GhostRestY`)으로 바꿔서 이 문제를 근본적으로 없앰.)

3. **프리팹 vs 스크립트 기본값**: C# 스크립트의 `public float x = 3f;` 같은 기본값을 바꿔도, 이미 씬에 배치된 오브젝트나 이미 저장된 프리팹의 **직렬화된 값은 자동으로 안 바뀜**. 프리팹은 `PrefabUtility.LoadPrefabContents` → 수정 → `SaveAsPrefabAsset`로 직접 패치해야 하고, 씬의 GameController처럼 개별 배치된 컴포넌트는 `manage_components.set_property`로 직접 값을 갱신해야 함.

4. **Unity Editor 프레임 진행이 매우 불규칙함(이 MCP 환경 한정)**: 스크린샷 요청이나 `sleep`을 여러 번 반복해야 겨우 프레임이 진행되는 경우가 많았음 (Time.time이 몇십 초씩 안 움직이다가 갑자기 확 뛰기도 함). Play 모드 테스트할 때 `manage_camera screenshot` → 실제 sleep(5~20초) → 다시 screenshot 패턴을 반복하고, `Time.time`/`Time.frameCount`로 실제 진행 여부를 항상 확인할 것. 에디터 창이 포커스를 잃은 상태에선 InputSystem 키 시뮬레이션(`InputSystem.QueueStateEvent`)으로 걷기/스프린트를 재현해도 프레임이 거의 안 돌아가서 실질적으로 테스트가 안 됨 — 이런 종류(카메라 흔들림 등 "느낌" 검증)는 코드 분석으로 원인을 잡고 사용자의 실제 플레이 피드백으로 확인해야 함.

5. **정적 싱글턴(`GameManager.Instance`)을 다른 오브젝트의 `Awake()`에서 바로 쓰면 안전하지 않음**: Unity는 같은 프레임의 여러 오브젝트에 대해 `Awake()` 호출 순서를 보장하지 않음. `LevelBuilder.Awake()`가 `EnsureGameManager()`로 GameManager를 찾거나 만든 뒤 바로 `GameManager.Instance.totalPellets = ...`를 썼는데, 씬에 이전 "Generate Maze Now" 실행으로 남아있던 GameManager 오브젝트가 있으면 `FindObjectOfType`이 그걸 찾아버리고, 그 오브젝트의 `Awake()`가 아직 실행 안 된 상태라 `Instance`가 null → `NullReferenceException` → "남은 개수" HUD가 항상 0으로 표시되는 버그로 이어졌음. **해결**: `EnsureGameManager()`가 기존 GameManager를 재사용하지 않고 항상 `DestroyImmediate` 후 새로 `AddComponent`하도록 변경(`RemoveExistingPlayer`와 동일한 패턴) — `AddComponent`는 `Awake()`를 동기적으로 즉시 실행하므로 순서가 보장됨.

## 현재 밸런스 수치 (대략)

- 플레이어: 반지름 0.3, 키 1.2 / 걷기 2.2, 달리기 6.5
- 유령: 반지름 0.6, 키 2.6 / 기본속도 3.5, 광폭화 시 최대 +50%(펠릿 다 먹으면), catchRadius 0.9 (막다른 길에서 옆으로 피할 여지를 위해 기존 0.85/1.2에서 축소). 같은 칸에서 플레이어를 직진 추격할 때 `Vector3.SmoothDamp`로 약간의 회전 관성을 줘서(`directChaseSmoothTime=0.12`) 즉각 재조준을 못 하게 함 — 사이드스텝으로 빠져나갈 틈 생김.
- 스태미나: 최대100, 드레인 28/s, 회복 6/s, 0이 되면 15% 찰 때까지 스프린트 잠금
- 안개: Linear, 5~16유닛에서 어두워짐
- 파워펠릿 6개, 스태미나펠릿 5개, 점수펠릿은 개수 제한 없음(빈 칸마다 전부 배치)
- 스테이지 1: 방 9x9(그리드 19x19), 유령 4마리, 천장유령 1마리. 스테이지가 오를수록 방 +2, 유령 수/천장유령 수 증가.

## 다음에 이어서 할 만한 것 (아직 요청받지 않은 것들, 참고용)

- 3인칭+스프린트 카메라 스냅 완화(ease-in 40, ease-out 12)와 유령 근접 추격 관성(SmoothDamp)이 실제 플레이에서 느낌이 괜찮은지 아직 확인받지 못함 — 이번 세션에서 코드 분석 기반으로 수정, MCP 환경에서 실시간 입력 재현이 안 돼서 직접 플레이 피드백 필요
- 사운드/음악 없음
- 스테이지 2 이후 밸런스는 자동 스케일링만 되어 있고 직접 플레이 테스트는 안 해봄

## 재현/확인 방법 (Unity MCP 연결 시)

```
GenerateMazeInEditor()  # LevelBuilder 컴포넌트의 ContextMenu, 에디터 미리보기용
manage_editor(action="play")  # Play 진입
execute_code(...)  # C# 직접 실행해서 상태 확인/조작
```

Unity MCP 연결이 끊기면 다시 연결될 때까지 기다리거나 사용자에게 Unity 에디터 상태 확인을 요청하세요.
