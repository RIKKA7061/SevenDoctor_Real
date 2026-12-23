using System.Collections.Generic;
using SevenDoctors.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 이 오브젝트(또는 부모)에 붙이면 눌러도 클릭 소리가 나지 않습니다 — 대화 넘기기 · 창 밖 어두운 막처럼.
    /// 마우스를 올렸을 때 소리도 안 나지만, AllowHover 를 켜면 올렸을 때 소리는 납니다 (파일 선택 칸).
    /// </summary>
    public class NoClickSound : MonoBehaviour { public bool AllowHover; }

    /// <summary>
    /// UI 버튼을 누르면 클릭 소리 (Resources/Audio/Sfx/ui_click), 마우스를 새 버튼 위에 올리면 부드러운 소리 (ui_hover).
    ///
    /// 버튼마다 소리를 달지 않고, 마우스를 누른 순간 포인터 아래 맨 위 UI 를 보고
    /// 누를 수 있는 것(Button · Slider · Toggle 등 Selectable)이면 한 번 울립니다.
    /// 그래서 시작 화면 · 설정 · 메뉴 · 퍼즐 버튼 등 코드로 만든 모든 버튼에 따로 손대지 않아도 납니다.
    ///
    /// 소리를 내지 않는 곳:
    ///   · 방 안의 핫스팟 (CursorHint) — 조사 · 대화는 그 자체 연출이 있음
    ///   · NoClickSound 가 붙은 곳 — 대화창 넘기기, 창 밖 어두운 막 등 (AllowHover 면 올렸을 때 소리만 남)
    ///   · 꺼진(interactable = false) 버튼
    /// 소리 크기는 설정의 '효과음' 막대를 따릅니다 (AudioManager.PlaySfx).
    /// </summary>
    public class UIClickSound : MonoBehaviour
    {
        public const string Key = "ui_click";
        public const string HoverKey = "ui_hover";
        const float HoverGap = 0.07f;   // 버튼 여러 개를 빠르게 훑을 때 소리가 다닥다닥 붙지 않게

        Selectable _hovered;
        float _lastHover = -1f;

        readonly List<RaycastResult> _hits = new List<RaycastResult>();
        PointerEventData _pointer;
        EventSystem _owner;

        void Update()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var events = EventSystem.current;
            if (mouse == null || events == null || !Application.isFocused) { _hovered = null; return; }

            if (_pointer == null || _owner != events)
            {
                _pointer = new PointerEventData(events);
                _owner = events;
            }
            _pointer.position = mouse.position.ReadValue();
            _hits.Clear();
            events.RaycastAll(_pointer, _hits);
            var top = _hits.Count > 0 ? _hits[0].gameObject : null;

            var sel = top != null ? top.GetComponentInParent<Selectable>() : null;
            if (sel != null && (!sel.IsInteractable() || top.GetComponentInParent<CursorHint>() != null)) sel = null;
            var mute = top != null ? top.GetComponentInParent<NoClickSound>() : null;

            // 올리기: 다른 버튼 위로 막 들어왔을 때 한 번
            var hoverTarget = sel != null && (mute == null || mute.AllowHover) ? sel : null;
            if (hoverTarget != _hovered)
            {
                _hovered = hoverTarget;
                if (hoverTarget != null && Time.unscaledTime - _lastHover > HoverGap)
                {
                    _lastHover = Time.unscaledTime;
                    Game.Audio?.PlaySfx(HoverKey);
                }
            }

            // 누르기
            if (mouse.leftButton.wasPressedThisFrame && sel != null && mute == null)
                Game.Audio?.PlaySfx(Key);
        }
    }
}
