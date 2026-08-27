# 3D Pac-Man (My_project) — 작업 기록

이 문서는 지금까지 Claude와 함께 진행한 작업 내역을 정리한 것입니다. 다른 세션/대화에서 이어서 작업할 때 이 문서를 먼저 공유해주세요.

## 🔖 다음 세션 시작 체크리스트 (2026-08-27 세션 끝, 이 항목을 가장 먼저 읽을 것)

**가장 중요 — 다시 빌드 안 하면 아무 소용 없음**: 이번 세션 후반부(설정창~HowToPlay까지, 아래 1~6번 항목)에 만든 코드/씬 변경은 전부 **로컬 파일에만 있고 아직 실제 itch.io에 올라간 빌드엔 반영 안 돼 있음**. 다음 세션(또는 사용자가) 시작하자마자 Unity에서 File → Build Profiles → Build로 재빌드 → zip 압축(내용물이 최상위에 오도록) → itch.io Edit game → Uploads에서 기존 zip 삭제하고 새 zip 업로드 → **"This file will be played in the browser" 체크 다시 켜기(매번 초기화됨)** → Save. 이 순서를 매번 잊지 말 것.

**itch.io 계정/페이지**: `dangmu.itch.io/3d-pacman`, 아직 **Unlisted + Draft** 상태(사용자가 준비되면 직접 풀기로 함, 먼저 나서서 Public 전환하지 말 것). Description은 영어+한국어 통합 캐주얼 버전으로 저장됨(이미지 삽입 없이 텍스트만). Cover/Screenshots는 업로드는 했는데 **실제 페이지에 정상 노출되는지 마지막으로 명확히 재확인은 못 받음** — 다음에 itch.io 얘기 나오면 먼저 확인해볼 것.

**오늘(2026-08-27) 한 일 요약** (상세 내역은 바로 아래 "✅ 최근 완료" 섹션들에 있음, 위에서부터 최신순):
1. 스테이지1~5 펠릿 목표치 하향(30/60/90/120/150 → 30/50/70/90/110) + 맵 격자 생성을 정사각형 고정에서 "목표치보다 딱 조금 더 넘치는 직사각형을 자동 탐색"하는 방식으로 개편 (`LevelBuilder.RoomsForOpenCellTarget`)
2. 팬텀고스트가 벽 사이에 낀 채 멈추는 버그 발견/수정(경계 튕김 굴레로 추정) — "일정 시간 이상 안 움직이면 강제로 옆으로 밀고 새 방향" 안전장치(`PhantomGhost.CheckStuck`) 추가
3. 팬텀고스트/천장유령 마주침 빈도가 너무 낮다는 피드백으로 배회 방향에 플레이어 쪽 약한 편향 추가(`PhantomGhost.wanderPlayerBias`, `CeilingGhost.PickWanderDirection`의 가중치 선택)
4. 팬텀고스트 속도를 다른 유령과 동일하게 통일(2.2 → 2.0)
5. **itch.io 웹 배포 전체 과정** — 스크린샷/GIF/설명문 제작, WebGL 빌드, 그 과정에서 겪은 3개의 진짜 버그(아래 상세 항목 참고): ① `index.html`이 960x600 고정이라 전체화면이 안 채워지던 문제 → 커스텀 WebGL 템플릿(`Assets/WebGLTemplates/Responsive`)으로 해결, ② IL2CPP 코드 스트리핑이 `SphereCollider`를 잘라내서 게임이 아예 실행이 안 되던 문제 → 스트리핑 레벨 낮춤 + `Assets/link.xml`로 이중 방어, ③ HUD가 고정 픽셀 크기라 전체화면에서 너무 작게 보이던 문제 → `GameManager`/`FirstPersonController`의 모든 OnGUI에 960px 기준 `UiScale` 반응형 스케일링 적용
6. ESC로 여는 설정창 신규 추가(마우스 민감도 슬라이더, Lock/Unlock Cursor, Restart Stage, Return To MainMenu — 열리면 `Time.timeScale=0`으로 실제 일시정지) + 기본 마우스 민감도 하향(0.15→0.075) + 브라우저 포인터락 첫 프레임 마우스 델타 스파이크로 인한 "마우스 튕김" 버그 수정 + MainMenu의 HowToPlay 텍스트/BACK버튼 위치 갱신

**⚠️ 다음 세션에서 이어갈 것 / 아직 실제 플레이(특히 실제 브라우저)로 검증 안 된 것**:
1. **최우선**: 위 "가장 중요" 항목대로 재빌드 + itch.io 재업로드부터 할 것 — 그전까진 사용자가 실제로 보고 있는 건 옛날 빌드임.
2. 마우스 민감도 기본값(0.075)과 설정창 슬라이더 범위(0.02~0.3)는 감으로 잡은 값 — 재빌드 후 실제 브라우저에서 재검증 필요.
3. "마우스가 옆으로 튕기는" 버그 수정(포인터락 첫 프레임 델타 무시 + 델타 상한 클램프)도 원인 추정 기반 수정이라, 재빌드 후 실제로 재발 안 하는지 확인 필요.
4. 천장유령 마주침 빈도 개선(`TowardPlayerWeight=3`)도 코드 리뷰만 했지 실제 플레이로 "이제 적당히 자주 만난다" 체감 검증은 안 됨.
5. 스테이지2 맵이 이제 직사각형(예: 17x11)이 된 것 — 시각적으로 어색하게 길쭉해 보이는 경우가 없는지 다른 스테이지들도 한 번씩 훑어보면 좋음(코드상 안전장치는 넣어뒀지만).
6. itch.io 스크린샷/커버이미지 실제 노출 여부, Description 최종 렌더링 상태 재확인.
7. (2026-08-26 세션에서 넘어온 것, 여전히 미검증) 사운드 볼륨/가청범위, 미니맵 반경(14유닛), 헤드램프 range, `ghostSpawnMinDistanceFromPlayer`(6칸) — 전부 감으로 잡은 값.
8. (2026-08-26 세션에서 넘어온 것) 팬텀고스트 속도는 오늘 2.0으로 다시 낮아졌으니 "광폭화 곱해지면 못 피함" 우려는 일단 해소된 상태 — 재상향 요청 오면 이 트레이드오프 다시 설명할 것.

**참고**: 이번 세션 상세 작업 내역(itch.io 배포 트러블슈팅 포함)과 지난 세션(2026-08-26) 상세 내역 모두 이 문서 바로 아래 "✅ 최근 완료" 섹션들(위에서부터 최신순으로 정렬)에 전부 기록돼 있음.

## ✅ 최근 완료: HowToPlay 화면이 "세션 첫 활성화 때만" 깨지는 진짜 원인 발견 + 수정 (2026-08-27, 후속2)

**배경 — 사용자가 유니티 에디터에서 직접 Play해서 How To Play를 열어보니 제목/BACK 버튼이 없고 중간 문구만 뜨는 걸 스크린샷으로 보내서 "엥 뭐 한 거니?"라고 물어봄**: 바로 위 두 항목(VerticalLayoutGroup 도입)의 부작용으로, **이 패널이 한 세션에서 맨 처음 활성화될 때만 레이아웃이 깨진 채로 렌더링되고, 그 첫 활성화가 아무리 오래 유지돼도(직접 3초 이상 기다려봐도) 절대 스스로 정상화되지 않는** 1회성 초기화 버그였음. 반면 **같은 세션에서 한 번이라도 껐다 켜면 그다음부턴 항상 즉시 정상** — `VerticalLayoutGroup`/`ContentSizeFitter`가 텍스트의 폰트/제너레이터 관련 내부 상태를 처음 활성화될 때 제대로 못 잡고, 한 번 실제로 렌더링 프레임을 타야만(단순히 같은 프레임 안에서 껐다 켜는 것만으론 안 되고, 최소 한 프레임은 실제로 활성 상태로 살아있어야 함) 이후부턴 정상화되는 것으로 추정(정확한 Unity 내부 매커니즘까진 특정 못함).

**디버깅 과정에서 겪은 헛수고들(교훈 삼아 기록)**:
- 처음엔 "레이아웃 재계산이 늦게 끝나서" 그런 줄 알고 `LayoutRebuilder.ForceRebuildLayoutImmediate()`를 클릭 직후 동기 호출 → 여전히 깨짐. 프레임 하나 늦춰서(코루틴으로 1~5프레임 대기 후 강제 리빌드) 시도해도 여전히 깨짐 — **아무리 오래 기다려도 첫 활성화 자체는 절대 안 고쳐진다**는 걸 뒤늦게 확인.
- 원인 특정 과정에서 UnityMCP의 `execute_code` 호출이 코루틴(`StartCoroutine`)이 얽히면 종종 "Timeout receiving Unity response"를 던지는 것도 발견 — 근데 실제로는 코드가 정상 실행된 경우가 많았음(도메인 리로드 타이밍과 겹친 것으로 추정, `MCP-FOR-UNITY: Port 6401 not released yet after reload` 로그로 확인). 이 프로젝트에서 스크립트를 수정한 직후 곧바로 Play를 누르면 이런 타임아웃이 뜰 수 있다는 것 참고.
- `CanvasGroup.alpha`로 숨겨놓고 기다리는 방식 자체는 틀리지 않았지만, 처음엔 "몇 프레임 기다리면 되겠지"라는 잘못된 가정으로 접근해서 계속 실패 — **핵심은 프레임 수가 아니라 "이 세션에서 몇 번째 활성화인가"**였다는 게 뒤늦게 밝혀짐.

**최종 해결(`MainMenuUI.cs`)**: `Start()`에서 게임 시작 직후 `howToPlayPanel`을 `CanvasGroup.alpha=0`으로 완전히 숨긴 채 한 번 켰다가(`SetActive(true)`) **실제로 한 프레임을 살아있게 한 뒤**(`yield return null`) 다시 끄고(`SetActive(false)`) alpha를 1로 복구하는 `PrewarmHowToPlayLayout()` 코루틴을 추가 — 이 "보이지 않는 예열"이 바로 그 1회성 깨짐을 대신 소모해줘서, 플레이어가 실제로 How To Play를 눌렀을 땐 항상 이미 "두 번째 이후" 활성화가 되어 즉시 정상 렌더링됨. `HowToPlayPanel`에 `CanvasGroup` 컴포넌트 추가 필요.
- Play 모드에서 재검증: 메인메뉴가 뜨자마자 찍은 스크린샷엔 예열 과정이 전혀 안 보이고(깨끗한 메인메뉴), 그 직후 How To Play를 실제로 눌러도 제목/GOAL/BACK 버튼까지 전부 처음부터 정상 위치에 뜨는 것을 여러 차례 반복 확인. 콘솔 에러 없음, `MainMenu.unity` 저장 완료.
- **교훈**: 이런 "세션 중 몇 번째 활성화인가"에 따라 결과가 달라지는 버그는 "몇 프레임 기다리면 되겠지"식 접근으로는 절대 못 잡음 — 같은 GameObject를 껐다 켰다 하며 재현 조건을 좁혀나가는 이분법적 실험이 훨씬 빨리 원인을 찾아줌.

## ✅ 최근 완료: HowToPlay 여백을 화면비율 무관 고정 간격으로 재설계 + 설정창 버튼 누름 피드백 추가 (2026-08-27, 후속)

**요청 1 — "여백이 너무 많은데 웹에서는 괜찮을려나?"**: 직전 수정(바로 아래 항목)은 텍스트를 위쪽 기준, 버튼을 아래쪽 기준으로 각각 독립적으로 고정 오프셋을 준 방식이었는데, 이 경우 실제 화면비율에 따라 `CanvasScaler`(Scale With Screen Size, matchWidthOrHeight=0.5)가 캔버스 세로 크기 자체를 늘렸다 줄였다 하기 때문에(가로로 넓고 낮은 화면일수록 캔버스가 세로로 작아짐) 텍스트-버튼 사이 간격도 화면비율마다 달라지는 구조였음(계산해보니 에디터에서 테스트했던 1.91:1 비율에서는 간격 91유닛, 표준 16:9에서는 117유닛, 21:9 초와이드에서는 26유닛까지 줄어듦 — 여백이 "많아 보인 것"도 실은 상대적으로 간격이 넉넉하게 나오는 비율에서 캡처했기 때문).

**해결(더 근본적인 방식으로 재설계)**: 독립된 고정 오프셋 두 개를 유지하는 대신, `HowToPlayPanel`에 `VerticalLayoutGroup`을 추가하고 `InstructionsText`엔 `ContentSizeFitter`(Vertical=PreferredSize)를 달아서 텍스트가 자기 실제 내용 높이만큼만 차지하게 만든 뒤, `BackButton`을 그 바로 아래 "고정 45유닛 간격"으로 쌓이는 두 번째 레이아웃 자식으로 편입 — 이제 텍스트-버튼 사이 간격은 화면비율과 완전히 무관하게 항상 45유닛(캔버스 로컬 단위)으로 고정됨(2.6:1 이상의 극단적으로 넓은 화면에서만 이론상 여유가 바닥나기 시작 — 21:9 같은 실사용 초와이드 모니터는 안전 범위 안에 있음).
- **삽질**: `VerticalLayoutGroup`의 `childForceExpandWidth=true`를 처음에 켜뒀더니 `BackButton`이 화면 가로 전체로 늘어나버림(자식의 `flexibleWidth` 설정을 무시하고 전부 강제로 채워버리는 옵션이라는 걸 뒤늦게 확인) — `childForceExpandWidth=false`로 끄고, 대신 `InstructionsText`에 `LayoutElement.flexibleWidth=1`을 직접 달아서 "남는 가로 공간은 텍스트만 가져간다"고 명시하는 방식으로 수정. `BackButton`은 `LayoutElement.flexibleWidth=0`(고정폭 230)이라 안 늘어남.
- **삽질 2**: Play 모드에서 패널을 활성화한 바로 그 프레임에 스크린샷을 찍으면 `VerticalLayoutGroup`/`ContentSizeFitter`의 레이아웃 재계산이 아직 안 끝난 상태(제목·버튼이 화면 밖으로 밀려나 보임)가 찍힘 — 그다음 프레임에는 정상으로 자동 정착되는 걸로 확인(`Canvas.ForceUpdateCanvases()`로 강제 재계산해서 최종 상태 미리 확인, 이후 프레임에서도 자연 정착 재확인). 실제 플레이에선 1프레임 이하 지연이라 사람 눈에 안 띄는 수준.

**요청 2 — "설정창에서 버튼누르면 버튼 누르는 느낌이 안나 청각적으로는 됐는데 시각적으로는 안나"**: `GameManager.DrawMenuButton()`(ESC 설정창의 세 버튼 + Lost 화면의 "Return To MainMenu" 버튼이 전부 공유하는 헬퍼)이 `GUIStyle`의 `normal`/`hover`/`active` 배경·글자색을 전부 똑같은 텍스처/색으로 설정해놔서, `GUI.Button`이 마우스 누름 상태에 맞는 `active` 스타일을 자동으로 골라 쓰긴 하는데 그 스타일 자체가 평상시와 시각적으로 동일해서 아무 변화도 안 보였던 것.
- **해결**: `MainMenuButtonBgPressed`(기존 남색 배경을 테두리의 시안색 쪽으로 35% 블렌드한 색, "눌렀을 때 살짝 밝아지는" 느낌) 상수와 그걸 구운 두 번째 캐시 텍스처(`mainMenuButtonBgPressedTexture`)를 추가해서 `style.active.background`에만 이걸 지정 — 이제 마우스로 누르고 있는 동안에만 배경이 살짝 밝아졌다가 떼면 원래대로 돌아옴. 콘솔 에러 없음(코드 변경만, Play 테스트로 마우스 누름 상태를 자동화로 재현하긴 어려워서 육안 확인은 다음에 실제로 눌러보며 검증 필요).

## ✅ 최근 완료: HowToPlay 화면 "Good luck!" 텍스트가 BACK 버튼에 겹치는 버그 수정 (2026-08-27)

**요청 — 사용자가 itch.io 실제 브라우저/전체화면/유니티 에디터 3곳 스크린샷을 첨부하며 "Good luck!"이 BACK 버튼에 가려지거나 안 맞는다고 지적, 여백 조정 + 화면 크기에 유연하게 대응하도록 요청**: UnityMCP로 `MainMenu.unity`의 `Canvas/HowToPlayPanel` 실제 RectTransform 값을 직접 읽어서 원인 특정 — `InstructionsText`가 실제로 필요로 하는 렌더링 높이(516유닛, `Text.preferredHeight`)가 배정된 상자 높이(444유닛)보다 커서, `verticalOverflow=Overflow` 설정 때문에 안 잘리고 그대로 아래로 흘러넘쳐 바로 밑의 `BackButton`(같은 부모의 형제 오브젝트, 겹침을 막아주는 자동 레이아웃 없음)과 겹친 것. 참고로 이 Canvas는 `CanvasScaler`가 이미 "Scale With Screen Size"(기준해상도 1280×720)로 되어 있어서 HUD의 `UiScale`처럼 화면 크기가 달라져도 전체 비율은 유지됨 — 겹침은 스케일링 문제가 아니라 고정 여백값 자체가 콘텐츠(문구가 여러 번 늘어남: Esc 줄, Beware 줄, Good luck! 줄 등)를 못 따라간 것.

**해결**: `InstructionsText` 폰트 24→21, 줄간격 1.1→1.0으로 축소해 전체 텍스트 블록 높이를 줄이고, 위쪽 여백도 75→65유닛으로 살짝 좁혀서 블록을 위로 당김. `BackButton` 크기 260×60→230×50으로 축소, 위치도 바닥에서 90→55유닛으로 낮춰서 간격을 추가 확보(라벨 폰트도 28→24로 비율 맞춤). Play 모드에서 `MainMenuUI.OnHowToPlayClicked()`를 직접 호출해 패널을 띄운 뒤 스크린샷으로 실제 렌더링 확인 — 처음엔 위쪽 여백을 너무 많이 줄여서(30유닛) "HOW TO PLAY" 제목이 화면 위로 잘려나가는 부작용 발견 → 65유닛으로 재조정해서 제목도 온전히 보이고 "Good luck!"과 BACK 버튼 사이에도 확실한 간격(스크린샷상 약 90px)이 생기는 것까지 재검증 완료. 콘솔 에러 없음, `MainMenu.unity` 저장 완료.

**⚠️ 참고**: 이번 수정도 로컬 씬 파일에만 있고, 아직 실제 itch.io 빌드엔 반영 안 됨 — 위 "다음 세션 시작 체크리스트"의 재빌드 절차를 탈 때 이 변경도 같이 포함됨. 극단적으로 가로가 넓고 세로가 짧은 브라우저 창(예: 21:9 초와이드를 세로로 작게 줄인 경우) 등 아주 예외적인 화면 비율까지 전부 검증하진 못했음 — 실제 웹에서 다시 한번 확인하면 좋음.

## ✅ 최근 완료: ESC 설정창 신규 추가 + 마우스 버그 2건 + 천장유령/HowToPlay 정리 (2026-08-27)

**요청 — "마우스 민감도가 너무 높아 설정창 키를 esc로 만들어서 민감도를 조절할 수 있게 슬라이더바를 만들고 아래에는 스테이지 다시시작과 메인메뉴로 가기 버튼을 만드는데 메인메뉴씬의 버튼처럼 만들면 돼 영어로 적어야 한다! 또 그 토글 커서 락도 만들어줘 ... How To play 업데이트 해주고 그리고 마우스가 갑자기 자기 마음대로 옆으로 튕기는 버그가 있는거 같아"** — 여러 요청이 한 번에 들어와서 순서대로 처리:

1. **ESC 설정창(일시정지 메뉴) 신규 추가**: `GameManager`에 `settingsOpen` 필드 + `SetSettingsOpen(bool)` 추가. ESC는 이제(스테이지 도중 `State==Playing`일 때만) 이 설정창을 열고 닫는 용도로 바뀜(예전처럼 커서만 토글하던 동작은 제거). 열리면 `Time.timeScale = 0`으로 **실제 일시정지**(유령/타이머 다 멈춤 — `Update()` 자체는 매 프레임 계속 돌아서 메뉴 UI/슬라이더는 정상 작동), 커서는 풀림. 패널 안에는: 마우스 민감도 슬라이더(0.02~0.3), Lock/Unlock Cursor 버튼(패널 열어둔 채로 커서만 잠가서 감도를 실제로 느껴볼 수 있게), Restart Stage 버튼, Return To MainMenu 버튼 — 전부 기존 "Return To MainMenu" 버튼(메인메뉴 HowToPlay 버튼 스타일 재현)과 똑같은 스타일로 통일하기 위해 `DrawMenuButton(Rect, label)` 공용 헬퍼로 리팩터링. R키 재시작 로직도 `RestartCurrentStage()`로 뽑아내서 Lost화면의 R키와 설정창의 Restart Stage 버튼이 같은 코드를 공유.
2. **마우스 민감도 기본값 하향**: `Player.prefab`/스크립트 기본값 `FirstPersonController.mouseSensitivity` 0.15 → **0.075**(감으로 절반 낮춤, 웹에서 재검증 필요).
3. **"마우스가 갑자기 옆으로 튕기는" 버그**: 브라우저 포인터락(pointer lock)이 실제로 걸리는 **첫 프레임에 `mouse.delta`가 스퓨리어스하게 큰 값을 보고하는 경우가 있는** 잘 알려진 현상으로 추정 — `FirstPersonController`에 `wasCursorLockedLastFrame` 플래그를 추가해서 락이 막 걸린 첫 프레임의 델타는 버리고(Vector2.zero 취급), 추가 안전장치로 `maxMouseDeltaPerAxis`(기본 100)로 매 프레임 델타 자체에도 상한을 걸어둠(포커스 복귀 등 다른 원인의 스파이크도 방어). **원인 추정 기반 수정이라 재빌드 후 실제 웹에서 재발 안 하는지 검증 필요.**
4. **천장유령 마주침 빈도가 낮다는 지적** → 확인해보니 버그 아니라 설계 특성(스테이지2엔 원래 1마리뿐, 배회 방향도 완전 랜덤, 발동 조건도 "플레이어와 정확히 같은 칸"). 팬텀고스트 때와 같은 패턴으로 `CeilingGhost.PickWanderDirection()`에 플레이어 쪽으로 가까워지는 방향에 가중치(`TowardPlayerWeight=3`)를 주는 방식으로 개선.
5. **HowToPlay 화면 갱신**(`MainMenu.unity`): 안내 텍스트의 "Esc - Toggle Cursor Lock" 줄을 "Esc - Open Settings (sensitivity, restart, main menu)"로 교체. BACK 버튼이 패널 하단에 너무 붙어있어서(바닥에서 45유닛) 웹에서 답답해 보인다는 지적 — 90유닛으로 띄움(버튼 자체는 이미 하단 앵커링된 구조라 화면 크기 자체엔 안전했지만 여백이 좁았던 것).

**Play 모드에서 검증한 것**: 설정창 열기/닫기 시 `Time.timeScale`/`Cursor.lockState`가 정확히 전환되는 것, 슬라이더가 `GameManager`가 캐싱해둔 것과 **동일한 `FirstPersonController` 인스턴스**를 가리켜서 실제로 감도에 반영되는 것, 설정창에서 Restart Stage를 눌러도(Lost 상태가 아니라 Playing 상태에서도) 정상적으로 현재 스테이지가 재시작되고 `timeScale`도 1로 복구되는 것, HowToPlay 화면 스크린샷으로 텍스트/버튼 위치 확인. **실제 마우스 입력(민감도 체감, 튕김버그 재발 여부)은 Editor 자동화로는 확인 불가 — 웹 빌드로 직접 확인 필요.**

## ✅ 최근 완료: itch.io 웹 배포 — 실제 버그 3건 발견/수정 (2026-08-27)

**배경**: 3D-PACMAN을 itch.io에 웹(WebGL) 게임으로 처음 배포하는 전 과정을 진행 — 페이지 생성, 설명문(영어+한국어 캐주얼 통합본), 태그 추천, 스크린샷 4장 + GIF 1개 직접 캡처(Play 모드에서 유령 컴포넌트를 잠깐 꺼서 안전하게 구도 잡는 방식 — 유령을 안 꺼두면 카메라 세팅하는 실제 시간 동안 유령이 움직여서 몇 번 죽음 화면이 찍힘), 이메일 인증 문제, Embed 옵션 설정(Auto-detect size, Fullscreen button 등) 안내까지 진행. 그 과정에서 실제 웹 빌드로만 드러나는 진짜 버그 3개를 발견/수정:

1. **전체화면이 안 꽉 참 + 검은 여백을 클릭하면 키 입력이 안 먹음**: 원인은 Unity가 만드는 `index.html`이 `canvas.style.width = "960px"` 식으로 **캔버스 크기를 고정 픽셀로 못박아둠** — itch.io의 "Auto-detect size" 임베드 옵션은 감싸는 iframe 틀만 키워줄 뿐 안쪽 캔버스는 그대로라, 전체화면을 해도 가운데 960x600만 그려지고 나머진 빈 공간(그리고 그 빈 공간을 클릭하면 캔버스가 포커스를 못 받아 키 입력도 안 먹음). **해결**: 처음엔 JS로 `window.innerWidth`에 맞춰 매 프레임 리사이즈하는 방식을 시도했다가 itch.io 자체의 크기감지 스크립트와 서로 자극하며 멈추는 문제를 겪어서(둘 다 서로의 크기 변화에 반응하는 피드백 루프로 추정), **최종적으로 순수 CSS만으로**(`#unity-container.unity-desktop { position:fixed; width:100%; height:100% }` 등) 해결 — JS 리사이즈 폴링 자체를 없애서 충돌 여지를 원천 차단. 하단 Unity 로고/빌드명 바도 `display:none`으로 제거(itch.io 자체 전체화면 버튼이 있어서 인게임 버튼은 불필요). 이 수정을 매 빌드마다 수동으로 zip 안 `index.html`에 패치하지 않도록, Unity 프로젝트 자체에 **커스텀 WebGL 템플릿**(`Assets/WebGLTemplates/Responsive/`, Unity 6000.3.21f1 기본 Default 템플릿을 베이스로 최소 수정)을 만들고 `PlayerSettings.WebGL.template`을 여기로 지정 — 이제부터는 그냥 빌드하기만 하면 이 수정이 항상 포함됨.
2. **빌드는 되는데 게임이 아예 로드/반응을 안 함**: 브라우저 콘솔(F12)을 확인해보니 `Can't add component because class 'SphereCollider' doesn't exist!` → `NullReferenceException` 연쇄 에러. IL2CPP의 코드 스트리핑이, 우리 코드에선 직접 참조 안 하지만 임포트된 USD 패키지가 **리플렉션으로(문자열 기반 `AddComponent`)** 참조하는 `SphereCollider`를 "안 쓰는 클래스"로 오판해서 빌드에서 잘라내버린 것으로 추정. **해결**: `PlayerSettings.SetManagedStrippingLevel(WebGL, Disabled)`로 스트리핑을 최대한 완화(빌드 용량 124MB로 1GB 제한에 여유 있어서 감당 가능) — 근데 유니티 UI엔 "Minimal"로 정규화되어 표시됨(이 버전 WebGL/IL2CPP는 완전히 끌 수는 없는 듯). 혹시 몰라 **`Assets/link.xml`**도 추가해서 `SphereCollider`/`BoxCollider`/`CapsuleCollider`/`MeshCollider`/`Rigidbody`를 스트리핑 레벨과 무관하게 무조건 보존하도록 이중 방어.
3. **작은 임베드에선 HUD가 딱 맞는데 전체화면에선 텍스트가 너무 작음**: `GameManager`/`FirstPersonController`의 모든 `OnGUI()`가 960px 기준 고정 픽셀 크기로 짜여있어서(폰트 크기, Rect 크기 전부) — 화면이 커져도 안 커짐. **해결**: `UiScale => Mathf.Max(1f, Screen.width/960f)`를 도입해서 모든 폰트 크기/Rect 치수에 곱해줌(작은 화면에서는 절대 안 작아지게 Max(1f, ...)로 하한선). 이 작업 중에 "POWER MODE 12.3s" 문구가 원래도 박스 폭(300px)보다 길어서 화면 오른쪽 끝에서 잘리던(스케일링과 무관한 기존 버그) 것도 같이 발견해서 박스를 420px로 넓힘.

**빌드 관련 삽질/교훈**:
- Unity 자동 빌드(`manage_build`)가 `clean_build` 옵션 때문에, 그리고 스트리핑을 끄면서 컴파일할 코드가 늘어나서 40분 넘게 걸림 — 사용자가 결국 작업관리자로 강제 종료. **교훈: 사람이 직접 Unity 에디터에서 Build 누르면 증분 빌드라 훨씬 빠름 — 급하지 않으면 자동화보다 수동 빌드를 권할 것.**
- WebGL 빌드 zip을 PowerShell `Compress-Archive`로 만들면 **경로 구분자가 백슬래시로 들어가서 깨짐** — Python `zipfile` 모듈로 forward-slash 경로를 명시적으로 강제해서 재압축해야 정상적인 zip이 됨(itch.io HTML5 규격은 `index.html`이 zip 최상위에 forward-slash 경로로 있어야 함).
- itch.io Description 편집기에 HTML을 그냥 붙여넣으면 리치텍스트 모드가 태그를 그대로 글자로 찍어버림 — 기존 내용을 완전히 지우고 소스/HTML 모드(`</>` 아이콘)로 전환한 뒤 다시 붙여넣어야 정상 렌더링됨.
- 업로드 전 "이메일 인증 필요" 에러가 떴었음 — itch.io 계정 이메일 인증 안 하면 파일 업로드 자체가 막힘.

## ✅ 최근 완료: 팬텀고스트 벽 낌 버그 수정 + 마주침 빈도 개선 + 속도 통일 (2026-08-27)

1. **벽 사이에 낀 채 멈추는 버그**: 사용자가 "팬텀고스트가 벽과 벽 사이 꺾인 부분에 낀 채로 서 있다가, 옆으로 가니까 탈출한 것처럼 쫓아왔다"고 제보. 정확한 지오메트리 원인은 특정 못했지만(경계 튕김 굴레로 추정 — `BounceOffBounds()`가 매 프레임 방향을 튕기는데 추격 중엔 `moveDir`이 매 프레임 플레이어 쪽으로 재계산되면서 튕긴 방향을 바로 덮어써서 제자리에서 미세하게만 움직이는 루프에 빠질 수 있음), 원인과 무관하게 확실히 고치기 위해 **"일정 시간(0.4초) 거의 안 움직였으면(0.3유닛 미만) 강제로 옆으로 밀고 새 방향을 뽑는"** 범용 안전장치(`PhantomGhost.CheckStuck()`)를 추가. Play 모드에서 `moveSpeed`를 0으로 강제해서 "완전히 못 움직이는" 상황을 인위 재현 → 0.4초 뒤부터 실제로 위치가 강제로 옮겨지는 것 확인.
2. **팬텀고스트 마주침 빈도가 낮다는 지적**: 배회 방향이 완전 랜덤이라 넓은 맵에서 플레이어와 마주칠 확률이 낮음 — `wanderPlayerBias`(기본 0.3) 추가, 새 배회 방향을 뽑을 때 순수 랜덤 방향과 "플레이어 쪽 방향"을 이 비율로 블렌드. 리플렉션으로 1000+ 회 방향을 뽑아 통계 검증: bias=0→평균 코사인유사도 0.011(완전 랜덤), bias=1→1.000(항상 플레이어 방향), bias=0.3(적용값)→0.204(느슨하게 쏠리되 랜덤성 유지).
3. **속도를 다른 유령과 통일**: 지난 세션(2026-08-26)에 2.0→2.2로 올려뒀던 `PhantomGhost.prefab`의 `moveSpeed`를 사용자 요청으로 다시 **2.0**으로(`Ghost`/`CeilingGhost`와 동일).

## ✅ 최근 완료: 펠릿 목표치 하향 + 맵 크기 생성 알고리즘 개편 (2026-08-27)

**배경 — "웹 빌드 용량 확인해줘" → "펠릿 수를 좀 낮춰야 할 거 같아"로 이어진 대화**: `LevelBuilder.pelletCountByStage`를 `{30,60,90,120,150}` → **`{30,50,70,90,110}`**로 하향. 근데 적용해보니 스테이지2는 오히려 실제 펠릿이 70→72개로 **늘어나는** 역효과 발견 — 원인은 맵 크기(방 개수)가 목표 펠릿수의 제곱근으로 역산되는데, 목표가 줄어도 이 제곱근 계산이 같은 정수로 반올림되면 맵 크기 자체는 그대로라, 파워/스태미나펠릿만 줄어서 그만큼 자리가 흰 펠릿으로 채워졌기 때문.

**개편**: `LevelBuilder.RoomsForOpenCellTarget()`을 정사각형 고정(rooms×rooms) 방식에서, **가로/세로 방 개수를 다르게(직사각형) 허용**해서 "목표치보다 딱 조금만 더 넘치는" 조합을 자동 탐색하는 방식으로 재작성. 처음엔 전체 범위(4~20)에서 탐색했다가 스테이지4에서 우연히 정확히 맞아떨어지는 조합이 4x17(극단적으로 길쭉함)이라 알고리즘이 그걸 그대로 골라버리는 버그를 발견 — 탐색 범위를 목표 방 개수의 제곱근 근처(±2)로 좁혀서 정사각형에 가까운 모양을 우선하도록 수정. 최종 결과(실측): 스테이지1~5 각각 목표 대비 +0/+4/+3/+7/+7개로 전부 "목표보다 딱 조금 더" 수준으로 안정화(기존엔 +20~+38로 크게 넘쳤음).

## ✅ 최근 완료: 죽으면 그 스테이지 재도전 + 메인화면 버튼 추가 (2026-08-26, 열다섯 번째 후속)

**요청 — "죽으면 처음부터 다시하게 하지 말고 R키 누르면 그 스테이지 다시하게, 밑에 메인화면 버튼도 추가(R/Back과 같은 효과음)"**:

