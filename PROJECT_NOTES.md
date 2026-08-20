# 3D Pac-Man (My_project) — 작업 기록

이 문서는 지금까지 Claude와 함께 진행한 작업 내역을 정리한 것입니다. 다른 세션/대화에서 이어서 작업할 때 이 문서를 먼저 공유해주세요.

## ✅ 최근 완료: 유령 모델이 공중에 떠 있던 버그 수정 (2026-08-20, 같은 세션 마지막)

**증상**: 위 항목(모델 방향/회전 등)을 다 고친 뒤에도 사용자가 "유령이랑 팩맨 모델이 여전히 깨져 보이고, 유령이 바닥에서 붕 떠 있다"고 재확인함. 확인해보니 **팩맨(Player)은 정상**이었고 **유령(Ghost) 4종 색상 모델 + 겁먹은 모델만** 바닥보다 정확히 1.3만큼 공중에 떠 있었음.

**원인**: 이번 세션 초반에 Ghost.prefab에 모델을 구울 때 `PrefabUtility.LoadPrefabContents()`로 프리팹을 열면 루트(Ghost)가 항상 월드 원점 `(0,0,0)`에 로드되는데, "바닥(y=0)에 발이 닿게 앵커링"하는 계산(`anchorFloorWorldY=0f`)을 이 상태에서 그대로 돌려버림. 원래 런타임 코드(리팩토링 전)는 이 앵커링을 **실제 스폰 위치(y=`GhostRestY`≈1.3)에 이미 가 있는 상태**에서 호출했었기 때문에 정상 작동했었는데, 에디터에서 구울 때는 그 전제가 깨져서 모델이 "루트가 0에 있을 때 바닥에 닿는 위치"에 고정되어버렸고, 실제 게임에서 루트가 1.3으로 올라가면 모델도 같이 1.3만큼 떠버린 것.
- **해결**: 다시 구울 때 루트를 임시로 `(0, GhostRestY, 0)`(실제 스폰 높이)로 옮겨놓고 앵커링 계산을 한 뒤, 계산이 끝나면 루트를 다시 `(0,0,0)`으로 되돌림(런타임엔 `Instantiate(prefab, pos, ...)`가 위치를 항상 덮어써서 프리팹 자체의 저장된 위치는 무관함). 색상 모델 4개 + 겁먹은 모델 전부 다시 구워서 바닥 높이(y=0)에 정확히 맞도록 수정 완료.
- **검증**: 모델의 실측 월드 바운드 최하단이 정확히 `y=0.00`으로 나오는 것 확인, Play 모드 스크린샷으로도 유령 발이 바닥에 붙어 있는 것 확인함.
- **교훈**: 런타임 코드를 "에디터에서 한 번 구워두는" 방식으로 옮길 때, 원래 코드가 **암묵적으로 전제하던 실행 시점의 상태**(여기선 "이미 스폰 위치에 있음")를 그대로 재현해주지 않으면 똑같은 계산식이라도 다른 결과가 나옴 — 바운즈/앵커링처럼 위치에 의존하는 계산을 에디터에서 재현할 땐 실제 런타임과 같은 조건(위치·스케일 등)을 먼저 맞춰놓고 계산할 것.

## ✅ 최근 완료: 모델 방향/유령 추격 회전/3인칭 자유 카메라/천장유령 낙하 유지 (2026-08-20, 같은 세션 후반부)

**사용자가 발견한 "모델이 깨져 보인다"의 실제 원인**: 셰이더/텍스처 문제가 아니라, `Ghost.PickNewDirection()`/`Wander()`/`FleeFrom()`이 `targetWorldPos`를 `MazeGrid.CellToWorld()`에서 그대로 가져오는데 이 함수는 **항상 y=0을 반환**함(수평 그리드만 취급). `Vector3.MoveTowards`가 위치를 매 프레임 그 목표로 끌어당기다 보니, 첫 번째 셀 이동이 끝나는 시점에 유령이 정확히 바닥(y=0)까지 가라앉아버림(원래 쉬는 높이는 `GhostRestY`≈1.3) — 몇 초만 플레이해도 유령이 바닥에 반쯤 파묻힌 것처럼 보임. **오늘 있었던 리팩토링과는 무관한, 훨씬 이전부터 있던 잠재 버그**였음(git diff로 확인 — 해당 라인은 이번 세션에서 건드리지 않았음).
- **해결**: `Ghost.cs`에 `restY` 필드 추가(`Activate()`에서 스폰/착지 시점의 실제 y로 설정), 그리드 목표 위치를 계산하는 모든 곳(`PickNewDirection`/`FleeFrom`/`Wander`/`TeleportToRandomSpawn`)에서 y를 `restY`로 강제 고정. Play 17초 이상 검증해서 유령이 y=1.30을 계속 유지하는 것 확인함.

