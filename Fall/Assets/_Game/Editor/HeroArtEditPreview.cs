using System.Collections.Generic;
using System.Linq;
using Carrot.Game;
using Carrot.Level;
using Carrot.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Carrot.EditorTools
{
    /// <summary>
    /// Play를 누르지 않아도 Scene · Game 뷰에서 새 토끼 · 우산 · 황금 당근이 보이게 하는 에디터 미리보기.
    /// - HeroArt.asset의 프리팹을 열린 씬의 토끼(RabbitVisual의 PlayerController) · CarrotPickup 아래에 만들되 HideAndDontSave라 씬 파일에 저장되지 않는다.
    /// - 그레이박스 렌더러는 Renderer.forceRenderingOff(저장되지 않는 값)로만 숨기고, 미리보기를 지울 때 되돌린다. 씬은 dirty가 되지 않는다.
    /// - Play에 들어가기 직전에 지우고(실행 시 HeroArt.AttachAll이 예전과 똑같이 붙인다) Play에서 나오면 다시 만든다.
    /// - HeroArt 에셋을 고치면(useHeroArt · 크기) · 프리팹 · 아트가 다시 임포트되면 · 씬을 열면 · 스크립트를 다시 읽으면 다시 만든다.
    /// 자세: 오른쪽을 보고 Idle 첫 프레임, 우산은 접어 어깨에 (RabbitModelVisual.PoseStatic).
    /// </summary>
    [InitializeOnLoad]
    public static class HeroArtEditPreview
    {
        const string Suffix = " (edit preview)";
        const HideFlags Flags = HideFlags.HideAndDontSave;

        static bool _scheduled, _full;
        static readonly HashSet<Renderer> _hidden = new HashSet<Renderer>();

        static HeroArtEditPreview()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
            EditorSceneManager.sceneOpened += (s, m) => Schedule(true);
            EditorSceneManager.sceneClosing += (s, removing) => RemoveIn(s);
            EditorApplication.hierarchyChanged += () => Schedule(false);
            AssemblyReloadEvents.beforeAssemblyReload += RemoveAll;
            HeroArt.Changed += () => Schedule(true);
            Schedule(true);
        }

        // 편집 중 미리보기를 켤지 (EditorPrefs, 기본 꺼짐). Play · 빌드에서 HeroArt.AttachAll이 붙이는 모델은 이 값과 상관없다.
        const string PrefKey = "Carrot.HeroArtEditPreview";
        const string ToggleMenu = "Carrot Drop/Setup/Hero Art Edit Preview (Scene view)";
        public static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, false);
            set { EditorPrefs.SetBool(PrefKey, value); if (value) Schedule(true); else if (!EditorApplication.isPlayingOrWillChangePlaymode) RemoveAll(); }
        }

        [MenuItem(ToggleMenu)]
        static void ToggleEnabled() => Enabled = !Enabled;

        [MenuItem(ToggleMenu, true)]
        static bool ToggleEnabledValidate() { Menu.SetChecked(ToggleMenu, Enabled); return true; }

        static bool CanPreview => Enabled && !EditorApplication.isPlayingOrWillChangePlaymode;

        static void OnPlayMode(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.ExitingEditMode) RemoveAll();
            else if (s == PlayModeStateChange.EnteredEditMode) Schedule(true);
        }

        /// <summary>다음 에디터 틱에 미리보기를 맞춘다. full = 모두 지우고 다시</summary>
        public static void Schedule(bool full)
        {
            _full |= full;
            if (_scheduled) return;
            _scheduled = true;
            EditorApplication.delayCall += Run;
        }

        static void Run()
        {
            _scheduled = false;
            bool full = _full;
            _full = false;
            if (!CanPreview)
            {
                if (full && !Enabled && !EditorApplication.isPlayingOrWillChangePlaymode) RemoveAll();   // 꺼진 뒤 남은 미리보기를 치운다
                return;
            }
            if (full) RemoveAll();
            Ensure();
        }

        [MenuItem("Carrot Drop/Setup/Refresh Hero Art Edit Preview")]
        public static void RefreshMenu() { RemoveAll(); if (CanPreview) Ensure(); }

        static IEnumerable<Scene> LoadedScenes()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s.isLoaded) yield return s;
            }
        }

        static IEnumerable<T> InScene<T>(Scene s) where T : Component =>
            s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true));

        static bool IsPreviewObject(GameObject go) => (go.hideFlags & HideFlags.DontSave) != 0 && go.name.EndsWith(Suffix);

        static void Ensure()
        {
            if (!CanPreview) return;
            var art = Resources.Load<HeroArt>(HeroArt.ResourceName);
            if (art == null || !art.useHeroArt) { RemoveAll(); return; }

            AnimationClip idle = null;
            if (art.rabbitModelPrefab != null)
            {
                var a = art.rabbitModelPrefab.GetComponentInChildren<Animator>(true);
                var clips = a != null && a.runtimeAnimatorController != null ? a.runtimeAnimatorController.animationClips : null;
                if (clips != null && clips.Length > 0)
                    idle = clips.FirstOrDefault(c => c != null && c.name.EndsWith("Idle")) ?? clips[0];
            }

            foreach (var scene in LoadedScenes().ToList())
            {
                if (art.rabbitModelPrefab != null)
                {
                    foreach (var legacy in InScene<RabbitVisual>(scene).ToList())
                    {
                        var player = legacy.player != null ? legacy.player : legacy.GetComponent<PlayerController>();
                        if (player == null) continue;
                        if (player.GetComponentsInChildren<RabbitModelVisual>(true).Length > 0) continue;
                        var go = Spawn(art.rabbitModelPrefab, player.transform);
                        var vis = go.GetComponent<RabbitModelVisual>();
                        if (vis != null)
                        {
                            vis.SetScales(art.rabbitScale, art.umbrellaScale);
                            vis.PoseStatic(player, idle);
                        }
                        HideUnder(player.transform, go.transform);
                    }
                }
                if (art.goldenCarrotPrefab != null)
                {
                    foreach (var carrot in InScene<CarrotPickup>(scene).ToList())
                    {
                        if (carrot.GetComponentsInChildren<GoldenCarrotVisual>(true).Length > 0) continue;
                        var go = Spawn(art.goldenCarrotPrefab, carrot.transform);
                        var vis = go.GetComponent<GoldenCarrotVisual>();
                        if (vis != null)
                        {
                            vis.SetScale(art.carrotScale);
                            var cam = Camera.main;
                            vis.PoseStatic(cam != null ? cam.transform : null);
                        }
                        var r = carrot.GetComponent<MeshRenderer>();
                        if (r != null) Hide(r);
                    }
                }
            }
            SceneView.RepaintAll();
        }

        static GameObject Spawn(GameObject prefab, Transform parent)
        {
            var go = Object.Instantiate(prefab, parent, false);   // 프리팹 링크 없는 사본 (씬에 저장되지 않는다)
            go.name = prefab.name + Suffix;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.hideFlags = Flags;
                foreach (var c in t.GetComponents<Component>())
                    if (c != null) c.hideFlags = Flags;
            }
            return go;
        }

        // 토끼의 그레이박스(몸 · 귀 · 스카프 · 우산 · 막대) — 실행 시 RabbitModelVisual.HideGraybox와 같은 대상
        static void HideUnder(Transform player, Transform preview)
        {
            foreach (var r in player.GetComponentsInChildren<MeshRenderer>(true))
                if (!r.transform.IsChildOf(preview)) Hide(r);
        }

        static void Hide(Renderer r)
        {
            r.forceRenderingOff = true;   // 저장되지 않는 값 — enabled는 건드리지 않는다
            _hidden.Add(r);
        }

        static void RemoveIn(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true).Reverse())
                {
                    if (t == null || !IsPreviewObject(t.gameObject)) continue;
                    var owner = t.parent;
                    Object.DestroyImmediate(t.gameObject);
                    if (owner != null) Restore(owner);
                }
            }
        }

        /// <summary>미리보기를 모두 지우고 숨긴 그레이박스를 되돌린다</summary>
        public static void RemoveAll()
        {
            foreach (var s in LoadedScenes().ToList()) RemoveIn(s);
            foreach (var r in _hidden) if (r != null) r.forceRenderingOff = false;
            _hidden.Clear();
        }

        // 스크립트를 다시 읽어 목록을 잃었을 때도 되돌리도록, 미리보기가 붙었던 오브젝트 아래를 훑는다
        static void Restore(Transform owner)
        {
            foreach (var r in owner.GetComponentsInChildren<MeshRenderer>(true))
                if (r.forceRenderingOff) r.forceRenderingOff = false;
        }

        /// <summary>아트 · HeroArt 에셋이 다시 임포트되면 미리보기를 새로</summary>
        class Watcher : AssetPostprocessor
        {
            static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                bool Hit(string p) => p.StartsWith("Assets/_Game/Art/") || p.EndsWith("/HeroArt.asset");
                if (imported.Any(Hit) || deleted.Any(Hit) || moved.Any(Hit)) Schedule(true);
            }
        }
    }
}
