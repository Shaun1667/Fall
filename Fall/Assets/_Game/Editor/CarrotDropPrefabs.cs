using Carrot.Level;
using UnityEditor;
using UnityEngine;

namespace Carrot.EditorTools
{
    /// <summary>
    /// 맵을 손으로 꾸밀 때 쓰는 프리팹 (2026-12-07 사용자 "맵 커스텀으로 다시 잘 배치할 수 있도록 점프대 1단계부터 7단계까지 프리팹으로",
    /// "깜빡이는 발판이랑 완전 엇박으로 작동하는 깜빡이는 점프대", "이동하는 점프대", "움직이는 점프대랑 BlinkJumpPad 도 단계별로").
    /// 메뉴 Carrot Drop/Setup/Create Level Prefabs → Assets/_Game/Prefabs/Level/. 다시 실행하면 같은 경로에 덮어쓴다 (GUID 그대로 — 씬에 놓은 것도 따라 바뀜).
    /// 모두 가로 4 m(칸 하나) × 깊이 4 m 상자, 피벗 = 상자 가운데(윗면 = 피벗 + 0.5). 넓히려면 x 스케일.
    /// 점프대 세기 · 색은 단계(level) — 높이는 씬의 JumpPadManager, 색은 단계를 바꾸면 매니저 색으로 바로.
    /// </summary>
    public static class CarrotDropPrefabs
    {
        const string Folder = "Assets/_Game/Prefabs/Level";
        const string MatDir = "Assets/_Game/Materials";
        const float Width = 4f, Depth = 4f;

        [MenuItem("Carrot Drop/Setup/Create Level Prefabs")]
        public static void Create()
        {
            EnsureFolder(Folder);
            var tuning = AssetDatabase.LoadAssetAtPath<JumpPadTuning>("Assets/_Game/Tuning/JumpPadTuning.asset");
            if (tuning == null) { CarrotDropBuilder.CreateTuningAssets(); tuning = AssetDatabase.LoadAssetAtPath<JumpPadTuning>("Assets/_Game/Tuning/JumpPadTuning.asset"); }

            // 1 ~ 7단계 점프대
            for (int l = 1; l <= JumpPadTuning.LevelCount; l++)
            {
                var go = Cube("JumpPad_L" + l, 1f, LevelMat(tuning, l));
                AddPad(go, tuning, l);
                Save(go);
            }

            // 깜빡이 발판 (보통 박자) — 엇박 점프대와 짝
            {
                var go = Cube("BlinkPlatform", 0.6f, Mat("Blink", new Color(0.3f, 0.9f, 0.85f)));
                var b = go.AddComponent<BlinkingPlatform>();
                b.visibleTime = 2f; b.warnTime = 0.5f; b.hiddenTime = 1.5f; b.phase = 0f;
                Save(go);
            }

            // 단계별 엇박 깜빡이 점프대 · 이동 점프대 (2026-12-07 사용자 "움직이는 점프대랑 BlinkJumpPad 도 단계별로 만들어줘")
            for (int l = 1; l <= JumpPadTuning.LevelCount; l++)
            {
                // 엇박 깜빡이 점프대: 같은 시간 · phase의 BlinkPlatform이 사라져 있는 동안만 나타남
                var blink = Cube("BlinkJumpPad_L" + l, 1f, LevelMat(tuning, l));
                AddPad(blink, tuning, l);
                var b = blink.AddComponent<BlinkingPlatform>();
                b.visibleTime = 2f; b.warnTime = 0.5f; b.hiddenTime = 1.5f; b.phase = 0f;
                b.offbeat = true;
                Save(blink);

                // 이동 점프대 (좌우 왕복 8 m, 6초)
                var move = Cube("MovingJumpPad_L" + l, 1f, LevelMat(tuning, l));
                var rb = move.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                var m = move.AddComponent<MovingPlatform>();
                m.mode = MovingPlatform.Mode.PingPong;
                m.offset = new Vector3(8f, 0f, 0f);
                m.period = 6f;
                m.phase = 0f;
                AddPad(move, tuning, l);
                Save(move);
            }

            // 위아래로 움직이는 점프대 (폭포 구역용, 2026-12-07 사용자). 타이밍은 Inspector의 MovingPlatform에서
            for (int l = 1; l <= 7; l++)
            {
                var lift = Cube("LiftJumpPad_L" + l, 1f, LevelMat(tuning, l));
                var rb = lift.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                var m = lift.AddComponent<MovingPlatform>();
                m.mode = MovingPlatform.Mode.PingPong;
                m.offset = new Vector3(0f, 8f, 0f);
                m.period = 4f;
                m.waitAtStart = 1f;
                m.waitAtEnd = 1f;
                m.goShare = 0.5f;
                m.smooth = true;
                m.phase = 0f;
                AddPad(lift, tuning, l);
                Save(lift);
            }

            // 단계 없이 만들었던 첫 판(같은 날 이 메뉴가 만든 것)은 단계별로 바뀌어 지운다
            foreach (var old in new[] { "BlinkJumpPad", "MovingJumpPad" })
                if (AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{old}.prefab") != null) AssetDatabase.DeleteAsset($"{Folder}/{old}.prefab");

            AssetDatabase.SaveAssets();
            Debug.Log("[CarrotDrop] 레벨 프리팹을 만들었습니다: " + Folder + " (JumpPad_L1~L7 · BlinkPlatform · BlinkJumpPad_L1~L7 · MovingJumpPad_L1~L7 · LiftJumpPad_L1~L7)");
        }

        static void AddPad(GameObject go, JumpPadTuning tuning, int level)
        {
            var pad = go.AddComponent<JumpPad>();
            pad.level = level;
            pad.height = tuning != null ? tuning.Height(level) : 8f;
        }

        static GameObject Cube(string name, float thick, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.localScale = new Vector3(Width, thick, Depth);
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }

        static void Save(GameObject go)
        {
            PrefabUtility.SaveAsPrefabAsset(go, $"{Folder}/{go.name}.prefab");
            Object.DestroyImmediate(go);
        }

        static Material LevelMat(JumpPadTuning tuning, int level) =>
            Mat("JumpPad_L" + level, tuning != null ? tuning.ColorOf(level) : Color.magenta);

        static Material Mat(string name, Color color)
        {
            string path = $"{MatDir}/M_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            EnsureFolder(MatDir);
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", 0.15f);
            AssetDatabase.CreateAsset(mat, path);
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