**나머지 요청 4가지**:
1. **VARCO 모델이 전부 등(뒤)이 아니라 정면이 카메라 쪽(로컬 -Z)을 향하도록 export되어 있었음** — `Player.prefab`의 Body, `Ghost.prefab`의 모델 5개, `CeilingGhost.prefab`의 VisualModel 전부 로컬 Y 180도 회전시켜 정면이 로컬 +Z(= Unity의 `transform.forward` 관례)를 향하도록 통일함. 이제 3인칭에서 카메라가 정상적으로 등을 봄(스크린샷으로 확인).
2. **유령이 이동/추격 방향으로 회전**: `Ghost.cs` `Update()`에 `faceDir`(이번 프레임 실제 이동 방향 — 그리드 경로 또는 플레이어 직진 추격)을 계산해 `Quaternion.LookRotation` + `RotateTowards`(속도 `turnSpeed=540°/s`)로 부드럽게 회전하도록 추가.
3. **3인칭 카메라 자유 회전**: `FirstPersonController.cs`에 `cameraYaw`(3인칭 전용, 플레이어 자체 회전과 분리된 카메라 궤도 각도)를 추가. 3인칭에서는 마우스 X가 `transform.Rotate` 대신 `cameraYaw`를 돌리고, `LateUpdate()`의 카메라 위치/조준이 `transform`이 아니라 `cameraYaw`/`cameraPitch`로 직접 계산되도록 변경 — 카메라가 캐릭터를 빙글 돌아도 캐릭터 자체는 돌지 않음.
4. **3인칭 이동은 카메라 기준, 캐릭터는 이동 방향으로 자동 회전**: 이동(WASD)이 `cameraYaw` 기준 상대 방향으로 계산되고, 실제 이동 중일 때만 캐릭터가 그 방향으로 `thirdPersonTurnSpeed=540°/s`로 회전(고전 3인칭 액션 게임 방식). 1인칭은 기존과 동일(마우스가 캐릭터를 직접 회전).
5. **천장유령이 착지해도 빨간 유령으로 안 바뀌고 자기 모습 그대로 추격**: `CeilingGhost.prefab`에 `Ghost` 컴포넌트를 하나 더 추가(평소엔 비활성, `normalModelInstances=[VisualModel]` 하나만 연결 — 색상 모델 없이 항상 이 몬스터 모습만 씀). 착지 시(`CeilingGhost.LandAndBecomeGhost()`) 오브젝트를 파괴하고 새로 스폰하는 대신 **같은 GameObject를 그대로 재사용**: `transform.rotation`을 `Quaternion.identity`(똑바로 서기)로 바꾸고 `CeilingGhost`를 비활성화, 이미 붙어있던 `Ghost`를 활성화해서 추격을 이어받음. 반대로 추격을 포기하면(`Ghost.ReturnToCeiling()`) 같은 오브젝트에서 `Ghost`를 끄고 `CeilingGhost`를 다시 켜면서 회전을 `Quaternion.Euler(180,0,0)`(거꾸로 매달림)으로 되돌리고 `InitRising()` 호출. `LevelBuilder.SpawnGroundGhostAt`/`SpawnCeilingGhostAt`(파괴 후 재생성 방식)는 이제 안 쓰여서 삭제함. Play 모드에서 플레이어를 천장유령 바로 아래로 순간이동시켜 실제로 낙하 → 같은 GameObject가 `CeilingGhost` 비활성/`Ghost` 활성/회전 (0,0,0)/몬스터 비주얼 그대로 유지되는 것까지 확인함.

이 다섯 가지 전부 Play 모드에서 직접 테스트하고 확인함(스크린샷 + 컴포넌트 상태 조회).

## 게임 개요

1인칭/3인칭 전환 가능한 3D 팩맨 스타일 게임. 미로는 매 Play마다 절차적으로 랜덤 생성되며, 흰색 펠릿을 모두 먹으면 스테이지 클리어 → 더 크고 어려운 다음 스테이지로 진행.

## 아키텍처 핵심 개념

