using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Carrot.Game
{
    /// <summary>버튼 소리 (올리기 · 누르기). SoundManager가 실행 시 씬의 모든 Button에 붙인다.</summary>
    [DisallowMultipleComponent]
    public class UIButtonSound : MonoBehaviour, IPointerEnterHandler
    {
        Button _button;

        void Awake()
        {
            _button = GetComponent<Button>();
            if (_button != null) _button.onClick.AddListener(OnClick);
        }

        void OnDestroy()
        {
            if (_button != null) _button.onClick.RemoveListener(OnClick);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            var m = SoundManager.Instance;
            if (m == null || m.Set == null || _button == null || !_button.IsInteractable()) return;
            m.Play(m.Set.buttonHover, SoundManager.Channel.Ui);
        }

        void OnClick()
        {
            var m = SoundManager.Instance;
            if (m == null || m.Set == null) return;
            m.Play(m.Set.buttonClick, SoundManager.Channel.Ui);
        }
    }
}