1. **R 재시작이 스테이지 1로 돌아가던 버그**: `GameManager`의 R키 로직이 `SceneManager.LoadScene(현재 씬 이름)`으로 씬을 통째로 다시 로드하는데, `LevelBuilder.Awake()`는 항상 `currentStage = startingStage`(대부분의 씬에서 1)로 시작하는 구조라 — 정상 플레이로 스테이지 3까지 올라간 상태에서 죽어도 재시작하면 스테이지 1부터 다시 시작했음(씬 자체는 안 바뀌고 `GameManager.stage`만 인메모리로 올라가는 구조라, 씬 리로드가 그 값을 통째로 날려버림).
   - **해결**: `GameManager`에 `static int pendingRestartStage = -1;` 추가 — R키 눌러서 재시작할 때 `pendingRestartStage = stage`(죽은 시점의 스테이지)를 씬 리로드 직전에 저장. static 필드는 씬 리로드에도 안 날아감(Play 중지하거나 도메인 리로드해야 초기화됨). `LevelBuilder.Awake()`가 `startingStage` 대신 이 값이 있으면(≥1) 그걸 쓰고 즉시 소비(-1로 리셋, 이후 새 Play엔 영향 안 주도록). `EnsureGameManager()`가 만드는 새 `GameManager.stage`도 같이 맞춤.
   - Play 모드에서 검증: `Stage4.unity`에서 `GameManager.pendingRestartStage`를 직접 세팅 후 씬 리로드 → 스테이지 4 그대로 유지되고(유령 10마리=일반7+천장3, 팬텀2 — 전부 스테이지4 공식과 일치), `pendingRestartStage`도 -1로 정상 소비된 것 확인.

2. **"메인 화면으로" 버튼 추가**: `GameManager.OnGUI()`의 "YOU DIED" 화면에 "Press R to Restart" 밑에 실제 클릭 가능한 `GUI.Button`을 추가(`DrawBackToMainMenuButton()`). 클릭하면 `restartClip`(R 재시작과 완전히 같은 오디오 에셋 — 메인메뉴 Back 버튼(`backClip`)도 guid까지 동일한 파일)을 `PlayClipAcrossSceneReload`로 재생 후 `SceneManager.LoadScene(mainMenuSceneName)`(신규 필드, 기본값 "MainMenu"). 스테이지 값은 건드리지 않음(메인메뉴 PLAY는 항상 스테이지 1부터 시작하는 게 정상 흐름이라 `pendingRestartStage`를 여기선 안 씀).

**⚠️ 겪은 버그(이번 작업 중 발견, 지난 세션의 3인칭 오디오 리스너 수정이 원인) — 메인메뉴로 돌아가면 AudioListener가 2개가 되는 문제**: 이 씬 전환을 테스트하다가 콘솔에 "There are 2 audio listeners in the scene" 경고 발견. 원인 추적: `MainMenuBackground.cs`가 메인메뉴 배경 장식용으로 `Player.prefab`을 그대로 `Instantiate`해서 "MenuPlayer"라는 장식 오브젝트로 씀(실제 조작 안 되게 `FirstPersonController`/`CharacterController`를 `enabled=false`로 꺼둠) — 그런데 지난 세션에 3인칭 오디오 수정하면서 `FirstPersonController.Awake()`에 `PlayerViewAnchor`+`AudioListener`를 무조건 생성하는 코드를 추가해뒀었는데, `Awake()`는 컴포넌트를 나중에 비활성화해도 이미 실행된 뒤라 이 장식용 인스턴스도 예외 없이 리스너를 만들어버림 → 메인메뉴 자체의 카메라 리스너와 충돌.
- 게다가 `MainMenuBackground`엔 `autoGenerate` 토글이 있어서(꺼져 있으면 씬에 미리 배치해둔 오브젝트를 `ReacquireExisting()`으로 그냥 재사용) — 이 프로젝트는 최종 배치 후 이 토글을 꺼둔 상태라, 새로 만든 컴포넌트 제거 로직을 `SpawnActors()`(신규 Instantiate 경로)에만 넣었더니 실제로는 `ReacquireExisting()` 경로를 타서 전혀 반영이 안 됐었음(처음 고쳤을 때 재현 테스트했는데도 여전히 리스너가 2개였음 — 왜 반영이 안 됐는지 추적하다가 이 toggle 구조를 발견).
- **해결**: 두 경로(`SpawnActors()`/`ReacquireExisting()`) 공용 헬퍼 `StripDecorativePlayerComponents()`를 만들어서 양쪽에서 다 호출하도록 함 — `fpc`/`cc` 비활성화는 씬에 한 번 저장되면 계속 유지되지만(직렬화되는 값이라), `AudioListener`는 `Awake()`가 Play할 때마다 매번 새로 만드는 거라 매번 다시 꺼줘야 함.
- Play 모드에서 재검증: 메인메뉴 단독 시작 시 리스너 1개(활성)+1개(비활성) 확인, Stage → 메인화면 버튼으로 전환하는 실제 시나리오도 콘솔 경고 없이 리스너 정확히 1개만 활성인 것 확인.
- **교훈**: `FirstPersonController`(또는 아무 컴포넌트든) 프리팹을 "장식용으로 재사용"하는 곳이 있다면, 그 컴포넌트에 `Awake()`에서 무조건 실행되는 부수효과(오브젝트 생성 등)를 추가할 때마다 그 장식용 사용처도 같이 점검해야 함 — `enabled=false`는 `Update()` 계열만 막지 `Awake()` 부수효과는 못 막음. `MainMenuBackground.cs` 처럼 `autoGenerate` 토글이 있는 스크립트는 코드 경로가 두 개(신규 생성 vs 기존 재사용)라는 것도 항상 염두에 둘 것.

## ✅ 최근 완료: 파워/스태미나펠릿끼리, 그리고 서로 간에도 최소 간격 유지 (2026-08-26, 열여덟 번째 후속)

**요청 — "무작위 랜덤이다 보니 파워펠릿/스태미나펠릿이 몰려있을 때가 있다, 유령이 플레이어 근처에 스폰 안 되게 한 것처럼 서로 일정거리 떨어지게 해줘(같은 종류끼리도 포함)"**: 완전 랜덤화(지난 요청) 이후로 파워펠릿끼리/스태미나펠릿끼리는 원래 있던 `PickSpread()`의 "최소 4칸 간격" 로직으로 이미 어느 정도 떨어져 있었지만, **파워펠릿과 스태미나펠릿 사이엔 간격 규칙이 아예 없었음**(정확히 같은 칸만 겹치지 않게 막았지, 바로 옆칸이어도 허용됐음).

**1차 해결(교차 타입 간격 추가)**: `PickSpread()`에 `avoid` 파라미터를 추가 — 스태미나펠릿을 고를 때(`ChooseStaminaPelletCells()`) 이미 정해진 `powerPelletCells`를 `avoid` 리스트로 넘겨서, 새로 고르는 스태미나 칸이 (자기들끼리는 물론) 모든 파워펠릿 칸과도 4칸 이상 떨어지도록 함(스태미나가 파워보다 나중에 배치되는 순서라 이 방향만 체크하면 결과적으로 상호 간격이 다 지켜짐).

**⚠️ 겪은 문제 — 스테이지5에서 재검증했더니 여전히 거리 1(바로 옆칸)짜리가 나옴**: 원인은 스테이지5의 스태미나펠릿 개수가 45개(펠릿 목표 150개의 30%)나 되는데, 이 정도 개수를 전부 "서로 4칸 이상"으로 배치하기엔 맵 크기(대략 열린 칸 240여 개)가 빠듯해서, 기존 폴백 구조(① 4칸 간격 시도 → ② 그래도 부족하면 간격 규칙을 통째로 포기하고 아무 데나 채움)가 **부족분을 채울 때 간격 규칙을 한 번에 완전히 0으로 떨어뜨려버려서**, 남은 펠릿들이 바로 옆칸에 몰릴 수 있었음.
- **최종 해결**: `PickSpread()`를 "4칸 간격 시도 → 안 되면 3칸 → 안 되면 2칸 → 안 되면 1칸 → 그래도 안 되면 그냥 채움" 식으로 **점진적으로 완화**하도록 재작성. 한 번에 규칙을 포기하는 대신 조금씩 양보해서, 정말 자리가 없는 극소수만 가까이 배치되고 대다수는 여전히 꽤 떨어져 나옴.
- Play 모드에서 스테이지5(스태미나 45개, 파워 15개) 검증: 수정 전엔 스태미나끼리 최소거리 1, 파워-스태미나 간 최소거리도 1이었던 게, 수정 후엔 스태미나끼리 최근접 거리 분포가 대부분 3칸(34개)/4칸(9개), 2칸이 딱 2개뿐이고 1칸은 전혀 없음, 파워-스태미나 간 최소거리도 3칸으로 개선된 것 확인. 파워펠릿끼리는 원래도 여유로워서(15개) 전부 4~5칸으로 유지됨. 콘솔 에러 없음.

## ✅ 최근 완료: "Return To MainMenu" 버튼 소리를 PLAY 버튼과 동일하게 변경 (2026-08-26, 열일곱 번째 후속)

**요청 — "이 버튼소리 PLAY버튼소리랑 똑같은걸로 바꾸자"**: 지금까지 R 재시작/메인메뉴 Back 버튼과 같은 클립(`UI Button Back and Restart.wav`)을 재사용하고 있었는데, 사용자가 메인메뉴의 PLAY 버튼 소리(`UI Button Input.wav`, `MainMenuUI.inputClip`)로 바꿔달라고 요청.

**해결**: `GameManager`에 `mainMenuButtonClip` 필드 신설(기존 `restartClip`과 분리) — `restartClip`이 GameManager 파괴/재생성 패턴 때문에 `LevelBuilder`에 원본을 두고 `EnsureGameManager()`에서 매번 복사하는 것과 동일한 구조로, `LevelBuilder.mainMenuButtonClip`도 추가하고 `EnsureGameManager()`에서 같이 복사하도록 함. `DrawBackToMainMenuButton()`이 이제 `restartClip` 대신 `mainMenuButtonClip`을 재생. `Stage.unity`/`Stage2~5.unity` 5개 씬 전부 `LevelBuilder.mainMenuButtonClip`에 `UI Button Input.wav`를 연결.
- Play 모드에서 검증: `GameManager.Instance.mainMenuButtonClip.name == "UI Button Input"`, `restartClip.name == "UI Button Back and Restart"`로 서로 다른 클립인 것 확인. 콘솔 에러 없음.

## ✅ 최근 완료: "Return To MainMenu" 버튼을 메인메뉴 "HOW TO PLAY" 버튼 스타일로 (2026-08-26, 열여섯 번째 후속)

**요청 — "메인화면씨의 How to 버튼형태처럼 해줘"**: `MainMenu.unity`의 `HowToPlayButton`을 UnityMCP로 직접 열어서 실제 값을 읽어옴 — 배경 `Image` 색 `RGBA(0.08,0.10,0.16,0.85)`(짙은 남색), 크기 320×62, 글자 24pt Bold `RGBA(0.75,0.9,0.97,1)`(연한 하늘색), 버튼 자체에 `UI.Outline`(효과색 `RGBA(0.4,0.9,1,0.9)`, 거리 (1,-1))로 은은한 시안색 테두리/글로우.

**해결**: `GameManager`의 죽음 화면은 uGUI Canvas가 아니라 순수 IMGUI(`OnGUI`)라서 진짜 `Outline`/`Shadow` 컴포넌트는 못 씀 — 대신 근사치로 재현: 남색 배경 텍스처(1x1 솔리드 컬러, 한 번만 만들어서 캐싱) 뒤에 테두리 두께만큼 더 큰 시안색 사각형을 먼저 그려서 "테두리처럼 살짝 삐져나오게" 하는 방식으로 글로우 테두리를 흉내냄. 버튼 크기(320×62)/글자 크기(24, Bold)/색상 전부 실측값 그대로 맞춤.
- Play 모드에서 스크린샷으로 확인: 남색 배경+시안 테두리+굵은 하늘색 글자, 메인메뉴 버튼과 비슷한 톤으로 나오는 것 확인. 콘솔 에러 없음.
- **한계**: IMGUI라서 실제 4방향 아웃라인 셰이더 효과까지 완전히 똑같이 재현하지는 못함(단순 겹쳐 그리기 근사) — 완전히 동일하게 만들려면 이 죽음 화면 UI 전체를 uGUI Canvas로 옮겨야 하는데, 이번 요청 범위를 넘어서는 큰 작업이라 손 안 댐.

## ✅ 최근 완료: 유령 스폰 위치도 랜덤화(단, 플레이어 근처 스폰 방지 안전거리 유지) (2026-08-26, 열네 번째 후속)

**요청 — "유령 스폰 위치도 랜덤하게, 대신 플레이어 스폰 위치/바로 앞에서 생성되면 안 됨(바로 잡혀 죽을 수 있음). 참고로 플레이어 스폰은 랜덤 맞지?"**: 플레이어 스폰(`LevelBuilder.cs:374`, `playerSpawnCell = allOpenCells[Random.Range(...)]`)은 이미 완전 랜덤이었음(확인 후 답변만 함, 코드 변경 없음).

**해결**: `ChooseGhostSpawns()`를 파워/스태미나펠릿과 같은 방식(거리순 정렬 → 셔플)으로 바꾸되, **안전거리 하한선**을 추가함 — 새 필드 `ghostSpawnMinDistanceFromPlayer`(기본 6칸, BFS 경로 기준)를 만들어서, 플레이어 스폰 셀로부터 6칸 이상 떨어진 셀들만 모아서 셔플하고 그 목록으로 우선 배치. 만약 맵이 너무 작아서 6칸 이상 떨어진 셀이 유령 수만큼 안 나오면(극단적으로 작은 맵에서만 발생 가능), 6칸 미만인 셀들 중 그나마 먼 순서로 부족분을 채우는 폴백을 둠(플레이어 위에 정확히 겹쳐 스폰되는 최악의 경우만은 항상 피함). 유령/천장유령/팬텀고스트 셋 다 이 하나의 `ghostSpawnCells` 리스트를 공유해서 쓰는 구조라, 이 함수 하나만 고치면 세 종류 전부 적용됨.
- Play 모드에서 검증: `Stage.unity`를 두 번 리로드해서 매번 다른 플레이어 스폰 셀 + 다른 유령 스폰 셀 조합이 나오는 것, 그리고 스폰 시점 기준 유령들의 BFS 칸-거리가 전부 6 이상인 것(리플렉션으로 `LevelBuilder`의 내부 `ghostSpawnCells`/`playerSpawnCell` 필드를 직접 읽어서 스폰 시점 값을 확인 — `Ghost.transform.position`으로 재보면 그새 유령이 배회해서 실제 스폰 거리와 다르게 나올 수 있어서 이 방법을 씀) 확인. 콘솔 에러 없음.

## ✅ 최근 완료: 파워/스태미나펠릿 배치를 거리 기반 → 완전 랜덤으로 변경 (2026-08-26, 열세 번째 후속)

**배경**: 바로 앞서 사용자가 "파워펠릿이 한쪽에 쏠려있는 느낌"이라고 질문 — 확인해보니 버그가 아니라 `LevelBuilder.ChoosePowerPelletCells()`가 **플레이어 스폰에서 가장 먼 칸부터** 순서대로 뽑는 의도된 설계였음(스태미나는 반대로 가장 가까운 칸부터). 사용자가 이걸 알고 나서 "둘 다 랜덤하게 퍼지게 바꿔줘"라고 요청.

**해결**: `ChoosePowerPelletCells()`/`ChooseStaminaPelletCells()`에서 BFS 거리값 기준 정렬(`sorted.Sort(...)`)을 제거하고, 후보 칸 목록을 `Shuffle()`(Fisher-Yates, `Random.Range` 기반)로 무작위 섞은 뒤 그대로 `PickSpread()`에 넘기도록 변경 — `PickSpread()` 자체는 안 건드림(그냥 "정렬된 순서대로 그리디하게 고르면서 서로 4칸 이상 떨어지게" 하는 로직이라, 정렬 기준이 거리든 랜덤 순서든 그대로 작동함). 유령 스폰 위치(`ChooseGhostSpawns`)는 요청에 없어서 그대로 거리 기반(먼 칸 우선) 유지.
- Play 모드에서 검증: Stage5를 두 번 리로드해서 파워펠릿들이 스폰 기준 4분면(NE/NW/SE/SW) 전부에 걸쳐 분포하는 것 확인(이전엔 매번 한 분면에만 몰렸을 것). 스태미나펠릿도 마찬가지로 확인. 콘솔 에러 없음.

## ✅ 최근 완료: 왼쪽 상단 남은 펠릿 미니맵 추가 (2026-08-26, 열두 번째 후속)

**요청 — "왼쪽상단에 남은펠릿지도 하나 만들자"**: 새 스크립트 파일을 따로 만들지 않고(이 프로젝트에서 새 스크립트 파일이 원인불명으로 컴파일 누락되는 이슈를 겪은 전례가 있어서, 위험을 피하려고) 기존 HUD를 그리고 있던 `GameManager.OnGUI()`에 그대로 얹는 방식으로 구현.

**한 것**:
1. `MazeGrid.walkable`/`width`/`height`/`origin`/`cellSize`(전부 기존에 있던 static 필드 — `LevelBuilder.BuildGrid()`가 매 스테이지 채워줌)를 그대로 재사용해서 벽/통로 배경 텍스처를 `Texture2D`로 한 번 구워둠(`BakeMinimapTexture()`) — 통로=청록색, 벽=투명. 맵 크기(가로/세로 칸 수)가 이전에 구운 것과 달라지면(=새 스테이지가 시작되면) 자동으로 다시 구움.
2. 살아있는 펠릿 3종(`Pellet`/`PowerPellet`/`StaminaPellet`) 위치를 0.4초 주기로 `FindObjectsOfType`로 다시 긁어와 캐싱(매 프레임 하지 않음 — 펠릿이 최대 150개 가까이 되고 위치 자체는 안 바뀌니 프레임마다 할 이유가 없음). 플레이어 위치는 매 프레임 그대로 참조.
3. `OnGUI()`에서 화면 왼쪽 위(20,20 기준 150×150px)에 배경 텍스처 + 펠릿 점(흰색 작은 점=일반 펠릿, 노란색=파워펠릿, 초록색=스태미나펠릿) + 플레이어 위치(빨간 점)를 그림. 좌표 변환(`WorldToMinimap`)은 월드 좌표를 맵 텍스처의 0~1 정규화 좌표로 바꾸는데, `Texture2D`의 행 0(맨 아래 행)과 `GUI.DrawTexture`가 그리는 위쪽 방향이 반대라서 V축을 뒤집어(`1-v`) 배경/점이 서로 어긋나지 않게 맞춤.
4. Play 모드에서 실제 검증: Stage3에서 미니맵에 흰/노란/초록 점이 전부 통로(청록색) 위에만 찍히고 벽(검은색) 위엔 안 찍히는 것 확인(좌표 변환이 맞다는 뜻) → 펠릿 하나를 직접 밟게 해서 그 점이 사라지고 "남은 개수"도 같이 줄어드는 것 확인 → Stage4로 전환해서 미니맵이 새 맵 크기/모양으로 다시 구워지는 것까지 확인. 콘솔 에러/경고 없음(사전부터 있던 `FindObjectsOfType` deprecated 경고만 동일 패턴으로 추가됨 — 이 프로젝트 전역에서 이미 쓰이던 API라 그대로 둠).
- 유령 위치는 요청에 없어서 안 넣음(펠릿 지도가 목적이라 범위를 좁게 유지).

**후속 수정(같은 날, 사용자가 스크린샷 첨부하며 강하게 지적)**: "이렇게 다 나오면 재미가 없으니까" — 미로 벽 배경 텍스처, 파워펠릿(노란 점), 스태미나펠릿(초록 점)을 전부 제거하고 **일반 점수 펠릿(흰 점)과 플레이어 위치(빨간 점)만** 남기도록 축소. `BakeMinimapTexture()`/`minimapTexture` 관련 코드 전부 삭제(미사용 코드 안 남기기), `RefreshMinimapCache()`도 `Pellet`만 긁어오도록 축소. **이건 이번 한 번의 튜닝이 아니라 이 게임의 명시적 설계 원칙으로 취급할 것** — 미니맵/HUD에 미로 형태, 파워/스태미나펠릿 위치, 적 위치를 노출하면 안 됨(사용자가 "명심해!!!"라고 강조함). 앞으로 미니맵이나 레이더류 기능을 추가/수정할 때 이 원칙을 기본값으로 가정할 것.
- Play 모드에서 재검증: 미로 형태 안 보이고 흰 점(펠릿)+빨간 점(플레이어)만 반투명 검은 배경 위에 뜨는 것 확인. 콘솔 에러 없음.

**세 번째 수정(같은 날) — 원형 + "배경이 도는" 방식으로 완전히 재설계**: 사용자가 참고 영상(`FPS-MAN | First Person Pac-Man` 유튜브 녹화본, 로컬 mp4)을 첨부하며 "사각형 지도로는 여전히 미로 형태를 알 수 있다"고 재지적 — ffmpeg로 영상에서 여러 시점 프레임을 뽑아 우상단 미니맵을 크롭/비교해보니, 실제로는 **플레이어(노란 점)가 화면 정중앙에 고정된 채 안 움직이고, 주변 점들이 플레이어를 기준으로 매 순간 재배치/회전**하는 자기중심(egocentric) 레이더 방식이었음(절대좌표 탑다운 지도가 아니었음).
- **해결**: 완전히 새로 설계. 원형 반투명 배경(가장자리 소프트 페이드, 한 번만 구워서 세션 내내 재사용 — 미로 데이터가 아니라 순수 UI 배경이라 스테이지 바뀌어도 다시 구울 필요 없음). 플레이어 빨간 점은 **항상 원 정중앙에 고정, 회전도 안 함**. 각 펠릿은 플레이어 기준 상대좌표(`pelletPos - playerPos`)를 구한 뒤 **플레이어 요(yaw) 회전의 역변환**을 적용해서 "플레이어가 보는 방향(정면)이 항상 미니맵 위쪽"이 되도록 정렬 — 즉 플레이어가 돌면 점들이 반대로 도는 것처럼 보임(참고 영상과 동일). `minimapRadius`(14유닛, 약 3.5칸)보다 먼 펠릿은 애초에 그리지 않아서, 근처 몇 칸 반경 바깥의 구조는 절대 안 보임(사각형 버전보다 훨씬 더 확실하게 미로 전체 형태를 감춤).
- **회전 변환 수식 관련 주의사항**(나중에 비슷한 걸 또 만들 때 참고): Unity는 좌수 좌표계라 `world = R(yaw) * local`이 `worldX = localX*cos + localZ*sin`, `worldZ = -localX*sin + localZ*cos` 형태임 — 반대 방향(로컬 변환, 즉 화면에 그릴 좌표)을 구하려면 이 회전의 역(전치행렬)인 `localX = worldX*cos - worldZ*sin`, `localZ = worldX*sin + worldZ*cos`를 써야 함. 처음에 부호를 반대로 짰다가(단순히 "-yaw로 돌리면 되겠지" 식으로 접근) 방향이 거꾸로 나와서, 좌표계를 손으로 직접 유도해서 고침(플레이어가 오른쪽으로 90도 돌면 원래 정면에 있던 물체가 화면상 왼쪽으로 가야 정상).
- Play 모드에서 실제 검증: 제자리에서 90도 회전시켜서 점 배치가 화면에서 반대방향(왼쪽)으로 돌아가는 것 확인, 앞으로 이동시켜서 점들이 그에 맞게 재배치되는 것도 확인. 콘솔 에러 없음.

**⚠️ 참고**: `minimapPlayer.eulerAngles.y`(플레이어 트랜스폼 자체의 요)를 기준으로 회전시킴 — 1인칭에서는 이게 카메라가 보는 방향과 완전히 같지만, 3인칭에서는 카메라를 자유궤도로 돌려도 캐릭터 몸통은 "이동 방향"으로만 서서히 도는 구조(`FirstPersonController.cs` 참고)라, 3인칭 상태에서 제자리에 서서 카메라만 돌리면 미니맵은 안 돌아감(캐릭터가 실제로 움직이는 방향 기준으로만 돎). 카메라 시선 방향 기준으로 하고 싶다면 `FirstPersonController`에 캐시된 `cameraYaw`를 참조하도록 나중에 바꿔야 함 — 일단은 요청받은 적 없어서 손 안 댐.

**후속(같은 날) — 3인칭에서 카메라 시선 기준으로 회전하도록 수정**: 사용자가 바로 위 참고사항대로 요청함. `FirstPersonController.cs`에 `public float LookYaw => viewMode == ThirdPerson ? cameraYaw : transform.eulerAngles.y;` 프로퍼티 추가(1인칭에선 둘이 항상 같으니 그대로, 3인칭에서만 몸통 요 대신 카메라 궤도 요 사용). `GameManager`가 플레이어 찾을 때 `FirstPersonController` 컴포넌트도 같이 캐싱해서 `DrawMinimap()`의 회전 계산에 `LookYaw`를 사용하도록 변경. Play 모드에서 검증: 3인칭 상태로 몸(`transform.eulerAngles.y`)은 0으로 고정해둔 채 `cameraYaw`만 리플렉션으로 90으로 바꿔보니 `LookYaw`가 90으로 정확히 따라가고, 실제 미니맵 점 배치도 그에 맞게 회전한 것 확인.

## ✅ 최근 완료: 팬텀고스트 속도 상향 (2026-08-26, 열한 번째 후속)

**요청 — "팬텀고스트 속도를 좀 더 올리면 좋을 거 같아"**: `PhantomGhost.prefab`의 `moveSpeed`가 일반 유령(`Ghost.prefab`)과 똑같이 2였음 — 벽을 무시하고 직선으로 쫓아오는 게 핵심 특징이라 이미 체감 위협도는 더 높지만, 순수 속도 자체는 차별화가 없었음. `Ghost.moveSpeed`는 "플레이어 걷기 속도(2.2)보다 반드시 낮게 유지"하는 명시적 설계 원칙이 있음(스태미나 소진 후 강제로 걷기만 하게 됐을 때, 유령이 걷기보다 빠르면 그 시점에 무조건 잡히는 경우가 생기기 때문 — 코드 주석에 명시된 의도적 제약, [Ghost.cs:11](Assets/Scripts/Ghost.cs:11) 참고).
- **적용**: `PhantomGhost.moveSpeed` 2 → **2.2**(플레이어 걷기 속도와 정확히 동일) — 위 원칙을 깨지 않는 선(더 빠르진 않음, 즉 스태미나 소진 상태에서도 이론상 거리를 유지할 수는 있음)에서 최대한 올림. 이 이상 올리면(플레이어 걷기보다 빨라지면) 스태미나 소진 시 팬텀고스트에게 붙잡히면 100% 탈출 불가가 되므로, 더 올리고 싶다면 이 트레이드오프를 감안하고 요청할 것.
- 프리팹 값만 직접 수정(스크립트 기본값이 아니라 이미 직렬화된 값이라 프리팹을 직접 갱신해야 함 — 바로 위 항목에서 겪은 것과 같은 함정). 콘솔 에러 없음, Play 테스트는 안 함(단순 수치 변경).

## ✅ 최근 완료: 1인칭/3인칭 체감 가시거리 격차를 헤드램프 range 분리로 보정 (2026-08-26, 열 번째 후속)

**배경**: 바로 위 헤드램프 고정 수정 후에도 사용자가 스크린샷으로 "그래도 1인칭이 3인칭보다 훨씬 멀리까지 보인다"고 재지적. 제가 직접 Play 모드에서 같은 위치·같은 3.6유닛 완전 이격 상태로 1인칭/3인칭 스크린샷을 찍어 픽셀 평균 밝기를 비교해보니 실제로 20% 정도 차이가 남아있었음(1인칭 0.336 vs 3인칭 0.266) — **헤드램프의 실제 위치/range(8)는 이제 완전히 동일**하지만, 3인칭 카메라가 3.6유닛 더 뒤에서 찍다 보니 화면에 헤드램프 사거리 밖의 안 비춰진 배경까지 더 넓게 잡혀서(같은 조명 범위가 화면에서 차지하는 비중이 줄어서) 1인칭이 상대적으로 "더 멀리까지 보이는" 것처럼 느껴지는 것으로 확인(광원 자체의 버그는 아니고 카메라 줌 아웃에 따른 자연스러운 프레이밍 효과). 사용자가 "수치는 같은데 안 맞는다, 1인칭 쪽 가시거리를 줄여서 맞추자"고 방향을 지정해줌.
- **해결**: `FirstPersonController.cs`에 `firstPersonHeadLampRange`(6)/`thirdPersonHeadLampRange`(8, 기존 값 유지) 필드 추가, `headLamp`를 필드로 승격해서 `ApplyViewMode()`(뷰모드 전환 시마다 호출됨)에서 `headLamp.range`를 뷰모드에 맞춰 즉시 전환하도록 함 — 3인칭 쪽은 안 건드리고 1인칭만 25% 줄임.
- Play 모드에서 검증: 1인칭↔3인칭 전환 시 `headLamp.range`가 6↔8로 정확히 전환되는 것 확인. 콘솔 에러/경고 없음.
- **⚠️ 아직 확인 필요**: 6이라는 값은 감으로 잡은 시작점 — 실제 플레이로 "이 정도면 1인칭/3인칭이 비슷하게 느껴진다" 싶은지 재확인 필요, 여전히 1인칭이 더 멀리 보이면 더 줄이면 됨.
- **후속(같은 날)**: 사용자가 재확인 후 "아직도 1인칭이 더 멀리 보인다"고 재지적 — `firstPersonHeadLampRange` 6→**4.5**로 추가 축소.
  - **겪은 함정**: 스크립트의 `public float firstPersonHeadLampRange = 4.5f;` 기본값만 바꾸고 Play해보니 실제로는 여전히 6으로 나옴 — 이 필드가 처음 추가될 때 이미 `Player.prefab`에 6으로 직렬화(baked)돼 있어서, **스크립트 쪽 기본값을 바꿔도 이미 직렬화된 프리팹 값은 자동으로 안 따라옴**(신규 컴포넌트에만 새 기본값이 적용됨). `Player.prefab`(런타임에 `LevelBuilder.playerPrefab`이 `Instantiate`하는 바로 그 에셋)의 `FirstPersonController.firstPersonHeadLampRange`를 UnityMCP로 직접 4.5로 덮어써서 해결. **교훈**: 이 프로젝트에서 이미 씬/프리팹에 값이 박힌 필드는, 코드의 기본값만 바꿔서는 반영 안 됨 — 해당 프리팹/씬 인스턴스의 값도 반드시 같이 갱신해야 함(이번 세션 초반 GameManager 사운드 클립 관련 교훈과 같은 종류의 함정).
  - Play 모드에서 재검증: 1인칭 4.5 / 3인칭 8로 정상 전환 확인.

## ✅ 최근 완료: 3인칭에서 헤드램프 시야도 좁아지는 버그 수정 (2026-08-26, 아홉 번째 후속)

**요청 — "3인칭이랑 1인칭이랑 제한되는 시야 범위도 다른 거 같아, 3인칭때 안보이던게 1인칭때는 보이고, 이것도 카메라 위치 때문인 거 같은데"**: 바로 위 오디오 버그와 **원인이 완전히 동일**함 — `HeadLamp`(Spot Light)가 씬의 `Main Camera` 밑에 자식으로 붙어있어서(로컬 위치/회전 모두 원점), 1인칭에선 카메라가 플레이어 눈 위치라 딱 보이는 곳을 정확히 비췄지만, 3인칭에선 카메라가 `thirdPersonDistance`(3.6유닛)만큼 뒤로 빠지면서 헤드램프도 같이 멀어지고 각도도 달라져서, 플레이어 바로 앞인데도 비추는 원뿔(spotAngle 100°/range 8) 밖으로 벗어나 어두워지는 경우가 생겼던 것.
- **해결**: 바로 위에서 만든 `PlayerViewAnchor`(위치=플레이어 머리 고정, 회전=실제 카메라 방향 추적)를 오디오 리스너 전용에서 **헤드램프도 같이 얹는 범용 앵커**로 확장 — 필드명도 `audioListenerAnchor`→`playerViewAnchor`로 정리. `FirstPersonController.Start()`에서 `playerCamera.GetComponentInChildren<Light>()`로 헤드램프를 찾아 `playerViewAnchor` 밑으로 재부모 지정(로컬 원점으로 리셋). 매 프레임 앵커 위치/회전을 갱신하는 기존 로직 하나로 리스너와 헤드램프 둘 다 자동으로 같이 따라감(중복 동기화 코드 없음).
- Play 모드에서 검증: 1인칭에서 헤드램프 위치가 카메라 위치와 완전히 일치(`(60, 2.04, 24)`) → 3인칭 전환 후 카메라는 `(60, 1.63, 20.4)`로 3.6유닛 뒤로 빠졌는데 헤드램프는 `(60, 1.13, 24)`로 플레이어 머리 위치 그대로 고정된 것 확인. 콘솔 에러/경고 없음.

## ✅ 최근 완료: 3인칭에서 소리가 작아지는 버그 수정 (2026-08-26, 여덟 번째 후속)

**요청 — "3인칭으로 하면 소리가 작아지는 경우가 있어, 1인칭이든 3인칭이든 똑같아야 하는데"**: 원인은 `AudioListener`가 씬의 `Main Camera` 오브젝트에 그대로 붙어있었던 것 — 1인칭에선 카메라가 플레이어 머리 위치에 딱 붙어있지만, 3인칭에선 그 카메라 자체가 `thirdPersonDistance`(3.6유닛)만큼 캐릭터 뒤로 물러나 궤도 돌듯 움직이므로([FirstPersonController.cs:271](Assets/Scripts/FirstPersonController.cs:271)), 리스너(귀)도 같이 멀어져서 근접 감쇠가 걸린 사운드들이 전부 조용해졌음. 사용자가 "모델에 리스너를 넣으면 되나?"라고 물었을 때, 위치 문제는 해결되지만 3인칭은 마우스로 카메라만 자유궤도로 돌리고 캐릭터 몸체는 이동 방향으로만 서서히 회전하는 구조라(카메라 요/피치와 캐릭터 실제 회전이 서로 다름) 모델에 직접 붙이면 좌우 패닝이 화면과 어긋날 수 있다고 설명 후, "위치는 플레이어 머리에 고정 + 방향은 실제 카메라를 따라가는" 절충안을 제안했고 승인받아 구현함.
- **해결**: `FirstPersonController.cs`에 `AudioListenerAnchor`라는 전용 자식 오브젝트를 만들고 여기에만 `AudioListener`를 둠. `Start()`에서 `Main Camera`에 원래 붙어있던 `AudioListener`는 비활성화(`enabled=false`, 리스너는 씬에 하나만 활성화돼야 해서). 매 프레임(`LateUpdate()`, 뷰모드 상관없이 항상) `anchor.position = cameraPivot.position`(=플레이어 머리 위치, 3인칭 궤도 거리와 무관하게 항상 고정) + `anchor.rotation = playerCamera.transform.rotation`(=실제 렌더링 카메라가 보는 방향, 그대로 따라감)으로 매 프레임 동기화.
- Play 모드에서 실제 검증: 1인칭에선 앵커와 카메라 위치가 완전히 동일(`(56, 1.13, 52)`) → 3인칭으로 전환 후 카메라는 실제로 뒤로 밀려남(`(56, 1.63, 50.5)`, 아직 이징 중)인데 앵커(활성 리스너)는 플레이어 머리 위치에 그대로 고정된 것 확인, 활성 리스너는 항상 정확히 1개(`Main Camera`쪽은 비활성)인 것도 확인. 콘솔 에러/경고 없음.