- **모든 것이 런타임에 절차적으로 생성됨.** `Assets/Scenes/Stage1.unity`(예전 이름 SampleScene, 사용자가 리네임함)에는 `GameController`(LevelBuilder 부착) 오브젝트 하나만 있고, Play를 누르는 순간 `LevelBuilder.Awake()`가 미로/벽/천장/펠릿/플레이어/유령을 전부 코드로 생성합니다.
- **실제 3D 모델(VARCO 3D)이 적용됨** — `Assets/VARCO3DImports/`에 있는 USDZ 모델(Player=Smiling Pac-Man, 유령4종=Red/Pink/3D Orange/3D Blue, 파워모드용=Blue Ghost Plush, 천장유령=Riveted Metal Monster)이 `Player.prefab`/`Ghost.prefab`/`CeilingGhost.prefab`에 **에디터에서 미리 자식으로 박아넣어져 있음**(런타임 계산 없음, 캡슐 렌더러는 프리팹에서 영구 비활성화). 유령은 색상별 모델 4개를 전부 자식으로 가지고 있고 `Ghost.modelIndex`로 그중 하나만 활성화함.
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
10. 3인칭으로 "전진" 스프린트할 때만 카메라가 달달거리는(judder) 문제의 실제 원인을 찾아 수정 — 아래 버그/교훈 6번 참조
11. 스테이지 1~9 난이도를 점수 펠릿 수 기준으로 명시적으로 재설계(펠릿 수 → 맵 크기 역산, 파워/스태미나 펠릿 비율, 유령 수/천장유령 증가 공식, 광폭화 스테이지4부터 게이팅), 유령 이동속도를 걷기속도보다 느리게 낮춰 "스태미나 다 쓰면 무조건 잡히는" 문제 근본 수정, 스태미나 용량 보조 상향 — 아래 밸런스 수치 참조
12. 유령 시야범위(`visionRange`) + 추격 기억시간(`chaseMemoryDuration`) 시스템 추가(무한정 추격하던 걸 범위 기반으로 변경), 천장유령이 낙하 후 플레이어를 놓치면 다시 천장으로 복귀하도록 왕복 사이클 구현(`fromCeiling` 플래그 + `LevelBuilder.SpawnCeilingGhostAt`)
13. 천장 복귀에 상승 애니메이션 추가(하강과 대칭), 추격 기억시간 5→3초로 축소, 파워펠릿 먹으면 유령들이 즉시 플레이어에게서 도망가도록 수정(부수적으로 도망 로직의 실제 버그도 발견해서 같이 고침) — 아래 버그/교훈 9번 참조
14. **VARCO 3D(AI 3D 생성 서비스)에서 만든 실제 모델을 게임에 적용** — 플레이어(Smiling Pac-Man), 유령 4종 색상별 모델(Red/Pink/3D Orange/3D Blue, 스테이지당 4종 순환), 파워모드 전용 겁먹은 모델(Blue Ghost Plush), 천장유령(Riveted Metal Monster, 뼈대 있음)까지 전부 실제 3D 모델로 교체(최초엔 런타임 동적 부착 방식이었음)
15. 유령/천장유령 비주얼을 런타임 동적 계산(`LevelBuilder.AttachVisualModel`) 방식에서 **에디터에 미리 박아넣는 방식으로 리팩토링** — `Ghost.prefab`/`CeilingGhost.prefab`에 모델을 미리 자식으로 붙이고 `Ghost.modelIndex`로 색상만 토글하도록 변경. 아래 버그/교훈 14번 참조
16. 유령이 시간이 지나면 바닥에 가라앉는 오래된 잠재 버그 발견 및 수정(아래 버그/교훈 15번 참조), VARCO 모델들의 정면 방향을 전부 `+Z`로 통일, 유령이 이동/추격 방향으로 회전하도록 추가, 3인칭 카메라를 캐릭터 회전과 분리된 자유-궤도 방식으로 전면 재작성, 천장유령이 착지해도 같은 오브젝트/같은 모습을 유지한 채 서서 추격하도록 재설계(파괴 후 재생성 방식 폐기)
17. 유령 색상 모델 4종 + 겁먹은 모델이 바닥보다 1.3만큼 공중에 떠 있던 버그 발견 및 수정(아래 버그/교훈 16번 참조) — 프리팹을 에디터에서 구울 때 루트 위치가 런타임 스폰 위치와 달랐던 게 원인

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

