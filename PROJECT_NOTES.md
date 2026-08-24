# 3D Pac-Man (My_project) — 작업 기록

이 문서는 지금까지 Claude와 함께 진행한 작업 내역을 정리한 것입니다. 다른 세션/대화에서 이어서 작업할 때 이 문서를 먼저 공유해주세요.

## ⚠️ 지금 세션 상태 (2026-08-21 세션 끝, 다음 세션 시작하면 먼저 확인)

- **글로우 라이팅 작업은 완료 + 커밋/푸시까지 끝남**(아래 항목 참고, GitHub `71978d9`). Notion "3D팩맨" 프로젝트 기록 페이지도 이번 세션 내용으로 업데이트 완료.
- **진행 중이던 것(아직 시작 안 함)**: 사용자가 참고 이미지(SANDBOX "FPS-MAN" 게임 — 네온 블루 라인 벽 + 헥사곤 바닥 타일 + 유령/펠릿이 있는 트론(TRON) 스타일 3D 팩맨 아레나 스크린샷)를 보여주며 "VARCO 3D로 이런 맵/머티리얼을 만들 수 있는지, 지금 맵에 붙이면 간단할지, 어긋나거나 이상해질지"를 물어봄. Claude가 코드(`LevelBuilder.cs`) 확인 후 답변한 내용:
  - 미로는 매 Play마다 절차적 랜덤 생성이라 VARCO에게 "완성된 맵"을 통째로 만들어달라고 하는 건 안 맞음 — 대신 VARCO의 이미지 생성 기능으로 네온 라인 벽 텍스처 + 헥사곤 바닥 텍스처 "이미지"를 만들어서, `LevelBuilder.BuildMaterials()`가 코드로 만드는 지금의 flat-color `wallMaterial`/`floorMaterial`(둘 다 URP/Lit, 텍스처 없이 단색만 씀, `LevelBuilder.cs:111`~)에 BaseMap+Emission으로 갈아끼우는 방향을 제안함.
  - 벽은 셀 하나당 고정 크기 큐브가 반복 생성되는 구조(`LevelBuilder.cs:335` 근처)라 텍스처를 타일링해도 안 어긋남.
  - 바닥/천장은 미로 전체를 감싸는 거대한 단일 큐브 하나(`LevelBuilder.cs:313`,`320`)라서, 스테이지마다 크기가 달라짐 — 헥사곤 패턴을 씌우려면 UV 타일링 배율(`material.mainTextureScale` 등)을 그때그때 실제 바닥 크기에 비례하도록 코드로 계산해줘야 함(안 하면 스테이지마다 패턴이 늘어나거나 눌림). 몇 줄 추가 정도라 큰 장애물은 아님.
  - **사용자가 아직 진행 여부를 확정하지 않음** — 다음 세션에서 "그거 진행하자"고 하면 위 방향(VARCO 이미지 생성 → 텍스처 임포트 → `BuildMaterials()` 수정)으로 시작하면 됨.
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
- 유령: 반지름 0.6, 키 2.6 / 기본속도 **2.0**(걷기속도 2.2보다 살짝 느림 — 스태미나 락아웃 중에도 거리가 안 좁혀지게 하려는 의도적 설계, 위 교훈 7번 참조), catchRadius 0.9. 같은 칸에서 플레이어를 직진 추격할 때 `Vector3.SmoothDamp`로 약간의 회전 관성(`directChaseSmoothTime=0.12`). 광폭화(`berserkStartStage=4`부터, 최대 +50%→속도 3.0)는 스테이지 4 이전엔 비활성.
- 스태미나: 최대**130**, 드레인 28/s, 회복 **7**/s, 0이 되면 15% 찰 때까지 스프린트 잠금
- 안개: Linear, 5~16유닛에서 어두워짐
- **스테이지별 점수 펠릿 목표(`pelletCountByStage`)**: 1=30, 2=50, 3=80, 4=100, 5=120, 6=150, 7=170, 8=190, 9=210 (스테이지 10 이상은 9의 값 유지, 무한 반복). 파워펠릿=목표의 10%, 스태미나펠릿=목표의 30%. **맵 크기(rooms)는 이 목표치에서 역산**(`RoomsForOpenCellTarget`) — 실제 배치되는 펠릿 수는 안전 마진 때문에 목표보다 대략 10~16% 더 많게 나옴(의도된 동작).
- 유령 수: 스테이지 1에 4마리, 스테이지당 +1마리(9마리째면 12마리). 천장유령: 스테이지 1에 1마리, 2/4/6/8마다 +1(스테이지9엔 5마리).
- **유령 시야/추격 시스템**: `visionRange=10`(수평 거리, 이 범위 안에 플레이어가 들어오면 추격 시작), `chaseMemoryDuration=3`초(범위를 벗어나도 이 시간 동안은 마지막 위치 기억하고 계속 추격, 그 후엔 `Wander()`로 전환). 같은 셀에 있을 때의 직진 추격(`inPlayerCell`)은 시야와 무관하게 항상 작동(바로 붙어있는데 "안 보인다"는 건 부자연스러워서 예외).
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
- 사운드/음악 없음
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