## ✅ 최근 완료: 스테이지별 테스트 씬 추가 (2026-08-26, 일곱 번째 후속)

**요청 — "내가 직접 보고 판단할 수 있게 스테이지 별로 씬 만들어줄 수 있어?"**: 지금까지 스테이지 2/3(천장유령·팬텀고스트 등장) 이후를 확인하려면 매번 코드로 `GameManager.stage`를 강제로 바꿔서 검증했는데, 사용자가 직접 에디터에서 골라서 Play 해볼 수 있게 스테이지별 씬을 요청함.

**한 것**:
1. `LevelBuilder.cs`에 `startingStage`(기본값 1) 필드 추가. `Awake()`가 항상 `currentStage = 1`로 하드코딩하던 걸 `currentStage = startingStage`로 바꾸고, `EnsureGameManager()`에서 새로 만드는 `GameManager`의 `stage`도 `startingStage`로 맞춤(광폭화/최종스테이지 판정 등 `GameManager.Instance.stage`를 보는 로직과 어긋나지 않게). 유령/팬텀고스트 마리수, 펠릿 목표치, 맵 크기는 전부 `currentStage` 하나로 계산되는 구조라(`BuildStage()`), 이 필드 하나만 바꾸면 나머지는 자동으로 그 스테이지 난이도에 맞게 생성됨.
2. `Stage.unity`를 통째로 복제해서 `Stage2.unity`/`Stage3.unity`/`Stage4.unity`/`Stage5.unity` 생성 — 각 씬의 `GameController`(`LevelBuilder`)에서 `startingStage`만 2/3/4/5로 다르게 설정. `Stage.unity`(기존, MainMenu의 PLAY가 로드하는 씬) 자체는 `startingStage=1`(기본값) 그대로라 정상 플레이 흐름은 안 바뀜.
3. 4개 신규 씬을 Build Settings에 추가(`MainMenu, Stage, Stage2, Stage3, Stage4, Stage5, Ending` 순) — 안 넣으면 죽었을 때 R로 재시작(`SceneManager.LoadScene(현재씬 이름)`)이나 5스테이지 클리어 시 Ending 전환이 씬을 못 찾아서 에러남.
4. Play 모드에서 `Stage3.unity`를 직접 로드해 검증: `GameManager.stage=3`, 일반 유령 6마리(공식 4+(3-1)=6), 천장유령 2마리(공식 max(0,3-2+1)=2), 팬텀고스트 1마리(공식 max(0,3-3+1)=1) — 전부 공식과 정확히 일치. 콘솔 에러/경고 없음.
- **참고**: 펠릿 개수는 `pelletCountByStage`가 정확한 목표치가 아니라 "대략 그 정도로 맵을 채우는" 근사치라(코드 주석에도 명시된 기존 설계), 스테이지3 목표 90개인데 실제로는 120개가 생성됨 — 이건 이번에 만든 기능의 버그가 아니라 원래부터 있던 절차적 생성 방식의 특성.
- **⚠️ 알아둘 것**: 이 4개 씬은 `Stage.unity`를 그대로 복제한 것이라, 나중에 `Stage.unity`에서 라이팅/앰비언트/텍스처 강도 같은 걸 다시 튜닝하면 **이 복제본들엔 자동 반영 안 됨**(수동으로 다시 복제하거나 값만 옮겨야 함) — 당장의 "스테이지별로 들어보고 판단"용 테스트 씬이지, 항상 원본과 동기화되는 씬은 아님.

## ✅ 최근 완료: 천장유령 Creep/Hurricane + 팬텀고스트 소리 키움 (2026-08-26, 여섯 번째 후속)

**요청 — "천장유령 기어다니는/허리케인 소리가 작다, 팬텀고스트 소리도 키워달라, 팬텀고스트 소리 한번 들려달라"**: 실제 웨이브폼을 뜯어봤더니(피크/RMS 직접 계산) 원인이 둘로 나뉨:
- **천장유령**: `Creep`/`Hurricane` 두 클립이 **같은 AudioSource 하나를 공유**(`CeilingGhost.sirenSource`)해서, AudioSource의 `m_Volume` 하나로 두 클립을 같이 조절할 수밖에 없는 구조. 근데 `Ceiling Ghost Creep.wav`가 피크 0.567/RMS 0.0275로 원본 자체가 유독 조용했고(정상 유령 사이렌 RMS 0.08~0.09보다도 훨씬 작음), `Hurricane.wav`은 피크 0.840으로 이미 거의 꽉 차 있어서 — AudioSource 볼륨을 공통으로 올리면 Hurricane이 먼저 클리핑(찢어짐)됨. 그래서 **AudioSource 볼륨이 아니라 각 wav 파일 자체의 게인을 따로 올리는 방식**으로 해결: `Creep.wav`는 1.676배(피크 0.567→0.95), `Hurricane.wav`는 1.1545배(피크 0.840→0.97)로 각각 증폭해서 같은 경로에 덮어쓰고 재임포트(GUID 그대로라 프리팹의 클립 참조는 안 깨짐). AudioSource `m_Volume`은 1(기존값) 그대로 유지.
- **팬텀고스트**: `hoverClip`/`cowardRunClip`/`cowardRunLoopClip` 셋 다 `PhantomGhost.sirenSource` 하나를 공유하는데, 셋 중 피크가 제일 높은 게 `Coward Ghost run.wav`(0.854)라 이게 병목 — AudioSource `m_Volume`을 0.8→**1.1**로 올림(1.1×0.854=0.939, 클리핑 여유 있음). 이번엔 파일 증폭 없이 AudioSource 볼륨만으로 충분한 여유가 있었음.
- **"소리 한번 들려줘"**: `Phantom Ghost Hover.wav` 원본 파일을 그대로 전달함 — 파일 자체는 증폭 안 했고 게임 내 AudioSource 볼륨만 올렸으니, 실제 게임에서 들리는 소리는 전달한 파일보다 더 크게 들림.
- Play 모드까지 안 가고 파일 리임포트 후 콘솔 에러/경고 없음, 프리팹의 클립 참조(`creepClip`/`hurricaneClip`) 정상 확인만 함 — **실제 게임 소리 볼륨감은 다음에 직접 플레이해서 재확인 필요**.

## ✅ 최근 완료: 스태미나 스프린트 지속음 볼륨 축소 (2026-08-26, 다섯 번째 후속)

**요청 — "스태미나 지속 소리가 너무 큰 거 같아, 스태미나 먹는 건 문제 없음"**: 스프린트 중 계속 재생되는 루프 사운드(`FirstPersonController.staminaAudioSource`, `Stamina Sprint.wav`, `Player.prefab` 루트의 AudioSource)만 대상 — 스태미나 펠릿을 먹을 때 나는 원샷 사운드(`StaminaPellet.cs`의 `eatClip`, `Stamina Pellet Eat.wav`)는 사용자가 명시적으로 문제없다고 확인해서 건드리지 않음(둘은 완전히 별개의 AudioClip/재생 경로).
- **해결**: `Player.prefab`의 (스태미나 전용) AudioSource `m_Volume`을 0.7 → **0.35**로 절반 축소.
- **⚠️ 아직 확인 필요**: 0.35도 감으로 잡은 값 — 실제 스프린트하면서 다른 소리(사이렌, 앰비언스 등)와 밸런스가 맞는지 확인 필요.

## ✅ 최근 완료: 메인메뉴 PLAY 버튼 소리 무음 버그 수정 (2026-08-26, 네 번째 후속)

**요청 — "PLAY 버튼 소리가 안 들려"**: `MainMenuUI.OnPlayClicked()`가 `sfxSource.PlayOneShot(inputClip)` 호출 직후 바로 `SceneManager.LoadScene(gameplaySceneName)`을 호출하고 있었음 — 이전에 고친 Restart 버튼과 **완전히 같은 버그**(동기 `LoadScene`이 `sfxSource`가 붙어있던 MainMenu 씬 오브젝트를 그 즉시 파괴해서 소리가 재생될 틈이 없었음). `OnHowToPlayClicked()`/`OnBackClicked()`는 씬 전환이 없어서 이 문제와 무관(정상).
- **해결**: `GameManager.cs`에 만들어둔 것과 같은 패턴(`DontDestroyOnLoad`로 씬 전환에서 살아남는 임시 AudioSource)을 `MainMenuUI.cs`에도 자체적으로 복제해서 추가(`PlayClipAcrossSceneReload`) — `MainMenuUI`는 원래 게임플레이 쪽 클래스를 몰라도 되게 의도적으로 분리된 스크립트라서, `GameManager`의 메서드를 재사용하는 대신 똑같은 작은 헬퍼를 그대로 복제함.
- Play 모드에서 실제 `OnPlayClicked()`를 호출해 검증: 클릭 직후(같은 프레임) 임시 사운드 오브젝트가 생성되어 재생 중인 것 확인, 씬이 완전히 `Stage`로 전환된 뒤에는 클립 길이(1.57초)만큼 지나 있어서 이미 자연 종료+자가 파괴된 상태였던 것도 확인(정상 동작). 콘솔 에러/경고 없음.

## ✅ 최근 완료: 파워모드 종료 시 오라/유령 사운드가 안 멈추는 버그 수정 + 유령 소리 범위 추가 축소 (2026-08-26, 세 번째 후속)

**요청 1 — "파워펠릿 지속시간이 끝나면 소리도 끝나야 하는데 계속 되고 있어"**: 원인은 `GameManager.CollectPellet()` — 마지막 남은 일반 펠릿을 먹어서 스테이지클리어로 전환될 때 `powerModeTimer = 0f;`를 직접 대입만 하고, `auraSource.Stop()`/`OnPowerModeEnd?.Invoke()`는 호출하지 않고 있었음(그 정리 로직은 `Update()`의 자연 만료 분기 안에만 있었음). 그래서 **파워모드가 아직 남아있는 상태로 그 스테이지의 마지막 펠릿을 먹으면**(꽤 흔한 상황 — 파워펠릿 먹고 돌아다니다 마지막 펠릿까지 같이 집는 경우), 파워모드 오라 루프(`Power Pellet Aura.wav`)는 영원히 안 멈추고, 각 유령의 `OnPowerModeEnd` 구독 로직(사이렌 원복)도 안 불려서 지난 세션에 추가한 겁쟁이 도망 소리(run2 루프)도 계속 재생되는 상태로 남았음. `PowerModeActive`(`powerModeTimer>0f` 계산 프로퍼티)만 보고 매 프레임 직접 폴링하는 `PhantomGhost`는 이 버그의 영향을 안 받고 정상 작동함 — 이벤트 기반인 `Ghost.cs`와 `GameManager.auraSource`만 문제였음.
- **해결**: 정리 로직(`auraSource.Stop()` + `OnPowerModeEnd?.Invoke()`)을 `EndPowerModeAudio()`로 뽑아내서 `Update()`의 자연 만료 분기와 `CollectPellet()`의 마지막 펠릿 분기 양쪽에서 공통으로 호출하도록 수정.
- Play 모드에서 실제 재현 검증: `ActivatePowerMode()` 호출 → 오라 재생 확인 + 유령들 사이렌이 `Coward Ghost run`으로 전환된 것 확인 → `totalPellets=1`로 만들고 `CollectPellet()`을 호출해 "파워모드 중 마지막 펠릿을 먹는" 상황을 그대로 재현 → 즉시 `auraSource.isPlaying=false`, 살아있는 모든 유령(4마리)의 사이렌이 각자의 색상 사이렌(Red/Orange/Blue/Pink)으로 정상 복귀하는 것 확인. 콘솔 에러/경고 없음.

**요청 2 — "적들 소리 범위를 좀 더 줄이자"**: 직전 세션에 22→12로 한 차례 줄였던 것을 사용자 요청으로 한 번 더 축소 — `Ghost`/`CeilingGhost`/`PhantomGhost` 세 프리팹 전부 `MinDistance 2.5→2`, `MaxDistance 12→8`로 조정(헤드램프 도달거리 8과 맞춤 — 대략 눈으로 보이기 시작하는 거리쯤부터 소리도 들리도록 노림). 로그 감쇠 방식은 그대로 유지.
- **⚠️ 아직 확인 필요**: 8도 여전히 감으로 잡은 값 — 실제 플레이로 판단해서 더 줄일지 결정 필요.

## ✅ 최근 완료: Restart 사운드 무음 버그 수정 + 유령 사운드 가청 범위 축소 (2026-08-26, 새 세션 후속)

**요청 1 — "죽었을 때 R로 Restart하는데 소리가 안 나"**: `GameManager.Update()`에서 `State==Lost`일 때 R키 누르면 `sfxSource.PlayOneShot(restartClip)` 호출 직후 바로 `SceneManager.LoadScene(현재씬)`을 호출하던 게 원인 — `LoadScene`은 동기 호출이라 그 즉시 현재 씬을 언로드하면서 `sfxSource`가 붙어있던 GameObject(GameManager)까지 같이 파괴돼, 사운드가 재생을 시작할 틈도 없이 잘려나갔음(클립 자체는 씬에 정상적으로 연결돼 있었음 — 재생 타이밍 버그였지 연결 누락이 아니었음).
- **해결**: `GameManager.cs`에 `PlayClipAcrossSceneReload()` 헬퍼 추가 — 임시 GameObject를 하나 만들어 `DontDestroyOnLoad`로 씬 전환에서 살아남게 하고, 거기 AudioSource로 클립을 재생시킨 뒤 `Destroy(go, clip.length)`로 재생이 끝나면 스스로 정리되게 함. R키 로직에서 `sfxSource.PlayOneShot` 대신 이걸 호출하도록 교체.
- Play 모드에서 리플렉션으로 직접 검증: 헬퍼 호출 → 재생 확인 → `SceneManager.LoadScene()`으로 실제 씬 리로드 → 임시 오브젝트가 살아남아 계속 재생 중인 것 확인.

**요청 2 — "유령 소리 범위가 중구난방으로 들린다, 줄여줘"**: `Ghost.prefab`/`CeilingGhost.prefab`/`PhantomGhost.prefab`의 사이렌용 AudioSource가 셋 다 `MinDistance=3`/`MaxDistance=22`(로그 감쇠, 볼륨 0.8)로 동일하게 설정돼 있었음 — 맵 셀 크기 4유닛 기준 약 5.5칸 거리까지 들리는 셈인데, 유령 자체의 인식범위(`visionRange=14`, 약 3.5칸)보다도 훨씬 멀어서 유령이 플레이어를 보지도 못하는 거리에서부터 사이렌이 들렸고, 여러 유령(Red/Pink/Blue/Orange 사이렌 + 천장유령 Creep/Hurricane + 팬텀고스트 Hover)이 동시에 가청범위에 들어오기 쉬워 소리가 겹쳐서 시끄럽게 들렸던 것으로 판단.
- **해결**: 세 프리팹 모두 `MinDistance 3→2.5`, `MaxDistance 22→12`로 축소(로그 감쇠 방식 자체는 유지 — 이미 튜닝된 근접 볼륨 느낌을 보존하면서 도달거리만 줄임). `visionRange`(14)보다 약간 짧게 잡아서, 대략 유령이 플레이어를 인지할 때쯤 소리도 들리기 시작하는 감각을 노림.
- **⚠️ 아직 확인 필요**: 12라는 값은 감으로 잡은 시작값 — 실제 플레이로 "이 정도면 안 겹치고 방향감도 괜찮다" 싶은지 확인 필요. 여전히 시끄러우면 더 줄이거나(예: 8~10), 반대로 유령이 안 들려서 불안하면 다시 늘릴 것.

## ✅ 최근 완료: 겁쟁이 유령(파워모드) 도망 사운드 run/run2 추가 (2026-08-26, 새 세션)

**요청**: `Coward Ghost run.wav`/`Coward Ghost run2.wav`(신규 2개, `Coward Ghost Eat.wav`와 같은 폴더) — 파워모드로 겁쟁이가 된 유령이 도망 다니는 동안 나는 소리로, run이 먼저 재생되고 이어서 run2가 재생되게 해달라는 요청. Eat 사운드는 이미 지난 세션에 `cowardEatClip`으로 연결까지 완료돼 있었음(재확인만 함).

**한 것**:
1. `Assets/Audio/`에 두 파일 임포트.
2. `Ghost.cs`/`PhantomGhost.cs`에 `cowardRunClip`(1회성 인트로)/`cowardRunLoopClip`(루프) 필드 추가. 기존에 색상별 사이렌(`Ghost`)/호버음(`PhantomGhost`)을 재생하던 바로 그 `sirenSource` 하나를 그대로 재사용 — 파워모드 시작 시 `cowardRunClip`을 1회 재생 후, `Update()`에서 그 클립 재생이 끝난 걸 감지하면(`!isPlaying`) `cowardRunLoopClip`으로 갈아타서 루프. 파워모드가 끝나면(시간 만료든 전부 잡아먹든) 각각 원래 사이렌/호버음으로 복귀.
   - `Ghost.cs`는 이미 있던 `OnPowerModeStart`/`OnPowerModeEnd` 이벤트 구독 방식을 그대로 사용(`HandlePowerModeStart`에 사운드 전환 추가, 기존 `OnPowerModeEnd += UpdateVisual`이던 걸 `HandlePowerModeEnd`로 교체해 사이렌 복귀 로직도 같이 처리).
   - `PhantomGhost.cs`는 이 이벤트 구독이 원래 없어서(매 프레임 `GameManager.Instance.PowerModeActive`를 직접 폴링하는 구조), `wasVulnerable` 필드로 프레임 단위 엣지 감지를 새로 추가(`UpdateFleeAudio()`).
3. `Ghost.prefab`/`PhantomGhost.prefab` 양쪽 다 UnityMCP로 두 필드에 클립 연결.
4. Play 모드에서 `GameManager.ActivatePowerMode()`를 코드로 직접 호출해 검증: 유령(Ghost)과 씬에 임시 스폰한 PhantomGhost 둘 다 파워모드 시작 즉시 `Coward Ghost run`으로 전환 → 몇 초 후 자동으로 `Coward Ghost run2`(루프)로 전환 확인 → `powerModeTimer`를 리플렉션으로 0에 가깝게 만들어 파워모드를 강제 종료시켜 각각 `Orange Ghost Siren`/`Phantom Ghost Hover`로 정상 복귀하는 것까지 확인. 콘솔 에러/경고 없음.

**⚠️ 아직 확인 필요**: run→run2 전환 타이밍이나 볼륨 밸런스는 실제 사람이 파워모드를 플레이로 발동시켜 들어보고 판단 필요(이번엔 코드로 강제 발동시켜 로그만 확인함). 커밋도 아직 안 됨(아래 체크리스트 참고).

## ⚠️ 지금 세션 상태 (2026-08-26 세션 도중, 사운드 작업 막 끝난 시점 스냅샷) — 위 최신 체크리스트로 대체됨, 아래는 참고용

**당시 커밋 상태(현재는 전부 해결됨 — 위 체크리스트 참고)**: 이 스냅샷 시점엔 Ghost/CeilingGhost/PhantomGhost/Player.prefab, Ending/MainMenu/Stage.unity, 다수 스크립트, 신규 `Assets/Scripts/AudioCrossfader.cs`, 신규 `Assets/Audio/`(사운드 파일 21개)가 전부 미커밋이었음 — 이후 세션 끝에서 GitHub에 전부 커밋+푸시 완료됨.

**이 시점까지 한 일 (2026-08-26)**: **게임에 사운드를 처음으로 전부 연결함**(그 전까진 사운드 자체가 아예 없었음). 총 21개 오디오 파일(`Assets/Audio/`) — 메인메뉴 BGM/버튼음, 스테이지 기본↔추격 앰비언스 크로스페이드, 스테이지클리어/사망/재시작 SFX, 파워모드 오라, 엔딩 BGM, 유령별(Red/Pink/Blue/Orange) 시야 사이렌, 천장유령 순찰↔허리케인킥 전환음, 팬텀고스트 호버음, 유령 잡아먹을 때 소리, 펠릿 3종 먹는 소리, 스태미나 스프린트 소리. 상세는 아래 "✅ 최근 완료: 사운드 시스템 전면 구축" 섹션 참고.

