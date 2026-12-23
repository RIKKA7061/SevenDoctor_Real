using UnityEngine;
using UnityEngine.EventSystems;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 오른쪽 위 아이콘 버튼의 움직임. 마우스를 올리면 살짝 커지고 아래에 이름(Tip)이 떠오르며,
    /// 누르면 잠깐 눌립니다. 밝기는 Button 의 ColorTint 가 맡습니다.
    /// </summary>
    public class HudIconButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public UnityEngine.UI.Text Tip;
        bool _over, _down;
        float _tip;

        public void OnPointerEnter(PointerEventData e) => _over = true;
        public void OnPointerExit(PointerEventData e) { _over = false; _down = false; }
        public void OnPointerDown(PointerEventData e) => _down = true;
        public void OnPointerUp(PointerEventData e) => _down = false;

        void OnDisable() { _over = _down = false; _tip = 0f; Apply(1f); }

        void Update()
        {
            float target = _down ? 0.94f : _over ? 1.07f : 1f;
            float s = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 18f));
            _tip = Mathf.MoveTowards(_tip, _over ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            Apply(s);
        }

        void Apply(float scale)
        {
            transform.localScale = new Vector3(scale, scale, 1f);
            if (Tip != null)
            {
                var c = Tip.color; c.a = _tip; Tip.color = c;
                // 버튼이 커져도 이름 글자는 그대로 보이게
                Tip.transform.localScale = Vector3.one / Mathf.Max(0.01f, scale);
            }
        }
    }
}
