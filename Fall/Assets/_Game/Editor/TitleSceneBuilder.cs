using System.Collections.Generic;
using Carrot.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Carrot.EditorTools
{
    /// <summary>
    /// 메뉴 Carrot Drop/Setup/Build Title Scene: Pop Title.unity와 같은 시작 화면 씬을 만들어 저장하고
    /// Build Settings 맨 앞(0)에 Title, 그다음 Drop을 둔다. 열려 있는 씬(Drop)은 건드리지 않는다(새 씬을 덧붙여 만들고 저장 뒤 닫음).
    /// Title.unity를 덮어쓴다 — 손으로 고친 뒤에는 실행하지 않는다.
    /// </summary>
    public static class TitleSceneBuilder
    {
        public const string TitlePath = "Assets/_Game/Scenes/Title.unity";
        public const string DropPath = "Assets/_Game/Scenes/Drop.unity";

        [MenuItem("Carrot Drop/Setup/Build Title Scene")]
        public static void Build()
        {
            var active = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);

                // 카메라: Pop Title과 같은 단색 배경
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = UIKit.TitleBackground;
                camGo.transform.position = new Vector3(0f, 1f, -10f);
                camGo.AddComponent<AudioListener>();

                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();

                // TitleUI: Canvas + KoreanUIFont + TitleScreen (Pop과 같은 구성)
                var ui = new GameObject("TitleUI", typeof(RectTransform));
                var title = ui.AddComponent<TitleScreen>();
                ui.AddComponent<KoreanUIFont>();
                UIKit.SpriteOverride = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                UIKit.FontOverride = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                try { TitleScreen.BuildUI(ui.transform, title); }
                finally { UIKit.SpriteOverride = null; UIKit.FontOverride = null; }

                EditorSceneManager.SaveScene(scene, TitlePath);
            }
            finally
            {
                if (active.IsValid()) SceneManager.SetActiveScene(active);
                if (scene.IsValid() && scene != active) EditorSceneManager.CloseScene(scene, true);
            }

            SetBuildScenes();
            Debug.Log("[CarrotDrop] Title 씬을 만들었습니다: " + TitlePath + " (Build Settings: 0 Title, 1 Drop)");
        }

        /// <summary>Build Settings: 0 Title, 1 Drop, 그 밖은 뒤에 그대로</summary>
        public static void SetBuildScenes()
        {
            var list = new List<EditorBuildSettingsScene>();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TitlePath) != null) list.Add(new EditorBuildSettingsScene(TitlePath, true));
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(DropPath) != null) list.Add(new EditorBuildSettingsScene(DropPath, true));
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path != TitlePath && s.path != DropPath) list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