**이 시점에서 남아있던 할 일(현재는 전부 해결/반영됨)**:
1. ~~git 커밋 안 됨~~ → 세션 끝에서 전부 커밋+푸시 완료.
2. ~~Notion 미반영~~ → 세션 끝에서 전부 반영 완료.
3. 사운드 볼륨/거리 감쇠 — 이후 여러 차례 더 조정됨(최신 값은 맨 위 체크리스트 참고), 그래도 여전히 실플레이 검증 권장.
4. "유령 잡아먹기(Coward Ghost Eat)" 사운드 — 이후 세션에서도 별도로 직접 청취 재확인은 안 함, 여전히 다음에 확인하면 좋음.
5. `Assets/Audio/`의 나머지 미사용 파일은 없음(다운로드 폴더에 있던 21개 전부 다 씀) — 원본은 `C:\Users\KGA01\Downloads\팩맨 사운드\`에 있으니 참고.

**(이전 세션들 요약, 참고용)**: 엔딩 씬(`Ending.unity`, 춤추는 팩맨+아치형 타이틀+폭죽), 시작화면(`MainMenu.unity`), 벽을 투과하는 `PhantomGhost` 전부 완성. 이번 세션(2026-08-26) 전반부엔: ① `ArcText`/`EndingSceneSetup`이 Play할 때마다 손으로 조정한 배치를 초기화하던 버그를 `autoGenerate` 토글로 수정 ② 엔딩 씬에 FloorHex/WallNeon 텍스처+대형 배경벽 추가(폭죽이 안 가려지게 거리 조정) ③ **스테이지를 9개→5개로 재설계**(펠릿 30/60/90/120/150, 천장유령 2스테이지부터+1, 팬텀고스트 3스테이지부터+1) ④ 씬 이름 `Stage1`→`Stage` 리네임(하드코딩된 참조 수정) ⑤ 유령 광폭화 시작 스테이지 4→2, 시야범위 10→14, 헤드램프 거리 18→8. 상세는 아래 "✅ 최근 완료: 엔딩/시작화면 버그 수정 + 5스테이지 재설계" 섹션 참고. 이 내용은 이미 커밋(`ba8d76f`)됨.

**완료 + 검증된 것** (UnityMCP로 Play 모드 스크린샷/코드 실행까지 해서 확인함):
- 글로우 라이트 최종값(플레이어 9, 유령 15~18, 천장유령 22~26 등 — 아래 섹션 참고), 카메라에 붙는 `HeadLamp`(Spot Light, intensity 6/range **8**, 2026-08-26에 18→8로 축소 — 위 체크리스트 참고)로 캐릭터 기본 가시성 확보.
- 앰비언트 `Flat (0.18, 0.2, 0.26)` + 리플렉션 인텐시티 0.15 — 실내 미로용으로 하늘 스카이박스 앰비언트를 대체.
- VARCO/프로시저럴 텍스처: 벽=`WallStripe.png`(직접 코드로 그린 줄무늬, 위/아래 프레임에 붙임, 중간 두 줄 간격 넓힘), 천장=`WallNeon.png`(원래 벽에 쓰던 격자무늬 재활용), 바닥=`FloorHex.png` — 전부 `LevelBuilder.cs`의 `wallNeonTexture`/`ceilingNeonTexture`/`floorNeonTexture` 필드로 연결됨.
- **벽 큐브 UV 버그**: Unity 기본 Cube의 `-Z` 방향 면만 텍스처 V좌표가 뒤집혀 있어서 코너마다 줄무늬가 안 맞던 것 수정(`LevelBuilder.GetWallCubeMesh()`).
- **천장유령 착지 즉사 버그**: `Ghost.catchGraceDuration`(0.4초) 추가 — 착지 직후 반응할 시간 확보.
- **천장유령 착지 후 계속 회전 + 발 고정**: `Ghost.groundSpinSpeed`(900°/초)로 계속 회전, Kick 애니메이션은 그대로 재생시키되 `SkinnedMeshRenderer.bounds`를 매 프레임 실측해서 발을 바닥(y=0)에 강제로 붙임(`groundFootTargetY`) — 바인드 포즈 고정은 "엎드린 자세로 보인다"는 지적으로 폐기하고 이 방식으로 최종 확정.
- `Application.runInBackground = true`(`GameManager.Awake()`) — 창 포커스 잃으면 시간이 거의 안 흐르던 문제 해결.
- 유령이 "겹치면 멈춘다"/"방황 중 멈춘다"는 버그는 직접 재현 시도했지만 **못 찾음** — 한 번 그렇게 보인 건 실제로는 `GameManager.State==Lost`(이미 죽은 후)라서 전부 멈춰있던 정상 동작이었음. 핑크 유령(매복 성격, personality=1)은 원래 플레이어를 향해 똑바로 안 오고 "앞쪽을 가로막으러" 가는 디자인이라 그것도 헷갈릴 수 있음.

**⚠️ 아직 다음 세션(또는 사용자 직접 플레이)에서 확인 필요**:
1. 위 항목들 전부 스크립트로 순간이동시켜 재현/스크린샷 검증한 것이지, **실제로 사람이 이어서 플레이하며 자연스럽게 겪어본 적은 없음** — 특히 헤드램프/앰비언트 밝기 조합과 천장유령의 새 발-고정 로직(매 프레임 실측이라 이론상 성능·시각적으로 괜찮아야 하지만)은 실제 연속 플레이로 재확인 권장.
2. **매복(ambush, personality=1) 성격을 더 알아보기 쉽게 조정할지 사용자에게 물어봤는데 아직 답변 안 받음** — 다음에 "그거 더 직접적으로 오게 해줘" 같은 요청이 오면 `Ghost.ComputeTargetCell()`의 `case 1` 로직(`playerCell + dir*4`)을 참고.
3. VARCO 텍스처 관련 자잘한 튜닝(줄 두께/간격/글로우 강도, 헤드램프 세기 등)은 전부 사용자 취향에 맞춰 임의로 고른 값이라 계속 미세조정 가능성 있음.

## ⚠️ 지금 세션 상태 (2026-08-24 세션, 다음 세션 시작하면 먼저 확인) — 이 섹션은 위 체크리스트 작성 시점보다 이전 스냅샷

- **UnityMCP가 이 프로젝트 경로에 전혀 연결 안 돼 있던 걸 발견**: 예전엔 프로젝트 폴더 이름이 `My_project`였는데(`C:/Unity/My_project` 기준으로 UnityMCP stdio 서버가 등록돼 있었음), 폴더가 `C:/Unity/3D_Pacman`으로 바뀌면서 그 경로엔 UnityMCP 등록이 안 남아있었음(`varco-3d`만 있었음) — 그래서 이전 세션들이 "MCP 연결이 끊겼다"고 여겼던 것도 실은 재연결 문제가 아니라 **새 경로엔 원래부터 등록이 없었던 것**일 가능성이 큼. `claude mcp add --scope local UnityMCP -- "C:\Users\KGA01\.local\bin\uvx.exe" --from mcpforunityserver==10.1.2 mcp-for-unity`로 이 프로젝트 경로에 등록 완료(`claude mcp list`로 `✔ Connected` 확인). **단, 이미 켜져있던 이 세션에는 핫로드가 안 돼서 도구가 안 잡힘 — 다음 새 세션부터 정상적으로 Unity MCP 도구를 쓸 수 있어야 함.**
- **글로우 라이트 밝기 조정(플레이어 ↓ / 유령·천장유령 ↑)**: Unity 에디터 MCP 없이 각 프리팹의 `GlowLight`(Point Light) `m_Intensity` 값을 파일에서 직접 수정함(요청: "플레이어 밝기는 좀 낮추고 적 밝기는 더 키워줘"). 값:
  - `Player.prefab`: 38 → **26**
  - `Ghost.prefab` 색상 4종(Red/Orange/Blue/Pink, 정상 모드): 10.5 → **15**
  - `Ghost.prefab` Scared(파워모드 중 겁먹은 모습): 9.2 → **13**
  - `CeilingGhost.prefab`: 16 → **22**
  - 비율감으로 고른 값이라 실제 플레이해보고 과다노출/부족하면 이 수치부터 조정할 것(위 "최종(이전) 글로우 수치" 섹션 참고 — Bloom threshold=1/intensity=0.45/scatter=0.5, Directional Light=0.55는 안 건드림).
  - **⚠️ 아직 Play 모드로 확인 못 함** — 이번 세션은 UnityMCP 도구가 없어서 파일만 고쳤음. 다음 세션(또는 사용자가 직접 에디터에서)에서 실제로 밝기가 원하는 만큼 조정됐는지 확인 필요.
- **UnityMCP를 이 프로젝트 경로에 등록하고, 이어서 두 차례 더 글로우 라이트 조정(같은 세션, UnityMCP 연결 후)**:
  1. "아이템 먹을 때 플레이어 빛 때문에 눈 아프다" → 원인은 펠릿 자체가 이미 emissive(흰/노랑 발광) 재질인데(`LevelBuilder.BuildMaterials()`), 플레이어의 GlowLight가 그 위에 겹쳐지면서 Bloom과 함께 순간 과다노출됨. `Player.prefab`의 GlowLight: intensity 26→**14**, range 2.5→**1.8**(펠릿에 닿기 직전 근접 거리에서의 누적 밝기 자체를 줄임).
  2. "플레이어 빛 좀 더 줄이고, 적들이 다가오는 걸 빛으로 미리 알 수 있게" → `Player.prefab` GlowLight intensity 14→**9**(range는 1.8 유지). 유령 GlowLight는 밝기(intensity)보다 **도달 거리(range)**를 넓혀서 복도 저편에서 다가오는 색빛이 먼저 보이도록 조정(맵 셀 크기=4유닛 기준):
     - `Ghost.prefab` 4색(Red/Orange/Blue/Pink): intensity 15→**18**, range 2.8→**5.5**
     - `Ghost.prefab` Scared: intensity 13→**16**, range 2.8→**5.5**
     - `CeilingGhost.prefab`: intensity 22→**26**, range 3.8→**6.5**
  - **주의(물리적 한계)**: Point Light는 역제곱 감쇠라서, 아주 먼 거리에서도 뚜렷하게 보이려면 근접 밝기도 같이 폭증해야 함(비현실적) — 그래서 이번엔 "웬만큼만" 늘렸음. 실제 플레이에서 "이 정도면 코너 너머로 빛이 비쳐 미리 알아챌 만하다" 싶은지, 아니면 여전히 부족/과한지는 사용자가 직접 확인 후 range/intensity를 더 조정해야 함. **아직 Play 모드로 검증 못 함.**
  - 이 작업은 UnityMCP(`manage_prefabs modify_contents`)로 직접 라이브 반영 + 저장했고, 콘솔 에러/경고 없음 확인함.

## ✅ 최근 완료: 사운드 시스템 전면 구축 (2026-08-26)

**배경**: 사용자가 "팩맨 사운드" 폴더에 fal.ai 등으로 미리 만들어둔 오디오 파일들을 두 번에 나눠서 주고 "이거 다 적용해줘"라고 요청 — 1차 8개(메인메뉴 BGM, UI 버튼음 2종, 스테이지 기본/추격 앰비언스, 스테이지클리어, 사망, 엔딩 BGM), 2차 13개(유령별 사이렌 4종, 천장유령 순찰/허리케인 2종, 팬텀고스트 호버, 유령 잡아먹기, 펠릿 3종, 파워모드 오라, 스태미나 스프린트). 그 전까지 이 프로젝트엔 사운드 재생 코드가 전혀 없었음.

**한 것**:
1. `Assets/Audio/`에 21개 파일 임포트.
2. **MainMenu**: `MainMenuUI.cs`에 `sfxSource`+`inputClip`(Play/How To Play)/`backClip`(Back) 추가, Canvas에 BGM용 AudioSource(루프)+SFX용 AudioSource 2개 부착.
3. **GameManager**: `sfxSource`(원샷: 스테이지클리어/사망/재시작)와 `auraSource`(파워모드 지속시간 동안 루프) 추가. `ActivatePowerMode()`/파워모드 타이머 만료 지점에서 오라 시작/정지.
4. **AudioCrossfader.cs**(신규 스크립트) — `GameController`에 부착, 두 개의 항상 재생 중인 루프 AudioSource(기본 앰비언스/추격 앰비언스)의 볼륨을 `GameManager.PlayerBeingChased` 값에 따라 `Mathf.MoveTowards`로 부드럽게 크로스페이드. `PlayerBeingChased`는 `Ghost.cs`/`PhantomGhost.cs`가 매 프레임 플레이어를 시야에 두면 `GameManager.ReportPlayerSeen()`을 호출해서 갱신(파워모드와 무관하게 "누군가 날 보고 있으면" 켜짐).
5. **유령별 사이렌**: `Ghost.prefab`에 `sirenSource`(3D, `spatialBlend=1`, `minDistance=3`/`maxDistance=22`) + `sirenClipsByColor`(4개, `LevelBuilder.ghostColors` 순서와 동일: Red/Pink/Blue/Orange) 추가 — `Activate()`에서 `modelIndex`에 맞는 클립을 골라 루프 재생. `fromCeiling`(천장유령이 착지해서 된 Ghost)일 땐 이 로직을 건너뜀(천장유령은 자기 전용 사운드를 씀).
6. **천장유령**: `CeilingGhost.prefab`에 AudioSource 하나를 `CeilingGhost.sirenSource`/`Ghost.sirenSource`가 함께 참조하도록 연결(둘 다 같은 컴포넌트를 가리킴 — 동시에 둘 다 재생될 일이 없어서 하나로 충분). 순찰 중(`Start`/`InitRising`)엔 Creep 루프, 착지해서 지상 추격 시작(`LandAndBecomeGhost`)하면 Hurricane 루프로 전환, 다시 천장 복귀(`Ghost.ReturnToCeiling` → `CeilingGhost.StopSiren()`+`InitRising()`)하면 Creep으로 복귀.
7. **팬텀고스트**: `PhantomGhost.prefab`에 `sirenSource`+`hoverClip`(방황/추격 내내 루프) + `cowardEatClip` 추가.
8. **유령 잡아먹기 공용 사운드**: `Ghost.cs`/`PhantomGhost.cs`의 `TeleportToRandomSpawn()`(파워모드 중 유령이 플레이어에게 닿으면 호출됨) 시작 지점에서 `AudioSource.PlayClipAtPoint(cowardEatClip, transform.position)` — 위치 기반 원샷이라 유령이 순간이동해도 사운드는 원래 잡힌 자리에서 재생됨.
9. **펠릿류**: `Pellet`/`PowerPellet`/`StaminaPellet`은 프리팹이 아니라 `LevelBuilder.SpawnPickups()`가 코드로 직접 `AddComponent`하는 구조라, 클립 참조를 `LevelBuilder`(신규 필드 `pelletEatClip`/`staminaEatClip`/`powerPelletEatClip`)에 걸어두고 `AddComponent<Pellet>().eatClip = pelletEatClip;`처럼 생성 직후 바로 넘겨줌. 먹는 순간 `AudioSource.PlayClipAtPoint`로 원샷.
10. **스태미나**: `Player.prefab`에 2D(`spatialBlend=0`) AudioSource 추가, `FirstPersonController.cs`가 `IsSprinting`이 바뀌는 프레임에만 루프 시작/정지(매 프레임 `Play()`를 부르지 않도록 `wasSprinting`으로 엣지 감지).

**⚠️ 겪은 버그 — GameManager는 Play할 때마다 통째로 파괴되고 새로 생성됨**: `LevelBuilder.EnsureGameManager()`가 (이유는 위 "중요 버그와 교훈" 5번 참조) 기존 GameManager를 항상 `DestroyImmediate` 후 `new GameObject("GameManager").AddComponent<GameManager>()`로 새로 만듦 — 씬에 미리 배치해둔 GameManager 오브젝트에 사운드 클립을 Inspector로 연결해봤자 Play 시작과 동시에 전부 사라짐(Play 모드에서 직접 확인: `gm.sfxSource`가 `null`). **해결**: 클립 참조를 파괴되지 않는 `LevelBuilder`로 옮기고(`stageClearClip`/`playerDeathClip`/`restartClip`/`powerAuraClip` 필드 추가), `EnsureGameManager()`가 새 GameManager를 만드는 바로 그 지점에서 코드로 AudioSource를 붙이고 클립을 대입하도록 수정. **교훈**: 이 프로젝트에서 GameManager에 뭔가(특히 참조 필드)를 새로 추가할 땐, 씬에 미리 배치된 GameManager 오브젝트에 Inspector로 값을 넣는 것만으론 부족함 — `EnsureGameManager()`도 반드시 같이 고쳐야 살아남음. Player/Ghost/CeilingGhost/PhantomGhost는 반대로 매번 `Instantiate(prefab, ...)`라서 프리팹에 미리 구워두면 그대로 살아남음(이쪽은 문제 없었음).

**⚠️ 겪은 것 — 새 스크립트 파일이 원인 불명으로 컴파일에서 계속 누락됨**: 처음에 `AmbienceController.cs`라는 이름으로 파일을 만들었는데, `.meta` 생성/`AssetDatabase.Refresh(ForceUpdate)`/`Assets > Refresh` 메뉴 실행/`Library/ScriptAssemblies` 통째로 삭제 후 강제 풀리빌드까지 다 해봐도 **그 파일 하나만** 계속 `Assembly-CSharp.dll`에 안 들어감(같은 세션에 만든 다른 새 파일들은 전부 정상 컴파일됨, 컴파일 에러도 전혀 없이 조용히 누락). DLL을 직접 바이트로 새로 로드해서 타입 목록을 확인해도 없었고, `execute_code`로 그 타입을 직접 참조하는 코드를 실행하면 "타입을 찾을 수 없음" 컴파일 에러가 남. **해결**: 원인 규명은 포기하고 클래스 이름을 `AudioCrossfader`로 바꿔서 새로 만들었더니 첫 시도에 바로 정상 컴파일됨. **교훈**: 새 스크립트 파일이 몇 번을 새로고침해도 컴파일에 안 잡히면(다른 새 파일들은 잘 잡히는데 그 파일만), 원인을 깊이 파기보다 **그냥 파일/클래스 이름을 바꿔서 다시 만들어보는 게 훨씬 빠름** — 이 프로젝트(또는 이 MCP 환경)에서 특정 이름/GUID 조합이 어떤 이유로든 "간힌" 상태가 될 수 있는 것으로 보임.

**다음에 할 일**: 위 "다음 세션 시작 체크리스트"의 1~4번 참고 (커밋, Notion 반영, 볼륨 밸런스 실플레이 검증, 유령 잡아먹기 사운드 실제 청취 확인).

## ✅ 최근 완료: 엔딩/시작화면 버그 수정 + 5스테이지 재설계 (2026-08-25~26, 같은 세션 전반부)

**배경**: 여러 개의 개별 요청이 이어진 세션 — 아치형 타이틀/배경벽 위치가 Play할 때마다 리셋되는 버그 리포트 2건, 엔딩 씬 텍스처/배경벽/폭죽 가시성 요청, 스테이지 구성 관련 질문 여러 개, 5스테이지 재설계 요청, 씬 리네임 확인 요청, 유령 밸런스(광폭화/시야/헤드램프) 조정 요청이 순서대로 들어옴.

**한 것**:
1. **ArcText/EndingSceneSetup 위치 리셋 버그**: 둘 다 `Awake()`가 조건 없이 `Build()`/`Generate()`를 매번 실행해서, 에디터에서 손으로 조정한 배치(아치형 타이틀 위치, 배경벽 위치)가 Play할 때마다 초기화됐음. `EndingSceneSetup`엔 이미 있던 `autoGenerate` 토글 패턴을 `ArcText`에도 추가하고, 최종 배치 후 둘 다 꺼서 고정.
2. **엔딩 씬 비주얼**: 발판에 FloorHex, 배경에 신규 대형 배경벽(WallNeon) 텍스처 적용. 배경벽이 폭죽 스폰 범위(`FireworksSpawner`의 z 8~18)를 가려버려서 벽을 z=20까지 밀고 화면을 꽉 채우도록 확대(14×8 → 60×30)해서 검은 여백과 폭죽 가림 문제를 동시 해결.
3. **스테이지 9개 → 5개 재설계**: `GameManager.finalStage=5`, `LevelBuilder.pelletCountByStage={30,60,90,120,150}`. 천장유령/팬텀고스트를 "기존 방식(기본값+N스테이지마다 +1)"에서 "N스테이지부터 시작, 매 스테이지 +1"(`ceilingGhostStartStage=2`, `phantomGhostStartStage=3`) 방식으로 공식 자체를 변경. 실제 Play로 5스테이지 전부 돌려 유령 수·펠릿 수를 표로 검증(1=4마리/0/0 ~ 5=8마리/4/3).
4. **스테이지 클리어 사운드/텍스트가 마지막 스테이지에서 안 보이던 문제**(사운드 작업 중 같이 발견): 5스테이지 클리어 시 딜레이 없이 바로 `Ending` 씬으로 넘어가던 걸, 다른 스테이지와 똑같이 `stageClearDelay`를 거치도록 통일(`GameManager.CollectPellet`/`Update` 재구조화).
5. **씬 이름 `Stage1`→`Stage` 리네임 확인**: GUID는 유지되어 대부분 안전했지만, `MainMenuUI.gameplaySceneName`에 `"Stage1"`이 문자열로 하드코딩되어 있던 걸 발견해 `"Stage"`로 수정(안 고쳤으면 시작화면 Play 버튼이 씬을 못 찾았을 것).
6. **유령 밸런스 조정**: 광폭화(berserk) 시작 스테이지 4→2(**팬텀고스트에는 이 로직 자체가 없었던 것도 발견해서 신규 추가**), 헤드램프 조명거리 18→12→8(2단계로 나눠서), 유령/팬텀고스트 인식(추격 시작) 범위 `visionRange` 10→14.
7. **사운드 참고용 하이라이트 영상 제작**: 사용자가 직접 녹화한 플레이 영상 2개(구글 필터 없이 ffmpeg로 초 단위 프레임 스캔)에서 펠릿먹기/사망/파워모드/유령조우/스테이지클리어 5장면의 정확한 타임스탬프를 찾아내 10.4초 하이라이트 영상(`pacman_sfx_reference.mp4`)으로 잘라 전달(fal.ai로 효과음 생성할 때 참고용 — 이후 사용자가 직접 준비해온 사운드 파일로 대체되어 fal.ai는 결국 안 씀).

**배운 것/멋진 점**: ffmpeg `-ss`를 `-i` 뒤에 둬도 이 프로젝트의 화면 녹화 파일(가변 프레임레이트)에서는 여전히 부정확할 수 있었음 — `select='between(t,...)'` 필터로 처음부터 순차 디코딩해서 잘라내는 방식이 훨씬 신뢰할 수 있었음.

**다음에 할 일**: 위 "다음 세션 시작 체크리스트" 참고.

## ✅ 최근 완료: VARCO 네온 벽/헥사곤 바닥 텍스처를 기존 절차적 맵에 적용 (2026-08-24)

**배경**: 사용자가 SANDBOX "FPS-MAN" 참고 이미지(네온 블루 라인 벽 + 헥사곤 바닥 타일, 트론 스타일) 3장을 주고 "바르코 3D 커스텀 워크플로우를 켜놨으니 이걸로 맵을 만들되, 마테리얼로 만들어서 기존 맵에 붙이는 게 효율적인지 판단해서 진행"해달라고 요청. 지난 세션에 이미 분석해뒀던 방향(맵 자체는 매 Play 절차적 랜덤 생성이라 "완성된 맵"을 통으로 만들어달라는 건 안 맞고, 대신 벽/바닥 "텍스처 이미지"만 만들어서 기존 `LevelBuilder.BuildMaterials()`의 flat-color 머티리얼에 갈아끼우는 게 맞다)대로 진행함.

**한 것**:
1. 이미 브라우저에 열려있던 VARCO 커스텀 워크플로우(`varco-3d` MCP)에 `TextInput`→`GenerateImage` 노드 쌍을 2개 구성(벽용/바닥용), 모델은 economical 옵션인 `nano-banana-1`, `aspectRatio=1:1`. 참고 이미지 3장은 채팅에 붙여넣기된 것이라 실제 파일 경로/바이트에 접근할 수 없어서(업로드하려면 base64 원본이 필요) 이미지 레퍼런스 포트 대신, 참고 이미지를 보고 직접 서술한 상세 텍스트 프롬프트(세로/가로 정렬 네온 라인 패널, 헥사곤 그리드 등)로 생성 — 결과물이 참고 이미지 스타일과 상당히 근접하게 나옴.
2. 생성된 두 이미지(`get_output_downloads` → URL, `curl`로 다운로드)를 `Assets/Textures/VarcoNeon/WallNeon.png`, `FloorHex.png`로 프로젝트에 임포트.
3. `LevelBuilder.cs`에 `wallNeonTexture`/`floorNeonTexture`(Texture2D, 비워두면 기존 flat-color 유지) + `wallEmissionStrength`/`floorEmissionStrength`(기본 2.5) + `floorTileRepeatsPerCell`(기본 1) 필드 추가. `ApplyNeonTexture()` 헬퍼가 텍스처를 `_BaseMap`이자 `_EmissionMap`으로 동시에 연결(**같은 텍스처를 이미시브에도 써서, 텍스처 안의 어두운 배경은 그대로 어둡고 밝은 네온 선 부분만 곱연산으로 블룸을 태우는 방식** — 전체를 균일하게 띄우는 플랫 이미시브색과 다름). 벽은 셀 하나=큐브 하나라 타일링 1:1로 고정(`BuildMaterials()`에서 한 번), 바닥은 스테이지마다 크기가 바뀌는 거대 단일 큐브라 `BuildFloorWallsCeiling()`에서 매번 `width`/`depth`(그리드 셀 수) 기준으로 `_BaseMap`/`_EmissionMap`의 `SetTextureScale`을 다시 계산(맵 크기와 무관하게 항상 셀 1칸=텍스처 1반복을 유지).
4. `GameController`의 `LevelBuilder` 컴포넌트에 두 텍스처를 UnityMCP로 직접 연결, 씬 저장.

**⚠️ 겪은 버그(텍스처 문제가 아니었음): 적용 후 Play해보니 벽/바닥이 참고 이미지처럼 어둡지 않고 전체적으로 뿌연 회색-남색으로 뜸**. 텍스처 자체를 의심해서 실제 픽셀을 읽어봤지만(`TextureImporter.isReadable`을 임시로 켜고 `GetPixel`) 배경 픽셀이 실제로 `(0.06, 0.07, 0.11)`로 정상적으로 어두운 남색임을 확인 — 텍스처는 문제 없었음. 진짜 원인은 두 가지가 겹쳐 있었음:
1. **Bloom이 문서화된 "최종값"(threshold=1/intensity=0.45/scatter=0.5)에서 벗어나 threshold=0.6/intensity=1.0/scatter=0.8로 드리프트되어 있었음** — 임계값이 낮고 강도·번짐이 세서 네온 선의 블룸이 화면 전체로 과하게 퍼짐. `manage_graphics(volume_set_effect)`로 문서화된 값으로 복원.
2. **더 근본적 원인: 씬이 실내 미로인데도 Unity 기본 프로시저럴 스카이박스(밝은 하늘)를 앰비언트/리플렉션 소스로 그대로 쓰고 있었음** — `RenderSettings.ambientMode=Skybox`(하늘색 앰비언트 약 0.21) + 리플렉션 프로브 인텐시티 1로 하늘을 반사 — 이 균일한 "하늘빛"이 아무리 어두운 텍스처를 깔아도 서피스 전체에 회색을 계속 더해서 "새까만 배경" 자체가 애초에 불가능한 구조였음(벽 머티리얼을 예전 flat 남색으로 임시로 바꿔서 비교해봐도 똑같이 뿌옇게 나와 텍스처 탓이 아님을 확인). `manage_graphics(skybox_set_ambient)`로 앰비언트 모드를 `Flat`+짙은 남색(0.02,0.03,0.06)으로, `skybox_set_reflection`으로 리플렉션 인텐시티를 1→0.15로 낮춤 — 천장/원경이 눈에 띄게 어두워짐.
- **교훈**: 실내/동굴형 씬인데 하늘(Skybox) 기반 앰비언트를 그대로 두면, 벽 머티리얼이 아무리 어두워도 앰비언트가 덧셈으로 계속 밝기를 깔아줘서 "생각보다 안 어두워지는" 원인이 됨 — 재질/텍스처를 아무리 조정해도 안 먹히는 밝기 문제는 라이팅(특히 앰비언트/리플렉션) 쪽을 먼저 의심할 것.
- **⚠️ 아직 다 해결된 건 아님**: 앰비언트 수정 후 천장/원경은 확실히 어두워졌지만, 카메라 바로 앞 벽/바닥 표면 자체는 여전히 참고 이미지의 "거의 새까만 배경"보다는 밝은 회색-라벤더 톤임(Directional Light 0.55 아래에서 sRGB 감마 인코딩 때문에 어두운 리트 표면도 사람 눈엔 "완전 검정"보다 밝게 보이는 게 정상이라, 이 이상 어둡게 하려면 Directional Light를 더 낮추거나 후처리 Contrast/Exposure를 만져야 함 — 이건 지난 세션들에서 사용자 피드백으로 신중하게 튜닝해온 값(0.55)이라 이번엔 임의로 더 건드리지 않고 사용자 판단에 맡김). 원하면 다음에 Directional Light를 0.55→0.3~0.4 정도로 더 낮춰보는 것부터 시도.
- Bloom/앰비언트/리플렉션 변경은 `Assets/Settings/SampleSceneProfile.asset`과 씬(`Stage1.unity`)에 저장 완료. 신규 텍스처 2장은 `Assets/Textures/VarcoNeon/`에 위치.

**후속 수정 (사용자가 "천장이 그냥 검은색이라 이상하다", "유령 텍스처가 안 보이고 가까이 가야 보인다", "유령이 가만히 서 있다가 플레이어가 다가오면 그제서야 추적한다" 3가지 지적)**:
1. **천장이 단색 검정**: `ceilingMaterial.color`를 `(0.03,0.03,0.05)`(거의 순검정)에서 벽/바닥 네온 텍스처의 실측 배경 톤과 맞춘 `(0.06,0.075,0.12)`로 조정(`LevelBuilder.cs`) — 텍스처는 안 씌우고 색만 맞춰서 같은 팔레트로 보이도록 함.
2. **유령이 안 보임 — 제가 위에서 앰비언트를 너무 세게 낮춘 부작용**: 벽/바닥은 텍스처 자체에 이미시브가 있어서 앰비언트를 확 낮춰도 네온 선이 자체발광으로 보이지만, 유령 모델(`GlowGhostRed`등)은 이미시브가 꺼져있고(최종 결정: 텍스처 가독성 우선, 위 "최종 결론" 항목 참고) 순수하게 주변광(ambient)+직사광(Directional Light)에만 의존하는데, 앰비언트를 `Flat (0.02,0.03,0.06)`까지 낮춰버려서 몸 전체가 거의 안 보이는 실루엣이 됨. **디버깅 과정에서 배운 것**: `manage_camera`의 `view_position`/`view_target`(가상 카메라) 스크린샷은 실제 `Main Camera`와 다른 라이팅/포스트프로세싱 결과를 보여줘서 진단에 혼란을 줬음(가상 카메라로는 계속 새까맣게 나왔지만, 실제 `Main Camera`를 직접 옮겨서 찍어보니 훨씬 잘 보였음) — **다음에 라이팅 문제를 진단할 땐 반드시 실제 `Main Camera`를 옮겨서(또는 `camera` 파라미터로 지정) 확인할 것, `view_position`은 신뢰하지 말 것**. Directional Light를 올려봐도 전혀 변화 없었던 이유는 미로가 천장으로 덮인 실내 공간이라 "태양"(Directional Light)이 애초에 안까지 닿지 않기 때문 — 실내 캐릭터 밝기는 사실상 전적으로 앰비언트가 담당하고 있었음. **해결**: 앰비언트를 `Flat (0.18, 0.2, 0.26)`로 재조정(하늘 스카이박스 시절의 0.21과 비슷한 수준이지만 Flat이라 사방에서 균일 — 실내에서 캐릭터가 잘 보이면서도 스카이박스 리플렉션으로 인한 워시아웃은 여전히 없음).
3. **유령이 가만히 서 있다가 플레이어가 다가와야 움직이는 것처럼 보임**: 코드(`Ghost.cs` `Wander()`/`PickNewDirection()`) 검토 + Play 모드에서 직접 유령 좌표를 여러 초 간격으로 찍어봤는데, **정상적으로 방황(wander) 이동하는 것으로 확인됨**(13초 동안 여러 칸을 이동). 재현하지 못함 — 대신 다른 이슈를 발견: `execute_code`로 Unity를 자동 조작할 때 **에디터가 실제 포커스(클릭)를 안 받은 상태면 `Time.time`이 거의 멈춰서** 아무것도 안 움직이는 것처럼 보이는 현상이 있음(과거 세션에도 같은 증상이 기록되어 있었음, `Application.runInBackground=true` + Game 뷰에 `Focus()`를 강제로 걸어야 정상적으로 흐름). 사용자가 실제로 플레이하면서 겪은 증상이라면 이 포커스 문제와는 다른 원인일 가능성이 있음 — **재현 조건을 더 구체적으로 알려주면(스테이지 시작 직후에만 그런지/계속 그런지, 일부 유령만 그런지 전부 다 그런지, 게임 창을 한 번 클릭하면 풀리는지) 추가로 조사 가능**.
- **⚠️ 아직 확인 필요**: 위 앰비언트 재조정(0.18~0.26) 수치는 유령 시야 확보와 벽 어둡기의 절충값으로 제가 임의로 고른 것 — 사용자가 직접 플레이하면서 "이 정도면 유령도 잘 보이고 분위기도 괜찮다"인지 재확인 필요. 벽/바닥이 다시 너무 밝아졌다 싶으면 앰비언트를 낮추는 대신 유령 쪽 `GlowLight` 세기(현재 15/16/18 등, 지난 세션 참고)를 올리는 방향으로 접근할 것 — 이번에 배웠듯 앰비언트를 낮추면 환경뿐 아니라 이미시브 없는 모든 캐릭터가 같이 어두워짐.

## ✅ 최근 완료: 천장 텍스처 교체 + 벽 줄무늬 텍스처 + 캐릭터 헤드램프 + "유령 멈춤" 버그 원인 규명 (2026-08-24, 같은 세션 후속)

**배경**: 위 항목 적용 결과를 사용자가 실제 에디터에서 직접 플레이해보고 스크린샷으로 재지적 — ① 천장이 여전히 새까맣게 보임 ② 플레이어/유령이 너무 어두움 ③ 유령이 가만히 멈춰있는 스크린샷(실제 재현 확인됨, 이전에 제가 자동화로 재현 못한 것과는 다른 케이스) ④ 벽 텍스처를 참고 이미지처럼 "실선 하나(위쪽) + 연속 두 줄(중간)" 형태로 바꿔달라 + 기존 벽 텍스처(격자무늬)는 천장으로 옮기면 되겠다는 제안.

**한 것**:
1. **"유령이 멈춰있다" 버그의 실제 원인 발견**: 사용자가 보여준 스크린샷이 **제가 이전에 자동화 테스트 중 겪었던 것과 정확히 같은 세션**임을 확인(HUD 수치가 일치) — 그 세션에서 직접 `Time.time`을 두 번 찍어봤는데 **몇 초의 실제 시간이 지났는데도 `Time.time`이 겨우 0.02초만 증가**해 있었음. 원인: `Application.runInBackground`가 꺼져 있어서, Unity 창이 OS 포커스를 잃는 순간(스크린샷 찍으려고 다른 창으로 전환하는 등) 게임 시뮬레이션이 거의 멈춤 — 유령이 안 움직이는 게 아니라 시간 자체가 안 흐르고 있었던 것. **해결**: `GameManager.Awake()`에 `Application.runInBackground = true;` 추가(영구 코드 수정) + 에디터의 `PlayerSettings.runInBackground`도 켬. 수정 후 포커스를 안 준 상태로 두 번 시간을 찍어봐도 정상적으로 수 초씩 흐르는 것 확인함.
   - **교훈**: Unity 에디터에서 MCP/외부 도구로 자동 조작할 때뿐 아니라, **사람이 직접 플레이하다가 다른 창(스크린샷 도구, 채팅창 등)으로 전환하는 순간에도 이 프로젝트는 게임이 멈춰있었던 것** — `Application.runInBackground=true`가 기본값이 아니라는 걸 이 프로젝트에서 처음부터 놓치고 있었음.
2. **캐릭터(플레이어/유령)가 너무 어두운 문제**: 원인 재확인 — 실내 미로라 Directional Light가 안 닿고, 캐릭터 몸체엔 이미시브가 없어서(텍스처 가독성 우선 결정, 위 항목 참고) 순수하게 앰비언트에만 의존 중이었음. 앰비언트를 더 올리는 대신(벽 어둡기와 상충) **`Main Camera`의 자식으로 `HeadLamp`라는 Spot Light를 추가**(intensity=6, range=18, spotAngle=100, shadows=None, 거의 흰색) — 카메라가 보는 방향을 그대로 비춰서 눈앞의 캐릭터만 밝혀주고 벽 전체 분위기는 거의 안 건드림. 실제 Main Camera를 유령 앞으로 옮겨서 스크린샷으로 확인 — 이전엔 완전히 까만 실루엣이던 유령이 이제 표정/색이 뚜렷하게 보임.
   - **디버깅 중 배운 것**: `manage_camera`의 `view_position`/`view_target`(가상 카메라) 스크린샷은 실제 `Main Camera`와 라이팅 결과가 다르게 나와서 진단에 혼란을 줬음 — 실제 `Main Camera.transform`을 직접 옮겨서 찍어야 신뢰할 수 있는 결과가 나옴(지난 항목에도 기록, 재확인).
3. **천장이 새까만 문제 + 벽 텍스처 재요청**: 사용자 제안대로 처리 — 기존 벽 텍스처(`WallNeon.png`, 격자무늬)를 **천장용**으로 재배정하고, 벽에는 **새로 만든 줄무늬 텍스처**를 배정. `LevelBuilder.cs`에 `ceilingNeonTexture`/`ceilingEmissionStrength`/`ceilingTileRepeatsPerCell` 필드를 추가해 바닥과 동일한 방식(스테이지별 크기에 맞춰 `BuildFloorWallsCeiling()`에서 매번 타일링 재계산)으로 천장에도 텍스처+이미시브를 적용.
   - **새 벽 줄무늬 텍스처는 VARCO(AI 이미지 생성) 대신 Unity 코드로 직접 프로시저럴 생성**: "실선 하나(위쪽 15%) + 연속 두 줄(중간 55%/60%)"처럼 정확한 위치/개수가 필요한 단순 기하 패턴은, AI 이미지 생성 모델(`nano-banana-1`)에게 두 번 프롬프트로 시도해봐도 계속 줄 개수/위치를 정확히 못 맞춰서(둘 다 그냥 위아래 두 쌍씩 4줄이 나오는 등), **`execute_code`로 Unity의 `Texture2D.SetPixels`를 직접 호출해 배경색+글로우 그라디언트를 계산해서 그림**(`Assets/Textures/VarcoNeon/WallStripe.png`) — 정확히 원하는 배치가 한 번에 나옴.
   - **교훈**: 참고 이미지의 패턴이 "몇 개의 선을 정확한 위치에" 같은 단순 기하 구조일 땐, AI 이미지 생성보다 코드로 직접 그리는 게 훨씬 빠르고 정확함 — AI 생성은 유기적/복잡한 질감(육각형 타일, 노이즈 패턴 등)에 더 적합.
4. Play 모드에서 유령을 실제 Main Camera로 근접 촬영해 최종 확인 — 벽 줄무늬/천장 격자무늬/헤드램프로 밝아진 유령 전부 참고 이미지 분위기에 근접함. 콘솔 에러/경고 없음.

**⚠️ 아직 확인 필요**: 헤드램프 세기(6)/범위(18)와 앰비언트(0.18~0.26)의 조합이 사용자 취향에 맞는지, 실제 플레이(정지 화면이 아니라 이동하면서)로 재확인 필요. 새 벽 줄무늬 텍스처의 선 위치/두께/글로우 강도도 코드로 지정한 값(`corePx=4, glowPx=22`, 중심 15%/55%/60%)이라 원하는 느낌과 다르면 이 상수만 바꿔서 다시 구울 수 있음.

## ✅ 최근 완료: 벽 줄무늬 텍스처가 코너마다 위아래로 뒤집혀 보이던 버그 수정 (2026-08-24, 같은 세션 후속)

**증상**: 사용자가 스크린샷으로 지적 — 같은 코너에서 왼쪽 벽은 "위에 한 줄 + 중간에 두 줄"인데 오른쪽 벽은 "중간에 두 줄 + 그 아래 한 줄"로, 두 벽이 서로 위아래가 뒤집힌 것처럼 다르게 보임.

**처음 오진**: 처음엔 "여러 복도가 교차하는 지점에서 원근 때문에 그렇게 보이는 것"이라고 잘못 판단해서 사용자에게 그렇게 안내함 — 실제로 두 벽을 각각 정면으로 카메라를 옮겨서 따로따로 찍어봤을 때는 둘 다 정상(위 한 줄, 중간 두 줄)으로 나와서 "텍스처 매핑엔 문제없다"고 결론지었었음. **하지만 사용자가 스크린샷을 다시 보여주며 재지적** — 실제로 같은 코너의 두 면이 다르게 나오는 게 맞았음.

**진짜 원인**: `GameObject.CreatePrimitive(PrimitiveType.Cube)`가 만드는 Unity 기본 큐브 메시의 UV를 `execute_code`로 직접 덤프해서 확인 — 큐브의 4개 옆면(+Z, -Z, +X, -X) 중 **`-Z` 방향을 향한 면만 V(세로) 텍스처 좌표가 다른 3개 면과 반대로 뒤집혀 있음**(+Z/+X/-X는 전부 "V=0이 바닥, V=1이 위"인데 -Z만 "V=1이 바닥, V=0이 위"). 벽은 `LevelBuilder.BuildFloorWallsCeiling()`에서 셀마다 회전 없이 큐브를 그대로 생성하므로, 미로 안에서 그 큐브의 어느 면이 마침 복도 쪽(보이는 쪽)으로 향하느냐에 따라 -Z 방향을 보는 벽만 줄무늬가 상하 반전되어 보였던 것 — 단색이었을 때는 안 보이다가, 위/중간이 다른 비대칭 줄무늬 텍스처를 넣고 나서야 드러난 문제.
- **해결**: `LevelBuilder.cs`에 `GetWallCubeMesh()` 추가 — 기본 큐브 메시를 한 번 복제해서 `normal == (0,0,-1)`인 정점들만 V를 `1-v`로 뒤집은 보정 메시를 만들고(첫 호출 때 한 번 캐싱), 모든 벽 큐브 생성 시 `MeshFilter.sharedMesh`로 이 보정 메시를 사용하도록 변경. 코너에서 두 벽의 줄무늬가 같은 높이에서 정확히 맞물리는 것 확인함(Play 모드, 실제 Main Camera로 확인).
- **교훈**: Unity 프리미티브(Cube 등)의 UV가 "당연히 모든 면에서 일관될 것"이라고 가정하면 안 됨 — 특히 비대칭 텍스처(예: 위/아래가 다른 패턴)를 여러 방향으로 반복 배치할 때만 이런 결함이 드러나므로, 대칭 패턴이나 단색으로 테스트할 때는 절대 안 보임. 이번처럼 "제가 정면 두 곳을 각각 따로 확인해서 정상이었다"는 것도 함정이었음 — 문제는 두 면이 "따로" 볼 때가 아니라 "같은 코너에서 나란히" 볼 때만 드러나는 상대적 불일치였으므로, 개별 검증이 아니라 실제 문제가 재현된 그 시점의 뷰(코너)를 그대로 재현해서 확인해야 했음.

## ✅ 최근 완료: 벽 줄무늬 텍스처 두께/위치 조정 + 천장유령 낙하 즉사 버그 수정 (2026-08-24, 같은 세션 후속)

**벽 줄무늬 조정**: 사용자 요청대로 `Assets/Textures/VarcoNeon/WallStripe.png`를 두 차례 더 프로시저럴로 재생성 — ① 선 두께를 core 4px→12px로 3배 두껍게, ② 아래쪽에 선 하나 추가(중간 2줄 + 아래 1줄), ③ 위/아래 선을 각각 천장/바닥 경계에 완전히 붙임(top/bottom 프레임 0%/100% 지점). 벽은 텍스처가 세로로 딱 1번만 매핑되고 반복(타일링)되지 않으므로 가장자리 seam 걱정 없이 그냥 0%/100%에 선을 둬도 안전함.

**천장유령한테 걸리면 무조건 죽는 문제**: 사용자가 "파훼(대응)할 방법이 없다"고 지적. 원인 조사 — `CeilingGhost.LandAndBecomeGhost()`가 유령을 **플레이어와 정확히 같은 위치**(`dropEndPos = player.position`)에 착지시키고 그 즉시 `Ghost` 컴포넌트를 활성화하는데, 그 다음 프레임(약 16ms 후)에 바로 `CheckPlayerContact()`가 돌면서 거리 0 ≤ `catchRadius`(0.9)라서 **반응할 시간이 물리적으로 0인 상태로 즉시 잡힘** — 실력이나 타이밍과 무관하게 100% 사망하는 구조였음.
- **해결**: `Ghost.cs`에 `catchGraceDuration`(기본 0.4초) + 내부 타이머 추가. `Activate()`가 호출될 때(스테이지 시작 스폰이든 천장유령 착지든 전부 포함) 타이머를 채우고, 이 타이머가 남아있는 동안은 `CheckPlayerContact()`가 아예 판정을 건너뜀. 단, **유령의 이동 로직 자체는 그대로 작동** — 그레이스 타임 동안 아무것도 안 하고 서 있으면 유령이 계속 다가와서 시간이 끝나자마자 잡힘(무적 시간이 아니라 "반응할 시간"). `execute_code`로 직접 재현 검증: 유령을 플레이어와 정확히 같은 위치에 착지시킨 뒤 (a) 아무것도 안 하면 → 그레이스 종료 후 결국 잡힘(의도대로), (b) 착지 즉시 플레이어를 2.5유닛 밀어내면(스프린트 반응 흉내) → 그레이스가 끝나도 그 순간엔 살아있음(`dist=2.66 > catchRadius`, `state=Playing`) 확인.
- **교훈**: "붙잡힘 판정"을 캐릭터를 스폰/재배치하는 것과 같은 프레임(또는 바로 다음 프레임)에 계산하면, 위치가 이미 겹쳐 있는 스폰/착지 케이스에서 플레이어가 반응할 시간 자체가 존재하지 않는 구조적 즉사가 생김 — 이런 "붙었다가 시작하는" 스폰 패턴에는 항상 짧은 grace window를 넣어야 공정한 게임플레이가 됨.

## ✅ 최근 완료: 천장유령이 착지 후에도 계속 빙글빙글 도는 허리케인킥 모션 유지 (2026-08-24, 같은 세션 후속)

**요청**: 착지해서 땅에서 추격할 때도 낙하할 때처럼 계속 빙글빙글 도는 허리케인킥 모션을 유지하다가, 플레이어가 추적범위를 벗어나 몇 초 지나면 다시 천장으로 복귀하게 해달라는 요청. 후자(추적범위 벗어나면 몇 초 뒤 천장 복귀)는 사실 이전 세션에 이미 구현되어 있었음(`Ghost.cs`의 `fromCeiling`+`chaseMemoryDuration`+`ReturnToCeiling()` — 여기선 그대로 잘 동작하는지만 재검증) — 새로 만든 건 "착지 후에도 계속 회전" 부분.

**한 것**: `Ghost.cs`에 `groundSpinSpeed`(기본 480°/초) 필드 추가. `Update()`에서 `fromCeiling`이 true인 동안(=천장에서 떨어진 개체일 때만, 일반 유령은 영향 없음) 매 프레임 **비주얼 모델 자식 오브젝트만** 로컬 Y축으로 계속 회전시킴 — 루트(`transform`)는 그대로 이동 방향을 보도록 회전(`RotateTowards`)시키는 기존 로직을 유지하고, 그 위에 자식 모델만 추가로 도는 방식이라 서로 충돌 안 함(회전 대상이 다른 오브젝트). 착지 시(`CeilingGhost.LandAndBecomeGhost`)와 천장 복귀 시(`Ghost.ReturnToCeiling`) 양쪽에서 비주얼 모델의 로컬 회전을 `Quaternion.identity`로 리셋해서, 회전이 누적된 채로 다음 낙하나 크롤링 자세로 넘어가지 않도록 함.

**검증**: `execute_code`로 실제 착지시켜서 몇 초 뒤 비주얼 모델의 로컬 회전값이 실제로 계속 바뀌는 것 확인(0°→275° 등), 플레이어를 멀리(30유닛) 보내 추적범위 밖으로 내보낸 뒤 `chaseMemoryDuration`(3초) + 이동시간이 지나자 `CeilingGhost` 다시 활성화·`Ghost` 비활성화(=천장 복귀)되고 비주얼 모델 회전도 거의 0으로 리셋되는 것까지 확인함.

**후속 수정 (사용자가 스크린샷으로 "공중에서 움직인다" + "모델이 이상하게 보인다" + "회전 더 빠르게" 3가지 지적)**:
1. **원인 진단**: 라이브로 `SkinnedMeshRenderer.bounds`를 직접 찍어봄 — 지상 추격 중(Kick 애니메이션 재생 중) 발(mesh min.y)이 바닥보다 0.6유닛 넘게 떠 있고 머리(max.y)는 천장 바로 아래까지 닿아 있었음. 애니메이터를 꺼서 바인드 포즈로 확인해보니 모양은 훨씬 멀쩡해졌지만(현재 게임상 "이상하게 보임"의 정체가 Kick 애니메이션의 스키닝 변형이었음을 확인 — 예전에 Crawl 애니메이션에서 겪었던 것과 동일한 Mixamo 오토리깅 품질 문제, 이번엔 Kick에서 재발), 발은 여전히 땅에 안 닿아 있어서 위치 자체도 별도로 어긋나 있다는 게 드러남.
2. **위치 어긋남의 진짜 원인**: `LevelBuilder.SpawnCeilingGhosts()`가 스폰 시마다 `cg.groundHeight`를 일반 유령 공용 기준값(`GhostRestY`=1.3)으로 강제로 덮어쓰고 있어서, 프리팹의 `groundHeight` 필드를 고쳐도 무시됨 — 이 공용 기준값 자체는 다른 유령들과의 일관성을 위해 그대로 둬야 함. 대신 비주얼 모델(`visualModelInstance`)의 로컬 위치가 문제였는데, 이 값은 **천장에 매달린 자세용으로 옛날에 실측 보정된 값**이라 마음대로 옮기면 천장 순찰 자세가 깨짐.
3. **해결**: `CeilingGhost.cs`에 `groundModelDrop`(0.59, 실측값) 필드 추가 + `patrolModelLocalPosition`으로 원래(천장용) 로컬 위치를 `Start()`에서 캐싱. 착지해서 `Ghost`로 전환되는 순간(`LandAndBecomeGhost`)에만 비주얼 모델을 `patrolModelLocalPosition - (0, groundModelDrop, 0)`으로 내리고, 동시에 `Animator.Rebind()`로 깨끗한 바인드 포즈로 고정 후 `animator.enabled=false`(더 이상 Kick 애니메이션이 뼈대를 변형시키지 않게 정지) — 그 대신 `Ghost.cs`의 `groundSpinSpeed`(코드로 직접 도는 회전, 480→**900**으로 상향)가 "빙글빙글 도는 하이킥" 느낌을 전담. 천장으로 복귀할 때(`InitRising`)는 모델 위치와 애니메이터(`enabled=true`, Crawl 재생)를 전부 원래 상태로 복원.
4. **검증**: 착지 직후 `SkinnedMeshRenderer.bounds.min.y`가 거의 0(바닥에 정확히 붙음), `max.y`도 1.85 정도로 적정 높이로 줄어든 것 확인. 회전 속도 900 적용 확인, 천장 복귀 시 모델 로컬 위치·애니메이터가 원래 패트롤 상태로 정확히 복원되는 것까지 재확인.
- **교훈**: 같은 시각적 결함(Mixamo 오토리깅 스키닝 변형)이 애니메이션 클립을 바꿔도 재발할 수 있음 — "이 캐릭터의 리깅 품질 자체가 나쁘다"는 근본 원인을 알고 있었다면, 새 애니메이션(Kick)을 오래 지속시키는 용도로 쓰기 전에 미리 의심했어야 함. 또한 "공용 기준값(`groundHeight`/`GhostRestY`)을 프리팹 필드로 착각해서 고치려 한 것"도 함정 — 실제로 어디서 그 값이 최종 결정되는지(스폰 코드가 덮어쓰는지) 먼저 확인해야 헛수고를 안 함.

## ✅ 최근 완료: "엎드려서 도는" 문제 → 매 프레임 발 고정 방식으로 재수정 + 유령 정지 버그 조사 (2026-08-24, 같은 세션 후속)

**"엎드려서 도는데 킥 모션으로 돌게 해줘"**: 직전 항목에서 애니메이터를 바인드 포즈로 고정한 게 오히려 "그냥 엎드린 채 도는" 것처럼 보인다는 재지적. 확인해보니 이 크리처의 바인드 포즈 자체가 (원래 천장을 기는 용도라) 엎드린 자세였음 — 그래서 Kick 재생을 멈추면 자연스럽게 "엎드린 채 회전"으로 보였던 것.
- `execute_code`로 Kick 클립의 여러 시점(0.15~0.9 정규화 시간)을 직접 재생시켜 스크린샷으로 비교해봤지만, **애니메이션 어느 시점을 골라도 정도의 차이만 있을 뿐 다 비슷하게 변형되어 있었음**(깨끗한 프레임이 따로 없음) — 즉 "적당한 프레임 하나만 골라 얼리기"로는 해결 불가.
- **최종 해결**: 바인드 포즈 고정을 포기하고 **Kick 애니메이션을 다시 계속 재생시키되(사용자가 원한 실제 "킥 모션"), 매 프레임 `SkinnedMeshRenderer.bounds.min.y`(발 끝 높이)를 직접 측정해서 바닥(y=0)에 오도록 모델을 위아래로 보정**하는 방식으로 전환(`Ghost.cs` `groundFootTargetY`+`fromCeilingModelRenderer` 캐시). 애니메이션이 프레임마다 다르게 변형돼도(정적인 오프셋 하나로는 대응 불가) 그때그때 실측해서 맞추니 항상 발이 바닥에 붙어있음. 대신 `CeilingGhost.LandAndBecomeGhost()`에 있던 애니메이터 고정(Rebind+disable) 코드와 `groundModelDrop` 고정 오프셋 필드는 제거.
- **검증**: 착지 직후 `smr.bounds.min.y`가 0.22 → 0.013(거의 0)로 한두 프레임 만에 수렴하는 것 확인, 여러 시점 스크린샷으로 실제 킥 동작을 하며 바닥에 붙어있는 것 확인.
- **교훈**: "애니메이션 프레임을 하나 골라 얼리는" 접근은 "그 클립에 깨끗한 프레임이 존재한다"는 전제가 있어야 성립하는데, 리깅 자체가 나쁘면 그 전제가 틀릴 수 있음 — 이럴 땐 정적인 보정값 대신 **매 프레임 실측(dynamic anchoring)**으로 가는 게 더 근본적인 해법(예전 "바인드 포즈 기준 앵커링 vs 실제 재생 중 포즈 기준 앵커링" 교훈의 연장선 — 이번엔 "실제 재생 중 포즈"가 프레임마다 계속 바뀌므로 한 번 재는 것조차 부족하고 매 프레임 재야 함).

**"유령이 겹치면 멈추는 버그 / 추적 안 할 때 가만히 있는 버그 있어?" 질문 조사**: 코드 검토 + `execute_code`로 직접 재현 시도.
- **방황(추적 아닐 때) 테스트**: 플레이어를 맵 밖 멀리 치워서 유령 5마리 전부 방황 상태로 만들고 16초간 관찰 — 전부 여러 칸을 이동, 정지 없음.
- **겹침 테스트**: 두 유령을 정확히 같은 좌표로 겹쳐놓고 관찰 — 방황 중에도, 실제 추격 중(플레이어 8유닛 거리, 둘 다 추적)에도 몇 초 안에 서로 반대 방향으로 밀려나며 정상적으로 계속 이동함(멈추지 않음).
- **한 번 "재현된 것처럼 보인 사례"의 정체**: 첫 겹침 테스트에서 두 유령이 좌표 그대로 멈춰있는 걸 봤는데, 확인해보니 `GameManager.State`가 이미 `Lost`(플레이어가 어딘가에서 죽어서 게임 종료)였음 — 게임이 끝나면 모든 유령의 `Update()`가 의도적으로 멈추는 게 정상 동작이라, 이게 "겹쳐서 멈춘 것"처럼 오인되기 쉬움. 실제로 상태를 `Playing`으로 유지한 채 재시도하니 재현 안 됨.
- **결론**: 코드상 겹침/방황 자체가 원인이 되는 정지 버그는 이번 조사에서 발견 못 함. 사용자가 겪은 증상이 혹시 "그 순간 이미 플레이어가 다른 유령에게 잡혀서 게임이 끝나 있었는데 화면 전환/텍스트를 못 보고 유령만 봐서 멈춘 걸로 보인 것"인지 확인 필요 — 아니라면 재현 조건(스테이지, 유령 수, 정확히 어떤 상황이었는지)을 더 구체적으로 알려주면 재조사 가능.

## ✅ 최근 완료: 벽을 투과하는 신규 유령 "Phantom Ghost" 추가 (2026-08-24, 같은 세션 후속)

**요청**: 사용자가 바르코 3D 브릿지로 새 모델 하나(`Assets/VARCO3DImports/`에 UUID 폴더명 `9fb2c3a9-...`로 들어와 있던 것)를 유니티에 넣어놨고, 이 유령의 능력은 "벽을 투과하면서 다니다가 플레이어를 발견하면 벽을 투과하면서 쫓아온다"로 정해서 구현 요청. 다른 유령들처럼 글로우 라이트도 넣고, 파일명도 알아보기 쉽게 바꿔달라고 함.

**한 것**:
1. **모델 확인 + 리네임**: 미리보기로 씬에 임시 인스턴스화해서 스크린샷으로 모양 확인 — 흰색/연회색의 클래식한 팩맨 유령(동그란 머리+지그재그 밑단+깜짝 놀란 표정)이었음. 폴더/파일명을 UUID에서 다른 VARCO 모델들과 같은 명명 규칙으로 `Assets/VARCO3DImports/Phantom Ghost/Phantom Ghost.usdz`로 리네임(에셋 GUID는 그대로 유지되어 참조 깨짐 없음, 콘솔 에러 없음 확인).
   - **겪은 실수**: `manage_asset(rename)`이 폴더 안에서 이름만 바꾸는 게 아니라 실제로는 `Assets/` 루트로 끌어올리면서 리네임하는 버그가 있었음(성공 메시지도 없이 "실패"로 리포트됐지만 실제로는 파일이 이동해 있었음) — 매 단계마다 `find`로 실제 파일시스템 위치를 확인해가며 `Assets/VARCO3DImports/Phantom Ghost/` 폴더를 새로 만들고 `move`로 다시 그 안에 넣어서 정리함. **교훈**: 이 프로젝트의 UnityMCP `manage_asset`의 rename/move는 보고된 성공/실패와 실제 결과가 다를 수 있으므로, 자산 이동/리네임 후에는 항상 실제 경로를 별도로 재확인할 것.
2. **`PhantomGhost.cs` 신규 작성**: 기존 `Ghost.cs`는 이동 로직 전체가 `MazeGrid`의 walkable-cell 그래프 기반 경로탐색(`FindPath`)으로 짜여 있어서, "벽 무시"를 그 안에 특수 케이스로 끼워 넣기보다 완전히 별도의 단순한 컴포넌트로 분리하는 게 안전하다고 판단해서 새로 작성:
   - **방황(순찰)**: 목적지 셀 없이 그냥 월드 스페이스에서 임의의 방향으로 일정 시간(`wanderRedirectInterval`, 기본 2.5초)마다 새 방향을 뽑아 직진 — 그리드/경로탐색을 전혀 사용하지 않음.
   - **추적**: `Ghost.cs`와 동일한 시야 판정(`visionRange=10`, 거리 기반, 레이캐스트 없음 — 벽이 있어도 "보인다"는 점도 기존 유령과 동일)과 기억 시간(`chaseMemoryDuration=3초`)을 그대로 재사용하되, 목표 셀로 경로를 찾는 대신 **플레이어 방향으로 매 프레임 직선 이동**만 함 — 벽이 있든 없든 그냥 뚫고 지나감.
   - **파워모드 중 도망/포획**: `Ghost.cs`와 동일하게 파워펠릿 중엔 플레이어 반대 방향으로 직선 도망, 잡히면 랜덤 스폰 지점으로 텔레포트(캐치 로직/그레이스 타임 0.4초까지 그대로 대응).
   - **맵 밖으로 안 나가게**: 벽 콜라이더를 아예 안 보므로 미로 바깥 경계는 별도로 `minBounds`/`maxBounds`(월드 사각형, 스테이지마다 `LevelBuilder.SpawnPhantomGhosts`가 그때그때 맵 크기에 맞춰 계산해서 넣어줌)에 닿으면 공처럼 반사(반사 방향으로 `moveDir` 반전)하도록 처리 — 내부 벽은 다 뚫고 다니지만 미로 전체의 바깥 테두리만큼은 벗어나지 않음.
3. **글로우 라이트**: 다른 유령들과 동일한 방식(Point Light, `shadows=None`, 모델 자식에 배치)으로 추가. 색은 모델이 흰색 계열이라 은은한 하늘색(`RGB 0.75, 0.9, 1.0`)으로 정해서 "유령스러운/투명한" 느낌을 냄. 밝기/도달거리는 일반 유령(Ghost.prefab)과 동일한 값(intensity=18, range=5.5)을 그대로 맞춰서("다른 유령들처럼") 통일감을 줌.
4. **프리팹 구성**: `Assets/Prefabs/PhantomGhost.prefab` 신규 생성 — 루트에 `PhantomGhost` 컴포넌트 + `CapsuleCollider`(Ghost.prefab과 동일 크기, `isTrigger=true`, 실제 충돌 판정에는 안 쓰이고 다른 도구들이 유령을 찾을 때 쓰는 용도로만 일관성 유지), 자식 `Model`(리네임된 usdz, `Ghost.prefab`의 `NormalModel_0`와 동일한 로컬 위치/스케일/회전 규칙 재사용) 밑에 `GlowLight`.
   - **겪은 실수**: `Model`이라는 이름의 자식을 만들고 `by_name`으로 위치를 수정했는데, 씬에 이미 `Player.prefab`의 `Body/Model`(플레이어 얼굴 모델)이라는 동명의 오브젝트가 있어서 **엉뚱하게 플레이어 모델의 로컬 위치를 건드려버림** — 바로 알아채고 `Player.prefab`에서 원래값(`localPos (0,-1,0)`, `scale (1,1,1)`, `rot (0,0,0)`)을 조회해서 복원한 뒤, 이후로는 반드시 그 오브젝트의 실제 `instanceID`(음수든 양수든)로 지정해서 재시도함. **교훈**: 이 씬은 이미 여러 프리팹이 인스턴스화되어 있어서 "Model", "GlowLight" 같은 흔한 이름은 여러 오브젝트에 겹칠 수 있음 — 새로 만든 오브젝트를 이름으로 다시 찾아 수정하지 말고 생성 시 받은 `instanceID`를 계속 들고 다닐 것.
5. **`LevelBuilder.cs` 연동**: `phantomGhostPrefab` 필드 + `basePhantomGhostCount`(기본 1, 3스테이지마다 +1 — 벽을 아예 무시하는 능력이 다른 특수 유령(천장유령)보다 훨씬 위협적이라고 판단해서 증가 속도를 더 느리게 잡음) 추가, `BuildStage()`에 `SpawnPhantomGhosts()` 호출 추가. 스폰 위치는 천장유령과 마찬가지로 `ghostSpawnCells`(플레이어 스폰지점 기준 거리 분산 배치)를 재사용하되 리스트 앞쪽부터 사용(천장유령은 뒤쪽부터 사용 — 둘 다 소수 개체라 겹칠 확률을 낮추는 정도의 가벼운 조치). 씬의 `GameController`(`LevelBuilder` 컴포넌트)에 `phantomGhostPrefab`을 새 프리팹으로 연결하고 씬 저장.
6. **검증(Play 모드, `execute_code`로 직접 조작)**:
   - 기본 스폰: 스테이지 1에서 정확히 1마리 스폰됨, 초기 랜덤 방황 확인.
   - **벽 투과 확인(핵심)**: 통로 하나(양쪽이 열린 셀이고 가운데가 벽인 3연속 셀)를 찾아서 플레이어와 팬텀을 그 벽을 사이에 두고 정반대편에 배치(거리 8, 시야범위 10 안). 몇 초 후 팬텀의 z좌표는 그대로, x좌표만 벽 셀의 중심을 그대로 관통해서 플레이어 쪽으로 줄어드는 것을 확인 — 실제로 벽을 뚫고 직진해서 플레이어에게 접촉, `GameManager.State`가 `Lost`로 바뀌는 것까지 확인(다른 일반 유령이 먼저 잡는 걸 막기 위해 테스트 중엔 `Ghost`/`CeilingGhost` 컴포넌트를 전부 `enabled=false`로 꺼서 격리함).
   - **파워모드 도망 확인**: 같은 위치에서 파워모드를 켜니 플레이어 반대 방향(x가 계속 증가)으로 직선으로 도망가는 것 확인.
   - 콘솔 에러/경고 없음.

**⚠️ 아직 확인 필요**:
- 스폰 빈도(스테이지1=1마리, 3스테이지마다 +1)와 시야범위(10)/기억시간(3초)이 실제 플레이에서 밸런스상 적절한지 — 벽을 무시하는 만큼 다른 유령보다 체감 위협이 훨씬 클 수 있어서, 너무 자주 나온다 싶으면 이 증가 주기를 더 늘리거나 `visionRange`를 낮추는 것부터 시도할 것.
- 글로우 라이트 색(하늘색)/밝기가 실제 어두운 복도에서 참고 이미지 톤과 잘 어울리는지 정지 화면으로만 확인 — 오래 플레이하면서 느낌 재확인 필요.
- 방황 중 방향 전환 주기(`wanderRedirectInterval=2.5초`)가 "아직 못 봤을 때"의 움직임으로 자연스러운지(너무 뻣뻣하거나 너무 산만하지 않은지) 실제 플레이로 확인 필요.
- 모델이 벽을 그대로 뚫고 다니는 시각적 느낌(반투명 효과 등 없이 그냥 통과) 자체가 사용자가 원한 그림인지 — 지금은 순수하게 이동 로직만 다르고 셰이더/투명도는 다른 유령과 동일함.

## ✅ 최근 완료: 시작화면(메인 메뉴) 신규 제작 (2026-08-24, 같은 세션 후속)

**요청**: 사용자가 손그림 와이어프레임(제목 "3D-PACMAN" + Play 버튼 + How To Play 버튼, 배경엔 팩맨과 유령이 쫓고 쫓기는 장면, 펠릿 몇 개)과 "GLOSS" 크롬/메탈릭 텍스트 이펙트 참고 이미지를 주고 시작화면 UI 제작 요청. 조건: 제목은 메탈릭 폰트로, 배경은 기존 맵/모델 재사용해서 추격 느낌, Play 누르면 게임 시작, How To Play엔 조작법+목표("주어진 펠릿 다 먹기")+마지막에 영어로 "Good luck!".

**작업 전 먼저 한 것**: 백업을 위해 그동안 커밋 안 돼 있던 이전 세션분(VARCO 텍스처/글로우 마무리 + PhantomGhost 추가)을 먼저 커밋 + `git push origin main`으로 GitHub에 반영(커밋 `451c37f`).

**한 것**:
1. **신규 씬 `Assets/Scenes/MainMenu.unity`** 생성, Build Settings의 씬 목록을 정리(기존에 존재하지도 않는 `SampleScene.unity`가 스테일 상태로 남아있었음 — 프로젝트 폴더/씬 이름을 예전에 바꾸면서 생긴 잔재로 추정) → `[0]=MainMenu, [1]=Stage1`로 재설정. `MainMenu`가 이제 진입 씬, Play 버튼이 `Stage1`을 로드.
2. **배경 "추격 디오라마"** (`MainMenuBackground.cs` 신규): 실제 게임에서 쓰는 `LevelBuilder`의 벽/천장/바닥 네온 텍스처(WallStripe/WallNeon/FloorHex)와 같은 방식(베이스맵+이미시브 동시 적용)으로 짧은 직선 복도 하나를 코드로 생성하고, 그 안에 **실제** `Player.prefab`/`Ghost.prefab` 인스턴스를 배치. 플레이어 쪽은 조작 컴포넌트(`FirstPersonController`, `CharacterController`)를 비활성화해서 순수 장식용으로만 사용(입력에 반응 안 함). 유령 쪽은 `Ghost.cs`의 `Update()`가 씬에 `GameManager`가 없으면 이미 자동으로 아무 것도 안 하게 되어 있어서(가드 조건, `Ghost.cs:207`) 손 댈 필요 없이 그대로 둠 — 이 스크립트가 둘의 위치만 매 프레임 직접 제어.
   - 정지된 스냅샷이 아니라 "끝없이 쫓고 쫓기는" 느낌을 주려고, 사인파 하나로 공유되는 진행 위치(앞뒤로 왕복)를 계산해서 유령은 늘 플레이어보다 일정 거리(`chaseGap`)만큼 뒤처지게, 각자 고정된 좌우 레인(`playerLane`/`ghostLane`)+작은 흔들림을 더해 카메라 각도상 둘이 겹쳐 보이지 않게 함, 약간의 상하 바운스(`bobHeight`)로 "뛰는" 느낌 추가.
   - **겪은 문제**: 처음엔 카메라를 복도 입구 바깥쪽(측면)에 두려고 했는데, 복도가 완전히 막힌 터널이라 벽에 가려 안이 하나도 안 보였음 → 카메라를 복도 **안쪽**(플레이어/유령이 다니는 통로 범위 안)의 시작 지점 근처에 두고 안쪽을 향해 보게 바꿈. 또 처음엔 카메라가 거의 정면(1점 투시)이라 두 캐릭터가 화면상 완전히 겹쳐 보였음(전후 거리 차이가 화면에서는 수직 위치 차이로만 나타남) → 위에 적은 좌우 레인 오프셋을 추가해서 해결.
3. **조명/블룸**: 새 씬에도 Directional Light(intensity 1) + `Assets/Settings/SampleSceneProfile.asset`을 재사용하는 Global Volume(같은 Bloom 세팅) + `RenderSettings`를 `Stage1`과 동일한 값(Flat ambient (0.18,0.2,0.26), reflection intensity 0.15)으로 맞춰서 실제 게임 화면과 톤이 어긋나지 않게 함.
4. **제목 "3D-PACMAN" 크롬/메탈릭 텍스트**: 이 프로젝트엔 TextMeshPro가 아예 설치되어 있지 않아서(패키지 매니페스트/Assets 확인함), 새 패키지를 추가하는 대신 유니티 기본 UI(`UnityEngine.UI.Text`)에 **`Outline` 1개 + `Shadow` 2개를 같은 오브젝트에 겹쳐서** 베벨(입체 금속) 느낌을 만드는 방식을 씀 — 어두운 아웃라인(테두리 선명하게), 어두운 그림자(오른쪽 아래, 두께감), 밝은 그림자(왼쪽 위, 하이라이트 엣지) 3중 레이어 조합. 참고 이미지의 "GLOSS" 수준의 진짜 크롬 반사까진 아니지만, 커스텀 셰이더/이미지 생성 없이도 은색 입체 금속 글자처럼 보임(스크린샷으로 확인).
5. **Play / How To Play 버튼**: `UnityEngine.UI.Button` + `EventSystem`(프로젝트가 새 Input System 전용이라 `InputSystemUIInputModule` 사용, 구버전 `StandaloneInputModule`은 입력을 못 받음 — `ProjectSettings.asset`의 `activeInputHandler: 1` 확인함) + `MainMenuUI.cs` 신규 스크립트. Play는 `SceneManager.LoadScene("Stage1")`, How To Play는 메인 패널을 숨기고 안내 패널을 보여주는 토글(Back 버튼으로 복귀). 두 버튼 다 `UnityEditor.Events.UnityEventTools.AddPersistentListener`로 씬에 영구 저장되는 방식으로 연결(런타임에만 붙는 `AddListener`가 아님).
6. **How To Play 내용(영어)**: 조작법(WASD/마우스/Shift 스프린트/F 3인칭 전환/Esc 커서), 목표("Eat all the pellets scattered around the maze to clear the stage" — 실제로 `GameManager.totalPellets`가 일반 흰 펠릿 개수만 세는 것과 일치하게 문구를 맞춤), 파워/스태미나 펠릿 설명, 마지막 줄 "Good luck!"으로 마무리.
   - **겪은 문제**: 처음 크기(900x560, 폰트 28)로는 텍스트가 패널 위/아래로 넘쳐서 제목과 마지막 줄("Good luck!")이 화면 밖으로 잘림 → 고정 크기 대신 패널에 꽉 채우는 스트레치 앵커(상하좌우 여백만 지정) + `verticalOverflow=Overflow` + 폰트 24로 변경해서 해상도에 안정적으로 다 들어가도록 수정, Play 모드에서 실제로 끝줄까지 다 보이는지 스크린샷으로 확인함.
7. **검증(Play 모드)**: How To Play 버튼을 코드로 직접 `onClick.Invoke()`해서 패널 전환 확인, Play 버튼도 같은 방식으로 눌러서 실제로 `Stage1`이 로드되고 미로/스태미나 바/펠릿이 정상적으로 뜨는 것까지 확인(빌드가 아니라 에디터 Play 모드 기준 확인이며, 실제 빌드에서의 해상도별 UI 스케일링은 아직 확인 못 함). 콘솔 에러 없음.

**⚠️ 아직 확인 필요**:
- 실제 빌드(다양한 해상도/화면비)에서 제목 크롬 텍스트와 How To Play 텍스트가 깨지지 않는지 — 지금은 에디터 Game 뷰 스크린샷 몇 개로만 확인함.
- 배경 추격 디오라마의 카메라 구도/캐릭터 크기가 사용자가 그린 와이어프레임의 느낌과 맞는지 — 완전히 같은 구도는 아니고(와이어프레임은 좀 더 정측면 느낌), 복도가 막힌 터널이라 카메라를 밖에 못 둬서 안에서 입구 쪽을 보는 구도로 타협함.
- 제목 크롬 효과가 참고 이미지("GLOSS")만큼 진짜 크롬 반사처럼 보이진 않음 — 더 강한 금속 느낌을 원하면 TextMeshPro 패키지를 새로 설치해서 그래디언트/글로우 머티리얼을 쓰는 쪽으로 업그레이드 가능(지금은 패키지 추가 없이 기본 UI로만 구현).
- 이 작업은 아직 커밋 안 함(사용자가 검토 후 요청하면 커밋할 것) — 위 VARCO/PhantomGhost 커밋(`451c37f`)까지만 GitHub에 올라가 있음.

## ✅ 최근 완료: 메인 메뉴 배경을 "쫓고-역추격" 스토리 루프로 재구성 + 쿼터뷰 전환 (2026-08-24, 같은 세션 후속)

**요청**: 에디터 스크린샷으로 확인한 뒤 3가지 피드백 — ① "Good luck!" 문구가 BACK 버튼에 가려 안 보임, ② 배경 복도의 천장을 없애고 쿼터뷰(위에서 대각선으로 내려다보는 앵글)로 바꿔줄 것, ③ 지금은 유령이 팩맨을 계속 쫓기만 하는데, 팩맨이 맵 끝의 노란 파워펠릿을 먹으면 유령이 겁쟁이(겁먹은) 유령으로 바뀌어 역으로 팩맨한테 쫓기고, 맵 반대쪽 끝에 닿으면 다시 원래 유령으로 돌아와 팩맨을 쫓는 게 반복되는 연출을 넣어달라는 요청.

**한 것**:
1. **"Good luck!" 안 보임**: `InstructionsText`의 아래쪽 여백(`offsetMin.y`)을 130→175로 늘리고 `BackButton` 위치를 살짝 내림 — 마지막 줄과 버튼 사이 간격 확보, Play 모드 스크린샷으로 이제 안 겹치는 것 확인.
2. **천장 제거 + 쿼터뷰**: `MainMenuBackground.cs`에 `includeCeiling`(기본 `false`) 필드를 추가해 천장 큐브 생성 자체를 건너뛰게 하고, `Main Camera`를 복도 대각선 위쪽(`(9,11,3)`에서 복도 중앙 `(0,0.5,10)`을 내려다보는 각도)로 재배치 — 전형적인 쿼터뷰(등각투영에 가까운 대각선 부감) 느낌으로 복도 전체와 두 캐릭터가 한눈에 들어오게 함.
3. **"쫓고 → 역추격" 스토리 루프** (`MainMenuBackground.cs` 전면 재작성): 기존엔 사인파 하나로 둘이 그냥 같이 왕복하기만 했는데, 이번엔 명시적인 상태 하나(`ghostIsChasing`)로 구간 끝에서 벌어지는 사건을 직접 트리거하는 방식으로 바꿈.
   - 복도의 `pathMin`~`pathMax` 구간을 "리더"(현재 맨 앞에서 이끄는 쪽) 위치 하나가 왕복하고, 그 리더를 기준으로 진행 방향 반대쪽에 `chaseGap`만큼 떨어진 위치가 "추격자" 자리가 됨.
   - `ghostIsChasing=true`(정상 추적) 구간에선 팩맨=리더(도망), 유령=추격자, 유령은 평소 모습. 리더가 `pathMax`(노란 펠릿 위치)에 닿으면: 펠릿을 숨기고(먹은 것으로 처리), 유령을 `Ghost.scaredModelInstance`(파워모드 중 쓰는 겁먹은 모습, `Ghost.prefab`에 이미 있던 것 재사용)로 바꾸고, `ghostIsChasing=false`로 전환.
   - `ghostIsChasing=false`(역추격) 구간에선 유령=리더(도망, 겁먹은 모습), 팩맨=추격자. 리더가 `pathMin`(반대쪽 끝)에 닿으면 유령을 다시 평소 모습으로 되돌리고 펠릿을 다시 보이게 하고 `ghostIsChasing=true`로 복귀 — 그대로 다음 바퀴 반복.
   - 유령의 모습 전환은 `GameManager.PowerModeActive`를 읽는 `Ghost.UpdateVisual()`을 안 쓰고(이 씬엔 `GameManager`가 없음), `Ghost.normalModelInstances`/`scaredModelInstance`를 이 스크립트가 직접 `SetActive`로 켜고 끄는 방식으로 구현.
   - 노란 파워펠릿은 실제 `PowerPellet.cs`(충돌 판정이 필요 없어서) 대신 회전+펄스만 있는 장식용 구를 직접 생성해서 씀 — `pathMax` 위치에 고정, 먹힌 구간(역추격 중)엔 숨겨짐.
4. **검증(Play 모드)**: `execute_code`로 내부 상태(`ghostIsChasing`, 유령의 `scaredModelInstance.activeSelf`, 펠릿의 `activeSelf`)를 여러 시점에 찍어서 한 바퀴 전체 확인 — 정상 추적 중(펠릿 보임, 평소 모습) → `pathMax` 도달 순간(펠릿 사라짐, 겁먹은 모습 켜짐, 방향 반전) → 역추격 중(팩맨이 파란 겁먹은 유령을 뒤쫓는 모습을 근접 스크린샷으로 직접 확인) → `pathMin` 도달 시 원래대로 복귀하고 다음 바퀴가 실제로 다시 도는 것까지 확인함. 콘솔 에러 없음.

**⚠️ 아직 확인 필요**:
- 쿼터뷰 카메라 각도/거리, 추격 루프 속도(`leaderSpeed=2.6`)·구간 길이(`pathMin=3`~`pathMax=17`)는 임의로 고른 값 — 실제로 메뉴에 오래 떠 있을 때 루프가 너무 빠르거나 느리게/반복적으로 느껴지는지 확인 필요.
- 역추격 전환 순간 추격자가 `chaseGap`만큼 `pathMax`/`pathMin`을 살짝 넘어가는 것을 허용함(자연스러운 "따라잡는 순간" 관성처럼 보여서 의도적으로 안 고쳤음) — 눈에 거슬리면 `backZ`를 `pathMin`/`pathMax`로 클램프하는 것부터 시도.
- 이 작업도 아직 커밋 안 함 — 이전과 마찬가지로 사용자가 검토 후 요청하면 커밋할 것.

**후속 (사용자가 "배경 생성되게 하지 말아봐, 내가 직접 수정할게" 요청)**: `MainMenuBackground.cs`에 `autoGenerate`(기본 `false`) 필드를 추가하고 `Awake()`/`Update()` 맨 앞에서 이 값이 꺼져 있으면 그냥 리턴하도록 가드를 걺 — 씬의 `Background` 오브젝트도 `autoGenerate=false`로 설정. 이제 Play를 눌러도 복도/팩맨/유령/펠릿이 코드로 자동 생성되지 않고, 메뉴 UI(제목+Play/How To Play 버튼)만 뜨는 빈 배경 상태로 확인함(스크린샷으로 검증). 사용자가 이제부터 배경을 에디터에서 직접 손으로 구성할 계획 — 코드/컴포넌트는 지우지 않고 그대로 남겨둠(나중에 `autoGenerate`를 다시 켜면 예전 프로시저럴 배경으로 되돌릴 수 있음).

**바로 다음에 "다시 롤백해봐" 요청** — 위 `autoGenerate=false` 변경을 취소하고 `Background` 오브젝트의 `autoGenerate`를 다시 `true`로 되돌림(코드는 그대로, 씬의 값만 원복). Play 모드에서 예전처럼 추격 배경이 다시 생성되는 것 확인. **현재 최종 상태 = `autoGenerate: true`(자동 생성 켜짐)** — 다음 세션에서 이어서 확인할 것.

**후속 (사용자가 에디터 스크린샷 보고 3가지 재요청)**: ① 팩맨/유령이 PLAY 버튼에 가려 잘 안 보임 ② 복도 하나만 있고 나머지 배경이 빈 회색 공간이라 허전함, 미로로 꽉 채워달라 ③ 유령이 쫓다가 역추격으로 바뀌는 전환 순간에 위치가 툭 끊기듯 점프하는 게 보임 → 이 세 개를 한 번에 손봄:
1. **빈 공간 → 실제 미로로**: `MainMenuBackground.cs`를 통짜 복도 하나 생성하던 것에서 `LevelBuilder.BuildGrid()`와 같은 재귀 백트래커 알고리즘을 그대로 self-contained로 옮겨와(`roomsX`/`roomsZ`, 기본 3x5개 방) 작은 미로 전체를 생성하도록 재작성. 다만 추격 애니메이션은 여전히 "곧게 뻗은 한 줄"이 필요해서, 미로를 다 만든 뒤 `chaseRoomColumn`(기본: 가운데 열)에 해당하는 열 전체의 벽을 강제로 뚫어서(`ClearChaseLaneColumn()`) 하나의 완전히 뚫린 세로 통로를 보장 — 그 통로에서만 기존 추격 로직이 돌고, 나머지는 진짜 미로처럼 막혀 있어서 배경이 훨씬 꽉 차 보임.
2. **캐릭터가 버튼에 가려짐**: 근본적으로 캐릭터가 화면 어디를 지나갈지는 매 순간 달라지므로, 버튼을 화면 하단에 딱 붙이는 쪽으로(`PlayButton`/`HowToPlayButton`을 중앙 배치 대신 하단 앵커+도킹) 변경해서 미로/추격 장면이 있는 위/중앙 영역을 버튼이 침범하지 않게 함.
3. **전환 순간 점프**: 원인 파악 — 기존 코드는 "리더"(맨 앞) 위치 하나에서 `추격자 = 리더 - 진행방향*chaseGap`로 항상 고정된 간격(3.2)을 유지했는데, 역할이 바뀌는 순간(`pathMax`/`pathMin` 도달) "누가 리더냐"만 바뀌고 정작 두 캐릭터의 실제 좌표는 여전히 `chaseGap`만큼 떨어져 있는 서로 다른 위치라, 역할이 바뀌자마자 각자 좌표가 `chaseGap`만큼 순간이동하는 것처럼 보였던 것. **해결**: 간격(`chaseGap`)을 고정값이 아니라 리더 위치에 따라 달라지는 값으로 바꿔서(`GapAt()`), `pathMin`/`pathMax` 양쪽 끝에 가까워질수록(`gapEaseDistance` 범위 안에서) 간격이 서서히 0으로 줄어들게 함 — 그래서 정확히 전환되는 그 순간엔 둘의 좌표가 이미 완전히 같아져 있어서(간격=0), "누가 앞이고 누가 뒤냐"가 바뀌어도 좌표 자체는 안 튐. `execute_code`로 전환 전후 좌표를 찍어서 양쪽 끝 근처에서 간격이 실제로 0에 가깝게 줄어드는 것 확인.
4. 위 변경에 맞춰 카메라도 새 미로 크기(대략 X 0~24, Z 0~40)에 맞게 더 멀리/높게 재배치. 콘솔 에러 없음, Play 모드 스크린샷으로 미로가 꽉 찬 배경/버튼과 안 겹치는 캐릭터 확인.

**⚠️ 아직 확인 필요**: 새 미로 크기(3x5방)·카메라 거리·`chaseRoomColumn`(가운데 열 고정)이 매번 랜덤 생성되는 미로 모양과 잘 어울리는지(가끔 미로 모양에 따라 통로 주변이 허전하거나 답답해 보일 수 있음) 실제로 여러 번 Play 해보며 확인 필요. 이 작업도 아직 커밋 안 함.

**바로 다음 재요청 3가지 — "버튼은 그대로 두고, 진짜 원인은 벽에 가려지는 것", "미로를 더 크게 하고 카메라를 당겨서 꽉 차게", "미로가 막혀 보임(dead-end 위주), 이어지게 해줘"**:
1. **버튼 위치 원복**: 방금 바닥에 도킹했던 `PlayButton`/`HowToPlayButton`을 원래 화면 중앙 위치로 되돌림(사용자가 "버튼은 놔둬"라고 명확히 함 — 안 보이던 진짜 원인은 버튼이 아니라 벽 자체의 시야 차단이었음).
2. **캐릭터가 벽에 가려지는 문제 + 미로를 크게/꽉 차게**: `MainMenuBackground.wallHeight` 기본값을 실제 게임과 같은 3.5에서 **2.2**로 낮춤(이 배경은 어차피 장식용이라 실제 게임 벽 높이를 맞출 이유가 없고, 낮을수록 이 각도에서 캐릭터를 가릴 일이 줄어듦). 미로 규모를 `roomsX=3→4`, `roomsZ=5→7`로 키우고, 카메라를 더 가깝고 더 위(고각)에서 내려보도록 재배치(`(20,24,10)`에서 `(20,0,26)`을 바라봄, 기존보다 훨씬 가파른 각도) — 화면을 미로가 꽉 채우면서도 벽이 캐릭터를 가리는 각도가 줄어듦.
3. **"막혀 보임" → 이어지게**: 원인 파악 — 재귀 백트래커는 기본적으로 스패닝 트리라(추가 루프가 거의 없으면) 거의 다 막다른 길이라 작은 규모에서는 "미로"보다 "막힌 칸막이"처럼 보임. 기존엔 방과 방 사이에 뚫을 수 있는 벽 중 극히 일부(1/8)만 추가로 뚫었는데, 이번엔 뚫을 수 있는 후보를 전부 모아서 그중 `loopOpenRatio`(기본 0.6, 60%)만큼 추가로 뚫어 루프가 많은 진짜 미로처럼 만듦. 추가로 지도 바깥 테두리(원래 항상 완전히 막혀 있던 부분)에도 `boundaryOpenings`(기본 5)개의 구멍을 뚫어서, 안쪽이 아무리 열려 있어도 "사방이 막힌 상자"처럼 보이던 문제도 같이 해결.
4. Play 모드 스크린샷으로 최종 확인: 미로가 화면을 꽉 채우고, 통로들이 서로 이어져서 진짜 미로처럼 보이고, 캐릭터(빨간 유령+노란 펠릿)가 벽에 가려지지 않고 잘 보이는 것 확인. 버튼은 원래 위치(화면 중앙)로 복원됨. 콘솔 에러 없음.

**후속 ("아오 답답해, 씬에서 내가 바로 수정할 수 있게 해줘, 카메라만 옮기면 될 것 같은데")**: 매번 값을 말로 불러주고 Play 모드로 왔다갔다 확인하는 방식이 답답하다는 피드백 — `MainMenuBackground.cs`에 `[ContextMenu("Generate Now (Editor Preview)")]`가 붙은 `GenerateInEditor()`를 추가함(LevelBuilder의 기존 `GenerateMazeInEditor()`와 동일한 패턴). 이제 **Play를 안 눌러도** `Background` 오브젝트의 컴포넌트 헤더 우클릭(또는 ⋮ 메뉴) → "Generate Now (Editor Preview)"만 누르면 미로+캐릭터+펠릿이 에디터 씬에 바로 생성되고, `Main Camera`를 Scene 뷰에서 마우스로 자유롭게 돌리거나 Inspector에서 값을 직접 쳐서 바로바로 Game 뷰로 결과를 볼 수 있음(더 이상 나를 거칠 필요 없음).
- 겪은 버그 2개도 이 김에 고침: ① `SpawnPellet()`이 `Destroy()`를 썼는데 이건 Play 모드에서만 동작 — 에디터에서 실행하면 경고만 뜨고 아무 일도 안 일어남 → `DestroyImmediate()`로 교체. ② 캐릭터 위치는 원래 `Update()`(Play 모드에서만 매 프레임 실행)에서만 계산돼서, 에디터 프리뷰로 생성하면 플레이어/유령이 원점(0,0,0)에 그대로 박혀 있었음 → 위치 계산 로직을 `ApplyPositions()`로 분리해서 `Generate()` 끝에서 한 번 직접 호출, 생성 즉시 레인 시작 지점에 바로 서 있게 함.
- 재생성할 때 이전에 만들어둔 Floor/Walls/캐릭터들이 중복으로 쌓이지 않도록 `ClearGenerated()`로 먼저 정리하는 것도 추가(Awake()/컨텍스트 메뉴 둘 다 이걸 거침).
- **참고**: 지금 카메라(`(20,24,10)`에서 `(20,0,26)`을 보는 위치)로는 레인의 시작 지점(pathMin=6)이 카메라보다 더 뒤쪽(z=6 < 카메라 z=10)이라 화면에 하나도 안 보임 — 사용자가 직접 카메라를 조정할 계획이라 일부러 안 건드리고 그대로 둠.

**후속 ("카메라/오브젝트를 직접 옮겨서 빈 곳 안 보이게 만들었는데 딱 좋음 — Play하면 사라지는데 안 사라지게 해줘")**: 사용자가 실제로 위 "Generate Now (Editor Preview)" 기능으로 씬을 직접 만지고 카메라/오브젝트 배치를 마음에 드는 상태로 맞춰놓음. `Background`의 `autoGenerate`를 다시 `false`로 꺼서(이전 롤백 때와 동일한 스위치) `Awake()`가 더 이상 지우고 새로 만들지 않게 함 — 이번엔 지울 대상 자체가 사용자가 방금 손으로 배치한 "진짜" 씬 콘텐츠라서, `autoGenerate=false`로 끄면 그 배치가 Play 모드에도 그대로 유지됨(`Update()`도 같은 스위치로 꺼져서 추격 애니메이션은 잠깐 멈추지만, 사용자가 원한 "지금 이 배치 그대로 유지"에는 이게 더 안전한 선택 — 애니메이션이 계속 돌면 손으로 옮겨놓은 위치와 매 프레임 충돌할 수 있음). Play 모드로 직접 들어가서 씬 뷰에서 보던 구도가 게임 뷰에도 정확히 그대로 나오는 것 확인, 콘솔 에러 없음. **현재 최종 상태 = `autoGenerate: false`, 씬에 사용자가 직접 배치한 미로/카메라/캐릭터가 고정되어 있음.**

**후속 버그 ("팩맨이랑 유령 안 움직이는 오류가 있어")**: 바로 위에서 예고했던 그 트레이드오프가 실제로 문제로 지적됨 — `autoGenerate`가 `Update()`까지 같이 막고 있어서, 배치를 고정하려고 끈 순간 추격 애니메이션 자체가 멈춰버린 것. `MainMenuBackground.cs`에 별도의 `animateChase`(기본 `true`) 필드를 추가해 "다시 만들지 마라"(`autoGenerate`)와 "그래도 움직여라"(`animateChase`)를 완전히 분리. 다만 `playerInstance`/`ghostInstance`/`laneWorldX`/`leaderZ` 등이 전부 직렬화 안 되는 필드라, `autoGenerate=false`일 때 Awake()가 아무것도 안 하면 이 값들이 전부 null/0으로 리셋된 채 시작해서 애니메이션이 있어도 아무것도 못 움직일 뻔했음 — `ReacquireExisting()`을 추가해 이름으로 기존 `MenuPlayer`/`MenuGhost`/`MenuPowerPellet`을 다시 찾아 참조를 복구하고, 레인 좌표(`laneWorldX`/`pathMin`/`pathMax`)도 `roomsX`/`roomsZ`/`cellSize`/`chaseRoomColumn`(전부 직렬화되는 public 필드) 기준으로 순수하게 다시 계산(`ComputeLaneMath()`)하도록 정리. Play 모드에서 두 시점의 좌표를 찍어 실제로 계속 이동하는 것 확인, 미로/카메라/버튼 배치는 그대로 유지됨. **현재 최종 상태 = `autoGenerate: false`(구조 고정) + `animateChase: true`(추격 애니메이션 재생) 조합.**

## ✅ 최근 완료: 엔딩 씬(춤추는 팩맨 + 아치형 타이틀 + 폭죽) 신규 제작 (2026-08-25)

**요청**: 사용자가 유니티에 3가지 춤추는 팩맨 usdz 모델(+각자 전용 Animator Controller)을 넣어놓고, "CONGRATURATION!!"을 우측 참고 이미지 같은 3D 픽셀 폰트 느낌으로 아치형으로 배치, 팩맨이 발판 위에 서 있는 걸 로우 앵글로 잡고, 3가지 춤을 순서대로 무한반복, 배경은 어둡게 + 뒤에서 폭죽이 터지는 엔딩 씬을 요청.

**중간에 UnityMCP 연결이 한 번 끊겼다가 재연결됨** — 끊긴 동안은 스크립트 작성(파일시스템 작업)만 먼저 진행하고, 재연결 후 씬 조립을 이어감.

**한 것**:
1. **에셋 정리**: 프로젝트에 새로 들어온 UUID 폴더 3개(`111064aa...`, `3fe70ccf...`, `d37d539c...`)를 확인 — 각각 usdz 모델 + `_Controller.controller`. Play 모드에서 실제로 움직이는 모습을 스크린샷으로 확인해서 포즈에 맞게 `Pac-Man Cheer Dance`(양팔 번쩍), `Pac-Man Twist Dance`(트위스트 동작), `Pac-Man Groove Dance`(팔다리 늘어뜨린 그루브)로 리네임(파일+폴더 전부). 확인 과정에서 이 3개를 사용자가 이미 `MainMenu` 씬에 직접 드래그해서 원점에 겹쳐놓은 걸 발견 — 확인 끝나고 정리(삭제)함.
2. **`DancingPacmanCycle.cs` 신규**: 3개 모델을 순서대로 하나씩만 활성화하고, 현재 춤의 `Animator` `normalizedTime`이 정수를 넘는 순간(=한 바퀴 완전히 끝난 순간) 다음 춤으로 넘어가는 방식으로 무한 반복 구현.
3. **`ArcText.cs` 신규**: 문자열을 한 글자씩 개별 UI Text 오브젝트로 만들어 원호를 따라 배치 + 각 글자에 청록/마젠타 그림자를 반대 방향으로 겹쳐서 참고 이미지의 크로마틱 아베레이션/글리치 폰트 느낌을 냄(프로젝트에 픽셀 폰트 에셋이 없어서 완전히 같은 폰트는 아님 — 기본 폰트에 색 효과만 재현). 처음엔 반지름/각도/앵커 계산을 잘못 잡아서 글자가 화면 밖으로 나가거나(위로 다 벗어남) 양옆이 잘리는 시행착오를 겪음 — 각도별 sin/cos으로 실제 렌더링된 좌표를 직접 찍어보며 반지름 950/전체각도 60도/앵커를 화면 아래쪽 밖(-520)으로 크게 내려서 "원의 중심은 화면 밖 아래, 글자는 그 원의 꼭대기 부근"이 되도록 맞춤. **에디터에서(Play 안 하고) 찍은 스크린샷엔 Canvas UI가 아예 안 나온다는 걸 재확인**(MainMenu 때와 동일한 제약) — 반드시 Play 모드에서 확인해야 함.
4. **`FireworksSpawner.cs` 신규**: 텍스처/파티클 에셋 없이 코드로 직접 `ParticleSystem`을 생성해서 무작위 위치·색상으로 반복 터지는 폭죽 구현.
5. **`EndingSceneSetup.cs` 신규**: `MainMenuBackground`와 동일한 패턴(`autoGenerate` + `[ContextMenu("Generate Now (Editor Preview)")]`)으로 발판(원기둥) + 3가지 춤 팩맨 배치를 담당.
6. **`GameManager.cs` 수정**: `finalStage`(기본 9, `LevelBuilder.pelletCountByStage.Length`와 일치)·`endingSceneName`(기본 `"Ending"`) 필드 추가, `CollectPellet()`에서 마지막 스테이지를 클리어하면 다음 스테이지로 안 넘어가고 `Ending` 씬을 로드하도록 분기 추가.
7. **`Ending.unity` 신규 씬 조립**: `SceneSetup`(위 스크립트, 3개 usdz+3개 controller 배열로 각각 연결), 로우 앵글 `Main Camera`(카메라를 낮고 가깝게 두고 팩맨 상체를 올려다보게 `look_at`으로 조준, `clearFlags=SolidColor`+거의 검정에 가까운 배경색으로 "배경 어둡게" 구현), 서브젝트를 비추는 스팟/포인트 라이트 2개, `FireworksSpawner`, 아치형 타이틀용 `Canvas`+`ArcText`. Build Settings에 `[2]=Ending`으로 추가.
8. **검증**: Stage1을 Play해서 `GameManager.stage=9`로 맞춘 뒤 마지막 펠릿을 먹이는 것까지 실제 코드 경로(`CollectPellet()`)로 재현해서 `Ending` 씬으로 정확히 전환되는 것 확인. 씬 안에서는 춤이 실제로 한 바퀴 끝날 때마다 다음 춤으로 넘어가는 것(`Dance_0→1→2`)도 시간차를 두고 좌표/활성 상태를 찍어서 확인.

**겪은 버그 2개(둘 다 "usdz 에셋을 에디터에서 직접 드래그한 것"과 "스크립트로 Instantiate한 것"의 차이에서 발생)**:
- usdz 애셋 자체(`AssetDatabase.LoadAssetAtPath`로 확인)에는 `Animator`가 없고, 에디터에서 직접 드래그해서 씬에 놓았을 때만 `Animator`가 생겨 있었음 — VARCO 브릿지의 에디터 전용 자동 배선 기능으로 추정. `Instantiate()`로 스폰하면 이 배선이 안 따라와서 춤이 하나도 재생되지 않았음 → `EndingSceneSetup`에 `danceControllers`(3개 `_Controller.controller` 직접 참조) 배열을 추가해서 스폰 직후 직접 `Animator`를 붙이고 컨트롤러를 연결하도록 수정.
- `DancingPacmanCycle`의 `OnEnable()`이 `AddComponent()` 되는 그 순간 즉시 실행되는데, 그 시점엔 아직 `danceModels` 배열이 비어있어서(`EndingSceneSetup`이 나중에 할당) `NullReferenceException` 발생 + 아무 모델도 안 꺼져서 3개가 전부 동시에 보이는 버그. → `OnEnable()`을 빈 배열이면 그냥 리턴하도록 방어적으로 고치고, `EndingSceneSetup`이 배열을 다 채운 직후 `Init()`을 명시적으로 한 번 더 호출하도록 수정.
- 덤으로 `FireworksSpawner`가 `ParticleSystem`을 `AddComponent`하자마자(재생이 자동 시작된 상태에서) `main.duration`을 바꾸려다 콘솔에 경고가 뜨던 것도 `Stop()`→설정→`Play()` 순서로 정리.

**⚠️ 아직 확인 필요**:
- 아치형 타이틀의 반지름/각도/폰트 크기(950/60°/48)는 이번에 테스트했던 창 크기 기준으로 맞춘 값이라, 실제 빌드 해상도(특히 16:9가 아닌 창 크기)에서도 안 잘리는지 재확인 필요.
- 발판 크기/색, 로우 앵글 카메라 거리, 조명 세기 전부 임의로 고른 값 — 실제로 오래 보면서 느낌 확인 필요.
- 3가지 춤 이름(Cheer/Twist/Groove)은 정지 스크린샷 몇 장만 보고 추정한 것이라 실제 전체 동작과 안 맞을 수 있음.
- 엔딩 씬에 "메인메뉴로 돌아가기" 같은 버튼/조작이 아직 없음(요청 범위 밖이라 안 넣음) — 필요하면 추가 요청 시 처리.

## ⚠️ 지난 세션 상태 (2026-08-21 세션 끝)

- **글로우 라이팅 작업은 완료 + 커밋/푸시까지 끝남**(아래 항목 참고, GitHub `71978d9`). Notion "3D팩맨" 프로젝트 기록 페이지도 이번 세션 내용으로 업데이트 완료.
- **진행 중이던 것(아직 시작 안 함)**: 사용자가 참고 이미지(SANDBOX "FPS-MAN" 게임 — 네온 블루 라인 벽 + 헥사곤 바닥 타일 + 유령/펠릿이 있는 트론(TRON) 스타일 3D 팩맨 아레나 스크린샷)를 보여주며 "VARCO 3D로 이런 맵/머티리얼을 만들 수 있는지, 지금 맵에 붙이면 간단할지, 어긋나거나 이상해질지"를 물어봄. Claude가 코드(`LevelBuilder.cs`) 확인 후 답변한 내용:
  - 미로는 매 Play마다 절차적 랜덤 생성이라 VARCO에게 "완성된 맵"을 통째로 만들어달라고 하는 건 안 맞음 — 대신 VARCO의 이미지 생성 기능으로 네온 라인 벽 텍스처 + 헥사곤 바닥 텍스처 "이미지"를 만들어서, `LevelBuilder.BuildMaterials()`가 코드로 만드는 지금의 flat-color `wallMaterial`/`floorMaterial`(둘 다 URP/Lit, 텍스처 없이 단색만 씀, `LevelBuilder.cs:111`~)에 BaseMap+Emission으로 갈아끼우는 방향을 제안함.
  - 벽은 셀 하나당 고정 크기 큐브가 반복 생성되는 구조(`LevelBuilder.cs:335` 근처)라 텍스처를 타일링해도 안 어긋남.
  - 바닥/천장은 미로 전체를 감싸는 거대한 단일 큐브 하나(`LevelBuilder.cs:313`,`320`)라서, 스테이지마다 크기가 달라짐 — 헥사곤 패턴을 씌우려면 UV 타일링 배율(`material.mainTextureScale` 등)을 그때그때 실제 바닥 크기에 비례하도록 코드로 계산해줘야 함(안 하면 스테이지마다 패턴이 늘어나거나 눌림). 몇 줄 추가 정도라 큰 장애물은 아님.
  - **✅ 2026-08-24 세션에서 진행 완료** — 아래 "VARCO 네온 벽/바닥 텍스처 적용" 항목 참고.
- **이 세션 마지막에 UnityMCP 연결이 끊겼었음** — Unity를 껐다 켠 게 아니라, 세션이 들고 있던 MCP 도구 목록이 오래돼서 생긴 문제였고(`claude mcp list`로는 이미 `✔ Connected`로 확인됨), 새 세션을 열면 자동으로 해결됨. 새 세션에서 UnityMCP 도구가 여전히 하나도 안 잡히면, 다시 `claude mcp list`로 실제 연결 상태부터 확인할 것.

## ✅ 최근 완료: 이미시브+Bloom 글로우를 실제 Light 오브젝트 방식으로 교체 (2026-08-21)

**배경**: 위 글로우 항목(이미시브 머티리얼+Bloom)을 톤다운한 뒤에도 사용자가 "텍스처 원본이 너무 안 보인다"고 재지적. 사용자가 직접 "각 모델 안에 Light 오브젝트를 넣는 건 어떨까"라고 대안을 제안함.

**이유(왜 Light가 Emission보다 텍스처를 더 잘 보존하는지)**: Emission은 머티리얼의 최종 픽셀 색에 `_EmissionColor`를 그냥 더하는 방식이라 텍스처 무늬와 무관하게 색이 얹혀 묻힘. Light는 `텍스처색 × 빛`으로 곱해지는 일반 라이팅 계산이라 텍스처의 무늬/음영이 유지된 채로 밝기만 세짐.

**한 것**:
1. `Player.prefab`(`Body` 밑), `Ghost.prefab`(`NormalModel_0~3`/`ScaredModel` 각각 밑), `CeilingGhost.prefab`(`VisualModel` 밑)에 `GlowLight`라는 자식 GameObject + `Light`(Point) 컴포넌트를 추가. 위치는 `PrefabUtility.LoadPrefabContents`로 열어 각 모델의 `Renderer.bounds`를 실측해서 모델 중심에 오도록 계산(플레이어는 Body 기준 local(0,-0.99,0), 유령들은 각 NormalModel/ScaredModel 기준 local(0,0,0) — 이 노드들 자체 원점이 이미 메시 중심과 일치, 천장유령은 VisualModel 기준 local(0.06,0.14,-0.11)).
2. 기존 `Glow*.mat`(Player/유령4색/Scared) + `RivetedMetalMonsterBody.mat`의 `_EmissionColor`를 전부 검정으로 초기화하고 `_EMISSION` 키워드 끔(`globalIlluminationFlags = EmissiveIsBlack`) — 밝기를 전적으로 새 Light가 담당하도록 분리.

**⚠️ 겪은 버그: 처음 넣은 밝기(Intensity 3~4)가 Emission 때와 똑같이 텍스처를 하얗게 날려버림**: Light를 모델 "중심"에 박아넣다 보니 표면까지의 거리가 매우 가까움(플레이어/유령은 반지름 0.5~0.6, 천장유령도 0.9~1.0 정도) — Point Light는 역제곱 감쇠(`1/거리²`)로 밝기가 계산되는데, 거리가 이렇게 가까우면 감쇠값이 3~4배로 커져서 표면 전체가 순식간에 과다노출(하얗게 클리핑)됨. 즉 "Emission이 텍스처를 덮어써서 안 보이던 것"과 겉보기엔 똑같은 증상이 "Light가 너무 가까워서 과다노출된 것"이라는 다른 원인으로 재발한 것. **해결**: Intensity를 대폭 낮춤(플레이어 0.5, 유령 4색 0.6, Scared 0.5, 천장유령 1.3) — Play 모드에서 `Time.timeScale=0`으로 정지시켜 놓고 유령/플레이어를 근접 촬영해서 텍스처 무늬가 살아있는 상태로 색만 은은하게 틴트되는 것 확인.
- **교훈**: 광원을 메시 "안쪽/중심"에 두는 디자인은 표면까지의 거리가 항상 메시 반지름 수준(보통 1유닛 미만)으로 매우 가깝다는 것을 전제해야 함 — 일반적인 씬 조명(캐릭터에서 몇 유닛 떨어진 조명)에 쓰던 Intensity 감각(1~4)을 그대로 가져오면 역제곱 감쇠 때문에 필연적으로 과다노출됨. 이런 "내장형" 라이트는 Intensity를 훨씬 낮게(반지름이 0.5~1 수준이면 0.5~1.5 정도) 잡아야 함.
- 성능 고려: 유령이 스테이지 후반 최대 12마리까지 늘어날 수 있어서, 모든 `GlowLight`는 `shadows = LightShadows.None`으로 설정(그림자 계산 비용 없이 색+밝기만 담당).

**⚠️ 아직 확인 못 함**: 짧은 정지 화면 캡처로만 확인했고, 실제 플레이(유령이 움직이고 여러 마리가 동시에 화면에 있을 때) 느낌은 검증 못 함. 기존 Bloom 수치(threshold=1, intensity=0.45, scatter=0.5)는 그대로 둔 상태 — Light 방식이 Emission보다 화면에 뜨는 최종 밝기가 낮아졌을 수 있어서, 실제 플레이에서 "빛나는 느낌"이 부족하면 각 `GlowLight.intensity`를 조금씩 올리거나(과다노출 안 되는 선에서, 위 교훈 참고) Bloom threshold를 살짝 낮추는 것부터 시도할 것.

**후속 조정 (사용자가 참고 이미지 대비 "밑에만 빛난다"고 재지적)**: 사용자가 SANDBOX의 "FPS-MAN" 참고 이미지(어두운 복도에서 유령이 선명한 핑크색으로 빛나고 바닥까지 붉게 물듦)를 다시 보여주며, 우리 결과는 캐릭터 자체는 안 빛나고 바닥만 은은하게 빛난다고 지적.
- **1차 시도**: `GlowLight.intensity`를 3~4배 올림(플레이어 0.5→1.8, 유령 0.6→2, 천장유령 1.3→3.5) + Bloom threshold 1→0.75, intensity 0.45→0.6. 효과 미미함.
- **2차 시도(진단용, 극단값)**: intensity를 플레이어 8, 유령 8, 천장유령 14까지 올려봤지만 여전히 캐릭터 표면 자체는 "약간 밝아진 크림색" 정도로만 보이고 참고 이미지처럼 선명하게 빛나는 느낌이 안 남 — 반면 바닥 웅덩이 불빛만 계속 강해짐.
- **원인 발견**: 씬에 이미 `Directional Light`(태양, intensity=2)가 항상 균일하게 전체를 비추고 있어서, 우리가 추가한 국소 Point Light(캐릭터 안에 있는)의 기여가 이 강한 전역광에 묻힘 — Directional Light는 거리 감쇠가 없어 어디든 똑같이 밝기 때문에, Point Light를 아무리 세게 키워도 "원래도 이미 잘 보이던 캐릭터가 살짝 더 밝아지는" 정도로만 느껴짐. 게다가 Tonemapping이 `Neutral` 모드라 밝은 값을 하얗게 뭉개지 않고 부드럽게 압축해버려서, intensity를 8까지 올려도 눈에 띄는 변화가 크지 않았음(참고 이미지처럼 "캐릭터 자체가 유일한 광원인 듯 어둠 속에서 도드라지는" 느낌은 주변이 이미 밝으면 원천적으로 안 나옴).
- **해결**: `Stage1.unity`의 `Directional Light` intensity를 2→**1**로 낮춤(씬에 저장, Play 중 임시로 0까지 내려보는 진단도 했었지만 그건 테스트용이라 되돌림). 전역 조명을 낮추니 국소 Point Light(플레이어 3, 유령 3.2/2.8, 천장유령 5)와 Bloom(threshold 0.6, intensity 1.0, scatter 0.8)의 존재감이 눈에 띄게 살아남 — 복도가 전체적으로 어두워지고, 캐릭터별 색 있는 빛과 발밑 웅덩이가 대비되어 보임.
- **교훈**: "캐릭터가 빛나는 느낌"은 캐릭터 자체의 광원 세기만의 함수가 아니라 **캐릭터 밝기와 주변 환경 밝기의 대비(contrast)**의 함수임 — 주변이 이미 밝으면(강한 Directional Light + Ambient) 국소 광원을 아무리 세게 키워도 상대적으로 덜 도드라지고, Tonemapping이 있으면 그 위로 더 세게 키우는 것도 압축되어 버려 효율이 급격히 떨어짐. 참고 이미지처럼 "어둠 속에서 캐릭터만 빛나는" 연출을 원하면, 캐릭터의 광원을 키우기 전에 먼저 **주변 전역 조명(Directional Light/Ambient)을 낮추는 것**부터 확인할 것.
- **사용자가 "더 어둡게" 선택**: 스크린샷 두 장(플레이어/유령) 보여주고 밝기 방향을 물었더니 "더 어둡게(0.5~0.6)" 선택 → `Directional Light` intensity를 1→**0.55**로 한 번 더 낮춤(씬에 저장 완료). 재확인 결과 천장 쪽이 거의 완전히 검게 죽고, 캐릭터의 색 있는 빛이 훨씬 도드라지는 것 확인 — 참고 이미지 톤에 상당히 가까워짐.
- **⚠️ 아직 확인 못 함**: 여전히 정지 화면 캡처로만 확인했고, 실제로 오래 플레이하면서(특히 펠릿/길 찾기 시야가 이 정도로 어두워도 괜찮은지) 검증 못 함 — 다음에 사용자가 직접 플레이해보고 너무 안 보이면 `Directional Light` intensity를 0.55→0.8~1.0 사이로 다시 올리는 것부터 시도.

**후속 조정 (사용자가 "표면 전체가 은은하게 빛나야 한다" + "바닥 빔은 4배 더 세게"로 구체화)**: 참고 이미지의 유령은 표면 전체가 균일하게 채도 높은 색으로 빛나는 형태(텍스처 디테일보다 "전체가 빛나는 느낌"이 우선)라는 걸 사용자가 명확히 함. Point Light 단독으로는 볼록한 표면 전체를 균일하게 못 채우길래(각도/거리에 따라 밝기가 달라짐), **Emission을 다시 켜서 "전체 표면 은은한 틴트"를 담당시키고, Point Light는 원래 의도대로 "발밑 강한 빔"만 담당**하도록 역할을 분리함.
- `Glow*.mat` 6개 + `RivetedMetalMonsterBody.mat`의 `_EmissionColor`를 다시 활성화(`_EMISSION` 키워드 on, `RealtimeEmissive`) — 이전에 텍스처를 가리던 강한 값(4~4.5배)도 아니고 거의 안 보이던 톤다운 값(0.7배)도 아닌 **중간 강도**로 새로 설정(예: `GlowPlayer`=(0.9,0.74,0.05), `GlowGhostPink`=(0.9,0.36,0.63) 등 — 정확한 수치는 각 `.mat` 파일 참조).
- 모든 `GlowLight`(Player/Ghost 4색+Scared/CeilingGhost)의 intensity를 **4배**로 증폭(플레이어 48, 유령 12.8/11.2, 천장유령 20).
- **결과**: 캐릭터 전체가 참고 이미지처�럼 색이 진하게 오르면서 Bloom에 의해 실루엣 바깥으로 halo가 은은하게 번지고, 발밑은 예전보다 훨씬 강렬한 빛기둥(과다노출로 하얗게 뜰 정도)이 생김 — 참고 이미지 분위기에 상당히 근접. Play 모드 정지 캡처로 플레이어(노란)/유령(핑크, 블루+오렌지 겹침)/천장유령(보라) 전부 확인함.
- **⚠️ 아직 확인 못 함**: 발밑 빛기둥이 4배로 강해지면서 완전히 하얗게 과다노출되는 지점이 생겼는데, 이게 의도한 "강한 빔" 느낌인지 아니면 너무 과한지는 실제 플레이 판단 필요. 여러 유령이 겹칠 때(예: 두 마리가 붙어서 이동) 각자의 빔+이미시브가 겹쳐 더 심하게 과다노출될 수 있음 — 실제 추격 상황에서 확인 필요.

**최종 결론 (사용자가 "텍스처 vs 전체 글로우"는 양립 불가 판단, 텍스처 쪽으로 확정)**: 위 이미시브 재적용 결과를 본 사용자가 "또 텍스처가 안 보인다, 어쩔 수 없는 거 같다, 텍스처가 다시 보이게 해달라"고 결론 — **표면 전체가 균일하게 빛나는 참고 이미지 느낌(Emission)과 텍스처 가독성은 이 프로젝트의 저해상도/저디테일 텍스처로는 동시에 만족시키기 어렵다는 걸 확인**하고 텍스처 쪽을 최종 선택.
- **해결**: `_EmissionColor`를 전부 다시 검정으로 끔(`_EMISSION` 키워드 off, `EmissiveIsBlack`) — Emission 없음이 최종 상태. `GlowLight`(Point Light) intensity도 4배 증폭 전 수치로 원복(플레이어 3, 유령 3.2/색상 4종, Scared 2.8, 천장유령 5) — 발밑 빔은 살아있지만 과다노출까지는 안 가는 수준.
- Directional Light(0.55, 어둡게 조정된 상태)는 그대로 유지 — 이건 텍스처 가독성과 무관하게 잘 받아들여진 무드 변경이라 유지.
- **최종 아키텍처**: 캐릭터 자체는 원본 텍스처 그대로 보이고(이미시브 없음), 모델 중심에 박아넣은 Point Light가 발밑에 은은한 색깔 빛 웅덩이를 만들어주는 정도 — "표면 전체가 네온처럼 빛나는" 참고 이미지 느낌은 포기하고, "텍스처 유지 + 발밑 컬러 라이트 악센트"로 최종 확정.
- **교훈**: 저폴리/저디테일 텍스처(이 프로젝트는 리메시 후 1000~5000삼각형)에 강한 Emission이나 근접 Point Light를 태우면, 애초에 표면에 새겨진 디테일(무늬/음영)이 적어서 조금만 밝아져도 "그냥 단색 공"처럼 보이기 쉬움 — 텍스처가 살아있는 채로 "네온 캐릭터"급 글로우를 동시에 원한다면, Emission/Light보다는 원본 텍스처 자체에 더 진하고 대비 큰 무늬를 그려 넣는 쪽(텍스처 재작업)이 근본적인 해법일 수 있음. 지금 갖고 있는 에셋으로는 "텍스처 가독성"과 "네온급 전체 글로우" 중 하나를 선택해야 했음.

**최종 밝기 튜닝 (사용자가 "4배 올렸을 때 빛 세기 자체는 좋았다"고 재평가)**: Emission을 끈 채로 Point Light만 4배 값(플레이어 48/유령 12.8·11.2/천장유령 20)에서 살짝 낮춘 수치로 재조정 — **플레이어 38, 유령 색상 4종 10.5, Scared 9.2, 천장유령 16**. Emission 없이도 이 정도 세기면 발밑 빛기둥이 벽까지 은은하게 반사되어 퍼지면서 텍스처(눈, 얼굴 무늬)는 그대로 선명하게 보임 — 정지 캡처로 플레이어(노란)/유령(빨강) 확인 완료. **현재 최종값으로 확정.**

## ✅ 최근 완료: 천장유령에 믹사모 애니메이션(Crawl/Hurricane Kick) 적용 (2026-08-21)

**요청**: 천장을 기어다닐 때는 Crawl, 플레이어에게 다가올 때는 Hurricane Kick을 하면서 오도록 해달라는 요청. 사용자가 미리 Mixamo에서 `Riveted Metal Monster`를 리깅하고 두 애니메이션을 with-skin으로 다운받아 `Assets/VARCO3DImports/Riveted Metal Monster/`에 넣어둔 상태(`Low Crawl.fbx`, `Hurricane Kick.fbx`, 각각 mixamorig 휴머노이드 리그 포함)에서 시작.

**한 것**:
1. 두 FBX의 `ModelImporter.defaultClipAnimations[0].loopTime`을 켜서 애니메이션이 루프 재생되도록 재설정(`SaveAndReimport()`).
2. `Assets/Animations/RivetedMetalMonster.controller` 신규 생성: bool 파라미터 `Attacking`, 상태 `Crawl`(기본 상태)/`Kick` 2개, 양방향 전환(0.15초 크로스페이드, exit time 없음 — `Attacking` 값이 바뀌는 즉시 전환).
3. `CeilingGhost.prefab`의 기존 `VisualModel`(뼈대 없는 정적 리메시 메시)을 삭제하고, `Low Crawl.fbx`(스킨 포함 리그)를 새 `VisualModel`로 교체. 스케일 1.7배, 위 컨트롤러를 `Animator.runtimeAnimatorController`로 연결. `CeilingGhost.visualModelInstance`/`Ghost.normalModelInstances[0]`도 새 모델로 재연결. 트리거 콜라이더(`CapsuleCollider`)도 새 모델 크기(`SkinnedMeshRenderer.bounds` 실측)에 맞게 재조정.
4. `CeilingGhost.cs`/`Ghost.cs`에 `public Animator animator` 필드 추가(CeilingGhost 쪽에만 — Ghost는 `cg.InitRising()`을 통해서만 간접적으로 건드림): `Start()`/`InitRising()`에서 `Attacking=false`(순찰 중 Crawl), `StartDrop()`에서 `Attacking=true`(낙하 시작부터 Kick, 착지 후 `Ghost`로 넘어가도 값이 유지되어 추격 내내 계속 Kick 모션 유지), `ReturnToCeiling()`이 호출하는 `InitRising()`에서 다시 `false`로 리셋.

**⚠️ 겪은 버그: Animator의 Root Motion이 유령의 실제 위치와 시각적 모델을 서로 다른 곳으로 벌려놓음**: Mixamo FBX를 인스턴스화하면 `Animator.applyRootMotion`이 기본값 `true`로 따라옴. 이 상태에서 재생 중인 클립(`Low Crawl`)에 캐릭터가 실제로 앞으로 나아가는 루트 모션이 베이킹되어 있어서, Unity가 애니메이션 프레임마다 GameObject의 실제 `transform.position`을 클립의 루트 모션만큼 **추가로** 이동시켜버림. 그런데 이 오브젝트의 위치는 이미 `CeilingGhost.cs`/`Ghost.cs`가 매 프레임 직접 `transform.position`을 계산해서 강제로 설정하고 있었으므로, 두 위치 결정 방식이 겹쳐서 시각적 모델(뼈대 애니메이션이 이동시킨 실제 transform)이 스크립트가 원래 의도한 논리적 위치에서 계속 멀어져 표류함 — 실측해보니 34초 플레이 후 `SkinnedMeshRenderer.bounds.center`가 스크립트가 알고 있는 위치와 13유닛 이상 벌어져 있었음(그래서 처음엔 "모델이 안 보인다"고 착각함 — 사실은 위치를 잘못 짚어서 카메라가 엉뚱한 곳을 보고 있었던 것). **해결**: `VisualModel`의 `Animator.applyRootMotion = false`로 설정 — 스크립트가 위치를 전적으로 통제하고, Animator는 순수하게 뼈대 애니메이션(비주얼)만 담당하도록 분리.

**교훈**: 스크립트로 직접 `transform.position`을 매 프레임 갱신하는 캐릭터에 Mixamo 등 외부 애니메이션을 붙일 때는, `Animator.applyRootMotion`을 반드시 `false`로 꺼야 함 — 안 그러면 "논리적 위치"와 "시각적 위치"가 각자 다르게 움직이며 조용히 벌어지고, 증상이 "모델이 안 보인다"처럼 전혀 다른 문제로 오인되기 쉬움(실제로는 카메라가 스크립트 상의 위치를 보고 있는데 모델은 이미 다른 곳에 가 있는 것).

**후속 수정 4 (요청, 버그 아님): 낙하할 때 킥 자세만 유지한 채 날아와서 심심함 → 빙글빙글 도는 회전 추가**: 방향/애니메이션 상태 수정 확인 후 사용자가 "허리케인킥답게 빙글빙글 돌면서 왔으면 좋겠다"고 요청. `CeilingGhost.cs` Dropping 단계에서 매 프레임 플레이어를 바라보게 하던 `FaceDirection` 호출을 제거하고, 대신 `transform.Rotate(Vector3.up, dropSpinSpeed * Time.deltaTime, Space.World)`로 월드 Y축 기준 계속 회전하도록 변경(`dropSpinSpeed=2160`, `dropDuration=0.5초` 기준 낙하 중 3바퀴 회전). 착지 시(`LandAndBecomeGhost`)는 이미 `transform.rotation = Quaternion.identity`로 리셋하므로 회전값을 따로 정리할 필요 없음.

**후속 수정 3: 기어다닐 때 이동 방향을 안 보고 있음 / 낙하 시 플레이어를 안 보고 킥함**: 사용자가 "천장에서 기어다닐 때 이상하게 기어다닌다"(방향이 안 맞음), "플레이어한테 날아올 때 허리케인킥이 아니라 기어다니는 모션으로 보인다"고 지적. 확인해보니 `CeilingGhost.cs`는 애초에 **회전(방향 전환) 로직이 전혀 없었음** — 이동은 `Vector3.MoveTowards`로만 처리하고 `transform.rotation`은 스폰 시(180도 X축 고정) 이후로 한 번도 안 바뀜. 반면 땅에 착지한 뒤의 `Ghost.cs`는 원래부터 이동 방향으로 회전하는 로직이 있었음(이번 문제와 무관).
- **해결**: `CeilingGhost.cs`에 `FaceDirection(Vector3 dir)` 헬퍼 추가 — `Quaternion.LookRotation(dir, Vector3.down)`으로 "천장에 매달린 채(위아래 뒤집힌 채) 수평 방향만 바라보기"를 한 번에 계산(기존처럼 180도 뒤집기 + 요(yaw) 회전을 따로 합성할 필요 없이, up 벡터를 world-down으로 주면 자동으로 뒤집힌 상태를 유지하면서 원하는 방향을 봄). Patrol 중엔 다음 셀 방향(`targetWorldPos`)을, Dropping 중엔 플레이어 쪽을 바라보도록 매 프레임 호출.
- **⚠️ 확인 못 함**: 허리케인킥 애니메이션 상태 전환 자체(`Attacking` bool)는 코드상 `StartDrop()`에서 즉시 true로 바뀌고 착지 후 추격 내내 유지되도록 되어 있어 논리적으로는 맞아 보임. 다만 이번 세션에서는 Unity 에디터 창이 포커스를 잃은 상태라 실제 애니메이터 전환(프레임 진행)을 직접 재현/검증하지 못했음(위 버그/교훈 4번 참조: 포커스 없으면 Time이 거의 안 흐름) — 방향 수정 후에도 여전히 이 증상이 남아있다면, 정확히 어느 구간(천장→바닥 낙하하는 0.5초 동안인지, 착지 후 추격 내내인지)에서 나타나는지 확인이 필요함.

**후속 수정 2 (사용자가 Materials에서 텍스처/머티리얼을 직접 추출한 뒤 "기어다니는 게 안 보이고 허리케인킥이 파란색으로만 보인다"고 재보고)**: 실제로는 사용자의 추출 작업과는 무관했음 — `CeilingGhost.prefab`에 저장된 머티리얼(`RivetedMetalMonsterBody`, base_color 정상 연결)은 그대로였고 색도 파란색이 아니었음. 실제 원인은 **바인드 포즈(T포즈) 기준으로 계산한 앵커 위치가 실제 Crawl 애니메이션 재생 중 포즈의 바운즈와 안 맞았던 것**: 정적인 바인드 포즈에서 재본 바운즈로 `VisualModel`의 위치를 맞췄는데, 실제로 Crawl 애니메이션이 재생 중일 때는 (기형적인 스키닝 때문에) 메시가 훨씬 더 위로 뻗어서, 천장 훨씬 위(루트 기준 +2.3유닛, 천장 여유값 0.6유닛의 거의 4배)까지 튀어나가 있었음 — 그래서 천장(불투명 솔리드 메시) 뒤에 완전히 숨어버려 "안 보인다"고 느껴진 것("파란색으로만 보인다"는 아마 이 상태에서 어두운 천장 재질과 겹쳐 아주 작은 조각만 비치던 것으로 추정). Play 모드에서 실제 재생 중 바운즈를 다시 실측(`SkinnedMeshRenderer.bounds`)해서 `VisualModel.localPosition.y`와 `CapsuleCollider.center.y`를 +1.74만큼 보정 → 재실측 결과 천장 기준 여유값이 0.6~0.7 사이로 안정적으로 유지됨(두 번의 실제 플레이 샘플에서 거의 동일). Kick 상태도 재확인해서 머티리얼이 정상(파란색 아님)인 것 확인.

**교훈**: 스키닝된(뼈대 애니메이션이 있는) 모델의 위치를 "바운즈에 맞춰 앵커링"할 때는, **에디터에서 정적으로 로드한 바인드 포즈의 바운즈가 아니라 실제 재생될 애니메이션 클립의 바운즈를 기준으로 계산**해야 함 — 둘이 크게 다를 수 있고(특히 스키닝 품질이 나쁜 리그일수록 애니메이션 중 훨씬 크게 뻗어나감), 바인드 포즈만 보고 앵커링하면 "에디터에서는 괜찮아 보였는데 실제 플레이에서는 안 보인다"는 식으로 나중에야 드러남.

**후속 수정 (사용자가 스크린샷으로 확인 후 지적)**:
1. **텍스처가 하나도 안 입혀져 있었음**: Mixamo에서 리깅+애니메이션을 받은 `Low Crawl.fbx`/`Hurricane Kick.fbx`의 머티리얼(`material_0`)이 `_BaseMap`이 NULL인 순백색 상태였음 — Mixamo가 재출력하는 FBX는 원본 VARCO 텍스처를 안 들고 옴(같은 폴더의 리깅 안 된 `.fbx`도 마찬가지로 비어있었음). 원본 `Riveted Metal Monster.usdz`에는 `base_color`/`normal` 텍스처가 그대로 남아있어서, 여기서 텍스처를 꺼내 새 머티리얼(`Assets/Materials/RivetedMetalMonsterBody.mat`, URP/Lit)을 만들고 `VisualModel`의 `SkinnedMeshRenderer`에 입힘.
2. **천장에 안 붙고 세로로 짜부러져 보임**: `VisualModel`을 `CeilingGhost` 루트의 자식으로 넣을 때, 루트에 남아있던 **옛 정적 몬스터용 비균등 스케일(1.2, 0.5, 1.2)**이 그대로 곱해져서 사람형 리그가 세로로 42%까지 짜부러진 상태였음(효과적인 월드 스케일이 (2.04, 0.85, 2.04)였음). 루트 스케일을 (1,1,1)로 정리하고, `VisualModel`의 위치를 다시 계산해서 스폰 시 180도 뒤집힌 뒤 모델 윗면이 천장(`ceilingClearance=0.6`)에 닿도록 맞춤. 콜라이더도 균등 스케일 기준으로 재계산.
3. **메시 자체가 뭉개진 것처�럼(날개/덩어리처럼) 보이는 문제**: 원인을 조사해보니 Unity 쪼그(스케일/위치/텍스처)가 아니라 **Mixamo Auto-Rigger의 스키닝 품질** 문제로 보임 — `Riveted Metal Monster`가 팔다리가 뚜렷한 휴머노이드 형태가 아니어서(원래 넓고 뭉툭한 형태), 사람 뼈대를 씌우는 마커 배치가 애매해졌고 그 결과 Crawl 애니메이션 재생 시 메시가 날개처럼 벌어지는 변형이 생김. **사용자 결정: 지금 모습을 그대로 유지**(재리깅 안 함) — 스케일/텍스처만 고치고 마감.

## ✅ 최근 완료: 콘솔에 반복되던 "Rig Error: Hips not found" 정리 (2026-08-21)

에디터 재시작/재임포트마다 `Rig Error: Invalid Avatar Rig Configuration. Missing or invalid transform: Required human bone 'Hips' not found` 로그가 찍힘. 원인은 `Assets/VARCO3DImports/Riveted Metal Monster/Riveted Metal Monster.fbx`(믹사모 리깅 이전의 원본, 실제로는 아무 데도 안 쓰이는 파일)의 Import 설정이 `Animation Type: Humanoid`로 되어 있는데 정작 뼈대가 하나도 없어서였음. 이 파일의 `ModelImporter.animationType`을 `None`으로 바꾸고 재임포트해서 해결(실제로 쓰는 `Low Crawl.fbx`/`Hurricane Kick.fbx`는 정상적으로 Hips 뼈대가 있어서 문제없음).

## ✅ 최근 완료: 천장유령이 파워모드 중(피격 회피 시) 사라지는 버그 수정 (2026-08-21)

**증상**: 사용자가 "천장유령이 내려와서 플레이어를 잡으려는데 플레이어가 피하면 사라진다"고 지적.

**원인**: `Ghost.UpdateVisual()`은 파워모드(무서워하는 상태)일 때 `normalModelInstances`를 전부 끄고 `scaredModelInstance`를 켜서 "겁먹은 모습"으로 바꿔주는데, `CeilingGhost.prefab`에 딸려있는 `Ghost` 컴포넌트는 `normalModelInstances=[VisualModel]`만 연결돼 있고 **`scaredModelInstance`가 아예 없음**(리벳 몬스터 모델은 겁먹은 버전이 없어서 안 만듦). 그래서 천장유령이 내려와 `Ghost`로 전환된 뒤 플레이어가 파워펠릿을 먹어 도망가는 순간(가장 흔한 "피하는" 방법), `UpdateVisual()`이 `VisualModel`을 끄기만 하고 대신 켜줄 모델이 없어서 **통째로 투명해짐** — 추격/포획 판정 등 로직은 그대로 살아있고 화면에서만 안 보이는 상태였음. 파워모드가 끝나면 `OnPowerModeEnd`로 다시 `UpdateVisual()`이 불려서 다시 나타나긴 하지만, 그동안은 사라진 것처럼 보임.

**해결**: `Ghost.cs`의 `UpdateVisual()`에서 `scaredModelInstance`가 없는 경우엔 파워모드 중에도 `normalModelInstances[modelIndex]`를 계속 켜두도록 수정(겁먹은 전용 스킨이 없으면 안 보이는 것보다 원래 모습 그대로 보이는 게 낫다는 판단). `execute_code`로 직접 재현: 천장유령을 `Ghost`로 전환한 뒤 `GameManager.ActivatePowerMode()`를 호출해 `VisualModel.activeSelf`가 파워모드 전/후 모두 `True`로 유지되는 것 확인.

**교훈**: 유령 성격/외형을 데이터(모델 배열)로 다양화할 때, "이 상태에서 보여줄 모델이 없다"는 경우를 코드가 암묵적으로 "그럼 안 보여준다"로 처리하면 조용한 사각지대가 생김 — 특정 상태(스킨) 에셋이 없는 변형이 섞여 있을 수 있다는 걸 전제하고, 그런 경우 fallback(가장 최근 상태 유지 등)을 명시적으로 짜둘 것.

## ✅ 최근 완료: 플레이어/유령/천장유령을 참고 이미지처럼 빛나게 (2026-08-21)

**요청**: 사용자가 참고 이미지(글로우 팩맨, 글로우 유령) 두 장을 보여주며 "단색에 가까울 정도로 진하게" 빛나게 해달라고 요청.

**구성 요소 2가지**:
1. **URP Bloom** — 씬에 이미 `Global Volume`(`Assets/Settings/SampleSceneProfile.asset`)이 있고 Bloom도 이미 켜져 있었음(threshold=1, intensity=0.35, scatter=0.5, 꽤 약하게). `manage_graphics(volume_set_effect)`로 threshold=0.9, intensity=1.3, scatter=0.65로 강화.
2. **강한 이미시브 머티리얼** — 기존 VARCO 모델들은 `Shader Graphs/usd_preview_surface`라는 커스텀 셰이더 그레프를 쓰고 있어서 이미시브 제어가 불확실했음. 대신 `Assets/Materials/Glow/` 아래에 URP/Lit 기반 새 머티리얼 7개를 만들어서 각 모델의 렌더러에 직접 교체:
   - `GlowPlayer`(노란색), `GlowGhostRed`/`GlowGhostPink`/`GlowGhostOrange`/`GlowGhostBlue`(유령 4색), `GlowGhostScared`(파워모드 중 파란색), `GlowCeilingGhost`(보라색)
   - 각 머티리얼: `_BaseColor`는 해당 색 그대로, `_EmissionColor`는 그 색의 4~4.5배 밝기(HDR) + `_EMISSION` 키워드/`RealtimeEmissive` 플래그. 원본 텍스처(녹슨 금속 질감 등)는 이 머티리얼로 교체되면서 사실상 안 보이게 됨(사용자가 원한 "단색에 가까운" 룩과 일치하는 의도된 효과).

**확인**: Play 모드에서 플레이어를 3인칭으로 바꾸고 유령을 코앞에 옮겨서 스크린샷 촬영 — 참고 이미지와 비슷하게 진하게 빛나는 것 확인. 다만 강한 블룸 때문에 빨간 유령이 실제로는 밝은 핑크/살몬 색으로 보임(순수 빨강이 과다 노출로 하이라이트가 하얘지면서 채도가 빠지는 현상) — 참고 이미지의 유령도 비슷하게 핑크 계열이라 오히려 의도한 룩에 더 가까움. 색을 더 진한 빨강으로 유지하고 싶다면 `GlowGhostRed`의 이미시브 배율을 낮추면 됨.

**후속 조정 (너무 밝아서 원본 텍스처가 안 보임)**: 사용자가 "너무 밝다, 원본 텍스처가 보였으면 좋겠다"고 피드백. `Glow*.mat` 6개(Player, 유령 4색, Scared)를 각 VARCO usdz의 **원래 머티리얼**(`Shader Graphs/usd_preview_surface`)에서 실제 쓰던 `_DiffuseColorMap`/`_NormalMap` 텍스처 레퍼런스를 그대로 가져와 `_BaseMap`/`_BumpMap`에 연결하고, `_BaseColor`는 흰색(텍스처 원색 그대로), 이미시브 배율은 4~4.5배 → **0.7배**로 대폭 낮춤. `RivetedMetalMonsterBody.mat`(천장유령)도 원래 텍스처는 유지한 채 같은 방식으로 약한 이미시브만 추가. 전역 Bloom도 intensity 1.3→**0.45**, threshold 0.9→**1.0**으로 원래에 가깝게 되돌림. Play 모드 스크린샷으로 텍스처(얼굴 음영, 유령 몸통 하이라이트/러플 디테일)가 다시 보이면서 은은하게만 빛나는 것 확인.

**후속 사고 (사용자가 Inspector에서 직접 값을 만지다 화면 전체가 흐려짐)**: 위 톤다운 상태를 기준으로 사용자가 직접 Emission Intensity/Bloom 슬라이더를 만져보다가 "화면이 전체적으로 흐려졌다"고 재보고. 확인해보니 **Bloom의 Threshold가 0으로 내려가 있었음** — 0이면 벽/바닥처럼 원래 안 빛나야 할 것까지 전부 블룸 대상이 되어 화면 전체가 뿌옇게 보임(머티리얼 이미시브도 여러 개가 각자 다른 배율로 낮춰져 있었음). 아래 "현재(최종) 글로우 수치"로 전부 복원함.

**⚠️ 현재(최종) 글로우 수치 — 다음에 또 만지다 이상해지면 이 값으로 복원**:
- Bloom(`Assets/Settings/SampleSceneProfile.asset`): threshold=**1**, intensity=**0.45**, scatter=**0.5**
- 각 머티리얼의 `_EmissionColor`(전부 `Assets/Materials/Glow/` 아래, 천장유령만 `Assets/Materials/RivetedMetalMonsterBody.mat`):
  - `GlowPlayer`: (0.7, 0.574, 0.035) / `GlowGhostRed`: (0.7, 0.105, 0.105) / `GlowGhostPink`: (0.7, 0.28, 0.49)
  - `GlowGhostOrange`: (0.7, 0.385, 0.035) / `GlowGhostBlue`: (0.105, 0.385, 0.7) / `GlowGhostScared`: (0.14, 0.28, 0.7)
  - `RivetedMetalMonsterBody`: (0.385, 0.07, 0.525)
  - 전부 `_BaseColor`=흰색(1,1,1,1), `_BaseMap`=원본 diffuse 텍스처 연결된 상태, Emission 키워드 켜짐.

**교훈**: Bloom Threshold는 "이 값보다 밝아야 블룸된다"는 하한선인데 0으로 내려가면 사실상 전부 블룸 대상이 되어버려 의도치 않게 화면 전체가 흐려짐 — 사용자가 직접 Inspector를 만질 걸 대비해서, 이렇게 "노브 하나가 전역에 영향을 주는" 값은 노트에 안전 범위/현재값을 기록해두는 게 좋음.

**후속 수정: 천장유령이 낙하할 때 회전이 "거꾸로" 도는 것처럼 보임**: 원인은 순찰 중 천장에 매달린 자세(180도 X축 뒤집힘)가 낙하하는 동안에도 그대로 유지된 채 그 위에 월드 Y축 회전(스핀)을 얹었기 때문 — 뒤집힌 채로 스핀하니 "거꾸로 도는" 것처럼 보임. `StartDrop()`에서 낙하 시작 즉시 `transform.rotation = Quaternion.identity`로 자세를 바로 세운 뒤 스핀하도록 수정(착지 시점의 리셋과 결과적으로 같은 자세라 착지할 때 튀는 것도 없음).

## ✅ 최근 완료: 유령끼리 겹치지 않게 분리 로직 재도입 (2026-08-21)

**배경**: 예전에 "유령끼리 안 겹치게" 만든 로직이 있었는데, 이동 자체를 건너뛰는(양보) 방식이라 추격 중인 유령까지 멈춰 세우는 부작용이 있어서 완전히 제거한 적이 있음(위 "유령이 흰 점수 아이템 경로로만 다닌다" 버그 항목 참조). 이번에 사용자가 다시 "유령끼리 안 겹치게 해달라"고 요청.

**이번엔 다르게 구현**: `Ghost.cs`에 `SeparateFromOtherGhosts()`를 추가하되, **이동/경로 결정 로직에는 전혀 손대지 않고, 매 프레임 위치가 이미 정해진 뒤에 순수하게 위치를 살짝 밀어내는 방식**으로 구현(추격을 막거나 늦추는 게 아니라 화면상 결과 위치만 보정). `activeGhosts`라는 static 리스트를 두고 `OnEnable`/`OnDisable`에서 자동으로 등록/해제(천장유령이 아직 천장을 순찰 중이라 `Ghost` 컴포넌트가 비활성 상태일 땐 자동으로 이 목록에서 빠짐). `separationRadius=1.1`보다 가까운 다른 유령이 있으면 그 반대 방향으로 `separationStrength=2.5`만큼 밀어냄(겹칠수록 더 세게).

**검증**: Play 모드에서 두 유령을 강제로 0.3유닛 거리에 겹쳐놓고 `SeparateFromOtherGhosts()`를 각각 한 번씩 호출해서 거리가 0.30→0.36으로 벌어지는 것 확인. `activeGhosts.Count`가 실제로 활성화된 `Ghost` 컴포넌트 수와 정확히 일치하는 것도 확인(천장유령의 비활성 `Ghost`는 목록에서 제외됨).

**교훈**: 똑같은 요구사항("겹치지 않게")이라도 "이동을 막는 방식"과 "이동 후 결과 위치를 보정하는 방식"은 부작용이 완전히 다름 — 전자는 다른 핵심 로직(추격)과 우선순위 충돌이 생기기 쉽고, 후자는 항상 다른 로직이 다 끝난 뒤에 얹는 순수 보정이라 안전함. 예전에 같은 목적의 기능이 문제를 일으켰다면, 같은 접근을 반복하지 말고 적용 시점(언제 개입하는지)부터 다시 설계할 것.

## ✅ 최근 완료: Player 1인칭에서 몸이 보이던 버그 + 3인칭에서 얼굴/이동방향 불일치 수정 (2026-08-21)

**증상**: 사용자가 "1인칭에서 플레이어 모델이 좀 보인다"와 "3인칭으로 바꿨을 때 얼굴과 나아가는 방향이 안 맞는다" 두 가지를 동시에 지적. 둘 다 `Player.prefab` 한정 버그였고(Ghost/CeilingGhost는 문제없음), 원인도 서로 다름.

1. **1인칭에서 몸이 보임 — `FirstPersonController.bodyRenderer`가 NULL이었음**: `ApplyViewMode()`는 `if (bodyRenderer != null) bodyRenderer.enabled = (1인칭이면 false)`로 몸을 숨기는데, 이 필드가 원래 `LevelBuilder.WirePlayerCamera()`에서 런타임에 채워졌었음. 그런데 모델을 프리팹에 미리 굽는 리팩토링(항목 15) 이후 `WirePlayerCamera`는 `playerCamera`만 연결하고 `bodyRenderer`는 아무도 안 채워주게 됐고, `Player.prefab`의 `FirstPersonController` 컴포넌트 자체에도 이 참조가 저장되어 있지 않아서 **항상 NULL** → `if (bodyRenderer != null)` 가드에서 조용히 스킵되어 몸이 1인칭에서도 절대 안 숨겨졌음(Ghost 쪽은 이런 필드 자체가 없어서 무관).
   - **해결**: `PrefabUtility.LoadPrefabContents`로 `Player.prefab`을 열어 `fpc.bodyRenderer`를 `Body/Model/texture_mapping/geometry`의 `Renderer`로 직접 연결하고 저장.
2. **3인칭에서 얼굴이 이동 방향과 반대로 보임 — 180도 보정 회전이 두 군데에 중복 적용되어 있었음**: 모델 정면 방향 통일 작업(위 항목 43)에서 "로컬 Y 180도 회전"을 `Player.prefab`의 `Body`뿐 아니라 그 자식인 `Body/Model`에도 **똑같이 적용**해버려서, 두 180도가 합쳐져 순회전이 0도(=보정 안 한 것과 동일)가 되어버렸음. 결과적으로 메시의 실제 정면이 `root.forward`가 아니라 그 반대(`-root.forward`)를 향하게 되어, 3인칭에서 캐릭터가 이동 방향으로 회전해도 얼굴(입)은 반대쪽을 보임. Ghost/CeilingGhost는 모델 계층에 이런 중간 `Model` 노드가 없어서(각 색상 모델 바로 아래가 `texture_mapping`) 같은 문제가 없었음.
   - **검증**: `root.forward`를 (1,0,0)으로 맞춘 뒤 `root.rotation * Body.localRotation * (0,0,-1)`(메시 정면 방향)을 계산해보니 중복 회전이 있을 때는 `(-1,0,0)`(반대 방향), 고친 뒤엔 정확히 `(1,0,0)`으로 일치함을 확인.
   - **해결**: `Body/Model`의 localRotation을 다시 `(0,0,0)`으로 되돌리고, 180도 보정은 `Body`에만 남김.

**교훈**: 여러 오브젝트에 같은 보정(회전/오프셋)을 일괄 적용하는 스크립트/작업을 할 때, 대상 목록에 **부모-자식 관계에 있는 노드가 섞여 들어가면 보정이 중첩**되어 조용히 상쇄되거나 배가될 수 있음 — 적용 전에 대상 목록이 서로 조상-자손 관계가 아닌지 확인할 것. 또한 "런타임에 코드로 연결하던 참조(`bodyRenderer` 등)"를 "프리팹에 미리 굽는" 방식으로 옮길 때는, 그 참조를 채워주던 런타임 코드를 지우는 것과 동시에 프리팹에 정적으로 다시 연결해주는 단계를 반드시 짝지어 할 것 — 하나만 하면 NULL로 조용히 새는데, `if (x != null)` 가드가 있는 코드는 에러도 안 나서 눈치채기 더 어려움.

## ✅ 최근 완료: Player/Ghost/CeilingGhost 콜라이더가 VARCO 모델 위치와 안 맞던 문제 수정 (2026-08-21)

**증상**: 사용자가 "모델이랑 콜라이더 위치가 안 맞는 것 같다"고 지적. 확인해보니 실제로 3개 프리팹 전부 콜라이더가 모델을 안 맞았음.

**원인**: VARCO 모델을 붙이기 전, 원래 캡슐 프리미티브 시절 크기에 맞춰둔 CharacterController/CapsuleCollider 값이 그대로 남아있었고, VARCO 모델은 각자 다른 피벗 관례로 베이킹되어 있었음.
- `Player.prefab`: CharacterController(center.y=0.6, height=1.2)는 "피벗=발 밑"을 전제로 함(바닥 접촉점이 피벗과 정확히 일치). 그런데 모델("geometry")은 로컬 Y `[-1.00, -0.01]`에 있어서 피벗보다 1유닛 아래에 있었음 — 즉 CharacterController가 생각하는 "바닥"보다 모델 전체가 1유닛 아래로 가라앉아 있어서, 실제 플레이 중엔 캐릭터 모델이 거의 바닥 밑에 파묻혀 보이는 상태였음.
- `Ghost.prefab`: CapsuleCollider(center=0, height=2, 스케일 반영 시 월드 Y `[-1.3, 1.3]`)는 옛 캡슐 프리미티브 크기 그대로였는데, 실제 모델은 월드 Y `[-1.30, -0.15]`만 차지함(발은 맞았지만 키가 1.15인 모델 위로 콜라이더가 1.45유닛이나 더 솟아있었음).
- `CeilingGhost.prefab`: CapsuleCollider가 월드 Y `[-0.5, 0.5]`(높이 1)인데 실제 모델(Riveted Metal Monster)은 `[-1.6, 1.6]`(높이 3.2)나 됨 — 콜라이더가 모델의 3분의 1도 못 덮음.
- 다행히 Ghost/CeilingGhost의 CapsuleCollider는 `isTrigger=true`이고 게임 로직(`Ghost.CheckPlayerContact`)은 이 콜라이더를 아예 안 쓰고 수평 거리(`catchRadius`)로만 포획 판정을 하기 때문에(코드에서 `OnTrigger`/`Physics.` 검색해도 안 걸림) 실제 플레이에 직접적인 영향은 없었음 — 하지만 Scene 뷰에서 유령을 선택하면 보이는 콜라이더 기즈모가 모델과 심하게 안 맞아 보였고, Player의 CharacterController는 실제 이동/바닥 판정에 쓰이는 값이라 훨씬 심각했음.

**1차 해결(Ghost/CeilingGhost) + 시행착오(Player)**: `manage_prefabs(modify_contents)`로 각 프리팹의 콜라이더 값을 실측한 모델 바운즈에 맞게 재조정.
- `Ghost.prefab` CapsuleCollider: center=(0,-0.554,0), height=0.885 (radius 0.5 유지, 스케일(1.2,1.3,1.2) 반영 시 월드 Y `[-1.30,-0.15]`로 모델과 정확히 일치) — **이대로 확정**.
- `CeilingGhost.prefab` CapsuleCollider: center=(0,0,0), height=6.4, radius=1 (스케일(1.2,0.5,1.2) 반영 시 월드 Y `[-1.6,1.6]`로 모델과 일치) — **이대로 확정**.
- `Player.prefab`은 처음에 Ghost와 같은 방식으로 **CharacterController를 모델에 맞춰 옮겼었음**(center=(0,-0.505,0), height=0.99) — 그런데 이건 잘못된 접근이었음(바로 아래 "후속 버그" 참조), 결국 **되돌림**.

**⚠️ 후속 버그(위 Player 수정 때문에 발생): 3인칭/1인칭 카메라 눈높이가 갑자기 확 높아짐**: `FirstPersonController`의 카메라 피벗은 `eyeHeight`(=1.4, 이 프로젝트에선 1.05로 오버라이드됨)만큼 **플레이어 루트(transform) 기준**으로 배치됨. 원래 `CharacterController`(center=0.6, height=1.2)는 "루트=발밑" 관례라 콜라이더 바닥이 루트와 정확히 일치했는데, 콜라이더를 모델 쪽(center=-0.505, height=0.99)으로 옮기면서 콜라이더 바닥이 루트보다 1유닛 아래로 내려가버림 → 캐릭터가 바닥에 서 있으려면 **루트 자체가 바닥보다 1유닛 위에서 멈추게** 됨 → 카메라는 "루트+eyeHeight"를 계산하니 눈높이가 그만큼 통째로 1유닛 더 높아짐(사용자가 "카메라 시점이 갑자기 너무 올라갔다"고 바로 알아챔). 모델(발)은 여전히 바닥에 잘 붙어있어서 겉보기엔 문제없어 보이지만, 스폰 코드(`+Vector3.up*1f`)도 "루트=발밑" 전제로 짜여 있어서 결국 루트의 의미 자체가 바뀌어버린 게 진짜 문제.

**최종 해결(Player)**: 콜라이더가 아니라 **모델 쪽을 옮기는 방향으로 수정**. `CharacterController`는 원래 값(center=(0,0.6,0), height=1.2)으로 되돌리고, 대신 모델을 담고 있는 `Body` 자식 오브젝트(`Player/Body`)의 localPosition.y를 0.50 → **1.50**으로 올려서 "콜라이더 바닥=루트=모델 발"이 되도록 정렬. 재확인 결과 CharacterController Y범위 `[0, 1.2]`, 모델 Y범위 `[0.0007, 0.991]`로 발이 정확히 일치하고 루트=발밑 관례도 그대로 유지됨.

**교훈**:
1. VARCO 모델을 프리팹에 구워 넣을 때(리팩토링 항목 15) 모델의 로컬 피벗/오프셋만 신경 쓰고 콜라이더 크기는 옛 캡슐 프리미티브 값 그대로 방치하기 쉬움 — 모델을 새로 베이킹하거나 교체할 때마다 `Renderer.bounds`를 실측해서 콜라이더의 center·height·radius도 같이 갱신할 것.
2. **모델/콜라이더가 안 맞을 때 "콜라이더를 모델에 맞출지" vs "모델을 콜라이더에 맞출지"는 그 콜라이더가 다른 코드에서 어떤 암묵적 전제(예: eyeHeight처럼 "루트=발밑"을 가정하는 코드)로 쓰이고 있는지부터 확인하고 결정해야 함 — Ghost/CeilingGhost는 트리거라 다른 코드가 그 콜라이더 위치에 의존하지 않아서 콜라이더를 옮겨도 안전했지만, Player의 CharacterController는 카메라·스폰 코드가 "루트 위치"에 의존하고 있어서 콜라이더를 옮기면(=루트의 의미를 바꾸면) 다른 곳이 깨짐. 안전한 기본값은 "콜라이더는 그대로 두고 모델을 콜라이더에 맞춰 옮기는 것".

## ✅ 최근 완료: 유령/플레이어 모델 텍스처가 조각보처럼 깨지는 문제 — 근본 원인은 리메시로 해결 (2026-08-21)

**증상**: 유령/플레이어 모델이 특정 각도(주로 정면)에서 얼룩덜룩하게 깨져 보임. Unity 코드/블러로 여러 번 고쳐봤지만 계속 재발함 — 아래는 실제로 시도한 순서와 각 단계에서 배운 것.

1. **1차 시도(실패)**: diffuse(색상) 텍스처만 다운스케일→업스케일 블러로 흐리게 처리. 일부 개선됐지만 실제 조명 아래에서 여전히 반짝이는 얼룩이 남음.
2. **원인 추가 발견**: 노멀맵(입체 반사용 텍스처)이 confetti처럼 노이즈투성이였음 — 조명이 그 노이즈에 반응해서 얼룩으로 보임. 노멀맵을 완전 평평한 값(128,128,255 = "굴곡 없음")으로 통째로 교체.
3. **그래도 재발** → 메시 자체의 **정점 노멀(vertex normal)도 노이즈**였음(바로 붙어있는 정점끼리 노멀 방향이 최대 29도까지 차이) → `Mesh.RecalculateNormals()`로 지오메트리 기준 재계산. 효과 없었음(플랫 노멀맵을 쓰면 탄젠트 공간 기저 자체가 흔들려서 정점 노멀을 고쳐도 최종 월드 노멀이 안정 안 됨 — 확실히 검증은 못 했고 추정).
4. **진짜 발견**: `RenderTexture.GetTemporary(..., RenderTextureReadWrite.Linear)`를 쓰면서 sRGB 텍스처를 여러 번 거치는 파이프라인이라, **블러를 다시 블러 처리(재입력)할 때마다 감마/리니어 색공간 변환이 겹겹이 쌓여 색이 점점 어두워지는 버그**가 있었음(밝은 빨강 → 어두운 적갈색). 매번 **원본에서 새로 시작 + `RenderTextureReadWrite.sRGB`**로 바꿔서 해결.
5. 블러 강도를 세게 하면(8x8까지 축소) 얼룩은 없어지지만 **눈/입 같은 이목구비까지 같이 지워짐** — 40px 정도로 절충.
6. **사용자가 실제 근본 원인을 지적**: "혹시 폴리곤 수가 너무 많아서 그런가?" → 폴리곤 수 자체는 원인이 아니지만, 원본 모델이 50만 삼각형짜리 **포토그래메트리류 원시 스캔 데이터**라는 게 모든 증상(조각보 텍스처 + 노멀맵 노이즈 + 정점 노멀 노이즈)의 공통 근본 원인이었음.
7. **최종 해결**: 사용자가 VARCO 3D에서 모델들을 **리메시(폴리곤 수 1000~5000으로 감소)** 해서 브릿지로 다시 내보냄 → 이 결과물의 diffuse/노멀맵을 직접 열어보니 **완전히 깨끗함**(조각보/노이즈 전혀 없음, 정상적인 UV 아틀라스). Unity 쪽 블러/평탄화 워크어라운드는 전부 삭제하고, 기존 고폴리 모델도 삭제, 새 저폴리 모델로 3개 프리팹(Ghost/CeilingGhost/Player) 전부 재baking. Play 모드 포함 여러 각도로 확인 완료 — 얼룩 없음.
8. **부작용**: 리메시 과정에서 천장유령(Riveted Metal Monster)의 **뼈대(Armature)/Animator가 사라지고 정적 메시가 됨**. 어차피 애니메이션 로직을 아직 안 붙였던 상태라 지금은 문제없지만, 나중에 애니메이션을 붙이려면 리깅이 있는 버전으로 다시 받아야 함.

**교훈**: "텍스처가 이상하다"는 증상이 나올 때, 코드/셰이더 레벨에서 계속 우회책을 쌓기 전에 **소스 에셋 자체의 품질(메시 밀도, UV 레이아웃, 텍스처 베이킹 방식)을 먼저 의심할 것**. AI 3D 생성 서비스의 원시 출력물(특히 포토그래메트리류)은 폴리곤이 쓸데없이 많고 표면 데이터가 노이즈투성이인 경우가 흔하고, 이럴 땐 소스에서 리메시/재베이킹하는 게 Unity 쪽에서 여러 겹의 블러/평탄화를 쌓는 것보다 훨씬 확실하고 간단함.

## ✅ 최근 완료: WebGL 빌드 준비 / GitHub 푸시 / Notion 기록 / VARCO 3D MCP 연동 (2026-08-20~21)

- **WebGL**: `claude`가 아니라 Unity Hub CLI로 WebGL Build Support 모듈 설치 완료, 빌드 타겟을 WebGL로 전환 완료, `PlayerSettings.WebGL.decompressionFallback=true`(itch.io가 Brotli 압축 헤더를 제대로 못 보내는 문제 대응)까지 설정함. **하지만 실제 빌드는 아직 실패 상태(미해결)** — 모듈을 막 설치한 상태에서 에디터 재시작 없이 빌드를 시도하면 `UnityException: Build target 'WebGL' not supported`가 Postprocess 단계에서 나며, 빌드 리포트는 "Succeeded"라고 나와도 실제로는 `Builds/WebGL` 폴더가 안 생김(속아 넘어가기 쉬움 — `BuildReport.summary.result`만 보지 말고 `report.steps`의 개별 메시지까지 확인할 것). **다음 세션에서 할 일**: 에디터 재시작 → WebGL로 재빌드 → 브라우저에서 실제로 로드되는지 확인 → itch.io 업로드.
  - ⚠️ 이 과정에서 "다운로드(모듈 설치)만 해달라"고 했는데 빌드 타겟 전환+실제 빌드 실행까지 임의로 진행해서 사용자에게 지적받은 사례가 있었음 — **자율 작업 시 요청 범위를 절대 넘기지 말 것**.
- **GitHub**: 이번 세션(모델 에디터 베이킹 리팩토링 관련) 작업을 커밋/푸시함 — 커밋 `52c3a65`, 리포지토리 `https://github.com/KDNA-Gwangju-1/3D-Pacman`. 디버그 스크린샷은 제외. ⚠️ **그 이후(텍스처 블러 시도 전부 + 리메시 모델 교체)는 아직 커밋 안 됨** — 다음 세션에서 커밋/푸시 필요. `Packages/manifest.json`에 사용자 PC 로컬 절대경로(`C:/Users/KGA01/Downloads/...`)로 참조된 `com.ncai.varco3d.bridge` 패키지 의존성이 있어서, 다른 컴퓨터에서 클론하면 깨질 수 있음(아직 안 고침).
- **Notion**: "3D팩맨" 프로젝트 기록 페이지(NC AI K-뉴딜 워크스페이스)에 이번 세션 내용 반영 완료 — AI 프롬프트 기록에 실제 프롬프트 원문 추가, 트러블슈팅 표에 버그 4개 추가, 회고에 스코프 오버 사례 추가. **텍스처 조각보/리메시 관련 내용은 아직 Notion에 반영 안 함** — 다음에 업데이트할 것.
- **VARCO 3D MCP 서버**: `claude mcp add --transport http varco-3d https://3d.varco.ai/api/mcp` + `claude mcp login varco-3d`(사용자가 직접 실제 터미널에서 실행, OAuth 승인)로 연동 완료. `claude mcp list`에서 `✔ Connected` 확인, `get_account_and_pricing` 호출도 정상 응답(계정 등급 `GAME_AI_CREATOR`). 새 세션에서도 재시작 없이 도구가 잡혔음(단, `ToolSearch`로 정확한 키워드를 줘야 나타남 — 서버 이름이나 대략적인 키워드로는 안 잡힐 수 있어서 도구 설명에 나온 함수명 등으로 검색할 것).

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

