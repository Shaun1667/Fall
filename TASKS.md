# Carrot Drop 작업 기록

## 2026-12-07 시작 (브랜치 phase1-core)
- 사용자: "이 기획서 대로 개발 들어가줘 이전에 Pop 했던 맵 크기로 제작해줘"
- Claude Hand 설치(`unity-install`): MCP for Unity v10.3.0 + Claude Hand Tools를 manifest.json에 더함 (커밋하지 않음)
- 코드 (`Fall/Assets/_Game/`)
  - `Scripts/Input/GameInput.cs` — A/D · Space · W/S · Esc
  - `Scripts/Player/PlayerController.cs` — 이동 · 점프(버퍼 · 코요테, Pop 값) · 우산(공중 Space 누르는 동안, 점프 뒤 한 번 떼야 펴짐) · 활강 · 상승기류(타는 동안 못 접음) · 점프대 · 뒤집힘(착지까지) · 약한 발판 뚫기 · 움직이는 발판 함께 이동
  - `PlayerTuning` · `PlayerState`(Grounded/Falling/Floating/Lifted/Bounced) · `RabbitVisual`(그레이박스) · `LandingMarker`(떨어질 자리)
  - `Scripts/Level/` — JumpPad · Updraft · AirCurrent(옆바람 · 폭포) · UmbrellaHazard(가시 · 벌집) · WeakPlatform · MovingPlatform(좌우 · 상하 · 관람차) · RotatingPlatform(회전 · 뒤집힘) · SeesawPlatform · ConveyorPlatform · BlinkingPlatform · CrumblingPlatform(밟은 시간 2초 유지) · CarrotPickup(황금 = 클리어)
  - `Scripts/Camera/` — CameraFollow(Pop 방식 + 속도 앞보기) · CameraTuning
  - `Scripts/Game/RunManager.cs` — 시간 · 깊이 · 구간 이름 · 일시정지 · 클리어 · 최고 기록(PlayerPrefs)
  - `Editor/CarrotDropBuilder.cs` — 튜닝 에셋 · Drop 씬 그레이박스 (Pop 맵 크기)
