using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 시작 화면의 바람 — 덩굴 · 백합 · 꽃잎 · 먼지가 모두 이 값 하나를 같이 받습니다.
    /// 같은 바람을 받아야 '돌풍이 불면 잎이 휘고 그 순간 꽃잎도 빨라지는' 자연스러움이 생깁니다.
    ///
    ///   Value  지금 바람 세기. 평소 바람(느린 펄린) + 돌풍(가끔 솟는 펄린). 0 근처 = 잔잔.
    ///   Drift  지금까지 분 바람의 누적. 먼지처럼 '바람에 밀려 간 거리' 가 필요할 때.
    /// 한 프레임에 한 번만 계산합니다(여러 스크립트가 불러도).
    /// </summary>
    public static class TitleWind
    {
        static int _frame = -1;
        static float _value, _drift;

        public static float Value { get { Tick(); return _value; } }
        public static float Drift { get { Tick(); return _drift; } }

        static void Tick()
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            var s = TitleMotionSettings.Current;
            float t = Time.unscaledTime * s.windChange;
            float baseWind = Mathf.PerlinNoise(3.7f, t);                          // 0~1
            float g = Mathf.Clamp01((Mathf.PerlinNoise(11.1f, t * 0.7f) - 0.55f) * 3.5f);
            float gust = g * g * (3f - 2f * g);                                  // 부드럽게 솟는 돌풍
            _value = s.windStrength * baseWind + s.windGust * gust;
            _drift += _value * Time.unscaledDeltaTime;
        }
    }

    /// <summary>
    /// 바람에 휘는 그림. 보통 Image 는 네모 하나(꼭짓점 4개)라 통째로 기울 뿐이지만,
    /// 이건 그림을 격자(12x12)로 잘게 나눠 '붙어 있는 쪽은 그대로, 먼 끝일수록 많이' 밀어 휘게 합니다.
    /// 그림 자체는 자르지 않고 꼭짓점만 옮기므로 그림이 상하지 않습니다.
    /// </summary>
    public class SwayImage : Image
    {
        public enum Root { Top, Bottom }

        public Root root = Root.Top;
        public float sway = 12f;       // 먼 끝이 밀리는 최대 px
        public float phase;            // 그림마다 박자를 조금 다르게

        const int N = 12;
        float _bend, _flutter, _time;

        public void SetWind(float bend, float flutter, float time)
        {
            _bend = bend; _flutter = flutter; _time = time;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (sprite == null) { base.OnPopulateMesh(vh); return; }

            var r = GetPixelAdjustedRect();
            var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
            var col = (Color32)color;
            // 캔버스 단위 px 를 배경 px 로 맞춰서 sway 값이 해상도와 상관없게
            float scale = r.width / Mathf.Max(1f, rectTransform.rect.width);

            for (int y = 0; y <= N; y++)
            for (int x = 0; x <= N; x++)
            {
                float u = x / (float)N, v = y / (float)N;          // v: 0 = 아래
                float w = root == Root.Top ? 1f - v : v;            // 붙은 쪽에서 얼마나 먼가
                float wb = w * w;                                   // 끝으로 갈수록 크게 (줄기처럼)
                float dx = _bend * sway * wb
                         + _flutter * Mathf.Sqrt(w) * Mathf.Sin(_time * 6.3f + u * 13f + v * 17f + phase);
                // 옆으로 휘면 끝이 살짝 들리거나(매달린 덩굴) 내려앉습니다(서 있는 백합)
                float dy = (root == Root.Top ? 1f : -1f) * Mathf.Abs(_bend) * sway * wb * 0.09f
                         + _flutter * 0.5f * Mathf.Sqrt(w) * Mathf.Cos(_time * 5.1f + u * 11f + v * 7f + phase);
                var p = new Vector3(r.xMin + u * r.width + dx * scale, r.yMin + v * r.height + dy * scale);
                vh.AddVert(p, col, new Vector2(Mathf.Lerp(uv.x, uv.z, u), Mathf.Lerp(uv.y, uv.w, v)));
            }
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int i = y * (N + 1) + x;
                vh.AddTriangle(i, i + N + 1, i + N + 2);
                vh.AddTriangle(i, i + N + 2, i + 1);
            }
        }
    }

    /// <summary>
    /// 덩굴(왼쪽 위, 위에 매달림)과 백합(오른쪽 아래, 아래에서 자람)을 바람에 흔듭니다.
    /// 그림은 title_fol_ivy / title_fol_lily (AI 레이어, 배경의 원래 잎 자리는 메워져 있음).
    ///
    /// 흔들림 = 바람이 미는 만큼 휨(TitleWind) + 제자리로 돌아오려는 출렁임(사인) + 잎 떨림.
    /// 바람이 셀수록 출렁임 · 떨림도 커집니다 — 잔잔할 땐 거의 멈춰 있다가 돌풍에 살아납니다.
    /// </summary>
    public class TitleFoliage : MonoBehaviour
    {
        SwayImage _ivy, _lily;

        // 배경 px 좌표
        // 그림 비율 그대로: 덩굴 1024x896, 백합 768x405
        static readonly Rect IvyPx  = new Rect(0f, 0f, 600f, 525f);
        static readonly Rect LilyPx = new Rect(1450f, 832f, 470f, 248f);

        public static TitleFoliage Create(RectTransform parent)
        {
            var f = parent.gameObject.AddComponent<TitleFoliage>();
            f._ivy  = Make("Ivy",  parent, "Art/UI/title_fol_ivy",  IvyPx,  SwayImage.Root.Top,    0f);
            f._lily = Make("Lily", parent, "Art/UI/title_fol_lily", LilyPx, SwayImage.Root.Bottom, 2.1f);
            return f;
        }

        static SwayImage Make(string name, RectTransform parent, string path, Rect px, SwayImage.Root root, float phase)
        {
            var sp = Resources.Load<Sprite>(path);
            if (sp == null) return null;
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<SwayImage>();
            img.sprite = sp;
            img.raycastTarget = false;
            img.root = root;
            img.phase = phase;
            // 배경처럼 화면 비율로 붙여 둡니다 — 배경이 늘어나면 같이 늘어나 자리가 어긋나지 않습니다.
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(px.xMin / TitleFx.RefW, 1f - px.yMax / TitleFx.RefH);
            rt.anchorMax = new Vector2(px.xMax / TitleFx.RefW, 1f - px.yMin / TitleFx.RefH);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return img;
        }

        void Update()
        {
            var s = TitleMotionSettings.Current;
            float t = Time.unscaledTime;
            float wind = TitleWind.Value;
            Drive(_ivy,  s.ivySway,  t, wind, 0f);
            Drive(_lily, s.lilySway, t, wind, 1.7f);
        }

        static void Drive(SwayImage img, float sway, float t, float wind, float offset)
        {
            if (img == null) return;
            var s = TitleMotionSettings.Current;
            img.sway = sway;
            float energy = 0.25f + wind;                                   // 바람이 셀수록 출렁임도 큼
            float spring = Mathf.Sin(t * 1.6f + offset) * 0.35f + Mathf.Sin(t * 2.7f + offset * 2f) * 0.15f;
            float bend = wind * 0.6f + spring * energy * 0.6f;
            img.SetWind(bend, s.leafFlutter * energy, t);
        }
    }
}
