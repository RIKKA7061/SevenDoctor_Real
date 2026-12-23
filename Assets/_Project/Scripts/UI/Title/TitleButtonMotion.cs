using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 시작 화면 버튼의 Hover · Click 연출. 버튼 기능(onClick)은 건드리지 않고 '보이는 것' 만 바꿉니다.
    ///
    /// 어떻게 도는가:
    ///   · Hover — 버튼 틀 위에 밝은 틀(title_btn_hi) 한 장을 겹쳐 두고, 그 투명도를 0 → 1 로 천천히 올립니다.
    ///     예전엔 Button 의 SpriteSwap 으로 그림을 '즉시' 바꿨는데, 겹친 그림의 투명도를 움직이면 같은 그림으로
    ///     0.25초짜리 부드러운 전환이 됩니다. 글자 · 아이콘 밝기와 크기, 오른쪽으로 살짝 밀리는 것도 같은 값(_hover)을 따라갑니다.
    ///   · Click — 누르는 동안 크기를 조금 줄였다가(pressIn), 손을 떼면 돌아옵니다(pressOut). 짧고 또렷하게.
    ///
    /// 성능: 목표값에 닿으면 Update 첫 줄에서 바로 빠집니다 (마우스를 움직일 때만 계산).
    /// 메뉴가 꺼지면(OnDisable) 처음 모습으로 되돌려 둡니다 — 다음에 켤 때 반쯤 밝은 채로 남지 않게.
    /// 값은 TitleMotionSettings 에서 매번 읽으므로 Play 중에 에셋 값을 바꾸면 바로 보입니다.
    /// </summary>
    public class TitleButtonMotion : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        Image _glow;                       // 겹친 밝은 틀 (없을 수 있음 — 언어 칸처럼 밝은 그림이 없는 버튼)
        Graphic[] _content;                // 글자 · 아이콘 — 밝기 조절
        Color[] _contentColor;             // 원래 색
        RectTransform[] _contentRect;      // 오른쪽으로 밀 대상
        Vector2[] _contentPos;
        Selectable _selectable;

        bool _hoverTarget, _pressTarget;
        float _hover, _press;              // 0~1, 지금 얼마나 Hover · 눌림 상태인지
        bool _settled = true;

        TitleMotionSettings S => TitleMotionSettings.Current;

        /// <summary>
        /// 버튼에 붙입니다. glowSprite 를 주면 틀 위에 겹쳐 Hover 때 밝아지게 하고,
        /// content 는 밝기 · 위치를 같이 움직일 글자 · 아이콘입니다.
        /// </summary>
        public static TitleButtonMotion Attach(Button button, Sprite glowSprite, params Graphic[] content)
        {
            var m = button.gameObject.AddComponent<TitleButtonMotion>();
            m.Init(button, glowSprite, content);
            return m;
        }

        void Init(Button button, Sprite glowSprite, Graphic[] content)
        {
            _selectable = button;
            // 색 · 그림 바꾸기는 여기서 직접 하므로 Button 자체의 전환은 끕니다 (둘이 겹치면 깜빡입니다).
            button.transition = Selectable.Transition.None;

            if (glowSprite != null)
            {
                _glow = UIFactory.Box("Glow", button.transform, Color.white);
                _glow.sprite = glowSprite;
                _glow.raycastTarget = false;
                UIFactory.Anchor(_glow.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                _glow.transform.SetSiblingIndex(0);   // 틀 바로 위, 글자 · 아이콘 아래
            }

            _content = content ?? new Graphic[0];
            _contentColor = new Color[_content.Length];
            _contentRect = new RectTransform[_content.Length];
            _contentPos = new Vector2[_content.Length];
            for (int i = 0; i < _content.Length; i++)
            {
                if (_content[i] == null) continue;
                _contentColor[i] = _content[i].color;
                _contentRect[i] = _content[i].rectTransform;
                _contentPos[i] = _contentRect[i].anchoredPosition;
            }
            Apply();
        }

        /// <summary>글자 색을 코드에서 바꿨을 때 (예: 흐린 색 ↔ 보통 색). 밝기 계산의 기준을 다시 잡습니다.</summary>
        public void RebaseColors()
        {
            for (int i = 0; i < _content.Length; i++)
                if (_content[i] != null) _contentColor[i] = _content[i].color.a > 0f ? _content[i].color : _contentColor[i];
            Apply();
        }

        bool Interactable => _selectable == null || _selectable.IsInteractable();

        public void OnPointerEnter(PointerEventData e) { _hoverTarget = Interactable; _settled = false; }
        public void OnPointerExit(PointerEventData e)  { _hoverTarget = false; _pressTarget = false; _settled = false; }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left || !Interactable) return;
            _pressTarget = true; _settled = false;
        }

        public void OnPointerUp(PointerEventData e) { _pressTarget = false; _settled = false; }

        void Update()
        {
            if (_settled) return;

            var s = S;
            float dt = Time.unscaledDeltaTime;   // 시작 화면에서 시간을 멈춰도 연출은 돌게
            _hover = Mathf.MoveTowards(_hover, _hoverTarget ? 1f : 0f, dt / Mathf.Max(0.01f, s.hoverFade));
            float pressSpeed = _pressTarget ? s.pressIn : s.pressOut;
            _press = Mathf.MoveTowards(_press, _pressTarget ? 1f : 0f, dt / Mathf.Max(0.01f, pressSpeed));

            Apply();
            _settled = _hover == (_hoverTarget ? 1f : 0f) && _press == (_pressTarget ? 1f : 0f);
        }

        void Apply()
        {
            var s = S;
            // 부드러운 곡선(처음과 끝이 느림) — 직선으로 움직이면 기계적으로 보입니다.
            float h = Mathf.SmoothStep(0f, 1f, _hover);
            float p = Mathf.SmoothStep(0f, 1f, _press);

            if (_glow != null)
            {
                var c = _glow.color;
                c.a = h;
                _glow.color = c;
            }

            float bright = Mathf.Lerp(s.restBrightness, 1f, h);
            for (int i = 0; i < _content.Length; i++)
            {
                if (_content[i] == null) continue;
                var baseColor = _contentColor[i];
                _content[i].color = new Color(baseColor.r * bright, baseColor.g * bright, baseColor.b * bright, baseColor.a);
                if (_contentRect[i] != null)
                    _contentRect[i].anchoredPosition = _contentPos[i] + new Vector2(s.hoverNudge * h, 0f);
            }

            // 크기: Hover 로 조금 커지고, 누르면 그보다 작아집니다. 레이아웃 그룹은 크기(scale)를 건드리지 않습니다.
            float scale = Mathf.Lerp(1f, s.hoverScale, h) * Mathf.Lerp(1f, s.pressScale, p);
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        void OnDisable()
        {
            _hoverTarget = _pressTarget = false;
            _hover = _press = 0f;
            _settled = true;
            if (_content != null) Apply();
        }
    }
}
