using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 시작 화면 로고 — 금빛 글자 로고(title_logo_gold) + 뒤에서 도는 톱니 + 타임머신 빛.
    ///
    ///   둥실   로고 묶음(톱니 · 글자 · 별)을 사인으로 위아래 몇 px, 아주 살짝 기울기.
    ///   톱니   글자 뒤 세 군데(왼쪽 휘감기 끝, 오른쪽 위 'd' 뒤, 부제 아래)에서 시간을 되감듯 거꾸로 돕니다.
    ///          큰 톱니는 느리게, 작은 톱니는 빠르게 — 맞물린 것처럼.
    ///   포털   배경 타임머신의 크리스털 · 청록 고리 자리에 느린 맥박 빛 (로고와 같이 움직이지 않음).
    ///
    /// 위치는 배경 px(1920x1080) 기준 Rect 로 받습니다 (TitleView.LogoPx). 값은 TitleMotionSettings 의 '로고' 칸.
    /// </summary>
    public class TitleLogo : MonoBehaviour
    {
        // 로고 그림(title_logo_gold.png, 1600x726 — 별 지운 뒤) 안의 px
        const float SrcW = 1600f, SrcH = 726f;
        // (그림 이름, 가운데, 크기, 도는 방향 · 빠르기 배수)
        static readonly (string sprite, Vector2 at, float size, float spin)[] Gears =
        {
            ("title_gear_1", new Vector2(1148f, 118f), 330f, 1f),
            ("title_gear_0", new Vector2(122f, 348f), 260f, -1.25f),
            ("title_gear_2", new Vector2(800f, 811f), 150f, 1.9f),   // 부제 아래 (글자를 가리지 않게)
        };
        // 배경(1920x1080) 의 타임머신 — 크리스털, 청록 고리 가운데
        static readonly Vector2 PortalCrystal = new Vector2(637f, 184f), PortalRing = new Vector2(660f, 494f);

        RectTransform _float;
        RectTransform[] _gears;
        Image _crystal, _ring;

        public static TitleLogo Create(RectTransform layer, Rect logoPx)
        {
            var sprite = Resources.Load<Sprite>("Art/UI/title_logo_gold");
            if (sprite == null) return null;
            var l = layer.gameObject.AddComponent<TitleLogo>();
            l.Build(layer, sprite, logoPx);
            return l;
        }

        void Build(RectTransform layer, Sprite sprite, Rect px)
        {
            var glowSprite = TitleFx.Fx("title_glow");
            if (glowSprite == null) glowSprite = TitleFx.Fx("fx_glow");

            // 포털 빛 (배경 고정, 로고 뒤)
            _ring = TitleFx.NewImage("PortalGlow", layer, glowSprite, true);
            TitleFx.Place(_ring.rectTransform, PortalRing, Vector2.one * 560f);
            _crystal = TitleFx.NewImage("CrystalGlow", layer, glowSprite, true);
            TitleFx.Place(_crystal.rectTransform, PortalCrystal, Vector2.one * 190f);

            var slot = UIFactory.Rect("LogoSlot", layer);
            slot.anchorMin = new Vector2(px.xMin / TitleFx.RefW, 1f - px.yMax / TitleFx.RefH);
            slot.anchorMax = new Vector2(px.xMax / TitleFx.RefW, 1f - px.yMin / TitleFx.RefH);
            slot.offsetMin = slot.offsetMax = Vector2.zero;

            _float = UIFactory.Rect("Float", slot);
            UIFactory.Anchor(_float, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // 톱니 (글자 뒤) — 살짝 어둡게 해서 뒤쪽에 있는 것처럼
            _gears = new RectTransform[Gears.Length];
            for (int g = 0; g < Gears.Length; g++)
            {
                var gs = Resources.Load<Sprite>("Art/UI/" + Gears[g].sprite);
                var gi = Child("Gear" + g, gs, false, Gears[g].at, Vector2.one * Gears[g].size);
                gi.preserveAspect = true;
                gi.color = new Color(0.78f, 0.72f, 0.66f, 1f);
                if (gs == null) gi.enabled = false;
                _gears[g] = gi.rectTransform;
            }

            var logo = Child("Logo", sprite, false, new Vector2(SrcW, SrcH) * 0.5f, new Vector2(SrcW, SrcH));
            logo.preserveAspect = true;

            // (금별 반짝임은 2026-12-23 사용자 요청으로 뺐습니다)
        }

        /// <summary>로고 그림 px(가운데, 크기) 로 묶음 안에 놓습니다.</summary>
        Image Child(string name, Sprite sprite, bool additive, Vector2 center, Vector2 size)
        {
            var img = TitleFx.NewImage(name, _float, sprite, additive);
            var rt = img.rectTransform;
            var c = new Vector2(center.x / SrcW, 1f - center.y / SrcH);
            var h = new Vector2(size.x / SrcW, size.y / SrcH) * 0.5f;
            rt.anchorMin = c - h;
            rt.anchorMax = c + h;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return img;
        }

        void Update()
        {
            var s = TitleMotionSettings.Current;
            float t = Time.unscaledTime;

            float w = Mathf.PI * 2f / Mathf.Max(1f, s.logoFloatPeriod);
            _float.anchoredPosition = new Vector2(0f, Mathf.Sin(t * w) * s.logoFloat);
            _float.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * w * 0.63f + 1.3f) * s.logoTilt);

            for (int g = 0; g < _gears.Length; g++)
                _gears[g].localEulerAngles = new Vector3(0f, 0f, t * s.gearSpeed * Gears[g].spin);

            float pulse = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / Mathf.Max(0.5f, s.crystalPeriod));
            var teal = new Color(0.3f, 1f, 0.88f);
            TitleFx.SetAlpha(_crystal, teal, s.crystalGlow * (0.5f + 0.5f * pulse));
            TitleFx.SetAlpha(_ring, teal, s.crystalGlow * 0.45f * (0.6f + 0.4f * pulse));

        }
    }
}