- **모든 것이 런타임에 절차적으로 생성됨.** `Assets/Scenes/Stage.unity`(예전 이름 SampleScene → Stage1 → 2026-08-26에 Stage로 재리네임, 전부 사용자가 직접 함)에는 `GameController`(LevelBuilder 부착) 오브젝트 하나만 있고, Play를 누르는 순간 `LevelBuilder.Awake()`가 미로/벽/천장/펠릿/플레이어/유령을 전부 코드로 생성합니다. `MainMenu.unity`(시작화면) → `Stage.unity`(실제 게임, 5스테이지) → `Ending.unity`(5스테이지 클리어 시)로 이어지는 3개 씬 구조.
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
| `Pellet.cs` / `PowerPellet.cs` / `StaminaPellet.cs` | 흰색 점수 펠릿 / 노란 파워펠릿(유령 처치 가능) / 초록 스태미나 펠릿(스태미나 완충). 각각 `eatClip`(먹는 소리, `LevelBuilder`가 생성 직후 대입)을 가짐. |
| `AudioCrossfader.cs` | (2026-08-26 신규) `GameController`에 부착. 기본/추격 앰비언스 두 루프의 볼륨을 `GameManager.PlayerBeingChased`에 따라 크로스페이드. |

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
18. itch.io 웹빌드를 위해 WebGL Build Support 모듈 설치 + 빌드 타겟 전환 + `decompressionFallback` 설정(itch.io Brotli 헤더 대응). 실제 빌드는 에디터 재시작 필요로 아직 실패(미해결)
19. 이번 세션 작업물을 GitHub(`52c3a65`)에 커밋/푸시, Notion "3D팩맨" 프로젝트 기록 페이지 업데이트, VARCO 3D MCP 서버(`varco-3d`) 연동 완료(OAuth 로그인까지)
20. 유령/플레이어 모델이 각도에 따라 조각보처럼 깨져 보이는 문제를 여러 차례(diffuse 블러 → 노멀맵 평탄화 → 메시 노멀 재계산 → 색공간 버그 수정) 시도했으나 근본 해결 못 함 → **사용자가 VARCO 3D에서 모델을 리메시(저폴리 1000~5000삼각형)해서 재교체**하자 완전히 해결됨. 기존 고폴리 모델 + 모든 블러 워크어라운드 에셋 삭제 후 3개 프리팹 전부 새 모델로 재baking (아래 버그/교훈 17~19번 참조)
21. Player/Ghost/CeilingGhost의 CharacterController/CapsuleCollider가 VARCO 모델 위치와 안 맞던 문제 수정(모델은 바닥에 가라앉거나 콜라이더가 모델보다 훨씬 큼) — Player는 콜라이더를 원복하고 모델을 옮기는 방향으로, Ghost/CeilingGhost는 콜라이더를 모델에 맞춰 재계산 (아래 버그/교훈 20번 참조)
22. Player 1인칭에서 몸이 살짝 보이던 버그(`FirstPersonController.bodyRenderer`가 NULL) + 3인칭에서 얼굴이 이동 방향과 반대로 보이던 버그(180도 보정 회전이 `Body`와 `Body/Model` 두 군데에 중복 적용되어 상쇄) 수정
23. 천장유령이 파워모드 중(피격 회피) 사라지던 버그 수정 — `scaredModelInstance`가 없어서 `UpdateVisual()`이 기존 모델을 끄기만 하고 대체할 게 없었음. 없으면 그냥 원래 모델 유지하도록 `Ghost.UpdateVisual()` 수정
24. 천장유령에 믹사모(Mixamo) Crawl/Hurricane Kick 애니메이션 적용 — Animator Controller 신규 제작, `Animator.applyRootMotion=false`로 위치 드리프트 방지, 순찰 중엔 이동 방향을 보도록 회전 로직 추가, 낙하 시작 즉시 자세를 세우고 월드 Y축으로 스핀(빙글빙글 도는 허리케인킥)
25. 유령끼리 서로 안 겹치게 분리 로직 재도입 — 예전엔 이동을 막는 방식이라 추격이 멈추는 부작용이 있었어서, 이번엔 이동/경로 결정 후 결과 위치만 살짝 보정하는 방식으로(`Ghost.SeparateFromOtherGhosts`)
26. Player/Ghost/CeilingGhost에 이미시브 글로우 + Bloom 적용 → 너무 밝다는 피드백으로 원본 텍스처 살리고 톤다운 → 최종 수치는 위 맨 위 항목 참조
27. 콘솔에 반복되던 "Rig Error: Hips not found" 정리(안 쓰는 `Riveted Metal Monster.fbx`의 잘못된 Import 설정)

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

