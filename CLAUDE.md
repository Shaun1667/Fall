# Carrot Drop (Fall)

기획서: https://app.notion.com/p/42e74e10a76481cd91ffc029cc347a6f (Notion, "Carrot Drop — 3D 우산 낙하 게임 기획")
Unity 프로젝트 폴더: `Fall/` (Unity 6000.3.25f1, URP 17.3, Input System). 게임 코드 · 에셋은 `Fall/Assets/_Game/` 아래.

## 규칙
- 결정은 기획서 16장 "결정 목록"이 기준. 바뀌면 기획서와 TASKS.md에 날짜 · "사용자"를 적는다.
- 키 입력은 `Carrot.Input.GameInput` 한 곳에서만 읽는다 (Pop과 같음).
- 수치는 코드에 넣지 않는다: 토끼 · 카메라 = `Assets/_Game/Tuning/*.asset`, 장치 = 씬 컴포넌트 인스펙터. 시작 값과 이유는 `Docs/BALANCE.md`.
- 보이는 것(Visual · Marker · HUD)은 PlayerController 상태만 읽고 규칙을 건드리지 않는다.
- 만드는 메뉴: `Carrot Drop/Setup/Create Tuning Assets`(없을 때만 만듦), `Carrot Drop/Setup/Build Drop Scene`(Drop.unity를 **덮어씀** — 손으로 고친 뒤에는 실행하지 않는다).
- 테스트는 Claude가 쓰고 사용자가 실행한다.
- 커밋: `MM.DD/Phase-항목/PascalCase`, 항목마다 하나, 작업 브랜치에서. "main에 병합하고 푸시" = fast-forward 병합 · 푸시 · 브랜치 삭제.
- 커밋하지 않는 것: manifest.json의 Claude Hand · MCP for Unity 줄, `manifest.json.claude-hand.bak`, packages-lock.json, Unity가 스스로 바꾼 설정 파일.

## 맵 크기
Pop Mountain과 같다: 폭 89 m (x -44.5 ~ 44.5), 높이 213 m (y 0 ~ 213). 위에서 아래로 내려간다.
구간 5개 × 40 m (210→170→130→90→50→10) + 황금 당근밭(10→0). 중간형 (2026-12-07 사용자 "지금 맵 구성과 이전 맵 구성 딱 중간 느낌으로"; 같은 날 빽빽한 층형을 해 봤다가 "너무 난잡하다"로 되돌림): 구간마다 위 20 m 트인 공중(발판 · 장치) → 가운데 점프대 층(돌 절반쯤) → 아래 20 m 트인 공중 → 바닥 층. 점프대 세기는 단계 1~7, 높이는 JumpPadManager 인스펙터에서. 그 전 싱크홀형은 구간마다 10 m 간격 층 4개, 층 = 4 m 칸 22개(`CarrotDropBuilder.Row` 칸 기호 문자열). 거의 다 점프대이고 안전한 돌 · 구멍 · 장치로 내려간다. 점프대 세기는 색(민트 4 · 파랑 8 · 보라 11 · 분홍 21 · 빨강 36 m). 맨 아래 층 = 빨강 + 다음 구간 구멍 하나.
