using System.Collections;
using System.Collections.Generic;
using SevenDoctors.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SevenDoctors.UI
{
    /// <summary>
    /// 마우스를 누른 자리에 작은 빛 파문을 띄웁니다 — 퍼지는 고리 + 번지는 빛 + 튀어 나가는 반짝임.
    ///
    /// 화면 어디를 눌러도(빈 곳·버튼·대화창) 똑같이 뜹니다. 눌렀다는 손맛을 주려는 것이라
    /// 무엇을 눌렀는지는 보지 않습니다.
    ///
    /// 게임 UI 와 따로 맨 위 캔버스(sortingOrder 1000)에 그립니다. 패널들이 저마다 SetAsLastSibling 으로
    /// 맨 앞에 서려고 하기 때문에 같은 캔버스에 두면 파문이 패널 뒤로 숨습니다. 클릭은 받지 않습니다
    /// (GraphicRaycaster 없음, raycastTarget 끔) — 파문이 다음 클릭을 가로채면 안 됩니다.
    ///
    /// 빛 그림은 RoomLights 와 같은 Art/FX/fx_glow · fx_spark, 고리는 여기서 만듭니다.
    /// 더하기 셰이더(Shaders/UIAdditive)가 있으면 그걸로 빛나 보이게 그립니다.
    ///
    /// 게임 속(스토리)에서는 파문 대신 '테두리 강조' (2026-12-23): 방의 물건(핫스팟 · 작은 사소한 것 영역)을 누르면
    /// 그 둘레에 금빛 테두리가 잠깐 떠올랐다 사라집니다 (확대 · 어둡게 하기 없음).
    /// 빈 배경 · 대화창 · 버튼 · 창을 누를 때는 아무것도 띄우지 않습니다. 시작 화면은 예전 파문 그대로.
    /// </summary>
    public class ClickEffect : MonoBehaviour
    {
        [Tooltip("끄면 파문을 띄우지 않습니다.")]
        public bool Enabled = true;

        public Color Tint = new Color(1f, 0.86f, 0.55f);

        const float Duration = 0.45f;
        const int SparkCount = 6;
        const string ShaderPath = "Shaders/UIAdditive";

        RectTransform _layer;
        Sprite _glow, _spark, _ring;
        Material _material;
        readonly Stack<Image> _pool = new Stack<Image>();

        void Start()
        {
            var go = new GameObject("ClickFX", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;   // 시작 화면·엔딩 카드·암전보다도 위
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            _layer = (RectTransform)go.transform;

            _glow = Resources.Load<Sprite>("Art/FX/fx_glow");
            _spark = Resources.Load<Sprite>("Art/FX/fx_spark");
            _ring = MakeRing(128, 6f);

            var shader = Resources.Load<Shader>(ShaderPath);
            if (shader != null) _material = new Material(shader) { name = "UI Additive (click fx)" };
        }

        void Update()
        {
            if (!Enabled || _layer == null || !WasClicked(out var screen)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screen, null, out var local)) return;

            bool inGame = Game.UI != null && Game.State != GameState.Title && Game.State != GameState.Boot;
            if (!inGame) { StartCoroutine(Burst(local)); return; }
            var target = ClickedObject(screen);
            if (target != null) StartCoroutine(Spotlight(target));
        }

        // ── 테두리 강조 (게임 속) ─────────────────────────────────────────────
        // 누른 물건 둘레에 금빛 테두리만 떠올랐다가 사라집니다 — 확대 · 어둡게 하기 없이.

        const float HiFadeIn = 0.15f, HiHold = 0.75f, HiFadeOut = 0.45f;
        const float HiPad = 10f;            // 물건 둘레로 이만큼 띄움 (px)
        const float HiMaxArea = 0.35f;      // 화면의 35% 보다 큰 영역(벽 · 바닥 같은 사소한 것)은 강조 안 함
        static readonly Color HiColor = new Color(1f, 0.82f, 0.45f, 1f);

        GameObject _spot;
        Sprite _frameSprite;
        readonly List<RaycastResult> _hits = new List<RaycastResult>();

        /// <summary>누른 곳의 방 물건(HotspotLayer 바로 아래 자식). 빈 배경 · 대화창 · 버튼이면 null.</summary>
        RectTransform ClickedObject(Vector2 screen)
        {
            var es = EventSystem.current;
            var layer = Game.UI.HotspotLayer;
            if (es == null || layer == null) return null;
            var ped = new PointerEventData(es) { position = screen };
            _hits.Clear();
            es.RaycastAll(ped, _hits);
            if (_hits.Count == 0) return null;
            var t = _hits[0].gameObject.transform;
            if (!t.IsChildOf(layer)) return null;
            while (t.parent != null && t.parent != layer) t = t.parent;
            var rt = t as RectTransform;
            // 좌표 없이 자동으로 줄 세운 글자 버튼(방 그림 속 물건이 아님)은 제외
            if (rt == null || rt.anchorMin == rt.anchorMax) return null;
            return rt;
        }

        /// <summary>UI 의 화면 사각형 → 이 효과 층의 (가운데, 크기).</summary>
        bool ToLayer(RectTransform rt, out Vector2 center, out Vector2 size)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            var canvas = rt.GetComponentInParent<Canvas>();
            var root = canvas != null ? canvas.rootCanvas : null;
            Camera camera = root != null && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
            Vector2 s0 = RectTransformUtility.WorldToScreenPoint(camera, c[0]);
            Vector2 s2 = RectTransformUtility.WorldToScreenPoint(camera, c[2]);
            bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, s0, null, out var a)
                    & RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, s2, null, out var b);
            center = (a + b) * 0.5f;
            size = b - a;
            return ok;
        }

        /// <summary>그림(소품)이 있으면 실제로 그려진 부분의 사각형, 없으면 클릭 영역.</summary>
        bool TargetBounds(RectTransform target, out Vector2 center, out Vector2 size)
        {
            var pic = target.Find("Picture")?.GetComponent<Image>();
            if (pic != null && pic.sprite != null && ToLayer(pic.rectTransform, out center, out size))
            {
                if (pic.preserveAspect)
                {
                    float sa = pic.sprite.rect.width / pic.sprite.rect.height;
                    if (size.x / size.y > sa) size.x = size.y * sa; else size.y = size.x / sa;
                }
                return true;
            }
            return ToLayer(target, out center, out size);
        }

        /// <summary>둥근 모서리 금테 + 바깥쪽 은은한 빛 (9-slice 로 늘림).</summary>
        Sprite FrameSprite()
        {
            if (_frameSprite != null) return _frameSprite;
            const int N = 96, R = 22, Edge = 24;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            float inner = Edge - 0.5f;   // 테두리 선의 중심 위치(가장자리에서)
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                // 둥근 사각형까지의 거리 (선 중심이 가장자리에서 inner 만큼 안쪽)
                float qx = Mathf.Max(Mathf.Abs(x + 0.5f - N * 0.5f) - (N * 0.5f - inner - R), 0f);
                float qy = Mathf.Max(Mathf.Abs(y + 0.5f - N * 0.5f) - (N * 0.5f - inner - R), 0f);
                float d = Mathf.Abs(Mathf.Sqrt(qx * qx + qy * qy) - R);   // 선 중심까지 거리
                float line = Mathf.Clamp01(2.2f - d);                       // 굵기 ~3px, 부드러운 가장자리
                float glow = Mathf.Exp(-d * d / 60f) * 0.45f;               // 은은한 빛
                float a = Mathf.Clamp01(line + glow);
                px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            _frameSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0,
                                         SpriteMeshType.FullRect, new Vector4(Edge + R, Edge + R, Edge + R, Edge + R));
            return _frameSprite;
        }

        IEnumerator Spotlight(RectTransform target)
        {
            ClearSpot();
            if (!TargetBounds(target, out var c, out var size)) yield break;
            var full = _layer.rect.size;
            if (size.x * size.y > full.x * full.y * HiMaxArea) yield break;

            _spot = new GameObject("Highlight", typeof(RectTransform), typeof(CanvasGroup));
            var rt = (RectTransform)_spot.transform;
            rt.SetParent(_layer, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = c;
            float edge = 24f;   // 그림 속 테두리 선이 바깥에서 이만큼 안쪽 → 그만큼 키워서 선이 물건 둘레에 오게
            rt.sizeDelta = size + Vector2.one * (HiPad + edge) * 2f;
            var group = _spot.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false; group.alpha = 0f;

            var img = _spot.AddComponent<Image>();
            img.sprite = FrameSprite();
            img.type = Image.Type.Sliced;
            img.color = HiColor;
            img.raycastTarget = false;

            var mine = _spot;
            float total = HiFadeIn + HiHold + HiFadeOut;
            for (float t = 0f; t < total && _spot == mine; t += Time.unscaledDeltaTime)
            {
                float a = t < HiFadeIn ? t / HiFadeIn
                        : t < HiFadeIn + HiHold ? 1f
                        : 1f - (t - HiFadeIn - HiHold) / HiFadeOut;
                // 보이는 동안 숨 쉬듯 살짝 밝아졌다 어두워짐 (크기는 그대로)
                float breathe = 0.8f + 0.2f * Mathf.Cos(t * Mathf.PI * 2f / 0.9f);
                group.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(a)) * breathe;
                yield return null;
            }
            if (_spot == mine) ClearSpot();
        }

        void ClearSpot()
        {
            if (_spot != null) Destroy(_spot);
            _spot = null;
        }

        void OnDestroy()
        {
            ClearSpot();
            if (_frameSprite != null) { Destroy(_frameSprite.texture); Destroy(_frameSprite); }
        }

        static bool WasClicked(out Vector2 screen)
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var mouse = UnityEngine.InputSystem.Mouse.current;
            screen = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            return mouse != null && mouse.leftButton.wasPressedThisFrame;
