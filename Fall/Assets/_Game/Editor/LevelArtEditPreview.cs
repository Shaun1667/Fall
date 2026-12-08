using System.Linq;
using Carrot.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Carrot.EditorTools
{
    /// <summary>
    /// Play를 누르지 않아도 Scene · Game 뷰에서 레벨 그래픽(발판 · 장치 · 효과 · 배경)이 보이게 하는 에디터 미리보기. HeroArtEditPreview와 같은 방식.
    /// - LevelArtRuntime.Build(scene, preview: true)로 만든다 — 만든 것은 모두 HideFlags.DontSave("LevelArt (generated)" 아래)라 씬 파일에 저장되지 않고,
    ///   그레이박스는 Renderer.forceRenderingOff(저장되지 않는 값)로만 숨긴다. 씬은 dirty가 되지 않는다.
    /// - 편집 중 발판을 옮기면 바로 따라가고, 크기를 바꾸거나 · 새로 놓거나 · 지우면 다시 만든다. LevelArt 에셋 값을 고쳐도 다시 만든다.
    /// - Scene 뷰에서 그래픽을 클릭하면 그 아래의 진짜 발판(그레이박스)이 선택된다.
    /// - Play에 들어가기 직전에 지우고(실행 시 LevelArt.Boot가 똑같이 붙인다) 나오면 다시 만든다.
    /// </summary>
    [InitializeOnLoad]
    public static class LevelArtEditPreview
    {
        static bool _scheduled, _checkHierarchy;
        static double _lastBuild, _lastRepaint;
        static LevelArt _art;
        static int _signature;

        static LevelArtEditPreview()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
            EditorSceneManager.sceneOpened += (s, m) => Schedule();
            EditorSceneManager.sceneClosing += (s, removing) => LevelArtRuntime.Remove(s);
            EditorApplication.hierarchyChanged += () => _checkHierarchy = true;
            AssemblyReloadEvents.beforeAssemblyReload += LevelArtRuntime.RemoveAll;
            LevelArt.Changed += Schedule;
            EditorApplication.update += Update;
            Selection.selectionChanged += RedirectSelection;
            if (Enabled) Schedule();
            else EditorApplication.delayCall += () => { if (!Enabled && !EditorApplication.isPlayingOrWillChangePlaymode) LevelArtRuntime.RemoveAll(); };
        }

        // 편집 중 미리보기를 켤지 (EditorPrefs, 기본 꺼짐). 꺼져 있으면 Scene 뷰에 그래픽을 만들지 않아 그레이박스를 자유롭게 옮길 수 있다.
        // Play · 빌드에서 LevelArt.Boot가 붙이는 그래픽은 이 값과 상관없다.
        const string PrefKey = "Carrot.LevelArtEditPreview";
        const string ToggleMenu = "Carrot Drop/Setup/Level Art Edit Preview (Scene view)";
        public static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, false);
            set { EditorPrefs.SetBool(PrefKey, value); if (value) Schedule(); else if (!EditorApplication.isPlayingOrWillChangePlaymode) LevelArtRuntime.RemoveAll(); }
        }

        [MenuItem(ToggleMenu)]
        static void ToggleEnabled() => Enabled = !Enabled;

        [MenuItem(ToggleMenu, true)]
        static bool ToggleEnabledValidate() { Menu.SetChecked(ToggleMenu, Enabled); return true; }

        static bool CanPreview => Enabled && !EditorApplication.isPlayingOrWillChangePlaymode;

        static void OnPlayMode(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.ExitingEditMode) LevelArtRuntime.RemoveAll();
            else if (s == PlayModeStateChange.EnteredEditMode) Schedule();
        }

        /// <summary>다음 에디터 틱에 미리보기를 다시 만든다</summary>
        public static void Schedule() => _scheduled = true;

        [MenuItem("Carrot Drop/Setup/Refresh Level Art Edit Preview")]
        public static void RefreshMenu() => Rebuild();

        static void Update()
        {
            if (!CanPreview) return;
            if (_checkHierarchy)
            {
                _checkHierarchy = false;
                if (Signature() != _signature) _scheduled = true;
            }
            // 흐르는 무늬(셰이더 _Time)가 편집 중에도 움직이게 화면을 다시 그린다 (LevelArt.animateEditPreview)
            if (LevelArtRuntime.Instances.Count > 0 && EditorApplication.timeSinceStartup - _lastRepaint > 0.05)
            {
                _lastRepaint = EditorApplication.timeSinceStartup;
                if (_art == null) _art = Resources.Load<LevelArt>(LevelArt.ResourceName);
                if (_art != null && _art.animateEditPreview && UnityEditorInternal.InternalEditorUtility.isApplicationActive)
                {
                    SceneView.RepaintAll();
                    EditorApplication.QueuePlayerLoopUpdate();   // Game 뷰
                }
            }
            if (!_scheduled)
            {
                bool stale = false;
                foreach (var rt in LevelArtRuntime.Instances) if (rt != null) stale |= rt.Sync();
                if (stale) _scheduled = true;
            }
            // 크기를 끄는 동안 매 틱 다시 만들지 않게 조금 띄운다
            if (_scheduled && EditorApplication.timeSinceStartup - _lastBuild > 0.2) Rebuild();
        }

        static void Rebuild()
        {
            _scheduled = false;
            _lastBuild = EditorApplication.timeSinceStartup;
            if (!CanPreview) return;
            LevelArtRuntime.RemoveAll();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s.isLoaded) LevelArtRuntime.Build(s, true);
            }
            _signature = Signature();
            SceneView.RepaintAll();
        }

        // 씬의 원본 렌더러 목록이 바뀌었는지 (새로 놓음 · 지움) — 내가 만든 것(DontSave)은 세지 않는다
        static int Signature()
        {
            int h = 17;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (!s.isLoaded) continue;
                foreach (var root in s.GetRootGameObjects())
                {
                    if ((root.hideFlags & HideFlags.DontSave) != 0) continue;
                    foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                        h = unchecked(h * 31 + r.GetInstanceID());
                }
            }
            return h;
        }

        static void RedirectSelection()
        {
            var go = Selection.activeGameObject;
            if (go == null || (go.hideFlags & HideFlags.DontSave) == 0) return;
            var rt = go.GetComponentInParent<LevelArtRuntime>();
            if (rt == null || go == rt.gameObject) return;
            var src = rt.SourceOf(go.transform);
            Selection.activeGameObject = src;   // 배경처럼 원본이 없는 것은 선택을 푼다
        }

        /// <summary>레벨 아트 · LevelArt 에셋이 다시 임포트되면 미리보기를 새로</summary>
        class Watcher : AssetPostprocessor
        {
            static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                bool Hit(string p) => p.StartsWith("Assets/_Game/Art/Level/") || p.EndsWith("/LevelArt.asset");
                if (imported.Any(Hit) || deleted.Any(Hit) || moved.Any(Hit)) Schedule();
            }
        }
    }
}
