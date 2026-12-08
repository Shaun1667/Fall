# Carrot Drop 수치 (시작 값)

코드에는 수치를 넣지 않는다. 바꿀 때는 에셋 · 인스펙터를 고치고 여기도 고친다.

## 1. 토끼 · 우산 (`Tuning/PlayerTuning.asset`)
| 항목 | 값 | 이유 |
| --- | --- | --- |
| moveSpeed / groundAccel / airAccel | 6 / 60 / 15 | Pop에서 사용자가 "딱 좋다"고 한 값 |
| jumpVelocity / gravityMultiplier | 11.3 / 1.6 | 롱점프 높이 약 4 m — Pop 값 8(약 2 m)의 2배 높이 (2026-12-07 사용자 "롱점프 최대 점프력을 … 2배로") |
| jumpBufferTime / coyoteTime | 0.12 / 0.08 s | Pop 값 |
| jumpCutMultiplier | 0.32 | 오르는 중 Space를 떼면 위쪽 속도 × 0.32 — 꾹 = 롱점프(약 4 m), 살짝 = 숏점프. 점프 속도를 올린 만큼 낮춰 숏점프는 그대로 (2026-12-07 사용자) |
| padReenableRiseFraction | 0.35 | 점프 · 튕김으로 오르는 중에는 점프대 무시, 위쪽 속도가 처음의 35 % 아래(오르기 마지막 35 % 시간)부터 다시 작용 — 연속 튕김이 앞 튕김을 덮어쓰지 않게, 끝무렵엔 다음 점프대로 이어지게 (2026-12-07 사용자) |
| closedMaxFallSpeed | 18 m/s | 기획서 10장 |
| openMaxFallSpeed | 3 m/s | 기획서 10장 |
| openSlowDownTime | 0.3 s | 기획서 10장 (18 → 3까지) |
| openSideDrag | 6 m/s² | 편 채 A/D 없을 때 옆 속도 줄이기 |
| glideSideSpeed / glideAccel | 8 m/s / 20 m/s² | 걷기(6)보다 빠르게 — 플레이로 조정 |
| glideMaxFallSpeed | 4.5 m/s | 활강은 조금 더 빨리 떨어짐 — 플레이로 조정 |
| updraftAccel | 30 m/s² | 기류에 들어가면 0.5초 안에 오르는 속도에 닿게 |
| breakThroughSpeed | 10 m/s | 기획서 10장 |

## 2. 장치 (씬 컴포넌트)
| 장치 | 값 |
| --- | --- |
| 점프대 높이 (단계 1~7, `Tuning/JumpPadTuning.asset` — 씬의 JumpPadManager 인스펙터에서 고침) | 1단계 3 · 2단계 5 · 3단계 8 · 4단계 11 · 5단계 15 · 6단계 22 · 7단계 36 m (7 = 구간 바닥, 구간 40 m 위쪽까지), 전체 배율 1 |
| 점프대 색 | 1 연노랑 → 2 노랑 → 3 귤색 → 4 주황 → 5 다홍 → 6 빨강 → 7 진한 빨강 (그라데이션, 진할수록 셈) |
| 상승기류 | 오르는 속도 8 m/s, 'u' 칸: 아래층 윗면 ~ 그 층 위 4 m |
| 상승기류 오르는 속도 | 8 m/s (협곡 함정 기류 9) |
| 옆바람 | 편 우산에 -7 m/s² |
| 폭포 | 편 우산에 아래로 25 m/s², 최고 낙하 +6 m/s |
| 깜빡이는 발판 | 보임 2 / 깜빡임 0.5 / 사라짐 1.5 s, 박자 0 · 0.33 · 0.66 |
| 무너지는 발판 | 1 s 밟으면 무너짐, 뗀 뒤 2 s 유지, 3 s 뒤 다시 생김 |
| 뒤집히는 발판 | 2.5 s 정지(마지막 0.6 s 흔들림) → 0.5 s 뒤집힘 |
| 약한 발판(잎사귀) | 우산 접고 빠르게 떨어지면 뚫림 · 그 위에서 점프하면 사라짐 · 계속 밟고 있으면 1.5 s 뒤 부서짐(standBreakTime) (2026-12-07 사용자) · 4 s 뒤 다시 생김 |
| 시소 | 최대 40° · 올라서면 SmoothDamp 0.9 s(최고 60°/s)로 서서히 기욺 · 내려가면 1.4 s(최고 25°/s)로 수평 (2026-12-07 사용자 "더 기울어지게 · 서서히", 전에는 28° · 45°/s 일정 속도) |
| 폭포 안 점프 | 점프 속도 × 0.55 → 높이 약 30 % (롱점프 약 1.2 m), 우산과 상관없이 (AirCurrent.waterfallJumpScale, 2026-12-07 사용자) |
| 폭포 안 낙하 | 접은 우산: 중력 × 1.5, 최고 낙하 18 + 8 = 26 m/s / 편 우산: 아래 가속 40 m/s², 최고 낙하 3 + 12 = 15 m/s (전에는 25 · 3 + 6 = 9) (2026-12-07 사용자) |

