using UnityEngine;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 시작 화면 연출의 세기 · 속도 · 밝기를 한곳에 모은 설정 에셋.
    ///
    /// 왜 컴포넌트 칸이 아니라 에셋인가:
    ///   시작 화면은 실행할 때 코드로 만들어집니다(TitleView.Create). 씬에 미리 놓인 오브젝트가 아니라서
    ///   컴포넌트 Inspector 에서 값을 바꿔도 Play 를 끄면 사라집니다. 에셋은 디스크에 남으므로
    ///   Play 중에 Resources/Settings/TitleMotionSettings 를 선택해 값을 바꾸면 바로 화면에 반영되고,
    ///   Play 를 꺼도 그대로 남습니다. (연출 스크립트들이 매 프레임 이 값을 읽기 때문)
    ///
    /// 에셋이 없으면 아래 기본값으로 돕니다 — 지워도 게임은 멀쩡합니다.
    /// 새로 만들려면 Project 창 → Create → Seven Doctors → Title Motion Settings, 이름을 그대로 두고 Resources/Settings 에.
    ///
    /// 단계마다 칸이 늘어납니다: 1) 버튼  2) 조명 · 먼지 · 꽃잎  3) 로고  4) 패럴랙스
    /// </summary>
    [CreateAssetMenu(fileName = "TitleMotionSettings", menuName = "Seven Doctors/Title Motion Settings")]
    public class TitleMotionSettings : ScriptableObject
    {
        const string ResourcePath = "Settings/TitleMotionSettings";

        // ── 1) 버튼 ───────────────────────────────────────────────

        [Header("버튼 Hover")]
        [Tooltip("마우스를 올리고 내릴 때 밝은 틀로 바뀌는 데 걸리는 시간(초)")]
        [Range(0.05f, 0.6f)] public float hoverFade = 0.25f;

        [Tooltip("평소 글자 · 아이콘 밝기 (1 = 원래 색). Hover 하면 1 로 올라갑니다")]
        [Range(0.6f, 1f)] public float restBrightness = 0.86f;

        [Tooltip("Hover 때 버튼이 커지는 정도 (1 = 그대로)")]
        [Range(1f, 1.06f)] public float hoverScale = 1.015f;

        [Tooltip("Hover 때 오른쪽으로 살짝 밀리는 거리(px). 0 이면 안 움직임")]
        [Range(0f, 12f)] public float hoverNudge = 4f;

        [Header("버튼 Click")]
        [Tooltip("누르고 있을 때 크기 (1 = 그대로)")]
        [Range(0.9f, 1f)] public float pressScale = 0.965f;

        [Tooltip("눌릴 때 걸리는 시간(초) — 짧을수록 또렷합니다")]
        [Range(0.02f, 0.2f)] public float pressIn = 0.05f;

        [Tooltip("손을 뗀 뒤 돌아오는 시간(초)")]
        [Range(0.05f, 0.4f)] public float pressOut = 0.14f;

        // ── 2) 조명 ───────────────────────────────────────────────
        // 위치는 배경 그림(1920x1080) 기준 px, 왼쪽 위가 (0,0). 화면 비율이 달라도 배경과 같이 늘어납니다.

        [Header("창 달빛")]
        [Tooltip("빛줄기 위 끝(창문) 위치")]
        public Vector2 moonOrigin = new Vector2(1274f, 175f);
        [Tooltip("빛줄기 기울기(도). 음수면 아래쪽이 왼쪽으로")]
        [Range(-45f, 45f)] public float moonAngle = -20f;
        [Tooltip("빛줄기 길이 · 폭(px)")]
        public Vector2 moonSize = new Vector2(380f, 760f);
        [Tooltip("바닥에 떨어진 창빛 위치 · 크기")]
        public Vector2 floorGlowPos = new Vector2(1070f, 840f);
        public Vector2 floorGlowSize = new Vector2(720f, 170f);
        public Color moonColor = new Color(0.62f, 0.50f, 0.95f, 1f);
        [Tooltip("가장 어두울 때 · 밝을 때 세기")]
        [Range(0f, 1f)] public float moonMin = 0.10f;
        [Range(0f, 1f)] public float moonMax = 0.26f;
        [Tooltip("한 번 밝아졌다 어두워지는 데 걸리는 시간(초). 매번 이 사이에서 고릅니다")]
        public Vector2 moonPeriod = new Vector2(15f, 25f);

        [Header("랜턴")]
        [Tooltip("촛불 위치(px)")]
        public Vector2 lanternPos = new Vector2(92f, 268f);
        [Tooltip("따뜻한 빛이 번지는 크기(px)")]
        [Range(100f, 800f)] public float lanternSize = 300f;
        public Color lanternColor = new Color(1f, 0.58f, 0.26f, 1f);
        public Color lanternCoreColor = new Color(1f, 0.86f, 0.55f, 1f);
        [Range(0f, 1f)] public float lanternIntensity = 0.38f;
        [Tooltip("흔들림 폭 (세기 대비). 작을수록 잔잔합니다")]
        [Range(0f, 0.6f)] public float lanternFlicker = 0.22f;
        [Tooltip("흔들림 빠르기")]
        [Range(0.1f, 6f)] public float lanternFlickerSpeed = 2.2f;

        [Header("전체 밝기")]
        [Tooltip("가장 어두워질 때 덮는 어둠의 진하기 (0 = 변화 없음)")]
        [Range(0f, 0.3f)] public float ambientDim = 0.07f;
        [Tooltip("어두워졌다 밝아지는 주기(초)")]
        [Range(4f, 60f)] public float ambientPeriod = 14f;

        // ── 2) 먼지 · 꽃잎 ────────────────────────────────────────

        [Header("먼지 (창 빛줄기 안)")]
        [Range(0, 60)] public int dustCount = 22;
        [Tooltip("크기 범위(px)")]
        public Vector2 dustSize = new Vector2(3f, 9f);
        [Tooltip("투명도 범위")]
        public Vector2 dustAlpha = new Vector2(0.15f, 0.6f);
        [Tooltip("떠다니는 빠르기(px/초)")]
        [Range(0f, 40f)] public float dustSpeed = 9f;
        [Tooltip("한 알갱이가 나타났다 사라지는 시간(초) 범위")]
        public Vector2 dustLife = new Vector2(6f, 12f);

        [Header("로고 — 톱니 · 크리스털 (연구실 그림체)")]
        [Tooltip("로고 뒤 톱니가 도는 빠르기(도/초). 0 = 멈춤, 음수 = 반대로 (시간 되감기 느낌)")]
        [Range(-60f, 60f)] public float gearSpeed = -9f;
        [Tooltip("크리스털 · 등불 빛 세기")]
        [Range(0f, 1f)] public float crystalGlow = 0.35f;
        [Tooltip("크리스털 맥박 주기(초)")]
        [Range(0.5f, 10f)] public float crystalPeriod = 3.2f;

        [Header("꽃잎")]
        [Tooltip("다음 꽃잎까지 기다리는 시간(초) 범위")]
        public Vector2 petalInterval = new Vector2(5f, 11f);
        [Tooltip("동시에 떠 있을 수 있는 최대 수 (미리 만들어 두는 수)")]
        [Range(0, 12)] public int petalPool = 0;   // 0 = 꽃잎 끔 (2026-12-23 사용자 요청으로 끔)
        [Tooltip("이동 빠르기 범위(px/초)")]
        public Vector2 petalSpeed = new Vector2(55f, 95f);
        [Tooltip("크기 범위(px)")]
        public Vector2 petalSize = new Vector2(28f, 46f);
        [Range(0f, 1f)] public float petalAlpha = 0.85f;
        [Tooltip("빛줄기 안을 지날 때 꽃잎이 밝아지는 정도")]
        [Range(0f, 1f)] public float petalBeamLight = 0.45f;

        [Header("바람 (덩굴 · 백합 · 꽃잎이 같이 받습니다)")]
        [Tooltip("평소 바람 세기 (0 이면 잔잔)")]
        [Range(0f, 2f)] public float windStrength = 0.6f;
        [Tooltip("돌풍 — 가끔 세게 부는 정도")]
        [Range(0f, 2f)] public float windGust = 0.8f;
        [Tooltip("바람이 바뀌는 빠르기")]
        [Range(0.02f, 1f)] public float windChange = 0.18f;
        [Tooltip("덩굴 끝이 밀리는 최대 거리(px)")]
        [Range(0f, 40f)] public float ivySway = 14f;
        [Tooltip("백합 끝이 밀리는 최대 거리(px)")]
        [Range(0f, 40f)] public float lilySway = 10f;
        [Tooltip("잎 하나하나 떨리는 정도(px)")]
        [Range(0f, 8f)] public float leafFlutter = 1.6f;
        [Tooltip("바람이 꽃잎을 밀어 주는 빠르기(px/초)")]
        [Range(0f, 120f)] public float windPetalPush = 45f;

        [Header("창 빛줄기 그림 (title_rays)")]
        [Tooltip("그림의 오른쪽 위 끝(빛이 나오는 곳)을 놓을 배경 px")]
        public Vector2 raysPos = new Vector2(1340f, 140f);
        [Tooltip("그림 크기(px)")]
        public Vector2 raysSize = new Vector2(620f, 1100f);
        [Range(0f, 2f)] public float raysStrength = 0.25f;
        [Tooltip("빛줄기 그림이 있을 때 단순 빛줄기(fx_beam)를 얼마나 남길지")]
        [Range(0f, 1f)] public float simpleBeamWithRays = 0.2f;

        [Header("바닥 안개 (title_mist)")]
        [Tooltip("안개 띠 위 끝 y(px)")]
        public float mistTop = 790f;
        public float mistHeight = 300f;
        [Range(0f, 1f)] public float mistAlpha = 0.3f;
        [Tooltip("흘러가는 빠르기 (그림 폭 비율 / 초)")]
        [Range(0f, 0.1f)] public float mistSpeed = 0.012f;

        [Header("로고 (3단계)")]
        [Tooltip("위아래로 둥실 움직이는 거리(px)")]
        [Range(0f, 30f)] public float logoFloat = 0f;   // 0 = 둥실 없음 (2026-12-23 요청으로 끔)
        [Tooltip("한 번 오르내리는 시간(초)")]
        [Range(1f, 20f)] public float logoFloatPeriod = 6.5f;
        [Tooltip("살짝 기우는 각도(도)")]
        [Range(0f, 3f)] public float logoTilt = 0f;
        [Tooltip("로고 뒤 빛 세기")]
        [Range(0f, 1f)] public float logoGlow = 0.12f;
        public Color logoGlowColor = new Color(0.72f, 0.58f, 0.95f, 1f);
        [Tooltip("위 · 아래 큰 십자 별의 빛")]
        [Range(0f, 1f)] public float logoSparkGlow = 0.32f;
        [Tooltip("로고 위를 지나가는 빛 줄기(광택) 세기 — 0 이면 끔")]
        [Range(0f, 1f)] public float sheenStrength = 0.35f;
        [Tooltip("광택이 한 번 지나간 뒤 다음까지(초)")]
        [Range(2f, 30f)] public float sheenInterval = 9f;
        [Tooltip("광택이 로고를 가로지르는 시간(초)")]
        [Range(0.3f, 5f)] public float sheenDuration = 1.8f;
        [Tooltip("보석 별 반짝임 세기")]
        [Range(0f, 1f)] public float gemTwinkle = 0.8f;

        [Header("후처리 (블룸 · 비네트 · 색) — 시작 화면 그림에만")]
        [Tooltip("이 밝기를 넘는 곳부터 번집니다 (낮을수록 많이 번짐)")]
        [Range(0f, 2f)] public float bloomThreshold = 0.95f;
        [Tooltip("번짐 세기")]
        [Range(0f, 5f)] public float bloomIntensity = 0.55f;
        [Tooltip("번짐이 퍼지는 넓이")]
        [Range(0f, 1f)] public float bloomScatter = 0.65f;
        [Tooltip("번진 빛의 색")]
        public Color bloomTint = new Color(0.92f, 0.84f, 1f, 1f);
        [Tooltip("화면 가장자리 어둡게")]
        [Range(0f, 1f)] public float vignette = 0.42f;
        [Range(-50f, 50f)] public float contrast = 14f;
        [Range(-50f, 50f)] public float saturation = 2f;
        [Tooltip("비네트 가장자리가 얼마나 부드럽게 퍼지는지")]
        [Range(0.01f, 1f)] public float vignetteSmoothness = 0.55f;
        [Tooltip("필름 톤 매핑 (밝은 곳이 하얗게 날지 않고 부드럽게 눌림)")]
        public bool filmicTonemap = false;
        [Tooltip("전체 노출 (EV)")]
        [Range(-2f, 2f)] public float exposure = -0.3f;

        [Header("창 달빛 — 구름")]
        [Tooltip("구름이 달을 가렸다 걷히는 정도 (0 이면 코사인만)")]
        [Range(0f, 1f)] public float moonCloud = 0.35f;

        // ─────────────────────────────────────────────────────────

        static TitleMotionSettings _current;

        /// <summary>Resources 의 에셋. 없으면 기본값으로 만든 임시 인스턴스.</summary>
        public static TitleMotionSettings Current
        {
            get
            {
                if (_current != null) return _current;
                _current = Resources.Load<TitleMotionSettings>(ResourcePath);
                if (_current == null)
                {
                    _current = CreateInstance<TitleMotionSettings>();
                    _current.hideFlags = HideFlags.DontSave;
                }
                return _current;
            }
        }
    }
}
