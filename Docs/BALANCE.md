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
