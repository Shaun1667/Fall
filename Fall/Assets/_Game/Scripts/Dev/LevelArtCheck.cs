using System.IO;
using System.Text;
using Carrot.Game;
using UnityEngine;

namespace Carrot.Dev
{
    /// <summary>
    /// 레벨 그래픽 확인용 캡처 (개발 도구). 게임 카메라와 같은 거리 · 시야각의 임시 카메라를 구간마다 놓고 PNG로 남긴다.
    /// 편집 모드 · Play 모두에서 부를 수 있다: LevelArtCheck.Capture("Assets/Screenshots", "cd_level_edit_").
    /// 씬은 바꾸지 않는다 (임시 카메라는 HideAndDontSave, 끝나면 지움).
    /// </summary>
    public static class LevelArtCheck
    {
        public static readonly (string name, float x, float y)[] Points =
        {
            ("s1_start", -34f, 208f), ("s1_mid", -26f, 193f), ("s2_seesaw", -24f, 156f), ("s2_mid", -6f, 153f),
            ("s3_updraft", -2f, 114f), ("s3_low", 20f, 100f), ("s4_waterfall", 16f, 78f), ("s4_seesaw", -30f, 79f),
            ("s4_blink", -30f, 57f), ("s5_thorns", -12f, 42f), ("s5_wheel", -12f, 22f), ("field", 8f, 4f),
        };

        /// <summary>한 장만: (x, y)를 거리 dist에서 본 모습을 path에</summary>
        public static string CaptureAt(string path, float x, float y, float dist, int width = 1280, int height = 720)
        {
            var main = Camera.main;
            if (main == null) return "no main camera";
            var go = new GameObject("LevelArtCheck Camera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(main);
            cam.enabled = false;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                cam.transform.SetPositionAndRotation(new Vector3(x, y, -dist), Quaternion.identity);
                cam.targetTexture = rt;
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            finally { cam.targetTexture = null; Kill(rt); Kill(tex); Kill(go); }
            return path;
        }

        public static string Capture(string dir, string prefix, int width = 1280, int height = 720)
        {
            var main = Camera.main;
            if (main == null) return "no main camera";
            Directory.CreateDirectory(dir);
            var sb = new StringBuilder();
            var go = new GameObject("LevelArtCheck Camera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(main);
            cam.enabled = false;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            float dist = Mathf.Abs(main.transform.position.z) > 1f ? Mathf.Abs(main.transform.position.z) : 18f;
            try
            {
                foreach (var p in Points)
                {
                    cam.transform.SetPositionAndRotation(new Vector3(p.x, p.y, -dist), Quaternion.identity);
                    cam.targetTexture = rt;
                    cam.Render();
                    var prev = RenderTexture.active;
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    RenderTexture.active = prev;
                    string path = Path.Combine(dir, prefix + p.name + ".png").Replace('\\', '/');
                    File.WriteAllBytes(path, tex.EncodeToPNG());
                    sb.AppendLine(path);
                }
            }
            finally
            {
                cam.targetTexture = null;
                Kill(rt); Kill(tex); Kill(go);
            }
            int links = 0;
            foreach (var r in LevelArtRuntime.Instances) if (r != null) links += r.links.Count;
            sb.AppendLine("links=" + links + " playing=" + Application.isPlaying);
            return sb.ToString();
        }

        static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }
    }
}
