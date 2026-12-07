using Carrot.Level;
using UnityEditor;
using UnityEngine;

namespace Carrot.EditorTools
{
    /// <summary>JumpPadManager 인스펙터: 튜닝 에셋의 1~7단계 높이 · 색과 전체 배율을 표로 바로 고친다.</summary>
    [CustomEditor(typeof(JumpPadManager))]
    public class JumpPadManagerEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var mgr = (JumpPadManager)target;
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("tuning"));
            serializedObject.ApplyModifiedProperties();

            var t = mgr.tuning;
            if (t == null)
            {
                EditorGUILayout.HelpBox("튜닝 에셋이 없습니다. Carrot Drop/Setup/Create Tuning Assets를 실행하세요.", MessageType.Warning);
                return;
            }

            var so = new SerializedObject(t);
            so.Update();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("점프대 단계별 점프력", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(so.FindProperty("heightScale"), new GUIContent("전체 배율", "모든 단계 높이에 곱한다"));

            var levels = so.FindProperty("levels");
            if (levels.arraySize != JumpPadTuning.LevelCount) levels.arraySize = JumpPadTuning.LevelCount;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("단계", GUILayout.Width(40));
                GUILayout.Label("높이 (m)", GUILayout.Width(80));
                GUILayout.Label("색", GUILayout.Width(60));
                GUILayout.Label("실제 높이", GUILayout.Width(70));
                GUILayout.Label(new GUIContent("무시 구간", "이 단계로 튕긴 뒤 오르는 시간 중 처음 몇 % 동안 다른 점프대를 무시하나 (0 % = 바로 튕김, 100 % = 꼭대기까지 무시)"), GUILayout.Width(120));
                GUILayout.Label(new GUIContent("무시 높이", "무시하는 동안 오르는 높이 (m)"), GUILayout.Width(70));
                GUILayout.Label("씬 개수");
            }
            var counts = new int[JumpPadTuning.LevelCount + 1];
            foreach (var p in Object.FindObjectsByType<JumpPad>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                counts[Mathf.Clamp(p.level, 1, JumpPadTuning.LevelCount)]++;
            bool colorChanged = false;
            for (int i = 0; i < levels.arraySize; i++)
            {
                var e = levels.GetArrayElementAtIndex(i);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label((i + 1).ToString(), GUILayout.Width(40));
                    var h = e.FindPropertyRelative("height");
                    h.floatValue = Mathf.Max(0f, EditorGUILayout.FloatField(h.floatValue, GUILayout.Width(80)));
                    var c = e.FindPropertyRelative("color");
                    EditorGUI.BeginChangeCheck();
                    c.colorValue = EditorGUILayout.ColorField(GUIContent.none, c.colorValue, false, false, false, GUILayout.Width(60));
                    if (EditorGUI.EndChangeCheck()) colorChanged = true;
                    float realH = h.floatValue * so.FindProperty("heightScale").floatValue;
                    GUILayout.Label($"{realH:0.#} m", GUILayout.Width(70));
                    var ig = e.FindPropertyRelative("ignoreRiseShare");
                    ig.floatValue = EditorGUILayout.Slider(ig.floatValue * 100f, 0f, 100f, GUILayout.Width(120)) / 100f;
                    float k = 1f - ig.floatValue;
                    GUILayout.Label($"{realH * (1f - k * k):0.#} m", GUILayout.Width(70)); // 시간 비율 s → 높이 비율 1 - (1 - s)²
                    GUILayout.Label(counts[i + 1].ToString());
                }
            }
            bool changed = so.ApplyModifiedProperties();
            if (changed) EditorUtility.SetDirty(t);
            if (colorChanged) { mgr.ApplyColors(); SyncLevelMaterials(t); }

            if (GUILayout.Button("색을 기본 그라데이션으로 (1 연노랑 → 7 진한 빨강)"))
            {
                Undo.RecordObject(t, "Jump pad gradient");
                t.ResetColorsToGradient();
                EditorUtility.SetDirty(t);
                mgr.ApplyColors();
                SyncLevelMaterials(t);
            }

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("무시 구간: 그 단계 점프대로 튕긴 뒤 오르는 시간 중 처음 이만큼은 다른 점프대(윗면 · 옆 · 아래)에 닿아도 튕기지 않습니다. 그 뒤와 내려올 때는 튕깁니다. 일반 점프 뒤에는 PlayerTuning의 padReenableRiseFraction을 씁니다.", MessageType.None);
            EditorGUILayout.HelpBox("높이는 실행 중에도 다음 튕김부터 바로 바뀝니다. 값은 튜닝 에셋에 저장되어 씬을 다시 만들어도 남습니다. 단계가 높을수록 높게 두세요.", MessageType.Info);
            for (int i = 1; i < t.levels.Length; i++)
                if (t.levels[i].height < t.levels[i - 1].height)
                {
                    EditorGUILayout.HelpBox($"{i + 1}단계가 {i}단계보다 낮습니다.", MessageType.Warning);
                    break;
                }
        }
    
        /// <summary>단계 재질 M_JumpPad_L1 ~ L7 (씬에 없는 단계 포함)을 튜닝 색으로</summary>
        static void SyncLevelMaterials(JumpPadTuning t)
        {
            for (int l = 1; l <= JumpPadTuning.LevelCount; l++)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Game/Materials/M_JumpPad_L{l}.mat");
                if (m == null) continue;
                m.SetColor("_BaseColor", t.ColorOf(l));
                EditorUtility.SetDirty(m);
            }
        }
    }
}
