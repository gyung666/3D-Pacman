# 3D 팩맨 · 3D Pac-Man

<img width="2206" height="1152" alt="01_mainmenu" src="https://github.com/user-attachments/assets/7d6f6fe8-73e1-4988-86a5-b03796bd24ea" />

**Unity(C#)로 만든 1인칭·3인칭 3D 팩맨.** 플레이할 때마다 미로가 새로 생성되고, 성격이 다른 유령들이 BFS 최단 경로로 추격합니다. WebGL로 빌드해 itch.io에 공개했습니다.

**▶ 바로 플레이: https://dangmu.itch.io/3d-pacman**

<img width="1103" height="576" alt="02_gameplay_ghost" src="https://github.com/user-attachments/assets/729a295b-b76b-486f-a6c6-ece643ab4672" />
<img width="1103" height="576" alt="04_powermode" src="https://github.com/user-attachments/assets/dad3fd40-266d-4c97-b68a-a6a82925b30e" />

https://github.com/user-attachments/assets/a105d9fd-84b7-447f-80d4-55146a1ae90d

https://github.com/user-attachments/assets/5082bc70-9cb7-4f2f-958b-bb05c580e89d

---

## 한눈에

| 항목 | 내용 |
|---|---|
| 기간 | 2026.08.06 – 09.15 (약 6주) |
| 형태 | 개인 프로젝트 (NC AI K-뉴딜 아카데미 1기 실습에서 시작해 개인 작업으로 완성) |
| 환경 | Unity 6000.3.21f1 (Unity 6) · C# · URP 17.3 · Input System 1.20 · WebGL |
| 배포 | itch.io WebGL 공개 빌드 |
| 규모 | C# 스크립트 17개 · 본편 씬 3개(MainMenu / Stage / Ending) · 사운드 21개 |

## 무엇을 만들었나

**1. 런타임 절차 생성 — 씬에는 오브젝트 하나뿐**
`Stage.unity`에는 `GameController`(=`LevelBuilder`) 오브젝트 하나만 있습니다. Play를 누르면 `LevelBuilder.Awake()`가 미로·벽·천장·펠릿·플레이어·유령을 전부 코드로 생성합니다. 미로는 재귀 백트래커(recursive backtracker)로 뚫고, 생성 직후 막힌 길(dead end)을 스냅샷으로 훑어 약 85%를 통로·루프로 바꿔 실제 유지율을 0~4%까지 낮췄습니다. 막다른 길에서 유령을 피할 여지를 만들기 위한 조정이었습니다.

**2. 유령 AI — BFS 경로 탐색 + 성격 4종 + 시야/기억**
- `MazeGrid`가 정적 그리드 상태와 BFS 최단 경로(`FindPath`), 거리맵(`BfsDistances`)을 제공하고 `Ghost`가 여기에 의존합니다.
- 성격 4종: ① 정면 추격 ② 진행 방향 앞쪽 매복 ③ 측면 우회 ④ 소심(구석으로 흩어졌다가 가까워지면 추격).
- 시야(`visionRange` 14) + 추격 기억(`chaseMemoryDuration` 3초): 범위를 벗어나도 3초는 마지막 위치로 추격하고, 그 뒤에는 배회로 전환합니다.
- 변형 유령: 천장을 기어다니다 같은 칸에서 낙하하는 천장 유령(추격을 포기하면 다시 천장으로 복귀), 벽을 통과하는 팬텀 유령.

**3. 플레이어 — 스태미나 스프린트와 1·3인칭 전환**
걷기 2.2 / 달리기 6.5, 스태미나 130(초당 28 소모, 10 회복, 0이 되면 15% 찰 때까지 스프린트 잠금). `F`로 1인칭·3인칭을 바꾸고, 3인칭 카메라는 벽 충돌을 `Physics.SphereCast`로 감지해 카메라가 벽을 뚫지 않게 합니다.

**4. 밸런스 설계**
5스테이지, 스테이지별 점수 펠릿 목표 20 / 30 / 40 / 50 / 60(맵 크기를 목표에서 역산). 유령 수는 4·4·4·5·6, 천장 유령 0·1·2·2·3, 팬텀 0·0·1·1·2로 스테이지별 배열을 고정했습니다. **유령 기본 속도(2.0)를 플레이어 걷기 속도(2.2)보다 느리게** 잡았습니다 — 스태미나가 바닥나 걷기만 가능한 구간이 "무조건 잡히는" 구조가 되지 않도록 한 의도적 설계입니다.

**5. WebGL 배포**
itch.io용 WebGL 빌드에서 `decompressionFallback`을 켜 Brotli 헤더 문제를 피하고, 커스텀 WebGL 템플릿으로 캔버스 밖을 클릭했을 때 키 입력이 끊기는 문제를 수정했습니다.

## 조작

| 키 | 동작 |
|---|---|
| `W A S D` | 이동 |
| `Shift` | 스프린트 (스태미나 사용) |
| `F` | 1인칭 ↔ 3인칭 |
| `Tab` | 설정 (마우스 감도·커서 고정·스테이지 재시작) |
| `R` | 잡혔을 때 해당 스테이지 재시작 |

> 설정을 `Esc`가 아니라 `Tab`에 둔 이유: WebGL 전체 화면에서 `Esc`는 브라우저 전체 화면 종료로 먼저 먹혀 설정창이 열리지 않았습니다.

## 문제 해결 기록

`PROJECT_NOTES.md`에 20여 건의 트러블슈팅을 원인·수치까지 남겼습니다. 대표적인 네 건:

| 증상 | 원인 | 해결 |
|---|---|---|
| 벽에 붙으면 유령이 다가와도 잡지 못함 | ① 유령끼리 양보 로직이 추격 중인 유령을 멈춤 ② 격자 셀 "중심"으로만 이동해 벽 쪽 플레이어와의 마지막 거리를 못 좁힘 ③ 포획 판정을 3D 거리로 계산해 캡슐 중심과 발 사이 Y차 때문에 수평으로 겹쳐도 판정 실패 | 양보 로직 제거, 같은 칸에서는 플레이어 실제 위치로 직진, 포획 판정을 수평(XZ) 거리로 변경 ([작업 기록](PROJECT_NOTES.md#L901-L907)) |
| 3인칭으로 전진 스프린트할 때만 카메라가 떨림 | 1칸 폭 통로 코너에서 얇은 `Raycast`의 hit/miss가 반복(0.3유닛 이동 시 hit가 뒤집히는 비율 8.5%) | `SphereCast`(반경 0.3)로 교체 → 뒤집힘 1.6%, 약 5.4배 안정 |
| 몇 초 플레이하면 유령이 바닥에 파묻힘 | `MazeGrid.CellToWorld()`가 항상 y=0을 반환하는데 목표 좌표로 그대로 사용 | 스폰 시점의 y를 `restY`로 캡처해 목표 좌표에 사용 |
| HUD의 남은 펠릿 수가 항상 0 | `Awake()` 호출 순서가 보장되지 않아 `GameManager.Instance`가 null | 기존 인스턴스를 파괴하고 `AddComponent`로 새로 만들어 `Awake` 동기 실행을 보장 |

텍스처가 조각보처럼 깨지던 문제는 블러·노멀 재계산 같은 Unity 쪽 우회로는 해결되지 않았고, 생성 모델을 저폴리(1,000~5,000 삼각형)로 리메시해 다시 받는 것으로 해결했습니다. 원인을 소스 에셋 파이프라인에서 찾은 사례로 기록해 두었습니다.

## 스크립트 구조

| 파일 | 역할 |
|---|---|
| `LevelBuilder.cs` | 미로 생성(재귀 백트래커), 벽·천장·바닥, 펠릿·유령 배치, 스테이지 진행 |
| `MazeGrid.cs` | 그리드 상태, 셀↔월드 변환, BFS 최단 경로·거리맵 |
| `GameManager.cs` | 게임 상태, 펠릿 카운트, 파워 모드, HUD, 설정 패널 |
| `FirstPersonController.cs` | 이동·시점, 스태미나 스프린트, 1·3인칭 전환, 카메라 충돌 회피 |
| `Ghost.cs` | 성격 4종 추격 AI, 시야·기억, 파워 모드 도망 |
| `CeilingGhost.cs` | 천장 순찰 → 낙하 → 지상 추격 → 복귀 사이클 |
| `PhantomGhost.cs` | 벽 통과 유령 |
| `Pellet.cs` / `PowerPellet.cs` / `StaminaPellet.cs` | 점수·파워·스태미나 펠릿 |
| `AudioCrossfader.cs` | 기본/추격 앰비언스 크로스페이드 |

## 실행 방법

1. Unity **6000.3.21f1**(Unity 6) 이상으로 프로젝트를 엽니다.
2. `Assets/Scenes/MainMenu.unity`를 열고 Play.
3. 에디터에서 미로 모양만 미리 보고 싶으면 `GameController`의 `LevelBuilder` 컴포넌트 우클릭 → **Generate Maze Now**.

> 저장소에 3D 모델 원본(USDZ/FBX, 약 370MB)이 포함되어 있어 처음 받을 때 시간이 걸립니다. 코드만 보려면:
> `git clone --depth 1 --filter=blob:none https://github.com/gyung666/3D-Pacman.git`

## AI 활용 범위

코드 작성과 오류 분석에는 Claude Code + Unity MCP를 사용했고, 3D 모델은 VARCO 3D로 생성한 뒤 직접 골라 적용했습니다(믹사모 애니메이션은 천장 유령에 적용). 기획·난이도 수치 결정, 오류 재현, 수정 결과 확인과 WebGL 배포는 직접 했습니다. 이 구분을 흐리지 않으려고 `PROJECT_NOTES.md`에 AI가 수정한 지점과 제가 판단한 지점을 나눠 적어 두었습니다.

## 기록

- [PROJECT_NOTES.md](PROJECT_NOTES.md) — 2026.08.06~09.15 작업 일지(원인 분석·수치·교훈)

---

문의: dfthcgy@naver.com · GitHub [@gyung666](https://github.com/gyung666)
