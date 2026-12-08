using System.IO;
using System.Linq;
using System.Text;
using Carrot.Game;
using Carrot.Level;
using Carrot.Player;
using Carrot.Rendering;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Carrot.EditorTools
{
    /// <summary>
    /// 주인공 그래픽(토끼 · 우산 · 황금 당근)을 준비한다. 몇 번을 실행해도 같은 결과(멱등)이고 씬은 건드리지 않는다.
    /// 메뉴 Carrot Drop/Setup/Build Hero Art:
    /// - 텍스처 · 툰 설정 에셋(없을 때만 만듦) · 머티리얼(Pop/Toon Character)
    /// - Rabbit_Mixamo.fbx = Humanoid, 클립 FBX(Mixamo) 임포트 설정 · 클립 범위 · 루프
    /// - Rabbit.controller (Locomotion · Air · Fall · Float · Flail · Land, 전환 없음 — RabbitModelVisual이 CrossFade로 고른다)
    /// - 프리팹 RabbitModel · GoldenCarrotVisual, Resources/HeroArt.asset (실행 시 HeroArt가 씬의 토끼 · 황금 당근에 붙인다)
    /// 프리팹을 다시 만들 때 RabbitModelVisual · GoldenCarrotVisual 인스펙터 값은 지킨다.
    /// 메뉴 Carrot Drop/Setup/Apply Toon Settings: 툰 설정 에셋 값을 머티리얼에 다시 넣는다.
    /// </summary>
    public static class HeroArtSetup
    {
        const string ShaderDir = "Assets/_Game/Art/Shaders";
        const string RabbitDir = "Assets/_Game/Art/Characters/Rabbit";
        const string AnimDir = RabbitDir + "/Anim";
        const string UmbrellaDir = RabbitDir + "/Umbrella";
        const string CarrotDir = "Assets/_Game/Art/Props/GoldenCarrot";
        const string RabbitModel = RabbitDir + "/Rabbit_Mixamo.fbx";
        const string ControllerPath = RabbitDir + "/Rabbit.controller";
        const string RabbitPrefab = RabbitDir + "/RabbitModel.prefab";
        const string CarrotPrefab = CarrotDir + "/GoldenCarrotVisual.prefab";
        const string HeroArtPath = "Assets/_Game/Resources/HeroArt.asset";
        const string TuningPath = "Assets/_Game/Tuning/PlayerTuning.asset";

        // 크기 (Docs/BALANCE.md 4장) — 토끼 · 우산 · 당근 배율은 HeroArt.asset(rabbitScale · umbrellaScale · carrotScale)에 있다.
        // 프리팹에도 그 값을 넣어 두고, 실행 시 · 에디터 미리보기는 에셋 값을 다시 넣는다(둘이 다투지 않게).
        static HeroArt ArtAsset => AssetDatabase.LoadAssetAtPath<HeroArt>(HeroArtPath);
        static float RabbitScale => ArtAsset != null ? ArtAsset.rabbitScale : 1.6f;
        static float UmbrellaScale => ArtAsset != null ? ArtAsset.umbrellaScale : 1.5f;
        static float CarrotScale => ArtAsset != null ? ArtAsset.carrotScale : 1.7f;
        public const float CapsuleFeetY = -0.6f;    // 캡슐 바닥 (가운데 기준)
        public const float WalkSpeed = 1.2f;        // Happy Walk가 1배속으로 덮는 속도 (m/s)
        // Run Forward 재생 배속 (moveSpeed에서): 디딘 발이 뒤로 가는 속도가 이동 속도와 같도록.
        // RunFootSpeed = 모델 배율 1 · 1배속 · Foot IK 켠 상태에서 잰 디딘 발 속도 (m/s, 2026-12-08 Unity 측정: 왼발 1.45 · 오른발 1.30). RunYawCos = cos(sideYaw 105 - 90).
        public const float RunFootSpeed = 1.37f;
        public const float RunYawCos = 0.966f;
        public static float RunTimeScale(float runSpeed) => Mathf.Round(runSpeed / (RunFootSpeed * RabbitScale * RunYawCos) * 100f) / 100f;
        public const float FlailTimeScale = 2.4f;   // 뒤집혔을 때 Falling Idle 배속
        public const float LandTimeScale = 1.6f;

        struct ClipDef
        {
            public string file, clip; public bool loop, keepY, feet; public int first, last;
            public ClipDef(string f, string c, bool l, bool keepY, bool feet = false, int a = -1, int b = -1)
            { file = f; clip = c; loop = l; this.keepY = keepY; this.feet = feet; first = a; last = b; }
        }

        // file = Rabbit@<file>.fbx, clip = Rabbit_<clip>. Jump = Mixamo Jump(Jump In Place)의 공중 구간 24~42만.
        // Landing = 내려앉는 순간(10)부터 일어서는 중(45)까지.
        static readonly ClipDef[] Clips =
        {
            new ClipDef("HappyIdle", "Idle", true, true),
            new ClipDef("HappyWalk", "Walk", true, true),
            new ClipDef("RunForward", "Run", true, true),
            new ClipDef("Jump", "JumpAir", false, false, true, 24, 42),
            new ClipDef("FallingIdle", "Fall", true, true),
            new ClipDef("HangingIdle", "Float", true, false, true),
            new ClipDef("Landing", "Land", false, true, false, 10, 45),
        };

        static string ClipFile(int i) => AnimDir + "/Rabbit@" + Clips[i].file + ".fbx";

        [MenuItem("Carrot Drop/Setup/Build Hero Art")]
        public static void BuildMenu() => Debug.Log(Build());

        /// <summary>프리팹의 RabbitModelVisual · GoldenCarrotVisual 값을 코드 기본값으로 되돌려 다시 만든다 (인스펙터에서 고친 값이 사라진다)</summary>
        [MenuItem("Carrot Drop/Setup/Build Hero Art (reset prefab values)")]
        public static void BuildResetMenu() => Debug.Log(Build(false));

        [MenuItem("Carrot Drop/Setup/Apply Toon Settings")]
        public static void ApplyToonMenu()
        {
            var log = new StringBuilder();
            Materials(log);
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
        }

        static bool _keepTuned = true;

        public static string Build(bool keepTunedValues = true)
        {
            _keepTuned = keepTunedValues;
            var log = new StringBuilder("Hero Art\n");
            AssetDatabase.Refresh();
            var mats = Materials(log);
            SetupModels(log);
            log.AppendLine(BuildController());
            var rabbit = BuildRabbitPrefab(mats.rabbit, mats.umbrella, log);
            var carrot = BuildCarrotPrefab(mats.carrot, mats.glow, log);

            Directory.CreateDirectory(Path.GetDirectoryName(HeroArtPath));
            AssetDatabase.Refresh();
            var art = AssetDatabase.LoadAssetAtPath<HeroArt>(HeroArtPath);
            if (art == null)
            {
                art = ScriptableObject.CreateInstance<HeroArt>();
                AssetDatabase.CreateAsset(art, HeroArtPath);
                log.AppendLine("created " + HeroArtPath);
            }
            art.rabbitModelPrefab = rabbit;
            art.goldenCarrotPrefab = carrot;
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            log.AppendLine($"HeroArt: rabbit {(rabbit != null ? "ok" : "MISSING")}, carrot {(carrot != null ? "ok" : "MISSING")}, useHeroArt {art.useHeroArt}");
            return log.ToString();
        }

        // ── 텍스처 · 머티리얼 ─────────────────────────────────────────

        struct Mats { public Material rabbit, umbrella, carrot, glow; }

        static Mats Materials(StringBuilder log)
        {
            var m = new Mats();
            var body = Settings("ToonSettings_Rabbit", s => { s.normalStrength = 0f; s.shadeEdge = 0.56f; s.shadeSoftness = 0.1f; s.shadeColor = new Color(0.66f, 0.6f, 0.68f, 1f); s.lightStrength = 0.85f; s.ambientStrength = 0.5f; s.rimStrength = 0.4f; s.rimEdge = 0.72f; s.rimSoftness = 0.08f; s.outlineWidthPx = 1.5f; }, log);
            var umb = Settings("ToonSettings_Umbrella", s => { s.normalStrength = 0f; s.cull = UnityEngine.Rendering.CullMode.Off; s.shadeEdge = 0.5f; s.shadeSoftness = 0.12f; s.shadeColor = new Color(0.72f, 0.62f, 0.66f, 1f); s.lightStrength = 0.9f; s.ambientStrength = 0.55f; s.rimStrength = 0.3f; s.rimEdge = 0.75f; s.outlineWidthPx = 1.5f; s.outlineDepthPush = 0.06f; }, log);
            var gold = Settings("ToonSettings_GoldenCarrot", s => { s.normalStrength = 0f; s.shadeEdge = 0.45f; s.shadeSoftness = 0.14f; s.shadeColor = new Color(0.8f, 0.68f, 0.55f, 1f); s.lightStrength = 1f; s.ambientStrength = 0.9f; s.rimColor = new Color(1f, 0.95f, 0.6f, 1f); s.rimStrength = 1.1f; s.rimEdge = 0.55f; s.rimSoftness = 0.2f; s.rimLitSide = 0f; s.outlineColor = new Color(0.35f, 0.2f, 0.05f, 1f); s.outlineWidthPx = 1.5f; }, log);
            m.rabbit = ToonMaterial(RabbitDir + "/Materials/M_RabbitToon.mat", RabbitDir + "/Textures/Rabbit_base.png", body, Color.white, log);
            m.umbrella = ToonMaterial(RabbitDir + "/Materials/M_UmbrellaToon.mat", UmbrellaDir + "/Umbrella_base.png", umb, new Color(1f, 0.9f, 0.82f, 1f), log);
            m.carrot = ToonMaterial(CarrotDir + "/M_GoldenCarrotToon.mat", CarrotDir + "/GoldenCarrot_base.png", gold, new Color(1.25f, 1.15f, 0.85f, 1f), log);
            m.glow = GlowMaterial(log);
            return m;
        }

        static ToonCharacterSettings Settings(string name, System.Action<ToonCharacterSettings> defaults, StringBuilder log)
        {
            string path = ShaderDir + "/" + name + ".asset";
            var s = AssetDatabase.LoadAssetAtPath<ToonCharacterSettings>(path);
            if (s != null) return s;
            s = ScriptableObject.CreateInstance<ToonCharacterSettings>();
            defaults(s);
            AssetDatabase.CreateAsset(s, path);
            log.AppendLine("created " + path);
            return s;
        }

        static void SetTex(string path, bool alpha = false)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { AssetDatabase.ImportAsset(path); ti = AssetImporter.GetAtPath(path) as TextureImporter; }
            if (ti == null) return;
            if (ti.textureType == TextureImporterType.Default && ti.sRGBTexture && ti.maxTextureSize == 2048 && ti.alphaIsTransparency == alpha) return;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.maxTextureSize = 2048;
            ti.alphaIsTransparency = alpha;
            ti.SaveAndReimport();
        }

        /// <summary>머티리얼을 만들거나(있으면 고쳐 써서 GUID 유지) 툰 셰이더 · 텍스처 · 설정 값을 넣는다. tint = _BaseColor(색 배율).</summary>
        static Material ToonMaterial(string path, string texPath, ToonCharacterSettings s, Color tint, StringBuilder log)
        {
            SetTex(texPath);
            var shader = Shader.Find(s.useToon ? ToonCharacterSettings.ShaderName : "Universal Render Pipeline/Lit");
            if (shader == null) { log.AppendLine("셰이더가 없다: " + ToonCharacterSettings.ShaderName); return null; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                AssetDatabase.Refresh();
                mat = new Material(shader);
                mat.SetColor("_BaseColor", tint);
                AssetDatabase.CreateAsset(mat, path);
                log.AppendLine("created " + path);
            }
            if (mat.shader != shader) mat.shader = shader;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            mat.SetTexture("_BaseMap", tex);
            if (s.useToon) s.ApplyTo(mat);
            EditorUtility.SetDirty(mat);
            log.AppendLine($"material {path}: shader {mat.shader.name}, base {(tex != null ? "ok" : "MISSING")}");
            return mat;
        }

        /// <summary>황금 당근 후광: 둥글게 번지는 빛 + 여덟 갈래 빛줄기 (Additive). 텍스처는 코드로 그린다.</summary>
        static Material GlowMaterial(StringBuilder log)
        {
            string texPath = CarrotDir + "/Glow.png";
            if (!File.Exists(texPath))
            {
                const int n = 256;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float core = Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f);
                    float ang = Mathf.Atan2(v, u);
                    float rays = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 4f)), 14f) * Mathf.Pow(Mathf.Clamp01(1f - r), 1.2f) * 0.55f;
                    float a = Mathf.Clamp01(core * 0.8f + rays);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                t.Apply();
                File.WriteAllBytes(texPath, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(texPath);
                log.AppendLine("made " + texPath);
            }
            SetTex(texPath, true);
            string path = CarrotDir + "/M_GoldenCarrotGlow.mat";
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) { log.AppendLine("URP Unlit 셰이더가 없다"); return null; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
                log.AppendLine("created " + path);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            mat.SetColor("_BaseColor", new Color(1f, 0.82f, 0.25f, 0.75f));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ── 모델 · 클립 임포트 ─────────────────────────────────────────

        static void SetupModels(StringBuilder log)
        {
            var mi = AssetImporter.GetAtPath(RabbitModel) as ModelImporter;
            if (mi == null) { log.AppendLine("모델이 없다: " + RabbitModel); return; }
            if (mi.animationType != ModelImporterAnimationType.Human || mi.importAnimation || mi.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                mi.importAnimation = false;
                mi.importCameras = false;
                mi.importLights = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.SaveAndReimport();
            }
            log.AppendLine(DescribeAvatar(RabbitModel));

            foreach (string p in new[] { UmbrellaDir + "/Umbrella.fbx", CarrotDir + "/GoldenCarrot.fbx" })
            {
                var pi = AssetImporter.GetAtPath(p) as ModelImporter;
                if (pi == null) { log.AppendLine("모델이 없다: " + p); continue; }
                if (pi.materialImportMode != ModelImporterMaterialImportMode.None || pi.importAnimation || !pi.importBlendShapes)
                {
                    pi.materialImportMode = ModelImporterMaterialImportMode.None;
                    pi.importAnimation = false;
                    pi.importCameras = false;
                    pi.importLights = false;
                    pi.importBlendShapes = true;
                    pi.importBlendShapeNormals = ModelImporterNormals.Calculate;
                    pi.animationType = ModelImporterAnimationType.None;
                    pi.SaveAndReimport();
                }
                var mesh = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>().FirstOrDefault();
                if (mesh != null) log.AppendLine($"{Path.GetFileName(p)}: bounds {mesh.bounds.size.ToString("F3")} center {mesh.bounds.center.ToString("F3")} blendShapes {mesh.blendShapeCount} tris {mesh.triangles.Length / 3}");
            }

            for (int i = 0; i < Clips.Length; i++)
            {
                var c = Clips[i];
                string path = ClipFile(i);
                var ai = AssetImporter.GetAtPath(path) as ModelImporter;
                if (ai == null) { log.AppendLine("없음: " + path); continue; }
                if (ai.animationType != ModelImporterAnimationType.Human || !ai.importAnimation)
                {
                    ai.animationType = ModelImporterAnimationType.Human;
                    ai.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    ai.importAnimation = true;
                    ai.materialImportMode = ModelImporterMaterialImportMode.None;
                    ai.importCameras = false;
                    ai.importLights = false;
                    ai.SaveAndReimport();
                    ai = (ModelImporter)AssetImporter.GetAtPath(path);
                }
                var defs = ai.defaultClipAnimations;
                if (defs == null || defs.Length == 0) { log.AppendLine("클립 없음: " + path); continue; }
                var d = defs[0];
                d.name = "Rabbit_" + c.clip;
                if (c.first >= 0) { d.firstFrame = c.first; d.lastFrame = c.last; }
                d.loopTime = c.loop;
                d.loopPose = c.loop;
                d.lockRootRotation = true;        // 회전 · 이동은 자세에 굽는다 (Root Motion 안 씀)
                d.keepOriginalOrientation = true;
                d.lockRootPositionXZ = true;
                d.keepOriginalPositionXZ = true;
                d.lockRootHeightY = true;
                d.keepOriginalPositionY = c.keepY;
                d.heightFromFeet = c.feet;        // 공중 자세: 발이 캡슐 바닥에 오도록 (높이는 물리가 정한다)
                var cur = ai.clipAnimations;
                bool same = cur != null && cur.Length == 1 && cur[0].name == d.name && cur[0].loopTime == d.loopTime
                    && Mathf.Approximately(cur[0].firstFrame, d.firstFrame) && Mathf.Approximately(cur[0].lastFrame, d.lastFrame)
                    && cur[0].keepOriginalPositionY == d.keepOriginalPositionY && cur[0].heightFromFeet == d.heightFromFeet && cur[0].lockRootHeightY;
                if (!same)
                {
                    ai.clipAnimations = new[] { d };
                    ai.SaveAndReimport();
                }
                var clip = LoadClip(path);
                log.AppendLine(DescribeAvatar(path) + (clip != null
                    ? $" clip={clip.name} len={clip.length:F3}s loop={clip.isLooping} humanMotion={clip.humanMotion}"
                    : " clip=NULL"));
            }
        }

        static string DescribeAvatar(string path)
        {
            var av = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
            return $"{Path.GetFileName(path)}: avatar={(av == null ? "none" : (av.isValid ? "valid" : "INVALID") + (av.isHuman ? "/human" : "/NOT human"))}";
        }

        static AnimationClip LoadClip(string path) =>
            AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));

        // ── Animator Controller ─────────────────────────────────────────

        /// <summary>컨트롤러를 새로 만든다. 이미 있으면 파일 내용만 바꿔 GUID를 지킨다 (Pop과 같은 방식).</summary>
        public static string BuildController()
        {
            var clips = new AnimationClip[Clips.Length];
            for (int i = 0; i < Clips.Length; i++)
            {
                clips[i] = LoadClip(ClipFile(i));
                if (clips[i] == null) return "컨트롤러를 못 만들었다: 클립이 빠졌다 " + ClipFile(i);
            }
            var tuning = AssetDatabase.LoadAssetAtPath<PlayerTuning>(TuningPath);
            float runSpeed = tuning != null && tuning.moveSpeed > WalkSpeed ? tuning.moveSpeed : 6f;

            const string tmpName = "__RabbitControllerBuild";
            string tmpPath = RabbitDir + "/" + tmpName + ".controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(tmpPath) != null) AssetDatabase.DeleteAsset(tmpPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(tmpPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter(new AnimatorControllerParameter { name = "JumpT", type = AnimatorControllerParameterType.Float, defaultFloat = 0.5f });

            var layers = ctrl.layers;
            layers[0].iKPass = true;   // 우산 손잡이를 잡는 손 (OnAnimatorIK)
            ctrl.layers = layers;
            var sm = ctrl.layers[0].stateMachine;

            var loco = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(clips[0], 0f);
            tree.AddChild(clips[1], WalkSpeed);
            tree.AddChild(clips[2], runSpeed);
            var ch = tree.children;
            float runTimeScale = RunTimeScale(runSpeed);
            ch[2].timeScale = runTimeScale;
            tree.children = ch;
            EditorUtility.SetDirty(tree);
            loco.iKOnFeet = true;   // 클립이 다른 뼈대로 만들어져 Foot IK 없이는 다리가 어긋난다 (왼발이 땅에 닿지 않음)

            var air = sm.AddState("Air");           // 점프 · 튕김: 위쪽 속도로 자세를 넘긴다
            air.motion = clips[3];
            air.timeParameterActive = true;
            air.timeParameter = "JumpT";
            sm.AddState("Fall").motion = clips[4];  // 우산 접고 떨어짐
            sm.AddState("Float").motion = clips[5]; // 우산 펴고 매달려 내려옴
            var flail = sm.AddState("Flail");       // 우산이 뒤집혀 허우적
            flail.motion = clips[4];
            flail.speed = FlailTimeScale;
            var land = sm.AddState("Land");
            land.motion = clips[6];
            land.speed = LandTimeScale;
            land.iKOnFeet = true;
            sm.defaultState = loco;

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();

            string how;
            if (File.Exists(ControllerPath))
            {
                string text = File.ReadAllText(tmpPath).Replace("m_Name: " + tmpName, "m_Name: " + Path.GetFileNameWithoutExtension(ControllerPath));
                File.WriteAllText(ControllerPath, text);
                AssetDatabase.DeleteAsset(tmpPath);
                AssetDatabase.ImportAsset(ControllerPath, ImportAssetOptions.ForceUpdate);
                how = "updated in place";
            }
            else
            {
                string err = AssetDatabase.MoveAsset(tmpPath, ControllerPath);
                how = string.IsNullOrEmpty(err) ? "created" : "MOVE FAILED: " + err;
            }
            return $"controller: {ControllerPath} {how} (Locomotion[Idle 0 / Walk {WalkSpeed} / Run {runSpeed} x{runTimeScale}], Air[JumpT], Fall, Float, Flail x{FlailTimeScale}, Land x{LandTimeScale}, IK pass)";
        }

        // ── 프리팹 ─────────────────────────────────────────

        static GameObject BuildRabbitPrefab(Material rabbitMat, Material umbrellaMat, StringBuilder log)
        {
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(RabbitModel);
            var umbrellaAsset = AssetDatabase.LoadAssetAtPath<GameObject>(UmbrellaDir + "/Umbrella.fbx");
            if (modelAsset == null || umbrellaAsset == null) { log.AppendLine("프리팹을 못 만들었다: 모델이 빠졌다"); return null; }

            var preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();   // 열린 씬을 건드리지 않는다
            var root = new GameObject("RabbitModel");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, preview);
            var modelRoot = new GameObject("ModelRoot").transform;
            modelRoot.SetParent(root.transform, false);
            modelRoot.localPosition = new Vector3(0f, CapsuleFeetY, 0f);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.name = "Rabbit";
            model.transform.SetParent(modelRoot, false);
            model.transform.localScale = Vector3.one * RabbitScale;
            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.avatar = AssetDatabase.LoadAllAssetsAtPath(RabbitModel).OfType<Avatar>().FirstOrDefault();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                r.sharedMaterials = Enumerable.Repeat(rabbitMat, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }

            // 우산: FBX가 블렌드 셰이프가 있어도 MeshRenderer로 들어오므로, 메시만 가져와 SkinnedMeshRenderer로 만든다 (블렌드 셰이프를 움직이려면 필요)
            var umbrellaSrc = umbrellaAsset.GetComponentInChildren<MeshFilter>(true);
            var umbrellaSrcSkin = umbrellaAsset.GetComponentInChildren<SkinnedMeshRenderer>(true);
            Mesh umbrellaMesh = umbrellaSrcSkin != null ? umbrellaSrcSkin.sharedMesh : umbrellaSrc != null ? umbrellaSrc.sharedMesh : null;
            Transform umbrellaSrcT = umbrellaSrcSkin != null ? umbrellaSrcSkin.transform : umbrellaSrc != null ? umbrellaSrc.transform : umbrellaAsset.transform;
            var umbrella = new GameObject("Umbrella");
            umbrella.transform.SetParent(root.transform, false);
            umbrella.transform.localScale = Vector3.one * UmbrellaScale;
            var umbrellaMeshGo = new GameObject("Mesh");
            umbrellaMeshGo.transform.SetParent(umbrella.transform, false);
            umbrellaMeshGo.transform.localRotation = umbrellaSrcT.rotation;
            umbrellaMeshGo.transform.localScale = umbrellaSrcT.lossyScale;
            var umbrellaRenderer = umbrellaMeshGo.AddComponent<SkinnedMeshRenderer>();
            umbrellaRenderer.sharedMesh = umbrellaMesh;
            umbrellaRenderer.sharedMaterial = umbrellaMat;
            umbrellaRenderer.updateWhenOffscreen = true;
            if (umbrellaMesh != null) umbrellaRenderer.localBounds = new Bounds(umbrellaMesh.bounds.center, umbrellaMesh.bounds.size * 1.6f);

            var vis = root.AddComponent<RabbitModelVisual>();
            var old = AssetDatabase.LoadAssetAtPath<GameObject>(RabbitPrefab);
            var oldVis = old != null ? old.GetComponent<RabbitModelVisual>() : null;
            if (oldVis != null && _keepTuned) EditorUtility.CopySerialized(oldVis, vis);   // 인스펙터에서 고친 값은 지킨다
            vis.animator = animator;
            vis.modelRoot = modelRoot;
            vis.umbrella = umbrella.transform;
            vis.umbrellaRenderer = umbrellaRenderer;

            var saved = PrefabUtility.SaveAsPrefabAsset(root, RabbitPrefab);
            bool hasAvatar = animator.avatar != null;
            int shapes = umbrellaRenderer != null && umbrellaRenderer.sharedMesh != null ? umbrellaRenderer.sharedMesh.blendShapeCount : -1;
            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);   // 이 뒤로는 root 아래 오브젝트를 읽지 않는다
            log.AppendLine($"prefab {RabbitPrefab}: {(saved != null ? "ok" : "FAILED")}, avatar {(hasAvatar ? "ok" : "MISSING")}, umbrella blend shapes {shapes}");
            return saved;
        }

        static GameObject BuildCarrotPrefab(Material carrotMat, Material glowMat, StringBuilder log)
        {
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CarrotDir + "/GoldenCarrot.fbx");
            if (modelAsset == null) { log.AppendLine("프리팹을 못 만들었다: 황금 당근 모델이 빠졌다"); return null; }

            var preview = UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();
            var root = new GameObject("GoldenCarrotVisual");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, preview);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localScale = Vector3.one * CarrotScale;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = Enumerable.Repeat(carrotMat, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();

            var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            halo.name = "Halo";
            Object.DestroyImmediate(halo.GetComponent<Collider>());
            halo.transform.SetParent(root.transform, false);
            var haloRenderer = halo.GetComponent<MeshRenderer>();
            haloRenderer.sharedMaterial = glowMat;
            haloRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            haloRenderer.receiveShadows = false;

            var lightGo = new GameObject("Glow Light");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0f, -1.2f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.8f, 0.3f);
            light.range = 9f;
            light.intensity = 14f;
            light.shadows = LightShadows.None;

            var vis = root.AddComponent<GoldenCarrotVisual>();
            var old = AssetDatabase.LoadAssetAtPath<GameObject>(CarrotPrefab);
            var oldVis = old != null ? old.GetComponent<GoldenCarrotVisual>() : null;
            if (oldVis != null && _keepTuned) EditorUtility.CopySerialized(oldVis, vis);
            vis.halo = halo.transform;
            vis.haloRenderer = haloRenderer;
            vis.glowLight = light;
            vis.model = model.transform;

            var saved = PrefabUtility.SaveAsPrefabAsset(root, CarrotPrefab);
            UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(preview);
            log.AppendLine($"prefab {CarrotPrefab}: {(saved != null ? "ok" : "FAILED")}");
            return saved;
        }
    }
}
