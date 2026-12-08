using System.Collections.Generic;
using Carrot.Level;
using Carrot.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Carrot.Game
{
    /// <summary>
    /// LevelArt 에셋대로 씬의 그레이박스 위에 그래픽을 겹쳐 만든 것들의 뿌리("LevelArt (generated)").
    /// - 그레이박스(콜라이더 · 스크립트가 붙은 상자)는 그대로 두고 렌더러만 forceRenderingOff로 숨긴다. 그래픽은 이 뿌리 아래 따로 만들어 매 프레임 위치 · 회전 · 크기 · 보임을 따라간다.
    ///   그래서 깜빡임 · 무너짐 · 눌림 · 흔들림 · 회전이 그대로 보인다. 판정 · 물리 · 씬 파일은 바뀌지 않는다.
    /// - 무엇으로 그릴지는 이름이 아니라 붙은 스크립트로 정한다 (JumpPad → 점프대, BlinkingPlatform → 깜빡이 ...). 스크립트 없는 단단한 상자는 구간(높이)별 발판.
    /// - preview = true면 에디터 미리보기: 만든 것 모두 HideFlags.DontSave라 씬에 저장되지 않는다 (Editor/LevelArtEditPreview가 부른다).
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class LevelArtRuntime : MonoBehaviour
    {
        public const string RootName = "LevelArt (generated)";

        public class Link
        {
            public Renderer src;
            public Transform srcT, art;
            public Vector3 built;
            public bool visible = true;
            public JumpPad pad; public int padLevel; public Color padColor; public Renderer padRenderer; public int padBandIndex = -1;
            public ConveyorPlatform conveyor; public Renderer scrollRenderer; public float scroll, tile;
            public MovingPlatform wheelCar; public Transform wheelSpin; public Vector3 wheelCenter;
        }

        public readonly List<Link> links = new List<Link>();
        readonly List<Renderer> _hidden = new List<Renderer>();
        readonly List<Object> _owned = new List<Object>();
        readonly Dictionary<string, Mesh> _meshes = new Dictionary<string, Mesh>();
        LevelArt _art;
        bool _preview;
        JumpPadTuning _padTuning;
        MaterialPropertyBlock _mpb;

        static readonly List<LevelArtRuntime> All = new List<LevelArtRuntime>();
        static bool _rebuild;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");
        static readonly int ScrollSpeed = Shader.PropertyToID("_ScrollSpeed");
        static readonly int MainTex = Shader.PropertyToID("_MainTex");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int Desaturate = Shader.PropertyToID("_Desaturate");
        static readonly int HazeColor = Shader.PropertyToID("_HazeColor");
        static readonly int Haze = Shader.PropertyToID("_Haze");
        static readonly int FadeY = Shader.PropertyToID("_FadeY");
        static readonly int Dir = Shader.PropertyToID("_Dir");
        static readonly int Speed = Shader.PropertyToID("_Speed");
        static readonly int Fill = Shader.PropertyToID("_Fill");
        static readonly int Streak = Shader.PropertyToID("_Streak");

        // ───────────────────────── 만들기 · 지우기 ─────────────────────────

        /// <summary>씬의 레벨 그래픽을 (다시) 만든다. 붙일 것이 없거나 꺼져 있으면 null</summary>
        public static LevelArtRuntime Build(Scene scene, bool preview)
        {
            Remove(scene);
            if (!scene.IsValid() || !scene.isLoaded) return null;
            var art = Resources.Load<LevelArt>(LevelArt.ResourceName);
            if (art == null || !art.useLevelArt) return null;

            var sources = new List<MeshRenderer>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                    if ((r.gameObject.hideFlags & HideFlags.DontSave) == 0) sources.Add(r);

            var go = new GameObject(RootName);
            if (preview) go.hideFlags = HideFlags.DontSave;
            if (go.scene != scene) SceneManager.MoveGameObjectToScene(go, scene);
            var rt = go.AddComponent<LevelArtRuntime>();
            rt._art = art;
            rt._preview = preview;
            rt._mpb = new MaterialPropertyBlock();
            var mgr = Object.FindAnyObjectByType<JumpPadManager>();
            rt._padTuning = mgr != null ? mgr.tuning : null;
            All.Add(rt);

            foreach (var r in sources) rt.Attach(r);
            if (rt.links.Count == 0 && rt._hidden.Count == 0)
            {
                // 레벨이 아닌 씬 (타이틀 등)
                rt.Teardown();
                return null;
            }
            if (art.backgrounds) rt.BuildBackgrounds();
            rt.Sync();
            return rt;
        }

        public static void Remove(Scene scene)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var rt = All[i];
                if (rt == null) { All.RemoveAt(i); continue; }
                if (rt.gameObject.scene == scene) rt.Teardown();
            }
        }

        public static void RemoveAll()
        {
            for (int i = All.Count - 1; i >= 0; i--)
                if (All[i] != null) All[i].Teardown();
            All.Clear();
            // 목록을 잃은 것 (스크립트를 다시 읽은 뒤)
            foreach (var rt in Resources.FindObjectsOfTypeAll<LevelArtRuntime>())
                if (rt != null && rt.gameObject.scene.IsValid()) rt.Teardown();
        }

        public static IReadOnlyList<LevelArtRuntime> Instances => All;

        /// <summary>실행 중 에셋 값을 고쳤을 때 — 다음 프레임에 다시 만든다</summary>
        public static void RebuildSoon()
        {
            _rebuild = true;
            All.RemoveAll(a => a == null);
            if (All.Count == 0 && Application.isPlaying)
            {
                _rebuild = false;
                Build(SceneManager.GetActiveScene(), false);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); _rebuild = false; }

        void Teardown()
        {
            All.Remove(this);
            foreach (var r in _hidden) if (r != null) r.forceRenderingOff = false;
            _hidden.Clear();
            foreach (var o in _owned) Kill(o);
            _owned.Clear();
            _meshes.Clear();
            links.Clear();
            if (this != null) { gameObject.SetActive(false); Kill(gameObject); }
        }

        void OnDestroy()
        {
            All.Remove(this);
            foreach (var r in _hidden) if (r != null) r.forceRenderingOff = false;
            foreach (var o in _owned) Kill(o);
        }

        static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        // ───────────────────────── 매 프레임 따라가기 ─────────────────────────

        void LateUpdate()
        {
            if (_rebuild)
            {
                _rebuild = false;
                Build(gameObject.scene, false);
                return;
            }
            Sync();
        }

        /// <summary>그래픽을 그레이박스에 맞춘다. 다시 만들어야 하면(원본이 사라짐 · 크기가 바뀜 · 편집 중) true</summary>
        public bool Sync()
        {
            bool stale = false;
            bool playing = Application.isPlaying;
            for (int i = 0; i < links.Count; i++)
            {
                var l = links[i];
                if (l.src == null || l.art == null)
                {
                    if (l.art != null) l.art.gameObject.SetActive(false);
                    stale = true;
                    continue;
                }
                bool vis = l.src.enabled && l.src.gameObject.activeInHierarchy;
                if (vis != l.visible) { l.visible = vis; l.art.gameObject.SetActive(vis); }
                if (!vis) continue;

                Vector3 scale = l.srcT.lossyScale;
                if (!playing && (scale - l.built).sqrMagnitude > 1e-6f) stale = true;
                if (l.wheelSpin == null)
                {
                    l.art.SetPositionAndRotation(l.srcT.position, l.srcT.rotation);
                    l.art.localScale = new Vector3(Div(scale.x, l.built.x), Div(scale.y, l.built.y), Div(scale.z, l.built.z));
                }
                else
                {
                    l.art.position = l.srcT.position;
                    if (l.wheelCar != null)
                    {
                        Vector3 d = l.wheelCar.transform.position - l.wheelCenter;
                        l.wheelSpin.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f);
                    }
                }

                if (l.pad != null)
                {
                    Color c = PadColor(l.pad.level);
                    if (c != l.padColor || l.pad.level != l.padLevel)
                    {
                        l.padLevel = l.pad.level;
                        l.padColor = c;
                        l.padRenderer.GetPropertyBlock(_mpb);
                        _mpb.SetColor(BaseColor, c);
                        // 화살표가 위로(+Y) 흐르게: 옆면은 v = 높이라 v를 줄이는 쪽으로 민다. 윗면(v = z)은 같은 값으로 화면 안쪽(+Z)으로 흐른다
                        _mpb.SetVector(ScrollSpeed, new Vector4(0f, -_art.padArrowScrollSpeed / Mathf.Max(0.2f, _art.padArrowTile), 0f, 0f));
                        if (l.padBandIndex >= 0) l.padRenderer.SetPropertyBlock(_mpb, l.padBandIndex);
                        else l.padRenderer.SetPropertyBlock(_mpb);
                    }
                }
                if (l.conveyor != null && l.scrollRenderer != null)
                {
                    float v = l.conveyor.beltSpeed;
                    if (playing) l.scroll = Mathf.Repeat(l.scroll - Mathf.Abs(v) * Time.deltaTime / Mathf.Max(0.1f, l.tile), 1f);
                    l.scrollRenderer.GetPropertyBlock(_mpb);
                    _mpb.SetVector(BaseMapSt, new Vector4(v < 0f ? -1f : 1f, 1f, l.scroll, 0f));
                    l.scrollRenderer.SetPropertyBlock(_mpb);
                }
            }
            return stale;
        }

        static float Div(float a, float b) => Mathf.Abs(b) > 1e-5f ? a / b : 1f;

        Color PadColor(int level)
        {
            Color c = _padTuning != null ? _padTuning.ColorOf(level) : Color.white;
            c = Color.Lerp(c, Color.white, _art.padColorLift);
            if (_art.padBodyFromSection) c *= _art.padTopTint;
            c.a = 1f;
            return c;
        }

        /// <summary>그래픽 오브젝트(또는 그 자식)가 겹쳐 그리는 원본 — 에디터에서 그래픽을 클릭하면 원본을 고르게</summary>
        public GameObject SourceOf(Transform t)
        {
            while (t != null && t.parent != transform) t = t.parent;
            if (t == null) return null;
            foreach (var l in links) if (l.art == t) return l.src != null ? l.src.gameObject : null;
            return null;
        }

        // ───────────────────────── 원본 하나에 붙이기 ─────────────────────────

        void Attach(MeshRenderer r)
        {
            var go = r.gameObject;
            if (go.GetComponentInParent<PlayerController>() != null || go.GetComponent<CarrotPickup>() != null) return;
            var col = go.GetComponent<Collider>();
            string name = go.name;

            if (col == null)
            {
                if (name.StartsWith("Backdrop_")) { if (_art.backgrounds) Hide(r); }
                else if (name.StartsWith("WheelHub") && _art.platforms && _art.wheelPrefab != null) AttachWheel(r);
                return;
            }

            var updraft = go.GetComponent<Updraft>();
            var current = go.GetComponent<AirCurrent>();
            if (updraft != null || current != null)
            {
                if (!_art.effects || _art.windMaterial == null) return;
                if (updraft != null) AttachFlow(r, Vector2.up, _art.updraftColor, _art.updraftFlowSpeed, _art.updraftMaterial != null ? _art.updraftMaterial : _art.windMaterial, 0.06f, 0f);
                else if (current.IsWaterfall) AttachFlow(r, Vector2.down, _art.waterColor, _art.waterFlowSpeed, _art.waterMaterial != null ? _art.waterMaterial : _art.windMaterial, 0.5f, _art.waterFrontAlpha);
                else
                {
                    Vector2 d = new Vector2(current.acceleration.x, current.acceleration.y);
                    AttachFlow(r, d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.right, _art.crosswindColor, _art.crosswindFlowSpeed, _art.windMaterial, 0.1f, 0f);
                }
                return;
            }

            if (!_art.platforms) return;
            if (go.GetComponent<UmbrellaHazard>() != null)
            {
                if (col is BoxCollider && _art.thornsPrefab != null) AttachThorns(r);
                return;
            }
            if (!(col is BoxCollider) || col.isTrigger) return;

            string key;
            var pad = go.GetComponent<JumpPad>();
            var rot = go.GetComponent<RotatingPlatform>();
            if (pad != null) key = LevelArt.Pad;
            else if (go.GetComponent<BlinkingPlatform>() != null) key = LevelArt.Blink;
            else if (go.GetComponent<CrumblingPlatform>() != null) key = LevelArt.Crumble;
            else if (go.GetComponent<WeakPlatform>() != null) key = LevelArt.Leaf;
            else if (go.GetComponent<ConveyorPlatform>() != null) key = LevelArt.Conveyor;
            else if (rot != null) key = rot.mode == RotatingPlatform.Mode.Flip ? LevelArt.Flip : LevelArt.Spinner;
            else if (go.GetComponent<SeesawPlatform>() != null) key = LevelArt.Seesaw;
            else if (go.GetComponent<MovingPlatform>() != null) key = LevelArt.Mover;
            else if (name.StartsWith("Wall")) key = LevelArt.Wall;
            else
            {
                Vector3 s = r.transform.lossyScale;
                int si = _art.SectionIndex(r.transform.position.y + s.y * 0.5f - 0.01f);
                key = si >= 0 ? _art.sections[si].ledgeSkin : null;
            }
            var skin = key != null ? _art.FindSkin(key) : null;
            if (skin == null || skin.body == null) return;

            var link = NewLink(r, key);
            Vector3 size = link.built;
            if (pad != null && _art.padBodyFromSection)
            {
                AttachPad(link, pad, skin, size);
                return;
            }
            bool cap = skin.cap != null && skin.capHeight > 0.001f && size.y > skin.capHeight * 1.5f;
            var mf = link.art.gameObject.AddComponent<MeshFilter>();
            float tile = pad != null ? _art.padArrowTile : skin.tile;   // 점프대 화살표 간격은 LevelArt.padArrowTile 하나로
            mf.sharedMesh = BoxMesh(size, tile, cap ? skin.capHeight : 0f, skin.capOverhang, tile);
            var mr = link.art.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterials = cap ? new[] { skin.body, skin.cap } : new[] { skin.body };
            if (pad != null)
            {
                link.pad = pad;
                link.padRenderer = mr;
                link.padLevel = int.MinValue;
            }
            var conveyor = go.GetComponent<ConveyorPlatform>();
            if (conveyor != null && pad == null)
            {
                link.conveyor = conveyor;
                link.scrollRenderer = mr;
                link.tile = skin.tile;
            }
        }

        // 점프대: 몸통 = 그 구간의 발판 스킨(지형처럼 보이게), 윗면 띠 = 단계 색 (+ 화살표). 단계 색은 띠(재질 1번)에만 칠한다
        void AttachPad(Link link, JumpPad pad, LevelArt.Skin padSkin, Vector3 size)
        {
            int si = _art.SectionIndex(link.srcT.position.y + size.y * 0.5f - 0.01f);
            var ground = si >= 0 ? _art.FindSkin(_art.sections[si].ledgeSkin) : null;
            var bodyMat = ground != null && ground.body != null ? ground.body : padSkin.body;
            var topMat = _art.padArrows || padSkin.cap == null ? padSkin.body : padSkin.cap;
            float band = Mathf.Min(_art.padBandHeight, size.y * 0.5f);
            var mf = link.art.gameObject.AddComponent<MeshFilter>();
            mf.sharedMesh = BoxMesh(size, ground != null ? ground.tile : padSkin.tile, band, _art.padBandOverhang, _art.padArrowTile);
            var mr = link.art.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { bodyMat, topMat };
            link.pad = pad;
            link.padRenderer = mr;
            link.padBandIndex = 1;
            link.padLevel = int.MinValue;
        }

        Link NewLink(Renderer r, string label)
        {
            Hide(r);
            var art = NewObject(label + " · " + r.gameObject.name, transform);
            art.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
            var link = new Link { src = r, srcT = r.transform, art = art.transform, built = r.transform.lossyScale };
            links.Add(link);
            return link;
        }

        void Hide(Renderer r)
        {
            r.forceRenderingOff = true;   // 저장되지 않는 값 — enabled(깜빡임 · 무너짐이 쓰는 값)는 건드리지 않는다
            _hidden.Add(r);
        }

        GameObject NewObject(string name, Transform parent)
        {
            var go = new GameObject(name);
            if (_preview) go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(parent, false);
            return go;
        }

        GameObject Spawn(GameObject prefab, Transform parent)
        {
            var go = Instantiate(prefab, parent, false);
            go.name = prefab.name;
            if (_preview)
                foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
            return go;
        }

        void AttachThorns(MeshRenderer r)
        {
            var link = NewLink(r, "Thorns");
            Vector3 size = link.built;
            float sp = Mathf.Max(0.5f, _art.thornSpacing);
            int cols = Mathf.Max(1, Mathf.RoundToInt(size.x / sp)), rows = Mathf.Max(1, Mathf.RoundToInt(size.y / sp));
            float cw = size.x / cols, ch = size.y / rows;
            var rng = new System.Random(cols * 131 + rows * 17);
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                {
                    var t = Spawn(_art.thornsPrefab, link.art).transform;
                    float jx = ((float)rng.NextDouble() - 0.5f) * 0.3f * cw, jy = ((float)rng.NextDouble() - 0.5f) * 0.2f * ch;
                    float jz = ((float)rng.NextDouble() - 0.5f) * Mathf.Min(2f, size.z * 0.4f);
                    t.localPosition = new Vector3(-size.x * 0.5f + (x + 0.5f) * cw + jx, -size.y * 0.5f + (y + 0.5f) * ch + jy, jz);
                    t.localRotation = Quaternion.Euler(0f, rng.Next(2) * 180f, (float)rng.NextDouble() * 360f);
                    t.localScale = Vector3.one * Mathf.Max(cw, ch) * _art.thornSize * (0.9f + 0.2f * (float)rng.NextDouble());
                }
        }

        void AttachWheel(MeshRenderer r)
        {
            var link = NewLink(r, "Wheel");
            link.art.rotation = Quaternion.identity;
            var spin = NewObject("Spin", link.art).transform;
            var model = Spawn(_art.wheelPrefab, spin).transform;
            model.localScale = Vector3.one * link.built.x * _art.wheelScale;
            _mpb.Clear();
            _mpb.SetColor(BaseColor, _art.wheelTint);
            foreach (var mr in model.GetComponentsInChildren<Renderer>(true)) mr.SetPropertyBlock(_mpb);
            _mpb.Clear();
            link.wheelSpin = spin;
            link.wheelCenter = r.transform.position;
            // 이 바퀴를 도는 칸 하나 (원 가운데 = 시작 위치 + 반지름)
            float best = 1.5f;
            foreach (var m in FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None))
            {
                if (m.mode != MovingPlatform.Mode.Circle || m.gameObject.scene != gameObject.scene) continue;
                Vector3 origin = Application.isPlaying ? m.Origin : m.transform.position;
                Vector3 center = origin + new Vector3(0f, Mathf.Max(0.1f, m.offset.x), 0f);
                float d = Vector2.Distance(center, r.transform.position);
                if (d < best) { best = d; link.wheelCar = m; link.wheelCenter = new Vector3(center.x, center.y, r.transform.position.z); }
            }
        }

        void AttachFlow(MeshRenderer r, Vector2 dir, Color color, float speed, Material mat, float fill, float frontAlpha)
        {
            var link = NewLink(r, "Flow");
            Vector3 size = link.built;
            var mesh = QuadMesh(size.x, size.y);
            FlowQuad(link.art, "Back", mesh, mat, size.z * 0.5f - 0.15f, dir, color, speed, fill, 0.75f);
            float front = frontAlpha > 0f ? frontAlpha : 0.55f;
            var c = color; c.a *= front;
            FlowQuad(link.art, "Front", mesh, mat, -size.z * 0.5f - 0.1f, dir, c, speed * 1.3f, frontAlpha > 0f ? 0.25f : 0f, 1f);
        }

        void FlowQuad(Transform parent, string name, Mesh mesh, Material mat, float z, Vector2 dir, Color color, float speed, float fill, float streak)
        {
            var go = NewObject(name, parent);
            go.transform.localPosition = new Vector3(0f, 0f, z);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _mpb.Clear();
            _mpb.SetColor(ColorId, color);
            _mpb.SetVector(Dir, new Vector4(dir.x, dir.y, 0f, 0f));
            _mpb.SetFloat(Speed, speed);
            _mpb.SetFloat(Fill, fill);
            _mpb.SetFloat(Streak, streak);
            mr.SetPropertyBlock(_mpb);
            _mpb.Clear();
        }

        // ───────────────────────── 배경 ─────────────────────────

        void BuildBackgrounds()
        {
            var mat = _art.backdropMaterial;
            if (mat == null || _art.sections == null || _art.sections.Length == 0) return;
            var bg = NewObject("Backgrounds", transform).transform;

            // 하늘: 구간 색이 위에서 아래로 섞이는 큰 판
            {
                var ys = new List<float>(); var cs = new List<Color>();
                ys.Add(_art.sections[0].topY + 80f); cs.Add(_art.sections[0].skyColor);
                for (int i = 0; i < _art.sections.Length; i++)
                {
                    ys.Add((_art.sections[i].topY + _art.SectionBottom(i)) * 0.5f);
                    cs.Add(_art.sections[i].skyColor);
                }
                ys.Add(_art.mapBottom - 80f); cs.Add(_art.sections[_art.sections.Length - 1].skyColor);
                var mesh = Own(new Mesh { name = "LevelArt Sky" });
                var v = new List<Vector3>(); var col = new List<Color>(); var uv = new List<Vector2>(); var tri = new List<int>();
                for (int i = 0; i < ys.Count; i++)
                {
                    v.Add(new Vector3(-400f, ys[i], 0f)); v.Add(new Vector3(400f, ys[i], 0f));
                    col.Add(cs[i]); col.Add(cs[i]);
                    uv.Add(new Vector2(0f, 0.5f)); uv.Add(new Vector2(1f, 0.5f));
                    if (i > 0) { int a = i * 2 - 2; tri.AddRange(new[] { a, a + 1, a + 2, a + 1, a + 3, a + 2 }); }
                }
                mesh.SetVertices(v); mesh.SetColors(col); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
                var mr = BackQuad(bg, "Sky", mesh, mat, new Vector3(0f, 0f, _art.skyZ));
                _mpb.Clear();
                _mpb.SetTexture(MainTex, Texture2D.whiteTexture);
                _mpb.SetColor(ColorId, Color.white);
                _mpb.SetFloat(Desaturate, 0f); _mpb.SetFloat(Haze, 0f); _mpb.SetFloat(FadeY, 0f);
                mr.SetPropertyBlock(_mpb);
            }

            for (int i = 0; i < _art.sections.Length; i++)
            {
                var s = _art.sections[i];
                float top = s.topY, bottom = _art.SectionBottom(i);
                if (s.backdrop != null)
                {
                    float ov = Mathf.Max(0f, _art.backdropOverlap);
                    float h = Mathf.Max(top - bottom + ov * 2f, 40f);
                    float aspect = (float)s.backdrop.width / Mathf.Max(1, s.backdrop.height);
                    const float w = 220f;
                    var mesh = Own(new Mesh { name = "LevelArt Backdrop" });
                    float u = w / (h * aspect) * 0.5f;
                    mesh.SetVertices(new List<Vector3> { new Vector3(-w / 2, -h / 2, 0), new Vector3(-w / 2, h / 2, 0), new Vector3(w / 2, h / 2, 0), new Vector3(w / 2, -h / 2, 0) });
                    mesh.SetUVs(0, new List<Vector2> { new Vector2(0.5f - u, 0), new Vector2(0.5f - u, 1), new Vector2(0.5f + u, 1), new Vector2(0.5f + u, 0) });
                    mesh.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
                    mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); mesh.RecalculateBounds();
                    var mr = BackQuad(bg, "Backdrop " + s.name, mesh, mat, new Vector3(0f, (top + bottom) * 0.5f, _art.backdropZ));
                    _mpb.Clear();
                    _mpb.SetTexture(MainTex, s.backdrop);
                    Color tint = s.backdropTint * _art.backdropBrightness; tint.a = 1f;
                    _mpb.SetColor(ColorId, tint);
                    _mpb.SetFloat(Desaturate, _art.backdropDesaturate);
                    _mpb.SetColor(HazeColor, s.skyColor); _mpb.SetFloat(Haze, _art.backdropHaze);
                    _mpb.SetFloat(FadeY, ov > 0f ? Mathf.Clamp(ov * 2f / h, 0f, 0.5f) : 0f);
                    mr.SetPropertyBlock(_mpb);
                }

                if (s.props == null || s.props.Length == 0 || _art.propsPerSection <= 0) continue;
                var rng = new System.Random(_art.propSeed * 1000 + i * 37);
                for (int k = 0; k < _art.propsPerSection; k++)
                {
                    var tex = s.props[k % s.props.Length];
                    if (tex == null) continue;
                    float ph = Mathf.Lerp(_art.propHeight.x, _art.propHeight.y, (float)rng.NextDouble());
                    float pw = ph * tex.width / Mathf.Max(1, tex.height);
                    float depth01 = (float)rng.NextDouble();
                    // 가로로 고르게 나누고 조금씩 흩는다
                    float x = Mathf.Lerp(-48f, 48f, (k + 0.5f) / _art.propsPerSection) + ((float)rng.NextDouble() - 0.5f) * 8f;
                    float y = Mathf.Lerp(bottom + ph * 0.5f, top - ph * 0.5f, (float)rng.NextDouble());
                    var mr = BackQuad(bg, "Prop " + s.name + " " + k, QuadMesh(pw, ph), mat, new Vector3(x, y, Mathf.Lerp(_art.propZ.x, _art.propZ.y, depth01)));
                    if (rng.Next(2) == 0) mr.transform.localScale = new Vector3(-1f, 1f, 1f);
                    _mpb.Clear();
                    _mpb.SetTexture(MainTex, tex);
                    _mpb.SetColor(ColorId, _art.propTint);
                    _mpb.SetFloat(Desaturate, _art.backdropDesaturate * 0.6f);
                    _mpb.SetColor(HazeColor, s.skyColor); _mpb.SetFloat(Haze, Mathf.Lerp(0.1f, 0.1f + _art.backdropHaze, depth01));
                    _mpb.SetFloat(FadeY, 0f);
                    mr.SetPropertyBlock(_mpb);
                }
            }
            _mpb.Clear();
        }

        MeshRenderer BackQuad(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos)
        {
            var go = NewObject(name, parent);
            go.transform.position = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        // ───────────────────────── 메시 ─────────────────────────

        T Own<T>(T o) where T : Object
        {
            o.hideFlags = HideFlags.DontSave;
            _owned.Add(o);
            return o;
        }

        /// <summary>가운데가 원점인 w × h 판 (-z를 봄). uv = 미터, uv2 = 판 크기 (흐름 셰이더가 가장자리를 흐리는 데 쓴다)</summary>
        Mesh QuadMesh(float w, float h)
        {
            string key = $"q{w:0.00}x{h:0.00}";
            if (_meshes.TryGetValue(key, out var m)) return m;
            m = Own(new Mesh { name = "LevelArt Quad" });
            m.SetVertices(new List<Vector3> { new Vector3(-w / 2, -h / 2, 0), new Vector3(-w / 2, h / 2, 0), new Vector3(w / 2, h / 2, 0), new Vector3(w / 2, -h / 2, 0) });
            m.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
            var size = new Vector2(w, h);
            m.SetUVs(1, new List<Vector2> { size, size, size, size });
            m.SetUVs(2, new List<Vector2> { new Vector2(-w / 2, -h / 2), new Vector2(-w / 2, h / 2), new Vector2(w / 2, h / 2), new Vector2(w / 2, -h / 2) });
            m.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            m.RecalculateBounds();
            _meshes[key] = m;
            return m;
        }

        /// <summary>
        /// 크기 size(m)인 상자. uv는 미터 / tile이라 얼마나 길든 무늬 크기가 같다 (앞 · 뒤 · 옆 = 위에서부터, 윗면 · 아랫면 = x · z).
        /// capHeight > 0이면 윗부분을 따로(서브메시 1) 조금 튀어나온 띠로 만든다 — 띠 윗면 = 상자 윗면.
        /// </summary>
        Mesh BoxMesh(Vector3 size, float tile, float capHeight, float overhang, float capTile)
        {
            string key = $"b{size.x:0.00}x{size.y:0.00}x{size.z:0.00}t{tile:0.00}c{capHeight:0.00}o{overhang:0.00}k{capTile:0.00}";
            if (_meshes.TryGetValue(key, out var m)) return m;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>();
            var body = new List<int>(); var cap = new List<int>();
            Vector3 h = size * 0.5f;
            float t = Mathf.Max(0.1f, tile);
            if (capHeight > 0f)
            {
                AddBox(v, n, uv, body, new Vector3(-h.x, -h.y, -h.z), new Vector3(h.x, h.y - capHeight, h.z), t, h.y, false);
                AddBox(v, n, uv, cap, new Vector3(-h.x - overhang, h.y - capHeight, -h.z - overhang), new Vector3(h.x + overhang, h.y, h.z + overhang), Mathf.Max(0.1f, capTile), h.y, true);
            }
            else AddBox(v, n, uv, body, -h, h, t, h.y, true);
            m = Own(new Mesh { name = "LevelArt Box" });
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv);
            m.subMeshCount = capHeight > 0f ? 2 : 1;
            m.SetTriangles(body, 0);
            if (capHeight > 0f) m.SetTriangles(cap, 1);
            m.RecalculateBounds();
            _meshes[key] = m;
            return m;
        }

        static void AddBox(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tris, Vector3 a, Vector3 b, float tile, float topY, bool withTop)
        {
            // 앞(-z) · 뒤(+z)
            Face(v, n, uv, tris, new Vector3(a.x, a.y, a.z), new Vector3(a.x, b.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(b.x, a.y, a.z), Vector3.back, tile, topY, 0);
            Face(v, n, uv, tris, new Vector3(b.x, a.y, b.z), new Vector3(b.x, b.y, b.z), new Vector3(a.x, b.y, b.z), new Vector3(a.x, a.y, b.z), Vector3.forward, tile, topY, 0);
            // 위 · 아래
            if (withTop) Face(v, n, uv, tris, new Vector3(a.x, b.y, a.z), new Vector3(a.x, b.y, b.z), new Vector3(b.x, b.y, b.z), new Vector3(b.x, b.y, a.z), Vector3.up, tile, topY, 1);
            Face(v, n, uv, tris, new Vector3(a.x, a.y, b.z), new Vector3(a.x, a.y, a.z), new Vector3(b.x, a.y, a.z), new Vector3(b.x, a.y, b.z), Vector3.down, tile, topY, 1);
            // 왼쪽 · 오른쪽
            Face(v, n, uv, tris, new Vector3(a.x, a.y, b.z), new Vector3(a.x, b.y, b.z), new Vector3(a.x, b.y, a.z), new Vector3(a.x, a.y, a.z), Vector3.left, tile, topY, 2);
            Face(v, n, uv, tris, new Vector3(b.x, a.y, a.z), new Vector3(b.x, b.y, a.z), new Vector3(b.x, b.y, b.z), new Vector3(b.x, a.y, b.z), Vector3.right, tile, topY, 2);
        }

        static void Face(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tris, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 normal, float tile, float topY, int map)
        {
            int i = v.Count;
            v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
            for (int k = 0; k < 4; k++)
            {
                n.Add(normal);
                Vector3 p = v[i + k];
                uv.Add(map == 0 ? new Vector2(p.x, p.y - topY) / tile : map == 1 ? new Vector2(p.x, p.z) / tile : new Vector2(p.z, p.y - topY) / tile);
            }
            // 감는 방향을 법선에 맞춘다
            bool flip = Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), normal) < 0f;
            if (flip) tris.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            else tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
    }
}
