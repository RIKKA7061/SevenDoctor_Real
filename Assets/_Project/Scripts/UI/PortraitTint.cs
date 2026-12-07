using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 초상화 한 자리의 가로 위치와 회색 정도를 부드럽게 옮깁니다. PortraitStage 가 붙입니다.
    ///
    /// 위치는 몸·얼굴 RectTransform 의 앵커 x 만 건드립니다. 호흡·흔들림(PortraitAnimator)은
    /// anchoredPosition 을 쓰므로 서로 부딪히지 않습니다.
    ///
    /// 회색은 Shaders/UIGrayscale 재질을 몸 아래 모든 Image(입 덮개·표정 부위 포함)에 씌우고
    /// _Gray 값을 올립니다. 셰이더가 없으면 색을 어둡게 곱하는 것으로 대신합니다.
    /// </summary>
    public class PortraitTint : MonoBehaviour
    {
        const string ShaderPath = "Shaders/UIGrayscale";
        const float MoveSpeed = 10f;     // 클수록 빨리 자리를 잡습니다 (지수 감쇠)
        const float GraySpeed = 8f;
        static readonly Color DimColor = new Color(0.5f, 0.5f, 0.54f, 1f);   // 셰이더가 없을 때

        RectTransform[] _rects;
        Material _material;
        static readonly int GrayId = Shader.PropertyToID("_Gray");
        readonly List<Image> _images = new List<Image>();

        float _x, _targetX;
        float _gray, _targetGray;

        public void Bind(float startX, params RectTransform[] rects)
        {
            _rects = rects;
            _x = _targetX = startX;
            var shader = Resources.Load<Shader>(ShaderPath);
            if (shader != null) _material = new Material(shader) { name = "UI Grayscale (portrait)" };
            Apply(true);
        }

        public void MoveTo(float x, bool instant)
        {
            _targetX = x;
            if (instant) _x = x;
        }

        public void SetGray(bool gray, bool instant)
        {
            _targetGray = gray ? 1f : 0f;
            if (instant) _gray = _targetGray;
        }

        void LateUpdate() => Apply(false);

        void Apply(bool force)
        {
            if (_rects == null) return;
            float dt = Time.unscaledDeltaTime;
            _x = Mathf.Abs(_targetX - _x) < 0.0005f ? _targetX : Mathf.Lerp(_x, _targetX, 1f - Mathf.Exp(-MoveSpeed * dt));
            _gray = Mathf.MoveTowards(_gray, _targetGray, GraySpeed * dt);

            foreach (var rt in _rects)
            {
                if (rt == null) continue;
                rt.anchorMin = new Vector2(_x, rt.anchorMin.y);
                rt.anchorMax = new Vector2(_x, rt.anchorMax.y);

                // 표정 부위는 대사 중에도 새로 생기니 매번 모아서 재질을 씌웁니다.
                rt.GetComponentsInChildren(true, _images);
                foreach (var img in _images)
                {
                    if (_material != null)
                    {
                        if (img.material != _material) img.material = _material;
                    }
                    else
                    {
                        var c = Color.Lerp(Color.white, DimColor, _gray);
                        c.a = img.color.a;
                        img.color = c;
                    }
                }
            }
            if (_material != null) _material.SetFloat(GrayId, _gray);
        }

        void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }
    }
}
