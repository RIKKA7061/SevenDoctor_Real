using UnityEngine;

namespace SevenDoctors.UI
{
    /// <summary>대화창 ▼ 처럼 '다음' 을 알리는 작은 그림이 위아래로 살짝 오르내립니다.</summary>
    public class UIBob : MonoBehaviour
    {
        public float Amount = 5f;
        public float Speed = 3.2f;
        RectTransform _rt;

        void Awake() => _rt = (RectTransform)transform;

        void Update()
        {
            if (_rt == null) return;
            _rt.anchoredPosition = new Vector2(0f, -Mathf.Abs(Mathf.Sin(Time.unscaledTime * Speed)) * Amount);
        }
    }
}
