using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 시작 화면 연출(조명 · 먼지 · 꽃잎)이 같이 쓰는 도구.
    ///
    /// · 위치: 배경 그림 기준 px(1920x1080, 왼쪽 위 (0,0))을 '화면 비율' 로 바꿔 앵커에 넣습니다.
    ///   배경 Image 는 화면에 꽉 차게 늘어나므로, 비율로 붙여 두면 해상도 · 화면비가 달라도 그림과 같이 움직입니다.
    /// · 더하기 빛: 방 조명(RoomLights)과 같은 UI Additive 셰이더. 그림을 가리지 않고 빛이 닿는 자리만 밝아집니다.
    /// </summary>
    public static class TitleFx
    {
        public const float RefW = 1920f, RefH = 1080f;

        static Material _additive;
        static bool _warned;

        public static Material Additive
        {
            get
            {
                if (_additive != null) return _additive;
                var shader = Resources.Load<Shader>("Shaders/UIAdditive");
                if (shader != null) _additive = new Material(shader) { name = "Title Additive (runtime)" };
                else if (!_warned) { _warned = true; Debug.LogWarning("[Title] UIAdditive 셰이더가 없어 보통 UI 로 그립니다."); }
                return _additive;
            }
        }

        public static Sprite Fx(string key) => Resources.Load<Sprite>("Art/FX/" + key);

        /// <summary>그림 한 장. additive 면 더하기 빛으로.</summary>
        public static Image NewImage(string name, Transform parent, Sprite sprite, bool additive)
        {
            var img = UIFactory.Box(name, parent, Color.white);
            img.sprite = sprite;
            img.raycastTarget = false;
            if (additive && Additive != null) img.material = Additive;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            return img;
        }

        /// <summary>배경 px 좌표 (x, y) 에 놓습니다. pivot 기준.</summary>
        public static void Place(RectTransform rt, Vector2 px, Vector2 size)
        {
            var a = new Vector2(px.x / RefW, 1f - px.y / RefH);
            rt.anchorMin = rt.anchorMax = a;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }

        /// <summary>색은 그대로, 세기(알파)만.</summary>
        public static void SetAlpha(Graphic g, Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            g.color = color;
        }
    }
}