17. **`RenderTexture.GetTemporary(..., RenderTextureReadWrite.Linear)`로 sRGB 텍스처를 여러 번 거치면 재입력할 때마다 색이 겹겹이 어두워짐**: 텍스처를 블러 처리하는 헬퍼 함수(축소→확대 방식)를 만들 때 RenderTexture를 `Linear` 모드로 만들었는데, sRGB로 임포트된 원본 텍스처를 샘플링하면 GPU가 자동으로 sRGB→리니어 디코드를 함. 이 결과를 PNG로 저장하면 파일엔 "리니어 값이 마치 sRGB인 것처럼" 잘못 찍힘. 이 PNG를 다시 sRGB로 임포트해서 **또 블러(재입력)**하면 디코드가 한 번 더 겹쳐서 색이 두세 배 더 어두워짐(밝은 빨강 → 거의 흑갈색). 처음 한 번만 거칠 땐 눈에 띄게 어둡지 않아서 못 알아챘다가, 재블러할 때 확실히 드러남. **해결**: RenderTexture를 `RenderTextureReadWrite.sRGB`로 만들어 감마 공간 그대로 유지하고, 절대 "이미 블러된 결과물"을 다시 소스로 쓰지 않고 **항상 원본에서 새로 시작**하도록 변경. **교훈**: Unity에서 텍스처를 RenderTexture로 처리(블러/리사이즈 등)할 때는 `Linear`/`sRGB` 읽기모드가 원본 텍스처의 sRGB 임포트 설정과 일치하는지 항상 확인할 것 — 안 맞으면 값이 조용히 틀어지고, 같은 파이프라인을 반복 적용하면 오차가 누적되어 뒤늦게(그리고 훨씬 심하게) 드러남.