6. **얇은 Raycast는 코너 모서리 근처에서 hit/miss가 극도로 불안정함 — 3인칭 카메라가 "전진" 스프린트할 때만 달달거리던(judder) 진짜 원인**: `FirstPersonController.LateUpdate()`의 3인칭 카메라 장애물 회피가 `Physics.Raycast`로 플레이어 "뒤쪽"에 벽이 있는지 매 프레임 검사하는데, 이 미로는 1칸 폭 통로라 코너가 4유닛마다 있고 `thirdPersonDistance`(3.6)가 그 근처라서, 코너를 지날 때 얇은 레이가 모서리를 스치며 극도로 민감하게 hit/miss를 반복함. 실측: 같은 위치를 0.3유닛씩 옮기며 hit 결과가 뒤집히는 빈도가 얇은 Raycast는 8.5%, `Physics.SphereCast`(반경 0.3)는 1.6%로 약 5.4배 안정적이었음. `cameraEaseInSpeed`(빠르게 당김)/`cameraEaseOutSpeed`(느리게 복귀)의 비대칭 때문에 이 반복되는 hit/miss가 톱니파 진동으로 보였고, 스프린트는 셀 경계를 넘는 빈도를 3배로 늘려 이걸 눈에 띄게 만들었음. 후진/측면 이동에서 덜한 이유는 카메라 뒤쪽 레이가 그 방향으로는 이미 검증된(뚫린) 공간을 향하는 경우가 많아서고, 1인칭은 이 회피 로직 자체가 없어서 문제가 없었음. **해결**: 카메라 회피 검사를 `Physics.Raycast` → `Physics.SphereCast(radius=cameraCollisionRadius=0.3)`로 교체. **교훈**: 카메라 장애물 회피/충돌 감지에는 얇은 Raycast보다 SphereCast(약간의 반경)를 기본으로 쓸 것 — Cinemachine 등 기존 3인칭 카메라 솔루션들도 이 이유로 SphereCast/CapsuleCast를 씀.

7. **유령 속도가 플레이어 걷기속도보다 빠르면 스태미나 락아웃이 "운"이 아니라 "필연적인 죽음"이 됨**: 스태미나가 0이 되면 15% 찰 때까지(약 2.5초) 스프린트가 잠기고 그동안 걷기속도(2.2)로만 이동 가능한데, 유령 이동속도(3.5)가 걷기보다 빠르면 이 락아웃 구간 동안 유령이 반드시 거리를 좁혀옴 — 스태미나 최대치를 얼마나 늘려도 "위기가 오는 시점"만 늦춰질 뿐 락아웃 중 필연적으로 잡히는 구조적 문제는 그대로 남음. **해결**: 유령 기본 이동속도를 걷기속도보다 살짝 느리게(3.5→2.0) 낮춰서, 락아웃 중에도 최소한 거리가 벌어지진 않게 함. 스태미나 용량(100→130)도 보조적으로 상향. **교훈**: "추격자 속도 vs 도망자의 최저 속도(강제 상태 포함)" 관계를 항상 먼저 확인할 것 — 도망자가 낼 수 있는 가장 느린 속도보다 추격자가 빠르면, 다른 수치를 아무리 조정해도 결국 잡히게 되어 있음.

8. **큰 씬 YAML 파일을 텍스트로 직접 수정 + 스크립트 여러 개 동시 수정 시 Unity MCP 연결이 오래 끊길 수 있음**: `Stage1.unity`(당시 SampleScene)의 컴포넌트 필드를 직접 편집하면서 동시에 스크립트 3~4개를 고치고 `refresh_unity`를 호출하면, 도메인 리로드+씬 리임포트가 겹쳐서 Unity가 1~2분 이상 응답을 안 하고 MCP 연결이 완전히 끊기는(WinError 10053) 경우가 있었음. 이럴 땐 무리하게 재시도하지 말고 사용자에게 Unity 에디터 상태 확인/재시작을 요청할 것.

9. **Play 모드가 켜진 상태에서 스크립트 파일을 수정하면 static 필드가 조용히 초기화됨 — 디버깅할 때 반드시 Stop 먼저 할 것**: 스크립트를 고치면 Unity가 Play 중이라도 즉시 재컴파일+도메인 리로드를 하는데, 이때 씬의 런타임 오브젝트(유령 등)는 그대로 살아있지만 `MazeGrid.width/height/walkable` 같은 static 필드는 기본값(0/null)으로 리셋되고 `LevelBuilder.Awake()`가 다시 실행되지 않으므로 아무도 재채워주지 않음. 그 상태로 `execute_code`로 `Ghost.ValidOptions()` 등을 테스트했더니 모든 방향이 "벽"으로 나와서 "도망 로직이 고장났다"고 오판했었음 — 실제로는 로직은 정상이었고 `MazeGrid.width=0`이라 `IsWalkable`이 항상 false를 반환한 것. **교훈**: 코드를 수정한 뒤에는 반드시 `manage_editor(action="stop")` → 재수정 확인 → 다시 `play`로 깨끗하게 재시작하고 나서 검증할 것. Play 중에 스크립트를 고치고 바로 이어서 테스트하지 말 것.