## 3. 카메라 (`Tuning/CameraTuning.asset`)
| 항목 | 값 | 이유 |
| --- | --- | --- |
| distance | 18 m | Pop 14보다 넓게 — 아래가 더 보이게 |
| offsetY | 0 | |
| lookDistance / lookSpeed / lookReturnSmoothTime | 6 / 12 / 0.25 | Pop 값 |
| leadPerSpeed / maxLead / leadSmoothTime | 0.2 / 3.5 m / 0.4 s | 18 m/s 낙하에서 3.5 m 아래를 보게 |

## UI (RunManager · TitleScreen 인스펙터 / 모양은 Pop 값)
| 항목 | 값 | 이유 |
| --- | --- | --- |
| RunManager.sectionBannerTime | 2.5 s | 구간 이름 표시 시간 (나타남 0.25 s · 사라짐 0.5 s) |
| RunManager.titleSceneName / TitleScreen.gameSceneName | Title / Drop | 타이틀 ↔ 게임 씬 |
| 화면 기준 해상도 | 1920×1080, 가로세로 0.5 | Pop과 같음 |
| 색 · 크기 | Pop Title.unity · Mountain GameUI 값 (`UIKit.cs`) | 사용자 "Pop과 같게" (2026-12-07) |

## 4. 주인공 그래픽 (보이는 것만 — 이동 · 캡슐과 무관)
**토끼 · 우산 · 황금 당근 크기 = `Assets/_Game/Resources/HeroArt.asset` 인스펙터의 rabbitScale · umbrellaScale · carrotScale** (2026-12-07 사용자 "RabbitScale이 안보이는데 어디있어?"로 코드 상수에서 옮김). 고치면 Play 중에도, Play를 누르지 않은 Scene · Game 뷰 미리보기에도 바로 들어가고, 메뉴 Build Hero Art도 이 값을 프리팹에 넣는다. 배속은 `Editor/HeroArtSetup.cs` 상수(메뉴 Build Hero Art로 컨트롤러에 들어감), 나머지는 프리팹 인스펙터, 색 · 선은 `Art/Shaders/ToonSettings_*.asset`(고친 뒤 메뉴 Apply Toon Settings).
에디터 미리보기(`Editor/HeroArtEditPreview.cs`): Play 없이도 열린 씬의 토끼 · 황금 당근에 새 모델을 보여 준다 — 저장되지 않는 사본(HideAndDontSave), 그레이박스는 forceRenderingOff로만 숨김, 씬 파일은 바뀌지 않음. 자세는 Idle 첫 프레임 · 우산 접어 어깨에. useHeroArt를 끄면 미리보기도 그레이박스. Play에 들어갈 때 지우고 나오면 다시 만든다. 이상하면 메뉴 Carrot Drop/Setup/Refresh Hero Art Edit Preview.
| 항목 | 값 | 이유 |
| --- | --- | --- |
| HeroArt.rabbitScale | 1.6 | 모델 키 1 m(귀 포함) → 1.6 m. 머리 꼭대기가 캡슐(키 1.2 m) 꼭대기쯤, 귀는 그 위로 |
| HeroArt.umbrellaScale | 1.5 | 편 지름 약 1.3 m · 접은 길이 약 1.75 m. 1.8은 접어 들었을 때 토끼보다 너무 길었음 |
| HeroArt.carrotScale | 1.7 | 부모(1.2) × 1.7 → 키 약 2 m, 그레이박스 캡슐과 비슷한 크기 |
| WalkSpeed / RunTimeScale | 1.2 m/s / 1.7배 | Locomotion 블렌드: 0 = Idle, 1.2 = Walk, moveSpeed(6) = Run × 1.7 (눈대중) |
| FlailTimeScale / LandTimeScale | 2.4 / 1.6 | 뒤집힘 = Fall 클립 빠르게, 착지 = Landing 10~45프레임 빠르게 |
| RabbitModelVisual.sideYaw / floatYaw | 115° / 135° | 90 = 완전 옆, 180 = 카메라 쪽. 얼굴이 조금 보이게, 떠 있을 때는 더 |
| turnSpeed / crossFade / speedDamp | 900°/s / 0.12 s / 0.08 s | |
| fallVSpeed | -7 m/s | 이보다 빨리 떨어지면 점프 자세 → 낙하 자세 |
| landMinAirTime / landTime / landSquash | 0.35 s / 0.28 s / 0.22 | 짧은 점프에는 착지 동작 없음. 움직이면 바로 끊김 |
| morphTime | 0.1 s | 우산 펴고 접는 모양 (그레이박스 0.12와 비슷) |
| overheadGrip | (0.36, 0.16, -0.1) m | 편 우산을 잡는 손 자리: 바라보는 쪽으로 0.36 · 가슴 높이 — 얼굴을 가리지 않게 |
| carryTilt / carryOffset | 55° / (0, -0.02, 0.05) | 접은 우산을 어깨에 걸친 각도 |
| flipWobbleDegrees / flipWobbleRate / flipLean | 10° / 17 / 18° | 뒤집힌 우산 흔들림 |
| blockedXHeight | 0.85 m | 빨간 X 자리(손잡이에서 우산 축 위로) |
| GoldenCarrotVisual.haloSize / pulse / pulseRate | 5 m / 0.18 / 2.2 | 후광 크기 · 숨쉬기 |
| haloColor / lightIntensity / 조명 range | (1, 0.82, 0.25, 0.75) / 14 / 9 m | 어두운 바닥에서 보물처럼 |
| 툰 설정 (토끼) | Pop 날다람쥐 값(shadeEdge 0.56 · rim 0.4 · 선 1.5 px), 노멀 0 | Pop과 같은 느낌. 노멀맵은 안 씀 |
| 툰 설정 (황금 당근) | rim 1.1 · ambient 0.9 · 색 배율 (1.25, 1.15, 0.85) | 금빛이 번쩍이게 |