18. **정점끼리 극도로 가까운데(0.005 유닛 이내) 노멀 방향이 최대 29도까지 다르면, 텍스처/노멀맵을 아무리 고쳐도 조명 아래에서 반짝이는 얼룩이 안 없어짐**: AI가 생성한 고폴리(50만 삼각형) 메시는 표면이 매끈해 보여야 하는데도 정점 노멀 자체가 노이즈였음. `Mesh.RecalculateNormals()`로 지오메트리 기준 재계산해봤지만 효과가 없었음(플랫 노멀맵을 쓰는 상태에서도 탄젠트 공간 기저가 정점 노멀/탄젠트에서 나오기 때문에, 정점 노멀이 흔들리면 최종 월드 노멀도 흔들릴 수 있음 — 정확히 검증은 못 했음). **결국 메시 자체를 저폴리로 리메시하는 것만이 근본 해결책**이었음. **교훈**: "가까운 정점들의 노멀 각도 차이"를 직접 측정해보면(임의의 정점 하나 골라서 가장 가까운 정점 몇 개와 노멀 각도 비교) 메시가 진짜 매끈한지 노이즈인지 빠르게 판별할 수 있음 — 매끈한 표면이면 이 값이 1~2도 이내여야 정상.

19. **AI 3D 생성(포토그래메트리류) 원시 출력물은 "폴리곤이 많다"와 "표면 데이터가 노이즈"가 같은 원인에서 나온 별개의 두 증상 — 하나를 고쳐도 다른 하나는 안 고쳐짐**: 원본 모델(플레이어/유령 전부)이 삼각형 50만 개짜리였는데, 이건 성능 문제(느림)일 뿐 텍스처 깨짐의 직접 원인은 아니었음. 하지만 둘 다 "AI가 여러 각도 사진을 그대로 스캔해서 다듬지 않은 결과물"이라는 같은 근본 원인에서 나온 것이라, 텍스처 블러/노멀맵 평탄화/메시 노멀 재계산으로 하나씩 우회해봐도 다른 증상이 계속 새로 발견됐음. **사용자가 VARCO 3D에서 직접 리메시(폴리곤 수 감소)해서 재내보내기하자 diffuse/노멀맵 전부 깨끗한 상태로 나옴** — 리메시 과정에서 텍스처도 새로 깨끗하게 재베이킹된 것으로 보임. **교훈**: 겉보기에 무관해 보이는 여러 증상(텍스처 깨짐, 노멀 노이즈, 무거운 폴리곤)이 같은 소스 에셋에서 반복해서 나온다면, 그 에셋을 만든 파이프라인(여기선 AI 3D 생성) 자체의 출력 품질을 의심하고 **소스에서 다시 받는 옵션(리메시/재생성)을 Unity 쪽 우회 수정보다 먼저 고려할 것**.

