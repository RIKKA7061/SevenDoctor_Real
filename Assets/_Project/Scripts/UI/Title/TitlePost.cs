using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 시작 화면 그림에 진짜 빛 번짐(블룸)을 줍니다.
    ///
    /// 왜 이렇게 하나: 게임 UI 는 Screen Space Overlay 캔버스라 카메라를 거치지 않고 화면에 바로 그려집니다.
    /// 그래서 URP 후처리(블룸 · 비네트 · 색 보정)가 걸리지 않습니다. 그동안은 빛 그림을 겹쳐서 흉내만 냈습니다.
    ///
    ///   1) 그림 캔버스 (Screen Space Camera) — 배경 · 로고 · 덩굴 · 빛 · 안개 · 먼지를 여기에 그립니다.
    ///   2) 전용 카메라 — 이 캔버스만 찍고, 후처리를 켜서 렌더 텍스처(RT)에 담습니다.
    ///      HDR 이라 더하기 빛이 겹친 곳은 1 을 넘고, 블룸이 그 '넘친 밝기' 를 번지게 합니다.
    ///   3) 시작 화면(오버레이)의 맨 뒤에 RT 를 RawImage 로 깔아 줍니다.
    ///      → 버튼 · 글자 · 꽃잎 · 언어 목록은 지금처럼 그 위에 선명하게. 겹치는 순서도 그대로입니다.
    ///
    /// 블룸 · 비네트 · 색 보정 값은 TitleMotionSettings 의 '후처리' 칸 (Play 중 바로 반영).
    /// 시작 화면이 꺼지면 카메라 · 그림 캔버스도 꺼집니다(그리는 비용 0). 오브젝트가 사라지면 RT 를 풀어 줍니다.
    /// </summary>
    public class TitlePost : MonoBehaviour
    {
        const int UILayer = 5;   // 기본 'UI' 레이어 — 전용 카메라는 이것만 찍습니다

        GameObject _rig;           // 카메라 + 그림 캔버스 + 볼륨 (씬 맨 위 오브젝트)
        Camera _cam;
        RawImage _view;
        RenderTexture _rt;
        VolumeProfile _profile;
        Bloom _bloom;
        Vignette _vignette;
        ColorAdjustments _color;
        Tonemapping _tone;

        /// <summary>그림을 담을 자리 (그림 캔버스 안, 화면 전체).</summary>
        public RectTransform ArtRoot { get; private set; }

        /// <summary>overlayParent(시작 화면 루트) 맨 뒤에 화면 전체 RawImage 를 깔고, 그림 캔버스를 만듭니다.</summary>
        public static TitlePost Create(RectTransform overlayParent)
        {
            var go = new GameObject("ArtView", typeof(RectTransform));
            go.transform.SetParent(overlayParent, false);
            go.transform.SetAsFirstSibling();
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var view = go.AddComponent<RawImage>();
            view.raycastTarget = true;   // 뒤쪽 화면이 눌리지 않게 (예전 배경 Image 가 하던 일)
            view.color = Color.white;
            var post = go.AddComponent<TitlePost>();
            post._view = view;
            post.BuildRig();
            return post;
        }

        void BuildRig()
        {
            _rig = new GameObject("TitleArtRig");
            _rig.layer = UILayer;

            // 전용 카메라: 그림 캔버스만, 후처리 켬, 결과는 RT 로
            var camGo = new GameObject("TitleCamera");
            camGo.transform.SetParent(_rig.transform, false);
            camGo.transform.position = new Vector3(0f, 0f, -1000f);   // 게임 카메라와 겹치지 않는 먼 곳
            _cam = camGo.AddComponent<Camera>();
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Color.black;
            _cam.cullingMask = 1 << UILayer;
            _cam.depth = -50;
            _cam.allowHDR = true;
            _cam.allowMSAA = false;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.volumeLayerMask = 1 << UILayer;
            data.antialiasing = AntialiasingMode.None;

            // 그림 캔버스 (게임 UI 와 같은 기준 해상도)
            var canvasGo = new GameObject("TitleArtCanvas", typeof(RectTransform));
            canvasGo.layer = UILayer;
            canvasGo.transform.SetParent(_rig.transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _cam;
            canvas.planeDistance = 10f;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            ArtRoot = (RectTransform)canvasGo.transform;

            // 후처리 볼륨 (이 카메라만 받도록 UI 레이어)
            var volGo = new GameObject("TitleVolume");
            volGo.layer = UILayer;
            volGo.transform.SetParent(_rig.transform, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 50;
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _bloom = _profile.Add<Bloom>(true);
            _vignette = _profile.Add<Vignette>(true);
            _color = _profile.Add<ColorAdjustments>(true);
            _tone = _profile.Add<Tonemapping>(true);
            vol.sharedProfile = _profile;

            EnsureTarget();
            Apply();
        }

        /// <summary>RT 를 화면 크기에 맞춥니다 (창 크기 · 해상도가 바뀌면 다시 만듦).</summary>
        void EnsureTarget()
        {
            int w = Mathf.Max(64, Screen.width), h = Mathf.Max(64, Screen.height);
            if (_rt != null && _rt.width == w && _rt.height == h) return;
            if (_rt != null) { _cam.targetTexture = null; _rt.Release(); Destroy(_rt); }
            // 깊이 버퍼(24)가 꼭 있어야 합니다 — URP 렌더 그래프는 카메라 출력 RT 에 깊이가 없으면 오류를 냅니다.
            _rt = new RenderTexture(w, h, 24, RenderTextureFormat.DefaultHDR) { name = "TitleArt" };
            _rt.Create();
            _cam.targetTexture = _rt;
            _view.texture = _rt;
        }

        /// <summary>설정 에셋 값을 볼륨에 넣습니다 (Play 중 고쳐도 바로 보이도록 매 프레임).</summary>
        // 단순한 시작 화면(title_flat_bg)일 때는 블룸 · 비네트 · 색 보정을 모두 끕니다 — 납작한 손그림 그대로.
        bool? _plain;

        void Apply()
        {
            if (_plain == null) _plain = Resources.Load<Sprite>("Art/UI/title_flat_bg") != null;
            if (_plain == true)
            {
                foreach (var c in _profile.components) c.active = false;
                return;
            }
            var s = TitleMotionSettings.Current;
            _bloom.threshold.Override(s.bloomThreshold);
            _bloom.intensity.Override(s.bloomIntensity);
            _bloom.scatter.Override(s.bloomScatter);
            _bloom.tint.Override(s.bloomTint);
            _bloom.highQualityFiltering.Override(true);
            _vignette.intensity.Override(s.vignette);
            _vignette.color.Override(new Color(0.03f, 0.01f, 0.05f));
            _color.contrast.Override(s.contrast);
            _color.saturation.Override(s.saturation);
            _color.postExposure.Override(s.exposure);
            // 톤 매핑(Neutral): 밝은 곳이 하얗게 날아가지 않고 부드럽게 눌려 '필름' 같은 고급스러운 결이 됩니다.
            _tone.mode.Override(s.filmicTonemap ? TonemappingMode.Neutral : TonemappingMode.None);
            _vignette.smoothness.Override(s.vignetteSmoothness);
        }

        /// <summary>그림 캔버스 안 모든 오브젝트를 UI 레이어로 (전용 카메라가 찍는 레이어). 다 만든 뒤 한 번.</summary>
        public void SetLayers()
        {
            foreach (var t in ArtRoot.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = UILayer;
        }

        void LateUpdate()
        {
            EnsureTarget();
            Apply();
        }

        // 시작 화면이 보일 때만 카메라 · 그림 캔버스를 켭니다.
        void OnEnable()  { if (_rig != null) _rig.SetActive(true); }
        void OnDisable() { if (_rig != null) _rig.SetActive(false); }

        void OnDestroy()
        {
            if (_rig != null) Destroy(_rig);
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            if (_profile != null) Destroy(_profile);
        }
    }
}
