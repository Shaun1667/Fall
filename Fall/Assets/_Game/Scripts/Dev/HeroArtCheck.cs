using System.Collections;
using System.IO;
using System.Text;
using Carrot.Level;
using Carrot.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Carrot.Dev
{
    /// <summary>
    /// Play 중 토끼 · 우산 · 황금 당근 모습을 상태별로 확인한다 (개발용, 게임에는 쓰이지 않는다).
    /// 키 입력을 흉내 내고(Input System 이벤트) 순간이동해서 대기 · 달리기 · 점프 · 우산 펴고 내려오기 · 활강 · 접고 낙하 · 뒤집힘 · 착지를 만들고,
    /// 임시 카메라로 가까이서 찍어 dir/cd_art_rabbit_*.png · cd_art_carrot.png로 남긴다. 결과 글은 Logs/heroart_check.txt.
    /// 쓰기: new GameObject("HeroArtCheck").AddComponent&lt;Carrot.Dev.HeroArtCheck&gt;().Run("Assets/Screenshots");
    /// </summary>
    public class HeroArtCheck : MonoBehaviour
    {
        public bool Done { get; private set; }
        public string Report => _log.ToString();

        readonly StringBuilder _log = new StringBuilder();
        PlayerController _player;
        RabbitModelVisual _vis;
        string _dir;
        Vector3 _home;

        public void Run(string dir)
        {
            _dir = dir;
            StartCoroutine(Go());
        }

        void Keys(params Key[] keys)
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            InputSystem.QueueStateEvent(kb, new KeyboardState(keys));
        }

        IEnumerator Go()
        {
            var settings = InputSystem.settings;
            var oldBehavior = settings.editorInputBehaviorInPlayMode;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            _player = FindFirstObjectByType<PlayerController>();
            if (_player == null) { _log.AppendLine("PlayerController 없음"); Finish(oldBehavior); yield break; }
            yield return new WaitForSeconds(0.3f);
            _vis = _player.GetComponentInChildren<RabbitModelVisual>();
            _log.AppendLine("model visual: " + (_vis != null ? "ok" : "MISSING"));
            _home = _player.transform.position;

            // 대기
            Keys();
            yield return new WaitForSeconds(0.8f);
            yield return Shot("cd_art_rabbit_idle");

            // 달리기 (오른쪽 → 왼쪽으로 돌아옴)
            Keys(Key.D);
            yield return new WaitForSeconds(0.45f);
            yield return Shot("cd_art_rabbit_run");
            Keys(Key.A);
            yield return new WaitForSeconds(0.45f);
            yield return Shot("cd_art_rabbit_run_left");
            Keys();
            yield return new WaitForSeconds(0.4f);

            // 점프
            _player.Teleport(_home);
            yield return new WaitForSeconds(0.3f);
            Keys(Key.Space);
            float jt = 0f;
            while (_player.IsGrounded && jt < 0.5f) { jt += Time.deltaTime; yield return null; }
            if (_player.IsGrounded)
            {
                // 키 흉내가 '이번 프레임에 눌림'으로 안 읽힌 경우: 모습만 보려고 위쪽 속도를 직접 준다
                _log.AppendLine("jump: Space 입력으로는 뛰지 않아 속도를 직접 줌");
                _player.Body.linearVelocity = Vector3.up * _player.tuning.jumpVelocity;
            }
            else _log.AppendLine("jump: Space 입력으로 뜀");
            yield return new WaitForSeconds(0.18f);
            yield return Shot("cd_art_rabbit_jump");
            yield return new WaitForSeconds(0.45f);
            yield return Shot("cd_art_rabbit_jump_apex");
            Keys();
            yield return new WaitForSeconds(1.2f);

            // 우산 펴고 내려오기 → 활강
            _player.Teleport(_home + Vector3.up * 14f);
            yield return new WaitForSeconds(0.25f);
            Keys(Key.Space);
            yield return new WaitForSeconds(0.9f);
            yield return Shot("cd_art_rabbit_float");
            Keys(Key.Space, Key.D);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("cd_art_rabbit_glide");
            Keys(Key.Space, Key.A);
            yield return new WaitForSeconds(0.7f);
            yield return Shot("cd_art_rabbit_glide_left");
            Keys();

            // 접고 낙하
            _player.Teleport(_home + Vector3.up * 30f);
            yield return new WaitForSeconds(1.1f);
            yield return Shot("cd_art_rabbit_fall");

            // 착지 (같은 낙하가 끝나는 순간)
            float t = 0f;
            while (!_player.IsGrounded && t < 6f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.07f);
            yield return Shot("cd_art_rabbit_land");
            yield return new WaitForSeconds(0.8f);

            // 뒤집힘
            _player.Teleport(_player.transform.position + Vector3.up * 16f);
            yield return new WaitForSeconds(0.15f);
            _player.FlipUmbrella();
            Keys(Key.Space);
            yield return new WaitForSeconds(0.55f);
            yield return Shot("cd_art_rabbit_flipped");
            yield return new WaitForSeconds(0.12f);
            yield return Shot("cd_art_rabbit_flipped2");
            Keys();
            t = 0f;
            while (!_player.IsGrounded && t < 6f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.6f);

            // 게임 카메라 그대로
            yield return GameShot("cd_art_rabbit_game");

            // 황금 당근
            var carrot = FindFirstObjectByType<CarrotPickup>();
            if (carrot != null)
            {
                Vector3 c = carrot.transform.position;
                _player.Teleport(new Vector3(c.x + 5f, c.y + 0.3f, 0f));
                yield return new WaitForSeconds(1.2f);
                yield return CamShot("cd_art_carrot", carrot.transform.position + new Vector3(1.2f, 0.3f, 0f), 9f, 30f);
                yield return GameShot("cd_art_carrot_game");
                _log.AppendLine("carrot visual: " + (carrot.GetComponentInChildren<GoldenCarrotVisual>() != null ? "ok" : "MISSING"));
            }
            else _log.AppendLine("CarrotPickup 없음");

            _player.Teleport(_home);
            Finish(oldBehavior);
        }

        void Finish(InputSettings.EditorInputBehaviorInPlayMode old)
        {
            Keys();
            InputSystem.settings.editorInputBehaviorInPlayMode = old;
            _log.AppendLine("DONE");
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/heroart_check.txt", _log.ToString());
            Done = true;
        }

        IEnumerator Shot(string name)
        {
            Vector3 p = _player.transform.position;
            yield return CamShot(name, p + new Vector3(0f, 0.55f, 0f), 7f, 30f);
            _log.AppendLine($"{name}: state={_player.State} anim={(_vis != null ? _vis.StateName : "-")} grounded={_player.IsGrounded} v=({_player.Velocity.x:F1},{_player.Velocity.y:F1}) open={_player.UmbrellaOpen}/{(_vis != null ? _vis.Open : 0f):F2} flipped={_player.UmbrellaFlipped}/{(_vis != null ? _vis.Flip : 0f):F2} move={_player.MoveInput:F0}");
        }

        IEnumerator CamShot(string name, Vector3 target, float distance, float fov)
        {
            yield return null;   // 직접 cam.Render()로 찍으므로 프레임 끝을 기다리지 않는다 (에디터 Step으로 돌릴 때도 동작)
            var main = Camera.main;
            var go = new GameObject("HeroArtCheckCam");
            var cam = go.AddComponent<Camera>();
            if (main != null) cam.CopyFrom(main);
            cam.fieldOfView = fov;
            cam.transform.position = target + new Vector3(0f, 0.3f, -distance);
            cam.transform.LookAt(target);
            Save(cam, name, 900, 900);
            Destroy(go);
        }

        IEnumerator GameShot(string name)
        {
            yield return null;   // 직접 cam.Render()로 찍으므로 프레임 끝을 기다리지 않는다 (에디터 Step으로 돌릴 때도 동작)
            var main = Camera.main;
            if (main != null) Save(main, name, 1280, 720);
        }

        void Save(Camera cam, string name, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Directory.CreateDirectory(_dir);
            File.WriteAllBytes(Path.Combine(_dir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            rt.Release();
            Destroy(rt);
        }
    }
}