10. **UnityMCP 연결이 끊기는 진짜 원인이 프로젝트 폴더 리네임이었던 사례**: 이 프로젝트가 예전에 "My_project"라는 이름이었다가 "3D_Pacman"으로 폴더명이 바뀌었는데, `~/.claude.json`의 `projects` 항목은 경로 문자열을 키로 쓰기 때문에 새 경로(`C:\Unity\3D_Pacman`)에는 `mcpServers.UnityMCP` 등록 자체가 없어져 있었음(예전 `My_project`/`2D_Project` 경로에는 남아있었음). Unity 에디터의 MCP 포트(6400)는 정상으로 열려 있었는데도 Claude 쪽에 연결 시도 자체가 없어서 안 붙었던 것 — "포트가 문제인가?"로 착각하기 쉬우니, Unity 재시작으로도 안 되면 `~/.claude.json`에서 현재 프로젝트 경로 키(백슬래시/슬래시 두 변형 다 확인)의 `mcpServers`가 비어있는지부터 확인할 것.

11. **VARCO 3D(AI 3D 생성 서비스)에서 FBX로 직접 다운로드한 텍스처는 조각보처럼 깨져 보임 — "브릿지" 내보내기(USDZ)를 쓰면 깨끗하게 나옴**: 원인은 Unity 임포트 설정이 아니라 소스 텍스처 자체(AI가 여러 각도 이미지를 UV 위에 구워 넣는 과정에서 생기는 패치 경계)였음. VARCO의 "브릿지 연결" 내보내기 기능은 `Assets/VARCO3DImports/<uuid>/<uuid>.usdz`로 들어오고 셰이더가 `Shader Graphs/usd_preview_surface`로 자동 지정되며 텍스처가 깨지지 않음. 새로 받은 모델 파일 이름은 UUID라 `AssetDatabase.RenameAsset()`으로 폴더+파일(+있으면 `.controller`)을 한 번에 바꿔줄 것 — GUID/참조가 안 깨짐.

12. **프리팹 스테이지가 열려 있어도 `GameObject.Find()`는 스테이지가 아니라 현재 로드된 씬을 검색함**: `manage_prefabs(open_prefab_stage)`로 Player.prefab을 열어놓고 `execute_code`에서 `GameObject.Find("Player")`로 찾아 수정했는데, 실제로는 씬(`Stage1.unity`)에 예전에 남아있던 동명의 "Player" 잔재 오브젝트를 수정한 것이었고 진짜 프리팹 내용은 그대로였음(`save_prefab_stage`는 성공한다고 나오지만 파일은 안 바뀜). **해결**: `UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage().prefabContentsRoot`로 스테이지의 실제 루트 오브젝트를 직접 참조해야 함. 수정 후 반드시 실제 `.prefab` 파일을 다시 읽어서 확인할 것 — 툴 응답의 "success"만 믿지 말 것.

13. **VARCO 브릿지로 모델을 내보내면 현재 열려있는 씬에도 미리보기용 인스턴스를 자동으로 배치함**: 씬 루트에 UUID 이름의 오브젝트 7개가 갑자기 나타났던 게 이것 — 게임 로직과는 무관한 순수 편집기용 잔재라 안전하게 지워도 됨(게임은 `LevelBuilder`가 에셋 경로로 직접 참조해서 런타임에 새로 생성하므로 이 인스턴스들과 무관).

14. **모델 활성/비활성 전환 로직을 `Start()`에만 넣으면 Play 없이 하는 에디터 미리보기("Generate Maze Now")에서 항상 첫 번째 모델(index 0)만 보임**: 유령 비주얼을 에디터에 미리 박아넣는 리팩토링을 하면서 `Ghost.UpdateVisual()`(어떤 색상 모델을 활성화할지 정하는 함수)을 `Start()`에서만 호출하게 했더니, `Start()`는 Play 모드에 진입할 때만 자동 호출되고 에디터 미리보기(`GenerateMazeInEditor()` → `LevelBuilder.CreateGhostAt()`)는 Play 없이 동기적으로 실행되는 코드라서 `Start()`가 전혀 안 불려 4마리 전부 빨간색(index 0)으로만 보였음. **해결**: `UpdateVisual()`을 `public`으로 바꾸고, `LevelBuilder.CreateGhostAt()`이 `ghost.modelIndex`를 설정한 직후 직접 `ghost.UpdateVisual()`을 호출하도록 함 — `Start()`가 나중에 다시 호출해도 멱등이라 문제없음. **교훈**: 프리팹에 미리 값을 박아넣는(bake) 리팩토링을 할 때, "스폰 시점에 즉시 반영돼야 하는 시각적 상태"를 `Start()` 같은 라이프사이클 콜백에만 의존하게 만들면 Play 없는 에디터 미리보기 경로가 깨진다 — 그런 상태 갱신 로직은 별도 public 메서드로 빼서 스포너 코드가 직접 호출하게 할 것.

