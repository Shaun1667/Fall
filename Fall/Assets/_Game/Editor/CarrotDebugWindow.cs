using System.Collections.Generic;
using Carrot.Player;
using UnityEditor;
using UnityEngine;

namespace Carrot.EditorTools
{
    /// <summary>
    /// Carrot Drop 디버그 창 (Carrot Drop/Debug Window): Play 중 토끼를 원하는 곳으로 바로 옮긴다.
    /// - 지점 버튼: 씬의 "DebugTeleports" 아래 지점들 (빌더가 구간마다 만든다)
    /// - 좌표 입력 · 선택한 오브젝트 위 · Scene 뷰에서 Shift+클릭한 곳
    /// </summary>
    public class CarrotDebugWindow : EditorWindow
    {
        Vector2 _scroll;
        Vector2 _xy = new Vector2(0f, 200f);
        static bool _sceneClick = true;

        [MenuItem("Carrot Drop/Debug Window")]
        static void Open() => GetWindow<CarrotDebugWindow>("Carrot Debug");

        void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGui;
            EditorApplication.playModeStateChanged += _ => Repaint();
        }

        void OnDisable() => SceneView.duringSceneGui -= OnSceneGui;
        void OnInspectorUpdate() { if (Application.isPlaying) Repaint(); }

        static PlayerController Player() => Object.FindAnyObjectByType<PlayerController>();

        static void TeleportTo(Vector3 p)
        {
            var pc = Player();
            if (pc == null) { Debug.LogWarning("[CarrotDrop] 토끼가 없습니다"); return; }
            pc.Teleport(new Vector3(Mathf.Clamp(p.x, -CarrotDropBuilder.HalfWidth + 0.5f, CarrotDropBuilder.HalfWidth - 0.5f), p.y, 0f));
        }

        void OnGUI()
        {
            var pc = Application.isPlaying ? Player() : null;
            if (!Application.isPlaying)
                EditorGUILayout.HelpBox("Play 중에만 순간이동할 수 있습니다.", MessageType.Info);
            else if (pc != null)
                EditorGUILayout.LabelField("토끼 위치", $"x {pc.transform.position.x:0.0}   y {pc.transform.position.y:0.0}");

            using (new EditorGUI.DisabledScope(pc == null))
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("순간이동 지점", EditorStyles.boldLabel);
                _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.MaxHeight(360));
                var root = GameObject.Find("DebugTeleports");
                if (root == null) EditorGUILayout.HelpBox("씬에 DebugTeleports가 없습니다 (Build Drop Scene으로 다시 만드세요).", MessageType.None);
                else
                {
                    foreach (Transform section in root.transform)
                    {
                        EditorGUILayout.LabelField(section.name, EditorStyles.miniBoldLabel);
                        var row = new List<Transform>();
                        foreach (Transform p in section) row.Add(p);
                        for (int i = 0; i < row.Count; i += 3)
                            using (new EditorGUILayout.HorizontalScope())
                                for (int j = i; j < Mathf.Min(i + 3, row.Count); j++)
                                    if (GUILayout.Button(row[j].name)) TeleportTo(row[j].position);
                    }
                }
                EditorGUILayout.EndScrollView();

                EditorGUILayout.Space();
                EditorGUILayout.LabelField("좌표로", EditorStyles.boldLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    _xy = EditorGUILayout.Vector2Field(GUIContent.none, _xy);
                    if (GUILayout.Button("이동", GUILayout.Width(60))) TeleportTo(_xy);
                }

                var sel = Selection.activeTransform;
                if (GUILayout.Button(sel != null ? $"선택한 오브젝트 위로 ({sel.name})" : "선택한 오브젝트 위로 (선택 없음)") && sel != null)
                {
                    var col = sel.GetComponentInChildren<Collider>();
                    Vector3 p = col != null ? new Vector3(col.bounds.center.x, col.bounds.max.y + 0.8f, 0f) : sel.position + Vector3.up;
                    TeleportTo(p);
                }
            }

            EditorGUILayout.Space();
            _sceneClick = EditorGUILayout.ToggleLeft("Scene 뷰에서 Shift + 클릭한 곳으로 이동", _sceneClick);
        }

        static void OnSceneGui(SceneView view)
        {
            if (!_sceneClick || !Application.isPlaying) return;
            var e = Event.current;
            if (e.type != EventType.MouseDown || e.button != 0 || !e.shift) return;
            var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if (Mathf.Abs(ray.direction.z) < 1e-4f) return;
            float t = -ray.origin.z / ray.direction.z;
            if (t < 0f) return;
            TeleportTo(ray.origin + ray.direction * t);
            e.Use();
        }
    }
}