- 점프 높이 조절 (사용자 "점프키를 꾹 누르면 롱점프, 살짝 누르면 숏점프"): 오르는 중 Space를 떼면 위쪽 속도 × jumpCutMultiplier(0.45). 점프대에는 적용 안 함
- 점프대로 솟을 때 아래에서 뚫고 올라가기 (사용자 "점프대에 닿아서 밑에서 위로 올라갈 때는 충돌 판정이 없이 발판 위로"): 솟는 동안 머리 위 발판과의 충돌을 끄고(IgnoreCollision), 발이 윗면 위로 올라가면 되돌려 그 위에 내려앉는다. 바깥 벽 · 발밑은 제외. 일반 점프에는 적용 안 함
- 맵 구조 변경 (사용자 영상 링크 + "이 게임 맵구조 참고해서 수정해봐" — 영상 제목 "싱크홀, 내려가는 게임", 《Into the Sinkhole》로 보고 공개 설명을 참고): 구간마다 10 m 간격 층 4개, 층 = 4 m 칸 22개 문자열. 거의 다 점프대(색 = 세기) + 안전한 돌 · 높은 돌(활강 출발) · 구멍. 잘못 밟으면 위층으로, 위층도 점프대면 또 — 여러 층이 밀려남. 구간별 장치(구름 발판 · 잎 · 시소 · 원판 · 무너짐 · 상승기류 구멍 · 옆바람 · 바람개비 · 뒤집힘 · 폭포 · 통나무 · 물레방아 5개 · 컨베이어 · 가시 · 깜빡이 · 벌집 · 관람차)
- 맵 구조 다시 (2026-12-07 사용자 "지금 맵 구성과 이전 맵 구성 딱 중간 느낌으로 다시 맵 배치 해볼 수 있어?"): 중간형 — 구간마다 위 20 m 트인 공중(이전 맵의 발판 · 장치) → 가운데 점프대 층 하나(돌 절반쯤, 돌 사이 점프대는 한 칸 4 m까지, 가운데 층 점프대는 보라 11 m) → 아래 20 m 트인 공중(장치 · 발판이 출구로 이어짐) → 빨강 바닥 층 + 출구 하나. 싱크홀형 플레이 테스트에서 막혔던 층 60 물레방아 · 층 110 막다른 돌은 이 배치에 없음. 싱크홀형 빌더는 scratchpad에만 사본
- 빽빽한 층형 (2026-12-07 사용자 "발판이 3배, 점프대가 3배 점프대 종류도 1단계부터 7단계까지 … 매니저 스크립트 … Inspecter창에서 조절" · "디버그 창에서 순간이동 버튼" · "상승기류도 지금의 4배"): 구간마다 5 m 간격 층 7개 + 바닥 층. 돌 150 + 장치(중간형 약 52 → 약 3배), 점프대 109(36 → 3배, 단계 1~7), 상승기류 28줄(4 → 7배). JumpPadManager(씬) + JumpPadTuning(에셋)으로 단계별 높이 · 색 · 전체 배율을 인스펙터에서, 실행 중에도 다음 튕김부터 반영. Carrot Drop/Debug Window: 구간별 지점 버튼 · 좌표 · 선택한 오브젝트 위 · Scene 뷰 Shift+클릭 순간이동. 길은 우산 활강 · 한 칸 점프 · 기류만으로 이어지는지 격자로 확인함(플레이 확인은 아직)
- 빽빽한 층형 되돌림 (2026-12-07 사용자 "미안해 당근 드롭 게임 이전으로 돌려줘 지금은 너무 난잡하다"): 맵 배치는 중간형으로 되돌림. 중간형 점프대는 4단계(11 m) · 바닥 7단계(36 m)로 옮겨 높이는 그대로. JumpPadManager(단계별 점프력 인스펙터) · Debug Window(순간이동)는 남김 — 지점은 중간형 위치. 빽빽한 층형 빌더는 scratchpad에만 사본
- 레벨 프리팹 (2026-12-07 사용자 "맵 커스텀으로 다시 잘 배치할 수 있도록 점프대 1단계부터 7단계까지 프리팹으로" · "깜빡이는 발판이랑 완전 엇박으로 작동하는 깜빡이는 점프대" · "이동하는 점프대"): 메뉴 Carrot Drop/Setup/Create Level Prefabs → `Assets/_Game/Prefabs/Level/` JumpPad_L1~L7 · BlinkPlatform · BlinkJumpPad_L1~L7(같은 날 "움직이는 점프대랑 BlinkJumpPad 도 단계별로" — BlinkingPlatform.offbeat — 같은 시간 · phase의 BlinkPlatform이 사라져 있는 1.5초만 나타남, 끝 0.5초 깜빡임) · MovingJumpPad_L1~L7(좌우 8 m · 6초 왕복) — 모두 22개. 상자 4×1×4, 피벗 가운데. JumpPad 단계를 바꾸면 색도 매니저 색으로 바로(MaterialPropertyBlock). 확인: 엇박 8초 동안 둘 다 켜짐 · 꺼짐 0번, 이동 점프대 0~8 m 왕복 · 11.4 m 튐, L1 · L7 색 = 튜닝
- 일반 당근 수집 뺌 (2026-12-07 사용자 "당근 먹는거 없어도 돼 빼줘"): RunManager 당근 개수 · HUD · 클리어 화면에서 뺌, CarrotPickup은 황금 당근 전용(닿으면 클리어), 빌더 Carrot() 지움, 열린 Drop 씬의 Carrot_* 오브젝트는 Undo로 지움(씬은 사용자가 저장)
- 잎사귀 · 시소 (2026-12-07 사용자 "leaf의 경우 점프하면 사라지게" · "시소는 … 더 기울어지게 … 서서히"): PlayerController가 점프할 때 밟던 발판(코요테 포함)이 WeakPlatform이면 Break · 계속 밟으면 1.5 s 뒤 Break(WeakPlatform이 IStandable, "잎사귀 그냥 밟고 있으면 1.5초 뒤에 부숴지게") / SeesawPlatform 28° → 40°, MoveTowards 일정 속도 → SmoothDamp(기울기 0.9 s · 돌아오기 1.4 s). 씬의 시소 인스턴스 값도 새 값으로
- 상승기류 통과 (2026-12-07 사용자 "상승기류로 올라갈 때에도 블록 통과해서 올라가지도록 해줘 올라가는것만 통과야"): 점프대 솟기와 같은 PassThroughAbove · RestorePassThrough를 우산 편 채 기류 안에서 오를 때도 씀. 내려올 때는 막힘
- 모든 발판 한쪽 통로 (2026-12-07 사용자 "그냥 무조건 아래에서는 위로 뚫고 올라갈 수 있게 해줘 위에서는 아래로 못내려가고"): 위로 오르는 동안(v.y > 0)이면 무엇이든 PassThroughAbove — 일반 점프도 머리 위 발판을 뚫고 올라감. 아래로는 막힘. 옆벽(밑면이 토끼 가운데보다 아래)은 그대로
- 옆에서도 통과 (2026-12-07 사용자 "옆에서도 뚫리게 해줘"): 발판은 위에서만 단단함. PassThroughSides(OverlapCapsule) — 몸 가운데에서 가장 가까운 점이 발 + 0.25 m보다 위면 충돌을 끔, 발판 속에 있는 동안은 유지, 발밑이 되거나 멀어지면 되돌림. 바깥 벽(이름 Wall_) · 지금 밟는 발판 · 오목 메시는 제외
- 발판 뚫고 추락 수정 (2026-12-07 사용자 "가끔씩 발판을 뚫고 아래로 추락하는 현상이 있어 수정해줘"): 판정을 '몸 가운데에서 가장 가까운 점' 대신 '토끼 발 자리의 실제 윗면(가운데 · 양옆 레이)'으로. 뚫던 발판 꼭대기에서 발이 윗면보다 0.35 m 안쪽 아래로 오르기가 끝나면(vy ≤ 2) 윗면에 올려 세움 — 꼭대기에서 살짝 덜 올라가 발판 속에 남아 아래로 빠지던 것. 오르는 동안은 꺼 둔 충돌 유지
- 기류 안 우산 잠금 없앰 (2026-12-07 사용자 "상승기류 에서도 우산 접을 수 있게 변경해줘"): 기류 안에서도 Space를 떼면 접힘 → 바로 떨어짐. UmbrellaLocked는 늘 false(HUD · 색 코드 호환)
- 점프대 옆에서 닿아도 튕김 (2026-12-07 사용자 "점프대에 옆에서 닿았을 때에도 작동하게 해줘"): 옆 · 아래 통과 판정에서 몸 캡슐과 0.05 m 안으로 닿은 점프대면 다음 스텝에 윗면을 밟은 것과 같이 튕김. 같은 점프대는 0.4초에 한 번
- 폭포 안 점프 약화 (2026-12-07 사용자 "폭포에서는 점프도 잘 안되게 해줘"): AirCurrent.waterfallJumpScale 0.55(아래로 미는 바람만) — 점프 속도 × 0.55, 높이 약 30 %(롱점프 4 m → 약 1.2 m). 우산과 상관없이
- 오르는 중 점프대 무시 (2026-12-07 사용자 "이전 점프의 힘이 남아있으면 점프대 작용이 안되도록" · "끝까지 적용하지는 말고 끝에 어느정도는 다른 발판 적용이 되도록"): 점프 · 튕김으로 오르는 동안 위쪽 속도가 처음 속도 × padReenableRiseFraction(0.35)보다 크면 점프대(윗면 · 옆 · 아래)를 무시. 오르기 마지막 35 % 시간 · 내려올 때는 작용. 상승기류로 오르는 것은 해당 없음
- 폭포 낙하 빠르게 (2026-12-07 사용자 "폭포 안에서는 일반 낙하속도도 빨라지게 해줘 폭포 안에서 우산을 펴면 더 빨리 떨어지게"): 접은 채 = 중력 × 1.5 · 최고 낙하 18 → 26 m/s (AirCurrent.waterfallClosed*), 편 채 = 아래 가속 25 → 40 · 최고 낙하 3+6 → 3+12 m/s (빌더 · 씬 Waterfall 값)
- 위아래 점프대 (2026-12-07 사용자 "폭포 구역에 쓸 위아래로 움직이는 점프대 … 타이밍 등을 Inspector에서 설정"): 프리팹 LiftJumpPad_L1~L7 (offset 0,8,0 · period 4 · 양 끝 멈춤 1 s). MovingPlatform PingPong에 waitAtStart · waitAtEnd · goShare(가는/오는 시간 비율) · smooth 추가 — 기본값이면 예전 움직임과 같음
- 점프대 무시 구간 단계별 (2026-12-07 사용자 "점프대 한번 점프하고 다른 점프대 판정 안되는 부분 JumpPadManager에 Inspector로 조절 가능하게 … 단계별로"): JumpPadTuning.Level.ignoreRiseShare(오르는 시간 중 무시 비율, 기본 65 % = 예전 0.35와 같음). JumpPadManager 인스펙터 표에 '무시 구간 %' · '무시 높이' 열. 일반 점프 뒤는 PlayerTuning.padReenableRiseFraction 그대로
- 가시 안 우산 금지 (2026-12-07 사용자 "Thorns_-18_45 가시 안에서는 항상 우산을 못펼치게"): UmbrellaHazard.blockWhileInside — 켜면 영역 안에 있는 동안 착지 여부와 상관없이 우산을 못 폄(뒤집힘과 별개, 나가면 바로 다시 펼 수 있음). Thorns_-18_45만 켬
- 빠른 상승 중 멈춤 수정 (2026-12-07 사용자 "7단계 점프패드 무시구간 100인데 중간에 자꾸 멈춰 다른 점프패드에 영향"): PassThroughAbove — 캐스트가 닿은 점이 몸 가운데보다 위면 통과(기운 점프대 밑면에 미끄러지던 것). RestorePassThrough — 오르는 중에는 발이 윗면 + PassAboveClear(0.3 m) 넘을 때까지 충돌 복원 안 함(막 지난 윗면을 착지로 읽어 무시 구간이 풀리던 것)
- 다음: Unity에서 컴파일 확인 → Build Drop Scene → Play로 체크리스트(기획서 15장) 확인 → 사용자 플레이 → 수치 · 배치 조정

## 할 일
- [ ] 🔴 컴파일 · Drop 씬 만들기 · Play 확인
- [ ] 🔴 사용자 플레이로 우산 · 활강 수치 맞추기
- [ ] 🟡 구간별 발판 테마 · 배치 다듬기, 점프대를 밟지 않고 내려가는 길 구간마다 확인
- [ ] 🟡 타이틀 · 일시정지 메뉴 · 클리어 화면 (Pop에서 가져오기)
- [ ] 🟡 토끼 모델 · 동작 (VARCO 3D → Blender → Mixamo), 툰 셰이더
- [ ] 🟡 사운드 · BGM (VARCO Sound)
- [ ] 🟢 모바일 터치