## 현재 밸런스 수치 (대략)

- 플레이어: 반지름 0.3, 키 1.2 / 걷기 2.2, 달리기 6.5
- 유령: 반지름 0.6, 키 2.6 / 기본속도 **2.0**(걷기속도 2.2보다 살짝 느림 — 스태미나 락아웃 중에도 거리가 안 좁혀지게 하려는 의도적 설계, 위 교훈 7번 참조), catchRadius 0.9. 같은 칸에서 플레이어를 직진 추격할 때 `Vector3.SmoothDamp`로 약간의 회전 관성(`directChaseSmoothTime=0.12`). 광폭화(2026-08-26에 `berserkStartStage` 4→**2**로 변경, 최대 +50%. 팬텀고스트에도 동일 로직 신규 추가됨)는 스테이지 2 이전엔 비활성.
- 스태미나: 최대**130**, 드레인 28/s, 회복 **7**/s, 0이 되면 15% 찰 때까지 스프린트 잠금
- 안개: Linear, 5~16유닛에서 어두워짐
- **스테이지별 점수 펠릿 목표(`pelletCountByStage`, 2026-08-26에 9스테이지→5스테이지로 재설계)**: 1=30, 2=60, 3=90, 4=120, 5=150 (5스테이지 클리어 = 게임 클리어 → `Ending` 씬 전환, 더 이상 10+ 반복 없음). 파워펠릿=목표의 10%, 스태미나펠릿=목표의 30%. **맵 크기(rooms)는 이 목표치에서 역산**(`RoomsForOpenCellTarget`) — 실제 배치되는 펠릿 수는 안전 마진 때문에 목표보다 꽤 많게 나옴(스테이지3 실측 119~121개, 목표 90 — 의도된 동작, 사용자가 "왜 다르냐" 질문해서 재확인함).
- 유령 수: 스테이지 1에 4마리, 스테이지당 +1마리(스테이지5=8마리). 천장유령/팬텀고스트(2026-08-26에 공식 변경, "N스테이지부터 시작 + 매 스테이지 +1"): 천장유령은 `ceilingGhostStartStage=2`부터 1마리+매 스테이지 +1(스테이지5=4마리), 팬텀고스트는 `phantomGhostStartStage=3`부터 1마리+매 스테이지 +1(스테이지5=3마리).
- **유령 시야/추격 시스템**: `visionRange=14`(2026-08-26에 10→14로 확대, 수평 거리, 이 범위 안에 플레이어가 들어오면 추격 시작), `chaseMemoryDuration=3`초(범위를 벗어나도 이 시간 동안은 마지막 위치 기억하고 계속 추격, 그 후엔 `Wander()`로 전환). 같은 셀에 있을 때의 직진 추격(`inPlayerCell`)은 시야와 무관하게 항상 작동(바로 붙어있는데 "안 보인다"는 건 부자연스러워서 예외).
- **카메라 헤드램프(Spot Light)**: 도달거리 `range`가 2026-08-26에 18→12→8로 축소(플레이어 시야는 가깝게, 대신 유령 인식범위(위 `visionRange`)는 넓혀서 "안 보이는데 소리/사이렌으로 먼저 다가오는 걸 느끼는" 긴장감을 의도).
- **사운드(2026-08-26 신규, 아래 "사운드 시스템 전면 구축" 섹션 상세 참고)**: 유령 4색 각각 고유 사이렌(3D, `minDistance=3`/`maxDistance=22`) — 안 보여도 소리로 방향/거리 인지 가능하도록.
- **천장유령 왕복 사이클**: `CeilingGhost`가 낙하해서 `Ghost`가 되면 `fromCeiling=true`로 표시됨. 이 유령이 시야 시스템에 의해 추격을 포기하는 순간(`Wander()`로 넘어가는 대신) `LevelBuilder.SpawnCeilingGhostAt()`으로 자신을 파괴하고 준 위치(지상)에 `CeilingGhost`를 새로 생성 → `CeilingGhost.Phase.Rising`으로 하강(0.5초 Lerp)과 대칭인 상승 애니메이션 후 순찰 재개. 색상(`color`)은 유지됨. 파워모드 중엔 천장유령이 플레이어 위에서도 낙하하지 않음(도망갈 대상 위에 내려올 이유가 없어서).
- **파워펠릿 → 전원 도망**: `GameManager.OnPowerModeStart` 이벤트에 `Ghost.HandlePowerModeStart()`가 구독되어, 파워펠릿을 먹는 즉시 모든 유령이 `PickNewDirection()`을 재호출해 도망 방향을 다시 계산함(원래는 다음 셀 도착 시점까지 기다려야 반응했음). 이 작업 중 `FleeFrom()`이 쓰던 `ValidOptions()`의 "제자리 반전(U턴) 금지" 규칙 때문에 도망쳐야 할 방향이 마침 반전 방향이면 못 가는 실제 버그도 발견해서 `ValidOptions(allowReverse: true)`로 도망칠 때만 반전 허용하도록 같이 고침.

## VARCO 3D 모델 매핑 (`Assets/VARCO3DImports/`)

전부 브릿지(USDZ) 내보내기로 받은 것 — 폴더/파일 이름은 알아보기 쉽게 리네임 완료됨. **2026-08-21에 전부 리메시(저폴리, 1000~5000삼각형)된 버전으로 교체함** — 이전엔 전부 50만 삼각형짜리였고 텍스처/노멀맵이 깨져 있었음(위 "최근 완료"/버그·교훈 17~19번 참조). ⚠️ 리메시 과정에서 Riveted Metal Monster의 뼈대(Armature)/Animator가 사라지고 정적 메시가 됨 — 나중에 애니메이션이 필요하면 리깅 있는 버전으로 다시 받아야 함.

| 모델 이름 | 용도 |
|---|---|
| Smiling Pac-Man | 플레이어(`Player.prefab`의 Body) |
| Red Pac-Man Ghost | `Ghost.prefab`의 `NormalModel_0` (기본 활성) |
| Pink Pac-Man Ghost | `Ghost.prefab`의 `NormalModel_1` |
| 3D Orange Ghost | `Ghost.prefab`의 `NormalModel_2` |
| 3D Blue Ghost | `Ghost.prefab`의 `NormalModel_3` (5번째 유령부터는 이 4개를 순환 재사용, `Ghost.modelIndex`로 선택) |
| Blue Ghost Plush | `Ghost.prefab`의 `ScaredModel` — 파워모드(도망) 중에만 활성화 |
| Riveted Metal Monster | `CeilingGhost.prefab`의 `VisualModel` (리메시로 뼈대/Animator 없어짐 — 정적 메시) |

전부 에디터에서 각 프리팹에 미리 자식으로 붙여넣어짐(`ghostVisualHeight=1.5`, `ceilingVisualHeight=1.6` 기준으로 한 번 계산해서 스케일/위치 확정, 런타임 계산 없음). `Ghost.prefab`은 `NormalModel_0`(Red)~`NormalModel_3`(Blue) + `ScaredModel`(Blue Ghost Plush)을 전부 자식으로 가지고 있고, `Ghost.UpdateVisual()`이 `modelIndex`(스폰 시 `LevelBuilder.CreateGhostAt`이 설정)에 해당하는 것만 SetActive로 켜고 나머지는 끔(파워모드 중엔 `ScaredModel`만). `CeilingGhost.prefab`은 `VisualModel`(Riveted Metal Monster) 하나만 자식으로 가지고 있음(색상 변형 없음).

## 다음에 이어서 할 만한 것 (아직 요청받지 않은 것들, 참고용)

- **(2026-08-21 추가, 다음 세션 시작하면 먼저 확인) 이번 세션 작업물도 전부 커밋 안 됨** — 콜라이더/카메라/애니메이션/글로우 등 이번 세션에서 고친 것 전부 GitHub에 아직 안 올라감(`git status` 확인해서 커밋/푸시할 것). `Assets/Screenshots/`에 디버그용 스크린샷이 많이 쌓여있으니 커밋 전에 필요 없는 것들(`_tick_forcer*`, `ceilingghost_*_check*` 등 진단용) 정리 고려.
- **천장유령 모델(Riveted Metal Monster) 메시가 애니메이션 재생 중 날개/덩어리처럼 이상하게 뻗는 문제는 "그대로 유지"하기로 사용자가 결정함** — 근본 원인은 Mixamo Auto-Rigger가 비휴머노이드 형태 모델에 스키닝을 잘못 입힌 것으로 추정(원인 분석은 위 관련 항목 참조). 재리깅하지 않는 한 못 고침 — 다음 세션에서 다시 지적받아도 "이미 조사했고 사용자가 수용하기로 한 사안"이라는 걸 먼저 확인할 것.
- 이번 세션에서 추가한 것들(유령 분리 로직 강도 `separationRadius=1.1`/`separationStrength=2.5`, 천장유령 스핀 속도 `dropSpinSpeed=2160`, 회전 속도 `turnSpeed=540`, 글로우 이미시브 배율 0.7배, Bloom intensity=0.45) 전부 짧은 Play 테스트로만 확인했고 오래 플레이하면서 느낌을 검증받지 못함
- 글로우/Bloom 수치를 사용자가 Inspector에서 직접 만지다가 실수로 흐트러뜨린 적이 있음(위 맨 위 항목 참조) — 이런 일이 또 생기면 그 항목에 적어둔 "현재(최종) 글로우 수치"로 복원할 것
- 이번 세션에서 새로 짠 스테이지 1~9 밸런스(펠릿 수 기반 맵 크기, 유령 속도 2.0, 스태미나 130, 광폭화 스테이지4 게이팅) 전체를 아직 실제 플레이로 검증 못 받음 — 특히 "유령이 이제 너무 약하게 느껴지는지" 확인 필요
- 3인칭 전진 스프린트 시 카메라 달달거림(judder)을 SphereCast로 수정했는데, 실제 플레이에서 확실히 해결됐는지 아직 확인 못 받음 — 여전히 남아있다면 `cameraCollisionRadius`를 좀 더 키우거나(0.3→0.4~0.5) easing 값도 같이 조정해볼 것
- 유령 근접 추격 관성(SmoothDamp)이 실제 플레이에서 느낌이 괜찮은지 아직 확인받지 못함
- 시야범위(10)/추격기억(3초) 수치가 실제 플레이에서 체감상 적절한지 확인 필요 — 너무 짧으면 위협이 안 느껴지고 너무 길면 예전이랑 다를 게 없음
- 새로 붙인 VARCO 모델들 크기(에디터에 구울 때 기준으로 쓴 목표 높이: 유령 1.5, 천장유령 1.6, 플레이어 body 1.0) — 스크린샷상으론 자연스러워 보였지만 실측 바운즈 계산에서 약간의 오차가 있었음(원인 미조사, 육안상 문제 없어서 넘어감). 실제 플레이해보고 너무 크거나 작으면 각 프리팹을 열어 모델 자식들의 스케일을 직접 조정할 것(이제 런타임 계산이 아니라 프리팹에 고정값으로 박혀있음)
- ~~천장유령 모델(Riveted Metal Monster)에 Animator/Controller가 있는데~~ → 2026-08-21 리메시로 뼈대/Animator가 없어짐 → **같은 날 사용자가 Mixamo로 재리깅 + Crawl/Hurricane Kick 애니메이션 적용 완료**(위 항목 참조). 완전히 해결됨.
- ~~사운드/음악 없음~~ → 2026-08-26에 21개 사운드 전부 연결 완료(위 "사운드 시스템 전면 구축" 섹션 참고). 볼륨 밸런스는 아직 실플레이 검증 전.
- 이번 세션 후반부에 새로 짠 것들(유령 추격 방향 회전 `turnSpeed=540`, 3인칭 자유 카메라 `cameraYaw`, 3인칭 이동-시 캐릭터 회전 `thirdPersonTurnSpeed=540`, 천장유령 착지/복귀 시 같은 오브젝트 재사용) 전부 코드 레벨 + 짧은 Play 테스트로는 확인했지만, 실제로 오래 플레이해보면서 느낌(회전 속도가 너무 빠르거나 느리지 않은지, 3인칭 카메라 조작감 등)을 검증받지 못함
- **(2026-08-21 추가) WebGL 빌드 마무리 필요**: 에디터 재시작 → `manage_build(action="build", target="webgl", ...)`로 재빌드 → 이번엔 `report.steps`의 에러까지 확인 → 브라우저에서 실제 로드 테스트 → itch.io 업로드
- **(2026-08-21 추가) `Packages/manifest.json`의 로컬 절대경로 패키지 의존성**(`com.ncai.varco3d.bridge`, `C:/Users/KGA01/Downloads/...`) 아직 안 고침 — 다른 컴퓨터에서 클론하면 깨질 수 있음
- **(2026-08-21 추가) Notion "3D팩맨" 페이지에 텍스처 조각보/리메시 관련 내용 아직 미반영** — 다음에 업데이트할 것
- **(2026-08-21 추가) 리메시된 모델들(1000~5000삼각형)이 실제 플레이에서 디테일이 부족해 보이는지 확인 필요** — 너무 저품질로 느껴지면 VARCO에서 폴리곤 수를 좀 더 올려서(예: 5000~10000) 다시 리메시해볼 것

## 재현/확인 방법 (Unity MCP 연결 시)

```
GenerateMazeInEditor()  # LevelBuilder 컴포넌트의 ContextMenu, 에디터 미리보기용
manage_editor(action="play")  # Play 진입
execute_code(...)  # C# 직접 실행해서 상태 확인/조작
```

Unity MCP 연결이 끊기면 다시 연결될 때까지 기다리거나 사용자에게 Unity 에디터 상태 확인을 요청하세요. 큰 에셋(usdz 리네임/재임포트 등) 작업 후에는 특히 자주 끊기니, 타임아웃 나면 바로 재시도하지 말고 `claude`/PowerShell로 Unity 프로세스가 `Responding`인지 확인하며 기다릴 것.

VARCO 3D MCP 서버(`varco-3d`)도 연동되어 있음 — 모델을 다시 생성/리메시하고 싶으면 이 서버의 워크플로 도구(`create_node`/`run_workflow`/`get_output_downloads` 등)를 쓸 수 있음. 단, 이 서버는 VARCO 3D 웹사이트에 커스텀 워크플로가 열려있는 동안에만 동작함(`list_workflow_sessions`로 확인).
