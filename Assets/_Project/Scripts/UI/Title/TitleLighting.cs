using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 시작 화면 조명: 창 달빛 · 랜턴 · 전체 밝기.
    ///
    /// 셋 다 '시간에 따라 0~1 을 오가는 값' 을 하나씩 만들고, 그 값으로 빛 그림의 투명도를 정합니다.
    ///
    ///   창 달빛   코사인 곡선. 한 바퀴(어두움→밝음→어두움)가 끝날 때마다 다음 주기를 15~25초 사이에서
    ///             새로 골라서, 매번 똑같은 박자로 반복되는 느낌이 없게 합니다. 코사인이라 켜지고 꺼지는 순간이 없습니다.
    ///   랜턴      펄린 노이즈 두 겹 (느린 것 + 빠른 것). 노이즈는 이어지는 무작위라 '불규칙하지만 튀지 않는'
    ///             촛불 흔들림이 됩니다. 크기도 같이 아주 살짝 숨 쉽니다.
    ///   전체 밝기 화면 전체를 덮은 짙은 보라 막의 투명도를 사인 곡선으로 0 ~ ambientDim 사이에서 움직입니다.
    ///
    /// 위치 · 색 · 세기는 TitleMotionSettings 에서 매 프레임 읽습니다 — Play 중에 에셋을 고치면 바로 보입니다.
    /// 시작 화면이 꺼지면 이 오브젝트도 꺼져서 Update 가 돌지 않습니다.
    /// </summary>
    public class TitleLighting : MonoBehaviour
    {
        Image[] _beams;          // 창 빛줄기 (넓은 것 · 좁은 것)
        Image _floor;            // 바닥 창빛
        Image _lanternGlow, _lanternCore;
        Image _dim;              // 전체 밝기 막
        Image _rays;             // AI 로 뽑은 창 빛줄기 그림 (있으면 단순 빛줄기 대신)
        RawImage[] _mist;        // 바닥 안개 두 겹 (빠르기 · 크기가 달라 깊이감)
        float[] _mistScroll;

        /// <summary>지금 달빛 세기 0~1 — 꽃잎이 빛줄기를 지날 때 얼마나 밝아질지에 씁니다.</summary>
        public static float MoonLevel = 0.5f;

        float _moonPhase;        // 0~1, 지금 한 바퀴 중 어디인지
        float _moonPeriod;       // 이번 바퀴의 길이(초)
        float _seed;

        static readonly float[] BeamWidth = { 1f, 0.45f };      // 빛줄기 폭 비율
        static readonly float[] BeamStrength = { 0.75f, 1f };   // 빛줄기 세기 비율
        static readonly float[] BeamTilt = { 0f, 2.5f };        // 두 줄기를 살짝 어긋나게(도)

        TitleMotionSettings S => TitleMotionSettings.Current;

        /// <summary>lightsParent 는 배경 바로 위, dimParent 는 빛 · 먼지 위에 둘 자리.</summary>
        public static TitleLighting Create(RectTransform lightsParent, RectTransform dimParent)
        {
            var go = lightsParent.gameObject;
            var l = go.AddComponent<TitleLighting>();
            l.Build(lightsParent, dimParent);
            return l;
        }

        void Build(RectTransform lights, RectTransform dimParent)
        {
            var glow = TitleFx.Fx("title_glow");
            if (glow == null) glow = TitleFx.Fx("fx_glow");
            var beam = TitleFx.Fx("fx_beam");
            var core = TitleFx.Fx("fx_core");

            _floor = TitleFx.NewImage("FloorMoon", lights, glow, true);
            _beams = new Image[BeamWidth.Length];
            for (int i = 0; i < _beams.Length; i++)
            {
                _beams[i] = TitleFx.NewImage("MoonBeam" + i, lights, beam, true);
                _beams[i].rectTransform.pivot = new Vector2(0.5f, 1f);   // 위 끝(창문)을 기준으로 기울입니다
            }
            // 창 빛줄기 그림(title_rays)이 있으면 그걸 주 빛으로 쓰고, 단순 빛줄기는 보조로 약하게 남깁니다.
            var rays = Resources.Load<Sprite>("Art/UI/title_rays");
            if (rays != null)
            {
                _rays = TitleFx.NewImage("MoonRays", lights, rays, true);
                _rays.rectTransform.pivot = new Vector2(1f, 1f);   // 그림의 오른쪽 위(빛이 나오는 곳)를 창에 맞춥니다
            }

            // 바닥 안개: 같은 그림을 두 겹, 서로 다른 빠르기로 옆으로 흘립니다. 그림 좌우가 이어지게 만들어 두어서
            // uvRect 를 계속 밀어도 이음매가 없습니다(텍스처 Repeat).
            var mistTex = Resources.Load<Texture2D>("Art/UI/title_mist");
            if (mistTex != null)
            {
                mistTex.wrapMode = TextureWrapMode.Repeat;
                _mist = new RawImage[2];
                _mistScroll = new float[2];
                for (int i = 0; i < 2; i++)
                {
                    var go = new GameObject("Mist" + i, typeof(RectTransform));
                    go.transform.SetParent(lights, false);
                    var raw = go.AddComponent<RawImage>();
                    raw.texture = mistTex;
                    raw.raycastTarget = false;
                    if (TitleFx.Additive != null) raw.material = TitleFx.Additive;
                    _mist[i] = raw;
                    _mistScroll[i] = Random.value;
                }
            }

            _lanternGlow = TitleFx.NewImage("LanternGlow", lights, glow, true);
            _lanternCore = TitleFx.NewImage("LanternCore", lights, core != null ? core : glow, true);

            _dim = UIFactory.Box("AmbientDim", dimParent, new Color(0.05f, 0.02f, 0.08f, 0f));
            _dim.raycastTarget = false;

            _seed = Random.value * 100f;
            _moonPhase = Random.value;
            _moonPeriod = NextMoonPeriod();
            Layout();
        }

        float NextMoonPeriod()
        {
            var p = S.moonPeriod;
            return Mathf.Max(1f, Random.Range(Mathf.Min(p.x, p.y), Mathf.Max(p.x, p.y)));
        }

        /// <summary>위치 · 크기. 값이 바뀌었을 수 있어 매 프레임 다시 놓습니다 (몇 개 안 되어 가볍습니다).</summary>
        void Layout()
        {
            var s = S;
            for (int i = 0; i < _beams.Length; i++)
            {
                var rt = _beams[i].rectTransform;
                TitleFx.Place(rt, s.moonOrigin, new Vector2(s.moonSize.x * BeamWidth[i], s.moonSize.y));
                rt.localEulerAngles = new Vector3(0f, 0f, s.moonAngle + BeamTilt[i]);
            }
            TitleFx.Place(_floor.rectTransform, s.floorGlowPos, s.floorGlowSize);
            if (_rays != null) TitleFx.Place(_rays.rectTransform, s.raysPos, s.raysSize);
            if (_mist != null)
                for (int i = 0; i < _mist.Length; i++)
                {
                    // 화면 가로 전체, 아래쪽 띠. 뒤 겹은 조금 위 · 조금 작게
                    var rt = _mist[i].rectTransform;
                    float top = s.mistTop - i * 40f, h = s.mistHeight * (i == 0 ? 1f : 0.8f);
                    rt.anchorMin = new Vector2(0f, 1f - (top + h) / TitleFx.RefH);
                    rt.anchorMax = new Vector2(1f, 1f - top / TitleFx.RefH);
                    rt.offsetMin = rt.offsetMax = Vector2.zero;
                }
            TitleFx.Place(_lanternGlow.rectTransform, s.lanternPos, Vector2.one * s.lanternSize);
            TitleFx.Place(_lanternCore.rectTransform, s.lanternPos, Vector2.one * s.lanternSize * 0.22f);
        }

        void Update()
        {
            var s = S;
            float t = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;
            Layout();

            // ── 창 달빛: 주기가 매번 바뀌는 코사인 ──
            _moonPhase += dt / _moonPeriod;
            if (_moonPhase >= 1f) { _moonPhase -= 1f; _moonPeriod = NextMoonPeriod(); }
            float moon01 = 0.5f - 0.5f * Mathf.Cos(_moonPhase * Mathf.PI * 2f);
            float moon = Mathf.Lerp(s.moonMin, s.moonMax, moon01);
            // 구름: 아주 느린 노이즈가 가끔 달을 가렸다 걷습니다 — 코사인만이면 박자가 너무 고릅니다.
            float cloud = Mathf.Clamp01((Mathf.PerlinNoise(_seed + 5.1f, t * 0.05f) - 0.4f) * 2.2f);
            moon *= 1f - s.moonCloud * cloud * cloud * (3f - 2f * cloud);
            MoonLevel = Mathf.InverseLerp(0f, Mathf.Max(0.01f, s.moonMax), moon);
            float beamScale = _rays != null ? s.simpleBeamWithRays : 1f;
            for (int i = 0; i < _beams.Length; i++)
                TitleFx.SetAlpha(_beams[i], s.moonColor, moon * BeamStrength[i] * beamScale);
            if (_rays != null)
            {
                // 그림 자체가 보라빛이라 색은 흰색, 세기만 달빛을 따라갑니다
                float shimmer = 1f + (Mathf.PerlinNoise(_seed + 9f, t * 0.4f) - 0.5f) * 0.15f;
                TitleFx.SetAlpha(_rays, Color.white, moon / Mathf.Max(0.01f, s.moonMax) * s.raysStrength * shimmer);
            }
            if (_mist != null)
            {
                float wind = TitleWind.Value;
                for (int i = 0; i < _mist.Length; i++)
                {
                    // 바람이 불면 조금 빨라집니다. 뒤 겹은 느리게(멀리 있는 것처럼)
                    float speed = s.mistSpeed * (i == 0 ? 1f : 0.55f) * (1f + wind * 0.8f);
                    _mistScroll[i] = Mathf.Repeat(_mistScroll[i] + speed * dt, 1f);
                    float width = i == 0 ? 0.8f : 1.3f;
                    _mist[i].uvRect = new Rect(_mistScroll[i], 0f, width, 1f);
                    float mistBreathe = 0.85f + 0.15f * Mathf.Sin(t * 0.3f + i * 2f);
                    _mist[i].color = new Color(1f, 1f, 1f, s.mistAlpha * mistBreathe * (i == 0 ? 1f : 0.7f));
                }
            }
            TitleFx.SetAlpha(_floor, s.moonColor, moon * 0.8f);

            // ── 랜턴: 느린 노이즈 + 빠른 노이즈 ──
            float slow = Mathf.PerlinNoise(_seed, t * s.lanternFlickerSpeed * 0.35f) - 0.5f;
            float fast = Mathf.PerlinNoise(_seed + 17.3f, t * s.lanternFlickerSpeed * 1.7f) - 0.5f;
            float flicker = 1f + (slow * 1.4f + fast * 0.6f) * s.lanternFlicker * 2f;
            float lantern = s.lanternIntensity * flicker;
            TitleFx.SetAlpha(_lanternGlow, s.lanternColor, lantern);
            TitleFx.SetAlpha(_lanternCore, s.lanternCoreColor, lantern * 1.3f);
            float breathe = 1f + slow * s.lanternFlicker * 0.25f;   // 빛 크기도 아주 살짝
            _lanternGlow.rectTransform.localScale = new Vector3(breathe, breathe, 1f);

            // ── 전체 밝기: 짙은 보라 막이 아주 옅게 덮였다 걷힙니다 ──
            float amb = 0.5f - 0.5f * Mathf.Cos(t / Mathf.Max(1f, s.ambientPeriod) * Mathf.PI * 2f);
            var c = _dim.color;
            c.a = amb * s.ambientDim;
            _dim.color = c;
        }
    }
}