## 5. 레벨 그래픽 (보이는 것만 — 콜라이더 · 판정 · 물리와 무관)
**켜고 끄기 · 값 = `Assets/_Game/Resources/LevelArt.asset` 인스펙터** (2026-12-07). `useLevelArt`를 끄면 전부 그레이박스로 돌아가고, `platforms`(발판 · 점프대 · 장치 · 가시 · 바퀴) · `effects`(상승기류 · 옆바람 · 폭포) · `backgrounds`(구간 배경)를 따로 끌 수 있다. 고치면 Play 중에도, Play를 누르지 않은 Scene · Game 뷰에도 바로 다시 그린다.
방식: 그레이박스 상자는 그대로 두고 렌더러만 `forceRenderingOff`로 숨긴 뒤, 같은 자리에 그래픽을 따로(`LevelArt (generated)` 아래, 편집 중에는 저장되지 않는 DontSave) 만들어 매 프레임 위치 · 회전 · 크기 · 보임을 따라가게 한다 (`Scripts/Game/LevelArtRuntime.cs`). 그래서 깜빡임 · 무너짐 · 눌림 · 회전이 그대로 보이고 씬 파일은 바뀌지 않는다. 무엇으로 그릴지는 이름이 아니라 붙은 스크립트로 정한다(JumpPad → 점프대 …, 스크립트 없는 단단한 상자 → 높이로 고른 구간 발판). 발판은 크기가 제각각이라 모델이 아니라 **미터 단위로 반복되는 타일 텍스처 + 윗면 띠**로 그린다 — 늘려도 무늬 크기가 같다.
에셋을 다시 만들 때: 메뉴 Carrot Drop/Setup/Build Level Art (고친 값 보존) · Build Level Art (reset values) (아래 시작 값으로). 미리보기가 이상하면 Refresh Level Art Edit Preview. Scene 뷰에서 그래픽을 클릭하면 그 아래 진짜 발판이 선택된다.
| 항목 | 값 | 이유 |
| --- | --- | --- |
| skins[].tile | 구간 발판 3 m(나무 2.5) · 점프대 3 · 장치 2 · 컨베이어 1 · 벽 4 | 텍스처 한 장이 덮는 길이. 게임 카메라(1 m ≈ 43 px)에서 무늬가 알아보일 크기 |
| skins[].capHeight / capOverhang | 0.2 m(구름 0.24 · 밭 0.3 · 점프대 0.16 · 이동 발판 0.14 · 깜빡이 0.12) / 0.07 m | 윗면 띠. 띠 윗면 = 콜라이더 윗면이라 서는 높이는 그대로. 띠 색으로 "밟는 면"이 읽힌다 |
| 구간 발판 스킨 | 구름(흰 구름) · 나무(껍질 + 풀색 띠) · 협곡(사암 + 모래색 띠) · 동굴(돌 + 이끼색 띠) · 뿌리(흙 + 황토 띠) · 밭(흙 + 풀색 띠) | sections[].ledgeSkin — 발판 윗면 높이가 드는 구간으로 고른다 |
| 점프대 | 회색 화살표(위쪽) 타일 × 단계 색(JumpPadTuning) | 색 = 단계라는 규칙을 그대로. padColorLift 0.1(조금 밝힘) |
| 장치 색 | 깜빡이 = 청록 수정, 무너짐 = 금 간 연한 사암, 이동 = 널빤지 + 푸른 띠, 시소 = 초록 널빤지, 회전 = 주황 널빤지, 뒤집힘 = 보라 널빤지, 컨베이어 = 어두운 띠 + 노란 화살표(미는 쪽으로 흐름), 잎 = 초록 잎맥 | 그레이박스에서 쓰던 색 약속을 유지 (재질 `Art/Level/Materials/M_LA_*.mat`의 _BaseColor로 고침) |
| thornSpacing / thornSize | 3 m / 1.35 | 가시 영역(상자)을 덤불로 채우는 간격 · 크기(간격 대비). 빈틈이 없어야 "닿으면 안 됨"이 읽힌다 |
| wheelScale / wheelTint | 1 / (0.45, 0.44, 0.5) | 바퀴 지름 = 그레이박스 원판 지름. 뒤에 있는 장식이라 어둡게 — 밟는 칸과 헷갈리지 않게. 칸이 도는 각도에 맞춰 돈다 |
| updraftColor / crosswindColor / waterColor | (0.8, 1, 0.95, 0.5) / (1, 1, 1, 0.5) / (0.45, 0.75, 1, 0.6) | 영역 색. 알파 = 전체 진하기 |
| updraftFlowSpeed / crosswindFlowSpeed / waterFlowSpeed | 5 / 7 / 9 m/s | 줄무늬가 흐르는 빠르기(보이는 것만). 방향 = 실제로 미는 방향 |
| waterFrontAlpha | 0.18 | 폭포를 토끼 앞에도 한 겹. 0.3은 발판 색이 흐려져 낮춤 |
| backdropZ / skyZ | 24 m / 90 m | 배경 그림 · 하늘 판 깊이. 진짜 깊이라 카메라가 움직이면 저절로 느리게 흐른다(패럴랙스 약 0.43) |
| backdropOverlap | 9 m | 구간 경계에서 위아래 그림이 겹쳐 섞이는 높이 |
| backdropBrightness / backdropDesaturate / backdropHaze | 0.72 / 0.35 / 0.25 | 배경은 발판보다 어둡고 흐리게 — 밟을 수 있는 것과 헷갈리지 않게. 구름 마을만 backdropTint 1.3(너무 잿빛이라) |
| sections[].skyColor | 하늘 (0.62, 0.8, 0.95) → 숲 (0.34, 0.5, 0.4) → 협곡 (0.8, 0.62, 0.48) → 동굴 (0.2, 0.3, 0.38) → 뿌리 (0.25, 0.18, 0.14) → 밭 (0.42, 0.32, 0.14) | 맨 뒤 색. 내려갈수록 어두워지고 구간 사이는 섞인다. 카메라 배경색은 건드리지 않는다(큰 판이 가림) |
| propsPerSection / propZ / propHeight / propTint | 7 / 7 ~ 16 m / 9 ~ 16 m / (0.55, 0.56, 0.62) | 배경 소품(투명 그림). sections[].props가 비어 있어 지금은 안 나온다 — 그림을 넣으면 플레이 면 뒤에 흩어 놓는다 |
| 툰 설정 (발판 `ToonSettings_Level`) | shadeEdge 0.42 · ambient 0.75 · rim 0 · 선 1.6 px | 넓은 면이 얼룩지지 않게 부드럽게, 림 없음 |
| 점프대 padBodyFromSection / padBandHeight / padBandOverhang | **끔** / 0.25 m / 0.08 m | (2026-12-07 사용자: 지형에 묻히면 찾기 어렵고 헷갈려서 다시 끔 — 몸통 전체가 단계 색 + 화살표로 눈에 띄게. 옵션은 남김) 켜면: 몸통(옆 · 아래)은 그 구간의 발판 스킨 — 점프대로 쌓은 기둥 · 블록이 지형처럼 보이게. 단계 색은 윗면 띠에만. 띠 0.25 m ≈ 게임 카메라에서 10 px, 옆에서도 단계가 읽힌다. 끄면 예전처럼 몸통 전체가 단계 색 |
| padArrows / padArrowTile / padTopTint / padColorLift | 켬 / 3 m / 흰색 / 0.1 | 윗면 화살표 무늬(끄면 색만) · 무늬 크기 · 단계 색에 곱하는 색 · 밝히기 |
| 상승기류 재질 `M_LA_Updraft` (_Sway / _SwayFreq / _Tile / _EdgeFade) | 1.1 m / 0.38 / 11 m / 1.5 m | 휘어 오르는 바람 줄기(S자로 흔들리고 살짝 말림, 끝이 가늘어지는 줄기 텍스처 T_WindWisps). 비처럼 보인다는 피드백으로 바꿈. 폭포(`M_LA_Water`)는 _Sway 0 — 곧게 아래로, 더 파랗게. 재질 인스펙터에서 고침 |
| padArrowTile (점프대 화살표 간격) | 3 m | 무늬 한 장(엇갈린 4 × 4칸에 화살표 8개)이 덮는 길이 — 화살표 폭 약 0.6 m, 옆 화살표까지 1.5 m. 2026-12-07 사용자 "화살표가 너무 촘촘" → 수를 절반으로(엇갈려 비움). 더 띄우려면 값을 키운다(화살표도 같이 커짐). 몸통 전체 · 윗면 띠 모두 이 값 |
| padArrowScrollSpeed | 0.7 m/s | 점프대 화살표가 위로 흐르는 빠르기(0 = 멈춤, 2026-12-07 사용자). 옆면은 위(+Y, 튕기는 방향), 윗면은 화면 안쪽(+Z)으로. 차분하게 — 화살표 한 칸(1.5 m)을 2초쯤에. 툰 셰이더의 _ScrollSpeed(기본 0)를 점프대에만 넣어 다른 발판은 흐르지 않는다 |
| animateEditPreview | 켬 | Play 없이도 흐르는 무늬가 움직이게 에디터 화면을 초당 약 20번 다시 그림. Scene 뷰는 툴바의 Always Refresh(Animated Materials)가 켜져 있어야 셰이더 시간이 흐른다 |