15. **`MazeGrid.CellToWorld()`는 항상 y=0을 반환하는데, 유령 이동 목표(`targetWorldPos`)를 그 값 그대로 썼더니 몇 초 뒤 유령이 바닥에 파묻힘**: `MazeGrid`는 수평 그리드만 다루므로 `CellToWorld(x,z)`의 결과 y는 항상 0인데, `Ghost.PickNewDirection()`/`Wander()`/`FleeFrom()`이 이 값을 그대로 `targetWorldPos`에 대입하고 `Update()`의 `Vector3.MoveTowards(transform.position, targetWorldPos, ...)`가 위치 전체(y 포함)를 그 목표로 끌어당김 — 스폰 높이(`GhostRestY`≈1.3)에서 첫 셀 하나만 이동해도 목표 y=0에 도달해버려서 유령이 정확히 바닥 높이로 가라앉고, 그 다음부터는 모든 목표도 y=0이라 다시는 안 올라옴(사용자가 "모델이 깨져 보인다"고 느낀 원인이 바로 이것 — 몇 초만 플레이해도 유령들이 반쯤 바닥에 파묻힌 것처럼 보임). 이번 세션의 다른 리팩토링과는 무관하게 이전부터 있던 버그였음(git diff로 확인). **해결**: `Ghost.cs`에 `restY` 필드를 추가해 `Activate()`(스폰/착지 시점)에 실제 y를 캡처해두고, 그리드 목표 위치를 계산하는 모든 곳에서 `CellToWorld()`의 y 대신 `restY`를 사용하도록 통일. **교훈**: 그리드 좌표계 헬퍼가 "일부 축만 다룬다"는 사실을 헬퍼 자체의 반환값 형태만 보고 잊기 쉬움 — 2D 그리드 유틸의 반환값을 3D 월드 좌표에 그대로 대입하기 전에, 무시된 축이 어떤 기본값으로 채워지는지 항상 확인할 것.

16. **런타임 코드를 "프리팹에 미리 굽는" 방식으로 옮길 때, `PrefabUtility.LoadPrefabContents()`로 연 프리팹의 루트는 항상 월드 원점(0,0,0)이라는 걸 깜빡하면 위치 의존적 계산이 조용히 틀어짐**: 유령 색상 모델을 구울 때 "바닥(y=0)에 발이 닿게" 앵커링하는 계산을 그대로 재사용했는데, 원래 이 계산은 런타임에 유령이 **실제 스폰 위치(y=`GhostRestY`≈1.3)에 이미 가 있는 상태**에서 호출되는 걸 전제로 짜여 있었음. 에디터에서 구울 땐 루트가 0에 있는 채로 같은 계산을 돌리는 바람에, 모델이 "루트=0일 때 바닥에 닿는" 위치에 고정되어버렸고 실제 게임에서 루트가 1.3으로 올라가면 모델도 같이 1.3만큼 공중에 뜸(사용자가 재차 "모델이 깨져 보인다"고 지적한 원인). 처음 구울 때 Play 모드로 짧게만 검증하고 정지 상태 바운즈까지는 재보지 않아서 놓쳤음. **해결**: 굽기 전에 루트를 임시로 `(0, GhostRestY, 0)`(실제 스폰 높이)로 옮겨 계산 조건을 런타임과 맞춘 뒤, 계산이 끝나면 다시 `(0,0,0)`으로 되돌림(어차피 `Instantiate(prefab, pos, ...)`가 위치를 항상 덮어써서 무해함). **교훈**: 런타임 코드를 그대로 옮겨와 에디터에서 한 번만 실행하는 baking 스크립트를 짤 땐, 그 코드가 원래 어떤 "실행 시점 상태"(위치·스케일·부모 등)를 암묵적으로 전제하고 있었는지 먼저 따져보고, 굽기 전에 그 상태를 인위적으로 재현해줄 것 — 안 그러면 계산식은 똑같아도 결과가 달라진다. 검증도 Play 모드 스크린샷만으로 끝내지 말고, 정지 상태에서 실측 바운즈(`Renderer.bounds`)를 좌표로 직접 찍어 확인할 것.

