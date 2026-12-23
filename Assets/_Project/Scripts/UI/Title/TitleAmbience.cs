using UnityEngine;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 시작 화면의 먼지와 꽃잎.
    ///
    /// 왜 ParticleSystem 이 아닌가: 이 게임 UI 는 Screen Space Overlay 캔버스라 3D 파티클보다 늘 위에 그려집니다.
    /// 파티클을 쓰면 버튼 아래로 숨거나 아예 안 보입니다. 그래서 UI Image 를 처음에 정해진 수만큼 만들어 두고
    /// (오브젝트 풀) 계속 다시 씁니다 — 실행 중에는 새 오브젝트를 하나도 만들지 않습니다.
    ///
    ///   먼지  창 빛줄기 안 아무 데서나 나타나 천천히 떠다니다 사라집니다. 수명 동안 투명도가 사인 곡선
    ///         (0 → 최대 → 0)이라 갑자기 생기거나 꺼지지 않습니다. 수명이 끝나면 같은 그림을 새 자리에 다시 씁니다.
    ///   꽃잎  몇 초마다 하나씩 화면 왼쪽 · 위에서 들어와 오른쪽 아래로 흘러갑니다. 좌우로 살랑이고(사인),
    ///         돌고(회전), 가로 크기를 코사인으로 줄였다 늘려 뒤집히는 것처럼 보입니다. 화면 밖으로 나가면 쉬는 칸으로.
    ///
    /// 크기 · 수 · 빠르기는 TitleMotionSettings (먼지 수 · 꽃잎 수는 미리 만든 칸 MaxDust · MaxPetals 를 넘지 못합니다).
    /// </summary>
    public class TitleAmbience : MonoBehaviour
    {
        public const int MaxDust = 60, MaxPetals = 12;

        // 먼지 칸
        Image[] _dust;
        Vector2[] _dustPos, _dustVel;
        float[] _dustAge, _dustLife, _dustSize, _dustAlpha, _dustWobble, _dustDrift0;

        // 꽃잎 칸
        Image[] _petals;
        bool[] _petalOn;
        Vector2[] _petalPos, _petalVel;
        float[] _petalAge, _petalSize, _petalRot, _petalSpin, _petalFlip, _petalSway, _petalSwayFreq;
        float _nextPetal;
        Sprite[] _petalSprites;

        TitleMotionSettings S => TitleMotionSettings.Current;

        /// <summary>dustParent 는 빛 위 · 어둠 막 아래, petalParent 는 화면 맨 앞(버튼 위 — 누르기는 막지 않음).</summary>
        public static TitleAmbience Create(RectTransform dustParent, RectTransform petalParent)
        {
            var a = dustParent.gameObject.AddComponent<TitleAmbience>();
            a.Build(dustParent, petalParent);
            return a;
        }

        void Build(RectTransform dustParent, RectTransform petalParent)
        {
            var spark = TitleFx.Fx("fx_spark");
            _dust = new Image[MaxDust];
            _dustPos = new Vector2[MaxDust]; _dustVel = new Vector2[MaxDust];
            _dustAge = new float[MaxDust]; _dustLife = new float[MaxDust];
            _dustSize = new float[MaxDust]; _dustAlpha = new float[MaxDust]; _dustWobble = new float[MaxDust];
            _dustDrift0 = new float[MaxDust];
            for (int i = 0; i < MaxDust; i++)
            {
                _dust[i] = TitleFx.NewImage("Dust" + i, dustParent, spark, true);
                SpawnDust(i);
                _dustAge[i] = Random.value * _dustLife[i];   // 처음부터 다 같이 나타나지 않게 나이를 흩어 둡니다
            }

            // title_petal_0, 1, 2 … 있는 만큼 (지금은 꽃잎 4장 + 잎 2장)
            var list = new System.Collections.Generic.List<Sprite>();
            for (int k = 0; k < 16; k++)
            {
                var sp = Resources.Load<Sprite>("Art/UI/title_petal_" + k);
                if (sp == null) break;
                list.Add(sp);
            }
            if (list.Count == 0) list.Add(null);
            _petalSprites = list.ToArray();
            _petals = new Image[MaxPetals];
            _petalOn = new bool[MaxPetals];
            _petalPos = new Vector2[MaxPetals]; _petalVel = new Vector2[MaxPetals];
            _petalAge = new float[MaxPetals]; _petalSize = new float[MaxPetals];
            _petalRot = new float[MaxPetals]; _petalSpin = new float[MaxPetals]; _petalFlip = new float[MaxPetals];
            _petalSway = new float[MaxPetals]; _petalSwayFreq = new float[MaxPetals];
            for (int i = 0; i < MaxPetals; i++)
            {
                _petals[i] = TitleFx.NewImage("Petal" + i, petalParent, _petalSprites[i % _petalSprites.Length], false);
                _petals[i].preserveAspect = true;
                _petals[i].enabled = false;
            }
            _nextPetal = Random.Range(1.5f, 4f);   // 첫 꽃잎은 조금 일찍
        }

        static float Rand(Vector2 range) => Random.Range(Mathf.Min(range.x, range.y), Mathf.Max(range.x, range.y));

        // ── 먼지 ──────────────────────────────────────────────

        /// <summary>창 빛줄기 안의 아무 자리. 빛줄기 축을 따라 u, 폭 방향으로 v.</summary>
        void SpawnDust(int i)
        {
            var s = S;
            float rad = s.moonAngle * Mathf.Deg2Rad;
            var down = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));    // 배경 px 좌표 (y 가 아래로)
            var side = new Vector2(Mathf.Cos(rad), -Mathf.Sin(rad));
            float u = Random.Range(0.12f, 0.92f);
            float v = Random.Range(-0.5f, 0.5f) * (0.35f + 0.65f * u);  // 아래로 갈수록 빛줄기가 넓어지는 만큼
            _dustPos[i] = s.moonOrigin + down * (s.moonSize.y * u) + side * (s.moonSize.x * v);

            var dir = Random.insideUnitCircle;
            dir.y -= 0.35f;                                               // 살짝 위로 뜨는 쪽
            _dustVel[i] = dir.normalized * s.dustSpeed * Random.Range(0.4f, 1.2f);
            _dustLife[i] = Mathf.Max(0.5f, Rand(s.dustLife));
            _dustAge[i] = 0f;
            _dustSize[i] = Rand(s.dustSize);
            _dustAlpha[i] = Rand(s.dustAlpha);
            _dustWobble[i] = Random.value * 10f;
            _dustDrift0[i] = TitleWind.Drift;
        }

        void UpdateDust(float t, float dt)
        {
            var s = S;
            int count = Mathf.Clamp(s.dustCount, 0, MaxDust);
            for (int i = 0; i < MaxDust; i++)
            {
                bool on = i < count;
                if (_dust[i].enabled != on) _dust[i].enabled = on;
                if (!on) continue;

                _dustAge[i] += dt;
                if (_dustAge[i] >= _dustLife[i]) SpawnDust(i);

                float k = _dustAge[i] / _dustLife[i];
                var wobble = new Vector2(Mathf.Sin(t * 0.7f + _dustWobble[i]), Mathf.Cos(t * 0.5f + _dustWobble[i])) * 6f;
                // 바람이 분 만큼 먼지도 살짝 밀립니다 (꽃잎보다 훨씬 덜)
                var windPush = new Vector2((TitleWind.Drift - _dustDrift0[i]) * s.windPetalPush * 0.12f, 0f);
                var pos = _dustPos[i] + _dustVel[i] * _dustAge[i] + wobble + windPush;
                TitleFx.Place(_dust[i].rectTransform, pos, Vector2.one * _dustSize[i]);
                TitleFx.SetAlpha(_dust[i], s.moonColor * 0.5f + Color.white * 0.5f, Mathf.Sin(k * Mathf.PI) * _dustAlpha[i]);
            }
        }

        // ── 꽃잎 ──────────────────────────────────────────────

        /// <summary>배경 px 위치가 창 빛줄기 안에 얼마나 들어가 있나 (0~1, 가장자리는 부드럽게).</summary>
        float BeamLight(Vector2 p)
        {
            var s = S;
            float rad = s.moonAngle * Mathf.Deg2Rad;
            var down = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
            var side = new Vector2(Mathf.Cos(rad), -Mathf.Sin(rad));
            var d = p - s.moonOrigin;
            float u = Vector2.Dot(d, down) / Mathf.Max(1f, s.moonSize.y);
            if (u < 0f || u > 1.05f) return 0f;
            float half = 0.5f * s.moonSize.x * (0.35f + 0.65f * u);
            float v = Mathf.Abs(Vector2.Dot(d, side)) / Mathf.Max(1f, half);
            return Mathf.Clamp01(1.2f - v) * Mathf.Clamp01((1.05f - u) * 4f);
        }

        void SpawnPetal(int i)
        {
            var s = S;
            // 왼쪽 가장자리나 위쪽 가장자리 바깥에서 들어옵니다
            if (Random.value < 0.5f) _petalPos[i] = new Vector2(-60f, Random.Range(80f, 600f));
            else _petalPos[i] = new Vector2(Random.Range(100f, 1300f), -60f);

            float ang = Random.Range(18f, 42f) * Mathf.Deg2Rad;          // 오른쪽 아래로, 각도는 조금씩 다르게
            _petalVel[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Rand(s.petalSpeed);
            _petalAge[i] = 0f;
            _petalSize[i] = Rand(s.petalSize);
            _petalRot[i] = Random.Range(0f, 360f);
            _petalSpin[i] = Random.Range(25f, 70f) * (Random.value < 0.5f ? -1f : 1f);
            _petalFlip[i] = Random.Range(0.6f, 1.4f);
            _petalSway[i] = Random.Range(14f, 34f);
            _petalSwayFreq[i] = Random.Range(0.6f, 1.2f);
            _petals[i].sprite = _petalSprites[Random.Range(0, _petalSprites.Length)];
            _petalOn[i] = true;
            _petals[i].enabled = _petals[i].sprite != null;
        }

        void UpdatePetals(float dt)
        {
            var s = S;
            int pool = Mathf.Clamp(s.petalPool, 0, MaxPetals);

            _nextPetal -= dt;
            if (_nextPetal <= 0f)
            {
                _nextPetal = Mathf.Max(0.5f, Rand(s.petalInterval));
                for (int i = 0; i < pool; i++)
                    if (!_petalOn[i]) { SpawnPetal(i); break; }   // 빈 칸이 없으면 이번엔 건너뜁니다
            }

            for (int i = 0; i < MaxPetals; i++)
            {
                if (!_petalOn[i]) continue;
                _petalAge[i] += dt;
                float age = _petalAge[i];

                // 바람이 세지면 오른쪽(조금 위)으로 더 밀립니다. 그래서 위치를 '시작점 + 속도×시간' 이 아니라
                // 매 프레임 조금씩 더해 갑니다(속도가 계속 바뀌니까).
                float flip = Mathf.Cos(age * _petalFlip[i] * Mathf.PI);       // -1~1 — 뒤집히는 것처럼
                float face = Mathf.Abs(flip);                                  // 1 = 넓은 면이 보임
                var vel = _petalVel[i];
                vel.y *= Mathf.Lerp(1.25f, 0.55f, face);                       // 면이 바람을 받으면 천천히 떨어짐
                vel += new Vector2(1f, -0.2f) * (TitleWind.Value * s.windPetalPush);
                _petalPos[i] += vel * dt;

                var dir = _petalVel[i];
                var side = new Vector2(-dir.y, dir.x).normalized;
                var pos = _petalPos[i] + side * Mathf.Sin(age * _petalSwayFreq[i] * Mathf.PI * 2f) * _petalSway[i];

                if (pos.x > TitleFx.RefW + 80f || pos.y > TitleFx.RefH + 80f || pos.y < -200f || i >= pool)
                {
                    _petalOn[i] = false;
                    _petals[i].enabled = false;
                    continue;
                }

                var rt = _petals[i].rectTransform;
                TitleFx.Place(rt, pos, Vector2.one * _petalSize[i]);
                rt.localEulerAngles = new Vector3(0f, 0f, _petalRot[i] + _petalSpin[i] * age);
                rt.localScale = new Vector3(Mathf.Lerp(0.25f, 1f, face), 1f, 1f);

                // 창 빛줄기 안을 지나면 밝게, 밖(그늘)에선 살짝 어둡게. 넓은 면이 보일 때 빛을 더 받습니다.
                float lit = BeamLight(pos) * TitleLighting.MoonLevel * Mathf.Lerp(0.6f, 1f, face);
                float bright = Mathf.Lerp(1f - s.petalBeamLight * 0.5f, 1f, lit);
                float fadeIn = Mathf.Clamp01(age / 1.2f);
                var c = new Color(bright, bright * 0.97f, bright, s.petalAlpha * fadeIn);
                _petals[i].color = c;
            }
        }

        void Update()
        {
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            UpdateDust(t, dt);
            UpdatePetals(dt);
        }

        void OnDisable()
        {
            // 시작 화면이 꺼질 때 날던 꽃잎을 치워 둡니다 — 다시 켜면 처음처럼 비어 있다가 하나씩 들어옵니다.
            if (_petalOn == null) return;
            for (int i = 0; i < MaxPetals; i++) { _petalOn[i] = false; _petals[i].enabled = false; }
            _nextPetal = Random.Range(1.5f, 4f);
        }
    }
}