#else
            screen = Input.mousePosition;
            return Input.GetMouseButtonDown(0);
#endif
        }

        // ── 한 번의 파문 ──────────────────────────────────────────────────────

        IEnumerator Burst(Vector2 at)
        {
            var ring = Take(_ring, at, 30f);
            var glow = _glow != null ? Take(_glow, at, 110f) : null;

            var sparks = new Image[_spark != null ? SparkCount : 0];
            var dirs = new Vector2[sparks.Length];
            float turn = Random.Range(0f, 360f);
            for (int i = 0; i < sparks.Length; i++)
            {
                float a = (turn + i * 360f / sparks.Length + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
                dirs[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(55f, 90f);
                sparks[i] = Take(_spark, at, Random.Range(20f, 30f));
            }

            for (float t = 0f; t < Duration; t += Time.unscaledDeltaTime)
            {
                float u = t / Duration;
                float ease = 1f - (1f - u) * (1f - u);          // 빠르게 퍼졌다가 느려짐
                float fade = 1f - u;

                Set(ring, at, Mathf.Lerp(30f, 150f, ease), 0.95f * fade);
                if (glow != null) Set(glow, at, Mathf.Lerp(110f, 190f, ease), 0.55f * fade * fade);
                for (int i = 0; i < sparks.Length; i++)
                {
                    Set(sparks[i], at + dirs[i] * ease, sparks[i].rectTransform.sizeDelta.x, fade);
                    sparks[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, u * 120f);
                }
                yield return null;
            }

            Give(ring);
            if (glow != null) Give(glow);
            foreach (var s in sparks) Give(s);
        }

        Image Take(Sprite sprite, Vector2 at, float size)
        {
            Image img;
            if (_pool.Count > 0) img = _pool.Pop();
            else
            {
                img = UIFactory.Box("Fx", _layer, Color.white);
                img.raycastTarget = false;
                img.material = _material;
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            }
            img.sprite = sprite;
            img.rectTransform.localRotation = Quaternion.identity;
            img.gameObject.SetActive(true);
            Set(img, at, size, 1f);
            return img;
        }

        void Set(Image img, Vector2 at, float size, float alpha)
        {
            img.rectTransform.anchoredPosition = at;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            img.color = new Color(Tint.r, Tint.g, Tint.b, alpha);
        }

        void Give(Image img)
        {
            img.gameObject.SetActive(false);
            _pool.Push(img);
        }

        /// <summary>가장자리가 부드러운 하얀 고리. 색은 Image.color 로 입힙니다.</summary>
        static Sprite MakeRing(int size, float thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float c = (size - 1) * 0.5f, radius = c - thickness - 1f;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Abs(Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) - radius);
                byte a = (byte)(255 * Mathf.Clamp01(1f - d / thickness));
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