## 현재 밸런스 수치 (대략)

- 플레이어: 반지름 0.3, 키 1.2 / 걷기 2.2, 달리기 6.5
- 유령: 반지름 0.6, 키 2.6 / 기본속도 **2.0**(걷기속도 2.2보다 살짝 느림 — 스태미나 락아웃 중에도 거리가 안 좁혀지게 하려는 의도적 설계, 위 교훈 7번 참조), catchRadius 0.9. 같은 칸에서 플레이어를 직진 추격할 때 `Vector3.SmoothDamp`로 약간의 회전 관성(`directChaseSmoothTime=0.12`). 광폭화(`berserkStartStage=4`부터, 최대 +50%→속도 3.0)는 스테이지 4 이전엔 비활성.
- 스태미나: 최대**130**, 드레인 28/s, 회복 **7**/s, 0이 되면 15% 찰 때까지 스프린트 잠금
- 안개: Linear, 5~16유닛에서 어두워짐
- **스테이지별 점수 펠릿 목표(`pelletCountByStage`)**: 1=30, 2=50, 3=80, 4=100, 5=120, 6=150, 7=170, 8=190, 9=210 (스테이지 10 이상은 9의 값 유지, 무한 반복). 파워펠릿=목표의 10%, 스태미나펠릿=목표의 30%. **맵 크기(rooms)는 이 목표치에서 역산**(`RoomsForOpenCellTarget`) — 실제 배치되는 펠릿 수는 안전 마진 때문에 목표보다 대략 10~16% 더 많게 나옴(의도된 동작).
- 유령 수: 스테이지 1에 4마리, 스테이지당 +1마리(9마리째면 12마리). 천장유령: 스테이지 1에 1마리, 2/4/6/8마다 +1(스테이지9엔 5마리).
- **유령 시야/추격 시스템**: `visionRange=10`(수평 거리, 이 범위 안에 플레이어가 들어오면 추격 시작), `chaseMemoryDuration=3`초(범위를 벗어나도 이 시간 동안은 마지막 위치 기억하고 계속 추격, 그 후엔 `Wander()`로 전환). 같은 셀에 있을 때의 직진 추격(`inPlayerCell`)은 시야와 무관하게 항상 작동(바로 붙어있는데 "안 보인다"는 건 부자연스러워서 예외).
- **천장유령 왕복 사이클**: `CeilingGhost`가 낙하해서 `Ghost`가 되면 `fromCeiling=true`로 표시됨. 이 유령이 시야 시스템에 의해 추격을 포기하는 순간(`Wander()`로 넘어가는 대신) `LevelBuilder.SpawnCeilingGhostAt()`으로 자신을 파괴하고 준 위치(지상)에 `CeilingGhost`를 새로 생성 → `CeilingGhost.Phase.Rising`으로 하강(0.5초 Lerp)과 대칭인 상승 애니메이션 후 순찰 재개. 색상(`color`)은 유지됨. 파워모드 중엔 천장유령이 플레이어 위에서도 낙하하지 않음(도망갈 대상 위에 내려올 이유가 없어서).
- **파워펠릿 → 전원 도망**: `GameManager.OnPowerModeStart` 이벤트에 `Ghost.HandlePowerModeStart()`가 구독되어, 파워펠릿을 먹는 즉시 모든 유령이 `PickNewDirection()`을 재호출해 도망 방향을 다시 계산함(원래는 다음 셀 도착 시점까지 기다려야 반응했음). 이 작업 중 `FleeFrom()`이 쓰던 `ValidOptions()`의 "제자리 반전(U턴) 금지" 규칙 때문에 도망쳐야 할 방향이 마침 반전 방향이면 못 가는 실제 버그도 발견해서 `ValidOptions(allowReverse: true)`로 도망칠 때만 반전 허용하도록 같이 고침.

## VARCO 3D 모델 매핑 (`Assets/VARCO3DImports/`)

전부 브릿지(USDZ) 내보내기로 받은 것 — 폴더/파일 이름은 알아보기 쉽게 리네임 완료됨.

