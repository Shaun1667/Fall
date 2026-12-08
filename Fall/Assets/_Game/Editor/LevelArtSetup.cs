using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Carrot.Game;
using Carrot.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Carrot.EditorTools
{
    /// <summary>
    /// 레벨 그래픽 에셋 만들기 (여러 번 실행해도 됨, 씬은 건드리지 않는다).
    /// - Carrot Drop/Setup/Build Level Art: 텍스처 임포트 설정 · 재질 · 가시/바퀴 프리팹 · Resources/LevelArt.asset.
    ///   LevelArt.asset이 이미 있으면 인스펙터에서 고친 값은 그대로 두고, 비어 있는 재질 · 프리팹 · 그림과 빠진 스킨만 채운다.
    /// - Carrot Drop/Setup/Build Level Art (reset values): LevelArt.asset 값을 시작 값(Docs/BALANCE.md 5장)으로 되돌린다.
    /// 재질은 같은 경로에 고쳐 써서 GUID가 바뀌지 않는다.
    /// </summary>
    public static class LevelArtSetup
    {
        const string Dir = "Assets/_Game/Art/Level";
        const string TexDir = Dir + "/Textures";
        const string MatDir = Dir + "/Materials";
        const string PropDir = Dir + "/Props";
        const string BgDir = Dir + "/Backgrounds";
        const string ShaderDir = "Assets/_Game/Art/Shaders";
        const string AssetPath = "Assets/_Game/Resources/LevelArt.asset";

        struct SkinDef
        {
            public string key, tex; public Color tint; public Color? cap; public float tile, capHeight;
            public SkinDef(string key, string tex, Color tint, Color? cap, float tile, float capHeight = 0.2f)
            { this.key = key; this.tex = tex; this.tint = tint; this.cap = cap; this.tile = tile; this.capHeight = capHeight; }
        }

        static readonly SkinDef[] Skins =
        {
            // 구간 발판
            new SkinDef("Cloud", "T_Cloud", new Color(0.9f, 0.93f, 1f), new Color(1f, 1f, 1f), 3f, 0.24f),
            new SkinDef("Wood", "T_Bark", Color.white, new Color(0.5f, 0.74f, 0.32f), 2.5f),
            new SkinDef("Canyon", "T_Sandstone", Color.white, new Color(0.98f, 0.84f, 0.6f), 3f),
            new SkinDef("Stone", "T_Cave", new Color(1.1f, 1.1f, 1.1f), new Color(0.45f, 0.68f, 0.56f), 3f),
            new SkinDef("Root", "T_Root", new Color(1.15f, 1.1f, 1.05f), new Color(0.74f, 0.56f, 0.36f), 3f),
            new SkinDef("Field", "T_Root", new Color(1.2f, 1.05f, 0.85f), new Color(0.52f, 0.72f, 0.26f), 3f, 0.3f),
            // 장치
            new SkinDef(LevelArt.Pad, "T_Pad", Color.white, Color.white, 3f, 0.16f),
            new SkinDef(LevelArt.Blink, "T_Crystal", Color.white, new Color(0.85f, 1f, 1f), 2f, 0.12f),
            new SkinDef(LevelArt.Crumble, "T_Crumble", Color.white, null, 2.5f),
            new SkinDef(LevelArt.Leaf, "T_Leaf", Color.white, null, 2f),
            new SkinDef(LevelArt.Conveyor, "T_Conveyor", Color.white, null, 1f),
            new SkinDef(LevelArt.Mover, "T_Plank", Color.white, new Color(0.62f, 0.7f, 0.85f), 2f, 0.14f),
            new SkinDef(LevelArt.Seesaw, "T_Plank", new Color(0.6f, 0.9f, 0.5f), null, 2f),
            new SkinDef(LevelArt.Spinner, "T_Plank", new Color(1f, 0.72f, 0.4f), null, 2f),
            new SkinDef(LevelArt.Flip, "T_Plank", new Color(0.78f, 0.6f, 1f), null, 2f),
            new SkinDef(LevelArt.Wall, "T_Cave", new Color(0.5f, 0.5f, 0.56f), null, 4f),
        };

        struct SectionDef { public string name, skin, bg; public float topY; public Color sky; public string[] props; public float bright; }

        static readonly SectionDef[] Sections =
        {
            new SectionDef { name = "1 · 구름 마을", topY = 225f, skin = "Cloud", bg = "BG_CloudVillage", bright = 1.3f, sky = new Color(0.62f, 0.8f, 0.95f), props = new[] { "Prop_Cloud" } },
            new SectionDef { name = "2 · 나무 꼭대기 숲", topY = 170f, skin = "Wood", bg = "BG_TreetopForest", sky = new Color(0.34f, 0.5f, 0.4f), props = new[] { "Prop_Forest" } },
            new SectionDef { name = "3 · 바람 협곡", topY = 130f, skin = "Canyon", bg = "BG_WindCanyon", sky = new Color(0.8f, 0.62f, 0.48f), props = new[] { "Prop_Canyon" } },
            new SectionDef { name = "4 · 폭포 동굴", topY = 90f, skin = "Stone", bg = "BG_WaterfallCave", sky = new Color(0.2f, 0.3f, 0.38f), props = new[] { "Prop_Cave" } },
            new SectionDef { name = "5 · 당근 뿌리 동굴", topY = 50f, skin = "Root", bg = "BG_CarrotRootCave", sky = new Color(0.25f, 0.18f, 0.14f), props = new[] { "Prop_Root" } },
            new SectionDef { name = "황금 당근밭", topY = 10f, skin = "Field", bg = "BG_GoldenField", sky = new Color(0.42f, 0.32f, 0.14f), props = new string[0] },
        };

        [MenuItem("Carrot Drop/Setup/Build Level Art")]
        public static void BuildMenu() => Debug.Log(Build());

        [MenuItem("Carrot Drop/Setup/Build Level Art (reset values)")]
        public static void BuildResetMenu() => Debug.Log(Build(false));

        static bool _reset;

        public static string Build(bool keepTunedValues = true)
        {
            var log = new StringBuilder("[CarrotDrop] Build Level Art\n");
            _reset = !keepTunedValues;
            foreach (var d in new[] { TexDir, MatDir, PropDir, BgDir, "Assets/_Game/Resources" }) EnsureFolder(d);

            var platform = Settings("ToonSettings_Level", s => { s.normalStrength = 0f; s.shadeEdge = 0.42f; s.shadeSoftness = 0.2f; s.shadeColor = new Color(0.62f, 0.6f, 0.72f, 1f); s.lightStrength = 0.9f; s.ambientStrength = 0.75f; s.rimStrength = 0f; s.outlineWidthPx = 1.6f; s.outlineColor = new Color(0.14f, 0.1f, 0.12f, 1f); s.outlineAlbedoMix = 0.3f; }, log);
            var prop = Settings("ToonSettings_LevelProp", s => { s.normalStrength = 0f; s.shadeEdge = 0.5f; s.shadeSoftness = 0.12f; s.shadeColor = new Color(0.66f, 0.6f, 0.7f, 1f); s.lightStrength = 0.9f; s.ambientStrength = 0.7f; s.rimStrength = 0.25f; s.outlineWidthPx = 1.6f; }, log);

            // 타일 텍스처 · 재질
            foreach (var f in Directory.GetFiles(TexDir, "T_*.png")) SetTex(f.Replace('\\', '/'), TextureWrapMode.Repeat, TextureWrapMode.Repeat, false, 1024);
            var fresh = ScriptableObject.CreateInstance<LevelArt>();
            var skins = new List<LevelArt.Skin>();
            foreach (var d in Skins)
            {
                var skin = new LevelArt.Skin { key = d.key, tile = d.tile, capHeight = d.capHeight };
                skin.body = ToonMaterial($"{MatDir}/M_LA_{d.key}.mat", $"{TexDir}/{d.tex}.png", platform, d.tint, log);
                if (d.cap.HasValue) skin.cap = ToonMaterial($"{MatDir}/M_LA_{d.key}_Cap.mat", $"{TexDir}/T_White.png", platform, d.cap.Value, log);
                skins.Add(skin);
            }
            fresh.skins = skins.ToArray();

            // 효과 · 배경 재질
            fresh.windMaterial = FxMaterial($"{MatDir}/M_LA_Wind.mat", "CarrotDrop/FlowFx", $"{TexDir}/T_WindStreaks.png", m => { m.SetFloat("_Tile", 9f); m.SetFloat("_EdgeFade", 1f); }, log);
            fresh.updraftMaterial = UpdraftMaterial(log);
            fresh.waterMaterial = FxMaterial($"{MatDir}/M_LA_Water.mat", "CarrotDrop/FlowFx", $"{TexDir}/T_WaterStreaks.png", m => { m.SetFloat("_Tile", 7f); m.SetFloat("_EdgeFade", 0.4f); }, log);
            fresh.backdropMaterial = FxMaterial($"{MatDir}/M_LA_Backdrop.mat", "CarrotDrop/Backdrop", null, m => { }, log);

            // 가시 · 바퀴 프리팹
            fresh.thornsPrefab = PropPrefab("Thorns", prop, false, log);
            fresh.wheelPrefab = PropPrefab("Wheel", prop, true, log);

            // 구간
            var sections = new List<LevelArt.Section>();
            foreach (var d in Sections)
            {
                var s = new LevelArt.Section { name = d.name, topY = d.topY, ledgeSkin = d.skin, skyColor = d.sky, backdropTint = d.bright > 0f ? new Color(d.bright, d.bright, d.bright, 1f) : Color.white };
                string bg = $"{BgDir}/{d.bg}.png";
                if (File.Exists(bg)) { SetTex(bg, TextureWrapMode.Mirror, TextureWrapMode.Clamp, false, 2048); s.backdrop = AssetDatabase.LoadAssetAtPath<Texture2D>(bg); }
                var props = new List<Texture2D>();
                foreach (var p in d.props)
                    foreach (var f in Directory.GetFiles(BgDir, p + "*.png").OrderBy(x => x))
                    {
                        string path = f.Replace('\\', '/');
                        SetTex(path, TextureWrapMode.Clamp, TextureWrapMode.Clamp, true, 1024);
                        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                        if (t != null) props.Add(t);
                    }
                s.props = props.ToArray();
                sections.Add(s);
            }
            fresh.sections = sections.ToArray();

            var art = AssetDatabase.LoadAssetAtPath<LevelArt>(AssetPath);
            if (art == null)
            {
                AssetDatabase.CreateAsset(fresh, AssetPath);
                art = fresh;
                log.AppendLine("created " + AssetPath);
            }
            else
            {
                if (keepTunedValues) Merge(art, fresh, log);
                else { EditorUtility.CopySerialized(fresh, art); art.name = "LevelArt"; log.AppendLine("reset values: " + AssetPath); }
                Object.DestroyImmediate(fresh);
                EditorUtility.SetDirty(art);
            }
            AssetDatabase.SaveAssets();
            log.AppendLine($"LevelArt: skins {art.skins.Length}, sections {art.sections.Length}, thorns {(art.thornsPrefab != null ? "ok" : "-")}, wheel {(art.wheelPrefab != null ? "ok" : "-")}, backdrops {art.sections.Count(s => s.backdrop != null)}, props {art.sections.Sum(s => s.props != null ? s.props.Length : 0)}");
            LevelArtEditPreview.Schedule();
            return log.ToString();
        }

        // 고친 값은 두고 빈 참조 · 빠진 스킨 · 구간만 채운다
        static void Merge(LevelArt art, LevelArt fresh, StringBuilder log)
        {
            var skins = new List<LevelArt.Skin>(art.skins ?? new LevelArt.Skin[0]);
            foreach (var f in fresh.skins)
            {
                var have = skins.FirstOrDefault(s => s != null && s.key == f.key);
                if (have == null) { skins.Add(f); log.AppendLine("added skin " + f.key); continue; }
                if (have.body == null) have.body = f.body;
                if (have.cap == null && f.cap != null && have.capHeight > 0f) have.cap = f.cap;
            }
            art.skins = skins.ToArray();
            if (art.sections == null || art.sections.Length == 0) art.sections = fresh.sections;
            else
                for (int i = 0; i < art.sections.Length && i < fresh.sections.Length; i++)
                {
                    if (art.sections[i].backdrop == null) art.sections[i].backdrop = fresh.sections[i].backdrop;
                    if (art.sections[i].props == null || art.sections[i].props.Length == 0) art.sections[i].props = fresh.sections[i].props;
                    if (string.IsNullOrEmpty(art.sections[i].ledgeSkin)) art.sections[i].ledgeSkin = fresh.sections[i].ledgeSkin;
                }
            if (art.windMaterial == null) art.windMaterial = fresh.windMaterial;
            if (art.waterMaterial == null) art.waterMaterial = fresh.waterMaterial;
            if (art.updraftMaterial == null) art.updraftMaterial = fresh.updraftMaterial;
            if (art.backdropMaterial == null) art.backdropMaterial = fresh.backdropMaterial;
            if (art.thornsPrefab == null) art.thornsPrefab = fresh.thornsPrefab;
            if (art.wheelPrefab == null) art.wheelPrefab = fresh.wheelPrefab;
        }

        static Material UpdraftMaterial(StringBuilder log)
        {
            SetTex($"{TexDir}/T_WindWisps.png", TextureWrapMode.Repeat, TextureWrapMode.Repeat, false, 1024);
            return FxMaterial($"{MatDir}/M_LA_Updraft.mat", "CarrotDrop/FlowFx", $"{TexDir}/T_WindWisps.png", m => { m.SetFloat("_Tile", 11f); m.SetFloat("_EdgeFade", 1.5f); m.SetFloat("_Sway", 1.1f); m.SetFloat("_SwayFreq", 0.38f); }, log);
        }

        /// <summary>상승기류 재질만 만들어 LevelArt.asset에 넣는다 (다른 값 · 에셋은 건드리지 않음). Build도 같은 일을 한다</summary>
        public static string AddUpdraftMaterial()
        {
            var log = new StringBuilder();
            var art = AssetDatabase.LoadAssetAtPath<LevelArt>(AssetPath);
            if (art == null) return "LevelArt.asset이 없다";
            var mat = UpdraftMaterial(log);
            if (art.updraftMaterial == null) { art.updraftMaterial = mat; EditorUtility.SetDirty(art); }
            AssetDatabase.SaveAssets();
            LevelArtEditPreview.Schedule();
            return log + "updraftMaterial=" + (art.updraftMaterial != null ? art.updraftMaterial.name : "null");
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

        static void SetTex(string path, TextureWrapMode wrapU, TextureWrapMode wrapV, bool alpha, int maxSize)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { AssetDatabase.ImportAsset(path); ti = AssetImporter.GetAtPath(path) as TextureImporter; }
            if (ti == null) return;
            if (ti.textureType == TextureImporterType.Default && ti.sRGBTexture && ti.maxTextureSize == maxSize && ti.alphaIsTransparency == alpha
                && ti.wrapModeU == wrapU && ti.wrapModeV == wrapV && ti.npotScale == TextureImporterNPOTScale.None) return;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.maxTextureSize = maxSize;
            ti.alphaIsTransparency = alpha;
            ti.wrapModeU = wrapU;
            ti.wrapModeV = wrapV;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.SaveAndReimport();
        }

        // 있으면 셰이더 · 텍스처 · 툰 설정만 다시 넣고 색(_BaseColor)은 그대로 둔다 (인스펙터에서 고친 색 보존)
        static Material ToonMaterial(string path, string texPath, ToonCharacterSettings s, Color tint, StringBuilder log)
        {
            var shader = Shader.Find(ToonCharacterSettings.ShaderName);
            if (shader == null) { log.AppendLine("셰이더가 없다: " + ToonCharacterSettings.ShaderName); return null; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                mat.SetColor("_BaseColor", tint);
                AssetDatabase.CreateAsset(mat, path);
                log.AppendLine("created " + path);
            }
            if (mat.shader != shader) mat.shader = shader;
            if (_reset) mat.SetColor("_BaseColor", tint);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (tex == null) log.AppendLine("텍스처가 없다: " + texPath);
            mat.SetTexture("_BaseMap", tex);
            s.ApplyTo(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material FxMaterial(string path, string shaderName, string texPath, System.Action<Material> defaults, StringBuilder log)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) { log.AppendLine("셰이더가 없다: " + shaderName); return null; }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                defaults(mat);
                AssetDatabase.CreateAsset(mat, path);
                log.AppendLine("created " + path);
            }
            if (mat.shader != shader) mat.shader = shader;
            if (texPath != null) mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Props/{name}.fbx → Props/{name}.prefab. 가장 긴 변이 1 m, 가운데가 원점이 되게 감싼다 (크기는 LevelArt 값으로).
        /// flat = 원판 모양: 가장 얇은 축이 z(카메라 쪽)를 보게 돌린다.
        /// </summary>
        static GameObject PropPrefab(string name, ToonCharacterSettings settings, bool flat, StringBuilder log)
        {
            string fbx = $"{PropDir}/{name}.fbx", tex = $"{PropDir}/{name}_base.png", prefabPath = $"{PropDir}/{name}.prefab";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (model == null) { log.AppendLine("모델이 없다 (건너뜀): " + fbx); return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath); }
            var mi = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (mi != null && (mi.materialImportMode != ModelImporterMaterialImportMode.None || mi.importAnimation || mi.importCameras || mi.importLights))
            {
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.importAnimation = false; mi.importCameras = false; mi.importLights = false;
                mi.SaveAndReimport();
                model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            }
            SetTex(tex, TextureWrapMode.Repeat, TextureWrapMode.Repeat, false, 2048);
            var mat = ToonMaterial($"{MatDir}/M_LA_{name}.mat", tex, settings, Color.white, log);

            var scene = EditorSceneManager.NewPreviewScene();
            GameObject saved = null;
            try
            {
                var root = new GameObject(name);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
                inst.transform.SetParent(root.transform, false);
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                    r.sharedMaterials = mats;
                }
                Bounds b = BoundsOf(inst);
                if (flat)
                {
                    Vector3 s = b.size;
                    if (s.x <= s.y && s.x <= s.z) inst.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * inst.transform.rotation;
                    else if (s.y <= s.x && s.y <= s.z) inst.transform.rotation = Quaternion.Euler(90f, 0f, 0f) * inst.transform.rotation;
                    b = BoundsOf(inst);
                }
                float max = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                float k = max > 1e-4f ? 1f / max : 1f;
                inst.transform.localScale *= k;
                b = BoundsOf(inst);
                inst.transform.position -= b.center;
                saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                log.AppendLine($"prefab {prefabPath}: bounds {b.size.x:0.00} x {b.size.y:0.00} x {b.size.z:0.00}");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
            return saved;
        }

        static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
