using System.Collections.Generic;
using Carrot.CameraSystem;
using Carrot.Game;
using Carrot.Level;
using Carrot.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Carrot.EditorTools
{
    /// <summary>
    /// Carrot Drop 그레이박스 만들기.
    /// - Carrot Drop/Setup/Create Tuning Assets: 튜닝 에셋이 없을 때만 BALANCE.md 시작 값으로 만든다 (있으면 그대로 — 인스펙터에서 고친 값 보존).
    /// - Carrot Drop/Setup/Build Drop Scene: Assets/_Game/Scenes/Drop.unity를 새로 만든다 (있으면 덮어씀 — 손으로 고친 씬이 있으면 실행하지 말 것).
    /// 맵 크기는 Pop Mountain과 같다: 폭 89 m(x -44.5 ~ 44.5), 높이 213 m(y 0 ~ 213). 위(구름 마을)에서 아래(황금 당근밭)로 내려간다.
    /// 구간 5개 × 40 m + 당근밭 10 m. 구간마다 위 20 m 공중 → 가운데 점프대 층 → 아래 20 m 공중 → 바닥 층 (중간형, 아래 "구간" 설명), 바닥 층 = 7단계 점프대 + 다음 구간 구멍 하나.
    /// - Carrot Drop/Debug Window: Play 중 순간이동 (CarrotDebugWindow)
    /// </summary>
    public static class CarrotDropBuilder
    {
        const string Root = "Assets/_Game";
        const string ScenePath = Root + "/Scenes/Drop.unity";
        const string TuningDir = Root + "/Tuning";
        const string MatDir = Root + "/Materials";

        public const float HalfWidth = 44.5f;   // Pop Mountain 폭 89 m
        public const float MapTop = 213f;       // Pop Mountain 정상 213 m
        const float Depth = 4f;                 // 발판 깊이 (z -2 ~ 2)

        static Transform _parent;
        static JumpPadTuning _padTuning;
        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        [MenuItem("Carrot Drop/Setup/Create Tuning Assets")]
        public static void CreateTuningAssets()
        {
            EnsureFolder(TuningDir);
            LoadOrCreatePlayerTuning();
            LoadOrCreateCameraTuning();
            LoadOrCreateJumpPadTuning();
            AssetDatabase.SaveAssets();
            Debug.Log("[CarrotDrop] 튜닝 에셋 준비 완료: " + TuningDir);
        }

        static PlayerTuning LoadOrCreatePlayerTuning()
        {
            string path = TuningDir + "/PlayerTuning.asset";
            var t = AssetDatabase.LoadAssetAtPath<PlayerTuning>(path);
            if (t != null) return t;
            t = ScriptableObject.CreateInstance<PlayerTuning>();
            // BALANCE.md 1번 시작 값 (이동 · 점프 · 중력 = Pop 값)
            t.moveSpeed = 6f; t.groundAccel = 60f; t.airAccel = 15f;
            t.jumpVelocity = 11.3f; t.jumpCutMultiplier = 0.32f; t.jumpBufferTime = 0.12f; t.coyoteTime = 0.08f;
            t.gravityMultiplier = 1.6f; t.groundIgnoreAfterJump = 0.1f; t.maxGroundSlope = 45f;
            t.closedMaxFallSpeed = 18f;
            t.openMaxFallSpeed = 3f; t.openSlowDownTime = 0.3f; t.openSideDrag = 6f;
            t.glideSideSpeed = 8f; t.glideAccel = 20f; t.glideMaxFallSpeed = 4.5f; t.glideTiltDegrees = 22f;
            t.updraftAccel = 30f;
            t.breakThroughSpeed = 10f;
            AssetDatabase.CreateAsset(t, path);
            return t;
        }

        static JumpPadTuning LoadOrCreateJumpPadTuning()
        {
            string path = TuningDir + "/JumpPadTuning.asset";
            var t = AssetDatabase.LoadAssetAtPath<JumpPadTuning>(path);
            if (t != null) return t;
            t = ScriptableObject.CreateInstance<JumpPadTuning>();
            t.EditorInit(); // BALANCE.md 2번 시작 값
            AssetDatabase.CreateAsset(t, path);
            return t;
        }

        static CameraTuning LoadOrCreateCameraTuning()
        {
            string path = TuningDir + "/CameraTuning.asset";
            var t = AssetDatabase.LoadAssetAtPath<CameraTuning>(path);
            if (t != null) return t;
            t = ScriptableObject.CreateInstance<CameraTuning>();
            // BALANCE.md 3번 (추적 · W/S = Pop 값, 거리만 넓게)
            t.distance = 18f; t.offsetY = 0f; t.followSmoothTime = 0.15f;
            t.lookDistance = 6f; t.lookSpeed = 12f; t.lookReturnSmoothTime = 0.25f;
            t.leadPerSpeed = 0.2f; t.maxLead = 3.5f; t.leadSmoothTime = 0.4f;
            AssetDatabase.CreateAsset(t, path);
            return t;
        }

        [MenuItem("Carrot Drop/Setup/Build Drop Scene")]
        public static void BuildDropScene()
        {
            CreateTuningAssets();
            var playerTuning = LoadOrCreatePlayerTuning();
            var cameraTuning = LoadOrCreateCameraTuning();
            _padTuning = LoadOrCreateJumpPadTuning();
            for (int l = 1; l <= JumpPadTuning.LevelCount; l++) Mat("JumpPad_L" + l, _padTuning.ColorOf(l)); // 지금 맵에 없는 단계 재질도 튜닝 색으로
            EnsureFolder(Root + "/Scenes");
            EnsureFolder(MatDir);
            Mats.Clear();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 빛 · 환경
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.65f);

            var level = new GameObject("Level").transform;

            // 바깥 벽 · 배경
            _parent = new GameObject("Bounds").transform;
            _parent.SetParent(level);
            Box("Wall_Left", -HalfWidth - 1f, -HalfWidth, MapTop + 12f, MapTop + 15f, "Wall", new Color(0.35f, 0.33f, 0.38f));
            Box("Wall_Right", HalfWidth, HalfWidth + 1f, MapTop + 12f, MapTop + 15f, "Wall", new Color(0.35f, 0.33f, 0.38f));
            Backdrop("Backdrop_Sky", MapTop + 12f, 170f, new Color(0.62f, 0.8f, 0.95f));
            Backdrop("Backdrop_Forest", 170f, 130f, new Color(0.42f, 0.62f, 0.4f));
            Backdrop("Backdrop_Canyon", 130f, 90f, new Color(0.78f, 0.6f, 0.45f));
            Backdrop("Backdrop_Waterfall", 90f, 50f, new Color(0.35f, 0.5f, 0.58f));
            Backdrop("Backdrop_Root", 50f, 10f, new Color(0.38f, 0.28f, 0.22f));
            Backdrop("Backdrop_Field", 10f, -3f, new Color(0.55f, 0.45f, 0.2f));

            BuildSection1(level);
            BuildSection2(level);
            BuildSection3(level);
            BuildSection4(level);
            BuildSection5(level);
            BuildField(level);

            // 점프대 매니저 (단계별 점프력 — 인스펙터에서) · 디버그 순간이동 지점
            var padMgr = new GameObject("JumpPadManager").AddComponent<JumpPadManager>();
            padMgr.tuning = _padTuning;
            BuildDebugTeleports();

            // 시작 지점
            var start = new GameObject("StartPoint").transform;
            start.position = new Vector3(-38f, 211.2f, 0f);

            // 토끼
            var player = BuildRabbit(playerTuning, start.position);

            // 떨어질 자리 표시
            var markerGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            markerGo.name = "LandingMarker";
            Object.DestroyImmediate(markerGo.GetComponent<Collider>());
            markerGo.transform.localScale = new Vector3(0.9f, 0.02f, 0.9f);
            markerGo.GetComponent<Renderer>().sharedMaterial = Mat("Marker", new Color(1f, 1f, 1f, 0.55f), true);
            markerGo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var marker = player.gameObject.AddComponent<LandingMarker>();
            marker.player = player;
            marker.marker = markerGo.transform;

            // 카메라
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.62f, 0.8f, 0.95f);
            cam.fieldOfView = 50f;
            cam.farClipPlane = 300f;
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.tuning = cameraTuning;
            camGo.transform.position = start.position + new Vector3(0f, 0f, -cameraTuning.distance);

            // 진행 관리
            var runGo = new GameObject("RunManager");
            var run = runGo.AddComponent<RunManager>();
            run.player = player;
            run.startPoint = start;
            run.goalY = 1.5f;
            run.safetyY = -20f;
            run.sections = new[]
            {
                new RunManager.Section { name = "1 · 구름 마을", topY = MapTop },
                new RunManager.Section { name = "2 · 나무 꼭대기 숲", topY = 170f },
                new RunManager.Section { name = "3 · 바람 협곡", topY = 130f },
                new RunManager.Section { name = "4 · 폭포 동굴", topY = 90f },
                new RunManager.Section { name = "5 · 당근 뿌리 동굴", topY = 50f },
                new RunManager.Section { name = "황금 당근밭", topY = 10f },
            };

            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != ScenePath) list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[CarrotDrop] Drop 씬을 만들었습니다: " + ScenePath);
        }

        // ───────────────────────── 구간 ─────────────────────────
        // 중간형 구조 (2026-12-07 사용자 "지금 맵 구성과 이전 맵 구성 딱 중간 느낌으로"): 이전 맵(트인 공중에 발판 · 장치) + 싱크홀형(점프대 층).
        // 구간(40 m)마다: 위 20 m = 트인 공중 + 발판 · 장치 → 가운데 층(top - 20) = 점프대 사이 돌 · 구멍(돌이 절반쯤, 돌 사이 점프대는 한 칸 4 m까지)
        // → 아래 20 m = 트인 공중 + 장치 → 구간 바닥 층 = 빨강(구간 위쪽까지) + 다음 구간 구멍 하나 (결정 15 그대로).
        // 점프대 세기는 단계(1~7, 높이는 JumpPadManager). 가운데 층 점프대는 4단계(보라 11 m), 바닥은 7단계(빨강 36 m) — 밟으면 위 공중으로 튕겨 다시 고른다.
        //
        // 칸 기호: '.' 구멍 · 'S' 안전한 돌 · 'H' 높은 돌(윗면 +2.5) · '1'~'7' 점프대 단계
        //          'L' 잎사귀(접고 빠르면 뚫림) · 'B' 깜빡이 · 'C' 무너짐 · 'F' 뒤집힘 · '>' '<' 컨베이어 · 'u' 상승기류가 솟는 구멍
        // 칸 i의 x = -44 + 4i ~ -40 + 4i

        const float Cell = 4f;
        const float RowLeft = -44f;
        const int Cells = 22;

        /// <summary>1 · 구름 마을 (213 → 170): 구름 발판 따라 내려와 가운데 층 돌 → 구멍(칸 7 · 17) → 아래 구름 · 통나무 → 출구 칸 9</summary>
        static void BuildSection1(Transform level)
        {
            _parent = Group(level, "S1_CloudVillage");
            Color cloud = new Color(0.97f, 0.97f, 1f);
            // 위 공중 (210 → 190)
            Plat(-HalfWidth, -28f, 210f, cloud, "Start");
            Plat(-18f, -8f, 203f, cloud);
            Plat(2f, 12f, 197f, cloud);
            Plat(30f, HalfWidth, 199f, cloud, "BonusLedge");
            // 가운데 층 190: 구멍 칸 7 (x -16~-12) · 칸 17 (x 24~28)
            Row(190f, "4444SS4.4444SSS44.SS44", cloud);
            // 아래 공중 (190 → 170)
            Plat(-18f, -6f, 182f, cloud);            // 구멍 7 아래 → 오른쪽 끝에서 출구 9로
            Plat(16f, 30f, 181f, cloud);             // 구멍 17 아래
            Mover(-6f, 0f, 177f, new Vector3(16f, 0f, 0f), 6f, 0f); // 오른쪽 구름(왼쪽 끝 16)에서 출구 쪽(왼쪽 끝 -6)으로
            Row(170f, "777777777.777777777777", cloud);
        }

        /// <summary>2 · 나무 꼭대기 숲 (170 → 130): 시소 · 잎사귀 · 도는 원판 → 가운데 층(구멍 칸 5 · 16, 잎 지름길 칸 8~11) → 무너짐 · 발판 · 통나무 → 출구 칸 3</summary>
        static void BuildSection2(Transform level)
        {
            _parent = Group(level, "S2_TreetopForest");
            Color wood = new Color(0.55f, 0.4f, 0.28f);
            // 위 공중 (170 → 150)
            Seesaw(-6f, 163f, 12f);                 // 출구 칸 9 바로 아래
            Weak(12f, 26f, 160f);
            Spinner(-24f, 158f, 10f, 25f, 0f);
            Plat(36f, HalfWidth, 163f, wood, "BonusBranch");
            // 가운데 층 150
            Row(150f, "44SS4.SSLLLL4SS4.SS444", wood);
            // 아래 공중 (150 → 130)
            Crumble(-28f, -18f, 141f);               // 구멍 5 아래 → 왼쪽 끝에서 출구 3으로
            Plat(-16f, 4f, 141f, wood);              // 잎 지름길 아래
            Plat(18f, 26f, 141f, wood);              // 구멍 16 아래
            Mover(5f, 11f, 141f, new Vector3(6f, 0f, 0f), 5f, 0f); // 두 발판 사이 (1 m씩 띄움)
            Row(130f, "777.777777777777777777", wood);
        }

        /// <summary>3 · 바람 협곡 (130 → 90): 기류로 첫 돌 → 가운데 층 상승기류 구멍(칸 6~7 · 13~14) 타고 점프대 위 활강 → 구멍 칸 19 → 옆바람 맞서 출구 칸 20</summary>
        static void BuildSection3(Transform level)
        {
            _parent = Group(level, "S3_WindCanyon");
            Color rock = new Color(0.78f, 0.55f, 0.38f);
            // 위 공중 (130 → 110)
            Plat(-HalfWidth, -36f, 122f, rock, "BonusLedge");
            Wind(-24f, 0f, 116f, 126f, new Vector3(6f, 0f, 0f), 0f);
            Spinner(10f, 120f, 10f, 40f, 0f);
            // 가운데 층 110: 'u' 기류는 124까지
            Row(110f, "44SSS4uu44SSSuu44SS.44", rock, updraftTop: 124f);
            // 아래 공중 (110 → 90)
            Plat(26f, 36f, 100f, rock);              // 구멍 19 아래 → 오른쪽 끝에서 출구 20으로
            Wind(20f, HalfWidth, 91f, 99f, new Vector3(-4f, 0f, 0f), 0f); // 출구 앞 맞바람
            Updraft(-30f, -22f, 92f, 104f, 8f);     // 함정 기류: 점프대 층 밑으로 들어 올림 (다시 떨어져야 함)
            Row(90f, "77777777777777777777.7", rock);
        }

        /// <summary>4 · 폭포 동굴 (90 → 50): 착지 발판 → 가운데 층 돌 · 뒤집힘을 왼쪽으로(폭포 아래) → 구멍 칸 2 → 왼쪽 발판 → 출구 칸 4</summary>
        static void BuildSection4(Transform level)
        {
            _parent = Group(level, "S4_WaterfallCave");
            Color stone = new Color(0.45f, 0.5f, 0.56f);
            // 위 공중 (90 → 70)
            Plat(26f, HalfWidth, 82f, stone, "Landing");
            Spinner(4f, 80f, 10f, -30f, 0f); Spinner(4f, 80f, 10f, -30f, 0.25f); // 물레방아 (지나가는 길 위쪽)
            Mover(-14f, -6f, 78f, new Vector3(-20f, 0f, 0f), 7f, 0f);
            Wind(14f, 20f, 52f, 88f, new Vector3(0f, -40f, 0f), 12f, "Waterfall", new Color(0.4f, 0.65f, 1f, 0.35f));
            // 가운데 층 70
            Row(70f, "44.SSFF4FF4SS4S4SSS444", stone);
            // 아래 공중 (70 → 50)
            Plat(-40f, -26f, 60f, stone);
            Flip(-20f, -10f, 58f, 0.5f);
            Updraft(22f, 28f, 52f, 66f, 8f);
            Row(50f, "7777.77777777777777777", stone);
        }

        /// <summary>5 · 당근 뿌리 동굴 (50 → 10): 컨베이어 · 가시 아래 깜빡이(숏점프) → 가운데 층 돌 · 무너짐을 오른쪽으로 → 구멍 칸 19 → 발판 → 출구 칸 16</summary>
        static void BuildSection5(Transform level)
        {
            _parent = Group(level, "S5_CarrotRootCave");
            Color root = new Color(0.5f, 0.36f, 0.26f);
            // 위 공중 (50 → 30)
            Conveyor(-HalfWidth, -20f, 42f, 3.5f);
            Hazard("Thorns", -18f, 2f, 44.5f, 46.5f).GetComponent<UmbrellaHazard>().blockWhileInside = true; // 안에서는 늘 우산 못 폄 (2026-12-07 사용자)
            Blink(-16f, -12f, 38f, 0f);
            Blink(-8f, -4f, 38f, 0.5f);
            Beehive(14f, 36f, 1.2f);
            // 가운데 층 30
            Row(30f, "4444444SSC4C4SS4SS4.44", root);
            // 아래 공중 (30 → 10)
            Plat(24f, 40f, 20f, root);               // 구멍 19 아래 → 왼쪽 끝에서 출구 16으로
            Wheel(2f, 20f, 5f, 9f, 4);
            Row(10f, "7777777777777777.77777", root);
        }

        static void BuildDebugTeleports()
        {
            var root = new GameObject("DebugTeleports").transform;
            var g1 = Group(root, "1 · 구름 마을");
            TeleportPoint(g1, "시작", -38f, 211.2f); TeleportPoint(g1, "가운데 층", -26f, 191.2f); TeleportPoint(g1, "출구 앞", -10f, 183.2f);
            var g2 = Group(root, "2 · 나무 꼭대기 숲");
            TeleportPoint(g2, "입구 (시소)", -6f, 165f); TeleportPoint(g2, "가운데 층", -16f, 151.2f); TeleportPoint(g2, "출구 앞", -23f, 142.2f);
            var g3 = Group(root, "3 · 바람 협곡");
            TeleportPoint(g3, "입구", -30f, 111.2f); TeleportPoint(g3, "가운데 층", -2f, 111.2f); TeleportPoint(g3, "출구 앞", 31f, 101.2f);
            var g4 = Group(root, "4 · 폭포 동굴");
            TeleportPoint(g4, "입구", 35f, 83.2f); TeleportPoint(g4, "가운데 층", 4f, 71.2f); TeleportPoint(g4, "출구 앞", -33f, 61.2f);
            var g5 = Group(root, "5 · 당근 뿌리 동굴");
            TeleportPoint(g5, "입구", -30f, 43.2f); TeleportPoint(g5, "가운데 층", -14f, 31.2f); TeleportPoint(g5, "출구 앞", 32f, 21.2f);
            var g6 = Group(root, "황금 당근밭");
            TeleportPoint(g6, "황금 당근 옆", -6f, 1.6f);
        }

        /// <summary>황금 당근밭 (10 → 0): 바닥 + 황금 당근 (뽑으면 클리어)</summary>
        static void BuildField(Transform level)
        {
            _parent = Group(level, "Field_GoldenCarrot");
            Box("Ground", -HalfWidth, HalfWidth, 0f, 3f, "Field", new Color(0.45f, 0.32f, 0.18f));
            var gold = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            gold.name = "GoldenCarrot";
            gold.transform.SetParent(_parent);
            gold.transform.position = new Vector3(-10f, 1.5f, 0f);
            gold.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
            gold.GetComponent<Renderer>().sharedMaterial = Mat("GoldenCarrot", new Color(1f, 0.8f, 0.1f));
            gold.AddComponent<CarrotPickup>();
        }

        /// <summary>
        /// 한 층 (윗면 y = top): 칸 기호 22개. 같은 기호가 이어지는 돌 · 점프대 · 잎 · 컨베이어는 상자 하나로 합치고, 깜빡이 · 무너짐 · 뒤집힘은 칸마다 따로(박자를 칸마다 어긋나게).
        /// 'u' 칸은 구멍 + top - 6부터 updraftTop(없으면 top + 5)까지 상승기류.
        /// </summary>
        static void Row(float top, string cells, Color stone, float updraftTop = 0f)
        {
            if (cells.Length != Cells) Debug.LogError($"[CarrotDrop] 층 {top}: 칸 {cells.Length}개 (22개여야 함) — {cells}");
            int i = 0;
            int blink = 0;
            while (i < cells.Length)
            {
                char c = cells[i];
                int j = i;
                bool merge = c == 'S' || c == 'L' || c == '>' || c == '<' || (c >= '1' && c <= '7') || c == 'u';
                if (merge) while (j + 1 < cells.Length && cells[j + 1] == c) j++;
                float x0 = RowLeft + i * Cell, x1 = RowLeft + (j + 1) * Cell;
                switch (c)
                {
                    case 'S': Plat(x0, x1, top, stone, "Stone"); break;
                    case 'H': Box($"High_{x0:0}_{top:0}", x0, x1, top + 2.5f, 3.5f, "Ledge_" + ColorKey(stone), stone); break;
                    case 'L': Weak(x0, x1, top); break;
                    case 'B': Blink(x0, x1, top, (blink++ * 0.33f) % 1f); break;
                    case 'C': Crumble(x0, x1, top); break;
                    case 'F': Flip(x0, x1, top, ((i % 2) * 0.5f)); break;
                    case '>': Conveyor(x0, x1, top, 3.5f); break;
                    case '<': Conveyor(x0, x1, top, -3.5f); break;
                    case 'u': Updraft(x0, x1, top - 6f, updraftTop > 0f ? updraftTop : top + 5f, 8f); break;
                    case '.': break;
                    default:
                        if (c >= '1' && c <= '7') Pad(x0, x1, top, c - '0');
                        else Debug.LogError($"[CarrotDrop] 모르는 칸 기호 '{c}' (층 {top})");
                        break;
                }
                i = j + 1;
            }
        }

        // ───────────────────────── 토끼 ─────────────────────────

        static PlayerController BuildRabbit(PlayerTuning tuning, Vector3 position)
        {
            var go = new GameObject("Rabbit");
            go.transform.position = position;
            var col = go.AddComponent<CapsuleCollider>();
            col.radius = 0.4f;
            col.height = 1.2f;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 1f;
            var pc = go.AddComponent<PlayerController>();
            pc.tuning = tuning;

            var body = new GameObject("Body").transform;
            body.SetParent(go.transform, false);
            Color fur = new Color(0.95f, 0.93f, 0.9f);
            var torso = Visual(PrimitiveType.Capsule, body, new Vector3(0f, 0f, 0f), new Vector3(0.8f, 0.6f, 0.8f), "Rabbit", fur);
            torso.name = "Torso";
            Visual(PrimitiveType.Capsule, body, new Vector3(-0.12f, 0.75f, 0f), new Vector3(0.16f, 0.35f, 0.16f), "Rabbit", fur).name = "Ear_L";
            Visual(PrimitiveType.Capsule, body, new Vector3(0.12f, 0.75f, 0f), new Vector3(0.16f, 0.35f, 0.16f), "Rabbit", fur).name = "Ear_R";
            Visual(PrimitiveType.Sphere, body, new Vector3(0.32f, 0.15f, -0.2f), new Vector3(0.12f, 0.12f, 0.12f), "Eye", Color.black).name = "Eye";
            Visual(PrimitiveType.Cube, body, new Vector3(0f, -0.05f, -0.05f), new Vector3(0.82f, 0.12f, 0.7f), "Scarf", new Color(1f, 0.5f, 0.1f)).name = "Scarf";

            var umbrella = new GameObject("Umbrella").transform;
            umbrella.SetParent(go.transform, false);
            umbrella.localPosition = new Vector3(0f, 0.85f, 0f);
            var canopy = Visual(PrimitiveType.Sphere, umbrella, new Vector3(0f, 0.4f, 0f), Vector3.one, "Umbrella", new Color(1f, 0.82f, 0.2f));
            canopy.name = "Canopy";
            Visual(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.05f, 0.3f, 0.05f), "Stick", new Color(0.4f, 0.25f, 0.15f)).name = "Stick";

            var vis = go.AddComponent<RabbitVisual>();
            vis.player = pc;
            vis.body = body;
            vis.umbrella = umbrella;
            vis.umbrellaRenderer = canopy.GetComponent<Renderer>();
            vis.glideTiltDegrees = tuning.glideTiltDegrees;
            return pc;
        }

        static GameObject Visual(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, string mat, Color color)
        {
            var g = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = localScale;
            g.GetComponent<Renderer>().sharedMaterial = Mat(mat, color);
            return g;
        }

        // ───────────────────────── 장치 ─────────────────────────

        static Transform Group(Transform level, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(level);
            return t;
        }

        /// <summary>윗면 y = top, x0~x1, 두께 thick인 단단한 상자</summary>
        static GameObject Box(string name, float x0, float x1, float top, float thick, string mat, Color color, bool transparent = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(_parent);
            g.transform.position = new Vector3((x0 + x1) * 0.5f, top - thick * 0.5f, 0f);
            g.transform.localScale = new Vector3(Mathf.Abs(x1 - x0), thick, Depth);
            g.GetComponent<Renderer>().sharedMaterial = Mat(mat, color, transparent);
            return g;
        }

        static void Plat(float x0, float x1, float top, Color color, string name = "Ledge")
        {
            Box($"{name}_{x0:0}_{top:0}", x0, x1, top, 1f, "Ledge_" + ColorKey(color), color);
        }

        /// <summary>점프대 — 세기 단계 1~7 (높이 · 색은 JumpPadTuning). 단계마다 재질 하나 (JumpPad_L1 ~ L7)</summary>
        static void Pad(float x0, float x1, float top, int level)
        {
            Color color = _padTuning != null ? _padTuning.ColorOf(level) : Color.magenta;
            var g = Box($"JumpPad_L{level}_{x0:0}_{top:0}", x0, x1, top, 1f, "JumpPad_L" + level, color);
            var pad = g.AddComponent<JumpPad>();
            pad.level = level;
            pad.height = _padTuning != null ? _padTuning.Height(level) : 8f;
        }

        /// <summary>디버그 창의 순간이동 지점 (빈 오브젝트)</summary>
        static void TeleportPoint(Transform group, string name, float x, float y)
        {
            var t = new GameObject(name).transform;
            t.SetParent(group);
            t.position = new Vector3(x, y, 0f);
        }

        static void Mover(float x0, float x1, float top, Vector3 offset, float period, float phase)
        {
            var g = Box($"Mover_{x0:0}_{top:0}", x0, x1, top, 0.8f, "Mover", new Color(0.85f, 0.88f, 0.95f));
            g.AddComponent<Rigidbody>().isKinematic = true;
            var m = g.AddComponent<MovingPlatform>();
            m.mode = MovingPlatform.Mode.PingPong;
            m.offset = offset;
            m.period = period;
            m.phase = phase;
        }

        static void Spinner(float cx, float cy, float length, float degPerSec, float phase)
        {
            var g = Box($"Spinner_{cx:0}_{cy:0}", cx - length * 0.5f, cx + length * 0.5f, cy + 0.3f, 0.6f, "Spinner", new Color(0.95f, 0.6f, 0.2f));
            g.AddComponent<Rigidbody>().isKinematic = true;
            var r = g.AddComponent<RotatingPlatform>();
            r.mode = RotatingPlatform.Mode.Spin;
            r.degreesPerSecond = degPerSec;
            r.phase = phase;
        }

        static void Flip(float x0, float x1, float top, float phase)
        {
            var g = Box($"Flip_{x0:0}_{top:0}", x0, x1, top, 0.6f, "Flip", new Color(0.6f, 0.35f, 0.85f));
            g.AddComponent<Rigidbody>().isKinematic = true;
            var r = g.AddComponent<RotatingPlatform>();
            r.mode = RotatingPlatform.Mode.Flip;
            r.holdTime = 2.5f;
            r.flipTime = 0.5f;
            r.warnTime = 0.6f;
            r.phase = phase;
        }

        static void Seesaw(float cx, float top, float length)
        {
            var g = Box($"Seesaw_{cx:0}_{top:0}", cx - length * 0.5f, cx + length * 0.5f, top, 0.5f, "Seesaw", new Color(0.4f, 0.75f, 0.3f));
            g.AddComponent<Rigidbody>().isKinematic = true;
            g.AddComponent<SeesawPlatform>();
            var pivot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(pivot.GetComponent<Collider>());
            pivot.name = "SeesawPivot";
            pivot.transform.SetParent(_parent);
            pivot.transform.position = new Vector3(cx, top - 1.2f, 0f);
            pivot.transform.localScale = new Vector3(0.4f, 0.7f, 0.4f);
            pivot.GetComponent<Renderer>().sharedMaterial = Mat("Wall", new Color(0.35f, 0.33f, 0.38f));
        }

        static void Wheel(float cx, float cy, float radius, float period, int cars)
        {
            var hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(hub.GetComponent<Collider>());
            hub.name = "WheelHub";
            hub.transform.SetParent(_parent);
            hub.transform.position = new Vector3(cx, cy, 1.5f);
            hub.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            hub.transform.localScale = new Vector3(radius * 2f, 0.1f, radius * 2f);
            hub.GetComponent<Renderer>().sharedMaterial = Mat("WheelHub", new Color(0.5f, 0.4f, 0.3f, 0.35f), true);
            for (int i = 0; i < cars; i++)
            {
                var g = Box($"WheelCar_{i}", cx - 2f, cx + 2f, cy - radius, 0.6f, "Mover", new Color(0.85f, 0.88f, 0.95f));
                g.AddComponent<Rigidbody>().isKinematic = true;
                var m = g.AddComponent<MovingPlatform>();
                m.mode = MovingPlatform.Mode.Circle;
                m.offset = new Vector3(radius, 0f, 0f);
                m.period = period;
                m.phase = (float)i / cars;
            }
        }

        static void Blink(float x0, float x1, float top, float phase)
        {
            var g = Box($"Blink_{x0:0}_{top:0}", x0, x1, top, 0.6f, "Blink", new Color(0.3f, 0.9f, 0.85f));
            var b = g.AddComponent<BlinkingPlatform>();
            b.visibleTime = 2f; b.warnTime = 0.5f; b.hiddenTime = 1.5f; b.phase = phase;
        }

        static void Crumble(float x0, float x1, float top)
        {
            var g = Box($"Crumble_{x0:0}_{top:0}", x0, x1, top, 0.8f, "Crumble", new Color(0.85f, 0.72f, 0.5f));
            var c = g.AddComponent<CrumblingPlatform>();
            c.standLimit = 1f; c.memoryTime = 2f; c.respawnTime = 3f;
        }

        static void Conveyor(float x0, float x1, float top, float speed)
        {
            var g = Box($"Conveyor_{x0:0}_{top:0}", x0, x1, top, 1f, "Conveyor", new Color(0.45f, 0.5f, 0.4f));
            g.AddComponent<ConveyorPlatform>().beltSpeed = speed;
        }

        static void Weak(float x0, float x1, float top)
        {
            var g = Box($"Leaf_{x0:0}_{top:0}", x0, x1, top, 0.3f, "Leaf", new Color(0.45f, 0.85f, 0.35f, 0.8f), true);
            g.AddComponent<WeakPlatform>();
        }

        static void Updraft(float x0, float x1, float y0, float y1, float rise)
        {
            var g = Box($"Updraft_{x0:0}_{y0:0}", x0, x1, y1, y1 - y0, "Updraft", new Color(0.75f, 0.95f, 1f, 0.22f), true);
            g.GetComponent<Collider>().isTrigger = true;
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            g.AddComponent<Updraft>().riseSpeed = rise;
        }

        static void Wind(float x0, float x1, float y0, float y1, Vector3 accel, float extraFall, string name = "Crosswind", Color? color = null)
        {
            var g = Box($"{name}_{x0:0}_{y0:0}", x0, x1, y1, y1 - y0, name, color ?? new Color(0.9f, 0.9f, 0.95f, 0.15f), true);
            g.GetComponent<Collider>().isTrigger = true;
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var a = g.AddComponent<AirCurrent>();
            a.acceleration = accel;
            a.extraFallSpeed = extraFall;
        }

        static GameObject Hazard(string name, float x0, float x1, float y0, float y1)
        {
            var g = Box($"{name}_{x0:0}_{y0:0}", x0, x1, y1, y1 - y0, "Thorns", new Color(0.55f, 0.1f, 0.15f, 0.7f), true);
            g.GetComponent<Collider>().isTrigger = true;
            g.AddComponent<UmbrellaHazard>();
            return g;
        }

        static void Beehive(float x, float y, float radius)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = $"Beehive_{x:0}_{y:0}";
            g.transform.SetParent(_parent);
            g.transform.position = new Vector3(x, y, 0f);
            g.transform.localScale = Vector3.one * radius * 2f;
            g.GetComponent<Renderer>().sharedMaterial = Mat("Beehive", new Color(0.85f, 0.6f, 0.1f));
            g.GetComponent<Collider>().isTrigger = true;
            g.AddComponent<UmbrellaHazard>();
        }

        static void Backdrop(string name, float top, float bottom, Color color)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.name = name;
            g.transform.SetParent(_parent);
            g.transform.position = new Vector3(0f, (top + bottom) * 0.5f, 3.5f);
            g.transform.localScale = new Vector3(HalfWidth * 2f + 2f, top - bottom, 1f);
            g.GetComponent<Renderer>().sharedMaterial = Mat(name, color);
            g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // ───────────────────────── 머티리얼 · 폴더 ─────────────────────────

        static string ColorKey(Color c) => ColorUtility.ToHtmlStringRGB(c);

        static Material Mat(string name, Color color, bool transparent = false)
        {
            if (Mats.TryGetValue(name, out var cached)) return cached;
            string path = $"{MatDir}/M_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0.15f);
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(mat);
            Mats[name] = mat;
            return mat;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
