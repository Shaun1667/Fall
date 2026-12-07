using UnityEngine;
using UnityEngine.InputSystem;

namespace Carrot.Input
{
    /// <summary>
    /// 키보드 입력을 읽는 유일한 곳 (Pop GameInput과 같은 방식). 다른 스크립트는 여기 값만 본다.
    /// A/D = 좌우 이동 (우산을 편 공중에서는 활강), Space = 땅 위 점프 / 공중에서 누르고 있으면 우산,
    /// W/S = 시점 위/아래 (캐릭터 조작과 무관), Esc = 일시정지.
    /// GameplayBlocked(일시정지 · 클리어)이면 게임 조작 값은 전부 0/false. PausePressed는 그대로.
    /// </summary>
    public static class GameInput
    {
        /// <summary>일시정지 등으로 게임 조작을 막는가 (PauseMenu · RunManager가 켜고 끈다)</summary>
        public static bool GameplayBlocked { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => GameplayBlocked = false;

        /// <summary>A/D: -1 ~ 1</summary>
        public static float MoveX
        {
            get
            {
                if (GameplayBlocked) return 0f;
                var kb = Keyboard.current;
                if (kb == null) return 0f;
                float x = 0f;
                if (kb.aKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed) x += 1f;
                return x;
            }
        }

        /// <summary>이번 프레임에 Space를 눌렀는가</summary>
        public static bool JumpPressed
        {
            get
            {
                if (GameplayBlocked) return false;
                var kb = Keyboard.current;
                return kb != null && kb.spaceKey.wasPressedThisFrame;
            }
        }

        /// <summary>Space를 누르고 있는가</summary>
        public static bool JumpHeld
        {
            get
            {
                if (GameplayBlocked) return false;
                var kb = Keyboard.current;
                return kb != null && kb.spaceKey.isPressed;
            }
        }

        /// <summary>W/S: 시점 위(+1)/아래(-1)</summary>
        public static float LookY
        {
            get
            {
                if (GameplayBlocked) return 0f;
                var kb = Keyboard.current;
                if (kb == null) return 0f;
                float y = 0f;
                if (kb.wKey.isPressed) y += 1f;
                if (kb.sKey.isPressed) y -= 1f;
                return y;
            }
        }

        /// <summary>이번 프레임에 Esc를 눌렀는가 (일시정지 열기 / 닫기)</summary>
        public static bool PausePressed
        {
            get
            {
                var kb = Keyboard.current;
                return kb != null && kb.escapeKey.wasPressedThisFrame;
            }
        }
    }
}