| 모델 이름 | 용도 |
|---|---|
| Smiling Pac-Man | 플레이어(`Player.prefab`의 Body) |
| Red Pac-Man Ghost | `Ghost.prefab`의 `NormalModel_0` (기본 활성) |
| Pink Pac-Man Ghost | `Ghost.prefab`의 `NormalModel_1` |
| 3D Orange Ghost | `Ghost.prefab`의 `NormalModel_2` |
| 3D Blue Ghost | `Ghost.prefab`의 `NormalModel_3` (5번째 유령부터는 이 4개를 순환 재사용, `Ghost.modelIndex`로 선택) |
| Blue Ghost Plush | `Ghost.prefab`의 `ScaredModel` — 파워모드(도망) 중에만 활성화 |
| Riveted Metal Monster | `CeilingGhost.prefab`의 `VisualModel` (뼈대/Animator 있음, 애니메이션은 아직 안 씀) |

전부 에디터에서 각 프리팹에 미리 자식으로 붙여넣어짐(`ghostVisualHeight=1.5`, `ceilingVisualHeight=1.6` 기준으로 한 번 계산해서 스케일/위치 확정, 런타임 계산 없음). `Ghost.prefab`은 `NormalModel_0`(Red)~`NormalModel_3`(Blue) + `ScaredModel`(Blue Ghost Plush)을 전부 자식으로 가지고 있고, `Ghost.UpdateVisual()`이 `modelIndex`(스폰 시 `LevelBuilder.CreateGhostAt`이 설정)에 해당하는 것만 SetActive로 켜고 나머지는 끔(파워모드 중엔 `ScaredModel`만). `CeilingGhost.prefab`은 `VisualModel`(Riveted Metal Monster) 하나만 자식으로 가지고 있음(색상 변형 없음).

## 다음에 이어서 할 만한 것 (아직 요청받지 않은 것들, 참고용)

- 이번 세션에서 새로 짠 스테이지 1~9 밸런스(펠릿 수 기반 맵 크기, 유령 속도 2.0, 스태미나 130, 광폭화 스테이지4 게이팅) 전체를 아직 실제 플레이로 검증 못 받음 — 특히 "유령이 이제 너무 약하게 느껴지는지" 확인 필요
- 3인칭 전진 스프린트 시 카메라 달달거림(judder)을 SphereCast로 수정했는데, 실제 플레이에서 확실히 해결됐는지 아직 확인 못 받음 — 여전히 남아있다면 `cameraCollisionRadius`를 좀 더 키우거나(0.3→0.4~0.5) easing 값도 같이 조정해볼 것
- 유령 근접 추격 관성(SmoothDamp)이 실제 플레이에서 느낌이 괜찮은지 아직 확인받지 못함
- 시야범위(10)/추격기억(3초) 수치가 실제 플레이에서 체감상 적절한지 확인 필요 — 너무 짧으면 위협이 안 느껴지고 너무 길면 예전이랑 다를 게 없음
- 새로 붙인 VARCO 모델들 크기(에디터에 구울 때 기준으로 쓴 목표 높이: 유령 1.5, 천장유령 1.6, 플레이어 body 1.0) — 스크린샷상으론 자연스러워 보였지만 실측 바운즈 계산에서 약간의 오차가 있었음(원인 미조사, 육안상 문제 없어서 넘어감). 실제 플레이해보고 너무 크거나 작으면 각 프리팹을 열어 모델 자식들의 스케일을 직접 조정할 것(이제 런타임 계산이 아니라 프리팹에 고정값으로 박혀있음)
- 천장유령 모델(Riveted Metal Monster)에 Animator/Controller가 있는데 아직 애니메이션 재생 로직은 안 붙였음 — 그냥 정지 포즈로 매달려 있음
- 사운드/음악 없음
- 이번 세션 후반부에 새로 짠 것들(유령 추격 방향 회전 `turnSpeed=540`, 3인칭 자유 카메라 `cameraYaw`, 3인칭 이동-시 캐릭터 회전 `thirdPersonTurnSpeed=540`, 천장유령 착지/복귀 시 같은 오브젝트 재사용) 전부 코드 레벨 + 짧은 Play 테스트로는 확인했지만, 실제로 오래 플레이해보면서 느낌(회전 속도가 너무 빠르거나 느리지 않은지, 3인칭 카메라 조작감 등)을 검증받지 못함

## 재현/확인 방법 (Unity MCP 연결 시)

```
GenerateMazeInEditor()  # LevelBuilder 컴포넌트의 ContextMenu, 에디터 미리보기용
manage_editor(action="play")  # Play 진입
execute_code(...)  # C# 직접 실행해서 상태 확인/조작
```

Unity MCP 연결이 끊기면 다시 연결될 때까지 기다리거나 사용자에게 Unity 에디터 상태 확인을 요청하세요.
